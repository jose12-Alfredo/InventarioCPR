using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Application.Maintenance;

/// <summary>Combinable filters shared by the monthly plan, the annual plan, the history, the reports and bulk scheduling.</summary>
public sealed record MaintenanceFilter(string? Search = null, Guid? OwnerCompanyId = null, Guid? UsingCompanyId = null,
    Guid? CategoryId = null, Guid? AreaId = null, Guid? WorkerId = null, MaintenanceType? Type = null, string? Status = null);

public static class MaintenanceStatusFilter
{
    public const string Pending = "pending", InProgress = "inprogress", Completed = "completed", Cancelled = "cancelled", Overdue = "overdue";
    public static readonly string[] All = [Pending, InProgress, Completed, Cancelled, Overdue];
}

/// <summary>What the monthly plan lists. The two «Before» scopes are the backlog of earlier months: never part of the month's own figures.</summary>
public enum MaintenanceListScope { Month, OverdueBefore, Unplanned, Projected, InProgressBefore }

public sealed record MaintenanceListQuery(int Year, int Month, MaintenanceListScope Scope = MaintenanceListScope.Month,
    MaintenanceFilter? Filter = null, string Sort = "date", bool Descending = false, int Page = 0, int PageSize = 25);

public sealed record MaintenanceRow(Guid Id, string Reference, Guid EquipmentId, string Code, string Name, string Category,
    string? OwnerCompany, string? UsingCompany, string? Area, string? Responsible, MaintenanceType Type, MaintenanceStatus Status,
    DateOnly? LastMaintenance, DateOnly ScheduledDate, DateOnly OriginalScheduledDate, DateOnly? CompletedDate, int Revision,
    bool Overdue, bool Late, decimal Cost);

/// <summary>An eligible asset without an open preventive maintenance whose policy expects periodic work.</summary>
public sealed record UnplannedAssetRow(Guid EquipmentId, string Code, string Name, string Category, string? OwnerCompany,
    string? UsingCompany, string? Area, string? Responsible, DateOnly? LastMaintenance, string Policy, DateOnly? SuggestedDate);

public sealed record MaintenancePage(IReadOnlyList<MaintenanceRow> Rows, IReadOnlyList<UnplannedAssetRow> Unplanned,
    int Total, int Page, int PageSize, MaintenancePeriodStats Month, int OverdueBefore, int UnplannedCount,
    IReadOnlyList<ProjectedMaintenance> Projected, int ProjectedCount, int InProgressBefore);

/// <summary>What a month of the annual summary holds: its maintenances and its projections, both cut to the first ones with their totals.</summary>
public sealed record MaintenanceMonthDetail(IReadOnlyList<MaintenanceRow> Rows, int Total, IReadOnlyList<ProjectedMaintenance> Projected, int ProjectedTotal);

/// <summary>
/// A future preventive calculated from the asset's open one and its frequency. It is not a maintenance: it has no identifier,
/// is never stored, and does not take part in statistics, overdue lists, costs or compliance.
/// </summary>
public sealed record ProjectedMaintenance(Guid EquipmentId, string Code, string Name, string Category, string? OwnerCompany, string? UsingCompany,
    string? Area, string? Responsible, DateOnly Date, string Policy, Guid SourceId, string SourceReference, DateOnly SourceDate);

/// <summary>One preventive of an asset in the annual calendar: a real record, or a projection when <see cref="Id"/> is null.</summary>
public sealed record AnnualPlanEntry(DateOnly Date, Guid? Id = null, string? Reference = null, MaintenanceStatus Status = MaintenanceStatus.Pending,
    bool Overdue = false, bool Late = false, DateOnly? CompletedDate = null)
{
    public bool Projected => Id is null;
}

public sealed record AnnualPlanRow(Guid EquipmentId, string Code, string Name, string Category, string? Responsible, string Policy,
    IReadOnlyList<AnnualPlanEntry> Entries);

/// <summary>Preventives of the year by asset; <see cref="WithoutBase"/> counts periodic assets that cannot be projected (no open preventive).</summary>
public sealed record AnnualPlan(IReadOnlyList<AnnualPlanRow> Rows, int Total, int Page, int PageSize, IReadOnlyList<int> ProjectedByMonth, int WithoutBase);

