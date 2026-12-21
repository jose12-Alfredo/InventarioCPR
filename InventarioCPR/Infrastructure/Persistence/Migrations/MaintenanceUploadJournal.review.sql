START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221144956_MaintenanceUploadJournal') THEN
    CREATE TABLE maintenance_uploads (
        "Id" uuid NOT NULL,
        "RequestId" uuid NOT NULL,
        "MaintenanceId" uuid NOT NULL,
        "StorageId" character varying(200) NOT NULL,
        "Kind" character varying(10) NOT NULL,
        "Format" character varying(10) NOT NULL,
        "State" character varying(20) NOT NULL,
        "StartedAtUtc" timestamp with time zone NOT NULL,
        "LastAttemptAtUtc" timestamp with time zone,
        "Attempts" integer NOT NULL,
        "ResolvedAtUtc" timestamp with time zone,
        CONSTRAINT "PK_maintenance_uploads" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_upload_folder" CHECK ("StorageId" LIKE 'inventario/mantenimientos/%'),
        CONSTRAINT "CK_maintenance_upload_state" CHECK ("State" IN ('Sending','Confirmed','Removing','Removed') AND ("ResolvedAtUtc" IS NOT NULL) = ("State" IN ('Confirmed','Removed'))),
        CONSTRAINT "FK_maintenance_uploads_maintenance_records_MaintenanceId" FOREIGN KEY ("MaintenanceId") REFERENCES maintenance_records ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221144956_MaintenanceUploadJournal') THEN
    CREATE INDEX "IX_maintenance_uploads_MaintenanceId" ON maintenance_uploads ("MaintenanceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221144956_MaintenanceUploadJournal') THEN
    CREATE INDEX "IX_maintenance_uploads_RequestId" ON maintenance_uploads ("RequestId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221144956_MaintenanceUploadJournal') THEN
    CREATE INDEX "IX_maintenance_uploads_StartedAtUtc" ON maintenance_uploads ("StartedAtUtc") WHERE "State" IN ('Sending','Removing');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221144956_MaintenanceUploadJournal') THEN
    CREATE UNIQUE INDEX "IX_maintenance_uploads_StorageId" ON maintenance_uploads ("StorageId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221144956_MaintenanceUploadJournal') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261221144956_MaintenanceUploadJournal', '10.0.16');
    END IF;
END $EF$;
COMMIT;

