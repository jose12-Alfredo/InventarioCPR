using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OperationalReadiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CategoryName",
                table: "asset_characteristic_revisions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MainCategoryName",
                table: "asset_characteristic_revisions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "database_identity",
                columns: table => new
                {
                    Slot = table.Column<short>(type: "smallint", nullable: false),
                    DatabaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Environment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_database_identity", x => x.Slot);
                    table.CheckConstraint("CK_database_identity_environment", "\"Environment\" IN ('Produccion','Pruebas')");
                    table.CheckConstraint("CK_database_identity_single", "\"Slot\" = 1");
                });

            migrationBuilder.Sql("""
                -- Nothing is corrected automatically: an existing conflict stops the migration without changes.
                DO $$ BEGIN
                    IF EXISTS(SELECT 1 FROM equipment_categories c JOIN equipment_categories p ON p."Id"=c."ParentId" WHERE p."ParentId" IS NOT NULL)
                        THEN RAISE EXCEPTION 'Existing categories have more than two levels; review them before migrating'; END IF;
                    IF EXISTS(SELECT 1 FROM equipment e WHERE EXISTS(SELECT 1 FROM equipment_categories c WHERE c."ParentId"=e."CategoryId"))
                        THEN RAISE EXCEPTION 'Existing assets belong to a category that groups subcategories; review them before migrating'; END IF;
                END $$;

                -- Hierarchy writes run one at a time. The lock is taken before any row lock, so two opposite moves wait instead of deadlocking.
                -- A repeatable-read snapshot could miss a change committed while waiting, so those writes are refused.
                CREATE FUNCTION serialize_category_hierarchy() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF current_setting('transaction_isolation')='repeatable read' THEN RAISE EXCEPTION 'Category hierarchy cannot change under repeatable read' USING ERRCODE='25001'; END IF;
                    PERFORM pg_advisory_xact_lock(7721001);
                    RETURN NULL;
                END $$;
                CREATE TRIGGER category_hierarchy_serialized BEFORE INSERT OR UPDATE OF "ParentId" ON equipment_categories FOR EACH STATEMENT EXECUTE FUNCTION serialize_category_hierarchy();

                CREATE FUNCTION enforce_category_levels() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE main uuid;
                BEGIN
                    IF NEW."ParentId" IS NULL OR (TG_OP='UPDATE' AND NEW."ParentId" IS NOT DISTINCT FROM OLD."ParentId") THEN RETURN NEW; END IF;
                    -- Conflicts with the share lock taken by asset writes in that same category.
                    SELECT "ParentId" INTO main FROM equipment_categories WHERE "Id"=NEW."ParentId" FOR NO KEY UPDATE;
                    IF main IS NOT NULL THEN RAISE EXCEPTION 'A subcategory cannot contain subcategories' USING ERRCODE='23514', CONSTRAINT='category_two_levels'; END IF;
                    IF EXISTS(SELECT 1 FROM equipment_categories WHERE "ParentId"=NEW."Id") THEN RAISE EXCEPTION 'A category with subcategories cannot become a subcategory' USING ERRCODE='23514', CONSTRAINT='category_two_levels'; END IF;
                    IF EXISTS(SELECT 1 FROM equipment WHERE "CategoryId"=NEW."ParentId") THEN RAISE EXCEPTION 'A category with its own assets cannot receive subcategories' USING ERRCODE='23514', CONSTRAINT='category_two_levels'; END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER category_two_levels BEFORE INSERT OR UPDATE OF "ParentId" ON equipment_categories FOR EACH ROW EXECUTE FUNCTION enforce_category_levels();

                CREATE FUNCTION enforce_asset_category_leaf() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP='UPDATE' AND NEW."CategoryId" IS NOT DISTINCT FROM OLD."CategoryId" THEN RETURN NEW; END IF;
                    IF current_setting('transaction_isolation')='repeatable read' THEN RAISE EXCEPTION 'An asset category cannot change under repeatable read' USING ERRCODE='25001'; END IF;
                    PERFORM 1 FROM equipment_categories WHERE "Id"=NEW."CategoryId" FOR SHARE;
                    IF EXISTS(SELECT 1 FROM equipment_categories WHERE "ParentId"=NEW."CategoryId") THEN RAISE EXCEPTION 'Assets belong to a subcategory, not to the category that groups it' USING ERRCODE='23514', CONSTRAINT='equipment_category_leaf'; END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER equipment_category_leaf BEFORE INSERT OR UPDATE OF "CategoryId" ON equipment FOR EACH ROW EXECUTE FUNCTION enforce_asset_category_leaf();

                -- The names come from the catalog at that moment; a caller cannot supply or omit them. Older records stay NULL.
                CREATE FUNCTION snapshot_characteristic_category() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    SELECT c."Name",p."Name" INTO NEW."CategoryName",NEW."MainCategoryName"
                        FROM equipment_categories c LEFT JOIN equipment_categories p ON p."Id"=c."ParentId" WHERE c."Id"=NEW."CategoryId";
                    RETURN NEW;
                END $$;
                CREATE TRIGGER characteristic_category_snapshot BEFORE INSERT ON asset_characteristic_revisions FOR EACH ROW EXECUTE FUNCTION snapshot_characteristic_category();

                CREATE FUNCTION protect_database_identity() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN RAISE EXCEPTION 'The identity of a database is permanent'; END $$;
                CREATE TRIGGER database_identity_permanent BEFORE UPDATE OR DELETE ON database_identity FOR EACH ROW EXECUTE FUNCTION protect_database_identity();
                CREATE TRIGGER database_identity_not_truncated BEFORE TRUNCATE ON database_identity FOR EACH STATEMENT EXECUTE FUNCTION protect_database_identity();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS(SELECT 1 FROM database_identity WHERE "Environment"='Produccion') OR EXISTS(SELECT 1 FROM asset_characteristic_revisions WHERE "CategoryName" IS NOT NULL) THEN
                        RAISE EXCEPTION 'This schema protects real data or recorded history; correct forward instead of reverting';
                    END IF;
                END $$;
                DROP TRIGGER characteristic_category_snapshot ON asset_characteristic_revisions; DROP TRIGGER equipment_category_leaf ON equipment;
                DROP TRIGGER category_two_levels ON equipment_categories; DROP TRIGGER category_hierarchy_serialized ON equipment_categories;
                DROP FUNCTION snapshot_characteristic_category(); DROP FUNCTION enforce_asset_category_leaf(); DROP FUNCTION enforce_category_levels(); DROP FUNCTION serialize_category_hierarchy();
                """);

            migrationBuilder.DropTable(
                name: "database_identity");
            migrationBuilder.Sql("DROP FUNCTION protect_database_identity();");

            migrationBuilder.DropColumn(
                name: "CategoryName",
                table: "asset_characteristic_revisions");

            migrationBuilder.DropColumn(
                name: "MainCategoryName",
                table: "asset_characteristic_revisions");
        }
    }
}
