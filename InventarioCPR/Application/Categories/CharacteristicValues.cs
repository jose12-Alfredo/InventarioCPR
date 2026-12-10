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
        => await db.CharacteristicRevisions.AsNoTracking().Include(x=>x.Category).Include(x=>x.GroupRows).Include(x=>x.Values).ThenInclude(x=>x.Definition)
            .Include(x=>x.Values).ThenInclude(x=>x.Selections).ThenInclude(x=>x.Option)
            .Where(x=>x.EquipmentId==equipment).OrderByDescending(x=>x.Revision).FirstOrDefaultAsync(ct);

    internal static CharacteristicInput Input(AssetCharacteristicValue v) => new(){Key=v.Definition.Key,
        Value=v.TextValue??v.IntegerValue?.ToString(CultureInfo.InvariantCulture)??v.DecimalValue?.ToString("0.####",CultureInfo.InvariantCulture)??v.DateValue?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)??v.BooleanValue?.ToString().ToLowerInvariant(),
        Options=v.Selections.OrderBy(s=>s.Option.Key).Select(s=>s.Option.Key).ToList()};
    public static CharacteristicFact Fact(AssetCharacteristicValue v) => new(v.Definition.Key,v.Definition.Label,v.Definition.Unit,
        v.IsSelection?string.Join(", ",v.Selections.OrderBy(s=>s.Option.SortOrder).Select(s=>s.Option.Label)):
        v.BooleanValue is{} b?(b?"Sí":"No"):v.DecimalValue is{} number?number.ToString("0.####",CultureInfo.GetCultureInfo("es-ES")):Input(v).Value??"",!v.Definition.IsActive);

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
        var all=await Fields(db,e.CategoryId,ct);var old=await Current(db,e.Id,ct);if(!input.UpdateCharacteristics&&!finalize)return;
        Require(input.ExpectedCharacteristicRevision is null&&old is null||input.ExpectedCharacteristicRevision==(old?.Revision??0),"Las características del activo cambiaron. Reabra el expediente.");
        Require(all.Count==0||input.ExpectedCategoryRevision==e.Category.Revision,"La ficha cambió. Recargue sus características.");
        var previousValues=old?.CategoryId==e.CategoryId?old.Values.ToList():[];var previousRows=old?.CategoryId==e.CategoryId?old.GroupRows.ToList():[];
        var values=new List<AssetCharacteristicValue>();var groupRows=new List<AssetCharacteristicGroupRow>();
        void ScalarSet(IReadOnlyList<CategoryAttributeDefinition> fields,List<CharacteristicInput> entries,List<AssetCharacteristicValue> past,Guid? row,bool strict)
        {
            Require(entries.Count<=100&&entries.Select(v=>v.Key).Distinct().Count()==entries.Count,"Características duplicadas o demasiados valores.");
            foreach(var unknown in entries.Where(v=>fields.All(d=>d.Key!=v.Key)))Require(past.Any(p=>p.Definition.Key==unknown.Key&&Same(Input(p),unknown)),"Característica ajena a la ficha.");
            foreach(var d in fields){var prior=past.SingleOrDefault(v=>v.Definition.Key==d.Key);var given=entries.SingleOrDefault(v=>v.Key==d.Key);AssetCharacteristicValue? value;
                if(!d.IsActive){Require(given is null||prior is not null&&Same(Input(prior),given),$"{d.Label}: característica desactivada.");value=prior is null?null:Copy(prior);}
                else if(!strict&&prior is not null&&(given is null||Same(Input(prior),given)))value=Copy(prior);
                else value=Parse(d,given??(prior is null?new(){Key=d.Key}:Input(prior)),strict&&d.IsRequired);
                if(value is not null){value.GroupRowId=row;values.Add(value);}}
            foreach(var v in past.Where(v=>fields.All(d=>d.Key!=v.Definition.Key))){var copy=Copy(v);copy.GroupRowId=row;values.Add(copy);}
        }
        ScalarSet(all.Where(d=>d.ControlKind==FormKinds.Simple&&d.GroupKey==null).ToList(),input.Characteristics,previousValues.Where(v=>v.GroupRowId==null).ToList(),null,finalize);
        Require(input.CharacteristicGroups.Count<=100&&input.CharacteristicGroups.Select(g=>g.Key).Distinct().Count()==input.CharacteristicGroups.Count,"Grupos duplicados o demasiados.");
        foreach(var unknown in input.CharacteristicGroups)Require(all.Any(d=>d.Key==unknown.Key&&d.ControlKind==FormKinds.Group),"Grupo ajeno a la categoría.");
        foreach(var group in all.Where(d=>d.ControlKind==FormKinds.Group&&d.GroupKey==null))
        {
            var submitted=input.CharacteristicGroups.SingleOrDefault(g=>g.Key==group.Key);var past=previousRows.Where(r=>r.GroupKey==group.Key).OrderBy(r=>r.SortOrder).ToList();
            var unchanged=!finalize&&submitted is not null&&submitted.Rows.Count==past.Count&&submitted.Rows.Select((r,i)=>r.Id==past[i].OccurrenceId&&r.Values.All(v=>previousValues.Any(p=>p.GroupRowId==past[i].Id&&p.Definition.Key==v.Key&&Same(Input(p),v))||string.IsNullOrWhiteSpace(v.Value)&&v.Options.Count==0&&!previousValues.Any(p=>p.GroupRowId==past[i].Id&&p.Definition.Key==v.Key))).All(x=>x);
            if(!group.IsActive||submitted is null||unchanged)
            {
                Require(!finalize||!group.IsActive||Math.Max(group.MinItems,group.IsRequired?1:0)==0||past.Count>0,$"{group.Label}: complete el grupo obligatorio.");
                Require(group.IsActive||submitted is null||submitted.Rows.Count==past.Count&&submitted.Rows.Select((r,i)=>r.Id==past[i].OccurrenceId&&r.Values.All(v=>previousValues.Any(p=>p.GroupRowId==past[i].Id&&p.Definition.Key==v.Key&&Same(Input(p),v)))).All(v=>v),"No cambie un grupo desactivado.");
                foreach(var r in past){var copy=new AssetCharacteristicGroupRow{Id=Guid.NewGuid(),CategoryId=e.CategoryId,GroupKey=r.GroupKey,OccurrenceId=r.OccurrenceId,SortOrder=r.SortOrder};groupRows.Add(copy);foreach(var v in previousValues.Where(v=>v.GroupRowId==r.Id)){var x=Copy(v);x.GroupRowId=copy.Id;values.Add(x);}}continue;
            }
            Require(submitted.Rows.Count<=group.MaxItems&&(group.IsRepeatable||submitted.Rows.Count<=1)&&submitted.Rows.All(r=>r.Id!=Guid.Empty)&&submitted.Rows.Select(r=>r.Id).Distinct().Count()==submitted.Rows.Count,$"{group.Label}: cantidad/identidad de filas inválida.");
            Require(!finalize||submitted.Rows.Count>=Math.Max(group.MinItems,group.IsRequired?1:0),$"{group.Label}: faltan filas obligatorias.");
            for(var i=0;i<submitted.Rows.Count;i++){var row=submitted.Rows[i];var prior=past.SingleOrDefault(r=>r.OccurrenceId==row.Id);Require(!previousRows.Any(r=>r.OccurrenceId==row.Id&&r.GroupKey!=group.Key),"La fila pertenece a otro grupo.");var stored=new AssetCharacteristicGroupRow{Id=Guid.NewGuid(),CategoryId=e.CategoryId,GroupKey=group.Key,OccurrenceId=row.Id,SortOrder=i};groupRows.Add(stored);ScalarSet(all.Where(d=>d.GroupKey==group.Key&&d.ControlKind==FormKinds.Simple).ToList(),row.Values,previousValues.Where(v=>prior is not null&&v.GroupRowId==prior.Id).ToList(),stored.Id,finalize||prior is null);}
        }
        string Signature(IEnumerable<AssetCharacteristicValue> data,IEnumerable<AssetCharacteristicGroupRow> rows)=>string.Join("|",data.Select(v=>string.Join(";",v.DefinitionId,v.TextValue,v.IntegerValue,v.DecimalValue,v.DateValue,v.BooleanValue,v.IsSelection,v.GroupRowId is{} id?rows.Single(r=>r.Id==id).OccurrenceId:null,string.Join(",",v.Selections.Select(s=>s.OptionId).Order()))).Order())+string.Join("|",rows.OrderBy(r=>r.SortOrder).Select(r=>$"{r.GroupKey}:{r.OccurrenceId}:{r.SortOrder}"));
        var changed=old is null?values.Count>0||groupRows.Count>0:old.CategoryId!=e.CategoryId||Signature(previousValues,previousRows)!=Signature(values,groupRows);
        // A completed registration always leaves its classification on record, even when its form has no fields.
        if(!changed&&!(finalize&&old is null))return;
        var actor=await access.RequireWriteActorAsync();
        db.CharacteristicRevisions.Add(new(){Id=Guid.NewGuid(),EquipmentId=e.Id,CategoryId=e.CategoryId,Revision=(old?.Revision??0)+1,RecordedAtUtc=DateTimeOffset.UtcNow,ActorId=actor.Id,ActorName=actor.Name,Reason=finalize?"Finalización del activo":"Edición de características",Values=values,GroupRows=groupRows});
    }
    public async Task<IReadOnlyList<CharacteristicHistory>> HistoryAsync(Guid id,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        var rows=await db.CharacteristicRevisions.AsNoTracking().Include(x=>x.Category).Include(x=>x.GroupRows).Include(x=>x.Values).ThenInclude(x=>x.Definition).Include(x=>x.Values).ThenInclude(x=>x.Selections).ThenInclude(x=>x.Option)
            .Where(x=>x.EquipmentId==id).OrderByDescending(x=>x.Revision).Take(100).ToListAsync(ct);
        var past=await ClassificationHistory.LoadAsync(db,rows.Where(x=>x.CategoryName is null).Select(x=>x.Category),ct);
        return rows.Select(x=>new CharacteristicHistory(x.Revision,x.RecordedAtUtc,x.ActorName,x.Reason,x.CategoryName is{} name?CategoryPath.Of(x.MainCategoryName,name):past.At(x.Category,x.RecordedAtUtc),x.Values.OrderBy(v=>v.Definition.SortOrder).ThenBy(v=>v.Definition.Key).Select(v=>{var fact=Fact(v);var group=v.GroupRowId is{} rid?x.GroupRows.Single(r=>r.Id==rid):null;return group is null?fact:fact with{Label=$"{group.GroupKey} · fila {group.SortOrder+1} · {fact.Label}"};}).ToList())).ToList();
    }
}
