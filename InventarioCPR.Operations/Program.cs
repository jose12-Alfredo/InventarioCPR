using InventarioCPR.Application.Maintenance;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Maintenance;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Photos;
using InventarioCPR.Operations;
using Microsoft.Extensions.Configuration;
using Npgsql;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var options = args.Skip(1).Select(x => x.Split('=', 2)).ToDictionary(x => x[0].TrimStart('-'), x => x.Length == 2 ? x[1] : "", StringComparer.OrdinalIgnoreCase);
const string BackupPassword = "INVENTARIOCPR_CLAVE_RESPALDO";
try
{
    switch (args.FirstOrDefault()?.ToLowerInvariant() ?? Menu())
    {
        case "": break;
        case "estado": await StatusAsync(Connection()); break;
        case "preparar": await PrepareAsync(); break;
        case "actualizar": return await UpdateAsync();
        case "respaldar": return (await BackupAsync(Connection())).IsComplete ? 0 : 2;
        case "verificar":
        {
            var manifest = Backup.Verify(BackupFolder(), Secret(BackupPassword, "Contraseña de los respaldos"));
            Summary(manifest);
            Console.WriteLine(manifest.IsComplete ? "El respaldo se puede abrir y está completo." : "ADVERTENCIA: el respaldo se puede abrir, pero está INCOMPLETO: le faltan archivos.");
            return manifest.IsComplete ? 0 : 2;
        }
        case "restaurar": return await RestoreAsync();
        case "extraer":
        {
            var manifest = Backup.Extract(BackupFolder(), Secret(BackupPassword, "Contraseña de los respaldos"), Ask("destino", "Carpeta nueva donde dejar las fotografías, las evidencias y las claves"));
            Console.WriteLine($"Listo: {manifest.Photos.Length} fotografías, {manifest.Evidence.Length} evidencias de mantenimiento y {manifest.Attachments.Length} claves, sin cifrar. Borre esa carpeta cuando termine de usarla.");
            Missing(manifest);
            return manifest.IsComplete ? 0 : 2;
        }
        case "reponer-archivos" or "reponer-fotos": return await ReturnFilesAsync();
        case "comprobar-archivos": return await CheckFilesAsync();
        case "administrador":
        {
            var connection = Connection();
            await StatusAsync(connection);
            Console.WriteLine("Para cuando nadie puede entrar como administrador. Si el usuario existe, recibe una contraseña temporal; si no, se crea.");
            var account = Account();
            Confirm("Se cambiará una cuenta de acceso.", "CAMBIAR");
            Console.WriteLine(await Setup.RescueAdministratorAsync(connection, account));
            break;
        }
        case "cuenta-base": await DatabaseAccountAsync(); break;
        default: Help(); return 1;
    }
    return 0;
}
catch (OperationsException e) { return Fail(e.Message); }
catch (InvalidOperationException e) when (e.TargetSite?.DeclaringType == typeof(DatabaseEnvironment)) { return Fail(e.Message); }
catch (PostgresException e)
{
    return Fail(e.SqlState switch
    {
        PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification => "La base rechazó el usuario o la contraseña.",
        PostgresErrorCodes.InvalidCatalogName => "Esa base de datos no existe.",
        PostgresErrorCodes.InsufficientPrivilege => "Esa cuenta de base no tiene permiso para esta tarea.",
        _ => $"PostgreSQL no pudo completar la tarea (código {e.SqlState}): {e.MessageText}"
    });
}
catch (PhotoException e) { return Fail(e.Message); }
catch (Exception e) { return Fail($"Ocurrió un problema inesperado ({e.GetType().Name}). Revise la conexión a internet y vuelva a intentarlo."); }

int Fail(string message)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine("NO SE COMPLETÓ. " + message);
    return 1;
}

