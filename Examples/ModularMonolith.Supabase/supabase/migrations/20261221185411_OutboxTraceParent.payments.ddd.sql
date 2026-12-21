-- Exported by DDDToolkit from the Entity Framework migration 20261221185411_OutboxTraceParent of PaymentsContext.
-- Written from that migration; change the migration, not this file.

ALTER TABLE payments."OutboxMessages" ADD "TraceParent" character varying(128);

INSERT INTO payments."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261221185411_OutboxTraceParent', '11.0.1');
