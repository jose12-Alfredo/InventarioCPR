using InventarioCPR.Infrastructure.Persistence.Models;
using Npgsql;

namespace InventarioCPR.Infrastructure.Persistence;

/// <summary>
/// What this process is allowed to open. The deployment declares the environment and the database answers with its own permanent
/// identity (<see cref="DatabaseIdentity"/>), so neither a host nor a database name alone decides which data is reached.
/// Without a declaration the process is a test process, and a test process never opens a production database.
/// </summary>
public sealed record DatabaseEnvironment(string Name, Guid? DatabaseId)
{
    // Not secrets: the fictitious-data project, refused by name in production and the only remote one tests may open.
    public const string TestEndpoint = "ep-raspy-dream-b476uukh";
    public const string TestBranch = "br-flat-smoke-b4kdmosq";
    public const string TestPhotoFolder = "inventariocpr-pruebas";
    private const string Help = " No se inició la aplicación y no se modificó ningún dato.";

    public bool IsProduction => Name == DatabaseIdentity.Production;

    public static bool Production(IConfiguration configuration) => configuration["Operation:Environment"]?.Trim() == DatabaseIdentity.Production;

    public static DatabaseEnvironment Read(IConfiguration configuration, bool isDevelopment)
    {
        var name = configuration["Operation:Environment"]?.Trim();
        if (string.IsNullOrEmpty(name)) name = DatabaseIdentity.Testing;
        if (name is not (DatabaseIdentity.Production or DatabaseIdentity.Testing))
            throw new InvalidOperationException("Operation:Environment solo admite Produccion o Pruebas." + Help);
        if (name == DatabaseIdentity.Testing) return new(name, null);

        if (isDevelopment)
            throw new InvalidOperationException("Un equipo de desarrollo no puede abrir la base de producción." + Help);
        if (!string.IsNullOrWhiteSpace(configuration["NeonDevelopmentApp:BranchConfirmed"]) || configuration.GetValue<bool>("Inventory:AllowAnonymousLocalTests"))
            throw new InvalidOperationException("Producción no admite las opciones reservadas para pruebas." + Help);
        if (!Guid.TryParse(configuration["Operation:DatabaseId"], out var id) || id == Guid.Empty)
            throw new InvalidOperationException("Producción requiere Operation:DatabaseId, el identificador que muestra la herramienta al preparar la base." + Help);
        _ = PhotoFolder(configuration);
        return new(name, id);
    }

    /// <summary>Cloudinary folder of this environment. "TestAssetFolder" is the earlier name of the same setting.</summary>
    public static string PhotoFolder(IConfiguration configuration)
    {
        var folder = configuration["Cloudinary:AssetFolder"] ?? configuration["Cloudinary:TestAssetFolder"];
        folder = string.IsNullOrWhiteSpace(folder) ? null : folder.Trim().Trim('/');
        if (!Production(configuration)) return folder ?? TestPhotoFolder;
        if (folder is null || folder.Contains("prueba", StringComparison.OrdinalIgnoreCase) || folder.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Producción requiere Cloudinary:AssetFolder con una carpeta propia, distinta de la de pruebas." + Help);
        return folder;
    }

    /// <summary>Refusals that need no connection.</summary>
    public string Allow(string connectionString)
    {
        if (IsProduction && (new NpgsqlConnectionStringBuilder(connectionString).Host ?? "").Contains(TestEndpoint, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Producción apunta a la base de pruebas." + Help);
        return connectionString;
    }

    public async Task VerifyAsync(string connectionString, CancellationToken ct = default)
    {
        Allow(connectionString);
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        var found = await IdentityAsync(connection, ct);
        if (!IsProduction)
        {
            if (found?.Environment == DatabaseIdentity.Production)
                throw new InvalidOperationException("La base contiene información real y este proceso es de pruebas." + Help);
            return; // Test databases created before identities existed have none.
        }
        if (found?.Environment != DatabaseIdentity.Production)
            throw new InvalidOperationException("La base no está preparada como producción." + Help);
        if (found.DatabaseId != DatabaseId)
            throw new InvalidOperationException("La base de producción no es la indicada en Operation:DatabaseId." + Help);
    }

    /// <summary>Identity stored in the database, or null when it has none.</summary>
    public static async Task<DatabaseIdentity?> IdentityAsync(NpgsqlConnection connection, CancellationToken ct = default)
    {
        await using (var exists = new NpgsqlCommand("SELECT to_regclass('public.database_identity') IS NOT NULL", connection))
            if (!(bool)(await exists.ExecuteScalarAsync(ct))!) return null;
        await using var read = new NpgsqlCommand("SELECT \"DatabaseId\",\"Environment\",\"CreatedAtUtc\" FROM public.database_identity", connection);
        await using var row = await read.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)
            ? new() { DatabaseId = row.GetGuid(0), Environment = row.GetString(1), CreatedAtUtc = row.GetFieldValue<DateTimeOffset>(2) }
            : null;
    }

    /// <summary>For design-time tools: refuses a database that holds real data, whatever its address is.</summary>
    public static string RequireTesting(string connectionString)
    {
        Task.Run(() => new DatabaseEnvironment(DatabaseIdentity.Testing, null).VerifyAsync(connectionString)).GetAwaiter().GetResult();
        return connectionString;
    }
}
