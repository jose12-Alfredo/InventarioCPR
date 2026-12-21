using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Security;
using InventarioCPR.Infrastructure.Security.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace InventarioCPR.Operations;

public sealed record TableContent(string Name, string[] Columns, long Rows, string Sha256);
public sealed record SequenceState(string Name, long Last, bool Called);
public sealed record DatabaseContent(string ServerVersion, DatabaseIdentity? Identity, Dictionary<string, string[]> Migrations,
    TableContent[] Tables, SequenceState[] Sequences, string[] Structure, string[] Ignored);

/// <summary>
/// Reads and writes complete databases with plain PostgreSQL COPY, so no extra program has to be installed or kept at the server's version.
/// Tables are rebuilt by the application's own migrations; the copy holds every row of every table as CSV.
/// </summary>
public static class Database
{
    private const string Ours = "('public','security')";
    public static readonly string[] Histories = ["public.__AuthMigrationsHistory", "public.__EFMigrationsHistory", "security.__DataProtectionMigrationsHistory"];

    /// <summary>
    /// Working notes of the running server, copied without rows. A recovered database must not act on uploads that were in progress
    /// when the backup was made: some became valid evidence later, and their files are still in the storage.
    /// </summary>
    public static readonly string[] Transient = ["public.maintenance_uploads"];

    /// <summary>Accepts the address shown by Neon or the key=value form. Uses the direct server and strict TLS outside this computer.</summary>
    public static string Normalize(string raw)
    {
        try
        {
            raw = raw.Trim().Trim('\'', '"');
            NpgsqlConnectionStringBuilder target;
            if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = new Uri(raw); var user = uri.UserInfo.Split(':', 2);
                target = new() { Host = uri.Host.Trim('[', ']'), Port = uri.Port > 0 ? uri.Port : 5432, Database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/')), Username = Uri.UnescapeDataString(user[0]) };
                if (user.Length == 2) target.Password = Uri.UnescapeDataString(user[1]);
            }
            else target = new(raw);
            if (string.IsNullOrWhiteSpace(target.Host) || string.IsNullOrWhiteSpace(target.Database) || target.Host.Contains(',')) throw new FormatException();
            target.Host = target.Host.Replace("-pooler.", ".", StringComparison.OrdinalIgnoreCase);
            target.Pooling = false; target.Timeout = 30; target.CommandTimeout = 600; target.IncludeErrorDetail = false; target.ApplicationName = "InventarioCPR.Operations";
            if (!IsLocal(target.ConnectionString)) target.SslMode = SslMode.VerifyFull;
            return target.ConnectionString;
        }
        catch (Exception e) when (e is not OperationsException) { throw new OperationsException("La dirección de conexión no tiene un formato válido. Cópiela completa desde el panel de Neon."); }
    }

    public static bool IsLocal(string connection) => new NpgsqlConnectionStringBuilder(connection).Host is "127.0.0.1" or "localhost" or "::1";
    public static string Describe(string connection) { var target = new NpgsqlConnectionStringBuilder(connection); return $"servidor {target.Host}, base {target.Database}"; }

    public static async Task<NpgsqlConnection> OpenAsync(string connection, CancellationToken ct = default)
    {
        var pg = new NpgsqlConnection(connection);
        try
        {
            await pg.OpenAsync(ct);
            // Same text for the same value on any server, whatever its regional settings are.
            await RunAsync(pg, "SET TIME ZONE 'UTC'; SET datestyle='ISO, YMD'; SET intervalstyle='postgres'; SET bytea_output='hex'; SET extra_float_digits=1; SET search_path=public", ct);
            return pg;
        }
        catch { await pg.DisposeAsync(); throw; }
    }

    public static async Task<List<T>> ListAsync<T>(NpgsqlConnection pg, string sql, Func<NpgsqlDataReader, T> map, CancellationToken ct = default)
    {
        await using var command = new NpgsqlCommand(sql, pg);
        await using var rows = await command.ExecuteReaderAsync(ct);
        var result = new List<T>();
        while (await rows.ReadAsync(ct)) result.Add(map(rows));
        return result;
    }
    public static async Task<int> RunAsync(NpgsqlConnection pg, string sql, CancellationToken ct = default) { await using var command = new NpgsqlCommand(sql, pg); return await command.ExecuteNonQueryAsync(ct); }
    public static string Quote(string name) => string.Join('.', name.Split('.', 2).Select(x => '"' + x.Replace("\"", "\"\"") + '"'));

