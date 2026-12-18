START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218152251_InventoryColumnPreferences') THEN
    CREATE TABLE inventory_column_preferences (
        "UserId" uuid NOT NULL,
        "CategoryScope" uuid NOT NULL,
        "View" text NOT NULL,
        "Columns" text[] NOT NULL,
        CONSTRAINT "PK_inventory_column_preferences" PRIMARY KEY ("UserId", "CategoryScope", "View"),
        CONSTRAINT "CK_inventory_columns_view" CHECK ("View" IN ('desktop','tablet','cards'))
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218152251_InventoryColumnPreferences') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261218152251_InventoryColumnPreferences', '10.0.16');
    END IF;
END $EF$;
COMMIT;