string Menu()
{
    (string Command, string Text)[] choices =
    [
        ("estado", "Ver a qué base se conecta y qué contiene (solo lee)"),
        ("respaldar", "Hacer un respaldo completo"),
        ("verificar", "Comprobar que un respaldo se puede abrir (sin internet)"),
        ("restaurar", "Recuperar un respaldo en una base vacía"),
        ("extraer", "Sacar las fotografías, las evidencias y las claves de un respaldo"),
        ("reponer-archivos", "Volver a subir a Cloudinary las fotografías y evidencias que falten"),
        ("comprobar-archivos", "Buscar fotografías y evidencias perdidas o alteradas (solo lee)"),
        ("actualizar", "Aplicar los cambios de estructura de una versión nueva"),
        ("preparar", "Preparar una base nueva y vacía"),
        ("administrador", "Recuperar el acceso de administrador"),
        ("cuenta-base", "Crear la cuenta de base limitada para la aplicación o los respaldos")
    ];
    Console.WriteLine("InventarioCPR · Operaciones");
    for (var i = 0; i < choices.Length; i++) Console.WriteLine($"{i + 1,3}. {choices[i].Text}");
    Console.Write("Número (Enter para salir): ");
    return int.TryParse(Console.ReadLine(), out var n) && n >= 1 && n <= choices.Length ? choices[n - 1].Command : "";
}

void Help() => Console.WriteLine("""
    Uso: InventarioCPR.Operations [tarea] [--opcion=valor]
    Sin argumentos muestra un menú. Tareas: estado, preparar, actualizar, respaldar, verificar, restaurar, extraer, reponer-archivos, comprobar-archivos, administrador, cuenta-base.
    Opciones: --carpeta, --respaldo, --destino, --claves, --entorno, --usuario, --correo, --tipo, --destino-remoto.
    Las conexiones y contraseñas se piden ocultas; nunca se escriben como opción ni se muestran.
    """);

string Ask(string option, string text)
{
    if (options.TryGetValue(option, out var value) && value.Length > 0) return value;
    Console.Write(text + ": ");
    return Console.ReadLine()?.Trim().Trim('"') is { Length: > 0 } answer ? answer : throw new OperationsException("Faltó una respuesta.");
}

// The variable allows an unattended rehearsal; the normal way is to type or paste the value here.
string Secret(string variable, string text, bool repeat = false)
{
    if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value) return value;
    var first = Hidden(text);
    if (repeat && first != Hidden("Repítala")) throw new OperationsException("Las dos no coinciden.");
    return first;
}

string Hidden(string text)
{
    if (Console.IsInputRedirected) throw new OperationsException("Ejecute esta tarea en una ventana de PowerShell para escribir los datos privados.");
    Console.Write(text + " (no se verá al escribir): ");
    var value = new System.Text.StringBuilder();
    for (ConsoleKeyInfo key; (key = Console.ReadKey(intercept: true)).Key != ConsoleKey.Enter;)
        if (key.Key == ConsoleKey.Backspace) { if (value.Length > 0) value.Length--; }
        else if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
    Console.WriteLine();
    return value.Length > 0 ? value.ToString() : throw new OperationsException("Faltó una respuesta.");
}

void Confirm(string text, string word)
{
    if (options.TryGetValue("confirmar", out var given) && given.Split(',').Contains(word)) return;
    Console.Write($"{text} Escriba {word} para continuar: ");
    if (Console.ReadLine()?.Trim() != word) throw new OperationsException("Cancelado. No se hizo ningún cambio.");
}

string Connection()
{
    var connection = Database.Normalize(Secret("INVENTARIOCPR_CONEXION", "Pegue la conexión de la base"));
    Console.WriteLine("Destino: " + Database.Describe(connection));
    return connection;
}

string BackupFolder()
{
    if (options.TryGetValue("respaldo", out var folder) && folder.Length > 0) return folder;
    var found = Backup.Find(Ask("carpeta", "Carpeta donde se guardan los respaldos"));
    if (found.Length == 0) throw new OperationsException("No hay respaldos terminados en esa carpeta.");
    Console.WriteLine("Se usará el más reciente: " + Path.GetFileName(found[^1]));
    return found[^1];
}

Administrator Account() => new(Ask("usuario", "Usuario (sin espacios ni acentos)"), Ask("correo", "Correo electrónico"),
    Secret("INVENTARIOCPR_CLAVE_ADMINISTRADOR", "Contraseña (14 o más, con mayúscula, minúscula, número y símbolo)", repeat: true));