    public static Task<List<string>> TablesAsync(NpgsqlConnection pg, CancellationToken ct = default) => ListAsync(pg,
        $"SELECT n.nspname||'.'||c.relname FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE c.relkind IN('r','p') AND n.nspname IN {Ours} ORDER BY (n.nspname||'.'||c.relname) COLLATE \"C\"", x => x.GetString(0), ct);

    /// <summary>Reads everything from one instant of the database, without blocking people who are working. Writes the rows into <paramref name="copy"/> when given.</summary>
    public static async Task<DatabaseContent> ReadAsync(string connection, Stream? copy = null, IReadOnlyDictionary<string, string[]>? columns = null, CancellationToken ct = default)
    {
        await using var pg = await OpenAsync(connection, ct);
        await RunAsync(pg, "BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY", ct);
        using var zip = copy is null ? null : new ZipArchive(copy, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8);
        var tables = new List<TableContent>();
        foreach (var table in await TablesAsync(pg, ct))
        {
            // Generated columns are calculated again by PostgreSQL when restoring.
            var names = columns?.GetValueOrDefault(table) ?? [.. await ListAsync(pg, $"SELECT attname FROM pg_attribute WHERE attrelid='{Quote(table).Replace("'", "''")}'::regclass AND attnum>0 AND NOT attisdropped AND attgenerated='' ORDER BY attnum", x => x.GetString(0), ct)];
            var list = string.Join(',', names.Select(x => Quote(x)));
            var filter = Transient.Contains(table) ? " WHERE false" : "";
            using var reader = await pg.BeginTextExportAsync($"COPY (SELECT {list} FROM {Quote(table)}{filter} ORDER BY ROW({list})::text COLLATE \"C\") TO STDOUT (FORMAT csv, HEADER, FORCE_QUOTE *)", ct);
            await using var entry = zip?.CreateEntry(table + ".csv", CompressionLevel.Optimal).Open();
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new char[81920]; var encoder = new UTF8Encoding(false, true).GetEncoder(); var bytes = new byte[Encoding.UTF8.GetMaxByteCount(buffer.Length)]; int read;
            do
            {
                read = await reader.ReadAsync(buffer, ct);
                var length = encoder.GetBytes(buffer.AsSpan(0, read), bytes, flush: read == 0);
                hash.AppendData(bytes, 0, length);
                if (entry is not null) await entry.WriteAsync(bytes.AsMemory(0, length), ct);
            } while (read > 0);
            reader.Dispose();
            var count = (await ListAsync(pg, $"SELECT count(*) FROM {Quote(table)}{filter}", x => x.GetInt64(0), ct))[0];
            tables.Add(new(table, names, count, Convert.ToHexString(hash.GetHashAndReset())));
        }
        var sequences = new List<SequenceState>();
        foreach (var name in await ListAsync(pg, $"SELECT n.nspname||'.'||c.relname FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE c.relkind='S' AND n.nspname IN {Ours} ORDER BY (n.nspname||'.'||c.relname) COLLATE \"C\"", x => x.GetString(0), ct))
            sequences.AddRange(await ListAsync(pg, $"SELECT last_value,is_called FROM {Quote(name)}", x => new SequenceState(name, x.GetInt64(0), x.GetBoolean(1)), ct));
        var migrations = new Dictionary<string, string[]>();
        foreach (var history in Histories.Where(x => tables.Any(t => t.Name == x)))
            migrations[history] = [.. await ListAsync(pg, $"SELECT \"MigrationId\" FROM {Quote(history)} ORDER BY \"MigrationId\" COLLATE \"C\"", x => x.GetString(0), ct)];
        var ignored = await ListAsync(pg, $"SELECT n.nspname||'.'||c.relname FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE c.relkind IN('r','p','m') AND n.nspname NOT IN {Ours} AND n.nspname !~ '^pg_' AND n.nspname<>'information_schema' AND NOT EXISTS(SELECT 1 FROM pg_depend d WHERE d.objid=c.oid AND d.deptype='e') ORDER BY 1", x => x.GetString(0), ct);
        var identity = await DatabaseEnvironment.IdentityAsync(pg, ct);
        var structure = await StructureAsync(pg, ct);
        var version = pg.PostgreSqlVersion.ToString();
        await RunAsync(pg, "COMMIT", ct);
        return new(version, identity, migrations, [.. tables], [.. sequences], structure, [.. ignored]);
    }

    /// <summary>Columns, rules, indexes, triggers and functions, in a form that can be compared between databases.</summary>
    private static async Task<string[]> StructureAsync(NpgsqlConnection pg, CancellationToken ct) => [.. (await ListAsync(pg, $"""
        WITH t AS (SELECT c.oid,n.nspname||'.'||c.relname AS name FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE c.relkind IN('r','p') AND n.nspname IN {Ours})
        SELECT 'columna '||t.name||'.'||a.attname||' '||format_type(a.atttypid,a.atttypmod)||CASE WHEN a.attnotnull THEN ' obligatoria' ELSE '' END||a.attidentity::text||a.attgenerated::text||' '||coalesce(pg_get_expr(d.adbin,d.adrelid),'')
            FROM t JOIN pg_attribute a ON a.attrelid=t.oid AND a.attnum>0 AND NOT a.attisdropped LEFT JOIN pg_attrdef d ON d.adrelid=t.oid AND d.adnum=a.attnum
        UNION ALL SELECT 'regla '||t.name||'.'||c.conname||' '||pg_get_constraintdef(c.oid)||CASE WHEN c.convalidated THEN '' ELSE ' sin validar' END FROM t JOIN pg_constraint c ON c.conrelid=t.oid WHERE c.contype NOT IN('n','t')
        UNION ALL SELECT 'índice '||pg_get_indexdef(i.indexrelid)||CASE WHEN i.indisvalid THEN '' ELSE ' inválido' END FROM t JOIN pg_index i ON i.indrelid=t.oid
        UNION ALL SELECT 'protección '||pg_get_triggerdef(g.oid)||' '||g.tgenabled::text FROM t JOIN pg_trigger g ON g.tgrelid=t.oid WHERE NOT g.tgisinternal
        UNION ALL SELECT 'función '||n.nspname||'.'||p.proname||' '||md5(regexp_replace(pg_get_functiondef(p.oid),'\s+',' ','g')) FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace
            WHERE n.nspname IN {Ours} AND p.prokind='f' AND NOT EXISTS(SELECT 1 FROM pg_depend d WHERE d.objid=p.oid AND d.deptype='e')
        """, x => x.GetString(0), ct)).Order(StringComparer.Ordinal)];

    public static DbContext[] Contexts(string connection) =>
    [
        new AccessDbContext(new DbContextOptionsBuilder<AccessDbContext>().UseNpgsql(connection, x => x.MigrationsHistoryTable("__AuthMigrationsHistory")).Options),
        new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(connection).Options),
        new ProtectionDbContext(new DbContextOptionsBuilder<ProtectionDbContext>().UseNpgsql(connection, x => x.MigrationsHistoryTable("__DataProtectionMigrationsHistory", "security")).Options)
    ]; // Same order as Histories.

    public static async Task<string[]> PendingAsync(string connection, CancellationToken ct = default)
    {
        var pending = new List<string>();
        foreach (var context in Contexts(connection)) await using (context) pending.AddRange(await context.Database.GetPendingMigrationsAsync(ct));
        return [.. pending];
    }

    /// <summary>Brings the three contexts to the newest version, or to the exact versions recorded in a backup.</summary>
    public static async Task MigrateAsync(string connection, IReadOnlyDictionary<string, string[]>? recorded = null, CancellationToken ct = default)
    {
        foreach (var (context, history) in Contexts(connection).Zip(Histories))
            await using (context)
            {
                if (recorded is null) { await context.Database.MigrateAsync(ct); continue; }
                if (!recorded.TryGetValue(history, out var applied) || applied.Length == 0) continue;
                if (!context.Database.GetMigrations().Take(applied.Length).SequenceEqual(applied))
                    throw new OperationsException("El respaldo pertenece a otra versión de la aplicación. Use la versión con la que se hizo o una más nueva.");
                await context.GetService<IMigrator>().MigrateAsync(applied[^1], ct);
            }
    }

    /// <summary>
    /// Loads a copy into an empty database. All rows enter in one transaction; on any problem none remains. Rows must be identical.
    /// Returns differences in how another major version of PostgreSQL describes the rules, which the application's migrations created in both.
    /// </summary>
    public static async Task<string[]> LoadAsync(string connection, DatabaseContent content, ZipArchive copy, CancellationToken ct = default)
    {
        await using (var pg = await OpenAsync(connection, ct))
            if ((await TablesAsync(pg, ct)).Count > 0) throw new OperationsException("La base de destino no está vacía. Restaurar nunca escribe sobre información existente: use una base nueva.");
        await MigrateAsync(connection, content.Migrations, ct);
        await using (var pg = await OpenAsync(connection, ct))
        {
            var present = await TablesAsync(pg, ct);
            if (!present.SequenceEqual(content.Tables.Select(x => x.Name))) throw new OperationsException("Las tablas del respaldo no coinciden con las que crea esta versión de la aplicación.");
            await RunAsync(pg, "BEGIN", ct);
            // Relations are put back, and checked by PostgreSQL, after loading. History protections are only paused for this transaction.
            var relations = await ListAsync(pg, $"SELECT n.nspname||'.'||t.relname,c.conname,pg_get_constraintdef(c.oid) FROM pg_constraint c JOIN pg_class t ON t.oid=c.conrelid JOIN pg_namespace n ON n.oid=t.relnamespace WHERE c.contype='f' AND n.nspname IN {Ours}", x => (Table: x.GetString(0), Name: x.GetString(1), Rule: x.GetString(2)), ct);
            foreach (var x in relations) await RunAsync(pg, $"ALTER TABLE {Quote(x.Table)} DROP CONSTRAINT {Quote(x.Name)}", ct);
            var tables = content.Tables.Where(x => !Histories.Contains(x.Name)).ToList();
            foreach (var table in tables) await RunAsync(pg, $"ALTER TABLE {Quote(table.Name)} DISABLE TRIGGER USER", ct);
            await RunAsync(pg, "TRUNCATE " + string.Join(',', tables.Select(x => Quote(x.Name))), ct); // Only the rows the migrations themselves just created.
            foreach (var table in tables)
            {
                using var source = new StreamReader((copy.GetEntry(table.Name + ".csv") ?? throw new OperationsException("El respaldo está incompleto.")).Open(), new UTF8Encoding(false, true));
                await using var target = await pg.BeginTextImportAsync($"COPY {Quote(table.Name)} ({string.Join(',', table.Columns.Select(x => Quote(x)))}) FROM STDIN (FORMAT csv, HEADER)", ct);
                var buffer = new char[81920]; int read;
                while ((read = await source.ReadAsync(buffer, ct)) > 0) await target.WriteAsync(buffer.AsMemory(0, read), ct);
            }
            foreach (var x in relations) await RunAsync(pg, $"ALTER TABLE {Quote(x.Table)} ADD CONSTRAINT {Quote(x.Name)} {x.Rule}", ct);
            foreach (var x in content.Sequences) await RunAsync(pg, $"SELECT setval('{Quote(x.Name).Replace("'", "''")}',{x.Last},{(x.Called ? "true" : "false")})", ct);
            foreach (var table in tables) await RunAsync(pg, $"ALTER TABLE {Quote(table.Name)} ENABLE TRIGGER USER", ct);
            await RunAsync(pg, "COMMIT", ct);
        }
        var recovered = await ReadAsync(connection, ct: ct);
        var structure = CompareStructure(content, recovered);
        var sameVersion = new Version(content.ServerVersion).Major == new Version(recovered.ServerVersion).Major;
        var differences = sameVersion ? [.. CompareRows(content, recovered), .. structure] : CompareRows(content, recovered);
        if (differences.Length > 0) throw new OperationsException("La recuperación no quedó idéntica: " + string.Join("; ", differences.Take(5)) + ".");
        return structure;
    }

    /// <param name="updated">The actual database had migrations applied afterwards: new ones are expected, lost ones are not.</param>
    public static string[] CompareRows(DatabaseContent expected, DatabaseContent actual, bool updated = false)
    {
        var result = new List<string>();
        foreach (var table in expected.Tables)
        {
            if (Histories.Contains(table.Name))
            {
                // A restored database creates its own migration records; their identifiers are compared, not the library version beside them.
                var before = expected.Migrations[table.Name]; var now = actual.Migrations.GetValueOrDefault(table.Name, []);
                if (!before.SequenceEqual(updated ? now.Take(before.Length) : now)) result.Add($"cambió {table.Name}");
                continue;
            }
            var other = actual.Tables.SingleOrDefault(x => x.Name == table.Name);
            if (other is null) result.Add($"falta la tabla {table.Name}");
            else if (other.Rows != table.Rows) result.Add($"{table.Name} tenía {table.Rows} filas y tiene {other.Rows}");
            else if (other.Sha256 != table.Sha256) result.Add($"cambió el contenido de {table.Name}");
        }
        result.AddRange(expected.Sequences.Where(x => actual.Sequences.SingleOrDefault(y => y.Name == x.Name) != x).Select(x => $"cambió el contador {x.Name}"));
        return [.. result];
    }

    public static string[] CompareStructure(DatabaseContent expected, DatabaseContent actual) =>
        [.. expected.Structure.Except(actual.Structure).Select(x => "falta " + x), .. actual.Structure.Except(expected.Structure).Select(x => "sobra " + x)];
}
