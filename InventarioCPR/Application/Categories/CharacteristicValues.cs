using System.Globalization;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService
{
    internal static async Task<AssetCharacteristicRevision?> Current(InventoryDbContext db,Guid equipment,CancellationToken ct)
        => await db.CharacteristicRevisions.AsNoTracking().Include(x=>x.Category).Include(x=>x.Values).ThenInclude(x=>x.Definition)
            .Include(x=>x.Values).ThenInclude(x=>x.Selections).ThenInclude(x=>x.Option)
            .Where(x=>x.EquipmentId==equipment).OrderByDescending(x=>x.Revision).FirstOrDefaultAsync(ct);

    internal static CharacteristicInput Input(AssetCharacteristicValue v) => new(){Key=v.Definition.Key,
        Value=v.TextValue??v.IntegerValue?.ToString(CultureInfo.InvariantCulture)??v.DecimalValue?.ToString("0.####",CultureInfo.InvariantCulture)??v.DateValue?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)??v.BooleanValue?.ToString().ToLowerInvariant(),
        Options=v.Selections.OrderBy(s=>s.Option.Key).Select(s=>s.Option.Key).ToList()};
    public static CharacteristicFact Fact(AssetCharacteristicValue v) => new(v.Definition.Key,v.Definition.Label,v.Definition.Unit,
        v.IsSelection?string.Join(", ",v.Selections.OrderBy(s=>s.Option.SortOrder).Select(s=>s.Option.Label)):
        v.BooleanValue is{} b?(b?"Sí":"No"):Input(v).Value??"",!v.Definition.IsActive);

    internal static bool Same(CharacteristicInput a,CharacteristicInput b)=>a.Value==b.Value&&a.Options.Order().SequenceEqual(b.Options.Order());
    private static AssetCharacteristicValue Copy(AssetCharacteristicValue v)=>new(){Id=Guid.NewGuid(),CategoryId=v.CategoryId,DefinitionId=v.DefinitionId,TextValue=v.TextValue,
        IntegerValue=v.IntegerValue,DecimalValue=v.DecimalValue,DateValue=v.DateValue,BooleanValue=v.BooleanValue,IsSelection=v.IsSelection,
        Selections=v.Selections.Select(s=>new AssetCharacteristicSelection{DefinitionId=s.DefinitionId,OptionId=s.OptionId}).ToList()};

    internal static AssetCharacteristicValue? Parse(CategoryAttributeDefinition d,CharacteristicInput input,bool required)
    {
        var empty=string.IsNullOrWhiteSpace(input.Value)&&input.Options.Count==0;
        Require(!required||!empty,$"{d.Label}: complete la característica obligatoria.");if(empty)return null;
        var v=new AssetCharacteristicValue{Id=Guid.NewGuid(),CategoryId=d.CategoryId,DefinitionId=d.Id};
        var selection=d.ValueKind is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect;
        Require(selection?string.IsNullOrEmpty(input.Value):input.Options.Count==0,$"{d.Label}: valor de tipo incorrecto.");
        switch(d.ValueKind)
        {
            case TechnicalValueKind.Text: case TechnicalValueKind.LongText:
                Require(input.Value!.Length<=(d.MaxLength??(d.ValueKind==TechnicalValueKind.Text?500:8000)),$"{d.Label}: texto demasiado largo.");v.TextValue=input.Value.Trim();break;
            case TechnicalValueKind.Integer:
                Require(long.TryParse(input.Value,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var n),$"{d.Label}: indique un número entero.");
                Require(n>=-99999999999999L&&n<=99999999999999L,$"{d.Label}: número fuera de rango.");v.IntegerValue=n;Range(d,n);break;
            case TechnicalValueKind.Number:
                Require(decimal.TryParse(input.Value,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var number),$"{d.Label}: indique un decimal válido, sin separadores de miles.");
                Require(number>=-99999999999999m&&number<=99999999999999m&&decimal.Round(number,4)==number,$"{d.Label}: máximo 14 enteros y 4 decimales.");v.DecimalValue=number;Range(d,number);break;
            case TechnicalValueKind.Date:
                Require(DateOnly.TryParseExact(input.Value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date),$"{d.Label}: fecha inválida.");v.DateValue=date;break;
            case TechnicalValueKind.Boolean:
                Require(bool.TryParse(input.Value,out var boolean),$"{d.Label}: seleccione Sí o No.");v.BooleanValue=boolean;break;
            case TechnicalValueKind.Select: case TechnicalValueKind.MultiSelect:
                Require(input.Options.Count>0&&input.Options.Count<=100&&input.Options.Distinct().Count()==input.Options.Count&&
                    (d.ValueKind!=TechnicalValueKind.Select||input.Options.Count==1),$"{d.Label}: selección inválida.");
                foreach(var key in input.Options){var option=d.Options.SingleOrDefault(o=>o.Key==key&&o.IsActive);Require(option is not null,$"{d.Label}: opción no disponible.");v.Selections.Add(new(){DefinitionId=d.Id,OptionId=option!.Id});}
                v.IsSelection=true;break;
            default:throw new InventoryValidationException("Tipo de característica desconocido.");
        }
        return v;
    }
    private static void Range(CategoryAttributeDefinition d,decimal n)=>Require((d.Minimum is null||n>=d.Minimum)&&(d.Maximum is null||n<=d.Maximum),$"{d.Label}: valor fuera del mínimo/máximo permitido.");

    internal static async Task SaveValues(InventoryDbContext db,Equipment e,EquipmentInput input,bool finalize,IInventoryAccess access,CancellationToken ct)
    {
        var fields=await Fields(db,e.CategoryId,ct);var old=await Current(db,e.Id,ct);
        if(!input.UpdateCharacteristics&&!finalize)return;
        Require(input.ExpectedCharacteristicRevision is null&&old is null||input.ExpectedCharacteristicRevision==(old?.Revision??0),"Las características del activo cambiaron. Reabra el expediente.");
        Require(fields.Count==0||input.ExpectedCategoryRevision==e.Category.Revision,"Las características de la categoría cambiaron. Recargue y revise los requisitos.");
        Require(input.Characteristics.Count<=100&&input.Characteristics.Select(x=>x.Key).Distinct().Count()==input.Characteristics.Count,"Características duplicadas o demasiados valores.");
        var oldValues=old?.CategoryId==e.CategoryId?old.Values.ToList():[];
        var values=new List<AssetCharacteristicValue>();
        foreach(var unknown in input.Characteristics.Where(i=>fields.All(d=>d.Key!=i.Key)))Require(oldValues.Any(v=>v.Definition.Key==unknown.Key&&Same(Input(v),unknown)),"Característica ajena a la categoría.");
        foreach(var d in fields)
        {
            var previous=oldValues.SingleOrDefault(v=>v.Definition.Key==d.Key);var given=input.Characteristics.SingleOrDefault(i=>i.Key==d.Key);
            if(!d.IsActive){Require(given is null||previous is not null&&Same(Input(previous),given),$"{d.Label}: característica desactivada.");if(previous is not null)values.Add(Copy(previous));continue;}
            if(!finalize&&previous is not null&&(given is null||Same(Input(previous),given))){values.Add(Copy(previous));continue;}
            var parsed=Parse(d,given??(previous is null?new(){Key=d.Key}:Input(previous)),finalize&&d.IsRequired);if(parsed is not null)values.Add(parsed);
        }
        // Existing historical keys remain even if an older client did not render them.
        foreach(var v in oldValues.Where(v=>fields.All(d=>d.Key!=v.Definition.Key)))values.Add(Copy(v));
        var changed=old is null?values.Count>0:old.CategoryId!=e.CategoryId||oldValues.Count!=values.Count||values.Any(v=>oldValues.All(o=>o.DefinitionId!=v.DefinitionId||o.TextValue!=v.TextValue||o.IntegerValue!=v.IntegerValue||o.DecimalValue!=v.DecimalValue||o.DateValue!=v.DateValue||o.BooleanValue!=v.BooleanValue||o.IsSelection!=v.IsSelection||!o.Selections.Select(s=>s.OptionId).Order().SequenceEqual(v.Selections.Select(s=>s.OptionId).Order())));
        if(!changed)return;
        var actor=await access.RequireWriteActorAsync();
        db.CharacteristicRevisions.Add(new(){Id=Guid.NewGuid(),EquipmentId=e.Id,CategoryId=e.CategoryId,Revision=(old?.Revision??0)+1,RecordedAtUtc=DateTimeOffset.UtcNow,ActorId=actor.Id,ActorName=actor.Name,Reason=finalize?"Finalización del activo":"Edición de características",Values=values});
    }
    public async Task<IReadOnlyList<CharacteristicHistory>> HistoryAsync(Guid id,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        var rows=await db.CharacteristicRevisions.AsNoTracking().Include(x=>x.Category).Include(x=>x.Values).ThenInclude(x=>x.Definition).Include(x=>x.Values).ThenInclude(x=>x.Selections).ThenInclude(x=>x.Option)
            .Where(x=>x.EquipmentId==id).OrderByDescending(x=>x.Revision).Take(100).ToListAsync(ct);
        return rows.Select(x=>new CharacteristicHistory(x.Revision,x.RecordedAtUtc,x.ActorName,x.Reason,x.Category.Name,x.Values.OrderBy(v=>v.Definition.SortOrder).ThenBy(v=>v.Definition.Key).Select(Fact).ToList())).ToList();
    }
}
