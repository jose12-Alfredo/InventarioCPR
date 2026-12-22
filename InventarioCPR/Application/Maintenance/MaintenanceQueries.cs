using System.Text.Json;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Maintenance;

/// <summary>Read side of the maintenance module. Everything is computed from the database; nothing is cached.</summary>
public sealed class MaintenanceQueries(IDbContextFactory<InventoryDbContext> contexts, IInventoryAccess access, TimeProvider? clock = null)
{
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    public DateOnly Today => MaintenanceSchedule.Today(time.GetUtcNow());

    // ---- Filters -------------------------------------------------------------------------------------------------------

    public static IQueryable<Equipment> ApplyAssetFilter(InventoryDbContext db, IQueryable<Equipment> query, MaintenanceFilter? filter)
    {
        if (filter is null) return query;
        if (InventorySearchText(filter.Search) is { } search)
            query = query.Where(x => EF.Functions.ILike(x.Code, search, "\\") || EF.Functions.ILike(x.Name, search, "\\") ||
                (x.SerialNumber != null && EF.Functions.ILike(x.SerialNumber, search, "\\")));
        if (filter.OwnerCompanyId is { } owner) query = query.Where(x => x.OwnerCompanyId == owner);
        if (filter.UsingCompanyId is { } user) query = query.Where(x => x.UsingCompanyId == user);
        if (filter.CategoryId is { } category) query = query.Where(x => x.CategoryId == category || x.Category.ParentId == category);
        if (filter.AreaId is { } area)
            query = query.Where(x => db.Custodies.Any(c => c.EquipmentId == x.Id && c.EndedAtUtc == null && c.Worker.AreaId == area) ||
                (!db.Custodies.Any(c => c.EquipmentId == x.Id && c.EndedAtUtc == null) && x.OwnerAreaId == area));
        if (filter.WorkerId is { } worker) query = query.Where(x => db.Custodies.Any(c => c.EquipmentId == x.Id && c.EndedAtUtc == null && c.WorkerId == worker));
        return query;
    }

    private static string? InventorySearchText(string? text)
    {
        var clean = text?.Trim();
        if (string.IsNullOrEmpty(clean)) return null;
        if (clean.Length > 100) clean = clean[..100];
        return "%" + clean.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    }

    private IQueryable<MaintenanceRecord> Records(InventoryDbContext db, MaintenanceFilter? filter)
    {
        var assets = ApplyAssetFilter(db, db.Equipment, filter);
        var query = db.Maintenances.AsNoTracking().Where(r => assets.Any(e => e.Id == r.EquipmentId));
        if (filter?.Type is { } type) query = query.Where(r => r.Type == type);
        var today = Today;
        query = filter?.Status switch
        {
            MaintenanceStatusFilter.Pending => query.Where(r => r.Status == MaintenanceStatus.Pending && r.ScheduledDate >= today),
            MaintenanceStatusFilter.Overdue => query.Where(r => r.Status == MaintenanceStatus.Pending && r.ScheduledDate < today),
            MaintenanceStatusFilter.InProgress => query.Where(r => r.Status == MaintenanceStatus.InProgress),
            MaintenanceStatusFilter.Completed => query.Where(r => r.Status == MaintenanceStatus.Completed),
            MaintenanceStatusFilter.Cancelled => query.Where(r => r.Status == MaintenanceStatus.Cancelled),
            null or "" => query,
            _ => throw new InventoryValidationException("Estado de filtro inválido.")
        };
        return query;
    }

    private static IOrderedQueryable<MaintenanceRecord> Sort(InventoryDbContext db, IQueryable<MaintenanceRecord> query, string sort, bool descending)
    {
        IOrderedQueryable<MaintenanceRecord> ordered = sort switch
        {
            "code" => descending ? query.OrderByDescending(r => r.Equipment.CodeNormalized) : query.OrderBy(r => r.Equipment.CodeNormalized),
            "name" => descending ? query.OrderByDescending(r => r.Equipment.Name) : query.OrderBy(r => r.Equipment.Name),
            "category" => descending ? query.OrderByDescending(r => r.Equipment.Category.Name) : query.OrderBy(r => r.Equipment.Category.Name),
            "owner" => descending ? query.OrderByDescending(r => r.Equipment.OwnerCompany!.Name) : query.OrderBy(r => r.Equipment.OwnerCompany!.Name),
            "type" => descending ? query.OrderByDescending(r => r.Type) : query.OrderBy(r => r.Type),
            "status" => descending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
            "completed" => descending ? query.OrderByDescending(r => r.CompletedDate) : query.OrderBy(r => r.CompletedDate),
            "last" => descending
                ? query.OrderByDescending(r => db.Maintenances.Where(m => m.EquipmentId == r.EquipmentId && m.Status == MaintenanceStatus.Completed).Max(m => m.CompletedDate))
                : query.OrderBy(r => db.Maintenances.Where(m => m.EquipmentId == r.EquipmentId && m.Status == MaintenanceStatus.Completed).Max(m => m.CompletedDate)),
            _ => descending ? query.OrderByDescending(r => r.ScheduledDate) : query.OrderBy(r => r.ScheduledDate)
        };
        return ordered.ThenBy(r => r.Number);
    }

    public const string UnknownContext = "Sin información histórica";

