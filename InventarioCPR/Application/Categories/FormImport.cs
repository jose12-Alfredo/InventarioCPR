using System.Globalization;
using System.Text;
using System.Text.Json;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

public enum ImportStatus { Available, Existing, Conflict }

/// <summary>One characteristic of the source category and what importing it into the target would do.</summary>
public sealed record ImportCandidate(string Key, FormSpecification Specification, ImportStatus Status, string? Note, Guid? LibraryId, int? LibraryRevision, bool NeedsBrand);

public sealed record ImportPreview(Guid SourceId, string SourcePath, int SourceRevision, Guid TargetId, int TargetRevision, IReadOnlyList<ImportCandidate> Items, int InactiveSkipped);

// Copies the configuration of characteristics from one category to another. Never copies asset values and never
// changes the source. Two characteristics are the same only when their whole configuration matches, never by name alone.
public sealed partial class CategoryService
{
    public async Task<ImportPreview> ImportPreviewAsync(Guid target, Guid source, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var preview = await BuildImportPreview(db, target, source, ct);
        await tx.CommitAsync(ct);
        return preview;
    }

    /// <summary>Imports the chosen characteristics in one transaction: either all of them are added or none is.</summary>
    public async Task<int> ImportAsync(Guid request, Guid target, int expectedRevision, Guid source, int expectedSourceRevision, IReadOnlyList<string> keys, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        Require(keys.Count is > 0 and <= 100 && keys.Distinct().Count() == keys.Count, "Elija entre 1 y 100 características distintas.");
        var command = Json(new { request, target, expectedRevision, source, expectedSourceRevision, keys });
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Receipt(db, request, command, actor, ct)) return 0;
        var c = await LockCategory(db, target, ct);
        Require(c.Revision == expectedRevision, "Esta ficha cambió mientras elegía. Vuelva a cargar el origen y repita la importación.");
        var preview = await BuildImportPreview(db, target, source, ct);
        Require(preview.SourceRevision == expectedSourceRevision, "La categoría de origen cambió mientras elegía. Vuelva a cargarla y repita la importación.");
        var chosen = new List<ImportCandidate>();
        foreach (var key in keys)
        {
            var item = preview.Items.SingleOrDefault(i => i.Key == key) ?? throw new InventoryValidationException("Una característica elegida ya no está en el origen. Vuelva a cargarlo.");
            Require(item.Status == ImportStatus.Available, $"«{item.Specification.Label}» no se puede importar: {item.Note}");
            chosen.Add(item);
        }
        var brandPresent = (await Fields(db, target, ct)).Any(f => f.IsActive && f.ControlKind == FormKinds.Brand);
        Require(!chosen.Any(i => i.NeedsBrand) || brandPresent || chosen.Any(i => i.Specification.Kind == FormKinds.Brand), "Modelo necesita Marca: elija también Marca o agréguela antes a esta ficha.");

