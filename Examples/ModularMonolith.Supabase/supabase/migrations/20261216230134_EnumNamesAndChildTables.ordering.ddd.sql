-- Exported by DDDToolkit from the Entity Framework migration 20261216230134_EnumNamesAndChildTables of OrderingContext.
-- Written from that migration; change the migration, not this file.

-- This module's row access rules come off before its schema changes, which a policy could stand in
-- the way of, and the file of row access rules after this one makes them again.
DO $ddd$
DECLARE
    generated record;
BEGIN
    FOR generated IN
        SELECT p.polname, n.nspname, c.relname
        FROM pg_catalog.pg_policy p
        JOIN pg_catalog.pg_class c ON c.oid = p.polrelid
        JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
        JOIN pg_catalog.pg_description d ON d.objoid = p.oid AND d.classoid = 'pg_catalog.pg_policy'::regclass
        WHERE d.description = 'DDDToolkit row access rule'
          AND (n.nspname, c.relname) IN (('ordering', 'CatalogPrices'), ('ordering', 'InboxMessages'), ('ordering', 'OrderLines'), ('ordering', 'Orders'), ('ordering', 'OutboxMessages'))
    LOOP
        EXECUTE format('DROP POLICY %I ON %I.%I', generated.polname, generated.nspname, generated.relname);
    END LOOP;
    -- The triggers of the column rules, which stand in the way of a column as a policy does.
    FOR generated IN
        SELECT t.tgname, n.nspname, c.relname
        FROM pg_catalog.pg_trigger t
        JOIN pg_catalog.pg_class c ON c.oid = t.tgrelid
        JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
        JOIN pg_catalog.pg_description d ON d.objoid = t.oid AND d.classoid = 'pg_catalog.pg_trigger'::regclass
        WHERE d.description = 'DDDToolkit column rule'
          AND (n.nspname, c.relname) IN (('ordering', 'CatalogPrices'), ('ordering', 'InboxMessages'), ('ordering', 'OrderLines'), ('ordering', 'Orders'), ('ordering', 'OutboxMessages'))
    LOOP
        EXECUTE format('DROP TRIGGER %I ON %I.%I', generated.tgname, generated.nspname, generated.relname);
    END LOOP;
END
$ddd$;

ALTER TABLE ordering."OrderLine" RENAME TO "OrderLines";

ALTER TABLE ordering."OrderLines" RENAME CONSTRAINT "PK_OrderLine" TO "PK_OrderLines";

ALTER TABLE ordering."OrderLines" RENAME CONSTRAINT "FK_OrderLine_Orders_OrderId" TO "FK_OrderLines_Orders_OrderId";

ALTER TABLE ordering."Orders" ALTER COLUMN "Status" TYPE character varying(9) USING (CASE "Status" WHEN 0 THEN 'Placed' WHEN 1 THEN 'Confirmed' WHEN 2 THEN 'Cancelled' END);

INSERT INTO ordering."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261216230134_EnumNamesAndChildTables', '10.0.12');
