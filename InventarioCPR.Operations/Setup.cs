using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace InventarioCPR.Operations;

public sealed record Administrator(string Name, string Email, string Password);

/// <summary>First preparation of a database, its accounts, and later updates. Nothing here deletes or replaces existing information.</summary>
public static class Setup
{
    public const string ApplicationRole = "inventariocpr_app", BackupRole = "inventariocpr_respaldo";

    /// <summary>Migrations, permanent identity, the three profiles and the first administrator. Can be repeated if it was interrupted.</summary>
    public static async Task<DatabaseIdentity> PrepareAsync(string connection, string environment, Administrator administrator, Action<string> say, CancellationToken ct = default)
    {
        if (environment is not (DatabaseIdentity.Production or DatabaseIdentity.Testing)) throw new OperationsException("El entorno debe ser Produccion o Pruebas.");
        if (environment == DatabaseIdentity.Production && connection.Contains(DatabaseEnvironment.TestEndpoint, StringComparison.OrdinalIgnoreCase))
            throw new OperationsException("Esa es la base de pruebas; no puede convertirse en la de producción.");
        await using (var pg = await Database.OpenAsync(connection, ct))
        {
            var tables = await Database.TablesAsync(pg, ct);
            var found = await DatabaseEnvironment.IdentityAsync(pg, ct);
            if (found is not null && found.Environment != environment) throw new OperationsException($"La base ya está identificada como {found.Environment} y eso no cambia.");
            foreach (var table in new[] { "public.equipment", "public.access_users" }.Where(tables.Contains))
                if ((await Database.ListAsync(pg, $"SELECT count(*) FROM {Database.Quote(table)}", x => x.GetInt64(0), ct))[0] > 0)
                    throw new OperationsException("La base ya está en uso. Preparar solo sirve para una base nueva; use Actualizar.");
            if (tables.Count > 0 && !tables.Any(Database.Histories.Contains)) throw new OperationsException("La base contiene tablas de otro sistema. Use una base nueva y vacía.");
        }
        await CheckPasswordAsync(connection, administrator.Password);
        await Database.MigrateAsync(connection, ct: ct);
        say("Estructura creada.");
        var identity = await IdentifyAsync(connection, environment, ct);
        await UsingUsersAsync(connection, async (users, roles, db) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            foreach (var role in new[] { InventoryPolicies.Administrator, InventoryPolicies.Operator, InventoryPolicies.Viewer })
                if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new(role)));
            var account = new AccessUser { UserName = administrator.Name.Trim(), Email = administrator.Email.Trim() };
            Check(await users.CreateAsync(account, administrator.Password));
            Check(await users.AddToRoleAsync(account, InventoryPolicies.Administrator));
            await tx.CommitAsync(ct);
        });
        say("Perfiles y primer administrador creados.");
        return identity;
    }

    public static async Task<DatabaseIdentity> IdentifyAsync(string connection, string environment, CancellationToken ct = default)
    {
        await using var db = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(connection).Options);
        if (await db.DatabaseIdentities.AsNoTracking().SingleOrDefaultAsync(ct) is { } existing)
            return existing.Environment == environment ? existing : throw new OperationsException($"La base ya está identificada como {existing.Environment}.");
        var identity = new DatabaseIdentity { DatabaseId = Guid.NewGuid(), Environment = environment, CreatedAtUtc = DateTimeOffset.UtcNow };
        db.DatabaseIdentities.Add(identity);
        await db.SaveChangesAsync(ct);
        return identity;
    }

    /// <summary>Applies pending migrations and compares every earlier table, row by row, with how it was.</summary>
    public static async Task<string[]> UpdateAsync(string connection, Action<string> say, CancellationToken ct = default)
    {
        var before = await Database.ReadAsync(connection, ct: ct);
        await Database.MigrateAsync(connection, ct: ct);
        // Accounts that already worked with this database also need the tables the update added.
        await using (var pg = await Database.OpenAsync(connection, ct))
            foreach (var role in await Database.ListAsync(pg, $"SELECT rolname::text FROM pg_roles WHERE rolname IN('{ApplicationRole}','{BackupRole}') AND has_table_privilege(oid,'public.equipment','SELECT')", x => x.GetString(0), ct))
                await PermitAsync(pg, role, ct);
        // Same columns as before: a new column is not a difference, a changed or lost row is.
        var after = await Database.ReadAsync(connection, columns: before.Tables.ToDictionary(x => x.Name, x => x.Columns), ct: ct);
        var differences = Database.CompareRows(before, after, updated: true);
        say($"Comparadas {before.Tables.Length} tablas y {before.Tables.Sum(x => x.Rows)} filas anteriores: {(differences.Length == 0 ? "todas se conservan" : differences.Length + " diferencias")}.");
        return differences;
    }

    /// <summary>Recovery when nobody can enter: gives an account a temporary password, or creates a new administrator.</summary>
    public static async Task<string> RescueAdministratorAsync(string connection, Administrator administrator)
    {
        await CheckPasswordAsync(connection, administrator.Password);
        var result = "";
        await UsingUsersAsync(connection, async (users, _, db) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var account = await users.FindByNameAsync(administrator.Name.Trim());
            result = account is null ? "Administrador creado." : "Contraseña restablecida y cuenta reactivada.";
            if (account is null)
            {
                account = new() { UserName = administrator.Name.Trim(), Email = administrator.Email.Trim() };
                Check(await users.CreateAsync(account, administrator.Password));
            }
            account.IsActive = true;
            Check(await users.UpdateAsync(account));
            Check(await SecurityEndpoints.SetTemporaryPasswordAsync(users, account, administrator.Password));
            if (!await users.IsInRoleAsync(account, InventoryPolicies.Administrator)) Check(await users.AddToRoleAsync(account, InventoryPolicies.Administrator));
            await tx.CommitAsync();
        });
        return result + " Deberá elegir otra contraseña al entrar.";
    }

    /// <summary>
    /// Database account for the web application (reads and records, cannot alter or drop tables nor disable protections) or for backups (only reads).
    /// Repeat it to change its password. Updates renew the permissions by themselves.
    /// </summary>
    public static async Task GrantAsync(string connection, string role, string password, CancellationToken ct = default)
    {
        if (role is not (ApplicationRole or BackupRole)) throw new OperationsException("Cuenta desconocida.");
        if (password.Length < 20) throw new OperationsException("La contraseña de una cuenta de base necesita al menos 20 caracteres.");
        await using var pg = await Database.OpenAsync(connection, ct);
        await Database.RunAsync(pg, "BEGIN", ct);
        string account;
        // PostgreSQL itself quotes the name and the password; this statement accepts no parameters.
        await using (var command = new NpgsqlCommand("SELECT format(CASE WHEN EXISTS(SELECT 1 FROM pg_roles WHERE rolname=$1) THEN 'ALTER' ELSE 'CREATE' END||' ROLE %I LOGIN PASSWORD %L',$1::text,$2::text)", pg)
            { Parameters = { new() { Value = role }, new() { Value = password } } })
            account = (string)(await command.ExecuteScalarAsync(ct))!;
        await Database.RunAsync(pg, account, ct);
        await PermitAsync(pg, role, ct);
        await Database.RunAsync(pg, "COMMIT", ct);
    }

    private static async Task PermitAsync(NpgsqlConnection pg, string role, CancellationToken ct)
    {
        foreach (var kind in new[] { "TABLES", "SEQUENCES" }) await Database.RunAsync(pg, $"GRANT SELECT ON ALL {kind} IN SCHEMA public,security TO {role}", ct);
        await Database.RunAsync(pg, $"GRANT USAGE ON SCHEMA public,security TO {role}", ct);
        if (role == ApplicationRole)
        {
            await Database.RunAsync(pg, $"GRANT USAGE ON ALL SEQUENCES IN SCHEMA public,security TO {role}", ct);
            foreach (var table in (await Database.TablesAsync(pg, ct)).Where(x => !Database.Histories.Contains(x) && x != "public.database_identity"))
            {
                // The application never deletes inventory; it only removes pending-data markers and the links of access accounts.
                var deletes = table == "public.equipment_data_markers" || table.StartsWith("public.access_user_", StringComparison.Ordinal);
                await Database.RunAsync(pg, $"GRANT INSERT,UPDATE{(deletes ? ",DELETE" : "")} ON {Database.Quote(table)} TO {role}", ct);
            }
        }
    }

    private static Task CheckPasswordAsync(string connection, string password) => UsingUsersAsync(connection, async (users, _, _) =>
    {
        foreach (var validator in users.PasswordValidators) Check(await validator.ValidateAsync(users, new AccessUser(), password));
    });

    private static void Check(IdentityResult result)
    {
        if (result.Succeeded) return;
        throw new OperationsException(result.Errors.Any(x => x.Code.StartsWith("Password", StringComparison.Ordinal))
            ? "La contraseña necesita al menos 14 caracteres, con mayúscula, minúscula, número y símbolo."
            : "Identity rechazó la cuenta: revise que el usuario no tenga espacios ni acentos y que el correo sea válido y no esté repetido.");
    }

    private static async Task UsingUsersAsync(string connection, Func<UserManager<AccessUser>, RoleManager<IdentityRole<Guid>>, AccessDbContext, Task> action)
    {
        var services = new ServiceCollection().AddLogging(x => x.ClearProviders())
            .AddDbContext<AccessDbContext>(x => x.UseNpgsql(connection, y => y.MigrationsHistoryTable("__AuthMigrationsHistory")));
        services.AddDataProtection().UseEphemeralDataProtectionProvider(); // Only signs the reset token used within this process.
        services.AddIdentityCore<AccessUser>(SecurityEndpoints.Configure).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AccessDbContext>().AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<UserManager<AccessUser>>(), scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
            scope.ServiceProvider.GetRequiredService<AccessDbContext>());
    }
}
