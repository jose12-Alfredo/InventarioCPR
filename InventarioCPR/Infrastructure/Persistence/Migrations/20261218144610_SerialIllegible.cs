using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SerialIllegible : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_equipment_serial",
                table: "equipment");

            migrationBuilder.AddCheckConstraint(
                name: "CK_equipment_serial",
                table: "equipment",
                sql: "(\"SerialAvailability\" = 'Recorded' AND nullif(btrim(\"SerialNumber\"), '') IS NOT NULL) OR (\"SerialAvailability\" IN ('NotRecorded', 'NotApplicable', 'Illegible') AND \"SerialNumber\" IS NULL) OR \"SerialAvailability\" = 'PendingVerification'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_equipment_serial",
                table: "equipment");

            migrationBuilder.AddCheckConstraint(
                name: "CK_equipment_serial",
                table: "equipment",
                sql: "(\"SerialAvailability\" = 'Recorded' AND nullif(btrim(\"SerialNumber\"), '') IS NOT NULL) OR (\"SerialAvailability\" IN ('NotRecorded', 'NotApplicable') AND \"SerialNumber\" IS NULL) OR \"SerialAvailability\" = 'PendingVerification'");
        }
    }
}
