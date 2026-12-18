using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Inventory;

public sealed partial class InventoryService
{
    // Personal settings never grant permission to edit an asset. Resolve the account
    // from the current Identity session for every request, including read-only users.
    private async Task<Guid> ColumnOwnerAsync(string view)
    {
        if (view is not ("desktop" or "tablet" or "cards"))
            throw new ArgumentOutOfRangeException(nameof(view));
        return (await access.RequireReadActorAsync()).Id;
    }

    private static Task<string[]?> ReadSelectionAsync(InventoryDbContext db, Guid userId, Guid category, string view) =>
        db.Set<InventoryColumnPreference>()
            .Where(x => x.UserId == userId && x.CategoryScope == category && x.View == view)
            .Select(x => x.Columns).SingleOrDefaultAsync();

    public async Task<string[]?> ReadColumnsAsync(Guid category, string view)
    {
        var userId = await ColumnOwnerAsync(view);
        await using var db = await contexts.CreateDbContextAsync();
        return await ReadSelectionAsync(db, userId, category, view);
    }

    public async Task<string[]> SaveColumnsAsync(Guid category, string view, string[] columns, bool importOnly = false)
    {
        var userId = await ColumnOwnerAsync(view);
        if (columns.Any(key => string.IsNullOrWhiteSpace(key) || key.Length > 86))
            throw new ArgumentException("Clave de columna inválida.", nameof(columns));

        var selection = columns.Distinct(StringComparer.Ordinal).ToArray();
        await using var db = await contexts.CreateDbContextAsync();
        // An older browser may supply a selection only if no other device has saved one.
        if (importOnly)
        {
            var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO inventory_column_preferences ("UserId","CategoryScope","View","Columns")
                VALUES ({userId},{category},{view},{selection})
                ON CONFLICT ("UserId","CategoryScope","View") DO NOTHING
                """);
            if (inserted == 0)
                return await ReadSelectionAsync(db, userId, category, view) ?? selection;
        }
        else
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO inventory_column_preferences ("UserId","CategoryScope","View","Columns")
                VALUES ({userId},{category},{view},{selection})
                ON CONFLICT ("UserId","CategoryScope","View") DO UPDATE SET "Columns" = EXCLUDED."Columns"
                """);
        }
        return selection;
    }
}
