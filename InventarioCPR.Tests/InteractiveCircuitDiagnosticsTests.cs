using System.Text.Json;
using InventarioCPR.Infrastructure.Diagnostics;
using Microsoft.Extensions.Logging;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class InteractiveCircuitDiagnosticsTests
{
    [Fact]
    public void CircuitFailuresAreVisibleOnlyToTheirOwnerAndExcludeExceptionMessages()
    {
        using var diagnostics = new InteractiveCircuitDiagnostics();
        diagnostics.Register("circuit-a", "user-a");
        diagnostics.Register("circuit-b", "user-b");
        var logger = diagnostics.CreateLogger("Microsoft.AspNetCore.Components.Server.Circuits.CircuitHost");
        var error = new InvalidOperationException("private-password-and-form-value");
        logger.Log(LogLevel.Error, new EventId(111), new Dictionary<string, object?> { ["CircuitId"] = "circuit-a" },
            error, (_, _) => "private formatted message");

        var recorded = Assert.Single(diagnostics.ForUser("user-a"));
        Assert.Contains(typeof(InvalidOperationException).FullName!, recorded.ExceptionTypes);
        Assert.Empty(diagnostics.ForUser("user-b"));
        Assert.Empty(diagnostics.ForUser("unknown"));
        Assert.DoesNotContain("private", JsonSerializer.Serialize(recorded));
    }

    [Fact]
    public void CircuitScopeWorksAndRetainsOnlyBoundedRecentFailures()
    {
        using var diagnostics = new InteractiveCircuitDiagnostics();
        diagnostics.Register("circuit-a", "user-a");
        var logger = diagnostics.CreateLogger("Microsoft.AspNetCore.Components.Server.Circuits.CircuitHost");
        using (logger.BeginScope(new Dictionary<string, object?> { ["CircuitId"] = "circuit-a" }))
            for (var i = 0; i < 12; i++) logger.LogError(new EventId(i), new InvalidOperationException(), "Ignored message");
        var failures = diagnostics.ForUser("user-a");
        Assert.Equal(5, failures.Count);
        Assert.Equal(new[] { 11, 10, 9, 8, 7 }, failures.Select(f => f.EventId));
    }

    [Fact]
    public void StartupFailureBeforeCircuitRegistrationUsesAuthenticatedRequestScope()
    {
        using var diagnostics = new InteractiveCircuitDiagnostics();
        var logger = diagnostics.CreateLogger("Microsoft.AspNetCore.Components.Server.Circuits.CircuitFactory");
        using (logger.BeginScope(new Dictionary<string, object?> { ["DiagnosticUserId"] = "user-a" }))
            logger.LogError(new InvalidOperationException("private details"), "Ignored");
        Assert.Single(diagnostics.ForUser("user-a"));
        Assert.Empty(diagnostics.ForUser("user-b"));
    }

    [Fact]
    public void ConcurrentRegistrationsRespectTheGlobalCircuitLimit()
    {
        using var diagnostics = new InteractiveCircuitDiagnostics();
        var logger = diagnostics.CreateLogger("Microsoft.AspNetCore.Components.Server.Circuits.CircuitHost");
        Parallel.For(0, 512, i =>
        {
            diagnostics.Register("circuit-" + i, "user-" + i);
            logger.Log(LogLevel.Error, new EventId(1),
                new Dictionary<string, object?> { ["CircuitId"] = "circuit-" + i },
                new InvalidOperationException(), (_, _) => "Ignored");
        });
        Assert.Equal(128, Enumerable.Range(0, 512).Sum(i => diagnostics.ForUser("user-" + i).Count));
    }

    [Fact]
    public void UnrelatedOrUnownedLogsAreNotExposed()
    {
        using var diagnostics = new InteractiveCircuitDiagnostics();
        diagnostics.Register("known", "user");
        var state = new Dictionary<string, object?> { ["CircuitId"] = "known" };
        diagnostics.CreateLogger("Business.Database").Log(LogLevel.Error, new EventId(1), state,
            new InvalidOperationException(), (_, _) => "Ignored");
        diagnostics.CreateLogger("Microsoft.AspNetCore.Components.Server.Circuits.CircuitHost").LogError(
            new InvalidOperationException(), "Failure without known circuit");
        Assert.Empty(diagnostics.ForUser("user"));
    }
}
