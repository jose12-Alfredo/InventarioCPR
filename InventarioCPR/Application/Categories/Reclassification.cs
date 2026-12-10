using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService
{
    public async Task<ReclassificationPreview> PreviewReclassificationAsync(Guid equipment,Guid target,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        var e=await db.Equipment.AsNoTracking().Include(x=>x.Category.Parent).SingleAsync(x=>x.Id==equipment,ct);
        var c=await db.Categories.AsNoTracking().Include(x=>x.Parent).SingleAsync(x=>x.Id==target,ct);var children=await db.Categories.CountAsync(x=>x.ParentId==target,ct);var old=await Current(db,equipment,ct);
        var compatible=e.RegistrationState==EquipmentRegistrationState.Definitive&&children==0&&c.IsActive&&c.Parent?.IsActive!=false&&e.CategoryId!=target;
        return new(e.Id,e.Code,e.CategoryId,CategoryPath.Of(e.Category.Parent?.Name,e.Category.Name),new(c.Id,c.Code,c.Name,c.Description,c.Icon,c.TechnicalProfile,c.IsActive,c.Revision,0,0,null,c.ParentId,c.Parent?.Name,c.Parent?.IsActive??true,children),old?.Revision??0,e.OperationsRevision,e.RegistrationRevision,compatible,
            compatible?"Se conservarán código, fotografías, clasificación empresarial, custodia y valores de origen en el historial. Complete los requisitos del destino; no se copian valores por nombre.":children>0?"Esa categoría tiene subcategorías; elija una de ellas.":"Cambio no compatible: revise el perfil, categoría activa, estado definitivo o atributos técnicos históricos que requieren correspondencia explícita.",old?.Values.Select(Fact).ToList()??[]);
    }
    private static async Task<string> PathAsync(InventoryDbContext db,Guid id,CancellationToken ct)
    {
        var names=await db.Categories.Where(x=>x.Id==id).Select(x=>new{x.Name,Main=x.Parent!=null?x.Parent.Name:null}).SingleAsync(ct);
        return CategoryPath.Of(names.Main,names.Name);
    }
    public async Task ReclassifyAsync(Guid request,ReclassificationPreview preview,List<CharacteristicInput> values,string reason,CancellationToken ct=default,List<CharacteristicGroupInput>? groups=null)
    {
        var actor=await ActorAsync();Require(!string.IsNullOrWhiteSpace(reason)&&reason.Length<=1000,"Indique un motivo de hasta 1000 caracteres.");
        var command=new{request,preview,values,reason,groups};await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(await Receipt(db,request,command,actor,ct))return;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM equipment WHERE \"Id\"={preview.EquipmentId} FOR UPDATE",ct);
        var e=await db.Equipment.Include(x=>x.Category).Include(x=>x.CommercialModel).SingleAsync(x=>x.Id==preview.EquipmentId,ct);
        var target=await LockCategory(db,preview.Target.Id,ct);
        Require(e.CategoryId==preview.SourceCategoryId&&e.OperationsRevision==preview.ExpectedOperationsRevision&&e.RegistrationRevision==preview.ExpectedRegistrationRevision&&target.Revision==preview.Target.Revision,"El activo o la categoría cambiaron; repita la vista previa.");
        Require(e.RegistrationState==EquipmentRegistrationState.Definitive&&await IsAvailable(db,target,ct)&&e.CategoryId!=target.Id,"Categoría de destino no disponible.");
        await RequireNoSubcategories(db,target,ct);
        var requiredBlocks=await Fields(db,target.Id,ct);
        foreach(var block in requiredBlocks.Where(b=>b.IsActive&&b.IsRequired&&FormKinds.BuiltIns.Contains(b.ControlKind))){
            var technical=await db.TechnicalConfigurations.Where(t=>t.EquipmentId==e.Id&&t.EffectiveToUtc==null).Include(t=>t.RamModules).Include(t=>t.StorageUnits).SingleOrDefaultAsync(ct);
            var satisfied=block.ControlKind switch{FormKinds.Brand=>e.BrandId.HasValue,FormKinds.Model=>e.CommercialModelId.HasValue,FormKinds.Serial=>!string.IsNullOrWhiteSpace(e.SerialNumber),FormKinds.Processor=>technical?.ProcessorDesignation is not null||technical?.ProcessorModel is not null,FormKinds.Ram=>technical?.TotalRamGb>0||technical?.RamModules.Count>0,FormKinds.Storage=>technical?.StorageUnits.Count>0,FormKinds.OperatingSystem=>technical?.OperatingSystem is not null,_=>false};
            Require(satisfied,$"Complete {block.Label} en el activo antes de reclasificar, o revise su obligatoriedad en destino.");}
        var old=await Current(db,e.Id,ct);Require((old?.Revision??0)==preview.ExpectedValueRevision,"Los valores cambiaron. Actualice la vista previa.");
        if(old is null)
        {
            db.CharacteristicRevisions.Add(new(){Id=Guid.NewGuid(),EquipmentId=e.Id,CategoryId=e.CategoryId,Revision=1,RecordedAtUtc=DateTimeOffset.UtcNow,ActorId=actor.Id,ActorName=actor.Name,Reason="Categoría anterior a reclasificación"});
            await db.SaveChangesAsync(ct);
        }
        var source=e.CategoryId;var from=await PathAsync(db,source,ct);var to=await PathAsync(db,target.Id,ct);e.Category=target;e.CategoryId=target.Id;
        if(e.CommercialModel is{} model)
        {
            var replacement=await db.CommercialModels.FirstOrDefaultAsync(m=>m.CategoryId==target.Id&&m.BrandId==model.BrandId&&m.Name==model.Name,ct);
            if(replacement is null){replacement=new(){Id=Guid.NewGuid(),CategoryId=target.Id,BrandId=model.BrandId,Name=model.Name};db.CommercialModels.Add(replacement);}
            e.CommercialModel=replacement;
        }
        var input=new EquipmentInput{UpdateCharacteristics=true,Characteristics=values,CharacteristicGroups=groups??[],ExpectedCategoryRevision=target.Revision,ExpectedCharacteristicRevision=old?.Revision??1};
        await SaveValues(db,e,input,true,access,ct);
        // A category-only change still needs an immutable destination snapshot, even with no values.
        if(!db.ChangeTracker.Entries<AssetCharacteristicRevision>().Any(x=>x.State==EntityState.Added&&x.Entity.CategoryId==target.Id))
            db.CharacteristicRevisions.Add(new(){Id=Guid.NewGuid(),EquipmentId=e.Id,CategoryId=target.Id,Revision=(old?.Revision??1)+1,RecordedAtUtc=DateTimeOffset.UtcNow,ActorId=actor.Id,ActorName=actor.Name,Reason=reason});
        e.OperationsRevision++;e.RegistrationRevision++;
        Audit(db,request,command,actor,"Equipment",e.Id,"CategoryChange",new{CategoryId=source,Category=from,e.Code},new{CategoryId=target.Id,Category=to,e.Code,Reason=reason},e.Id);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
}
