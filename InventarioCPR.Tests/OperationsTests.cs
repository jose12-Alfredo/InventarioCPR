using System.Security.Cryptography;
using System.Text;
using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Maintenance;
using InventarioCPR.Application.Photos;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Security;
using InventarioCPR.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace InventarioCPR.Tests;

/// <summary>Preparation, backup and recovery over disposable local databases, fictitious records and an in-memory photo store.</summary>
public sealed class OperationsTests
{
    private const string Password = "Respaldo-Ficticio-2026";
    private static readonly Administrator Admin = new("admin.ficticio", "admin@example.invalid", "Administrador-Ficticio-1");

    [Fact]
    public void EncryptedFilesRejectOtherPasswordsPurposesAndAnyChange()
    {
        using var folder = new Folder();
        var path = Path.Combine(folder.Path, "a.icpr"); var secret = Encoding.UTF8.GetBytes("Contenido ficticio confidencial");
        Assert.Contains("16", Assert.Throws<OperationsException>(() => new Vault("corta")).Message);
        new Vault(Password).Write(path, "uso", secret);
        Assert.Equal(secret, new Vault(Password, path).Read(path, "uso"));
        Assert.Equal(-1, File.ReadAllBytes(path).AsSpan().IndexOf("ficticio"u8));
        Assert.Throws<OperationsException>(() => new Vault(Password + "x").Read(path, "uso"));
        Assert.Throws<OperationsException>(() => new Vault(Password).Read(path, "otro uso"));
        var original = File.ReadAllBytes(path);
        foreach (var position in new[] { 0, 12, 30, 60, original.Length - 1 }) // Mark, password salt, file salt, tag, content.
        {
            var damaged = (byte[])original.Clone(); damaged[position] ^= 1; File.WriteAllBytes(path, damaged);
            Assert.Throws<OperationsException>(() => new Vault(Password).Read(path, "uso"));
        }
        File.WriteAllBytes(path, original[..40]); Assert.Throws<OperationsException>(() => new Vault(Password).Read(path, "uso"));
        Assert.Throws<IOException>(() => new Vault(Password).Write(path, "uso", secret)); // Never overwrites.
    }

