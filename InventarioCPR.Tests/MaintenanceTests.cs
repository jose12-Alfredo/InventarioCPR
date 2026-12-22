using System.Security.Claims;
using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Application.Maintenance;
using InventarioCPR.Application.Photos;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using SkiaSharp;
using Xunit;

namespace InventarioCPR.Tests;

/// <summary>Pure rules: dates, money, states and exports. No database.</summary>
public sealed class MaintenanceScheduleTests
{
    [Fact]
    public void CalendarDatesFollowBoliviaWhateverTheServerZoneOrCulture()
    {
        // 23:59 in Bolivia is already the next day in UTC: the module must keep the Bolivian date.
        Assert.Equal(new DateOnly(2026, 12, 18), MaintenanceSchedule.Today(new DateTimeOffset(2026, 12, 19, 3, 59, 59, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 12, 19), MaintenanceSchedule.Today(new DateTimeOffset(2026, 12, 19, 4, 0, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2027, 1, 1), MaintenanceSchedule.Today(new DateTimeOffset(2027, 1, 1, 4, 0, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 12, 31), MaintenanceSchedule.Today(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero)));
        var (start, end) = MaintenanceSchedule.DayBounds(new DateOnly(2026, 12, 18));
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 4, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 4, 0, 0, TimeSpan.Zero), end);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 3, 59, 59, TimeSpan.Zero), MaintenanceSchedule.InspectionInstant(new DateOnly(2026, 12, 18), new DateTimeOffset(2027, 1, 5, 12, 0, 0, TimeSpan.Zero)));
        Assert.Equal("19/12/2026 00:30", MaintenanceSchedule.FormatInstant(new DateTimeOffset(2026, 12, 19, 4, 30, 0, TimeSpan.Zero)));
        // Fixed «/» separator and DD/MM/AAAA order even when the culture uses another separator or order.
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "de-DE", "en-US", "nl-NL", "fi-FI", "" })
            {
                System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
                Assert.Equal("05/06/2027", MaintenanceSchedule.Format(new DateOnly(2027, 6, 5)));
                Assert.Equal("05/06/2027", InventarioCPR.Components.Maintenance.MaintenanceUi.Date(new DateOnly(2027, 6, 5)));
                Assert.Equal("sábado 5 de junio de 2027", InventarioCPR.Components.Maintenance.MaintenanceUi.LongDate(new DateOnly(2027, 6, 5)));
            }
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = previous; }
    }
    [Theory]
    [InlineData("2026-01-31", 1, "2026-02-28")] // end of month falls back to the last day
    [InlineData("2028-01-31", 1, "2028-02-29")] // leap year
    [InlineData("2028-02-29", 12, "2029-02-28")] // leap day one year later
    [InlineData("2026-12-15", 1, "2027-01-15")] // December → January
    [InlineData("2026-08-31", 6, "2027-02-28")]
    [InlineData("2026-03-31", 3, "2026-06-30")]
    public void MonthIntervalsKeepTheDayOrUseTheLastDayOfTheMonth(string from, int months, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), MaintenanceSchedule.Next(DateOnly.Parse(from), months, MaintenanceIntervalUnit.Months));

    [Fact]
    public void DayIntervalsCrossYearsAndLeapDays()
    {
        Assert.Equal(new DateOnly(2027, 1, 10), MaintenanceSchedule.Next(new DateOnly(2026, 12, 31), 10, MaintenanceIntervalUnit.Days));
        Assert.Equal(new DateOnly(2028, 3, 1), MaintenanceSchedule.Next(new DateOnly(2028, 2, 28), 2, MaintenanceIntervalUnit.Days));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaintenanceSchedule.Next(new DateOnly(2026, 1, 1), 0, MaintenanceIntervalUnit.Days));
    }

    [Fact]
    public void BasisChoosesOriginalScheduledOrExecutionDate()
    {
        var done = new MaintenanceRecord { OriginalScheduledDate = new DateOnly(2026, 3, 10), ScheduledDate = new DateOnly(2026, 3, 20), CompletedDate = new DateOnly(2026, 4, 2) };
        Assert.Equal(new DateOnly(2026, 6, 10), MaintenanceSchedule.Next(done, 3, MaintenanceIntervalUnit.Months, MaintenanceScheduleBasis.ScheduledDate));
        Assert.Equal(new DateOnly(2026, 7, 2), MaintenanceSchedule.Next(done, 3, MaintenanceIntervalUnit.Months, MaintenanceScheduleBasis.ExecutionDate));
    }

    [Fact]
    public void MonthNavigationCrossesYearsInBothDirections()
    {
        Assert.Equal((2027, 1), MaintenanceSchedule.Shift(2026, 12, 1));
        Assert.Equal((2025, 12), MaintenanceSchedule.Shift(2026, 1, -1));
        Assert.Equal((new DateOnly(2028, 2, 1), new DateOnly(2028, 2, 29)), MaintenanceSchedule.Month(2028, 2));
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), MaintenanceSchedule.Month(2026, 12));
    }

    [Fact]
    public void OverdueIsDerivedOnlyFromPendingWorkAndInProgressOnlyWarns()
    {
        var today = new DateOnly(2026, 12, 18);
        Assert.True(MaintenanceSchedule.IsOverdue(MaintenanceStatus.Pending, today.AddDays(-1), today));
        Assert.False(MaintenanceSchedule.IsOverdue(MaintenanceStatus.Pending, today, today));
        Assert.False(MaintenanceSchedule.IsOverdue(MaintenanceStatus.InProgress, today.AddDays(-5), today));
        Assert.True(MaintenanceSchedule.IsLate(MaintenanceStatus.InProgress, today.AddDays(-5), today));
        Assert.True(MaintenanceSchedule.IsLate(MaintenanceType.Preventive, MaintenanceStatus.InProgress, today.AddDays(-5), today));
        Assert.False(MaintenanceSchedule.IsLate(MaintenanceType.Corrective, MaintenanceStatus.InProgress, today.AddDays(-5), today));
        Assert.False(MaintenanceSchedule.IsOverdue(MaintenanceStatus.Completed, today.AddDays(-5), today));
    }

    [Fact]
    public void BoliviaTodayChangesAtLocalMidnight()
    {
        Assert.Equal(new DateOnly(2026, 12, 31), MaintenanceSchedule.Today(new DateTimeOffset(2027, 1, 1, 3, 59, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2027, 1, 1), MaintenanceSchedule.Today(new DateTimeOffset(2027, 1, 1, 4, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void TransitionsComplianceAndMoney()
    {
        Assert.True(MaintenanceSchedule.CanMove(MaintenanceStatus.Pending, MaintenanceStatus.InProgress));
        Assert.True(MaintenanceSchedule.CanMove(MaintenanceStatus.InProgress, MaintenanceStatus.Completed));
        Assert.False(MaintenanceSchedule.CanMove(MaintenanceStatus.Completed, MaintenanceStatus.InProgress));
        Assert.False(MaintenanceSchedule.CanMove(MaintenanceStatus.Completed, MaintenanceStatus.Cancelled));
        Assert.False(MaintenanceSchedule.CanMove(MaintenanceStatus.Cancelled, MaintenanceStatus.Pending));
        Assert.Null(MaintenanceSchedule.Compliance(0, 0));
        Assert.Equal(66.7m, MaintenanceSchedule.Compliance(2, 3));
        Assert.Equal(0.35m, MaintenanceSchedule.Subtotal(0.1m, 3.45m)); // 0.345 → 0.35, never binary floating point
        Assert.Equal(1234567.89m, MaintenanceSchedule.Subtotal(1m, 1234567.89m));
        Assert.Equal(0.30m, MaintenanceSchedule.Subtotal(3m, 0.1m));
    }

    [Fact]
    public void CsvNeutralisesFormulasAndQuotesSeparators()
    {
        var text = System.Text.Encoding.UTF8.GetString(MaintenanceReports.Csv([["=SUM(A1)", "a;b", "dijo \"hola\"", null]]));
        Assert.StartsWith("\uFEFF", text);
        Assert.Contains("'=SUM(A1);\"a;b\";\"dijo \"\"hola\"\"\";", text);
    }

    [Fact]
    public void OnlyPlainPdfsAreAccepted()
    {
        static byte[] Pdf(string body) => System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n" + body + new string(' ', 80) + "\n%%EOF\n");
        Assert.True(MaintenanceAttachmentService.IsSafePdf(Pdf("1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj")));
        Assert.False(MaintenanceAttachmentService.IsSafePdf(Pdf("1 0 obj << /OpenAction << /S /JavaScript /JS (app.alert(1)) >> >> endobj")));
        Assert.False(MaintenanceAttachmentService.IsSafePdf(Pdf("<< /Type /Action /S /Launch >>")));
        Assert.False(MaintenanceAttachmentService.IsSafePdf(System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 sin final" + new string(' ', 80))));
        Assert.False(MaintenanceAttachmentService.IsSafePdf(System.Text.Encoding.ASCII.GetBytes("<html>" + new string(' ', 80) + "%%EOF")));
    }
}

public sealed class CategoryLocalTheoryAttribute : TheoryAttribute
{
    public CategoryLocalTheoryAttribute() { if (new CategoryLocalFactAttribute().Skip is { } reason) Skip = reason; }
}

public sealed class MaintenanceTests
{
    internal sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    internal sealed class Access : IPhotoAccess
    {
        public bool Write = true;
        public Task<PhotoActor> AuthorizeAsync(ClaimsPrincipal user, bool write) => write && !Write
            ? throw new PhotoException("Sin permiso.", 403) : Task.FromResult(new PhotoActor(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Técnico ficticio", Write));
    }

    internal sealed class Files : IMaintenanceFileStorage
    {
        public readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> Data = new();
        /// <summary>Runs around the real write to simulate a storage or database failure.</summary>
        public Func<Task>? Before, After, Deleting;
        public async Task<long> StoreAsync(string id, string kind, string format, byte[] bytes, CancellationToken ct = default)
        {
            if (Before is not null) await Before();
            if (!Data.TryAdd(id, bytes) && !Data[id].SequenceEqual(bytes)) throw new PhotoException("Ese envío ya contiene otro archivo; no se sobrescribirá.");
            if (After is not null) await After();
            return 1;
        }
        public async Task DeleteAsync(string id, string kind, string format, CancellationToken ct = default) { if (Deleting is not null) await Deleting(); Data.TryRemove(id, out _); }
        public Task<byte[]> ReadAsync(string id, string kind, string format, long? version, CancellationToken ct = default) =>
            Data.TryGetValue(id, out var bytes) ? Task.FromResult(bytes) : throw new PhotoException("No disponible", 404);
    }

    /// <summary>Category fixture plus the maintenance services, on a disposable local database.</summary>
    sealed class Env : IAsyncDisposable
    {
        public DynamicCategoryTests.Fixture F = null!;
        public Clock Time = new(new DateTimeOffset(2026, 12, 18, 15, 0, 0, TimeSpan.Zero)); // 18/12/2026 11:00 in Bolivia
        public MaintenanceService Service = null!;
        public MaintenanceQueries Queries = null!;
        public MaintenanceConfigurationService Config = null!;
        public MaintenanceAttachmentService Attachments = null!;
        public Access PhotoAccess = new();
        public Files Storage = new();
        public MaintenanceUploadJournal Journal = null!;
        public AssignmentService Assignments = null!;
        public Guid Computers, Laptops, Chairs;
        public DateOnly Today => MaintenanceSchedule.Today(Time.Now);

        public static async Task<Env> Create()
        {
            var e = new Env { F = await DynamicCategoryTests.Fixture.Create() };
            e.Service = new MaintenanceService(e.F.Factory, e.F.Access, e.F.Config, e.Time);
            e.Queries = new MaintenanceQueries(e.F.Factory, e.F.Access, e.Time);
            e.Config = new MaintenanceConfigurationService(e.F.Factory, e.F.Access, e.F.Config);
            e.Restart();
            e.Assignments = new AssignmentService(e.F.Factory, e.F.Access, e.F.Config);
            e.Computers = await e.F.Category("COMP", "Equipos de computación");
            e.Laptops = await e.F.Category("LAP", "Laptops");
            await using (var db = e.F.Db()) { (await db.Categories.SingleAsync(x => x.Id == e.Laptops)).ParentId = e.Computers; await db.SaveChangesAsync(); }
            e.Chairs = await e.F.Category("SIL", "Sillas");
            return e;
        }

        /// <summary>New service instances, as after the server restarts: nothing in memory survives.</summary>
        public void Restart()
        {
            Journal = new MaintenanceUploadJournal(F.Factory, Storage, Time, MaintenanceUploadOptions.Default);
            Attachments = new MaintenanceAttachmentService(F.Factory, PhotoAccess, Storage, new PhotoWorkGate(), F.Config, Journal);
        }

        public async Task<string> Uploads()
        {
            await using var db = F.Db();
            return string.Join(',', (await db.MaintenanceUploads.Select(x => x.State).ToListAsync()).Select(x => x.ToString()).Order());
        }

        public async Task Sql(string sql, string? connection = null)
        {
            await using var pg = new NpgsqlConnection(connection ?? F.Connection); await pg.OpenAsync();
            await using var command = new NpgsqlCommand(sql, pg); await command.ExecuteNonQueryAsync();
        }

        /// <summary>The database closes every session of this server, as when its process stops.</summary>
        public Task CutSessions() => Sql($"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname='{F.Database}' AND pid<>pg_backend_pid()", F.Admin);

        public async Task<Guid> Asset(Guid category, string name = "Activo ficticio")
        {
            var input = await F.Input(category); input.Name = name;
            return await F.Final(input);
        }

        public async Task<Guid> Person(string name)
        {
            await using var db = F.Db();
            var id = Guid.NewGuid();
            db.StaffMembers.Add(new StaffMember { Id = id, Name = name, IsActive = true, CanReceiveEquipment = true });
            await db.SaveChangesAsync();
            return id;
        }

        public async Task Policy(Guid? category, Guid? asset, MaintenanceFrequencyMode mode, int? months = null, MaintenanceScheduleBasis? basis = null, Guid? template = null)
        {
            var current = category is { } c ? (await Config.CategoryPoliciesAsync()).Single(x => x.CategoryId == c).Revision : (await Config.AssetPolicyAsync(asset!.Value)).Revision;
            await Config.SavePolicyAsync(new SavePolicy(Guid.NewGuid(), category, asset, current,
                new PolicyInput(mode, null, months, months is null ? null : MaintenanceIntervalUnit.Months, basis, template)));
        }

        public async Task<MaintenanceDetail> Detail(Guid id) => await Queries.DetailAsync(id);

        public static MaintenanceDetailsInput Work(string? diagnosis = null, string operational = "Operativo", string? physical = null) =>
            new() { WorkPerformed = "Limpieza y pruebas", Diagnosis = diagnosis, FinalOperationalCondition = operational, FinalPhysicalCondition = physical };

        public async ValueTask DisposeAsync() => await F.DisposeAsync();
    }

    [CategoryLocalFact]
    public async Task ScheduleRejectsDuplicatesDraftsAndMissingAssetsAndAllowsFreeOrOccupiedAssets()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Laptops);
        var first = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(10)));
        var duplicate = await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(40))));
        Assert.Contains("Ya tiene el preventivo MNT-", duplicate.Message);
        // A corrective is not blocked by an open preventive.
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today));
        var draft = await e.F.Draft(await e.F.Input(e.Laptops));
        Assert.Equal(MaintenanceEligibility.DraftMessage, (await Assert.ThrowsAsync<InventoryValidationException>(() =>
            e.Service.ScheduleAsync(new(Guid.NewGuid(), draft, MaintenanceType.Preventive, e.Today)))).Message);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.ScheduleAsync(new(Guid.NewGuid(), Guid.NewGuid(), MaintenanceType.Preventive, e.Today)));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today.AddYears(6))));
        // Same request again returns the first result instead of a second row.
        var request = Guid.NewGuid();
        var other = await e.Asset(e.Chairs);
        var a = await e.Service.ScheduleAsync(new(request, other, MaintenanceType.Inspection, e.Today));
        var b = await e.Service.ScheduleAsync(new(request, other, MaintenanceType.Inspection, e.Today));
        Assert.Equal(a.MaintenanceId, b.MaintenanceId);
        await using var db = e.F.Db();
        Assert.Equal(3, await db.Maintenances.CountAsync());
        Assert.Equal(EquipmentRegistrationState.Definitive, (await db.Equipment.SingleAsync(x => x.Id == asset)).RegistrationState);
        Assert.StartsWith("MNT-", (await e.Detail(first.MaintenanceId)).Reference);
    }

    [CategoryLocalFact]
    public async Task SimultaneousRequestsNeverCreateTwoOpenPreventives()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Laptops);
        var attempts = await Task.WhenAll(Enumerable.Range(0, 6).Select(async i =>
        {
            try { await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(i))); return true; }
            catch (InventoryValidationException) { return false; }
        }));
        Assert.Equal(1, attempts.Count(x => x));
        await using var db = e.F.Db();
        Assert.Equal(1, await db.Maintenances.CountAsync(x => x.EquipmentId == asset));
    }

    [CategoryLocalFact]
    public async Task BulkSchedulingPreviewsSkipsAndIsIdempotent()
    {
        await using var e = await Env.Create();
        var a = await e.Asset(e.Laptops, "Laptop A");
        var b = await e.Asset(e.Laptops, "Laptop B");
        var chair = await e.Asset(e.Chairs, "Silla");
        await e.F.Draft(await e.F.Input(e.Laptops));
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), b, MaintenanceType.Preventive, e.Today));
        // Filtering by the main category includes its subcategories and the draft, which is reported but skipped.
        var request = new BulkScheduleRequest(Guid.NewGuid(), new MaintenanceFilter(CategoryId: e.Computers), null, MaintenanceType.Preventive, new DateOnly(2027, 1, 15));
        var preview = await e.Service.PreviewBulkAsync(request);
        Assert.Equal(3, preview.Items.Count);
        Assert.Equal(1, preview.Create);
        Assert.Contains(preview.Items, x => x.SkipReason?.StartsWith("Borrador") == true);
        Assert.Contains(preview.Items, x => x.EquipmentId == b && x.SkipReason!.Contains("abierto"));
        var result = await e.Service.ScheduleBulkAsync(request);
        Assert.Equal(1, result.Created);
        Assert.Equal(result.MaintenanceIds, (await e.Service.ScheduleBulkAsync(request)).MaintenanceIds); // replay
        var again = await e.Service.PreviewBulkAsync(request with { RequestId = Guid.NewGuid() });
        Assert.Equal(0, again.Create);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.ScheduleBulkAsync(request with { RequestId = Guid.NewGuid() }));
        // Individual selection.
        var picked = await e.Service.ScheduleBulkAsync(new BulkScheduleRequest(Guid.NewGuid(), new(), [chair, a], MaintenanceType.Inspection, e.Today));
        Assert.Equal(2, picked.Created);
        await using var db = e.F.Db();
        Assert.Equal(1, await db.Maintenances.CountAsync(x => x.EquipmentId == a && x.Type == MaintenanceType.Preventive));
        Assert.Equal(1, await db.Operations.CountAsync(x => x.Action == "MaintenanceBulkScheduled" && x.RequestId == request.RequestId));
    }

    [CategoryLocalFact]
    public async Task RescheduleKeepsTheOriginalDateAndIsAudited()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var original = new DateOnly(2027, 1, 31);
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, original));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RescheduleAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, new DateOnly(2027, 2, 15), "")));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RescheduleAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision + 1, new DateOnly(2027, 2, 15), "Proveedor ocupado")));
        var moved = await e.Service.RescheduleAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, new DateOnly(2027, 2, 15), "Proveedor ocupado"));
        var detail = await e.Detail(r.MaintenanceId);
        Assert.Equal(new DateOnly(2027, 2, 15), detail.ScheduledDate);
        Assert.Equal(original, detail.OriginalScheduledDate);
        Assert.Equal(1, detail.RescheduleCount);
        var ev = Assert.Single(detail.History, x => x.Action == "Reprogramado");
        Assert.Equal("Proveedor ocupado", ev.Note);
        Assert.Equal(new MaintenanceChange("Fecha programada", "31/01/2027", "15/02/2027"), Assert.Single(ev.Changes));
        await e.Service.StartAsync(new(Guid.NewGuid(), r.MaintenanceId, moved.Revision, e.Today));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RescheduleAsync(new(Guid.NewGuid(), r.MaintenanceId, moved.Revision + 1, new DateOnly(2027, 3, 1), "Otra vez")));
    }

    [CategoryLocalFact]
    public async Task CompletingAPreventiveGeneratesTheNextOneFromThePolicyOnlyOnce()
    {
        await using var e = await Env.Create();
        await e.Policy(e.Computers, null, MaintenanceFrequencyMode.Periodic, 1, MaintenanceScheduleBasis.ExecutionDate);
        var asset = await e.Asset(e.Laptops);
        e.Time.Now = new DateTimeOffset(2027, 1, 31, 15, 0, 0, TimeSpan.Zero);
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, new DateOnly(2027, 1, 20)));
        var started = await e.Service.StartAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, new DateOnly(2027, 1, 30)));
        // Minimum data is checked on the server.
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, started.Revision,
            new MaintenanceDetailsInput(), null, new DateOnly(2027, 1, 31), false, false)));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, started.Revision,
            Env.Work(), null, new DateOnly(2027, 2, 1), false, false))); // future
        var request = Guid.NewGuid();
        var done = await e.Service.CompleteAsync(new(request, r.MaintenanceId, started.Revision, Env.Work(), null, new DateOnly(2027, 1, 31), false, false));
        Assert.NotNull(done.NextMaintenanceId);
        var next = await e.Detail(done.NextMaintenanceId!.Value);
        Assert.Equal(new DateOnly(2027, 2, 28), next.ScheduledDate); // 31/01 + 1 month
        Assert.Equal(MaintenanceStatus.Pending, next.Status);
        Assert.Equal(done.NextMaintenanceId, (await e.Service.CompleteAsync(new(request, r.MaintenanceId, started.Revision, Env.Work(), null, new DateOnly(2027, 1, 31), false, false))).NextMaintenanceId);
        await using var db = e.F.Db();
        Assert.Equal(2, await db.Maintenances.CountAsync(x => x.EquipmentId == asset));
        Assert.Equal(new DateOnly(2027, 2, 28), (await db.Maintenances.SingleAsync(x => x.Id == r.MaintenanceId)).NextScheduledDate);
        // Completed work cannot be cancelled or edited through the ordinary path.
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CancelAsync(new(Guid.NewGuid(), r.MaintenanceId, done.Revision, "Ya no corresponde")));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.SaveDetailsAsync(new(Guid.NewGuid(), r.MaintenanceId, done.Revision, Env.Work("x"))));
        // A completed maintenance is never physically deleted.
        db.Maintenances.Remove(await db.Maintenances.SingleAsync(x => x.Id == r.MaintenanceId));
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [CategoryLocalFact]
    public async Task ScheduledDateBasisNoPolicyAndExplicitNoneBehaveAsConfigured()
    {
        await using var e = await Env.Create();
        var scheduledBasis = await e.Asset(e.Chairs, "Base programada");
        await e.Policy(null, scheduledBasis, MaintenanceFrequencyMode.Periodic, 3, MaintenanceScheduleBasis.ScheduledDate);
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), scheduledBasis, MaintenanceType.Preventive, new DateOnly(2026, 11, 30)));
        var done = await e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, Env.Work(), new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), false, false));
        Assert.Equal(new DateOnly(2027, 2, 28), (await e.Detail(done.NextMaintenanceId!.Value)).ScheduledDate);

        var unconfigured = await e.Asset(e.Chairs, "Sin política");
        var u = await e.Service.ScheduleAsync(new(Guid.NewGuid(), unconfigured, MaintenanceType.Preventive, e.Today));
        var uDone = await e.Service.CompleteAsync(new(Guid.NewGuid(), u.MaintenanceId, u.Revision, Env.Work(), e.Today, e.Today, false, false));
        Assert.Null(uDone.NextMaintenanceId);
        Assert.Contains("no tiene frecuencia", uDone.Notice);

        var none = await e.Asset(e.Chairs, "Sin periódico");
        await e.Policy(null, none, MaintenanceFrequencyMode.None);
        var n = await e.Service.ScheduleAsync(new(Guid.NewGuid(), none, MaintenanceType.Preventive, e.Today));
        Assert.Contains("no tiene mantenimiento periódico", (await e.Service.CompleteAsync(new(Guid.NewGuid(), n.MaintenanceId, n.Revision, Env.Work(), e.Today, e.Today, false, false))).Notice);
        // Explicit «sin mantenimiento periódico» is not counted as unplanned; unconfigured assets are.
        var page = await e.Queries.MonthAsync(new(2026, 12, MaintenanceListScope.Unplanned));
        Assert.Contains(page.Unplanned, x => x.EquipmentId == unconfigured);
        Assert.DoesNotContain(page.Unplanned, x => x.EquipmentId == none);
        Assert.DoesNotContain(page.Unplanned, x => x.EquipmentId == scheduledBasis);
    }

    [CategoryLocalFact]
    public async Task CorrectivesAreFreeAndOnlyMovePreventivesWhenDeclared()
    {
        await using var e = await Env.Create();
        await e.Policy(e.Chairs, null, MaintenanceFrequencyMode.Periodic, 6);
        var asset = await e.Asset(e.Chairs);
        var preventive = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, new DateOnly(2027, 1, 10)));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today,
            Env.Work(), Complete: true, CompletedDate: e.Today))); // a corrective needs a diagnosis
        var plain = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today, Env.Work("Rueda rota"), Complete: true, CompletedDate: e.Today));
        Assert.Null(plain.NextMaintenanceId);
        Assert.Equal(new DateOnly(2027, 1, 10), (await e.Detail(preventive.MaintenanceId)).ScheduledDate);
        var fulfils = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today, Env.Work("Respaldo flojo"),
            Complete: true, CompletedDate: e.Today, CountsAsPreventive: true, AdditionalWork: true));
        Assert.Equal(preventive.MaintenanceId, fulfils.NextMaintenanceId);
        var moved = await e.Detail(preventive.MaintenanceId);
        Assert.Equal(e.Today.AddMonths(6), moved.ScheduledDate);
        Assert.Equal(new DateOnly(2027, 1, 10), moved.OriginalScheduledDate);
        Assert.Contains(moved.History, x => x.Action == "Reprogramado" && x.Note!.Contains("Cumplido mediante correctivo"));
        // An unscheduled corrective also works for an asset without any policy, in progress first.
        var other = await e.Asset(e.Laptops);
        var open = await e.Service.RegisterAsync(new(Guid.NewGuid(), other, MaintenanceType.Corrective, e.Today, new MaintenanceDetailsInput { Diagnosis = "No enciende" }));
        Assert.Equal(MaintenanceStatus.InProgress, (await e.Detail(open.MaintenanceId)).Status);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(new(Guid.NewGuid(), other, MaintenanceType.Preventive, e.Today,
            Env.Work(), CountsAsPreventive: true, Complete: true, CompletedDate: e.Today)));
    }

    [CategoryLocalFact]
    public async Task OverdueMonthsAndCompliancePersistAcrossMonthNavigation()
    {
        await using var e = await Env.Create();
        var a = await e.Asset(e.Chairs, "A"); var b = await e.Asset(e.Chairs, "B"); var c = await e.Asset(e.Chairs, "C");
        e.Time.Now = new DateTimeOffset(2026, 11, 10, 15, 0, 0, TimeSpan.Zero);
        var ra = await e.Service.ScheduleAsync(new(Guid.NewGuid(), a, MaintenanceType.Preventive, new DateOnly(2026, 11, 20)));
        var rb = await e.Service.ScheduleAsync(new(Guid.NewGuid(), b, MaintenanceType.Preventive, new DateOnly(2026, 11, 25)));
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), c, MaintenanceType.Preventive, new DateOnly(2027, 1, 5)));
        e.Time.Now = new DateTimeOffset(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);
        await e.Service.CompleteAsync(new(Guid.NewGuid(), ra.MaintenanceId, ra.Revision, Env.Work(), new DateOnly(2026, 11, 26), new DateOnly(2026, 11, 26), false, false));
        var november = await e.Queries.MonthAsync(new(2026, 11));
        Assert.Equal(2, november.Month.Scheduled);
        Assert.Equal(1, november.Month.Completed);
        Assert.Equal(1, november.Month.Overdue);
        Assert.Equal(50m, november.Month.Compliance);
        Assert.True(Assert.Single(november.Rows, x => x.EquipmentId == b).Overdue);
        // December keeps the November backlog visible; January (next year) still reports it.
        e.Time.Now = new DateTimeOffset(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
        var december = await e.Queries.MonthAsync(new(2026, 12, MaintenanceListScope.OverdueBefore));
        Assert.Equal(rb.MaintenanceId, Assert.Single(december.Rows).Id);
        var (y, m) = MaintenanceSchedule.Shift(2026, 12, 1);
        var january = await e.Queries.MonthAsync(new(y, m));
        Assert.Equal(1, january.OverdueBefore);
        Assert.Equal(1, january.Month.Scheduled);
        Assert.Null((await e.Queries.MonthAsync(new(2027, 3))).Month.Compliance);
        var year = await e.Queries.YearAsync(2026, null);
        Assert.Equal(2, year[10].Stats.Scheduled);
        var filtered = await e.Queries.MonthAsync(new(2026, 11, Filter: new MaintenanceFilter(Status: MaintenanceStatusFilter.Overdue)));
        Assert.Equal(b, Assert.Single(filtered.Rows).EquipmentId);
        var summary = await e.Queries.SummaryAsync(2026, 12);
        Assert.Equal(1, summary.OverdueAll);
    }

    [CategoryLocalFact]
    public async Task MonthlyFiguresNeverMixWithTheAccumulatedOnesAndCancelledDoNotCount()
    {
        await using var e = await Env.Create(); // 18/12/2026
        var number = 0;
        async Task<MaintenanceResult> Plan(int year, int month, int day)
        {
            var asset = await e.Asset(e.Chairs, $"Activo {++number}");
            return await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, new DateOnly(year, month, day)));
        }
        Task Start(MaintenanceResult r) => e.Service.StartAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, e.Today));

        e.Time.Now = Bolivian(2026, 10, 1, 10);
        await Start(await Plan(2026, 10, 5));                       // in progress since October
        await Plan(2026, 11, 3); await Plan(2026, 11, 4);           // two overdue ones of November
        e.Time.Now = Bolivian(2026, 12, 1, 10);
        var done = await Plan(2026, 12, 2);
        await e.Service.CompleteAsync(new(Guid.NewGuid(), done.MaintenanceId, done.Revision, Env.Work(), e.Today, e.Today, false, false));
        await Start(await Plan(2026, 12, 3));                       // in progress of December
        await Plan(2026, 12, 4);                                    // overdue of December
        await Plan(2026, 12, 28);                                   // pending of December
        var cancelled = await Plan(2026, 12, 29);
        await e.Service.CancelAsync(new(Guid.NewGuid(), cancelled.MaintenanceId, cancelled.Revision, "Ya no corresponde"));
        await Plan(2027, 1, 8);
        e.Time.Now = Bolivian(2026, 12, 18, 10);

        var page = await e.Queries.MonthAsync(new(2026, 12));
        var m = page.Month;
        Assert.Equal((4, 1, 1, 1, 1, 1, 25m), (m.Scheduled, m.Completed, m.Pending, m.InProgress, m.Overdue, m.Cancelled, m.Compliance));
        Assert.Equal(m.Scheduled, m.Completed + m.Pending + m.InProgress + m.Overdue);
        Assert.Equal((2, 1), (page.OverdueBefore, page.InProgressBefore));
        // Every list holds exactly what its counter says, whatever status filter was left on.
        var filter = new MaintenanceFilter(Status: MaintenanceStatusFilter.Completed);
        var before = await e.Queries.MonthAsync(new(2026, 12, MaintenanceListScope.InProgressBefore, filter));
        Assert.Equal(new DateOnly(2026, 10, 5), Assert.Single(before.Rows).ScheduledDate);
        Assert.All((await e.Queries.MonthAsync(new(2026, 12, MaintenanceListScope.OverdueBefore, filter))).Rows, x => Assert.Equal(11, x.ScheduledDate.Month));

        // The summary gives the same two separate groups; together they are everything that is open.
        var summary = await e.Queries.SummaryAsync(2026, 12);
        Assert.Equal((m, 2, 1), (summary.Current, summary.OverdueBefore, summary.InProgressBefore));
        Assert.Equal((summary.OverdueAll, summary.InProgressAll), (m.Overdue + summary.OverdueBefore, m.InProgress + summary.InProgressBefore));
        // From November the October one is accumulated and the December ones belong to neither group.
        var november = await e.Queries.SummaryAsync(2026, 11);
        Assert.Equal((2, 0, 0, 1), (november.Current.Overdue, november.Current.InProgress, november.OverdueBefore, november.InProgressBefore));
        Assert.Equal((3, 2), (november.OverdueAll, november.InProgressAll));
        // January is a new year: the backlog does not disappear.
        var january = await e.Queries.MonthAsync(new(2027, 1));
        Assert.Equal((3, 2, 1), (january.OverdueBefore, january.InProgressBefore, january.Month.Scheduled));

        // Annual totals: cancelled ones are left out once, not twice, and compliance is recomputed.
        var months = await e.Queries.YearAsync(2026, null);
        var total = MaintenancePeriodStats.Total(months.Select(x => x.Stats));
        Assert.Equal((7, 1, 1, 2, 3), (total.Scheduled, total.Completed, total.Pending, total.InProgress, total.Overdue));
        Assert.Equal(MaintenanceSchedule.Compliance(1, 7), total.Compliance);
        // What a month of the compact annual summary opens is the same as its figures.
        foreach (var month in months)
        {
            var detail = await e.Queries.MonthDetailAsync(2026, month.Month, filter);
            Assert.Equal((month.Stats.Scheduled, month.Stats.Scheduled), (detail.Total, detail.Rows.Count));
            Assert.DoesNotContain(detail.Rows, x => x.Status == MaintenanceStatus.Cancelled);
        }
        var cut = await e.Queries.MonthDetailAsync(2026, 12, null, take: 2);
        Assert.Equal((2, 4), (cut.Rows.Count, cut.Total));

        // Exporting a list from the month gives that list; the general reports keep every month.
        var reports = new MaintenanceReports(e.Queries);
        async Task<(string Name, int Rows)> Export(MaintenanceReport report, bool beforeMonth)
        {
            var (name, content) = await reports.BuildAsync(new(report, 2026, 12, null, BeforeMonth: beforeMonth));
            return (name, System.Text.Encoding.UTF8.GetString(content).Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length - 1);
        }
        Assert.Equal(("mantenimiento-mantenimientos-vencidos-anteriores-a-2026-12.csv", 2), await Export(MaintenanceReport.Overdue, true));
        Assert.Equal(("mantenimiento-mantenimientos-vencidos-2026.csv", 3), await Export(MaintenanceReport.Overdue, false));
        Assert.Equal(1, (await Export(MaintenanceReport.InProgress, true)).Rows);
        Assert.Equal(2, (await Export(MaintenanceReport.InProgress, false)).Rows);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Queries.MonthDetailAsync(2026, 13, null));
    }

    [CategoryLocalFact]
    public async Task ConditionUpdateCreatesALinkedInspectionWithoutTouchingCustodyAndNeverOverwritesNewerOnes()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var tech = await e.Person("Técnica ficticia");
        var worker = await e.Person("Responsable ficticio");
        int revision; await using (var db = e.F.Db()) revision = (await db.Equipment.SingleAsync(x => x.Id == asset)).OperationsRevision;
        await e.Assignments.ExecuteAsync(new CustodyCommand(Guid.NewGuid(), asset, revision, null, CustodyAction.Assign, worker, CustodyKind.Individual, null, DateTimeOffset.UtcNow.AddMinutes(-1)));
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today, TechnicianId: tech));
        var details = Env.Work(physical: "Bueno"); details.TechnicianId = tech;
        // Without both conditions the update is refused.
        var partial = Env.Work(); partial.TechnicianId = tech;
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, partial, e.Today, e.Today, false, true)));
        var done = await e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, details, e.Today, e.Today, false, true));
        await using (var db = e.F.Db())
        {
            var inspection = await db.Inspections.SingleAsync(x => x.EquipmentId == asset);
            Assert.Equal(("Bueno", "Operativo", tech), (inspection.PhysicalCondition, inspection.OperationalCondition, inspection.InspectorId));
            Assert.Equal(inspection.Id, (await db.Maintenances.SingleAsync(x => x.Id == r.MaintenanceId)).InspectionId);
            Assert.Equal(worker, (await db.Custodies.SingleAsync(x => x.EquipmentId == asset && x.EndedAtUtc == null)).WorkerId);
            Assert.Equal(revision + 1, (await db.Equipment.SingleAsync(x => x.Id == asset)).OperationsRevision); // only the assignment changed it
        }
        Assert.Equal("Responsable ficticio", (await e.Detail(r.MaintenanceId)).ContextResponsible);
        // A late registration dated before the latest inspection keeps its condition only in the maintenance.
        var late = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today.AddDays(-20),
            new MaintenanceDetailsInput { TechnicianId = tech, Diagnosis = "Golpe", WorkPerformed = "Ajuste", FinalOperationalCondition = "Operativo", FinalPhysicalCondition = "Regular" },
            Complete: true, CompletedDate: e.Today.AddDays(-19), UpdateAssetCondition: false));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today.AddDays(-20),
            new MaintenanceDetailsInput { TechnicianId = tech, Diagnosis = "Golpe", WorkPerformed = "Ajuste", FinalOperationalCondition = "Operativo", FinalPhysicalCondition = "Regular" },
            Complete: true, CompletedDate: e.Today.AddDays(-19), UpdateAssetCondition: true)));
        var info = await e.Queries.AssetInfoAsync(asset);
        Assert.Equal("Bueno", info.PhysicalCondition);
        Assert.False((await e.Detail(late.MaintenanceId)).ConditionUpdated);
    }

    [CategoryLocalFact]
    public async Task CorrectionsNeedAReasonRecordEveryFieldAndFollowLinkedRecords()
    {
        await using var e = await Env.Create();
        await e.Policy(e.Chairs, null, MaintenanceFrequencyMode.Periodic, 2, MaintenanceScheduleBasis.ExecutionDate);
        var asset = await e.Asset(e.Chairs);
        var tech = await e.Person("Técnico");
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, new DateOnly(2026, 12, 1)));
        var details = Env.Work(physical: "Bueno"); details.TechnicianId = tech;
        var done = await e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, details, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), false, true));
        Assert.Equal(new DateOnly(2027, 2, 2), (await e.Detail(done.NextMaintenanceId!.Value)).ScheduledDate);
        var fixedDetails = Env.Work(physical: "Regular"); fixedDetails.TechnicianId = tech; fixedDetails.Observations = "Se corrigió la fecha";
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CorrectAsync(new(Guid.NewGuid(), r.MaintenanceId, done.Revision, fixedDetails, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), "")));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CorrectAsync(new(Guid.NewGuid(), r.MaintenanceId, done.Revision, details, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), "Sin cambios reales")));
        var corrected = await e.Service.CorrectAsync(new(Guid.NewGuid(), r.MaintenanceId, done.Revision, fixedDetails, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), "Fecha mal digitada"));
        var detail = await e.Detail(r.MaintenanceId);
        Assert.Equal(new DateOnly(2026, 12, 5), detail.CompletedDate);
        var ev = Assert.Single(detail.History, x => x.Action == "Corrección");
        Assert.Equal("Fecha mal digitada", ev.Note);
        Assert.Contains(new MaintenanceChange("Fecha de finalización", "02/12/2026", "05/12/2026"), ev.Changes);
        Assert.Contains(new MaintenanceChange("Condición física final", "Bueno", "Regular"), ev.Changes);
        Assert.Contains(new MaintenanceChange("Observaciones", null, "Se corrigió la fecha"), ev.Changes);
        Assert.Equal(new DateOnly(2027, 2, 5), (await e.Detail(done.NextMaintenanceId!.Value)).ScheduledDate);
        Assert.Equal("Regular", (await e.Queries.AssetInfoAsync(asset)).PhysicalCondition);
        await using var db = e.F.Db();
        var audit = await db.Operations.SingleAsync(x => x.EntityId == r.MaintenanceId && x.Action == "MaintenanceCorrected");
        Assert.NotNull(audit.BeforeJson);
        Assert.Equal(e.F.Access.Actor.Id, audit.ActorId);
        // Costs after completion are corrections too.
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, corrected.Revision,
            new(MaintenanceCostKind.SparePart, "Rueda", 1, 50))));
        await e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, corrected.Revision, new(MaintenanceCostKind.SparePart, "Rueda", 1, 50), "Factura llegó tarde"));
    }

    [CategoryLocalFact]
    public async Task CostsUseExactDecimalsCanBeVoidedAndReachTheAssetFile()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Laptops);
        var r = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today, new MaintenanceDetailsInput { Diagnosis = "Disco lento" }));
        var rev = r.Revision;
        rev = (await e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, new(MaintenanceCostKind.SparePart, "SSD 512 GB", 1, 420.50m, "Proveedor A", "F-001")))).Revision;
        rev = (await e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, new(MaintenanceCostKind.Labor, "Instalación", 1.5m, 33.33m)))).Revision;
        rev = (await e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, new(MaintenanceCostKind.Transport, "Taxi", 3, 0.1m)))).Revision;
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, new(MaintenanceCostKind.Other, "Negativo", 1, -1))));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, new(MaintenanceCostKind.Other, "Cero", 0, 1))));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, new(MaintenanceCostKind.Other, "Tres decimales", 1, 1.005m))));
        var detail = await e.Detail(r.MaintenanceId);
        Assert.Equal(420.50m + 50.00m + 0.30m, detail.TotalCost); // 1.5 × 33.33 = 49.995 → 50.00
        var taxi = detail.Costs.Single(x => x.Description == "Taxi");
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.VoidCostAsync(new(Guid.NewGuid(), r.MaintenanceId, taxi.Id, rev, "")));
        rev = (await e.Service.VoidCostAsync(new(Guid.NewGuid(), r.MaintenanceId, taxi.Id, rev, "Duplicado en la planilla"))).Revision;
        Assert.Equal(470.50m, (await e.Detail(r.MaintenanceId)).TotalCost);
        await e.Service.CompleteAsync(new(Guid.NewGuid(), r.MaintenanceId, rev, Env.Work("Disco lento"), null, e.Today, false, false));
        var file = await e.Queries.AssetSummaryAsync(asset);
        Assert.Equal(470.50m, file.TotalCost);
        Assert.Equal(1, file.CompletedCount);
        Assert.Equal("SSD 512 GB", Assert.Single(file.SpareParts).Description);
        // A maintenance without costs is valid and totals zero.
        var free = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today, Env.Work(), Complete: true, CompletedDate: e.Today));
        Assert.Equal(0m, (await e.Detail(free.MaintenanceId)).TotalCost);
        await using var db = e.F.Db();
        var line = await db.MaintenanceCosts.FirstAsync(x => !x.IsVoided);
        line.UnitPrice = 1;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [CategoryLocalFact]
    public async Task HistoryKeepsTheContextOfEachExecutionAfterTransfers()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var ana = await e.Person("Ana Responsable"); var luis = await e.Person("Luis Responsable");
        int Revision() { using var db = e.F.Db(); return db.Equipment.Single(x => x.Id == asset).OperationsRevision; }
        Guid? Custody() { using var db = e.F.Db(); return db.Custodies.SingleOrDefault(x => x.EquipmentId == asset && x.EndedAtUtc == null)?.Id; }
        await e.Assignments.ExecuteAsync(new CustodyCommand(Guid.NewGuid(), asset, Revision(), null, CustodyAction.Assign, ana, CustodyKind.Individual, null, DateTimeOffset.UtcNow.AddHours(-2)));
        var first = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today, Env.Work("Falla"), Complete: true, CompletedDate: e.Today));
        await e.Assignments.ExecuteAsync(new CustodyCommand(Guid.NewGuid(), asset, Revision(), Custody(), CustodyAction.Transfer, luis, CustodyKind.Individual, null, DateTimeOffset.UtcNow.AddHours(-1)));
        var second = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today.AddDays(5)));
        var file = await e.Queries.AssetSummaryAsync(asset);
        Assert.Equal("Ana Responsable", file.Timeline.Single(x => x.Id == first.MaintenanceId).Responsible);
        Assert.Equal("Luis Responsable", file.Timeline.Single(x => x.Id == second.MaintenanceId).Responsible);
        Assert.Equal("Ana Responsable", (await e.Detail(first.MaintenanceId)).ContextResponsible);
        var history = await e.Queries.HistoryAsync(new MaintenanceHistoryQuery());
        Assert.Equal("Ana Responsable", Assert.Single(history.Rows).Responsible);
    }

    [CategoryLocalFact]
    public async Task ChecklistIsACopyAndPoliciesInheritFromTheMainCategory()
    {
        await using var e = await Env.Create();
        var templateId = Guid.NewGuid();
        await e.Config.SaveTemplateAsync(new SaveTemplate(Guid.NewGuid(), templateId, 0, "Computadoras", null, true,
            [new(null, "Limpieza interna"), new(null, "Revisión de temperaturas")]));
        await e.Policy(e.Computers, null, MaintenanceFrequencyMode.Periodic, 3, null, templateId);
        var laptop = await e.Asset(e.Laptops);
        var row = (await e.Config.CategoryPoliciesAsync()).Single(x => x.CategoryId == e.Laptops);
        Assert.Equal("Categoría Equipos de computación", row.Effective.Source);
        Assert.Equal(3, row.Effective.IntervalValue);
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), laptop, MaintenanceType.Preventive, e.Today));
        var template = Assert.Single(await e.Config.TemplatesAsync());
        await e.Config.SaveTemplateAsync(new SaveTemplate(Guid.NewGuid(), templateId, template.Revision, "Computadoras", null, true,
            [new(template.Items[1].Id, "Revisión de temperaturas y ventiladores"), new(null, "Actualización de software")]));
        var detail = await e.Detail(r.MaintenanceId);
        Assert.Equal(["Limpieza interna", "Revisión de temperaturas"], detail.Activities.Select(x => x.Text));
        Assert.Equal(["Revisión de temperaturas y ventiladores", "Actualización de software"], (await e.Config.TemplatesAsync()).Single().Items.Select(x => x.Text));
        // Results, notes and «no corresponde» per activity, plus an extra activity.
        var input = Env.Work();
        input.Activities = [new(detail.Activities[0].Id, detail.Activities[0].Text, true, MaintenanceActivityResult.Done, "Sin polvo"),
            new(detail.Activities[1].Id, detail.Activities[1].Text, false, MaintenanceActivityResult.Done, null), new(null, "Cambio de batería", true, MaintenanceActivityResult.Observed, "Pendiente")];
        await e.Service.SaveDetailsAsync(new(Guid.NewGuid(), r.MaintenanceId, detail.Revision, input));
        var saved = await e.Detail(r.MaintenanceId);
        Assert.Equal(3, saved.Activities.Count);
        Assert.False(saved.Activities[1].Applies);
        Assert.Equal(MaintenanceActivityResult.Pending, saved.Activities[1].Result);
        // Asset override beats the category; «sin mantenimiento periódico» is explicit.
        await e.Policy(null, laptop, MaintenanceFrequencyMode.None);
        Assert.Equal("Propia del activo", (await e.Config.AssetPolicyAsync(laptop)).Effective.Source);
        Assert.Equal(MaintenanceFrequencyMode.None, (await e.Config.AssetPolicyAsync(laptop)).Effective.Mode);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Config.SavePolicyAsync(new SavePolicy(Guid.NewGuid(), e.Chairs, null, 0,
            new PolicyInput(MaintenanceFrequencyMode.Periodic, null, 200, MaintenanceIntervalUnit.Months, null, null))));
        var custom = await e.Config.SaveFrequencyAsync(new SaveFrequency(Guid.NewGuid(), Guid.NewGuid(), 0, "Cada 45 días", 45, MaintenanceIntervalUnit.Days, true));
        await e.Config.SavePolicyAsync(new SavePolicy(Guid.NewGuid(), e.Chairs, null, 0, new PolicyInput(MaintenanceFrequencyMode.Periodic, custom, null, null, null, null)));
        Assert.Equal("Cada 45 días · cada 45 días", (await e.Config.CategoryPoliciesAsync()).Single(x => x.CategoryId == e.Chairs).Effective.Describe());
        Assert.Equal(7, (await e.Config.FrequenciesAsync()).Count);
    }

    [CategoryLocalFact]
    public async Task ReadOnlyProfilesCannotWriteAnything()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today));
        e.F.Access.Write = false;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => e.Service.CancelAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, "Sin permiso")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => e.Config.SavePolicyAsync(new SavePolicy(Guid.NewGuid(), e.Chairs, null, 0, new PolicyInput(MaintenanceFrequencyMode.None, null, null, null, null, null))));
        Assert.False(await e.Service.CanWriteAsync());
        Assert.NotNull(await e.Queries.DetailAsync(r.MaintenanceId)); // reading is still allowed
        e.PhotoAccess.Write = false;
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.UploadAsync(new ClaimsPrincipal(), r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Initial, "a.png", null, Png(), default));
    }

    static MemoryStream Png(SKColor? color = null)
    {
        using var bitmap = new SKBitmap(40, 30); bitmap.Erase(color ?? SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap); using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return new MemoryStream(data.ToArray());
    }

    [CategoryLocalFact]
    public async Task EvidenceIsValidatedDeduplicatedIdempotentAndNeverOverwritten()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var r = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today));
        var user = new ClaimsPrincipal();
        var request = Guid.NewGuid();
        var photo = await e.Attachments.UploadAsync(user, r.MaintenanceId, request, MaintenanceAttachmentStage.Initial, "antes.png", "Polvo", Png(), default);
        Assert.False(photo.AlreadyExisted);
        Assert.True((await e.Attachments.UploadAsync(user, r.MaintenanceId, request, MaintenanceAttachmentStage.Initial, "antes.png", "Polvo", Png(), default)).AlreadyExisted);
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.UploadAsync(user, r.MaintenanceId, request, MaintenanceAttachmentStage.Initial, "otra.png", null, Png(SKColors.Red), default));
        Assert.Equal(photo.Id, (await e.Attachments.UploadAsync(user, r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Final, "copia.png", null, Png(), default)).Id);
        var pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj\n" + new string(' ', 80) + "\n%%EOF\n");
        var invoice = await e.Attachments.UploadAsync(user, r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Invoice, "factura.pdf", null, new MemoryStream(pdf), default);
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.UploadAsync(user, r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Report, "x.pdf", null,
            new MemoryStream(System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 /JavaScript " + new string(' ', 80) + "%%EOF")), default));
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.UploadAsync(user, r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Report, "x.txt", null,
            new MemoryStream("texto plano"u8.ToArray()), default));
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.UploadAsync(user, r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Report, "big.pdf", null,
            new MemoryStream(new byte[MaintenanceAttachmentService.MaxBytes + 1]), default));
        var read = await e.Attachments.ReadAsync(user, r.MaintenanceId, invoice.Id, false, default);
        Assert.Equal(("application/pdf", pdf.Length), (read.ContentType, read.Bytes.Length));
        Assert.Equal("image/jpeg", (await e.Attachments.ReadAsync(user, r.MaintenanceId, photo.Id, true, default)).ContentType);
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.ReadAsync(user, Guid.NewGuid(), photo.Id, false, default));
        var detail = await e.Detail(r.MaintenanceId);
        Assert.Equal(2, detail.Attachments.Count);
        Assert.Equal(2, detail.History.Count(x => x.Action == "Evidencia adjuntada"));
        await e.Service.CancelAsync(new(Guid.NewGuid(), r.MaintenanceId, detail.Revision, "Activo trasladado"));
        await Assert.ThrowsAsync<PhotoException>(() => e.Attachments.UploadAsync(user, r.MaintenanceId, Guid.NewGuid(), MaintenanceAttachmentStage.Final, "z.png", null, Png(SKColors.Blue), default));
        Assert.Single((await e.Queries.AssetSummaryAsync(asset)).Photos);
    }

    [CategoryLocalFact]
    public async Task MonthlyListAndReportTreatSearchWildcardsAsLiteralText()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs, @"Silla_A 50% \ recepción");
        var other = await e.Asset(e.Chairs, "SillaXA 500 recepción");
        foreach (var id in new[] { asset, other })
            await e.Service.ScheduleAsync(new(Guid.NewGuid(), id, MaintenanceType.Corrective, e.Today));
        foreach (var text in new[] { "silla_a", "50%", @"\" })
        {
            var filter = new MaintenanceFilter(Search: text);
            var page = await e.Queries.MonthAsync(new(e.Today.Year, e.Today.Month, Filter: filter));
            Assert.Equal(asset, Assert.Single(page.Rows).EquipmentId);
            var report = await new MaintenanceReports(e.Queries).BuildAsync(new(MaintenanceReport.Monthly, e.Today.Year, e.Today.Month, filter));
            var csv = System.Text.Encoding.UTF8.GetString(report.Content);
            Assert.Contains("Silla_A", csv);
            Assert.DoesNotContain("SillaXA", csv);
        }
    }

    [CategoryLocalFact]
    public async Task ReportsApplyFiltersAndExportEveryKind()
    {
        await using var e = await Env.Create();
        var laptop = await e.Asset(e.Laptops, "Laptop con nombre muy largo para el reporte; incluye separador");
        var chair = await e.Asset(e.Chairs, "Silla");
        var r = await e.Service.RegisterAsync(new(Guid.NewGuid(), laptop, MaintenanceType.Corrective, e.Today, new MaintenanceDetailsInput { Diagnosis = "Pantalla" }));
        await e.Service.AddCostAsync(new(Guid.NewGuid(), r.MaintenanceId, r.Revision, new(MaintenanceCostKind.SparePart, "Pantalla", 1, 1200.5m)));
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), chair, MaintenanceType.Preventive, e.Today.AddDays(-3)));
        var reports = new MaintenanceReports(e.Queries);
        foreach (var kind in Enum.GetValues<MaintenanceReport>())
        {
            var (name, content) = await reports.BuildAsync(new(kind, 2026, 12, null));
            Assert.EndsWith(".csv", name);
            Assert.True(content.Length > 3, kind.ToString());
        }
        var monthly = System.Text.Encoding.UTF8.GetString((await reports.BuildAsync(new(MaintenanceReport.Monthly, 2026, 12, new MaintenanceFilter(CategoryId: e.Computers)))).Content);
        Assert.Contains("\"Laptop con nombre muy largo para el reporte; incluye separador\"", monthly);
        Assert.DoesNotContain("Silla", monthly);
        var costs = System.Text.Encoding.UTF8.GetString((await reports.BuildAsync(new(MaintenanceReport.CostsByAsset, 2026, 12, null))).Content);
        Assert.Contains("1200,50", costs);
        var overdue = System.Text.Encoding.UTF8.GetString((await reports.BuildAsync(new(MaintenanceReport.Overdue, 2026, 12, null))).Content);
        Assert.Contains("Vencido", overdue);
    }


    static DateTimeOffset Bolivian(int y, int m, int d, int h) => new DateTimeOffset(y, m, d, h, 0, 0, TimeSpan.FromHours(-4)).ToUniversalTime();

    static string ClassificationJson(Guid? owner, string? ownerName, Guid? user, string? userName) => System.Text.Json.JsonSerializer.Serialize(new
    {
        OwnerCompanyId = owner, OwnerCompany = ownerName, UsingCompanyId = user, UsingCompany = userName, OwnerAreaId = (Guid?)null, OwnerArea = (string?)null
    });

    [CategoryLocalFact]
    public async Task IndividualSchedulingAddsOtherWorkWithoutTouchingThePlanAndBlocksOnlyRealDuplicates()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        await e.Policy(null, asset, MaintenanceFrequencyMode.Periodic, 3);
        var plan = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(10)));
        var planRevision = (await e.Detail(plan.MaintenanceId)).Revision;
        // Another type the same day: allowed, with a warning and the asset's open work listed first.
        var check = await e.Service.CheckScheduleAsync(asset, MaintenanceType.Inspection, e.Today.AddDays(10));
        Assert.Null(check.Blocking);
        Assert.Contains(check.Warnings, w => w.Contains("el mismo día"));
        Assert.Equal(plan.MaintenanceId, Assert.Single(check.Open).Id);
        var technician = await e.Person("Técnica ficticia");
        var inspection = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today.AddDays(10), "Auditoría externa", technician));
        var predictive = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Predictive, e.Today.AddDays(13)));
        var detail = await e.Detail(inspection.MaintenanceId);
        Assert.Equal(("Auditoría externa", "Técnica ficticia"), (detail.Reason, detail.TechnicianName));
        // Real duplicates block: same type and date, or a second open preventive (it would split the cycle).
        Assert.Contains("mismo tipo", (await e.Service.CheckScheduleAsync(asset, MaintenanceType.Inspection, e.Today.AddDays(10))).Blocking);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today.AddDays(10))));
        Assert.NotNull((await e.Service.CheckScheduleAsync(asset, MaintenanceType.Preventive, e.Today.AddDays(40))).Blocking);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(40))));
        // Past dates warn, dates beyond five years block.
        Assert.Contains(check.Warnings.Concat((await e.Service.CheckScheduleAsync(asset, MaintenanceType.Corrective, e.Today.AddDays(-3))).Warnings), w => w.Contains("ya pasó"));
        Assert.NotNull((await e.Service.CheckScheduleAsync(asset, MaintenanceType.Corrective, e.Today.AddYears(6))).Blocking);
        // The preventive plan was neither moved nor replaced.
        var after = await e.Detail(plan.MaintenanceId);
        Assert.Equal((e.Today.AddDays(10), planRevision, 0), (after.ScheduledDate, after.Revision, after.RescheduleCount));
        Assert.Equal(3, (await e.Service.CheckScheduleAsync(asset, MaintenanceType.Corrective, null)).Open.Count);
        Assert.NotEqual(predictive.MaintenanceId, inspection.MaintenanceId);
    }

    [CategoryLocalFact]
    public async Task HistoricalWorkTakesTheAssignmentsOfItsRealStartDateAndNeverTodaysData()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs, "Silla con historia");
        var ana = await e.Person("Ana Histórica"); var luis = await e.Person("Luis Histórico"); var marta = await e.Person("Marta Actual");
        Guid owner = Guid.NewGuid(), userA = Guid.NewGuid();
        await using (var db = e.F.Db())
        {
            db.Companies.Add(new Company { Id = owner, Name = "Propietaria Ficticia S.A." });
            db.Companies.Add(new Company { Id = userA, Name = "Usuaria Ficticia S.R.L." });
            await db.SaveChangesAsync();
            var equipment = await db.Equipment.SingleAsync(x => x.Id == asset);
            equipment.FinalizedAtUtc = Bolivian(2025, 1, 10, 10);
            equipment.OwnerCompanyId = owner; equipment.UsingCompanyId = userA;
            EquipmentOperation Classification(DateTimeOffset at, string? before, string after) => new()
            {
                Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), RequestHash = "fixture", EntityType = "Equipment", EntityId = asset, EquipmentId = asset,
                Action = "Classification", ActorId = Guid.NewGuid(), ActorName = "Fixture", RecordedAtUtc = at, BeforeJson = before, AfterJson = after
            };
            db.Operations.Add(Classification(Bolivian(2025, 1, 10, 11), ClassificationJson(null, null, null, null), ClassificationJson(owner, "Propietaria Ficticia S.A.", owner, "Propietaria Ficticia S.A.")));
            db.Operations.Add(Classification(Bolivian(2025, 6, 1, 10), ClassificationJson(owner, "Propietaria Ficticia S.A.", owner, "Propietaria Ficticia S.A."), ClassificationJson(owner, "Propietaria Ficticia S.A.", userA, "Usuaria Ficticia S.R.L.")));
            EquipmentCustody Custody(Guid worker, string name, string area, DateTimeOffset from, DateTimeOffset? to, CustodyClosure? closure) => new()
            {
                Id = Guid.NewGuid(), EquipmentId = asset, WorkerId = worker, Kind = CustodyKind.Individual, StartedAtUtc = from, EndedAtUtc = to, Closure = closure,
                WorkerName = name, WorkerAreaName = area
            };
            db.Custodies.Add(Custody(ana, "Ana Histórica", "Contabilidad", Bolivian(2025, 2, 1, 9), Bolivian(2025, 5, 31, 15), CustodyClosure.Transfer));
            db.Custodies.Add(Custody(luis, "Luis Histórico", "Ventas", Bolivian(2025, 5, 31, 15), Bolivian(2025, 8, 15, 12), CustodyClosure.Return));
            db.Custodies.Add(Custody(marta, "Marta Actual", "Sistemas", Bolivian(2026, 12, 1, 9), null, null));
            await db.SaveChangesAsync();
        }
        async Task<MaintenanceDetail> Done(DateOnly started)
        {
            var r = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, started, Env.Work("Falla"), Complete: true, CompletedDate: started));
            return await e.Detail(r.MaintenanceId);
        }
        var withAna = await Done(new DateOnly(2025, 3, 10));
        Assert.Equal((MaintenanceContextSource.Records, "Ana Histórica", "Contabilidad", "Propietaria Ficticia S.A.", "Propietaria Ficticia S.A."),
            (withAna.ContextSource, withAna.ContextResponsible, withAna.ContextArea, withAna.ContextOwnerCompany, withAna.ContextUsingCompany));
        Assert.Equal(new DateOnly(2025, 3, 10), withAna.ContextDate);
        var withLuis = await Done(new DateOnly(2025, 7, 1));
        Assert.Equal(("Luis Histórico", "Ventas", "Usuaria Ficticia S.R.L."), (withLuis.ContextResponsible, withLuis.ContextArea, withLuis.ContextUsingCompany));
        // Changed that day: the assignment in force at the close of the day, with a note.
        var sameDay = await Done(new DateOnly(2025, 5, 31));
        Assert.Equal("Luis Histórico", sameDay.ContextResponsible);
        Assert.Contains("cambió el 31/05/2025", sameDay.ContextNote);
        // Free (records exist, nobody had it) is different from unknown (no records for that day).
        var free = await Done(new DateOnly(2025, 9, 1));
        Assert.Equal((MaintenanceContextSource.Records, true, (string?)null), (free.ContextSource, free.ContextCustodyKnown, free.ContextResponsible));
        var unknown = await Done(new DateOnly(2024, 12, 1));
        Assert.Equal((MaintenanceContextSource.Insufficient, false, false), (unknown.ContextSource, unknown.ContextCompaniesKnown, unknown.ContextCustodyKnown));
        Assert.Null(unknown.ContextOwnerCompany); Assert.Null(unknown.ContextResponsible);
        Assert.Contains("10/01/2025", unknown.ContextNote);
        var today = await Done(e.Today);
        Assert.Equal("Marta Actual", today.ContextResponsible);
        var rows = (await e.Queries.HistoryAsync(new MaintenanceHistoryQuery(PageSize: 50))).Rows;
        Assert.Equal(MaintenanceQueries.UnknownContext, rows.Single(x => x.Id == unknown.Id).Responsible);
        Assert.Equal(MaintenanceQueries.UnknownContext, rows.Single(x => x.Id == unknown.Id).OwnerCompany);
        Assert.Null(rows.Single(x => x.Id == free.Id).Responsible);
        Assert.Equal("Ana Histórica", rows.Single(x => x.Id == withAna.Id).Responsible);
        // A person completes the unknown context with a justification; everything stays audited.
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CompleteContextAsync(new(Guid.NewGuid(), unknown.Id, unknown.Revision, false, owner, owner, null, ana, "corto")));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CompleteContextAsync(new(Guid.NewGuid(), unknown.Id, unknown.Revision, false, owner, owner, null, null, "Acta de entrega ficticia")));
        e.F.Access.Write = false;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => e.Service.CompleteContextAsync(new(Guid.NewGuid(), unknown.Id, unknown.Revision, false, owner, owner, null, ana, "Acta de entrega ficticia")));
        e.F.Access.Write = true;
        e.Time.Now = e.Time.Now.AddMinutes(5);
        await e.Service.CompleteContextAsync(new(Guid.NewGuid(), unknown.Id, unknown.Revision, false, owner, owner, null, ana, "Acta de entrega ficticia n.º 12"));
        var manual = await e.Detail(unknown.Id);
        Assert.Equal((MaintenanceContextSource.Manual, "Ana Histórica", "Propietaria Ficticia S.A.", true, true, "Acta de entrega ficticia n.º 12"),
            (manual.ContextSource, manual.ContextResponsible, manual.ContextOwnerCompany, manual.ContextCompaniesKnown, manual.ContextCustodyKnown, manual.ContextNote));
        var audit = manual.History.Last();
        Assert.Equal(("Contexto completado manualmente", "Acta de entrega ficticia n.º 12"), (audit.Action, audit.Note));
        Assert.Contains(audit.Changes, c => c.Field == "Responsable (contexto)" && c.Before == null && c.After == "Ana Histórica");
        // Correcting the start date rebuilds the context of the new date and records each change.
        e.Time.Now = e.Time.Now.AddMinutes(5);
        await e.Service.CorrectAsync(new(Guid.NewGuid(), withLuis.Id, withLuis.Revision, Env.Work("Falla"), new DateOnly(2025, 3, 12), new DateOnly(2025, 7, 1), "La fecha de inicio era otra"));
        var corrected = await e.Detail(withLuis.Id);
        Assert.Equal(("Ana Histórica", new DateOnly(2025, 3, 12)), (corrected.ContextResponsible, corrected.ContextDate));
        Assert.Contains(corrected.History.Last().Changes, c => c.Field == "Responsable (contexto)" && c.Before == "Luis Histórico");
        // Later assignment changes never rewrite the stored context.
        await using (var db = e.F.Db())
        {
            var current = await db.Custodies.SingleAsync(x => x.EquipmentId == asset && x.EndedAtUtc == null);
            current.EndedAtUtc = DateTimeOffset.UtcNow; current.Closure = CustodyClosure.Return;
            await db.SaveChangesAsync();
        }
        Assert.Equal("Marta Actual", (await e.Detail(today.Id)).ContextResponsible);
        Assert.Equal("Ana Histórica", (await e.Detail(withAna.Id)).ContextResponsible);
    }

    [CategoryLocalFact]
    public async Task LateRegistrationsKeepThePreventivePlanAndNeverTakeANewerCondition()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        await e.Policy(null, asset, MaintenanceFrequencyMode.Periodic, 3, MaintenanceScheduleBasis.ExecutionDate);
        var technician = await e.Person("Técnico ficticio");
        var recentInput = Env.Work(physical: "Buena"); recentInput.TechnicianId = technician;
        var recent = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(-10), recentInput,
            Complete: true, CompletedDate: e.Today.AddDays(-10), UpdateAssetCondition: true));
        var next = await e.Detail(recent.NextMaintenanceId!.Value);
        // A preventive done in 2025, registered now: allowed although a preventive is open, and the plan stays as it is.
        var old = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, new DateOnly(2025, 3, 10), Env.Work(),
            Complete: true, CompletedDate: new DateOnly(2025, 3, 12)));
        Assert.Contains("no cambió", old.Notice);
        Assert.Null(old.NextMaintenanceId);
        var oldDetail = await e.Detail(old.MaintenanceId);
        Assert.Null(oldDetail.NextScheduledDate);
        Assert.Equal((next.ScheduledDate, next.Revision), ((await e.Detail(next.Id)).ScheduledDate, (await e.Detail(next.Id)).Revision));
        // Its initial condition is the one known at that date (none), never the newer inspection.
        Assert.Null(oldDetail.InitialPhysicalCondition);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, new DateOnly(2025, 4, 1),
            new MaintenanceDetailsInput { WorkPerformed = "Revisión", FinalOperationalCondition = "Operativo", FinalPhysicalCondition = "Regular", TechnicianId = technician },
            Complete: true, CompletedDate: new DateOnly(2025, 4, 1), UpdateAssetCondition: true)));
        // Another asset: the plan exists, the late work would move it into the past, so it keeps its date.
        var other = await e.Asset(e.Chairs);
        await e.Policy(null, other, MaintenanceFrequencyMode.Periodic, 3, MaintenanceScheduleBasis.ExecutionDate);
        var plan = await e.Service.ScheduleAsync(new(Guid.NewGuid(), other, MaintenanceType.Preventive, e.Today.AddDays(15)));
        var fulfils = await e.Service.RegisterAsync(new(Guid.NewGuid(), other, MaintenanceType.Corrective, new DateOnly(2025, 3, 10), Env.Work("Respaldo flojo"),
            Complete: true, CompletedDate: new DateOnly(2025, 3, 12), CountsAsPreventive: true));
        Assert.Contains("ya pasó", fulfils.Notice);
        var kept = await e.Detail(plan.MaintenanceId);
        Assert.Equal((e.Today.AddDays(15), 0), (kept.ScheduledDate, kept.RescheduleCount));
        Assert.Equal(e.Today.AddDays(15), (await e.Detail(fulfils.MaintenanceId)).NextScheduledDate);
        // A preventive registered as still in progress keeps competing with the open plan.
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(new(Guid.NewGuid(), other, MaintenanceType.Preventive, e.Today, Env.Work())));
    }

    [CategoryLocalFact]
    public async Task CorrectivesStartEmptyAndEveryChangeRecordsItsAuthorAndTime()
    {
        await using var e = await Env.Create();
        var templateId = Guid.NewGuid();
        await e.Config.SaveTemplateAsync(new SaveTemplate(Guid.NewGuid(), templateId, 0, "Sillas", null, true, [new(null, "Lubricar ruedas")]));
        await e.Policy(e.Chairs, null, MaintenanceFrequencyMode.Periodic, 6, null, templateId);
        var asset = await e.Asset(e.Chairs);
        var corrective = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today, new MaintenanceDetailsInput { Diagnosis = "Rueda rota" }));
        Assert.Empty((await e.Detail(corrective.MaintenanceId)).Activities);
        var scheduledCorrective = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, e.Today.AddDays(2)));
        Assert.Empty((await e.Detail(scheduledCorrective.MaintenanceId)).Activities);
        var preventive = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today.AddDays(3)));
        Assert.Equal(["Lubricar ruedas"], (await e.Detail(preventive.MaintenanceId)).Activities.Select(x => x.Text));
        var inspection = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today.AddDays(4)));
        Assert.Single((await e.Detail(inspection.MaintenanceId)).Activities);
        // Created and last modified: who and when, separately.
        var created = await e.Detail(preventive.MaintenanceId);
        Assert.Equal((created.CreatedAtUtc, created.CreatedBy), (created.UpdatedAtUtc, created.UpdatedBy));
        e.Time.Now = e.Time.Now.AddHours(2);
        await e.Service.RescheduleAsync(new(Guid.NewGuid(), preventive.MaintenanceId, created.Revision, e.Today.AddDays(5), "Proveedor reprogramó"));
        var changed = await e.Detail(preventive.MaintenanceId);
        Assert.Equal(created.CreatedAtUtc, changed.CreatedAtUtc);
        Assert.Equal(e.Time.Now, changed.UpdatedAtUtc);
        Assert.False(string.IsNullOrWhiteSpace(changed.UpdatedBy));
        Assert.Equal(created.CreatedBy, changed.UpdatedBy);
        Assert.Equal(["Programado", "Reprogramado"], changed.History.Select(x => x.Action));
        Assert.Contains(changed.History[1].Changes, c => c.Field == "Fecha programada" && c.Before == MaintenanceSchedule.Format(e.Today.AddDays(3)));
    }

    [CategoryLocalFact]
    public async Task MidnightInBoliviaNeverShiftsADay()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        // 18/12/2026 23:30 in Bolivia = 19/12/2026 03:30 UTC (the date a UTC server would see).
        e.Time.Now = new DateTimeOffset(2026, 12, 19, 3, 30, 0, TimeSpan.Zero);
        var day = new DateOnly(2026, 12, 18);
        Assert.Equal(day, e.Service.Today);
        Assert.Equal(day, e.Queries.Today);
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, day.AddDays(1),
            Env.Work("Falla"), Complete: true, CompletedDate: day.AddDays(1))));
        var technician = await e.Person("Técnico de medianoche");
        var input = Env.Work("Falla", physical: "Buena"); input.TechnicianId = technician;
        var done = await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Corrective, day, input, Complete: true, CompletedDate: day, UpdateAssetCondition: true));
        var pending = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, day));
        Assert.False((await e.Detail(pending.MaintenanceId)).Overdue);
        var detail = await e.Detail(done.MaintenanceId);
        Assert.Equal((day, day), (detail.StartedDate!.Value, detail.CompletedDate!.Value));
        Assert.Equal(day, MaintenanceSchedule.LocalDate(detail.Asset.ConditionAtUtc!.Value));
        Assert.Equal("18/12/2026 23:30", MaintenanceSchedule.FormatInstant(detail.CreatedAtUtc));
        var monthly = await e.Queries.MonthAsync(new MaintenanceListQuery(2026, 12));
        Assert.Contains(monthly.Rows, r => r.Id == pending.MaintenanceId);
        var csv = System.Text.Encoding.UTF8.GetString((await new MaintenanceReports(e.Queries).BuildAsync(new MaintenanceReportRequest(MaintenanceReport.History, 2026, 12, null))).Content);
        Assert.Contains("18/12/2026", csv);
        Assert.DoesNotContain("19/12/2026", csv);
        // One hour later it is the 19th in Bolivia: the pending inspection of the 18th becomes overdue.
        e.Time.Now = e.Time.Now.AddHours(1);
        Assert.True((await e.Detail(pending.MaintenanceId)).Overdue);
        var moved = await e.Service.RescheduleAsync(new(Guid.NewGuid(), pending.MaintenanceId, (await e.Detail(pending.MaintenanceId)).Revision, day.AddDays(1), "Mañana temprano"));
        Assert.Equal(day.AddDays(1), (await e.Detail(moved.MaintenanceId)).ScheduledDate);
    }

    // ---- Projections ----

    [CategoryLocalFact]
    public async Task AQuarterlyPreventiveShowsTheWholeYearWithoutTouchingAnyRealFigure()
    {
        await using var e = await Env.Create();
        await e.Policy(e.Computers, null, MaintenanceFrequencyMode.Periodic, 3, MaintenanceScheduleBasis.ScheduledDate);
        var laptop = await e.Asset(e.Laptops, "Computadora trimestral");
        var chair = await e.Asset(e.Chairs, "Silla sin frecuencia");
        var january = await e.Service.ScheduleAsync(new(Guid.NewGuid(), laptop, MaintenanceType.Preventive, new DateOnly(2027, 1, 15)));
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), chair, MaintenanceType.Preventive, new DateOnly(2027, 1, 20)));

        async Task<string> Rows()
        {
            await using var db = e.F.Db();
            return $"{await db.Maintenances.CountAsync()}|{await db.MaintenanceCosts.CountAsync()}|{await db.Operations.CountAsync()}|{await db.MaintenanceActivities.CountAsync()}";
        }
        var before = await Rows();
        var plan = await e.Queries.YearPlanAsync(2027, null);
        var row = plan.Rows.Single(x => x.EquipmentId == laptop);
        Assert.Equal([new DateOnly(2027, 1, 15), new DateOnly(2027, 4, 15), new DateOnly(2027, 7, 15), new DateOnly(2027, 10, 15)], row.Entries.Select(x => x.Date));
        Assert.Equal([false, true, true, true], row.Entries.Select(x => x.Projected));
        Assert.Equal(january.MaintenanceId, row.Entries[0].Id);
        Assert.Single(plan.Rows.Single(x => x.EquipmentId == chair).Entries); // no frequency, nothing to project
        Assert.Equal([0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0], plan.ProjectedByMonth);
        Assert.Equal(plan.ProjectedByMonth, await e.Queries.ProjectedByMonthAsync(2027, null));

        // The projected months keep every real figure at zero; January counts only the two real ones.
        var year = await e.Queries.YearAsync(2027, null);
        Assert.Equal(2, year[0].Stats.Scheduled);
        Assert.All(year.Skip(1), m => Assert.Equal(new MaintenancePeriodStats(0, 0, 0, 0, 0, 0, null, 0m), m.Stats));
        var april = await e.Queries.MonthAsync(new(2027, 4));
        Assert.Empty(april.Rows);
        Assert.Equal((0, 1), (april.Total, april.ProjectedCount));
        var projected = Assert.Single((await e.Queries.MonthAsync(new(2027, 4, MaintenanceListScope.Projected))).Projected);
        Assert.Equal((new DateOnly(2027, 4, 15), january.MaintenanceId, new DateOnly(2027, 1, 15)), (projected.Date, projected.SourceId, projected.SourceDate));
        // The following year continues the same chain.
        Assert.Equal([1, 4, 7, 10], (await e.Queries.ProjectedRowsAsync(2028, null)).Select(x => x.Date.Month));
        Assert.Equal(before, await Rows());

        // Much later nothing projected has turned into an overdue one: only the two real preventives are.
        e.Time.Now = new DateTimeOffset(2027, 11, 2, 15, 0, 0, TimeSpan.Zero);
        var summary = await e.Queries.SummaryAsync(2027, 11);
        Assert.Equal(2, summary.OverdueAll);
        Assert.Equal(2, (await e.Queries.OverdueRowsAsync(null)).Count);
        Assert.Empty(await e.Queries.ProjectedRowsAsync(2027, null)); // dates already past are never offered as projections
        Assert.Equal(before, await Rows());
    }

    [CategoryLocalFact]
    public async Task CompletingReplacesTheFirstProjectionInsteadOfDuplicatingIt()
    {
        await using var e = await Env.Create();
        await e.Policy(e.Computers, null, MaintenanceFrequencyMode.Periodic, 3, MaintenanceScheduleBasis.ScheduledDate);
        var laptop = await e.Asset(e.Laptops);
        var january = await e.Service.ScheduleAsync(new(Guid.NewGuid(), laptop, MaintenanceType.Preventive, new DateOnly(2027, 1, 15)));
        e.Time.Now = Bolivian(2027, 1, 18, 10);
        await e.Service.CompleteAsync(new(Guid.NewGuid(), january.MaintenanceId, 0, Env.Work(), e.Today, e.Today, false, false));
        var entries = Assert.Single((await e.Queries.YearPlanAsync(2027, null)).Rows).Entries;
        Assert.Equal(["2027-01-15 Completed", "2027-04-15 Pending", "2027-07-15 projected", "2027-10-15 projected"],
            entries.Select(x => $"{x.Date:yyyy-MM-dd} {(x.Projected ? "projected" : x.Status)}"));
        var year = await e.Queries.YearAsync(2027, null);
        Assert.Equal((1, 1, 100m), (year[0].Stats.Scheduled, year[0].Stats.Completed, year[0].Stats.Compliance));
        Assert.Equal((1, 1), (year[3].Stats.Scheduled, year[3].Stats.Pending));
        Assert.Equal(0, year[6].Stats.Scheduled);
    }

    [CategoryLocalFact]
    public async Task ProjectionsFollowTheBasisTheFiltersAndTheCurrentPolicy()
    {
        await using var e = await Env.Create(); // 18/12/2026
        await e.Policy(e.Computers, null, MaintenanceFrequencyMode.Periodic, 3, MaintenanceScheduleBasis.ExecutionDate);
        await e.Policy(e.Chairs, null, MaintenanceFrequencyMode.Periodic, 6, MaintenanceScheduleBasis.ScheduledDate);
        var laptop = await e.Asset(e.Laptops);
        var chair = await e.Asset(e.Chairs);
        var idle = await e.Asset(e.Chairs); // periodic, but nothing scheduled to project from
        // Overdue: with the execution basis it cannot be done before today, with the scheduled basis the calendar keeps its dates.
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), laptop, MaintenanceType.Preventive, new DateOnly(2026, 11, 10)));
        await e.Service.ScheduleAsync(new(Guid.NewGuid(), chair, MaintenanceType.Preventive, new DateOnly(2026, 11, 10)));
        var rows = await e.Queries.ProjectedRowsAsync(2027, null);
        Assert.Equal(["2027-03-18", "2027-06-18", "2027-09-18", "2027-12-18"], rows.Where(x => x.EquipmentId == laptop).Select(x => x.Date.ToString("yyyy-MM-dd")));
        Assert.Equal(["2027-05-10", "2027-11-10"], rows.Where(x => x.EquipmentId == chair).Select(x => x.Date.ToString("yyyy-MM-dd")));
        Assert.DoesNotContain(rows, x => x.EquipmentId == idle);
        Assert.Equal(1, (await e.Queries.YearPlanAsync(2027, null)).WithoutBase);

        Assert.Equal(2, (await e.Queries.ProjectedRowsAsync(2027, new MaintenanceFilter(CategoryId: e.Chairs))).Count);
        Assert.Equal(4, (await e.Queries.ProjectedRowsAsync(2027, new MaintenanceFilter(CategoryId: e.Computers, Type: MaintenanceType.Preventive))).Count);
        Assert.Empty(await e.Queries.ProjectedRowsAsync(2027, new MaintenanceFilter(Type: MaintenanceType.Corrective)));
        Assert.Empty((await e.Queries.YearPlanAsync(2027, new MaintenanceFilter(Type: MaintenanceType.Corrective))).Rows);
        // Changing the frequency changes the projection at once; «Sin mantenimiento periódico» removes it.
        await e.Policy(null, laptop, MaintenanceFrequencyMode.None);
        Assert.DoesNotContain(await e.Queries.ProjectedRowsAsync(2027, null), x => x.EquipmentId == laptop);
        var csv = System.Text.Encoding.UTF8.GetString((await new MaintenanceReports(e.Queries).BuildAsync(new(MaintenanceReport.Projected, 2027, 1, null))).Content);
        Assert.Contains("10/05/2027", csv);
    }

    // ---- Repeated work ----

    [CategoryLocalFact]
    public async Task RepeatingAFinishedWorkNeedsConfirmationAndTheConfirmationIsAudited()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs); var other = await e.Asset(e.Chairs);
        var day = new DateOnly(2026, 12, 10);
        RegisterMaintenance Work(Guid equipment, MaintenanceType type, DateOnly date, bool additional = false, bool complete = true) =>
            new(Guid.NewGuid(), equipment, type, date, Env.Work("Falla"), complete, complete ? date : null, AdditionalWork: additional);
        var first = await e.Service.RegisterAsync(Work(asset, MaintenanceType.Corrective, day));
        var reference = (await e.Detail(first.MaintenanceId)).Reference;

        var match = Assert.Single(await e.Service.CheckRepeatedAsync(asset, MaintenanceType.Corrective, day, day));
        Assert.Equal((first.MaintenanceId, reference, day), (match.Id, match.Reference, match.CompletedDate));
        var warning = await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(Work(asset, MaintenanceType.Corrective, day)));
        Assert.Equal("duplicate", warning.Field);
        Assert.Contains(reference, warning.Message);
        // Also when it is left in progress, or when a work of several days starts or ends on that date.
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(Work(asset, MaintenanceType.Corrective, day, complete: false)));
        await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.RegisterAsync(Work(asset, MaintenanceType.Corrective, day) with { StartedDate = day.AddDays(-2) }));
        await using (var db = e.F.Db()) Assert.Equal(1, await db.Maintenances.CountAsync());

        // Another type, day or asset is not a repetition.
        await e.Service.RegisterAsync(Work(asset, MaintenanceType.Inspection, day));
        await e.Service.RegisterAsync(Work(asset, MaintenanceType.Corrective, day.AddDays(1)));
        await e.Service.RegisterAsync(Work(other, MaintenanceType.Corrective, day));

        // Legitimate additional work is saved, and the confirmation stays in the history. Repeating the request does not create another.
        var additional = Work(asset, MaintenanceType.Corrective, day, true);
        var second = await e.Service.RegisterAsync(additional);
        Assert.Equal(second.MaintenanceId, (await e.Service.RegisterAsync(additional)).MaintenanceId);
        Assert.NotEqual(first.MaintenanceId, second.MaintenanceId);
        Assert.Contains((await e.Detail(second.MaintenanceId)).History.SelectMany(x => x.Changes), x => x.Field == "Trabajo adicional confirmado" && x.After!.Contains(reference));

        // Completing a scheduled one on the same day asks too; the original is never compared with itself.
        var planned = await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today));
        var complete = new CompleteMaintenance(Guid.NewGuid(), planned.MaintenanceId, 0, Env.Work(), day, day, false, false);
        Assert.Equal("duplicate", (await Assert.ThrowsAsync<InventoryValidationException>(() => e.Service.CompleteAsync(complete))).Field);
        Assert.Equal(MaintenanceStatus.Pending, (await e.Detail(planned.MaintenanceId)).Status);
        await e.Service.CompleteAsync(complete with { RequestId = Guid.NewGuid(), AdditionalWork = true });
        Assert.Contains((await e.Service.CheckScheduleAsync(asset, MaintenanceType.Corrective, day)).Warnings, x => x.Contains(reference));
    }

    [CategoryLocalFact]
    public async Task TwoSimultaneousRegistrationsOfTheSameWorkSaveOnlyOne()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            try { await e.Service.RegisterAsync(new(Guid.NewGuid(), asset, MaintenanceType.Inspection, e.Today, Env.Work(), true, e.Today)); return true; }
            catch (InventoryValidationException ex) when (ex.Field == "duplicate") { return false; }
        }));
        Assert.Equal(1, results.Count(x => x));
    }

    // ---- Evidence when the storage or the database fails ----

    static byte[] Pdf(string body = "1 0 obj << /Type /Catalog >> endobj") => System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n" + body + new string(' ', 80) + "\n%%EOF\n");

    [CategoryLocalTheory, InlineData(false), InlineData(true)]
    public async Task FailedUploadsLeaveNothingBehindAndTheSameFileCanBeRetried(bool pdf)
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var id = (await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today))).MaintenanceId;
        await e.Service.SaveDetailsAsync(new(Guid.NewGuid(), id, 0, new MaintenanceDetailsInput { Diagnosis = "Dato ya guardado" }));
        var request = Guid.NewGuid();
        Task<MaintenanceUploadResult> Upload(Guid? other = null) => e.Attachments.UploadAsync(new ClaimsPrincipal(), id, other ?? request,
            pdf ? MaintenanceAttachmentStage.Invoice : MaintenanceAttachmentStage.Final, pdf ? "factura.pdf" : "foto.png", "Nota", pdf ? new MemoryStream(Pdf()) : Png(), default);
        async Task Sql(string sql, string? connection = null)
        {
            await using var pg = new NpgsqlConnection(connection ?? e.F.Connection); await pg.OpenAsync();
            await using var command = new NpgsqlCommand(sql, pg); await command.ExecuteNonQueryAsync();
        }
        async Task Nothing(int files = 0)
        {
            await using var db = e.F.Db();
            Assert.Equal(0, await db.MaintenanceAttachments.CountAsync());
            Assert.Equal(0, await db.Operations.CountAsync(x => x.Action == "MaintenanceAttachmentAdded"));
            Assert.Equal("Dato ya guardado", (await db.Maintenances.SingleAsync()).Diagnosis);
            Assert.Equal(files, e.Storage.Data.Count);
        }
        var kill = $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname='{e.F.Database}' AND pid<>pg_backend_pid()";

        // 1. The storage does not answer.
        e.Storage.Before = () => throw new PhotoException("Almacenamiento caído.", 502);
        Assert.Equal(502, (await Assert.ThrowsAsync<PhotoException>(() => Upload())).Status);
        await Nothing(); e.Storage.Before = null;

        // 2. It stored the file but the confirmation was lost.
        e.Storage.After = () => throw new HttpRequestException("Respuesta perdida");
        await Assert.ThrowsAsync<HttpRequestException>(() => Upload());
        await Nothing(); e.Storage.After = null;

        // 3. The file is stored and the database rejects the record.
        await Sql("CREATE FUNCTION fail_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'sin espacio'; END $$; CREATE TRIGGER fail_test BEFORE INSERT ON maintenance_attachments FOR EACH ROW EXECUTE FUNCTION fail_test()");
        await Assert.ThrowsAnyAsync<Exception>(() => Upload());
        await Nothing(); await Sql("DROP TRIGGER fail_test ON maintenance_attachments; DROP FUNCTION fail_test()");

        // 4. The database connection is cut right after storing.
        e.Storage.After = () => Sql(kill, e.F.Admin);
        await Assert.ThrowsAnyAsync<Exception>(() => Upload());
        await Nothing(); e.Storage.After = null;

        // 5. The database stays unavailable: the file cannot be judged, so it is kept and noted; the retry recovers it.
        e.Storage.After = async () => { await Sql($"ALTER DATABASE \"{e.F.Database}\" ALLOW_CONNECTIONS false", e.F.Admin); await Sql(kill, e.F.Admin); };
        await Assert.ThrowsAnyAsync<Exception>(() => Upload());
        Assert.Single(e.Storage.Data);
        await Sql($"ALTER DATABASE \"{e.F.Database}\" ALLOW_CONNECTIONS true", e.F.Admin); NpgsqlConnection.ClearAllPools(); e.Storage.After = null;
        await Nothing(1); Assert.Equal("Removing,Removing,Removing,Removing,Sending".Split(',').Length, (await e.Uploads()).Split(',').Length);
        Assert.Contains("Sending", await e.Uploads()); e.Restart(); // The note survives a restart, so the retry recovers the stored file.

        // The user retries the same file: one evidence, one audit row, one file, the original content.
        var saved = await Upload();
        Assert.Equal((request, false), (saved.Id, saved.AlreadyExisted));
        Assert.True((await Upload()).AlreadyExisted);
        Assert.Single(e.Storage.Data); Assert.Contains("Confirmed", await e.Uploads()); Assert.DoesNotContain("Sending", await e.Uploads());
        e.Time.Now += TimeSpan.FromHours(25); await e.Journal.SweepAsync(); Assert.Single(e.Storage.Data); Assert.DoesNotContain("Removing", await e.Uploads());
        var detail = await e.Detail(id);
        Assert.Equal("Nota", Assert.Single(detail.Attachments).Note);
        Assert.Single(detail.History, x => x.Action == "Evidencia adjuntada");
        var read = await e.Attachments.ReadAsync(new ClaimsPrincipal(), id, saved.Id, false, default);
        Assert.Equal(pdf ? "application/pdf" : "image/png", read.ContentType);
        if (pdf) Assert.Equal(Pdf(), read.Bytes);
    }

    [CategoryLocalFact]
    public async Task AbandonedFilesAreRemovedLaterAndConfirmedOnesNever()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var id = (await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today))).MaintenanceId;
        Task<MaintenanceUploadResult> Upload(Guid request, SKColor color) => e.Attachments.UploadAsync(new ClaimsPrincipal(), id, request, MaintenanceAttachmentStage.Final, "f.png", null, Png(color), default);
        // The storage fails after writing and also when asked to remove: the file stays noted, and the next pass removes it.
        e.Storage.After = () => throw new HttpRequestException(); e.Storage.Deleting = () => throw new HttpRequestException();
        await Assert.ThrowsAsync<HttpRequestException>(() => Upload(Guid.NewGuid(), SKColors.Red));
        Assert.Single(e.Storage.Data); Assert.Equal("Removing", await e.Uploads());
        e.Storage.After = e.Storage.Deleting = null;
        var good = await Upload(Guid.NewGuid(), SKColors.Blue);
        e.Restart(); e.Time.Now += TimeSpan.FromHours(24);
        Assert.Equal(0, await e.Journal.SweepAsync()); Assert.Equal(2, e.Storage.Data.Count);
        e.Time.Now += TimeSpan.FromMinutes(1); Assert.Equal(1, await e.Journal.SweepAsync()); Assert.Equal("Confirmed,Removed", await e.Uploads());
        Assert.EndsWith(good.Id.ToString("N"), Assert.Single(e.Storage.Data).Key);

        // The same photo from two requests at once: one evidence and one file, whichever wins.
        var twice = await Task.WhenAll(Upload(Guid.NewGuid(), SKColors.Green), Upload(Guid.NewGuid(), SKColors.Green));
        Assert.Equal(twice[0].Id, twice[1].Id);
        // Another service instance attaches the same content while this one is still sending it.
        var rival = new MaintenanceAttachmentService(e.F.Factory, e.PhotoAccess, e.Storage, new PhotoWorkGate(), e.F.Config, e.Journal);
        Guid won = Guid.Empty;
        e.Storage.After = async () =>
        {
            e.Storage.After = null;
            won = (await rival.UploadAsync(new ClaimsPrincipal(), id, Guid.NewGuid(), MaintenanceAttachmentStage.Final, "f.png", null, Png(SKColors.Black), default)).Id;
        };
        var lost = await Upload(Guid.NewGuid(), SKColors.Black);
        Assert.Equal((won, true), (lost.Id, lost.AlreadyExisted));

        // Cancelled while the file was travelling: rejected, without a leftover file.
        e.Storage.After = async () => { e.Storage.After = null; await e.Service.CancelAsync(new(Guid.NewGuid(), id, (await e.Detail(id)).Revision, "Se retiró el activo")); };
        await Assert.ThrowsAsync<PhotoException>(() => Upload(Guid.NewGuid(), SKColors.White));
        // Exactly one stored file per confirmed evidence.
        await using var db = e.F.Db();
        Assert.Equal((await db.MaintenanceAttachments.Select(x => x.StorageId).ToListAsync()).Order(), e.Storage.Data.Keys.Order());
        Assert.Equal(3, e.Storage.Data.Count);
    }

    [CategoryLocalFact]
    public async Task ConcurrentUploadsCannotBothTakeTheLastSlot()
    {
        await using var e = await Env.Create();
        var id = (await e.Service.ScheduleAsync(new(Guid.NewGuid(), await e.Asset(e.Chairs), MaintenanceType.Preventive, e.Today))).MaintenanceId;
        Task<MaintenanceUploadResult> Send(MaintenanceAttachmentService service, byte n) => service.UploadAsync(new ClaimsPrincipal(), id,
            Guid.NewGuid(), MaintenanceAttachmentStage.During, "f.png", null, Png(new SKColor(n, 0, 0)), default);
        for (byte i = 0; i < MaintenanceAttachmentService.MaxPerMaintenance - 1; i++) await Send(e.Attachments, i);
        var rival = new MaintenanceAttachmentService(e.F.Factory, e.PhotoAccess, e.Storage, new PhotoWorkGate(), e.F.Config, e.Journal);
        e.Storage.After = async () => { e.Storage.After = null; await Send(rival, 200); };
        var error = await Assert.ThrowsAsync<PhotoException>(() => Send(e.Attachments, 250));
        Assert.Contains("60 evidencias", error.Message);
        Assert.Equal(60, (await e.Detail(id)).Attachments.Count());
        Assert.Equal(60, e.Storage.Data.Count);
    }

    [CategoryLocalTheory, InlineData(false), InlineData(true)]
    public async Task ARestartDuringAnUploadLeavesNoLooseFileAndNoFalseEvidence(bool stored)
    {
        await using var e = await Env.Create();
        var id = (await e.Service.ScheduleAsync(new(Guid.NewGuid(), await e.Asset(e.Chairs), MaintenanceType.Preventive, e.Today))).MaintenanceId;
        Task<MaintenanceUploadResult> Upload(Guid request, SKColor color) => e.Attachments.UploadAsync(new ClaimsPrincipal(), id, request, MaintenanceAttachmentStage.During, "f.png", null, Png(color), default);
        var valid = await Upload(Guid.NewGuid(), SKColors.Blue);
        // The server stops while the file travels, before or after it reaches the storage.
        var request = Guid.NewGuid(); var reached = new TaskCompletionSource(); var never = new TaskCompletionSource();
        Func<Task> stop = async () => { reached.SetResult(); await never.Task; };
        if (stored) e.Storage.After = stop; else e.Storage.Before = stop;
        var interrupted = Upload(request, SKColors.Red);
        await reached.Task; Assert.Equal("Confirmed,Sending", await e.Uploads()); // Noted before the file was complete.
        await e.CutSessions(); NpgsqlConnection.ClearAllPools(); e.Storage.Before = e.Storage.After = null; e.Restart();
        Assert.Equal(stored ? 2 : 1, e.Storage.Data.Count);

        Assert.Equal(0, await e.Journal.SweepAsync()); Assert.Equal(stored ? 2 : 1, e.Storage.Data.Count); // Recent: it could still be retried.
        e.Time.Now += TimeSpan.FromHours(24);
        Assert.Equal(0, await e.Journal.SweepAsync()); Assert.Contains("Sending", await e.Uploads());
        e.Time.Now += TimeSpan.FromMinutes(1);
        Assert.Equal(1, await e.Journal.SweepAsync()); Assert.Equal(0, await e.Journal.SweepAsync());
        Assert.EndsWith(valid.Id.ToString("N"), Assert.Single(e.Storage.Data).Key); Assert.Equal("Confirmed,Removed", await e.Uploads());

        // The interrupted request wakes up very late: it cannot register the file that was removed.
        never.SetResult(); await Assert.ThrowsAnyAsync<Exception>(() => interrupted);
        Assert.Equal(valid.Id, Assert.Single((await e.Detail(id)).Attachments).Id);
        // The same request sent again uses a new key, never the removed one.
        var again = await Upload(request, SKColors.Red); Assert.Equal((request, false), (again.Id, again.AlreadyExisted));
        await using var db = e.F.Db();
        Assert.EndsWith("-2", (await db.MaintenanceAttachments.SingleAsync(x => x.Id == request)).StorageId);
        Assert.Equal((await db.MaintenanceAttachments.Select(x => x.StorageId).ToListAsync()).Order(), e.Storage.Data.Keys.Order());
    }

    [CategoryLocalFact]
    public async Task ConfirmingAndRemovingTheSameFileNeverBothHappen()
    {
        await using var e = await Env.Create();
        var asset = await e.Asset(e.Chairs);
        var id = (await e.Service.ScheduleAsync(new(Guid.NewGuid(), asset, MaintenanceType.Preventive, e.Today))).MaintenanceId;
        var confirmed = 0;
        // Without the request lock on the confirming side: only the state of the note decides, as if that lock had been lost.
        for (var round = 0; round < 60; round++)
        {
            var upload = await e.Journal.OpenAsync(id, Guid.NewGuid(), "pdf", "pdf", default); var hash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            await e.Storage.StoreAsync(upload.StorageId, "pdf", "pdf", Pdf(hash));
            async Task<bool> Confirm()
            {
                await using var db = e.F.Db(); await using var tx = await db.Database.BeginTransactionAsync();
                db.MaintenanceAttachments.Add(new MaintenanceAttachment { Id = upload.RequestId, MaintenanceId = id, EquipmentId = asset, Stage = MaintenanceAttachmentStage.Invoice, Kind = "pdf", Format = "pdf",
                    StorageId = upload.StorageId, StorageVersion = 1, Sha256 = hash, ByteLength = 100, FileName = "f.pdf", UploadedAtUtc = e.Time.Now, UploadedById = Guid.NewGuid() });
                await db.SaveChangesAsync(); await Task.Delay(round % 4);
                if (!await MaintenanceUploadJournal.ConfirmAsync(db, upload.Id, e.Time.Now, default)) return false;
                await tx.CommitAsync(); return true;
            }
            async Task Remove(int wait) { await Task.Delay(wait); await e.Journal.DiscardAsync(upload, true); }
            var saved = Confirm(); await Task.WhenAll(saved, Remove(round % 7), Remove(round % 5));
            if (await saved) confirmed++;
            Assert.Equal(await saved, e.Storage.Data.ContainsKey(upload.StorageId));
        }
        await using var check = e.F.Db();
        Assert.Equal(confirmed, await check.MaintenanceAttachments.CountAsync()); Assert.Equal(confirmed, e.Storage.Data.Count);
        Assert.InRange(confirmed, 1, 59); // Both outcomes were exercised.
        // A note that points outside the evidence folder is impossible, so an asset photo can never be removed by this path.
        await Assert.ThrowsAsync<PostgresException>(() => e.Sql($"INSERT INTO maintenance_uploads VALUES(gen_random_uuid(),gen_random_uuid(),'{id}','inventario/equipos/x','image','jpg','Sending',now(),NULL,0,NULL)"));
    }

    [CategoryLocalFact]
    public async Task ThePeriodicPassRemovesOldLeftoversAndStopsWhenWritingIsOff()
    {
        await using var e = await Env.Create();
        var id = (await e.Service.ScheduleAsync(new(Guid.NewGuid(), await e.Asset(e.Chairs), MaintenanceType.Preventive, e.Today))).MaintenanceId;
        var left = await e.Journal.OpenAsync(id, Guid.NewGuid(), "pdf", "pdf", default); await e.Storage.StoreAsync(left.StorageId, "pdf", "pdf", Pdf());
        e.Time.Now += TimeSpan.FromHours(25);
        async Task Run(bool writes, bool finished)
        {
            var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Inventory:ProductionWritesEnabled"] = writes ? "true" : "false", ["Inventory:PhotosEnabled"] = "true" }).Build();
            await using var provider = new ServiceCollection().AddScoped(_ => e.Journal).BuildServiceProvider();
            using var sweeper = new MaintenanceUploadSweeper(provider.GetRequiredService<IServiceScopeFactory>(), settings,
                MaintenanceUploadOptions.Default with { FirstPass = TimeSpan.FromMilliseconds(20), Interval = TimeSpan.FromMilliseconds(20) }, NullLogger<MaintenanceUploadSweeper>.Instance);
            await sweeper.StartAsync(default);
            for (var i = 0; i < 100 && (i < 20 || finished && !(await e.Uploads()).Contains("Removed")); i++) await Task.Delay(25);
            await sweeper.StopAsync(default);
        }
        await Run(writes: false, finished: false); Assert.Single(e.Storage.Data); Assert.Equal("Sending", await e.Uploads()); // As during an incident: nothing is touched.
        await Run(writes: true, finished: true); Assert.Empty(e.Storage.Data); Assert.Equal("Removed", await e.Uploads());
    }

    [Fact]
    public async Task LocalStorageNeverKeepsAHalfWrittenFile()
    {
        var folder = Path.Combine(Path.GetTempPath(), "inventariocpr-evidence-" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new InventarioCPR.Infrastructure.Maintenance.LocalMaintenanceStorage(folder);
            var key = MaintenanceAttachmentService.StoragePrefix + "a/b"; var bytes = Pdf();
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => storage.StoreAsync(key, "pdf", "pdf", bytes, cancelled.Token));
            Assert.Empty(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
            await storage.StoreAsync(key, "pdf", "pdf", bytes); await storage.StoreAsync(key, "pdf", "pdf", bytes);
            Assert.Equal(bytes, await storage.ReadAsync(key, "pdf", "pdf", 1));
            await Assert.ThrowsAsync<PhotoException>(() => storage.StoreAsync(key, "pdf", "pdf", Pdf("otro")));
            await Assert.ThrowsAsync<PhotoException>(() => storage.DeleteAsync("inventario/equipos/x", "pdf", "pdf"));
            await storage.DeleteAsync(key, "pdf", "pdf"); await storage.DeleteAsync(key, "pdf", "pdf");
            Assert.Empty(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [CategoryLocalFact]
    public async Task ReviewedScriptMatchesTheMigrationAndIsRepeatable()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create(false);
        await using var db = f.Db();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261218152251_InventoryColumnPreferences");
        await db.Database.OpenConnectionAsync();
        foreach (var (from, to) in new[] { ("20261218152251_InventoryColumnPreferences", "20261218162649_MaintenanceModule"), ("20261218162649_MaintenanceModule", "20261221144956_MaintenanceUploadJournal") })
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(Source.Root, "InventarioCPR", "Infrastructure", "Persistence", "Migrations", to[15..] + ".review.sql"));
            ReviewedScript.AssertSame(migrator.GenerateScript(from, to, MigrationsSqlGenerationOptions.Idempotent), sql);
            await using var command = new NpgsqlCommand(sql, (NpgsqlConnection)db.Database.GetDbConnection()); await command.ExecuteNonQueryAsync(); await command.ExecuteNonQueryAsync();
        }
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(6, await db.MaintenanceFrequencies.CountAsync());
    }
}
