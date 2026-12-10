using System.Text.Json;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

/// <summary>
/// Classification of records older than the stored snapshot. It only replays the saved category movements (name and main category,
/// before and after each change). When those movements do not explain the current catalog, it says so instead of guessing.
/// </summary>
internal sealed class ClassificationHistory
{
    internal const string Unknown = "Clasificación anterior no registrada";
    private sealed record State(string Name, Guid? ParentId);
    private sealed record Change(DateTimeOffset AtUtc, State? Before, State After);
    private readonly Dictionary<Guid, State> current = [];
    private ILookup<Guid, Change> changes = Enumerable.Empty<(Guid Id, Change Change)>().ToLookup(x => x.Id, x => x.Change);

    internal static async Task<ClassificationHistory> LoadAsync(InventoryDbContext db, IEnumerable<EquipmentCategory> categories, CancellationToken ct)
    {
        var result = new ClassificationHistory();
        var pending = categories.Select(x => x.Id).ToHashSet();
        var all = new List<(Guid Id, Change Change)>();
        while (pending.Count > 0) // The category first, then every main category it has ever had.
        {
            var ids = pending.ToArray(); pending.Clear();
            foreach (var c in await db.Categories.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Name, x.ParentId }).ToListAsync(ct))
                result.current[c.Id] = new(c.Name, c.ParentId);
            var operations = await db.Operations.AsNoTracking().Where(x => x.EntityType == "Category" && x.Action == "CategorySave" && ids.Contains(x.EntityId))
                .OrderBy(x => x.RecordedAtUtc).Select(x => new { x.EntityId, x.RecordedAtUtc, x.BeforeJson, x.AfterJson }).ToListAsync(ct);
            all.AddRange(operations.Select(x => (x.EntityId, new Change(x.RecordedAtUtc, Read(x.BeforeJson), Read(x.AfterJson)!))));
            var mains = all.SelectMany(x => new[] { x.Change.Before?.ParentId, x.Change.After.ParentId }).Concat(result.current.Values.Select(x => x.ParentId));
            foreach (var id in mains.OfType<Guid>().Where(id => !result.current.ContainsKey(id))) pending.Add(id);
        }
        result.changes = all.ToLookup(x => x.Id, x => x.Change);
        return result;
    }

    internal string At(EquipmentCategory category, DateTimeOffset moment)
    {
        if (StateAt(category.Id, moment) is not { } own) return Unknown;
        if (own.ParentId is not { } main) return own.Name;
        return StateAt(main, moment) is { } parent ? CategoryPath.Of(parent.Name, own.Name) : Unknown;
    }

    private State? StateAt(Guid id, DateTimeOffset moment)
    {
        if (!current.TryGetValue(id, out var now)) return null;
        var moves = changes[id].ToList();
        if (moves.Count == 0) return now; // Never changed since movements are recorded.
        for (var i = 1; i < moves.Count; i++) if (moves[i].Before != moves[i - 1].After) return null;
        if (moves[^1].After != now) return null; // Changed outside the application.
        return moves.LastOrDefault(x => x.AtUtc <= moment)?.After ?? moves[0].Before;
    }

    // Movements saved before subcategories existed have no ParentId: there was no main category to record.
    private static State? Read(string? json)
    {
        if (json is null) return null;
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        return new(root.GetProperty("Name").GetString()!, root.TryGetProperty("ParentId", out var parent) && parent.ValueKind == JsonValueKind.String ? parent.GetGuid() : null);
    }
}
