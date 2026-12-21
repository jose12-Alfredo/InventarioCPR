using System.Globalization;
using System.Text;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Assignments;

public enum PeopleFilter { All, WithAssets, InactiveWithAssets }

/// <summary>A person with the number of assets they have now. <see cref="Ambiguous"/>: nothing registered tells them apart from a namesake.</summary>
public sealed record PersonRow(Guid Id, string Name, string? Area, string? PersonnelCode, bool IsActive, bool CanReceive, int Assets, bool Ambiguous);

/// <summary>People that match the search. The three counts do not depend on the chosen filter.</summary>
public sealed record PeoplePage(IReadOnlyList<PersonRow> Rows, int Total, int All, int WithAssets, int InactiveWithAssets);

/// <summary>Directory search: every typed word must appear, whatever its order, accents or capital letters.</summary>
public static class DirectorySearch
{
    public static string Fold(string? text) => string.Concat((text ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

    public static bool Matches(string? search, params string?[] fields)
    {
        var words = Fold(search).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return true;
        var texts = fields.Select(Fold).ToArray();
        return words.All(word => texts.Any(text => text.Contains(word, StringComparison.Ordinal)));
    }
}

public sealed partial class AssignmentService
{
    /// <summary>People, inactive ones included, with how many definitive assets each one has now.</summary>
    public async Task<PeoplePage> PeopleAsync(string? search, PeopleFilter filter, int take, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        // Same reason as SimilarEntriesAsync: accents and capitals follow the same rules on every PostgreSQL. Only light directory data is read.
        var people = (await db.StaffMembers.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Name, Area = x.Area == null ? null : x.Area.Name, x.PersonnelCode, x.IsActive, x.CanReceiveEquipment,
                Assets = db.Custodies.Count(c => c.WorkerId == x.Id && c.EndedAtUtc == null && c.Equipment.RegistrationState == EquipmentRegistrationState.Definitive) })
            .ToListAsync(ct));
        var repeated = people.GroupBy(x => (DirectorySearch.Fold(x.Name), x.Area, x.PersonnelCode)).Where(x => x.Count() > 1).SelectMany(x => x).Select(x => x.Id).ToHashSet();
        var found = people.Where(x => DirectorySearch.Matches(search, x.Name, x.Area, x.PersonnelCode))
            .Select(x => new PersonRow(x.Id, x.Name, x.Area, x.PersonnelCode, x.IsActive, x.CanReceiveEquipment, x.Assets, repeated.Contains(x.Id))).ToList();
        var having = found.Where(x => x.Assets > 0).ToList();
        var pending = having.Where(x => !x.IsActive).ToList();
        var rows = filter switch { PeopleFilter.WithAssets => having, PeopleFilter.InactiveWithAssets => pending, _ => found };
        return new(rows.Take(Math.Max(1, take)).ToList(), rows.Count, found.Count, having.Count, pending.Count);
    }
}
