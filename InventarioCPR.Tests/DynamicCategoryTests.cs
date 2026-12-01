using System.Collections.Concurrent;
using System.Security.Claims;
using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Categories;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Photos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Npgsql;
using SkiaSharp;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class CategoryLocalFactAttribute:FactAttribute
{
    public CategoryLocalFactAttribute(){if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("INVENTARIOCPR_CATEGORIES_LOCAL_POSTGRES")))Skip="Requiere PostgreSQL local desechable; nunca Neon.";}
}
public sealed class DynamicCategoryTests
{
    [CategoryLocalFact]
    public async Task AllEightTypesSurviveNewContextWithRealPhotoPipelineAndNoComputerConfiguration()
    {
        await using var f=await Fixture.Create();var c=await f.Category("SILLAS","Sillas ficticias");
        foreach(var kind in Enum.GetValues<TechnicalValueKind>())await f.Field(c,"field_"+kind.ToString().ToLowerInvariant(),kind,true);
        var input=await f.Input(c);input.Characteristics=Enum.GetValues<TechnicalValueKind>().Select(k=>new CharacteristicInput{Key="field_"+k.ToString().ToLowerInvariant(),Value=k switch{TechnicalValueKind.Text=>"Madera",TechnicalValueKind.LongText=>"Descripción larga",TechnicalValueKind.Integer=>"20",TechnicalValueKind.Number=>"125.25",TechnicalValueKind.Date=>"2026-11-27",TechnicalValueKind.Boolean=>"false",_=>null},Options=k is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect?["a"]:[]}).ToList();
        var id=await f.Draft(input);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(id,1));await f.Photo(id);
        await f.Inventory.FinalizeRegistrationAsync(id,1);var loaded=(await f.Inventory.GetAsync(id))!;
        Assert.False(loaded.IsDraft);Assert.Equal(8,loaded.Input.Characteristics.Count);Assert.Equal("false",loaded.Input.Characteristics.Single(v=>v.Key=="field_boolean").Value);
        using var db=f.Db();Assert.Empty(await db.TechnicalConfigurations.ToListAsync());Assert.Equal(8,await db.CharacteristicValues.CountAsync());
        Assert.Equal(125.25m,(await db.CharacteristicValues.SingleAsync(v=>v.DecimalValue!=null)).DecimalValue);Assert.Equal(new DateOnly(2026,11,27),(await db.CharacteristicValues.SingleAsync(v=>v.DateValue!=null)).DateValue);
        Assert.Equal(1,(await f.Inventory.ListAsync(category:c.ToString())).Total);Assert.Single(await f.Service.HistoryAsync(id));
    }

    [CategoryLocalFact]
    public async Task LimitsInvalidTypesSelectionsAndSpecializedDuplicatesAreRejected()
    {
        await using var f=await Fixture.Create();var c=await f.Category("FRIO","Heladeras ficticias");
        await f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,1,"capacidad","Capacidad",TechnicalValueKind.Number,Unit:"litros",Minimum:1,Maximum:500));
        var schema=await f.Service.SchemaAsync(c);await f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,schema.Category.Revision,"color","Color",TechnicalValueKind.Text,MaxLength:5));
        foreach(var value in new[]{"abc","0","501","1.12345"}){var input=await f.Input(c);input.Characteristics=[new(){Key="capacidad",Value=value}];var id=await f.Draft(input);await f.Photo(id);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(id,1));}
        var longText=await f.Input(c);longText.Characteristics=[new(){Key="color",Value="demasiado"}];var draft=await f.Draft(longText);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(draft,1));
        schema=await f.Service.SchemaAsync(c);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,schema.Category.Revision,"ram","RAM",TechnicalValueKind.Number)));
        await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,schema.Category.Revision,"capacidad","Capacidad",TechnicalValueKind.Text)));
        await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,schema.Category.Revision,"otro","Otro",TechnicalValueKind.Number,Minimum:50,Maximum:1)));
    }

    [CategoryLocalFact]
    public async Task RequiredFieldsAddedLaterDoNotBlockOldAssetsAndInactiveValuesRemainHistorical()
    {
        await using var f=await Fixture.Create();var c=await f.Category("MUEBLES","Muebles ficticios");await f.Field(c,"material",TechnicalValueKind.Text);
        var input=await f.Input(c);input.Characteristics=[new(){Key="material",Value="Madera"}];var id=await f.Final(input);
        await f.Field(c,"respaldo",TechnicalValueKind.Boolean,true);
        var edit=(await f.Inventory.GetAsync(id))!.Input;edit.UpdateCharacteristics=true;edit.Name="Silla con nombre corregido";await f.Inventory.SaveAsync(edit,id);
        Assert.False((await f.Inventory.GetAsync(id))!.IsDraft);
        var fresh=await f.Input(c);var freshId=await f.Draft(fresh);await f.Photo(freshId);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(freshId,1));
        var schema=await f.Service.SchemaAsync(c);await f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,schema.Category.Revision,"material","Material",TechnicalValueKind.Text,Active:false));
        edit=(await f.Inventory.GetAsync(id))!.Input;edit.UpdateCharacteristics=true;await f.Inventory.SaveAsync(edit,id);
        Assert.Equal("Madera",(await f.Inventory.GetAsync(id))!.Input.Characteristics.Single(x=>x.Key=="material").Value);
        edit=(await f.Inventory.GetAsync(id))!.Input;edit.UpdateCharacteristics=true;edit.Characteristics.Single(x=>x.Key=="material").Value="Plástico";
        await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.SaveAsync(edit,id));
        Assert.Contains((await f.Service.HistoryAsync(id)).SelectMany(x=>x.Values),v=>v.Value=="Madera");
    }

    [CategoryLocalFact]
    public async Task RetiredChoicesStayReadableButNewSelectionsAreRejectedAndStaleSchemaCannotFinalize()
    {
        await using var f=await Fixture.Create();var c=await f.Category("LISTAS","Listas ficticias");await f.Field(c,"material",TechnicalValueKind.Select);
        var input=await f.Input(c);input.Characteristics=[new(){Key="material",Options=["a"]}];var id=await f.Final(input);
        var stale=await f.Input(c);stale.Characteristics=[new(){Key="material",Options=["a"]}];var staleId=await f.Draft(stale);await f.Photo(staleId);
        var schema=await f.Service.SchemaAsync(c);await f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,schema.Category.Revision,"material","Material",TechnicalValueKind.Select,Options:[new("a","Anterior",false),new("b","Nueva")]));
        await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(staleId,1));
        var edit=(await f.Inventory.GetAsync(id))!.Input;edit.UpdateCharacteristics=true;await f.Inventory.SaveAsync(edit,id);
        Assert.Contains((await f.Service.HistoryAsync(id)).SelectMany(x=>x.Values),v=>v.Value=="Opción A");
        var bad=await f.Input(c);bad.Characteristics=[new(){Key="material",Options=["a"]}];var badId=await f.Draft(bad);await f.Photo(badId);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(badId,1));
        bad.Characteristics=[new(){Key="material",Options=["b"]}];await f.Inventory.SaveDraftAsync(bad,badId,1);await f.Inventory.FinalizeRegistrationAsync(badId,2);
    }

    [CategoryLocalFact]
    public async Task ReclassificationKeepsCodeHistoryPhotosCompaniesAndCustody()
    {
        await using var f=await Fixture.Create();var a=await f.Category("ORIGEN","Sillas");var b=await f.Category("DESTINO","Escritorios");await f.Field(a,"color",TechnicalValueKind.Text);await f.Field(b,"altura",TechnicalValueKind.Number,true);
        var input=await f.Input(a);input.Code="CODIGO_ORIGINAL_1";input.Characteristics=[new(){Key="color",Value="Azul"}];var id=await f.Final(input);
        var assignment=new AssignmentService(f.Factory,f.Access,f.Config);var company=await assignment.SaveDirectoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),DirectoryKind.Company,"Empresa ficticia",true,0));
        await assignment.ClassifyAsync(new(Guid.NewGuid(),id,0,company,null,null,null));
        var department=await assignment.SaveDirectoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),DirectoryKind.Department,"Departamento local",true,0));
        var area=await assignment.SaveDirectoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),DirectoryKind.Area,"Área local",true,0,department));
        var worker=await assignment.SaveDirectoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),DirectoryKind.Worker,"Custodio local",true,0,area,CanReceiveEquipment:true));
        await assignment.ExecuteAsync(new(Guid.NewGuid(),id,1,null,CustodyAction.Assign,worker,CustodyKind.Individual,null,DateTimeOffset.UtcNow,ConditionInspectorId:worker,DeliveryPhysicalCondition:"Bueno",DeliveryOperationalCondition:"Funcional"));
        var assigned=(await assignment.SummaryAsync(id))!;Assert.Equal(EquipmentAvailability.Occupied,assigned.Availability);
        var preview=await f.Service.PreviewReclassificationAsync(id,b);Assert.True(preview.Compatible);
        await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.ReclassifyAsync(Guid.NewGuid(),preview,[],"Cambio ficticio"));
        var request=Guid.NewGuid();List<CharacteristicInput> values=[new(){Key="altura",Value="70"}];await f.Service.ReclassifyAsync(request,preview,values,"Cambio ficticio");await f.Service.ReclassifyAsync(request,preview,values,"Cambio ficticio");
        var loaded=(await f.Inventory.GetAsync(id))!;Assert.Equal("CODIGO_ORIGINAL_1",loaded.Input.Code);Assert.Equal(b,loaded.Input.CategoryId);Assert.Equal(company,loaded.Assignment!.OwnerCompanyId);Assert.NotNull(loaded.PhotoUrl);
        Assert.Equal(assigned.CustodyId,loaded.Assignment.CustodyId);Assert.Equal(worker,loaded.Assignment.WorkerId);Assert.Equal(EquipmentAvailability.Occupied,loaded.Assignment.Availability);
        Assert.Contains((await f.Service.HistoryAsync(id)).SelectMany(x=>x.Values),v=>v.Value=="Azul");Assert.Equal(2,(await f.Service.HistoryAsync(id)).Count);
        using var db=f.Db();Assert.Single(await db.Operations.Where(x=>x.Action=="CategoryChange").ToListAsync());
    }

    [CategoryLocalFact]
    public async Task ConfiguredBlocksPreserveRamDrivesAndHistoryAndProfileCannotEnableHiddenFields()
    {
        await using var f=await Fixture.Create();var c=await f.Category("PC","Computadoras nuevas","Computer");
        foreach(var kind in new[]{FormKinds.Processor,FormKinds.Ram,FormKinds.Storage}){var schema=await f.Service.SchemaAsync(c);await f.Service.BindAsync(Guid.NewGuid(),c,schema.Category.Revision,new(){Key="configured_"+kind.ToLowerInvariant(),Label=FormKinds.Label(kind),Kind=kind});}
        var input=await f.Input(c);
        input.TotalRamGb=16;input.ProcessorName="CPU ficticia";input.StorageUnits=[new(){Technology="SSD",Capacity=512,Unit="GB"},new(){Technology="HDD",Capacity=1,Unit="TB"}];
        var id=await f.Final(input);var edit=(await f.Inventory.GetAsync(id))!.Input;edit.TotalRamGb=32;await f.Inventory.SaveAsync(edit,id);
        using(var db=f.Db()){Assert.Equal(2,await db.TechnicalConfigurations.CountAsync());Assert.Equal(4,await db.StorageUnits.CountAsync());}
        var general=await f.Category("SILLA","Silla");input=await f.Input(general);input.TechnicalProfile="Computer";input.TotalRamGb=16;var bad=await f.Draft(input);await f.Photo(bad);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.FinalizeRegistrationAsync(bad,1));
        Assert.True((await f.Service.PreviewReclassificationAsync(id,general)).Compatible); // A profile name no longer determines compatibility or visibility.
    }

    [CategoryLocalFact]
    public async Task CategoryActivationPermissionsConcurrencyIdentityAndDatabaseGuards()
    {
        await using var f=await Fixture.Create();var c=await f.Category("LIBRE","Catálogo libre");await f.Field(c,"color",TechnicalValueKind.Text);
        var category=(await f.Service.SchemaAsync(c)).Category;
        f.Access.Write=false;await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.SaveCategoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),0,"DENIED","No",null,"inventory","General",true)));f.Access.Write=true;
        var command=new CategoryEdit(Guid.NewGuid(),c,category.Revision,category.Code,"Renombrada",null,"inventory","General",true);await f.Service.SaveCategoryAsync(command);await f.Service.SaveCategoryAsync(command);
        await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.SaveCategoryAsync(command with{RequestId=Guid.NewGuid(),Name="Obsoleta"}));
        category=(await f.Service.SchemaAsync(c)).Category;await f.Service.SaveCategoryAsync(command with{RequestId=Guid.NewGuid(),ExpectedRevision=category.Revision,IsActive=false});
        var input=await f.Input(c);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Draft(input));
        using var db=f.Db();await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlRawAsync("DELETE FROM category_attribute_definitions"));await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlRawAsync("DELETE FROM equipment_categories"));
        Assert.Single(await db.Categories.ToListAsync());Assert.Equal(1,await db.CategoryAttributeDefinitions.CountAsync());
    }

    [CategoryLocalFact]
    public async Task ConcurrentCategoryChangesHaveOneWinnerAndAssetEditsRejectStaleValueSnapshots()
    {
        await using var f=await Fixture.Create();var c=await f.Category("CONCURRENT","Categoría concurrente");var s=await f.Service.SchemaAsync(c);
        async Task<bool> Attempt(string name){try{await f.Service.SaveCategoryAsync(new(Guid.NewGuid(),c,s.Category.Revision,s.Category.Code,name,null,"inventory","General",true));return true;}catch(InventoryValidationException){return false;}}
        Assert.Single(await Task.WhenAll(Attempt("Nombre A"),Attempt("Nombre B")),v=>v);
        await f.Field(c,"color",TechnicalValueKind.Text);var input=await f.Input(c);input.Characteristics=[new(){Key="color",Value="Rojo"}];var id=await f.Final(input);
        var first=(await f.Inventory.GetAsync(id))!.Input;var stale=(await f.Inventory.GetAsync(id))!.Input;first.UpdateCharacteristics=true;first.Characteristics.Single().Value="Azul";await f.Inventory.SaveAsync(first,id);
        stale.UpdateCharacteristics=true;stale.Characteristics.Single().Value="Verde";await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.SaveAsync(stale,id));
        Assert.Equal("Azul",(await f.Inventory.GetAsync(id))!.Input.Characteristics.Single().Value);Assert.Equal(2,(await f.Service.HistoryAsync(id)).Count);
    }

    [CategoryLocalFact]
    public async Task NumericChangesAndReorderRemainHistoricalAndSqlCannotAppendToCommittedSnapshots()
    {
        await using var f=await Fixture.Create();var c=await f.Category("CONTROL","Control");await f.Field(c,"peso",TechnicalValueKind.Number);await f.Field(c,"color",TechnicalValueKind.Text);
        var input=await f.Input(c);input.Characteristics=[new(){Key="peso",Value="50"},new(){Key="color",Value="Rojo"}];var id=await f.Final(input);
        var s=await f.Service.SchemaAsync(c);await f.Service.SaveFieldAsync(new(Guid.NewGuid(),c,s.Category.Revision,"peso","Peso",TechnicalValueKind.Number,Maximum:10));
        var edit=(await f.Inventory.GetAsync(id))!.Input;edit.UpdateCharacteristics=true;await f.Inventory.SaveAsync(edit,id); // Existing 50 is not rewritten to fit the new range.
        edit.Characteristics.Single(v=>v.Key=="peso").Value="20";await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Inventory.SaveAsync(edit,id));
        s=await f.Service.SchemaAsync(c);await f.Service.ReorderAsync(Guid.NewGuid(),c,s.Category.Revision,["color","peso"]);Assert.Equal("color",(await f.Service.SchemaAsync(c)).Fields.First().Key);
        using var db=f.Db();var snapshot=await db.CharacteristicRevisions.SingleAsync();var definition=await db.CategoryAttributeDefinitions.FirstAsync(d=>d.Key=="color");
        await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO asset_characteristic_values (\"Id\",\"RevisionId\",\"CategoryId\",\"DefinitionId\",\"TextValue\",\"IsSelection\") VALUES ({Guid.NewGuid()},{snapshot.Id},{c},{definition.Id},'No permitido',false)"));
        await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlRawAsync("UPDATE asset_characteristic_values SET \"TextValue\"='alterado' WHERE \"TextValue\" IS NOT NULL"));
        Assert.Single(await f.Service.HistoryAsync(id));Assert.Contains((await f.Service.HistoryAsync(id)).Single().Values,v=>v.Value=="50");
    }

    [CategoryLocalFact]
    public async Task UpgradePreservesLegacyIdsCodesTechnicalAttributesAndReviewedScriptRepeats()
    {
        await using var f=await Fixture.Create(false);using var db=f.Db();var migrator=db.GetService<IMigrator>();await migrator.MigrateAsync("20261116181150_CompaniesAndEquipmentCustodies");
        var category=Guid.NewGuid();var equipment=Guid.NewGuid();await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment_categories (\"Id\",\"Name\",\"TechnicalProfile\") VALUES ({category},'Laptop','Computer')");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO equipment (\"Id\",\"Code\",\"Name\",\"CategoryId\",\"RegistrationState\",\"RequiresRegistrationPhoto\") VALUES ({equipment},'LEGACY_CODE','Anterior',{category},'Definitive',false)");
        var definition=Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO category_attribute_definitions (\"Id\",\"CategoryId\",\"Key\",\"Revision\",\"Label\",\"ValueKind\") VALUES ({definition},{category},'legacy_detail',1,'Detalle histórico','Text')");
        db.TechnicalConfigurations.Add(new(){Id=Guid.NewGuid(),EquipmentId=equipment,CategoryId=category,Revision=1,EffectiveFromUtc=DateTimeOffset.UtcNow,ProcessorManufacturer="Fabricante previo",ProcessorModel="Modelo previo",TotalRamGb=16,
            StorageUnits=[new(){Id=Guid.NewGuid(),Position=3,Capacity=512,CapacityUnit="GB",Technology="SSD",SerialNumber="SERIE-DISCO-PREVIA"}],
            RamModules=[new(){Id=Guid.NewGuid(),Slot=2,CapacityGb=8,Technology="DDR4",SerialNumber="SERIE-RAM-PREVIA"}],
            AttributeValues=[new(){Id=Guid.NewGuid(),CategoryId=category,DefinitionId=definition,TextValue="Valor histórico no editable por el formulario"}]});
        await db.SaveChangesAsync();
        var script=migrator.GenerateScript("20261116181150_CompaniesAndEquipmentCustodies","20261127183955_DynamicAssetCategories",MigrationsSqlGenerationOptions.Idempotent);
        await db.Database.ExecuteSqlRawAsync(script);await db.Database.ExecuteSqlRawAsync(script);Assert.Contains("20261127183955_DynamicAssetCategories",await db.Database.GetAppliedMigrationsAsync());await db.Database.MigrateAsync();Assert.Empty(await db.Database.GetPendingMigrationsAsync());Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal("LEGACY_CODE",(await db.Equipment.SingleAsync()).Code);Assert.Equal(category,(await db.Equipment.SingleAsync()).CategoryId);Assert.StartsWith("CAT-",(await db.Categories.SingleAsync()).Code);
        Assert.Empty(await db.CharacteristicRevisions.ToListAsync());Assert.Equal("Computer",(await db.Categories.SingleAsync()).TechnicalProfile);
        var backfilled=(await f.Service.SchemaAsync(category)).Category;
        await f.Service.SaveCategoryAsync(new(Guid.NewGuid(),category,backfilled.Revision,backfilled.Code,"Laptop anterior renombrada",null,"laptop","Computer",true));
        Assert.Equal("LEGACY_CODE",(await db.Equipment.SingleAsync()).Code);
        var edit=(await f.Inventory.GetAsync(equipment))!.Input;edit.TotalRamGb=32;
        await f.Inventory.SaveAsync(edit,equipment);
        using var reopened=f.Db();var versions=await reopened.TechnicalConfigurations.Where(t=>t.EquipmentId==equipment).Include(t=>t.AttributeValues).Include(t=>t.RamModules).Include(t=>t.StorageUnits).OrderBy(t=>t.Revision).ToListAsync();
        Assert.Equal(2,versions.Count);Assert.All(versions,v=>{Assert.Equal("Fabricante previo",v.ProcessorManufacturer);Assert.Equal("Modelo previo",v.ProcessorModel);Assert.Equal("Valor histórico no editable por el formulario",Assert.Single(v.AttributeValues).TextValue);Assert.Equal(definition,Assert.Single(v.AttributeValues).DefinitionId);Assert.Equal("SERIE-RAM-PREVIA",Assert.Single(v.RamModules).SerialNumber);Assert.Equal(3,Assert.Single(v.StorageUnits).Position);});
        Assert.Equal(16,versions[0].TotalRamGb);Assert.Equal(32,versions[1].TotalRamGb);
    }

    internal sealed class Fixture:IAsyncDisposable
    {
        public AssignmentTests.TestAccess Access=new();public LocalPhotoStorage Storage=new();public IConfiguration Config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Inventory:ProductionWritesEnabled"]="true",["Inventory:PhotosEnabled"]="true",["Security:EnableIdentity"]="true"}).Build();
        public string Connection="",Admin="",Database="";public PooledDbContextFactory<InventoryDbContext> Factory=null!;public InventoryService Inventory=null!;public CategoryService Service=null!;public EquipmentPhotoService Photos=null!;
        public InventoryDbContext Db()=>new(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(Connection).Options);
        public static async Task<Fixture> Create(bool migrate=true){var f=new Fixture();var cs=new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("INVENTARIOCPR_CATEGORIES_LOCAL_POSTGRES"));if(cs.Host is not("127.0.0.1" or "localhost" or "::1")||cs.Database!="postgres")throw new InvalidOperationException("Solo PostgreSQL loopback desechable.");cs.Pooling=false;f.Admin=cs.ConnectionString;f.Database="inventariocpr_categories_test_"+Guid.NewGuid().ToString("N");await using var pg=new NpgsqlConnection(f.Admin);await pg.OpenAsync();await using(var cmd=new NpgsqlCommand($"CREATE DATABASE \"{f.Database}\"",pg))await cmd.ExecuteNonQueryAsync();cs.Database=f.Database;f.Connection=cs.ConnectionString;f.Factory=new(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(f.Connection).Options);f.Inventory=new(f.Factory,f.Config,f.Access,f.Storage);f.Service=new(f.Factory,f.Access,f.Config);f.Photos=new(f.Factory,new PhotoAccess(),f.Storage,f.Config,new());if(migrate){using var db=f.Db();await db.Database.MigrateAsync();}return f;}
        public async Task<Guid> Category(string code,string name,string profile="General"){var id=Guid.NewGuid();await Service.SaveCategoryAsync(new(Guid.NewGuid(),id,0,code,name,null,"inventory",profile,true));return id;}
        public async Task Field(Guid id,string key,TechnicalValueKind kind,bool required=false){var s=await Service.SchemaAsync(id);await Service.SaveFieldAsync(new(Guid.NewGuid(),id,s.Category.Revision,key,key,kind,Required:required,Options:kind is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect?[new("a","Opción A"),new("b","Opción B")]:null));}
        public async Task<EquipmentInput> Input(Guid c){var s=await Service.SchemaAsync(c);return new(){Code="LOCAL_"+Guid.NewGuid().ToString("N")[..12],Name="Activo ficticio",CategoryId=c,Category=c.ToString(),TechnicalProfile=s.Category.Profile,ExpectedCategoryRevision=s.Category.Revision,UpdateCharacteristics=true,ExpectedCharacteristicRevision=0};}
        public async Task<Guid> Draft(EquipmentInput input){var id=Guid.NewGuid();await Inventory.SaveDraftAsync(input,id,0);return id;}
        public async Task<Guid> Final(EquipmentInput input){var id=await Draft(input);await Photo(id);await Inventory.FinalizeRegistrationAsync(id,1);return id;}
        public async Task Photo(Guid id){var user=new ClaimsPrincipal(new ClaimsIdentity("local"));var upload=(await Photos.ReserveAsync(user,id,new(Guid.NewGuid(),[new("local.png","General","","Archivo")]),default)).Single();using var bitmap=new SKBitmap(80,60);bitmap.Erase(SKColors.SlateBlue);using var image=SKImage.FromBitmap(bitmap);using var data=image.Encode(SKEncodedImageFormat.Png,100);using var stream=new MemoryStream(data.ToArray());await Photos.UploadAsync(user,id,upload.Id,stream,default);}
        public async ValueTask DisposeAsync(){await using var pg=new NpgsqlConnection(Admin);await pg.OpenAsync();await using var cmd=new NpgsqlCommand($"DROP DATABASE \"{Database}\" WITH (FORCE)",pg);await cmd.ExecuteNonQueryAsync();}
    }
    sealed class PhotoAccess:IPhotoAccess{public Task<PhotoActor> AuthorizeAsync(ClaimsPrincipal user,bool write)=>Task.FromResult(new PhotoActor(Guid.Parse("11111111-1111-1111-1111-111111111111"),"Actor local",true));}
    internal sealed class LocalPhotoStorage:IPhotoStorage
    {
        readonly ConcurrentDictionary<string,byte[]> data=new();public Task<StoredPhoto> StoreAsync(PhotoContent content,string id,CancellationToken ct=default){data.TryAdd(id,content.Bytes);return Task.FromResult(new StoredPhoto(id,1));}public Task<byte[]> ReadAsync(string id,long? version,string? format,CancellationToken ct=default)=>Task.FromResult(data[id]);
    }
}