        // Marca goes first so Modelo finds it; otherwise the source order is kept, after the target's own elements.
        var start = (await Fields(db, target, ct)).Where(f => f.GroupKey == null).Select(f => f.SortOrder).DefaultIfEmpty(-10).Max() + 10;
        var sourceOrder = chosen.OrderBy(i => i.Specification.Order).ThenBy(i => i.Key).ToList();
        var added = new List<object>();
        foreach (var item in sourceOrder.OrderBy(i => i.Specification.Kind == FormKinds.Brand ? 0 : 1).ThenBy(sourceOrder.IndexOf))
        {
            var spec = JsonSerializer.Deserialize<FormSpecification>(JsonSerializer.Serialize(item.Specification))!;
            spec.Order = start + sourceOrder.IndexOf(item) * 10;
            var definitions = await Fields(db, target, ct);
            // The stored identity of an existing element is never reused: a new element always receives its own key.
            if (definitions.Any(f => string.Equals(f.Key, spec.Key, StringComparison.OrdinalIgnoreCase))) spec.Key = "";
            var (root, _) = await BindCore(db, c, spec, item.LibraryId, item.LibraryRevision, ct);
            await db.SaveChangesAsync(ct);
            added.Add(new { root.Id, root.Key, root.Label, From = item.Key });
        }
        c.Revision++;
        Audit(db, request, command, actor, "Category", target, "FormImport", null, new { Source = source, SourcePath = preview.SourcePath, Added = added, CategoryRevision = c.Revision });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return chosen.Count;
    }

    private static async Task<ImportPreview> BuildImportPreview(InventoryDbContext db, Guid target, Guid source, CancellationToken ct)
    {
        Require(target != source, "Elija una categoría de origen distinta de esta ficha.");
        var origin = await db.Categories.AsNoTracking().Include(x => x.Parent).SingleOrDefaultAsync(x => x.Id == source, ct) ?? throw new InventoryValidationException("La categoría de origen no existe.");
        var destination = await db.Categories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == target, ct) ?? throw new InventoryValidationException("Categoría no encontrada.");
        Require(!await IsGroup(db, destination.Id, ct), $"«{destination.Name}» tiene subcategorías; importe en una de ellas.");
        var sourceFields = await Fields(db, source, ct);
        var targetFields = await Fields(db, target, ct);
        var targetRoots = targetFields.Where(f => f.GroupKey == null).Select(f => (Field: f, Spec: ToSpec(f, targetFields))).ToList();
        var libraryIds = sourceFields.Where(f => f.LibraryId != null).Select(f => f.LibraryId!.Value).Distinct().ToList();
        var activeLibrary = await db.CharacteristicLibrary.AsNoTracking().Where(l => libraryIds.Contains(l.IdentityId) && l.IsActive).Select(l => new { l.IdentityId, l.Revision }).ToListAsync(ct);
        var sourceRoots = sourceFields.Where(f => f.GroupKey == null).ToList();
        var items = new List<ImportCandidate>();
        foreach (var field in sourceRoots.Where(f => f.IsActive))
        {
            var spec = ToSpec(field, sourceFields);
            var keepsLink = field.LibraryId is { } lib && activeLibrary.Any(l => l.IdentityId == lib && l.Revision == field.LibraryRevision);
            var needsBrand = field.ControlKind == FormKinds.Model && !targetFields.Any(f => f.IsActive && f.ControlKind == FormKinds.Brand);
            var (status, note) = Classify(field, spec, targetRoots);
            if (status == ImportStatus.Available && field.LibraryId is not null && !keepsLink)
                note = "Se copiará sin vínculo con la biblioteca, porque esa versión ya no está disponible allí.";
            items.Add(new(field.Key, spec, status, note, keepsLink ? field.LibraryId : null, keepsLink ? field.LibraryRevision : null, needsBrand));
        }
        return new(origin.Id, CategoryPath.Of(origin.Parent?.Name, origin.Name), origin.Revision, destination.Id, destination.Revision, items, sourceRoots.Count(f => !f.IsActive));
    }

    private static (ImportStatus, string?) Classify(CategoryAttributeDefinition field, FormSpecification spec, List<(CategoryAttributeDefinition Field, FormSpecification Spec)> targetRoots)
    {
        // The same thing in the target: the same specialized block, the same library element, or an element with the same name.
        var match = FormKinds.BuiltIns.Contains(field.ControlKind)
            ? targetRoots.FirstOrDefault(t => t.Field.ControlKind == field.ControlKind && t.Field.IsActive)
            : default;
        if (match.Field is null && field.LibraryId is { } library) match = targetRoots.FirstOrDefault(t => t.Field.LibraryId == library);
        if (match.Field is null) match = targetRoots.FirstOrDefault(t => SameName(t.Field.Label, field.Label));
        if (match.Field is null) return (ImportStatus.Available, null);
        if (!match.Field.IsActive) return (ImportStatus.Existing, $"Ya existe en esta ficha como «{match.Field.Label}», desactivada. Puede activarla desde Editar.");
        return Equivalent(spec, match.Spec)
            ? (ImportStatus.Existing, "Ya está en esta ficha con la misma configuración.")
            : (ImportStatus.Conflict, $"Esta ficha ya tiene «{match.Field.Label}» con otra configuración. No se reemplaza: revise cuál conservar o cambie el nombre de una de ellas.");
    }

    internal static FormSpecification ToSpec(CategoryAttributeDefinition d, IReadOnlyList<CategoryAttributeDefinition> fields) => new()
    {
        Key = d.GroupKey is { } g && d.Key.StartsWith(g + "__", StringComparison.Ordinal) ? d.Key[(g.Length + 2)..] : d.Key, Label = d.Label, Kind = d.ControlKind, ValueKind = d.ValueKind, Help = d.Help, Unit = d.Unit,
        Required = d.IsRequired, Active = d.IsActive, Order = d.SortOrder, Minimum = d.Minimum, Maximum = d.Maximum, MaxLength = d.MaxLength, Repeatable = d.IsRepeatable,
        MinItems = d.MinItems, MaxItems = d.MaxItems,
        Options = d.Options.OrderBy(o => o.SortOrder).Select(o => new OptionEdit(o.Key, o.Label, o.IsActive, o.SortOrder)).ToList(),
        Children = d.GroupKey is null ? fields.Where(f => f.GroupKey == d.Key).OrderBy(f => f.SortOrder).ThenBy(f => f.Key).Select(f => ToSpec(f, fields)).ToList() : []
    };

    internal static bool SameName(string a, string b) => string.Compare(a.Trim(), b.Trim(), CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    /// <summary>Whole configuration, not identity: type, unit, help, requirement, limits, options and group structure.</summary>
    internal static bool Equivalent(FormSpecification a, FormSpecification b)
    {
        if (!SameName(a.Label, b.Label) || a.Kind != b.Kind || a.Required != b.Required || (a.Help ?? "").Trim() != (b.Help ?? "").Trim()) return false;
        if (FormKinds.BuiltIns.Contains(a.Kind)) return true; // Specialized blocks keep their own structure; only name, help and requirement are configurable.
        if (a.ValueKind != b.ValueKind || (a.Unit ?? "") != (b.Unit ?? "") || a.Minimum != b.Minimum || a.Maximum != b.Maximum || a.MaxLength != b.MaxLength) return false;
        if (a.Kind == FormKinds.Group && (a.Repeatable != b.Repeatable || a.MinItems != b.MinItems || a.MaxItems != b.MaxItems)) return false;
        static string Options(FormSpecification s) => string.Join("|", s.Options.Where(o => o.IsActive).Select(o => Fold(o.Label)).Order());
        if (Options(a) != Options(b)) return false;
        var left = a.Children.Where(c => c.Active).ToList(); var right = b.Children.Where(c => c.Active).ToList();
        return left.Count == right.Count && left.All(l => right.Any(r => Equivalent(l, r)));
    }

    private static string Fold(string text) => string.Concat(text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
}
