namespace InventarioCPR.Infrastructure.Persistence.Models;

/// <summary>
/// The single row that says what this database is. Written once by InventarioCPR.Operations when a database is prepared;
/// PostgreSQL rejects changing or deleting it. It travels inside backups, so a restored copy of real data is still recognized as real.
/// </summary>
public sealed class DatabaseIdentity
{
    public const string Production = "Produccion";
    public const string Testing = "Pruebas";

    public short Slot { get; set; } = 1;
    public Guid DatabaseId { get; set; }
    public string Environment { get; set; } = Testing;
    public DateTimeOffset CreatedAtUtc { get; set; }
}
