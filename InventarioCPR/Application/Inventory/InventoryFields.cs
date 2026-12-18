using InventarioCPR.Application.Categories;
using InventarioCPR.Infrastructure.Persistence.Models;
using System.Globalization;

namespace InventarioCPR.Application.Inventory;

public sealed record FieldCriterion(string Key, string Value, bool Minimum = false, bool Numeric = false, bool Choice = false);

public sealed record InventoryField(string Key, string Identity, string Label, TechnicalValueKind Kind,
    string? Unit, decimal? Min, decimal? Max, IReadOnlyList<OptionEdit> Options)
{
    public bool Numeric => Kind is TechnicalValueKind.Number or TechnicalValueKind.Integer;
    public bool Choice => Kind is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect;
    public string Title => string.IsNullOrWhiteSpace(Unit) ? Label : $"{Label} ({Unit})";
    public bool Compatible(InventoryField other) => Identity == other.Identity && Kind == other.Kind &&
        Unit == other.Unit && Options.OrderBy(o => o.Key).SequenceEqual(other.Options.OrderBy(o => o.Key));

    public static IReadOnlyList<InventoryField> For(CharacteristicSchema schema)
    {
        var result = new List<InventoryField>();
        foreach (var d in schema.Fields.Where(f => f.IsActive && f.ControlKind is not (FormKinds.Group or FormKinds.Serial)))
        {
            var custom = d.ControlKind == FormKinds.Simple;
            var group = schema.Fields.FirstOrDefault(g => g.Key == d.GroupKey);
            if (group is { IsActive: false }) continue;
            // Own/imported keys are local to a form. Only a library identity or a built-in crosses forms.
            var library = d.LibraryId ?? group?.LibraryId;
            var identity = !custom ? d.ControlKind : library is Guid id
                ? $"lib:{id}:{(group is null ? "" : d.Key)}" : $"{d.CategoryId}:{d.Key}";
            var kind = d.ControlKind switch
            {
                FormKinds.Ram => TechnicalValueKind.Number,
                FormKinds.Simple => d.ValueKind,
                _ => TechnicalValueKind.Text
            };
            var options = d.Options.Where(o => o.IsActive).OrderBy(o => o.SortOrder)
                .Select(o => new OptionEdit(o.Key, o.Label)).ToArray();
            result.Add(new(custom ? "field:" + d.Key : d.ControlKind, identity,
                group is null ? d.Label : $"{group.Label} · {d.Label}", kind,
                d.ControlKind == FormKinds.Ram ? "GB" : d.Unit, d.Minimum, d.Maximum, options));
        }
        return result;
    }
}

public static class AssetSerial
{
    public static string State(string? serial, string status) => status switch
    {
        "not-applicable" or "NotApplicable" => "Sin serie",
        "illegible" or "Illegible" => "Ilegible",
        "pending" or "PendingVerification" => "Pendiente",
        _ => string.IsNullOrWhiteSpace(serial) ? "Pendiente" : "Registrado"
    };

    public static string Display(string? serial, string status) => string.IsNullOrWhiteSpace(serial)
        ? State(serial, status) : State(serial, status) == "Pendiente" ? $"{serial} · Pendiente" : serial;

    public static bool IsCandidate(string label) =>
        CategoryPickerTree.Matches(label, "serie") || CategoryPickerTree.Matches(label, "serial") ||
        label.Trim().ToLowerInvariant() is "s/n" or "sn";
}
