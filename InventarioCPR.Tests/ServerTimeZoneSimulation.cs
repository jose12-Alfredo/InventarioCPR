using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace InventarioCPR.Tests;

/// <summary>
/// With <c>INVENTARIOCPR_TEST_SERVER_TZ=UTC</c> the whole test process behaves like the Linux container of Render: local time zone
/// UTC and invariant culture. Windows ignores the TZ variable, so the local zone is replaced in the runtime's cache. Without the
/// variable nothing changes. It never touches the machine's settings.
/// </summary>
internal static class ServerTimeZoneSimulation
{
    public const string Variable = "INVENTARIOCPR_TEST_SERVER_TZ";
    public static bool Active => Environment.GetEnvironmentVariable(Variable) == "UTC";

    [ModuleInitializer]
    internal static void Apply()
    {
        if (!Active) return;
        TimeZoneInfo.ClearCachedData();
        var cachedField = typeof(TimeZoneInfo).GetField("s_cachedData", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("No se pudo simular un servidor en UTC: el runtime cambió.");
        var cached = cachedField.GetValue(null)!;
        var local = cached.GetType().GetField("_localTimeZone", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("No se pudo simular un servidor en UTC: el runtime cambió.");
        local.SetValue(cached, TimeZoneInfo.Utc);
        // On Windows DateTime.Now reads its offset from a separate per-year cache filled from the operating system.
        var nowCache = cached.GetType().GetField("_oneYearLocalFromUtc", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("No se pudo simular un servidor en UTC: el runtime cambió.");
        var offsetAndRule = nowCache.FieldType.GetConstructor(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, [typeof(int), typeof(TimeSpan), typeof(TimeZoneInfo.AdjustmentRule)])
            ?? throw new InvalidOperationException("No se pudo simular un servidor en UTC: el runtime cambió.");
        nowCache.SetValue(cached, offsetAndRule.Invoke([DateTime.UtcNow.Year, TimeSpan.Zero, null]));
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    }
}

public sealed class ServerTimeZoneSimulationTests
{
    [Fact]
    public void SimulatedServerRunsInUtcWithTheInvariantCulture()
    {
        if (!ServerTimeZoneSimulation.Active) return;
        Assert.Equal(TimeSpan.Zero, TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow));
        Assert.Equal(DateTime.UtcNow.Hour, DateTime.Now.Hour);
        Assert.Equal(CultureInfo.InvariantCulture, CultureInfo.CurrentCulture);
    }
}
