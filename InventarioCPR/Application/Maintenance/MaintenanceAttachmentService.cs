using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Photos;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Maintenance;

/// <summary>Private storage for maintenance evidence: photos (re-encoded JPEG/PNG) and PDF documents.</summary>
public interface IMaintenanceFileStorage
{
    Task<long> StoreAsync(string storageId, string kind, string format, byte[] bytes, CancellationToken ct = default);
    Task<byte[]> ReadAsync(string storageId, string kind, string format, long? version, CancellationToken ct = default);
    /// <summary>Removes a file whose upload was never confirmed. Removing one that does not exist is not an error.</summary>
    Task DeleteAsync(string storageId, string kind, string format, CancellationToken ct = default);
}

public sealed record MaintenanceUploadResult(Guid Id, bool AlreadyExisted);

public sealed class MaintenanceAttachmentService(IDbContextFactory<InventoryDbContext> contexts, IPhotoAccess access,
    IMaintenanceFileStorage storage, PhotoWorkGate work, IConfiguration configuration, MaintenanceUploadJournal journal)
{
    /// <summary>Evidence uses the photo storage, so it follows the same activation switch (or the development folder).</summary>
    public bool Enabled => IsEnabled(configuration);
    public static bool IsEnabled(IConfiguration configuration) =>
        configuration.GetValue<bool>("Inventory:PhotosEnabled") || !string.IsNullOrWhiteSpace(configuration["Maintenance:LocalFileStorage"]);

    public const int MaxBytes = PhotoRules.MaxBytes;
    public const int MaxPerMaintenance = 60;

    public static async Task<byte[]> ReadBoundedAsync(Stream stream, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) != 0)
        {
            if (buffer.Length + read > MaxBytes) throw new PhotoException("El archivo supera el límite de 10 MB.", 413);
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        return buffer.ToArray();
    }

    /// <summary>Accepts a PDF only when it is a real PDF without active content (scripts, launch actions or embedded files).</summary>
    public static bool IsSafePdf(byte[] bytes)
    {
        if (bytes.Length < 64 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) return false;
        var tail = Encoding.ASCII.GetString(bytes, Math.Max(0, bytes.Length - 2048), Math.Min(2048, bytes.Length));
        if (!tail.Contains("%%EOF", StringComparison.Ordinal)) return false;
        // Compressed object streams can hide names; the browser view is additionally sandboxed by the endpoint.
        return !ActiveContent.IsMatch(Encoding.Latin1.GetString(bytes));
    }

    private static readonly System.Text.RegularExpressions.Regex ActiveContent =
        new(@"/(JavaScript|JS|Launch|EmbeddedFile|RichMedia|XFA)(?![A-Za-z])", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    public async Task<MaintenanceUploadResult> UploadAsync(ClaimsPrincipal user, Guid maintenanceId, Guid requestId, MaintenanceAttachmentStage stage,
        string? fileName, string? note, Stream content, CancellationToken ct)
    {
        var actor = await access.AuthorizeAsync(user, true);
        if (!Enabled) throw new PhotoException("Las evidencias se habilitan junto con las fotografías del inventario.", 503);
        if (requestId == Guid.Empty || !Enum.IsDefined(stage)) throw new PhotoException("Solicitud de evidencia inválida.", 400);
        var name = Path.GetFileName(fileName ?? "").Trim();
        if (name.Length is < 1 or > 200) throw new PhotoException("El nombre del archivo debe tener entre 1 y 200 caracteres.", 400);
        var cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (cleanNote is { Length: > 1000 }) throw new PhotoException("La observación supera 1000 caracteres.", 400);
        using var lease = await work.EnterAsync(ct);
        var bytes = await ReadBoundedAsync(content, ct);
        string kind, format; int? width = null, height = null;
        if (bytes.AsSpan().StartsWith("%PDF-"u8))
        {
            if (!IsSafePdf(bytes)) throw new PhotoException("El PDF no es válido o contiene contenido activo (scripts, acciones o adjuntos). Exporte el documento de nuevo como PDF simple.", 400);
            kind = "pdf"; format = "pdf";
        }
        else
        {
            // Same pipeline as asset photos: validated, oriented and re-encoded without metadata.
            var prepared = await PhotoImageProcessor.PrepareAsync(new MemoryStream(bytes, false), ct);
            bytes = prepared.Bytes; kind = "image"; format = prepared.Format; width = prepared.Width; height = prepared.Height;
        }
        var sha = Convert.ToHexString(SHA256.HashData(bytes));
        MaintenanceUpload? sent = null; // Noted in the database before the file leaves the server.
        var stored = false;
        MaintenanceUploadResult result;
        try { result = await SaveAsync(); }
        catch (Exception) when (sent is not null)
        {
            // The file may be stored without its record. The user keeps the file and retries; what was not confirmed is removed.
            await journal.DiscardAsync(sent, stored);
            throw;
        }
        if (sent is not null && result.Id != requestId) await journal.DiscardAsync(sent, stored); // Another request attached the same content first.
        return result;

        async Task<MaintenanceUploadResult> SaveAsync()
        {
            await using var db = await contexts.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Held until the outcome is known, so a repeated send or a cleanup of this same request waits for it.
            await MaintenanceUploadJournal.LockRequestAsync(db, requestId, ct);
            var record = await db.Maintenances.AsNoTracking().Where(x => x.Id == maintenanceId).Select(x => new { x.EquipmentId, x.Status }).SingleOrDefaultAsync(ct)
                ?? throw new PhotoException("No se encontró el mantenimiento.", 404);
            if (record.Status == MaintenanceStatus.Cancelled) throw new PhotoException("Un mantenimiento cancelado no recibe evidencias.");
            var prior = await db.MaintenanceAttachments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == requestId, ct);
            if (prior is not null)
            {
                if (prior.MaintenanceId != maintenanceId || prior.Sha256 != sha) throw new PhotoException("Ese envío ya guardó otro archivo; no se reemplaza.");
                return new MaintenanceUploadResult(prior.Id, true);
            }
            if (await Same() is { } same) return new MaintenanceUploadResult(same, true);
            async Task CheckCapacityAsync()
            {
                if (await db.MaintenanceAttachments.CountAsync(x => x.MaintenanceId == maintenanceId, ct) >= MaxPerMaintenance)
                    throw new PhotoException($"Este mantenimiento ya tiene {MaxPerMaintenance} evidencias.");
            }
            await CheckCapacityAsync();
            sent = await journal.OpenAsync(maintenanceId, requestId, kind, format, ct);
            var version = await storage.StoreAsync(sent.StorageId, kind, format, bytes, ct);
            stored = true;
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM maintenance_records WHERE \"Id\"={maintenanceId} FOR UPDATE", ct);
            if (await db.Maintenances.AsNoTracking().AnyAsync(x => x.Id == maintenanceId && x.Status == MaintenanceStatus.Cancelled, ct))
                throw new PhotoException("El mantenimiento se canceló mientras se enviaba el archivo; no recibe evidencias.");
            if (await Same() is { } raced) return new MaintenanceUploadResult(raced, true);
            await CheckCapacityAsync(); // Under the record lock: another upload may have taken the last slot.
            var now = DateTimeOffset.UtcNow;
            db.MaintenanceAttachments.Add(new MaintenanceAttachment
            {
                Id = requestId, MaintenanceId = maintenanceId, EquipmentId = record.EquipmentId, Stage = stage, Kind = kind, StorageId = sent.StorageId,
                Format = format, StorageVersion = version, Sha256 = sha, ByteLength = bytes.Length, Width = width, Height = height,
                FileName = name, Note = cleanNote, UploadedAtUtc = now, UploadedById = actor.Id, UploadedByName = actor.Name
            });
            db.Operations.Add(new EquipmentOperation
            {
                Id = Guid.NewGuid(), RequestId = requestId, RequestHash = sha, EntityType = "Maintenance", EntityId = maintenanceId,
                EquipmentId = record.EquipmentId, Action = "MaintenanceAttachmentAdded", ActorId = actor.Id, ActorName = actor.Name, RecordedAtUtc = now,
                Note = cleanNote, AfterJson = JsonSerializer.Serialize(new { attachment = requestId, stage, kind, name, bytes = bytes.Length,
                    changes = new[] { new MaintenanceChange("Evidencia", null, MaintenanceSchedule.Label(stage) + " · " + name) } })
            });
            await db.SaveChangesAsync(ct);
            // Same transaction as the evidence: either the file belongs to a record or it can still be removed, never both.
            if (!await MaintenanceUploadJournal.ConfirmAsync(db, sent.Id, now, ct))
                throw new PhotoException("El envío tardó demasiado y el archivo se retiró. Vuelva a guardarlo.");
            await tx.CommitAsync(ct);
            return new MaintenanceUploadResult(requestId, false);

            async Task<Guid?> Same() => await db.MaintenanceAttachments.AsNoTracking().Where(x => x.MaintenanceId == maintenanceId && x.Sha256 == sha)
                .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        }
    }

    /// <summary>Only files under this prefix can ever be discarded; asset photos live elsewhere.</summary>
    public const string StoragePrefix = "inventario/mantenimientos/";

    public async Task<(byte[] Bytes, string ContentType, string FileName)> ReadAsync(ClaimsPrincipal user, Guid maintenanceId, Guid attachmentId,
        bool thumbnail, CancellationToken ct)
    {
        await access.AuthorizeAsync(user, false);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var item = await db.MaintenanceAttachments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == attachmentId && x.MaintenanceId == maintenanceId, ct)
            ?? throw new PhotoException("Evidencia no encontrada.", 404);
        var bytes = await storage.ReadAsync(item.StorageId, item.Kind, item.Format, item.StorageVersion, ct);
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), item.Sha256, StringComparison.Ordinal))
            throw new PhotoException("La evidencia almacenada no coincide con su huella; no se entrega.", 502);
        if (item.Kind == "pdf") return (bytes, "application/pdf", item.FileName);
        if (thumbnail) return (PhotoImageProcessor.Thumbnail(bytes), "image/jpeg", item.FileName);
        return (bytes, item.Format == "png" ? "image/png" : "image/jpeg", item.FileName);
    }
}
