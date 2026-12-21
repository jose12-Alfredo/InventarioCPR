START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_frequencies (
        "Id" uuid NOT NULL,
        "Name" character varying(60) NOT NULL,
        "IntervalValue" integer NOT NULL,
        "Unit" character varying(10) NOT NULL,
        "SortOrder" integer NOT NULL,
        "IsActive" boolean NOT NULL DEFAULT TRUE,
        "Revision" integer NOT NULL,
        CONSTRAINT "PK_maintenance_frequencies" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_frequency_interval" CHECK (length(btrim("Name")) > 0 AND (("Unit"='Months' AND "IntervalValue" BETWEEN 1 AND 120) OR ("Unit"='Days' AND "IntervalValue" BETWEEN 1 AND 3650)))
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_records (
        "Id" uuid NOT NULL,
        "Number" bigint GENERATED ALWAYS AS IDENTITY,
        "EquipmentId" uuid NOT NULL,
        "Type" character varying(20) NOT NULL,
        "Status" character varying(20) NOT NULL,
        "ScheduledDate" date NOT NULL,
        "OriginalScheduledDate" date NOT NULL,
        "RescheduleCount" integer NOT NULL,
        "StartedDate" date,
        "CompletedDate" date,
        "TechnicianId" uuid,
        "TechnicianName" character varying(256),
        "ExternalProvider" character varying(256),
        "Reason" character varying(4000),
        "Diagnosis" character varying(4000),
        "WorkPerformed" character varying(4000),
        "Observations" character varying(4000),
        "Recommendations" character varying(4000),
        "InitialPhysicalCondition" character varying(100),
        "InitialOperationalCondition" character varying(100),
        "FinalPhysicalCondition" character varying(100),
        "FinalOperationalCondition" character varying(100),
        "InspectionId" uuid,
        "CountsAsPreventive" boolean NOT NULL,
        "GeneratedFromId" uuid,
        "NextScheduledDate" date,
        "CancelReason" character varying(4000),
        "CategoryName" character varying(256) NOT NULL,
        "OwnerCompanyId" uuid,
        "OwnerCompanyName" character varying(256),
        "UsingCompanyId" uuid,
        "UsingCompanyName" character varying(256),
        "AreaName" character varying(256),
        "ResponsibleName" character varying(256),
        "LocationName" character varying(256),
        "ContextSource" character varying(20) NOT NULL,
        "ContextDate" date,
        "ContextNote" character varying(4000),
        "ContextCompaniesKnown" boolean NOT NULL DEFAULT TRUE,
        "ContextCustodyKnown" boolean NOT NULL DEFAULT TRUE,
        "Revision" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedById" uuid NOT NULL,
        "CreatedByName" character varying(256) NOT NULL,
        "UpdatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedById" uuid NOT NULL,
        "UpdatedByName" character varying(256) NOT NULL,
        CONSTRAINT "PK_maintenance_records" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_context" CHECK (("ContextSource" <> 'Manual' OR length(btrim(coalesce("ContextNote", ''))) >= 10) AND ("StartedDate" IS NULL OR "ContextSource" <> 'Current')),
        CONSTRAINT "CK_maintenance_counts_as_preventive" CHECK (NOT "CountsAsPreventive" OR "Type" <> 'Preventive'),
        CONSTRAINT "CK_maintenance_reschedules" CHECK ("RescheduleCount" >= 0 AND "Revision" >= 0),
        CONSTRAINT "CK_maintenance_status_dates" CHECK (("Status"='Pending' AND "StartedDate" IS NULL AND "CompletedDate" IS NULL) OR ("Status"='InProgress' AND "StartedDate" IS NOT NULL AND "CompletedDate" IS NULL) OR ("Status"='Completed' AND "StartedDate" IS NOT NULL AND "CompletedDate" IS NOT NULL AND "CompletedDate" >= "StartedDate") OR ("Status"='Cancelled' AND "CancelReason" IS NOT NULL AND ("CompletedDate" IS NULL))),
        CONSTRAINT "FK_maintenance_records_equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES equipment ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_records_equipment_inspections_InspectionId" FOREIGN KEY ("InspectionId") REFERENCES equipment_inspections ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_records_maintenance_records_GeneratedFromId" FOREIGN KEY ("GeneratedFromId") REFERENCES maintenance_records ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_records_staff_members_TechnicianId" FOREIGN KEY ("TechnicianId") REFERENCES staff_members ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_templates (
        "Id" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Description" character varying(400),
        "IsActive" boolean NOT NULL DEFAULT TRUE,
        "Revision" integer NOT NULL,
        CONSTRAINT "PK_maintenance_templates" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_template_name" CHECK (length(btrim("Name")) > 0)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_attachments (
        "Id" uuid NOT NULL,
        "MaintenanceId" uuid NOT NULL,
        "EquipmentId" uuid NOT NULL,
        "Stage" character varying(20) NOT NULL,
        "Kind" character varying(10) NOT NULL,
        "StorageId" character varying(200) NOT NULL,
        "Format" character varying(10) NOT NULL,
        "StorageVersion" bigint,
        "Sha256" character varying(64) NOT NULL,
        "ByteLength" bigint NOT NULL,
        "Width" integer,
        "Height" integer,
        "FileName" character varying(200) NOT NULL,
        "Note" character varying(1000),
        "UploadedAtUtc" timestamp with time zone NOT NULL,
        "UploadedById" uuid NOT NULL,
        "UploadedByName" character varying(256) NOT NULL,
        CONSTRAINT "PK_maintenance_attachments" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_attachment_kind" CHECK (("Kind"='image' AND "Format" IN ('jpg','png')) OR ("Kind"='pdf' AND "Format"='pdf')),
        CONSTRAINT "CK_maintenance_attachment_size" CHECK ("ByteLength" > 0 AND "ByteLength" <= 10485760),
        CONSTRAINT "FK_maintenance_attachments_equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES equipment ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_attachments_maintenance_records_MaintenanceId" FOREIGN KEY ("MaintenanceId") REFERENCES maintenance_records ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_costs (
        "Id" uuid NOT NULL,
        "MaintenanceId" uuid NOT NULL,
        "Kind" character varying(20) NOT NULL,
        "Description" character varying(200) NOT NULL,
        "Quantity" numeric(12,3) NOT NULL,
        "UnitPrice" numeric(14,2) NOT NULL,
        "Subtotal" numeric(16,2) NOT NULL,
        "Supplier" character varying(160),
        "DocumentNumber" character varying(80),
        "Notes" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedById" uuid NOT NULL,
        "CreatedByName" character varying(256) NOT NULL,
        "IsVoided" boolean NOT NULL,
        "VoidReason" character varying(1000),
        "VoidedAtUtc" timestamp with time zone,
        "VoidedById" uuid,
        "VoidedByName" character varying(256),
        CONSTRAINT "PK_maintenance_costs" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_cost_amounts" CHECK ("Quantity" > 0 AND "UnitPrice" >= 0 AND "Subtotal" = round("Quantity" * "UnitPrice", 2)),
        CONSTRAINT "CK_maintenance_cost_text" CHECK (length(btrim("Description")) > 0),
        CONSTRAINT "CK_maintenance_cost_void" CHECK ((NOT "IsVoided" AND "VoidReason" IS NULL AND "VoidedAtUtc" IS NULL) OR ("IsVoided" AND "VoidReason" IS NOT NULL AND "VoidedAtUtc" IS NOT NULL)),
        CONSTRAINT "FK_maintenance_costs_maintenance_records_MaintenanceId" FOREIGN KEY ("MaintenanceId") REFERENCES maintenance_records ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_policies (
        "Id" uuid NOT NULL,
        "CategoryId" uuid,
        "EquipmentId" uuid,
        "Mode" character varying(10) NOT NULL,
        "FrequencyId" uuid,
        "CustomIntervalValue" integer,
        "CustomIntervalUnit" character varying(10),
        "Basis" character varying(20),
        "TemplateId" uuid,
        "Revision" integer NOT NULL,
        "UpdatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedById" uuid NOT NULL,
        "UpdatedByName" character varying(256) NOT NULL,
        CONSTRAINT "PK_maintenance_policies" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_policy_frequency" CHECK (("Mode"='Periodic' AND (("FrequencyId" IS NOT NULL AND "CustomIntervalValue" IS NULL AND "CustomIntervalUnit" IS NULL) OR ("FrequencyId" IS NULL AND "CustomIntervalUnit" IS NOT NULL AND (("CustomIntervalUnit"='Months' AND "CustomIntervalValue" BETWEEN 1 AND 120) OR ("CustomIntervalUnit"='Days' AND "CustomIntervalValue" BETWEEN 1 AND 3650))))) OR ("Mode" IN ('Inherit','None') AND "FrequencyId" IS NULL AND "CustomIntervalValue" IS NULL AND "CustomIntervalUnit" IS NULL)),
        CONSTRAINT "CK_maintenance_policy_target" CHECK (("CategoryId" IS NULL) <> ("EquipmentId" IS NULL)),
        CONSTRAINT "FK_maintenance_policies_equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES equipment ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_policies_equipment_categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES equipment_categories ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_policies_maintenance_frequencies_FrequencyId" FOREIGN KEY ("FrequencyId") REFERENCES maintenance_frequencies ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_policies_maintenance_templates_TemplateId" FOREIGN KEY ("TemplateId") REFERENCES maintenance_templates ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_template_items (
        "Id" uuid NOT NULL,
        "TemplateId" uuid NOT NULL,
        "Position" integer NOT NULL,
        "Text" character varying(200) NOT NULL,
        "IsActive" boolean NOT NULL DEFAULT TRUE,
        CONSTRAINT "PK_maintenance_template_items" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_template_item_text" CHECK (length(btrim("Text")) > 0 AND "Position" >= 0),
        CONSTRAINT "FK_maintenance_template_items_maintenance_templates_TemplateId" FOREIGN KEY ("TemplateId") REFERENCES maintenance_templates ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE TABLE maintenance_activities (
        "Id" uuid NOT NULL,
        "MaintenanceId" uuid NOT NULL,
        "Position" integer NOT NULL,
        "Text" character varying(200) NOT NULL,
        "TemplateItemId" uuid,
        "TemplateName" character varying(100),
        "Applies" boolean NOT NULL,
        "Result" character varying(20) NOT NULL,
        "Notes" character varying(1000),
        CONSTRAINT "PK_maintenance_activities" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_maintenance_activity_text" CHECK (length(btrim("Text")) > 0 AND "Position" >= 0),
        CONSTRAINT "FK_maintenance_activities_maintenance_records_MaintenanceId" FOREIGN KEY ("MaintenanceId") REFERENCES maintenance_records ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_maintenance_activities_maintenance_template_items_TemplateI~" FOREIGN KEY ("TemplateItemId") REFERENCES maintenance_template_items ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    INSERT INTO maintenance_frequencies ("Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit")
    VALUES ('6f0c1a10-0001-4c2e-9a51-6d1f0b7a0001', 1, TRUE, 'Mensual', 0, 1, 'Months');
    INSERT INTO maintenance_frequencies ("Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit")
    VALUES ('6f0c1a10-0002-4c2e-9a51-6d1f0b7a0002', 2, TRUE, 'Bimestral', 0, 2, 'Months');
    INSERT INTO maintenance_frequencies ("Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit")
    VALUES ('6f0c1a10-0003-4c2e-9a51-6d1f0b7a0003', 3, TRUE, 'Trimestral', 0, 3, 'Months');
    INSERT INTO maintenance_frequencies ("Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit")
    VALUES ('6f0c1a10-0004-4c2e-9a51-6d1f0b7a0004', 4, TRUE, 'Cuatrimestral', 0, 4, 'Months');
    INSERT INTO maintenance_frequencies ("Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit")
    VALUES ('6f0c1a10-0006-4c2e-9a51-6d1f0b7a0006', 6, TRUE, 'Semestral', 0, 5, 'Months');
    INSERT INTO maintenance_frequencies ("Id", "IntervalValue", "IsActive", "Name", "Revision", "SortOrder", "Unit")
    VALUES ('6f0c1a10-0012-4c2e-9a51-6d1f0b7a0012', 12, TRUE, 'Anual', 0, 6, 'Months');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_activities_MaintenanceId_Position" ON maintenance_activities ("MaintenanceId", "Position");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_activities_TemplateItemId" ON maintenance_activities ("TemplateItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_attachments_EquipmentId_UploadedAtUtc" ON maintenance_attachments ("EquipmentId", "UploadedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_attachments_MaintenanceId_Sha256" ON maintenance_attachments ("MaintenanceId", "Sha256");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_costs_MaintenanceId_IsVoided" ON maintenance_costs ("MaintenanceId", "IsVoided");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_frequencies_Name" ON maintenance_frequencies ("Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_policies_CategoryId" ON maintenance_policies ("CategoryId") WHERE "CategoryId" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_policies_EquipmentId" ON maintenance_policies ("EquipmentId") WHERE "EquipmentId" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_policies_FrequencyId" ON maintenance_policies ("FrequencyId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_policies_TemplateId" ON maintenance_policies ("TemplateId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_records_CompletedDate_Status" ON maintenance_records ("CompletedDate", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_records_EquipmentId_CompletedDate" ON maintenance_records ("EquipmentId", "CompletedDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_records_GeneratedFromId" ON maintenance_records ("GeneratedFromId") WHERE "GeneratedFromId" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_records_InspectionId" ON maintenance_records ("InspectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_records_Number" ON maintenance_records ("Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_records_open_preventive" ON maintenance_records ("EquipmentId") WHERE "Type"='Preventive' AND "Status" IN ('Pending','InProgress');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_records_ScheduledDate_Status" ON maintenance_records ("ScheduledDate", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_records_TechnicianId" ON maintenance_records ("TechnicianId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE INDEX "IX_maintenance_template_items_TemplateId_Position" ON maintenance_template_items ("TemplateId", "Position");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    CREATE UNIQUE INDEX "IX_maintenance_templates_Name" ON maintenance_templates ("Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261218162649_MaintenanceModule') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261218162649_MaintenanceModule', '10.0.16');
    END IF;
END $EF$;
COMMIT;

