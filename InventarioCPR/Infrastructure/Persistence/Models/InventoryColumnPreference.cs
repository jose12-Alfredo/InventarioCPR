namespace InventarioCPR.Infrastructure.Persistence.Models;

// Identity owns the account. As with inventory actors, store its stable ID across contexts.
public sealed class InventoryColumnPreference
{
    public Guid UserId { get; init; }
    public Guid CategoryScope { get; init; } // Guid.Empty denotes the unfiltered category list.
    public required string View { get; init; }
    public required string[] Columns { get; set; }
}
