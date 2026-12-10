using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace InventarioCPR.Tests;

/// <summary>
/// The only place where a test may obtain a database. Two destinations exist: a disposable database on this computer, or the
/// fictitious-data branch after an explicit opt-in. Any other address, and any database that identifies itself as production, is refused.
/// <see cref="EnvironmentSeparationTests"/> checks that no other test file reads connection settings.
/// </summary>
internal static class TestDatabase
{
    private const string TestHost = DatabaseEnvironment.TestEndpoint + ".c-6.us-east-2.aws.neon.tech";

    /// <summary>Administrative connection to the PostgreSQL of this computer; tests create and drop their own databases through it.</summary>
    internal static NpgsqlConnectionStringBuilder LocalAdmin(string variable) => CheckLocal(Environment.GetEnvironmentVariable(variable));

    internal static NpgsqlConnectionStringBuilder CheckLocal(string? raw)
    {
        var target = new NpgsqlConnectionStringBuilder(raw);
        if (target.Host is not ("127.0.0.1" or "localhost" or "::1") || target.Database != "postgres" || target.Port <= 0)
            throw new InvalidOperationException("Las pruebas solo crean bases desechables en el PostgreSQL de esta computadora.");
        target.Pooling = false;
        using var connection = new NpgsqlConnection(target.ConnectionString);
        connection.Open(); // A tunnel can make a remote server look local.
        using var remote = new NpgsqlCommand("SELECT coalesce(current_setting('neon.branch_id',true),'')", connection);
        if ((string)remote.ExecuteScalar()! != "") throw new InvalidOperationException("La dirección local conduce a un servidor remoto.");
        return target;
    }

    /// <summary>Settings of this computer; they never hold the production connection.</summary>
    internal static IConfiguration Settings() => new ConfigurationBuilder().AddUserSecrets("InventarioCPR-local").Build();

    /// <summary>Connection to the fictitious-data branch, confirmed by the server itself before it is returned.</summary>
    internal static async Task<string> RemoteAsync(IConfiguration settings, bool direct = false)
    {
        var connection = direct
            ? new NpgsqlConnectionStringBuilder(settings.GetConnectionString("NeonMigrationTest")) { SslMode = SslMode.VerifyFull }.ConnectionString
            : NeonConnection.DevelopmentApp(settings);
        await ConfirmRemoteAsync(connection);
        return connection;
    }

    /// <summary>Address rule, without connecting. The expected address is fixed here and is not read from configuration.</summary>
    internal static void CheckRemote(string connectionString)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if ((target.Host ?? "").Replace("-pooler.", ".", StringComparison.OrdinalIgnoreCase) != TestHost || target.Database != "neondb" || target.SslMode != SslMode.VerifyFull)
            throw new InvalidOperationException("El destino no es la rama de datos ficticios autorizada con TLS estricto.");
    }

    internal static async Task ConfirmRemoteAsync(string connectionString)
    {
        CheckRemote(connectionString);
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using (var command = new NpgsqlCommand("SELECT current_setting('neon.branch_id',true),current_setting('neon.endpoint_id',true)", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            await reader.ReadAsync();
            if (reader.GetString(0) != DatabaseEnvironment.TestBranch || reader.GetString(1) != DatabaseEnvironment.TestEndpoint)
                throw new InvalidOperationException("La identidad remota no coincide con la autorización.");
        }
        if ((await DatabaseEnvironment.IdentityAsync(connection))?.Environment == DatabaseIdentity.Production)
            throw new InvalidOperationException("La base contiene información real; las pruebas no se ejecutan.");
    }
}
