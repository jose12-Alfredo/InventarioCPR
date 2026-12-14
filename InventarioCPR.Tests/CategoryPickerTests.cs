using InventarioCPR.Application.Categories;
using Xunit;

namespace InventarioCPR.Tests;

/// <summary>What the hierarchical category picker offers in filters and in registration.</summary>
public sealed class CategoryPickerTests
{
    private static readonly Guid Furniture = Guid.NewGuid(), Chairs = Guid.NewGuid(), Desks = Guid.NewGuid(),
        OldTables = Guid.NewGuid(), Printers = Guid.NewGuid(), Retired = Guid.NewGuid(), Vehicles = Guid.NewGuid(), Trucks = Guid.NewGuid();

    private static CategoryItem Item(Guid id, string name, Guid? parent = null, bool active = true, int children = 0,
        string? parentName = null, bool parentActive = true) =>
        new(id, name.ToUpperInvariant(), name, null, "inventory", "General", active, 1, 0, 0, null, parent, parentName, parentActive, children);

    private static readonly IReadOnlyList<CategoryItem> Catalog =
    [
        Item(Furniture, "Muebles", children: 3),
        Item(Chairs, "Sillas", Furniture, parentName: "Muebles"),
        Item(Desks, "Escritorios", Furniture, parentName: "Muebles"),
        Item(OldTables, "Mesas antiguas", Furniture, active: false, parentName: "Muebles"),
        Item(Printers, "Impresoras"),
        Item(Retired, "Categoría retirada", active: false),
        Item(Vehicles, "Vehículos", active: false, children: 1),
        Item(Trucks, "Camiones", Vehicles, parentName: "Vehículos", parentActive: false),
    ];

    private static IEnumerable<Guid> Offered(IReadOnlyList<CategoryPickerNode> nodes) =>
        nodes.SelectMany(n => n.Item.IsGroup ? n.Children.Select(c => c.Id) : [n.Item.Id]);

    [Fact]
    public void FilterOffersWholeMainCategoriesSubcategoriesAndInactiveOnes()
    {
        var nodes = CategoryPickerTree.Build(Catalog, CategoryPickerMode.Filter, "", null);
        Assert.Equal(["Muebles", "Impresoras", "Categoría retirada", "Vehículos"], nodes.Select(n => n.Item.Name));
        Assert.Equal([Chairs, Desks, OldTables], nodes[0].Children.Select(c => c.Id));
        Assert.Equal("Todo en Muebles", CategoryPickerTree.Display(Catalog, CategoryPickerMode.Filter, Furniture.ToString()));
        Assert.Equal("Muebles › Sillas", CategoryPickerTree.Display(Catalog, CategoryPickerMode.Filter, Chairs.ToString()));
        Assert.Equal("Todas las categorías", CategoryPickerTree.Display(Catalog, CategoryPickerMode.Filter, ""));
    }

    [Fact]
    public void RegistrationOffersOnlyActiveFinalCategories()
    {
        var nodes = CategoryPickerTree.Build(Catalog, CategoryPickerMode.Leaf, "", null);
        Assert.Equal([Chairs, Desks, Printers], Offered(nodes));
        Assert.DoesNotContain(nodes, n => n.Item.Id == Vehicles); // An inactive main category offers nothing new.
        Assert.Null(CategoryPickerTree.Display(Catalog, CategoryPickerMode.Leaf, "")); // Nothing is chosen for the person.
    }

    [Theory]
    [InlineData("OldTables", "Muebles › Mesas antiguas (inactiva)")]
    [InlineData("Retired", "Categoría retirada (inactiva)")]
    [InlineData("Trucks", "Vehículos › Camiones (inactiva)")]
    public void AnExistingAssetKeepsItsInactiveCategory(string field, string shown)
    {
        var current = (Guid)typeof(CategoryPickerTests).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        var nodes = CategoryPickerTree.Build(Catalog, CategoryPickerMode.Leaf, current.ToString(), null);
        Assert.Contains(current, Offered(nodes));
        Assert.Equal(shown, CategoryPickerTree.Display(Catalog, CategoryPickerMode.Leaf, current.ToString()));
        // Other inactive categories stay unavailable for new assets.
        Assert.Equal(new[] { Chairs, Desks, Printers, current }.ToHashSet(), Offered(nodes).ToHashSet());
    }

    [Theory]
    [InlineData("sill", new[] { "Sillas" })]
    [InlineData("SILLA", new[] { "Sillas" })]
    [InlineData("mueb", new[] { "Sillas", "Escritorios" })]
    [InlineData("vehiculo", new string[0])]
    [InlineData("impresóra", new[] { "Impresoras" })]
    public void SearchIgnoresCaseAndAccentsAndShowsTheWholeGroupWhenItsNameMatches(string query, string[] expected)
    {
        var nodes = CategoryPickerTree.Build(Catalog, CategoryPickerMode.Leaf, "", query);
        Assert.Equal(expected, Offered(nodes).Select(id => Catalog.Single(c => c.Id == id).Name));
    }

    [Fact]
    public void FilterSearchFindsInactiveAndGroupsByAccentlessName()
    {
        var nodes = CategoryPickerTree.Build(Catalog, CategoryPickerMode.Filter, "", "vehiculos");
        Assert.Equal(Vehicles, Assert.Single(nodes).Item.Id);
        Assert.Equal(Trucks, Assert.Single(nodes[0].Children).Id);
        Assert.Empty(CategoryPickerTree.Build(Catalog, CategoryPickerMode.Filter, "", "zzz"));
    }
}