// The same setting names the web application uses, read from this window or asked one by one.
(IPhotoStorage Photos, IMaintenanceFileStorage Files) Storages(string environment)
{
    var rehearsal = Rehearsal(environment);
    if (rehearsal is not null && options.ContainsKey("sin-cloudinary")) return (new NoPhotos(), rehearsal);
    var settings = new ConfigurationBuilder().AddEnvironmentVariables().AddInMemoryCollection(new Dictionary<string, string?> { ["Operation:Environment"] = environment }).Build();
    settings["Cloudinary:CloudName"] ??= Ask("nube", "Nombre de la cuenta de Cloudinary (Cloud name)");
    settings["Cloudinary:ApiKey"] ??= Hidden("Clave de Cloudinary (API Key)");
    settings["Cloudinary:ApiSecret"] ??= Hidden("Secreto de Cloudinary (API Secret)");
    if (environment == DatabaseIdentity.Production) settings["Cloudinary:AssetFolder"] ??= Ask("carpeta-fotos", "Carpeta de las fotografías reales en Cloudinary");
    _ = DatabaseEnvironment.PhotoFolder(settings);
    var photos = new CloudinaryPhotoStorage(settings, new Downloads());
    return (photos, rehearsal ?? new CloudinaryMaintenanceStorage(photos, settings, new Downloads()));
}

// The development folder of the web application, so a rehearsal needs no Cloudinary. Never for the real database.
IMaintenanceFileStorage? Rehearsal(string environment) => Environment.GetEnvironmentVariable("Maintenance__LocalFileStorage") is not { Length: > 0 } folder ? null
    : environment == DatabaseIdentity.Production ? throw new OperationsException("La base real no usa una carpeta local de evidencias. Quite Maintenance__LocalFileStorage de esta ventana.")
    : new LocalMaintenanceStorage(folder);

async Task StatusAsync(string connection)
{
    await using var pg = await Database.OpenAsync(connection);
    var tables = await Database.TablesAsync(pg);
    if (tables.Count == 0) { Console.WriteLine("La base está vacía."); return; }
    var identity = await DatabaseEnvironment.IdentityAsync(pg);
    Console.WriteLine($"PostgreSQL {pg.PostgreSqlVersion}. Entorno: {identity?.Environment ?? "sin identificar"}{(identity is null ? "" : $" · identificador {identity.DatabaseId}")}.");
    foreach (var (table, label) in new[] { ("public.equipment", "Activos y borradores"), ("public.photo_evidence", "Fotografías"), ("public.maintenance_records", "Mantenimientos"), ("public.maintenance_attachments", "Evidencias de mantenimiento"), ("public.companies", "Empresas"), ("public.access_users", "Cuentas") })
        if (tables.Contains(table)) Console.WriteLine($"{label}: {await CountAsync(pg, table)}");
    var pending = await Database.PendingAsync(connection);
    Console.WriteLine(pending.Length == 0 ? "Estructura al día." : $"Cambios de estructura pendientes: {string.Join(", ", pending)}.");
}

async Task<long> CountAsync(NpgsqlConnection pg, string table) => (await Database.ListAsync(pg, $"SELECT count(*) FROM {Database.Quote(table)}", x => x.GetInt64(0)))[0];

async Task PrepareAsync()
{
    var connection = Connection();
    await StatusAsync(connection);
    var environment = Ask("entorno", "¿Produccion o Pruebas?");
    Confirm($"Se preparará esta base como {environment}. Esa identificación es permanente.", "PREPARAR");
    var identity = await Setup.PrepareAsync(connection, environment, Account(), Console.WriteLine);
    await StatusAsync(connection);
    if (environment == DatabaseIdentity.Production)
        Console.WriteLine($"Variables para Render (no son secretas):\n  Operation__Environment={identity.Environment}\n  Operation__DatabaseId={identity.DatabaseId}");
}

async Task<int> UpdateAsync()
{
    var connection = Connection();
    await StatusAsync(connection);
    DatabaseIdentity? identity;
    await using (var pg = await Database.OpenAsync(connection))
    {
        if ((await Database.TablesAsync(pg)).Count == 0) throw new OperationsException("La base está vacía. Use Preparar.");
        identity = await DatabaseEnvironment.IdentityAsync(pg);
    }
    // Everything is asked before the first change, so a cancelled answer always leaves the database as it was.
    if (identity is null) Confirm("Esta base no está identificada. Se marcará como Pruebas de forma permanente.", "PRUEBAS");
    var pending = await Database.PendingAsync(connection);
    if (pending.Length > 0)
    {
        if (identity?.Environment == DatabaseIdentity.Production || Ask("respaldo-previo", "¿Hacer un respaldo antes? (si / no)") == "si")
            if (!(await BackupAsync(connection)).IsComplete) throw new OperationsException("El respaldo previo quedó incompleto. No se aplicó ningún cambio.");
        Confirm($"Se aplicarán {pending.Length} cambios de estructura a esta base.", "ACTUALIZAR");
        var differences = await Setup.UpdateAsync(connection, Console.WriteLine);
        foreach (var x in differences) Console.WriteLine("  - " + x);
        if (differences.Length > 0)
        {
            Console.WriteLine("Revise las diferencias antes de publicar. El respaldo previo, si lo hizo, conserva el estado anterior.");
            return 2;
        }
    }
    if (identity is null) await Setup.IdentifyAsync(connection, DatabaseIdentity.Testing);
    await StatusAsync(connection);
    return 0;
}

