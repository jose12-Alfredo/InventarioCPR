using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService
{
    public async Task<ReclassificationPreview> PreviewReclassificationAsync(Guid equipment,Guid target,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        var e=await db.Equipment.AsNoTracking().Include(x=>x.Category).SingleAsync(x=>x.Id==equipment,ct);
        var c=await db.Categories.AsNoTracking().SingleAsync(x=>x.Id==target,ct);var old=await Current(db,equipment,ct);
        var specializedAttributes=await db.TechnicalAttributeValues.AnyAsync(v=>v.TechnicalConfiguration.EquipmentId==equipment,ct);
        var compatible=e.RegistrationState==EquipmentRegistrationState.Definitive&&c.IsActive&&e.CategoryId!=target&&e.Category.TechnicalProfile==c.TechnicalProfile&&!specializedAttributes;
        return new(e.Id,e.Code,e.CategoryId,e.Category.Name,new(c.Id,c.Code,c.Name,c.Description,c.Icon,c.TechnicalProfile,c.IsActive,c.Revision,0,0),old?.Revision??0,e.OperationsRevision,e.RegistrationRevision,compatible,
            compatible?"Se conservarán código, fotografías, clasificación empresarial, custodia y valores de origen en el historial. Complete los requisitos del destino; no se copian valores por nombre.":"Cambio no compatible: revise el perfil, categoría activa, estado definitivo o atributos técnicos históricos que requieren correspondencia explícita.",old?.Values.Select(Fact).ToList()??[]);
    }
    public async Task ReclassifyAsync(Guid request,ReclassificationPreview preview,List<CharacteristicInput> values,string reason,CancellationToken ct=default)
    {
        var actor=await ActorAsync();Require(!string.IsNullOrWhiteSpace(reason)&&reason.Length<=1000,"Indique un motivo de hasta 1000 caracteres.");
        var command=new{request,preview,values,reason};await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(await Receipt(db,request,command,actor,ct))return;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM equipment WHERE \"Id\"={preview.EquipmentId} FOR UPDATE",ct);
        var e=await db.Equipment.Include(x=>x.Category).Include(x=>x.CommercialModel).SingleAsync(x=>x.Id==preview.EquipmentId,ct);
        var target=await LockCategory(db,preview.Target.Id,ct);
        Require(e.CategoryId==preview.SourceCategoryId&&e.OperationsRevision==preview.ExpectedOperationsRevision&&e.RegistrationRevision==preview.ExpectedRegistrationRevision&&target.Revision==preview.Target.Revision,"El activo o la categoría cambiaron; repita la vista previa.");
        Require(e.RegistrationState==EquipmentRegistrationState.Definitive&&target.IsActive&&e.CategoryId!=target.Id&&e.Category.TechnicalProfile==target.TechnicalProfile,"Cambio de perfil/categoría no compatible.");
        Require(!await db.TechnicalAttributeValues.AnyAsync(v=>v.TechnicalConfiguration.EquipmentId==e.Id,ct),"Los atributos técnicos históricos necesitan una correspondencia explícita antes de reclasificar.");
        var old=await Current(db,e.Id,ct);Require((old?.Revision??0)==preview.ExpectedValueRevision,"Los valores cambiaron. Actualice la vista previa.");
        if(old is null)
        {
            db.CharacteristicRevisions.Add(new(){Id=Guid.NewGuid(),EquipmentId=e.Id,CategoryId=e.CategoryId,Revision=1,RecordedAtUtc=DateTimeOffset.UtcNow,ActorId=actor.Id,ActorName=actor.Name,Reason="Categoría anterior a reclasificación"});
            await db.SaveChangesAsync(ct);
        }
        var source=e.CategoryId;e.Category=target;e.CategoryId=target.Id;
        if(e.CommercialModel is{} model)
        {
            var replacement=await db.CommercialModels.FirstOrDefaultAsync(m=>m.CategoryId==target.Id&&m.BrandId==model.BrandId&&m.Name==model.Name,ct);
            if(replacement is null){replacement=new(){Id=Guid.NewGuid(),CategoryId=target.Id,BrandId=model.BrandId,Name=model.Name};db.CommercialModels.Add(replacement);}
            e.CommercialModel=replacement;
        }
        var input=new EquipmentInput{UpdateCharacteristics=true,Characteristics=values,ExpectedCategoryRevision=target.Revision,ExpectedCharacteristicRevision=old?.Revision??1};
        await SaveValues(db,e,input,true,access,ct);
        // A category-only change still needs an immutable destination snapshot, even with no values.
        if(!db.ChangeTracker.Entries<AssetCharacteristicRevision>().Any(x=>x.State==EntityState.Added&&x.Entity.CategoryId==target.Id))
            db.CharacteristicRevisions.Add(new(){Id=Guid.NewGuid(),EquipmentId=e.Id,CategoryId=target.Id,Revision=(old?.Revision??1)+1,RecordedAtUtc=DateTimeOffset.UtcNow,ActorId=actor.Id,ActorName=actor.Name,Reason=reason});
        e.OperationsRevision++;e.RegistrationRevision++;
        Audit(db,request,command,actor,"Equipment",e.Id,"CategoryChange",new{CategoryId=source,e.Code},new{CategoryId=target.Id,e.Code,Reason=reason},e.Id);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
}
