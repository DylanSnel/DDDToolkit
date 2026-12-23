---
title: Audit
sidebar_label: Overview
slug: /audit
---

# Audit

Audit is a supporting domain of DTS Pro for the history of records: who changed which value, and when. A screen shows
the history on the record, for example "Ada changed the planned end of the project Quay wall from 1 February to
1 March". The same entries give an overview of a tenant.

## What it covers

- **Changes of values.** A save compares the old and the new value of each property with `[Audited]`.
- **Domain events.** `Keep<TEvent>()` keeps an event that says more than the columns, such as `VisitReopened(Reason)`.
- **Actions without a change.** `IAuditLog<TContext>.Record(...)` adds an entry for an export or a download.
- **One table.** One module stores the entries of every module. Other modules have no table for the audit.
- **Protection.** On Postgres, triggers refuse an `UPDATE`, a `TRUNCATE`, and a `DELETE` of an entry within the
  retention. The triggers also hold for the owner of the table and for a superuser.
- **Hidden values.** A property marked as sensitive gives an entry without the value.

Audit has no permissions. The request of the application says who may read a history, with the access attributes of
DTS. Audit references no other supporting domain. `DTS.Audit.Tenancy` connects it to
[Tenancy](../tenancy/overview.md).

These changes give no entry:

- a change by `ExecuteUpdate` or `ExecuteDelete`
- a change by hand-written SQL
- a change of an aggregate root without `[Audited]`, or with an id that is not over a `Guid`. A marked root with
  another kind of id fails the save with an `InvalidOperationException`.

## The packages

| Package | What it holds |
|---|---|
| `DylansTechStack.Pro.Audit.Abstractions` | `[Audited]`, `[AuditScope]` and `AuditCategory`, for a domain project. |
| `DylansTechStack.Pro.Audit` | `AuditEntry`, `AuditChange`, `AuditValue`, the integration event `AuditRecordedV1`, `IAuditReader<TEntry>` and `IAuditLog<TContext>`. |
| `DylansTechStack.Pro.Audit.EntityFramework` | `AddAudit`, which records changes, and `AddAuditStore`, which stores and reads them and deletes expired entries. |
| `DylansTechStack.Pro.Audit.Tenancy` | The tenant on every entry, the reader for the current tenant, and `KeepAccessEvents()`. |
| `DylansTechStack.Pro.Audit.DataLoaders` | A GreenDonut DataLoader for a page of the history of a record. |

## How a change becomes an entry

The diagram shows a change of a project. Purple: the table with the entries; green: the outbox and the integration
event; grey: the module that owns the project.

```mermaid
flowchart LR
    save["<b>SaveChanges</b><br/><small>Projects</small>"]:::muted
    outbox["<b>Outbox row</b><br/><small>same transaction</small>"]:::good
    event["<b>AuditRecordedV1</b><br/><small>up to 100 entries</small>"]:::good
    entries["<b>Entries</b><br/><small>module Audit</small>"]:::strong
    save --> outbox --> event --> entries
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

- An interceptor writes the entries to the [outbox](../event-delivery.md) of the module, in the transaction of the
  change. A transaction that rolls back leaves no entry.
- The processor of the outbox delivers the event. The history is behind the change until that delivery.
- The handler of the module Audit skips an entry that the table has already, so a second delivery adds nothing.
- The outbox row holds the values too. Set `KeepOutboxFor` with `AddDomainEventRetention<TContext>()`, so
  [retention](../integration-events.md#keeping-the-tables-small) deletes the delivered rows.

## Mark what the audit keeps

**Domain/Project.cs**

```csharp
[AggregateRoot<ProjectId>]
[Audited]
public sealed partial class Project
{
    [OfTenant] public TenantId TenantId { get; private set; }

    [Audited] public ProjectName Name { get; private set; }
    [Audited] public Period? Planning { get; private set; }
    [Audited] public CustomerId? Customer { get; private set; }
    [Audited, Mask] public string? ContactPhone { get; private set; }

    [Audited] public partial IReadOnlyList<ProjectMember> Members { get; }

    public string? Notes { get; private set; }   // gives no entry
}

