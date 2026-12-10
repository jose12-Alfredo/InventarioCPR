using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CategoryParents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_equipment_categories_Name",
                table: "equipment_categories");

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                table: "equipment_categories",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_equipment_categories_Name",
                table: "equipment_categories",
                column: "Name",
                unique: true,
                filter: "\"ParentId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_equipment_categories_ParentId_Name",
                table: "equipment_categories",
                columns: new[] { "ParentId", "Name" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_categories_parent",
                table: "equipment_categories",
                sql: "\"ParentId\" IS NULL OR \"ParentId\" <> \"Id\"");

            migrationBuilder.AddForeignKey(
                name: "FK_equipment_categories_equipment_categories_ParentId",
                table: "equipment_categories",
                column: "ParentId",
                principalTable: "equipment_categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS(SELECT 1 FROM equipment_categories WHERE "ParentId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Subcategories are in use; preserve the schema instead of discarding their grouping';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_equipment_categories_equipment_categories_ParentId",
                table: "equipment_categories");

            migrationBuilder.DropIndex(
                name: "IX_equipment_categories_Name",
                table: "equipment_categories");

            migrationBuilder.DropIndex(
                name: "IX_equipment_categories_ParentId_Name",
                table: "equipment_categories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_categories_parent",
                table: "equipment_categories");

            migrationBuilder.DropColumn(
                name: "ParentId",
                table: "equipment_categories");

            migrationBuilder.CreateIndex(
                name: "IX_equipment_categories_Name",
                table: "equipment_categories",
                column: "Name",
                unique: true);
        }
    }
}
