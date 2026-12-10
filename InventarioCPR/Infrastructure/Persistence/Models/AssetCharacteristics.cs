namespace InventarioCPR.Infrastructure.Persistence.Models;

public sealed class CategoryAttributeOption
{
    public Guid Id { get; set; }
    public Guid DefinitionId { get; set; }
    public CategoryAttributeDefinition Definition { get; set; } = null!;
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

// Complete immutable snapshots, independent of specialized computer configurations.
public sealed class AssetCharacteristicRevision
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public EquipmentCategory Category { get; set; } = null!;
    // Names at the moment of the record, written only by PostgreSQL (trigger characteristic_category_snapshot).
    // CategoryName is null only in records older than that trigger; never fill those in.
    public string? CategoryName { get; private set; }
    public string? MainCategoryName { get; private set; }
    public int Revision { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; }
    public Guid ActorId { get; set; }
    public string ActorName { get; set; } = "";
    public string? Reason { get; set; }
    public ICollection<AssetCharacteristicValue> Values { get; set; } = new List<AssetCharacteristicValue>();
    public ICollection<AssetCharacteristicGroupRow> GroupRows { get; set; } = new List<AssetCharacteristicGroupRow>();
}

public sealed class AssetCharacteristicValue
{
    public Guid Id { get; set; }
    public Guid RevisionId { get; set; }
    public AssetCharacteristicRevision Revision { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Guid DefinitionId { get; set; }
    public CategoryAttributeDefinition Definition { get; set; } = null!;
    public string? TextValue { get; set; }
    public long? IntegerValue { get; set; }
    public decimal? DecimalValue { get; set; }
    public DateOnly? DateValue { get; set; }
    public bool? BooleanValue { get; set; }
    public bool IsSelection { get; set; }
    public Guid? GroupRowId { get; set; }
    public AssetCharacteristicGroupRow? GroupRow { get; set; }
    public ICollection<AssetCharacteristicSelection> Selections { get; set; } = new List<AssetCharacteristicSelection>();
}

public sealed class AssetCharacteristicGroupRow
{
    public Guid Id { get; set; }
    public Guid RevisionId { get; set; }
    public AssetCharacteristicRevision Revision { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public string GroupKey { get; set; } = "";
    public Guid OccurrenceId { get; set; }
    public int SortOrder { get; set; }
}

public sealed class CharacteristicLibraryRevision
{
    public Guid Id { get; set; }
    public Guid IdentityId { get; set; }
    public int Revision { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string SpecificationJson { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public Guid ActorId { get; set; }
    public string ActorName { get; set; } = "";
    public DateTimeOffset RecordedAtUtc { get; set; }
}

public sealed class AssetCharacteristicSelection
{
    public Guid ValueId { get; set; }
    public AssetCharacteristicValue Value { get; set; } = null!;
    public Guid DefinitionId { get; set; }
    public Guid OptionId { get; set; }
    public CategoryAttributeOption Option { get; set; } = null!;
}
