using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventarioCPR.Tests;

// Importing characteristics from another category copies configuration only, all or nothing, and never touches the source.
public sealed class FormImportTests
{
    [CategoryLocalFact]
    public async Task ImportCopiesChosenConfigurationWithoutValuesAndLeavesSourceUnchanged()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var source = await f.Category("LAPTOPS", "Computadoras portátiles");
        var target = await f.Category("DESKTOPS", "Computadoras de escritorio");
        var library = Guid.NewGuid();
        var warranty = new FormSpecification { Key = "garantia", Label = "Garantía", ValueKind = TechnicalValueKind.Integer, Unit = "meses", Minimum = 0, Maximum = 120, Order = 60 };
        await f.Service.SaveLibraryAsync(new(Guid.NewGuid(), library, 0, "GARANTIA", "Garantía", warranty));
        await Bind(f, source, new() { Key = "marca", Label = "Marca", Kind = FormKinds.Brand, Required = true });
        await Bind(f, source, new() { Key = "modelo", Label = "Modelo", Kind = FormKinds.Model });
        await Bind(f, source, new() { Key = "ram", Label = "Memoria RAM", Kind = FormKinds.Ram });
        await Bind(f, source, new() { Key = "pantalla", Label = "Pantalla", ValueKind = TechnicalValueKind.Number, Unit = "pulgadas", Minimum = 10, Maximum = 20, Help = "Diagonal visible" });
        await Bind(f, source, new() { Key = "color", Label = "Color", ValueKind = TechnicalValueKind.Select, Options = [new("negro", "Negro", true, 0), new("gris", "Gris", true, 1), new("rojo", "Rojo", false, 2)] });
        await Bind(f, source, Batteries());
        var schema = await f.Service.SchemaAsync(source);
        await f.Service.BindAsync(Guid.NewGuid(), source, schema.Category.Revision, warranty, library, 1);
        var input = await f.Input(source);
        input.ExplicitSpecificWrites = true; input.SpecificWrites = [FormKinds.Brand]; input.Brand = "Marca ficticia";
        input.Characteristics = [new() { Key = "pantalla", Value = "14" }, new() { Key = "garantia", Value = "12" }];
        await f.Final(input);
        var before = await Snapshot(f, source);

        var preview = await f.Service.ImportPreviewAsync(target, source);
        Assert.Equal("Computadoras portátiles", preview.SourcePath);
        Assert.All(preview.Items, i => Assert.Equal(ImportStatus.Available, i.Status));
        Assert.True(preview.Items.Single(i => i.Specification.Kind == FormKinds.Model).NeedsBrand);
        Assert.Equal(library, preview.Items.Single(i => i.Key == "garantia").LibraryId);
        var targetRevision = (await f.Service.SchemaAsync(target)).Category.Revision;
        Assert.Equal(7, await f.Service.ImportAsync(Guid.NewGuid(), target, targetRevision, source, preview.SourceRevision, preview.Items.Select(i => i.Key).ToList()));

        var copied = await f.Service.SchemaAsync(target);
        Assert.Equal(targetRevision + 1, copied.Category.Revision);
        Assert.Equal(new[] { "Marca", "Modelo", "Memoria RAM", "Pantalla", "Color", "Baterías", "Garantía" }, copied.Fields.Where(x => x.GroupKey == null).Select(x => x.Label));
        var screen = copied.Fields.Single(x => x.Key == "pantalla");
        Assert.Equal((TechnicalValueKind.Number, "pulgadas", 10m, 20m, "Diagonal visible"), (screen.ValueKind, screen.Unit, screen.Minimum!.Value, screen.Maximum!.Value, screen.Help));
        Assert.Equal(new[] { ("Negro", true), ("Gris", true), ("Rojo", false) }, copied.Fields.Single(x => x.Key == "color").Options.OrderBy(o => o.SortOrder).Select(o => (o.Label, o.IsActive)));
        var group = copied.Fields.Single(x => x.ControlKind == FormKinds.Group);
        Assert.True(group.IsRepeatable);
        Assert.Equal(("Wh", true), copied.Fields.Where(x => x.GroupKey == group.Key).Select(x => (x.Unit!, x.IsRequired)).Single());
        Assert.True(copied.Fields.Single(x => x.ControlKind == FormKinds.Brand).IsRequired);
        Assert.Equal((library, (int?)1), copied.Fields.Where(x => x.Key == "garantia").Select(x => (x.LibraryId!.Value, x.LibraryRevision)).Single());
        Assert.All(copied.Fields, x => Assert.DoesNotContain(schema.Fields, s => s.Id == x.Id));
        using (var db = f.Db())
        {
            Assert.False(await db.CharacteristicRevisions.AnyAsync(r => r.CategoryId == target));
            Assert.False(await db.Equipment.AnyAsync(e => e.CategoryId == target));
        }
        Assert.Equal(before, await Snapshot(f, source));

