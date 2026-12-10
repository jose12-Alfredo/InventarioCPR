using System.Text.RegularExpressions;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace InventarioCPR.Application.Inventory;

public sealed partial class InventoryService
{
    public string DefaultCodePrefix => configuration["Inventory:DefaultCodePrefix"] ?? "EQ";
    /// <summary>Own prefix first, then the main category's; null falls back to the general prefix.</summary>
    private static async Task<string?> CodePrefixAsync(InventoryDbContext db, EquipmentCategory category, CancellationToken ct) =>
        category.AssetCodePrefix ?? (category.ParentId is { } parent
            ? await db.Categories.Where(x => x.Id == parent).Select(x => x.AssetCodePrefix).SingleOrDefaultAsync(ct) : null);
    private async Task<string> AllocateCodeAsync(InventoryDbContext db, string? categoryPrefix, Guid id, CancellationToken ct)
    {
        var prefix = (categoryPrefix ?? configuration["Inventory:DefaultCodePrefix"] ?? "EQ").Trim().ToUpperInvariant();
        if (!Regex.IsMatch(prefix, "^[A-Z0-9][A-Z0-9_-]{0,19}$"))
            throw new InventoryValidationException("El prefijo automático debe tener hasta 20 letras, números o guiones.");
        for (var attempt = 0; attempt < 10000; attempt++)
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
            command.CommandText = """
                INSERT INTO asset_code_counters ("Prefix","LastValue") VALUES (@prefix,1)
                ON CONFLICT ("Prefix") DO UPDATE SET "LastValue"=asset_code_counters."LastValue"+1
                RETURNING "LastValue"
                """;
            var parameter = command.CreateParameter(); parameter.ParameterName = "prefix"; parameter.Value = prefix; command.Parameters.Add(parameter);
            var number = (long)(await command.ExecuteScalarAsync(ct))!;
            var candidate = $"{prefix}-{number:D5}";
            // Prefix counter row remains locked until commit. Manual and automatic writers also
            // arbitrate on the permanent global reservation PK in PostgreSQL.
            var reserved = await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO asset_code_reservations (\"CodeNormalized\",\"EquipmentId\") VALUES ({candidate},{id}) ON CONFLICT DO NOTHING", ct);
            if (reserved == 1) return candidate;
        }
        throw new InventoryValidationException("No se pudo asignar un código. Revise el prefijo o reintente.");
    }
}
