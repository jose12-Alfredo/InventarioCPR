using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Infrastructure.Persistence;

public sealed partial class InventoryDbContext
{
    public DbSet<MaintenanceFrequency> MaintenanceFrequencies => Set<MaintenanceFrequency>();
    public DbSet<MaintenancePolicy> MaintenancePolicies => Set<MaintenancePolicy>();
    public DbSet<MaintenanceTemplate> MaintenanceTemplates => Set<MaintenanceTemplate>();
    public DbSet<MaintenanceTemplateItem> MaintenanceTemplateItems => Set<MaintenanceTemplateItem>();
    public DbSet<MaintenanceRecord> Maintenances => Set<MaintenanceRecord>();
    public DbSet<MaintenanceActivity> MaintenanceActivities => Set<MaintenanceActivity>();
    public DbSet<MaintenanceCost> MaintenanceCosts => Set<MaintenanceCost>();
    public DbSet<MaintenanceAttachment> MaintenanceAttachments => Set<MaintenanceAttachment>();
    public DbSet<MaintenanceUpload> MaintenanceUploads => Set<MaintenanceUpload>();

    // Seeded frequency catalog; the names and intervals stay editable from Configuración.
    public static readonly (Guid Id, string Name, int Months)[] DefaultFrequencies =
    [
        (Guid.Parse("6f0c1a10-0001-4c2e-9a51-6d1f0b7a0001"), "Mensual", 1),
        (Guid.Parse("6f0c1a10-0002-4c2e-9a51-6d1f0b7a0002"), "Bimestral", 2),
        (Guid.Parse("6f0c1a10-0003-4c2e-9a51-6d1f0b7a0003"), "Trimestral", 3),
        (Guid.Parse("6f0c1a10-0004-4c2e-9a51-6d1f0b7a0004"), "Cuatrimestral", 4),
        (Guid.Parse("6f0c1a10-0006-4c2e-9a51-6d1f0b7a0006"), "Semestral", 6),
        (Guid.Parse("6f0c1a10-0012-4c2e-9a51-6d1f0b7a0012"), "Anual", 12)
    ];

    private void ProtectMaintenanceHistory()
    {
        foreach (var entry in ChangeTracker.Entries().Where(x => x.State == EntityState.Deleted))
            if (entry.Entity is MaintenanceRecord or MaintenanceActivity or MaintenanceCost or MaintenanceAttachment or MaintenanceUpload
                or MaintenanceFrequency or MaintenancePolicy or MaintenanceTemplate or MaintenanceTemplateItem)
                throw new InvalidOperationException("Los mantenimientos y su configuración no se eliminan: se cancelan, anulan o desactivan.");
        foreach (var entry in ChangeTracker.Entries<MaintenanceAttachment>())
            if (entry.State == EntityState.Modified)
                throw new InvalidOperationException("Las evidencias de mantenimiento no se modifican.");
        foreach (var entry in ChangeTracker.Entries<MaintenanceCost>().Where(x => x.State == EntityState.Modified))
            if (entry.Property(x => x.IsVoided).OriginalValue || !entry.Entity.IsVoided ||
                entry.Properties.Any(p => p.IsModified && p.Metadata.Name is not (nameof(MaintenanceCost.IsVoided) or nameof(MaintenanceCost.VoidReason)
                    or nameof(MaintenanceCost.VoidedAtUtc) or nameof(MaintenanceCost.VoidedById) or nameof(MaintenanceCost.VoidedByName))))
                throw new InvalidOperationException("Una línea de gasto solo se anula una vez; sus importes originales se conservan.");
        foreach (var entry in ChangeTracker.Entries<MaintenanceRecord>().Where(x => x.State == EntityState.Modified))
        {
            var before = entry.Property(x => x.Status).OriginalValue;
            if (before == MaintenanceStatus.Cancelled ||
                (before == MaintenanceStatus.Completed && entry.Entity.Status != MaintenanceStatus.Completed) ||
                entry.Property(x => x.Number).IsModified || entry.Property(x => x.EquipmentId).IsModified ||
                entry.Property(x => x.CreatedAtUtc).IsModified ||
                (entry.Property(x => x.OriginalScheduledDate).IsModified && entry.Property(x => x.RescheduleCount).OriginalValue > 0))
                throw new InvalidOperationException("Un mantenimiento cancelado o completado no cambia de estado; su identidad y fecha original se conservan.");
        }
    }