        // Edited later in the target, the source keeps its own configuration.
        var edit = CategoryService.ToSpec(screen, copied.Fields); edit.Maximum = 34;
        await f.Service.BindAsync(Guid.NewGuid(), target, copied.Category.Revision, edit);
        Assert.Equal(34m, (await f.Service.SchemaAsync(target)).Fields.Single(x => x.Key == "pantalla").Maximum);
        Assert.Equal(before, await Snapshot(f, source));

        var again = await f.Service.ImportPreviewAsync(target, source);
        Assert.Equal(ImportStatus.Conflict, again.Items.Single(i => i.Key == "pantalla").Status);
        Assert.All(again.Items.Where(i => i.Key != "pantalla"), i => Assert.Equal(ImportStatus.Existing, i.Status));
        Assert.Contains((await f.Service.AuditAsync(target)), a => a.Action == "FormImport");
    }

    [CategoryLocalFact]
    public async Task SameNameIsNotEnoughAndConflictsAreNeverOverwritten()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var source = await f.Category("SRC", "Origen");
        var target = await f.Category("DST", "Destino");
        await Bind(f, source, new() { Key = "color", Label = "Color", MaxLength = 30 });
        await Bind(f, source, new() { Key = "peso", Label = "Peso", ValueKind = TechnicalValueKind.Number, Unit = "kg" });
        await Bind(f, source, new() { Key = "nota", Label = "Nota" });
        await Bind(f, target, new() { Key = "color", Label = "COLÓR", MaxLength = 30 });
        await Bind(f, target, new() { Key = "peso", Label = "Peso", ValueKind = TechnicalValueKind.Number, Unit = "g" });
        await Bind(f, target, new() { Key = "nota", Label = "Observación" });
        var targetBefore = await Snapshot(f, target);

        var preview = await f.Service.ImportPreviewAsync(target, source);
        Assert.Equal(ImportStatus.Existing, preview.Items.Single(i => i.Key == "color").Status);
        Assert.Equal(ImportStatus.Conflict, preview.Items.Single(i => i.Key == "peso").Status);
        Assert.Contains("otra configuración", preview.Items.Single(i => i.Key == "peso").Note);
        Assert.Equal(ImportStatus.Available, preview.Items.Single(i => i.Key == "nota").Status);

        var revision = (await f.Service.SchemaAsync(target)).Category.Revision;
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportAsync(Guid.NewGuid(), target, revision, source, preview.SourceRevision, ["nota", "peso"]));
        Assert.Equal(targetBefore, await Snapshot(f, target));

        // A different element that happens to share the stored key gets a key of its own; the existing one is untouched.
        await f.Service.ImportAsync(Guid.NewGuid(), target, revision, source, preview.SourceRevision, ["nota"]);
        var after = await f.Service.SchemaAsync(target);
        Assert.Equal(("Observación", 1), after.Fields.Where(x => x.Key == "nota").Select(x => (x.Label, x.Revision)).Single());
        Assert.Single(after.Fields, x => x.Label == "Nota" && x.Key != "nota");
        Assert.Equal(4, after.Fields.Count);
    }

    [CategoryLocalFact]
    public async Task ImportIsAllOrNothingIdempotentAndRejectsStaleOrInvalidRequests()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var source = await f.Category("SRC", "Origen");
        var target = await f.Category("DST", "Destino");
        await Bind(f, source, new() { Key = "marca", Label = "Marca", Kind = FormKinds.Brand });
        await Bind(f, source, new() { Key = "modelo", Label = "Modelo", Kind = FormKinds.Model });
        await Bind(f, source, new() { Key = "voltaje", Label = "Voltaje", ValueKind = TechnicalValueKind.Number, Unit = "V" });
        await Bind(f, source, new() { Key = "potencia", Label = "Potencia", ValueKind = TechnicalValueKind.Number, Unit = "W" });
        var preview = await f.Service.ImportPreviewAsync(target, source);
        var revision = (await f.Service.SchemaAsync(target)).Category.Revision;

        // Modelo without Marca fails before anything is written.
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportAsync(Guid.NewGuid(), target, revision, source, preview.SourceRevision, ["voltaje", "modelo"]));
        Assert.Empty((await f.Service.SchemaAsync(target)).Fields);

        // A failure after some elements were added rolls back the whole import.
        for (var i = 0; i < 99; i++) await f.Service.BindAsync(Guid.NewGuid(), target, revision + i, new() { Label = $"Campo {i:00}", Order = i * 10 });
        var full = await f.Service.SchemaAsync(target);
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportAsync(Guid.NewGuid(), target, full.Category.Revision, source, preview.SourceRevision, ["voltaje", "potencia"]));
        Assert.Equal(99, (await f.Service.SchemaAsync(target)).Fields.Count);

        var other = await f.Category("DST2", "Destino dos");
        var otherRevision = (await f.Service.SchemaAsync(other)).Category.Revision;
        var request = Guid.NewGuid();
        Assert.Equal(3, await f.Service.ImportAsync(request, other, otherRevision, source, preview.SourceRevision, ["modelo", "marca", "voltaje"]));
        Assert.Equal(0, await f.Service.ImportAsync(request, other, otherRevision, source, preview.SourceRevision, ["modelo", "marca", "voltaje"]));
        Assert.Equal(new[] { "Marca", "Modelo", "Voltaje" }, (await f.Service.SchemaAsync(other)).Fields.Select(x => x.Label));

        // The source changed after the preview; the target revision is stale.
        await Bind(f, source, new() { Key = "conector", Label = "Conector" });
        var current = (await f.Service.SchemaAsync(other)).Category.Revision;
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportAsync(Guid.NewGuid(), other, current, source, preview.SourceRevision, ["potencia"]));
        var fresh = await f.Service.ImportPreviewAsync(other, source);
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportAsync(Guid.NewGuid(), other, otherRevision, source, fresh.SourceRevision, ["potencia"]));
        Assert.Equal(3, (await f.Service.SchemaAsync(other)).Fields.Count);

        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportPreviewAsync(source, source));
        var main = await f.Category("MAIN", "Principal");
        await f.Service.SaveCategoryAsync(new(Guid.NewGuid(), Guid.NewGuid(), 0, "SUB", "Sub", null, "inventory", "General", true, null, main));
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ImportPreviewAsync(main, source));
    }

    private static FormSpecification Batteries() => new() { Key = "baterias", Label = "Baterías", Kind = FormKinds.Group, Repeatable = true, MaxItems = 5, Children = [new() { Key = "capacidad", Label = "Capacidad", ValueKind = TechnicalValueKind.Number, Unit = "Wh", Minimum = 1, Maximum = 1000, Required = true }] };

    private static async Task Bind(DynamicCategoryTests.Fixture f, Guid category, FormSpecification s)
    {
        var schema = await f.Service.SchemaAsync(category);
        s.Order = schema.Fields.Count(x => x.GroupKey == null) * 10;
        await f.Service.BindAsync(Guid.NewGuid(), category, schema.Category.Revision, s);
    }

    private static async Task<string> Snapshot(DynamicCategoryTests.Fixture f, Guid category)
    {
        var s = await f.Service.SchemaAsync(category);
        return s.Category.Revision + ";" + string.Join(";", s.Fields.Select(x => $"{x.Id}:{x.Key}:{x.Revision}:{x.Label}:{x.IsActive}:{x.Maximum}:{string.Join(",", x.Options.Select(o => o.Id))}"));
    }
}
