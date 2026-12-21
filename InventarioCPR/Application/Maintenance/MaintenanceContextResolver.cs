using System.Text.Json;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Maintenance;

/// <summary>Companies, area, responsible and location of an asset as the maintenance records them.</summary>
public sealed record MaintenanceContext(MaintenanceContextSource Source, DateOnly? Date, Guid? OwnerCompanyId, string? OwnerCompanyName,
    Guid? UsingCompanyId, string? UsingCompanyName, string? AreaName, string? ResponsibleName, string? LocationName, string? Note,
    bool CompaniesKnown = true, bool CustodyKnown = true);

/// <summary>
/// Rebuilds the context of an asset on a past calendar day from what the system recorded: custody periods (who had it) and the audited
/// classification changes (owner company, using company, the asset's own area). Never fills a past day with today's data: when the system
/// has no records for that day the context is <see cref="MaintenanceContextSource.Insufficient"/> and the unknown parts stay empty.
/// </summary>
/// <remarks>
/// The reference is the situation at the close of the day (Bolivia). A free asset (no custody that day, with custody records already
/// kept) is different from an asset without records: custodies are known only from the asset's registration, or from its custody
/// reconciliation when it was registered before the assignments module.
/// </remarks>
public static class MaintenanceContextResolver
{
    private static readonly HashSet<string> Reconciliations = ["ReconcileAssigned", "ReconcileFree"];

    public static async Task<MaintenanceContext> ResolveAsync(InventoryDbContext db, Equipment equipment, DateOnly date, DateOnly today, CancellationToken ct)
    {
        if (date >= today) return await CurrentAsync(db, equipment, MaintenanceContextSource.Records, date, ct);
        var (dayStart, dayEnd) = MaintenanceSchedule.DayBounds(date);

        var ops = await db.Operations.AsNoTracking().Where(x => x.EquipmentId == equipment.Id && x.EntityType == "Equipment")
            .OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.Id)
            .Select(x => new Op(x.Action, x.RecordedAtUtc, x.EffectiveAtUtc, x.BeforeJson, x.AfterJson)).ToListAsync(ct);
        var custodies = await db.Custodies.AsNoTracking().Where(x => x.EquipmentId == equipment.Id)
            .Select(x => new { Start = x.OriginalDeliveryAtUtc ?? x.StartedAtUtc, x.StartedAtUtc, x.EndedAtUtc, x.WorkerName, x.WorkerAreaName, x.SharedLocationName, x.SharedSiteName })
            .ToListAsync(ct);

        // From when the system knows the asset (its registration) and from when it knows who had it.
        var registered = Min(equipment.FinalizedAtUtc, ops.Count > 0 ? ops[0].RecordedAtUtc : null);
        var reconciled = ops.Where(x => Reconciliations.Contains(x.Action)).Select(x => (DateTimeOffset?)(x.EffectiveAtUtc ?? x.RecordedAtUtc)).Min();
        var custodyKnownFrom = reconciled ?? (equipment.NeedsCustodyReconciliation ? null : registered);

        var custody = custodies.Where(x => x.Start < dayEnd && (x.EndedAtUtc == null || x.EndedAtUtc >= dayEnd)).MaxBy(x => x.Start);
        var custodyKnown = custody is not null || custodyKnownFrom < dayEnd;
        var classificationKnown = registered < dayEnd;

        Classification? classification = null;
        if (classificationKnown)
        {
            var withClassification = ops.Select(x => (op: x, before: Read(x.BeforeJson, x.Action), after: Read(x.AfterJson, x.Action))).ToList();
            classification = withClassification.LastOrDefault(x => x.op.RecordedAtUtc < dayEnd && x.after is not null).after
                ?? withClassification.FirstOrDefault(x => x.op.RecordedAtUtc >= dayEnd && x.before is not null).before
                ?? await CurrentClassification(db, equipment, ct);
        }

        var location = await db.LocationObservations.AsNoTracking().Where(x => x.EquipmentId == equipment.Id && x.ObservedAtUtc < dayEnd)
            .OrderByDescending(x => x.ObservedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => x.Location.Site.Name + " · " + x.Location.Name).FirstOrDefaultAsync(ct);
        if (location is null && custody?.SharedLocationName is { } office)
            location = custody.SharedSiteName is null ? office : custody.SharedSiteName + " · " + office;