/// <summary><see cref="Scheduled"/> already leaves out the cancelled ones and is the sum of pending, in progress, completed and overdue.</summary>
public sealed record MaintenancePeriodStats(int Scheduled, int Pending, int InProgress, int Completed, int Cancelled, int Overdue,
    decimal? Compliance, decimal Cost)
{
    /// <summary>Totals of several periods; compliance is computed again from the counts, never averaged.</summary>
    public static MaintenancePeriodStats Total(IEnumerable<MaintenancePeriodStats> periods)
    {
        var all = periods.ToList();
        int scheduled = all.Sum(x => x.Scheduled), completed = all.Sum(x => x.Completed);
        return new(scheduled, all.Sum(x => x.Pending), all.Sum(x => x.InProgress), completed, all.Sum(x => x.Cancelled), all.Sum(x => x.Overdue),
            MaintenanceSchedule.Compliance(completed, scheduled), all.Sum(x => x.Cost));
    }
}

public sealed record MaintenanceMonthStats(int Month, MaintenancePeriodStats Stats);

public sealed record MaintenanceChartItem(string Label, decimal Value, decimal? Secondary = null);

/// <summary>
/// <see cref="Current"/> is only the chosen month; the «Before» counts are only earlier months. They never overlap.
/// The «All» counts cover every month and serve to tell how many open ones belong to later months.
/// </summary>
public sealed record MaintenanceSummary(int Year, int Month, MaintenancePeriodStats Current, int OverdueBefore, int InProgressBefore, int OverdueAll, int InProgressAll,
    int Unplanned, decimal YearCost, IReadOnlyList<MaintenanceMonthStats> Months, IReadOnlyList<MaintenanceChartItem> ByCompany,
    IReadOnlyList<MaintenanceChartItem> ByType);

public sealed record MaintenanceHistoryQuery(DateOnly? From = null, DateOnly? To = null, MaintenanceFilter? Filter = null,
    string Sort = "date", bool Descending = true, int Page = 0, int PageSize = 25);

public sealed record MaintenanceHistoryPage(IReadOnlyList<MaintenanceRow> Rows, int Total, int Page, int PageSize, decimal Cost);

public sealed record MaintenanceOption(Guid Id, string Name, bool Active = true, string? Context = null);

public sealed record MaintenanceOptions(IReadOnlyList<MaintenanceOption> Companies, IReadOnlyList<MaintenanceOption> Areas,
    IReadOnlyList<MaintenanceOption> Workers, IReadOnlyList<MaintenanceOption> Technicians, IReadOnlyList<string> Conditions);

public sealed record MaintenanceAssetOption(Guid Id, string Code, string Name, string Category, string? Responsible);

public sealed record MaintenanceAssetInfo(Guid Id, string Code, string Name, string? Brand, string? Model, string? Serial,
    string Category, string? ParentCategory, Guid CategoryId, string? OwnerCompany, string? UsingCompany, string? Area, string? Responsible,
    string? PhysicalCondition, string? OperationalCondition, DateTimeOffset? ConditionAtUtc, bool Eligible, string? IneligibleReason);

public sealed record MaintenanceActivityItem(Guid Id, int Position, string Text, string? TemplateName, bool Applies,
    MaintenanceActivityResult Result, string? Notes);

public sealed record MaintenanceCostItem(Guid Id, MaintenanceCostKind Kind, string Description, decimal Quantity, decimal UnitPrice,
    decimal Subtotal, string? Supplier, string? DocumentNumber, string? Notes, DateTimeOffset CreatedAtUtc, string CreatedBy,
    bool Voided, string? VoidReason, DateTimeOffset? VoidedAtUtc, string? VoidedBy);

public sealed record MaintenanceAttachmentItem(Guid Id, MaintenanceAttachmentStage Stage, string Kind, string FileName, string? Note,
    long ByteLength, DateTimeOffset UploadedAtUtc, string UploadedBy, string ContentUrl, string? ThumbnailUrl);

public sealed record MaintenanceEventItem(Guid Id, string Action, string Actor, DateTimeOffset AtUtc, string? Note,
    IReadOnlyList<MaintenanceChange> Changes);

public sealed record MaintenanceChange(string Field, string? Before, string? After);

