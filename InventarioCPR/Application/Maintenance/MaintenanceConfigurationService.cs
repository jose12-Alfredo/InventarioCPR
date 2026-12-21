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

/// <summary>Frequencies, checklist templates and preventive policies. Everything is data: no frequency or checklist is fixed in code.</summary>
public sealed class MaintenanceConfigurationService(IDbContextFactory<InventoryDbContext> contexts, IInventoryAccess access, IConfiguration configuration)
{
    public bool WritesEnabled => configuration["NeonDevelopmentApp:BranchConfirmed"] == "test-migracion-inicial" || configuration.GetValue<bool>("Inventory:ProductionWritesEnabled");
    public async Task<bool> CanWriteAsync() => WritesEnabled && await access.CanWriteAsync();

    /// <summary>Starting points offered when creating a template; once saved, the template is ordinary editable data.</summary>
    public static readonly IReadOnlyList<(string Name, string[] Items)> Suggestions =
    [
        ("Computadoras", ["Limpieza interna", "Limpieza externa", "Revisión de temperaturas", "Diagnóstico de almacenamiento", "Revisión de memoria RAM",
            "Revisión de ventiladores", "Revisión de pasta térmica", "Actualización de software", "Revisión de seguridad", "Pruebas de funcionamiento"]),
        ("Impresoras", ["Limpieza de cabezales o rodillos", "Revisión de tóner o tinta", "Limpieza del recorrido del papel", "Revisión de bandejas",
            "Impresión de página de prueba", "Actualización de firmware", "Revisión de conectividad"]),
        ("Mobiliario", ["Revisión de estructura y uniones", "Ajuste de tornillos y herrajes", "Revisión de ruedas y mecanismos", "Limpieza de superficies",
            "Revisión de tapizado", "Lubricación de partes móviles"]),
        ("Equipos audiovisuales", ["Limpieza de lentes y filtros", "Revisión de cables y conectores", "Prueba de imagen", "Prueba de audio",
            "Revisión de horas de lámpara", "Actualización de firmware"]),
        ("Inspección general", ["Inspección visual", "Limpieza", "Prueba de funcionamiento", "Registro de observaciones"])
    ];

    private async Task<InventoryActor> ActorAsync()
    {
        if (!WritesEnabled) throw new InventoryValidationException("Las escrituras no están habilitadas en este entorno.");
        return await access.RequireWriteActorAsync();
    }