        var notes = new List<string>();
        var changedThatDay = custodies.Any(x => (x.Start >= dayStart && x.Start < dayEnd) || (x.EndedAtUtc >= dayStart && x.EndedAtUtc < dayEnd))
            || ops.Any(x => x.RecordedAtUtc >= dayStart && x.RecordedAtUtc < dayEnd && Read(x.AfterJson, x.Action) is not null);
        if (changedThatDay) notes.Add($"La asignación cambió el {MaintenanceSchedule.Format(date)}; se tomó la vigente al cierre de ese día.");
        var missing = new List<string>();
        if (!classificationKnown) missing.Add("empresas");
        if (!custodyKnown) missing.Add("responsable y área");
        if (missing.Count > 0)
        {
            var since = classificationKnown ? custodyKnownFrom : registered;
            notes.Add($"El sistema no tiene registros de {string.Join(" ni de ", missing)} para el {MaintenanceSchedule.Format(date)}" +
                (since is { } s ? $" (los registros de este activo empiezan el {MaintenanceSchedule.Format(MaintenanceSchedule.LocalDate(s))})." : ".") +
                " No se usaron los datos actuales; puede completarlo con su justificación.");
        }

        string? area = custody is not null ? custody.WorkerAreaName : custodyKnown ? classification?.OwnArea : null;
        return new MaintenanceContext(missing.Count == 0 ? MaintenanceContextSource.Records : MaintenanceContextSource.Insufficient, date,
            classification?.OwnerId, classification?.Owner, classification?.UsingId, classification?.Using,
            area, custody?.WorkerName, location, notes.Count == 0 ? null : string.Join(" ", notes), classificationKnown, custodyKnown);
    }

    /// <summary>Live context: the asset as it is now (pending work, or work that starts today).</summary>
    public static async Task<MaintenanceContext> CurrentAsync(InventoryDbContext db, Equipment equipment, MaintenanceContextSource source, DateOnly? date, CancellationToken ct)
    {
        var custody = await db.Custodies.AsNoTracking().Where(x => x.EquipmentId == equipment.Id && x.EndedAtUtc == null)
            .Select(x => new { x.Worker.Name, Area = x.Worker.Area == null ? null : x.Worker.Area.Name }).SingleOrDefaultAsync(ct);
        var c = await CurrentClassification(db, equipment, ct);
        var location = await db.LocationObservations.AsNoTracking().Where(x => x.EquipmentId == equipment.Id)
            .OrderByDescending(x => x.ObservedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => x.Location.Site.Name + " · " + x.Location.Name).FirstOrDefaultAsync(ct);
        // Single effective area: the custodian's current area while occupied, otherwise the asset's own.
        return new MaintenanceContext(source, date, c.OwnerId, c.Owner, c.UsingId, c.Using, custody is null ? c.OwnArea : custody.Area,
            custody?.Name, location, null);
    }

    private sealed record Op(string Action, DateTimeOffset RecordedAtUtc, DateTimeOffset? EffectiveAtUtc, string? BeforeJson, string AfterJson);

    private sealed record Classification(Guid? OwnerId, string? Owner, Guid? UsingId, string? Using, string? OwnArea);

    private static async Task<Classification> CurrentClassification(InventoryDbContext db, Equipment e, CancellationToken ct) => new(
        e.OwnerCompanyId, e.OwnerCompanyId is { } o ? await db.Companies.Where(x => x.Id == o).Select(x => x.Name).SingleOrDefaultAsync(ct) : null,
        e.UsingCompanyId, e.UsingCompanyId is { } u ? await db.Companies.Where(x => x.Id == u).Select(x => x.Name).SingleOrDefaultAsync(ct) : null,
        e.OwnerAreaId is { } a ? await db.Areas.Where(x => x.Id == a).Select(x => x.Name).SingleOrDefaultAsync(ct) : null);

    /// <summary>Classification stored by the assignments module: the whole snapshot of «Classification», or the
    /// «classification» member of a custody operation. Null when the operation did not record one.</summary>
    private static Classification? Read(string? json, string action)
    {
        if (json is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            JsonElement c;
            if (action == "Classification") c = root;
            else if (!root.TryGetProperty("classification", out c) || c.ValueKind != JsonValueKind.Object) return null;
            if (!c.TryGetProperty("OwnerCompanyId", out _)) return null;
            return new Classification(Id(c, "OwnerCompanyId"), Text(c, "OwnerCompany"), Id(c, "UsingCompanyId"), Text(c, "UsingCompany"), Text(c, "OwnerArea"));
        }
        catch (JsonException) { return null; }
    }

    private static Guid? Id(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && Guid.TryParse(v.GetString(), out var g) ? g : null;
    private static string? Text(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static DateTimeOffset? Min(DateTimeOffset? a, DateTimeOffset? b) => a is null ? b : b is null ? a : a < b ? a : b;
}
