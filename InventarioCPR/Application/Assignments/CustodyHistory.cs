using System.Data;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Assignments;

/// <summary>Who recorded an operation and when. Its effective date can be earlier than the moment it was recorded.</summary>
public sealed record CustodyRecord(string Actor, DateTimeOffset RecordedAtUtc, DateTimeOffset? EffectiveAtUtc, string? Note);

/// <summary>One custody period with the names stored when it was recorded; a missing name stays missing.</summary>
public sealed record CustodyPeriod(Guid Id, string Worker, string? Area, string? Department, CustodyKind Kind,
    string? Office, string? OfficeSite, DateTimeOffset FromUtc, DateTimeOffset? ToUtc, CustodyClosure? Closure,
    string? OwnerCompany, string? UsingCompany, bool Reconciled, DateTimeOffset? OriginalDeliveryAtUtc)
{
    public CustodyRecord? Opened { get; init; }
    public CustodyRecord? Closed { get; init; }
    /// <summary>Person who received the asset in the transfer that closed this period.</summary>
    public string? TransferredTo { get; init; }
}

/// <summary>The active custody, with today's catalog names beside the ones stored when it was recorded.</summary>
public sealed record CurrentCustodian(CustodyPeriod Period, string Worker, string? Area, string? OwnerCompany, string? UsingCompany);

public sealed record CustodyOverview(Guid EquipmentId, CurrentCustodian? Current,
    IReadOnlyList<CustodyPeriod> Previous, int PreviousTotal)
{
    public bool Empty => Current is null && PreviousTotal == 0;
}

public sealed record CustodyMovement(Guid Id, string Action, string Actor, DateTimeOffset RecordedAtUtc,
    DateTimeOffset? EffectiveAtUtc, string? Note, string? From, string? To, string? BeforeJson, string AfterJson);

public sealed record CustodyMovements(IReadOnlyList<CustodyMovement> Items, int Total);

public sealed partial class AssignmentService
{
    /// <summary>Current custodian and the latest <paramref name="take"/> closed periods. Null when the asset does not exist.</summary>
    public async Task<CustodyOverview?> CustodyHistoryAsync(Guid equipmentId, int take, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        // One snapshot for the whole view: a transfer saved meanwhile must not show the same person as current and previous.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var companies = await db.Equipment.AsNoTracking().Where(x => x.Id == equipmentId)
            .Select(x => new { Owner = x.OwnerCompany == null ? null : x.OwnerCompany.Name, Using = x.UsingCompany == null ? null : x.UsingCompany.Name })
            .SingleOrDefaultAsync(ct);
        if (companies is null) return null;

        var custodies = db.Custodies.AsNoTracking().Where(x => x.EquipmentId == equipmentId);
        var active = await custodies.Where(x => x.EndedAtUtc == null)
            .Select(x => new { Period = new CustodyPeriod(x.Id, x.WorkerName, x.WorkerAreaName, x.WorkerDepartmentName, x.Kind, x.SharedLocationName,
                x.SharedSiteName, x.StartedAtUtc, x.EndedAtUtc, x.Closure, x.OwnerCompanyName, x.UsingCompanyName, x.IsInitialReconciliation,
                x.OriginalDeliveryAtUtc), x.Worker.Name, Area = x.Worker.Area == null ? null : x.Worker.Area.Name })
            .SingleOrDefaultAsync(ct);
        var closed = custodies.Where(x => x.EndedAtUtc != null);
        var total = await closed.CountAsync(ct);
        // Same start can only happen when a period was closed at its own start; its end then decides.
        var previous = await closed.OrderByDescending(x => x.StartedAtUtc).ThenByDescending(x => x.EndedAtUtc).ThenByDescending(x => x.Id).Take(Math.Max(1, take))
            .Select(x => new CustodyPeriod(x.Id, x.WorkerName, x.WorkerAreaName, x.WorkerDepartmentName, x.Kind, x.SharedLocationName,
                x.SharedSiteName, x.StartedAtUtc, x.EndedAtUtc, x.Closure, x.OwnerCompanyName, x.UsingCompanyName, x.IsInitialReconciliation,
                x.OriginalDeliveryAtUtc)).ToListAsync(ct);

        var ids = previous.Select(x => x.Id).ToList();
        if (active is not null) ids.Add(active.Period.Id);
        var operations = await db.Operations.AsNoTracking()
            .Where(x => x.EquipmentId == equipmentId && (ids.Contains(x.SourceCustodyId!.Value) || ids.Contains(x.DestinationCustodyId!.Value)))
            .Select(x => new { x.SourceCustodyId, x.DestinationCustodyId, Record = new CustodyRecord(x.ActorName, x.RecordedAtUtc, x.EffectiveAtUtc, x.Note),
                To = custodies.Where(c => c.Id == x.DestinationCustodyId).Select(c => c.WorkerName).FirstOrDefault() })
            .ToListAsync(ct);
        CustodyPeriod Complete(CustodyPeriod period)
        {
            var closing = operations.FirstOrDefault(x => x.SourceCustodyId == period.Id);
            return period with
            {
                Opened = operations.FirstOrDefault(x => x.DestinationCustodyId == period.Id)?.Record,
                Closed = closing?.Record,
                TransferredTo = closing?.To
            };
        }
        return new(equipmentId,
            active is null ? null : new(Complete(active.Period), active.Name, active.Area, companies.Owner, companies.Using),
            previous.Select(Complete).ToList(), total);
    }

    /// <summary>Latest recorded operations of the asset, newest first, with the people involved as stored at that time.</summary>
    public async Task<CustodyMovements> CustodyMovementsAsync(Guid equipmentId, int take, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        var operations = db.Operations.AsNoTracking().Where(x => x.EquipmentId == equipmentId);
        var total = await operations.CountAsync(ct);
        var items = await operations.OrderByDescending(x => x.RecordedAtUtc).ThenByDescending(x => x.Id).Take(Math.Max(1, take))
            .Select(x => new CustodyMovement(x.Id, x.Action, x.ActorName, x.RecordedAtUtc, x.EffectiveAtUtc, x.Note,
                db.Custodies.Where(c => c.Id == x.SourceCustodyId).Select(c => c.WorkerName).FirstOrDefault(),
                db.Custodies.Where(c => c.Id == x.DestinationCustodyId).Select(c => c.WorkerName).FirstOrDefault(),
                x.BeforeJson, x.AfterJson)).ToListAsync(ct);
        return new(items, total);
    }
}
