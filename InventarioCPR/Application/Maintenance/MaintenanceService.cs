using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventarioCPR.Application.Maintenance;

/// <summary>
/// Writes of the maintenance module. Every command runs in one transaction with an idempotency receipt and a permanent
/// audit row in <c>equipment_operations</c>. Never changes custody, availability or the asset's lifecycle.
/// </summary>
public sealed partial class MaintenanceService(IDbContextFactory<InventoryDbContext> contexts, IInventoryAccess access,
    IConfiguration configuration, TimeProvider? clock = null)
{
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    public const int MaxBulk = 2000;
    private const string Entity = "Maintenance";

    public bool WritesEnabled => CanWrite(configuration);
    public static bool CanWrite(IConfiguration configuration) =>
        configuration["NeonDevelopmentApp:BranchConfirmed"] == "test-migracion-inicial" || configuration.GetValue<bool>("Inventory:ProductionWritesEnabled");
    public async Task<bool> CanWriteAsync() => WritesEnabled && await access.CanWriteAsync();
    public DateOnly Today => MaintenanceSchedule.Today(time.GetUtcNow());

    private async Task<InventoryActor> ActorAsync()
    {
        if (!WritesEnabled) throw new InventoryValidationException("Las escrituras no están habilitadas en este entorno.");
        return await access.RequireWriteActorAsync();
    }

    // ---- Shared helpers ----------------------------------------------------------------------------------------------

    private static void Require(bool valid, string message, string? field = null) { if (!valid) throw new InventoryValidationException(message, field); }
    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static string Json(object value) => JsonSerializer.Serialize(value);
    private static string Hash(object command) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Json(command))));
    private static Guid Derive(Guid request, Guid item)
    {
        var bytes = MD5.HashData([.. request.ToByteArray(), .. item.ToByteArray()]);
        return new Guid(bytes);
    }

    private static async Task Lock(InventoryDbContext db, string key, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);

    private static async Task<EquipmentOperation?> Receipt(InventoryDbContext db, Guid request, string hash, InventoryActor actor, CancellationToken ct)
    {
        Require(request != Guid.Empty, "Falta el identificador de la operación.");
        await Lock(db, request.ToString(), ct);
        var prior = await db.Operations.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == request, ct);
        if (prior is not null) Require(prior.ActorId == actor.Id && prior.RequestHash == hash, "El identificador ya corresponde a otra solicitud. Actualice antes de continuar.");
        return prior;
    }

    private EquipmentOperation Audit(Guid request, string hash, InventoryActor actor, MaintenanceRecord record, string action,
        object? before, object after, string? note = null, string entity = Entity) => new()
    {
        Id = Guid.NewGuid(), RequestId = request, RequestHash = hash, EntityType = entity, EntityId = record.Id,
        EquipmentId = record.EquipmentId, Action = action, ActorId = actor.Id, ActorName = actor.Name,
        RecordedAtUtc = time.GetUtcNow(), Note = Clean(note), BeforeJson = before is null ? null : Json(before), AfterJson = Json(after)
    };

    private static async Task<MaintenanceRecord> LockedRecord(InventoryDbContext db, Guid id, int expectedRevision, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM maintenance_records WHERE \"Id\"={id} FOR UPDATE", ct);
        var record = await db.Maintenances.Include(x => x.Activities).Include(x => x.Costs).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InventoryValidationException("No se encontró el mantenimiento.");
        Require(record.Revision == expectedRevision, "El mantenimiento cambió en otra sesión. Actualice antes de continuar.");
        return record;
    }

    private DateOnly CheckDate(DateOnly date, string label, string field, bool allowFuture)
    {
        var today = Today;
        Require(date >= MaintenanceSchedule.MinDate, $"La {label} no puede ser anterior a 2000.", field);
        Require(allowFuture ? date <= today.AddYears(5) : date <= today, allowFuture
            ? $"La {label} no puede superar cinco años desde hoy." : $"La {label} no puede ser futura.", field);
        return date;
    }

    private static string? Text(string? value, int max, string label, string field)
    {
        var text = Clean(value);
        Require(text is null || text.Length <= max, $"{label} supera {max} caracteres.", field);
        return text;
    }

    private static async Task<StaffMember?> Technician(InventoryDbContext db, Guid? id, MaintenanceRecord? current, CancellationToken ct)
    {
        if (id is null) return null;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM staff_members WHERE \"Id\"={id.Value} FOR SHARE", ct);
        var person = await db.StaffMembers.SingleOrDefaultAsync(x => x.Id == id, ct);
        // Keeping an already recorded person is allowed even if deactivated later; a new choice must be active.
        Require(person is not null && (person.IsActive || current?.TechnicianId == id), "Seleccione una persona activa como técnico responsable.", "technician");
        return person;
    }

    private static async Task CategorySnapshot(InventoryDbContext db, Equipment equipment, MaintenanceRecord record, CancellationToken ct)
    {
        var category = await db.Categories.AsNoTracking().Where(x => x.Id == equipment.CategoryId)
            .Select(x => new { x.Name, Parent = x.Parent == null ? null : x.Parent.Name }).SingleAsync(ct);
        record.CategoryName = category.Parent is null ? category.Name : category.Parent + " › " + category.Name;
    }

    private static void Apply(MaintenanceRecord record, MaintenanceContext c)
    {
        record.ContextSource = c.Source; record.ContextDate = c.Date; record.ContextNote = c.Note;
        record.ContextCompaniesKnown = c.CompaniesKnown; record.ContextCustodyKnown = c.CustodyKnown;
        record.OwnerCompanyId = c.OwnerCompanyId; record.OwnerCompanyName = c.OwnerCompanyName;
        record.UsingCompanyId = c.UsingCompanyId; record.UsingCompanyName = c.UsingCompanyName;
        record.AreaName = c.AreaName; record.ResponsibleName = c.ResponsibleName; record.LocationName = c.LocationName;
    }

    /// <summary>Pending work shows the asset as it is now; the context is fixed when the work starts.</summary>
    private static async Task Snapshot(InventoryDbContext db, Equipment equipment, MaintenanceRecord record, CancellationToken ct)
    {
        await CategorySnapshot(db, equipment, record, ct);
        Apply(record, await MaintenanceContextResolver.CurrentAsync(db, equipment, MaintenanceContextSource.Current, null, ct));
    }

    /// <summary>Permanent copy of the context on the real start date, rebuilt from the records of that day, never from today's data.</summary>
    private async Task Contextualize(InventoryDbContext db, Equipment equipment, MaintenanceRecord record, DateOnly date, CancellationToken ct)
    {
        await CategorySnapshot(db, equipment, record, ct);
        Apply(record, await MaintenanceContextResolver.ResolveAsync(db, equipment, date, Today, ct));
    }

    private static async Task<(string? Physical, string? Operational, DateTimeOffset? At)> LastCondition(InventoryDbContext db, Guid equipment, CancellationToken ct,
        DateTimeOffset? before = null)
    {
        var last = await db.Inspections.AsNoTracking().Where(x => x.EquipmentId == equipment && (before == null || x.InspectedAtUtc < before))
            .OrderByDescending(x => x.InspectedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => new { x.PhysicalCondition, x.OperationalCondition, x.InspectedAtUtc }).FirstOrDefaultAsync(ct);
        return (last?.PhysicalCondition, last?.OperationalCondition, last?.InspectedAtUtc);
    }

    private async Task<MaintenanceRecord> NewRecord(InventoryDbContext db, Equipment equipment, MaintenanceType type, DateOnly date,
        InventoryActor actor, EffectivePolicy policy, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var record = new MaintenanceRecord
        {
            Id = Guid.NewGuid(), EquipmentId = equipment.Id, Type = type, Status = MaintenanceStatus.Pending,
            ScheduledDate = date, OriginalScheduledDate = date, CreatedAtUtc = now, UpdatedAtUtc = now,
            CreatedById = actor.Id, CreatedByName = actor.Name, UpdatedById = actor.Id, UpdatedByName = actor.Name
        };
        await Snapshot(db, equipment, record, ct);
        // The checklist is copied: later template edits never change this maintenance.
        // Correctives start with an empty checklist: the technician adds what was actually done.
        if (policy.TemplateId is { } template && type != MaintenanceType.Corrective)
        {
            var items = await db.MaintenanceTemplateItems.AsNoTracking().Where(x => x.TemplateId == template && x.IsActive)
                .OrderBy(x => x.Position).ToListAsync(ct);
            var position = 0;
            foreach (var item in items)
                record.Activities.Add(new MaintenanceActivity
                {
                    Id = Guid.NewGuid(), MaintenanceId = record.Id, Position = position++, Text = item.Text,
                    TemplateItemId = item.Id, TemplateName = policy.TemplateName, Applies = true, Result = MaintenanceActivityResult.Pending
                });
        }
        return record;
    }

    private static async Task<MaintenanceRecord?> OpenPreventive(InventoryDbContext db, Guid equipment, Guid? except, CancellationToken ct) =>
        await db.Maintenances.Where(x => x.EquipmentId == equipment && x.Type == MaintenanceType.Preventive && x.Id != except &&
            (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress)).SingleOrDefaultAsync(ct);

    private static async Task<string?> DuplicateReason(InventoryDbContext db, Guid equipment, MaintenanceType type, DateOnly date, CancellationToken ct)
    {
        if (type == MaintenanceType.Preventive)
        {
            var open = await db.Maintenances.AsNoTracking().Where(x => x.EquipmentId == equipment && x.Type == MaintenanceType.Preventive &&
                (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress))
                .Select(x => new { x.Number, x.ScheduledDate }).SingleOrDefaultAsync(ct);
            return open is null ? null : $"Ya tiene el preventivo {MaintenanceSchedule.Reference(open.Number)} abierto para el {MaintenanceSchedule.Format(open.ScheduledDate)}.";
        }
        var same = await db.Maintenances.AsNoTracking().Where(x => x.EquipmentId == equipment && x.Type == type && x.ScheduledDate == date &&
            (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress)).Select(x => (long?)x.Number).FirstOrDefaultAsync(ct);
        return same is null ? null : $"Ya existe {MaintenanceSchedule.Reference(same.Value)} del mismo tipo para esa fecha.";
    }

    /// <summary>Completed work of the same type that started or finished on one of these days.</summary>
    private static async Task<List<CompletedMatch>> Repeated(InventoryDbContext db, Guid equipment, MaintenanceType type, Guid? except,
        DateOnly started, DateOnly? completed, CancellationToken ct)
    {
        var end = completed ?? started;
        var rows = await db.Maintenances.AsNoTracking().Where(x => x.EquipmentId == equipment && x.Type == type && x.Id != except && x.Status == MaintenanceStatus.Completed &&
                (x.StartedDate == started || x.StartedDate == end || x.CompletedDate == started || x.CompletedDate == end))
            .OrderBy(x => x.Number).Select(x => new { x.Id, x.Number, x.StartedDate, x.CompletedDate, x.TechnicianName, x.ExternalProvider, x.WorkPerformed }).ToListAsync(ct);
        return rows.Select(x => new CompletedMatch(x.Id, MaintenanceSchedule.Reference(x.Number), x.StartedDate!.Value, x.CompletedDate!.Value,
            x.TechnicianName ?? x.ExternalProvider, x.WorkPerformed)).ToList();
    }

    /// <summary>What the form shows before saving; saving repeats the check under the asset lock.</summary>
    public async Task<IReadOnlyList<CompletedMatch>> CheckRepeatedAsync(Guid equipmentId, MaintenanceType type, DateOnly started, DateOnly? completed,
        Guid? maintenanceId = null, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        return await Repeated(db, equipmentId, type, maintenanceId, started, completed, ct);
    }

    /// <summary>Work that looks registered twice needs an explicit confirmation, which stays in the change history.</summary>
    private static async Task ConfirmRepeated(InventoryDbContext db, MaintenanceRecord record, DateOnly? completed, bool additional, List<MaintenanceChange> changes, CancellationToken ct)
    {
        var repeated = await Repeated(db, record.EquipmentId, record.Type, record.Id, record.StartedDate!.Value, completed, ct);
        if (repeated.Count == 0) return;
        var references = string.Join(", ", repeated.Select(x => x.Reference));
        Require(additional, $"Ya hay un mantenimiento completado del mismo tipo en esa fecha ({references}). Revíselo o confirme que este es un trabajo adicional.", "duplicate");
        changes.Add(new MaintenanceChange("Trabajo adicional confirmado", null, "Mismo tipo y fecha que " + references));
    }

    private static bool IsUniqueViolation(Exception ex) => ex is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
        || ex is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private async Task<T> Run<T>(Func<InventoryDbContext, Task<T>> work, CancellationToken ct)
    {
        try
        {
            await using var db = await contexts.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var result = await work(db);
            await tx.CommitAsync(ct);
            return result;
        }
        catch (Exception ex) when (IsUniqueViolation(ex))
        {
            throw new InventoryValidationException("Otra sesión registró el mismo mantenimiento al mismo tiempo. Actualice para ver el registro vigente; no se creó un duplicado.");
        }
    }

    private static object State(MaintenanceRecord r) => new
    {
        r.Type, r.Status, r.ScheduledDate, r.OriginalScheduledDate, r.StartedDate, r.CompletedDate, r.TechnicianId, r.TechnicianName,
        r.ExternalProvider, r.FinalPhysicalCondition, r.FinalOperationalCondition, r.CountsAsPreventive, r.Revision
    };

    // ---- Scheduling ----------------------------------------------------------------------------------------------------

    public Task<MaintenanceResult> ScheduleAsync(ScheduleMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        Require(Enum.IsDefined(command.Type), "Seleccione un tipo de mantenimiento válido.", "type");
        CheckDate(command.ScheduledDate, "fecha programada", "date", true);
        var reason = Text(command.Reason, 4000, "El motivo", "reason");
        var provider = Text(command.ExternalProvider, 256, "El proveedor", "provider");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var equipment = await MaintenanceEligibility.RequireAsync(db, command.EquipmentId, ct);
        await Lock(db, "maintenance:" + equipment.Id, ct);
        if (await DuplicateReason(db, equipment.Id, command.Type, command.ScheduledDate, ct) is { } duplicate) throw new InventoryValidationException(duplicate, "date");
        var technician = await Technician(db, command.TechnicianId, null, ct);
        var policy = (await MaintenancePolicyResolver.LoadAsync(db, [equipment.Id], ct)).ForAsset(equipment.Id, equipment.CategoryId);
        var record = await NewRecord(db, equipment, command.Type, command.ScheduledDate, actor, policy, ct);
        record.Reason = reason; record.ExternalProvider = provider;
        record.TechnicianId = technician?.Id; record.TechnicianName = technician?.Name;
        db.Maintenances.Add(record);
        await db.SaveChangesAsync(ct);
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceScheduled", null, State(record), reason));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    /// <summary>Window in which another open maintenance of the same asset is worth a warning.</summary>
    public const int ConflictWindowDays = 7;

    /// <summary>
    /// What scheduling <paramref name="type"/> on <paramref name="date"/> would meet: a real duplicate blocks (same type and date, or a
    /// second open preventive, which would split the preventive cycle); nearby or in-progress work and past dates only warn.
    /// </summary>
    public async Task<ScheduleCheck> CheckScheduleAsync(Guid equipmentId, MaintenanceType type, DateOnly? date, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var today = Today;
        var open = (await db.Maintenances.AsNoTracking().Where(x => x.EquipmentId == equipmentId &&
                (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress))
            .OrderBy(x => x.ScheduledDate).ThenBy(x => x.Number)
            .Select(x => new { x.Id, x.Number, x.Type, x.Status, x.ScheduledDate, x.StartedDate }).ToListAsync(ct))
            .Select(x => new ScheduledItem(x.Id, MaintenanceSchedule.Reference(x.Number), x.Type, x.Status, x.ScheduledDate, x.StartedDate,
                MaintenanceSchedule.IsOverdue(x.Status, x.ScheduledDate, today))).ToList();
        if (date is not { } d) return new ScheduleCheck(open, null, []);
        string? blocking = null;
        if (d < MaintenanceSchedule.MinDate) blocking = "La fecha programada no puede ser anterior a 2000.";
        else if (d > today.AddYears(5)) blocking = "La fecha programada no puede superar cinco años desde hoy.";
        else blocking = await DuplicateReason(db, equipmentId, type, d, ct);
        var warnings = new List<string>();
        if (d < today) warnings.Add("La fecha ya pasó: el mantenimiento aparecerá como vencido hasta que se inicie.");
        if (d <= today && await Repeated(db, equipmentId, type, null, d, null, ct) is { Count: > 0 } done)
            warnings.Add($"Ese día ya se completó un mantenimiento del mismo tipo ({string.Join(", ", done.Select(x => x.Reference))}). Prográmelo solo si es un trabajo adicional.");
        foreach (var item in open)
        {
            var label = $"{item.Reference} · {MaintenanceSchedule.Label(item.Type)}";
            if (item.Status == MaintenanceStatus.InProgress) warnings.Add($"{label} está en proceso desde el {MaintenanceSchedule.Format(item.StartedDate)}.");
            else if (Math.Abs(item.ScheduledDate.DayNumber - d.DayNumber) <= ConflictWindowDays && !(item.Type == type && item.ScheduledDate == d))
            {
                var gap = item.ScheduledDate.DayNumber - d.DayNumber;
                warnings.Add($"{label} ya está programado el {MaintenanceSchedule.Format(item.ScheduledDate)}" +
                    (gap == 0 ? ", el mismo día." : $", {Math.Abs(gap)} {(Math.Abs(gap) == 1 ? "día" : "días")} {(gap > 0 ? "después" : "antes")}.") +
                    " Puede programarlo igual si son trabajos distintos.");
            }
        }
        return new ScheduleCheck(open, blocking, warnings);
    }

    // ---- Context -------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A person completes or corrects the context of a started maintenance (for example a day the system has no records for).
    /// The justification, the actor, the time and every changed field stay in the audit; the values chosen are copied as names.
    /// </summary>
    public Task<MaintenanceResult> CompleteContextAsync(CompleteMaintenanceContext command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var reason = Text(command.Reason, 4000, "La justificación", "contextReason");
        Require(reason is { Length: >= 10 }, "Justifique de dónde proviene la información (al menos 10 caracteres).", "contextReason");
        Require(command.Free || command.ResponsibleId is not null, "Seleccione el responsable que tenía el activo, o indique que estaba libre.", "contextResponsible");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(record.StartedDate is not null && record.Status is MaintenanceStatus.InProgress or MaintenanceStatus.Completed,
            "El contexto se fija cuando el trabajo empieza: inicie o registre el mantenimiento primero.");
        async Task<string?> Company(Guid? id, string field) => id is null ? null
            : await db.Companies.AsNoTracking().Where(x => x.Id == id).Select(x => x.Name).SingleOrDefaultAsync(ct)
              ?? throw new InventoryValidationException("La empresa elegida no existe.", field);
        var owner = await Company(command.OwnerCompanyId, "contextOwner");
        var user = await Company(command.UsingCompanyId, "contextUsing");
        var area = command.AreaId is { } a ? await db.Areas.AsNoTracking().Where(x => x.Id == a).Select(x => x.Name).SingleOrDefaultAsync(ct)
            ?? throw new InventoryValidationException("El área elegida no existe.", "contextArea") : null;
        var responsible = command.Free || command.ResponsibleId is not { } r ? null
            : await db.StaffMembers.AsNoTracking().Where(x => x.Id == r).Select(x => x.Name).SingleOrDefaultAsync(ct)
              ?? throw new InventoryValidationException("La persona elegida no existe.", "contextResponsible");
        var before = new { record.ContextSource, record.ContextDate, record.ContextNote, record.OwnerCompanyName, record.UsingCompanyName, record.AreaName, record.ResponsibleName };
        var changes = ContextChanges(record, new MaintenanceContext(MaintenanceContextSource.Manual, record.StartedDate, command.OwnerCompanyId, owner,
            command.UsingCompanyId, user, area, responsible, record.LocationName, reason));
        Require(changes.Any(x => !x.Field.StartsWith("Origen") && !x.Field.StartsWith("Fecha")) || before.ContextSource != MaintenanceContextSource.Manual,
            "No cambió ningún dato del contexto.");
        Touch(record, actor, time.GetUtcNow());
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceContextCompleted", before, new { changes }, reason));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    /// <summary>A repeated request returns what the first one produced, including the generated next preventive.</summary>
    private static async Task<MaintenanceResult> Existing(InventoryDbContext db, EquipmentOperation receipt, CancellationToken ct)
    {
        var revision = await db.Maintenances.Where(x => x.Id == receipt.EntityId).Select(x => x.Revision).SingleAsync(ct);
        Guid? next = null; string? notice = null;
        using var doc = JsonDocument.Parse(receipt.AfterJson);
        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            if (doc.RootElement.TryGetProperty("NextMaintenanceId", out var n) && n.ValueKind == JsonValueKind.String) next = n.GetGuid();
            if (doc.RootElement.TryGetProperty("Notice", out var m) && m.ValueKind == JsonValueKind.String) notice = m.GetString();
        }
        return new(receipt.EntityId, revision, next, notice);
    }

    public async Task<BulkPreview> PreviewBulkAsync(BulkScheduleRequest request, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var (items, truncated) = await BulkItems(db, request, ct);
        return new BulkPreview(items, items.Count(x => x.WillCreate), items.Count(x => !x.WillCreate), truncated);
    }

    private async Task<(List<BulkPreviewItem> Items, bool Truncated)> BulkItems(InventoryDbContext db, BulkScheduleRequest request, CancellationToken ct)
    {
        Require(Enum.IsDefined(request.Type) && Enum.IsDefined(request.DateMode), "Seleccione un tipo y una forma de fecha válidos.");
        CheckDate(request.Date, "fecha programada", "date", true);
        IQueryable<Equipment> query = db.Equipment.AsNoTracking();
        if (request.EquipmentIds is { Count: > 0 } ids)
        {
            Require(ids.Count <= MaxBulk, $"Seleccione como máximo {MaxBulk} activos por programación.");
            query = query.Where(x => ids.Contains(x.Id));
        }
        else query = MaintenanceQueries.ApplyAssetFilter(db, query, request.Filter);
        var assets = await query.OrderBy(x => x.CodeNormalized).Take(MaxBulk + 1)
            .Select(x => new { x.Id, x.Code, x.Name, x.CategoryId, x.RegistrationState, Category = x.Category.Name }).ToListAsync(ct);
        var truncated = assets.Count > MaxBulk;
        assets = assets.Take(MaxBulk).ToList();
        var assetIds = assets.Select(x => x.Id).ToList();
        var open = await db.Maintenances.AsNoTracking().Where(x => assetIds.Contains(x.EquipmentId) &&
                (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress))
            .Select(x => new { x.EquipmentId, x.Type, x.ScheduledDate, x.Number }).ToListAsync(ct);
        var resolver = request.DateMode == BulkDateMode.FromLastPreventive ? await MaintenancePolicyResolver.LoadAsync(db, assetIds, ct) : null;
        var lastPreventive = request.DateMode == BulkDateMode.FromLastPreventive
            ? await db.Maintenances.AsNoTracking().Where(x => assetIds.Contains(x.EquipmentId) && x.Status == MaintenanceStatus.Completed &&
                    (x.Type == MaintenanceType.Preventive || x.CountsAsPreventive))
                .GroupBy(x => x.EquipmentId).Select(g => g.OrderByDescending(x => x.CompletedDate).ThenByDescending(x => x.Number).First())
                .ToDictionaryAsync(x => x.EquipmentId, ct)
            : [];
        var result = new List<BulkPreviewItem>();
        foreach (var asset in assets)
        {
            var date = request.Date;
            if (resolver is not null && lastPreventive.TryGetValue(asset.Id, out var last))
            {
                var policy = resolver.ForAsset(asset.Id, asset.CategoryId);
                if (policy.Periodic) date = MaintenanceSchedule.Next(last, policy.IntervalValue!.Value, policy.Unit!.Value, policy.Basis);
            }
            string? skip = MaintenanceEligibility.Reason(asset.RegistrationState) is not null ? "Borrador: solo se programan activos definitivos." : null;
            if (skip is null && request.Type == MaintenanceType.Preventive &&
                open.FirstOrDefault(x => x.EquipmentId == asset.Id && x.Type == MaintenanceType.Preventive) is { } openPreventive)
                skip = $"Ya tiene {MaintenanceSchedule.Reference(openPreventive.Number)} abierto ({MaintenanceSchedule.Format(openPreventive.ScheduledDate)}).";
            if (skip is null && request.Type != MaintenanceType.Preventive &&
                open.FirstOrDefault(x => x.EquipmentId == asset.Id && x.Type == request.Type && x.ScheduledDate == date) is { } same)
                skip = $"Ya existe {MaintenanceSchedule.Reference(same.Number)} del mismo tipo y fecha.";
            if (skip is null && (date < MaintenanceSchedule.MinDate || date > Today.AddYears(5))) skip = "La fecha calculada queda fuera del rango permitido.";
            result.Add(new BulkPreviewItem(asset.Id, asset.Code, asset.Name, asset.Category, skip is null ? date : null, skip is null, skip));
        }
        return (result, truncated);
    }

    /// <summary>Creates the previewed maintenances. Idempotent: the same request returns the first result, and assets planned meanwhile are skipped.</summary>
    public Task<BulkScheduleResult> ScheduleBulkAsync(BulkScheduleRequest request, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(request);
        var reason = Text(request.Reason, 4000, "El motivo", "reason");
        if (await Receipt(db, request.RequestId, hash, actor, ct) is { } receipt)
        {
            var previous = JsonSerializer.Deserialize<BulkScheduleResult>(receipt.AfterJson)!;
            return previous;
        }
        var (items, truncated) = await BulkItems(db, request, ct);
        Require(!truncated, $"La selección supera {MaxBulk} activos. Acote los filtros.");
        var chosen = items.Where(x => x.WillCreate).OrderBy(x => x.EquipmentId).ToList();
        Require(chosen.Count > 0, "Ningún activo de la selección puede programarse. Revise la vista previa.");
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, chosen.Select(x => x.EquipmentId).ToList(), ct);
        var created = new List<Guid>();
        var skipped = items.Count - chosen.Count;
        foreach (var item in chosen)
        {
            await Lock(db, "maintenance:" + item.EquipmentId, ct);
            var equipment = await MaintenanceEligibility.RequireAsync(db, item.EquipmentId, ct);
            if (await DuplicateReason(db, equipment.Id, request.Type, item.Date!.Value, ct) is not null) { skipped++; continue; }
            var record = await NewRecord(db, equipment, request.Type, item.Date!.Value, actor, resolver.ForAsset(equipment.Id, equipment.CategoryId), ct);
            record.Reason = reason;
            db.Maintenances.Add(record);
            await db.SaveChangesAsync(ct);
            db.Operations.Add(Audit(Derive(request.RequestId, equipment.Id), hash, actor, record, "MaintenanceScheduled", null,
                new { state = State(record), batch = request.RequestId }, reason));
            created.Add(record.Id);
        }
        var result = new BulkScheduleResult(created.Count, skipped, created);
        db.Operations.Add(new EquipmentOperation
        {
            Id = Guid.NewGuid(), RequestId = request.RequestId, RequestHash = hash, EntityType = "MaintenanceBatch", EntityId = request.RequestId,
            Action = "MaintenanceBulkScheduled", ActorId = actor.Id, ActorName = actor.Name, RecordedAtUtc = time.GetUtcNow(),
            Note = reason, AfterJson = Json(result)
        });
        await db.SaveChangesAsync(ct);
        return result;
    }, ct);

    public Task<MaintenanceResult> RescheduleAsync(RescheduleMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        CheckDate(command.NewDate, "nueva fecha", "date", true);
        var reason = Text(command.Reason, 4000, "El motivo", "reason");
        Require(reason is { Length: >= 5 }, "Explique el motivo de la reprogramación (al menos 5 caracteres).", "reason");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(record.Status == MaintenanceStatus.Pending, "Solo se reprograma un mantenimiento pendiente.");
        Require(record.ScheduledDate != command.NewDate, "La nueva fecha es igual a la programada.", "date");
        await Lock(db, "maintenance:" + record.EquipmentId, ct);
        if (record.Type != MaintenanceType.Preventive && await db.Maintenances.AnyAsync(x => x.Id != record.Id && x.EquipmentId == record.EquipmentId &&
                x.Type == record.Type && x.ScheduledDate == command.NewDate && (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress), ct))
            throw new InventoryValidationException("Ya existe un mantenimiento del mismo tipo en esa fecha.", "date");
        var before = record.ScheduledDate;
        record.ScheduledDate = command.NewDate; record.RescheduleCount++; Touch(record, actor, time.GetUtcNow());
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceRescheduled",
            new { ScheduledDate = before }, new { ScheduledDate = command.NewDate, record.OriginalScheduledDate, record.RescheduleCount,
                changes = new[] { new MaintenanceChange("Fecha programada", Format(before), Format(command.NewDate)) } }, reason));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    // ---- Execution -----------------------------------------------------------------------------------------------------

    public Task<MaintenanceResult> StartAsync(StartMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        CheckDate(command.StartedDate, "fecha de inicio", "started", false);
        var provider = Text(command.ExternalProvider, 256, "El proveedor", "provider");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(MaintenanceSchedule.CanMove(record.Status, MaintenanceStatus.InProgress), "Solo se inicia un mantenimiento pendiente.");
        var equipment = await MaintenanceEligibility.RequireAsync(db, record.EquipmentId, ct);
        var before = State(record);
        await BeginWork(db, equipment, record, command.StartedDate, ct);
        if (command.TechnicianId is not null)
        {
            var technician = await Technician(db, command.TechnicianId, record, ct);
            record.TechnicianId = technician!.Id; record.TechnicianName = technician.Name;
        }
        if (provider is not null) record.ExternalProvider = provider;
        Touch(record, actor, time.GetUtcNow());
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceStarted", before, State(record)));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    private async Task BeginWork(InventoryDbContext db, Equipment equipment, MaintenanceRecord record, DateOnly started, CancellationToken ct)
    {
        // The initial condition is the last one recorded up to the start date, not a later one.
        var condition = await LastCondition(db, equipment.Id, ct, started < Today ? MaintenanceSchedule.DayBounds(started).End : null);
        record.Status = MaintenanceStatus.InProgress;
        record.StartedDate = started;
        record.InitialPhysicalCondition = condition.Physical;
        record.InitialOperationalCondition = condition.Operational;
        await Contextualize(db, equipment, record, started, ct);
    }

    public Task<MaintenanceResult> SaveDetailsAsync(SaveMaintenanceDetails command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(record.Status is MaintenanceStatus.Pending or MaintenanceStatus.InProgress,
            "Un mantenimiento completado se modifica mediante una corrección con motivo; uno cancelado no cambia.");
        var changes = await ApplyDetails(db, record, command.Details, ct);
        Require(changes.Count > 0, "No cambió ningún dato.");
        Touch(record, actor, time.GetUtcNow());
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceUpdated", null, new { changes }));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    private static string? Format(DateOnly? date) => MaintenanceSchedule.Format(date);

    private static string SourceLabel(MaintenanceContextSource source) => source switch
    {
        MaintenanceContextSource.Records => "Registros del sistema", MaintenanceContextSource.Insufficient => "Información insuficiente",
        MaintenanceContextSource.Manual => "Completado manualmente", _ => "Datos actuales"
    };

    /// <summary>Applies a new context and lists every field that changed, for the audit.</summary>
    private static List<MaintenanceChange> ContextChanges(MaintenanceRecord record, MaintenanceContext c)
    {
        var changes = new List<MaintenanceChange>();
        void Add(string field, string? before, string? after) { if (before != after) changes.Add(new MaintenanceChange(field, before, after)); }
        Add("Empresa propietaria (contexto)", record.OwnerCompanyName, c.OwnerCompanyName);
        Add("Empresa usuaria (contexto)", record.UsingCompanyName, c.UsingCompanyName);
        Add("Área (contexto)", record.AreaName, c.AreaName);
        Add("Responsable (contexto)", record.ResponsibleName, c.ResponsibleName);
        Add("Ubicación (contexto)", record.LocationName, c.LocationName);
        Add("Origen del contexto", SourceLabel(record.ContextSource), SourceLabel(c.Source));
        Add("Fecha del contexto", Format(record.ContextDate), Format(c.Date));
        Apply(record, c);
        return changes;
    }

    /// <summary>Every change of a maintenance bumps its revision and records who changed it and when.</summary>
    private static void Touch(MaintenanceRecord record, InventoryActor actor, DateTimeOffset now)
    {
        record.Revision++; record.UpdatedAtUtc = now; record.UpdatedById = actor.Id; record.UpdatedByName = actor.Name;
    }

    /// <summary>Applies editable fields and the checklist; returns the changed fields with their previous and new values.</summary>
    private static async Task<List<MaintenanceChange>> ApplyDetails(InventoryDbContext db, MaintenanceRecord record, MaintenanceDetailsInput input, CancellationToken ct)
    {
        Require(input is not null, "Faltan los datos del mantenimiento.");
        var changes = new List<MaintenanceChange>();
        void Set(string label, string? before, string? after, Action apply)
        {
            if (before == after) return;
            changes.Add(new MaintenanceChange(label, before, after));
            apply();
        }
        var technician = await Technician(db, input!.TechnicianId, record, ct);
        Set("Técnico responsable", record.TechnicianName, technician?.Name, () => { record.TechnicianId = technician?.Id; record.TechnicianName = technician?.Name; });
        if (record.TechnicianId != technician?.Id) { record.TechnicianId = technician?.Id; record.TechnicianName = technician?.Name; }
        var provider = Text(input.ExternalProvider, 256, "El proveedor", "provider");
        Set("Proveedor externo", record.ExternalProvider, provider, () => record.ExternalProvider = provider);
        var reason = Text(input.Reason, 4000, "El motivo", "reason");
        Set("Motivo", record.Reason, reason, () => record.Reason = reason);
        var diagnosis = Text(input.Diagnosis, 4000, "El diagnóstico", "diagnosis");
        Set("Diagnóstico inicial", record.Diagnosis, diagnosis, () => record.Diagnosis = diagnosis);
        var work = Text(input.WorkPerformed, 4000, "El trabajo realizado", "work");
        Set("Trabajo realizado", record.WorkPerformed, work, () => record.WorkPerformed = work);
        var observations = Text(input.Observations, 4000, "Las observaciones", "observations");
        Set("Observaciones", record.Observations, observations, () => record.Observations = observations);
        var recommendations = Text(input.Recommendations, 4000, "Las recomendaciones", "recommendations");
        Set("Recomendaciones", record.Recommendations, recommendations, () => record.Recommendations = recommendations);
        var physical = Text(input.FinalPhysicalCondition, 100, "La condición física", "finalPhysical");
        Set("Condición física final", record.FinalPhysicalCondition, physical, () => record.FinalPhysicalCondition = physical);
        var operational = Text(input.FinalOperationalCondition, 100, "La condición operativa", "finalOperational");
        Set("Condición operativa final", record.FinalOperationalCondition, operational, () => record.FinalOperationalCondition = operational);

        Require(input.Activities.Count <= 100, "La lista admite hasta 100 actividades.", "activities");
        var position = record.Activities.Count == 0 ? 0 : record.Activities.Max(x => x.Position) + 1;
        foreach (var item in input.Activities)
        {
            Require(Enum.IsDefined(item.Result), "Resultado de actividad inválido.", "activities");
            var notes = Text(item.Notes, 1000, "La observación de la actividad", "activities");
            var result = item.Applies ? item.Result : MaintenanceActivityResult.Pending;
            if (item.Id is { } id)
            {
                var activity = record.Activities.SingleOrDefault(x => x.Id == id) ?? throw new InventoryValidationException("La actividad no pertenece a este mantenimiento.", "activities");
                string Describe(bool applies, MaintenanceActivityResult r, string? n) => (applies ? MaintenanceSchedule.Label(r) : "No corresponde") + (n is null ? "" : " · " + n);
                Set("Actividad: " + activity.Text, Describe(activity.Applies, activity.Result, activity.Notes), Describe(item.Applies, result, notes), () =>
                {
                    activity.Applies = item.Applies; activity.Result = result; activity.Notes = notes;
                });
            }
            else
            {
                var text = Text(item.Text, 200, "La actividad", "activities");
                Require(text is not null, "Escriba la actividad que desea agregar.", "activities");
                record.Activities.Add(new MaintenanceActivity
                {
                    Id = Guid.NewGuid(), MaintenanceId = record.Id, Position = position++, Text = text!, Applies = item.Applies, Result = result, Notes = notes
                });
                db.MaintenanceActivities.Add(record.Activities.Last());
                changes.Add(new MaintenanceChange("Actividad agregada", null, text));
            }
        }
        return changes;
    }

    public Task<MaintenanceResult> CompleteAsync(CompleteMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(MaintenanceSchedule.CanMove(record.Status, MaintenanceStatus.Completed), "Solo se completa un mantenimiento pendiente o en proceso.");
        var equipment = await MaintenanceEligibility.RequireAsync(db, record.EquipmentId, ct);
        await Lock(db, "maintenance:" + equipment.Id, ct);
        var before = State(record);
        if (record.Status == MaintenanceStatus.Pending)
        {
            Require(command.StartedDate is not null, "Indique la fecha de inicio del trabajo.", "started");
            await BeginWork(db, equipment, record, CheckDate(command.StartedDate!.Value, "fecha de inicio", "started", false), ct);
        }
        else if (command.StartedDate is { } started && started != record.StartedDate)
            Require(false, "La fecha de inicio ya fue registrada; corríjala después mediante una corrección.", "started");
        var changes = await ApplyDetails(db, record, command.Details, ct);
        await ConfirmRepeated(db, record, command.CompletedDate, command.AdditionalWork, changes, ct);
        var result = await Finish(db, equipment, record, command.CompletedDate, command.CountsAsPreventive, command.UpdateAssetCondition, actor, command.RequestId, hash, ct);
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceCompleted", before,
            new { state = State(record), changes, result.NextMaintenanceId, result.Notice, record.InspectionId }));
        await db.SaveChangesAsync(ct);
        return result;
    }, ct);

    public Task<MaintenanceResult> RegisterAsync(RegisterMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        Require(Enum.IsDefined(command.Type), "Seleccione un tipo de mantenimiento válido.", "type");
        CheckDate(command.StartedDate, "fecha de inicio", "started", false);
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var equipment = await MaintenanceEligibility.RequireAsync(db, command.EquipmentId, ct);
        await Lock(db, "maintenance:" + equipment.Id, ct);
        // Only work that stays open competes with the open preventive; a preventive registered as already finished (for
        // example a past one) is legitimate and does not replace the plan.
        if (command.Type == MaintenanceType.Preventive && !command.Complete && await DuplicateReason(db, equipment.Id, command.Type, command.StartedDate, ct) is { } duplicate)
            throw new InventoryValidationException(duplicate + " Regístrelo desde ese preventivo.", "type");
        if (command.Complete) Require(command.CompletedDate is not null, "Indique la fecha de finalización.", "completed");
        var policy = (await MaintenancePolicyResolver.LoadAsync(db, [equipment.Id], ct)).ForAsset(equipment.Id, equipment.CategoryId);
        var record = await NewRecord(db, equipment, command.Type, command.StartedDate, actor, policy, ct);
        await BeginWork(db, equipment, record, command.StartedDate, ct);
        var changes = await ApplyDetails(db, record, command.Details, ct);
        await ConfirmRepeated(db, record, command.Complete ? command.CompletedDate : null, command.AdditionalWork, changes, ct);
        db.Maintenances.Add(record);
        if (!command.Complete) await db.SaveChangesAsync(ct);
        var result = new MaintenanceResult(record.Id, record.Revision);
        if (command.Complete)
        {
            result = await Finish(db, equipment, record, command.CompletedDate!.Value, command.CountsAsPreventive, command.UpdateAssetCondition, actor, command.RequestId, hash, ct);
        }
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, command.Complete ? "MaintenanceRegisteredCompleted" : "MaintenanceRegistered", null,
            new { state = State(record), changes, result.NextMaintenanceId, result.Notice, record.InspectionId }));
        await db.SaveChangesAsync(ct);
        return result;
    }, ct);

    /// <summary>Completion rules shared by completing and registering: minimum data, optional inspection, next preventive.</summary>
    private async Task<MaintenanceResult> Finish(InventoryDbContext db, Equipment equipment, MaintenanceRecord record, DateOnly completed,
        bool countsAsPreventive, bool updateCondition, InventoryActor actor, Guid request, string hash, CancellationToken ct)
    {
        CheckDate(completed, "fecha de finalización", "completed", false);
        Require(completed >= record.StartedDate, "La finalización no puede ser anterior al inicio.", "completed");
        Require(!countsAsPreventive || record.Type != MaintenanceType.Preventive, "Solo un mantenimiento no preventivo puede declararse como cumplimiento preventivo.");
        Require(record.WorkPerformed is not null, "Describa el trabajo realizado.", "work");
        Require(record.Type != MaintenanceType.Corrective || record.Diagnosis is not null, "Un correctivo necesita el diagnóstico de la falla.", "diagnosis");
        Require(record.FinalOperationalCondition is not null, "Indique si el activo quedó operativo (condición operativa final).", "finalOperational");
        var now = time.GetUtcNow();
        DateTimeOffset? inspectionAt = null;
        if (updateCondition)
        {
            Require(record.FinalPhysicalCondition is not null && record.FinalOperationalCondition is not null,
                "Para actualizar la condición actual registre la condición física y la operativa.", "updateCondition");
            Require(record.TechnicianId is not null, "Seleccione el técnico responsable: firma la inspección de la condición final.", "technician");
            var at = MaintenanceSchedule.InspectionInstant(completed, now);
            var latest = (await LastCondition(db, equipment.Id, ct)).At;
            // A late registration never replaces a more recent inspection.
            Require(latest is null || latest <= at, $"El activo tiene una inspección posterior ({MaintenanceSchedule.Format(latest is { } l ? MaintenanceSchedule.LocalDate(l) : null)}). La condición final queda en el mantenimiento; desmarque «Actualizar la condición actual».", "updateCondition");
            inspectionAt = at;
        }
        record.Status = MaintenanceStatus.Completed;
        record.CompletedDate = completed;
        record.CountsAsPreventive = countsAsPreventive;
        Touch(record, actor, now);
        // Saved already completed: frees the open-preventive index before generating the next one, and a work registered as
        // finished never occupies the place of the open preventive, not even for an instant.
        await db.SaveChangesAsync(ct);
        if (inspectionAt is { } inspected)
        {
            var inspection = new EquipmentInspection
            {
                Id = Guid.NewGuid(), EquipmentId = equipment.Id, InspectorId = record.TechnicianId!.Value, InspectedAtUtc = inspected,
                PhysicalCondition = record.FinalPhysicalCondition, OperationalCondition = record.FinalOperationalCondition,
                Notes = "Condición final del mantenimiento " + MaintenanceSchedule.Reference(record.Number) + " · operación " + request
            };
            db.Inspections.Add(inspection);
            await db.SaveChangesAsync(ct);
            record.InspectionId = inspection.Id;
        }
        Guid? nextId = null; string? notice = null;
        if (record.Type == MaintenanceType.Preventive || countsAsPreventive)
        {
            var policy = (await MaintenancePolicyResolver.LoadAsync(db, [equipment.Id], ct)).ForAsset(equipment.Id, equipment.CategoryId);
            // A work registered late never reorders the plan: a later fulfilled preventive keeps driving it.
            var later = await db.Maintenances.AsNoTracking().Where(x => x.EquipmentId == equipment.Id && x.Id != record.Id &&
                    x.Status == MaintenanceStatus.Completed && (x.Type == MaintenanceType.Preventive || x.CountsAsPreventive) && x.CompletedDate > completed)
                .OrderByDescending(x => x.CompletedDate).Select(x => new { x.Number, x.CompletedDate }).FirstOrDefaultAsync(ct);
            if (later is not null)
                notice = $"La planificación preventiva no cambió: el activo tiene un preventivo cumplido posterior ({MaintenanceSchedule.Reference(later.Number)}, {MaintenanceSchedule.Format(later.CompletedDate)}).";
            else if (policy.Periodic)
            {
                var next = MaintenanceSchedule.Next(record, policy.IntervalValue!.Value, policy.Unit!.Value, policy.Basis);
                record.NextScheduledDate = next;
                var open = await OpenPreventive(db, equipment.Id, record.Id, ct);
                if (open is { Status: MaintenanceStatus.Pending } && next < Today && open.ScheduledDate != next)
                {
                    // Moving an existing plan into the past would only make it overdue: it keeps its date.
                    record.NextScheduledDate = open.ScheduledDate;
                    nextId = open.Id;
                    notice = $"La próxima fecha calculada ({MaintenanceSchedule.Format(next)}) ya pasó; el preventivo {MaintenanceSchedule.Reference(open.Number)} conserva su fecha {MaintenanceSchedule.Format(open.ScheduledDate)}.";
                }
                else if (open is null)
                {
                    var generated = await NewRecord(db, equipment, MaintenanceType.Preventive, next, actor, policy, ct);
                    generated.GeneratedFromId = record.Id;
                    db.Maintenances.Add(generated);
                    await db.SaveChangesAsync(ct);
                    db.Operations.Add(Audit(Derive(request, generated.Id), hash, actor, generated, "MaintenanceScheduled", null,
                        new { state = State(generated), generatedFrom = record.Id }, "Generado al completar " + MaintenanceSchedule.Reference(record.Number)));
                    nextId = generated.Id;
                    notice = $"Próximo preventivo programado para el {MaintenanceSchedule.Format(next)}" + (next < Today ? " (ya vencido)." : ".");
                }
                else if (open.Status == MaintenanceStatus.Pending)
                {
                    var previous = open.ScheduledDate;
                    if (previous != next)
                    {
                        open.ScheduledDate = next; open.RescheduleCount++; Touch(open, actor, now);
                        db.Operations.Add(Audit(Derive(request, open.Id), hash, actor, open, "MaintenanceRescheduled", new { ScheduledDate = previous },
                            new { ScheduledDate = next, open.OriginalScheduledDate, open.RescheduleCount, changes = new[] { new MaintenanceChange("Fecha programada", Format(previous), Format(next)) } },
                            $"Cumplido mediante {MaintenanceSchedule.Label(record.Type).ToLowerInvariant()} {MaintenanceSchedule.Reference(record.Number)}"));
                    }
                    nextId = open.Id;
                    notice = $"El preventivo pendiente {MaintenanceSchedule.Reference(open.Number)} pasa al {MaintenanceSchedule.Format(next)}.";
                }
                else
                {
                    record.NextScheduledDate = open.ScheduledDate;
                    notice = $"El preventivo {MaintenanceSchedule.Reference(open.Number)} sigue en proceso; su fecha no se modificó.";
                }
            }
            else notice = policy.Mode == MaintenanceFrequencyMode.None
                ? "El activo no tiene mantenimiento periódico: no se programó otro."
                : "El activo no tiene frecuencia configurada: programe el próximo manualmente.";
        }
        return new MaintenanceResult(record.Id, record.Revision, nextId, notice);
    }

    public Task<MaintenanceResult> CancelAsync(CancelMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var reason = Text(command.Reason, 4000, "El motivo", "reason");
        Require(reason is { Length: >= 5 }, "Explique el motivo de la cancelación (al menos 5 caracteres).", "reason");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(MaintenanceSchedule.CanMove(record.Status, MaintenanceStatus.Cancelled), "Solo se cancela un mantenimiento pendiente o en proceso.");
        var before = State(record);
        record.Status = MaintenanceStatus.Cancelled; record.CancelReason = reason; Touch(record, actor, time.GetUtcNow());
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceCancelled", before, State(record), reason));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    // ---- Corrections of completed work ---------------------------------------------------------------------------------

    public Task<MaintenanceResult> CorrectAsync(CorrectMaintenance command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var reason = Text(command.Reason, 4000, "El motivo", "reason");
        Require(reason is { Length: >= 5 }, "Toda corrección necesita un motivo (al menos 5 caracteres).", "reason");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(record.Status == MaintenanceStatus.Completed, "Solo se corrige un mantenimiento completado.");
        CheckDate(command.StartedDate, "fecha de inicio", "started", false);
        CheckDate(command.CompletedDate, "fecha de finalización", "completed", false);
        Require(command.CompletedDate >= command.StartedDate, "La finalización no puede ser anterior al inicio.", "completed");
        var before = State(record);
        var oldPhysical = record.FinalPhysicalCondition; var oldOperational = record.FinalOperationalCondition; var oldCompleted = record.CompletedDate;
        var changes = await ApplyDetails(db, record, command.Details, ct);
        if (record.StartedDate != command.StartedDate)
        {
            changes.Add(new MaintenanceChange("Fecha de inicio", Format(record.StartedDate), Format(command.StartedDate)));
            record.StartedDate = command.StartedDate;
            // The context follows the corrected start date, unless a person completed it by hand.
            if (record.ContextSource != MaintenanceContextSource.Manual)
            {
                var asset = await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == record.EquipmentId, ct);
                changes.AddRange(ContextChanges(record, await MaintenanceContextResolver.ResolveAsync(db, asset, command.StartedDate, Today, ct)));
            }
            else record.ContextDate = command.StartedDate;
        }
        if (record.CompletedDate != command.CompletedDate)
        {
            changes.Add(new MaintenanceChange("Fecha de finalización", Format(record.CompletedDate), Format(command.CompletedDate)));
            record.CompletedDate = command.CompletedDate;
        }
        Require(changes.Count > 0, "No cambió ningún dato.");
        Require(record.WorkPerformed is not null, "El trabajo realizado no puede quedar vacío.", "work");
        Require(record.Type != MaintenanceType.Corrective || record.Diagnosis is not null, "Un correctivo necesita el diagnóstico de la falla.", "diagnosis");
        Require(record.FinalOperationalCondition is not null, "La condición operativa final no puede quedar vacía.", "finalOperational");
        var now = time.GetUtcNow();
        // The inspection created on completion follows the correction only while it is still the most recent one.
        if (record.InspectionId is { } inspectionId && (oldPhysical != record.FinalPhysicalCondition || oldOperational != record.FinalOperationalCondition || oldCompleted != record.CompletedDate))
        {
            var inspection = await db.Inspections.SingleAsync(x => x.Id == inspectionId, ct);
            var newer = await db.Inspections.AnyAsync(x => x.EquipmentId == record.EquipmentId && x.Id != inspectionId &&
                (x.InspectedAtUtc > inspection.InspectedAtUtc || (x.InspectedAtUtc == inspection.InspectedAtUtc && x.Id.CompareTo(inspectionId) > 0)), ct);
            Require(!newer, "Existe una inspección posterior del activo: la condición y la fecha de esta inspección ya no pueden corregirse desde el mantenimiento.", "finalOperational");
            Require(record.FinalPhysicalCondition is not null, "La inspección vinculada necesita la condición física.", "finalPhysical");
            inspection.PhysicalCondition = record.FinalPhysicalCondition;
            inspection.OperationalCondition = record.FinalOperationalCondition;
            if (oldCompleted != record.CompletedDate) inspection.InspectedAtUtc = MaintenanceSchedule.InspectionInstant(record.CompletedDate!.Value, now);
        }
        // A generated next preventive that nobody rescheduled follows the corrected execution date.
        string? notice = null;
        if ((oldCompleted != record.CompletedDate) && record.NextScheduledDate is not null &&
            await db.Maintenances.SingleOrDefaultAsync(x => x.GeneratedFromId == record.Id && x.Status == MaintenanceStatus.Pending && x.RescheduleCount == 0, ct) is { } generated)
        {
            var equipment = await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == record.EquipmentId, ct);
            var policy = (await MaintenancePolicyResolver.LoadAsync(db, [equipment.Id], ct)).ForAsset(equipment.Id, equipment.CategoryId);
            if (policy.Periodic && policy.Basis == MaintenanceScheduleBasis.ExecutionDate)
            {
                var next = MaintenanceSchedule.Next(record, policy.IntervalValue!.Value, policy.Unit!.Value, policy.Basis);
                if (next != generated.ScheduledDate)
                {
                    changes.Add(new MaintenanceChange("Próximo preventivo", Format(generated.ScheduledDate), Format(next)));
                    db.Operations.Add(Audit(Derive(command.RequestId, generated.Id), hash, actor, generated, "MaintenanceRescheduled",
                        new { generated.ScheduledDate }, new { ScheduledDate = next, changes = new[] { new MaintenanceChange("Fecha programada", Format(generated.ScheduledDate), Format(next)) } },
                        "Recalculado por la corrección de " + MaintenanceSchedule.Reference(record.Number) + ": " + reason));
                    generated.ScheduledDate = next; generated.OriginalScheduledDate = next; Touch(generated, actor, now);
                    record.NextScheduledDate = next;
                    notice = $"El próximo preventivo pasó al {MaintenanceSchedule.Format(next)}.";
                }
            }
        }
        Touch(record, actor, now);
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, "MaintenanceCorrected", before, new { changes }, reason));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision, null, notice);
    }, ct);

    // ---- Costs ---------------------------------------------------------------------------------------------------------

    public Task<MaintenanceResult> AddCostAsync(AddMaintenanceCost command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var cost = command.Cost;
        Require(cost is not null && Enum.IsDefined(cost.Kind), "Seleccione el tipo de gasto.", "kind");
        var description = Text(cost!.Description, 200, "La descripción", "description");
        Require(description is not null, "Describa el repuesto o gasto.", "description");
        Require(cost.Quantity > 0 && cost.Quantity <= 1_000_000m && cost.Quantity == Math.Round(cost.Quantity, 3), "La cantidad debe ser mayor que cero, con hasta tres decimales.", "quantity");
        Require(cost.UnitPrice >= 0 && cost.UnitPrice <= 999_999_999m && cost.UnitPrice == Math.Round(cost.UnitPrice, 2), "El precio unitario debe ser cero o positivo, con hasta dos decimales.", "unitPrice");
        var supplier = Text(cost.Supplier, 160, "El proveedor", "supplier");
        var document = Text(cost.DocumentNumber, 80, "El número de comprobante", "document");
        var notes = Text(cost.Notes, 1000, "La observación", "notes");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(record.Status != MaintenanceStatus.Cancelled, "Un mantenimiento cancelado no recibe gastos.");
        var correction = Text(command.CorrectionReason, 4000, "El motivo", "reason");
        if (record.Status == MaintenanceStatus.Completed)
            Require(correction is { Length: >= 5 }, "Agregar un gasto a un mantenimiento completado es una corrección: indique el motivo.", "reason");
        var line = new MaintenanceCost
        {
            Id = Guid.NewGuid(), MaintenanceId = record.Id, Kind = cost.Kind, Description = description!, Quantity = cost.Quantity,
            UnitPrice = cost.UnitPrice, Subtotal = MaintenanceSchedule.Subtotal(cost.Quantity, cost.UnitPrice), Supplier = supplier,
            DocumentNumber = document, Notes = notes, CreatedAtUtc = time.GetUtcNow(), CreatedById = actor.Id, CreatedByName = actor.Name
        };
        db.MaintenanceCosts.Add(line);
        Touch(record, actor, line.CreatedAtUtc);
        var change = new MaintenanceChange("Gasto agregado", null, $"{MaintenanceSchedule.Label(line.Kind)} · {line.Description} · Bs {line.Subtotal:N2}");
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, record.Status == MaintenanceStatus.Completed ? "MaintenanceCorrected" : "MaintenanceCostAdded",
            null, new { costId = line.Id, line.Kind, line.Description, line.Quantity, line.UnitPrice, line.Subtotal, changes = new[] { change } }, correction));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);

    public Task<MaintenanceResult> VoidCostAsync(VoidMaintenanceCost command, CancellationToken ct = default) => Run(async db =>
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var reason = Text(command.Reason, 1000, "El motivo", "reason");
        Require(reason is { Length: >= 5 }, "Explique por qué se anula el gasto (al menos 5 caracteres).", "reason");
        if (await Receipt(db, command.RequestId, hash, actor, ct) is { } receipt) return await Existing(db, receipt, ct);
        var record = await LockedRecord(db, command.MaintenanceId, command.ExpectedRevision, ct);
        Require(record.Status != MaintenanceStatus.Cancelled, "Un mantenimiento cancelado no cambia.");
        var line = record.Costs.SingleOrDefault(x => x.Id == command.CostId) ?? throw new InventoryValidationException("El gasto no pertenece a este mantenimiento.");
        Require(!line.IsVoided, "El gasto ya fue anulado.");
        var now = time.GetUtcNow();
        line.IsVoided = true; line.VoidReason = reason; line.VoidedAtUtc = now; line.VoidedById = actor.Id; line.VoidedByName = actor.Name;
        Touch(record, actor, now);
        var change = new MaintenanceChange("Gasto anulado", $"{line.Description} · Bs {line.Subtotal:N2}", null);
        db.Operations.Add(Audit(command.RequestId, hash, actor, record, record.Status == MaintenanceStatus.Completed ? "MaintenanceCorrected" : "MaintenanceCostVoided",
            new { costId = line.Id, line.Subtotal }, new { costId = line.Id, voided = true, changes = new[] { change } }, reason));
        await db.SaveChangesAsync(ct);
        return new MaintenanceResult(record.Id, record.Revision);
    }, ct);
}
