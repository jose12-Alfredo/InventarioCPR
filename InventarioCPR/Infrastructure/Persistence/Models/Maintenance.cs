namespace InventarioCPR.Infrastructure.Persistence.Models;

public enum MaintenanceType { Preventive, Corrective, Predictive, Inspection }
// Overdue is never stored: it is derived from a pending scheduled date that has already passed.
public enum MaintenanceStatus { Pending, InProgress, Completed, Cancelled }
public enum MaintenanceFrequencyMode { Inherit, Periodic, None }
public enum MaintenanceIntervalUnit { Months, Days }
public enum MaintenanceScheduleBasis { ScheduledDate, ExecutionDate }

/// <summary>Where the stored context (companies, area, responsible) of a maintenance comes from.</summary>
/// <remarks>Current: live data while the work has not started. Records: rebuilt from custodies and audited classification
/// changes at the start date. Insufficient: the system has no records for that date (never filled with today's data).
/// Manual: completed by a person with a justification.</remarks>
public enum MaintenanceContextSource { Current, Records, Insufficient, Manual }
public enum MaintenanceActivityResult { Pending, Done, Observed, Failed }
public enum MaintenanceCostKind { SparePart, Labor, ExternalService, Transport, Other }
public enum MaintenanceAttachmentStage { Initial, During, Final, Invoice, Receipt, Report }

/// <summary>Configurable frequency catalog (Mensual, Bimestral...). Rows are deactivated, never deleted.</summary>
public sealed class MaintenanceFrequency
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public int IntervalValue { get; set; }
    public MaintenanceIntervalUnit Unit { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; }
}

/// <summary>
/// Preventive policy of one category or one asset (exactly one of both). Each field inherits independently:
/// asset → its category → the main category. A missing row means «inherit».
/// </summary>
public sealed class MaintenancePolicy
{
    public Guid Id { get; set; }
    public Guid? CategoryId { get; set; }
    public EquipmentCategory? Category { get; set; }
    public Guid? EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }
    public MaintenanceFrequencyMode Mode { get; set; }
    public Guid? FrequencyId { get; set; }
    public MaintenanceFrequency? Frequency { get; set; }
    // «Personalizada»: an interval of its own instead of a catalog frequency.
    public int? CustomIntervalValue { get; set; }
    public MaintenanceIntervalUnit? CustomIntervalUnit { get; set; }
    public MaintenanceScheduleBasis? Basis { get; set; }
    public Guid? TemplateId { get; set; }
    public MaintenanceTemplate? Template { get; set; }
    public int Revision { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public Guid UpdatedById { get; set; }
    public string UpdatedByName { get; set; } = "";
}

public sealed class MaintenanceTemplate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; }
    public ICollection<MaintenanceTemplateItem> Items { get; set; } = new List<MaintenanceTemplateItem>();
}

public sealed class MaintenanceTemplateItem
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public MaintenanceTemplate Template { get; set; } = null!;
    public int Position { get; set; }
    public string Text { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}

