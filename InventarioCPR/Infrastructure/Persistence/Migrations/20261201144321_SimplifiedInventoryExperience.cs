using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioCPR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SimplifiedInventoryExperience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssetCodePrefix",
                table: "equipment_categories",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "asset_code_counters",
                columns: table => new
                {
                    Prefix = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LastValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_code_counters", x => x.Prefix);
                });

            migrationBuilder.CreateTable(
                name: "asset_code_reservations",
                columns: table => new
                {
                    CodeNormalized = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_code_reservations", x => x.CodeNormalized);
                });
            migrationBuilder.Sql("""
                INSERT INTO asset_code_reservations ("CodeNormalized","EquipmentId")
                SELECT "CodeNormalized","Id" FROM equipment WHERE "Code" NOT LIKE '~BORRADOR-%';

                -- Seed from formatted existing codes without changing their spelling or relying on row counts.
                INSERT INTO asset_code_counters ("Prefix","LastValue")
                SELECT parts[1],max(parts[2]::bigint) FROM
                    (SELECT regexp_match("CodeNormalized",'^([A-Z0-9][A-Z0-9_-]{0,19})-([0-9]{1,18})$') AS parts FROM equipment) codes
                WHERE parts IS NOT NULL GROUP BY parts[1];

                CREATE FUNCTION reserve_equipment_code() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE normalized text; parts text[];
                BEGIN
                    IF NEW."Code" LIKE '~BORRADOR-%' THEN RETURN NEW; END IF;
                    normalized := upper(btrim(NEW."Code"));
                    parts := regexp_match(normalized,'^([A-Z0-9][A-Z0-9_-]{0,19})-([0-9]{1,18})$');
                    IF parts IS NOT NULL THEN
                        -- All writers acquire counter before reservation, including manual codes.
                        -- A high manual number advances the watermark; lower numbers never reset it.
                        INSERT INTO asset_code_counters ("Prefix","LastValue") VALUES (parts[1],parts[2]::bigint)
                        ON CONFLICT ("Prefix") DO UPDATE SET "LastValue"=EXCLUDED."LastValue"
                        WHERE asset_code_counters."LastValue"<EXCLUDED."LastValue";
                    END IF;
                    INSERT INTO asset_code_reservations ("CodeNormalized","EquipmentId")
                    VALUES (normalized,NEW."Id") ON CONFLICT DO NOTHING;
                    IF NOT EXISTS(SELECT 1 FROM asset_code_reservations WHERE "CodeNormalized"=normalized AND "EquipmentId"=NEW."Id") THEN
                        RAISE EXCEPTION 'Code already reserved' USING ERRCODE='23505';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER reserve_equipment_code BEFORE INSERT OR UPDATE OF "Code" ON equipment
                FOR EACH ROW EXECUTE FUNCTION reserve_equipment_code();

                CREATE FUNCTION preserve_code_reservations() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN RAISE EXCEPTION 'Asset code reservations are permanent'; END $$;
                CREATE TRIGGER code_reservations_immutable BEFORE UPDATE OR DELETE ON asset_code_reservations
                FOR EACH ROW EXECUTE FUNCTION preserve_code_reservations();

                CREATE FUNCTION preserve_code_counter() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP='DELETE' THEN RAISE EXCEPTION 'Code counters cannot be retired'; END IF;
                    IF NEW."Prefix"<>OLD."Prefix" OR NEW."LastValue"<=OLD."LastValue" THEN
                        RAISE EXCEPTION 'Code counter must increase';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER code_counter_monotonic BEFORE UPDATE OR DELETE ON asset_code_counters
                FOR EACH ROW EXECUTE FUNCTION preserve_code_counter();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS(SELECT 1 FROM asset_code_reservations) OR EXISTS(SELECT 1 FROM asset_code_counters)
                        OR EXISTS(SELECT 1 FROM equipment_categories WHERE "AssetCodePrefix" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Keep the additive schema and permanent code reservations';
                    END IF;
                END $$;
                DROP TRIGGER reserve_equipment_code ON equipment;
                DROP FUNCTION reserve_equipment_code();
                DROP TRIGGER code_reservations_immutable ON asset_code_reservations;
                DROP TRIGGER code_counter_monotonic ON asset_code_counters;
                DROP FUNCTION preserve_code_reservations();
                DROP FUNCTION preserve_code_counter();
                """);
            migrationBuilder.DropTable(
                name: "asset_code_counters");

            migrationBuilder.DropTable(
                name: "asset_code_reservations");

            migrationBuilder.DropColumn(
                name: "AssetCodePrefix",
                table: "equipment_categories");
        }
    }
}
