using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContextualAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "WorkerDepartmentName",
                table: "equipment_custodies",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(240)",
                oldMaxLength: 240);

            migrationBuilder.AlterColumn<string>(
                name: "WorkerAreaName",
                table: "equipment_custodies",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(240)",
                oldMaxLength: 240);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkerAreaId",
                table: "equipment_custodies",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "DepartmentId",
                table: "areas",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_areas_Name",
                table: "areas",
                column: "Name",
                unique: true,
                filter: "\"DepartmentId\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS(SELECT 1 FROM areas WHERE "DepartmentId" IS NULL)
                        OR EXISTS(SELECT 1 FROM equipment_custodies WHERE "WorkerAreaId" IS NULL
                            OR "WorkerAreaName" IS NULL OR "WorkerDepartmentName" IS NULL) THEN
                        RAISE EXCEPTION 'Optional organization is in use; preserve the schema and history instead of inventing values';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropIndex(
                name: "IX_areas_Name",
                table: "areas");

            migrationBuilder.AlterColumn<string>(
                name: "WorkerDepartmentName",
                table: "equipment_custodies",
                type: "character varying(240)",
                maxLength: 240,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(240)",
                oldMaxLength: 240,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "WorkerAreaName",
                table: "equipment_custodies",
                type: "character varying(240)",
                maxLength: 240,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(240)",
                oldMaxLength: 240,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkerAreaId",
                table: "equipment_custodies",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DepartmentId",
                table: "areas",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
