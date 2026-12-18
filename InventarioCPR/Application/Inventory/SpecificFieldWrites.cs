using InventarioCPR.Application.Categories;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Inventory;

public sealed partial class InventoryService
{
    private static async Task PrepareSpecificAsync(InventoryDbContext db,Equipment e,EquipmentInput input,bool finalize,CancellationToken ct)
    {
        var definitions=await CategoryService.Fields(db,e.CategoryId,ct);
        var allowed=definitions.Where(d=>d.IsActive&&d.GroupKey==null&&FormKinds.BuiltIns.Contains(d.ControlKind)).Select(d=>d.ControlKind).ToHashSet();
        var current=e.TechnicalConfigurations.SingleOrDefault(t=>t.EffectiveToUtc==null);
        var brand=e.BrandId is{} bid?await db.Brands.Where(b=>b.Id==bid).Select(b=>b.Name).SingleAsync(ct):null;
        var model=e.CommercialModelId is{} mid?await db.CommercialModels.Where(m=>m.Id==mid).Select(m=>m.Name).SingleAsync(ct):null;
        // Serial is now general. Partial edits still restore any untouched value under the asset lock.
        allowed.Add(FormKinds.Serial);
        var specified=input.ExplicitSpecificWrites?input.SpecificWrites.ToHashSet():allowed;
        CategoryService.Require(specified.All(allowed.Contains)&&input.SpecificWrites.Distinct().Count()==input.SpecificWrites.Count,"La captura intenta modificar un campo/bloque no habilitado en la ficha.");
        // Finalization materializes the saved draft, including fields entered before it was reopened.
        // Ordinary edits use only explicit dirty blocks; untouched/hidden storage is restored below.
        var writes=finalize?allowed:specified;
        if(input.ExplicitSpecificWrites&&writes.Count>0)CategoryService.Require(input.ExpectedCategoryRevision==e.Category.Revision,"La ficha cambió. Revise sus campos antes de guardar.");
        void Keep(string kind,bool same,Action restore){if(writes.Contains(kind))return;if(!input.ExplicitSpecificWrites)CategoryService.Require(same,$"{FormKinds.Label(kind)} no está habilitado en esta ficha.");restore();}
        Keep(FormKinds.Brand,Clean(input.Brand)==brand,()=>input.Brand=brand);
        Keep(FormKinds.Model,Clean(input.Model)==model,()=>input.Model=model);
        Keep(FormKinds.Serial,Clean(input.Serial)==e.SerialNumber,()=>{input.Serial=e.SerialNumber;input.SerialStatus=e.SerialAvailability switch{DataAvailability.Illegible=>"illegible",DataAvailability.NotApplicable=>"not-applicable",DataAvailability.PendingVerification=>"pending",_=>"unrecorded"};});
        Keep(FormKinds.Processor,Clean(input.ProcessorManufacturer)==current?.ProcessorManufacturer&&Clean(input.ProcessorModel)==current?.ProcessorModel&&Clean(input.ProcessorName)==current?.ProcessorDesignation,()=>{input.ProcessorManufacturer=current?.ProcessorManufacturer;input.ProcessorModel=current?.ProcessorModel;input.ProcessorName=current?.ProcessorDesignation;});
        Keep(FormKinds.Ram,input.TotalRamGb==current?.TotalRamGb&&input.RamModules.Count==(current?.RamModules.Count??0),()=>{input.TotalRamGb=current?.TotalRamGb;input.RamModulesComplete=current?.RamModulesComplete??false;input.RamModules=current?.RamModules.Select(m=>new RamInput{OriginalId=m.Id,CapacityGb=m.CapacityGb}).ToList()??[];});
        Keep(FormKinds.Storage,input.StorageUnits.Count==(current?.StorageUnits.Count??0),()=>input.StorageUnits=current?.StorageUnits.Select(s=>new StorageInput{OriginalId=s.Id,Capacity=s.Capacity,Unit=s.CapacityUnit,Technology=s.Technology,Interface=s.Interface}).ToList()??[]);
        Keep(FormKinds.OperatingSystem,Clean(input.OperatingSystem)==current?.OperatingSystem,()=>input.OperatingSystem=current?.OperatingSystem);
        if(writes.Contains(FormKinds.Brand)&&Clean(input.Brand)!=brand&&model is not null&&!writes.Contains(FormKinds.Model))
            throw new InventoryValidationException("Cambiar Marca requiere revisar también Modelo; habilítelo en la ficha para evitar alterar datos ocultos.");
        input.UpdateTechnicalData=writes.Any(k=>k is FormKinds.Processor or FormKinds.Ram or FormKinds.Storage or FormKinds.OperatingSystem);
        if(finalize)ValidateRequiredSpecific(definitions,input);
    }
    private static void ValidateRequiredSpecific(IReadOnlyList<CategoryAttributeDefinition> fields,EquipmentInput input)
    {
        foreach(var d in fields.Where(d=>d.IsActive&&d.IsRequired&&FormKinds.BuiltIns.Contains(d.ControlKind)))
        {
            var valid=d.ControlKind switch{FormKinds.Brand=>Clean(input.Brand)is not null,FormKinds.Model=>Clean(input.Model)is not null,FormKinds.Serial=>Clean(input.Serial)is not null,FormKinds.Processor=>Clean(input.ProcessorName)is not null||Clean(input.ProcessorModel)is not null,
                FormKinds.Ram=>input.TotalRamGb>0||input.RamModules.Count>0,FormKinds.Storage=>input.StorageUnits.Count>0,FormKinds.OperatingSystem=>Clean(input.OperatingSystem)is not null,_=>true};
            CategoryService.Require(valid,$"{d.Label}: complete el campo obligatorio de la ficha.");
        }
    }
}
