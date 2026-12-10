using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using InventarioCPR.Infrastructure.Security.DataProtection;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class EnvironmentSeparationTests
{
    private static readonly Guid Id = Guid.NewGuid();
    private static IConfiguration Settings(params (string Key, string? Value)[] values) => new ConfigurationBuilder()
        .AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
    private static (string, string?)[] Production(string host = "ep-otro-proyecto.neon.tech") =>
    [
        ("Operation:Environment", "Produccion"), ("Operation:DatabaseId", Id.ToString()), ("Cloudinary:AssetFolder", "inventariocpr-real"),
        ("ConnectionStrings:Database", $"Host={host};Database=neondb;Username=u;Password=ficticia")
    ];
    private static string Refused(Action action) => Assert.Throws<InvalidOperationException>(action).Message;

    [Fact]
    public void ProductionMustBeDeclaredCompletelyAndNeverReachesTheTestProject()
    {
        Assert.Contains("ep-otro-proyecto", NeonConnection.Runtime(Settings(Production()), false));
        Assert.Contains("base de pruebas", Refused(() => NeonConnection.Runtime(Settings(Production("ep-raspy-dream-b476uukh-pooler.c-6.us-east-2.aws.neon.tech")), false)));
        // The key ring has its own connection setting and follows the same rule.
        Assert.Contains("base de pruebas", Refused(() => ProtectionConfiguration.Connection(Settings([.. Production(), ("ConnectionStrings:DataProtection", "Host=ep-raspy-dream-b476uukh.neon.tech;Database=neondb;Username=u")]), false)));
        Assert.Contains("DatabaseId", Refused(() => NeonConnection.Runtime(Settings(Production()).With("Operation:DatabaseId", null), false)));
        Assert.Contains("desarrollo", Refused(() => DatabaseEnvironment.Read(Settings(Production()), true)));
        Assert.Contains("reservadas", Refused(() => DatabaseEnvironment.Read(Settings([.. Production(), ("NeonDevelopmentApp:BranchConfirmed", "test-migracion-inicial")]), false)));
        Assert.Contains("solo admite", Refused(() => DatabaseEnvironment.Read(Settings(("Operation:Environment", "produccion")), false)));
    }

    [Theory]
    [InlineData(null)] [InlineData(" ")] [InlineData("inventariocpr-pruebas")] [InlineData("inventariocpr-pruebas/fotos")] [InlineData("Test")]
    public void ProductionPhotosNeedTheirOwnFolder(string? folder)
        => Assert.Contains("AssetFolder", Refused(() => DatabaseEnvironment.Read(Settings(Production()).With("Cloudinary:AssetFolder", folder), false)));

    [Fact]
    public void TestsKeepTheirFolderAndAcceptTheEarlierSettingName()
    {
        Assert.Equal("inventariocpr-pruebas", DatabaseEnvironment.PhotoFolder(Settings()));
        Assert.Equal("inventariocpr-pruebas/telefono", DatabaseEnvironment.PhotoFolder(Settings(("Cloudinary:TestAssetFolder", "inventariocpr-pruebas/telefono"))));
        Assert.Equal("inventariocpr-real", DatabaseEnvironment.PhotoFolder(Settings(Production())));
        Assert.False(DatabaseEnvironment.Read(Settings(), false).IsProduction); // The version published today declares nothing.
    }

    [CategoryLocalFact]
    public async Task TheDatabaseDecidesWhetherItMayBeOpened()
    {
        var testing = DatabaseEnvironment.Read(Settings(), true); var production = DatabaseEnvironment.Read(Settings(Production()), false);
        await using var old = await DynamicCategoryTests.Fixture.Create(false);
        await testing.VerifyAsync(old.Connection); // Test databases from before identities existed.
        await Assert.ThrowsAsync<InvalidOperationException>(() => production.VerifyAsync(old.Connection));
        await using var f = await DynamicCategoryTests.Fixture.Create();
        await testing.VerifyAsync(f.Connection); await Assert.ThrowsAsync<InvalidOperationException>(() => production.VerifyAsync(f.Connection));
        using var db = f.Db(); db.DatabaseIdentities.Add(new() { DatabaseId = Id, Environment = DatabaseIdentity.Production, CreatedAtUtc = DateTimeOffset.UtcNow }); await db.SaveChangesAsync();
        // Same server, same kind of name, same account: only the content identifies it as real.
        await production.VerifyAsync(f.Connection);
        Assert.Contains("información real", (await Assert.ThrowsAsync<InvalidOperationException>(() => testing.VerifyAsync(f.Connection))).Message);
        Assert.Contains("información real", Refused(() => DatabaseEnvironment.RequireTesting(f.Connection)));
        Assert.Contains("DatabaseId", (await Assert.ThrowsAsync<InvalidOperationException>(() => (production with { DatabaseId = Guid.NewGuid() }).VerifyAsync(f.Connection))).Message);
    }

    [Theory]
    [InlineData("Host=ep-real.neon.tech;Database=postgres;Username=u")]
    [InlineData("Host=127.0.0.1,ep-real.neon.tech;Database=postgres;Username=u")]
    [InlineData("Host=127.0.0.1;Database=inventariocpr;Username=u")]
    [InlineData("")]
    public void LocalTestsRefuseOtherDestinationsBeforeConnecting(string connection) => Refused(() => TestDatabase.CheckLocal(connection));

    [Theory]
    [InlineData("Host=ep-real.c-6.us-east-2.aws.neon.tech;Database=neondb;Username=u;SSL Mode=VerifyFull")]
    [InlineData("Host=ep-raspy-dream-b476uukh.c-6.us-east-2.aws.neon.tech.example.com;Database=neondb;Username=u;SSL Mode=VerifyFull")]
    [InlineData("Host=ep-raspy-dream-b476uukh.c-6.us-east-2.aws.neon.tech;Database=neondb;Username=u;SSL Mode=Require")]
    [InlineData("Host=ep-raspy-dream-b476uukh.c-6.us-east-2.aws.neon.tech;Database=otra;Username=u;SSL Mode=VerifyFull")]
    public void RemoteTestsRefuseAnyAddressOtherThanTheFictitiousBranch(string connection) => Refused(() => TestDatabase.CheckRemote(connection));

    [Fact]
    public void NoTestChoosesADatabaseOutsideTheSharedGuard()
    {
        var offenders = Directory.GetFiles(Path.Combine(Source.Root, "InventarioCPR.Tests"), "*.cs")
            .Where(x => Path.GetFileName(x) is not ("TestDatabase.cs" or "EnvironmentSeparationTests.cs"))
            .Where(x => Regex.IsMatch(File.ReadAllText(x), @"AddUserSecrets|AddEnvironmentVariables|GetConnectionString\(|NeonConnection\.(Direct|DevelopmentApp)|ConnectionStringBuilder\(\s*Environment|neon\.tech"))
            .Select(Path.GetFileName);
        Assert.Empty(offenders);
    }
}

file static class SettingsExtensions
{
    public static IConfiguration With(this IConfiguration settings, string key, string? value)
        => new ConfigurationBuilder().AddInMemoryCollection(settings.AsEnumerable().Where(x => x.Key != key).Append(new(key, value))).Build();
}
