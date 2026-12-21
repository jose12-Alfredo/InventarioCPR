using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InventarioCPR.Application.Maintenance;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Operations;

public sealed record PhotoCopy(Guid Evidence, string PublicId, long? Version, string? Format, string Sha256, long Length, bool ComparedWithOriginal);
public sealed record Attachment(string Name, string Sha256);
/// <summary>One maintenance file and the record it belongs to, so the relation can be checked and read without a database.</summary>
public sealed record EvidenceCopy(Guid Id, Guid MaintenanceId, string Maintenance, string Asset, string Stage, string Kind, string FileName,
    string StorageId, long? Version, string Format, string Sha256, long Length)
{
    public override string ToString() => $"«{FileName}» del mantenimiento {Maintenance}";
}
public sealed record MissingEvidence(Guid Id, string Maintenance, string FileName, string StorageId, string Reason)
{
    public override string ToString() => $"«{FileName}» del mantenimiento {Maintenance}: {Reason}";
}
public sealed record Manifest(int Format, DateTimeOffset CreatedAtUtc, string CopySha256, DatabaseContent Content, PhotoCopy[] Photos, string[] MissingPhotos, Attachment[] Attachments,
    EvidenceCopy[]? Evidence = null, MissingEvidence[]? MissingEvidence = null)
{
    // Null in backups made before maintenance files existed.
    public EvidenceCopy[] Evidence { get; init; } = Evidence ?? [];
    public MissingEvidence[] MissingEvidence { get; init; } = MissingEvidence ?? [];
    public bool IsComplete => MissingPhotos.Length == 0 && MissingEvidence.Length == 0;
}
/// <summary>Result of putting files back, or of comparing the storage with a database.</summary>
public sealed record FilesResult(int Present, int Uploaded, string[] Problems);

