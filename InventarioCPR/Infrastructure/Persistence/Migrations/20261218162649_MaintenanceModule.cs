using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "maintenance_frequencies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    IntervalValue = table.Column<int>(type: "integer", nullable: false),
                    Unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_frequencies", x => x.Id);
                    table.CheckConstraint("CK_maintenance_frequency_interval", "length(btrim(\"Name\")) > 0 AND ((\"Unit\"='Months' AND \"IntervalValue\" BETWEEN 1 AND 120) OR (\"Unit\"='Days' AND \"IntervalValue\" BETWEEN 1 AND 3650))");
                });

            migrationBuilder.CreateTable(
                name: "maintenance_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ScheduledDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OriginalScheduledDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RescheduleCount = table.Column<int>(type: "integer", nullable: false),
                    StartedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CompletedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    TechnicianId = table.Column<Guid>(type: "uuid", nullable: true),
                    TechnicianName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ExternalProvider = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Reason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Diagnosis = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WorkPerformed = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Observations = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Recommendations = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    InitialPhysicalCondition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InitialOperationalCondition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FinalPhysicalCondition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FinalOperationalCondition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InspectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CountsAsPreventive = table.Column<bool>(type: "boolean", nullable: false),
                    GeneratedFromId = table.Column<Guid>(type: "uuid", nullable: true),
                    NextScheduledDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CategoryName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    OwnerCompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnerCompanyName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UsingCompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    UsingCompanyName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    AreaName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ResponsibleName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    LocationName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ContextSource = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ContextDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ContextNote = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ContextCompaniesKnown = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ContextCustodyKnown = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_records", x => x.Id);
                    table.CheckConstraint("CK_maintenance_context", "(\"ContextSource\" <> 'Manual' OR length(btrim(coalesce(\"ContextNote\", ''))) >= 10) AND (\"StartedDate\" IS NULL OR \"ContextSource\" <> 'Current')");
                    table.CheckConstraint("CK_maintenance_counts_as_preventive", "NOT \"CountsAsPreventive\" OR \"Type\" <> 'Preventive'");
                    table.CheckConstraint("CK_maintenance_reschedules", "\"RescheduleCount\" >= 0 AND \"Revision\" >= 0");
                    table.CheckConstraint("CK_maintenance_status_dates", "(\"Status\"='Pending' AND \"StartedDate\" IS NULL AND \"CompletedDate\" IS NULL) OR (\"Status\"='InProgress' AND \"StartedDate\" IS NOT NULL AND \"CompletedDate\" IS NULL) OR (\"Status\"='Completed' AND \"StartedDate\" IS NOT NULL AND \"CompletedDate\" IS NOT NULL AND \"CompletedDate\" >= \"StartedDate\") OR (\"Status\"='Cancelled' AND \"CancelReason\" IS NOT NULL AND (\"CompletedDate\" IS NULL))");
                    table.ForeignKey(
                        name: "FK_maintenance_records_equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_records_equipment_inspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "equipment_inspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_records_maintenance_records_GeneratedFromId",
                        column: x => x.GeneratedFromId,
                        principalTable: "maintenance_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_records_staff_members_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "staff_members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_templates", x => x.Id);
                    table.CheckConstraint("CK_maintenance_template_name", "length(btrim(\"Name\")) > 0");
                });

            migrationBuilder.CreateTable(
                name: "maintenance_attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Stage = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    StorageId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Format = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    StorageVersion = table.Column<long>(type: "bigint", nullable: true),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ByteLength = table.Column<long>(type: "bigint", nullable: false),
                    Width = table.Column<int>(type: "integer", nullable: true),
                    Height = table.Column<int>(type: "integer", nullable: true),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    UploadedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UploadedById = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_attachments", x => x.Id);
                    table.CheckConstraint("CK_maintenance_attachment_kind", "(\"Kind\"='image' AND \"Format\" IN ('jpg','png')) OR (\"Kind\"='pdf' AND \"Format\"='pdf')");
                    table.CheckConstraint("CK_maintenance_attachment_size", "\"ByteLength\" > 0 AND \"ByteLength\" <= 10485760");
                    table.ForeignKey(
                        name: "FK_maintenance_attachments_equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_attachments_maintenance_records_MaintenanceId",
                        column: x => x.MaintenanceId,
                        principalTable: "maintenance_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_costs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Subtotal = table.Column<decimal>(type: "numeric(16,2)", precision: 16, scale: 2, nullable: false),
                    Supplier = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    DocumentNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsVoided = table.Column<bool>(type: "boolean", nullable: false),
                    VoidReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    VoidedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    VoidedById = table.Column<Guid>(type: "uuid", nullable: true),
                    VoidedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_costs", x => x.Id);
                    table.CheckConstraint("CK_maintenance_cost_amounts", "\"Quantity\" > 0 AND \"UnitPrice\" >= 0 AND \"Subtotal\" = round(\"Quantity\" * \"UnitPrice\", 2)");
                    table.CheckConstraint("CK_maintenance_cost_text", "length(btrim(\"Description\")) > 0");
                    table.CheckConstraint("CK_maintenance_cost_void", "(NOT \"IsVoided\" AND \"VoidReason\" IS NULL AND \"VoidedAtUtc\" IS NULL) OR (\"IsVoided\" AND \"VoidReason\" IS NOT NULL AND \"VoidedAtUtc\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_maintenance_costs_maintenance_records_MaintenanceId",
                        column: x => x.MaintenanceId,
                        principalTable: "maintenance_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_policies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Mode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    FrequencyId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomIntervalValue = table.Column<int>(type: "integer", nullable: true),
                    CustomIntervalUnit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Basis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_policies", x => x.Id);
                    table.CheckConstraint("CK_maintenance_policy_frequency", "(\"Mode\"='Periodic' AND ((\"FrequencyId\" IS NOT NULL AND \"CustomIntervalValue\" IS NULL AND \"CustomIntervalUnit\" IS NULL) OR (\"FrequencyId\" IS NULL AND \"CustomIntervalUnit\" IS NOT NULL AND ((\"CustomIntervalUnit\"='Months' AND \"CustomIntervalValue\" BETWEEN 1 AND 120) OR (\"CustomIntervalUnit\"='Days' AND \"CustomIntervalValue\" BETWEEN 1 AND 3650))))) OR (\"Mode\" IN ('Inherit','None') AND \"FrequencyId\" IS NULL AND \"CustomIntervalValue\" IS NULL AND \"CustomIntervalUnit\" IS NULL)");
                    table.CheckConstraint("CK_maintenance_policy_target", "(\"CategoryId\" IS NULL) <> (\"EquipmentId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_maintenance_policies_equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_policies_equipment_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "equipment_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_policies_maintenance_frequencies_FrequencyId",
                        column: x => x.FrequencyId,
                        principalTable: "maintenance_frequencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_policies_maintenance_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "maintenance_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_template_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_template_items", x => x.Id);
                    table.CheckConstraint("CK_maintenance_template_item_text", "length(btrim(\"Text\")) > 0 AND \"Position\" >= 0");
                    table.ForeignKey(
                        name: "FK_maintenance_template_items_maintenance_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "maintenance_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_activities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TemplateItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    TemplateName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Applies = table.Column<bool>(type: "boolean", nullable: false),
                    Result = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_activities", x => x.Id);
                    table.CheckConstraint("CK_maintenance_activity_text", "length(btrim(\"Text\")) > 0 AND \"Position\" >= 0");
                    table.ForeignKey(
                        name: "FK_maintenance_activities_maintenance_records_MaintenanceId",
                        column: x => x.MaintenanceId,
                        principalTable: "maintenance_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_activities_maintenance_template_items_TemplateI~",
                        column: x => x.TemplateItemId,
                        principalTable: "maintenance_template_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "maintenance_frequencies",
                columns: new[] { "Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit" },
                values: new object[,]
                {
                    { new Guid("6f0c1a10-0001-4c2e-9a51-6d1f0b7a0001"), 1, true, "Mensual", 0, 1, "Months" },
                    { new Guid("6f0c1a10-0002-4c2e-9a51-6d1f0b7a0002"), 2, true, "Bimestral", 0, 2, "Months" },
                    { new Guid("6f0c1a10-0003-4c2e-9a51-6d1f0b7a0003"), 3, true, "Trimestral", 0, 3, "Months" },
                    { new Guid("6f0c1a10-0004-4c2e-9a51-6d1f0b7a0004"), 4, true, "Cuatrimestral", 0, 4, "Months" },
                    { new Guid("6f0c1a10-0006-4c2e-9a51-6d1f0b7a0006"), 6, true, "Semestral", 0, 5, "Months" },
                    { new Guid("6f0c1a10-0012-4c2e-9a51-6d1f0b7a0012"), 12, true, "Anual", 0, 6, "Months" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_activities_MaintenanceId_Position",
                table: "maintenance_activities",
                columns: new[] { "MaintenanceId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_activities_TemplateItemId",
                table: "maintenance_activities",
                column: "TemplateItemId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_attachments_EquipmentId_UploadedAtUtc",
                table: "maintenance_attachments",
                columns: new[] { "EquipmentId", "UploadedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_attachments_MaintenanceId_Sha256",
                table: "maintenance_attachments",
                columns: new[] { "MaintenanceId", "Sha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_costs_MaintenanceId_IsVoided",
                table: "maintenance_costs",
                columns: new[] { "MaintenanceId", "IsVoided" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_frequencies_Name",
                table: "maintenance_frequencies",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_policies_CategoryId",
                table: "maintenance_policies",
                column: "CategoryId",
                unique: true,
                filter: "\"CategoryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_policies_EquipmentId",
                table: "maintenance_policies",
                column: "EquipmentId",
                unique: true,
                filter: "\"EquipmentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_policies_FrequencyId",
                table: "maintenance_policies",
                column: "FrequencyId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_policies_TemplateId",
                table: "maintenance_policies",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_CompletedDate_Status",
                table: "maintenance_records",
                columns: new[] { "CompletedDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_EquipmentId_CompletedDate",
                table: "maintenance_records",
                columns: new[] { "EquipmentId", "CompletedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_GeneratedFromId",
                table: "maintenance_records",
                column: "GeneratedFromId",
                unique: true,
                filter: "\"GeneratedFromId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_InspectionId",
                table: "maintenance_records",
                column: "InspectionId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_Number",
                table: "maintenance_records",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_open_preventive",
                table: "maintenance_records",
                column: "EquipmentId",
                unique: true,
                filter: "\"Type\"='Preventive' AND \"Status\" IN ('Pending','InProgress')");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_ScheduledDate_Status",
                table: "maintenance_records",
                columns: new[] { "ScheduledDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_records_TechnicianId",
                table: "maintenance_records",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_template_items_TemplateId_Position",
                table: "maintenance_template_items",
                columns: new[] { "TemplateId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_templates_Name",
                table: "maintenance_templates",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "maintenance_activities");

            migrationBuilder.DropTable(
                name: "maintenance_attachments");

            migrationBuilder.DropTable(
                name: "maintenance_costs");

            migrationBuilder.DropTable(
                name: "maintenance_policies");

            migrationBuilder.DropTable(
                name: "maintenance_template_items");

            migrationBuilder.DropTable(
                name: "maintenance_records");

            migrationBuilder.DropTable(
                name: "maintenance_frequencies");

            migrationBuilder.DropTable(
                name: "maintenance_templates");
        }
    }
}
