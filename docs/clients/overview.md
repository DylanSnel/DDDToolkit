---
title: Clients
sidebar_label: Overview
slug: /clients
---

# Clients

Clients is a supporting domain of DTS Pro for the clients of an application, which are organizations and persons. A client
has contacts, locations and a log of notes. For example, Harbor Works inspects quays for its client Eastport Authority.
The client has the contact Tove and the location Pier 12.

## Scope of Clients

- **Client.** A client has a name and an optional code. Both are unique in the scope that the application sets, such as the
  tenant. A client also has contact details, a billing address and registration numbers, such as the number of the Dutch
  chamber of commerce (KVK).
- **Company register.** A form can search a register such as the Dutch trade register. The client stores which values come
  from the register and when the application read them.
- **Parent.** An organization can have an organization above it, on any number of levels. The service refuses a cycle.
  A client takes no values from the client above it.
- **Types.** An application can let each tenant keep a list of types, such as Customer and Supplier. A client can have
  several types. The types are optional.
- **Contacts.** A contact has a name, a job title, an email address and a phone number. A client has at most one default
  contact and one billing contact. The application adds its own properties to its contact class, such as the topics for
  which Harbor Works calls a contact.
- **Locations.** A location has a label, an address, a point on the map and a contact. A client has at most one primary
  location.
- **Log.** A note, a phone call or a meeting is a row in the log of a client. The package has no method that changes or
  deletes a row. The log is optional.

`DeactivateAsync` sets `IsActive` of a client to `false`. A record of another module, such as a project, keeps the id of the
client. `MergeAsync` is the only method that deletes a client. `MergeAsync` moves the contacts, locations, notes and the
clients below from one client to another client. `MergeAsync` then deletes the first client and raises `ClientMerged` with
both ids.

Clients has no permissions. The application puts an access attribute on its request, such as
`[RequiresPermission("clients.manage")]`. The access check refuses a caller without the permission. `DTS.Clients.Tenancy`
connects Clients to [Tenancy](../tenancy/overview.md). An application without tenants leaves that package out.

## How the pieces connect

The diagram shows the classes of an application with Clients. Purple: the client; green: the services that a command calls;
grey: the project, which belongs to another module of the application.

```mermaid
classDiagram
    direction LR
    class Client {
        <<aggregate>>
        Name, Code, Kind
        ParentId
    }
    class ClientContact {
        Name, JobTitle
        IsDefault, IsBilling
    }
    class ClientLocation {
        Label, Address, Point
        IsPrimary
    }
    class ClientNote {
        <<aggregate>>
        Kind, Body
        OccurredAt
    }
    class ClientType {
        <<aggregate>>
        Key, Name, IsActive
    }
    class IClientService
    class IClientNoteService
    class IClientTypeService
    class Project
    IClientService --> Client : reads and changes
    IClientNoteService --> ClientNote : adds
    IClientTypeService --> ClientType : keeps the list
    Client --> ClientType : many types
    Client --> ClientContact : many contacts
    Client --> ClientLocation : many locations
    Client --> Client : one parent
    ClientNote --> Client : one client
    Project ..> Client : id only
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    cssClass "Client" strong
    cssClass "IClientService,IClientNoteService,IClientTypeService" good
    cssClass "Project" muted
```

- **The client** is the application's class, declared with a template. Harbor Works adds a payment term to it.
- **A type** is a category of a client for the tenant, such as Supplier.
- **A contact** is a person at the client, such as Tove, who receives the invoices.
- **A location** is a place of the client, such as the quay Pier 12.
- **A note** is a line in the log, such as a phone call with Tove about the planning.
- **`IClientService`** creates and changes clients, contacts and locations.
- **`IClientNoteService`** adds notes.
- **`IClientTypeService`** creates, renames and removes types.
- **`ICompanyRegister`** finds companies, such as Eastport Authority, for the form of a client.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Clients.Abstractions` | The value objects, such as `ClientName`, `PostalAddress` and `GeoPoint`. A contracts project can reference this package. |
| `DylansTechStack.Pro.Clients` | The templates, `IClientService`, `IClientNoteService`, `IClientTypeService`, the domain events and the errors. The package contains no database code. |
| `DylansTechStack.Pro.Clients.EntityFramework` | The tables `Clients`, `ClientContacts`, `ClientLocations`, `ClientNotes` and `ClientTypes`, the repositories and the registration of the services. |
| `DylansTechStack.Pro.Clients.DataLoaders` | GreenDonut DataLoaders for clients, contacts, locations, notes, the clients below a client and the clients above it. |
| `DylansTechStack.Pro.Clients.Kvk` | The Dutch trade register as the company register, through the Zoeken API of the KVK. |
| `DylansTechStack.Pro.Clients.Tenancy` | The tenant on every new client, note and type. |

## Clients in one module of the application

One module of the application, such as `Clients`, references the Clients packages. That module has the classes, the tables,
the requests, the permissions and the row access rules. The commands of that module call `IClientService`.

Another module, such as Projects, gets the name of a client from the integration event `ClientChangedV1`. The diagram shows
how Projects gets the name of a client. Purple: the module Clients; green: the integration event; grey: the module Projects.

```mermaid
flowchart LR
    service["<b>IClientService</b><br/><small>RenameAsync</small>"]:::strong
    outbox["<b>Outbox</b><br/><small>ClientRenamed</small>"]:::strong
    event["<b>ClientChangedV1</b><br/><small>id, name</small>"]:::good
    copy["<b>Copy of the client</b><br/><small>in Projects</small>"]:::muted
    service --> outbox --> event --> copy
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

- Each change of a client raises a domain event with ids only, such as `ClientRenamed`. The save writes the event to the
  [outbox](../event-delivery.md) of the module Clients.
- The module Clients maps the domain event to its integration event, such as `ClientChangedV1`, in an
  [`IOutboundIntegrationEvent`](../integration-events.md) class. The application declares the integration event in the
  contracts project of Clients.
- Projects stores the id of the client on the project and keeps a copy of the name in its tables. A handler of the
  integration event updates the copy.

## Detailed page

[Declaring and changing clients](using-clients.md) shows the classes, the registration, the services, the events, the
DataLoaders and the errors.