    [Fact]
    public void ConnectionsAreStrictAndBackupsStayOutOfTheRepository()
    {
        var neon = Database.Normalize("'postgresql://usuario:cl%40ve@ep-ficticio-123-pooler.region.ejemplo.invalid/neondb?sslmode=require&channel_binding=require'");
        var target = new NpgsqlConnectionStringBuilder(neon);
        Assert.Equal(("ep-ficticio-123.region.ejemplo.invalid", "neondb", "usuario", "cl@ve", SslMode.VerifyFull), (target.Host, target.Database, target.Username, target.Password, target.SslMode));
        Assert.False(Database.IsLocal(neon)); Assert.DoesNotContain("cl@ve", Database.Describe(neon));
        Assert.True(Database.IsLocal(Database.Normalize("Host=127.0.0.1;Port=1;Database=x;Username=y")));
        Assert.DoesNotContain("secreto", Assert.Throws<OperationsException>(() => Database.Normalize("esto no es secreto=1;")).Message);
        Assert.Throws<OperationsException>(() => Database.Normalize("Host=uno,dos;Database=x"));
        var root = Directory.CreateTempSubdirectory("icpr-backup-path-");
        try
        {
            Directory.CreateDirectory(Path.Combine(root.FullName, "repo", ".git"));
            var inside = Path.Combine(root.FullName, "repo", "bin", "respaldos");
            Assert.Contains("GitHub", Assert.Throws<OperationsException>(() => Backup.CheckFolder(inside)).Message);
            var outside = Path.Combine(root.FullName, "respaldos");
            Assert.Equal(outside, Backup.CheckFolder(outside));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public void CsvKeepsNullsEmptyTextQuotesAndLineBreaks()
    {
        var rows = Backup.ReadCsv(new StringReader("\"a\",\"b\",\"c\"\n\"uno, dos\",,\"\"\n\"di \"\"hola\"\"\nañadir\",\"ñ\",\"x\"\n"));
        Assert.Equal(3, rows.Count); Assert.True(rows[1].SequenceEqual(["uno, dos", null, ""])); Assert.True(rows[2].SequenceEqual(["di \"hola\"\nañadir", "ñ", "x"]));
    }

    [CategoryLocalFact]
    public async Task PreparationIsCompletePermanentAndOnlyForANewDatabase()
    {
        await using var db = await Disposable.Create();
        await Assert.ThrowsAsync<OperationsException>(() => Setup.PrepareAsync(db.Connection, DatabaseIdentity.Production, Admin with { Password = "debil" }, _ => { }));
        await using (var pg = await Database.OpenAsync(db.Connection)) Assert.Empty(await Database.TablesAsync(pg)); // Nothing was created with an invalid password.

        var identity = await Setup.PrepareAsync(db.Connection, DatabaseIdentity.Production, Admin, _ => { });
        Assert.Equal(DatabaseIdentity.Production, identity.Environment); Assert.NotEqual(Guid.Empty, identity.DatabaseId);
        Assert.Empty(await Database.PendingAsync(db.Connection));
        Assert.Equal([InventoryPolicies.Administrator + ":" + Admin.Name], await db.List("SELECT r.\"Name\"||':'||u.\"UserName\" FROM access_users u JOIN access_user_roles x ON x.\"UserId\"=u.\"Id\" JOIN access_roles r ON r.\"Id\"=x.\"RoleId\""));
        Assert.Equal("3", (await db.List("SELECT count(*)::text FROM access_roles"))[0]);
        Assert.Equal("0", (await db.List("SELECT (SELECT count(*) FROM equipment)+(SELECT count(*) FROM companies)+(SELECT count(*) FROM staff_members)||''"))[0]); // No invented business data.

        Assert.Contains("ya está en uso", (await Assert.ThrowsAsync<OperationsException>(() => Setup.PrepareAsync(db.Connection, DatabaseIdentity.Production, Admin, _ => { }))).Message);
        Assert.Contains("no cambia", (await Assert.ThrowsAsync<OperationsException>(() => Setup.PrepareAsync(db.Connection, DatabaseIdentity.Testing, Admin, _ => { }))).Message);
        await Assert.ThrowsAsync<OperationsException>(() => Setup.IdentifyAsync(db.Connection, DatabaseIdentity.Testing));
        Assert.Contains("pruebas", (await Assert.ThrowsAsync<OperationsException>(() => Setup.PrepareAsync($"Host={DatabaseEnvironment.TestEndpoint}.invalid;Database=x", DatabaseIdentity.Production, Admin, _ => { }))).Message);

        // Nobody can enter: the owner of the database recovers the account, which must choose another password.
        Assert.Contains("restablecida", await Setup.RescueAdministratorAsync(db.Connection, Admin with { Password = "Recuperada-Ficticia-2" }));
        Assert.Contains("creado", await Setup.RescueAdministratorAsync(db.Connection, new("otra.ficticia", "otra@example.invalid", "Recuperada-Ficticia-3")));
        Assert.Equal("2", (await db.List($"SELECT count(*)::text FROM access_user_claims WHERE \"ClaimType\"='{SecurityEndpoints.MustChangePassword}'"))[0]);
        Assert.Equal("2", (await db.List("SELECT count(*)::text FROM access_user_roles"))[0]);
    }

    [CategoryLocalFact]
    public async Task BackupAndRecoveryReproduceEveryRowRulePhotoAndKey()
    {
        await using var source = await Disposable.Create(); await using var target = await Disposable.Create(); using var folder = new Folder(); using var keys = new Folder();
        var photos = new Storage(); await Setup.PrepareAsync(source.Connection, DatabaseIdentity.Testing, Admin, _ => { }); var asset = await Seed(source, photos);
        await source.Run("DO $x$ BEGIN EXECUTE replace(pg_get_functiondef('protect_database_identity'::regproc),'BEGIN RAISE',E'\r\n\t  BEGIN   RAISE'); END $x$");
        File.WriteAllBytes(Path.Combine(keys.Path, "llavero-ficticio.pfx"), RandomNumberGenerator.GetBytes(64));

        var (first, manifest) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, keys.Path, _ => { });
        Assert.True(manifest.IsComplete); Assert.Equal(2, manifest.Photos.Length); Assert.Equal(1, manifest.Photos.Count(x => !x.ComparedWithOriginal)); Assert.Equal(2, photos.Reads); Assert.Single(manifest.Attachments);
        Assert.DoesNotContain(Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories), x => File.ReadAllBytes(x).AsSpan().IndexOf("Ficticio"u8) >= 0); // Nothing readable.

        // The second backup downloads only what is new.
        var (second, repeated) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, _ => { }); Assert.Equal(manifest.Attachments, repeated.Attachments);
        Assert.Equal(2, photos.Reads); Assert.Equal([first, second], Backup.Find(folder.Path));
        await Assert.ThrowsAsync<OperationsException>(() => Backup.CreateAsync(source.Connection, folder.Path, "Otra-Clave-Ficticia", photos, null, _ => { })); // A typing mistake is found at once.
        Assert.Equal(2, Backup.Find(folder.Path).Length);

