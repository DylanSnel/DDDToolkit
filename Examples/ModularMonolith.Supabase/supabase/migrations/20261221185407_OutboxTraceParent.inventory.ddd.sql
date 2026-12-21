-- Exported by DDDToolkit from the Entity Framework migration 20261221185407_OutboxTraceParent of InventoryContext.
-- Written from that migration; change the migration, not this file.

ALTER TABLE inventory."OutboxMessages" ADD "TraceParent" character varying(128);

INSERT INTO inventory."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261221185407_OutboxTraceParent', '11.0.1');