    private static void Require(bool valid, string message, string? field = null) { if (!valid) throw new InventoryValidationException(message, field); }
    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static string Hash(object command) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(command))));

    private static async Task<bool> Replayed(InventoryDbContext db, Guid request, string hash, InventoryActor actor, CancellationToken ct)
    {
        Require(request != Guid.Empty, "Falta el identificador de la operación.");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({request.ToString()}, 0))", ct);
        var prior = await db.Operations.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == request, ct);
        if (prior is null) return false;
        Require(prior.ActorId == actor.Id && prior.RequestHash == hash, "El identificador ya corresponde a otra solicitud. Actualice antes de continuar.");
        return true;
    }

    private static EquipmentOperation Audit(Guid request, string hash, InventoryActor actor, string entity, Guid id, string action, object? before, object after, Guid? equipment = null) => new()
    {
        Id = Guid.NewGuid(), RequestId = request, RequestHash = hash, EntityType = entity, EntityId = id, EquipmentId = equipment,
        Action = action, ActorId = actor.Id, ActorName = actor.Name, RecordedAtUtc = DateTimeOffset.UtcNow,
        BeforeJson = before is null ? null : JsonSerializer.Serialize(before), AfterJson = JsonSerializer.Serialize(after)
    };

    private static async Task Save(InventoryDbContext db, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new InventoryValidationException("Ya existe un registro con ese nombre o la configuración cambió en otra sesión.", "name"); }
    }

    // ---- Frequencies ---------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<FrequencyItem>> FrequenciesAsync(CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        return await db.MaintenanceFrequencies.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Select(x => new FrequencyItem(x.Id, x.Name, x.IntervalValue, x.Unit, x.SortOrder, x.IsActive, x.Revision,
                db.MaintenancePolicies.Count(p => p.FrequencyId == x.Id))).ToListAsync(ct);
    }

    public async Task<Guid> SaveFrequencyAsync(SaveFrequency command, CancellationToken ct = default)
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var name = Clean(command.Name);
        Require(name is { Length: <= 60 }, "Escriba un nombre de hasta 60 caracteres.", "name");
        Require(Enum.IsDefined(command.Unit) && command.IntervalValue >= 1 &&
            command.IntervalValue <= (command.Unit == MaintenanceIntervalUnit.Months ? 120 : 3650), "El intervalo debe ser de 1 a 120 meses o de 1 a 3650 días.", "interval");
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Replayed(db, command.RequestId, hash, actor, ct)) { await tx.CommitAsync(ct); return command.Id; }
        var item = await db.MaintenanceFrequencies.SingleOrDefaultAsync(x => x.Id == command.Id, ct);
        object? before = null;
        if (item is null)
        {
            Require(command.ExpectedRevision == 0 && command.Id != Guid.Empty, "La frecuencia no existe.");
            item = new MaintenanceFrequency { Id = command.Id, SortOrder = await db.MaintenanceFrequencies.MaxAsync(x => (int?)x.SortOrder, ct) + 1 ?? 1 };
            db.MaintenanceFrequencies.Add(item);
        }
        else
        {
            Require(item.Revision == command.ExpectedRevision, "La frecuencia cambió en otra sesión. Actualice antes de guardar.");
            before = new { item.Name, item.IntervalValue, item.Unit, item.IsActive };
            item.Revision++;
        }
        item.Name = name!; item.IntervalValue = command.IntervalValue; item.Unit = command.Unit; item.IsActive = command.IsActive;
        db.Operations.Add(Audit(command.RequestId, hash, actor, "MaintenanceFrequency", item.Id, before is null ? "FrequencyCreated" : "FrequencyChanged", before,
            new { item.Name, item.IntervalValue, item.Unit, item.IsActive }));
        await Save(db, ct);
        await tx.CommitAsync(ct);
        return item.Id;
    }

    // ---- Templates -----------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<TemplateView>> TemplatesAsync(CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var templates = await db.MaintenanceTemplates.AsNoTracking().Include(x => x.Items).OrderBy(x => x.Name).ToListAsync(ct);
        var uses = await db.MaintenancePolicies.Where(x => x.TemplateId != null).GroupBy(x => x.TemplateId!.Value).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return templates.Select(t => new TemplateView(t.Id, t.Name, t.Description, t.IsActive, t.Revision,
            t.Items.Where(i => i.IsActive).OrderBy(i => i.Position).Select(i => new TemplateItemInput(i.Id, i.Text)).ToList(), uses.GetValueOrDefault(t.Id))).ToList();
    }

    /// <summary>Saves a checklist template. Removed items are deactivated; maintenances already created keep their own copy.</summary>
    public async Task<Guid> SaveTemplateAsync(SaveTemplate command, CancellationToken ct = default)
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var name = Clean(command.Name);
        Require(name is { Length: <= 100 }, "Escriba un nombre de hasta 100 caracteres.", "name");
        var description = Clean(command.Description);
        Require(description is not { Length: > 400 }, "La descripción supera 400 caracteres.", "description");
        var items = (command.Items ?? []).Select(x => x with { Text = Clean(x.Text) ?? "" }).Where(x => x.Text.Length > 0).ToList();
        Require(items.Count is >= 1 and <= 60, "La plantilla necesita entre 1 y 60 actividades.", "items");
        Require(items.All(x => x.Text.Length <= 200), "Cada actividad admite hasta 200 caracteres.", "items");
        Require(items.Select(x => x.Text.ToUpperInvariant()).Distinct().Count() == items.Count, "Hay actividades repetidas.", "items");
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Replayed(db, command.RequestId, hash, actor, ct)) { await tx.CommitAsync(ct); return command.Id; }
        var template = await db.MaintenanceTemplates.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == command.Id, ct);
        object? before = null;
        if (template is null)
        {
            Require(command.ExpectedRevision == 0 && command.Id != Guid.Empty, "La plantilla no existe.");
            template = new MaintenanceTemplate { Id = command.Id };
            db.MaintenanceTemplates.Add(template);
        }
        else
        {
            Require(template.Revision == command.ExpectedRevision, "La plantilla cambió en otra sesión. Actualice antes de guardar.");
            before = new { template.Name, template.Description, template.IsActive, Items = template.Items.Where(i => i.IsActive).OrderBy(i => i.Position).Select(i => i.Text).ToList() };
            template.Revision++;
        }
        template.Name = name!; template.Description = description; template.IsActive = command.IsActive;
        var kept = new HashSet<Guid>();
        for (var i = 0; i < items.Count; i++)
        {
            var existing = items[i].Id is { } id ? template.Items.SingleOrDefault(x => x.Id == id) : null;
            if (items[i].Id is not null) Require(existing is not null, "Una actividad no pertenece a esta plantilla.", "items");
            if (existing is null)
            {
                existing = new MaintenanceTemplateItem { Id = Guid.NewGuid(), TemplateId = template.Id };
                template.Items.Add(existing);
                db.MaintenanceTemplateItems.Add(existing);
            }
            existing.Text = items[i].Text; existing.Position = i; existing.IsActive = true;
            kept.Add(existing.Id);
        }
        foreach (var removed in template.Items.Where(x => !kept.Contains(x.Id) && x.IsActive)) removed.IsActive = false;
        db.Operations.Add(Audit(command.RequestId, hash, actor, "MaintenanceTemplate", template.Id, before is null ? "TemplateCreated" : "TemplateChanged", before,
            new { template.Name, template.Description, template.IsActive, Items = items.Select(x => x.Text).ToList() }));
        await Save(db, ct);
        await tx.CommitAsync(ct);
        return template.Id;
    }

    // ---- Policies ------------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<PolicyRow>> CategoryPoliciesAsync(CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var categories = await db.Categories.AsNoTracking().Where(x => x.IsActive || db.Equipment.Any(e => e.CategoryId == x.Id))
            .Select(x => new { x.Id, x.Name, x.ParentId, Parent = x.Parent == null ? null : x.Parent.Name,
                Assets = db.Equipment.Count(e => (e.CategoryId == x.Id || e.Category.ParentId == x.Id) && e.RegistrationState == EquipmentRegistrationState.Definitive) })
            .ToListAsync(ct);
        var own = await db.MaintenancePolicies.AsNoTracking().Where(x => x.CategoryId != null).ToDictionaryAsync(x => x.CategoryId!.Value, ct);
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, [], ct);
        // Main categories first, each followed by its subcategories.
        return categories.OrderBy(x => x.Parent ?? x.Name).ThenBy(x => x.ParentId is null ? 0 : 1).ThenBy(x => x.Name)
            .Select(x => new PolicyRow(x.Id, null, x.Name, x.Parent, own.TryGetValue(x.Id, out var p) ? p.Revision : 0,
                p is null ? null : Input(p), resolver.ForCategory(x.Id), x.Assets)).ToList();
    }

    public async Task<PolicyRow> AssetPolicyAsync(Guid equipmentId, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var asset = await db.Equipment.AsNoTracking().Where(x => x.Id == equipmentId).Select(x => new { x.Id, x.Code, x.Name, x.CategoryId, Category = x.Category.Name })
            .SingleOrDefaultAsync(ct) ?? throw new InventoryValidationException("El activo no existe.");
        var own = await db.MaintenancePolicies.AsNoTracking().SingleOrDefaultAsync(x => x.EquipmentId == equipmentId, ct);
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, [equipmentId], ct);
        return new PolicyRow(null, asset.Id, asset.Code + " · " + asset.Name, asset.Category, own?.Revision ?? 0, own is null ? null : Input(own),
            resolver.ForAsset(asset.Id, asset.CategoryId), 1);
    }

    private static PolicyInput Input(MaintenancePolicy p) => new(p.Mode, p.FrequencyId, p.CustomIntervalValue, p.CustomIntervalUnit, p.Basis, p.TemplateId);

    public async Task SavePolicyAsync(SavePolicy command, CancellationToken ct = default)
    {
        var actor = await ActorAsync(); var hash = Hash(command);
        var input = command.Policy;
        Require((command.CategoryId is null) != (command.EquipmentId is null), "Indique una categoría o un activo.");
        Require(input is not null && Enum.IsDefined(input.Mode) && (input.Basis is null || Enum.IsDefined(input.Basis.Value)), "Configuración inválida.");
        if (input!.Mode == MaintenanceFrequencyMode.Periodic)
        {
            if (input.FrequencyId is null)
            {
                Require(input.CustomIntervalUnit is { } unit && Enum.IsDefined(unit) && input.CustomIntervalValue is { } value &&
                    value >= 1 && value <= (unit == MaintenanceIntervalUnit.Months ? 120 : 3650), "Indique una frecuencia o un intervalo personalizado de 1 a 120 meses o de 1 a 3650 días.", "frequency");
            }
            else Require(input.CustomIntervalValue is null && input.CustomIntervalUnit is null, "Elija una frecuencia del catálogo o una personalizada, no ambas.", "frequency");
        }
        else Require(input.FrequencyId is null && input.CustomIntervalValue is null && input.CustomIntervalUnit is null, "La frecuencia solo corresponde a un mantenimiento periódico.", "frequency");
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Replayed(db, command.RequestId, hash, actor, ct)) { await tx.CommitAsync(ct); return; }
        if (input.FrequencyId is { } frequency)
            Require(await db.MaintenanceFrequencies.AnyAsync(x => x.Id == frequency && x.IsActive, ct), "Seleccione una frecuencia activa.", "frequency");
        if (input.TemplateId is { } template)
            Require(await db.MaintenanceTemplates.AnyAsync(x => x.Id == template && x.IsActive, ct), "Seleccione una plantilla activa.", "template");
        if (command.CategoryId is { } category)
            Require(await db.Categories.AnyAsync(x => x.Id == category, ct), "La categoría no existe.");
        else Require(await db.Equipment.AnyAsync(x => x.Id == command.EquipmentId, ct), "El activo no existe.");
        var policy = command.CategoryId is { } c
            ? await db.MaintenancePolicies.SingleOrDefaultAsync(x => x.CategoryId == c, ct)
            : await db.MaintenancePolicies.SingleOrDefaultAsync(x => x.EquipmentId == command.EquipmentId, ct);
        object? before = null;
        if (policy is null)
        {
            Require(command.ExpectedRevision == 0, "La configuración cambió en otra sesión. Actualice antes de guardar.");
            policy = new MaintenancePolicy { Id = Guid.NewGuid(), CategoryId = command.CategoryId, EquipmentId = command.EquipmentId };
            db.MaintenancePolicies.Add(policy);
        }
        else
        {
            Require(policy.Revision == command.ExpectedRevision, "La configuración cambió en otra sesión. Actualice antes de guardar.");
            before = Input(policy);
            policy.Revision++;
        }
        policy.Mode = input.Mode; policy.FrequencyId = input.FrequencyId; policy.CustomIntervalValue = input.CustomIntervalValue;
        policy.CustomIntervalUnit = input.CustomIntervalUnit; policy.Basis = input.Basis; policy.TemplateId = input.TemplateId;
        policy.UpdatedAtUtc = DateTimeOffset.UtcNow; policy.UpdatedById = actor.Id; policy.UpdatedByName = actor.Name;
        db.Operations.Add(Audit(command.RequestId, hash, actor, "MaintenancePolicy", policy.Id, "PolicyChanged", before, input, command.EquipmentId));
        await Save(db, ct);
        await tx.CommitAsync(ct);
    }
}
