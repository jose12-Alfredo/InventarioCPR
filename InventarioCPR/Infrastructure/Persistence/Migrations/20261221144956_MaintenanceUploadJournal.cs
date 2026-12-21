using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceUploadJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "maintenance_uploads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Format = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastAttemptAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_uploads", x => x.Id);
                    table.CheckConstraint("CK_maintenance_upload_folder", "\"StorageId\" LIKE 'inventario/mantenimientos/%'");
                    table.CheckConstraint("CK_maintenance_upload_state", "\"State\" IN ('Sending','Confirmed','Removing','Removed') AND (\"ResolvedAtUtc\" IS NOT NULL) = (\"State\" IN ('Confirmed','Removed'))");
                    table.ForeignKey(
                        name: "FK_maintenance_uploads_maintenance_records_MaintenanceId",
                        column: x => x.MaintenanceId,
                        principalTable: "maintenance_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_uploads_MaintenanceId",
                table: "maintenance_uploads",
                column: "MaintenanceId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_uploads_RequestId",
                table: "maintenance_uploads",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_uploads_StartedAtUtc",
                table: "maintenance_uploads",
                column: "StartedAtUtc",
                filter: "\"State\" IN ('Sending','Removing')");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_uploads_StorageId",
                table: "maintenance_uploads",
                column: "StorageId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "maintenance_uploads");
        }
    }
}
