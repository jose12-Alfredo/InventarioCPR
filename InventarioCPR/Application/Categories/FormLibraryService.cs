using System.Text.Json;
using System.Text.RegularExpressions;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService
{
    public async Task<IReadOnlyList<LibraryItem>> LibraryAsync(CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        var rows=await db.CharacteristicLibrary.AsNoTracking().Where(x=>!db.CharacteristicLibrary.Any(n=>n.IdentityId==x.IdentityId&&n.Revision>x.Revision)).OrderBy(x=>x.Name).ToListAsync(ct);
        var usage=await db.CategoryAttributeDefinitions.AsNoTracking().Where(d=>d.LibraryId!=null&&!db.CategoryAttributeDefinitions.Any(n=>n.CategoryId==d.CategoryId&&n.Key==d.Key&&n.Revision>d.Revision)).Select(d=>new{d.LibraryId,parent=d.Category.Parent!=null?d.Category.Parent.Name:null,name=d.Category.Name}).Distinct().ToListAsync(ct);
        return rows.Select(x=>new LibraryItem(x.IdentityId,x.Revision,x.Code,x.Name,x.IsActive,JsonSerializer.Deserialize<FormSpecification>(x.SpecificationJson)!,usage.Where(u=>u.LibraryId==x.IdentityId).Select(u=>CategoryPath.Of(u.parent,u.name)).Order().ToArray())).ToList();
    }
    private static void ValidateSpec(FormSpecification s,bool child=false)
    {
        s.Key=Key(s.Key);Require(!string.IsNullOrWhiteSpace(s.Label)&&s.Label.Length<=160&&FormKinds.All.Contains(s.Kind),"Nombre o clase de característica inválidos.");
        Require(s.Help?.Length is not >1000&&s.Unit?.Length is not >40&&s.Order is >=0 and <=10000,"Revise ayuda, unidad y orden.");
        Require(!child||s.Kind==FormKinds.Simple,"Los grupos solo contienen características simples; no se permite anidación.");
        Require(s.Minimum is null||s.Maximum is null||s.Minimum<=s.Maximum,"El mínimo supera el máximo.");
        Require(new[]{s.Minimum,s.Maximum}.All(n=>n is null||(n>=-99999999999999m&&n<=99999999999999m&&decimal.Round(n.Value,4)==n)),"Límites numéricos inválidos.");
        if(s.Kind==FormKinds.Group)
        {
            Require(s.Key.Length<=30&&s.Children.Count is >0 and <=25&&s.Children.Select(c=>Key(c.Key)).Distinct().Count()==s.Children.Count,"Grupo: de 1 a 25 campos con claves distintas (máximo 30 caracteres).");
            Require(s.MinItems>=0&&s.MaxItems is >=1 and <=100&&s.MinItems<=s.MaxItems&&(s.Repeatable||s.MinItems<=1),"Cantidad de filas inválida.");
            foreach(var c in s.Children){ValidateSpec(c,true);Require(c.Key.Length<=30,"Claves del grupo: máximo 30 caracteres.");}return;
        }
        Require(s.Children.Count==0,"Solo los grupos contienen campos hijos.");
        if(s.Kind!=FormKinds.Simple){Require(s.Options.Count==0,"El bloque utiliza su estructura existente, no opciones escalares.");return;}
        Require(child||!Reserved.Contains(s.Key),"Use el campo existente de la biblioteca en vez de duplicar su almacenamiento.");
        Require(Enum.IsDefined(s.ValueKind),"Tipo desconocido.");var number=s.ValueKind is TechnicalValueKind.Number or TechnicalValueKind.Integer;var text=s.ValueKind is TechnicalValueKind.Text or TechnicalValueKind.LongText;
        Require(number||(s.Minimum is null&&s.Maximum is null),"Los límites numéricos solo corresponden a números.");
        Require(s.ValueKind!=TechnicalValueKind.Integer||new[]{s.Minimum,s.Maximum}.All(n=>n is null||decimal.Truncate(n.Value)==n),"Los límites deben ser enteros.");
        Require(s.MaxLength is null||(text&&s.MaxLength>=1&&s.MaxLength<=(s.ValueKind==TechnicalValueKind.Text?500:8000)),"Longitud máxima inválida.");
        var choice=s.ValueKind is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect;
        Require(choice?s.Options.Count is >0 and <=100:s.Options.Count==0,"Revise las opciones de selección.");
        Require(s.Options.Select(o=>Key(o.Key)).Distinct().Count()==s.Options.Count&&s.Options.All(o=>!string.IsNullOrWhiteSpace(o.Label)&&o.Label.Length<=160),"Opciones inválidas o repetidas.");
        s.Options=s.Options.Select(o=>o with{Key=Key(o.Key)}).ToList();
        Require(!choice||!s.Active||s.Options.Any(o=>o.IsActive),"Una lista activa requiere opciones activas.");
    }
    public async Task SaveLibraryAsync(LibraryEdit input,CancellationToken ct=default)
    {
        var actor=await ActorAsync();var command=Json(input);
        await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);if(await Receipt(db,input.RequestId,command,actor,ct))return;
        await SaveLibraryCore(db,input,actor,ct);
        Audit(db,input.RequestId,command,actor,"Library",input.IdentityId,"LibrarySave",input.ExpectedRevision==0?null:new{Revision=input.ExpectedRevision},new{Revision=input.ExpectedRevision+1});await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    // Shared writer for the library editor and exports. The caller owns the transaction and receipt/audit.
    private static async Task SaveLibraryCore(InventoryDbContext db,LibraryEdit input,InventarioCPR.Application.Security.InventoryActor actor,CancellationToken ct)
    {
        input=input with{Specification=JsonSerializer.Deserialize<FormSpecification>(Json(input.Specification))!};var code=input.Code.Trim().ToUpperInvariant();Require(input.IdentityId!=Guid.Empty&&!string.IsNullOrWhiteSpace(input.Name)&&input.Name.Length<=160,"Indique un nombre de biblioteca de hasta 160 caracteres.");
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7721002)",ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({input.IdentityId.ToString()},3))",ct);
        var old=await db.CharacteristicLibrary.Where(x=>x.IdentityId==input.IdentityId).OrderByDescending(x=>x.Revision).FirstOrDefaultAsync(ct);Require((old?.Revision??0)==input.ExpectedRevision,"La biblioteca cambió; recargue antes de editar.");
        if(code.Length==0){code=old?.Code??("LIB-"+input.IdentityId.ToString("N").ToUpperInvariant());var stem=code;for(var suffix=2;old is null&&await db.CharacteristicLibrary.AnyAsync(x=>x.Code==code,ct);suffix++)code=stem+"-"+suffix;}
        Require(Regex.IsMatch(code,"^[A-Z0-9][A-Z0-9_-]{0,79}$"),"Código interno de biblioteca inválido.");
        var historical=old is null?[]:LibraryFields(JsonSerializer.Deserialize<FormSpecification>(old.SpecificationJson)!);
        if(old is not null){var previous=JsonSerializer.Deserialize<FormSpecification>(old.SpecificationJson)!;Require(input.Specification.Key==previous.Key,"La identidad interna se conserva.");}
        AssignKeys(input.Specification,historical);ValidateSpec(input.Specification);
        Require(!await db.CharacteristicLibrary.AnyAsync(x=>x.Code==code&&x.IdentityId!=input.IdentityId,ct),"Ya existe ese código en la biblioteca.");
        if(old is not null){var prior=JsonSerializer.Deserialize<FormSpecification>(old.SpecificationJson)!;Require(old.Code==code&&prior.Kind==input.Specification.Kind&&prior.ValueKind==input.Specification.ValueKind&&prior.Unit==input.Specification.Unit,"Código, tipo y unidad son estables; cree otra característica.");}
        db.CharacteristicLibrary.Add(new(){Id=Guid.NewGuid(),IdentityId=input.IdentityId,Revision=input.ExpectedRevision+1,Code=code,Name=input.Name.Trim(),SpecificationJson=Json(input.Specification),IsActive=input.IsActive,ActorId=actor.Id,ActorName=actor.Name,RecordedAtUtc=DateTimeOffset.UtcNow});
    }
    private static CategoryAttributeDefinition Definition(FormSpecification s,Guid category,int revision,string? group,Guid? library,int? libraryRevision)=>new()
    {
        Id=Guid.NewGuid(),CategoryId=category,Key=group is null?s.Key:group+"__"+s.Key,Revision=revision,Label=s.Label,ValueKind=s.ValueKind,Help=s.Help,Unit=s.Unit,IsActive=s.Active,IsRequired=s.Required,SortOrder=s.Order,
        Minimum=s.Minimum,Maximum=s.Maximum,MaxLength=s.MaxLength,ControlKind=s.Kind,GroupKey=group,IsRepeatable=s.Repeatable,MinItems=s.MinItems,MaxItems=s.MaxItems,LibraryId=library,LibraryRevision=libraryRevision,
        Options=s.Options.Select(o=>new CategoryAttributeOption{Id=Guid.NewGuid(),Key=o.Key,Label=o.Label,IsActive=o.IsActive,SortOrder=o.Order}).ToList()
    };
    public async Task BindAsync(Guid request,Guid category,int expectedRevision,FormSpecification specification,Guid? library=null,int? libraryRevision=null,CancellationToken ct=default)
    {
        var actor=await ActorAsync();var command=Json(new{request,category,expectedRevision,specification,library,libraryRevision});specification=JsonSerializer.Deserialize<FormSpecification>(Json(specification))!;await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);if(await Receipt(db,request,command,actor,ct))return;
        var c=await LockCategory(db,category,ct);Require(c.Revision==expectedRevision,"La ficha cambió; actualice su configuración.");
        var root=await BindCore(db,c,specification,library,libraryRevision,ct);
        c.Revision++;Audit(db,request,command,actor,"Category",category,"FormBind",root.Prior,new{root.Root.Id,root.Root.Revision,CategoryRevision=c.Revision});await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    // Adds or revises one element of a category's form. The caller holds the category lock and owns the revision and audit.
    private static async Task<(CategoryAttributeDefinition Root,object? Prior)> BindCore(InventoryDbContext db,EquipmentCategory c,FormSpecification specification,Guid? library,int? libraryRevision,CancellationToken ct)
    {
        var category=c.Id;var fields=await Fields(db,category,ct);
        if(library is{} chosen&&fields.Any(f=>f.Key==specification.Key&&f.LibraryId!=chosen))specification.Key="";
        AssignKeys(specification,fields);ValidateSpec(specification);var prior=fields.SingleOrDefault(f=>f.Key==specification.Key);
        Require(prior is not null||fields.Count(f=>f.GroupKey==null)<100,"Máximo 100 elementos de ficha.");
        Require(prior?.GroupKey is null,"La clave pertenece a un campo de grupo; edite su grupo.");
        if(library is{} id){var entry=await db.CharacteristicLibrary.SingleOrDefaultAsync(l=>l.IdentityId==id&&l.Revision==libraryRevision,ct);Require(entry is not null&&entry.IsActive,"Versión de biblioteca no disponible.");var librarySpec=JsonSerializer.Deserialize<FormSpecification>(entry!.SpecificationJson)!;Require(librarySpec.Kind==specification.Kind&&librarySpec.ValueKind==specification.ValueKind&&librarySpec.Unit==specification.Unit,"Tipo/unidad no corresponden a la biblioteca.");}
        Require(prior is null||prior.ControlKind==specification.Kind&&prior.ValueKind==specification.ValueKind&&prior.Unit==specification.Unit,"La identidad no cambia tipo ni unidad.");
        Require(!FormKinds.BuiltIns.Contains(specification.Kind)||!fields.Any(f=>f.IsActive&&f.Key!=specification.Key&&f.ControlKind==specification.Kind),"Ese almacenamiento ya está configurado en esta ficha.");
        var activeKinds=fields.Where(f=>f.IsActive&&f.Key!=specification.Key).Select(f=>f.ControlKind).Concat(specification.Active?[specification.Kind]:[]).ToList();Require(!activeKinds.Contains(FormKinds.Model)||activeKinds.Contains(FormKinds.Brand),"Configure Marca antes de Modelo; no se añadirá automáticamente.");
        if(prior?.IsRepeatable==true&&!specification.Repeatable)Require(!await db.CharacteristicGroupRows.Where(r=>r.CategoryId==category&&r.GroupKey==prior.Key).GroupBy(r=>r.RevisionId).AnyAsync(g=>g.Count()>1,ct),"Hay grupos históricos múltiples; conserve la estructura repetible.");
        var root=Definition(specification,category,(prior?.Revision??0)+1,null,library,libraryRevision);db.CategoryAttributeDefinitions.Add(root);
        if(prior is not null)foreach(var option in prior.Options.Where(o=>root.Options.All(n=>n.Key!=o.Key)))root.Options.Add(new(){Id=Guid.NewGuid(),Key=option.Key,Label=option.Label,IsActive=false,SortOrder=option.SortOrder});
        Require(root.Options.Count<=100,"Máximo 100 opciones, incluidas las históricas.");
        foreach(var child in specification.Children){var key=specification.Key+"__"+child.Key;var old=fields.SingleOrDefault(f=>f.Key==key);Require(old is null||old.ValueKind==child.ValueKind&&old.Unit==child.Unit,"Un campo del grupo cambió tipo/unidad; use otra clave.");var next=Definition(child,category,(old?.Revision??0)+1,specification.Key,library,libraryRevision);if(old is not null)foreach(var option in old.Options.Where(o=>next.Options.All(n=>n.Key!=o.Key)))next.Options.Add(new(){Id=Guid.NewGuid(),Key=option.Key,Label=option.Label,IsActive=false,SortOrder=option.SortOrder});Require(next.Options.Count<=100,"Máximo 100 opciones de campo, incluidas las históricas.");db.CategoryAttributeDefinitions.Add(next);}
        foreach(var removed in fields.Where(f=>f.GroupKey==specification.Key&&!specification.Children.Any(n=>specification.Key+"__"+n.Key==f.Key)))db.CategoryAttributeDefinitions.Add(CloneDefinition(removed,removed.Revision+1,removed.SortOrder,false));
        return (root,prior is null?null:new{prior.Id,prior.Revision});
    }
    internal static CategoryAttributeDefinition CloneDefinition(CategoryAttributeDefinition f,int revision,int order,bool? active=null)=>new(){Id=Guid.NewGuid(),CategoryId=f.CategoryId,Key=f.Key,Revision=revision,Label=f.Label,ValueKind=f.ValueKind,Unit=f.Unit,Help=f.Help,IsRequired=f.IsRequired,IsActive=active??f.IsActive,SortOrder=order,Minimum=f.Minimum,Maximum=f.Maximum,MaxLength=f.MaxLength,ControlKind=f.ControlKind,GroupKey=f.GroupKey,IsRepeatable=f.IsRepeatable,MinItems=f.MinItems,MaxItems=f.MaxItems,LibraryId=f.LibraryId,LibraryRevision=f.LibraryRevision,Options=f.Options.Select(o=>new CategoryAttributeOption{Id=Guid.NewGuid(),Key=o.Key,Label=o.Label,IsActive=o.IsActive,SortOrder=o.SortOrder}).ToList()};
    public async Task<Guid> DuplicateAsync(Guid request,Guid source,int expectedRevision,Guid target,string code,string name,CancellationToken ct=default)
    {
        var actor=await ActorAsync();code=code.Trim().ToUpperInvariant();Require(target!=Guid.Empty&&!string.IsNullOrWhiteSpace(name)&&name.Trim().Length<=100,"Indique el nombre de la copia (hasta 100 caracteres).");var command=new{request,source,expectedRevision,target,code,name};await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);if(await Receipt(db,request,command,actor,ct))return target;
        // Same order as the hierarchy triggers: catalog lock first, category rows after.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7721001)",ct);
        if(code.Length==0){code="CAT-"+target.ToString("N").ToUpperInvariant();var stem=code;for(var suffix=2;await db.Categories.AnyAsync(x=>x.Code==code,ct);suffix++)code=stem+"-"+suffix;}Require(Regex.IsMatch(code,"^[A-Z0-9][A-Z0-9_-]{0,79}$"),"Código interno inválido.");
        var original=await LockCategory(db,source,ct);Require(original.Revision==expectedRevision,"La ficha de origen cambió.");Require(!await db.Categories.AnyAsync(c=>c.Id==target||c.Code==code||c.Name==name.Trim()&&c.ParentId==original.ParentId,ct),"Ya existe esa categoría/código.");
        db.Categories.Add(new(){Id=target,Code=code,Name=name.Trim(),Description=original.Description,Icon=original.Icon,TechnicalProfile="General",AssetCodePrefix=original.AssetCodePrefix,ParentId=original.ParentId,IsActive=true,Revision=1});foreach(var field in await Fields(db,source,ct)){var copy=CloneDefinition(field,1,field.SortOrder);copy.CategoryId=target;db.CategoryAttributeDefinitions.Add(copy);}Audit(db,request,command,actor,"Category",target,"CategoryDuplicate",new{source},new{target,code,name});await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return target;
    }
}
