using System.Globalization;

namespace InventarioCPR.Application.Categories;

/// <summary>Filter: all categories, a whole main category or one subcategory. Leaf: where an asset goes.</summary>
public enum CategoryPickerMode { Filter, Leaf }

public sealed record CategoryPickerNode(CategoryItem Item, IReadOnlyList<CategoryItem> Children);

/// <summary>
/// What the category picker shows. Leaf mode never offers a main category that only groups subcategories,
/// nor an inactive category, except the one already assigned so existing assets keep their classification.
/// </summary>
public static class CategoryPickerTree
{
    private static readonly CompareInfo Compare = CultureInfo.GetCultureInfo("es-ES").CompareInfo;

    /// <summary>Case and accent insensitive: «categoria» finds «Categoría».</summary>
    public static bool Matches(string text, string? query) =>
        string.IsNullOrWhiteSpace(query) ||
        Compare.IndexOf(text, query.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    public static bool Visible(CategoryItem item, CategoryPickerMode mode, string? current) =>
        mode == CategoryPickerMode.Filter || item.Available || item.Id.ToString() == current;

    public static IReadOnlyList<CategoryPickerNode> Build(IReadOnlyList<CategoryItem> items, CategoryPickerMode mode,
        string? current, string? query)
    {
        var result = new List<CategoryPickerNode>();
        foreach (var main in items.Where(c => c.ParentId is null))
        {
            var children = items.Where(c => c.ParentId == main.Id && Visible(c, mode, current)).ToList();
            if (main.IsGroup)
            {
                // A main category with subcategories never receives assets: with nothing to choose it is not offered.
                if (mode == CategoryPickerMode.Leaf && children.Count == 0) continue;
                if (mode == CategoryPickerMode.Filter && !Visible(main, mode, current)) continue;
                var shown = Matches(main.Name, query) ? children : children.Where(c => Matches(c.Name, query)).ToList();
                if (shown.Count == 0 && !Matches(main.Name, query)) continue;
                result.Add(new(main, shown));
            }
            else if (Visible(main, mode, current) && Matches(main.Name, query))
                result.Add(new(main, []));
        }
        return result;
    }

    /// <summary>Text of the closed picker; null shows the placeholder.</summary>
    public static string? Display(IReadOnlyList<CategoryItem> items, CategoryPickerMode mode, string? value)
    {
        if (string.IsNullOrEmpty(value)) return mode == CategoryPickerMode.Filter ? "Todas las categorías" : null;
        var item = items.FirstOrDefault(c => c.Id.ToString() == value);
        if (item is null) return null;
        var text = mode == CategoryPickerMode.Filter && item.IsGroup ? $"Todo en {item.Name}" : item.Path;
        return item.Available ? text : $"{text} (inactiva)";
    }
}