async Task<Manifest> BackupAsync(string connection)
{
    string environment;
    long photos, evidence;
    await using (var pg = await Database.OpenAsync(connection))
    {
        if (!(await Database.TablesAsync(pg)).Contains("public.photo_evidence")) throw new OperationsException("La base no contiene el inventario.");
        environment = (await DatabaseEnvironment.IdentityAsync(pg))?.Environment ?? DatabaseIdentity.Testing;
        photos = await CountAsync(pg, "public.photo_evidence");
        evidence = (await Database.TablesAsync(pg)).Contains("public.maintenance_attachments") ? await CountAsync(pg, "public.maintenance_attachments") : 0;
    }
    var root = Backup.CheckFolder(Ask("carpeta", "Carpeta donde se guardan los respaldos"));
    var first = Backup.Find(root).Length == 0;
    if (first) Console.WriteLine("Primer respaldo de esta carpeta. Guarde la contraseña en su gestor de contraseñas: sin ella nadie puede abrir los respaldos.");
    var password = Secret(BackupPassword, $"Contraseña de los respaldos ({Vault.MinimumPassword} caracteres o más)", repeat: first);
    var keys = options.GetValueOrDefault("claves") is { Length: > 0 } given ? given : null;
    if (keys is null && first && !Console.IsInputRedirected)
    {
        Console.Write("Carpeta con los certificados de la aplicación (Enter si no hay; los siguientes respaldos los conservan): ");
        keys = Console.ReadLine()?.Trim().Trim('"') is { Length: > 0 } answer ? answer : null;
    }
    if (keys is not null && !Directory.Exists(keys)) throw new OperationsException("La carpeta de claves no existe.");
    IPhotoStorage? storage = null; var files = Rehearsal(environment);
    if (!options.ContainsKey("sin-cloudinary") && (photos > 0 || evidence > 0 && files is null)) (storage, files) = Storages(environment);
    var (folder, manifest) = await Backup.CreateAsync(connection, root, password, storage, keys, Console.WriteLine, files);
    Summary(manifest);
    Console.WriteLine($"{(manifest.IsComplete ? "Respaldo completo y comprobado" : "ADVERTENCIA: RESPALDO INCOMPLETO, faltan archivos")}: {folder}");
    if (manifest.IsComplete) Console.WriteLine("Copie la carpeta completa también a otro dispositivo o a la nube de la empresa.");
    return manifest;
}

async Task<int> RestoreAsync()
{
    var folder = BackupFolder();
    var password = Secret(BackupPassword, "Contraseña de los respaldos");
    var manifest = Backup.Verify(folder, password);
    Summary(manifest);
    var connection = Connection();
    if (!Database.IsLocal(connection))
    {
        if (!options.ContainsKey("destino-remoto")) throw new OperationsException("Para ensayar use una base de esta computadora. Para una recuperación real en un servidor agregue --destino-remoto.");
        Confirm("El destino es un servidor remoto.", "RECUPERAR");
    }
    var (_, notes) = await Backup.RestoreAsync(folder, password, connection);
    Console.WriteLine("Recuperación terminada: todas las filas y los contadores son idénticos al respaldo.");
    Console.WriteLine(notes.Length == 0 ? "Las reglas y protecciones también son idénticas." : $"Aviso: esta base usa otra versión de PostgreSQL y describe distinto {notes.Length} reglas. Los datos son idénticos.");
    foreach (var x in notes) Console.WriteLine("  - " + x);
    await StatusAsync(connection);
    if (manifest.Photos.Length + manifest.Evidence.Length > 0)
        Console.WriteLine("Los archivos no viven en la base. Siga con «comprobar-archivos» y, si falta alguno, con «reponer-archivos».");
    Missing(manifest);
    return manifest.IsComplete ? 0 : 2;
}

