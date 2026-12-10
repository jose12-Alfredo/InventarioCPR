using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Operations;

public sealed record PhotoCopy(Guid Evidence, string PublicId, long? Version, string? Format, string Sha256, long Length, bool ComparedWithOriginal);
public sealed record Attachment(string Name, string Sha256);
public sealed record Manifest(int Format, DateTimeOffset CreatedAtUtc, string CopySha256, DatabaseContent Content, PhotoCopy[] Photos, string[] MissingPhotos, Attachment[] Attachments)
{
    public bool IsComplete => MissingPhotos.Length == 0;
}

/// <summary>
/// A backup folder: one dated folder per backup (database, list of contents and keys) and a shared "fotos" folder.
/// Photos never change, so each one is downloaded once and named after its SHA-256.
/// </summary>
public static class Backup
{
    private const string Copy = "base.icpr", List = "contenido.icpr", Photos = "fotos", Partial = ".incompleto";

    public static string[] Find(string root) => !Directory.Exists(root) ? [] :
        [.. Directory.GetDirectories(root).Where(x => File.Exists(Path.Combine(x, List)) && !x.EndsWith(Partial, StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

    public static string CheckFolder(string root)
    {
        root = Path.GetFullPath(root);
        for (var folder = new DirectoryInfo(root); folder is not null; folder = folder.Parent)
            if (Path.Exists(Path.Combine(folder.FullName, ".git")))
                throw new OperationsException("Elija una carpeta fuera del código del proyecto: los respaldos nunca deben llegar a GitHub.");
        return root;
    }

    public static async Task<(string Folder, Manifest Manifest)> CreateAsync(string connection, string root, string password, IPhotoStorage? storage,
        string? attachments, Action<string> say, CancellationToken ct = default)
    {
        root = CheckFolder(root);
        Directory.CreateDirectory(Path.Combine(root, Photos));
        // One password for the whole folder. Discovering a typing mistake now avoids a backup that nobody can open later.
        var last = Find(root).LastOrDefault();
        var vault = new Vault(password, last is null ? null : Path.Combine(last, List));
        var previous = last is null ? null : ReadManifest(vault, last);

        using var memory = new MemoryStream();
        var content = await Database.ReadAsync(connection, memory, ct: ct);
        var copy = memory.ToArray();
        if (content.Tables.All(x => x.Name != "public.equipment")) throw new OperationsException("La base no contiene el inventario; no se creó ningún respaldo.");
        if (previous?.Content.Identity is { } known && content.Identity?.DatabaseId != known.DatabaseId)
            throw new OperationsException("Esta carpeta guarda respaldos de otra base. Use una carpeta distinta para cada una.");
        foreach (var x in content.Ignored) say($"Aviso: la tabla {x} no pertenece a la aplicación y no se respalda.");
        say($"Base leída: {content.Tables.Length} tablas y {content.Tables.Sum(x => x.Rows)} filas.");

        var photos = new List<PhotoCopy>();
        var missing = new List<string>();
        var downloaded = 0;
        foreach (var x in Evidences(copy))
        {
            // A legacy photo without a recorded hash keeps the one computed the first time it was downloaded.
            var hash = x.Sha256 ?? previous?.Photos.FirstOrDefault(p => p.Evidence == x.Id)?.Sha256;
            if (hash is not null && Path.Combine(root, Photos, hash + ".icpr") is var stored && File.Exists(stored) && Length(vault, stored, hash) is { } length)
            {
                photos.Add(new(x.Id, x.PublicId, x.Version, x.Format, hash, length, x.Sha256 is not null));
                continue;
            }
            try
            {
                if (storage is null) throw new OperationsException("sin acceso a Cloudinary");
                var bytes = await storage.ReadAsync(x.PublicId, x.Version, x.Format, ct);
                var actual = Hash(bytes);
                if (hash is not null && hash != actual) throw new OperationsException("la imagen no coincide con su huella registrada");
                var path = Path.Combine(root, Photos, actual + ".icpr");
                if (File.Exists(path) && Length(vault, path, actual) is null) File.Move(path, path + ".danado-" + DateTime.UtcNow.Ticks);
                if (!File.Exists(path)) vault.Write(path, actual, bytes);
                photos.Add(new(x.Id, x.PublicId, x.Version, x.Format, actual, bytes.Length, x.Sha256 is not null));
                if (++downloaded % 25 == 0) say($"Fotografías descargadas: {downloaded}.");
            }
            catch (Exception e) when (e is PhotoException or OperationsException or HttpRequestException || e is TaskCanceledException && !ct.IsCancellationRequested)
            {
                missing.Add(x.PublicId);
                say($"No se pudo respaldar la fotografía {x.PublicId}: {(e is OperationsException ? e.Message : "Cloudinary no la entregó")}.");
            }
        }

        var name = DateTime.Now.ToString("yyyy-MM-dd_HHmmss_fff", CultureInfo.InvariantCulture);
        var work = Path.Combine(root, name + Partial);
        Directory.CreateDirectory(work);
        vault.Write(Path.Combine(work, Copy), Copy, copy);
        var keys = new List<Attachment>();
        void AddKey(string file, byte[] bytes)
        {
            keys.Add(new(file, Hash(bytes)));
            vault.Write(Path.Combine(work, $"clave-{keys.Count}.icpr"), keys[^1].Sha256, bytes);
        }
        if (attachments is not null)
            foreach (var file in Directory.GetFiles(attachments))
                AddKey(Path.GetFileName(file), new FileInfo(file).Length <= 5 * 1024 * 1024 ? await File.ReadAllBytesAsync(file, ct)
                    : throw new OperationsException($"«{Path.GetFileName(file)}» es demasiado grande para ser una clave o un certificado."));
        else // Without a new folder, the keys of the previous backup still belong to this one.
            for (var i = 0; i < (previous?.Attachments.Length ?? 0); i++) AddKey(previous!.Attachments[i].Name, ReadAttachment(vault, last!, previous, i));
        if (keys.Count == 0) say("Aviso: este respaldo no incluye los certificados. Indique su carpeta con --claves al menos una vez.");
        var manifest = new Manifest(1, DateTimeOffset.UtcNow, Hash(copy), content, [.. photos], [.. missing], [.. keys]);
        vault.Write(Path.Combine(work, List), List, JsonSerializer.SerializeToUtf8Bytes(manifest));
        var folder = Path.Combine(root, name);
        Directory.Move(work, folder); // The final name appears only after everything was written.
        Verify(folder, password); // Reads it again from disk.
        say($"Fotografías: {photos.Count} en el respaldo, {downloaded} nuevas{(missing.Count > 0 ? $", {missing.Count} SIN RESPALDAR" : "")}.");
        return (folder, manifest);
    }

    /// <summary>Opens every file of a backup and compares it with the recorded hashes. Needs no connection.</summary>
    public static Manifest Verify(string folder, string password)
    {
        if (!File.Exists(Path.Combine(folder, List))) throw new OperationsException("Esa carpeta no contiene un respaldo terminado.");
        var vault = new Vault(password, Path.Combine(folder, List));
        var manifest = ReadManifest(vault, folder);
        using (var zip = OpenCopy(vault, folder, manifest))
            foreach (var table in manifest.Content.Tables)
            {
                using var entry = zip.GetEntry(table.Name + ".csv")?.Open() ?? throw new OperationsException($"Falta la tabla {table.Name} en el respaldo.");
                if (Convert.ToHexString(SHA256.HashData(entry)) != table.Sha256) throw new OperationsException($"La tabla {table.Name} del respaldo está dañada.");
            }
        foreach (var photo in manifest.Photos) _ = ReadPhoto(vault, folder, photo);
        for (var i = 0; i < manifest.Attachments.Length; i++) _ = ReadAttachment(vault, folder, manifest, i);
        return manifest;
    }

    /// <summary>Rebuilds the database of a backup in an empty one and confirms that it is identical.</summary>
    public static async Task<(Manifest Manifest, string[] Notes)> RestoreAsync(string folder, string password, string connection, CancellationToken ct = default)
    {
        var manifest = Verify(folder, password); // Before touching the destination.
        using var copy = OpenCopy(new Vault(password, Path.Combine(folder, List)), folder, manifest);
        return (manifest, await Database.LoadAsync(connection, manifest.Content, copy, ct));
    }

    /// <summary>Writes the original photos and keys, readable, into a new folder.</summary>
    public static Manifest Extract(string folder, string password, string destination)
    {
        destination = CheckFolder(destination);
        if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any()) throw new OperationsException("La carpeta de destino no está vacía.");
        var manifest = Verify(folder, password);
        var vault = new Vault(password, Path.Combine(folder, List));
        foreach (var photo in manifest.Photos)
            Save(Path.Combine(destination, Photos, photo.PublicId.Replace('/', Path.DirectorySeparatorChar) + "." + (photo.Format ?? "jpg")), ReadPhoto(vault, folder, photo));
        for (var i = 0; i < manifest.Attachments.Length; i++)
            Save(Path.Combine(destination, "claves", manifest.Attachments[i].Name), ReadAttachment(vault, folder, manifest, i));
        return manifest;

        void Save(string path, byte[] bytes)
        {
            path = Path.GetFullPath(path);
            if (!path.StartsWith(destination + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new OperationsException("El respaldo contiene un nombre de archivo no permitido.");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
    }

    /// <summary>Uploads to Cloudinary only the photos it no longer has, under their original identifier. Existing ones are never replaced.</summary>
    public static async Task<(int Present, int Uploaded)> ReturnPhotosAsync(string folder, string password, IPhotoStorage storage, Action<string> say, CancellationToken ct = default)
    {
        var manifest = Verify(folder, password);
        var vault = new Vault(password, Path.Combine(folder, List));
        int present = 0, uploaded = 0;
        foreach (var photo in manifest.Photos)
        {
            try
            {
                if (Hash(await storage.ReadAsync(photo.PublicId, photo.Version, photo.Format, ct)) == photo.Sha256) { present++; continue; }
            }
            catch (PhotoException) { } // Not available: upload it. StoreAsync itself refuses to replace a different image.
            await storage.StoreAsync(new PhotoContent(ReadPhoto(vault, folder, photo), photo.Format ?? "jpg", 0, 0), photo.PublicId, ct);
            uploaded++;
            say($"Repuesta: {photo.PublicId}.");
        }
        return (present, uploaded);
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    /// <summary>Size of a stored photo, or null when the file cannot be opened or is damaged.</summary>
    private static long? Length(Vault vault, string path, string hash)
    {
        try { var bytes = vault.Read(path, hash); return Hash(bytes) == hash ? bytes.Length : null; }
        catch (OperationsException) { return null; }
    }

    private static Manifest ReadManifest(Vault vault, string folder)
    {
        var manifest = JsonSerializer.Deserialize<Manifest>(vault.Read(Path.Combine(folder, List), List))!;
        return manifest.Format == 1 ? manifest : throw new OperationsException("El respaldo se hizo con una versión más nueva de esta herramienta.");
    }

    private static ZipArchive OpenCopy(Vault vault, string folder, Manifest manifest)
    {
        var bytes = vault.Read(Path.Combine(folder, Copy), Copy);
        if (Hash(bytes) != manifest.CopySha256) throw new OperationsException("La copia de la base no es la de este respaldo.");
        return new(new MemoryStream(bytes, false), ZipArchiveMode.Read);
    }

    private static byte[] ReadPhoto(Vault vault, string folder, PhotoCopy photo)
    {
        var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(folder))!, Photos, photo.Sha256 + ".icpr");
        if (!File.Exists(path)) throw new OperationsException($"Falta la fotografía {photo.PublicId}. La carpeta «fotos» debe acompañar al respaldo.");
        var bytes = vault.Read(path, photo.Sha256);
        return Hash(bytes) == photo.Sha256 ? bytes : throw new OperationsException($"La fotografía {photo.PublicId} está dañada.");
    }

    private static byte[] ReadAttachment(Vault vault, string folder, Manifest manifest, int index) =>
        vault.Read(Path.Combine(folder, $"clave-{index + 1}.icpr"), manifest.Attachments[index].Sha256);

    private sealed record Evidence(Guid Id, string PublicId, string? Sha256, string? Format, long? Version);

    // Read from the copy itself, so photos and rows belong to the same instant.
    private static List<Evidence> Evidences(byte[] copy)
    {
        using var zip = new ZipArchive(new MemoryStream(copy, false), ZipArchiveMode.Read);
        using var reader = new StreamReader(zip.GetEntry("public.photo_evidence.csv")!.Open());
        var rows = ReadCsv(reader);
        int Column(string name) => Array.IndexOf(rows[0], name) is >= 0 and var i ? i : throw new OperationsException("Las fotografías de esta base tienen una versión no compatible.");
        int id = Column(nameof(PhotoEvidence.Id)), publicId = Column(nameof(PhotoEvidence.CloudinaryPublicId)), hash = Column(nameof(PhotoEvidence.Sha256)),
            format = Column(nameof(PhotoEvidence.Format)), version = Column(nameof(PhotoEvidence.CloudinaryVersion));
        return [.. rows.Skip(1).Select(x => new Evidence(Guid.Parse(x[id]!), x[publicId]!, x[hash]?.ToUpperInvariant(), x[format],
            x[version] is { } v ? long.Parse(v, CultureInfo.InvariantCulture) : null))];
    }

    /// <summary>CSV exactly as PostgreSQL writes it here: quoted values, and NULL as an unquoted empty field.</summary>
    internal static List<string?[]> ReadCsv(TextReader reader)
    {
        var rows = new List<string?[]>();
        var row = new List<string?>();
        var value = new StringBuilder();
        bool inside = false, quoted = false;
        void EndValue() { row.Add(quoted || value.Length > 0 ? value.ToString() : null); value.Clear(); quoted = false; }
        void EndRow() { EndValue(); rows.Add([.. row]); row.Clear(); }
        for (int next; (next = reader.Read()) >= 0;)
        {
            var c = (char)next;
            if (inside)
            {
                if (c != '"') value.Append(c);
                else if (reader.Peek() == '"') { reader.Read(); value.Append('"'); }
                else inside = false;
            }
            else if (c == '"') inside = quoted = true;
            else if (c == ',') EndValue();
            else if (c == '\n') EndRow();
            else if (c != '\r') value.Append(c);
        }
        if (row.Count > 0 || value.Length > 0 || quoted) EndRow();
        return rows;
    }
}
