---
title: Realtime
sidebar_label: Overview
slug: /realtime
---

# Realtime

Realtime is a supporting domain of DTS Pro for screens that show changes while they are open. A save of an aggregate
with `[Realtime]` writes a change: the kind and the node id of the object. A client that is online gets the change from
the GraphQL subscription `nodeChanges`. A client that was offline reads the changes after its last cursor from the field
`changes` of the tenant. The client then reads the object with `node(id:)`, and the module of the object answers that
query with its own access check.

## Scope of Realtime

- **One row per aggregate per save.** A save writes one row to the table `Changes` of the module, in the transaction of
  the save. A change of a child entity counts as `CHANGED` of its aggregate.
- **Three kinds.** `ADDED`, `CHANGED` and `REMOVED`. `[Realtime(RemovedWhen = nameof(ArchivedAt))]` writes `REMOVED` when the
  property gets a value, and `ADDED` when the property becomes empty again.
- **After the commit.** The outbox hands the changes of a save to the subscription after the commit. A rolled back save
  sends nothing.
- **Per tenant.** A subscriber gets the changes of the tenant that the caller works in. `changes` refuses another tenant
  with `Realtime.Tenant.Other`.
- **Catch-up.** `changes(after, first)` returns the last change of each object after a cursor, oldest first. On Postgres the
  reader returns a change only when every transaction that started earlier has ended, so a client that keeps its cursor
  misses no change.
- **A list without an end.** `[Realtime(Store = false)]` writes no row and still sends the change to `nodeChanges`. A
  client that was offline reads such a list again.

Realtime sends no data of the object. A change of an object that the caller may not see arrives with its id, and
`node(id:)` returns `null` for that caller.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Realtime` | `[Realtime]`, `ChangeKind`, `ChangeCursor`, `IChangesPublisher`, `IRealtimeTenant`, `IRealtimeScope` and the refusals. No database in it. |
| `DylansTechStack.Pro.Realtime.EntityFramework` | The table `Changes` in a context of your own, the recorder, the reader, the outbox observer and the row level security (RLS) of the table. |
| `DylansTechStack.Pro.Realtime.HotChocolate` | The subscription `nodeChanges` and the field `changes` of the tenant, in a source schema of the Fusion gateway. |
| `DylansTechStack.Pro.Realtime.Tenancy` | The tenant of the caller from Tenancy, and the system work in that tenant that reads the table `Changes`. |

## How the pieces connect

The diagram shows the path of one change. Purple: the change; green: the parts of the application.

```mermaid
flowchart LR
    save["<b>Save</b><br/><small>Project with [Realtime]</small>"]
    table["<b>Changes</b><br/><small>table of the module</small>"]
    outbox["<b>Outbox</b><br/><small>ChangesWritten</small>"]
    observer["<b>ChangesObserver</b><br/><small>after the commit</small>"]
    publisher["<b>IChangesPublisher</b><br/><small>topic of the tenant</small>"]
    sub["<b>nodeChanges</b><br/><small>kind and id</small>"]
    changes["<b>tenant.changes</b><br/><small>after a cursor</small>"]
    client["<b>Client</b>"]
    module["<b>node(id:)</b><br/><small>module of the object</small>"]
    save --> table
    save --> outbox --> observer --> publisher --> sub --> client
    table --> changes --> client
    client --> module
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    class table,sub,changes strong
    class save,client,module good
```

- **`[Realtime]`** marks the aggregate. The sample marks `Project`.
- **The table `Changes`** holds the tenant, the type, the key, the kind and the transaction of each change. Each module has
  its own table. The sample names it `ProjectsChanges`.
- **`ChangesObserver`** reads the outbox event `ChangesWritten` after the commit and calls every `IChangesPublisher`.
- **`TopicChangesPublisher`** sends the change to the topic of its tenant, through the subscription provider of the schema:
  in memory for one host, Redis for more hosts.
- **`nodeChanges`** sends the kind and the node id to each subscriber of the tenant.
- **`changes`** reads the table `Changes` of every module and merges the rows into one list. Its cursor holds one cursor per
  module.

## The sample

The Tenancy sample of DTS Pro marks `Project` with `[Realtime]` and serves the source schema `realtime`. Ada renames the
project Bay bridge. The field `changes` of her tenant then returns `CHANGED` with the node id of Bay bridge, and
`node(id:)` returns the new name. A member who sees only Pier 7 reads the same change, and `node(id:)` returns `null` for
that member.

- [Live objects and their changes](./using-realtime.md) has the registration, the schema and the queries of a client.