async Task<int> ReturnFilesAsync()
{
    var folder = BackupFolder();
    var password = Secret(BackupPassword, "Contraseña de los respaldos");
    var manifest = Backup.Verify(folder, password);
    Summary(manifest);
    Confirm("Se subirán al almacenamiento solo las fotografías y evidencias que falten.", "REPONER");
    var (photos, files) = Storages(manifest.Content.Identity?.Environment ?? DatabaseIdentity.Testing);
    var result = await Backup.ReturnFilesAsync(folder, password, photos, files, Console.WriteLine);
    Console.WriteLine($"Ya estaban: {result.Present}. Repuestos: {result.Uploaded}.");
    return Problems(result);
}

async Task<int> CheckFilesAsync()
{
    var connection = Connection();
    await StatusAsync(connection);
    string environment;
    await using (var pg = await Database.OpenAsync(connection)) environment = (await DatabaseEnvironment.IdentityAsync(pg))?.Environment ?? DatabaseIdentity.Testing;
    var (photos, files) = Storages(environment);
    var result = await Backup.CheckFilesAsync(connection, photos, files);
    Console.WriteLine($"Archivos presentes e intactos: {result.Present}.");
    return Problems(result);
}

int Problems(FilesResult result)
{
    if (result.Problems.Length == 0) return 0;
    Console.WriteLine($"ADVERTENCIA: archivos con problemas: {result.Problems.Length}.");
    foreach (var x in result.Problems) Console.WriteLine("  - " + x);
    return 2;
}

async Task DatabaseAccountAsync()
{
    var connection = Connection();
    await StatusAsync(connection);
    var role = Ask("tipo", "¿Para la aplicación o para respaldos? (aplicacion / respaldo)") switch
    {
        "aplicacion" => Setup.ApplicationRole,
        "respaldo" => Setup.BackupRole,
        _ => throw new OperationsException("Escriba aplicacion o respaldo.")
    };
    var password = Secret("INVENTARIOCPR_CLAVE_CUENTA", $"Contraseña para la cuenta de base {role} (20 caracteres o más, del gestor de contraseñas)", repeat: true);
    Confirm($"Se creará o actualizará la cuenta de base {role}.", "CREAR");
    await Setup.GrantAsync(connection, role, password);
    Console.WriteLine($"Cuenta {role} lista. Use ese nombre y esa contraseña en la conexión correspondiente.");
}

void Summary(Manifest x)
{
    long Rows(string table) => x.Content.Tables.SingleOrDefault(t => t.Name == table)?.Rows ?? 0;
    Console.WriteLine($"Respaldo del {x.CreatedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} · {x.Content.Identity?.Environment ?? "sin identificar"}: {Rows("public.equipment")} activos y borradores, " +
        $"{Rows("public.equipment_custodies")} asignaciones, {Rows("public.access_users")} cuentas, {x.Photos.Length} fotografías, " +
        $"{Rows("public.maintenance_records")} mantenimientos, {x.Evidence.Length} evidencias, {x.Attachments.Length} claves.");
    Missing(x);
}

void Missing(Manifest x)
{
    if (x.IsComplete) return;
    Console.WriteLine($"ADVERTENCIA: faltan {x.MissingPhotos.Length} fotografías y {x.MissingEvidence.Length} evidencias de mantenimiento.");
    foreach (var photo in x.MissingPhotos.Take(20)) Console.WriteLine("  - fotografía " + photo);
    foreach (var file in x.MissingEvidence.Take(20)) Console.WriteLine("  - " + file);
}

internal sealed class NoPhotos : IPhotoStorage
{
    public Task<StoredPhoto> StoreAsync(PhotoContent content, string publicId, CancellationToken cancellationToken = default) => throw new PhotoException("Ensayo sin Cloudinary.", 503);
    public Task<byte[]> ReadAsync(string publicId, long? version, string? format, CancellationToken cancellationToken = default) => throw new PhotoException("Ensayo sin Cloudinary.", 503);
}

internal sealed class Downloads : IHttpClientFactory
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(60) };
    public HttpClient CreateClient(string name) => Client;
}
