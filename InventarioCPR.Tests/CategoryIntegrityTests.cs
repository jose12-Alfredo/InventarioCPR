using InventarioCPR.Application.Categories;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace InventarioCPR.Tests;

/// <summary>Writes straight to PostgreSQL, without the application, so only the database can stop an invalid hierarchy.</summary>
public sealed class CategoryIntegrityTests
{
    private static async Task<int> Sql(DynamicCategoryTests.Fixture f, string sql, params object?[] values)
    {
        await using var pg = new NpgsqlConnection(f.Connection); await pg.OpenAsync();
        await using var command = new NpgsqlCommand(sql, pg);
        foreach (var value in values) command.Parameters.Add(new() { Value = value ?? DBNull.Value });
        return await command.ExecuteNonQueryAsync();
    }
    private static async Task<Guid> Category(DynamicCategoryTests.Fixture f, string name, Guid? parent = null)
    {
        var id = Guid.NewGuid();
        await Sql(f, "INSERT INTO equipment_categories(\"Id\",\"Name\",\"Code\",\"Icon\",\"TechnicalProfile\",\"IsActive\",\"Revision\",\"ParentId\") VALUES($1,$2,$3,'inventory','General',true,1,$4::uuid)", id, name, id.ToString("N").ToUpperInvariant(), parent);
        return id;
    }
    private static Task<int> Move(DynamicCategoryTests.Fixture f, Guid id, Guid? parent) => Sql(f, "UPDATE equipment_categories SET \"ParentId\"=$2::uuid WHERE \"Id\"=$1", id, parent);
    private static async Task<Guid> Asset(DynamicCategoryTests.Fixture f, Guid category)
    {
        var id = Guid.NewGuid();
        await Sql(f, "INSERT INTO equipment(\"Id\",\"Code\",\"CategoryId\",\"Name\",\"RegistrationState\",\"RequiresRegistrationPhoto\") VALUES($1,$2,$3,'Ficticio','Draft',true)", id, "INT_" + id.ToString("N")[..12], category);
        return id;
    }
    private static async Task Refused(Func<Task> action, string state = PostgresErrorCodes.CheckViolation)
        => Assert.Equal(state, (await Assert.ThrowsAsync<PostgresException>(action)).SqlState);
    private static async Task Edit(DynamicCategoryTests.Fixture f, Guid id, Func<CategoryEdit, CategoryEdit> change)
    {
        var c = (await f.Service.ListAsync()).Single(x => x.Id == id);
        await f.Service.SaveCategoryAsync(change(new(Guid.NewGuid(), id, c.Revision, c.Code, c.Name, c.Description, c.Icon, c.Profile, c.IsActive, c.AssetCodePrefix, c.ParentId)));
    }

