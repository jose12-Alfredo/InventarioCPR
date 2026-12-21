using System.Net;
using System.Security.Cryptography;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using InventarioCPR.Application.Maintenance;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Photos;

namespace InventarioCPR.Infrastructure.Maintenance;

/// <summary>
/// Same Cloudinary account and folder rules as asset photos. Images reuse the photo storage; PDFs are private «raw» resources.
/// Signed URLs are only used by the server; browsers receive the bytes through the authorized endpoint.
/// </summary>
public sealed class CloudinaryMaintenanceStorage(IPhotoStorage photos, IConfiguration configuration, IHttpClientFactory clients) : IMaintenanceFileStorage
{
    public async Task<long> StoreAsync(string storageId, string kind, string format, byte[] bytes, CancellationToken ct = default)
    {
        if (kind == "image") return (await photos.StoreAsync(new PhotoContent(bytes, format, 0, 0), storageId, ct)).Version;
        var client = Client(); var publicId = RawId(storageId, format);
        var existing = await client.GetResourceAsync(new GetResourceParams(publicId) { Type = "authenticated", ResourceType = ResourceType.Raw }, ct);
        if (existing.Error is null)
        {
            var version = long.Parse(existing.Version, System.Globalization.CultureInfo.InvariantCulture);
            var previous = await ReadAsync(storageId, kind, format, version, ct);
            if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(previous), SHA256.HashData(bytes)))
                throw new PhotoException("Ese envío ya contiene otro documento; no se sobrescribirá.");
            return version;
        }
        if (existing.StatusCode != HttpStatusCode.NotFound) throw new PhotoException("No se pudo comprobar el almacenamiento. Reintente el mismo archivo.", 502);
        using var stream = new MemoryStream(bytes, false);
        var result = await client.UploadAsync(new RawUploadParams
        {
            File = new FileDescription("documento." + format, stream), PublicId = publicId, Type = "authenticated",
            Overwrite = false, UniqueFilename = false, AssetFolder = DatabaseEnvironment.PhotoFolder(configuration)
        }, type: "raw", cancellationToken: ct);
        if (result.Error is not null || result.PublicId != publicId)
            throw new PhotoException("No se confirmó la subida del documento. Reintente el mismo archivo.", 502);
        return long.Parse(result.Version, System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task<byte[]> ReadAsync(string storageId, string kind, string format, long? version, CancellationToken ct = default)
    {
        if (kind == "image") return await photos.ReadAsync(storageId, version, format, ct);
        // Always the current document: one uploaded again from a backup has a new version. Callers compare the SHA-256.
        return await DownloadAsync(Client(), RawId(storageId, format), ct) ?? throw new PhotoException("El documento privado no está disponible.", 502);
    }

    /// <summary>
    /// Cloudinary refuses PDFs on its delivery addresses, signed ones included («deny or ACL failure», a default of the account
    /// that this application does not change). Its private download API, signed with the key and valid for a few minutes, delivers them.
    /// </summary>
    private async Task<byte[]?> DownloadAsync(Cloudinary client, string publicId, CancellationToken ct)
    {
        var url = client.DownloadPrivate(publicId, null, "", "authenticated", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds(), "raw");
        var uri = new Uri(url);
        if (uri.Scheme != "https" || uri.Host != "api.cloudinary.com") throw new PhotoException("Destino de almacenamiento no permitido.", 502);
        using var response = await clients.CreateClient("private-photos").GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        if (!response.IsSuccessStatusCode) throw new PhotoException("No se pudo recuperar el documento privado.", 502);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await MaintenanceAttachmentService.ReadBoundedAsync(stream, ct);
    }

    public async Task DeleteAsync(string storageId, string kind, string format, CancellationToken ct = default)
    {
        if (!storageId.StartsWith(MaintenanceAttachmentService.StoragePrefix, StringComparison.Ordinal)) throw new PhotoException("Solo se retiran evidencias sin confirmar.");
        ct.ThrowIfCancellationRequested();
        var result = await Client().DestroyAsync(new DeletionParams(kind == "image" ? storageId : RawId(storageId, format))
        {
            Type = "authenticated", ResourceType = kind == "image" ? ResourceType.Image : ResourceType.Raw, Invalidate = true
        });
        if (result.Error is not null || result.Result is not ("ok" or "not found")) throw new PhotoException("No se pudo retirar el archivo sin confirmar.", 502);
    }

    /// <summary>
    /// Cloudinary keeps a document's extension in its name: asked for «…/id» it stores «…/id.pdf». Every call uses that full name,
    /// or the upload looks unconfirmed and the document can be neither read nor removed. Images keep their name without extension.
    /// </summary>
    public static string RawId(string storageId, string format) => storageId + "." + format;

    private Cloudinary Client()
    {
        var name = configuration["Cloudinary:CloudName"]; var key = configuration["Cloudinary:ApiKey"]; var secret = configuration["Cloudinary:ApiSecret"];
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(secret))
            throw new PhotoException("El almacenamiento de archivos no está configurado en el servidor.", 503);
        return new Cloudinary(new Account(name, key, secret));
    }
}

/// <summary>Development only: keeps evidence in a local folder so the module can be exercised without Cloudinary.</summary>
public sealed class LocalMaintenanceStorage(string folder) : IMaintenanceFileStorage
{
    private string PathOf(string storageId, string format) =>
        Path.Combine(folder, storageId.Replace('/', Path.DirectorySeparatorChar) + "." + format);

    public async Task<long> StoreAsync(string storageId, string kind, string format, byte[] bytes, CancellationToken ct = default)
    {
        var path = PathOf(storageId, format);
        if (File.Exists(path))
        {
            if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(await File.ReadAllBytesAsync(path, ct)), SHA256.HashData(bytes)))
                throw new PhotoException("Ese envío ya contiene otro archivo; no se sobrescribirá.");
            return 1;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Written aside and moved: an interrupted write never leaves a truncated file under the final name.
        var partial = path + "." + Guid.NewGuid().ToString("N") + ".partial";
        try
        {
            await File.WriteAllBytesAsync(partial, bytes, ct);
            File.Move(partial, path);
        }
        finally { File.Delete(partial); }
        return 1;
    }

    public Task DeleteAsync(string storageId, string kind, string format, CancellationToken ct = default)
    {
        if (!storageId.StartsWith(MaintenanceAttachmentService.StoragePrefix, StringComparison.Ordinal)) throw new PhotoException("Solo se retiran evidencias sin confirmar.");
        var path = PathOf(storageId, format);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public Task<byte[]> ReadAsync(string storageId, string kind, string format, long? version, CancellationToken ct = default) =>
        File.ReadAllBytesAsync(PathOf(storageId, format), ct);
}