public sealed record MaintenanceDetail(Guid Id, string Reference, MaintenanceAssetInfo Asset, MaintenanceType Type, MaintenanceStatus Status,
    DateOnly ScheduledDate, DateOnly OriginalScheduledDate, int RescheduleCount, DateOnly? StartedDate, DateOnly? CompletedDate,
    Guid? TechnicianId, string? TechnicianName, string? ExternalProvider, string? Reason, string? Diagnosis, string? WorkPerformed,
    string? Observations, string? Recommendations, string? InitialPhysicalCondition, string? InitialOperationalCondition,
    string? FinalPhysicalCondition, string? FinalOperationalCondition, bool CountsAsPreventive, bool ConditionUpdated,
    DateOnly? NextScheduledDate, string? NextReference, Guid? NextId, string? CancelReason, int Revision,
    string? ContextOwnerCompany, string? ContextUsingCompany, string? ContextArea, string? ContextResponsible,
    IReadOnlyList<MaintenanceActivityItem> Activities, IReadOnlyList<MaintenanceCostItem> Costs,
    IReadOnlyList<MaintenanceAttachmentItem> Attachments, IReadOnlyList<MaintenanceEventItem> History, decimal TotalCost,
    bool Overdue, bool Late, string Policy, DateTimeOffset CreatedAtUtc, string CreatedBy,
    MaintenanceContextSource ContextSource, DateOnly? ContextDate, string? ContextNote, string? ContextLocation,
    bool ContextCompaniesKnown, bool ContextCustodyKnown,
    DateTimeOffset UpdatedAtUtc, string UpdatedBy);

public sealed record AssetMaintenanceSummary(Guid EquipmentId, DateOnly? LastPreventive, DateOnly? NextPreventive, Guid? NextId,
    int CompletedCount, decimal TotalCost, string Policy, bool Eligible, IReadOnlyList<MaintenanceRow> Timeline, bool HasMore,
    IReadOnlyList<AssetSparePartItem> SpareParts, IReadOnlyList<MaintenanceAttachmentItem> Photos);

public sealed record AssetSparePartItem(Guid MaintenanceId, string Reference, DateOnly? Date, string Description, decimal Quantity, decimal Subtotal);

// ---- Commands -------------------------------------------------------------------------------------------------------

public sealed record ScheduleMaintenance(Guid RequestId, Guid EquipmentId, MaintenanceType Type, DateOnly ScheduledDate,
    string? Reason = null, Guid? TechnicianId = null, string? ExternalProvider = null);

/// <summary>An open maintenance of the asset, shown before confirming a new one.</summary>
public sealed record ScheduledItem(Guid Id, string Reference, MaintenanceType Type, MaintenanceStatus Status, DateOnly ScheduledDate,
    DateOnly? StartedDate, bool Overdue);

/// <summary>Blocking duplicate (if any), non-blocking warnings and the asset's open maintenances for a prospective schedule.</summary>
public sealed record ScheduleCheck(IReadOnlyList<ScheduledItem> Open, string? Blocking, IReadOnlyList<string> Warnings);

/// <summary>Context completed by a person for a day the system has no (or wrong) records for. The justification is mandatory.</summary>
public sealed record CompleteMaintenanceContext(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, bool Free,
    Guid? OwnerCompanyId, Guid? UsingCompanyId, Guid? AreaId, Guid? ResponsibleId, string Reason);

public enum BulkDateMode { Fixed, FromLastPreventive }

public sealed record BulkScheduleRequest(Guid RequestId, MaintenanceFilter Filter, IReadOnlyList<Guid>? EquipmentIds,
    MaintenanceType Type, DateOnly Date, BulkDateMode DateMode = BulkDateMode.Fixed, string? Reason = null);

public sealed record BulkPreviewItem(Guid EquipmentId, string Code, string Name, string Category, DateOnly? Date, bool WillCreate, string? SkipReason);

public sealed record BulkPreview(IReadOnlyList<BulkPreviewItem> Items, int Create, int Skip, bool Truncated);

public sealed record BulkScheduleResult(int Created, int Skipped, IReadOnlyList<Guid> MaintenanceIds);

public sealed record RescheduleMaintenance(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, DateOnly NewDate, string Reason);

public sealed record StartMaintenance(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, DateOnly StartedDate,
    Guid? TechnicianId = null, string? ExternalProvider = null);

public sealed record CancelMaintenance(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, string Reason);

public sealed record MaintenanceActivityInput(Guid? Id, string Text, bool Applies, MaintenanceActivityResult Result, string? Notes);

public sealed class MaintenanceDetailsInput
{
    public Guid? TechnicianId { get; set; }
    public string? ExternalProvider { get; set; }
    public string? Reason { get; set; }
    public string? Diagnosis { get; set; }
    public string? WorkPerformed { get; set; }
    public string? Observations { get; set; }
    public string? Recommendations { get; set; }
    public string? FinalPhysicalCondition { get; set; }
    public string? FinalOperationalCondition { get; set; }
    public List<MaintenanceActivityInput> Activities { get; set; } = [];
}

