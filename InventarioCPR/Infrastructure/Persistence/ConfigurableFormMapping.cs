using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
namespace InventarioCPR.Infrastructure.Persistence;

public sealed partial class InventoryDbContext
{
    public DbSet<CharacteristicLibraryRevision> CharacteristicLibrary => Set<CharacteristicLibraryRevision>();
    public DbSet<AssetCharacteristicGroupRow> CharacteristicGroupRows => Set<AssetCharacteristicGroupRow>();
    private static void ConfigureForms(ModelBuilder model)
    {
        model.Entity<CategoryAttributeDefinition>(e=>{e.Property(x=>x.ControlKind).HasMaxLength(30).HasDefaultValue("Simple");e.Property(x=>x.GroupKey).HasMaxLength(30);e.Property(x=>x.MaxItems).HasDefaultValue(25);});
        model.Entity<CharacteristicLibraryRevision>(e=>{e.ToTable("characteristic_library_revisions");e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.IdentityId,x.Revision}).IsUnique();e.HasIndex(x=>new{x.Code,x.Revision}).IsUnique();e.Property(x=>x.Code).HasMaxLength(80);e.Property(x=>x.Name).HasMaxLength(160);e.Property(x=>x.SpecificationJson).HasColumnType("jsonb");e.Property(x=>x.ActorName).HasMaxLength(256);});
        model.Entity<AssetCharacteristicGroupRow>(e=>{e.ToTable("asset_characteristic_group_rows");e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.Id,x.RevisionId,x.CategoryId});e.HasIndex(x=>new{x.RevisionId,x.GroupKey,x.OccurrenceId}).IsUnique();e.Property(x=>x.GroupKey).HasMaxLength(30);e.HasOne(x=>x.Revision).WithMany(x=>x.GroupRows).HasForeignKey(x=>new{x.RevisionId,x.CategoryId}).HasPrincipalKey(x=>new{x.Id,x.CategoryId}).OnDelete(DeleteBehavior.Restrict);});
        model.Entity<AssetCharacteristicValue>(e=>{e.HasIndex(x=>new{x.RevisionId,x.DefinitionId}).IsUnique().HasFilter("\"GroupRowId\" IS NULL");e.HasIndex(x=>new{x.GroupRowId,x.DefinitionId}).IsUnique().HasFilter("\"GroupRowId\" IS NOT NULL");e.HasOne(x=>x.GroupRow).WithMany().HasForeignKey(x=>new{x.GroupRowId,x.RevisionId,x.CategoryId}).HasPrincipalKey(x=>new{x.Id,x.RevisionId,x.CategoryId}).OnDelete(DeleteBehavior.Restrict);});
    }
}