    private async Task<List<MaintenanceRow>> Rows(InventoryDbContext db, IQueryable<MaintenanceRecord> query, CancellationToken ct)
    {
        var today = Today;
        var raw = await query.Select(r => new
        {
            r.Id, r.Number, r.EquipmentId, r.Equipment.Code, r.Equipment.Name, r.Type, r.Status, r.ScheduledDate, r.OriginalScheduledDate,
            r.CompletedDate, r.StartedDate, r.Revision, r.CategoryName, r.OwnerCompanyName, r.UsingCompanyName, r.AreaName, r.ResponsibleName,
            r.ContextCompaniesKnown, r.ContextCustodyKnown,
            Category = r.Equipment.Category.Parent == null ? r.Equipment.Category.Name : r.Equipment.Category.Parent.Name + " › " + r.Equipment.Category.Name,
            Owner = r.Equipment.OwnerCompany == null ? null : r.Equipment.OwnerCompany.Name,
            Using = r.Equipment.UsingCompany == null ? null : r.Equipment.UsingCompany.Name,
            OwnArea = r.Equipment.OwnerArea == null ? null : r.Equipment.OwnerArea.Name,
            Custody = db.Custodies.Where(c => c.EquipmentId == r.EquipmentId && c.EndedAtUtc == null)
                .Select(c => new { c.Worker.Name, Area = c.Worker.Area == null ? null : c.Worker.Area.Name }).FirstOrDefault(),
            Last = db.Maintenances.Where(m => m.EquipmentId == r.EquipmentId && m.Status == MaintenanceStatus.Completed).Max(m => m.CompletedDate),
            Cost = r.Costs.Where(c => !c.IsVoided).Sum(c => (decimal?)c.Subtotal) ?? 0m
        }).ToListAsync(ct);
        // Started or finished work shows the context copied on its start date (never today's data in its place);
        // pending work shows the asset as it is today. A part the system had no records for reads «Sin información histórica».
        return raw.Select(x =>
        {
            var historical = x.StartedDate is not null || x.Status == MaintenanceStatus.Cancelled;
            string? Known(bool known, string? value) => known ? value : UnknownContext;
            return new MaintenanceRow(x.Id, MaintenanceSchedule.Reference(x.Number), x.EquipmentId, x.Code, x.Name,
                historical && x.CategoryName != "" ? x.CategoryName : x.Category,
                historical ? Known(x.ContextCompaniesKnown, x.OwnerCompanyName) : x.Owner, historical ? Known(x.ContextCompaniesKnown, x.UsingCompanyName) : x.Using,
                historical ? Known(x.ContextCustodyKnown, x.AreaName) : x.Custody is null ? x.OwnArea : x.Custody.Area,
                historical ? Known(x.ContextCustodyKnown, x.ResponsibleName) : x.Custody?.Name,
                x.Type, x.Status, x.Last, x.ScheduledDate, x.OriginalScheduledDate, x.CompletedDate, x.Revision,
                MaintenanceSchedule.IsOverdue(x.Status, x.ScheduledDate, today), MaintenanceSchedule.IsLate(x.Type, x.Status, x.ScheduledDate, today), x.Cost);
        }).ToList();
    }

    // ---- Period statistics ---------------------------------------------------------------------------------------------

