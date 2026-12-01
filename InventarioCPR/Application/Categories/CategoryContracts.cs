using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Application.Categories;

public sealed record CategoryEdit(Guid RequestId, Guid Id, int ExpectedRevision, string Code, string Name,
    string? Description, string Icon, string Profile, bool IsActive, string? AssetCodePrefix = null);
public sealed record CategoryItem(Guid Id, string Code, string Name, string? Description, string Icon,
    string Profile, bool IsActive, int Revision, int Definitives, int Drafts, string? AssetCodePrefix = null);
public sealed record OptionEdit(string Key, string Label, bool IsActive = true, int Order = 0);
public sealed record CharacteristicEdit(Guid RequestId, Guid CategoryId, int ExpectedCategoryRevision, string Key,
    string Label, TechnicalValueKind Kind, string? Help = null, string? Unit = null, bool Required = false,
    bool Active = true, int Order = 0, decimal? Minimum = null, decimal? Maximum = null,
    int? MaxLength = null, IReadOnlyList<OptionEdit>? Options = null);
public sealed record CharacteristicSchema(CategoryItem Category, IReadOnlyList<CategoryAttributeDefinition> Fields);

// Draft editors keep raw input so invalid/incomplete values can be saved without fabricating typed facts.
// Definitive values are parsed, validated and stored in typed relational columns on the server.
public sealed class CharacteristicInput
{
    public string Key { get; set; } = "";
    public string? Value { get; set; }
    public List<string> Options { get; set; } = [];
}
public sealed record CharacteristicFact(string Key, string Label, string? Unit, string Value, bool Inactive);
public sealed record CharacteristicHistory(int Revision, DateTimeOffset AtUtc, string Actor, string? Reason,
    string Category, IReadOnlyList<CharacteristicFact> Values);
public sealed record ReclassificationPreview(Guid EquipmentId, string Code, Guid SourceCategoryId,
    string SourceName, CategoryItem Target, int ExpectedValueRevision, int ExpectedOperationsRevision,
    int ExpectedRegistrationRevision, bool Compatible, string Explanation, IReadOnlyList<CharacteristicFact> ArchivedValues);