/// <summary>
/// A backup folder: one dated folder per backup (database, list of contents and keys) and the shared folders "fotos" and "evidencias"
/// (maintenance photos, invoices, receipts and reports). Those files never change, so each one is downloaded once and named after its SHA-256.
/// </summary>
public static class Backup
{
    private const string Copy = "base.icpr", List = "contenido.icpr", Photos = "fotos", Evidence = "evidencias", Partial = ".incompleto";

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
        string? attachments, Action<string> say, IMaintenanceFileStorage? files = null, CancellationToken ct = default)
    {
        root = CheckFolder(root);
        Directory.CreateDirectory(Path.Combine(root, Photos));
        Directory.CreateDirectory(Path.Combine(root, Evidence));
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
        foreach (var x in PhotoRows(copy))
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
                Keep(vault, Path.Combine(root, Photos, actual + ".icpr"), actual, bytes);
                photos.Add(new(x.Id, x.PublicId, x.Version, x.Format, actual, bytes.Length, x.Sha256 is not null));
                if (++downloaded % 25 == 0) say($"Fotografías descargadas: {downloaded}.");
            }
            catch (Exception e) when (Unavailable(e, ct))
            {
                missing.Add(x.PublicId);
                say($"No se pudo respaldar la fotografía {x.PublicId}: {(e is OperationsException ? e.Message : "Cloudinary no la entregó")}.");
            }
        }

        var evidence = new List<EvidenceCopy>();
        var missingEvidence = new List<MissingEvidence>();
        var newEvidence = 0;
        foreach (var x in MaintenanceFiles(copy))
        {
            var path = Path.Combine(root, Evidence, x.Sha256 + ".icpr");
            if (File.Exists(path) && Length(vault, path, x.Sha256) is { } length) { evidence.Add(x with { Length = length }); continue; }
            try
            {
                if (files is null) throw new OperationsException("sin acceso al almacenamiento");
                var bytes = await files.ReadAsync(x.StorageId, x.Kind, x.Format, x.Version, ct);
                if (Hash(bytes) != x.Sha256) throw new OperationsException("el archivo no coincide con su huella registrada");
                Keep(vault, path, x.Sha256, bytes);
                evidence.Add(x with { Length = bytes.Length });
                if (++newEvidence % 25 == 0) say($"Evidencias descargadas: {newEvidence}.");
            }
            catch (Exception e) when (Unavailable(e, ct))
            {
                missingEvidence.Add(new(x.Id, x.Maintenance, x.FileName, x.StorageId, e is OperationsException ? e.Message : "el almacenamiento no lo entregó"));
                say($"No se pudo respaldar {missingEvidence[^1]}.");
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
        var manifest = new Manifest(Current, DateTimeOffset.UtcNow, Hash(copy), content, [.. photos], [.. missing], [.. keys], [.. evidence], [.. missingEvidence]);
        vault.Write(Path.Combine(work, List), List, JsonSerializer.SerializeToUtf8Bytes(manifest));
        var folder = Path.Combine(root, name);
        Directory.Move(work, folder); // The final name appears only after everything was written.
        Verify(folder, password); // Reads it again from disk.
        say($"Fotografías: {photos.Count} en el respaldo, {downloaded} nuevas{(missing.Count > 0 ? $", {missing.Count} SIN RESPALDAR" : "")}.");
        say($"Evidencias de mantenimiento: {evidence.Count} en el respaldo, {newEvidence} nuevas{(missingEvidence.Count > 0 ? $", {missingEvidence.Count} SIN RESPALDAR" : "")}.");
        return (folder, manifest);

        static void Keep(Vault vault, string path, string hash, byte[] bytes)
        {
            if (File.Exists(path) && Length(vault, path, hash) is null) File.Move(path, path + ".danado-" + DateTime.UtcNow.Ticks);
            if (!File.Exists(path)) vault.Write(path, hash, bytes);
        }
    }

    /// <summary>
    /// Opens every file of a backup, compares it with the recorded hashes and checks that each maintenance file still belongs to its record.
    /// Names everything that is lost or damaged, not only the first. Needs no connection.
    /// </summary>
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
        var problems = new List<string>();
        void Try(Func<byte[]> open) { try { _ = open(); } catch (OperationsException e) { problems.Add(e.Message); } }
        foreach (var photo in manifest.Photos) Try(() => ReadPhoto(vault, folder, photo));
        foreach (var file in manifest.Evidence) Try(() => ReadEvidence(vault, folder, file));
        foreach (var i in Enumerable.Range(0, manifest.Attachments.Length)) Try(() => ReadAttachment(vault, folder, manifest, i));

        // The list must say the same as the maintenance rows of the copy. A row without a file is announced, never ignored.
        var listed = manifest.Evidence.ToDictionary(x => x.Id);
        var known = manifest.MissingEvidence.Select(x => x.Id).ToHashSet();
        var unlisted = new List<MissingEvidence>();
        foreach (var row in MaintenanceFiles(vault.Read(Path.Combine(folder, Copy), Copy)))
            if (listed.Remove(row.Id, out var file)) { if (file with { Length = 0 } != row) problems.Add($"La relación de {row} no coincide con la base respaldada."); }
            else if (!known.Contains(row.Id)) unlisted.Add(new(row.Id, row.Maintenance, row.FileName, row.StorageId, "el respaldo se hizo sin incluir evidencias"));
        problems.AddRange(listed.Values.Select(x => $"El archivo {x} no figura en la base respaldada."));
        if (problems.Count > 0)
            throw new OperationsException($"El respaldo tiene {problems.Count} {(problems.Count == 1 ? "problema" : "problemas")}: {string.Join(" ", problems.Take(20))}{(problems.Count > 20 ? " …" : "")}");
        return unlisted.Count == 0 ? manifest : manifest with { MissingEvidence = [.. manifest.MissingEvidence, .. unlisted] };
    }

    /// <summary>Rebuilds the database of a backup in an empty one and confirms that it is identical.</summary>
    public static async Task<(Manifest Manifest, string[] Notes)> RestoreAsync(string folder, string password, string connection, CancellationToken ct = default)
    {
        var manifest = Verify(folder, password); // Before touching the destination.
        using var copy = OpenCopy(new Vault(password, Path.Combine(folder, List)), folder, manifest);
        return (manifest, await Database.LoadAsync(connection, manifest.Content, copy, ct));
    }

    /// <summary>Writes the original photos, maintenance files and keys, readable, into a new folder, with a list that relates each file to its maintenance.</summary>
    public static Manifest Extract(string folder, string password, string destination)
    {
        destination = CheckFolder(destination);
        if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any()) throw new OperationsException("La carpeta de destino no está vacía.");
        var manifest = Verify(folder, password);
        var vault = new Vault(password, Path.Combine(folder, List));
        foreach (var photo in manifest.Photos)
            Save(Path.Combine(destination, Photos, photo.PublicId.Replace('/', Path.DirectorySeparatorChar) + "." + (photo.Format ?? "jpg")), ReadPhoto(vault, folder, photo));
        var index = new List<string?[]> { new[] { "Mantenimiento", "Activo", "Tipo de evidencia", "Archivo original", "Archivo extraído", "SHA-256" } };
        foreach (var file in manifest.Evidence)
        {
            var place = Path.Combine(file.Maintenance, $"{file.Stage}-{file.Id.ToString("N")[..8]}-{SafeName(file)}");
            Save(Path.Combine(destination, Evidence, place), ReadEvidence(vault, folder, file));
            index.Add([file.Maintenance, file.Asset, file.Stage, file.FileName, place, file.Sha256]);
        }
        if (index.Count > 1) Save(Path.Combine(destination, Evidence, "indice.csv"), MaintenanceReports.Csv(index));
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

    /// <summary>
    /// Uploads only the photos and maintenance files the storage no longer has, under their original identifier, and reads each one again.
    /// Existing ones are never replaced. One that fails is reported and does not stop the others.
    /// </summary>
    public static async Task<FilesResult> ReturnFilesAsync(string folder, string password, IPhotoStorage photos, IMaintenanceFileStorage files, Action<string> say, CancellationToken ct = default)
    {
        var manifest = Verify(folder, password);
        var vault = new Vault(password, Path.Combine(folder, List));
        int present = 0, uploaded = 0;
        var problems = manifest.MissingPhotos.Select(x => $"La fotografía {x} no está en el respaldo.").Concat(manifest.MissingEvidence.Select(x => $"Sin copia: {x}.")).ToList();
        foreach (var x in manifest.Photos)
            await Return($"la fotografía {x.PublicId}", x.Sha256, version => photos.ReadAsync(x.PublicId, version ?? x.Version, x.Format, ct),
                async () => (await photos.StoreAsync(new PhotoContent(ReadPhoto(vault, folder, x), x.Format ?? "jpg", 0, 0), x.PublicId, ct)).Version);
        foreach (var x in manifest.Evidence)
            await Return(x.ToString(), x.Sha256, version => files.ReadAsync(x.StorageId, x.Kind, x.Format, version ?? x.Version, ct),
                () => files.StoreAsync(x.StorageId, x.Kind, x.Format, ReadEvidence(vault, folder, x), ct));
        return new(present, uploaded, [.. problems]);

        async Task Return(string name, string hash, Func<long?, Task<byte[]>> read, Func<Task<long>> store)
        {
            try
            {
                if (Hash(await read(null)) == hash) { present++; return; }
            }
            catch (Exception e) when (Unavailable(e, ct)) { } // Not available: upload it. The storage itself refuses to replace a different file.
            try
            {
                var version = await store();
                if (Hash(await read(version)) != hash) throw new OperationsException("lo guardado no coincide con el respaldo");
                uploaded++;
                say($"Repuesto: {name}.");
            }
            catch (Exception e) when (Unavailable(e, ct)) { problems.Add($"No se pudo reponer {name}: {(e is OperationsException or PhotoException ? e.Message : "el almacenamiento no respondió")}"); }
        }
    }

    /// <summary>Reads from the storage every photo and maintenance file a database refers to and compares its hash. Changes nothing.</summary>
    public static async Task<FilesResult> CheckFilesAsync(string connection, IPhotoStorage photos, IMaintenanceFileStorage files, CancellationToken ct = default)
    {
        using var memory = new MemoryStream();
        await Database.ReadAsync(connection, memory, ct: ct);
        var copy = memory.ToArray();
        var present = 0; var problems = new List<string>();
        foreach (var x in PhotoRows(copy)) await Check($"la fotografía {x.PublicId}", x.Sha256, () => photos.ReadAsync(x.PublicId, x.Version, x.Format, ct));
        foreach (var x in MaintenanceFiles(copy)) await Check(x.ToString(), x.Sha256, () => files.ReadAsync(x.StorageId, x.Kind, x.Format, x.Version, ct));
        return new(present, 0, [.. problems]);

        async Task Check(string name, string? hash, Func<Task<byte[]>> read)
        {
            try
            {
                var actual = Hash(await read());
                if (hash is not null && hash != actual) problems.Add($"Alterado en el almacenamiento: {name}.");
                else present++;
            }
            catch (Exception e) when (Unavailable(e, ct)) { problems.Add($"No está en el almacenamiento: {name}."); }
        }
    }

    // What a storage can answer when a file is not there: its own message, a network problem, or a missing file in the local rehearsal folder.
    private static bool Unavailable(Exception e, CancellationToken ct) =>
        e is PhotoException or OperationsException or HttpRequestException or IOException or UnauthorizedAccessException || e is TaskCanceledException && !ct.IsCancellationRequested;

    /// <summary>The name the person gave the file, without characters that Windows rejects and with the real extension.</summary>
    private static string SafeName(EvidenceCopy file)
    {
        var name = string.Concat(Path.GetFileNameWithoutExtension(file.FileName).Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.' ? c : '_')).Trim(' ', '.');
        return (name.Length > 80 ? name[..80].Trim(' ', '.') : name.Length == 0 ? "archivo" : name) + "." + file.Format;
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    /// <summary>Size of a stored photo, or null when the file cannot be opened or is damaged.</summary>
    private static long? Length(Vault vault, string path, string hash)
    {
        try { var bytes = vault.Read(path, hash); return Hash(bytes) == hash ? bytes.Length : null; }
        catch (OperationsException) { return null; }
    }

    // 1: without maintenance files. An older tool refuses format 2 instead of forgetting them.
    private const int Current = 2;

    private static Manifest ReadManifest(Vault vault, string folder)
    {
        var manifest = JsonSerializer.Deserialize<Manifest>(vault.Read(Path.Combine(folder, List), List))!;
        return manifest.Format is >= 1 and <= Current ? manifest : throw new OperationsException("El respaldo se hizo con una versión más nueva de esta herramienta.");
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

    private static byte[] ReadEvidence(Vault vault, string folder, EvidenceCopy file)
    {
        var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(folder))!, Evidence, file.Sha256 + ".icpr");
        if (!File.Exists(path)) throw new OperationsException($"Falta el archivo {file}. La carpeta «evidencias» debe acompañar al respaldo.");
        byte[] bytes;
        try { bytes = vault.Read(path, file.Sha256); }
        catch (OperationsException) { throw new OperationsException($"El archivo {file} está dañado."); }
        return Hash(bytes) == file.Sha256 && bytes.Length == file.Length ? bytes : throw new OperationsException($"El archivo {file} está dañado.");
    }

    private static byte[] ReadAttachment(Vault vault, string folder, Manifest manifest, int index) =>
        vault.Read(Path.Combine(folder, $"clave-{index + 1}.icpr"), manifest.Attachments[index].Sha256);

    private sealed record PhotoRow(Guid Id, string PublicId, string? Sha256, string? Format, long? Version);

    // Read from the copy itself, so photos and rows belong to the same instant.
    private static List<PhotoRow> PhotoRows(byte[] copy)
    {
        using var zip = new ZipArchive(new MemoryStream(copy, false), ZipArchiveMode.Read);
        var (rows, column) = Rows(zip, "photo_evidence")!.Value;
        int id = column(nameof(PhotoEvidence.Id)), publicId = column(nameof(PhotoEvidence.CloudinaryPublicId)), hash = column(nameof(PhotoEvidence.Sha256)),
            format = column(nameof(PhotoEvidence.Format)), version = column(nameof(PhotoEvidence.CloudinaryVersion));
        return [.. rows.Skip(1).Select(x => new PhotoRow(Guid.Parse(x[id]!), x[publicId]!, x[hash]?.ToUpperInvariant(), x[format],
            x[version] is { } v ? long.Parse(v, CultureInfo.InvariantCulture) : null))];
    }

    /// <summary>Every maintenance file of the copy with the number and asset of its record. Empty before that module existed.</summary>
    private static List<EvidenceCopy> MaintenanceFiles(byte[] copy)
    {
        using var zip = new ZipArchive(new MemoryStream(copy, false), ZipArchiveMode.Read);
        if (Rows(zip, "maintenance_attachments") is not { } files || files.Rows.Count == 1) return [];
        Dictionary<string, string> Names(string table, string value)
        {
            var (rows, column) = Rows(zip, table)!.Value; int key = column("Id"), name = column(value);
            return rows.Skip(1).ToDictionary(x => x[key]!, x => x[name] ?? "");
        }
        var numbers = Names("maintenance_records", nameof(MaintenanceRecord.Number)); var codes = Names("equipment", nameof(Equipment.Code));
        var at = files.Column;
        int id = at(nameof(MaintenanceAttachment.Id)), maintenance = at(nameof(MaintenanceAttachment.MaintenanceId)), asset = at(nameof(MaintenanceAttachment.EquipmentId)),
            stage = at(nameof(MaintenanceAttachment.Stage)), kind = at(nameof(MaintenanceAttachment.Kind)), storage = at(nameof(MaintenanceAttachment.StorageId)),
            format = at(nameof(MaintenanceAttachment.Format)), version = at(nameof(MaintenanceAttachment.StorageVersion)), hash = at(nameof(MaintenanceAttachment.Sha256)), file = at(nameof(MaintenanceAttachment.FileName));
        return [.. files.Rows.Skip(1).Select(x => new EvidenceCopy(Guid.Parse(x[id]!), Guid.Parse(x[maintenance]!),
            MaintenanceSchedule.Reference(long.Parse(numbers[x[maintenance]!], CultureInfo.InvariantCulture)), codes[x[asset]!],
            MaintenanceSchedule.Label(Enum.Parse<MaintenanceAttachmentStage>(x[stage]!)), x[kind]!, x[file]!, x[storage]!,
            x[version] is { } v ? long.Parse(v, CultureInfo.InvariantCulture) : null, x[format]!, x[hash]!.ToUpperInvariant(), 0))];
    }

    private static (List<string?[]> Rows, Func<string, int> Column)? Rows(ZipArchive zip, string table)
    {
        if (zip.GetEntry($"public.{table}.csv") is not { } entry) return null;
        using var reader = new StreamReader(entry.Open());
        var rows = ReadCsv(reader);
        return (rows, name => Array.IndexOf(rows[0], name) is >= 0 and var i ? i : throw new OperationsException($"La tabla {table} de esta base tiene una versión no compatible."));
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