    private static void ConfigureMaintenance(ModelBuilder model)
    {
        model.Entity<MaintenanceFrequency>(e =>
        {
            e.ToTable("maintenance_frequencies", t => t.HasCheckConstraint("CK_maintenance_frequency_interval",
                "length(btrim(\"Name\")) > 0 AND ((\"Unit\"='Months' AND \"IntervalValue\" BETWEEN 1 AND 120) OR (\"Unit\"='Days' AND \"IntervalValue\" BETWEEN 1 AND 3650))"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Unit).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasData(DefaultFrequencies.Select((x, i) => new MaintenanceFrequency
            {
                Id = x.Id, Name = x.Name, IntervalValue = x.Months, Unit = MaintenanceIntervalUnit.Months, SortOrder = i + 1, IsActive = true
            }));
        });
        model.Entity<MaintenanceTemplate>(e =>
        {
            e.ToTable("maintenance_templates", t => t.HasCheckConstraint("CK_maintenance_template_name", "length(btrim(\"Name\")) > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(400);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Name).IsUnique();
        });
        model.Entity<MaintenanceTemplateItem>(e =>
        {
            e.ToTable("maintenance_template_items", t => t.HasCheckConstraint("CK_maintenance_template_item_text", "length(btrim(\"Text\")) > 0 AND \"Position\" >= 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Text).HasMaxLength(200).IsRequired();
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasOne(x => x.Template).WithMany(x => x.Items).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TemplateId, x.Position });
        });
        model.Entity<MaintenancePolicy>(e =>
        {
            e.ToTable("maintenance_policies", t =>
            {
                t.HasCheckConstraint("CK_maintenance_policy_target", "(\"CategoryId\" IS NULL) <> (\"EquipmentId\" IS NULL)");
                t.HasCheckConstraint("CK_maintenance_policy_frequency",
                    "(\"Mode\"='Periodic' AND ((\"FrequencyId\" IS NOT NULL AND \"CustomIntervalValue\" IS NULL AND \"CustomIntervalUnit\" IS NULL) OR " +
                    "(\"FrequencyId\" IS NULL AND \"CustomIntervalUnit\" IS NOT NULL AND ((\"CustomIntervalUnit\"='Months' AND \"CustomIntervalValue\" BETWEEN 1 AND 120) OR (\"CustomIntervalUnit\"='Days' AND \"CustomIntervalValue\" BETWEEN 1 AND 3650))))) OR " +
                    "(\"Mode\" IN ('Inherit','None') AND \"FrequencyId\" IS NULL AND \"CustomIntervalValue\" IS NULL AND \"CustomIntervalUnit\" IS NULL)");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Mode).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.CustomIntervalUnit).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Basis).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.UpdatedByName).HasMaxLength(256);
            e.HasIndex(x => x.CategoryId).IsUnique().HasFilter("\"CategoryId\" IS NOT NULL");
            e.HasIndex(x => x.EquipmentId).IsUnique().HasFilter("\"EquipmentId\" IS NOT NULL");
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Equipment).WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Frequency).WithMany().HasForeignKey(x => x.FrequencyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<MaintenanceRecord>(e =>
        {
            e.ToTable("maintenance_records", t =>
            {
                t.HasCheckConstraint("CK_maintenance_status_dates",
                    "(\"Status\"='Pending' AND \"StartedDate\" IS NULL AND \"CompletedDate\" IS NULL) OR " +
                    "(\"Status\"='InProgress' AND \"StartedDate\" IS NOT NULL AND \"CompletedDate\" IS NULL) OR " +
                    "(\"Status\"='Completed' AND \"StartedDate\" IS NOT NULL AND \"CompletedDate\" IS NOT NULL AND \"CompletedDate\" >= \"StartedDate\") OR " +
                    "(\"Status\"='Cancelled' AND \"CancelReason\" IS NOT NULL AND (\"CompletedDate\" IS NULL))");
                t.HasCheckConstraint("CK_maintenance_counts_as_preventive", "NOT \"CountsAsPreventive\" OR \"Type\" <> 'Preventive'");
                t.HasCheckConstraint("CK_maintenance_reschedules", "\"RescheduleCount\" >= 0 AND \"Revision\" >= 0");
                // A manual context always carries its justification; a started maintenance always has a context date.
                t.HasCheckConstraint("CK_maintenance_context",
                    "(\"ContextSource\" <> 'Manual' OR length(btrim(coalesce(\"ContextNote\", ''))) >= 10) AND " +
                    "(\"StartedDate\" IS NULL OR \"ContextSource\" <> 'Current')");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).UseIdentityAlwaysColumn();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ContextSource).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ContextCompaniesKnown).HasDefaultValue(true);
            e.Property(x => x.ContextCustodyKnown).HasDefaultValue(true);
            foreach (var p in new[] { "TechnicianName", "ExternalProvider", "CategoryName", "OwnerCompanyName", "UsingCompanyName", "AreaName", "ResponsibleName", "LocationName", "CreatedByName", "UpdatedByName" })
                e.Property(p).HasMaxLength(256);
            foreach (var p in new[] { "InitialPhysicalCondition", "InitialOperationalCondition", "FinalPhysicalCondition", "FinalOperationalCondition" })
                e.Property(p).HasMaxLength(100);
            foreach (var p in new[] { "Reason", "Diagnosis", "WorkPerformed", "Observations", "Recommendations", "CancelReason", "ContextNote" })
                e.Property(p).HasMaxLength(4000);
            // RN: never two open preventives for the same asset, also under simultaneous requests.
            e.HasIndex(x => x.EquipmentId).IsUnique().HasDatabaseName("IX_maintenance_records_open_preventive")
                .HasFilter("\"Type\"='Preventive' AND \"Status\" IN ('Pending','InProgress')");
            e.HasIndex(x => x.GeneratedFromId).IsUnique().HasFilter("\"GeneratedFromId\" IS NOT NULL");
            e.HasIndex(x => new { x.ScheduledDate, x.Status });
            e.HasIndex(x => new { x.EquipmentId, x.CompletedDate });
            e.HasIndex(x => new { x.CompletedDate, x.Status });
            e.HasOne(x => x.Equipment).WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Technician).WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Inspection).WithMany().HasForeignKey(x => x.InspectionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<MaintenanceRecord>().WithMany().HasForeignKey(x => x.GeneratedFromId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<MaintenanceActivity>(e =>
        {
            e.ToTable("maintenance_activities", t => t.HasCheckConstraint("CK_maintenance_activity_text", "length(btrim(\"Text\")) > 0 AND \"Position\" >= 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Text).HasMaxLength(200).IsRequired();
            e.Property(x => x.TemplateName).HasMaxLength(100);
            e.Property(x => x.Result).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne(x => x.Maintenance).WithMany(x => x.Activities).HasForeignKey(x => x.MaintenanceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<MaintenanceTemplateItem>().WithMany().HasForeignKey(x => x.TemplateItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.MaintenanceId, x.Position });
        });
        model.Entity<MaintenanceCost>(e =>
        {
            e.ToTable("maintenance_costs", t =>
            {
                t.HasCheckConstraint("CK_maintenance_cost_amounts", "\"Quantity\" > 0 AND \"UnitPrice\" >= 0 AND \"Subtotal\" = round(\"Quantity\" * \"UnitPrice\", 2)");
                t.HasCheckConstraint("CK_maintenance_cost_text", "length(btrim(\"Description\")) > 0");
                t.HasCheckConstraint("CK_maintenance_cost_void", "(NOT \"IsVoided\" AND \"VoidReason\" IS NULL AND \"VoidedAtUtc\" IS NULL) OR (\"IsVoided\" AND \"VoidReason\" IS NOT NULL AND \"VoidedAtUtc\" IS NOT NULL)");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Description).HasMaxLength(200).IsRequired();
            e.Property(x => x.Quantity).HasPrecision(12, 3);
            e.Property(x => x.UnitPrice).HasPrecision(14, 2);
            e.Property(x => x.Subtotal).HasPrecision(16, 2);
            e.Property(x => x.Supplier).HasMaxLength(160);
            e.Property(x => x.DocumentNumber).HasMaxLength(80);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.VoidReason).HasMaxLength(1000);
            e.Property(x => x.CreatedByName).HasMaxLength(256);
            e.Property(x => x.VoidedByName).HasMaxLength(256);
            e.HasOne(x => x.Maintenance).WithMany(x => x.Costs).HasForeignKey(x => x.MaintenanceId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.MaintenanceId, x.IsVoided });
        });
        model.Entity<MaintenanceAttachment>(e =>
        {
            e.ToTable("maintenance_attachments", t =>
            {
                t.HasCheckConstraint("CK_maintenance_attachment_kind", "(\"Kind\"='image' AND \"Format\" IN ('jpg','png')) OR (\"Kind\"='pdf' AND \"Format\"='pdf')");
                t.HasCheckConstraint("CK_maintenance_attachment_size", "\"ByteLength\" > 0 AND \"ByteLength\" <= 10485760");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Stage).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Kind).HasMaxLength(10);
            e.Property(x => x.StorageId).HasMaxLength(200).IsRequired();
            e.Property(x => x.Format).HasMaxLength(10);
            e.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            e.Property(x => x.FileName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.UploadedByName).HasMaxLength(256);
            e.HasIndex(x => new { x.MaintenanceId, x.Sha256 }).IsUnique();
            e.HasIndex(x => new { x.EquipmentId, x.UploadedAtUtc });
            e.HasOne(x => x.Maintenance).WithMany().HasForeignKey(x => x.MaintenanceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Equipment>().WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<MaintenanceUpload>(e =>
        {
            e.ToTable("maintenance_uploads", t =>
            {
                // The database itself refuses to note, and therefore to remove, anything outside the evidence folder.
                t.HasCheckConstraint("CK_maintenance_upload_folder", "\"StorageId\" LIKE 'inventario/mantenimientos/%'");
                t.HasCheckConstraint("CK_maintenance_upload_state", "\"State\" IN ('Sending','Confirmed','Removing','Removed') AND (\"ResolvedAtUtc\" IS NOT NULL) = (\"State\" IN ('Confirmed','Removed'))");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.StorageId).HasMaxLength(200).IsRequired();
            e.Property(x => x.Kind).HasMaxLength(10).IsRequired();
            e.Property(x => x.Format).HasMaxLength(10).IsRequired();
            e.Property(x => x.State).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.StorageId).IsUnique();
            e.HasIndex(x => x.RequestId);
            e.HasIndex(x => x.StartedAtUtc).HasFilter("\"State\" IN ('Sending','Removing')");
            e.HasOne<MaintenanceRecord>().WithMany().HasForeignKey(x => x.MaintenanceId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
