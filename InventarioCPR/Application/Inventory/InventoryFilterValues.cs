using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventarioCPR.Application.Inventory;

/// <summary>A value already recorded for a filterable property, with how many assets carry it.</summary>
public sealed record FilterValue(string Value, int Count);

public sealed partial class InventoryService
{
    public const int FilterValueLimit = 200;

    // Same cells the filters match against, so choosing a suggestion always finds its assets.
    private const string FilterValues = """
        SELECT c.val AS "Value", count(DISTINCT c.id)::int AS "Count"
        FROM cells c
        JOIN equipment e ON e."Id"=c.id
        JOIN equipment_categories k ON k."Id"=e."CategoryId"
        WHERE c.key=@key AND (e."CategoryId"=@category OR k."ParentId"=@category)
          AND e."RegistrationState"=@state AND nullif(trim(c.val),'') IS NOT NULL
        GROUP BY c.val
        """;

    /// <summary>
    /// Values of one filterable property within a category (and its subcategories), most frequent first.
    /// Spellings that differ only in case or surrounding spaces are one value, shown as the most used spelling.
    /// </summary>
    public async Task<IReadOnlyList<FilterValue>> FilterValuesAsync(Guid category, string key, bool drafts,
        CancellationToken cancellationToken = default)
    {
        await access.EnsureReadAsync();
        if (string.IsNullOrWhiteSpace(key) || key.Length > 120) throw new InventoryValidationException("Filtro inválido.");
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var state = (drafts ? EquipmentRegistrationState.Draft : EquipmentRegistrationState.Definitive).ToString();
        var rows = await db.Database.SqlQueryRaw<FilterValue>(Cells + FilterValues,
                new NpgsqlParameter("all", true), new NpgsqlParameter("ids", Array.Empty<Guid>()),
                new NpgsqlParameter("key", key), new NpgsqlParameter("category", category), new NpgsqlParameter("state", state))
            .ToListAsync(cancellationToken);
        return rows
            .GroupBy(x => x.Value.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new FilterValue(g.OrderByDescending(x => x.Count).ThenBy(x => x.Value, StringComparer.Ordinal).First().Value.Trim(), g.Sum(x => x.Count)))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Value, StringComparer.CurrentCultureIgnoreCase)
            .Take(FilterValueLimit)
            .ToList();
    }
}
