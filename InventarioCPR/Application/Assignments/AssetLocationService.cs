using System.Text.Json;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Assignments;

public sealed partial class AssignmentService
{
    public async Task<IReadOnlyList<DirectoryOption>> LocationOptionsAsync(Guid siteId, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        return await db.Locations.AsNoTracking().Where(x => x.SiteId == siteId && x.IsActive && x.Site.IsActive)
            .OrderBy(x => x.Name).Take(250).Select(x => new DirectoryOption(x.Id, x.Name, true, x.Site.Name)).ToListAsync(ct);
    }

    public async Task<AssetLocationState> LocationStateAsync(Guid equipmentId, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var observations = await db.LocationObservations.AsNoTracking().Include(x => x.Location).ThenInclude(x => x.Site)
            .Where(x => x.EquipmentId == equipmentId).OrderByDescending(x => x.ObservedAtUtc).ThenByDescending(x => x.Id).Take(25).ToListAsync(ct);
        if (observations.Count == 0) return new(null, null, null, null, null, []);
        // Catalog renames retain BeforeJson/PreviousName. Resolve labels as known
        // at observation time; never rewrite observations or prior audit rows.
        var locationIds = observations.Select(x => x.LocationId).Distinct().ToArray();
        var locationEdits = await db.Operations.AsNoTracking().Where(x => x.EntityType == "Location" && locationIds.Contains(x.EntityId))
            .OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
        var siteIds = observations.Select(x => x.Location.SiteId).Concat(locationEdits.Select(x => PreviousSite(x.BeforeJson)).OfType<Guid>()).Distinct().ToArray();
        var sites = await db.Sites.AsNoTracking().Where(x => siteIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var siteEdits = await db.Operations.AsNoTracking().Where(x => x.EntityType == "Site" && siteIds.Contains(x.EntityId))
            .OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
        var history = observations.Select(o =>
        {
            var later = locationEdits.FirstOrDefault(a => a.EntityId == o.LocationId && a.RecordedAtUtc > o.ObservedAtUtc && a.BeforeJson is not null);
            var siteId = PreviousSite(later?.BeforeJson) ?? o.Location.SiteId;
            var siteName = siteEdits.FirstOrDefault(a => a.EntityId == siteId && a.RecordedAtUtc > o.ObservedAtUtc && a.PreviousName is not null)?.PreviousName ?? sites[siteId];
            return new AssetLocationHistoryItem(o.Id, siteName, later?.PreviousName ?? o.Location.Name, o.ObservedAtUtc);
        }).ToArray();
        var current = observations[0];
        await tx.CommitAsync(ct);
        return new(current.Id, current.Location.SiteId, current.Location.Site.Name, current.LocationId, current.Location.Name, history);
    }

    private static Guid? PreviousSite(string? json)
    {
        if (json is null) return null;
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("SiteId", out var value) && value.TryGetGuid(out var id) ? id : null;
    }

    public async Task<OperationResult> ChangeLocationAsync(AssetLocationChange command, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        Require(command.Note?.Length is not > 4000, "La observación supera 4000 caracteres.");
        var hash = Hash(command);
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await RequestLock(db, command.RequestId, ct);
        var receipt = await Receipt(db, command.RequestId, hash, actor, ct);
        if (receipt is not null) return new(receipt.Id, command.EquipmentId,
            (await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == command.EquipmentId, ct)).OperationsRevision);
        var equipment = await LockedEquipment(db, command.EquipmentId, ct);
        var current = await db.LocationObservations.Include(x => x.Location).ThenInclude(x => x.Site)
            .Where(x => x.EquipmentId == equipment.Id).OrderByDescending(x => x.ObservedAtUtc).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        Require(equipment.OperationsRevision == command.ExpectedRevision && current?.Id == command.ExpectedObservationId,
            "El activo o su ubicación cambió en otra sesión. Cierre y vuelva a abrir esta edición antes de guardar.");
        Require(command.SiteId != Guid.Empty && command.LocationId != Guid.Empty, "Seleccione sede y ubicación física.", "location");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM locations WHERE \"Id\"={command.LocationId} FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM sites WHERE \"Id\"={command.SiteId} FOR SHARE", ct);
        var chosen = await db.Locations.AsNoTracking().Include(x => x.Site).SingleOrDefaultAsync(x => x.Id == command.LocationId, ct);
        Require(chosen is not null && chosen.SiteId == command.SiteId && chosen.IsActive && chosen.Site.IsActive,
            "Seleccione una ubicación activa que pertenezca a la sede elegida.", "location");
        Require(current?.LocationId != command.LocationId, "El activo ya está en esa ubicación. Para corregir su nombre use Editar ubicación del catálogo.", "location");
        var now = DateTimeOffset.UtcNow;
        var locationMarkers = await db.DataMarkers.Where(x => x.EquipmentId == equipment.Id && x.FieldKey == "location").ToListAsync(ct);
        db.DataMarkers.RemoveRange(locationMarkers);
        var observation = new EquipmentLocationObservation { Id = Guid.NewGuid(), EquipmentId = equipment.Id,
            LocationId = command.LocationId, ObservedAtUtc = now, Notes = Clean(command.Note) };
        db.LocationObservations.Add(observation);
        equipment.OperationsRevision++;
        var audit = Audit(command.RequestId, hash, actor, "Equipment", equipment.Id, "Location",
            new { Observation = current is null ? null : new { ObservationId = current.Id, LocationId = current.LocationId, Location = current.Location.Name,
                SiteId = current.Location.SiteId, Site = current.Location.Site.Name }, Markers = locationMarkers.Select(x => x.Availability.ToString()).ToArray() },
            new { ObservationId = observation.Id, LocationId = chosen!.Id, Location = chosen.Name, SiteId = chosen.SiteId,
                Site = chosen.Site.Name, equipment.OperationsRevision }, command.Note, now);
        db.Operations.Add(audit);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(audit.Id, equipment.Id, equipment.OperationsRevision);
    }
}
