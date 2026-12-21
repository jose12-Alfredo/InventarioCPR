using System.Reflection;
using System.Xml;
using InventarioCPR.Components.Assignments;
using InventarioCPR.Components.Categories;
using InventarioCPR.Components.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class DialogRenderCompatibilityTests
{
    // Inspect the compiled Razor output, not its source text. Unsupported event
    // modifiers can silently become literal attributes that fail in strict DOMs.
#pragma warning disable BL0006
    [Theory]
    [InlineData(typeof(Categories))]
    [InlineData(typeof(ContextDirectoryEditor))]
    [InlineData(typeof(CategoryPicker))]
    [InlineData(typeof(PeopleDirectory))]
    public void InitialRenderContainsOnlyValidDomAttributeNames(Type componentType)
    {
        var component = (ComponentBase)Activator.CreateInstance(componentType)!;
        using var builder = new RenderTreeBuilder();
        componentType.GetMethod("BuildRenderTree", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(component, [builder]);
        var frames = builder.GetFrames();
        var invalid = new List<string>();
        for (var i = 0; i < frames.Count; i++)
        {
            var frame = frames.Array[i];
            if (frame.FrameType != RenderTreeFrameType.Attribute) continue;
            try { XmlConvert.VerifyName(frame.AttributeName); }
            catch (XmlException) { invalid.Add(frame.AttributeName); }
        }
        Assert.Empty(invalid);
    }
#pragma warning restore BL0006
}
