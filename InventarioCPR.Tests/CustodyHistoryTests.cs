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
    public async Task WorkerHistorySeparatesRepeatedPeriodsAndNamesakesEvenAfterReturn()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        Assert.Null(await f.Service.WorkerHistoryAsync(Guid.NewGuid(), 5, 5));
        var empty = (await f.Service.WorkerHistoryAsync(f.A, 5, 5))!;
        Assert.Empty(empty.Current);
        Assert.Empty(empty.Previous);
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0));
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(9, 0));
        await Move(f, CustodyAction.Transfer, f.A, Yesterday(10, 0));
        await using (var db = f.Db())
            await db.StaffMembers.Where(x => x.Id == f.A || x.Id == f.B).ExecuteUpdateAsync(x => x.SetProperty(p => p.Name, "Homónimo"));
        var active = (await f.Service.WorkerHistoryAsync(f.A, 1, 1))!;
        Assert.Equal(f.Equipment, Assert.Single(active.Current).EquipmentId);
        Assert.Equal(empty.Name, Assert.Single(active.Previous).Period.Worker);
        Assert.Equal(1, active.PreviousTotal);
        await Move(f, CustodyAction.Return, null, Yesterday(11, 0));
        var first = (await f.Service.WorkerHistoryAsync(f.A, 1, 1))!;
        Assert.Empty(first.Current);
        Assert.Equal(2, first.PreviousTotal);
        Assert.Equal(CustodyClosure.Return, Assert.Single(first.Previous).Period.Closure);
        var all = (await f.Service.WorkerHistoryAsync(f.A, 1, 10))!;
        Assert.Equal(new[] { Yesterday(10, 0), Yesterday(8, 0) }, all.Previous.Select(x => x.Period.FromUtc));
        Assert.Equal(CustodyClosure.Transfer, all.Previous[1].Period.Closure);
    }

    [AssignmentLocalFact]
    public async Task WorkerHistoryExplainsEachPeriodWithItsOwnRecords()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0));
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(9, 0));
        await Move(f, CustodyAction.Transfer, f.A, Yesterday(10, 0));
        var a = (await f.Service.WorkerHistoryAsync(f.A, 5, 5))!;
        var closed = Assert.Single(a.Previous);
        Assert.Null(closed.Now);
        Assert.Equal("Transferencia a Trabajador ficticio B", CustodyText.Closing(closed.Period));
        Assert.Equal(Yesterday(9, 0), closed.Period.Closed!.EffectiveAtUtc);
        Assert.True(closed.Period.Closed.RecordedAtUtc > closed.Period.ToUtc); // Recorded today: never shown as the effective time.
        Assert.Equal("Operación ficticia", closed.Period.Closed.Note);
        Assert.NotEqual(closed.Period.Opened, closed.Period.Closed);
        var held = Assert.Single(a.Current).Period;
        Assert.Null(held.Closed);
        // Both views tell the same about the same period.
        var asset = (await f.Service.CustodyHistoryAsync(f.Equipment, 10))!;
        Assert.Equal(asset.Current!.Period, held);
        Assert.Equal(asset.Previous.Single(x => x.Id == closed.Period.Id), closed.Period);
    }

    [AssignmentLocalFact]
    public async Task WorkerHistoryKeepsStoredDataBesideTodaysAndIncludesInactivePeople()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0)); // No company yet.
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(9, 0));
        await Move(f, CustodyAction.Transfer, f.A, Yesterday(10, 0));
        var company = await f.Company("Empresa posterior");
        var summary = (await f.Service.SummaryAsync(f.Equipment))!;
        await f.Service.ClassifyAsync(new(Guid.NewGuid(), f.Equipment, summary.Revision, null, company, summary.OwnerAreaId, "Corrección ficticia"));
        await using (var db = f.Db())
            await db.StaffMembers.Where(x => x.Id == f.A).ExecuteUpdateAsync(x => x.SetProperty(p => p.Name, "Nombre nuevo").SetProperty(p => p.AreaId, f.AreaB)
                .SetProperty(p => p.IsActive, false).SetProperty(p => p.CanReceiveEquipment, false));
        var history = (await f.Service.WorkerHistoryAsync(f.A, 5, 5))!;
        Assert.False(history.IsActive);
        Assert.False(history.CanReceive);
        Assert.Equal(("Nombre nuevo", "Área ficticia B"), (history.Name, history.Area));
        var held = Assert.Single(history.Current);
        Assert.Equal(("Empresa posterior", "Área ficticia B"), (held.Now!.UsingCompany, held.Now.Area));
        Assert.Null(held.Period.UsingCompany);
        Assert.Equal(("Trabajador ficticio A", "Área ficticia A"), (held.Period.Worker, held.Period.Area));
        var closed = Assert.Single(history.Previous).Period;
        Assert.Null(closed.UsingCompany); // Missing then, still missing.
        Assert.Equal(("Trabajador ficticio A", "Área ficticia A"), (closed.Worker, closed.Area));
    }

    [Theory]
    [InlineData("juan perez", true)]
    [InlineData("PÉREZ  Juan", true)]
    [InlineData("contab p-014", true)]
    [InlineData(" ", true)]
    [InlineData(null, true)]
    [InlineData("juan soto", false)]
    [InlineData("sin código", false)]
    public void DirectorySearchIgnoresAccentsCapitalsAndOrder(string? search, bool found) =>
        Assert.Equal(found, DirectorySearch.Matches(search, "Juan Pérez", "Contabilidad", "P-014"));

    [AssignmentLocalFact]
    public async Task PeopleShowsWhatEachOneHasNowAndWhoIsStillPending()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        Guid twin1 = Guid.NewGuid(), twin2 = Guid.NewGuid(), known = Guid.NewGuid();
        await using (var db = f.Db())
        {
            db.StaffMembers.AddRange(new StaffMember { Id = twin1, Name = "Juan Pérez" }, new StaffMember { Id = twin2, Name = "JUAN PEREZ" },
                new StaffMember { Id = known, Name = "Juan Pérez", PersonnelCode = "P-014" });
            await db.SaveChangesAsync();
        }
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0));
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(9, 0));
        await using (var db = f.Db())
            await db.StaffMembers.Where(x => x.Id == f.B).ExecuteUpdateAsync(x => x.SetProperty(p => p.IsActive, false));

        var all = await f.Service.PeopleAsync(null, PeopleFilter.All, 50);
        Assert.Equal((5, 5, 1, 1), (all.Total, all.All, all.WithAssets, all.InactiveWithAssets));
        Assert.Equal(0, all.Rows.Single(x => x.Id == f.A).Assets); // Only what they have now.
        Assert.Equal((1, false), (all.Rows.Single(x => x.Id == f.B).Assets, all.Rows.Single(x => x.Id == f.B).IsActive));
        Assert.Equal(f.B, Assert.Single((await f.Service.PeopleAsync(null, PeopleFilter.InactiveWithAssets, 50)).Rows).Id);

        // Namesakes stay separate; the identifier is only needed when nothing else tells them apart.
        var twins = await f.Service.PeopleAsync("perez juan", PeopleFilter.All, 50);
        Assert.Equal(new[] { twin1, twin2 }.Order(), twins.Rows.Where(x => x.Ambiguous).Select(x => x.Id).Order());
        Assert.False(twins.Rows.Single(x => x.Id == known).Ambiguous);
        Assert.False((await f.Service.WorkerHistoryAsync(known, 5, 5))!.Ambiguous);

        // The counts belong to the search, not to the filter; the page is limited but the total is not.
        var filtered = await f.Service.PeopleAsync("perez", PeopleFilter.WithAssets, 50);
        Assert.Equal((0, 3), (filtered.Total, filtered.All));
        var first = await f.Service.PeopleAsync(null, PeopleFilter.All, 2);
        Assert.Equal((2, 5), (first.Rows.Count, first.Total));

        // The selectors of an assignment search the same way, and the texts for missing data never match.
        Assert.Equal(3, (await f.Service.OptionsAsync(DirectoryKind.Worker, true, "perez")).Count);
        Assert.Empty(await f.Service.OptionsAsync(DirectoryKind.Worker, true, "no registrada"));
    }

    [AssignmentLocalFact]
    public async Task ChangingTheKindOfAssignmentIsNotShownAsHandingTheAssetOver()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await Move(f, CustodyAction.Assign, f.A, Yesterday(8, 0));
        var office = f.Command(CustodyAction.Transfer, f.A, await f.Service.SummaryAsync(f.Equipment)) with { EffectiveAtUtc = Yesterday(9, 0), Kind = CustodyKind.SharedOffice, SharedLocationId = f.Office };
        await f.Service.ExecuteAsync(office);
        await Move(f, CustodyAction.Transfer, f.B, Yesterday(10, 0));
        var periods = (await f.Service.WorkerHistoryAsync(f.A, 5, 5))!.Previous.Select(x => x.Period).ToArray();
        Assert.Equal(new[] { false, true }, periods.Select(x => x.SamePerson));
        Assert.Equal("Transferencia a Trabajador ficticio B", CustodyText.Closing(periods[0]));
        Assert.Equal("Transferencia a otra persona llamada Trabajador ficticio A", CustodyText.Closing(periods[0] with { TransferredTo = "Trabajador ficticio A" }));
        Assert.Equal("Cambio en la asignación, con la misma persona", CustodyText.Closing(periods[1]));
    }

    [AssignmentLocalFact]
    public async Task HistoryRequiresReadPermissionOnTheServer()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        var denied = new AssignmentService(new PooledDbContextFactory<InventarioCPR.Infrastructure.Persistence.InventoryDbContext>(
            new DbContextOptionsBuilder<InventarioCPR.Infrastructure.Persistence.InventoryDbContext>().UseNpgsql(f.Connection).Options), new NoRead(), new ConfigurationBuilder().Build());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => denied.CustodyHistoryAsync(f.Equipment, 10));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => denied.CustodyMovementsAsync(f.Equipment, 10));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => denied.WorkerHistoryAsync(f.A, 10, 10));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => denied.PeopleAsync(null, PeopleFilter.All, 10));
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