    private async Task<Dictionary<(int Year, int Month), MaintenancePeriodStats>> Periods(InventoryDbContext db, MaintenanceFilter? filter,
        DateOnly from, DateOnly to, CancellationToken ct)
    {
        var today = Today;
        var baseFilter = filter is null ? null : filter with { Status = null };
        var records = Records(db, baseFilter);
        var counts = await records.Where(r => r.ScheduledDate >= from && r.ScheduledDate <= to)
            .GroupBy(r => new { r.ScheduledDate.Year, r.ScheduledDate.Month, r.Status, Past = r.ScheduledDate < today })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Status, g.Key.Past, Count = g.Count() }).ToListAsync(ct);
        var costs = await db.MaintenanceCosts.AsNoTracking().Where(c => !c.IsVoided && records.Any(r => r.Id == c.MaintenanceId))
            .Select(c => new { Date = c.Maintenance.CompletedDate ?? c.Maintenance.StartedDate ?? c.Maintenance.ScheduledDate, c.Subtotal })
            .Where(c => c.Date >= from && c.Date <= to)
            .GroupBy(c => new { c.Date.Year, c.Date.Month }).Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.Subtotal) }).ToListAsync(ct);
        var result = new Dictionary<(int, int), MaintenancePeriodStats>();
        for (var month = new DateOnly(from.Year, from.Month, 1); month <= to; month = month.AddMonths(1))
        {
            var rows = counts.Where(x => x.Year == month.Year && x.Month == month.Month).ToList();
            int Count(MaintenanceStatus status, bool? past = null) => rows.Where(x => x.Status == status && (past is null || x.Past == past)).Sum(x => x.Count);
            var cancelled = Count(MaintenanceStatus.Cancelled);
            var completed = Count(MaintenanceStatus.Completed);
            var scheduled = rows.Sum(x => x.Count) - cancelled;
            result[(month.Year, month.Month)] = new MaintenancePeriodStats(scheduled, Count(MaintenanceStatus.Pending, false),
                Count(MaintenanceStatus.InProgress), completed, cancelled, Count(MaintenanceStatus.Pending, true),
                MaintenanceSchedule.Compliance(completed, scheduled),
                costs.Where(x => x.Year == month.Year && x.Month == month.Month).Sum(x => x.Total));
        }
        return result;
    }

    public async Task<IReadOnlyList<MaintenanceMonthStats>> YearAsync(int year, MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var periods = await Periods(db, filter, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), ct);
        return Enumerable.Range(1, 12).Select(m => new MaintenanceMonthStats(m, periods[(year, m)])).ToList();
    }

    private static void CheckYear(int year)
    {
        if (year is < 2000 or > 2100) throw new InventoryValidationException("Seleccione un año entre 2000 y 2100.");
    }

    public async Task<MaintenanceSummary> SummaryAsync(int year, int month, MaintenanceFilter? filter = null, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        if (month is < 1 or > 12) throw new InventoryValidationException("Mes inválido.");
        await using var db = await contexts.CreateDbContextAsync(ct);
        var today = Today;
        var periods = await Periods(db, filter, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), ct);
        var records = Records(db, filter is null ? null : filter with { Status = null });
        var overdue = await records.CountAsync(r => r.Status == MaintenanceStatus.Pending && r.ScheduledDate < today, ct);
        var inProgress = await records.CountAsync(r => r.Status == MaintenanceStatus.InProgress, ct);
        var first = new DateOnly(year, month, 1);
        var overdueBefore = await Backlog(db, filter, MaintenanceListScope.OverdueBefore, first).CountAsync(ct);
        var inProgressBefore = await Backlog(db, filter, MaintenanceListScope.InProgressBefore, first).CountAsync(ct);
        var unplanned = (await UnplannedCore(db, filter, ct)).Count;
        var yearRecords = records.Where(r => r.ScheduledDate.Year == year && r.Status != MaintenanceStatus.Cancelled);
        var byCompany = await yearRecords.GroupBy(r => r.OwnerCompanyName).Select(g => new { g.Key, Count = g.Count(),
            Done = g.Count(x => x.Status == MaintenanceStatus.Completed) }).OrderByDescending(x => x.Count).Take(8).ToListAsync(ct);
        var byType = await yearRecords.GroupBy(r => r.Type).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        return new MaintenanceSummary(year, month, periods[(year, month)], overdueBefore, inProgressBefore, overdue, inProgress, unplanned, periods.Values.Sum(x => x.Cost),
            Enumerable.Range(1, 12).Select(m => new MaintenanceMonthStats(m, periods[(year, m)])).ToList(),
            byCompany.Select(x => new MaintenanceChartItem(x.Key ?? "Sin empresa propietaria", x.Count, x.Done)).ToList(),
            Enum.GetValues<MaintenanceType>().Select(t => new MaintenanceChartItem(MaintenanceSchedule.Label(t), byType.Where(x => x.Key == t).Sum(x => x.Count))).ToList());
    }

    // ---- Monthly plan --------------------------------------------------------------------------------------------------

    public async Task<MaintenancePage> MonthAsync(MaintenanceListQuery q, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(q.Year);
        if (q.Month is < 1 or > 12) throw new InventoryValidationException("Mes inválido.");
        var size = Math.Clamp(q.PageSize, 10, 100); var page = Math.Max(0, q.Page);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var (first, last) = MaintenanceSchedule.Month(q.Year, q.Month);
        var stats = (await Periods(db, q.Filter, first, last, ct))[(q.Year, q.Month)];
        var overdueCount = await Backlog(db, q.Filter, MaintenanceListScope.OverdueBefore, first).CountAsync(ct);
        var inProgressCount = await Backlog(db, q.Filter, MaintenanceListScope.InProgressBefore, first).CountAsync(ct);
        var unplanned = await UnplannedCore(db, q.Filter, ct);
        var projected = await ProjectCore(db, q.Filter, first, last, ct);
        if (q.Scope == MaintenanceListScope.Unplanned)
        {
            var slice = unplanned.Skip(page * size).Take(size).ToList();
            return new MaintenancePage([], await UnplannedRows(db, slice, ct), unplanned.Count, page, size, stats, overdueCount, unplanned.Count, [], projected.Count, inProgressCount);
        }
        if (q.Scope == MaintenanceListScope.Projected)
            return new MaintenancePage([], [], projected.Count, page, size, stats, overdueCount, unplanned.Count,
                await ProjectedRows(db, projected.Skip(page * size).Take(size).ToList(), ct), projected.Count, inProgressCount);
        var query = IsBacklog(q.Scope) ? Backlog(db, q.Filter, q.Scope, first)
            : Records(db, q.Filter).Where(r => r.ScheduledDate >= first && r.ScheduledDate <= last);
        var total = await query.CountAsync(ct);
        var rows = await Rows(db, Sort(db, query, q.Sort, q.Descending).Skip(page * size).Take(size), ct);
        return new MaintenancePage(rows, [], total, page, size, stats, overdueCount, unplanned.Count, [], projected.Count, inProgressCount);
    }

    private static bool IsBacklog(MaintenanceListScope scope) => scope is MaintenanceListScope.OverdueBefore or MaintenanceListScope.InProgressBefore;

    /// <summary>Open work of the months before <paramref name="first"/>. The status filter does not apply: the scope already is a status.</summary>
    private IQueryable<MaintenanceRecord> Backlog(InventoryDbContext db, MaintenanceFilter? filter, MaintenanceListScope scope, DateOnly first)
    {
        var today = Today;
        var earlier = Records(db, filter is null ? null : filter with { Status = null }).Where(r => r.ScheduledDate < first);
        return scope == MaintenanceListScope.InProgressBefore
            ? earlier.Where(r => r.Status == MaintenanceStatus.InProgress)
            : earlier.Where(r => r.Status == MaintenanceStatus.Pending && r.ScheduledDate < today);
    }

    /// <summary>The assets of one month of the annual plan, asked for only when that month is opened.</summary>
    public async Task<MaintenanceMonthDetail> MonthDetailAsync(int year, int month, MaintenanceFilter? filter, int take = 20, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        if (month is < 1 or > 12) throw new InventoryValidationException("Mes inválido.");
        take = Math.Clamp(take, 1, 100);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var (first, last) = MaintenanceSchedule.Month(year, month);
        // Cancelled ones are not part of the month's «Programados», so the list and its figures always match.
        var query = Records(db, filter is null ? null : filter with { Status = null })
            .Where(r => r.ScheduledDate >= first && r.ScheduledDate <= last && r.Status != MaintenanceStatus.Cancelled);
        var total = await query.CountAsync(ct);
        var rows = await Rows(db, Sort(db, query, "date", false).Take(take), ct);
        var projected = await ProjectCore(db, filter, first, last, ct);
        return new MaintenanceMonthDetail(rows, total, await ProjectedRows(db, projected.Take(take).ToList(), ct), projected.Count);
    }

    // ---- Projections ---------------------------------------------------------------------------------------------------
    // Pure reads: calculated on every request from the open preventive and the current policy. Nothing here reaches Records/Periods.

    private sealed record Projection(Guid EquipmentId, string CodeNormalized, DateOnly Date, EffectivePolicy Policy, Guid SourceId, long SourceNumber, DateOnly SourceDate);

    private async Task<List<Projection>> ProjectCore(InventoryDbContext db, MaintenanceFilter? filter, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var today = Today;
        // Projections are preventives without a status: filtering by another type leaves none; the status filter does not apply.
        if (to <= today || filter?.Type is { } type && type != MaintenanceType.Preventive) return [];
        var assets = ApplyAssetFilter(db, MaintenanceEligibility.Eligible(db.Equipment), filter);
        var open = await db.Maintenances.AsNoTracking().Where(m => m.Type == MaintenanceType.Preventive &&
                (m.Status == MaintenanceStatus.Pending || m.Status == MaintenanceStatus.InProgress) && assets.Any(e => e.Id == m.EquipmentId))
            .Select(m => new { m.Id, m.Number, m.EquipmentId, m.Equipment.CategoryId, m.Equipment.CodeNormalized, m.Status, m.ScheduledDate, m.OriginalScheduledDate })
            .ToListAsync(ct);
        if (open.Count == 0) return [];
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, null, ct);
        var result = new List<Projection>();
        foreach (var m in open)
        {
            var policy = resolver.ForAsset(m.EquipmentId, m.CategoryId);
            if (!policy.Periodic) continue;
            foreach (var date in MaintenanceSchedule.Project(m.OriginalScheduledDate, m.ScheduledDate, m.Status, today, policy.IntervalValue!.Value, policy.Unit!.Value, policy.Basis, from, to))
                result.Add(new Projection(m.EquipmentId, m.CodeNormalized, date, policy, m.Id, m.Number, m.ScheduledDate));
        }
        return result.OrderBy(x => x.Date).ThenBy(x => x.CodeNormalized, StringComparer.Ordinal).ToList();
    }

    private static async Task<IReadOnlyList<ProjectedMaintenance>> ProjectedRows(InventoryDbContext db, List<Projection> slice, CancellationToken ct)
    {
        var ids = slice.Select(x => x.EquipmentId).Distinct().ToList();
        var raw = await db.Equipment.AsNoTracking().Where(e => ids.Contains(e.Id)).Select(e => new
        {
            e.Id, e.Code, e.Name,
            Category = e.Category.Parent == null ? e.Category.Name : e.Category.Parent.Name + " › " + e.Category.Name,
            Owner = e.OwnerCompany == null ? null : e.OwnerCompany.Name, Using = e.UsingCompany == null ? null : e.UsingCompany.Name,
            OwnArea = e.OwnerArea == null ? null : e.OwnerArea.Name,
            Custody = db.Custodies.Where(c => c.EquipmentId == e.Id && c.EndedAtUtc == null)
                .Select(c => new { c.Worker.Name, Area = c.Worker.Area == null ? null : c.Worker.Area.Name }).FirstOrDefault()
        }).ToDictionaryAsync(x => x.Id, ct);
        return slice.Where(x => raw.ContainsKey(x.EquipmentId)).Select(x =>
        {
            var e = raw[x.EquipmentId];
            return new ProjectedMaintenance(e.Id, e.Code, e.Name, e.Category, e.Owner, e.Using, e.Custody is null ? e.OwnArea : e.Custody.Area, e.Custody?.Name,
                x.Date, x.Policy.Describe(), x.SourceId, MaintenanceSchedule.Reference(x.SourceNumber), x.SourceDate);
        }).ToList();
    }

    /// <summary>Projected preventives of each month (January first).</summary>
    public async Task<IReadOnlyList<int>> ProjectedByMonthAsync(int year, MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        await using var db = await contexts.CreateDbContextAsync(ct);
        return ByMonth(await ProjectCore(db, filter, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), ct));
    }

    private static int[] ByMonth(List<Projection> projections)
    {
        var months = new int[12];
        foreach (var x in projections) months[x.Date.Month - 1]++;
        return months;
    }

    public async Task<IReadOnlyList<ProjectedMaintenance>> ProjectedRowsAsync(int year, MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var all = await ProjectCore(db, filter, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), ct);
        var rows = new List<ProjectedMaintenance>();
        foreach (var chunk in all.Take(ExportLimit).Chunk(500)) rows.AddRange(await ProjectedRows(db, chunk.ToList(), ct));
        return rows;
    }

    /// <summary>Annual calendar: every preventive of the year by asset, real ones and projections side by side.</summary>
    public async Task<AnnualPlan> YearPlanAsync(int year, MaintenanceFilter? filter, int page = 0, int pageSize = 20, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        var size = Math.Clamp(pageSize, 10, 100); page = Math.Max(0, page);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var today = Today;
        DateOnly from = new(year, 1, 1), to = new(year, 12, 31);
        var projections = await ProjectCore(db, filter, from, to, ct);
        var byMonth = ByMonth(projections);
        var without = (await UnplannedCore(db, filter, ct)).Count(x => x.Policy.Periodic);
        var records = filter?.Type is { } type && type != MaintenanceType.Preventive ? null
            : Records(db, filter is null ? null : filter with { Status = null })
                .Where(r => r.Type == MaintenanceType.Preventive && r.Status != MaintenanceStatus.Cancelled && r.ScheduledDate >= from && r.ScheduledDate <= to);
        var withRecords = records is null ? [] : await records.Select(r => new { r.EquipmentId, r.Equipment.CodeNormalized }).Distinct().ToListAsync(ct);
        var assets = withRecords.Select(x => (x.EquipmentId, x.CodeNormalized)).Concat(projections.Select(x => (x.EquipmentId, x.CodeNormalized))).Distinct()
            .OrderBy(x => x.CodeNormalized, StringComparer.Ordinal).ToList();
        var ids = assets.Skip(page * size).Take(size).Select(x => x.EquipmentId).ToList();
        var real = records is null ? [] : await records.Where(r => ids.Contains(r.EquipmentId))
            .Select(r => new { r.EquipmentId, r.Id, r.Number, r.Status, r.ScheduledDate, r.CompletedDate }).ToListAsync(ct);
        var info = await db.Equipment.AsNoTracking().Where(e => ids.Contains(e.Id)).Select(e => new
        {
            e.Id, e.Code, e.Name, e.CategoryId,
            Category = e.Category.Parent == null ? e.Category.Name : e.Category.Parent.Name + " › " + e.Category.Name,
            Responsible = db.Custodies.Where(c => c.EquipmentId == e.Id && c.EndedAtUtc == null).Select(c => c.Worker.Name).FirstOrDefault()
        }).ToDictionaryAsync(x => x.Id, ct);
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, ids, ct);
        var rows = ids.Where(info.ContainsKey).Select(id =>
        {
            var e = info[id];
            var entries = real.Where(r => r.EquipmentId == id).OrderBy(r => r.Number).Select(r => new AnnualPlanEntry(r.ScheduledDate, r.Id,
                    MaintenanceSchedule.Reference(r.Number), r.Status, MaintenanceSchedule.IsOverdue(r.Status, r.ScheduledDate, today),
                    MaintenanceSchedule.IsLate(r.Status, r.ScheduledDate, today), r.CompletedDate))
                .Concat(projections.Where(p => p.EquipmentId == id).Select(p => new AnnualPlanEntry(p.Date))).OrderBy(x => x.Date).ToList();
            return new AnnualPlanRow(id, e.Code, e.Name, e.Category, e.Responsible, resolver.ForAsset(id, e.CategoryId).Describe(), entries);
        }).ToList();
        return new AnnualPlan(rows, assets.Count, page, size, byMonth, without);
    }

    private sealed record UnplannedCandidate(Guid Id, Guid CategoryId, EffectivePolicy Policy);

    /// <summary>Eligible assets without an open preventive whose policy is not «Sin mantenimiento periódico».</summary>
    private async Task<List<UnplannedCandidate>> UnplannedCore(InventoryDbContext db, MaintenanceFilter? filter, CancellationToken ct)
    {
        var assets = await ApplyAssetFilter(db, MaintenanceEligibility.Eligible(db.Equipment.AsNoTracking()), filter is null ? null : filter with { Status = null, Type = null })
            .Where(e => !db.Maintenances.Any(m => m.EquipmentId == e.Id && m.Type == MaintenanceType.Preventive &&
                (m.Status == MaintenanceStatus.Pending || m.Status == MaintenanceStatus.InProgress)))
            .OrderBy(e => e.CodeNormalized).Select(e => new { e.Id, e.CategoryId }).ToListAsync(ct);
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, null, ct);
        return assets.Select(a => new UnplannedCandidate(a.Id, a.CategoryId, resolver.ForAsset(a.Id, a.CategoryId)))
            .Where(a => a.Policy.Mode != MaintenanceFrequencyMode.None).ToList();
    }

    private async Task<IReadOnlyList<UnplannedAssetRow>> UnplannedRows(InventoryDbContext db, List<UnplannedCandidate> slice, CancellationToken ct)
    {
        var ids = slice.Select(x => x.Id).ToList();
        var raw = await db.Equipment.AsNoTracking().Where(e => ids.Contains(e.Id)).Select(e => new
        {
            e.Id, e.Code, e.Name,
            Category = e.Category.Parent == null ? e.Category.Name : e.Category.Parent.Name + " › " + e.Category.Name,
            Owner = e.OwnerCompany == null ? null : e.OwnerCompany.Name, Using = e.UsingCompany == null ? null : e.UsingCompany.Name,
            OwnArea = e.OwnerArea == null ? null : e.OwnerArea.Name,
            Custody = db.Custodies.Where(c => c.EquipmentId == e.Id && c.EndedAtUtc == null)
                .Select(c => new { c.Worker.Name, Area = c.Worker.Area == null ? null : c.Worker.Area.Name }).FirstOrDefault(),
            Last = db.Maintenances.Where(m => m.EquipmentId == e.Id && m.Status == MaintenanceStatus.Completed).Max(m => m.CompletedDate),
            LastPreventive = db.Maintenances.Where(m => m.EquipmentId == e.Id && m.Status == MaintenanceStatus.Completed &&
                (m.Type == MaintenanceType.Preventive || m.CountsAsPreventive)).OrderByDescending(m => m.CompletedDate).ThenByDescending(m => m.Number)
                .Select(m => new { m.CompletedDate, m.OriginalScheduledDate }).FirstOrDefault()
        }).ToDictionaryAsync(x => x.Id, ct);
        return slice.Where(x => raw.ContainsKey(x.Id)).Select(x =>
        {
            var e = raw[x.Id];
            DateOnly? suggested = null;
            if (x.Policy.Periodic && e.LastPreventive is { } lp)
                suggested = MaintenanceSchedule.Next(x.Policy.Basis == MaintenanceScheduleBasis.ScheduledDate ? lp.OriginalScheduledDate : lp.CompletedDate!.Value,
                    x.Policy.IntervalValue!.Value, x.Policy.Unit!.Value);
            return new UnplannedAssetRow(e.Id, e.Code, e.Name, e.Category, e.Owner, e.Using, e.Custody is null ? e.OwnArea : e.Custody.Area,
                e.Custody?.Name, e.Last, x.Policy.Describe(), suggested);
        }).ToList();
    }

    // ---- Exports (same filters, without paging, bounded) ---------------------------------------------------------------

    public const int ExportLimit = 10000;

    public async Task<IReadOnlyList<MaintenanceRow>> MonthRowsAsync(int year, int month, MaintenanceListScope scope, MaintenanceFilter? filter,
        string sort = "date", bool descending = false, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        CheckYear(year);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var (first, last) = MaintenanceSchedule.Month(year, month);
        var query = IsBacklog(scope) ? Backlog(db, filter, scope, first)
            : Records(db, filter).Where(r => r.ScheduledDate >= first && r.ScheduledDate <= last);
        return await Rows(db, Sort(db, query, sort, descending).Take(ExportLimit), ct);
    }

    public async Task<IReadOnlyList<MaintenanceRow>> OverdueRowsAsync(MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var today = Today;
        var query = Records(db, filter is null ? null : filter with { Status = null }).Where(r => r.Status == MaintenanceStatus.Pending && r.ScheduledDate < today);
        return await Rows(db, Sort(db, query, "date", false).Take(ExportLimit), ct);
    }

    public async Task<IReadOnlyList<MaintenanceRow>> InProgressRowsAsync(MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var query = Records(db, filter is null ? null : filter with { Status = null }).Where(r => r.Status == MaintenanceStatus.InProgress);
        return await Rows(db, Sort(db, query, "date", false).Take(ExportLimit), ct);
    }

    public async Task<IReadOnlyList<UnplannedAssetRow>> UnplannedRowsAsync(MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var all = await UnplannedCore(db, filter, ct);
        var rows = new List<UnplannedAssetRow>();
        foreach (var chunk in all.Take(ExportLimit).Chunk(500)) rows.AddRange(await UnplannedRows(db, chunk.ToList(), ct));
        return rows;
    }

    public async Task<IReadOnlyList<MaintenanceRow>> HistoryRowsAsync(MaintenanceHistoryQuery q, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var query = HistoryQuery(db, q);
        return await Rows(db, Sort(db, query, HistorySort(q), q.Descending).Take(ExportLimit), ct);
    }

    public sealed record CostGroup(string Key, string? Detail, int Maintenances, decimal SpareParts, decimal Labor, decimal External,
        decimal Transport, decimal Other, decimal Total);

    /// <summary>Non-voided costs grouped by asset, owner company (at execution) or category, dated by the work's execution.</summary>
    public async Task<IReadOnlyList<CostGroup>> CostsAsync(string groupBy, DateOnly from, DateOnly to, MaintenanceFilter? filter, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var records = Records(db, filter);
        var lines = await db.MaintenanceCosts.AsNoTracking().Where(c => !c.IsVoided && records.Any(r => r.Id == c.MaintenanceId))
            .Select(c => new
            {
                c.MaintenanceId, c.Kind, c.Subtotal, Date = c.Maintenance.CompletedDate ?? c.Maintenance.StartedDate ?? c.Maintenance.ScheduledDate,
                Asset = c.Maintenance.Equipment.Code, AssetName = c.Maintenance.Equipment.Name,
                Company = c.Maintenance.OwnerCompanyName, Category = c.Maintenance.CategoryName
            })
            .Where(c => c.Date >= from && c.Date <= to).Take(200000).ToListAsync(ct);
        return lines.GroupBy(c => groupBy switch
            {
                "asset" => c.Asset + "\u0001" + c.AssetName,
                "company" => (c.Company ?? "Sin empresa propietaria") + "\u0001",
                _ => (c.Category == "" ? "Sin categoría" : c.Category) + "\u0001"
            })
            .Select(g =>
            {
                var parts = g.Key.Split('\u0001');
                decimal Sum(MaintenanceCostKind kind) => g.Where(x => x.Kind == kind).Sum(x => x.Subtotal);
                return new CostGroup(parts[0], parts[1] == "" ? null : parts[1], g.Select(x => x.MaintenanceId).Distinct().Count(),
                    Sum(MaintenanceCostKind.SparePart), Sum(MaintenanceCostKind.Labor), Sum(MaintenanceCostKind.ExternalService),
                    Sum(MaintenanceCostKind.Transport), Sum(MaintenanceCostKind.Other), g.Sum(x => x.Subtotal));
            }).OrderByDescending(x => x.Total).ThenBy(x => x.Key).ToList();
    }

    // ---- History -------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Without a status the history lists what is closed (completed or cancelled). With a status it lists that state across
    /// every month, which is how «Vencidos» and «En proceso» are consulted regardless of their date.
    /// Dates refer to the completion date when there is one, otherwise to the scheduled date.
    /// </summary>
    private IQueryable<MaintenanceRecord> HistoryQuery(InventoryDbContext db, MaintenanceHistoryQuery q)
    {
        var query = Records(db, q.Filter);
        if (string.IsNullOrEmpty(q.Filter?.Status))
            query = query.Where(r => r.Status == MaintenanceStatus.Completed || r.Status == MaintenanceStatus.Cancelled);
        if (q.From is { } from) query = query.Where(r => (r.CompletedDate ?? r.ScheduledDate) >= from);
        if (q.To is { } to) query = query.Where(r => (r.CompletedDate ?? r.ScheduledDate) <= to);
        return query;
    }

    private static string HistorySort(MaintenanceHistoryQuery q) =>
        q.Sort != "date" ? q.Sort : q.Filter?.Status is null or "" or MaintenanceStatusFilter.Completed or MaintenanceStatusFilter.Cancelled ? "completed" : "date";

    public async Task<MaintenanceHistoryPage> HistoryAsync(MaintenanceHistoryQuery q, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        var size = Math.Clamp(q.PageSize, 10, 100); var page = Math.Max(0, q.Page);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var query = HistoryQuery(db, q);
        var total = await query.CountAsync(ct);
        var cost = await db.MaintenanceCosts.Where(c => !c.IsVoided && query.Any(r => r.Id == c.MaintenanceId)).SumAsync(c => (decimal?)c.Subtotal, ct) ?? 0m;
        var rows = await Rows(db, Sort(db, query, HistorySort(q), q.Descending).Skip(page * size).Take(size), ct);
        return new MaintenanceHistoryPage(rows, total, page, size, cost);
    }

    // ---- Options -------------------------------------------------------------------------------------------------------

    public async Task<MaintenanceOptions> OptionsAsync(CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var companies = await db.Companies.AsNoTracking().OrderBy(x => x.Name).Select(x => new MaintenanceOption(x.Id, x.Name, x.IsActive, null)).ToListAsync(ct);
        var areas = await db.Areas.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new MaintenanceOption(x.Id, x.Name, x.IsActive, x.Department == null ? null : x.Department.Name)).ToListAsync(ct);
        var workers = await db.StaffMembers.AsNoTracking().Where(x => db.Custodies.Any(c => c.WorkerId == x.Id && c.EndedAtUtc == null))
            .OrderBy(x => x.Name).Select(x => new MaintenanceOption(x.Id, x.Name, x.IsActive, x.Area == null ? null : x.Area.Name)).ToListAsync(ct);
        var technicians = await db.StaffMembers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new MaintenanceOption(x.Id, x.Name, true, x.Area == null ? null : x.Area.Name)).ToListAsync(ct);
        var conditions = (await db.Inspections.AsNoTracking().Where(x => x.OperationalCondition != null).Select(x => x.OperationalCondition!).Distinct().Take(50).ToListAsync(ct))
            .Concat(await db.Inspections.AsNoTracking().Where(x => x.PhysicalCondition != null).Select(x => x.PhysicalCondition!).Distinct().Take(50).ToListAsync(ct))
            .Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        return new MaintenanceOptions(companies, areas, workers, technicians, conditions);
    }

    /// <summary>Eligible assets (definitive only) to choose when scheduling or registering work.</summary>
    public async Task<IReadOnlyList<MaintenanceAssetOption>> SearchAssetsAsync(string? search, int take = 20, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var query = ApplyAssetFilter(db, MaintenanceEligibility.Eligible(db.Equipment.AsNoTracking()), new MaintenanceFilter(search));
        return await query.OrderBy(e => e.CodeNormalized).Take(Math.Clamp(take, 1, 50)).Select(e => new MaintenanceAssetOption(e.Id, e.Code, e.Name,
            e.Category.Parent == null ? e.Category.Name : e.Category.Parent.Name + " › " + e.Category.Name,
            db.Custodies.Where(c => c.EquipmentId == e.Id && c.EndedAtUtc == null).Select(c => c.Worker.Name).FirstOrDefault())).ToListAsync(ct);
    }

    // ---- Asset and detail ----------------------------------------------------------------------------------------------

    public async Task<MaintenanceAssetInfo> AssetInfoAsync(Guid equipmentId, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        return await AssetInfo(db, equipmentId, ct);
    }

    private static async Task<MaintenanceAssetInfo> AssetInfo(InventoryDbContext db, Guid id, CancellationToken ct)
    {
        var e = await db.Equipment.AsNoTracking().Where(x => x.Id == id).Select(x => new
        {
            x.Id, x.Code, x.Name, Brand = x.Brand == null ? null : x.Brand.Name, Model = x.CommercialModel == null ? null : x.CommercialModel.Name,
            x.SerialNumber, Category = x.Category.Name, Parent = x.Category.Parent == null ? null : x.Category.Parent.Name, x.CategoryId,
            Owner = x.OwnerCompany == null ? null : x.OwnerCompany.Name, Using = x.UsingCompany == null ? null : x.UsingCompany.Name,
            OwnArea = x.OwnerArea == null ? null : x.OwnerArea.Name, x.RegistrationState,
            Custody = db.Custodies.Where(c => c.EquipmentId == x.Id && c.EndedAtUtc == null)
                .Select(c => new { c.Worker.Name, Area = c.Worker.Area == null ? null : c.Worker.Area.Name }).FirstOrDefault(),
            Condition = x.Inspections.OrderByDescending(i => i.InspectedAtUtc).ThenByDescending(i => i.Id)
                .Select(i => new { i.PhysicalCondition, i.OperationalCondition, i.InspectedAtUtc }).FirstOrDefault()
        }).SingleOrDefaultAsync(ct) ?? throw new InventoryValidationException("El activo no existe.");
        var reason = MaintenanceEligibility.Reason(e.RegistrationState);
        return new MaintenanceAssetInfo(e.Id, e.Code, e.Name, e.Brand, e.Model, e.SerialNumber, e.Category, e.Parent, e.CategoryId,
            e.Owner, e.Using, e.Custody is null ? e.OwnArea : e.Custody.Area, e.Custody?.Name,
            e.Condition?.PhysicalCondition, e.Condition?.OperationalCondition, e.Condition?.InspectedAtUtc, reason is null, reason);
    }

    public async Task<MaintenanceDetail> DetailAsync(Guid id, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var r = await db.Maintenances.AsNoTracking().Include(x => x.Activities).Include(x => x.Costs).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InventoryValidationException("No se encontró el mantenimiento.");
        var asset = await AssetInfo(db, r.EquipmentId, ct);
        var attachments = await db.MaintenanceAttachments.AsNoTracking().Where(x => x.MaintenanceId == id).OrderBy(x => x.UploadedAtUtc).ToListAsync(ct);
        var next = await db.Maintenances.AsNoTracking().Where(x => x.GeneratedFromId == id).Select(x => new { x.Id, x.Number }).SingleOrDefaultAsync(ct);
        var events = await db.Operations.AsNoTracking().Where(x => x.EntityType == "Maintenance" && x.EntityId == id)
            .OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
        var resolver = await MaintenancePolicyResolver.LoadAsync(db, [r.EquipmentId], ct);
        var today = Today;
        return new MaintenanceDetail(r.Id, MaintenanceSchedule.Reference(r.Number), asset, r.Type, r.Status, r.ScheduledDate, r.OriginalScheduledDate,
            r.RescheduleCount, r.StartedDate, r.CompletedDate, r.TechnicianId, r.TechnicianName, r.ExternalProvider, r.Reason, r.Diagnosis,
            r.WorkPerformed, r.Observations, r.Recommendations, r.InitialPhysicalCondition, r.InitialOperationalCondition,
            r.FinalPhysicalCondition, r.FinalOperationalCondition, r.CountsAsPreventive, r.InspectionId is not null, r.NextScheduledDate,
            next is null ? null : MaintenanceSchedule.Reference(next.Number), next?.Id, r.CancelReason, r.Revision,
            r.OwnerCompanyName, r.UsingCompanyName, r.AreaName, r.ResponsibleName,
            r.Activities.OrderBy(x => x.Position).Select(x => new MaintenanceActivityItem(x.Id, x.Position, x.Text, x.TemplateName, x.Applies, x.Result, x.Notes)).ToList(),
            r.Costs.OrderBy(x => x.CreatedAtUtc).Select(Cost).ToList(),
            attachments.Select(Attachment).ToList(),
            events.Select(Event).ToList(),
            r.Costs.Where(x => !x.IsVoided).Sum(x => x.Subtotal),
            MaintenanceSchedule.IsOverdue(r.Status, r.ScheduledDate, today), MaintenanceSchedule.IsLate(r.Type, r.Status, r.ScheduledDate, today),
            resolver.ForAsset(r.EquipmentId, asset.CategoryId).Describe(), r.CreatedAtUtc, r.CreatedByName,
            r.ContextSource, r.ContextDate, r.ContextNote, r.LocationName, r.ContextCompaniesKnown, r.ContextCustodyKnown,
            // Evidence uploads do not touch the record row, so the last audit entry can be the latest change.
            events.Count > 0 && events[^1].RecordedAtUtc > r.UpdatedAtUtc ? events[^1].RecordedAtUtc : r.UpdatedAtUtc,
            events.Count > 0 && events[^1].RecordedAtUtc > r.UpdatedAtUtc ? events[^1].ActorName : r.UpdatedByName);
    }

    private static MaintenanceCostItem Cost(MaintenanceCost x) => new(x.Id, x.Kind, x.Description, x.Quantity, x.UnitPrice, x.Subtotal,
        x.Supplier, x.DocumentNumber, x.Notes, x.CreatedAtUtc, x.CreatedByName, x.IsVoided, x.VoidReason, x.VoidedAtUtc, x.VoidedByName);

    public static string ContentUrl(Guid maintenance, Guid attachment, bool thumbnail = false) =>
        $"/api/maintenance/{maintenance}/attachments/{attachment}/content{(thumbnail ? "?size=thumb" : "")}";

    private static MaintenanceAttachmentItem Attachment(MaintenanceAttachment x) => new(x.Id, x.Stage, x.Kind, x.FileName, x.Note, x.ByteLength,
        x.UploadedAtUtc, x.UploadedByName, ContentUrl(x.MaintenanceId, x.Id), x.Kind == "image" ? ContentUrl(x.MaintenanceId, x.Id, true) : null);

    private static readonly Dictionary<string, string> Actions = new()
    {
        ["MaintenanceScheduled"] = "Programado", ["MaintenanceRescheduled"] = "Reprogramado", ["MaintenanceStarted"] = "Iniciado",
        ["MaintenanceUpdated"] = "Datos actualizados", ["MaintenanceCompleted"] = "Completado", ["MaintenanceRegistered"] = "Registrado en proceso",
        ["MaintenanceRegisteredCompleted"] = "Registrado como realizado", ["MaintenanceCancelled"] = "Cancelado", ["MaintenanceCorrected"] = "Corrección",
        ["MaintenanceCostAdded"] = "Gasto agregado", ["MaintenanceCostVoided"] = "Gasto anulado", ["MaintenanceAttachmentAdded"] = "Evidencia adjuntada",
        ["MaintenanceContextCompleted"] = "Contexto completado manualmente"
    };

    internal static string? ActionLabel(string action) => Actions.GetValueOrDefault(action);

    private static MaintenanceEventItem Event(EquipmentOperation op)
    {
        var changes = new List<MaintenanceChange>();
        try
        {
            using var doc = JsonDocument.Parse(op.AfterJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("changes", out var list) && list.ValueKind == JsonValueKind.Array)
                foreach (var item in list.EnumerateArray())
                    changes.Add(new MaintenanceChange(item.GetProperty("Field").GetString() ?? "",
                        item.TryGetProperty("Before", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null,
                        item.TryGetProperty("After", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString() : null));
        }
        catch (JsonException) { }
        return new MaintenanceEventItem(op.Id, Actions.GetValueOrDefault(op.Action, op.Action), op.ActorName, op.RecordedAtUtc, op.Note, changes);
    }

    public async Task<AssetMaintenanceSummary> AssetSummaryAsync(Guid equipmentId, int take = 10, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        take = Math.Clamp(take, 5, 100);
        await using var db = await contexts.CreateDbContextAsync(ct);
        var asset = await db.Equipment.AsNoTracking().Where(x => x.Id == equipmentId).Select(x => new { x.CategoryId, x.RegistrationState }).SingleOrDefaultAsync(ct)
            ?? throw new InventoryValidationException("El activo no existe.");
        var records = db.Maintenances.AsNoTracking().Where(x => x.EquipmentId == equipmentId);
        var lastPreventive = await records.Where(x => x.Status == MaintenanceStatus.Completed && (x.Type == MaintenanceType.Preventive || x.CountsAsPreventive))
            .MaxAsync(x => x.CompletedDate, ct);
        var next = await records.Where(x => x.Type == MaintenanceType.Preventive && (x.Status == MaintenanceStatus.Pending || x.Status == MaintenanceStatus.InProgress))
            .Select(x => new { x.Id, x.ScheduledDate }).SingleOrDefaultAsync(ct);
        var completed = await records.CountAsync(x => x.Status == MaintenanceStatus.Completed, ct);
        var total = await db.MaintenanceCosts.Where(c => !c.IsVoided && c.Maintenance.EquipmentId == equipmentId).SumAsync(c => (decimal?)c.Subtotal, ct) ?? 0m;
        var timelineQuery = records.OrderByDescending(x => x.CompletedDate ?? x.ScheduledDate).ThenByDescending(x => x.Number).Take(take + 1);
        var timeline = await Rows(db, timelineQuery, ct);
        timeline = timeline.OrderByDescending(x => x.CompletedDate ?? x.ScheduledDate).ThenByDescending(x => x.Reference).ToList();
        var parts = await db.MaintenanceCosts.AsNoTracking().Where(c => !c.IsVoided && c.Kind == MaintenanceCostKind.SparePart && c.Maintenance.EquipmentId == equipmentId)
            .OrderByDescending(c => c.Maintenance.CompletedDate ?? c.Maintenance.ScheduledDate).Take(20)
            .Select(c => new AssetSparePartItem(c.MaintenanceId, "", c.Maintenance.CompletedDate ?? c.Maintenance.ScheduledDate, c.Description, c.Quantity, c.Subtotal))
            .ToListAsync(ct);
        var numbers = await records.Where(x => parts.Select(p => p.MaintenanceId).Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Number, ct);
        var photos = await db.MaintenanceAttachments.AsNoTracking().Where(x => x.EquipmentId == equipmentId && x.Kind == "image")
            .OrderByDescending(x => x.UploadedAtUtc).Take(12).ToListAsync(ct);
        var policy = (await MaintenancePolicyResolver.LoadAsync(db, [equipmentId], ct)).ForAsset(equipmentId, asset.CategoryId);
        return new AssetMaintenanceSummary(equipmentId, lastPreventive, next?.ScheduledDate, next?.Id, completed, total, policy.Describe(),
            MaintenanceEligibility.Reason(asset.RegistrationState) is null, timeline.Take(take).ToList(), timeline.Count > take,
            parts.Select(p => p with { Reference = numbers.TryGetValue(p.MaintenanceId, out var n) ? MaintenanceSchedule.Reference(n) : "" }).ToList(),
            photos.Select(Attachment).ToList());
    }
}
