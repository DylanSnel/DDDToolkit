---
title: Audit
sidebar_label: Overview
slug: /audit
---

# Audit

Audit is a supporting domain of DTS Pro for the history of records. An entry has the actor, the changed values and the
time of the change. A screen shows the history on the record, for example "Ada changed the planned end of the project
Quay wall from 1 February to 1 March". The same entries give an overview of a tenant.

## Scope of Audit

- **Changes of values.** A save compares the old and the new value of each property with `[Audited]`.
- **Domain events.** `Keep<TEvent>()` keeps an event with values that no column holds, such as
  `InspectionReopened(Reason)`.
- **Actions without a change.** `IAuditLog<TContext>.Record(...)` adds an entry for an export or a download.
- **One table.** One module stores the entries of every module. Other modules have no table for the audit.
- **Protection.** On Postgres, triggers refuse an `UPDATE`, a `TRUNCATE`, and a `DELETE` of an entry within the
  retention. The triggers also refuse these statements for the owner of the table and for a superuser.
- **Hidden values.** A property with `[Mask]`, `[MaskEmail]`, `[Secret]` or `[PersonalData]` gives a change with
  `Hidden = true` and no value.

Audit has no permissions. The access attributes on a request of the application set who may read a history. Audit
references no other supporting domain. `DTS.Audit.Tenancy` connects Audit to [Tenancy](../tenancy/overview.md).

These changes give no entry:

- a change by `ExecuteUpdate` or `ExecuteDelete`
- a change by hand-written SQL
- a change of an aggregate root without `[Audited]`, or with an id whose value is not a `Guid`, such as an `int`
  id. A marked root with such an id fails the save with an `InvalidOperationException`.

## How the pieces connect

The diagram shows the classes of Audit. Purple: the stored entry; green: the interfaces that the application calls.

```mermaid
classDiagram
    direction LR
    class AuditEntry {
        Module, Action, Category
        SubjectType, SubjectId
        ActedByKind, ActedById
        At
    }
    class AuditChange {
        Property
        Hidden
        ItemId, Item
    }
    class AuditValue {
        Kind
        Value
        ReferenceType
    }
    class IAuditLog
    class IAuditReader
    IAuditLog --> AuditEntry : adds
    IAuditReader --> AuditEntry : reads
    AuditEntry --> AuditChange : many changes
    AuditChange --> AuditValue : old, new
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    cssClass "AuditEntry" strong
    cssClass "IAuditLog,IAuditReader" good
```

- **The entry** is one row for one save of one record. Ada's change of the project Quay wall is an entry with the action
  `project.changed`, the subject `Project` with its id, and Ada as the actor.
- **A change** is one property of the entry, such as `Planning.To`.
- **A value** is the old or the new value with its kind, such as `Date` with `2027-02-01`.
- **`AuditRecordedV1`** is the integration event that carries the entries to the module that stores them.
- **`IAuditLog<TContext>`** adds an entry for an action that changes no property, such as an export.
- **`IAuditReader<TEntry>`** reads the history of a record or the overview of a tenant.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Audit.Abstractions` | `[Audited]`, `[AuditScope]` and `AuditCategory`, for a domain project. |
| `DylansTechStack.Pro.Audit` | `AuditEntry`, `AuditChange`, `AuditValue`, the integration event `AuditRecordedV1`, `IAuditReader<TEntry>` and `IAuditLog<TContext>`. |
| `DylansTechStack.Pro.Audit.EntityFramework` | `AddAudit`, which records changes, and `AddAuditStore`, which stores and reads them and deletes expired entries. |
| `DylansTechStack.Pro.Audit.Tenancy` | The tenant on every entry, the reader for the current tenant, and `KeepAccessEvents()`. |
| `DylansTechStack.Pro.Audit.DataLoaders` | A GreenDonut DataLoader for a page of the history of a record. |
| `DylansTechStack.Pro.Audit.HotChocolate` | `AddAuditEntryType()`, which gives the fields of the GraphQL type of an entry their types and descriptions. |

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
- The processor of the outbox delivers the event. The history shows the change only after that
  delivery.
- The handler of the module Audit skips an entry that the table has already, so a second delivery adds nothing.
- The outbox row has the values too. Set `KeepOutboxFor` with `AddDomainEventRetention<TContext>()`, so
  [retention](../integration-events.md#keeping-the-tables-small) deletes the delivered rows.

## Pages about Audit

- [Recording changes](recording.md) covers `[Audited]`, the values and the actions without a change.
- [Storing and reading entries](storing-and-reading.md) covers the registration, the table, row level security
  (RLS), the reader and Tenancy.
