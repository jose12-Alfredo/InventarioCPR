START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201210110_ContextualAssignments') THEN
    ALTER TABLE equipment_custodies ALTER COLUMN "WorkerDepartmentName" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201210110_ContextualAssignments') THEN
    ALTER TABLE equipment_custodies ALTER COLUMN "WorkerAreaName" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201210110_ContextualAssignments') THEN
    ALTER TABLE equipment_custodies ALTER COLUMN "WorkerAreaId" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201210110_ContextualAssignments') THEN
    ALTER TABLE areas ALTER COLUMN "DepartmentId" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201210110_ContextualAssignments') THEN
    CREATE UNIQUE INDEX "IX_areas_Name" ON areas ("Name") WHERE "DepartmentId" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201210110_ContextualAssignments') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261201210110_ContextualAssignments', '10.0.9');
    END IF;
END $EF$;
COMMIT;

