using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class ConfigurableFormTests
{
    [CategoryLocalFact]
    public async Task LaptopStartsEmptyAndOnlyExplicitBrandModelScreenAppearThenRamAndDrivesCanBeAdded()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var c=await f.Category("LAPTOP_NEW","Laptop","Computer");Assert.Empty((await f.Service.SchemaAsync(c)).Fields);
        await Bind(f,c,new(){Key="marca",Label="Marca",Kind=FormKinds.Brand});await Bind(f,c,new(){Key="modelo",Label="Modelo",Kind=FormKinds.Model});await Bind(f,c,new(){Key="pantalla",Label="Pantalla",ValueKind=TechnicalValueKind.Number,Unit="pulgadas",Minimum=1});
        var s=await f.Service.SchemaAsync(c);Assert.Equal(new[]{FormKinds.Brand,FormKinds.Model,FormKinds.Simple},s.Fields.Select(d=>d.ControlKind));
        var input=await f.Input(c);input.ExplicitSpecificWrites=true;input.SpecificWrites=[FormKinds.Brand,FormKinds.Model];input.Brand="Marca ficticia";input.Model="Modelo ficticio";input.Characteristics=[new(){Key="pantalla",Value="15.6"}];var id=await f.Final(input);
        using(var db=f.Db())Assert.Empty(await db.TechnicalConfigurations.ToListAsync());
        await Bind(f,c,new(){Key="ram",Label="RAM",Kind=FormKinds.Ram});await Bind(f,c,new(){Key="discos",Label="Discos",Kind=FormKinds.Storage});
        var edit=(await f.Inventory.GetAsync(id))!.Input;edit.ExplicitSpecificWrites=true;edit.SpecificWrites=[FormKinds.Ram,FormKinds.Storage];edit.TotalRamGb=16;edit.RamModulesComplete=true;edit.RamModules=[new(){CapacityGb=8},new(){CapacityGb=8}];edit.StorageUnits=[new(){Technology="SSD",Interface="NVMe",Capacity=512,Unit="GB"},new(){Technology="HDD",Capacity=1,Unit="TB"}];await f.Inventory.SaveAsync(edit,id);
        var loaded=(await f.Inventory.GetAsync(id))!;Assert.Equal(2,loaded.Input.RamModules.Count);Assert.Equal(2,loaded.Input.StorageUnits.Count);Assert.Equal(16,loaded.Input.TotalRamGb);Assert.Equal(input.Code,loaded.Input.Code);Assert.NotNull(loaded.PhotoUrl);
    }

    [CategoryLocalFact]
    public async Task DisabledRamAndDiskMetadataSurviveEditingProcessorAndRejectWritesToHiddenBlocks()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var c=await f.Category("TECH","Cualquier nombre");await Bind(f,c,new(){Key="cpu",Label="Procesador",Kind=FormKinds.Processor});await Bind(f,c,new(){Key="memoria",Label="RAM",Kind=FormKinds.Ram});await Bind(f,c,new(){Key="unidades",Label="Discos",Kind=FormKinds.Storage});
        var input=await f.Input(c);input.ProcessorName="CPU original";input.TotalRamGb=16;input.RamModules=[new(){CapacityGb=8}];input.StorageUnits=[new(){Technology="SSD",Capacity=512,Unit="GB"}];var id=await f.Final(input);
        using(var db=f.Db()){var ram=await db.RamModules.SingleAsync();ram.SerialNumber="RAM-SERIAL";ram.Technology="DDR4";ram.Slot=4;var drive=await db.StorageUnits.SingleAsync();drive.SerialNumber="DRIVE-SERIAL";drive.Position=3;await db.SaveChangesAsync();}
        await Bind(f,c,new(){Key="memoria",Label="RAM",Kind=FormKinds.Ram,Active=false});await Bind(f,c,new(){Key="unidades",Label="Discos",Kind=FormKinds.Storage,Active=false});
        var edit=(await f.Inventory.GetAsync(id))!.Input;edit.ExplicitSpecificWrites=true;edit.SpecificWrites=[FormKinds.Processor];edit.ProcessorName="CPU revisada";edit.TotalRamGb=null;edit.RamModules=[];edit.StorageUnits=[];await f.Inventory.SaveAsync(edit,id);
        var after=(await f.Inventory.GetAsync(id))!;Assert.Equal(16,after.Input.TotalRamGb);Assert.Single(after.Input.RamModules);Assert.Single(after.Input.StorageUnits);Assert.Equal("CPU revisada",after.Input.ProcessorName);
        using(var db=f.Db()){var revisions=await db.TechnicalConfigurations.Include(t=>t.RamModules).Include(t=>t.StorageUnits).OrderBy(t=>t.Revision).ToListAsync();Assert.Equal(2,revisions.Count);Assert.All(revisions,t=>{Assert.Equal("RAM-SERIAL",t.RamModules.Single().SerialNumber);Assert.Equal(4,t.RamModules.Single().Slot);Assert.Equal("DRIVE-SERIAL",t.StorageUnits.Single().SerialNumber);Assert.Equal(3,t.StorageUnits.Single().Position);});}
        edit=after.Input;edit.ExplicitSpecificWrites=true;edit.SpecificWrites=[FormKinds.Ram];edit.TotalRamGb=32;await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.SaveAsync(edit,id));
    }

    [CategoryLocalFact]
    public async Task ReusableLibraryVersionsApplyOnlyToChosenCategoriesAndDuplicationCopiesNoAssets()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var a=await f.Category("ONE","Primera");var b=await f.Category("TWO","Segunda");var identity=Guid.NewGuid();var spec=new FormSpecification{Key="color",Label="Color",MaxLength=30};
        await f.Service.SaveLibraryAsync(new(Guid.NewGuid(),identity,0,"COLOR","Color reutilizable",spec));foreach(var c in new[]{a,b}){var schema=await f.Service.SchemaAsync(c);await f.Service.BindAsync(Guid.NewGuid(),c,schema.Category.Revision,spec,identity,1);}
        var input=await f.Input(a);input.Characteristics=[new(){Key="color",Value="Azul"}];await f.Final(input);spec.MaxLength=5;await f.Service.SaveLibraryAsync(new(Guid.NewGuid(),identity,1,"COLOR","Color reutilizable",spec));
        Assert.Equal(30,(await f.Service.SchemaAsync(a)).Fields.Single().MaxLength);Assert.Equal(30,(await f.Service.SchemaAsync(b)).Fields.Single().MaxLength);
        var s=await f.Service.SchemaAsync(a);await f.Service.BindAsync(Guid.NewGuid(),a,s.Category.Revision,spec,identity,2);Assert.Equal(5,(await f.Service.SchemaAsync(a)).Fields.Single().MaxLength);Assert.Equal(30,(await f.Service.SchemaAsync(b)).Fields.Single().MaxLength);
        var group=Group(true);await Bind(f,a,group);s=await f.Service.SchemaAsync(a);var target=await f.Service.DuplicateAsync(Guid.NewGuid(),a,s.Category.Revision,Guid.NewGuid(),"COPY","Copia");var copy=await f.Service.SchemaAsync(target);
        Assert.Equal(s.Fields.Select(d=>(d.Key,d.ControlKind,d.SortOrder,d.MaxLength,d.IsRepeatable,d.IsRequired)),copy.Fields.Select(d=>(d.Key,d.ControlKind,d.SortOrder,d.MaxLength,d.IsRepeatable,d.IsRequired)));Assert.All(copy.Fields,d=>Assert.DoesNotContain(s.Fields,o=>o.Id==d.Id));
        using var db=f.Db();Assert.False(await db.Equipment.AnyAsync(e=>e.CategoryId==target));Assert.False(await db.CharacteristicRevisions.AnyAsync(r=>r.CategoryId==target));
    }

    [CategoryLocalFact]
    public async Task ReopenedDraftRetainsConfiguredValuesEvenWhenOnlyAnUnrelatedFieldChanges()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var c=await f.Category("RESUME","Reanudable");await Bind(f,c,new(){Key="marca",Label="Marca",Kind=FormKinds.Brand});await Bind(f,c,new(){Key="ram",Label="RAM",Kind=FormKinds.Ram});
        var input=await f.Input(c);input.ExplicitSpecificWrites=true;input.SpecificWrites=[FormKinds.Brand,FormKinds.Ram];input.Brand="Marca guardada en borrador";input.TotalRamGb=16;var id=await f.Draft(input);await f.Photo(id);
        var reopened=(await f.Inventory.GetAsync(id))!;reopened.Input.SpecificWrites=[];reopened.Input.Name="Nombre corregido";await f.Inventory.SaveDraftAsync(reopened.Input,id,1);await f.Inventory.FinalizeRegistrationAsync(id,2);
        var loaded=(await f.Inventory.GetAsync(id))!.Input;Assert.Equal("Marca guardada en borrador",loaded.Brand);Assert.Equal(16,loaded.TotalRamGb);
    }

    [CategoryLocalFact]
    public async Task NormalAndRepeatedGroupsKeepOccurrenceIdentityAndHistoricalRemovedRows()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var c=await f.Category("GENERAL","Con grupos");await Bind(f,c,Group(true));await Bind(f,c,new(){Key="garantia",Label="Garantía",Kind=FormKinds.Group,MaxItems=1,Children=[new(){Key="fecha",Label="Fecha",ValueKind=TechnicalValueKind.Date}]});
        var first=Guid.NewGuid();var second=Guid.NewGuid();var input=await f.Input(c);input.CharacteristicGroups=[new(){Key="baterias",Rows=[new(){Id=first,Values=[new(){Key="baterias__capacidad",Value="10"}]},new(){Id=second,Values=[new(){Key="baterias__capacidad",Value="20"}]}]},new(){Key="garantia",Rows=[new(){Values=[new(){Key="garantia__fecha",Value="2026-11-30"}]}]}];var id=await f.Final(input);
        var edit=(await f.Inventory.GetAsync(id))!.Input;Assert.Equal(new[]{first,second},edit.CharacteristicGroups.Single(g=>g.Key=="baterias").Rows.Select(r=>r.Id));edit.UpdateCharacteristics=true;edit.CharacteristicGroups.Single(g=>g.Key=="baterias").Rows.RemoveAt(0);await f.Inventory.SaveAsync(edit,id);
        Assert.Equal(second,(await f.Inventory.GetAsync(id))!.Input.CharacteristicGroups.Single(g=>g.Key=="baterias").Rows.Single().Id);
        using(var db=f.Db()){Assert.Equal(5,await db.CharacteristicGroupRows.CountAsync());Assert.Equal(5,await db.CharacteristicValues.CountAsync());}
        var disabled=Group(true);disabled.Active=false;await Bind(f,c,disabled);edit=(await f.Inventory.GetAsync(id))!.Input;edit.UpdateCharacteristics=true;edit.CharacteristicGroups.RemoveAll(g=>g.Key=="baterias");await f.Inventory.SaveAsync(edit,id);Assert.Equal(second,(await f.Inventory.GetAsync(id))!.Input.CharacteristicGroups.Single(g=>g.Key=="baterias").Rows.Single().Id);
        Assert.Contains((await f.Service.HistoryAsync(id)).SelectMany(h=>h.Values),v=>v.Value=="10");
    }

    [CategoryLocalFact]
    public async Task GroupsValidateTypesCardinalityPermissionsAndForeignOccurrenceReferences()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var c=await f.Category("VALIDATE","Validaciones");var group=Group(true);group.Required=true;group.MinItems=1;group.MaxItems=2;await Bind(f,c,group);
        var missing=await f.Input(c);var id=await f.Draft(missing);await f.Photo(id);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(id,1));
        missing.CharacteristicGroups=[new(){Key="baterias",Rows=[new(){Values=[new(){Key="baterias__capacidad",Value="mal"}]}]}];await f.Inventory.SaveDraftAsync(missing,id,1);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(id,2));
        var nested=Group(false);nested.Children=[Group(false)];await Assert.ThrowsAsync<InventoryValidationException>(()=>Bind(f,c,nested));
        f.Access.Write=false;await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.SaveLibraryAsync(new(Guid.NewGuid(),Guid.NewGuid(),0,"NO","Sin permiso",new(){Key="x",Label="X"})));f.Access.Write=true;
        await Assert.ThrowsAsync<InventoryValidationException>(()=>Bind(f,c,new(){Key="unknown",Label="Código arbitrario",Kind="JavaScript"}));
    }

    [CategoryLocalFact]
    public async Task ReclassificationUsesConfiguredRequirementsRatherThanProfileAndRetainsTechnicalSourceData()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create();var a=await f.Category("FROM","Origen","Computer");var b=await f.Category("TO","Destino","General");await Bind(f,a,new(){Key="ram",Label="RAM",Kind=FormKinds.Ram});await Bind(f,b,Group(true));
        var input=await f.Input(a);input.TotalRamGb=16;var id=await f.Final(input);var preview=await f.Service.PreviewReclassificationAsync(id,b);Assert.True(preview.Compatible);
        await f.Service.ReclassifyAsync(Guid.NewGuid(),preview,[],"Destino configurado",groups:[new(){Key="baterias",Rows=[new(){Values=[new(){Key="baterias__capacidad",Value="40"}]}]}]);
        var loaded=(await f.Inventory.GetAsync(id))!;Assert.Equal(input.Code,loaded.Input.Code);Assert.Equal(16,loaded.Input.TotalRamGb);Assert.Single(loaded.Input.CharacteristicGroups);Assert.NotNull(loaded.PhotoUrl);
    }

    [CategoryLocalFact]
    public async Task PreviousMigrationRemainsIntactAndNewMigrationBackfillsExplicitLegacyBlocksOnlyOnce()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create(false);using var db=f.Db();var migrator=db.GetService<IMigrator>();await migrator.MigrateAsync("20261127183955_DynamicAssetCategories");var id=Guid.NewGuid();await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment_categories (\"Id\",\"Code\",\"Name\",\"TechnicalProfile\") VALUES ({id},'LEGACY','Laptop anterior','Computer')");var asset=Guid.NewGuid();await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment (\"Id\",\"Code\",\"Name\",\"CategoryId\",\"RegistrationState\",\"RequiresRegistrationPhoto\") VALUES ({asset},'NO_CAMBIAR_CODIGO','Anterior',{id},'Definitive',false)");
        var generated=migrator.GenerateScript("20261127183955_DynamicAssetCategories","20261130165025_ConfigurableCategoryForms",MigrationsSqlGenerationOptions.Idempotent);
        var script=File.ReadAllText(Path.Combine(Path.GetDirectoryName(SourceFile())!,"..","InventarioCPR","Infrastructure","Persistence","Migrations","ConfigurableCategoryForms.review.sql"));
        Assert.Equal(generated.Replace("\r\n","\n").Trim(),script.Replace("\r\n","\n").Trim());await db.Database.ExecuteSqlRawAsync(script);await db.Database.ExecuteSqlRawAsync(script);
        await db.Database.MigrateAsync(); // Exercise this historical upgrade with the current application model.
        Assert.Equal(7,(await f.Service.SchemaAsync(id)).Fields.Count);Assert.Equal("NO_CAMBIAR_CODIGO",(await db.Equipment.SingleAsync()).Code);Assert.Equal(7,(await f.Service.LibraryAsync()).Count);Assert.Empty(await db.CharacteristicRevisions.ToListAsync());
        var newCategory=await f.Category("NEW","Laptop");Assert.Empty((await f.Service.SchemaAsync(newCategory)).Fields);Assert.False(db.Database.HasPendingModelChanges());
    }

    private static FormSpecification Group(bool repeatable)=>new(){Key="baterias",Label="Baterías",Kind=FormKinds.Group,Repeatable=repeatable,MaxItems=repeatable?5:1,Children=[new(){Key="capacidad",Label="Capacidad",ValueKind=TechnicalValueKind.Number,Unit="Wh",Minimum=1,Maximum=1000,Required=true}]};
    private static string SourceFile([System.Runtime.CompilerServices.CallerFilePath]string path="")=>path;
    private static async Task Bind(DynamicCategoryTests.Fixture f,Guid category,FormSpecification s){var schema=await f.Service.SchemaAsync(category);s.Order=schema.Fields.Count(x=>x.GroupKey==null)*10;await f.Service.BindAsync(Guid.NewGuid(),category,schema.Category.Revision,s);}
}
