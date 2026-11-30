using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DynamicAssetCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "equipment_categories",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "equipment_categories",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Icon",
                table: "equipment_categories",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "inventory");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "equipment_categories",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "equipment_categories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Help",
                table: "category_attribute_definitions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "category_attribute_definitions",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRequired",
                table: "category_attribute_definitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxLength",
                table: "category_attribute_definitions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Maximum",
                table: "category_attribute_definitions",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Minimum",
                table: "category_attribute_definitions",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "category_attribute_definitions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Deterministic category codes only. Asset codes/IDs and all historical values stay untouched.
            migrationBuilder.Sql("UPDATE equipment_categories SET \"Code\"='CAT-' || upper(replace(\"Id\"::text,'-',''));");

            migrationBuilder.CreateTable(
                name: "asset_characteristic_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_characteristic_revisions", x => x.Id);
                    table.UniqueConstraint("AK_asset_characteristic_revisions_Id_CategoryId", x => new { x.Id, x.CategoryId });
                    table.ForeignKey(
                        name: "FK_asset_characteristic_revisions_equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_characteristic_revisions_equipment_categories_Categor~",
                        column: x => x.CategoryId,
                        principalTable: "equipment_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "category_attribute_options",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Label = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_category_attribute_options", x => x.Id);
                    table.UniqueConstraint("AK_category_attribute_options_Id_DefinitionId", x => new { x.Id, x.DefinitionId });
                    table.ForeignKey(
                        name: "FK_category_attribute_options_category_attribute_definitions_D~",
                        column: x => x.DefinitionId,
                        principalTable: "category_attribute_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_characteristic_values",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TextValue = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    IntegerValue = table.Column<long>(type: "bigint", nullable: true),
                    DecimalValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    DateValue = table.Column<DateOnly>(type: "date", nullable: true),
                    BooleanValue = table.Column<bool>(type: "boolean", nullable: true),
                    IsSelection = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_characteristic_values", x => x.Id);
                    table.UniqueConstraint("AK_asset_characteristic_values_Id_DefinitionId", x => new { x.Id, x.DefinitionId });
                    table.CheckConstraint("CK_asset_characteristic_one_value", "num_nonnulls(\"TextValue\",\"IntegerValue\",\"DecimalValue\",\"DateValue\",\"BooleanValue\") + CASE WHEN \"IsSelection\" THEN 1 ELSE 0 END = 1");
                    table.ForeignKey(
                        name: "FK_asset_characteristic_values_asset_characteristic_revisions_~",
                        columns: x => new { x.RevisionId, x.CategoryId },
                        principalTable: "asset_characteristic_revisions",
                        principalColumns: new[] { "Id", "CategoryId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_characteristic_values_category_attribute_definitions_~",
                        columns: x => new { x.DefinitionId, x.CategoryId },
                        principalTable: "category_attribute_definitions",
                        principalColumns: new[] { "Id", "CategoryId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_characteristic_selections",
                columns: table => new
                {
                    ValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    OptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_characteristic_selections", x => new { x.ValueId, x.OptionId });
                    table.ForeignKey(
                        name: "FK_asset_characteristic_selections_asset_characteristic_values~",
                        columns: x => new { x.ValueId, x.DefinitionId },
                        principalTable: "asset_characteristic_values",
                        principalColumns: new[] { "Id", "DefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_characteristic_selections_category_attribute_options_~",
                        columns: x => new { x.OptionId, x.DefinitionId },
                        principalTable: "category_attribute_options",
                        principalColumns: new[] { "Id", "DefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_equipment_categories_Code",
                table: "equipment_categories",
                column: "Code",
                unique: true,
                filter: "\"Code\" <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "CK_attribute_limits",
                table: "category_attribute_definitions",
                sql: "(\"Minimum\" IS NULL OR \"Maximum\" IS NULL OR \"Minimum\" <= \"Maximum\") AND (\"MaxLength\" IS NULL OR \"MaxLength\" BETWEEN 1 AND 8000)");

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_revisions_CategoryId",
                table: "asset_characteristic_revisions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_revisions_EquipmentId_Revision",
                table: "asset_characteristic_revisions",
                columns: new[] { "EquipmentId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_selections_OptionId_DefinitionId",
                table: "asset_characteristic_selections",
                columns: new[] { "OptionId", "DefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_selections_ValueId_DefinitionId",
                table: "asset_characteristic_selections",
                columns: new[] { "ValueId", "DefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_DefinitionId_CategoryId",
                table: "asset_characteristic_values",
                columns: new[] { "DefinitionId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_DefinitionId_DateValue",
                table: "asset_characteristic_values",
                columns: new[] { "DefinitionId", "DateValue" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_DefinitionId_DecimalValue",
                table: "asset_characteristic_values",
                columns: new[] { "DefinitionId", "DecimalValue" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_DefinitionId_IntegerValue",
                table: "asset_characteristic_values",
                columns: new[] { "DefinitionId", "IntegerValue" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_RevisionId_CategoryId",
                table: "asset_characteristic_values",
                columns: new[] { "RevisionId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_RevisionId_DefinitionId",
                table: "asset_characteristic_values",
                columns: new[] { "RevisionId", "DefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_category_attribute_options_DefinitionId_Key",
                table: "category_attribute_options",
                columns: new[] { "DefinitionId", "Key" },
                unique: true);

            migrationBuilder.Sql("""
                CREATE FUNCTION protect_category_characteristic_history() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN RAISE EXCEPTION 'Category definitions and characteristic history are immutable'; END $$;
                CREATE TRIGGER category_definitions_immutable BEFORE UPDATE OR DELETE ON category_attribute_definitions FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();
                CREATE TRIGGER category_options_immutable BEFORE UPDATE OR DELETE ON category_attribute_options FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();
                CREATE TRIGGER characteristic_revisions_immutable BEFORE UPDATE OR DELETE ON asset_characteristic_revisions FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();
                CREATE TRIGGER characteristic_values_immutable BEFORE UPDATE OR DELETE ON asset_characteristic_values FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();
                CREATE TRIGGER characteristic_selections_immutable BEFORE UPDATE OR DELETE ON asset_characteristic_selections FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();

                CREATE FUNCTION validate_characteristic_value_type() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE kind text; d record; parent_xid bigint;
                BEGIN
                    SELECT * INTO d FROM category_attribute_definitions WHERE "Id"=NEW."DefinitionId"; kind:=d."ValueKind";
                    SELECT xmin::text::bigint INTO parent_xid FROM asset_characteristic_revisions WHERE "Id"=NEW."RevisionId";
                    IF parent_xid IS NULL OR pg_xact_status(parent_xid::text::xid8) IS DISTINCT FROM 'in progress' THEN RAISE EXCEPTION 'Cannot append to a committed characteristic snapshot'; END IF;
                    IF NOT ((kind IN ('Text','LongText') AND NEW."TextValue" IS NOT NULL) OR
                        (kind='Integer' AND NEW."IntegerValue" IS NOT NULL) OR
                        (kind='Number' AND NEW."DecimalValue" IS NOT NULL) OR
                        (kind='Date' AND NEW."DateValue" IS NOT NULL) OR
                        (kind='Boolean' AND NEW."BooleanValue" IS NOT NULL) OR
                        (kind IN ('Select','MultiSelect') AND NEW."IsSelection")) THEN
                        RAISE EXCEPTION 'Characteristic type does not match its definition';
                    END IF;
                    IF (NEW."TextValue" IS NOT NULL AND length(NEW."TextValue")>coalesce(d."MaxLength",CASE WHEN kind='Text' THEN 500 ELSE 8000 END)) OR
                       (coalesce(NEW."DecimalValue",NEW."IntegerValue"::numeric)<d."Minimum") OR
                       (coalesce(NEW."DecimalValue",NEW."IntegerValue"::numeric)>d."Maximum") THEN RAISE EXCEPTION 'Characteristic exceeds its definition limits'; END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER characteristic_value_type BEFORE INSERT ON asset_characteristic_values FOR EACH ROW EXECUTE FUNCTION validate_characteristic_value_type();

                CREATE FUNCTION validate_characteristic_selection_count() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE value_id uuid; selection boolean; kind text; total bigint;
                BEGIN
                    IF TG_TABLE_NAME='asset_characteristic_values' THEN value_id:=NEW."Id"; ELSE value_id:=NEW."ValueId"; END IF;
                    SELECT v."IsSelection",d."ValueKind" INTO selection,kind FROM asset_characteristic_values v JOIN category_attribute_definitions d ON d."Id"=v."DefinitionId" WHERE v."Id"=value_id;
                    SELECT count(*) INTO total FROM asset_characteristic_selections WHERE "ValueId"=value_id;
                    IF (selection AND (total<1 OR (kind='Select' AND total<>1))) OR (NOT selection AND total<>0) THEN RAISE EXCEPTION 'Invalid selection cardinality'; END IF;
                    RETURN NEW;
                END $$;
                CREATE CONSTRAINT TRIGGER characteristic_selection_cardinality AFTER INSERT ON asset_characteristic_values DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION validate_characteristic_selection_count();
                CREATE CONSTRAINT TRIGGER characteristic_option_cardinality AFTER INSERT ON asset_characteristic_selections DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION validate_characteristic_selection_count();

                CREATE FUNCTION protect_category_identity() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP='DELETE' THEN RAISE EXCEPTION 'Deactivate categories instead of deleting'; END IF;
                    IF NEW."Code" IS DISTINCT FROM OLD."Code" AND OLD."Code"<>'' THEN RAISE EXCEPTION 'Category code is stable'; END IF;
                    IF NEW."TechnicalProfile" IS DISTINCT FROM OLD."TechnicalProfile" AND EXISTS(SELECT 1 FROM equipment WHERE "CategoryId"=OLD."Id") THEN RAISE EXCEPTION 'Used category profile is stable'; END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER category_identity_stable BEFORE UPDATE OR DELETE ON equipment_categories FOR EACH ROW EXECUTE FUNCTION protect_category_identity();

                CREATE FUNCTION protect_characteristic_identity_insert() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE old record; parent_xid bigint;
                BEGIN
                    IF TG_TABLE_NAME='category_attribute_definitions' THEN
                        SELECT * INTO old FROM category_attribute_definitions WHERE "CategoryId"=NEW."CategoryId" AND "Key"=NEW."Key" ORDER BY "Revision" DESC LIMIT 1;
                        IF FOUND AND (old."ValueKind" IS DISTINCT FROM NEW."ValueKind" OR old."Unit" IS DISTINCT FROM NEW."Unit" OR NEW."Revision"<=old."Revision") THEN RAISE EXCEPTION 'Stable characteristic identity cannot change type/unit or reuse a revision'; END IF;
                    ELSIF TG_TABLE_NAME='category_attribute_options' THEN
                        SELECT xmin::text::bigint INTO parent_xid FROM category_attribute_definitions WHERE "Id"=NEW."DefinitionId";
                        IF parent_xid IS NULL OR pg_xact_status(parent_xid::text::xid8) IS DISTINCT FROM 'in progress' THEN RAISE EXCEPTION 'Cannot append to a committed definition'; END IF;
                    ELSE
                        SELECT xmin::text::bigint INTO parent_xid FROM asset_characteristic_values WHERE "Id"=NEW."ValueId";
                        IF parent_xid IS NULL OR pg_xact_status(parent_xid::text::xid8) IS DISTINCT FROM 'in progress' THEN RAISE EXCEPTION 'Cannot append to committed selections'; END IF;
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER characteristic_definition_identity BEFORE INSERT ON category_attribute_definitions FOR EACH ROW EXECUTE FUNCTION protect_characteristic_identity_insert();
                CREATE TRIGGER characteristic_options_snapshot BEFORE INSERT ON category_attribute_options FOR EACH ROW EXECUTE FUNCTION protect_characteristic_identity_insert();
                CREATE TRIGGER characteristic_selections_snapshot BEFORE INSERT ON asset_characteristic_selections FOR EACH ROW EXECUTE FUNCTION protect_characteristic_identity_insert();
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM asset_characteristic_revisions) OR EXISTS(SELECT 1 FROM category_attribute_definitions WHERE "Help" IS NOT NULL OR "Revision">1 OR "ValueKind" NOT IN ('Text','Number','Boolean') OR "IsRequired" OR NOT "IsActive") OR EXISTS(SELECT 1 FROM equipment_operations WHERE "EntityType"='Category') THEN RAISE EXCEPTION 'Cannot remove configured categories or characteristic history'; END IF; END $$;
                DROP TRIGGER category_identity_stable ON equipment_categories;
                DROP TRIGGER category_definitions_immutable ON category_attribute_definitions;
                DROP TRIGGER category_options_immutable ON category_attribute_options;
                DROP TRIGGER characteristic_revisions_immutable ON asset_characteristic_revisions;
                DROP TRIGGER characteristic_values_immutable ON asset_characteristic_values;
                DROP TRIGGER characteristic_selections_immutable ON asset_characteristic_selections;
                DROP TRIGGER characteristic_value_type ON asset_characteristic_values;
                DROP TRIGGER characteristic_selection_cardinality ON asset_characteristic_values;
                DROP TRIGGER characteristic_option_cardinality ON asset_characteristic_selections;
                DROP TRIGGER characteristic_definition_identity ON category_attribute_definitions;
                DROP TRIGGER characteristic_options_snapshot ON category_attribute_options;
                DROP TRIGGER characteristic_selections_snapshot ON asset_characteristic_selections;
                DROP FUNCTION protect_characteristic_identity_insert();
                DROP FUNCTION protect_category_characteristic_history(); DROP FUNCTION validate_characteristic_value_type(); DROP FUNCTION validate_characteristic_selection_count(); DROP FUNCTION protect_category_identity();
                """
            );
            migrationBuilder.DropTable(
                name: "asset_characteristic_selections");

            migrationBuilder.DropTable(
                name: "asset_characteristic_values");

            migrationBuilder.DropTable(
                name: "category_attribute_options");

            migrationBuilder.DropTable(
                name: "asset_characteristic_revisions");

            migrationBuilder.DropIndex(
                name: "IX_equipment_categories_Code",
                table: "equipment_categories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_attribute_limits",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "equipment_categories");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "equipment_categories");

            migrationBuilder.DropColumn(
                name: "Icon",
                table: "equipment_categories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "equipment_categories");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "equipment_categories");

            migrationBuilder.DropColumn(
                name: "Help",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "IsRequired",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "MaxLength",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "Maximum",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "Minimum",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "category_attribute_definitions");
        }
    }
}
