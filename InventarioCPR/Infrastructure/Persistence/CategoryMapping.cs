using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Infrastructure.Persistence;

public sealed partial class InventoryDbContext
{
    public DbSet<DatabaseIdentity> DatabaseIdentities => Set<DatabaseIdentity>();
    public DbSet<CategoryAttributeOption> AttributeOptions => Set<CategoryAttributeOption>();
    public DbSet<AssetCharacteristicRevision> CharacteristicRevisions => Set<AssetCharacteristicRevision>();
    public DbSet<AssetCharacteristicValue> CharacteristicValues => Set<AssetCharacteristicValue>();
    public DbSet<AssetCharacteristicSelection> CharacteristicSelections => Set<AssetCharacteristicSelection>();

    private void ProtectCategoryHistory()
    {
        foreach (var entry in ChangeTracker.Entries())
            if ((entry.Entity is CategoryAttributeDefinition or CategoryAttributeOption or AssetCharacteristicRevision or AssetCharacteristicValue or AssetCharacteristicSelection or AssetCharacteristicGroupRow or CharacteristicLibraryRevision)
                && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Las definiciones y valores históricos se conservan; cree una revisión nueva.");
        if (ChangeTracker.Entries<EquipmentCategory>().Any(e => e.State == EntityState.Deleted))
            throw new InvalidOperationException("Las categorías se desactivan, no se eliminan.");
    }

    private static void ConfigureCategories(ModelBuilder model)
    {
        model.Entity<EquipmentCategory>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(80).HasDefaultValue("");
            e.HasIndex(x => x.Code).IsUnique().HasFilter("\"Code\" <> ''");
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Icon).HasMaxLength(30).HasDefaultValue("inventory");
            e.Property(x => x.IsActive).HasDefaultValue(true);
        });
        model.Entity<DatabaseIdentity>(e =>
        {
            e.ToTable("database_identity", t =>
            {
                t.HasCheckConstraint("CK_database_identity_single", "\"Slot\" = 1");
                t.HasCheckConstraint("CK_database_identity_environment", "\"Environment\" IN ('Produccion','Pruebas')");
            });
            e.HasKey(x => x.Slot); e.Property(x => x.Slot).ValueGeneratedNever(); e.Property(x => x.Environment).HasMaxLength(20);
        });
        model.Entity<CategoryAttributeDefinition>(e =>
        {
            e.Property(x => x.Help).HasMaxLength(1000);e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.Minimum).HasPrecision(18,4);e.Property(x => x.Maximum).HasPrecision(18,4);
            e.ToTable("category_attribute_definitions",t=>t.HasCheckConstraint("CK_attribute_limits","(\"Minimum\" IS NULL OR \"Maximum\" IS NULL OR \"Minimum\" <= \"Maximum\") AND (\"MaxLength\" IS NULL OR \"MaxLength\" BETWEEN 1 AND 8000)"));
        });
        model.Entity<CategoryAttributeOption>(e =>
        {
            e.ToTable("category_attribute_options");e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.Id,x.DefinitionId});
            e.Property(x=>x.Key).HasMaxLength(80);e.Property(x=>x.Label).HasMaxLength(160);
            e.HasIndex(x=>new{x.DefinitionId,x.Key}).IsUnique();
            e.HasOne(x=>x.Definition).WithMany(x=>x.Options).HasForeignKey(x=>x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AssetCharacteristicRevision>(e =>
        {
            e.ToTable("asset_characteristic_revisions");e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.Id,x.CategoryId});
            e.HasIndex(x=>new{x.EquipmentId,x.Revision}).IsUnique();e.Property(x=>x.ActorName).HasMaxLength(256);e.Property(x=>x.Reason).HasMaxLength(1000);
            e.Property(x=>x.CategoryName).HasMaxLength(100).ValueGeneratedOnAdd();e.Property(x=>x.MainCategoryName).HasMaxLength(100).ValueGeneratedOnAdd();
            e.HasOne(x=>x.Equipment).WithMany().HasForeignKey(x=>x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x=>x.Category).WithMany().HasForeignKey(x=>x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AssetCharacteristicValue>(e =>
        {
            e.ToTable("asset_characteristic_values",t=>t.HasCheckConstraint("CK_asset_characteristic_one_value","num_nonnulls(\"TextValue\",\"IntegerValue\",\"DecimalValue\",\"DateValue\",\"BooleanValue\") + CASE WHEN \"IsSelection\" THEN 1 ELSE 0 END = 1"));
            e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.Id,x.DefinitionId});e.Property(x=>x.TextValue).HasMaxLength(8000);e.Property(x=>x.DecimalValue).HasPrecision(18,4);
            e.HasIndex(x=>new{x.RevisionId,x.DefinitionId}).IsUnique();
            e.HasIndex(x=>new{x.DefinitionId,x.DecimalValue});e.HasIndex(x=>new{x.DefinitionId,x.IntegerValue});e.HasIndex(x=>new{x.DefinitionId,x.DateValue});
            e.HasOne(x=>x.Revision).WithMany(x=>x.Values).HasForeignKey(x=>new{x.RevisionId,x.CategoryId}).HasPrincipalKey(x=>new{x.Id,x.CategoryId}).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x=>x.Definition).WithMany().HasForeignKey(x=>new{x.DefinitionId,x.CategoryId}).HasPrincipalKey(x=>new{x.Id,x.CategoryId}).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AssetCharacteristicSelection>(e =>
        {
            e.ToTable("asset_characteristic_selections");e.HasKey(x=>new{x.ValueId,x.OptionId});
            e.HasOne(x=>x.Value).WithMany(x=>x.Selections).HasForeignKey(x=>new{x.ValueId,x.DefinitionId}).HasPrincipalKey(x=>new{x.Id,x.DefinitionId}).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x=>x.Option).WithMany().HasForeignKey(x=>new{x.OptionId,x.DefinitionId}).HasPrincipalKey(x=>new{x.Id,x.DefinitionId}).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
