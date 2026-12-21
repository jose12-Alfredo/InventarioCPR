using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class CustodyHistoryTests
{
    private static async Task<OperationResult> Move(AssignmentTests.Fixture f, CustodyAction action, Guid? worker, DateTimeOffset effective)
    {
        var command = f.Command(action, worker, await f.Service.SummaryAsync(f.Equipment)) with { EffectiveAtUtc = effective, ConditionInspectorId = null,
            DeliveryPhysicalCondition = null, DeliveryOperationalCondition = null, ReturnPhysicalCondition = null, ReturnOperationalCondition = null };
        return await f.Service.ExecuteAsync(command);
    }
    private static DateTimeOffset Yesterday(int hour, int minute) =>
        CustodyText.FromLocal(CustodyText.Local(DateTimeOffset.UtcNow).Date.AddDays(-1).AddHours(hour).AddMinutes(minute));

    [AssignmentLocalFact]
    public async Task TransferRecordedLaterClosesThePreviousPeriodAtItsEffectiveTime()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await Move(f, CustodyAction.Assign, f.A, Yesterday(9, 3));
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(10, 12)); // Recorded now, long after 10:12.
        var history = (await f.Service.CustodyHistoryAsync(f.Equipment, 10))!;
        Assert.Equal("Trabajador ficticio B", history.Current!.Worker);
        var previous = Assert.Single(history.Previous);
        Assert.Equal("Trabajador ficticio A", previous.Worker);
        Assert.Equal(Yesterday(10, 12), previous.ToUtc);
        Assert.Equal(previous.ToUtc, history.Current.Period.FromUtc);
        Assert.EndsWith(" a las 10:12", CustodyText.At(previous.ToUtc!.Value));
        Assert.Equal("1 h y 9 min", CustodyText.Duration(previous.FromUtc, previous.ToUtc.Value));
        Assert.Equal(Yesterday(10, 12), previous.Closed!.EffectiveAtUtc);
        Assert.True(previous.Closed.RecordedAtUtc > previous.ToUtc);
        Assert.Equal("Transferencia a Trabajador ficticio B", CustodyText.Closing(previous));
        Assert.Equal(previous.Closed, history.Current.Period.Opened);
    }

    [AssignmentLocalFact]
    public async Task ReturnedAndNeverAssignedAssetsAreToldApartAndRepeatedPeopleKeepTheirPeriods()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        var none = (await f.Service.CustodyHistoryAsync(f.Equipment, 10))!;
        Assert.True(none.Empty);
        Assert.Equal(0, (await f.Service.CustodyMovementsAsync(f.Equipment, 5)).Total);
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0));
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(9, 0));
        await Move(f, CustodyAction.Transfer, f.A, Yesterday(9, 30));
        await Move(f, CustodyAction.Return, null, Yesterday(11, 0));
        var history = (await f.Service.CustodyHistoryAsync(f.Equipment, 10))!;
        Assert.False(history.Empty);
        Assert.Null(history.Current);
        Assert.Equal(["Trabajador ficticio A", "Trabajador ficticio B", "Trabajador ficticio A"], history.Previous.Select(x => x.Worker));
        Assert.Equal(CustodyClosure.Return, history.Previous[0].Closure);
        Assert.Null(history.Previous[0].TransferredTo);
        Assert.NotNull(history.Previous[0].Closed);
        Assert.Equal("Devolución", CustodyText.Closing(history.Previous[0]));
        Assert.Null(await f.Service.CustodyHistoryAsync(Guid.NewGuid(), 10));
    }

    [AssignmentLocalFact]
    public async Task ClosedPeriodsKeepStoredNamesWhileTheCurrentCustodianShowsTodaysData()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0)); // No company yet.
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(9, 0));
        var company = await f.Company("Empresa posterior");
        var summary = (await f.Service.SummaryAsync(f.Equipment))!;
        await f.Service.ClassifyAsync(new(Guid.NewGuid(), f.Equipment, summary.Revision, null, company, summary.OwnerAreaId, "Corrección ficticia"));
        await using (var db = f.Db()) await db.StaffMembers.Where(x => x.Id == f.A || x.Id == f.B).ExecuteUpdateAsync(x => x.SetProperty(p => p.Name, p => p.Name + " renombrado"));
        var history = (await f.Service.CustodyHistoryAsync(f.Equipment, 10))!;
        Assert.Equal("Trabajador ficticio A", history.Previous[0].Worker);
        Assert.Null(history.Previous[0].UsingCompany); // Missing then, still missing: never filled in with today's company.
        Assert.Equal("Trabajador ficticio B renombrado", history.Current!.Worker);
        Assert.Equal("Empresa posterior", history.Current.UsingCompany);
        Assert.Null(history.Current.Period.UsingCompany);
        var movement = (await f.Service.CustodyMovementsAsync(f.Equipment, 1)).Items.Single();
        Assert.Equal("Corrección de los datos de empresa o área", CustodyText.Title(movement));
        Assert.Equal(["Empresa usuaria: antes sin registrar, ahora «Empresa posterior»."], CustodyText.Changes(movement));
        Assert.Null(CustodyText.Effective(movement));
    }

    [AssignmentLocalFact]
    public async Task LongHistoriesArriveInPagesWithTheirTotalNewestFirst()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await Move(f, CustodyAction.Assign, f.A, Yesterday(6, 0));
        for (var i = 1; i <= 13; i++) await Move(f, CustodyAction.Transfer, i % 2 == 1 ? f.B : f.A, Yesterday(6, i));
        var first = (await f.Service.CustodyHistoryAsync(f.Equipment, 10))!;
        Assert.Equal(13, first.PreviousTotal);
        Assert.Equal(10, first.Previous.Count);
        Assert.Equal(first.Previous.OrderByDescending(x => x.FromUtc).Select(x => x.Id), first.Previous.Select(x => x.Id));
        var all = (await f.Service.CustodyHistoryAsync(f.Equipment, 30))!;
        Assert.Equal(13, all.Previous.Count);
        Assert.Equal(first.Previous.Select(x => x.Id), all.Previous.Take(10).Select(x => x.Id));
        var movements = await f.Service.CustodyMovementsAsync(f.Equipment, 5);
        Assert.Equal((5, 14), (movements.Items.Count, movements.Total));
        Assert.StartsWith("Transferencia de Trabajador ficticio ", CustodyText.Title(movements.Items[0]));
    }

    private sealed class NoRead : InventarioCPR.Application.Security.IInventoryAccess
    {
        public Task<bool> CanReadAsync() => Task.FromResult(false);
        public Task<bool> CanWriteAsync() => Task.FromResult(false);
        public Task EnsureReadAsync() => throw new UnauthorizedAccessException();
        public Task EnsureWriteAsync() => throw new UnauthorizedAccessException();
    }

    [AssignmentLocalFact]
    public async Task HistoryRequiresReadPermissionOnTheServer()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        var denied = new AssignmentService(new PooledDbContextFactory<InventarioCPR.Infrastructure.Persistence.InventoryDbContext>(
            new DbContextOptionsBuilder<InventarioCPR.Infrastructure.Persistence.InventoryDbContext>().UseNpgsql(f.Connection).Options), new NoRead(), new ConfigurationBuilder().Build());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => denied.CustodyHistoryAsync(f.Equipment, 10));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => denied.CustodyMovementsAsync(f.Equipment, 10));
    }

    [Fact]
    public void DatesUseBolivianTimeWithAFixedFormat()
    {
        var at = new DateTimeOffset(2026, 12, 20, 2, 5, 0, TimeSpan.Zero);
        Assert.Equal("19/12/2026 a las 22:05", CustodyText.At(at));
        Assert.Equal("19/12/2026 22:05", CustodyText.Short(at));
        Assert.Equal(at, CustodyText.FromLocal(CustodyText.Local(at)));
        Assert.Equal(TimeSpan.Zero, CustodyText.FromLocal(new DateTime(2026, 12, 19, 10, 12, 0)).Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 14, 12, 0, TimeSpan.Zero), CustodyText.FromLocal(new DateTime(2026, 12, 19, 10, 12, 0)));
    }

    [Fact]
    public void PeriodDetailIncludesMinutesOmittedFromTheSummary()
    {
        var start = new DateTimeOffset(2026, 12, 17, 9, 3, 0, TimeSpan.FromHours(-4));
        var end = new DateTimeOffset(2026, 12, 19, 14, 12, 0, TimeSpan.Zero);
        Assert.Equal("2 días y 1 h", CustodyText.Duration(start, end));
        Assert.Equal("2 días, 1 h y 9 min", CustodyText.Duration(start, end, full: true));
    }

    [Theory]
    [InlineData(0, 40, "Menos de 1 min")]
    [InlineData(0, 60, "1 min")]
    [InlineData(1, 60, "1 día y 1 min")]
    [InlineData(2, 3 * 3600 + 300, "2 días y 3 h")]
    [InlineData(16, 0, "16 días")]
    public void DurationsAreShortAndMatchTheMinutesOnScreen(int days, int seconds, string expected)
    {
        var from = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(expected, CustodyText.Duration(from, from.AddDays(days).AddSeconds(seconds)));
        // 09:00:50 to 09:01:10 reads «09:00 – 09:01», so it is one minute.
        Assert.Equal("1 min", CustodyText.Duration(from.AddSeconds(50), from.AddSeconds(70)));
    }

    [Fact]
    public void MovementsAreExplainedEvenWhenTheirStoredValuesAreIncomplete()
    {
        CustodyMovement M(string action, string? from, string? to, string? before = null, string after = "{}") =>
            new(Guid.NewGuid(), action, "ficticio", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, from, to, before, after);
        Assert.Equal("Transferencia de María a Ana", CustodyText.Title(M("Transfer", "María", "Ana")));
        Assert.Equal("Devolución de María", CustodyText.Title(M("Return", "María", null)));
        Assert.Equal("Cambio en la asignación de María", CustodyText.Title(M("Transfer", "María", "María")));
        Assert.Empty(CustodyText.Changes(M("Transfer", "María", "Ana", null, "no es JSON")));
        Assert.Empty(CustodyText.Changes(M("Classification", null, null, null, "[]")));
        Assert.Equal(["Ubicación: antes «Sede · Piso 1», ahora «Sede · Piso 2»."], CustodyText.Changes(M("Location", null, null,
            """{"Observation":{"Location":"Piso 1","Site":"Sede"}}""", """{"Location":"Piso 2","Site":"Sede"}""")));
        Assert.Equal("MÁ", CustodyText.Initials("María de los Ángeles Pérez"));
        Assert.Equal("A", CustodyText.Initials("ana"));
        Assert.Equal("?", CustodyText.Initials("—"));
    }
}
