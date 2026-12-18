using InventarioCPR.Application.Categories;
using InventarioCPR.Components.Shared;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class CategoryIconTests
{
    [Fact]
    public void EveryIconHasUniqueKeyLocalArtworkAndSuggestion()
    {
        var icons = CategoryIcons.Catalog;
        Assert.Equal(icons.Count, icons.Select(i => i.Key).Distinct().Count());
        foreach (var icon in icons)
        {
            Assert.InRange(icon.Key.Length, 1, 30);
            Assert.NotNull(LucideIcons.For(icon.Key));
            Assert.Equal(icon.Key, CategoryIcons.Suggest(icon.Name));
            Assert.Contains(icon, CategoryIcons.Search(icon.Group));
        }
    }

    [Theory]
    [InlineData("LAPTOPS", "laptop")]
    [InlineData("Plancha", "iron")]
    [InlineData("Computadoras de escritorio", "desktop")]
    [InlineData("Monitores", "monitor")]
    [InlineData("Impresoras láser", "printer")]
    [InlineData("Recepción", "inventory")]
    [InlineData("Microfono", "mic")]
    [InlineData("Camionetas", "pickup")]
    [InlineData("Aires acondicionados", "air-vent")]
    [InlineData("PC", "desktop")]
    public void SuggestsObjects(string name, string key) => Assert.Equal(key, CategoryIcons.Suggest(name));

    [Fact]
    public void SearchMatchesGroupsAndSynonymsWithoutAccents()
    {
        Assert.Contains(CategoryIcons.Search("vehiculos"), icon => icon.Key == "motorbike");
        Assert.Equal("screwdriver", Assert.Single(CategoryIcons.Search("desarmador")).Key);
        Assert.Empty(CategoryIcons.Search("<svg/>"));
    }
}
