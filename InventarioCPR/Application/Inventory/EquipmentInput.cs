using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Categories;

namespace InventarioCPR.Application.Inventory;

public sealed class EquipmentInput
{
    public string Code { get; set; } = "";
    public bool AutoGenerateCode { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public Guid? CategoryId { get; set; }
    public int? ExpectedCategoryRevision { get; set; }
    public string TechnicalProfile { get; set; } = "General";
    public bool UpdateCharacteristics { get; set; }
    public int? ExpectedCharacteristicRevision { get; set; }
    public List<CharacteristicInput> Characteristics { get; set; } = [];
    public List<CharacteristicGroupInput> CharacteristicGroups { get; set; } = [];
    public bool ExplicitSpecificWrites { get; set; }
    public List<string> SpecificWrites { get; set; } = [];
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Serial { get; set; }
    public string SerialStatus { get; set; } = "unrecorded";
    public string? ProcessorManufacturer { get; set; }
    public string? ProcessorModel { get; set; }
    public string? ProcessorName { get; set; }
    public decimal? TotalRamGb { get; set; }
    public bool? RamModulesComplete { get; set; }
    // UI edits can leave technical data untouched and protect against stale technical snapshots.
    public bool UpdateTechnicalData { get; set; } = true;
    public int? ExpectedTechnicalRevision { get; set; }
    public string? OperatingSystem { get; set; }
    public List<RamInput> RamModules { get; set; } = [];
    public List<StorageInput> StorageUnits { get; set; } = [];
    public string? Site { get; set; }
    public string? Location { get; set; }
    public string? PhysicalCondition { get; set; }
    public string? OperationalCondition { get; set; }
    public string? Inspector { get; set; }
    public bool VerifyNow { get; set; }
    public string? Verifier { get; set; }
    public string? Observation { get; set; }
    public List<string> PendingFields { get; set; } = [];
    public List<string> NotApplicableFields { get; set; } = [];
}

public sealed class RamInput
{
    public Guid? OriginalId { get; set; }
    public decimal? CapacityGb { get; set; }
}

public sealed class StorageInput
{
    public Guid? OriginalId { get; set; }
    public string? Technology { get; set; }
    public string? Interface { get; set; }
    public decimal? Capacity { get; set; }
    public string? Unit { get; set; }
}

public sealed record EquipmentRow(Guid Id, string Code, string Name, string Category,
    string? Brand, string? Model, string? PhysicalCondition, string? OperationalCondition, string? PhotoUrl,
    string? Area = null, string? Responsible = null, bool IsOccupied = false,
    string? OwnerCompany = null, string? UsingCompany = null, Guid? CategoryId = null, string? ParentCategory = null)
{
    public string? Serial { get; init; }
    public string SerialState { get; init; } = "Pendiente";
    public string SerialDisplay => Serial is null ? SerialState : SerialState == "Pendiente" ? $"{Serial} · Pendiente" : Serial;
    public string? Match { get; init; }
    public IReadOnlyDictionary<string,string> Fields { get; init; } = new Dictionary<string,string>();
    public string CategoryPath => Categories.CategoryPath.Of(ParentCategory, Category);
}
public sealed record EquipmentPage(IReadOnlyList<EquipmentRow> Rows, int Total, InventoryStatistics? Statistics = null, int Hidden = 0);
public sealed record ConditionOption(string Value, string Label);

public sealed class InventoryValidationException(string message,string? field=null) : Exception(message)
{
    public string? Field { get; } = field;
}
