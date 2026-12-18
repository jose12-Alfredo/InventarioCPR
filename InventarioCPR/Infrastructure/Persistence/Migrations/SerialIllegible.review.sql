START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218144610_SerialIllegible') THEN
    ALTER TABLE equipment DROP CONSTRAINT "CK_equipment_serial";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218144610_SerialIllegible') THEN
    ALTER TABLE equipment ADD CONSTRAINT "CK_equipment_serial" CHECK (("SerialAvailability" = 'Recorded' AND nullif(btrim("SerialNumber"), '') IS NOT NULL) OR ("SerialAvailability" IN ('NotRecorded', 'NotApplicable', 'Illegible') AND "SerialNumber" IS NULL) OR "SerialAvailability" = 'PendingVerification');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218144610_SerialIllegible') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261218144610_SerialIllegible', '10.0.16');
    END IF;
END $EF$;
COMMIT;
