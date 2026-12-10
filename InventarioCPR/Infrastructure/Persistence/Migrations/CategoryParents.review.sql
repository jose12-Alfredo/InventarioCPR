START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    DROP INDEX "IX_equipment_categories_Name";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    ALTER TABLE equipment_categories ADD "ParentId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    CREATE UNIQUE INDEX "IX_equipment_categories_Name" ON equipment_categories ("Name") WHERE "ParentId" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    CREATE UNIQUE INDEX "IX_equipment_categories_ParentId_Name" ON equipment_categories ("ParentId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    ALTER TABLE equipment_categories ADD CONSTRAINT "CK_categories_parent" CHECK ("ParentId" IS NULL OR "ParentId" <> "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    ALTER TABLE equipment_categories ADD CONSTRAINT "FK_equipment_categories_equipment_categories_ParentId" FOREIGN KEY ("ParentId") REFERENCES equipment_categories ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261210151642_CategoryParents') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261210151642_CategoryParents', '10.0.9');
    END IF;
END $EF$;
COMMIT;
