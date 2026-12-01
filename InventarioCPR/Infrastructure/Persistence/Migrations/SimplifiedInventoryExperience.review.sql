START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201144321_SimplifiedInventoryExperience') THEN
    ALTER TABLE equipment_categories ADD "AssetCodePrefix" character varying(20);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201144321_SimplifiedInventoryExperience') THEN
    CREATE TABLE asset_code_counters (
        "Prefix" character varying(20) NOT NULL,
        "LastValue" bigint NOT NULL,
        CONSTRAINT "PK_asset_code_counters" PRIMARY KEY ("Prefix")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201144321_SimplifiedInventoryExperience') THEN
    CREATE TABLE asset_code_reservations (
        "CodeNormalized" character varying(80) NOT NULL,
        "EquipmentId" uuid NOT NULL,
        CONSTRAINT "PK_asset_code_reservations" PRIMARY KEY ("CodeNormalized")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201144321_SimplifiedInventoryExperience') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201144321_SimplifiedInventoryExperience') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261201144321_SimplifiedInventoryExperience', '10.0.9');
    END IF;
END $EF$;
COMMIT;

