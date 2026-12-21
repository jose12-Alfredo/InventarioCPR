using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Maintenance;

/// <summary>
/// The single place that decides which assets may receive maintenance. Today only definitive assets qualify (free or occupied);
/// drafts never do. When the decommission module exists, its «Dado de baja» state must be added here and only here.
/// </summary>
public static class MaintenanceEligibility
{
    public const string DraftMessage = "Solo los activos definitivos reciben mantenimientos; finalice primero el registro del borrador.";

    public static IQueryable<Equipment> Eligible(IQueryable<Equipment> equipment) =>
        equipment.Where(x => x.RegistrationState == EquipmentRegistrationState.Definitive);

    public static string? Reason(EquipmentRegistrationState state) =>
        state == EquipmentRegistrationState.Definitive ? null : DraftMessage;

    public static async Task<Equipment> RequireAsync(InventoryDbContext db, Guid equipmentId, CancellationToken ct)
    {
        // Shared row lock: the asset cannot disappear or change its registration state while the maintenance is written.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM equipment WHERE \"Id\"={equipmentId} FOR SHARE", ct);
        var equipment = await db.Equipment.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == equipmentId, ct)
            ?? throw new InventoryValidationException("El activo no existe.", "equipment");
        if (Reason(equipment.RegistrationState) is { } reason) throw new InventoryValidationException(reason, "equipment");
        return equipment;
    }
}

/// <summary>Resolves inherited preventive policies: asset → its category → the main category. Each field inherits on its own.</summary>
public sealed class MaintenancePolicyResolver
{
    private readonly Dictionary<Guid, MaintenancePolicy> byCategory;
    private readonly Dictionary<Guid, MaintenancePolicy> byAsset;
    private readonly Dictionary<Guid, (string Name, Guid? Parent)> categories;
    private readonly Dictionary<Guid, MaintenanceFrequency> frequencies;
    private readonly Dictionary<Guid, string> templates;

    private MaintenancePolicyResolver(IEnumerable<MaintenancePolicy> policies, Dictionary<Guid, (string, Guid?)> categories,
        Dictionary<Guid, MaintenanceFrequency> frequencies, Dictionary<Guid, string> templates)
    {
        var list = policies.ToList();
        byCategory = list.Where(x => x.CategoryId is not null).ToDictionary(x => x.CategoryId!.Value);
        byAsset = list.Where(x => x.EquipmentId is not null).ToDictionary(x => x.EquipmentId!.Value);
        this.categories = categories;
        this.frequencies = frequencies;
        this.templates = templates;
    }

    /// <summary>Loads category policies and, optionally, only the asset policies needed.</summary>
    public static async Task<MaintenancePolicyResolver> LoadAsync(InventoryDbContext db, IReadOnlyCollection<Guid>? assets, CancellationToken ct)
    {
        var query = db.MaintenancePolicies.AsNoTracking().Where(x => x.CategoryId != null);
        var policies = await query.ToListAsync(ct);
        if (assets is null) policies.AddRange(await db.MaintenancePolicies.AsNoTracking().Where(x => x.EquipmentId != null).ToListAsync(ct));
        else if (assets.Count > 0)
            foreach (var chunk in assets.Chunk(2000))
                policies.AddRange(await db.MaintenancePolicies.AsNoTracking().Where(x => x.EquipmentId != null && chunk.Contains(x.EquipmentId!.Value)).ToListAsync(ct));
        var categories = await db.Categories.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Name, x.ParentId), ct);
        var frequencies = await db.MaintenanceFrequencies.AsNoTracking().ToDictionaryAsync(x => x.Id, ct);
        var templates = await db.MaintenanceTemplates.AsNoTracking().Where(x => x.IsActive).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        return new MaintenancePolicyResolver(policies, categories, frequencies, templates);
    }

    public EffectivePolicy ForCategory(Guid categoryId) => Resolve(null, categoryId);
    public EffectivePolicy ForAsset(Guid equipmentId, Guid categoryId) => Resolve(equipmentId, categoryId);

    private EffectivePolicy Resolve(Guid? equipmentId, Guid categoryId)
    {
        var chain = new List<(MaintenancePolicy Policy, string Source)>();
        if (equipmentId is { } asset && byAsset.TryGetValue(asset, out var own)) chain.Add((own, "Propia del activo"));
        Guid? current = categoryId;
        var level = 0;
        while (current is { } id && level++ < 3 && categories.TryGetValue(id, out var category))
        {
            if (byCategory.TryGetValue(id, out var policy)) chain.Add((policy, "Categoría " + category.Name));
            current = category.Parent;
        }

        MaintenanceFrequencyMode mode = MaintenanceFrequencyMode.Inherit;
        int? value = null; MaintenanceIntervalUnit? unit = null; string? frequencyName = null; string source = "Sin configurar";
        foreach (var (policy, label) in chain)
        {
            if (policy.Mode == MaintenanceFrequencyMode.Inherit) continue;
            mode = policy.Mode;
            source = label;
            if (policy.Mode == MaintenanceFrequencyMode.Periodic)
            {
                if (policy.FrequencyId is { } frequencyId && frequencies.TryGetValue(frequencyId, out var frequency))
                {
                    value = frequency.IntervalValue; unit = frequency.Unit; frequencyName = frequency.Name;
                }
                else { value = policy.CustomIntervalValue; unit = policy.CustomIntervalUnit; frequencyName = "Personalizada"; }
            }
            break;
        }
        var basis = chain.Select(x => x.Policy.Basis).FirstOrDefault(x => x is not null) ?? MaintenanceScheduleBasis.ExecutionDate;
        var template = chain.Select(x => x.Policy.TemplateId).FirstOrDefault(x => x is not null && templates.ContainsKey(x.Value));
        return new EffectivePolicy(mode, value, unit, frequencyName, basis, template, template is { } t ? templates[t] : null, source);
    }
}
