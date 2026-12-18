using System.Security.Cryptography;
using System.Text.Json;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Photos;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using InventarioCPR.Application.Categories;

namespace InventarioCPR.Application.Inventory;

public sealed record RegistrationReadiness(bool IsDraft, int Revision, Guid? PrincipalId, bool CanFinalize, string Message);

public sealed partial class InventoryService
{
    private static EquipmentInput ReadDraft(Equipment equipment)
    {
        var input=equipment.DraftPayload is{} json ? JsonSerializer.Deserialize<EquipmentInput>(json)??new() : new EquipmentInput{Code=equipment.Code,Name=equipment.Name,Category="other"};
        if(input.AutoGenerateCode&&!equipment.Code.StartsWith("~BORRADOR-"))input.Code=equipment.Code;
        return input;
    }

    private static async Task<EquipmentCategory> RegistrationCategoryAsync(InventoryDbContext db, string key, CancellationToken ct, Guid? categoryId = null)
    {
        if(categoryId is{} id)return await CategoryService.LockCategory(db,id,ct);
        if(Guid.TryParse(key,out var parsed))return await CategoryService.LockCategory(db,parsed,ct);
        // Compatibility resolver for drafts saved by old binaries. Never map an unknown key to Other.
        if(string.IsNullOrEmpty(key))key="other";
        var name = Categories.GetValueOrDefault(key) ?? throw new InventoryValidationException("Categoría desconocida; seleccione una categoría del catálogo.");
        // Subcategories may repeat a name under different parents: never guess between them.
        var matches = await db.Categories.Where(x => x.Name == name)
            .Select(x => new { x.Id, Group = db.Categories.Any(k => k.ParentId == x.Id) }).ToListAsync(ct);
        if (matches.Where(x => !x.Group).ToList() is [var only]) return await CategoryService.LockCategory(db,only.Id,ct);
        if (matches.Count > 0) throw new InventoryValidationException($"Hay varias opciones para «{name}»; seleccione la categoría y la subcategoría.");
        var category = new EquipmentCategory { Id = Guid.NewGuid(), Name = name, Code=key.ToUpperInvariant(), TechnicalProfile = key is "desktop" or "laptop" ? "Computer" : "General" };
        db.Categories.Add(category);
        return category;
    }

