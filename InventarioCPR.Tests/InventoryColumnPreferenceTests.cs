using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class InventoryColumnPreferenceTests
{
    [CategoryLocalFact]
    public async Task PreferencesFollowAccountCategoryAndViewIncludingEmptySelections()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var category = await f.Category("ABC", "Equipos");
        f.Access.Write = false;
        var otherSession = new InventoryService(f.Factory, f.Config, f.Access);
        var otherUser = new InventoryService(f.Factory, f.Config, new AssignmentTests.TestAccess());
        Assert.Null(await f.Inventory.ReadColumnsAsync(Guid.Empty, "desktop"));
        await f.Inventory.SaveColumnsAsync(Guid.Empty, "desktop", ["owner", "worker", "owner"]);
        await f.Inventory.SaveColumnsAsync(category, "desktop", ["field:memory"]);
        await f.Inventory.SaveColumnsAsync(category, "tablet", []);
        await f.Inventory.SaveColumnsAsync(category, "cards", ["condition"]);
        Assert.Equal(["owner", "worker"], Assert.IsType<string[]>(await otherSession.ReadColumnsAsync(Guid.Empty, "desktop")));
        Assert.Equal(["field:memory"], Assert.IsType<string[]>(await otherSession.ReadColumnsAsync(category, "desktop")));
        Assert.Empty(Assert.IsType<string[]>(await otherSession.ReadColumnsAsync(category, "tablet")));
        Assert.Equal(["condition"], Assert.IsType<string[]>(await otherSession.ReadColumnsAsync(category, "cards")));
        Assert.Null(await otherUser.ReadColumnsAsync(category, "desktop"));
        await otherUser.SaveColumnsAsync(category, "desktop", ["area"]);
        await otherSession.SaveColumnsAsync(category, "desktop", ["Brand"]);
        Assert.Equal(["Brand"], Assert.IsType<string[]>(await f.Inventory.ReadColumnsAsync(category, "desktop")));
        Assert.Equal(["area"], Assert.IsType<string[]>(await otherUser.ReadColumnsAsync(category, "desktop")));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => f.Inventory.SaveColumnsAsync(category, "unknown", []));
        await using var db = f.Db();
        Assert.Equal(5, await db.Set<InventoryColumnPreference>().CountAsync());
    }

    [CategoryLocalFact]
    public async Task ConcurrentFirstImportsCannotOverwriteEachOtherOrAnExplicitChoice()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var imports = await Task.WhenAll(
            f.Inventory.SaveColumnsAsync(Guid.Empty, "desktop", ["owner"], importOnly: true),
            f.Inventory.SaveColumnsAsync(Guid.Empty, "desktop", ["condition"], importOnly: true));
        Assert.Equal(imports[0], imports[1]);
        await f.Inventory.SaveColumnsAsync(Guid.Empty, "desktop", []);
        Assert.Empty(await f.Inventory.SaveColumnsAsync(Guid.Empty, "desktop", ["worker"], importOnly: true));
        Assert.Empty((await f.Inventory.ReadColumnsAsync(Guid.Empty, "desktop"))!);
    }
}
