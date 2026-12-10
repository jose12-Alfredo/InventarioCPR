using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService(IDbContextFactory<InventoryDbContext> contexts, IInventoryAccess access, IConfiguration configuration)
{
    public static readonly string[] Icons = ["inventory","desktop","laptop","monitor","camera","device","layers","folder","disk","peripheral","recording"];
    public bool WritesEnabled => configuration.GetValue<bool>("Inventory:ProductionWritesEnabled") || configuration["NeonDevelopmentApp:BranchConfirmed"] == "test-migracion-inicial";
    public async Task<bool> CanWriteAsync() => WritesEnabled && await access.CanWriteAsync();
    private async Task<InventoryActor> ActorAsync()
    {
        if (!WritesEnabled) throw new InventoryValidationException("Las escrituras no están habilitadas.");
        return await access.RequireWriteActorAsync();
    }
    internal static void Require(bool valid, string message) { if (!valid) throw new InventoryValidationException(message); }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string Json(object value) => JsonSerializer.Serialize(value);
    private static string Hash(object value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Json(value))));
    private static async Task<bool> Receipt(InventoryDbContext db, Guid request, object input, InventoryActor actor, CancellationToken ct)
    {
        Require(request != Guid.Empty,"Falta el identificador de solicitud.");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({request.ToString()}, 0))",ct);
        var old = await db.Operations.SingleOrDefaultAsync(x=>x.RequestId==request,ct);
        if(old is null)return false;
        Require(old.ActorId==actor.Id && old.RequestHash==Hash(input),"La solicitud ya corresponde a otro contenido o actor.");return true;
    }
    private static void Audit(InventoryDbContext db, Guid request, object input, InventoryActor actor, string entity, Guid id, string action, object? before, object after, Guid? equipment = null)
        => db.Operations.Add(new EquipmentOperation { Id=Guid.NewGuid(),RequestId=request,RequestHash=Hash(input),EntityType=entity,EntityId=id,EquipmentId=equipment,
            Action=action,ActorId=actor.Id,ActorName=actor.Name,RecordedAtUtc=DateTimeOffset.UtcNow,BeforeJson=before is null?null:Json(before),AfterJson=Json(after) });

    internal static async Task<EquipmentCategory> LockCategory(InventoryDbContext db, Guid id, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM equipment_categories WHERE \"Id\"={id} FOR UPDATE",ct);
        var category=await db.Categories.SingleOrDefaultAsync(c=>c.Id==id,ct) ?? throw new InventoryValidationException("La categoría no existe.");
        await db.Entry(category).ReloadAsync(ct);return category;
    }
    public async Task<IReadOnlyList<CategoryItem>> ListAsync(CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        // Each main category is followed by its subcategories.
        return await db.Categories.AsNoTracking().OrderBy(x=>x.Parent!=null?x.Parent.Name:x.Name).ThenBy(x=>x.ParentId!=null).ThenBy(x=>x.Name).Select(x=>new CategoryItem(x.Id,x.Code,x.Name,x.Description,x.Icon,x.TechnicalProfile,x.IsActive,x.Revision,
            db.Equipment.Count(e=>e.CategoryId==x.Id&&e.RegistrationState==EquipmentRegistrationState.Definitive),db.Equipment.Count(e=>e.CategoryId==x.Id&&e.RegistrationState==EquipmentRegistrationState.Draft),x.AssetCodePrefix,
            x.ParentId,x.Parent!=null?x.Parent.Name:null,x.Parent==null||x.Parent.IsActive,db.Categories.Count(k=>k.ParentId==x.Id))).ToListAsync(ct);
    }
    internal static Task<bool> IsGroup(InventoryDbContext db,Guid id,CancellationToken ct)=>db.Categories.AnyAsync(x=>x.ParentId==id,ct);
    /// <summary>The caller holds the category row lock, so it cannot become a group before this transaction ends.</summary>
    internal static async Task RequireNoSubcategories(InventoryDbContext db,EquipmentCategory category,CancellationToken ct)
        =>Require(!await IsGroup(db,category.Id,ct),$"«{category.Name}» tiene subcategorías; elija una de ellas.");
    internal static async Task<bool> IsAvailable(InventoryDbContext db,EquipmentCategory category,CancellationToken ct)
        =>category.IsActive&&(category.ParentId is null||await db.Categories.AnyAsync(x=>x.Id==category.ParentId&&x.IsActive,ct));
    internal static async Task<List<CategoryAttributeDefinition>> Fields(InventoryDbContext db, Guid id, CancellationToken ct)
    {
        return await db.CategoryAttributeDefinitions.AsNoTracking().Include(x=>x.Options)
            .Where(x=>x.CategoryId==id&&!db.CategoryAttributeDefinitions.Any(n=>n.CategoryId==id&&n.Key==x.Key&&n.Revision>x.Revision))
            .OrderBy(x=>x.SortOrder).ThenBy(x=>x.Key).ToListAsync(ct);
    }
    public async Task<CharacteristicSchema> SchemaAsync(Guid id,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);
        var c=await db.Categories.AsNoTracking().Include(x=>x.Parent).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new InventoryValidationException("Categoría no encontrada.");
        var result=new CharacteristicSchema(new(c.Id,c.Code,c.Name,c.Description,c.Icon,c.TechnicalProfile,c.IsActive,c.Revision,0,0,c.AssetCodePrefix,c.ParentId,c.Parent?.Name,c.Parent?.IsActive??true,await db.Categories.CountAsync(k=>k.ParentId==id,ct)),await Fields(db,id,ct));
        await tx.CommitAsync(ct);return result;
    }
    public async Task<Guid> SaveCategoryAsync(CategoryEdit input,CancellationToken ct=default)
    {
        var actor=await ActorAsync();Require(input.Id!=Guid.Empty,"Identificador de categoría inválido.");
        var code=input.Code.Trim().ToUpperInvariant();
        var prefix=Clean(input.AssetCodePrefix)?.ToUpperInvariant();
        Require(prefix is null||Regex.IsMatch(prefix,"^[A-Z0-9][A-Z0-9_-]{0,19}$"),"Prefijo: hasta 20 letras, números, guion o guion bajo.");
        Require(Clean(input.Name) is {Length:<=100},"Indique un nombre de categoría de hasta 100 caracteres.");
        Require(input.Description?.Length is not >2000&&Icons.Contains(input.Icon)&&input.Profile is "General" or "Computer","Revise descripción, icono y perfil.");
        await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(await Receipt(db,input.RequestId,input,actor,ct))return input.Id;
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7721001)",ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({input.Id.ToString()}, 2))",ct);
        var c=await db.Categories.SingleOrDefaultAsync(x=>x.Id==input.Id,ct);
        if(c is not null)c=await LockCategory(db,input.Id,ct);
        if(code.Length==0){code=c?.Code??("CAT-"+input.Id.ToString("N").ToUpperInvariant());var stem=code;for(var suffix=2;c is null&&await db.Categories.AnyAsync(x=>x.Code==code,ct);suffix++)code=stem+"-"+suffix;}
        Require(Regex.IsMatch(code,"^[A-Z0-9][A-Z0-9_-]{0,79}$"),"Código interno inválido.");
        Require((c?.Revision??0)==input.ExpectedRevision,"La categoría cambió. Actualice antes de guardar.");
        if(c is not null){Require(c.Code==code||c.Code=="","El código estable no se modifica; edite el nombre visible.");
            Require(c.TechnicalProfile==input.Profile||!await db.Equipment.AnyAsync(e=>e.CategoryId==c.Id,ct),"El perfil de una categoría utilizada se conserva.");}
        if(input.ParentId is{} parentId&&parentId!=c?.ParentId)await ValidateParent(db,input.Id,parentId,input.IsActive,ct);
        var before=c is null?null:new{c.Code,c.Name,c.Description,c.Icon,c.TechnicalProfile,c.IsActive,c.AssetCodePrefix,c.ParentId};
        if(c is null){c=new(){Id=input.Id};db.Categories.Add(c);}
        c.Code=code;c.Name=input.Name.Trim();c.Description=Clean(input.Description);c.Icon=input.Icon;c.TechnicalProfile=input.Profile;c.IsActive=input.IsActive;c.AssetCodePrefix=prefix;c.ParentId=input.ParentId;c.Revision++;
        Audit(db,input.RequestId,input,actor,"Category",c.Id,"CategorySave",before,new{c.Code,c.Name,c.Description,c.Icon,c.TechnicalProfile,c.IsActive,c.AssetCodePrefix,c.ParentId,c.Revision});
        try{await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);}
        catch(DbUpdateException e)when(e.InnerException is PostgresException{SqlState:PostgresErrorCodes.UniqueViolation}){throw new InventoryValidationException(input.ParentId is null?"Ya existe ese código o nombre de categoría.":"Esa categoría ya tiene una subcategoría con ese nombre.");}
        catch(DbUpdateException e)when(e.InnerException is PostgresException{SqlState:PostgresErrorCodes.CheckViolation,ConstraintName:"category_two_levels"}){throw new InventoryValidationException("La agrupación cambió mientras guardaba. Actualice y revise la categoría principal.");}
        return c.Id;
    }
    /// <summary>Two levels only. Runs under the catalog advisory lock and locks the parent row, which also
    /// serializes it with asset registration in that same category.</summary>
    private static async Task ValidateParent(InventoryDbContext db,Guid id,Guid parentId,bool active,CancellationToken ct)
    {
        Require(parentId!=id,"Una categoría no puede pertenecer a sí misma.");
        var parent=await LockCategory(db,parentId,ct);
        Require(parent.ParentId is null,$"«{parent.Name}» ya es una subcategoría; elija una categoría principal.");
        Require(parent.IsActive||!active,$"«{parent.Name}» está desactivada; actívela antes de agregarle subcategorías.");
        Require(!await IsGroup(db,id,ct),"Esta categoría tiene subcategorías; muévalas antes de colocarla dentro de otra.");
        Require(!await db.Equipment.AnyAsync(e=>e.CategoryId==parentId,ct),$"«{parent.Name}» ya tiene activos o borradores propios. Cree una categoría principal nueva y mueva «{parent.Name}» dentro de ella.");
    }
    private static readonly HashSet<string> Reserved = ["marca","brand","modelo","model","serie","serial","serial_number","numero_de_serie","codigo","code","nombre","name","categoria","category","procesador","processor","processor_name","ram","ram_total","total_ram_gb","discos","disks","storage","storage_units","ram_modules","sistema_operativo","operating_system"];
    private static string Key(string key)
    {
        var normalized=key.Trim().ToLowerInvariant();Require(Regex.IsMatch(normalized,"^[a-z][a-z0-9_]{0,79}$"),"Identificador: letra inicial, letras minúsculas, números y guion bajo (hasta 80).");return normalized;
    }
    public async Task SaveFieldAsync(CharacteristicEdit input,CancellationToken ct=default)
    {
        if(string.IsNullOrWhiteSpace(input.Key)||input.Options?.Any(o=>string.IsNullOrWhiteSpace(o.Key))==true){
            await BindAsync(input.RequestId,input.CategoryId,input.ExpectedCategoryRevision,new(){Key=input.Key,Label=input.Label,ValueKind=input.Kind,Help=input.Help,Unit=input.Unit,Required=input.Required,Active=input.Active,Order=input.Order,Minimum=input.Minimum,Maximum=input.Maximum,MaxLength=input.MaxLength,Options=input.Options?.ToList()??[]},ct:ct);return;
        }
        var actor=await ActorAsync();var key=Key(input.Key);
        Require(!Reserved.Contains(key),"Ese identificador corresponde a un campo general o informático existente.");
        Require(Clean(input.Label)is{Length:<=160}&&input.Help?.Length is not >1000&&input.Unit?.Length is not >40,"Revise nombre, ayuda y unidad.");
        var labelKey=string.Concat(input.Label.Normalize(NormalizationForm.FormD).Where(c=>System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Replace(' ','_');
        Require(!Reserved.Contains(labelKey),"Use el campo general o informático existente; no lo duplique.");
        Require(Enum.IsDefined(input.Kind)&&input.Order is >=0 and <=10000,"Tipo u orden inválido.");
        var numeric=input.Kind is TechnicalValueKind.Number or TechnicalValueKind.Integer;var text=input.Kind is TechnicalValueKind.Text or TechnicalValueKind.LongText;
        Require(numeric||(input.Minimum is null&&input.Maximum is null),"Los límites numéricos solo corresponden a números.");
        Require(input.Minimum is null||input.Maximum is null||input.Minimum<=input.Maximum,"El mínimo no puede superar el máximo.");
        Require(new[]{input.Minimum,input.Maximum}.All(n=>n is null||(n.Value>=-99999999999999m&&n.Value<=99999999999999m&&decimal.Round(n.Value,4)==n.Value)),"Límites numéricos: hasta 14 enteros y 4 decimales.");
        Require(input.Kind!=TechnicalValueKind.Integer||new[]{input.Minimum,input.Maximum}.All(n=>n is null||decimal.Truncate(n.Value)==n.Value),"Los límites de un entero deben ser enteros.");
        Require(input.MaxLength is null||(text&&input.MaxLength>=1&&input.MaxLength<=(input.Kind==TechnicalValueKind.Text?500:8000)),"Longitud máxima inválida para el texto.");
        var selection=input.Kind is TechnicalValueKind.Select or TechnicalValueKind.MultiSelect;var options=input.Options??[];
        Require(selection?options.Count is >0 and <=100:options.Count==0,"Las listas necesitan entre 1 y 100 opciones; otros tipos no admiten opciones.");
        Require(options.Select(o=>Key(o.Key)).Distinct().Count()==options.Count&&options.All(o=>Clean(o.Label)is{Length:<=160}&&o.Order is >=0 and <=10000),"Opciones duplicadas o inválidas.");
        Require(!selection||!input.Active||options.Any(o=>o.IsActive),"Una lista activa necesita opciones activas.");
        await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(await Receipt(db,input.RequestId,input,actor,ct))return;
        var c=await LockCategory(db,input.CategoryId,ct);Require(c.Revision==input.ExpectedCategoryRevision,"La categoría cambió. Recargue sus características.");
        var old=await db.CategoryAttributeDefinitions.AsNoTracking().Include(x=>x.Options).Where(x=>x.CategoryId==c.Id&&x.Key==key).OrderByDescending(x=>x.Revision).FirstOrDefaultAsync(ct);
        Require(old is null||old.ControlKind==FormKinds.Simple&&old.GroupKey==null,"Use el editor de ficha para modificar bloques o campos de grupo.");
        Require(old is null||old.ValueKind==input.Kind,"El tipo del identificador estable no cambia; cree otra característica.");
        Require(old is null||old.Unit==Clean(input.Unit),"Cambiar la unidad altera el significado histórico; cree otra característica.");
        Require(old is not null||await db.CategoryAttributeDefinitions.Where(x=>x.CategoryId==c.Id).Select(x=>x.Key).Distinct().CountAsync(ct)<100,"Máximo 100 características por categoría.");
        // Omitted historical choices are retained as inactive; keys can never be repurposed by omission.
        var merged=options.ToList();if(old is not null)foreach(var o in old.Options.Where(o=>!options.Any(n=>Key(n.Key)==o.Key)))merged.Add(new(o.Key,o.Label,false,o.SortOrder));
        Require(merged.Count<=100,"Máximo 100 opciones, incluidas las históricas inactivas. No se eliminan identificadores para reutilizarlos.");
        var field=new CategoryAttributeDefinition{Id=Guid.NewGuid(),CategoryId=c.Id,Key=key,Revision=(old?.Revision??0)+1,Label=input.Label.Trim(),ValueKind=input.Kind,
            Help=Clean(input.Help),Unit=Clean(input.Unit),IsRequired=input.Required,IsActive=input.Active,SortOrder=input.Order,Minimum=input.Minimum,Maximum=input.Maximum,MaxLength=input.MaxLength,
            Options=merged.Select(o=>new CategoryAttributeOption{Id=Guid.NewGuid(),Key=Key(o.Key),Label=o.Label.Trim(),IsActive=o.IsActive,SortOrder=o.Order}).ToList()};
        db.CategoryAttributeDefinitions.Add(field);c.Revision++;
        Audit(db,input.RequestId,input,actor,"Category",c.Id,"CharacteristicSave",old is null?null:new{old.Id,old.Key,old.Revision},new{field.Id,field.Key,field.Revision,CategoryRevision=c.Revision});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }

    public async Task ReorderAsync(Guid request,Guid category,int expectedRevision,IReadOnlyList<string> orderedKeys,CancellationToken ct=default)
    {
        var actor=await ActorAsync();var command=new{request,category,expectedRevision,orderedKeys};
        await using var db=await contexts.CreateDbContextAsync(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(await Receipt(db,request,command,actor,ct))return;
        var c=await LockCategory(db,category,ct);Require(c.Revision==expectedRevision,"La categoría cambió. Recargue el orden.");
        var fields=await Fields(db,category,ct);Require(orderedKeys.Count==fields.Count&&orderedKeys.Distinct().Count()==orderedKeys.Count&&fields.All(f=>orderedKeys.Contains(f.Key)),"El orden debe incluir exactamente las características existentes.");
        for(var i=0;i<orderedKeys.Count;i++)
        {
            var f=fields.Single(f=>f.Key==orderedKeys[i]);var next=i*10;if(f.SortOrder==next)continue;
            db.CategoryAttributeDefinitions.Add(CloneDefinition(f,f.Revision+1,next));
        }
        c.Revision++;Audit(db,request,command,actor,"Category",category,"CharacteristicOrder",fields.Select(f=>f.Key).ToArray(),orderedKeys);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<InventarioCPR.Application.Assignments.OperationHistoryItem>> AuditAsync(Guid id,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        return await db.Operations.AsNoTracking().Where(o=>o.EntityType=="Category"&&o.EntityId==id).OrderByDescending(o=>o.RecordedAtUtc).Take(100)
            .Select(o=>new InventarioCPR.Application.Assignments.OperationHistoryItem(o.Id,o.Action,o.ActorName,o.RecordedAtUtc,o.EffectiveAtUtc,o.Note,o.BeforeJson,o.AfterJson)).ToListAsync(ct);
    }
}