    public async Task<Guid> SaveDraftAsync(EquipmentInput input, Guid draftId, int expectedRevision, CancellationToken ct = default)
    {
        await access.EnsureWriteAsync();
        if (!CanWrite) throw new InventoryValidationException("Las escrituras de inventario no están habilitadas.");
        if (draftId == Guid.Empty) throw new InventoryValidationException("El borrador necesita un identificador estable.");
        if(input.Code.TrimStart().StartsWith("~BORRADOR-",StringComparison.OrdinalIgnoreCase))throw new InventoryValidationException("Ese código está reservado para borradores internos. Use su etiqueta patrimonial o el modo automático.");
        // A draft can be incomplete or inconsistent; it cannot be unbounded. No inspection/verification facts
        // are emitted until strict validation succeeds at finalization.
        var json = JsonSerializer.Serialize(input);
        if (json.Length > 65536 || input.Serial?.Length > 160 || input.Code.Length > 80 || input.Name.Length > 200 || input.Category.Length > 40 ||
            input.RamModules.Count > 32 || input.StorageUnits.Count > 32 || input.Characteristics.Count>100 || input.Characteristics.Any(v=>v.Options.Count>100))
            throw new InventoryValidationException("El borrador supera el tamaño permitido. Revise los campos y componentes.");
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // Also serialize a repeated creation request whose equipment row does not yet exist.
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({draftId.ToString()}, 0))", ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM equipment WHERE \"Id\" = {draftId} FOR UPDATE", ct);
            var equipment = await db.Equipment.SingleOrDefaultAsync(x => x.Id == draftId, ct);
            if (equipment is not null)
            {
                if (equipment.RegistrationState != EquipmentRegistrationState.Draft)
                    throw new InventoryValidationException("El registro ya es definitivo. Abra su expediente para editarlo.");
                if (equipment.DraftPayload == json) return equipment.Id; // Lost-response retry, including stale revision.
                if (equipment.RegistrationRevision != expectedRevision)
                    throw new InventoryValidationException("El borrador cambió en otra sesión. Vuelva a abrirlo para conservar sus cambios.");
            }
            else
            {
                if (expectedRevision != 0) throw new InventoryValidationException("No se encontró el borrador que intentaba retomar.");
                equipment = new Equipment { Id = draftId };
                db.Equipment.Add(equipment);
            }
            equipment.Name = Clean(input.Name) ?? "Borrador sin nombre";
            var previousCategory=equipment.CategoryId;
            equipment.Category = await RegistrationCategoryAsync(db, input.Category, ct,input.CategoryId);
            var previousCode=equipment.Code;
            equipment.Code = input.AutoGenerateCode
                ? previousCode is not null&&!previousCode.StartsWith("~BORRADOR-") ? previousCode : await AllocateCodeAsync(db,await CodePrefixAsync(db,equipment.Category,ct),draftId,ct)
                : Clean(input.Code) ?? $"~BORRADOR-{draftId:N}";
            await CategoryService.RequireNoSubcategories(db,equipment.Category,ct);
            if((previousCategory!=equipment.Category.Id||equipment.RegistrationRevision==0)&&!await CategoryService.IsAvailable(db,equipment.Category,ct))
                throw new InventoryValidationException("La categoría está desactivada para altas nuevas.");
            // Persist the submitted draft verbatim, including its schema revision. This preserves
            // lost-response retries made by old clients that do not send a CategoryId.
            equipment.DraftPayload = json;
            equipment.RegistrationRevision++;
            equipment.RegistrationUpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return equipment.Id;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new InventoryValidationException("Ya existe ese código en un equipo o borrador. Retome el expediente existente.");
        }
    }

    public async Task<RegistrationReadiness> GetRegistrationReadinessAsync(Guid id, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var equipment = await db.Equipment.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InventoryValidationException("El equipo ya no existe.");
        if (equipment.RegistrationState == EquipmentRegistrationState.Definitive)
            return new(false, equipment.RegistrationRevision, null, false, "Registro definitivo.");
        var principal = await ConfirmedPrincipalAsync(db, id, ct);
        var message = "Falta una fotografía principal confirmada. Suba una imagen o recupere la subida pendiente.";
        var valid = false;
        try
        {
            var input = equipment.DraftPayload is null ? (await GetAsync(id, ct))!.Input : ReadDraft(equipment);
            await ValidateCategoryReadinessAsync(db,equipment,input,ct);
            ValidateDraftForFinalization(input);
            valid = true;
        }
        catch (InventoryValidationException error) { message = error.Message; }
        var ready = valid && principal is not null && PhotosAvailable;
        if (!PhotosAvailable) message = "Fotografías no disponibles en este entorno. Puede conservar y retomar el borrador.";
        return new(true, equipment.RegistrationRevision, principal?.Id, ready,
            ready ? "Fotografía principal confirmada. Puede finalizar el registro." : message);
    }

    public async Task<Guid> FinalizeRegistrationAsync(Guid id, int expectedRevision, CancellationToken ct = default)
    {
        await access.EnsureWriteAsync();
        if (!CanWrite) throw new InventoryValidationException("Las escrituras de inventario no están habilitadas.");
        await using var db = await contexts.CreateDbContextAsync(ct);
        var equipment = await db.Equipment.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InventoryValidationException("El borrador ya no existe.");
        if (equipment.RegistrationState == EquipmentRegistrationState.Definitive) return id;
        if (equipment.RegistrationRevision != expectedRevision)
            throw new InventoryValidationException("El borrador cambió en otra sesión. Vuelva a abrirlo antes de finalizar.");
        // An older deployed binary can save after the schema upgrade without a JSON payload.
        // Rehydrate its existing facts instead of inventing a category or dropping technical data.
        var input = equipment.DraftPayload is null ? (await GetAsync(id, ct))!.Input : ReadDraft(equipment);
        await ValidateCategoryReadinessAsync(db,equipment,input,ct);
        ValidateDraftForFinalization(input);
        input.UpdateTechnicalData = true;
        input.ExpectedTechnicalRevision ??= 0;
        return await SaveDefinitiveAsync(input, id, true, expectedRevision, ct);
    }

    private bool PhotosAvailable => configuration.GetValue<bool>("Inventory:PhotosEnabled") &&
        configuration.GetValue("Security:EnableIdentity", true);

    private static void ValidateDraftForFinalization(EquipmentInput input)
    {
        Validate(input);
        if ((Clean(input.PhysicalCondition) is not null || Clean(input.OperationalCondition) is not null) && Clean(input.Inspector) is null)
            throw new InventoryValidationException("Indique la persona que inspeccionó las condiciones antes de finalizar.");
    }

    private static async Task ValidateCategoryReadinessAsync(InventoryDbContext db,Equipment equipment,EquipmentInput input,CancellationToken ct)
    {
        var category=await db.Categories.AsNoTracking().SingleAsync(x=>x.Id==equipment.CategoryId,ct);
        if(!await CategoryService.IsAvailable(db,category,ct))throw new InventoryValidationException("La categoría está desactivada; seleccione otra antes de finalizar.");
        input.CategoryId=category.Id;input.TechnicalProfile=category.TechnicalProfile;
        var fields=await CategoryService.Fields(db,category.Id,ct);
        if(fields.Count>0&&input.ExpectedCategoryRevision!=category.Revision)throw new InventoryValidationException("Las características de la categoría cambiaron; revise y guarde el borrador.");
        ValidateRequiredSpecific(fields,input);
        CategoryService.Require(input.Characteristics.Select(v=>v.Key).Distinct().Count()==input.Characteristics.Count,"Características duplicadas.");
        foreach(var field in fields.Where(f=>f.IsActive&&f.ControlKind==FormKinds.Simple&&f.GroupKey==null))CategoryService.Parse(field,input.Characteristics.SingleOrDefault(v=>v.Key==field.Key)??new(){Key=field.Key},field.IsRequired);
        CategoryService.Require(input.CharacteristicGroups.Count<=100&&input.CharacteristicGroups.Select(g=>g.Key).Distinct().Count()==input.CharacteristicGroups.Count,"Grupos duplicados o demasiados grupos.");
        foreach(var group in fields.Where(f=>f.IsActive&&f.ControlKind==FormKinds.Group)){
            var data=input.CharacteristicGroups.SingleOrDefault(g=>g.Key==group.Key);var count=data?.Rows.Count??0;
            CategoryService.Require(count>=Math.Max(group.MinItems,group.IsRequired?1:0)&&count<=group.MaxItems&&(group.IsRepeatable||count<=1),$"{group.Label}: revise la cantidad de filas.");
            CategoryService.Require(data is null||data.Rows.All(r=>r.Id!=Guid.Empty&&r.Values.Select(v=>v.Key).Distinct().Count()==r.Values.Count)&&data.Rows.Select(r=>r.Id).Distinct().Count()==data.Rows.Count,$"{group.Label}: filas o campos duplicados.");
            foreach(var row in data?.Rows??[])foreach(var child in fields.Where(f=>f.IsActive&&f.GroupKey==group.Key))CategoryService.Parse(child,row.Values.SingleOrDefault(v=>v.Key==child.Key)??new(){Key=child.Key},child.IsRequired);
        }
    }

    internal static Task<PhotoEvidence?> ConfirmedPrincipalAsync(InventoryDbContext db, Guid id, CancellationToken ct) =>
        (from period in db.PhotoPrincipalPeriods
         join photo in db.PhotoEvidence on period.PhotoId equals photo.Id
         where period.EquipmentId == id && period.ToUtc == null && photo.EquipmentId == id &&
            photo.CloudinaryVersion > 0 && photo.Sha256 != null && photo.Width > 0 && photo.Height > 0 &&
            photo.ByteLength > 0 && (photo.Format == "jpg" || photo.Format == "png") &&
            db.PhotoUploads.Any(upload => upload.EquipmentId == id && upload.EvidenceId == photo.Id &&
                upload.CompletedAtUtc != null && upload.Sha256 == photo.Sha256)
         select photo).AsNoTracking().SingleOrDefaultAsync(ct);

    private async Task ConfirmRegistrationPhotoAsync(InventoryDbContext db, Guid id, CancellationToken ct)
    {
        if (!PhotosAvailable || photoStorage is null)
            throw new InventoryValidationException("No se puede finalizar: fotografías no disponibles en este entorno.");
        var principal = await ConfirmedPrincipalAsync(db, id, ct)
            ?? throw new InventoryValidationException("Para finalizar se exige una fotografía principal real y confirmada de este equipo.");
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            var bytes = await photoStorage.ReadAsync(principal.CloudinaryPublicId, principal.CloudinaryVersion, principal.Format, timeout.Token);
            if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(principal.Sha256!)))
                throw new PhotoException("La integridad de la imagen principal no coincide.");
            _ = PhotoImageProcessor.ValidateStored(bytes);
        }
        catch (Exception error) when (error is PhotoException or HttpRequestException or OperationCanceledException)
        {
            throw new InventoryValidationException("No se pudo confirmar la fotografía principal en Cloudinary. El borrador se conserva; reintente cuando la imagen esté disponible.");
        }
    }
}