[Entity<ProjectMemberId>]
public sealed partial class ProjectMember
{
    [Audited(NamesItem = true)] public SeatId Seat { get; private set; }
    [Audited] public ProjectRole Role { get; private set; }
}
```

- `[Audited]` on the class gives the actions `project.created`, `project.changed` and `project.deleted`. The class needs
  the attribute as soon as one of its properties has it. A save of a class without it throws an
  `InvalidOperationException`.
- `[Audited(Category = AuditCategory.Configuration)]` on the class sets the category. The categories are `Record`,
  `Access`, `Configuration` and `Security`.
- A value object gives one change per part that differs, such as `Planning.To`.
- A list of values gives one change per element that was added or removed.
- A child entity is part of the entry of its root, with a path such as `Members.Role`. `ItemId` holds the id of the
  child. `Item` holds the value of the property with `NamesItem`, here the seat of the member.
- `[Mask]`, `[MaskEmail]`, `[Secret]` and `[PersonalData]` give a change with `Hidden = true` and no value.
- `[AuditScope]` marks the id of the record above, such as the project of a visit. One query then reads the entries of all
  visits of the project.

## Values for a screen

`AuditValue` has the value as text and a `Kind`. The screen formats the value for the language of the reader.

| `Kind` | Value | What the screen does |
|---|---|---|
| `Text` | `Quay wall` | Shows the text. |
| `Number` | `7.5` | Formats the number. |
| `Date` | `2027-02-01` | Formats the date. |
| `DateTime` | `2027-02-01T09:00:00.0000000Z` | Converts the moment to the time zone of the reader. |
| `Boolean` | `true` | Shows yes or no. |
| `Choice` | `InProgress` | Shows the label of the enum value. |
| `Reference` | the id, with `ReferenceType` `Seat` | Looks up the name. |

The application has a label for each path. `AuditedProperties.Of(context.Model)` lists the paths, so a test finds a
property without a label:

```csharp
AuditedProperties.Of(context.Model).Should().OnlyContain(found => labels.ContainsKey(found.Subject + "." + found.Property));
```

## Register Audit

Each module that records its changes has an [outbox](../event-delivery.md) and calls `AddAudit` after `UseOutbox`:

**Projects.Infrastructure/ProjectsInfrastructure.cs**

```csharp
services.AddDDDToolkitEntityFramework(options => options.UseOutbox<ProjectsContext>(outbox => outbox.SendInProcess()));
services.AddAudit<ProjectsContext>(audit => audit.Keep<ProjectReopened>());
```

One module stores the entries. The application declares the entry class:

**Audit.Infrastructure/AuditContext.cs**

```csharp
public sealed class AuditEntry : TenantAuditEntry<TenantId>;

public sealed class AuditContext(DbContextOptions<AuditContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Audit");
        modelBuilder.AddDomainEventInbox(Database);
        modelBuilder.AddTenantAuditEntries<AuditEntry, TenantId>(Database, keepFor: TimeSpan.FromDays(7 * 365));
    }
}
```

**Audit.Infrastructure/AuditInfrastructure.cs**

```csharp
services.AddAuditStore<AuditContext, AuditEntry>();
services.AddAuditTenancy<AuditEntry, TenantId, SeatId>();
services.AddModuleIntegrationEvents<AuditContext>(events => events
    .Around((provider, _, _) => provider.GetRequiredService<AccessManager>().BeginSystem("audit")));
```

- `keepFor` is the retention. The application chooses it. Without `keepFor` the table keeps every entry.
- `AddAuditStore` deletes expired entries once per hour, as system work with the scope `audit`. The parameter
  `retentionInterval` sets another interval. `Timeout.InfiniteTimeSpan` starts no background service, for an application
  that calls `AuditRetention<TContext, TEntry>.DeleteExpiredAsync()` from a job.
- An application without Tenancy uses `DTS.Audit.AuditEntry` as the entry class and `AddAuditEntries` in the context.

## Protect the table on Postgres

The access files of the context hold the triggers. The application writes the
[row access rules](../row-level-security.md) for its entry class:

```csharp
[RowAccess<AuditEntry>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class MembersReadTheAuditOfTheirTenant
{
    public static bool Allows(AuditEntry entry, IRowUser user) => entry.TenantId == user.CurrentTenant<TenantId>();
}

[RowAccess<AuditEntry>(RowOperations.Read | RowOperations.Create | RowOperations.Remove, To = [RowAccessRoles.SystemIn])]
public static partial class SystemWorkStoresTheAudit
{
    public static bool Allows(AuditEntry entry, IRowUser user) => true;
}
```

With these two rules, a signed-in caller reads the entries of the current tenant and adds or deletes none. System work in
a scope stores the entries and deletes the expired ones.

## Read the history

`IAuditReader<TEntry>` reads the newest entry first, one page at a time:

```csharp
var page = await audit.ListAsync(
    new AuditFilter { Subject = new AuditSubject("Project", project.Value) },
    new AuditPageRequest(First: 25, After: cursor),
    cancellationToken: cancellationToken);
```

- `AuditFilter` also selects by scope, type of record, category, actor and period.
- A page has at most 200 entries. `EndCursor` is the `After` of the next page. A cursor that the reader did not write gets
  the refusal `Audit.Cursor.Invalid`.
- `AddAuditDataLoaders<AuditEntry>()` registers `IAuditTrailDataLoader<AuditEntry>`. Its key is
  `AuditTrailKey(subject, page)`.

The handler checks the permission on the record before it reads the history, because the reader checks no permission.

## Record an action without a change

```csharp
audit.Record(new AuditSubject("Project", project.Id.Value), "project.exported", AuditCategory.Security);
await context.SaveChangesAsync(cancellationToken);
```

`audit` is an `IAuditLog<ProjectsContext>`. The next save of the context writes the entry.

## Audit with Tenancy

`AddAuditTenancy` sets the tenant of an entry from the first of these that has a value:

1. the property with `[OfTenant]` of the kept event or of the aggregate root
2. the property `TenantId`
3. the id of the aggregate root, when the root is the tenant
4. the tenant that the caller works in

The overload with the entry class also keeps `IAuditReader` to the current tenant.

`KeepAccessEvents()` keeps the 26 events of Tenancy that change who may do what, with the category `Access`:

```csharp
services.AddAudit<TenancyContext>(audit => audit.KeepAccessEvents());
```

The [access history](../tenancy/operators-and-history.md#access-history) of Tenancy is an event log in the context of Tenancy. An application that
keeps the access events in Audit needs no event log for them.
