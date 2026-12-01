using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService
{
    // Called under the category/library transaction lock. Names can change; stored keys cannot.
    private static string AvailableKey(string label, IEnumerable<string> occupied)
    {
        var used = occupied.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ascii = string.Concat(label.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
        var stem = Regex.Replace(ascii.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        if (stem.Length == 0 || !char.IsAsciiLetter(stem[0])) stem = "campo_" + stem;
        stem = stem[..Math.Min(stem.Length, 24)];
        for (var i = 1; ; i++)
        {
            var candidate = i == 1 ? stem : stem + "_" + i;
            if (!used.Contains(candidate)) return candidate;
        }
    }

    private static void AssignKeys(FormSpecification spec, IReadOnlyList<CategoryAttributeDefinition> fields)
    {
        if (string.IsNullOrWhiteSpace(spec.Key)) spec.Key = AvailableKey(spec.Label, fields.Select(f => f.Key).Concat(Reserved));
        var old = fields.FirstOrDefault(f => f.Key == spec.Key);
        AssignOptions(spec, old?.Options.Select(o => o.Key) ?? []);
        var occupied = fields.Where(f => f.GroupKey == spec.Key).Select(f => f.Key[(spec.Key.Length + 2)..]).ToList();
        foreach (var child in spec.Children)
        {
            if (string.IsNullOrWhiteSpace(child.Key)) child.Key = AvailableKey(child.Label, occupied);
            occupied.Add(child.Key);
            var previous = fields.FirstOrDefault(f => f.Key == spec.Key + "__" + child.Key);
            AssignOptions(child, previous?.Options.Select(o => o.Key) ?? []);
        }
    }

    private static void AssignOptions(FormSpecification spec, IEnumerable<string> historical)
    {
        spec.Options=spec.Options.Where(o=>!string.IsNullOrWhiteSpace(o.Key)||!string.IsNullOrWhiteSpace(o.Label)).ToList();
        var occupied = historical.Concat(spec.Options.Where(o => !string.IsNullOrWhiteSpace(o.Key)).Select(o => o.Key)).ToList();
        for (var i = 0; i < spec.Options.Count; i++)
        {
            var option = spec.Options[i];
            if (string.IsNullOrWhiteSpace(option.Key))
            {
                var key = AvailableKey(option.Label, occupied);
                spec.Options[i] = option with { Key = key };
                occupied.Add(key);
            }
        }
    }

    private static List<CategoryAttributeDefinition> LibraryFields(FormSpecification previous)
    {
        CategoryAttributeDefinition Field(FormSpecification s,string key,string? group)=>new(){Key=key,GroupKey=group,Options=s.Options.Select(o=>new CategoryAttributeOption{Key=o.Key}).ToList()};
        return [Field(previous,previous.Key,null),..previous.Children.Select(c=>Field(c,previous.Key+"__"+c.Key,previous.Key))];
    }
}
