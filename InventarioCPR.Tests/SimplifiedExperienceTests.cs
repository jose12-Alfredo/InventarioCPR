using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class SimplifiedExperienceTests
{
    [CategoryLocalFact]
    public async Task DifferentLibraryIdentitiesWithSameNamesDoNotMergeWhenAddedToOneCategory()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var category=await f.Category("","Catálogo");
        for(var i=0;i<2;i++)await f.Service.SaveLibraryAsync(new(Guid.NewGuid(),Guid.NewGuid(),0,"","Color",new(){Label="Color"}));
        var entries=(await f.Service.LibraryAsync()).Where(l=>l.Name=="Color").ToArray();Assert.Equal(2,entries.Length);
        foreach(var entry in entries){var s=await f.Service.SchemaAsync(category);await f.Service.BindAsync(Guid.NewGuid(),category,s.Category.Revision,entry.Specification,entry.IdentityId,entry.Revision);}
        var fields=(await f.Service.SchemaAsync(category)).Fields;Assert.Equal(2,fields.Count);Assert.Equal(2,fields.Select(d=>d.Key).Distinct().Count());Assert.Equal(2,fields.Select(d=>d.LibraryId).Distinct().Count());
    }
    [CategoryLocalFact]
    public async Task NamesOnlyGenerateStableScopedKeysAndOptionsAndLostResponseRetriesDoNotDuplicate()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var category=Guid.NewGuid();var request=Guid.NewGuid();
        var command=new CategoryEdit(request,category,0,"","Llaves",null,"inventory","General",true);
        await f.Service.SaveCategoryAsync(command);await f.Service.SaveCategoryAsync(command);
        var schema=await f.Service.SchemaAsync(category);Assert.NotEmpty(schema.Category.Code);
        var spec=new FormSpecification{Label="Tipo de llave",ValueKind=TechnicalValueKind.Select,Options=[new("","Puerta"),new("","Puerta"),new("","Vehículo")]};
        request=Guid.NewGuid();await f.Service.BindAsync(request,category,schema.Category.Revision,spec);await f.Service.BindAsync(request,category,schema.Category.Revision,spec);
        Assert.Equal("",spec.Key);schema=await f.Service.SchemaAsync(category);var first=Assert.Single(schema.Fields);Assert.Equal(3,first.Options.Select(o=>o.Key).Distinct().Count());
        await f.Service.BindAsync(Guid.NewGuid(),category,schema.Category.Revision,new(){Label="Tipo de llave"});schema=await f.Service.SchemaAsync(category);Assert.Equal(2,schema.Fields.Select(d=>d.Key).Distinct().Count());
        await f.Service.BindAsync(Guid.NewGuid(),category,schema.Category.Revision,new(){Key=first.Key,Label="Tipo renombrado",ValueKind=first.ValueKind,Options=first.Options.Select(o=>new OptionEdit(o.Key,o.Label+" revisada")).ToList()});
        var updated=(await f.Service.SchemaAsync(category)).Fields.Single(d=>d.Key==first.Key);Assert.Equal(first.Options.Select(o=>o.Key).Order(),updated.Options.Select(o=>o.Key).Order());
    }

    [CategoryLocalFact]
    public async Task ReusableGroupsAndDuplicationNeedNamesOnlyAndRetainBindings()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var category=await f.Category("","Categoría");var identity=Guid.NewGuid();var request=Guid.NewGuid();
        var edit=new LibraryEdit(request,identity,0,"","Baterías",new(){Label="Baterías",Kind=FormKinds.Group,Repeatable=true,Children=[new(){Label="Serie"},new(){Label="Serie"}]});
        await f.Service.SaveLibraryAsync(edit);await f.Service.SaveLibraryAsync(edit);var item=(await f.Service.LibraryAsync()).Single(l=>l.IdentityId==identity);Assert.NotEmpty(item.Code);Assert.Equal(2,item.Specification.Children.Select(c=>c.Key).Distinct().Count());
        var schema=await f.Service.SchemaAsync(category);await f.Service.BindAsync(Guid.NewGuid(),category,schema.Category.Revision,item.Specification,item.IdentityId,item.Revision);schema=await f.Service.SchemaAsync(category);
        var copy=await f.Service.DuplicateAsync(Guid.NewGuid(),category,schema.Category.Revision,Guid.NewGuid(),"","Copia");var duplicated=await f.Service.SchemaAsync(copy);Assert.Equal(schema.Fields.Select(d=>d.Key),duplicated.Fields.Select(d=>d.Key));Assert.All(duplicated.Fields,d=>Assert.Equal(identity,d.LibraryId));
    }

    [CategoryLocalFact]
    public async Task ConcurrentAutomaticAndManualCodesAreGloballyUniqueAndRetriesKeepAssignedCode()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var category=await f.Category("","Activos");var other=await f.Category("","Otros activos");
        var manual=await f.Input(category);manual.Code="EQ-00001";await f.Draft(manual);
        var tasks=Enumerable.Range(0,20).Select(async i=>{var input=await f.Input(i%2==0?category:other);input.Code="";input.AutoGenerateCode=true;var id=Guid.NewGuid();await f.Inventory.SaveDraftAsync(input,id,0);await f.Inventory.SaveDraftAsync(input,id,0);return (await f.Inventory.GetAsync(id))!.Input.Code;});
        var codes=await Task.WhenAll(tasks);Assert.Equal(20,codes.Distinct().Count());Assert.DoesNotContain("EQ-00001",codes);Assert.All(codes,c=>Assert.StartsWith("EQ-",c));
        using var db=f.Db();Assert.Equal(21,await db.Equipment.CountAsync());Assert.Equal(21,await db.Set<InventarioCPR.Infrastructure.Persistence.AssetCodeReservation>().CountAsync());
        var old=await f.Input(category);old.Code="EQ_1";var oldId=await f.Draft(old);Assert.Equal("EQ_1",(await f.Inventory.GetAsync(oldId))!.Input.Code);
    }

    [CategoryLocalFact]
    public async Task CategoryPrefixesApplyOnlyToNewAllocationsAndRetiredCodesCannotBeReused()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var c=await f.Category("","Sillas");var s=await f.Service.SchemaAsync(c);await f.Service.SaveCategoryAsync(new(Guid.NewGuid(),c,s.Category.Revision,s.Category.Code,s.Category.Name,null,"inventory","General",true,"SIL"));
        var input=await f.Input(c);input.Code="";input.AutoGenerateCode=true;var id=await f.Draft(input);Assert.Equal("SIL-00001",(await f.Inventory.GetAsync(id))!.Input.Code);
        s=await f.Service.SchemaAsync(c);await f.Service.SaveCategoryAsync(new(Guid.NewGuid(),c,s.Category.Revision,s.Category.Code,s.Category.Name,null,"inventory","General",true,"ESC"));
        var reopened=(await f.Inventory.GetAsync(id))!;reopened.Input.Name="Nombre editado";await f.Inventory.SaveDraftAsync(reopened.Input,id,1);Assert.Equal("SIL-00001",(await f.Inventory.GetAsync(id))!.Input.Code);
        var next=await f.Input(c);next.Code="";next.AutoGenerateCode=true;Assert.Equal("ESC-00001",(await f.Inventory.GetAsync(await f.Draft(next)))!.Input.Code);
        using var db=f.Db();await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM equipment WHERE \"Id\"={id}");var reuse=await f.Input(c);reuse.Code="SIL-00001";await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Draft(reuse));
    }

    [CategoryLocalFact]
    public async Task HighManualNumbersAdvanceWatermarkAndGlobalManualAutomaticRaceHasOneOwner()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var category=await f.Category("","Concurrencia");
        var high=await f.Input(category);high.Code="EQ-20000";await f.Draft(high);
        var lower=await f.Input(category);lower.Code="EQ-00001";await f.Draft(lower);
        var automatic=await f.Input(category);automatic.Code="";automatic.AutoGenerateCode=true;
        Assert.Equal("EQ-20001",(await f.Inventory.GetAsync(await f.Draft(automatic)))!.Input.Code);
        async Task<string?> Save(bool auto){var input=await f.Input(category);input.Code=auto?"":"EQ-20002";input.AutoGenerateCode=auto;try{return (await f.Inventory.GetAsync(await f.Draft(input)))!.Input.Code;}catch(InventoryValidationException){return null;}}
        var saved=await Task.WhenAll(Save(true),Save(false));Assert.Equal(saved.Count(x=>x is not null),saved.Where(x=>x is not null).Distinct().Count());
        using var db=f.Db();Assert.Equal(1,await db.Equipment.CountAsync(e=>e.Code=="EQ-20002"));
        await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlRawAsync("UPDATE asset_code_counters SET \"LastValue\"=0"));
    }

    [CategoryLocalFact]
    public async Task MigrationReservesLegacySpellingsAndKeepsPhotoRequirementForAutomaticAssets()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create(false);using var db=f.Db();var migrator=db.GetService<IMigrator>();await migrator.MigrateAsync("20261130165025_ConfigurableCategoryForms");var category=Guid.NewGuid();var asset=Guid.NewGuid();await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment_categories (\"Id\",\"Code\",\"Name\") VALUES ({category},'OLD','Anterior')");await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment (\"Id\",\"Code\",\"Name\",\"CategoryId\") VALUES ({asset},'EQ_1','Anterior',{category})");await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment (\"Id\",\"Code\",\"Name\",\"CategoryId\") VALUES ({Guid.NewGuid()},'EQ-00047','Anterior numerado',{category})");
        var sql=File.ReadAllText(Path.Combine(Path.GetDirectoryName(Source())!,"..","InventarioCPR","Infrastructure","Persistence","Migrations","SimplifiedInventoryExperience.review.sql"));
        Assert.Equal(migrator.GenerateScript("20261130165025_ConfigurableCategoryForms","20261201144321_SimplifiedInventoryExperience",MigrationsSqlGenerationOptions.Idempotent).Replace("\r\n","\n").Trim(),sql.Replace("\r\n","\n").Trim());
        await db.Database.OpenConnectionAsync();await using(var execute=new NpgsqlCommand(sql,(NpgsqlConnection)db.Database.GetDbConnection())){await execute.ExecuteNonQueryAsync();await execute.ExecuteNonQueryAsync();}
        await db.Database.MigrateAsync(); // Current model includes the later optional-organization extension.
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());Assert.False(db.Database.HasPendingModelChanges());Assert.Equal("EQ_1",(await db.Equipment.SingleAsync(e=>e.Id==asset)).Code);Assert.Equal(2,await db.Set<InventarioCPR.Infrastructure.Persistence.AssetCodeReservation>().CountAsync());
        var input=await f.Input(category);input.Code="";input.AutoGenerateCode=true;var draft=await f.Draft(input);Assert.Equal("EQ-00048",(await f.Inventory.GetAsync(draft))!.Input.Code);Assert.False((await f.Inventory.GetRegistrationReadinessAsync(draft)).CanFinalize);await f.Photo(draft);await f.Inventory.FinalizeRegistrationAsync(draft,1);Assert.False((await f.Inventory.GetAsync(draft))!.IsDraft);
    }
    private static string Source([System.Runtime.CompilerServices.CallerFilePath]string path="")=>path;
}
