using System.Text.Json;
using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class LibraryExportTests
{
    [CategoryLocalFact]
    public async Task ExportsAllConfigurationWithoutChangingSourceOrCopyingAssetValuesAndKeepsVersionWorkflow()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var parent = await f.Category("PARENT", "Principal");
        var source = Guid.NewGuid();
        await f.Service.SaveCategoryAsync(new(Guid.NewGuid(), source, 0, "SOURCE", "Subcategoría origen", null, "inventory", "General", true, ParentId: parent));
        await f.Field(source, "note", TechnicalValueKind.Text);
        var input = await f.Input(source);
        input.Characteristics = [new() { Key = "note", Value = "VALOR_DEL_ACTIVO_NO_EXPORTAR" }];
        var asset = await f.Final(input);
        foreach (var kind in Enum.GetValues<TechnicalValueKind>())
            await Bind(f, source, new() { Label = "Campo " + kind, ValueKind = kind, Unit = kind is TechnicalValueKind.Number or TechnicalValueKind.Integer ? "cm" : null,
                Minimum = kind is TechnicalValueKind.Number or TechnicalValueKind.Integer ? 1 : null, Maximum = kind is TechnicalValueKind.Number or TechnicalValueKind.Integer ? 50 : null,
                MaxLength = kind is TechnicalValueKind.Text or TechnicalValueKind.LongText ? 90 : null, Required = true, Help = "Ayuda conservada",
                Options = kind is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect ? [new("a", "Primera", true, 0), new("b", "Segunda", true, 1), new("c", "Anterior", false, 2)] : [] });
        await Bind(f, source, new() { Label = "Grupo exportable", Kind = FormKinds.Group, Repeatable = true, MinItems = 1, MaxItems = 4, Required = true,
            Children = [new() { Label = "Capacidad", ValueKind = TechnicalValueKind.Number, Unit = "Wh", Minimum = 1, Maximum = 500, Required = true },
                new() { Label = "Opción anterior", Active = false, ValueKind = TechnicalValueKind.Select, Options = [new("old", "Anterior", false)] }] });
        foreach (var kind in FormKinds.BuiltIns) await Bind(f, source, new() { Label = "Bloque exportado " + kind, Kind = kind, Required = true });
        var before = await SourceSnapshot(f, source);
        var assetBefore = JsonSerializer.Serialize(await f.Inventory.GetAsync(asset));
        var libraryBefore = (await f.Service.LibraryAsync()).Count;
        var preview = await f.Service.LibraryExportPreviewAsync(source);
        Assert.Equal("Principal › Subcategoría origen", preview.SourcePath);
        Assert.All(preview.Items, i => Assert.Equal(ImportStatus.Available, i.Status));
        var result = await f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, preview.Items.Select(i => i.Key).ToList());
        Assert.Equal(preview.Items.Count, result.Created);
        var library = await f.Service.LibraryAsync();
        Assert.Equal(libraryBefore + result.Created, library.Count);
        foreach (var item in preview.Items)
        {
            var saved = Assert.Single(library, l => l.Name == item.Specification.Label);
            Assert.True(CategoryService.LibraryEquivalent(item.Specification, saved.Specification));
            Assert.Equal(1, saved.Revision);
            Assert.DoesNotContain("VALOR_DEL_ACTIVO_NO_EXPORTAR", JsonSerializer.Serialize(saved));
        }
        Assert.Equal(before, await SourceSnapshot(f, source));
        Assert.Equal(assetBefore, JsonSerializer.Serialize(await f.Inventory.GetAsync(asset)));

        var target = await f.Category("TARGET", "Otra subcategoría");
        var entry = library.Single(l => l.Name == "Campo Number");
        await f.Service.BindAsync(Guid.NewGuid(), target, (await f.Service.SchemaAsync(target)).Category.Revision, entry.Specification, entry.IdentityId, 1);
        var copied = await f.Service.SchemaAsync(target);
        var edit = CategoryService.ToSpec(Assert.Single(copied.Fields), copied.Fields); edit.Maximum = 75;
        await f.Service.BindAsync(Guid.NewGuid(), target, copied.Category.Revision, edit, entry.IdentityId, 1);
        Assert.Equal(before, await SourceSnapshot(f, source));
        Assert.Equal(50m, (await f.Service.LibraryAsync()).Single(l => l.IdentityId == entry.IdentityId).Specification.Maximum);
        var next = JsonSerializer.Deserialize<FormSpecification>(JsonSerializer.Serialize(entry.Specification))!; next.Maximum = 100;
        await f.Service.SaveLibraryAsync(new(Guid.NewGuid(), entry.IdentityId, 1, entry.Code, entry.Name, next));
        copied = await f.Service.SchemaAsync(target);
        Assert.Equal(75m, Assert.Single(copied.Fields).Maximum);
        Assert.Equal(1, Assert.Single(copied.Fields).LibraryRevision);
        next.Key = copied.Fields[0].Key;
        await f.Service.BindAsync(Guid.NewGuid(), target, copied.Category.Revision, next, entry.IdentityId, 2);
        Assert.Equal((100m, (int?)2), (await f.Service.SchemaAsync(target)).Fields.Select(x => (x.Maximum!.Value, x.LibraryRevision)).Single());
        Assert.Equal(before, await SourceSnapshot(f, source));
    }

    [CategoryLocalFact]
    public async Task EquivalenceIncludesInactiveOptionsAndChildrenAndConflictsNeverOverwriteOrPartiallySave()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var source = await f.Category("SRC", "Origen");
        await Bind(f, source, new() { Key = "color", Label = "Color exportable", ValueKind = TechnicalValueKind.Select, Options = [new("a", "Rojo"), new("b", "Retirado", false)] });
        await Bind(f, source, new() { Key = "group", Label = "Grupo exportable", Kind = FormKinds.Group, Children = [new() { Label = "Campo activo" }, new() { Label = "Campo retirado", Active = false }] });
        var preview = await f.Service.LibraryExportPreviewAsync(source);
        await f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["color", "group"]);
        var saved = await f.Service.LibraryAsync();
        var color = saved.Single(l => l.Name == "Color exportable");
        await f.Service.SaveLibraryAsync(new(Guid.NewGuid(), color.IdentityId, 1, color.Code, color.Name, color.Specification, false));
        var repeated = await f.Service.LibraryExportPreviewAsync(source);
        Assert.All(repeated.Items, i => Assert.Equal(ImportStatus.Existing, i.Status));
        Assert.Contains("no está disponible", repeated.Items.Single(i => i.Key == "color").Note);
        var count = saved.Count;
        Assert.Equal(new LibraryExportResult(0, 2), await f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["color", "group"]));
        Assert.Equal(count, (await f.Service.LibraryAsync()).Count);

        var sourceFields = await f.Service.SchemaAsync(source);
        var changedColor = CategoryService.ToSpec(sourceFields.Fields.Single(x => x.Key == "color"), sourceFields.Fields);
        changedColor.Options = changedColor.Options.Where(o => o.IsActive).ToList();
        Assert.False(CategoryService.LibraryEquivalent(changedColor, color.Specification));
        var group = saved.Single(l => l.Name == "Grupo exportable");
        var changedGroup = JsonSerializer.Deserialize<FormSpecification>(JsonSerializer.Serialize(group.Specification))!;
        changedGroup.Children.Single(c => !c.Active).MaxLength = 50;
        Assert.False(CategoryService.LibraryEquivalent(changedGroup, group.Specification));

        await Bind(f, source, new() { Key = "new", Label = "Otro campo nuevo" });
        var conflict = CategoryService.ToSpec((await f.Service.SchemaAsync(source)).Fields.Single(x => x.Key == "color"), sourceFields.Fields);
        conflict.Required = true;
        await Bind(f, source, conflict);
        preview = await f.Service.LibraryExportPreviewAsync(source);
        Assert.Equal(ImportStatus.Conflict, preview.Items.Single(i => i.Key == "color").Status);
        var unchanged = JsonSerializer.Serialize(await f.Service.LibraryAsync());
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["new", "color"]));
        Assert.Equal(unchanged, JsonSerializer.Serialize(await f.Service.LibraryAsync()));
    }

    [CategoryLocalFact]
    public async Task RejectsStaleInvalidAndUnauthorizedCommandsAndReplaysWithoutDuplicates()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var source = await f.Category("SRC", "Origen");
        await Bind(f, source, new() { Key = "one", Label = "Campo único" });
        var preview = await f.Service.LibraryExportPreviewAsync(source);
        await Bind(f, source, new() { Key = "two", Label = "Segundo campo" });
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["one"]));
        preview = await f.Service.LibraryExportPreviewAsync(source);
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["one", "missing"]));
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["one", "one"]));
        var before = await SourceSnapshot(f, source); var count = (await f.Service.LibraryAsync()).Count;
        var request = Guid.NewGuid();
        Assert.Equal(1, (await f.Service.ExportToLibraryAsync(request, source, preview.SourceRevision, ["one"])).Created);
        Assert.True((await f.Service.ExportToLibraryAsync(request, source, preview.SourceRevision, ["one"])).Replayed);
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ExportToLibraryAsync(request, source, preview.SourceRevision, ["two"]));
        Assert.Equal(count + 1, (await f.Service.LibraryAsync()).Count);
        Assert.Equal(before, await SourceSnapshot(f, source));
        f.Access.Write = false;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["two"]));
    }

    [CategoryLocalFact]
    public async Task ConcurrentExportsAndDuplicatesWithinABatchCreateOnlyOneLibraryIdentity()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var source = await f.Category("SRC", "Origen");
        await Bind(f, source, new() { Key = "one", Label = "Campo concurrente", MaxLength = 40 });
        await Bind(f, source, new() { Key = "two", Label = "Cámpo CONCURRENTE", MaxLength = 40 });
        var preview = await f.Service.LibraryExportPreviewAsync(source);
        var count = (await f.Service.LibraryAsync()).Count;
        var results = await Task.WhenAll(
            f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["one", "two"]),
            f.Service.ExportToLibraryAsync(Guid.NewGuid(), source, preview.SourceRevision, ["one", "two"]));
        Assert.Equal(1, results.Sum(r => r.Created));
        Assert.Equal(3, results.Sum(r => r.Existing));
        Assert.Equal(count + 1, (await f.Service.LibraryAsync()).Count);
        Assert.All((await f.Service.LibraryExportPreviewAsync(source)).Items, i => Assert.Equal(ImportStatus.Existing, i.Status));
    }

    private static async Task Bind(DynamicCategoryTests.Fixture f, Guid category, FormSpecification spec)
    {
        var schema = await f.Service.SchemaAsync(category);
        spec.Order = schema.Fields.Count(x => x.GroupKey is null) * 10;
        await f.Service.BindAsync(Guid.NewGuid(), category, schema.Category.Revision, spec);
    }
    private static async Task<string> SourceSnapshot(DynamicCategoryTests.Fixture f, Guid category)
    {
        var schema = await f.Service.SchemaAsync(category);
        return JsonSerializer.Serialize(new { schema.Category.Revision, Fields = schema.Fields.Select(x => new { x.Id, x.Key, x.Revision, Spec = CategoryService.ToSpec(x, schema.Fields) }) });
    }
}
