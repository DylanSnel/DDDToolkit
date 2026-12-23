-- Exported by DDDToolkit from the Entity Framework migration 20261223140650_CatalogPriceChanges of OrderingContext.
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
          AND (n.nspname, c.relname) IN (('ordering', 'CatalogPriceChanges'), ('ordering', 'CatalogPrices'), ('ordering', 'InboxMessages'), ('ordering', 'OrderLines'), ('ordering', 'Orders'), ('ordering', 'OutboxMessages'))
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
          AND (n.nspname, c.relname) IN (('ordering', 'CatalogPriceChanges'), ('ordering', 'CatalogPrices'), ('ordering', 'InboxMessages'), ('ordering', 'OrderLines'), ('ordering', 'Orders'), ('ordering', 'OutboxMessages'))
    LOOP
        EXECUTE format('DROP TRIGGER %I ON %I.%I', generated.tgname, generated.nspname, generated.relname);
    END LOOP;
END
$ddd$;

CREATE TABLE ordering."CatalogPriceChanges" (
    "Id" uuid NOT NULL,
    "Sku" text NOT NULL,
    "PricedAt" timestamp with time zone NOT NULL,
    "Price_Amount" numeric(18,2) NOT NULL,
    "Price_Currency" text NOT NULL,
    CONSTRAINT "PK_CatalogPriceChanges" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_CatalogPriceChanges_Sku" ON ordering."CatalogPriceChanges" ("Sku");

INSERT INTO ordering."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261223140650_CatalogPriceChanges', '11.0.1');
