---
title: Operators
sidebar_label: Overview
slug: /operators
---

# Operators

Operators is a supporting domain of DTS Pro for the people who run an application. An operator works for the company behind
the application and has no seat in a tenant. For example, Orla works for the company that hosts the inspection app of Harbor
Works. Orla adds tenants and helps Harbor Works with a question.

## Scope of Operators

- **Operator.** An operator has an email address, a name and a status. The address is unique.
- **Role.** The application declares the first roles in code, such as `admin` and `support`, with the permissions of each role.
- **Stored role.** An application can store the roles in a table. Orla then adds the role `Customer care` and picks its
  permissions. An application without the table uses the roles of the code.
- **Grant.** An operator gets a role through a grant. A revoked grant stays in the table with the moment, the operator who
  revoked it and the reason.
- **Permission.** `[RequiresOperatorPermission(permission)]` on a request requires an active operator with a role that has
  the permission.
- **First operator.** `AddFirstAsync` adds the first operator of a new environment with a role.
- **Sign-in.** `SignInAsync` links the account of the identity provider to the operator with the verified address.

The package works in an application without Tenancy. The package has no screens and no sign-in page.

The permissions of an operator are apart from the permissions of a seat. A role of a tenant cannot have the permission of an
operator, and the catalogue of Tenancy does not list the permission.

## How the pieces connect

The diagram shows the classes of an application with stored roles. Purple: the operator and the role; green: the
roles that the code declares.

```mermaid
classDiagram
    direction LR
    class Operator {
        <<aggregate>>
        Address, Name
        Status
        LastSeenAt
    }
    class OperatorRoleGrant {
        Role, Note
        GrantedAt, GrantedBy
        RevokedAt, RevokedBy
    }
    class IOperatorService
    class IOperatorRoleService
    class OperatorRole {
        <<aggregate>>
        Key, Name, Description
        Permissions
        IsFixed
    }
    class OperatorRoleDefinition {
        Key, Name
        Permissions
        IsStarter
    }
    IOperatorService --> Operator : reads and changes
    Operator --> OperatorRoleGrant : many grants
    OperatorRoleGrant ..> OperatorRole : key of one role
    IOperatorRoleService --> OperatorRole : reads and changes
    OperatorRoleDefinition ..> OperatorRole : stored at the start
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    cssClass "Operator" strong
    cssClass "OperatorRole" strong
    cssClass "OperatorRoleDefinition" good
```

- **The operator** is the application's class, declared with a template. Orla is an operator.
- **A grant** gives one role to one operator. Orla has a grant of the role `admin`.
- **A role** has a key, a name and permissions. The role `admin` lets Orla read and manage the operators. The table with the
  grants stores the key `admin`.
- **A role definition** is a role in code. The start of the application stores the definition of `admin` as a fixed role that
  nobody can change. The definition of `support` is a starter role, so Orla can change the role `support` later.
- **`IOperatorService`** adds an operator, grants and revokes a role, and offboards an operator. For example, `GrantRoleAsync` gives
  Orla the role `support` as well.
- **`IOperatorRoleService`** adds, renames, changes and removes a stored role. For example, `AddAsync` adds the role
  `Customer care`.

## Access check of a request

The access check reads the operator and the grants of the caller from the database at every request. With stored roles, the
access check also reads the permissions of the roles from the database. After a revoke, the access check refuses the next
request that needs a permission of the revoked role, also when the token of the caller is still valid. A change of the
permissions of a role takes effect at the next request in the same way.

The diagram shows the steps of the access check for a request with `[RequiresOperatorPermission("platform.operators.manage")]`.
Purple: the check; green: the handler runs; red: the refusal.

```mermaid
flowchart LR
    active{"<b>Active operator?</b><br/><small>table Operators</small>"}:::strong
    holds{"<b>Permission in a role?</b><br/><small>live grants</small>"}:::strong
    runs["<b>The handler runs</b>"]:::good
    none["<b>Refused</b><br/><small>Operators.Caller.NotAnOperator</small>"]:::bad
    lacks["<b>Refused</b><br/><small>Operators.Caller.NotPermitted</small>"]:::bad
    active -- yes --> holds
    holds -- yes --> runs
    active -- no --> none
    holds -- no --> lacks
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
```

`[OrOwn]` on an operator id in the request adds a second way through. An operator then reads their own row without the
permission ([A request about the operator of the caller](using-operators.md#a-request-about-the-operator-of-the-caller)).

`[NoOperatorAccount]` refuses the account of an operator. An application puts `[NoOperatorAccount]` on a request that
gives the caller a seat, such as the acceptance of an invitation
([Requests that an operator account may not send](using-operators.md#requests-that-an-operator-account-may-not-send)).

## Operators next to Tenancy

`[Operator]` of Tenancy reads the role in the token of the caller. `[RequiresOperatorPermission]` reads the grants in the table
`OperatorRoleGrants`.

| Attribute | What it reads | What it does |
|---|---|---|
| `[Operator]` | the role in the token of the caller | The handler may read and change every tenant. |
| `[RequiresOperatorPermission]` | the grants in the table `OperatorRoleGrants` | The access check requires one permission. |

A command of an operator that changes a tenant has both attributes. A request about the operators themselves needs only
`[RequiresOperatorPermission]`.

The operators need a context with a database schema apart from the schema of Tenancy. A row access rule on the table `Operators`
calls an access function, and the generator writes that function into the schema of the context. The database role of an operator
may run the function. The start-up check of Tenancy refuses a function in the schema of Tenancy that this database role may run.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Operators.Abstractions` | The value objects, such as `OperatorAddress` and `OperatorRoleKey`. A contracts project can reference this package. |
| `DylansTechStack.Pro.Operators` | The templates, `IOperatorService`, `[RequiresOperatorPermission]`, the domain events and the errors. The package contains no database code. |
| `DylansTechStack.Pro.Operators.EntityFramework` | The tables `Operators`, `OperatorRoleGrants` and `OperatorRoles`, the repositories and the registration of the services. |
| `DylansTechStack.Pro.Operators.Postgres` | The access function `holds_operator_permission` for the row access rules of an application with stored roles. |
| `DylansTechStack.Pro.Operators.DataLoaders` | A GreenDonut DataLoader for operators by id. |

## Detailed page

[Declaring and changing operators](using-operators.md) shows the classes, the registration, the stored roles, the
row access rules, the services, the events and the errors.
