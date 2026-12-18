using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InventoryColumnPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inventory_column_preferences",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryScope = table.Column<Guid>(type: "uuid", nullable: false),
                    View = table.Column<string>(type: "text", nullable: false),
                    Columns = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_column_preferences", x => new { x.UserId, x.CategoryScope, x.View });
                    table.CheckConstraint("CK_inventory_columns_view", "\"View\" IN ('desktop','tablet','cards')");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventory_column_preferences");
        }
    }
}