        await Assert.ThrowsAsync<OperationsException>(() => Backup.RestoreAsync(second, Password, source.Connection)); // Never over existing information.
        await Assert.ThrowsAsync<OperationsException>(() => Backup.RestoreAsync(second, "Otra-Clave-Ficticia", target.Connection));
        // The same rule written with another indentation, as in a reviewed script, is not a difference.
        Assert.Empty((await Backup.RestoreAsync(second, Password, target.Connection)).Notes);
        var before = await Database.ReadAsync(source.Connection); var after = await Database.ReadAsync(target.Connection);
        Assert.Empty(Database.CompareRows(before, after)); Assert.Empty(Database.CompareStructure(before, after));
        Assert.Equal(before.Identity!.DatabaseId, after.Identity!.DatabaseId);
        Assert.Equal(before.Tables.Where(x => !Database.Histories.Contains(x.Name)), after.Tables.Where(x => !Database.Histories.Contains(x.Name)), (a, b) => a.Name == b.Name && a.Rows == b.Rows && a.Sha256 == b.Sha256);
        // The recovered database keeps working and protecting.
        Assert.Equal("Ocupado por Responsable «Ficticio», S.A.", (await target.List("SELECT 'Ocupado por '||s.\"Name\" FROM equipment_custodies c JOIN staff_members s ON s.\"Id\"=c.\"WorkerId\" WHERE c.\"EndedAtUtc\" IS NULL AND c.\"EquipmentId\"='" + asset + "'"))[0]);
        Assert.Equal("O", (await target.List("SELECT DISTINCT tgenabled::text FROM pg_trigger WHERE NOT tgisinternal")).Single());
        await Assert.ThrowsAsync<PostgresException>(() => target.Run("UPDATE database_identity SET \"Environment\"='Produccion'"));
        await target.Run("CREATE OR REPLACE FUNCTION protect_database_identity() RETURNS trigger LANGUAGE plpgsql AS 'BEGIN RETURN NEW; END'"); Assert.Equal(2, Database.CompareStructure(before, await Database.ReadAsync(target.Connection)).Length); // A protection that no longer protects is.

        var plain = Path.Combine(keys.Path, "salida"); Backup.Extract(first, Password, plain);
        Assert.Equal(File.ReadAllBytes(Path.Combine(keys.Path, "llavero-ficticio.pfx")), File.ReadAllBytes(Path.Combine(plain, "claves", "llavero-ficticio.pfx")));
        Assert.Equal(photos.Files.Values.Select(Hash).Order(), Directory.GetFiles(Path.Combine(plain, "fotos"), "*", SearchOption.AllDirectories).Select(x => Hash(File.ReadAllBytes(x))).Order());

