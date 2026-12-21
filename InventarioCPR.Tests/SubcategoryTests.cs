using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class SubcategoryTests
{
    private static async Task<Guid> Create(DynamicCategoryTests.Fixture f, string name, Guid? parent = null, string? prefix = null, bool active = true)
    {
        var id = Guid.NewGuid();
        await f.Service.SaveCategoryAsync(new(Guid.NewGuid(), id, 0, "", name, null, "inventory", "General", active, prefix, parent));
        return id;
    }
    private static async Task Edit(DynamicCategoryTests.Fixture f, Guid id, Func<CategoryEdit, CategoryEdit> change)
    {
        var c = (await f.Service.ListAsync()).Single(x => x.Id == id);
        await f.Service.SaveCategoryAsync(change(new(Guid.NewGuid(), id, c.Revision, c.Code, c.Name, c.Description, c.Icon, c.Profile, c.IsActive, c.AssetCodePrefix, c.ParentId)));
    }
    private static Task<InventoryValidationException> Rejected(Func<Task> action) => Assert.ThrowsAsync<InventoryValidationException>(action);

    [CategoryLocalFact]
    public async Task ExistingCategoryMovesUnderNewMainWithoutTouchingItsAssets()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var laptops = await Create(f, "Laptops"); await f.Field(laptops, "color", TechnicalValueKind.Text);
        var input = await f.Input(laptops); input.Characteristics = [new() { Key = "color", Value = "Gris" }];
        var asset = await f.Final(input); var before = (await f.Inventory.GetAsync(asset))!;
        var main = await Create(f, "Equipo de computación"); var monitors = await Create(f, "Monitores", main);
        await Edit(f, laptops, c => c with { ParentId = main });

        var after = (await f.Inventory.GetAsync(asset))!;
        Assert.Equal(before.Input.Code, after.Input.Code); Assert.Equal(laptops, after.Input.CategoryId);
        Assert.Equal("Gris", after.Input.Characteristics.Single().Value); Assert.Equal(before.PhotoUrl, after.PhotoUrl);
        Assert.Equal("Laptops", (await f.Service.HistoryAsync(asset)).Single().Category); // As it was when recorded.
        // The whole group, the subcategory, a sibling, and a search by the main category's name.
        Assert.Equal(1, (await f.Inventory.ListAsync(category: main.ToString())).Total);
        Assert.Equal(1, (await f.Inventory.ListAsync(category: laptops.ToString())).Total);
        Assert.Equal(0, (await f.Inventory.ListAsync(category: monitors.ToString())).Total);
        var row = Assert.Single((await f.Inventory.ListAsync("computación")).Rows);
        Assert.Equal("Equipo de computación › Laptops", row.CategoryPath); Assert.Equal(laptops, row.CategoryId);
        var list = await f.Service.ListAsync();
        Assert.Equal(["Equipo de computación", "Laptops", "Monitores"], list.Select(x => x.Name));
        Assert.Equal((true, 2), (list[0].IsGroup, list[0].Children));
        // Editing the existing asset keeps working, and it can go back to being a main category.
        after.Input.UpdateCharacteristics = true; after.Input.Name = "Renombrado"; await f.Inventory.SaveAsync(after.Input, asset);
        await Edit(f, laptops, c => c with { ParentId = null });
        Assert.Equal(0, (await f.Inventory.ListAsync(category: main.ToString())).Total);
        using var db = f.Db(); Assert.Contains(await db.Operations.Where(o => o.EntityId == laptops).Select(o => o.AfterJson).ToListAsync(), j => j!.Contains(main.ToString()));
    }

    [CategoryLocalFact]
    public async Task OnlyTwoLevelsAndMainCategoriesWithOwnAssetsCannotReceiveSubcategories()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var main = await Create(f, "Muebles"); var chairs = await Create(f, "Sillas", main); var other = await Create(f, "Equipos");
        await Rejected(() => Create(f, "Sillas plegables", chairs));
        await Rejected(() => Edit(f, main, c => c with { ParentId = other }));
        await Rejected(() => Edit(f, other, c => c with { ParentId = other }));
        await Rejected(() => Create(f, "Huérfana", Guid.NewGuid()));
        await f.Draft(await f.Input(other)); // A draft is enough: it would be left in a group.
        await Rejected(() => Create(f, "Laptops", other));
        Assert.Equal(3, (await f.Service.ListAsync()).Count);
    }

    [CategoryLocalFact]
    public async Task AssetsGoInSubcategoriesNeverInTheirMainCategory()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var main = await Create(f, "Muebles"); var free = await Create(f, "Vehículos");
        var chairs = await Create(f, "Sillas", main);
        Assert.Contains("Muebles", (await Rejected(async () => await f.Draft(await f.Input(main)))).Message);
        var asset = await f.Final(await f.Input(free));
        Assert.False((await f.Service.PreviewReclassificationAsync(asset, main)).Compatible);
        var forged = await f.Service.PreviewReclassificationAsync(asset, main);
        await Rejected(() => f.Service.ReclassifyAsync(Guid.NewGuid(), forged, [], "Motivo"));
        var preview = await f.Service.PreviewReclassificationAsync(asset, chairs); Assert.True(preview.Compatible);
        await f.Service.ReclassifyAsync(Guid.NewGuid(), preview, [], "Motivo");
        Assert.Equal("Muebles › Sillas", (await f.Inventory.ListAsync()).Rows.Single().CategoryPath);
    }

    [CategoryLocalFact]
    public async Task SameNameIsAllowedUnderDifferentParentsOnlyAndDuplicatesStayInTheirParent()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var a = await Create(f, "Muebles"); var b = await Create(f, "Equipos");
        var first = await Create(f, "Otros", a); await Create(f, "Otros", b); await Create(f, "Otros");
        Assert.Contains("subcategoría", (await Rejected(() => Create(f, "Otros", a))).Message);
        await Rejected(() => Create(f, "Muebles"));
        var source = (await f.Service.SchemaAsync(first)).Category;
        await Rejected(() => f.Service.DuplicateAsync(Guid.NewGuid(), first, source.Revision, Guid.NewGuid(), "", "Otros"));
        var copy = await f.Service.DuplicateAsync(Guid.NewGuid(), first, source.Revision, Guid.NewGuid(), "", "Estantes");
        Assert.Equal("Muebles › Estantes", (await f.Service.SchemaAsync(copy)).Category.Path);
        await Create(f, new string('a', 100)); await Rejected(() => Create(f, new string('b', 101)));
    }

    [CategoryLocalFact]
    public async Task AmbiguousLegacyDraftNameAsksInsteadOfGuessing()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var a = await Create(f, "Equipos"); var b = await Create(f, "Prestados"); var first = await Create(f, "Laptop", a);
        EquipmentInput Legacy() => new() { Code = "LEG_" + Guid.NewGuid().ToString("N")[..8], Name = "Anterior", Category = "laptop" };
        var draft = await f.Draft(Legacy()); using (var db = f.Db()) Assert.Equal(first, (await db.Equipment.SingleAsync(x => x.Id == draft)).CategoryId);
        await Create(f, "Laptop", b); await Rejected(() => f.Draft(Legacy()));
    }

    [CategoryLocalFact]
    public async Task InactiveMainCategoryStopsNewRegistrationsButKeepsExistingAssets()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var main = await Create(f, "Muebles"); var chairs = await Create(f, "Sillas", main);
        var draft = await f.Draft(await f.Input(chairs)); await f.Photo(draft); var asset = await f.Final(await f.Input(chairs));
        await Edit(f, main, c => c with { IsActive = false });
        Assert.False((await f.Service.ListAsync()).Single(x => x.Id == chairs).Available);
        await Rejected(async () => await f.Draft(await f.Input(chairs)));
        await Rejected(() => f.Inventory.FinalizeRegistrationAsync(draft, 1));
        await Rejected(() => Create(f, "Mesas", main));
        var edit = (await f.Inventory.GetAsync(asset))!.Input; edit.Name = "Sigue editable"; edit.UpdateCharacteristics = true; await f.Inventory.SaveAsync(edit, asset);
        await Edit(f, main, c => c with { IsActive = true }); await f.Inventory.FinalizeRegistrationAsync(draft, 1);
    }

    [CategoryLocalFact]
    public async Task CodePrefixFallsBackFromSubcategoryToMainToGeneral()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var main = await Create(f, "Muebles", prefix: "MUE"); var chairs = await Create(f, "Sillas", main, "SIL"); var desks = await Create(f, "Escritorios", main); var free = await Create(f, "Vehículos");
        async Task<string> Code(Guid c) { var input = await f.Input(c); input.Code = ""; input.AutoGenerateCode = true; var id = await f.Draft(input); using var db = f.Db(); return (await db.Equipment.SingleAsync(x => x.Id == id)).Code; }
        Assert.Equal("SIL-00001", await Code(chairs)); Assert.Equal("MUE-00001", await Code(desks)); Assert.Equal("EQ-00001", await Code(free));
    }

    [CategoryLocalFact]
    public async Task ConcurrentFirstAssetAndFirstSubcategoryNeverLeaveAnAssetInAGroup()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        for (var i = 0; i < 8; i++)
        {
            var main = await Create(f, "Carrera " + i); var input = await f.Input(main);
            async Task<bool> Try(Func<Task> action) { try { await action(); return true; } catch (InventoryValidationException) { return false; } }
            var results = await Task.WhenAll(Try(() => f.Draft(input)), Try(() => Create(f, "Hija", main)));
            Assert.Single(results, true);
        }
    }

    [CategoryLocalFact]
    public async Task MigrationGroupsNothingKeepsRowsAndReviewedScriptIsRepeatable()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create(false); using var db = f.Db(); var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261201210110_ContextualAssignments"); var id = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment_categories (\"Id\",\"Name\",\"Code\",\"TechnicalProfile\",\"Revision\") VALUES ({id},'Laptop','ANTERIOR','Computer',4)");
        var root = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(root, "InventarioCPR.csproj")) && !Directory.Exists(Path.Combine(root, "InventarioCPR", "Infrastructure"))) root = Directory.GetParent(root)!.FullName;
        var script = await File.ReadAllTextAsync(Path.Combine(root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", "CategoryParents.review.sql"));
        await db.Database.ExecuteSqlRawAsync(script); await db.Database.ExecuteSqlRawAsync(script);
        Assert.Collection(await db.Database.GetPendingMigrationsAsync(),
            x => Assert.EndsWith("_OperationalReadiness", x), x => Assert.EndsWith("_SerialIllegible", x),
            x => Assert.EndsWith("_InventoryColumnPreferences", x), x => Assert.EndsWith("_MaintenanceModule", x),
            x => Assert.EndsWith("_MaintenanceUploadJournal", x));
        await migrator.MigrateAsync(); Assert.False(db.Database.HasPendingModelChanges());
        var row = await db.Categories.SingleAsync(); Assert.Equal((id, "Laptop", "ANTERIOR", 4, (Guid?)null), (row.Id, row.Name, row.Code, row.Revision, row.ParentId));
        var main = await Create(f, "Equipos"); await Edit(f, id, c => c with { ParentId = main });
        await Assert.ThrowsAnyAsync<Exception>(() => migrator.MigrateAsync("20261201210110_ContextualAssignments"));
        Assert.Equal(main, (await f.Db().Categories.SingleAsync(x => x.Id == id)).ParentId);
    }
}
