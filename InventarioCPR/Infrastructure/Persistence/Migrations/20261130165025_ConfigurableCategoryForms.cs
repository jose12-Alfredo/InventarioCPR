using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfigurableCategoryForms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_asset_characteristic_values_RevisionId_DefinitionId",
                table: "asset_characteristic_values");

            migrationBuilder.AddColumn<string>(
                name: "ControlKind",
                table: "category_attribute_definitions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Simple");

            migrationBuilder.AddColumn<string>(
                name: "GroupKey",
                table: "category_attribute_definitions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRepeatable",
                table: "category_attribute_definitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LibraryId",
                table: "category_attribute_definitions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LibraryRevision",
                table: "category_attribute_definitions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxItems",
                table: "category_attribute_definitions",
                type: "integer",
                nullable: false,
                defaultValue: 25);

            migrationBuilder.AddColumn<int>(
                name: "MinItems",
                table: "category_attribute_definitions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "GroupRowId",
                table: "asset_characteristic_values",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "asset_characteristic_group_rows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupKey = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OccurrenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_characteristic_group_rows", x => x.Id);
                    table.UniqueConstraint("AK_asset_characteristic_group_rows_Id_RevisionId_CategoryId", x => new { x.Id, x.RevisionId, x.CategoryId });
                    table.ForeignKey(
                        name: "FK_asset_characteristic_group_rows_asset_characteristic_revisi~",
                        columns: x => new { x.RevisionId, x.CategoryId },
                        principalTable: "asset_characteristic_revisions",
                        principalColumns: new[] { "Id", "CategoryId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "characteristic_library_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdentityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SpecificationJson = table.Column<string>(type: "jsonb", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_characteristic_library_revisions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_GroupRowId_DefinitionId",
                table: "asset_characteristic_values",
                columns: new[] { "GroupRowId", "DefinitionId" },
                unique: true,
                filter: "\"GroupRowId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_GroupRowId_RevisionId_CategoryId",
                table: "asset_characteristic_values",
                columns: new[] { "GroupRowId", "RevisionId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_RevisionId_DefinitionId",
                table: "asset_characteristic_values",
                columns: new[] { "RevisionId", "DefinitionId" },
                unique: true,
                filter: "\"GroupRowId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_group_rows_RevisionId_CategoryId",
                table: "asset_characteristic_group_rows",
                columns: new[] { "RevisionId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_group_rows_RevisionId_GroupKey_Occurre~",
                table: "asset_characteristic_group_rows",
                columns: new[] { "RevisionId", "GroupKey", "OccurrenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_characteristic_library_revisions_Code_Revision",
                table: "characteristic_library_revisions",
                columns: new[] { "Code", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_characteristic_library_revisions_IdentityId_Revision",
                table: "characteristic_library_revisions",
                columns: new[] { "IdentityId", "Revision" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_asset_characteristic_values_asset_characteristic_group_rows~",
                table: "asset_characteristic_values",
                columns: new[] { "GroupRowId", "RevisionId", "CategoryId" },
                principalTable: "asset_characteristic_group_rows",
                principalColumns: new[] { "Id", "RevisionId", "CategoryId" },
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                INSERT INTO characteristic_library_revisions ("Id","IdentityId","Revision","Code","Name","SpecificationJson","IsActive","ActorId","ActorName","RecordedAtUtc")
                SELECT md5('formlib-version-'||k.kind)::uuid,md5('formlib-'||k.kind)::uuid,1,'SYSTEM_'||upper(k.kind),k.label,
                    jsonb_build_object('Kind',k.kind,'Key','builtin_'||lower(k.kind),'Label',k.label,'ValueKind',0,'Active',true,'Required',false),true,
                    '00000000-0000-0000-0000-000000000000'::uuid,'Migración de compatibilidad',now()
                FROM (VALUES ('Brand','Marca',0),('Model','Modelo',10),('Serial','Número de serie',20),('Processor','Procesador',30),('Ram','Memoria RAM y módulos',40),('Storage','Almacenamiento y discos',50),('OperatingSystem','Sistema operativo',60)) k(kind,label,sort_order);

                DO $$ BEGIN IF EXISTS(SELECT 1 FROM category_attribute_definitions WHERE "Key" IN ('builtin_brand','builtin_model','builtin_serial','builtin_processor','builtin_ram','builtin_storage','builtin_operatingsystem')) THEN RAISE EXCEPTION 'Legacy key collides with a compatibility block; review mapping before migration'; END IF; END $$;

                -- One-time compatibility only: materialize the old visible fields as editable definitions.
                -- New categories receive nothing; no runtime profile/name rule is retained.
                INSERT INTO category_attribute_definitions ("Id","CategoryId","Key","Revision","Label","ValueKind","IsActive","IsRequired","SortOrder","ControlKind","IsRepeatable","MinItems","MaxItems","LibraryId","LibraryRevision")
                SELECT md5(c."Id"::text||'-form-'||k.kind)::uuid,c."Id",'builtin_'||lower(k.kind),1,k.label,'Text',true,false,k.sort_order,k.kind,false,0,25,md5('formlib-'||k.kind)::uuid,1
                FROM equipment_categories c CROSS JOIN (VALUES ('Brand','Marca',0),('Model','Modelo',10),('Serial','Número de serie',20),('Processor','Procesador',30),('Ram','Memoria RAM y módulos',40),('Storage','Almacenamiento y discos',50),('OperatingSystem','Sistema operativo',60)) k(kind,label,sort_order)
                WHERE (k.kind IN ('Brand','Model','Serial') OR c."TechnicalProfile"='Computer' OR EXISTS(SELECT 1 FROM equipment e JOIN technical_configurations t ON t."EquipmentId"=e."Id" WHERE e."CategoryId"=c."Id" AND
                    ((k.kind='Processor' AND (t."ProcessorDesignation" IS NOT NULL OR t."ProcessorManufacturer" IS NOT NULL OR t."ProcessorModel" IS NOT NULL)) OR (k.kind='Ram' AND (t."TotalRamGb" IS NOT NULL OR EXISTS(SELECT 1 FROM ram_modules r WHERE r."TechnicalConfigurationId"=t."Id"))) OR (k.kind='Storage' AND EXISTS(SELECT 1 FROM storage_units s WHERE s."TechnicalConfigurationId"=t."Id")) OR (k.kind='OperatingSystem' AND t."OperatingSystem" IS NOT NULL))))
                    AND NOT EXISTS(SELECT 1 FROM category_attribute_definitions d WHERE d."CategoryId"=c."Id" AND d."Key"='builtin_'||lower(k.kind));

                -- Publish reusable versions of existing simple fields without modifying their rows/IDs.
                INSERT INTO characteristic_library_revisions ("Id","IdentityId","Revision","Code","Name","SpecificationJson","IsActive","ActorId","ActorName","RecordedAtUtc")
                SELECT md5('legacy-form-version-'||d."Id"::text)::uuid,md5('legacy-form-'||d."Id"::text)::uuid,1,'LEGACY_'||upper(replace(d."Id"::text,'-','')),d."Label",
                    jsonb_build_object('Kind','Simple','Key',d."Key",'Label',d."Label",'ValueKind',CASE d."ValueKind" WHEN 'Text' THEN 0 WHEN 'Number' THEN 1 WHEN 'Boolean' THEN 2 WHEN 'LongText' THEN 3 WHEN 'Integer' THEN 4 WHEN 'Date' THEN 5 WHEN 'Select' THEN 6 ELSE 7 END,
                        'Help',d."Help",'Unit',d."Unit",'Required',d."IsRequired",'Active',d."IsActive",'Order',d."SortOrder",'Minimum',d."Minimum",'Maximum',d."Maximum",'MaxLength',d."MaxLength",'Options',coalesce((SELECT jsonb_agg(jsonb_build_object('Key',o."Key",'Label',o."Label",'IsActive',o."IsActive",'Order',o."SortOrder")) FROM category_attribute_options o WHERE o."DefinitionId"=d."Id"),'[]'::jsonb)),d."IsActive",'00000000-0000-0000-0000-000000000000'::uuid,'Migración de compatibilidad',now()
                FROM category_attribute_definitions d WHERE d."ControlKind"='Simple' AND NOT EXISTS(SELECT 1 FROM category_attribute_definitions n WHERE n."CategoryId"=d."CategoryId" AND n."Key"=d."Key" AND n."Revision">d."Revision");
                UPDATE equipment_categories SET "Revision"="Revision"+1;

                CREATE TRIGGER form_library_immutable BEFORE UPDATE OR DELETE ON characteristic_library_revisions FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();
                CREATE TRIGGER form_group_rows_immutable BEFORE UPDATE OR DELETE ON asset_characteristic_group_rows FOR EACH ROW EXECUTE FUNCTION protect_category_characteristic_history();
                CREATE FUNCTION validate_form_group() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE xid bigint; configured record;
                BEGIN
                    IF TG_TABLE_NAME='asset_characteristic_group_rows' THEN
                        SELECT xmin::text::bigint INTO xid FROM asset_characteristic_revisions WHERE "Id"=NEW."RevisionId";
                        IF xid IS NULL OR pg_xact_status(xid::text::xid8) IS DISTINCT FROM 'in progress' THEN RAISE EXCEPTION 'Cannot append rows to a committed form snapshot'; END IF;
                        SELECT * INTO configured FROM category_attribute_definitions WHERE "CategoryId"=NEW."CategoryId" AND "Key"=NEW."GroupKey" ORDER BY "Revision" DESC LIMIT 1;
                        IF configured."ControlKind" IS DISTINCT FROM 'Group' OR NEW."OccurrenceId"='00000000-0000-0000-0000-000000000000'::uuid THEN RAISE EXCEPTION 'Unknown group or row identity'; END IF;
                    ELSE
                        SELECT * INTO configured FROM category_attribute_definitions WHERE "Id"=NEW."DefinitionId";
                        IF configured."ControlKind" IS DISTINCT FROM 'Simple' THEN RAISE EXCEPTION 'Composite blocks do not use scalar storage'; END IF;
                        IF (configured."GroupKey" IS NULL) IS DISTINCT FROM (NEW."GroupRowId" IS NULL) THEN RAISE EXCEPTION 'Group occurrence required for grouped values'; END IF;
                        IF NEW."GroupRowId" IS NOT NULL AND NOT EXISTS(SELECT 1 FROM asset_characteristic_group_rows r WHERE r."Id"=NEW."GroupRowId" AND r."GroupKey"=configured."GroupKey" AND r."RevisionId"=NEW."RevisionId" AND r."CategoryId"=NEW."CategoryId") THEN RAISE EXCEPTION 'Value belongs to another group'; END IF;
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER form_group_row_insert BEFORE INSERT ON asset_characteristic_group_rows FOR EACH ROW EXECUTE FUNCTION validate_form_group();
                CREATE TRIGGER form_group_value_insert BEFORE INSERT ON asset_characteristic_values FOR EACH ROW EXECUTE FUNCTION validate_form_group();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM asset_characteristic_group_rows) OR EXISTS(SELECT 1 FROM category_attribute_definitions WHERE "ControlKind"<>'Simple' OR "GroupKey" IS NOT NULL OR "LibraryId" IS NOT NULL) OR EXISTS(SELECT 1 FROM characteristic_library_revisions WHERE "ActorName"<>'Migración de compatibilidad') THEN RAISE EXCEPTION 'Cannot remove configured form elements or history'; END IF; END $$;
                DROP TRIGGER form_group_value_insert ON asset_characteristic_values;
                DROP TRIGGER form_group_row_insert ON asset_characteristic_group_rows;
                DROP TRIGGER form_group_rows_immutable ON asset_characteristic_group_rows;
                DROP TRIGGER form_library_immutable ON characteristic_library_revisions;
                DROP FUNCTION validate_form_group();
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_asset_characteristic_values_asset_characteristic_group_rows~",
                table: "asset_characteristic_values");

            migrationBuilder.DropTable(
                name: "asset_characteristic_group_rows");

            migrationBuilder.DropTable(
                name: "characteristic_library_revisions");

            migrationBuilder.DropIndex(
                name: "IX_asset_characteristic_values_GroupRowId_DefinitionId",
                table: "asset_characteristic_values");

            migrationBuilder.DropIndex(
                name: "IX_asset_characteristic_values_GroupRowId_RevisionId_CategoryId",
                table: "asset_characteristic_values");

            migrationBuilder.DropIndex(
                name: "IX_asset_characteristic_values_RevisionId_DefinitionId",
                table: "asset_characteristic_values");

            migrationBuilder.DropColumn(
                name: "ControlKind",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "GroupKey",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "IsRepeatable",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "LibraryId",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "LibraryRevision",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "MaxItems",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "MinItems",
                table: "category_attribute_definitions");

            migrationBuilder.DropColumn(
                name: "GroupRowId",
                table: "asset_characteristic_values");

            migrationBuilder.CreateIndex(
                name: "IX_asset_characteristic_values_RevisionId_DefinitionId",
                table: "asset_characteristic_values",
                columns: new[] { "RevisionId", "DefinitionId" },
                unique: true);
        }
    }
}