public sealed record SaveMaintenanceDetails(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, MaintenanceDetailsInput Details);

public sealed record CompleteMaintenance(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, MaintenanceDetailsInput Details,
    DateOnly? StartedDate, DateOnly CompletedDate, bool CountsAsPreventive, bool UpdateAssetCondition, bool AdditionalWork = false);

/// <summary>Unscheduled work (typically corrective) registered at any time; optionally completed in the same transaction.</summary>
public sealed record RegisterMaintenance(Guid RequestId, Guid EquipmentId, MaintenanceType Type, DateOnly StartedDate,
    MaintenanceDetailsInput Details, bool Complete = false, DateOnly? CompletedDate = null, bool CountsAsPreventive = false,
    bool UpdateAssetCondition = false, bool AdditionalWork = false);

/// <summary>Finished work of the same asset, type and day as the one being registered: probably the same job entered twice.</summary>
public sealed record CompletedMatch(Guid Id, string Reference, DateOnly StartedDate, DateOnly CompletedDate, string? Technician, string? WorkPerformed);

public sealed record CorrectMaintenance(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, MaintenanceDetailsInput Details,
    DateOnly StartedDate, DateOnly CompletedDate, string Reason);

public sealed record MaintenanceCostInput(MaintenanceCostKind Kind, string Description, decimal Quantity, decimal UnitPrice,
    string? Supplier = null, string? DocumentNumber = null, string? Notes = null);

public sealed record AddMaintenanceCost(Guid RequestId, Guid MaintenanceId, int ExpectedRevision, MaintenanceCostInput Cost,
    string? CorrectionReason = null);

public sealed record VoidMaintenanceCost(Guid RequestId, Guid MaintenanceId, Guid CostId, int ExpectedRevision, string Reason);

public sealed record MaintenanceResult(Guid MaintenanceId, int Revision, Guid? NextMaintenanceId = null, string? Notice = null);

// ---- Configuration --------------------------------------------------------------------------------------------------

public sealed record FrequencyItem(Guid Id, string Name, int IntervalValue, MaintenanceIntervalUnit Unit, int SortOrder, bool IsActive,
    int Revision, int Uses);

public sealed record SaveFrequency(Guid RequestId, Guid Id, int ExpectedRevision, string Name, int IntervalValue,
    MaintenanceIntervalUnit Unit, bool IsActive);

public sealed record TemplateItemInput(Guid? Id, string Text);

public sealed record TemplateView(Guid Id, string Name, string? Description, bool IsActive, int Revision,
    IReadOnlyList<TemplateItemInput> Items, int Uses);

public sealed record SaveTemplate(Guid RequestId, Guid Id, int ExpectedRevision, string Name, string? Description, bool IsActive,
    IReadOnlyList<TemplateItemInput> Items);

public sealed record PolicyInput(MaintenanceFrequencyMode Mode, Guid? FrequencyId, int? CustomIntervalValue,
    MaintenanceIntervalUnit? CustomIntervalUnit, MaintenanceScheduleBasis? Basis, Guid? TemplateId);

public sealed record SavePolicy(Guid RequestId, Guid? CategoryId, Guid? EquipmentId, int ExpectedRevision, PolicyInput Policy);

public sealed record PolicyRow(Guid? CategoryId, Guid? EquipmentId, string Name, string? Parent, int Revision, PolicyInput? Own,
    EffectivePolicy Effective, int Assets);

/// <summary>Policy actually applied to an asset or category after inheritance.</summary>
public sealed record EffectivePolicy(MaintenanceFrequencyMode Mode, int? IntervalValue, MaintenanceIntervalUnit? Unit, string? FrequencyName,
    MaintenanceScheduleBasis Basis, Guid? TemplateId, string? TemplateName, string Source)
{
    public bool Periodic => Mode == MaintenanceFrequencyMode.Periodic && IntervalValue is > 0 && Unit is not null;
    public string Describe() => Mode switch
    {
        MaintenanceFrequencyMode.Periodic when Periodic => (FrequencyName ?? "Personalizada") + " · " + MaintenanceSchedule.Interval(IntervalValue!.Value, Unit!.Value),
        MaintenanceFrequencyMode.None => "Sin mantenimiento periódico",
        _ => "Sin configurar"
    };
}
