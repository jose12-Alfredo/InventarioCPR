using Xunit;

namespace InventarioCPR.Tests;

public sealed class UnsavedChangesTests
{
    private static readonly string App = Path.Combine(Source.Root, "InventarioCPR", "Components");

    [Fact]
    public void EveryFormWarnsThroughTheSharedComponent()
    {
        // NavigationLock alone never hears about links or «atrás»: using it directly loses what was typed.
        var direct = Directory.GetFiles(App, "*.razor", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("<NavigationLock", StringComparison.Ordinal))
            .Select(Path.GetFileName);
        Assert.Equal(["UnsavedChanges.razor"], direct);
    }

    [Fact]
    public void TheWarningIsReadyBeforeBlazorTakesOverLinks()
    {
        var app = File.ReadAllText(Path.Combine(App, "App.razor"));
        var warning = app.IndexOf("js/unsaved-changes.js", StringComparison.Ordinal);
        Assert.InRange(warning, 0, app.IndexOf("_framework/blazor.web.js", StringComparison.Ordinal));
    }
}
