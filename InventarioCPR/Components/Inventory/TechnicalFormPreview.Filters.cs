using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Globalization;

namespace InventarioCPR.Components.Inventory;

public partial class TechnicalFormPreview
{
    private sealed class PropertyFilter(InventoryField field)
    {
        public InventoryField Field { get; } = field;
        public string Value { get; set; } = "";
        public bool Minimum { get; set; }
        public bool Active => !string.IsNullOrWhiteSpace(Value);
        public string Summary => $"{Field.Label} · {(Minimum ? "desde " : "")}{Field.Options.FirstOrDefault(o => o.Key == Value)?.Label ?? Value} {Field.Unit}".Trim();
        public bool Valid => !Field.Numeric || !Active ||
            (decimal.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) &&
             !(n < Field.Min || n > Field.Max) && (Field.Kind != TechnicalValueKind.Integer || decimal.IsInteger(n)));
    }

    private List<PropertyFilter> properties = [];
    private string serialFilter = "";
    private string? filterNotice;
    private int hiddenMatches;
    private int schemaRequest;
    private CategoryItem? FilterCategory => categoryOptions.FirstOrDefault(c => c.Id.ToString() == categoryFilter);
    private List<FieldCriterion> Criteria()
    {
        var result = properties.Where(p => p.Active && p.Valid)
            .Select(p => new FieldCriterion(p.Field.Key,p.Value,p.Minimum,p.Field.Numeric,p.Field.Choice)).ToList();
        if (serialFilter.Length > 0) result.Add(new("serialState",serialFilter));
        return result;
    }

    private async Task ChooseCategory(string value)
    {
        var sequence = ++schemaRequest;
        searchDelay?.Cancel();
        listQuery?.Cancel();
        ++listSequence;
        var selected = categoryOptions.FirstOrDefault(c => c.Id.ToString() == value);
        IReadOnlyList<InventoryField> fields = [];
        try
        {
            if (selected is { IsGroup: false })
                fields = InventoryField.For(await CategoryCatalog.SchemaAsync(selected.Id));
        }
        catch
        {
            if (sequence == schemaRequest) { loading = false; error = "No se pudo cargar la ficha. Vuelva a elegir la categoría."; }
            return;
        }
        if (sequence != schemaRequest) return;
        var next = fields.Select(f => new PropertyFilter(f)).ToList();
        var removed = new List<string>();
        foreach (var old in properties.Where(p => p.Active))
        {
            var target = next.FirstOrDefault(p => p.Field.Compatible(old.Field));
            if (target is not null)
            {
                target.Value = old.Value;
                target.Minimum = old.Minimum;
                if (target.Valid) continue;
                target.Value = "";
            }
            removed.Add(old.Field.Label);
        }
        filterNotice = removed.Count == 0 ? null : $"Se quitaron filtros incompatibles · {string.Join(", ",removed)}.";
        properties = next;
        categoryFilter = value;
        await ApplyFiltersAsync();
    }

    private void ResetProperties()
    {
        ++schemaRequest;
        properties.Clear();
        serialFilter = "";
        filterNotice = null;
    }

    private async Task RevealAll()
    {
        var query = search;
        ResetFilters();
        search = query;
        await ApplyFiltersAsync();
    }

    private sealed record Chip(string Text, Action Clear);
    private IEnumerable<Chip> Chips()
    {
        if (ownerCompanyFilter != "") yield return new("Propietaria · " + (companyOptions.FirstOrDefault(x=>x.Id.ToString()==ownerCompanyFilter)?.Name ?? "Sin registrar"), () => ownerCompanyFilter="");
        if (usingCompanyFilter != "") yield return new("Usuaria · " + (companyOptions.FirstOrDefault(x=>x.Id.ToString()==usingCompanyFilter)?.Name ?? "Sin registrar"), () => usingCompanyFilter="");
        if (areaFilter != null) yield return new("Área · " + areaOptions.FirstOrDefault(x=>x.Id==areaFilter)?.Name, () => areaFilter=null);
        if (workerFilter != null) yield return new("Responsable · " + workerOptions.FirstOrDefault(x=>x.Id==workerFilter)?.Name, () => workerFilter=null);
        if (conditionFilter != "") yield return new(conditionOptions.FirstOrDefault(x=>x.Value==conditionFilter)?.Label ??
            (conditionFilter switch { "physical"=>"Con condición física","operational"=>"Con condición operativa",_=>"Sin inspección" }), () => conditionFilter="");
        if (serialFilter != "") yield return new("Serie · " + serialFilter, () => serialFilter="");
        if (availabilityFilter != null || freeFunctional)
            yield return new(freeFunctional ? "Libres y funcionales" : availabilityFilter == Application.Assignments.EquipmentAvailability.Free ? "Libre" : "Ocupado", () => { availabilityFilter=null;freeFunctional=false; });
        foreach (var field in properties.Where(x => x.Active)) yield return new(field.Summary, () => field.Value="");
    }

    private async Task RemoveChip(Chip chip) { chip.Clear(); await ApplyFiltersAsync(); }

    [CascadingParameter] private Task<AuthenticationState>? Authentication { get; set; }
    private string? userKey;
    private string view = "desktop";
    private bool viewKnown;
    private readonly SemaphoreSlim columnOperations = new(1, 1);
    private (Guid Category, string View) ColumnScope => (Guid.TryParse(categoryFilter, out var id) ? id : Guid.Empty, view);
    private (Guid Category, string View)? requestedScope, loadedScope;
    private string? columnError;
    private int columnRequest;
    private int columnSave;
    private bool ColumnsReady => viewKnown && loadedScope == ColumnScope;
    private HashSet<string> visible = DefaultColumns("desktop");
    private static HashSet<string> DefaultColumns(string mode) => mode switch
    {
        "cards" => ["owner","user","area","worker","condition","availability"],
        "tablet" => ["owner","availability"],
        _ => ["owner","condition","availability"]
    };

    private Dictionary<string,string> AvailableColumns()
    {
        var result = new Dictionary<string,string>
        {
            ["owner"]="Empresa propietaria", ["user"]="Empresa usuaria", ["categoryPath"]="Categoría",
            ["area"]="Área", ["worker"]="Responsable", ["condition"]="Condición", ["availability"]="Disponibilidad",
            ["Brand"]="Marca", ["Model"]="Modelo", ["serialState"]="Estado de serie",
            ["physical"]="Condición física", ["operational"]="Condición operativa"
        };
        foreach (var p in properties) result.TryAdd(p.Field.Key,p.Field.Title);
        if (view == "cards") result.Remove("categoryPath");
        return result;
    }

    private Dictionary<string,string> Columns => AvailableColumns().Where(c => visible.Contains(c.Key)).ToDictionary();
    private static string ColumnValue(EquipmentRow row, string key) => key switch
    {
        "categoryPath" => row.CategoryPath,
        "worker" => row.Responsible ?? "Sin asignar",
        "area" => row.Area ?? "Sin área",
        _ => row.Fields.GetValueOrDefault(key) ?? "Sin registrar"
    };

    private async Task LoadColumns()
    {
        if (!viewKnown || uiModule == null || requestedScope == ColumnScope) return;
        var scope = ColumnScope;
        var request = ++columnRequest;
        requestedScope = scope;
        loadedScope = null;
        columnError = null;
        columnDraft = null;
        visible = DefaultColumns(view);
        var legacyKey = $"inventory.columns.v1:{userKey}:{categoryFilter}:{view}";
        await columnOperations.WaitAsync();
        try
        {
            if (request != columnRequest || scope != ColumnScope) return;
            if (userKey != null)
            {
                var stored = await Inventory.ReadColumnsAsync(scope.Category, scope.View);
                if (stored == null && request == columnRequest && scope == ColumnScope)
                {
                    var available = AvailableColumns();
                    string[]? legacy = null;
                    try { legacy = await uiModule.InvokeAsync<string[]?>("readLegacyColumns", legacyKey); }
                    catch (JSException) { /* Browser storage is optional. */ }
                    if (legacy != null)
                        stored = await Inventory.SaveColumnsAsync(scope.Category, scope.View,
                            legacy.Where(available.ContainsKey).ToArray(), importOnly: true);
                }
                if (request != columnRequest || scope != ColumnScope) return;
                if (stored != null) visible = stored.ToHashSet();
            }
            loadedScope = scope;
        }
        catch (Exception)
        {
            if (request == columnRequest) columnError = "No se pudieron cargar sus columnas. Se muestran las predeterminadas.";
        }
        finally { columnOperations.Release(); }
        await InvokeAsync(StateHasChanged);
    }

    private Task RetryColumns()
    {
        if (ColumnsReady) return SaveColumns();
        requestedScope = null;
        return LoadColumns();
    }

    // The panel edits a draft; the table changes and the account saves only on «Aplicar».
    private HashSet<string>? columnDraft;
    private bool ColumnChecked(string key) => (columnDraft ?? visible).Contains(key);
    private void OpenColumns() => columnDraft = null;
    private void DraftColumn(string key, bool show)
    {
        if (!ColumnsReady || !AvailableColumns().ContainsKey(key)) return;
        columnDraft ??= [.. visible];
        if (show) columnDraft.Add(key); else columnDraft.Remove(key);
    }
    private Task ApplyColumns()
    {
        var draft = columnDraft;
        columnDraft = null;
        if (draft == null || !ColumnsReady || draft.SetEquals(visible)) return Task.CompletedTask;
        visible = AvailableColumns().Keys.Where(draft.Contains).ToHashSet();
        return SaveColumns();
    }

    private async Task SaveColumns()
    {
        if (userKey == null) return;
        var scope = ColumnScope;
        var request = columnRequest;
        var save = ++columnSave;
        var selection = AvailableColumns().Keys.Where(visible.Contains).ToArray();
        columnError = null;
        // Blazor can process further clicks while a previous write awaits PostgreSQL.
        await columnOperations.WaitAsync();
        try { await Inventory.SaveColumnsAsync(scope.Category, scope.View, selection); }
        catch (Exception)
        {
            if (request == columnRequest && save == columnSave)
                columnError = "No se guardaron los cambios de columnas en su cuenta.";
        }
        finally { columnOperations.Release(); }
    }
}