    [CategoryLocalFact]
    public async Task DatabaseRefusesThirdLevelCyclesAndAssetsInAGroup()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var furniture = await Category(f, "Muebles"); var chairs = await Category(f, "Sillas", furniture); var office = await Category(f, "Oficina"); var keys = await Category(f, "Llaves");
        var asset = await Asset(f, keys);
        await Refused(() => Category(f, "Sillas plegables", chairs));
        await Refused(() => Move(f, furniture, chairs));            // Two-step cycle.
        await Refused(() => Move(f, furniture, furniture));         // Itself.
        await Refused(() => Move(f, furniture, office));            // It already has subcategories.
        await Refused(() => Category(f, "Llaves de sala", keys));   // It already has assets.
        await Refused(() => Asset(f, furniture));
        await Refused(() => Sql(f, "UPDATE equipment SET \"CategoryId\"=$2 WHERE \"Id\"=$1", asset, furniture));
        await Refused(() => Category(f, "Huérfana", Guid.NewGuid()), PostgresErrorCodes.ForeignKeyViolation);
        // Valid operations keep working, with the same identifiers.
        Assert.Equal(1, await Move(f, chairs, office)); await Asset(f, chairs); Assert.Equal(1, await Move(f, chairs, null)); Assert.Equal(1, await Move(f, chairs, furniture));
        Assert.Equal(1, await Sql(f, "UPDATE equipment SET \"CategoryId\"=$2 WHERE \"Id\"=$1", asset, chairs));
    }

    [CategoryLocalFact]
    public async Task SimultaneousOppositeMovesLeaveOneWinnerAndNeverACycle()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        for (var i = 0; i < 25; i++)
        {
            var a = await Category(f, "A" + i); var b = await Category(f, "B" + i);
            var errors = await Task.WhenAll(new[] { (a, b), (b, a) }.Select(async x => { try { await Move(f, x.Item1, x.Item2); return null; } catch (PostgresException e) { return e.SqlState; } }));
            Assert.Equal(PostgresErrorCodes.CheckViolation, Assert.Single(errors, e => e is not null)); // Refused by the rule, not by a deadlock.
        }
        using var db = f.Db(); Assert.Equal(25, await db.Categories.CountAsync(x => x.ParentId != null)); Assert.False(await db.Categories.AnyAsync(x => x.Parent!.ParentId != null));
    }

    [CategoryLocalFact]
    public async Task SimultaneousAssetAndSubcategoryNeverLeaveAnAssetInAGroup()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        for (var i = 0; i < 25; i++)
        {
            var main = await Category(f, "Principal " + i);
            async Task<bool> Try(Func<Task> action) { try { await action(); return true; } catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.CheckViolation) { return false; } }
            Assert.Single(await Task.WhenAll(Try(() => Asset(f, main)), Try(() => Category(f, "Hija", main))), true);
        }
    }

    [CategoryLocalFact]
    public async Task StaleSnapshotsCannotChangeTheHierarchy()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create(); var a = await Category(f, "A"); var b = await Category(f, "B");
        await Refused(() => Sql(f, $"BEGIN ISOLATION LEVEL REPEATABLE READ; UPDATE equipment_categories SET \"ParentId\"='{a}' WHERE \"Id\"='{b}'; COMMIT"), "25001");
        Assert.Equal(1, await Move(f, b, a));
    }

    [CategoryLocalFact]
    public async Task MovingOrRenamingACategoryDoesNotRewriteRecordedClassification()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var furniture = await f.Category("", "Muebles"); var office = await f.Category("", "Oficina"); var chairs = await f.Category("", "Sillas"); await Edit(f, chairs, c => c with { ParentId = furniture });
        var asset = await f.Final(await f.Input(chairs)); // The form has no fields; the classification is recorded anyway.
        Assert.Equal("Muebles › Sillas", Assert.Single(await f.Service.HistoryAsync(asset)).Category);
        await Edit(f, chairs, c => c with { ParentId = office }); await Edit(f, furniture, c => c with { Name = "Mobiliario" }); await Edit(f, chairs, c => c with { Name = "Asientos" });
        await f.Field(chairs, "color", TechnicalValueKind.Text);
        var opened = (await f.Inventory.GetAsync(asset))!.Input; opened.UpdateCharacteristics = true; opened.Characteristics = [new() { Key = "color", Value = "Gris" }]; await f.Inventory.SaveAsync(opened, asset);
        Assert.Equal(["Oficina › Asientos", "Muebles › Sillas"], (await f.Service.HistoryAsync(asset)).Select(x => x.Category));
        // Reclassifying records both ends; nobody can supply the names by hand.
        var keys = await f.Category("", "Llaves"); await f.Service.ReclassifyAsync(Guid.NewGuid(), await f.Service.PreviewReclassificationAsync(asset, keys), [], "Motivo");
        Assert.Equal("Llaves", (await f.Service.HistoryAsync(asset))[0].Category);
        using var db = f.Db(); var move = await db.Operations.SingleAsync(x => x.Action == "CategoryChange"); Assert.Contains("Asientos", move.BeforeJson); Assert.Contains("Llaves", move.AfterJson);
        await Sql(f, "INSERT INTO asset_characteristic_revisions(\"Id\",\"EquipmentId\",\"CategoryId\",\"Revision\",\"RecordedAtUtc\",\"ActorId\",\"ActorName\",\"CategoryName\",\"MainCategoryName\") VALUES($1,$2,$3,99,now(),$1,'x','Inventada','Inventada')", Guid.NewGuid(), asset, keys);
        Assert.Equal("Llaves", (await f.Service.HistoryAsync(asset))[0].Category);
        await Assert.ThrowsAsync<PostgresException>(() => Sql(f, "UPDATE asset_characteristic_revisions SET \"CategoryName\"='Otra'"));
    }

    [CategoryLocalFact]
    public async Task OlderRecordsAreRebuiltOnlyFromSavedMovements()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var furniture = await f.Category("", "Muebles"); var office = await f.Category("", "Oficina"); var chairs = await f.Category("", "Sillas"); var asset = await Asset(f, chairs);
        async Task Old(int revision) // As written by a version without the snapshot.
        {
            await Sql(f, "ALTER TABLE asset_characteristic_revisions DISABLE TRIGGER characteristic_category_snapshot");
            await Sql(f, "INSERT INTO asset_characteristic_revisions(\"Id\",\"EquipmentId\",\"CategoryId\",\"Revision\",\"RecordedAtUtc\",\"ActorId\",\"ActorName\") VALUES($1,$2,$3,$4,$5,$1,'Anterior')", Guid.NewGuid(), asset, chairs, revision, DateTimeOffset.UtcNow);
            await Sql(f, "ALTER TABLE asset_characteristic_revisions ENABLE TRIGGER characteristic_category_snapshot"); await Task.Delay(5);
        }
        await Old(1); await Edit(f, chairs, c => c with { ParentId = furniture }); await Task.Delay(5);
        await Old(2); await Edit(f, furniture, c => c with { Name = "Mobiliario" }); await Task.Delay(5);
        await Old(3); await Edit(f, chairs, c => c with { ParentId = office, Name = "Asientos" });
        Assert.Equal(["Mobiliario › Sillas", "Muebles › Sillas", "Sillas"], (await f.Service.HistoryAsync(asset)).Select(x => x.Category));
        // A change made outside the application breaks the chain: say it is unknown, do not guess.
        await Sql(f, "UPDATE equipment_categories SET \"Name\"='Cambiada por fuera' WHERE \"Id\"=$1", chairs);
        Assert.All(await f.Service.HistoryAsync(asset), x => Assert.Equal(ClassificationHistory.Unknown, x.Category));
    }

    [CategoryLocalFact]
    public async Task UpgradeKeepsEveryRowIsRepeatableStopsOnConflictsAndCannotBeUndone()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create(false); using var db = f.Db(); var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261210151642_CategoryParents");
        var main = await Category(f, "Muebles"); var chairs = await Category(f, "Sillas", main); var asset = await Asset(f, chairs); var bad = await Category(f, "Tercer nivel", chairs);
        var script = await File.ReadAllTextAsync(Path.Combine(Source.Root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", "OperationalReadiness.review.sql"));
        await Assert.ThrowsAsync<PostgresException>(() => Sql(f, script)); // Reported, not repaired.
        Assert.Collection(await db.Database.GetPendingMigrationsAsync(),
            x => Assert.EndsWith("_OperationalReadiness", x), x => Assert.EndsWith("_SerialIllegible", x),
            x => Assert.EndsWith("_InventoryColumnPreferences", x), x => Assert.EndsWith("_MaintenanceModule", x),
            x => Assert.EndsWith("_MaintenanceUploadJournal", x));
        await Move(f, bad, null); await Sql(f, "INSERT INTO asset_characteristic_revisions(\"Id\",\"EquipmentId\",\"CategoryId\",\"Revision\",\"RecordedAtUtc\",\"ActorId\",\"ActorName\") VALUES($1,$2,$3,1,now(),$1,'Anterior')", Guid.NewGuid(), asset, chairs);
        await Sql(f, script); await Sql(f, script);
        Assert.Collection(await db.Database.GetPendingMigrationsAsync(),
            x => Assert.EndsWith("_SerialIllegible", x), x => Assert.EndsWith("_InventoryColumnPreferences", x), x => Assert.EndsWith("_MaintenanceModule", x),
            x => Assert.EndsWith("_MaintenanceUploadJournal", x));
        var serial = await File.ReadAllTextAsync(Path.Combine(Source.Root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", "SerialIllegible.review.sql"));
        await Sql(f, serial); await Sql(f, serial);
        Assert.Collection(await db.Database.GetPendingMigrationsAsync(),
            x => Assert.EndsWith("_InventoryColumnPreferences", x), x => Assert.EndsWith("_MaintenanceModule", x),
            x => Assert.EndsWith("_MaintenanceUploadJournal", x));
        var columns = await File.ReadAllTextAsync(Path.Combine(Source.Root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", "InventoryColumnPreferences.review.sql"));
        await Sql(f, columns); await Sql(f, columns);
        var maintenance = await File.ReadAllTextAsync(Path.Combine(Source.Root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", "MaintenanceModule.review.sql"));
        await Sql(f, maintenance); await Sql(f, maintenance);
        var journal = await File.ReadAllTextAsync(Path.Combine(Source.Root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", "MaintenanceUploadJournal.review.sql"));
        await Sql(f, journal); await Sql(f, journal);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync()); Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(main, (await db.Categories.SingleAsync(x => x.Id == chairs)).ParentId); Assert.Equal(chairs, (await db.Equipment.SingleAsync()).CategoryId);
        Assert.Null((await db.CharacteristicRevisions.SingleAsync()).CategoryName); // History is not invented.
        db.DatabaseIdentities.Add(new() { DatabaseId = Guid.NewGuid(), Environment = DatabaseIdentity.Production, CreatedAtUtc = DateTimeOffset.UtcNow }); await db.SaveChangesAsync();
        foreach (var attempt in new[] { "UPDATE database_identity SET \"Environment\"='Pruebas'", "DELETE FROM database_identity", "TRUNCATE database_identity", "INSERT INTO database_identity VALUES(2,gen_random_uuid(),'Pruebas',now())" })
            await Assert.ThrowsAsync<PostgresException>(() => Sql(f, attempt));
        await Assert.ThrowsAnyAsync<Exception>(() => migrator.MigrateAsync("20261210151642_CategoryParents"));
        Assert.Equal(DatabaseIdentity.Production, (await f.Db().DatabaseIdentities.SingleAsync()).Environment);
    }
}

internal static class Source
{
    /// <summary>Folder that contains the solution.</summary>
    public static string Root { get; } = Find();
    private static string Find()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "InventarioCPR.slnx"))) folder = Directory.GetParent(folder)?.FullName ?? throw new InvalidOperationException("No se encontró la solución.");
        return folder;
    }
}
