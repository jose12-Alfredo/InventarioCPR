using InventarioCPR.Infrastructure.Maintenance;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class MaintenanceStorageNameTests
{
    // Found with real Cloudinary on 21/12/2026: asked for «…/id», it stores a document as «…/id.pdf».
    [Fact]
    public void DocumentsAreNamedWithTheirExtensionInCloudinary()
        => Assert.Equal("inventario/mantenimientos/a/b.pdf", CloudinaryMaintenanceStorage.RawId("inventario/mantenimientos/a/b", "pdf"));
}