public sealed class MaintenanceRecord
{
    public Guid Id { get; set; }
    // Human reference (MNT-000001), assigned by a PostgreSQL identity; never reused.
    public long Number { get; set; }
    public Guid EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    public MaintenanceType Type { get; set; }
    public MaintenanceStatus Status { get; set; }
    public DateOnly ScheduledDate { get; set; }
    // The first date ever scheduled; reschedules keep it and are audited.
    public DateOnly OriginalScheduledDate { get; set; }
    public int RescheduleCount { get; set; }
    public DateOnly? StartedDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public Guid? TechnicianId { get; set; }
    public StaffMember? Technician { get; set; }
    public string? TechnicianName { get; set; }
    public string? ExternalProvider { get; set; }
    public string? Reason { get; set; }
    public string? Diagnosis { get; set; }
    public string? WorkPerformed { get; set; }
    public string? Observations { get; set; }
    public string? Recommendations { get; set; }
    // Condition recorded by the last inspection when the work started; never invented.
    public string? InitialPhysicalCondition { get; set; }
    public string? InitialOperationalCondition { get; set; }
    public string? FinalPhysicalCondition { get; set; }
    public string? FinalOperationalCondition { get; set; }
    // Inspection created on completion when the user confirms updating the asset's current condition.
    public Guid? InspectionId { get; set; }
    public EquipmentInspection? Inspection { get; set; }
    // A corrective, predictive or inspection that the user declares also fulfils the preventive work.
    public bool CountsAsPreventive { get; set; }
    // The completed maintenance that generated this preventive; unique, so generation is idempotent.
    public Guid? GeneratedFromId { get; set; }
    public DateOnly? NextScheduledDate { get; set; }
    public string? CancelReason { get; set; }
    // Context at the time of execution (refreshed on start and completion), kept when the asset changes later.
    public string CategoryName { get; set; } = "";
    public Guid? OwnerCompanyId { get; set; }
    public string? OwnerCompanyName { get; set; }
    public Guid? UsingCompanyId { get; set; }
    public string? UsingCompanyName { get; set; }
    public string? AreaName { get; set; }
    public string? ResponsibleName { get; set; }
    public string? LocationName { get; set; }
    public MaintenanceContextSource ContextSource { get; set; }
    // Calendar date the stored context refers to (the real start date once the work starts).
    public DateOnly? ContextDate { get; set; }
    // Explains a partial or same-day context, or holds the justification of a manual completion.
    public string? ContextNote { get; set; }
    // False when the system had no records for that part on that day: empty means «unknown», not «none» or «free».
    public bool ContextCompaniesKnown { get; set; } = true;
    public bool ContextCustodyKnown { get; set; } = true;
    public int Revision { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public Guid CreatedById { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public Guid UpdatedById { get; set; }
    public string UpdatedByName { get; set; } = "";
    public ICollection<MaintenanceActivity> Activities { get; set; } = new List<MaintenanceActivity>();
    public ICollection<MaintenanceCost> Costs { get; set; } = new List<MaintenanceCost>();
}

/// <summary>Checklist line copied from the template when the maintenance is created; later template edits never change it.</summary>
public sealed class MaintenanceActivity
{
    public Guid Id { get; set; }
    public Guid MaintenanceId { get; set; }
    public MaintenanceRecord Maintenance { get; set; } = null!;
    public int Position { get; set; }
    public string Text { get; set; } = null!;
    public Guid? TemplateItemId { get; set; }
    public string? TemplateName { get; set; }
    public bool Applies { get; set; } = true;
    public MaintenanceActivityResult Result { get; set; }
    public string? Notes { get; set; }
}

/// <summary>Cost line in bolivianos. Lines are voided with a reason, never edited or deleted.</summary>
public sealed class MaintenanceCost
{
    public Guid Id { get; set; }
    public Guid MaintenanceId { get; set; }
    public MaintenanceRecord Maintenance { get; set; } = null!;
    public MaintenanceCostKind Kind { get; set; }
    public string Description { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public string? Supplier { get; set; }
    public string? DocumentNumber { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public Guid CreatedById { get; set; }
    public string CreatedByName { get; set; } = "";
    public bool IsVoided { get; set; }
    public string? VoidReason { get; set; }
    public DateTimeOffset? VoidedAtUtc { get; set; }
    public Guid? VoidedById { get; set; }
    public string? VoidedByName { get; set; }
}

/// <summary>Immutable photo or PDF evidence of a maintenance. Each file has its own storage key: nothing is overwritten.</summary>
public enum MaintenanceUploadState { Sending, Confirmed, Removing, Removed }

/// <summary>
/// Journal of evidence files sent to the storage, written before each file leaves the server so a restart never forgets one.
/// Technical data: it is not part of the maintenance history and backups do not carry its rows.
/// </summary>
public sealed class MaintenanceUpload
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid MaintenanceId { get; set; }
    /// <summary>Unique for ever: once its removal starts, a key is never sent or confirmed again.</summary>
    public string StorageId { get; set; } = null!;
    public string Kind { get; set; } = null!;
    public string Format { get; set; } = null!;
    public MaintenanceUploadState State { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset? LastAttemptAtUtc { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? ResolvedAtUtc { get; set; }
}

public sealed class MaintenanceAttachment
{
    public Guid Id { get; set; }
    public Guid MaintenanceId { get; set; }
    public MaintenanceRecord Maintenance { get; set; } = null!;
    public Guid EquipmentId { get; set; }
    public MaintenanceAttachmentStage Stage { get; set; }
    public string Kind { get; set; } = "image"; // image | pdf
    public string StorageId { get; set; } = null!;
    public string Format { get; set; } = null!;
    public long? StorageVersion { get; set; }
    public string Sha256 { get; set; } = null!;
    public long ByteLength { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string FileName { get; set; } = null!;
    public string? Note { get; set; }
    public DateTimeOffset UploadedAtUtc { get; set; }
    public Guid UploadedById { get; set; }
    public string UploadedByName { get; set; } = "";
}
