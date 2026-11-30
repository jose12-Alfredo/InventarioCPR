START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE equipment_categories ADD "Code" character varying(80) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE equipment_categories ADD "Description" character varying(2000);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE equipment_categories ADD "Icon" character varying(30) NOT NULL DEFAULT 'inventory';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE equipment_categories ADD "IsActive" boolean NOT NULL DEFAULT TRUE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE equipment_categories ADD "Revision" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "Help" character varying(1000);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "IsActive" boolean NOT NULL DEFAULT TRUE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "IsRequired" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "MaxLength" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "Maximum" numeric(18,4);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "Minimum" numeric(18,4);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD "SortOrder" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    UPDATE equipment_categories SET "Code"='CAT-' || upper(replace("Id"::text,'-',''));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE TABLE asset_characteristic_revisions (
        "Id" uuid NOT NULL,
        "EquipmentId" uuid NOT NULL,
        "CategoryId" uuid NOT NULL,
        "Revision" integer NOT NULL,
        "RecordedAtUtc" timestamp with time zone NOT NULL,
        "ActorId" uuid NOT NULL,
        "ActorName" character varying(256) NOT NULL,
        "Reason" character varying(1000),
        CONSTRAINT "PK_asset_characteristic_revisions" PRIMARY KEY ("Id"),
        CONSTRAINT "AK_asset_characteristic_revisions_Id_CategoryId" UNIQUE ("Id", "CategoryId"),
        CONSTRAINT "FK_asset_characteristic_revisions_equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES equipment ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_asset_characteristic_revisions_equipment_categories_Categor~" FOREIGN KEY ("CategoryId") REFERENCES equipment_categories ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE TABLE category_attribute_options (
        "Id" uuid NOT NULL,
        "DefinitionId" uuid NOT NULL,
        "Key" character varying(80) NOT NULL,
        "Label" character varying(160) NOT NULL,
        "IsActive" boolean NOT NULL,
        "SortOrder" integer NOT NULL,
        CONSTRAINT "PK_category_attribute_options" PRIMARY KEY ("Id"),
        CONSTRAINT "AK_category_attribute_options_Id_DefinitionId" UNIQUE ("Id", "DefinitionId"),
        CONSTRAINT "FK_category_attribute_options_category_attribute_definitions_D~" FOREIGN KEY ("DefinitionId") REFERENCES category_attribute_definitions ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE TABLE asset_characteristic_values (
        "Id" uuid NOT NULL,
        "RevisionId" uuid NOT NULL,
        "CategoryId" uuid NOT NULL,
        "DefinitionId" uuid NOT NULL,
        "TextValue" character varying(8000),
        "IntegerValue" bigint,
        "DecimalValue" numeric(18,4),
        "DateValue" date,
        "BooleanValue" boolean,
        "IsSelection" boolean NOT NULL,
        CONSTRAINT "PK_asset_characteristic_values" PRIMARY KEY ("Id"),
        CONSTRAINT "AK_asset_characteristic_values_Id_DefinitionId" UNIQUE ("Id", "DefinitionId"),
        CONSTRAINT "CK_asset_characteristic_one_value" CHECK (num_nonnulls("TextValue","IntegerValue","DecimalValue","DateValue","BooleanValue") + CASE WHEN "IsSelection" THEN 1 ELSE 0 END = 1),
        CONSTRAINT "FK_asset_characteristic_values_asset_characteristic_revisions_~" FOREIGN KEY ("RevisionId", "CategoryId") REFERENCES asset_characteristic_revisions ("Id", "CategoryId") ON DELETE RESTRICT,
        CONSTRAINT "FK_asset_characteristic_values_category_attribute_definitions_~" FOREIGN KEY ("DefinitionId", "CategoryId") REFERENCES category_attribute_definitions ("Id", "CategoryId") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE TABLE asset_characteristic_selections (
        "ValueId" uuid NOT NULL,
        "OptionId" uuid NOT NULL,
        "DefinitionId" uuid NOT NULL,
        CONSTRAINT "PK_asset_characteristic_selections" PRIMARY KEY ("ValueId", "OptionId"),
        CONSTRAINT "FK_asset_characteristic_selections_asset_characteristic_values~" FOREIGN KEY ("ValueId", "DefinitionId") REFERENCES asset_characteristic_values ("Id", "DefinitionId") ON DELETE RESTRICT,
        CONSTRAINT "FK_asset_characteristic_selections_category_attribute_options_~" FOREIGN KEY ("OptionId", "DefinitionId") REFERENCES category_attribute_options ("Id", "DefinitionId") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE UNIQUE INDEX "IX_equipment_categories_Code" ON equipment_categories ("Code") WHERE "Code" <> '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    ALTER TABLE category_attribute_definitions ADD CONSTRAINT "CK_attribute_limits" CHECK (("Minimum" IS NULL OR "Maximum" IS NULL OR "Minimum" <= "Maximum") AND ("MaxLength" IS NULL OR "MaxLength" BETWEEN 1 AND 8000));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_revisions_CategoryId" ON asset_characteristic_revisions ("CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE UNIQUE INDEX "IX_asset_characteristic_revisions_EquipmentId_Revision" ON asset_characteristic_revisions ("EquipmentId", "Revision");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_selections_OptionId_DefinitionId" ON asset_characteristic_selections ("OptionId", "DefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_selections_ValueId_DefinitionId" ON asset_characteristic_selections ("ValueId", "DefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_values_DefinitionId_CategoryId" ON asset_characteristic_values ("DefinitionId", "CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_values_DefinitionId_DateValue" ON asset_characteristic_values ("DefinitionId", "DateValue");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_values_DefinitionId_DecimalValue" ON asset_characteristic_values ("DefinitionId", "DecimalValue");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_values_DefinitionId_IntegerValue" ON asset_characteristic_values ("DefinitionId", "IntegerValue");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE INDEX "IX_asset_characteristic_values_RevisionId_CategoryId" ON asset_characteristic_values ("RevisionId", "CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE UNIQUE INDEX "IX_asset_characteristic_values_RevisionId_DefinitionId" ON asset_characteristic_values ("RevisionId", "DefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    CREATE UNIQUE INDEX "IX_category_attribute_options_DefinitionId_Key" ON category_attribute_options ("DefinitionId", "Key");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261127183955_DynamicAssetCategories') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261127183955_DynamicAssetCategories', '10.0.9');
    END IF;
END $EF$;
COMMIT;
