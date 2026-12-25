---
title: Erasure
sidebar_label: Overview
slug: /erasure
---

# Erasure

Erasure is a supporting domain of DTS Pro for a request to erase the personal data of a person. For example, Leo leaves Harbor
Works and asks the company behind the inspection app to erase the data of Leo. Orla makes the request, and each module of the
application erases the rows of its own tables.

## Scope of Erasure

- **Request.** A request has the id of the person, the scope, the tenant and the legal basis. The request holds no name of the person.
- **Scope.** The scope says what a request erases. The application chooses the scopes, such as `seat` for the data of Leo in
  one tenant and `account` for the sign-in of Leo.
- **Module.** The application declares in code which modules hold personal data of a scope.
- **Step.** A request has one step for each module of its scope. The step is done when the module reports how many rows the
  module erased.
- **Receipt.** A module stores a receipt in its own tables. The receipt records the number of erased rows. The receipt has no name of the person.
- **Rejection.** A module that cannot erase the person rejects the request, for example because the person has no seat.

The package erases no row by itself. The application writes one handler per module, because the columns with personal
data differ in each application. The package has no screens. The package works in an application without Tenancy.

## How the pieces connect

The diagram shows the classes of an application with a module Backoffice that keeps the requests. Purple: the classes in the
tables of Backoffice. Each module that erases rows stores the class `ErasureReceipt` in its own tables.

```mermaid
classDiagram
    direction LR
    class ErasureRequest {
        <<aggregate>>
        Scope, Subject, Tenant
        LegalBasis
        Status
    }
    class ErasureStep {
        Module
        Rows
        CompletedAt
    }
    class ErasureReceipt {
        <<aggregate>>
        Module, Scope, Subject
        Rows
        Rejection
    }
    class IErasureService
    IErasureService --> ErasureRequest : adds and closes
    ErasureRequest --> ErasureStep : one step per module
    ErasureReceipt ..> ErasureStep : reports to one step
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    cssClass "ErasureRequest" strong
    cssClass "ErasureStep" strong
```

- **The request** is the application's class, declared with a template. The request of Leo has the scope `seat`.
- **A step** belongs to one module. The request of Leo has a step for the module `tenants`.
- **A receipt** is a class of the package. The module `tenants` stores a receipt with 2 rows after it erased the seat and one
  join request of Leo.
- **`IErasureService`** adds a request, records the report of a module and rejects a request. For example, `RequestAsync` adds the
  request of Leo.

## Integration events between the modules

Backoffice sends `ErasureRequestedV1` to each module, and each module sends `ErasureReportedV1` back. The application
writes both integration events, and the names come from the Tenancy sample. The diagram shows the request of Leo. Purple: the
exchange of the two integration events.

```mermaid
sequenceDiagram
    actor Orla
    participant B as Backoffice
    participant T as Tenants
    Orla->>B: request for the seat of Leo
    B->>B: request with one step
    rect rgba(91, 46, 201, 0.12)
    B->>T: ErasureRequestedV1
    T->>T: erase rows, add receipt
    T->>B: ErasureReportedV1
    end
    B->>B: step done, request completed
```

The status of the request is `Running` until the last module reports. The request then gets the status `Completed`.
`RejectAsync` gives the request the status `Rejected`. After that, `CompleteStepAsync` changes nothing on the request.

## Late events about an erased person

A module can hold a copy of a person, such as a table of mail recipients that follows the seats. An integration event with the
name of Leo can arrive after the erasure. The handler of that event would then create the copy again. `IsErasedAsync` reads the receipts of the
module, so the handler can skip an erased person.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Erasure.Abstractions` | The value objects, such as `ErasureScope` and `ErasureModule`. A contracts project can reference this package. |
| `DylansTechStack.Pro.Erasure` | The templates, the receipt, `IErasureService`, the domain events and the errors. The package contains no database code. |
| `DylansTechStack.Pro.Erasure.EntityFramework` | The tables `ErasureRequests`, `ErasureSteps` and `ErasureReceipts`, the repository, the registration of the service and the row level security of the receipts. |

## Detailed page

- [Requesting and carrying out an erasure](using-erasure.md): the classes, the registration, the handler of a module, the
  methods of the service, the events and the errors.
