---
title: Worklist
sidebar_label: Overview
slug: /worklist
---

# Worklist

Worklist is a supporting domain of DTS Pro for one list with the open work of a person. The work comes from every module
of the application. For example, the list of Rhea has the project Quay wall that she must plan, and an inspection on
Pier 7 that she must do.

## Scope of Worklist

- **One table for the list.** The table `WorkItems` of one module holds the work of every module. A screen with the open work
  of a person reads only this table.
- **One row per person.** Work for a role with three holders gives three rows.
- **Work for a person or a role.** `WorkAssignment` has the person or the role that the work is for. One person claims the
  work of a role.
- **Deadlines.** A row has the last day and the moment from which the work is overdue. The module that owns the work
  computes that moment in the time zone of the work, such as the time zone of the project.

Worklist has no commands that start or complete work. The module that owns the work has these commands and checks their
permission. A row on the list gives no permission on the work.

Worklist references no other supporting domain. `DTS.Worklist.Tenancy` connects Worklist to
[Tenancy](../tenancy/overview.md).

## How the pieces connect

The diagram shows the classes of Worklist. Purple: the stored row; green: the types that the application uses.

```mermaid
classDiagram
    direction LR
    class WorkAssignment {
        Person, Role
        ClaimedBy, ClaimedAt
        Holder
    }
    class WorkItemChangedV1 {
        Item, AsOf
        Persons
        TenantId
    }
    class WorkItemsChangedV1 {
        Items
    }
    class WorkItemContent {
        Title, Subtitle, Instructions
        Status
        Scope, DueOn, OverdueAt
        Holder, PoolSize
    }
    class WorkItem {
        ItemType, ItemId
        PersonId
        Title, Status, OverdueAt
    }
    class IWorklistReader
    WorkAssignment --> WorkItemContent : holder
    WorkItemsChangedV1 --> WorkItemChangedV1 : many items
    WorkItemChangedV1 --> WorkItemContent : content
    WorkItemChangedV1 --> WorkItem : one row per person
    IWorklistReader --> WorkItem : reads
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    cssClass "WorkItem" strong
    cssClass "WorkAssignment,WorkItemChangedV1,WorkItemsChangedV1,WorkItemContent,IWorklistReader" good
```

- **`WorkAssignment<TPersonId, TRoleId>`** is a value on the aggregate that is the work. The inspection of Pier 7 is for the
  role Inspector until Rhea claims it.
- **`WorkItemChangedV1`** is the integration event with the current state of one piece of work and every person who has the
  work on the list.
- **`WorkItemsChangedV1`** has the state of several pieces of work, for example of all open work for the role Inspector after
  Rhea loses the role.
- **`WorkItemContent`** is what the list shows, such as the title "Quay wall" and the last day.
- **`WorkItem<TPersonId>`** is one row for one person.
- **`IWorklistReader<TItem, TPersonId>`** reads the rows of one or more persons.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Worklist.Abstractions` | `WorkAssignment` and its errors, for a domain project. |
| `DylansTechStack.Pro.Worklist` | `WorkItem`, the integration events `WorkItemChangedV1` and `WorkItemsChangedV1`, and `IWorklistReader`. |
| `DylansTechStack.Pro.Worklist.EntityFramework` | `AddWorkItems`, which maps the tables, and `AddWorklistStore`, which registers the handler that stores the rows and the reader. |
| `DylansTechStack.Pro.Worklist.Tenancy` | The tenant on every row and the reader for the current tenant. |
| `DylansTechStack.Pro.Worklist.DataLoaders` | A GreenDonut DataLoader for the list of a person. |

## How work reaches the list

The diagram shows a project without planned days. Purple: the table with the list; green: the outbox and the
integration event; grey: the module that owns the project.

```mermaid
flowchart LR
    change["<b>ProjectOpened</b><br/><small>Projects</small>"]:::muted
    outbox["<b>Outbox row</b><br/><small>same transaction</small>"]:::good
    event["<b>WorkItemChangedV1</b><br/><small>state and persons</small>"]:::good
    rows["<b>WorkItems</b><br/><small>module Worklist</small>"]:::strong
    change --> outbox --> event --> rows
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

- The module that owns the work stores its domain event in the [outbox](../event-delivery.md), in the transaction of the
  change.
- The mapping class of the module reads the current state and makes the event.
- The handler of the module Worklist replaces the stored rows of the work. A person who is missing in the event loses the
  row. An event without persons removes the work from every list.
- The list shows a change only after the delivery of the event.

## Pages about Worklist

- [Publishing work](publishing-work.md) covers `WorkAssignment` and the mapping class of a module that has work.
- [Storing and reading the list](storing-and-reading.md) covers the registration, the tables, row level security (RLS), the
  reader and the DataLoader.
