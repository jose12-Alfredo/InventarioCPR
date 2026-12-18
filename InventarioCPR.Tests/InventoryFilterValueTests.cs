using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Xunit;

namespace InventarioCPR.Tests;

public class InventoryFilterValueTests
{
    [CategoryLocalFact]
    public async Task FilterValuesComeFromTheCategoryAndItsSubcategoriesAndMatchTheirFilter()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var main = Guid.NewGuid();
        await f.Service.SaveCategoryAsync(new(Guid.NewGuid(), main, 0, "", "Mobiliario ficticio", null, "inventory", "General", true));
        var chairs = Guid.NewGuid();
        await f.Service.SaveCategoryAsync(new(Guid.NewGuid(), chairs, 0, "", "Sillas ficticias", null, "inventory", "General", true, null, main));
        var other = await f.Category("MESAS", "Mesas ficticias");
        foreach (var c in new[] { chairs, other })
        {
            await f.Field(c, "material", TechnicalValueKind.Text);
            await f.Field(c, "legs", TechnicalValueKind.Integer);
        }

        async Task<Guid> Add(Guid category, string material, string legs, bool final = true)
        {
            var item = await f.Input(category);
            item.Characteristics = [new() { Key = "material", Value = material }, new() { Key = "legs", Value = legs }];
            return final ? await f.Final(item) : await f.Draft(item);
        }
        await Add(chairs, "Madera", "4");
        await Add(chairs, "Madera", "4");
        await Add(chairs, " madera ", "3");
        await Add(chairs, "Metal", "4");
        await Add(chairs, "Plástico", "5", final: false);
        await Add(other, "Vidrio", "4");

        // Spellings that differ only in case or spaces are one value, shown as the most used one, most frequent first.
        var materials = await f.Inventory.FilterValuesAsync(chairs, "field:material", drafts: false);
        Assert.Equal([new FilterValue("Madera", 3), new FilterValue("Metal", 1)], materials);
        // A main category gathers its subcategories; drafts and other categories stay apart.
        Assert.Equal(materials, await f.Inventory.FilterValuesAsync(main, "field:material", drafts: false));
        Assert.Equal([new FilterValue("Plástico", 1)], await f.Inventory.FilterValuesAsync(chairs, "field:material", drafts: true));
        Assert.Equal([new FilterValue("Vidrio", 1)], await f.Inventory.FilterValuesAsync(other, "field:material", drafts: false));
        Assert.Equal([new FilterValue("4", 3), new FilterValue("3", 1)], await f.Inventory.FilterValuesAsync(chairs, "field:legs", drafts: false));
        Assert.Empty(await f.Inventory.FilterValuesAsync(chairs, "field:unknown", drafts: false));

        // Every suggestion finds its assets with the filter it fills in.
        foreach (var value in materials)
            Assert.Equal(value.Count, (await f.Inventory.ListAsync(category: chairs.ToString(), criteria: [new("field:material", value.Value)])).Rows.Count);
        Assert.Equal(3, (await f.Inventory.ListAsync(category: chairs.ToString(), criteria: [new("field:legs", "4", Numeric: true)])).Rows.Count);
    }
}
