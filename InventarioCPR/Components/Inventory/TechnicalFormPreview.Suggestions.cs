using InventarioCPR.Application.Inventory;

namespace InventarioCPR.Components.Inventory;

public partial class TechnicalFormPreview
{
    // Recorded values of one property, in the chosen category and the list being shown (definitive or drafts).
    private Func<Task<IReadOnlyList<FilterValue>>> ValuesOf(InventoryField field) => () =>
        Guid.TryParse(categoryFilter, out var category)
            ? Inventory.FilterValuesAsync(category, field.Key, showDrafts)
            : Task.FromResult<IReadOnlyList<FilterValue>>([]);

    // Numbers accept a decimal comma, as typed on Spanish keyboards.
    private static string FilterText(InventoryField field, string value) =>
        field.Numeric ? value.Trim().Replace(',', '.') : value;

    private Task TypedFilter(PropertyFilter prop, string value)
    {
        prop.Value = FilterText(prop.Field, value);
        return prop.Field.Numeric ? Task.CompletedTask : DebouncedRefreshAsync();
    }

    private Task CommittedFilter(PropertyFilter prop, string value)
    {
        prop.Value = FilterText(prop.Field, value);
        return ApplyFiltersAsync();
    }
}
