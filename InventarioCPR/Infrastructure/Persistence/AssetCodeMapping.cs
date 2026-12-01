using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Infrastructure.Persistence;

public sealed class AssetCodeCounter
{
    public string Prefix { get; set; } = "";
    public long LastValue { get; set; }
}

public sealed class AssetCodeReservation
{
    public string CodeNormalized { get; set; } = "";
    public Guid EquipmentId { get; set; }
}

public sealed partial class InventoryDbContext
{
    private static void ConfigureAssetCodes(ModelBuilder model)
    {
        model.Entity<AssetCodeCounter>(e => { e.ToTable("asset_code_counters"); e.HasKey(x => x.Prefix); e.Property(x => x.Prefix).HasMaxLength(20); });
        // No FK: a retired code remains reserved even if an exceptional maintenance retires its asset.
        model.Entity<AssetCodeReservation>(e => { e.ToTable("asset_code_reservations"); e.HasKey(x => x.CodeNormalized); e.Property(x => x.CodeNormalized).HasMaxLength(80); });
        model.Entity<Models.EquipmentCategory>().Property(c => c.AssetCodePrefix).HasMaxLength(20);
    }
}
