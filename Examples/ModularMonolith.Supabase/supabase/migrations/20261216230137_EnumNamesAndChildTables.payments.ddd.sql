-- Exported by DDDToolkit from the Entity Framework migration 20261216230137_EnumNamesAndChildTables of PaymentsContext.
-- Written from that migration; change the migration, not this file.

ALTER TABLE payments."Payments" ALTER COLUMN "Status" TYPE character varying(8) USING (CASE "Status" WHEN 0 THEN 'Pending' WHEN 1 THEN 'Captured' WHEN 2 THEN 'Declined' WHEN 3 THEN 'Voided' END);

INSERT INTO payments."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261216230137_EnumNamesAndChildTables', '10.0.12');
