-- Exported by DDDToolkit from the Entity Framework migration 20261216230140_EnumNamesAndChildTables of InventoryContext.
-- Written from that migration; change the migration, not this file.

ALTER TABLE inventory."ReservedLine" RENAME TO "StockReservationLines";

ALTER TABLE inventory."StockReservationLines" RENAME CONSTRAINT "PK_ReservedLine" TO "PK_StockReservationLines";

ALTER TABLE inventory."StockReservationLines" RENAME CONSTRAINT "FK_ReservedLine_StockReservations_StockReservationId" TO "FK_StockReservationLines_StockReservations_StockReservationId";

ALTER TABLE inventory."StockReservations" ALTER COLUMN "Status" TYPE character varying(8) USING (CASE "Status" WHEN 0 THEN 'Reserved' WHEN 1 THEN 'Refused' WHEN 2 THEN 'Released' END);

INSERT INTO inventory."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261216230140_EnumNamesAndChildTables', '10.0.12');