        // Cloudinary lost one photo: only that one returns.
        var lost = photos.Files.Keys.First(); var bytes = photos.Files[lost]; photos.Files.Remove(lost);
        var returned = await Backup.ReturnFilesAsync(second, Password, photos, new MaintenanceTests.Files(), _ => { }); Assert.Equal((1, 1, 0), (returned.Present, returned.Uploaded, returned.Problems.Length)); Assert.Equal(bytes, photos.Files[lost]);
    }

    [CategoryLocalFact]
    public async Task MissingOrDamagedPhotosAndOtherDatabasesNeverLookLikeAGoodBackup()
    {
        await using var source = await Disposable.Create(); await using var other = await Disposable.Create(); using var folder = new Folder(); var photos = new Storage();
        await Setup.PrepareAsync(source.Connection, DatabaseIdentity.Testing, Admin, _ => { }); await Seed(source, photos);
        var lost = photos.Files.Keys.First(); var bytes = photos.Files[lost]; photos.Files.Remove(lost); var messages = new List<string>();
        var (_, partial) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, messages.Add);
        Assert.False(partial.IsComplete); Assert.Equal([lost], partial.MissingPhotos); Assert.Contains(messages, x => x.Contains("SIN RESPALDAR"));
        Assert.Equal(2, (await Backup.CreateAsync(source.Connection, folder.Path, Password, null, null, _ => { })).Manifest.MissingPhotos.Length + 1); // Without Cloudinary it still reuses the saved one.
        photos.Files[lost] = bytes; var (complete, manifest) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, _ => { }); Assert.True(manifest.IsComplete);

        // A damaged copy is reported, and the next backup downloads that photo again.
        var file = Path.Combine(folder.Path, "fotos", manifest.Photos[0].Sha256 + ".icpr"); var damaged = File.ReadAllBytes(file); damaged[^1] ^= 1; File.WriteAllBytes(file, damaged);
        Assert.Throws<OperationsException>(() => Backup.Verify(complete, Password));
        Assert.True((await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, _ => { })).Manifest.IsComplete); Backup.Verify(complete, Password);

        await Setup.PrepareAsync(other.Connection, DatabaseIdentity.Testing, Admin, _ => { });
        Assert.Contains("otra base", (await Assert.ThrowsAsync<OperationsException>(() => Backup.CreateAsync(other.Connection, folder.Path, Password, photos, null, _ => { }))).Message);
        File.Delete(Path.Combine(complete, "base.icpr")); Assert.ThrowsAny<Exception>(() => Backup.Verify(complete, Password));
    }

    [CategoryLocalFact]
    public async Task MaintenanceFilesSurviveACompleteBackupAndRecovery()
    {
        await using var source = await Disposable.Create(); await using var target = await Disposable.Create(); using var folder = new Folder(); using var plain = new Folder();
        var photos = new Storage(); var files = new MaintenanceTests.Files();
        await Setup.PrepareAsync(source.Connection, DatabaseIdentity.Testing, Admin, _ => { }); var asset = await Seed(source, photos);
        var work = await Evidence(source, asset, files); Assert.Equal(8, work.Length); // Two records, every kind of evidence.
        // A file that was travelling during the backup: its note belongs to the running server, not to the copy.
        var travelling = await Journal(source, files).OpenAsync(work[0].Maintenance, Guid.NewGuid(), "pdf", "pdf", default); await files.StoreAsync(travelling.StorageId, "pdf", "pdf", [1, 2, 3]);

        var said = new List<string>(); var (saved, manifest) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, said.Add, files);
        Assert.True(manifest.IsComplete); Assert.Equal(8, manifest.Evidence.Length); Assert.Contains(said, x => x.Contains("8 en el respaldo, 8 nuevas"));
        Assert.Equal(["Comprobante", "Durante el mantenimiento", "Estado final", "Estado inicial", "Factura", "Informe técnico"], manifest.Evidence.Select(x => x.Stage).Distinct().Order());
        foreach (var x in work) { var file = manifest.Evidence.Single(y => y.Id == x.Id); Assert.Equal((x.Maintenance, x.Name, "FICTICIO_1", Hash(x.Bytes)), (file.MaintenanceId, file.FileName, file.Asset, file.Sha256)); }
        Assert.DoesNotContain(Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories), x => File.ReadAllBytes(x).AsSpan().IndexOf("%PDF"u8) >= 0); // Encrypted.
        Backup.Verify(saved, Password);

        // Everything is lost: another database and an empty storage. The backup alone rebuilds rows, relations and files.
        var recovered = new MaintenanceTests.Files(); var empty = new Storage();
        Assert.Empty((await Backup.RestoreAsync(saved, Password, target.Connection)).Notes);
        var before = await Backup.CheckFilesAsync(target.Connection, empty, recovered); Assert.Equal((0, 10), (before.Present, before.Problems.Length)); // Detected before anyone opens them.
        Assert.Contains(before.Problems, x => x.Contains("factura") && x.Contains("MNT-"));
        var back = await Backup.ReturnFilesAsync(saved, Password, empty, recovered, _ => { }); Assert.Equal((0, 10, 0), (back.Present, back.Uploaded, back.Problems.Length));
        var after = await Backup.CheckFilesAsync(target.Connection, empty, recovered); Assert.Equal((10, 0), (after.Present, after.Problems.Length));
        // The application itself opens each file from its own maintenance in the recovered database.
        var service = Attachments(target, recovered);
        foreach (var x in work) { var read = await service.ReadAsync(new(), x.Maintenance, x.Id, false, default); Assert.Equal(x.Bytes, read.Bytes); Assert.Equal(x.Name, read.FileName); }
        await Assert.ThrowsAsync<PhotoException>(() => service.ReadAsync(new(), work[^1].Maintenance, work[0].Id, false, default)); // Never from another one.
        Assert.Equal("0", (await target.List("SELECT count(*)::text FROM maintenance_uploads"))[0]); Assert.Equal("9", (await source.List("SELECT count(*)::text FROM maintenance_uploads"))[0]);
        Assert.Equal(0, await Journal(target, files).SweepAsync()); Assert.True(files.Data.ContainsKey(travelling.StorageId)); // A recovered copy removes nothing of the original.
        // The recovered module keeps working: a new file, and another backup of the recovered database.
        await service.UploadAsync(new(), work[0].Maintenance, Guid.NewGuid(), MaintenanceAttachmentStage.Report, "posterior.pdf", null, new MemoryStream(Pdf("posterior")), default);
        var next = await Backup.CreateAsync(target.Connection, folder.Path, Password, empty, null, said.Add, recovered); Assert.True(next.Manifest.IsComplete); Assert.Contains(said, x => x.Contains("9 en el respaldo, 1 nuevas"));

        // Readable copy: each file inside the folder of its maintenance, and a list that relates them.
        var output = Path.Combine(plain.Path, "salida"); Backup.Extract(saved, Password, output);
        var list = File.ReadAllText(Path.Combine(output, "evidencias", "indice.csv"));
        foreach (var x in manifest.Evidence)
        {
            var path = Assert.Single(Directory.GetFiles(Path.Combine(output, "evidencias", x.Maintenance), "*" + x.Id.ToString("N")[..8] + "*"));
            Assert.Equal(x.Sha256, Hash(File.ReadAllBytes(path))); Assert.Contains(x.Sha256, list); Assert.Contains(Path.GetFileName(path), list);
        }
    }

    [CategoryLocalFact]
    public async Task IncompleteOrDamagedMaintenanceFilesAreAlwaysAnnounced()
    {
        await using var source = await Disposable.Create(); using var folder = new Folder(); var photos = new Storage(); var files = new MaintenanceTests.Files();
        await Setup.PrepareAsync(source.Connection, DatabaseIdentity.Testing, Admin, _ => { }); var work = await Evidence(source, await Seed(source, photos), files);
        string Key(int i) => files.Data.Keys.Single(x => x.Contains(work[i].Id.ToString("N")));
        // Lost and altered in the storage: both named with their maintenance, and the backup is not complete.
        var lost = files.Data[Key(0)]; var altered = files.Data[Key(1)]; files.Data.Remove(Key(0), out _); var alteredKey = Key(1); files.Data[alteredKey] = Pdf("otro");
        var said = new List<string>(); var (partial, manifest) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, said.Add, files);
        Assert.False(manifest.IsComplete); Assert.Empty(manifest.MissingPhotos); Assert.Equal(new[] { work[0].Id, work[1].Id }.Order(), manifest.MissingEvidence.Select(x => x.Id).Order());
        Assert.Contains(said, x => x.Contains("2 SIN RESPALDAR")); Assert.Contains(said, x => x.Contains(work[0].Name) && x.Contains("MNT-")); Assert.False(Backup.Verify(partial, Password).IsComplete);
        var check = await Backup.CheckFilesAsync(source.Connection, photos, files); Assert.Equal(2, check.Problems.Length); Assert.Contains(check.Problems, x => x.StartsWith("Alterado")); Assert.Contains(check.Problems, x => x.StartsWith("No está"));
        // Without access to the storage it is not complete either, although the saved ones are reused.
        Assert.Equal(2, (await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, _ => { })).Manifest.MissingEvidence.Length);

        files.Data[work[0].Key] = lost; files.Data[alteredKey] = altered; var (complete, good) = await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, _ => { }, files); Assert.True(good.IsComplete);
        // Two copies are lost or damaged in the backup folder: the check names both, not only the first.
        string Copy(int i) => Path.Combine(folder.Path, "evidencias", Hash(work[i].Bytes) + ".icpr");
        File.Delete(Copy(2)); var bytes = File.ReadAllBytes(Copy(3)); bytes[^1] ^= 1; File.WriteAllBytes(Copy(3), bytes);
        var problem = Assert.Throws<OperationsException>(() => Backup.Verify(complete, Password)).Message; Assert.Contains("2 problemas", problem); Assert.Contains(work[2].Name, problem); Assert.Contains(work[3].Name, problem);
        Assert.True((await Backup.CreateAsync(source.Connection, folder.Path, Password, photos, null, _ => { }, files)).Manifest.IsComplete); Backup.Verify(complete, Password); // The next backup repairs the folder.

        // A backup made by the earlier tool knew nothing about these files: opening it says so. A changed relation is rejected.
        void Rewrite(Action<System.Text.Json.Nodes.JsonNode> change)
        {
            var path = Path.Combine(complete, "contenido.icpr"); var vault = new Vault(Password, path);
            var content = System.Text.Json.Nodes.JsonNode.Parse(vault.Read(path, "contenido.icpr"))!; File.Delete(path); change(content);
            vault.Write(path, "contenido.icpr", Encoding.UTF8.GetBytes(content.ToJsonString()));
        }
        var original = File.ReadAllBytes(Path.Combine(complete, "contenido.icpr"));
        Rewrite(x => { x["Format"] = 1; x.AsObject().Remove("Evidence"); x.AsObject().Remove("MissingEvidence"); }); var old = Backup.Verify(complete, Password); Assert.False(old.IsComplete); Assert.Equal(8, old.MissingEvidence.Length);
        File.WriteAllBytes(Path.Combine(complete, "contenido.icpr"), original);
        Rewrite(x => x["Evidence"]![0]!["MaintenanceId"] = Guid.NewGuid()); Assert.Contains("relación", Assert.Throws<OperationsException>(() => Backup.Verify(complete, Password)).Message);
        File.WriteAllBytes(Path.Combine(complete, "contenido.icpr"), original); Backup.Verify(complete, Password);

        // Putting files back never replaces a different one, reports it and continues with the rest.
        files.Data.Remove(Key(4), out _); files.Data[alteredKey] = Pdf("otro");
        var result = await Backup.ReturnFilesAsync(complete, Password, photos, files, _ => { }); Assert.Equal((8, 1, 1), (result.Present, result.Uploaded, result.Problems.Length));
        Assert.Equal(Pdf("otro"), files.Data[alteredKey]); Assert.Contains(work[1].Name, result.Problems[0]);
    }

    [CategoryLocalFact]
    public async Task UpdateKeepsEarlierRowsAndAnOlderBackupIsRecoveredAtItsOwnVersion()
    {
        await using var source = await Disposable.Create(); await using var target = await Disposable.Create(); using var folder = new Folder();
        await using (var access = Database.Contexts(source.Connection)[0]) await access.Database.MigrateAsync();
        await using (var db = source.Db())
        {
            await db.GetService<IMigrator>().MigrateAsync("20261210151642_CategoryParents");
            await source.Run("INSERT INTO companies(\"Id\",\"Name\",\"IsActive\",\"Revision\") VALUES(gen_random_uuid(),'Empresa ficticia anterior',true,1)");
        }
        var (old, manifest) = await Backup.CreateAsync(source.Connection, folder.Path, Password, null, null, _ => { }); Assert.Null(manifest.Content.Identity);
        Assert.Contains(await Database.PendingAsync(source.Connection), x => x.EndsWith("_OperationalReadiness"));
        Assert.Empty(await Setup.UpdateAsync(source.Connection, _ => { })); Assert.Empty(await Database.PendingAsync(source.Connection));
        var identity = await Setup.IdentifyAsync(source.Connection, DatabaseIdentity.Testing); Assert.Equal(identity.DatabaseId, (await Setup.IdentifyAsync(source.Connection, DatabaseIdentity.Testing)).DatabaseId);

        await Backup.RestoreAsync(old, Password, target.Connection); // Exactly as it was, then updated like the original.
        Assert.Contains(await Database.PendingAsync(target.Connection), x => x.EndsWith("_OperationalReadiness"));
        Assert.Empty(await Setup.UpdateAsync(target.Connection, _ => { }));
        Assert.Equal("Empresa ficticia anterior", (await target.List("SELECT \"Name\" FROM companies"))[0]);
    }

    [CategoryLocalFact]
    public async Task LimitedDatabaseAccountsWorkAndCannotDestroy()
    {
        await using var db = await Disposable.Create(); var photos = new Storage(); using var folder = new Folder();
        await Setup.PrepareAsync(db.Connection, DatabaseIdentity.Testing, Admin, _ => { });
        const string secret = "Cuenta-'Ficticia'-De-Base-1";
        try
        {
            foreach (var role in new[] { Setup.ApplicationRole, Setup.BackupRole }) { await Setup.GrantAsync(db.Connection, role, secret); await Setup.GrantAsync(db.Connection, role, secret); } // Repeatable.
            await using var app = db.As(Setup.ApplicationRole, secret); await using var reader = db.As(Setup.BackupRole, secret);
            var asset = await Seed(app, photos); // The application's own services, with the limited account.
            Assert.Empty(await Database.PendingAsync(app.Connection));
            var files = new MaintenanceTests.Files(); await Evidence(app, asset, files); var journal = Journal(app, files); // Evidence, and the removal of a file left halfway, need no permission to delete rows.
            var left = await journal.OpenAsync(Guid.Parse((await db.List("SELECT \"Id\"::text FROM maintenance_records LIMIT 1"))[0]), Guid.NewGuid(), "pdf", "pdf", default); await files.StoreAsync(left.StorageId, "pdf", "pdf", Pdf("x"));
            Assert.Equal(1, await journal.SweepAsync()); Assert.Equal(8, files.Data.Count);
            Assert.Contains("restablecida", await Setup.RescueAdministratorAsync(app.Connection, Admin with { Password = "Recuperada-Ficticia-2" }));
            foreach (var sql in new[] { "DELETE FROM equipment", "DELETE FROM equipment_custodies", "DELETE FROM photo_evidence", "DELETE FROM maintenance_attachments", "DELETE FROM maintenance_uploads", "TRUNCATE companies", "DROP TABLE companies", "ALTER TABLE equipment DISABLE TRIGGER USER",
                "ALTER TABLE equipment ADD COLUMN x int", "CREATE TABLE public.x(y int)", "UPDATE database_identity SET \"Environment\"='Produccion'", "DELETE FROM \"__EFMigrationsHistory\"" })
                Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => app.Run(sql))).SqlState);
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => reader.Run("UPDATE equipment SET \"Name\"='x'"))).SqlState);
            Assert.True((await Backup.CreateAsync(reader.Connection, folder.Path, Password, photos, null, _ => { }, files)).Manifest.IsComplete); // Reading is enough to back up.
            await db.Run("CREATE TABLE modulo_futuro(id int PRIMARY KEY)"); await Assert.ThrowsAsync<PostgresException>(() => app.Run("INSERT INTO modulo_futuro VALUES(1)"));
            Assert.Empty(await Setup.UpdateAsync(db.Connection, _ => { })); await app.Run("INSERT INTO modulo_futuro VALUES(1)"); await Assert.ThrowsAsync<PostgresException>(() => app.Run("DELETE FROM modulo_futuro"));
            Assert.Equal("1", (await db.List($"SELECT count(*)::text FROM equipment WHERE \"Id\"='{asset}'"))[0]);
        }
        finally { await db.DropRoles(); }
    }

    private static byte[] Pdf(string text) => Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj % " + text + new string(' ', 80) + "\n%%EOF\n");
    private static MaintenanceUploadJournal Journal(Disposable target, IMaintenanceFileStorage files) => new(Contexts(target), files, TimeProvider.System, MaintenanceUploadOptions.Default with { Grace = TimeSpan.Zero });
    private static PooledDbContextFactory<InventoryDbContext> Contexts(Disposable target) => new(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(target.Connection).Options);
    private static readonly IConfiguration Writing = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Inventory:ProductionWritesEnabled"] = "true", ["Inventory:PhotosEnabled"] = "true" }).Build();
    private static MaintenanceAttachmentService Attachments(Disposable target, IMaintenanceFileStorage files) => new(Contexts(target), new MaintenanceTests.Access(), files, new PhotoWorkGate(), Writing, Journal(target, files));

    /// <summary>Two maintenances of the same asset with photos before, during and after, an invoice, a receipt and a report, saved by the application's services.</summary>
    private static async Task<(Guid Maintenance, Guid Id, string Name, byte[] Bytes, string Key)[]> Evidence(Disposable target, Guid asset, MaintenanceTests.Files files)
    {
        var service = new MaintenanceService(Contexts(target), new AssignmentTests.TestAccess(), Writing); var attachments = Attachments(target, files);
        var result = new List<(Guid, Guid, string, byte[], string)>();
        for (var i = 0; i < 2; i++)
        {
            var id = (await service.ScheduleAsync(new(Guid.NewGuid(), asset, i == 0 ? MaintenanceType.Preventive : MaintenanceType.Corrective, MaintenanceSchedule.Today(DateTimeOffset.UtcNow)))).MaintenanceId;
            (MaintenanceAttachmentStage, string)[] sent = i == 0 ? [(MaintenanceAttachmentStage.Initial, "antes.png"), (MaintenanceAttachmentStage.During, "durante.png"), (MaintenanceAttachmentStage.Final, "después: \"final\".png"),
                (MaintenanceAttachmentStage.Invoice, "factura N° 12, copia.pdf"), (MaintenanceAttachmentStage.Receipt, "comprobante.pdf"), (MaintenanceAttachmentStage.Report, "informe técnico.pdf")]
                : [(MaintenanceAttachmentStage.Invoice, "factura.pdf"), (MaintenanceAttachmentStage.Final, "=final.png")];
            foreach (var (stage, name) in sent)
            {
                var request = Guid.NewGuid(); byte[] content = Pdf(name.Length + "-" + i);
                if (name.EndsWith(".png")) { using var bitmap = new SkiaSharp.SKBitmap(20, 20); bitmap.Erase(new SkiaSharp.SKColor((uint)request.GetHashCode() | 0xFF000000)); using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100); content = data.ToArray(); }
                Assert.Equal(request, (await attachments.UploadAsync(new(), id, request, stage, name, "Nota ficticia", new MemoryStream(content), default)).Id);
                var key = files.Data.Keys.Single(x => x.Contains(request.ToString("N"))); result.Add((id, request, name, files.Data[key], key));
            }
        }
        return [.. result];
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    /// <summary>Fictitious company, people, category, asset with custody, access key and two photos, one of them without a recorded hash.</summary>
    private static async Task<Guid> Seed(Disposable target, Storage photos)
    {
        Guid asset = Guid.NewGuid(), worker = Guid.NewGuid();
        await using (var db = target.Db())
        {
            var main = new EquipmentCategory { Id = Guid.NewGuid(), Name = "Mobiliario" }; var chairs = new EquipmentCategory { Id = Guid.NewGuid(), Name = "Sillas", ParentId = main.Id };
            db.Categories.AddRange(main, chairs);
            db.StaffMembers.Add(new() { Id = worker, Name = "Responsable «Ficticio», S.A.", CanReceiveEquipment = true });
            db.Equipment.Add(new() { Id = asset, Code = "FICTICIO_1", Name = "Silla \"especial\"\nsegunda línea \\N", Category = chairs, RegistrationState = EquipmentRegistrationState.Definitive, RequiresRegistrationPhoto = false });
            await db.SaveChangesAsync();
        }
        var factory = new PooledDbContextFactory<InventoryDbContext>(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(target.Connection).Options);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Inventory:ProductionWritesEnabled"] = "true" }).Build();
        var assignments = new AssignmentService(factory, new AssignmentTests.TestAccess(), config);
        await assignments.SaveDirectoryAsync(new(Guid.NewGuid(), Guid.NewGuid(), DirectoryKind.Company, "Empresa ficticia", true, 0));
        await assignments.ExecuteAsync(new(Guid.NewGuid(), asset, 0, null, CustodyAction.Assign, worker, CustodyKind.Individual, null, DateTimeOffset.UtcNow, "Entrega ficticia"));
        await target.Run("INSERT INTO security.data_protection_keys(\"FriendlyName\",\"Xml\") VALUES('clave-ficticia','<key />')");
        foreach (var hashed in new[] { true, false })
        {
            var bytes = RandomNumberGenerator.GetBytes(2048); var id = "inventariocpr-pruebas/" + Guid.NewGuid().ToString("N"); photos.Files[id] = bytes;
            await target.Run($"INSERT INTO photo_evidence(\"Id\",\"EquipmentId\",\"CloudinaryPublicId\",\"EvidenceType\",\"UploadedAtUtc\",\"Sha256\",\"Format\",\"Width\",\"Height\",\"ByteLength\",\"CloudinaryVersion\",\"UploadedById\") VALUES(gen_random_uuid(),'{asset}','{id}','General',now(),{(hashed ? $"'{Hash(bytes)}','png',1,1,{bytes.Length},1,gen_random_uuid()" : "NULL,NULL,NULL,NULL,NULL,NULL,NULL")})");
        }
        return asset;
    }

    private sealed class Storage : IPhotoStorage
    {
        public readonly SortedDictionary<string, byte[]> Files = new(StringComparer.Ordinal); public int Reads;
        public Task<StoredPhoto> StoreAsync(PhotoContent content, string publicId, CancellationToken ct = default) { Files.Add(publicId, content.Bytes); return Task.FromResult(new StoredPhoto(publicId, 2)); }
        public Task<byte[]> ReadAsync(string publicId, long? version, string? format, CancellationToken ct = default)
        {
            if (!Files.TryGetValue(publicId, out var bytes)) throw new PhotoException("No disponible", 404);
            Reads++; return Task.FromResult(bytes);
        }
    }

    private sealed class Folder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("inventariocpr-ensayo-").FullName;
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    private sealed class Disposable : IAsyncDisposable
    {
        private string admin = "", database = ""; private bool owner = true;
        public string Connection = "";
        public InventoryDbContext Db() => new(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(Connection).Options);
        public static async Task<Disposable> Create()
        {
            var target = TestDatabase.LocalAdmin("INVENTARIOCPR_CATEGORIES_LOCAL_POSTGRES");
            var f = new Disposable { admin = target.ConnectionString, database = "inventariocpr_operations_test_" + Guid.NewGuid().ToString("N") };
            await Execute(f.admin, $"CREATE DATABASE \"{f.database}\""); target.Database = f.database; f.Connection = target.ConnectionString; return f;
        }
        public Disposable As(string role, string password) => new() { owner = false, database = database, Connection = new NpgsqlConnectionStringBuilder(Connection) { Username = role, Password = password }.ConnectionString };
        public Task Run(string sql) => Execute(Connection, sql);
        public async Task<List<string>> List(string sql) { await using var pg = await Database.OpenAsync(Connection); return await Database.ListAsync(pg, sql, x => x.GetString(0)); }
        public async Task DropRoles() { foreach (var role in new[] { Setup.ApplicationRole, Setup.BackupRole }) { await Run($"DROP OWNED BY {role}"); await Execute(admin, $"DROP ROLE {role}"); } }
        private static async Task Execute(string connection, string sql) { await using var pg = new NpgsqlConnection(connection); await pg.OpenAsync(); await using var command = new NpgsqlCommand(sql, pg); await command.ExecuteNonQueryAsync(); }
        public async ValueTask DisposeAsync() { if (owner) await Execute(admin, $"DROP DATABASE \"{database}\" WITH (FORCE)"); }
    }
}
