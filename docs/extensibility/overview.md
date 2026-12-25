---
title: Extensibility
sidebar_label: Overview
slug: /extensibility
---

# Extensibility

Extensibility is a supporting domain of DTS Pro for customizable fields on the records of a module. The application supplies
fields in code, such as the discipline of a work order. A tenant with a copy of the fields adds, renames, moves and
removes fields. For example, Harbor Works adds the field `Berth` to its work orders, and the work orders of another tenant do
not get the field.

## Scope of Extensibility

- **Record kinds.** A record kind is the kind of record that a field belongs to. For example, `Works.WorkOrder` is the
  record kind of the work orders.
- **Supplied fields.** The application writes the definitions in code. A tenant without a copy has these fields, and gets a
  new field with the release that adds it.
- **A copy per tenant.** `IFieldService.CreateCopiesAsync` copies the supplied fields into the tables of the module.
  A release does not change the copy. The application decides which tenant gets a copy, for example a tenant with a paid module.
- **Values.** Every record has its values in one column, `Fields`. The column is `jsonb` on Postgres.
- **Who filled in a value.** Every save stores the moment and the actor of each changed value.
- **Units.** A number can have a unit, such as `kw`. The application has the list of units.
- **Filters and sort orders.** `WhereFields` and `OrderByField` filter and sort a query on the fields of the tenant.
- **GraphQL.** The schema is the same for every tenant. A record returns its fields as a list of keys and values.

Extensibility has no permissions. The application puts an access attribute on its request, such as
`[RequiresPermission(TenancyPermissions.SettingsManage)]`. The access check refuses a caller without the permission.

## How the pieces connect

The diagram shows the fields of a work order of Harbor Works. Purple: the copy of the tenant; green: the service and what
the record uses; grey: the supplied fields, which the copy replaces.

```mermaid
classDiagram
    direction LR
    class WorkOrderFields {
        <<supplied>>
        description, discipline
    }
    class EntityDefinition {
        <<copy of Harbor Works>>
        description, discipline, berth
    }
    class IFieldService
    class FieldSchema
    class WorkOrder {
        <<aggregate>>
        Fields
    }
    IFieldService --> EntityDefinition : makes and changes the copy
    IFieldService --> FieldSchema : returns the fields of the tenant
    EntityDefinition ..> WorkOrderFields : starts as a copy
    WorkOrder ..> FieldSchema : checks new values
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    cssClass "EntityDefinition" strong
    cssClass "FieldSchema,WorkOrder,IFieldService" good
    cssClass "WorkOrderFields" muted
```

- **`WorkOrderFields`** is a class of the application with the supplied fields, such as `description` and `discipline`.
- **`EntityDefinition`** is the application's class for the copy, with one row for the work order fields of Harbor Works.
- **`FieldSchema`** has the fields of the current tenant, so for Harbor Works `FieldSchema` accepts the value `B1` in the
  field `berth`.
- **`WorkOrder`** is an aggregate root with `[Extensible]`, and stores the value `B1` of the field `berth` in `Fields`.
- **`IFieldService`** makes the copy of Harbor Works and adds the field `berth` to the copy.

## The packages

| Package | What it holds |
|---|---|
| `DylansTechStack.Pro.Extensibility` | `[Extensible]` with its generator, the template `[EntityDefinitionAggregate<TId>]`, `FieldSchema`, `IFieldService`, the events and the errors. |
| `DylansTechStack.Pro.Extensibility.EntityFramework` | The tables, the column `Fields`, the repository, and `WhereFields` and `OrderByField`. |
| `DylansTechStack.Pro.Extensibility.Tenancy` | The current tenant on every new copy, and `ToRecorded` for who filled in a value. |
| `DylansTechStack.Pro.Extensibility.DataLoaders` | A GreenDonut DataLoader that reads the fields per record kind in one query. |
| `DylansTechStack.Pro.Extensibility.HotChocolate` | The GraphQL types and inputs. |

## Detailed page

[Declaring and changing fields](using-fields.md) shows the classes, the registration, the service, the filters, the GraphQL
types and the errors.
