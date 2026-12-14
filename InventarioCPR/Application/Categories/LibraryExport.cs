using System.Text.Json;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

public sealed record LibraryExportCandidate(string Key, FormSpecification Specification, ImportStatus Status, string? Note, Guid? ExistingLibraryId);
public sealed record LibraryExportPreview(Guid SourceId, string SourcePath, int SourceRevision, IReadOnlyList<LibraryExportCandidate> Items);
public sealed record LibraryExportResult(int Created, int Existing, bool Replayed = false);

public sealed partial class CategoryService
{
    public async Task<LibraryExportPreview> LibraryExportPreviewAsync(Guid source, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var category = await db.Categories.AsNoTracking().Include(c => c.Parent).SingleOrDefaultAsync(c => c.Id == source, ct)
            ?? throw new InventoryValidationException("La categoría de origen no existe.");
        var fields = await Fields(db, source, ct);
        var library = await ExportLibrary(db, ct);
        var items = fields.Where(f => f.GroupKey is null).Select(f => ExportCandidate(f.Key, ToSpec(f, fields), library)).ToList();
        await tx.CommitAsync(ct);
        return new(source, CategoryPath.Of(category.Parent?.Name, category.Name), category.Revision, items);
    }

    /// <summary>Copies definitions only, under the same lock/writer used by the library editor. Source rows never change.</summary>
    public async Task<LibraryExportResult> ExportToLibraryAsync(Guid request, Guid source, int expectedRevision, IReadOnlyList<string> keys, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        Require(keys.Count is > 0 and <= 100 && keys.Distinct().Count() == keys.Count, "Elija entre 1 y 100 características distintas.");
        var command = Json(new { request, source, expectedRevision, keys });
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Receipt(db, request, command, actor, ct)) return new(0, 0, true);
        var category = await LockCategory(db, source, ct);
        Require(category.Revision == expectedRevision, "La ficha de origen cambió. Vuelva a revisar las características antes de guardarlas en biblioteca.");
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7721002)", ct);
        var fields = await Fields(db, source, ct);
        var library = await ExportLibrary(db, ct);
        var created = new List<object>(); var existing = 0;
        foreach (var key in keys)
        {
            var field = fields.SingleOrDefault(f => f.Key == key && f.GroupKey is null)
                ?? throw new InventoryValidationException("Una característica elegida ya no existe o es parte de un grupo. Vuelva a revisar la ficha.");
            var spec = ToSpec(field, fields);
            var candidate = ExportCandidate(key, spec, library);
            Require(candidate.Status != ImportStatus.Conflict, $"«{spec.Label}»: {candidate.Note} No se guardó ninguna característica de esta selección.");
            if (candidate.Status == ImportStatus.Existing) { existing++; continue; }
            var identity = Guid.NewGuid();
            await SaveLibraryCore(db, new(request, identity, 0, "", spec.Label, spec, true), actor, ct);
            // Also classify against this transaction's earlier additions: a batch cannot create duplicates of itself.
            library.Add(new(identity, spec.Label, spec, true));
            created.Add(new { SourceKey = key, IdentityId = identity, Revision = 1, Name = spec.Label });
        }
        Audit(db, request, command, actor, "Category", source, "LibraryExport", null, new { Source = source, SourceRevision = expectedRevision, Created = created, Existing = existing });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(created.Count, existing);
    }

    private sealed record ExportLibraryEntry(Guid Id, string Name, FormSpecification Specification, bool Active);
    private static async Task<List<ExportLibraryEntry>> ExportLibrary(InventoryDbContext db, CancellationToken ct)
    {
        var rows = await db.CharacteristicLibrary.AsNoTracking()
            .Where(l => !db.CharacteristicLibrary.Any(n => n.IdentityId == l.IdentityId && n.Revision > l.Revision)).ToListAsync(ct);
        return rows.Select(l => new ExportLibraryEntry(l.IdentityId, l.Name, JsonSerializer.Deserialize<FormSpecification>(l.SpecificationJson)!, l.IsActive)).ToList();
    }

    private static LibraryExportCandidate ExportCandidate(string key, FormSpecification spec, List<ExportLibraryEntry> library)
    {
        var names = library.Where(l => SameName(l.Name, spec.Label) || SameName(l.Specification.Label, spec.Label)).ToList();
        var equivalent = names.FirstOrDefault(l => LibraryEquivalent(spec, l.Specification));
        if (equivalent is not null)
            return new(key, spec, ImportStatus.Existing, equivalent.Active
                ? "Ya existe en biblioteca con la misma configuración. No se creará un duplicado."
                : "Ya existe en biblioteca con la misma configuración, pero no está disponible. Puede activarla desde Biblioteca reutilizable.", equivalent.Id);
        if (names.Count > 0)
            return new(key, spec, ImportStatus.Conflict, "La biblioteca ya tiene ese nombre con otra configuración. No se sobrescribe; revise ambas características o cambie el nombre antes de guardar.", null);
        return new(key, spec, ImportStatus.Available, null, null);
    }

    // Identity keys and position within a category do not define equivalence. Inactive options/children DO:
    // exporting must preserve the entire configuration, including historical choices and group structure.
    internal static bool LibraryEquivalent(FormSpecification a, FormSpecification b)
    {
        if (!SameName(a.Label, b.Label) || a.Kind != b.Kind || a.ValueKind != b.ValueKind || (a.Unit ?? "") != (b.Unit ?? "") || (a.Help ?? "").Trim() != (b.Help ?? "").Trim() ||
            a.Required != b.Required || a.Active != b.Active || a.Minimum != b.Minimum || a.Maximum != b.Maximum || a.MaxLength != b.MaxLength ||
            a.Repeatable != b.Repeatable || a.MinItems != b.MinItems || a.MaxItems != b.MaxItems) return false;
        var ao = a.Options.OrderBy(o => o.Order).ThenBy(o => Fold(o.Label)).ToList();
        var bo = b.Options.OrderBy(o => o.Order).ThenBy(o => Fold(o.Label)).ToList();
        if (ao.Count != bo.Count || ao.Where((o, i) => !SameName(o.Label, bo[i].Label) || o.IsActive != bo[i].IsActive).Any()) return false;
        var ac = a.Children.OrderBy(c => c.Order).ThenBy(c => Fold(c.Label)).ToList();
        var bc = b.Children.OrderBy(c => c.Order).ThenBy(c => Fold(c.Label)).ToList();
        return ac.Count == bc.Count && !ac.Where((c, i) => !LibraryEquivalent(c, bc[i])).Any();
    }
}
