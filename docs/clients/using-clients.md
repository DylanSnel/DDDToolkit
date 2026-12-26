---
title: Declaring and changing clients
sidebar_label: Declaring and changing
slug: /clients/using-clients
---

# Declaring and changing clients

An application declares its client classes with templates, registers [Clients](overview.md), and changes the clients through
`IClientService`. The examples come from the module Clients of the [Tenancy sample](../tenancy/the-sample.md), in which
Harbor Works keeps its clients.

## Declare the classes

Three classes are required: the client, its contact and its location. The classes for the notes and the types are optional.
[Types of client](#types-of-client) shows the class for a type. The
template of a class gives it the members that Clients needs, such as `Name` and `Contacts` of a client.

**Domain/Aggregates/Clients/Client.cs**

```csharp
[ClientAggregate<ClientId>]
public sealed partial class Client
{
    [OfTenant, Bookkeeping]
    public TenantId TenantId { get; private set; }

    public int? PaymentDays { get; private set; }

    public void PayWithin(int? days) => PaymentDays = days;
}
```

**Domain/Aggregates/Clients/Entities/ClientContact.cs**

```csharp
[ClientContact<ClientContactId>]
public sealed partial class ClientContact
{
    public partial IReadOnlyList<ContactTopic> Topics { get; }

    public bool ChangeTopics(IEnumerable<ValidContactTopic> topics)
    {
        ContactTopic[] distinct = [.. topics.Select(topic => topic.Value).Distinct()];
        if (_topics.SequenceEqual(distinct))
        {
            return false;
        }

        _topics.Clear();
        _topics.AddRange(distinct);
        return true;
    }
}
```

**Domain/Aggregates/Clients/Entities/ClientLocation.cs**

```csharp
[ClientLocation<ClientLocationId>]
public sealed partial class ClientLocation;
```

**Domain/Aggregates/ClientNotes/ClientNote.cs**

```csharp
[ClientNoteAggregate<ClientNoteId>]
public sealed partial class ClientNote
{
    [OfTenant, Bookkeeping]
    public TenantId TenantId { get; private set; }
}
```

- Each id is an `[EntityId<Guid>]` struct of the application.
- `TenantId` is for an application with Tenancy. `[OfTenant]` adds the query filter and the save check of Tenancy.
  `[Bookkeeping]` leaves the property out of the GraphQL schema.
- `PaymentDays` and `Topics` are examples of properties that the application adds. The conventions of
  `AddDDDToolkitConventions` map them to columns of `Clients` and `ClientContacts`.
- `ChangeTopics` returns whether the topics changed. [Properties of the application on a contact](#properties-of-the-application-on-a-contact)
  shows the value object `ContactTopic` and the handler.

## Map the tables

Two methods map the classes in the context of the module. `AddClients` maps `Clients`, `ClientContacts` and
`ClientLocations`. `AddClientNotes` maps `ClientNotes`.

The argument `scope` of `AddClients` is the first column of the unique indexes on the name and the code. With the tenant as
the scope, two tenants can each have a client with the name Eastport Authority. Without a `scope` a name is unique in the
table.

**Infrastructure/Persistence/ClientsContext.cs**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.AddClients(scope: client => client.TenantId);
    modelBuilder.AddClientNotes();
}
```

Add a migration to your context after this step, because the package has no migrations.

## Register Clients

The host registers the services, the tables and the DataLoaders of Clients. An application with Tenancy also registers the
classes that get the tenant of the caller.

**Program.cs**

```csharp
services.AddClients();
services.AddClientsEntityFramework<ClientsContext>();
services.AddClientNotesEntityFramework<ClientsContext>();
services.AddClientsDataLoaders();                             // with the DataLoaders package

services.AddClientsTenancy<Client, TenantId, SeatId>();       // with Tenancy
services.AddClientsTenancy<ClientNote, TenantId, SeatId>();

services.AddDDDToolkitEntityFramework(options => options.UseOutbox<ClientsContext>(
    outbox => outbox.AddClientsDomainEvents().AddClientNoteDomainEvents()));
```

- `AddClients` comes first. `AddClientsEntityFramework` throws an `InvalidOperationException` without it.
- `AddClientsTenancy` fills the property marked `[OfTenant]` with the tenant of the caller. Call it after `AddClients`, once
  per class.
- `AddClientsDomainEvents` and `AddClientNoteDomainEvents` register the names of the domain events with the outbox.

In a module with one project per layer, reference `DylansTechStack.Pro.Clients.EntityFramework` from the infrastructure
project with `PrivateAssets="compile"`. The API project then compiles without Entity Framework.

## Create and change a client

A handler takes `IClientService`. Each method checks the values, saves and returns a [`Result<T>`](../results.md).

**Application/Directory/Commands/CreateClient.cs**

```csharp
[RequiresPermission(ClientPermissionNames.Manage)]
public sealed record CreateClientCommand(ClientName Name, ClientKind Kind, ClientCode? Code, ClientId? Parent, int? PaymentDays)
    : IResultCommand<Client>, IClientsRequest;

public sealed class CreateClientHandler(IClientService clients) : IResultCommandHandler<CreateClientCommand, Client>
{
    public async ValueTask<Result<Client>> Handle(CreateClientCommand command, CancellationToken cancellationToken)
        => await clients.CreateAsync(
            new ClientDraft(command.Name, command.Kind) { Code = command.Code },
            cancellationToken,
            command.Parent,
            configure: client => client.PayWithin(command.PaymentDays));
}
```

| Part | Methods of `IClientService` |
|---|---|
| Client | `CreateAsync`, `FindOrCreateAsync`, `RenameAsync`, `ChangeCodeAsync`, `ChangeKindAsync`, `ChangeParentAsync`, `ChangeTypesAsync`, `ChangeContactDetailsAsync`, `ChangeBillingAddressAsync`, `ChangeRegistrationAsync`, `FillFromRegisterAsync`, `CompareWithRegisterAsync`, `DeactivateAsync`, `ReactivateAsync`, `MergeAsync` |
| Contacts | `AddContactAsync`, `ChangeContactAsync`, `ChangeDefaultContactAsync`, `ChangeBillingContactAsync`, `DeactivateContactAsync`, `ReactivateContactAsync` |
| Locations | `AddLocationAsync`, `RenameLocationAsync`, `ChangeLocationAddressAsync`, `ChangeLocationContactAsync`, `ChangePrimaryLocationAsync`, `RemoveLocationAsync` |
| Reads | `GetAsync`, `ListAsync`, `ListSubsidiariesAsync`, `ListAncestorsAsync`, `ListByContactAsync`, `ListByLocationAsync` |

- The service ignores upper and lower case when it compares names and codes. The service refuses `port of north` with
  `Clients.Name.Taken` when another client has the name `Port of North`. The unique indexes of the database treat
  `Port of North` and `port of north` as different names, so two saves at the same moment can both succeed.
- `FindOrCreateAsync(name)` returns the client with the name, or creates it. Two calls at the same moment with the same name
  return one client.
- The first contact of a client is not the default contact. `ChangeDefaultContactAsync` sets `IsDefault` of a
  contact to `true`, and to `false` for the contact that was the default. The billing contact and the primary location work the same way.
- A list of clients with paging is a query of the application on its context, such as `ListClientsQuery` in the sample.

`IClientNoteService.AddAsync(client, kind, body, ...)` adds a note, a phone call or a meeting to the log.

## Types of client

A tenant can keep a list of types, such as Customer and Supplier. A client can have several types. For example, Eastport
Authority is a customer and a supplier of Harbor Works. An application without types leaves out the class and the calls of
this part.

**Domain/Aggregates/ClientTypes/ClientType.cs**

```csharp
[ClientTypeAggregate<ClientTypeId>]
public sealed partial class ClientType
{
    [OfTenant, Bookkeeping]
    public TenantId TenantId { get; private set; }
}
```

**Infrastructure/Persistence/ClientsContext.cs**

```csharp
modelBuilder.AddClients(scope: client => client.TenantId);
modelBuilder.AddClientTypes(scope: type => type.TenantId);
```

`AddClientTypes` maps the table `ClientTypes` and the column `Types` of `Clients`. Add a migration after this step.

**Program.cs**

```csharp
services.AddClientTypesEntityFramework<ClientsContext>();
services.AddClientsTenancy<ClientType, TenantId, SeatId>();   // with Tenancy

outbox.AddClientsDomainEvents().AddClientTypeDomainEvents();
```

A handler takes `IClientTypeService` to change the list, and `IClientService` to give types to a client.

```csharp
var supplier = await types.CreateAsync(ClientTypeName.Create("Supplier"), cancellationToken);   // the key is "supplier"
var client = await clients.ChangeTypesAsync(command.Client, [supplier.Value.Key], cancellationToken);
```

- A client stores the key of each type. The key never changes. `RenameAsync` changes the name for all clients with the type.
- `CreateAsync` derives the key from the name. The argument `key` sets another key, for example for a type that a
  configuration file names.
- `ChangeTypesAsync` replaces all types of the client. The service refuses a key that is not in the list, or whose type is
  not active, with `Clients.Type.NotAvailable`. A client can keep a type that is no longer active.
- `RemoveAsync` refuses a type that a client has with `Clients.Type.InUse`. `DeactivateAsync` sets `IsActive` of
  the type to `false`. `ChangeTypesAsync` refuses to add a type that is not active.
- `ClientDraft.Types` and the argument `types` of `FindOrCreateAsync` give types to a new client.
- A type gives no permission. The application decides whether a client needs at least one type.

## Merge two clients

The same company can be in the list twice. `MergeAsync` keeps one of the two clients and deletes the other in one save. The
diagram shows a merge. Purple: the client that stays; green: what moves to it; grey: the client that the merge deletes.

```mermaid
flowchart LR
    merged["<b>Eastport</b><br/><small>deleted</small>"]:::muted
    rows["<b>Contacts, locations, notes</b><br/><small>and the clients below</small>"]:::good
    kept["<b>Eastport Authority</b><br/><small>stays</small>"]:::strong
    merged --> rows --> kept
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

**Application/Directory/Commands/MergeClients.cs**

```csharp
[RequiresPermission(ClientPermissionNames.Manage)]
public sealed record MergeClientsCommand(ClientId Kept, ClientId Merged, IReadOnlyList<ClientMergeField> FromMerged)
    : IResultCommand<Client>, IClientsRequest;

public sealed class MergeClientsHandler(IClientService clients) : IResultCommandHandler<MergeClientsCommand, Client>
{
    public async ValueTask<Result<Client>> Handle(MergeClientsCommand command, CancellationToken cancellationToken)
        => await clients.MergeAsync(
            command.Kept,
            command.Merged,
            command.FromMerged,
            cancellationToken,
            configure: (kept, merged) => kept.PayWithin(kept.PaymentDays ?? merged.PaymentDays));
}
```

- The client that stays keeps its values. A blank value gets the value of the other client. `FromMerged` names the values
  that the client takes from the other client although it has a value, such as `ClientMergeField.Name`.
- The client that stays gets the types of both clients. It keeps its default contact, billing contact and primary location.
- `configure` sets the properties of the application, such as `PaymentDays`.
- An organization and a person cannot be merged. The service returns `Clients.Merge.Kind-Differs`.
- A merge cannot be undone. Ask the caller to confirm the merge in the form.
- With row level security (RLS), the caller needs a row access rule that allows `RowOperations.Remove` on a client and
  `RowOperations.Change` on a note.

A table of the application in the same context can also hold the id of a client, for example a table with files. Write one
`IClientMergePart<ClientId>` per table. `MergeAsync` calls each registered class before the save, so all changes are in one
transaction.

```csharp
public sealed class MovesClientFiles(ClientsContext db) : IClientMergePart<ClientId>
{
    public async Task MoveAsync(ClientId kept, ClientId merged, CancellationToken cancellationToken)
    {
        foreach (var file in await db.Files.Where(file => file.ClientId == merged).ToListAsync(cancellationToken))
        {
            file.MoveTo(kept);
        }
    }
}

services.AddScoped<IClientMergePart<ClientId>, MovesClientFiles>();
```

Another module, such as Projects, replaces the id in its tables when it handles an integration event. The application maps
the domain event `ClientMerged(ClientId, MergedId)` to that integration event.

## Properties of the application on a contact

The package gives a contact a name, a job title, an email address and a phone number. The application declares every other
property on its contact class. Harbor Works stores the topics for which it calls a contact, such as `invoicing` for the
person who gets the questions about invoices.

`ContactTopic.All` lists the topics that exist. `Checked` returns `Validation.Value-Invalid` for a key that is not in `All`.

**Domain/Aggregates/Clients/ValueObjects/ContactTopic.cs**

```csharp
[SingleValueObject<string>(ColumnLength: 64)]
public partial record ContactTopic
{
    public static readonly ContactTopic Invoicing = new("invoicing");
    public static readonly ContactTopic Planning = new("planning");

    public static IReadOnlyList<ContactTopic> All { get; } = [Invoicing, Planning];

    public static Result<IReadOnlyList<ValidContactTopic>> Checked(IEnumerable<ContactTopic> topics)
    {
        List<ValidContactTopic> valid = [];
        foreach (var topic in topics)
        {
            var result = topic.ToValidResult();
            if (result.IsFailure)
            {
                return result.Error;
            }

            valid.Add(result.Value);
        }

        return valid;
    }

    protected override void Validate(ValidationErrorBuilder errors)
    {
        if (!All.Any(topic => topic.Value == Value))
        {
            errors.Add("There is no contact topic with this key.", nameof(Value), "Clients.Contact.Topic-Unknown", Value);
        }
    }
}
```

Two methods of `IClientService` take a function that sets the properties of the application.

- `AddContactAsync` has the argument `configure`. The service calls the function on the new contact before the save.
- `ChangeContactAsync(client, contact, change, cancellationToken)` calls `change` on a contact that exists. The client raises
  `ClientContactChanged` when `change` returns `true`.

**Application/Directory/Commands/ChangeClientContactTopics.cs**

```csharp
[RequiresPermission(ClientPermissionNames.Manage)]
public sealed record ChangeClientContactTopicsCommand(ClientId Client, ClientContactId Contact, IReadOnlyList<ContactTopic> Topics)
    : IResultCommand<ClientContact>, IClientsRequest;

public sealed class ChangeClientContactTopicsHandler(IClientService clients)
    : IResultCommandHandler<ChangeClientContactTopicsCommand, ClientContact>
{
    public async ValueTask<Result<ClientContact>> Handle(ChangeClientContactTopicsCommand command, CancellationToken cancellationToken)
    {
        var topics = ContactTopic.Checked(command.Topics);
        return topics.IsFailure
            ? topics.Error
            : await clients.ChangeContactAsync(command.Client, command.Contact, contact => contact.ChangeTopics(topics.Value), cancellationToken);
    }
}
```

## Fill a client from a company register

A form can search a company register while a person types the name of a client. `ICompanyRegister` is the register. The
package `DylansTechStack.Pro.Clients.Kvk` connects the Dutch trade register of the chamber of commerce (KVK). Without a
register, a search returns an empty list.

**Program.cs**

```csharp
services.AddKvkCompanyRegister(options => options.ApiKey = configuration["Kvk:ApiKey"]!);
```

- The application needs an API key of the KVK. Keep the key in user secrets or in an environment variable.
- `Address` selects the environment of the KVK. The default is the live register. `https://api.kvk.nl/test/api/v2/zoeken` is
  the test environment.
- `Timeout` is 5 seconds and `MaxResults` is 8 companies by default.
- The register sends the text that a person types to the KVK. The application log does not contain the search text or the KVK
  number.
- Read the terms of use of the KVK before you store or show the data. The terms require the date of the lookup.

The diagram shows the client of Harbor Works after `FillFromRegisterAsync` and after a new address. Purple: the client; green:
the values that the register or a person gives.

```mermaid
flowchart LR
    kvk["<b>KVK register</b><br/><small>Eastport Authority</small>"]:::good
    filled["<b>Client</b><br/><small>Register: Name, KvkNumber,<br/>AddressLine, City</small>"]:::strong
    changed["<b>Client</b><br/><small>Register: Name, KvkNumber, City</small>"]:::strong
    typed["<b>Quay 2</b><br/><small>typed by Ada</small>"]:::good
    kvk -- "FillFromRegisterAsync" --> filled -- "ChangeBillingAddressAsync" --> changed
    typed --> changed
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
```

| Call | Effect |
|---|---|
| `ICompanyRegister.SearchAsync(text)` | Returns companies and branches for a part of the name or for a KVK number. |
| `CreateAsync` with `Company` on the `ClientDraft` | Reads the chosen entry again and lists the values of the client that are equal to it. When the register does not respond, `CreateAsync` still creates the client. |
| `FillFromRegisterAsync(client, reference)` | Takes the name, the KVK number and the address over. A value that the register does not have stays. |
| `CompareWithRegisterAsync(client, reference)` | Lists the values of the client that are equal to the entry. Call it after a person chose a company in the form of an existing client and saved the values. |

`Register` of a client has `RetrievedAt`, the moment of the lookup, and `Fields`, the values that come from the register. A
value leaves `Fields` when it changes. `Register` is `null` when no value is left.

The sample has a register with two companies that do not exist, so the sample needs no key.

## Organizations above and below

`ChangeParentAsync(client, parent)` puts an organization above a client, and `null` removes it. The diagram shows the
clients of Harbor Works. Purple: the client Eastport Authority; green: the clients above and below it; red: a change that
the service refuses.

```mermaid
flowchart LR
    group["<b>Seaway Group</b><br/><small>above</small>"]:::good
    port["<b>Eastport Authority</b><br/><small>parent: the group</small>"]:::strong
    quay["<b>Quay Services</b><br/><small>below</small>"]:::good
    group --> port --> quay
    quay -. "Clients.Parent.Cycle" .-> group
    linkStyle 2 stroke:#c93c3c,color:#c93c3c
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
```

- `ListSubsidiariesAsync` returns the clients directly below a client. `ListAncestorsAsync` returns every client above it,
  from its parent up.
- A person has no parent and no clients below it. `ChangeKindAsync` refuses to make an organization with clients below it a
  person.

## Read with the DataLoaders

`AddClientsDataLoaders` registers these interfaces. A handler of a GraphQL field takes the interface, so the fields of one
request read their clients in one query.

| Interface | Returns per key |
|---|---|
| `IClientByIdDataLoader` | The client, or `Clients.Client.NotFound` |
| `IClientContactByIdDataLoader` | The contact, or `Clients.Contact.NotFound` |
| `IClientLocationByIdDataLoader` | The location, or `Clients.Location.NotFound` |
| `IClientsByParentDataLoader` | The clients directly below a client |
| `IClientAncestorsDataLoader` | The clients above a client, from its parent up |

`AddClientNoteDataLoaders` registers `IClientNoteByIdDataLoader`, which returns the note or `Clients.Note.NotFound`.

## Row access rules

The application writes the [row access rules](../row-level-security.md) of its client class and its note class. The rule of
the client also covers the tables of its contacts and locations.

**Infrastructure/Access/SeatsWithTheViewPermissionSeeTheClients.cs**

```csharp
[RowAccess<Client>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class SeatsWithTheViewPermissionSeeTheClients
{
    public static bool Allows(Client row, IRowUser user) => user.HoldsAtTenant(ClientPermissionNames.View);
}
```

## Domain events

Each event holds ids only, so the outbox has no personal data of a contact.

| Event | Name in the outbox |
|---|---|
| `ClientContactAdded` | `clients.contact-added` |
| `ClientContactChanged` | `clients.contact-changed` |
| `ClientContactDeactivated` | `clients.contact-deactivated` |
| `ClientContactReactivated` | `clients.contact-reactivated` |
| `ClientCreated` | `clients.client-created` |
| `ClientDeactivated` | `clients.client-deactivated` |
| `ClientDetailsChanged` | `clients.client-details-changed` |
| `ClientLocationAdded` | `clients.location-added` |
| `ClientLocationChanged` | `clients.location-changed` |
| `ClientLocationRemoved` | `clients.location-removed` |
| `ClientMerged` | `clients.client-merged` |
| `ClientNoteAdded` | `clients.note-added` |
| `ClientParentChanged` | `clients.client-parent-changed` |
| `ClientReactivated` | `clients.client-reactivated` |
| `ClientRenamed` | `clients.client-renamed` |
| `ClientTypeChanged` | `clients.type-changed` |
| `ClientTypeCreated` | `clients.type-created` |

The outbox sends none of these events to another module until the application maps one in an
[`IOutboundIntegrationEvent`](../integration-events.md) class.

## Errors

| Code | When |
|---|---|
| `Clients.Client.NotFound` | No client has the id, or the caller may not see the client. |
| `Clients.Contact.NotFound` | The client has no contact with the id. |
| `Clients.Location.NotFound` | The client has no location with the id. |
| `Clients.Note.NotFound` | No note has the id, or the caller may not see the note. |
| `Clients.Name.Taken` | Another client has the name in any upper or lower case. |
| `Clients.Code.Taken` | Another client has the code in any upper or lower case. |
| `Clients.Type.NotFound` | No type has the id, or the caller may not see the type. |
| `Clients.Type.NotAvailable` | The list has no active type with the key. |
| `Clients.Type.Name-Taken` | Another type has the name in any upper or lower case. |
| `Clients.Type.Key-Taken` | Another type has the key that the caller gave. |
| `Clients.Type.InUse` | A client has the type that would be removed. |
| `Clients.Merge.SameClient` | Both ids of a merge are the same. |
| `Clients.Merge.Kind-Differs` | One client of a merge is an organization and the other a person. |
| `Clients.Parent.NotOrganization` | The client or the parent is a person, or a person would keep clients below it. |
| `Clients.Parent.Cycle` | The parent is the client itself or a client below it. |
| `Clients.Registration.Person` | The client is a person and has registration numbers. |
| `Clients.Register.Company-NotFound` | The register has no company or branch with the number. |
| `Clients.Register.Unavailable` | The register did not respond or refused the request. |
| `Clients.Contact.NotActive` | A contact that is not active would become the default contact, the billing contact or the contact of a location. |

A value that is too long or has a wrong form gives `Validation.Value-Invalid`. The package has English and Dutch texts for
every error.
