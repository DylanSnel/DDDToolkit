-- Exported by DDDToolkit from the Entity Framework migration 20261221185405_OutboxTraceParent of CatalogContext.
-- Written from that migration; change the migration, not this file.

ALTER TABLE catalog."OutboxMessages" ADD "TraceParent" character varying(128);

INSERT INTO catalog."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261221185405_OutboxTraceParent', '11.0.1');
