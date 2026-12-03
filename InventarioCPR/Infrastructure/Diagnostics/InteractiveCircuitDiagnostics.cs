using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace InventarioCPR.Infrastructure.Diagnostics;

// Bounded, short-lived diagnostic metadata. No exception messages, form values,
// connection strings, cookies, or serialized circuit state are retained.
public sealed class InteractiveCircuitDiagnostics : ILoggerProvider, ISupportExternalScope
{
    private sealed record Owner(string UserId, DateTimeOffset OpenedAt);
    public sealed record Failure(DateTimeOffset AtUtc, string Category, int EventId,
        IReadOnlyList<string> ExceptionTypes, IReadOnlyList<string> StackTraces);
    private readonly ConcurrentDictionary<string, Owner> owners = new();
    private readonly ConcurrentDictionary<string, ConcurrentQueue<Failure>> failures = new();
    private readonly object gate = new();
    private IExternalScopeProvider scopes = new LoggerExternalScopeProvider();
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(15);

    internal void Register(string circuitId, string userId)
    {
        lock (gate)
        {
            Prune();
            if (owners.Count < 128 || owners.ContainsKey(circuitId)) owners[circuitId] = new(userId, DateTimeOffset.UtcNow);
        }
    }

    public IReadOnlyList<Failure> ForUser(string userId)
    {
        lock (gate)
        {
            Prune();
            var ids = owners.Where(p => p.Value.UserId == userId).Select(p => p.Key);
            return ids.SelectMany(id => failures.TryGetValue(id, out var queue) ? queue.ToArray() : [])
                .OrderByDescending(f => f.AtUtc).Take(10).ToArray();
        }
    }

    private void Prune()
    {
        var cutoff = DateTimeOffset.UtcNow - Retention;
        foreach (var pair in owners.Where(p => p.Value.OpenedAt < cutoff))
        {
            owners.TryRemove(pair.Key, out _);
            failures.TryRemove(pair.Key, out _);
        }
    }

    private void Capture<TState>(string category, LogLevel level, EventId eventId, TState state, Exception? exception)
    {
        if (level < LogLevel.Error || exception is null ||
            !(category.StartsWith("Microsoft.AspNetCore.Components.", StringComparison.Ordinal) ||
              category.StartsWith("Microsoft.AspNetCore.SignalR.", StringComparison.Ordinal) ||
              category.StartsWith("Microsoft.AspNetCore.Http.Connections.", StringComparison.Ordinal))) return;
        string? circuitId = null;
        string? requestUserId = null;
        void Find(object? value)
        {
            if (value is IEnumerable<KeyValuePair<string, object?>> properties)
                foreach (var property in properties)
                {
                    if (property.Key == "CircuitId") circuitId = property.Value?.ToString();
                    if (property.Key == "DiagnosticUserId") requestUserId = property.Value?.ToString();
                }
        }
        scopes.ForEachScope((scope, _) => Find(scope), 0);
        Find(state);
        lock (gate)
        {
            Prune();
            if ((circuitId is null || !owners.ContainsKey(circuitId)) && requestUserId is not null)
            {
                circuitId = "request:" + requestUserId;
                Register(circuitId, requestUserId);
            }
            if (circuitId is null || !owners.ContainsKey(circuitId)) return;
            var types = new List<string>();
            var traces = new List<string>();
            for (var current = exception; current is not null && types.Count < 4; current = current.InnerException)
            {
                types.Add(current.GetType().FullName ?? current.GetType().Name);
                var trace = current.StackTrace ?? "";
                traces.Add(trace[..Math.Min(trace.Length, 6000)]);
            }
            var queue = failures.GetOrAdd(circuitId, _ => new());
            queue.Enqueue(new(DateTimeOffset.UtcNow, category, eventId.Id, types, traces));
            while (queue.Count > 5) queue.TryDequeue(out _);
        }
    }

    public ILogger CreateLogger(string categoryName) => new CircuitLogger(this, categoryName);
    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => scopes = scopeProvider;
    public void Dispose() { lock (gate) { owners.Clear(); failures.Clear(); } }

    private sealed class CircuitLogger(InteractiveCircuitDiagnostics owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => owner.scopes.Push(state);
        public bool IsEnabled(LogLevel level) => level >= LogLevel.Error;
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => owner.Capture(category, level, eventId, state, exception);
    }
}

public sealed class DiagnosticCircuitHandler(AuthenticationStateProvider authentication,
    InteractiveCircuitDiagnostics diagnostics) : CircuitHandler
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        var user = (await authentication.GetAuthenticationStateAsync()).User;
        if (user.Identity?.IsAuthenticated == true && user.FindFirstValue(ClaimTypes.NameIdentifier) is { } id)
            diagnostics.Register(circuit.Id, id);
    }
}
