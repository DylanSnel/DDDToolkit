---
title: "Tenancy API: Aggregates and entities"
sidebar_label: Aggregates and entities
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Tenancy API: Aggregates and entities

The templates that the application's classes derive from, in the order of the tree: the tenant, its organization and units, the seat with its placements and grants, the role, the invitation, the tenant domain, the join request. Each section opens with the name the application sees, the template in brackets, and the attribute that declares the application's class. The value objects, invariants and events of the class follow the opening.

## Declaring the classes

Namespace `DTS.Tenancy`.

### `GenerateTenancyClassesAttribute`

```csharp
[AttributeUsage(AttributeTargets.Assembly, Inherited = false)]
public sealed class GenerateTenancyClassesAttribute : Attribute
```

Has the generator write Tenancy's classes this project does not declare, as the package ships them, and every id of theirs that no project declares. One line instead of five classes and four ids:

```csharp
[assembly: GenerateTenancyClasses]
```

The project then has a `Tenant`, an `Organization`, an `OrganizationUnit`, a `Role` and a `Seat`, each declared with its template, and a `TenantId`, an `OrganizationUnitId`, a `RoleId` and a `SeatId`, each an `[EntityId<Guid>]`: public, in the project's root namespace, with everything the toolkit's generators write for a class and an id declared by hand, `modelBuilder.AddTenancy()` and the managers, `SeatService` and the others, among them, and Membership's member list over a written `SeatId`. An organization shares its tenant's id, so there is no `OrganizationId`.

**Seen from the next project up.** Other generators of this project, HotChocolate's for one, do not see what the switch wrote: a module of one project with an `[ObjectType<Role>]` declares that class itself. Code outside the root namespace imports the written types with a `global using` of the root namespace, since a file's using does not reach the parts the generators write.

**Your own class wins.** Declare one of them yourself, when it needs fields, rules or behaviour, and the generator writes the rest: `[SeatAggregate<SeatId>] public sealed partial class Seat { ... }` anywhere in the project, and no `Seat` is written. An id you declare, here or in a project of the module that this one references, is taken rather than written. Every generated class and id says in its documentation that it was generated, and how to replace it.

**In a module split by layer** the ids belong in the contracts project, which the other modules reference, and the classes in the domain project: put [`GenerateTenancyIdsAttribute`](#generatetenancyidsattribute) in the first and this in the second, which then takes the ids from the first. A contracts project that should not reference this package declares the four ids itself, one line each.

The invitation is not written: it is the one class an application may leave out, and declaring it is what turns invitations on. An application that wants them declares `[InvitationAggregate<InvitationId>]` and the id.

### `GenerateTenancyIdsAttribute`

```csharp
[AttributeUsage(AttributeTargets.Assembly, Inherited = false)]
public sealed class GenerateTenancyIdsAttribute : Attribute
```

Has the generator write the ids of Tenancy's classes that this project does not declare, and no classes: for the contracts project of a module split by layer, which publishes the ids to the other modules and holds no aggregates.

```csharp
[assembly: GenerateTenancyIds]
```

The project then has a `TenantId`, an `OrganizationUnitId`, a `RoleId` and a `SeatId`, each an `[EntityId<Guid>]` published with `[ModuleContract]`, public, in its root namespace, with everything an id declared by hand gets. The module's domain project says [`GenerateTenancyClassesAttribute`](#generatetenancyclassesattribute), and takes these. An id this project declares itself wins: it is not written.

It is an attribute apart, rather than an option of [`GenerateTenancyClassesAttribute`](#generatetenancyclassesattribute), so each project says in its own words what it gets, and a contracts project cannot be handed aggregates by a word left out.

### `TenancyIdsAttribute<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
[AttributeUsage(AttributeTargets.Assembly, Inherited = false)]
public sealed class TenancyIdsAttribute<TTenantId, TSeatId, TUnitId, TRoleId> : Attribute
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Says which of a project's ids are Tenancy's, for a module that sees Tenancy's ids and none of its classes. Write it once, in the module's application project:

```csharp
using DTS.Tenancy;

[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]
```

The generator then writes Tenancy's names for those ids into the module, as it writes them into the module that declares the classes. The project with the line gets `TenancyAccessManager`, in its root namespace, so the module's code under that namespace names it without a using. The module's project that holds its context, below the one with the line, gets `db.Tenancy()`, `services.AddTenancyAccess<TRequests, TContext>()`, which registers that `TenancyAccessManager` too, and `modelBuilder.AddTenancyReadFunctions()`. None of them names an id again.

The module that declares Tenancy's classes needs no line: the generator reads the ids from the classes. A class the module declares with one of Tenancy's templates wins over the line.

**Type parameters**

- `TTenantId`: The id of the application's tenant class.
- `TSeatId`: The id of the application's seat class.
- `TUnitId`: The id of the application's organization unit class.
- `TRoleId`: The id of the application's role class.

### `TenancyInstances`

```csharp
public static class TenancyInstances
```

Makes new instances of the application's own Tenancy classes, which the package cannot name, and puts them in their first state with their creation event raised. The services create through these, and so can tests, seeding and imports.

There are no factories to write. Each class is made through the parameterless constructor the generator writes on every class declared with a template, and the parent does what a constructor would. A field the application added starts at its default; set it in a method of the class after creation, or in a handler of the creation event.

Each takes who makes the instance, `by`, for its creation event: the services pass the actor of their caller, and seeding or an import that names nobody leaves it out.

```csharp
var seat = TenancyInstances.NewSeat<ShopSeat, SeatId, TenantId, OrganizationUnitId, RoleId>(
    SeatId.Create(), tenantId, identity);
seat.Rename("Ada"); // the application's own field: a seat has no name in Tenancy
```

| Member | Summary |
|---|---|
| [`NewTenant(TTenantId, ValidTenantSlug, TenantShape, TenancyActor<TSeatId>?)`](#newtenantttenantid-validtenantslug-tenantshape-tenancyactortseatid) | A new tenant, being provisioned, with [`TenantProvisioned<TTenantId, TSeatId>`](#tenantprovisionedttenantid-tseatid) raised. |
| [`NewOrganization(TTenantId, string, TUnitId, string, TenancyActor<TSeatId>?)`](#neworganizationttenantid-string-tunitid-string-tenancyactortseatid) | A new organization with its root, through the application's own unit class, and [`OrganizationUnitAdded<TTenantId, TUnitId, TSeatId>`](#organizationunitaddedttenantid-tunitid-tseatid) raised for the root. |
| [`NewSeat(TSeatId, TTenantId, Guid, SeatKind?, TenancyActor<TSeatId>?)`](#newseattseatid-ttenantid-guid-seatkind-tenancyactortseatid) | A new active seat, placed nowhere yet, with [`SeatAdded<TTenantId, TSeatId>`](#seataddedttenantid-tseatid) raised. |
| [`NewInvitedSeat(TSeatId, TTenantId, SeatKind, TenancyActor<TSeatId>?)`](#newinvitedseattseatid-ttenantid-seatkind-tenancyactortseatid) | A new invited seat, with no identity and placed nowhere yet, with [`SeatInvited<TTenantId, TSeatId>`](#seatinvitedttenantid-tseatid) raised. |
| [`NewRole(TRoleId, TTenantId, RoleDraft, TenancyCatalogue, TenancyActor<TSeatId>?)`](#newroletroleid-ttenantid-roledraft-tenancycatalogue-tenancyactortseatid) | A new active role, its permissions expanded from the catalogue, with [`RoleCreated<TTenantId, TRoleId, TSeatId>`](#rolecreatedttenantid-troleid-tseatid) raised. |
| [`NewInvitation(TInvitationId, TTenantId, string, TUnitId, TSeatId, IReadOnlyCollection<TRoleId>, DateTimeOffset?, DateTimeOffset, DateTimeOffset, SeatKind?, TSeatId?, bool, TenancyActor<TSeatId>?, string?)`](#newinvitationtinvitationid-ttenantid-string-tunitid-tseatid-ireadonlycollectiontroleid-datetimeoffset-datetimeoffset-datetimeoffset-seatkind-tseatid-bool-tenancyactortseatid-string) | A new open invitation, with [`InvitationIssued<TTenantId, TInvitationId, TUnitId, TRoleId, TSeatId>`](#invitationissuedttenantid-tinvitationid-tunitid-troleid-tseatid) raised. |
| [`NewTenantDomain(TTenantDomainId, TTenantId, ValidDomainName, string, TenancyActor<TSeatId>?)`](#newtenantdomainttenantdomainid-ttenantid-validdomainname-string-tenancyactortseatid) | Makes a new domain of a tenant, unverified, with its token. |
| [`NewJoinRequest(TJoinRequestId, TTenantId, string, TTenantDomainId, TUnitId, RoleKey, Guid, string, DateTimeOffset)`](#newjoinrequesttjoinrequestid-ttenantid-string-ttenantdomainid-tunitid-rolekey-guid-string-datetimeoffset) | Makes a new pending join request, with no event raised. |

#### `NewTenant(TTenantId, ValidTenantSlug, TenantShape, TenancyActor<TSeatId>?)`

```csharp
public static TTenant NewTenant<TTenant, TTenantId, TSeatId>(
    TTenantId id,
    ValidTenantSlug slug,
    TenantShape shape,
    TenancyActor<TSeatId>? by = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A new tenant, being provisioned, with [`TenantProvisioned<TTenantId, TSeatId>`](#tenantprovisionedttenantid-tseatid) raised.

**Parameters**

- `id`: Its id.
- `slug`: The slug it is selected by.
- `shape`: Whether its organization is flat or a tree.
- `by`: Who makes it, for its creation event; `null` when nobody is named.

**Type parameters**

- `TTenant`: The application's tenant class.
- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id, which the actor on the creation event is closed over.

#### `NewOrganization(TTenantId, string, TUnitId, string, TenancyActor<TSeatId>?)`

```csharp
public static TOrganization NewOrganization<TOrganization, TTenantId, TUnit, TUnitId, TSeatId>(
    TTenantId id,
    string name,
    TUnitId rootId,
    string rootName,
    TenancyActor<TSeatId>? by = null)
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A new organization with its root, through the application's own unit class, and [`OrganizationUnitAdded<TTenantId, TUnitId, TSeatId>`](#organizationunitaddedttenantid-tunitid-tseatid) raised for the root. A field the application added to its unit class is set on `organization.Root` afterwards.

**Parameters**

- `id`: Its tenant's id.
- `name`: The tenant's name.
- `rootId`: The root's id.
- `rootName`: The root's name.
- `by`: Who makes it, for its creation event; `null` when nobody is named.

**Type parameters**

- `TOrganization`: The application's organization class.
- `TTenantId`: The application's tenant id, which the organization shares.
- `TUnit`: The application's unit class.
- `TUnitId`: The application's unit id.
- `TSeatId`: The application's seat id, which the actor on the creation event is closed over.

**Exceptions**

- `ErrorException`: `Tenancy.Name-Invalid`, for the tenant's name or the root's.

#### `NewSeat(TSeatId, TTenantId, Guid, SeatKind?, TenancyActor<TSeatId>?)`

```csharp
public static TSeat NewSeat<TSeat, TSeatId, TTenantId, TUnitId, TRoleId>(
    TSeatId id,
    TTenantId tenantId,
    Guid identity,
    SeatKind? kind = null,
    TenancyActor<TSeatId>? by = null)
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A new active seat, placed nowhere yet, with [`SeatAdded<TTenantId, TSeatId>`](#seataddedttenantid-tseatid) raised.

**Parameters**

- `id`: Its id.
- `tenantId`: The tenant it is in.
- `identity`: The verified identity it belongs to: the subject of the person's token.
- `kind`: Its kind, one of the catalogue's [`TenancyCatalogue.SeatKinds`](catalogue.md#tenancycatalogue), which it keeps; `null` for [`SeatKind.Member`](entity-framework.md#seatkind), the kind of an application that declares none. Nothing here checks it against a catalogue: the services take it from theirs.
- `by`: Who makes it, for its creation event; `null` when nobody is named.

**Type parameters**

- `TSeat`: The application's seat class.
- `TSeatId`: The application's seat id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

**Exceptions**

- `ErrorException`: `Tenancy.Seat.Identity-Required`.

#### `NewInvitedSeat(TSeatId, TTenantId, SeatKind, TenancyActor<TSeatId>?)`

```csharp
public static TSeat NewInvitedSeat<TSeat, TSeatId, TTenantId, TUnitId, TRoleId>(
    TSeatId id,
    TTenantId tenantId,
    SeatKind kind,
    TenancyActor<TSeatId>? by = null)
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A new invited seat, with no identity and placed nowhere yet, with [`SeatInvited<TTenantId, TSeatId>`](#seatinvitedttenantid-tseatid) raised. [`SeatAggregate.Admit`](#admitguid-tenancyactortseatid) makes it active when its invitation is accepted.

**Parameters**

- `id`: Its id.
- `tenantId`: The tenant it is in.
- `kind`: Its kind, one of the catalogue's [`TenancyCatalogue.SeatKinds`](catalogue.md#tenancycatalogue), which it keeps.
- `by`: Who makes it, for its creation event; `null` when nobody is named.

**Type parameters**

- `TSeat`: The application's seat class.
- `TSeatId`: The application's seat id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

#### `NewRole(TRoleId, TTenantId, RoleDraft, TenancyCatalogue, TenancyActor<TSeatId>?)`

```csharp
public static TRole NewRole<TRole, TRoleId, TTenantId, TSeatId>(
    TRoleId id,
    TTenantId tenantId,
    RoleDraft draft,
    TenancyCatalogue catalogue,
    TenancyActor<TSeatId>? by = null)
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A new active role, its permissions expanded from the catalogue, with [`RoleCreated<TTenantId, TRoleId, TSeatId>`](#rolecreatedttenantid-troleid-tseatid) raised. A role made from a starter role remembers the starter role's permissions as the catalogue builds it, whatever permissions the draft gives the role: an import's own permissions are the tenant's, and a later sync of the starter roles leaves them as they are.

**Parameters**

- `id`: Its id.
- `tenantId`: The tenant it belongs to.
- `draft`: Its name, description, permissions and the starter role it comes from.
- `catalogue`: The catalogue its permissions come from.
- `by`: Who makes it, for its creation event; `null` when nobody is named.

**Type parameters**

- `TRole`: The application's role class.
- `TRoleId`: The application's role id.
- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id, which the actor on the creation event is closed over.

**Exceptions**

- `ErrorException`: `Tenancy.Name-Invalid`, `Tenancy.Role.Permission-Unknown` or `Tenancy.Role.Permission-NotForResource`.

#### `NewInvitation(TInvitationId, TTenantId, string, TUnitId, TSeatId, IReadOnlyCollection<TRoleId>, DateTimeOffset?, DateTimeOffset, DateTimeOffset, SeatKind?, TSeatId?, bool, TenancyActor<TSeatId>?, string?)`

```csharp
public static TInvitation NewInvitation<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>(
    TInvitationId id,
    TTenantId tenantId,
    string address,
    TUnitId unitId,
    TSeatId seatId,
    IReadOnlyCollection<TRoleId> roleIds,
    DateTimeOffset? grantUntil,
    DateTimeOffset issuedAt,
    DateTimeOffset expiresAt,
    SeatKind? kind = null,
    TSeatId? issuedBy = null,
    bool issuedAsSystem = false,
    TenancyActor<TSeatId>? by = null,
    string? protectedToken = null)
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A new open invitation, with [`InvitationIssued<TTenantId, TInvitationId, TUnitId, TRoleId, TSeatId>`](#invitationissuedttenantid-tinvitationid-tunitid-troleid-tseatid) raised. It has no token: the service that issues an invitation makes one and hands its digest to the repositories with the invitation, so an invitation made here and saved by hand is one nobody can accept.

**Parameters**

- `id`: Its id.
- `tenantId`: The tenant it is into.
- `address`: The address it is for.
- `unitId`: For a kind inside the organization, the unit the seat is placed in. For a kind outside it, the unit the invitation is issued at, where its issuer holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions).
- `seatId`: The invited seat made for whoever accepts it, with its placement and grants.
- `roleIds`: The roles the seat was granted at the unit, for the event; none for a kind outside the organization.
- `grantUntil`: When those grants end, for the event, or `null` for no end.
- `issuedAt`: When it is issued.
- `expiresAt`: The first moment it can no longer be accepted.
- `kind`: The kind of the seat it makes; `null` for [`SeatKind.Member`](entity-framework.md#seatkind).
- `issuedBy`: The seat that issues it, or the seat system work issues it for; `null` for none.
- `issuedAsSystem`: Whether system work issues it, which is then not held to a seat's rights when it is accepted.
- `by`: Who makes it, for its creation event; `null` when nobody is named.
- `protectedToken`: The encrypted token for the creation event, or `null` for none.

**Type parameters**

- `TInvitation`: The application's invitation class.
- `TInvitationId`: The application's invitation id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TSeatId`: The application's seat id.

**Exceptions**

- `ErrorException`: `Tenancy.Invitation.Address-Invalid`.
- `ArgumentException`: `expiresAt` is not after `issuedAt`.

#### `NewTenantDomain(TTenantDomainId, TTenantId, ValidDomainName, string, TenancyActor<TSeatId>?)`

```csharp
public static TTenantDomain NewTenantDomain<TTenantDomain, TTenantDomainId, TTenantId, TUnitId, TSeatId>(
    TTenantDomainId id,
    TTenantId tenantId,
    ValidDomainName domain,
    string token,
    TenancyActor<TSeatId>? by = null)
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Makes a new domain of a tenant, unverified, with its token.

#### `NewJoinRequest(TJoinRequestId, TTenantId, string, TTenantDomainId, TUnitId, RoleKey, Guid, string, DateTimeOffset)`

```csharp
public static TJoinRequest NewJoinRequest<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>(
    TJoinRequestId id,
    TTenantId tenantId,
    string tenantName,
    TTenantDomainId domainId,
    TUnitId unitId,
    RoleKey role,
    Guid identity,
    string address,
    DateTimeOffset at)
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
```

Makes a new pending join request, with no event raised. `JoinService.JoinAsync` keeps the request pending, which raises [`JoinRequested<TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TSeatId>`](#joinrequestedttenantid-tjoinrequestid-ttenantdomainid-tunitid-tseatid), or approves the request in the same save.

**Parameters**

- `id`: The id of the new join request.
- `tenantId`: The tenant the person asks to join.
- `tenantName`: The name of the tenant when the person asks. The person has no seat in the tenant and reads no other field of the tenant.
- `domainId`: The verified domain of the address.
- `unitId`: The unit the seat will be placed in.
- `role`: The key of the role the seat will get there.
- `identity`: The verified identity of the person who asks.
- `address`: The verified address of that identity.
- `at`: When the person asks.

**Type parameters**

- `TJoinRequest`: The application's join request class.
- `TJoinRequestId`: The application's join request id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TSeatId`: The application's seat id.
- `TTenantDomainId`: The application's tenant domain id.

## Tenant

Namespace `DTS.Tenancy`.

### Tenant (`TenantAggregate<TTenantId>`)

Declared in the application with `[TenantAggregate<TenantId>]`.

```csharp
public abstract class TenantAggregate<TTenantId> : AggregateRoot<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

A tenant: the slug callers select it by, its status, and whether its organization is flat or a tree. The application declares its own class with [`TenantAggregateAttribute<TTenantId>`](#tenantaggregateattributettenantid), and the generator derives that class from this one, closed over the application's id.

Its status moves one way: provisioned, active, suspended and active again as often as needed, and closed once. A suspension and a closure each need a reason, and the last one is kept.

Nothing here is virtual. A class declared with the template adds fields, methods, entities and rules of its own, and reacts to this tenant's domain events; it does not change what the package decides.

Every method that changes the tenant takes who makes the change, `by`, and puts it on the event it raises. The services pass the actor of their caller. A tenant is declared without the seat class and does not know the seat id's type, so the methods take it: it follows from a caller's actor (`tenant.Suspend(reason, caller.Actor)`), and code that names nobody, an import or a test, names the type instead (`tenant.Activate<SeatId>()`).

**Type parameters**

- `TTenantId`: The application's tenant id.

| Member | Summary |
|---|---|
| `MaxReasonLength = 500` | The longest reason a suspension or closure may give. |
| [`TenantAggregate()`](#tenantaggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `TenantSlug Slug { get; }` | The slug the tenant is selected by. Set when it is provisioned, and never changed. |
| `TenantStatus Status { get; }` | Where the tenant is in its life. |
| `TenantShape Shape { get; }` | Whether its organization is its root alone or a tree. |
| `string? StatusReason { get; }` | The reason given by the last suspension or closure, or `null` when there was none. |
| `bool IsActive { get; }` | Whether the tenant is in use. |
| [`Activate(TenancyActor<TSeatId>?)`](#activatetenancyactortseatid) | Puts a provisioned tenant in use. |
| [`Suspend(string?, TenancyActor<TSeatId>?)`](#suspendstring-tenancyactortseatid) | Stops an active tenant for now. |
| [`Reactivate(TenancyActor<TSeatId>?)`](#reactivatetenancyactortseatid) | Puts a suspended tenant back in use. |
| [`Reopen(TenancyActor<TSeatId>?)`](#reopentenancyactortseatid) | Puts a closed tenant back in use. |
| [`Close(string?, TenancyActor<TSeatId>?)`](#closestring-tenancyactortseatid) | Stops an active or suspended tenant until system work reopens it. |
| [`ChangeShape(TenantShape, TenancyActor<TSeatId>?)`](#changeshapetenantshape-tenancyactortseatid) | Changes a flat tenant into a hierarchical one. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `TenantAggregate()`

```csharp
protected TenantAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `Activate(TenancyActor<TSeatId>?)`

```csharp
public Result Activate<TSeatId>(TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Puts a provisioned tenant in use.

**Parameters**

- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a tenant does not know it by itself.

**Returns**: A success, or `Tenancy.Tenant.State` when it is not being provisioned.

#### `Suspend(string?, TenancyActor<TSeatId>?)`

```csharp
public Result Suspend<TSeatId>(string? reason, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Stops an active tenant for now.

**Parameters**

- `reason`: Why, kept as [`StatusReason`](#tenant-tenantaggregatettenantid), or `null` for no reason. An empty text or a text of only spaces counts as no reason.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a tenant does not know it by itself.

**Returns**: A success, `Tenancy.Tenant.State` when it is not active, or `Tenancy.Name-Invalid` when the reason is longer than [`MaxReasonLength`](#tenant-tenantaggregatettenantid).

#### `Reactivate(TenancyActor<TSeatId>?)`

```csharp
public Result Reactivate<TSeatId>(TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Puts a suspended tenant back in use. The reason it was suspended stays as the last one given.

**Parameters**

- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a tenant does not know it by itself.

**Returns**: A success, or `Tenancy.Tenant.State` when it is not suspended.

#### `Reopen(TenancyActor<TSeatId>?)`

```csharp
public Result Reopen<TSeatId>(TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Puts a closed tenant back in use. The seats of the tenant have the roles that they had at the closing. The reason of the closing stays in [`StatusReason`](#tenant-tenantaggregatettenantid).

**Parameters**

- `by`: The actor that the event names, or `null`.

**Type parameters**

- `TSeatId`: The application's seat id. `TenantAggregate<TTenantId>` has no type parameter for the seat id, so the actor on the event is closed over this id.

**Returns**: A success, or `Tenancy.Tenant.State` when the tenant is not closed.

#### `Close(string?, TenancyActor<TSeatId>?)`

```csharp
public Result Close<TSeatId>(string? reason, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Stops an active or suspended tenant until system work reopens it. A tenant that is still being provisioned was never open, so the method refuses it.

**Parameters**

- `reason`: Why, kept as [`StatusReason`](#tenant-tenantaggregatettenantid), or `null` for no reason. An empty text or a text of only spaces counts as no reason.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a tenant does not know it by itself.

**Returns**: A success, `Tenancy.Tenant.State` when it is being provisioned or already closed, or `Tenancy.Name-Invalid` when the reason is too long.

#### `ChangeShape(TenantShape, TenancyActor<TSeatId>?)`

```csharp
public Result ChangeShape<TSeatId>(TenantShape to, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Changes a flat tenant into a hierarchical one. The way back is refused: the units below the root would have nowhere to go.

**Parameters**

- `to`: The new shape.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a tenant does not know it by itself.

**Returns**: A success, `Tenancy.Tenant.State` when the tenant is closed, or `Tenancy.Tenant.Shape-Change` for anything but flat to hierarchical.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `TenantAggregateAttribute<TTenantId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TenantAggregateAttribute<TTenantId> : Attribute
```

Declares the application's tenant class. The generator derives it from [`TenantAggregate<TTenantId>`](#tenant-tenantaggregatettenantid), closed over the id given here:

```csharp
[TenantAggregate<TenantId>]
public sealed partial class ShopTenant;
```

**Type parameters**

- `TTenantId`: The application's tenant id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `TenantShape`

```csharp
public enum TenantShape
```

Whether a tenant's organization is a tree or only its root. A tenant starts flat or hierarchical, and a flat one can become hierarchical; the way back is closed, because units below the root would have to go.

| Member | Summary |
|---|---|
| `Flat = 0` | The organization is its root alone, and every seat is placed there. |
| `Hierarchical = 1` | The organization is a tree of units below the root. |

### `TenantStatus`

```csharp
public enum TenantStatus
```

The status of a tenant. A provisioned tenant becomes active. System work in the tenant suspends and reactivates the tenant, and closes and reopens the tenant. The handler of a command marked `[Operator]` runs as operator work in the tenant of its `[ForTenant]` member.

| Member | Summary |
|---|---|
| `Provisioning = 0` | Being set up; nobody works in it yet. |
| `Active = 1` | In use. |
| `Suspended = 2` | Stopped for now, with or without a reason, and able to be reactivated. |
| `Closed = 3` | Stopped, with or without a reason. The access check refuses every seat of the tenant. `ReopenAsync` makes the tenant active again. |

### `TenantAggregate.SlugIsValid`

```csharp
public sealed class SlugIsValid : IInvariant<TenantAggregate<TTenantId>>
```

The slug follows the pattern. A slug is only ever set from a valid one, so this is the net under that.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(TenantAggregate<TTenantId>)`](#checktenantaggregatettenantid) | Runs the rule. |

#### `Check(TenantAggregate<TTenantId>)`

```csharp
public InvariantFailure? Check(TenantAggregate<TTenantId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `ITenantEvent<TTenantId>`

```csharp
public interface ITenantEvent<TTenantId> : IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

A domain event about a tenant itself. Every event of the tenant aggregate implements `ITenantEvent`. [`OrganizationRenamed<TTenantId, TSeatId>`](#organizationrenamedttenantid-tseatid) implements `ITenantEvent` too, because the name of a tenant is the name of its organization. A tenant event of the application can implement `ITenantEvent` as well.

**Type parameters**

- `TTenantId`: The id of the application's tenant.

**Remarks**

Use `ITenantEvent` as the shared type of an `IOutboundIntegrationEvent<TDomainEvent, TShared, TContract>` of DTS.DDD.EntityFramework, as [`ISeatEvent<TTenantId, TSeatId>`](#iseateventttenantid-tseatid) shows for seats.

| Member | Summary |
|---|---|
| `TTenantId TenantId { get; }` | The tenant. |

### `TenantActivated<TTenantId, TSeatId>`

```csharp
public sealed record TenantActivated<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant became active.

| Member | Summary |
|---|---|
| [`TenantActivated(TTenantId, TenancyActor<TSeatId>?)`](#tenantactivatedttenantid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant activated. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantActivated(TTenantId, TenancyActor<TSeatId>?)`

```csharp
public TenantActivated(TTenantId TenantId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant activated.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantClosed<TTenantId, TSeatId>`

```csharp
public sealed record TenantClosed<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant was closed. `TenantReopened` follows when system work in the tenant reopens the tenant.

| Member | Summary |
|---|---|
| [`TenantClosed(TTenantId, string?, TenancyActor<TSeatId>?)`](#tenantclosedttenantid-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant closed. |
| `string? Reason { get; init; }` | Why it was closed, as the command gave it, or `null` when the command gave no reason. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor who closed the tenant ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). The actor is a seat, the system, an operator, a token or an integration. The value is `null` when code changed the aggregate outside the services of the package and passed no actor. |

#### `TenantClosed(TTenantId, string?, TenancyActor<TSeatId>?)`

```csharp
public TenantClosed(TTenantId TenantId, string? Reason, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant closed.
- `Reason`: Why it was closed, as the command gave it, or `null` when the command gave no reason.
- `By`: The actor who closed the tenant ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). The actor is a seat, the system, an operator, a token or an integration. The value is `null` when code changed the aggregate outside the services of the package and passed no actor.

### `TenantProvisioned<TTenantId, TSeatId>`

```csharp
public sealed record TenantProvisioned<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant was provisioned: it exists, and is not active yet.

| Member | Summary |
|---|---|
| [`TenantProvisioned(TTenantId, string, TenantShape, TenancyActor<TSeatId>?)`](#tenantprovisionedttenantid-string-tenantshape-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant provisioned. |
| `string Slug { get; init; }` | The slug it is known by. |
| `TenantShape Shape { get; init; }` | Its shape: [`TenantShape.Flat`](#tenantshape), the root alone, or [`TenantShape.Hierarchical`](#tenantshape), a tree of units below it. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantProvisioned(TTenantId, string, TenantShape, TenancyActor<TSeatId>?)`

```csharp
public TenantProvisioned(
    TTenantId TenantId,
    string Slug,
    TenantShape Shape,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant provisioned.
- `Slug`: The slug it is known by.
- `Shape`: Its shape: [`TenantShape.Flat`](#tenantshape), the root alone, or [`TenantShape.Hierarchical`](#tenantshape), a tree of units below it.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantReactivated<TTenantId, TSeatId>`

```csharp
public sealed record TenantReactivated<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A suspended tenant became active again.

| Member | Summary |
|---|---|
| [`TenantReactivated(TTenantId, TenancyActor<TSeatId>?)`](#tenantreactivatedttenantid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant reactivated. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantReactivated(TTenantId, TenancyActor<TSeatId>?)`

```csharp
public TenantReactivated(TTenantId TenantId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant reactivated.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantReopened<TTenantId, TSeatId>`

```csharp
public sealed record TenantReopened<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A closed tenant became active again.

| Member | Summary |
|---|---|
| [`TenantReopened(TTenantId, TenancyActor<TSeatId>?)`](#tenantreopenedttenantid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant reopened. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor who reopened the tenant ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). The actor is a seat, the system, an operator, a token or an integration. The value is `null` when code changed the aggregate outside the services of the package and passed no actor. |

#### `TenantReopened(TTenantId, TenancyActor<TSeatId>?)`

```csharp
public TenantReopened(TTenantId TenantId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant reopened.
- `By`: The actor who reopened the tenant ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). The actor is a seat, the system, an operator, a token or an integration. The value is `null` when code changed the aggregate outside the services of the package and passed no actor.

### `TenantShapeChanged<TTenantId, TSeatId>`

```csharp
public sealed record TenantShapeChanged<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant's shape changed, which only ever goes from flat to hierarchical.

| Member | Summary |
|---|---|
| [`TenantShapeChanged(TTenantId, TenantShape, TenantShape, TenancyActor<TSeatId>?)`](#tenantshapechangedttenantid-tenantshape-tenantshape-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TenantShape From { get; init; }` | The shape it had. |
| `TenantShape To { get; init; }` | The shape it has now. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantShapeChanged(TTenantId, TenantShape, TenantShape, TenancyActor<TSeatId>?)`

```csharp
public TenantShapeChanged(
    TTenantId TenantId,
    TenantShape From,
    TenantShape To,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `From`: The shape it had.
- `To`: The shape it has now.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantSuspended<TTenantId, TSeatId>`

```csharp
public sealed record TenantSuspended<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant was suspended.

| Member | Summary |
|---|---|
| [`TenantSuspended(TTenantId, string?, TenancyActor<TSeatId>?)`](#tenantsuspendedttenantid-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant suspended. |
| `string? Reason { get; init; }` | Why it was suspended, as the command gave it, or `null` when the command gave no reason. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantSuspended(TTenantId, string?, TenancyActor<TSeatId>?)`

```csharp
public TenantSuspended(TTenantId TenantId, string? Reason, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant suspended.
- `Reason`: Why it was suspended, as the command gave it, or `null` when the command gave no reason.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

## Organization

Namespace `DTS.Tenancy`.

### Organization (`OrganizationAggregate<TTenantId, TUnit, TUnitId>`)

Declared in the application with `[OrganizationAggregate<TenantId>]`.

```csharp
public abstract class OrganizationAggregate<TTenantId, TUnit, TUnitId> : AggregateRoot<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A tenant's organization: its name and the tree of its units, one root and everything below it. It shares its tenant's id. The application declares its own class with [`OrganizationAggregateAttribute<TTenantId>`](#organizationaggregateattributettenantid), and the generator closes this one over the application's tenant id, its unit class and the unit's id.

The tree is one aggregate so that its rules hold for the whole of it at once: exactly one root, no unit under itself, at most [`MaxDepth`](#organization-organizationaggregatettenantid-tunit-tunitid) levels. Every change goes through a method here, which refuses what would break them before anything changes; the nested invariants are the net under that. A unit is archived, never deleted, so what points at it keeps something to point at.

The walks over the tree keep a visited set, and the walks up and down by level stop one step past [`MaxDepth`](#organization-organizationaggregatettenantid-tunit-tunitid), so a tree that is broken all the same (written by hand into the database, say) never makes them loop; the invariants report what is wrong with it.

Every method that changes the organization takes who makes the change, `by`, and puts it on the event it raises. The services pass the actor of their caller. An organization is declared without the seat class and does not know the seat id's type, so the methods take it: it follows from a caller's actor (`organization.ArchiveUnit(unit, caller.Actor)`), and code that names nobody, an import or a test, names the type instead (`organization.ArchiveUnit<SeatId>(unit)`).

**Type parameters**

- `TTenantId`: The application's tenant id, which is also this organization's id.
- `TUnit`: The application's unit class.
- `TUnitId`: The application's unit id.

| Member | Summary |
|---|---|
| `MaxDepth = 32` | The most levels an organization has, the root being the first. |
| `MaxNameLength = 200` | The longest name an organization, which is the tenant's name, may have. |
| [`OrganizationAggregate()`](#organizationaggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `string Name { get; }` | The tenant's name. |
| `IReadOnlyList<TUnit> Units { get; }` | Read-only view over ``DTS.Tenancy.OrganizationAggregate`3._units``. Mutate the collection through the field. |
| [`Root`](#root) | The one unit with no parent. |
| [`Rename(string, TenancyActor<TSeatId>?)`](#renamestring-tenancyactortseatid) | Renames the organization. |
| [`AddUnit(TUnitId, TUnitId, string, TenantShape, TenancyActor<TSeatId>?, Action<TUnit>?)`](#addunittunitid-tunitid-string-tenantshape-tenancyactortseatid-actiontunit) | Adds a unit below an active one, in a hierarchical tenant. |
| [`RenameUnit(TUnitId, string, TenancyActor<TSeatId>?)`](#renameunittunitid-string-tenancyactortseatid) | Renames an active unit. |
| [`MoveUnit(TUnitId, TUnitId, TenancyActor<TSeatId>?)`](#moveunittunitid-tunitid-tenancyactortseatid) | Moves a unit, and everything below it, under another active unit. |
| [`ArchiveUnit(TUnitId, TenancyActor<TSeatId>?)`](#archiveunittunitid-tenancyactortseatid) | Archives a unit that has no active unit below it. |
| [`ReactivateUnit(TUnitId, TenancyActor<TSeatId>?)`](#reactivateunittunitid-tenancyactortseatid) | Reactivates an archived unit under an active parent. |
| [`FindUnit(TUnitId)`](#findunittunitid) | The unit with this id, archived or not, or `null` when the organization has none. |
| [`IsActiveUnit(TUnitId)`](#isactiveunittunitid) | Whether the organization has an active unit with this id. |
| [`DepthOf(TUnitId)`](#depthoftunitid) | How deep a unit is: 1 for the root, 2 for a unit right below it. |
| [`AncestorsOf(TUnitId)`](#ancestorsoftunitid) | A unit and the units above it, the unit itself first and the root last. |
| [`SubtreeOf(TUnitId)`](#subtreeoftunitid) | A unit and every unit below it, the unit itself first, archived ones included. |
| [`HeightOf(TUnitId)`](#heightoftunitid) | How many levels a unit and the units below it span: 1 for a unit with nothing below it. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-1) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-1) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-1) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-1) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `OrganizationAggregate()`

```csharp
protected OrganizationAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `Root`

```csharp
public TUnit Root { get; }
```

The one unit with no parent.

**Exceptions**

- `InvalidOperationException`: The organization has no root, which its invariants never let it save.

#### `Rename(string, TenancyActor<TSeatId>?)`

```csharp
public Result Rename<TSeatId>(string name, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Renames the organization. The same name again changes nothing and raises nothing.

**Parameters**

- `name`: The new name, 1 to [`MaxNameLength`](#organization-organizationaggregatettenantid-tunit-tunitid) characters.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: an organization does not know it by itself.

**Returns**: A success, or `Tenancy.Name-Invalid` for a name that is blank or too long.

#### `AddUnit(TUnitId, TUnitId, string, TenantShape, TenancyActor<TSeatId>?, Action<TUnit>?)`

```csharp
public Result<TUnit> AddUnit<TSeatId>(
    TUnitId id,
    TUnitId parentId,
    string name,
    TenantShape shape,
    TenancyActor<TSeatId>? by = null,
    Action<TUnit>? configure = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Adds a unit below an active one, in a hierarchical tenant. A field the application added to its unit class starts at its default unless `configure` sets it.

**Parameters**

- `id`: The new unit's id.
- `parentId`: The unit it hangs under.
- `name`: Its name, 1 to [`OrganizationUnitEntity.MaxNameLength`](#organizationunit-organizationunitentitytunitid) characters.
- `shape`: The tenant's shape: a flat tenant has only its root.
- `by`: Who makes the change, for the event; `null` when nobody is named.
- `configure`: Sets the application's own fields on the new unit, after every check here and before the organization takes the unit in. When it throws, the organization is as it was: no unit and no event, so a later save in the same unit of work has nothing of it to write.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: an organization does not know it by itself.

**Returns**: The new unit, an instance of the application's own class. The refusals come in this order: `Tenancy.Tenant.Flat`, `Tenancy.Unit.NotFound` for the parent, `Tenancy.Unit.NotActive` when the parent is archived, `Tenancy.Unit.Depth-Exceeded`, `Tenancy.Name-Invalid`.

**Exceptions**

- `ArgumentException`: A unit with `id` exists. Ids are made to be new, and one is given only by an import or seeding, so a clash is a mistake in that code rather than something a caller did.

#### `RenameUnit(TUnitId, string, TenancyActor<TSeatId>?)`

```csharp
public Result RenameUnit<TSeatId>(TUnitId id, string name, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Renames an active unit. The same name again changes nothing and raises nothing.

**Parameters**

- `id`: The unit.
- `name`: Its new name.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: an organization does not know it by itself.

**Returns**: A success, `Tenancy.Unit.NotFound`, `Tenancy.Unit.Archived`, or `Tenancy.Name-Invalid`.

#### `MoveUnit(TUnitId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public Result MoveUnit<TSeatId>(TUnitId id, TUnitId newParentId, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Moves a unit, and everything below it, under another active unit. What a permission held above the unit reaches changes with it, which is why the service also guards the move against concurrent grants.

**Parameters**

- `id`: The unit that moves.
- `newParentId`: The unit it hangs under from now on.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: an organization does not know it by itself.

**Returns**: A success, or in this order: `Tenancy.Unit.NotFound`, `Tenancy.Unit.Root-Immovable`, `Tenancy.Unit.Archived`, `Tenancy.Unit.NotFound` for the new parent, `Tenancy.Unit.NotActive` when it is archived, `Tenancy.Unit.Cycle` when it is the unit or below it, `Tenancy.Unit.SameParent`, `Tenancy.Unit.Depth-Exceeded`.

#### `ArchiveUnit(TUnitId, TenancyActor<TSeatId>?)`

```csharp
public Result ArchiveUnit<TSeatId>(TUnitId id, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Archives a unit that has no active unit below it. Seats placed there and rights granted there keep working. Nothing new goes to it: no unit is added below it or moved under it here, and the services place no seat and grant no role there.

**Parameters**

- `id`: The unit.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: an organization does not know it by itself.

**Returns**: A success, `Tenancy.Unit.NotFound`, `Tenancy.Unit.Root-NotArchivable`, `Tenancy.Unit.Archived`, or `Tenancy.Unit.ActiveChildren`.

#### `ReactivateUnit(TUnitId, TenancyActor<TSeatId>?)`

```csharp
public Result ReactivateUnit<TSeatId>(TUnitId id, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Reactivates an archived unit under an active parent. New units, placements and grants go to it again. The units below it stay archived.

**Parameters**

- `id`: The unit.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: an organization does not know it by itself.

**Returns**: A success, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotArchived`, or `Tenancy.Unit.NotActive` when the parent is archived, naming the parent.

#### `FindUnit(TUnitId)`

```csharp
public TUnit? FindUnit(TUnitId id)
```

The unit with this id, archived or not, or `null` when the organization has none.

#### `IsActiveUnit(TUnitId)`

```csharp
public bool IsActiveUnit(TUnitId id)
```

Whether the organization has an active unit with this id.

#### `DepthOf(TUnitId)`

```csharp
public int DepthOf(TUnitId id)
```

How deep a unit is: 1 for the root, 2 for a unit right below it.

**Exceptions**

- `ErrorException`: `Tenancy.Unit.NotFound`.

#### `AncestorsOf(TUnitId)`

```csharp
public IReadOnlyList<TUnitId> AncestorsOf(TUnitId id)
```

A unit and the units above it, the unit itself first and the root last.

**Exceptions**

- `ErrorException`: `Tenancy.Unit.NotFound`.

#### `SubtreeOf(TUnitId)`

```csharp
public IReadOnlyList<TUnitId> SubtreeOf(TUnitId id)
```

A unit and every unit below it, the unit itself first, archived ones included.

**Exceptions**

- `ErrorException`: `Tenancy.Unit.NotFound`.

#### `HeightOf(TUnitId)`

```csharp
public int HeightOf(TUnitId id)
```

How many levels a unit and the units below it span: 1 for a unit with nothing below it.

**Exceptions**

- `ErrorException`: `Tenancy.Unit.NotFound`.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `OrganizationAggregateAttribute<TTenantId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class OrganizationAggregateAttribute<TTenantId> : Attribute
```

Declares the application's organization class. The generator derives it from [`OrganizationAggregate<TTenantId, TUnit, TUnitId>`](#organization-organizationaggregatettenantid-tunit-tunitid), closed over the tenant id given here and the application's unit class and unit id, which it takes from the class declared with [`OrganizationUnitAttribute<TUnitId>`](#organizationunitattributetunitid):

```csharp
[OrganizationAggregate<TenantId>]
public sealed partial class ShopOrganization;
```

**Type parameters**

- `TTenantId`: The application's tenant id: an organization shares its tenant's id.

### OrganizationUnit (`OrganizationUnitEntity<TUnitId>`)

Declared in the application with `[OrganizationUnit<UnitId>]`.

```csharp
public abstract class OrganizationUnitEntity<TUnitId> : Entity<TUnitId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

One unit of a tenant's organization: a company, a region, a site, whatever the application's organization is made of. The application declares its own class with [`OrganizationUnitAttribute<TUnitId>`](#organizationunitattributetunitid).

A unit belongs to its organization, and nothing else changes it: every mutator here is internal, and the organization checks the tree before it calls one.

It has no kind. Nothing about access reads what kind of unit a unit is, so Tenancy keeps none: an application that tells regions from sites adds a field of its own to its class, an enum say, and sets it in the callback the services take when they make a unit (`TenantToProvision.ConfigureRoot` and the `configure` of `OrganizationService.AddUnitAsync`).

**Type parameters**

- `TUnitId`: The application's unit id.

| Member | Summary |
|---|---|
| `MaxNameLength = 200` | The longest name a unit may have. |
| [`OrganizationUnitEntity()`](#organizationunitentity) | Parameterless constructor for persistence frameworks and serializers. |
| `TUnitId? ParentId { get; }` | The unit this one hangs under, or `null` for the root. |
| `string Name { get; }` | The unit's name. |
| `UnitStatus Status { get; }` | Whether the unit is in use. |
| `bool IsRoot { get; }` | Whether this is the organization's root. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-2) | Runs the rules and `CheckInvariants()` of this entity, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-2) | Runs the rules and `CheckInvariants()` of this entity, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-2) | Runs the rules and `CheckInvariants()` of this entity and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-2) | Runs the rules and `CheckInvariants()` of this entity and of every child entity, and throws when a rule is broken. |

#### `OrganizationUnitEntity()`

```csharp
protected OrganizationUnitEntity()
```

Parameterless constructor for persistence frameworks and serializers.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this entity and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this entity and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `OrganizationUnitAttribute<TUnitId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class OrganizationUnitAttribute<TUnitId> : Attribute
```

Declares the application's organization unit class. The generator derives it from [`OrganizationUnitEntity<TUnitId>`](#organizationunit-organizationunitentitytunitid), closed over the id given here:

```csharp
[OrganizationUnit<OrganizationUnitId>]
public sealed partial class ShopUnit;
```

**Type parameters**

- `TUnitId`: The application's unit id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `UnitStatus`

```csharp
public enum UnitStatus
```

Whether a unit is in use. A unit is archived, never deleted, so what still points at it keeps a unit to point at.

| Member | Summary |
|---|---|
| `Active = 0` | In use: units can be added below it and seats placed in it. |
| `Archived = 1` | No longer in use. What already hangs at it keeps working; nothing new is added to it. |

### `OrganizationAggregate.DepthAtMostMax`

```csharp
public sealed class DepthAtMostMax : IInvariant<OrganizationAggregate<TTenantId, TUnit, TUnitId>>
```

No unit is deeper than [`OrganizationAggregate.MaxDepth`](#organization-organizationaggregatettenantid-tunit-tunitid).

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`](#checkorganizationaggregatettenantid-tunit-tunitid) | Runs the rule. |

#### `Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`

```csharp
public InvariantFailure? Check(OrganizationAggregate<TTenantId, TUnit, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `OrganizationAggregate.ExactlyOneRoot`

```csharp
public sealed class ExactlyOneRoot : IInvariant<OrganizationAggregate<TTenantId, TUnit, TUnitId>>
```

An organization has exactly one root.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`](#checkorganizationaggregatettenantid-tunit-tunitid-1) | Runs the rule. |

#### `Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`

```csharp
public InvariantFailure? Check(OrganizationAggregate<TTenantId, TUnit, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `OrganizationAggregate.NameIsValid`

```csharp
public sealed class NameIsValid : IInvariant<OrganizationAggregate<TTenantId, TUnit, TUnitId>>
```

The organization has a name of 1 to [`OrganizationAggregate.MaxNameLength`](#organization-organizationaggregatettenantid-tunit-tunitid) characters.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`](#checkorganizationaggregatettenantid-tunit-tunitid-2) | Runs the rule. |

#### `Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`

```csharp
public InvariantFailure? Check(OrganizationAggregate<TTenantId, TUnit, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `OrganizationAggregate.NoCycles`

```csharp
public sealed class NoCycles : IInvariant<OrganizationAggregate<TTenantId, TUnit, TUnitId>>
```

No unit is above itself.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`](#checkorganizationaggregatettenantid-tunit-tunitid-3) | Runs the rule. |

#### `Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`

```csharp
public InvariantFailure? Check(OrganizationAggregate<TTenantId, TUnit, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `OrganizationAggregate.ParentsAreKnown`

```csharp
public sealed class ParentsAreKnown : IInvariant<OrganizationAggregate<TTenantId, TUnit, TUnitId>>
```

Every unit's parent is a unit of the organization.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`](#checkorganizationaggregatettenantid-tunit-tunitid-4) | Runs the rule. |

#### `Check(OrganizationAggregate<TTenantId, TUnit, TUnitId>)`

```csharp
public InvariantFailure? Check(OrganizationAggregate<TTenantId, TUnit, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `OrganizationUnitEntity.NameIsValid`

```csharp
public sealed class NameIsValid : IInvariant<OrganizationUnitEntity<TUnitId>>
```

A unit has a name of 1 to [`OrganizationUnitEntity.MaxNameLength`](#organizationunit-organizationunitentitytunitid) characters.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(OrganizationUnitEntity<TUnitId>)`](#checkorganizationunitentitytunitid) | Runs the rule. |

#### `Check(OrganizationUnitEntity<TUnitId>)`

```csharp
public InvariantFailure? Check(OrganizationUnitEntity<TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `OrganizationRenamed<TTenantId, TSeatId>`

```csharp
public sealed record OrganizationRenamed<TTenantId, TSeatId> : DomainEvent, ITenantEvent<TTenantId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The organization's name changed.

| Member | Summary |
|---|---|
| [`OrganizationRenamed(TTenantId, TenancyActor<TSeatId>?)`](#organizationrenamedttenantid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant whose organization it is. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationRenamed(TTenantId, TenancyActor<TSeatId>?)`

```csharp
public OrganizationRenamed(TTenantId TenantId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant whose organization it is.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `OrganizationUnitAdded<TTenantId, TUnitId, TSeatId>`

```csharp
public sealed record OrganizationUnitAdded<TTenantId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A unit was added: the root when the organization was made, or a unit below an existing one.

| Member | Summary |
|---|---|
| [`OrganizationUnitAdded(TTenantId, TUnitId, TUnitId?, TenancyActor<TSeatId>?)`](#organizationunitaddedttenantid-tunitid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TUnitId UnitId { get; init; }` | The unit added. |
| `TUnitId? ParentId { get; init; }` | The unit it was added below, or `null` for the root. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationUnitAdded(TTenantId, TUnitId, TUnitId?, TenancyActor<TSeatId>?)`

```csharp
public OrganizationUnitAdded(
    TTenantId TenantId,
    TUnitId UnitId,
    TUnitId? ParentId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `UnitId`: The unit added.
- `ParentId`: The unit it was added below, or `null` for the root.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `OrganizationUnitArchived<TTenantId, TUnitId, TSeatId>`

```csharp
public sealed record OrganizationUnitArchived<TTenantId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A unit was archived.

| Member | Summary |
|---|---|
| [`OrganizationUnitArchived(TTenantId, TUnitId, TenancyActor<TSeatId>?)`](#organizationunitarchivedttenantid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TUnitId UnitId { get; init; }` | The unit archived. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationUnitArchived(TTenantId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public OrganizationUnitArchived(TTenantId TenantId, TUnitId UnitId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `UnitId`: The unit archived.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `OrganizationUnitMoved<TTenantId, TUnitId, TSeatId>`

```csharp
public sealed record OrganizationUnitMoved<TTenantId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A unit, and everything below it, moved under another parent.

| Member | Summary |
|---|---|
| [`OrganizationUnitMoved(TTenantId, TUnitId, TUnitId, TUnitId, TenancyActor<TSeatId>?)`](#organizationunitmovedttenantid-tunitid-tunitid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TUnitId UnitId { get; init; }` | The unit that moved, with everything below it. |
| `TUnitId FromParentId { get; init; }` | The parent it hung under before. |
| `TUnitId ToParentId { get; init; }` | The parent it hangs under now. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationUnitMoved(TTenantId, TUnitId, TUnitId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public OrganizationUnitMoved(
    TTenantId TenantId,
    TUnitId UnitId,
    TUnitId FromParentId,
    TUnitId ToParentId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `UnitId`: The unit that moved, with everything below it.
- `FromParentId`: The parent it hung under before.
- `ToParentId`: The parent it hangs under now.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `OrganizationUnitReactivated<TTenantId, TUnitId, TSeatId>`

```csharp
public sealed record OrganizationUnitReactivated<TTenantId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An archived unit was reactivated. New units, placements and grants go to it again.

| Member | Summary |
|---|---|
| [`OrganizationUnitReactivated(TTenantId, TUnitId, TenancyActor<TSeatId>?)`](#organizationunitreactivatedttenantid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TUnitId UnitId { get; init; }` | The unit reactivated. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationUnitReactivated(TTenantId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public OrganizationUnitReactivated(TTenantId TenantId, TUnitId UnitId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `UnitId`: The unit reactivated.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `OrganizationUnitRenamed<TTenantId, TUnitId, TSeatId>`

```csharp
public sealed record OrganizationUnitRenamed<TTenantId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A unit's name changed.

| Member | Summary |
|---|---|
| [`OrganizationUnitRenamed(TTenantId, TUnitId, TenancyActor<TSeatId>?)`](#organizationunitrenamedttenantid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TUnitId UnitId { get; init; }` | The unit renamed. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationUnitRenamed(TTenantId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public OrganizationUnitRenamed(TTenantId TenantId, TUnitId UnitId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `UnitId`: The unit renamed.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

## Seat

Namespace `DTS.Tenancy`.

### Seat (`SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>`)

Declared in the application with `[SeatAggregate<SeatId>]`.

```csharp
public abstract class SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> : AggregateRoot<TSeatId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A person's seat in one tenant: the verified identity it belongs to, the units it is placed in, and the roles it holds at each. The application declares its own class with [`SeatAggregateAttribute<TSeatId>`](#seataggregateattributetseatid).

The identity is the subject of a verified token, set when the seat is made and never changed. A seat is never linked to a person by an e-mail address, and none is kept here; an application that wants contact details adds them to its own class.

Nor does a seat have a name. No rule of Tenancy reads one, so what a person is shown by is the application's to say: a name per tenant on its own seat class, set in the callback of `SeatService.AddAsync`; the person's own name, from the identity provider; or a profile of its own, found by [`Identity`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid). The `SeatService`'s reads return the application's own seat, whole, and the application selects what a screen shows of it.

A seat has a kind, one of the catalogue's, set when it is made and never changed. A seat of a kind outside the organization is placed in no unit, so it holds no organization role either.

Placements and grants are the seat's own: it checks every change to them, and hands them out as read-only views. What a role grants is not the seat's to know; the service reads the role and passes its [`RoleFacts`](#rolefacts) in.

Every method that changes the seat takes who makes the change, `by`, and puts it on the event it raises; the services pass the actor of their caller. It is a record of the change and decides nothing: the rules about a seat acting on itself read the seat a placement or a grant keeps, `placedBy` and `grantedBy`.

**Type parameters**

- `TSeatId`: The application's seat id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| `MaxReasonLength = 500` | The longest reason a grant may give. |
| [`SeatAggregate()`](#seataggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `TTenantId TenantId { get; }` | The tenant the seat is in. |
| `Guid? Identity { get; }` | The verified identity the seat belongs to: the subject of its token. `null` while the seat is [`SeatStatus.Invited`](#seatstatus); set when the invitation is accepted, and never changed after that. |
| `SeatStatus Status { get; }` | Whether the seat's grants count. |
| `DateTimeOffset? DeactivatedAt { get; }` | The time of the deactivation. The value is `null` for a seat with another status, and for a seat that was deactivated before the application had this column. An invitation gives a person the deactivated seat back only when the invitation was issued after this time. |
| `string Kind { get; }` | The kind of seat, one of the catalogue's [`TenancyCatalogue.SeatKinds`](catalogue.md#tenancycatalogue), as its name. Set when the seat is made and never changed: a person who changes kind gets a new account, and so a new seat. |
| `bool InOrganization { get; }` | Whether the seat's kind is inside the organization, as the catalogue said when the seat was made. Set with [`Kind`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid) and never changed. A seat outside the organization has no placement, and so no organization role. |
| `string? Licence { get; }` | The name of the seat's licence, one of the catalogue's [`TenancyCatalogue.SeatLicences`](catalogue.md#tenancycatalogue) for its kind. `null` means the default licence of the kind. [`TenancyCatalogue.LicenceOf`](catalogue.md#licenceofstring-string) returns the licence that applies. |
| `IReadOnlyList<Placement<TSeatId, TUnitId, TRoleId>> Placements { get; }` | The units the seat is placed in, with the roles it holds at each. A read-only view. |
| [`Admit(Guid, TenancyActor<TSeatId>?)`](#admitguid-tenancyactortseatid) | Gives an invited seat the identity that accepted its invitation and makes it active, with the placements and grants the invitation gave it. |
| [`Suspend(TenancyActor<TSeatId>?)`](#suspendtenancyactortseatid) | Stops an active seat for now. |
| [`Reactivate(TenancyActor<TSeatId>?)`](#reactivatetenancyactortseatid-1) | Makes a suspended or deactivated seat active again. |
| [`Deactivate(DateTimeOffset, TenancyActor<TSeatId>?)`](#deactivatedatetimeoffset-tenancyactortseatid) | Stops an active, suspended or invited seat. |
| [`ChangeLicence(string, TenancyCatalogue, TenancyActor<TSeatId>?)`](#changelicencestring-tenancycatalogue-tenancyactortseatid) | Gives the seat another licence. |
| [`ForgetIdentity()`](#forgetidentity) | Removes [`Identity`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid) from a deactivated seat, for a request to erase the data of the person. |
| [`Place(TUnitId, bool, DateTimeOffset, TSeatId?, TenancyActor<TSeatId>?)`](#placetunitid-bool-datetimeoffset-tseatid-tenancyactortseatid) | Places the seat in a unit. |
| [`Withdraw(TUnitId, TenancyActor<TSeatId>?)`](#withdrawtunitid-tenancyactortseatid) | Withdraws the seat from a unit: every role it holds there is revoked first, each with its own event, and then the placement goes. |
| [`MakePrimary(TUnitId, TenancyActor<TSeatId>?)`](#makeprimarytunitid-tenancyactortseatid) | Makes the placement in `unit` the seat's primary one. |
| [`Grant(TUnitId, TRoleId, RoleFacts, GrantPeriod, TSeatId?, string?, TenancyActor<TSeatId>?)`](#granttunitid-troleid-rolefacts-grantperiod-tseatid-string-tenancyactortseatid) | Grants the seat a role at a unit where it is placed. |
| [`Revoke(TUnitId, TRoleId, TenancyActor<TSeatId>?)`](#revoketunitid-troleid-tenancyactortseatid) | Revokes a role the seat holds at a unit. |
| [`ChangeGrantEnd(TUnitId, TRoleId, DateTimeOffset?, string?, TenancyActor<TSeatId>?)`](#changegrantendtunitid-troleid-datetimeoffset-string-tenancyactortseatid) | Changes the end of a role the seat holds at a unit, and its reason. |
| [`IsAdministratorAt(TUnitId, Func<TRoleId, RoleFacts?>, DateTimeOffset)`](#isadministratorattunitid-functroleid-rolefacts-datetimeoffset) | Whether this seat, as it is in memory, is an administrator of its tenant: it is active, placed at the root, and holds there, with no end date and applying now, an active role that grants [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions). |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-3) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-3) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-3) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-3) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `SeatAggregate()`

```csharp
protected SeatAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `Admit(Guid, TenancyActor<TSeatId>?)`

```csharp
public Result Admit(Guid identity, TenancyActor<TSeatId>? by = null)
```

Gives an invited seat the identity that accepted its invitation and makes it active, with the placements and grants the invitation gave it. Raises [`SeatAdded<TTenantId, TSeatId>`](#seataddedttenantid-tseatid), as a seat added directly does.

**Parameters**

- `identity`: The verified identity that accepted.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, `Tenancy.Seat.Identity-Required` for an empty identity, or `Tenancy.Seat.State` when the seat is not invited.

#### `Suspend(TenancyActor<TSeatId>?)`

```csharp
public Result Suspend(TenancyActor<TSeatId>? by = null)
```

Stops an active seat for now. Its placements and grants stay, and give it nothing while it is suspended.

**Parameters**

- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, or `Tenancy.Seat.State` when the seat is not active.

#### `Reactivate(TenancyActor<TSeatId>?)`

```csharp
public Result Reactivate(TenancyActor<TSeatId>? by = null)
```

Makes a suspended or deactivated seat active again. A suspended seat keeps its placements and grants. A deactivated seat loses its placements and grants. For a deactivated seat, `Reactivate` first withdraws the seat from every unit, as [`Withdraw`](#withdrawtunitid-tenancyactortseatid) does. The withdrawal raises `OrganizationRoleRevoked` for each grant and `SeatWithdrawn` for each placement.

**Parameters**

- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, `Tenancy.Seat.State` when the seat is active or invited, or `Tenancy.Seat.Identity-Required` for the seat of an invitation that nobody accepted.

#### `Deactivate(DateTimeOffset, TenancyActor<TSeatId>?)`

```csharp
public Result Deactivate(DateTimeOffset at, TenancyActor<TSeatId>? by = null)
```

Stops an active, suspended or invited seat. The placements and grants of the seat stay, and the grants give a deactivated seat no permissions. [`Reactivate`](#reactivatetenancyactortseatid-1) removes the placements and grants.

**Parameters**

- `at`: The time of the deactivation, for [`DeactivatedAt`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid).
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, or `Tenancy.Seat.State` when the seat is already deactivated.

#### `ChangeLicence(string, TenancyCatalogue, TenancyActor<TSeatId>?)`

```csharp
public Result ChangeLicence(
    string licence,
    TenancyCatalogue catalogue,
    TenancyActor<TSeatId>? by = null)
```

Gives the seat another licence. The roles, grants and memberships of the seat stay as they are. A call with the licence that the seat already stores changes nothing and raises no event.

**Parameters**

- `licence`: The name of the licence.
- `catalogue`: The licences there are for each kind of seat.
- `by`: The actor of the change, for the event. The value is `null` when the caller names no actor.

**Returns**: A success, or `Tenancy.Seat.Licence-Unknown` when the catalogue has no such licence for the seat's kind.

#### `ForgetIdentity()`

```csharp
public Result ForgetIdentity()
```

Removes [`Identity`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid) from a deactivated seat, for a request to erase the data of the person. The seat stays, because other rows hold its id. A person who accepts a new invitation gets a new seat. Nobody can reactivate the erased seat. The method raises no event.

**Returns**: A success, or `Tenancy.Seat.State` when the seat is not deactivated.

#### `Place(TUnitId, bool, DateTimeOffset, TSeatId?, TenancyActor<TSeatId>?)`

```csharp
public Result<Placement<TSeatId, TUnitId, TRoleId>> Place(
    TUnitId unit,
    bool primary,
    DateTimeOffset at,
    TSeatId? placedBy,
    TenancyActor<TSeatId>? by = null)
```

Places the seat in a unit. Whether the unit is an active unit of the organization is the service's to check: the organization is another aggregate.

**Parameters**

- `unit`: The unit.
- `primary`: Whether this becomes the seat's primary placement.
- `at`: When.
- `placedBy`: The seat placing it, or `null` for system work with no seat acting.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: The placement, `Tenancy.Seat.OutsideOrganization` for a seat of a kind outside the organization, `Tenancy.Seat.State` when the seat is neither active nor invited, `Tenancy.Placement.SelfAssignment` when it would place itself, `Tenancy.Placement.Duplicate`, or `Tenancy.Placement.SecondPrimary`.

#### `Withdraw(TUnitId, TenancyActor<TSeatId>?)`

```csharp
public Result Withdraw(TUnitId unit, TenancyActor<TSeatId>? by = null)
```

Withdraws the seat from a unit: every role it holds there is revoked first, each with its own event, and then the placement goes.

**Parameters**

- `unit`: The unit of the placement.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, or `Tenancy.Placement.NotFound`.

#### `MakePrimary(TUnitId, TenancyActor<TSeatId>?)`

```csharp
public Result MakePrimary(TUnitId unit, TenancyActor<TSeatId>? by = null)
```

Makes the placement in `unit` the seat's primary one. Already primary changes nothing and raises nothing.

**Parameters**

- `unit`: The unit of the placement.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, or `Tenancy.Placement.NotFound`.

#### `Grant(TUnitId, TRoleId, RoleFacts, GrantPeriod, TSeatId?, string?, TenancyActor<TSeatId>?)`

```csharp
public Result Grant(
    TUnitId unit,
    TRoleId role,
    RoleFacts facts,
    GrantPeriod period,
    TSeatId? grantedBy,
    string? reason,
    TenancyActor<TSeatId>? by = null)
```

Grants the seat a role at a unit where it is placed. Whether the granting seat may give the role (its permissions that manage access, held there long enough, and never a role that manages access to itself) is the manager's to check, because it needs the catalogue and another seat's rights. A host that calls [`Grant`](#granttunitid-troleid-rolefacts-grantperiod-tseatid-string-tenancyactortseatid) directly gets neither. A seat may be recorded as its own granter.

**Parameters**

- `unit`: The unit of one of the seat's placements.
- `role`: The role.
- `facts`: What the service read about the role.
- `period`: When the grant applies.
- `grantedBy`: The seat granting it, or `null` for system work with no seat acting.
- `reason`: Why, at most [`MaxReasonLength`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid) characters, or `null`.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, `Tenancy.Seat.State` when the seat is neither active nor invited, `Tenancy.Placement.NotFound`, `Tenancy.Role.NotActive`, `Tenancy.Grant.Duplicate`, or `Tenancy.Name-Invalid` for a reason that is too long.

#### `Revoke(TUnitId, TRoleId, TenancyActor<TSeatId>?)`

```csharp
public Result Revoke(TUnitId unit, TRoleId role, TenancyActor<TSeatId>? by = null)
```

Revokes a role the seat holds at a unit.

**Parameters**

- `unit`: The unit of the placement.
- `role`: The role.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, or `Tenancy.Grant.NotFound` when the seat does not hold the role there.

#### `ChangeGrantEnd(TUnitId, TRoleId, DateTimeOffset?, string?, TenancyActor<TSeatId>?)`

```csharp
public Result ChangeGrantEnd(
    TUnitId unit,
    TRoleId role,
    DateTimeOffset? until,
    string? reason,
    TenancyActor<TSeatId>? by = null)
```

Changes the end of a role the seat holds at a unit, and its reason. The grant keeps its start and the seat that gave it. Whether the changing seat may give the grant a later end, or take part of it away with an earlier one, is the service's to check, as for [`Grant`](#granttunitid-troleid-rolefacts-grantperiod-tseatid-string-tenancyactortseatid) and [`Revoke`](#revoketunitid-troleid-tenancyactortseatid). The same end and reason change nothing and raise nothing.

**Parameters**

- `unit`: The unit of the placement.
- `role`: The role.
- `until`: The new end, or `null` for no end. It comes after the grant's start.
- `reason`: Why, at most [`MaxReasonLength`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid) characters; `null` keeps the grant's reason.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, `Tenancy.Grant.NotFound` when the seat does not hold the role there, `Tenancy.Grant.Period-Invalid` for an end at or before the start, or `Tenancy.Name-Invalid` for a reason that is too long.

#### `IsAdministratorAt(TUnitId, Func<TRoleId, RoleFacts?>, DateTimeOffset)`

```csharp
public bool IsAdministratorAt(TUnitId root, Func<TRoleId, RoleFacts?> roles, DateTimeOffset now)
```

Whether this seat, as it is in memory, is an administrator of its tenant: it is active, placed at the root, and holds there, with no end date and applying now, an active role that grants [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions). A grant with an end date does not count: counting it would let the tenant lose its last administrator on a date nobody picked for that.

**Parameters**

- `root`: The organization's root.
- `roles`: What is known about each role the seat holds, or `null` for a role that is not found.
- `now`: The moment to ask about.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `SeatAggregateAttribute<TSeatId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SeatAggregateAttribute<TSeatId> : Attribute
```

Declares the application's seat class. The generator derives it from [`SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>`](#seat-seataggregatetseatid-ttenantid-tunitid-troleid), closed over the seat id given here and the tenant, unit and role ids of the classes declared with the other templates:

```csharp
[SeatAggregate<SeatId>]
public sealed partial class ShopSeat;
```

**Type parameters**

- `TSeatId`: The application's seat id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `Placement<TSeatId, TUnitId, TRoleId>`

```csharp
public sealed class Placement<TSeatId, TUnitId, TRoleId> : IEntity
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Where a seat belongs: one unit, with the roles granted to the seat at that unit. Within its seat it is known by that unit, because a seat has at most one placement per unit, and at most one of them is primary.

A placement says where a seat belongs. What the seat may do there comes from the roles granted with it.

An entity with no id of its own. Its seat and its unit identify it. Only the seat changes it, and the application does not extend it.

**Type parameters**

- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| `TUnitId UnitId { get; }` | The unit the seat is placed in. |
| `bool IsPrimary { get; }` | Whether this is the seat's primary placement. |
| `DateTimeOffset PlacedAt { get; }` | When the seat was placed. |
| `TSeatId? PlacedBy { get; }` | The seat that placed it, or `null` when system work did with no seat acting. |
| `IReadOnlyList<RoleGrant<TSeatId, TRoleId>> Grants { get; }` | The roles the seat holds at this unit. A read-only view: only the seat changes them. |

### `RoleGrant<TSeatId, TRoleId>`

```csharp
public sealed class RoleGrant<TSeatId, TRoleId> : IEntity
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A role a seat holds at the unit of one of its placements, for a period. It is known by its role within its placement: a placement holds a role at most once.

An entity with no id of its own. Its seat, its unit and its role identify it. Only the seat changes it, and the application does not extend it.

**Type parameters**

- `TSeatId`: The application's seat id.
- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| `TRoleId RoleId { get; }` | The role granted. |
| `DateTimeOffset StartsAt { get; }` | The first moment the grant applies. |
| `DateTimeOffset? EndsAt { get; }` | The first moment it no longer applies, or `null` when it has no end. |
| `TSeatId? GrantedBy { get; }` | The seat that made the grant, or `null` when system work made it with no seat acting. |
| `string? Reason { get; }` | Why it was granted, at most 500 characters, or `null`. |
| [`AppliesAt(DateTimeOffset)`](#appliesatdatetimeoffset) | Whether the grant applies at `moment`: it has started, and has not ended. |

#### `AppliesAt(DateTimeOffset)`

```csharp
public bool AppliesAt(DateTimeOffset moment)
```

Whether the grant applies at `moment`: it has started, and has not ended.

**Parameters**

- `moment`: The moment to ask about, usually now.

### `SeatStatus`

```csharp
public enum SeatStatus
```

Whether a seat's grants count. Only the grants of an active seat give permissions. A suspended seat can be reactivated with its grants, and a deactivated seat without them. An invited seat waits for the person who accepts its invitation.

| Member | Summary |
|---|---|
| `Active = 0` | In use. The grants of an active seat give the seat permissions. |
| `Suspended = 1` | Stopped for now. Its placements and grants stay, and give it nothing until it is reactivated. |
| `Deactivated = 2` | Stopped, for example because the person left. Reactivating a deactivated seat removes the seat's placements and grants and makes the seat active. The seat of an invitation that nobody accepted has no identity and cannot be reactivated. |
| `Invited = 3` | Made by an invitation and not accepted yet. It has no identity, and its placements and grants give nobody anything. Accepting the invitation makes it active. Cancelling the invitation deactivates it. When the invitation runs out, the seat stays invited until somebody cancels the invitation. |

### `SeatAggregate.AtMostOnePrimary`

```csharp
public sealed class AtMostOnePrimary : IInvariant<SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>>
```

A seat has at most one primary placement.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`](#checkseataggregatetseatid-ttenantid-tunitid-troleid) | Runs the rule. |

#### `Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`

```csharp
public InvariantFailure? Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `SeatAggregate.GrantPeriodsInOrder`

```csharp
public sealed class GrantPeriodsInOrder : IInvariant<SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>>
```

Every grant with an end has it later than its start.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`](#checkseataggregatetseatid-ttenantid-tunitid-troleid-1) | Runs the rule. |

#### `Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`

```csharp
public InvariantFailure? Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `SeatAggregate.IdentityIsSet`

```csharp
public sealed class IdentityIsSet : IInvariant<SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>>
```

An invited seat has no identity yet. An active or suspended seat belongs to a verified identity. A deactivated seat may have none: a cancelled invitation deactivates its seat before anybody accepted it.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`](#checkseataggregatetseatid-ttenantid-tunitid-troleid-2) | Runs the rule. |

#### `Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`

```csharp
public InvariantFailure? Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `SeatAggregate.OneGrantPerRolePerPlacement`

```csharp
public sealed class OneGrantPerRolePerPlacement : IInvariant<SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>>
```

A placement holds a role at most once.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`](#checkseataggregatetseatid-ttenantid-tunitid-troleid-3) | Runs the rule. |

#### `Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`

```csharp
public InvariantFailure? Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `SeatAggregate.OnePlacementPerUnit`

```csharp
public sealed class OnePlacementPerUnit : IInvariant<SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>>
```

A seat is placed in a unit at most once.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`](#checkseataggregatetseatid-ttenantid-tunitid-troleid-4) | Runs the rule. |

#### `Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`

```csharp
public InvariantFailure? Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `SeatAggregate.OutsideSeatHasNoPlacement`

```csharp
public sealed class OutsideSeatHasNoPlacement : IInvariant<SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>>
```

A seat of a kind outside the organization has no placement.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`](#checkseataggregatetseatid-ttenantid-tunitid-troleid-5) | Runs the rule. |

#### `Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>)`

```csharp
public InvariantFailure? Check(SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `ISeatEvent<TTenantId, TSeatId>`

```csharp
public interface ISeatEvent<TTenantId, TSeatId> : IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A domain event about one seat. Every event of the seat aggregate implements `ISeatEvent`, for example [`SeatAdded<TTenantId, TSeatId>`](#seataddedttenantid-tseatid) and [`SeatSuspended<TTenantId, TSeatId>`](#seatsuspendedttenantid-tseatid). A seat event of the application can implement `ISeatEvent` as well.

**Type parameters**

- `TTenantId`: The id of the application's tenant.
- `TSeatId`: The id of the application's seat.

**Remarks**

Use `ISeatEvent` as the shared type of an `IOutboundIntegrationEvent<TDomainEvent, TShared, TContract>` of DTS.DDD.EntityFramework, so one `CreateAsync` creates one contract for several seat events:

```csharp
internal sealed class PublishSeatChanged
    : IOutboundIntegrationEvent<SeatSuspended<TenantId, SeatId>, ISeatEvent<TenantId, SeatId>, SeatChangedV1>,
      IOutboundIntegrationEvent<SeatReactivated<TenantId, SeatId>, ISeatEvent<TenantId, SeatId>, SeatChangedV1>
{
    public ValueTask<SeatChangedV1?> CreateAsync(ISeatEvent<TenantId, SeatId> changed, CancellationToken cancellationToken)
        => new(new SeatChangedV1(changed.TenantId, changed.SeatId));
}
```

Only `SeatSuspended` and `SeatReactivated` become `SeatChangedV1`. `AddTenancyDomainEvents` calls `DoNotPublishUnlessMapped` for every event of Tenancy, so the outbox sends a seat event to a sink only when an outbound class or a `PublishAs` call maps that event.

| Member | Summary |
|---|---|
| `TTenantId TenantId { get; }` | The tenant of the seat. |
| `TSeatId SeatId { get; }` | The seat. |

### `OrganizationRoleGrantEndChanged<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
public sealed record OrganizationRoleGrantEndChanged<TTenantId, TSeatId, TUnitId, TRoleId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

The end or the reason of a seat's grant of a role at a unit changed.

| Member | Summary |
|---|---|
| [`OrganizationRoleGrantEndChanged(TTenantId, TSeatId, TUnitId, TRoleId, DateTimeOffset?, DateTimeOffset?, TenancyActor<TSeatId>?)`](#organizationrolegrantendchangedttenantid-tseatid-tunitid-troleid-datetimeoffset-datetimeoffset-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat that holds the role. |
| `TUnitId UnitId { get; init; }` | The unit it holds the role at. |
| `TRoleId RoleId { get; init; }` | The role. |
| `DateTimeOffset? EndedAt { get; init; }` | The end the grant had before, or `null` when it had no end. |
| `DateTimeOffset? EndsAt { get; init; }` | The end the grant has now, or `null` when it has no end. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change. |

#### `OrganizationRoleGrantEndChanged(TTenantId, TSeatId, TUnitId, TRoleId, DateTimeOffset?, DateTimeOffset?, TenancyActor<TSeatId>?)`

```csharp
public OrganizationRoleGrantEndChanged(
    TTenantId TenantId,
    TSeatId SeatId,
    TUnitId UnitId,
    TRoleId RoleId,
    DateTimeOffset? EndedAt,
    DateTimeOffset? EndsAt,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat that holds the role.
- `UnitId`: The unit it holds the role at.
- `RoleId`: The role.
- `EndedAt`: The end the grant had before, or `null` when it had no end.
- `EndsAt`: The end the grant has now, or `null` when it has no end.
- `By`: Who made the change.

### `OrganizationRoleGranted<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
public sealed record OrganizationRoleGranted<TTenantId, TSeatId, TUnitId, TRoleId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A seat was granted a role at a unit where it is placed, for a period.

| Member | Summary |
|---|---|
| [`OrganizationRoleGranted(TTenantId, TSeatId, TUnitId, TRoleId, DateTimeOffset, DateTimeOffset?, TSeatId?, TenancyActor<TSeatId>?)`](#organizationrolegrantedttenantid-tseatid-tunitid-troleid-datetimeoffset-datetimeoffset-tseatid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat that holds the role from now on. |
| `TUnitId UnitId { get; init; }` | The unit it holds the role at. |
| `TRoleId RoleId { get; init; }` | The role. |
| `DateTimeOffset StartsAt { get; init; }` | The first moment the grant applies. |
| `DateTimeOffset? EndsAt { get; init; }` | The first moment it no longer applies, or `null` when it has no end. |
| `TSeatId? GrantedBy { get; init; }` | The seat the grant keeps as its granter, or `null` when system work made it with no seat acting. `By` says who acted in full: for system work done for a seat this is that seat, and `By` is the system. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change. |

#### `OrganizationRoleGranted(TTenantId, TSeatId, TUnitId, TRoleId, DateTimeOffset, DateTimeOffset?, TSeatId?, TenancyActor<TSeatId>?)`

```csharp
public OrganizationRoleGranted(
    TTenantId TenantId,
    TSeatId SeatId,
    TUnitId UnitId,
    TRoleId RoleId,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    TSeatId? GrantedBy,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat that holds the role from now on.
- `UnitId`: The unit it holds the role at.
- `RoleId`: The role.
- `StartsAt`: The first moment the grant applies.
- `EndsAt`: The first moment it no longer applies, or `null` when it has no end.
- `GrantedBy`: The seat the grant keeps as its granter, or `null` when system work made it with no seat acting. `By` says who acted in full: for system work done for a seat this is that seat, and `By` is the system.
- `By`: Who made the change.

### `OrganizationRoleRevoked<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
public sealed record OrganizationRoleRevoked<TTenantId, TSeatId, TUnitId, TRoleId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A role a seat held at a unit was revoked, on its own or because the placement was withdrawn.

| Member | Summary |
|---|---|
| [`OrganizationRoleRevoked(TTenantId, TSeatId, TUnitId, TRoleId, TenancyActor<TSeatId>?)`](#organizationrolerevokedttenantid-tseatid-tunitid-troleid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat that held the role. |
| `TUnitId UnitId { get; init; }` | The unit it held the role at. |
| `TRoleId RoleId { get; init; }` | The role revoked. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `OrganizationRoleRevoked(TTenantId, TSeatId, TUnitId, TRoleId, TenancyActor<TSeatId>?)`

```csharp
public OrganizationRoleRevoked(
    TTenantId TenantId,
    TSeatId SeatId,
    TUnitId UnitId,
    TRoleId RoleId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat that held the role.
- `UnitId`: The unit it held the role at.
- `RoleId`: The role revoked.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `PrimaryPlacementChanged<TTenantId, TSeatId, TUnitId>`

```csharp
public sealed record PrimaryPlacementChanged<TTenantId, TSeatId, TUnitId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A seat's primary placement is now the one in this unit.

| Member | Summary |
|---|---|
| [`PrimaryPlacementChanged(TTenantId, TSeatId, TUnitId, TenancyActor<TSeatId>?)`](#primaryplacementchangedttenantid-tseatid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat. |
| `TUnitId UnitId { get; init; }` | The unit of its primary placement from now on. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `PrimaryPlacementChanged(TTenantId, TSeatId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public PrimaryPlacementChanged(
    TTenantId TenantId,
    TSeatId SeatId,
    TUnitId UnitId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat.
- `UnitId`: The unit of its primary placement from now on.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatAdded<TTenantId, TSeatId>`

```csharp
public sealed record SeatAdded<TTenantId, TSeatId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A seat was added to a tenant.

| Member | Summary |
|---|---|
| [`SeatAdded(TTenantId, TSeatId, Guid, string, TenancyActor<TSeatId>?)`](#seataddedttenantid-tseatid-guid-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the seat was added to. |
| `TSeatId SeatId { get; init; }` | The seat added. |
| `Guid Identity { get; init; }` | The verified identity the seat belongs to: the subject of its token, such as the Supabase user id. One person has one identity across all tenants, so a module can key its own data on it. |
| `string Kind { get; init; }` | The seat's kind, as it stores it: one of the catalogue's kinds, which the seat keeps. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)); for a seat an invitation made, the system, for the seat that issued the invitation, as on `InvitationAccepted`. `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatAdded(TTenantId, TSeatId, Guid, string, TenancyActor<TSeatId>?)`

```csharp
public SeatAdded(
    TTenantId TenantId,
    TSeatId SeatId,
    Guid Identity,
    string Kind,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the seat was added to.
- `SeatId`: The seat added.
- `Identity`: The verified identity the seat belongs to: the subject of its token, such as the Supabase user id. One person has one identity across all tenants, so a module can key its own data on it.
- `Kind`: The seat's kind, as it stores it: one of the catalogue's kinds, which the seat keeps.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)); for a seat an invitation made, the system, for the seat that issued the invitation, as on `InvitationAccepted`. `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatDeactivated<TTenantId, TSeatId>`

```csharp
public sealed record SeatDeactivated<TTenantId, TSeatId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A seat was deactivated.

| Member | Summary |
|---|---|
| [`SeatDeactivated(TTenantId, TSeatId, TenancyActor<TSeatId>?)`](#seatdeactivatedttenantid-tseatid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat deactivated. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatDeactivated(TTenantId, TSeatId, TenancyActor<TSeatId>?)`

```csharp
public SeatDeactivated(TTenantId TenantId, TSeatId SeatId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat deactivated.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatInvited<TTenantId, TSeatId>`

```csharp
public sealed record SeatInvited<TTenantId, TSeatId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An invitation made a seat for the person who will accept it. The seat has no identity yet, and holds no rights. Accepting the invitation raises [`SeatAdded<TTenantId, TSeatId>`](#seataddedttenantid-tseatid) for the same seat.

| Member | Summary |
|---|---|
| [`SeatInvited(TTenantId, TSeatId, string, TenancyActor<TSeatId>?)`](#seatinvitedttenantid-tseatid-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The invited seat. |
| `string Kind { get; init; }` | The seat's kind, as it stores it: one of the catalogue's kinds, which the seat keeps. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatInvited(TTenantId, TSeatId, string, TenancyActor<TSeatId>?)`

```csharp
public SeatInvited(TTenantId TenantId, TSeatId SeatId, string Kind, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The invited seat.
- `Kind`: The seat's kind, as it stores it: one of the catalogue's kinds, which the seat keeps.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatLicenceChanged<TTenantId, TSeatId>`

```csharp
public sealed record SeatLicenceChanged<TTenantId, TSeatId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The licence of a seat was changed.

| Member | Summary |
|---|---|
| [`SeatLicenceChanged(TTenantId, TSeatId, string?, string, TenancyActor<TSeatId>?)`](#seatlicencechangedttenantid-tseatid-string-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat. |
| `string? From { get; init; }` | The name of the licence before the change, or `null` when the seat stored none and had the default licence. |
| `string To { get; init; }` | The name of the licence after the change. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor of the system work that changed the licence ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): the system, an operator, a token or an integration. The value is `null` only when code changed the seat outside the services of the package and gave no actor. |

#### `SeatLicenceChanged(TTenantId, TSeatId, string?, string, TenancyActor<TSeatId>?)`

```csharp
public SeatLicenceChanged(
    TTenantId TenantId,
    TSeatId SeatId,
    string? From,
    string To,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat.
- `From`: The name of the licence before the change, or `null` when the seat stored none and had the default licence.
- `To`: The name of the licence after the change.
- `By`: The actor of the system work that changed the licence ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): the system, an operator, a token or an integration. The value is `null` only when code changed the seat outside the services of the package and gave no actor.

### `SeatPlaced<TTenantId, TSeatId, TUnitId>`

```csharp
public sealed record SeatPlaced<TTenantId, TSeatId, TUnitId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A seat was placed in a unit.

| Member | Summary |
|---|---|
| [`SeatPlaced(TTenantId, TSeatId, TUnitId, bool, TenancyActor<TSeatId>?)`](#seatplacedttenantid-tseatid-tunitid-bool-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat placed. |
| `TUnitId UnitId { get; init; }` | The unit it was placed in. |
| `bool IsPrimary { get; init; }` | Whether the placement is the seat's primary one from now on. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)); for a seat an invitation made, the system, for the seat that issued the invitation, as on `InvitationAccepted`. `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatPlaced(TTenantId, TSeatId, TUnitId, bool, TenancyActor<TSeatId>?)`

```csharp
public SeatPlaced(
    TTenantId TenantId,
    TSeatId SeatId,
    TUnitId UnitId,
    bool IsPrimary,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat placed.
- `UnitId`: The unit it was placed in.
- `IsPrimary`: Whether the placement is the seat's primary one from now on.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)); for a seat an invitation made, the system, for the seat that issued the invitation, as on `InvitationAccepted`. `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatReactivated<TTenantId, TSeatId>`

```csharp
public sealed record SeatReactivated<TTenantId, TSeatId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A suspended or deactivated seat became active again. For a deactivated seat, `OrganizationRoleRevoked` and `SeatWithdrawn` come first, for each grant and placement it still had.

| Member | Summary |
|---|---|
| [`SeatReactivated(TTenantId, TSeatId, TenancyActor<TSeatId>?)`](#seatreactivatedttenantid-tseatid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat reactivated. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatReactivated(TTenantId, TSeatId, TenancyActor<TSeatId>?)`

```csharp
public SeatReactivated(TTenantId TenantId, TSeatId SeatId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat reactivated.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatSuspended<TTenantId, TSeatId>`

```csharp
public sealed record SeatSuspended<TTenantId, TSeatId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A seat was suspended.

| Member | Summary |
|---|---|
| [`SeatSuspended(TTenantId, TSeatId, TenancyActor<TSeatId>?)`](#seatsuspendedttenantid-tseatid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat suspended. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatSuspended(TTenantId, TSeatId, TenancyActor<TSeatId>?)`

```csharp
public SeatSuspended(TTenantId TenantId, TSeatId SeatId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat suspended.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `SeatWithdrawn<TTenantId, TSeatId, TUnitId>`

```csharp
public sealed record SeatWithdrawn<TTenantId, TSeatId, TUnitId> : DomainEvent, ISeatEvent<TTenantId, TSeatId>, IDomainEvent, INotification, IMessage
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A seat's placement in a unit was withdrawn, after every role it held there was revoked.

| Member | Summary |
|---|---|
| [`SeatWithdrawn(TTenantId, TSeatId, TUnitId, TenancyActor<TSeatId>?)`](#seatwithdrawnttenantid-tseatid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TSeatId SeatId { get; init; }` | The seat. |
| `TUnitId UnitId { get; init; }` | The unit its placement was withdrawn from. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `SeatWithdrawn(TTenantId, TSeatId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public SeatWithdrawn(TTenantId TenantId, TSeatId SeatId, TUnitId UnitId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `SeatId`: The seat.
- `UnitId`: The unit its placement was withdrawn from.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

## Role

Namespace `DTS.Tenancy`.

### Role (`RoleAggregate<TRoleId, TTenantId>`)

Declared in the application with `[RoleAggregate<RoleId>]`.

```csharp
public abstract class RoleAggregate<TRoleId, TTenantId> : AggregateRoot<TRoleId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

A tenant's role: a name, and the permissions it grants wherever it is granted. The application declares its own class with [`RoleAggregateAttribute<TRoleId>`](#roleaggregateattributetroleid).

Its permissions come from the catalogue only, with the permissions they imply added, and are kept distinct and sorted. A permission the catalogue later retires, or no longer knows at all, may stay on the role; it grants nothing, and is only refused when someone adds it anew. A role made from a starter role remembers which one in [`FromStarterRole`](#role-roleaggregatetroleid-ttenantid), and only when it is made.

A role made from a starter role follows it ([`FollowStarterRole<TSeatId>`](#followstarterroletenancycatalogue-tenancyactortseatid)): it remembers what the starter role gave it ([`PermissionsFromStarterRole`](#role-roleaggregatetroleid-ttenantid)), so a permission the starter role gains later is added to it, a permission the starter role loses is taken out, and what the tenant changed itself stays as the tenant left it. The application runs that for every tenant with `services.SyncStarterRoles()`; nothing else changes a role behind the tenant's back.

Whoever holds [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) may put any permission into any role. The administrators have this permission, and an administrator can already give themselves any permission. A permission added to a role reaches every seat that holds the role, also a seat that gave itself the role. Only an administrator may add or remove a permission that manages access, or archive a role that holds one.

Every method that changes the role takes who makes the change, `by`, and puts it on the event it raises. The services pass the actor of their caller. A role is declared without the seat class and does not know the seat id's type, so the methods take it: it follows from a caller's actor (`role.Archive(caller.Actor)`), and code that names nobody, an import or a test, names the type instead (`role.Archive<SeatId>()`).

**Type parameters**

- `TRoleId`: The application's role id.
- `TTenantId`: The application's tenant id.

| Member | Summary |
|---|---|
| `MaxNameLength = 120` | The longest name a role may have. |
| `MaxDescriptionLength = 1000` | The longest description a role may have. |
| [`RoleAggregate()`](#roleaggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `TTenantId TenantId { get; }` | The tenant the role belongs to. |
| `string Name { get; }` | The role's name, unique in its tenant. |
| `RoleKey Key { get; }` | The role's key, such as `site-lead`: unique in its tenant, the same in every environment, and fixed when the role is made. Configuration that moves between environments refers to a role by its key, because the id exists in one database only. A rename leaves the key as it is. |
| `RoleAudience Audience { get; }` | What the role is meant for: a unit, or one resource such as a workshop. The audience is fixed when the role is made. |
| `IReadOnlyList<string>? Kinds { get; }` | The kinds of seat outside the organization that the role is for, such as `stakeholder`, in ordinal order. `null` for a role with [`RoleAudience.Outside`](#roleaudience) that is for every kind outside the organization, and for a role with another audience. The kinds do not change once they are set. A role that is made from a starter role and has no kinds gets the kinds of the starter role from [`FollowStarterRole<TSeatId>`](#followstarterroletenancycatalogue-tenancyactortseatid). |
| `Guid? ResourceId { get; }` | The id of the one resource that the role is for, such as a workshop, or `null` for a role that a member of every resource can hold. `RoleService.CreateForResourceAsync` sets the id. [`OpenToEveryResource<TSeatId>`](#opentoeveryresourcetenancyactortseatid) clears the id. The role cannot get a `ResourceId` again. Only a role with [`RoleAudience.Resource`](#roleaudience) has this id. |
| `string Description { get; }` | What the role is for. |
| `string? FromStarterRole { get; }` | The key of the starter role the role was copied from, or `null` for a role made by hand. Set when it is made. |
| `RoleStatus Status { get; }` | Whether the role is in use. An archived role grants nothing. |
| `IReadOnlyList<string> Permissions { get; }` | The permissions the role grants: expanded, distinct and in ordinal order. |
| `IReadOnlyList<string>? PermissionsFromStarterRole { get; }` | The permissions its starter role gave the role, as the starter role held them when the role was made from it or last followed it: what the next [`FollowStarterRole<TSeatId>`](#followstarterroletenancycatalogue-tenancyactortseatid) compares the starter role with, to tell a permission the starter role gained or lost from one the tenant added or took out itself. Expanded, distinct and in ordinal order: the starter role's permissions, whatever permissions the role was made with. `null` for a role made by hand, and for one made before roles remembered it or from a starter role the catalogue did not have then, which follows its starter role as if the starter role had given it nothing yet. |
| `RoleFacts Facts { get; }` | This role's status and permissions as a snapshot, for a seat's rules. |
| [`Rename(string, TenancyActor<TSeatId>?)`](#renamestring-tenancyactortseatid-1) | Renames the role and raises [`RoleRenamed<TTenantId, TRoleId, TSeatId>`](#rolerenamedttenantid-troleid-tseatid). |
| [`SetDescription(string, TenancyActor<TSeatId>?)`](#setdescriptionstring-tenancyactortseatid) | Sets the description of the role and raises [`RoleDescriptionChanged<TTenantId, TRoleId, TSeatId>`](#roledescriptionchangedttenantid-troleid-tseatid). |
| [`OpenToEveryResource(TenancyActor<TSeatId>?)`](#opentoeveryresourcetenancyactortseatid) | Opens a role for one resource to every resource. |
| [`SetPermissions(IReadOnlyCollection<string>, TenancyCatalogue, TenancyActor<TSeatId>?)`](#setpermissionsireadonlycollectionstring-tenancycatalogue-tenancyactortseatid) | Sets the permissions the role grants. |
| [`FollowStarterRole(TenancyCatalogue, TenancyActor<TSeatId>?)`](#followstarterroletenancycatalogue-tenancyactortseatid) | Follows the starter role the role was made from, as `catalogue` builds it now. |
| [`Archive(TenancyActor<TSeatId>?)`](#archivetenancyactortseatid) | Archives the role. |
| [`Reactivate(TenancyActor<TSeatId>?)`](#reactivatetenancyactortseatid-2) | Reactivates an archived role. |
| [`Holds(string)`](#holdsstring) | Whether the role holds `permission`, live or not. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-4) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-4) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-4) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-4) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `RoleAggregate()`

```csharp
protected RoleAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `Rename(string, TenancyActor<TSeatId>?)`

```csharp
public Result Rename<TSeatId>(string name, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Renames the role and raises [`RoleRenamed<TTenantId, TRoleId, TSeatId>`](#rolerenamedttenantid-troleid-tseatid). The same name changes nothing and raises nothing.

**Parameters**

- `name`: The new name of the role.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a role does not know it by itself.

**Returns**: A success, `Tenancy.Role.Archived`, or `Tenancy.Name-Invalid`.

#### `SetDescription(string, TenancyActor<TSeatId>?)`

```csharp
public Result SetDescription<TSeatId>(string description, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Sets the description of the role and raises [`RoleDescriptionChanged<TTenantId, TRoleId, TSeatId>`](#roledescriptionchangedttenantid-troleid-tseatid). The same description changes nothing and raises nothing.

**Parameters**

- `description`: What the role is for. An empty string clears the description.
- `by`: The actor that the event names. The value is `null` when the caller names no actor.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over.

**Returns**: A success, `Tenancy.Role.Archived`, or `Tenancy.Name-Invalid` for a description that is too long.

#### `OpenToEveryResource(TenancyActor<TSeatId>?)`

```csharp
public Result OpenToEveryResource<TSeatId>(TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Opens a role for one resource to every resource. The method clears [`ResourceId`](#role-roleaggregatetroleid-ttenantid) and raises [`RoleOpenedToEveryResource<TTenantId, TRoleId, TSeatId>`](#roleopenedtoeveryresourcettenantid-troleid-tseatid). A role cannot go back to one resource, because members of other resources can hold the role by then. A role without a [`ResourceId`](#role-roleaggregatetroleid-ttenantid) does not change.

**Parameters**

- `by`: The actor that the event names. The value is `null` when the caller names no actor.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over.

**Returns**: A success, or `Tenancy.Role.Archived`.

#### `SetPermissions(IReadOnlyCollection<string>, TenancyCatalogue, TenancyActor<TSeatId>?)`

```csharp
public Result SetPermissions<TSeatId>(
    IReadOnlyCollection<string> permissions,
    TenancyCatalogue catalogue,
    TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Sets the permissions the role grants. A permission the role already holds that the catalogue has since retired, or no longer knows, may stay as it is; every other permission must be a live permission of the catalogue, and the permissions it implies are added. The same set again changes nothing and raises nothing. A change raises [`RolePermissionsChanged<TTenantId, TRoleId, TSeatId>`](#rolepermissionschangedttenantid-troleid-tseatid) with the permissions that came in and the permissions that went out, the implied ones included.

**Parameters**

- `permissions`: Every permission the role grants from now on.
- `catalogue`: The catalogue the permissions come from.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a role does not know it by itself.

**Returns**: A success, `Tenancy.Role.Archived`, `Tenancy.Role.Permission-Unknown` for a permission that is new to the role and not live, or `Tenancy.Role.Permission-NotForResource` for a permission that a role with the audience [`RoleAudience.Resource`](#roleaudience) does not hold.

#### `FollowStarterRole(TenancyCatalogue, TenancyActor<TSeatId>?)`

```csharp
public Result<bool> FollowStarterRole<TSeatId>(
    TenancyCatalogue catalogue,
    TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Follows the starter role the role was made from, as `catalogue` builds it now. What the starter role gave the role the last time ([`PermissionsFromStarterRole`](#role-roleaggregatetroleid-ttenantid)) is compared with what the starter role holds now: a permission the starter role gained is added to the role, and a permission it lost is taken out. What the tenant changed itself stays: a permission it took out of the role stays out while the starter role still holds it, and a permission it added stays while the starter role never held it. The starter role's permissions are remembered for the next time.

Four things the comparison cannot tell apart are settled this way. A permission the tenant added by hand that the starter role gains later is the starter role's from then on, and goes when the starter role loses it. A permission the tenant took out that the starter role loses, and gains again later, comes back as a permission the starter role gained: once the starter role lost it, the record no longer holds it, and the event names it, among the permissions that manage access when it manages access. A permission that is not live, retired or no longer known, is never taken out: it grants nothing, and retiring a permission changes no role. And a role that has no record yet, made before roles remembered their starter role's permissions, follows as if the starter role had given it nothing: it gets every permission the starter role holds that it lacks, and loses none. A live permission the role keeps brings the permissions it implies, as everywhere a role's permissions are set.

A permission that manages access follows the same rule, whoever runs this: only the application's code puts a permission in a starter role. The event says which of the permissions that came in or went out manage access, so whoever is told about the change, the tenant's administrators say, can see it.

**Parameters**

- `catalogue`: The catalogue the starter role is read from, as the application runs with it now.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a role does not know it by itself.

**Returns**: Whether the role changed. A change of its permissions raises [`RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`](#rolefolloweditsstarterrolettenantid-troleid-tseatid). A change of only [`PermissionsFromStarterRole`](#role-roleaggregatetroleid-ttenantid), of only [`Kinds`](#role-roleaggregatetroleid-ttenantid), or of only the order of its permissions, raises nothing. The method returns `false` for a role made by hand, for a role whose starter role the catalogue no longer has or now declares with another [`Audience`](#role-roleaggregatetroleid-ttenantid), for a role with [`Kinds`](#role-roleaggregatetroleid-ttenantid) whose starter role has other kinds, and for a role that already follows its starter role.

**Remarks**

`Tenancy.Role.Archived` is the refusal for an archived role, which follows nothing. A role without [`Kinds`](#role-roleaggregatetroleid-ttenantid) gets the kinds of its starter role. Roles made before DTS Pro 0.77.0 have no kinds.

#### `Archive(TenancyActor<TSeatId>?)`

```csharp
public Result Archive<TSeatId>(TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Archives the role. It stays, granted wherever it was, and grants nothing from now on.

**Parameters**

- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a role does not know it by itself.

**Returns**: A success, or `Tenancy.Role.Archived` when it already is.

#### `Reactivate(TenancyActor<TSeatId>?)`

```csharp
public Result Reactivate<TSeatId>(TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Reactivates an archived role. It grants its permissions again at every grant of the role, and its permissions are those it held when it was archived.

**Parameters**

- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over: a role does not know it by itself.

**Returns**: A success, or `Tenancy.Role.NotArchived` when the role is active.

#### `Holds(string)`

```csharp
public bool Holds(string permission)
```

Whether the role holds `permission`, live or not. Whether it grants it is another question: see [`Status`](#role-roleaggregatetroleid-ttenantid) and the catalogue.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `RoleAggregateAttribute<TRoleId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RoleAggregateAttribute<TRoleId> : Attribute
```

Declares the application's role class. The generator derives it from [`RoleAggregate<TRoleId, TTenantId>`](#role-roleaggregatetroleid-ttenantid), closed over the role id given here and the tenant id of the class declared with [`TenantAggregateAttribute<TTenantId>`](#tenantaggregateattributettenantid):

```csharp
[RoleAggregate<RoleId>]
public sealed partial class ShopRole;
```

**Type parameters**

- `TRoleId`: The application's role id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `RoleDraft`

```csharp
public sealed record RoleDraft
```

What a new role is made from.

| Member | Summary |
|---|---|
| [`RoleDraft(string, string, IReadOnlyCollection<string>, string?, RoleKey?, RoleAudience, Guid?, IReadOnlyCollection<string>?)`](#roledraftstring-string-ireadonlycollectionstring-string-rolekey-roleaudience-guid-ireadonlycollectionstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Name { get; init; }` | The role's name, 1 to 120 characters, unique in its tenant. |
| `string Description { get; init; }` | What the role is for, at most 1000 characters. |
| `IReadOnlyCollection<string> Permissions { get; init; }` | The permissions it grants; the permissions they imply are added. |
| `string? FromStarterRole { get; init; }` | The key of the starter role it was copied from, or `null` for a role made by hand. |
| `RoleKey? Key { get; init; }` | The role's key, unique in its tenant ([`RoleKey`](#rolekey)). `null` gives the key from `FromStarterRole`, or else from `Name`, with [`RoleKey.FromText`](#fromtextstring). The services make the key unique before they make the role. |
| `Guid? ResourceId { get; init; }` | The id of the one resource that the role is for, such as a workshop, or `null` for a role that a member of every resource can hold. Only a role with [`RoleAudience.Resource`](#roleaudience) has this id. |
| `IReadOnlyCollection<string>? Kinds { get; init; }` | The kinds of seat outside the organization that the role is for. A role with kinds has the audience [`RoleAudience.Outside`](#roleaudience). `null` with that audience means every kind outside the organization. |
| `RoleAudience Audience { get; init; }` | What the role is meant for ([`RoleAudience`](#roleaudience)). The audience never changes after the role is made. A role with [`Kinds`](#roledraft) has the audience [`RoleAudience.Outside`](#roleaudience). |

#### `RoleDraft(string, string, IReadOnlyCollection<string>, string?, RoleKey?, RoleAudience, Guid?, IReadOnlyCollection<string>?)`

```csharp
public RoleDraft(
    string Name,
    string Description,
    IReadOnlyCollection<string> Permissions,
    string? FromStarterRole = null,
    RoleKey? Key = null,
    RoleAudience Audience = RoleAudience.Organization,
    Guid? ResourceId = null,
    IReadOnlyCollection<string>? Kinds = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Name`: The role's name, 1 to 120 characters, unique in its tenant.
- `Description`: What the role is for, at most 1000 characters.
- `Permissions`: The permissions it grants; the permissions they imply are added.
- `FromStarterRole`: The key of the starter role it was copied from, or `null` for a role made by hand.
- `Key`: The role's key, unique in its tenant ([`RoleKey`](#rolekey)). `null` gives the key from `FromStarterRole`, or else from `Name`, with [`RoleKey.FromText`](#fromtextstring). The services make the key unique before they make the role.
- `Audience`: What the role is meant for ([`RoleAudience`](#roleaudience)). The audience never changes after the role is made.
- `ResourceId`: The id of the one resource that the role is for, such as a workshop, or `null` for a role that a member of every resource can hold. Only a role with [`RoleAudience.Resource`](#roleaudience) has this id.
- `Kinds`: The kinds of seat outside the organization that the role is for. A role with kinds has the audience [`RoleAudience.Outside`](#roleaudience). `null` with that audience means every kind outside the organization.

### `RoleFacts`

```csharp
public sealed record RoleFacts
```

The two things about a role that the seat's rules depend on: whether the role is active, and its permissions. Seats and roles are separate aggregates; the service reads the role and passes this snapshot to the seat.

| Member | Summary |
|---|---|
| [`RoleFacts(bool, IReadOnlyCollection<string>)`](#rolefactsbool-ireadonlycollectionstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `bool IsActive { get; init; }` | Whether the role is active; an archived role grants nothing. |
| `IReadOnlyCollection<string> Permissions { get; init; }` | The role's permissions, expanded. |

#### `RoleFacts(bool, IReadOnlyCollection<string>)`

```csharp
public RoleFacts(bool IsActive, IReadOnlyCollection<string> Permissions)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `IsActive`: Whether the role is active; an archived role grants nothing.
- `Permissions`: The role's permissions, expanded.

### `RoleKey`

```csharp
public record RoleKey : SingleValueObject<string>, IValidatable<ValidRoleKey>, IValueObject, ISingleValue<RoleKey, string>
```

The key of a role, such as `site-lead`: 1 to 64 lowercase letters `a` to `z`, digits and single hyphens, with no hyphen at the start or the end. A key is unique in its tenant and the same in every environment, so configuration that moves between environments refers to a role by its key.

[`Create`](#createstring) trims and lowercases what it is given, so `" Site-Lead "` and `site-lead` are the same key. [`FromText`](#fromtextstring) turns a name into a key. The generator adds `ValidRoleKey`, the twin that is valid by construction.

| Member | Summary |
|---|---|
| `MaxLength = 64` | The longest key. |
| `Pattern = "^[a-z0-9]+(-[a-z0-9]+)*$"` | What a key looks like: runs of lowercase letters and digits, joined by single hyphens. |
| `Fallback = "role"` | The key that [`FromText`](#fromtextstring) gives for text without a letter or a digit. |
| `MaxDerivedLength = 60` | The longest key that [`FromText`](#fromtextstring) gives. The 4 characters left leave room for a suffix such as `-12`, which the services add when the key is taken. |
| [`RoleKey(string)`](#rolekeystring) | *No documentation.* |
| [`RoleKey()`](#rolekey-1) | *No documentation.* |
| `bool IsWellFormed { get; }` | Whether the key follows [`Pattern`](#rolekey) and is at most [`MaxLength`](#rolekey) characters. |
| [`Create(string)`](#createstring) | A key from what a person typed: trimmed and lowercased, and not yet checked. |
| [`FromText(string?)`](#fromtextstring) | The key for a name or a starter role key: accents removed, lowercase, every run of other characters one hyphen, at most 60 characters. |
| [`Validate(ValidationErrorBuilder)`](#validatevalidationerrorbuilder) | Adds a failure for each rule that the value breaks. |
| [`ToValid()`](#tovalid) | The always-valid twin. |
| [`implicit operator string(RoleKey)`](#implicit-operator-stringrolekey) | The value. |
| [`implicit operator RoleKey(string)`](#implicit-operator-rolekeystring) | A value object of the value. |

#### `RoleKey(string)`

```csharp
protected RoleKey(string value)
```

*No documentation.*

#### `RoleKey()`

```csharp
protected RoleKey()
```

*No documentation.*

#### `Create(string)`

```csharp
public static RoleKey Create(string value)
```

A key from what a person typed: trimmed and lowercased, and not yet checked.

**Parameters**

- `value`: The key as given.

#### `FromText(string?)`

```csharp
public static RoleKey FromText(string? text)
```

The key for a name or a starter role key: accents removed, lowercase, every run of other characters one hyphen, at most 60 characters. `Chef de chantier` gives `chef-de-chantier`, `Café` gives `cafe`. Text without a letter or a digit gives [`Fallback`](#rolekey). The SQL that fills the key of a role stored before roles had keys follows the same steps.

**Parameters**

- `text`: The name or the starter role key.

#### `Validate(ValidationErrorBuilder)`

```csharp
protected override void Validate(ValidationErrorBuilder errors)
```

Adds a failure for each rule that the value breaks. Override this method in place of `ValueObject.Validate` when a caller needs the reason of a refusal.

Both overloads run. The value is valid when `ValueObject.Validate` returns `true` and this method adds no failure. Most value objects override only one of the two. In a project that references `DTS.DDD.FluentValidation`, the generator writes this method. Then override neither overload and write rules instead.

**Parameters**

- `errors`: Collects this run's failures.

#### `ToValid()`

```csharp
public ValidRoleKey ToValid()
```

The always-valid twin. Throws when the value is invalid. TryToValid() returns the failures instead.

#### `implicit operator string(RoleKey)`

```csharp
public static implicit operator string(RoleKey value)
```

The value. Set DDD\_ImplicitConversions to false for no conversions.

#### `implicit operator RoleKey(string)`

```csharp
public static implicit operator RoleKey(string value)
```

A value object of the value. The conversion does not validate the value. ToValid() validates it. Set DDD\_ImplicitConversions to false for no conversions.

### `ValidRoleKey`

```csharp
public record ValidRoleKey : RoleKey, IAlwaysValid, ISingleValue<ValidRoleKey, string>
```

*No documentation.*

| Member | Summary |
|---|---|
| [`ValidRoleKey(RoleKey)`](#validrolekeyrolekey) | *No documentation.* |
| [`ValidRoleKey(string)`](#validrolekeystring) | *No documentation.* |
| [`implicit operator ValidRoleKey(string)`](#implicit-operator-validrolekeystring) | Validates the value. |

#### `ValidRoleKey(RoleKey)`

```csharp
public ValidRoleKey(RoleKey value)
```

*No documentation.*

#### `ValidRoleKey(string)`

```csharp
public ValidRoleKey(string value)
```

*No documentation.*

#### `implicit operator ValidRoleKey(string)`

```csharp
public static implicit operator ValidRoleKey(string value)
```

Validates the value. Throws InvalidValueObjectException when the value is invalid. Set DDD\_ImplicitConversions to false for no conversions.

### `RoleAudience`

```csharp
public enum RoleAudience
```

What a role is meant for. The audience is fixed when the role is made. `TenancyCatalogue.ExpandFor` refuses a permission that the audience does not allow. An application lists the roles of one audience with `RoleService.ListAsync(audience, cancellationToken)`.

`SeatService.GrantAsync` does not check the audience of a role. The method accepts a role of every audience at a unit. `SeatService.GrantAsync` refuses a role for one resource (`Role.ResourceId`) with `Tenancy.Role.ForOneResource`. An application that refuses a grant of a role for a resource checks `Role.Audience` in its handler.

| Member | Summary |
|---|---|
| `Organization = 0` | A role that is given at a unit, such as an area manager. The role may hold every permission of the catalogue. |
| `Resource = 1` | A role that is given on one resource, such as the lead of a workshop. The role holds no permission of Tenancy and no permission that is asked for the whole tenant ([`Permission.TenantWide`](catalogue.md#permission)), because neither acts on a resource. |
| `Outside = 2` | A role that is given on one resource to a seat outside the organization, such as a visitor of a workshop. The role holds no permission of Tenancy and none that is asked for the whole tenant, as a role with [`Resource`](#roleaudience). The role can name the kinds of seat that it is for (`Role.Kinds`), such as `stakeholder`. Without kinds the role is for every kind outside the organization. In Membership, the member service refuses the role for a member of another kind. |

### `RoleStatus`

```csharp
public enum RoleStatus
```

Whether a role is in use. An archived role grants nothing, wherever it is still granted, and is not granted again.

| Member | Summary |
|---|---|
| `Active = 0` | In use. |
| `Archived = 1` | No longer in use. It stays, so the grants that name it still name something. |

### `RoleAggregate.NameIsValid`

```csharp
public sealed class NameIsValid : IInvariant<RoleAggregate<TRoleId, TTenantId>>
```

A role has a name of 1 to [`RoleAggregate.MaxNameLength`](#role-roleaggregatetroleid-ttenantid) characters and a description of at most [`RoleAggregate.MaxDescriptionLength`](#role-roleaggregatetroleid-ttenantid).

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(RoleAggregate<TRoleId, TTenantId>)`](#checkroleaggregatetroleid-ttenantid) | Runs the rule. |

#### `Check(RoleAggregate<TRoleId, TTenantId>)`

```csharp
public InvariantFailure? Check(RoleAggregate<TRoleId, TTenantId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `RoleAggregate.PermissionsNormalized`

```csharp
public sealed class PermissionsNormalized : IInvariant<RoleAggregate<TRoleId, TTenantId>>
```

A role's permissions are distinct, not blank, and in ordinal order.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(RoleAggregate<TRoleId, TTenantId>)`](#checkroleaggregatetroleid-ttenantid-1) | Runs the rule. |

#### `Check(RoleAggregate<TRoleId, TTenantId>)`

```csharp
public InvariantFailure? Check(RoleAggregate<TRoleId, TTenantId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `RoleArchived<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleArchived<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A role was archived, and grants nothing from now on.

| Member | Summary |
|---|---|
| [`RoleArchived(TTenantId, TRoleId, TenancyActor<TSeatId>?)`](#rolearchivedttenantid-troleid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role archived. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `RoleArchived(TTenantId, TRoleId, TenancyActor<TSeatId>?)`

```csharp
public RoleArchived(TTenantId TenantId, TRoleId RoleId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role archived.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `RoleCreated<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleCreated<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A role was created, by hand or copied from a starter role.

| Member | Summary |
|---|---|
| [`RoleCreated(TTenantId, TRoleId, string?, TenancyActor<TSeatId>?)`](#rolecreatedttenantid-troleid-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role created. |
| `string? FromStarterRole { get; init; }` | The permission of the catalogue's starter role it was copied from, or `null` for a role made by hand. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `RoleCreated(TTenantId, TRoleId, string?, TenancyActor<TSeatId>?)`

```csharp
public RoleCreated(
    TTenantId TenantId,
    TRoleId RoleId,
    string? FromStarterRole,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role created.
- `FromStarterRole`: The permission of the catalogue's starter role it was copied from, or `null` for a role made by hand.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `RoleDescriptionChanged<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleDescriptionChanged<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A role's description changed.

| Member | Summary |
|---|---|
| [`RoleDescriptionChanged(TTenantId, TRoleId, TenancyActor<TSeatId>?)`](#roledescriptionchangedttenantid-troleid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role with the new description. |
| `TenancyActor<TSeatId>? By { get; init; }` | The [`TenancyActor<TSeatId>`](access.md#tenancyactortseatid) of the caller that made the change. The caller is a seat, an operator, system work or a token. The value is `null` when code outside the package's services changed the aggregate and passed no actor. |

#### `RoleDescriptionChanged(TTenantId, TRoleId, TenancyActor<TSeatId>?)`

```csharp
public RoleDescriptionChanged(TTenantId TenantId, TRoleId RoleId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role with the new description.
- `By`: The [`TenancyActor<TSeatId>`](access.md#tenancyactortseatid) of the caller that made the change. The caller is a seat, an operator, system work or a token. The value is `null` when code outside the package's services changed the aggregate and passed no actor.

### `RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A role made from a starter role followed it, because the starter role changed since the role was made or last followed it: every seat that holds the role gained `Added` and lost `Removed`, wherever it holds the role. The application's code changed the starter role, so the tenant did not choose this: it is what a host tells the tenant's administrators about. The package sends no message itself.

| Member | Summary |
|---|---|
| [`RoleFollowedItsStarterRole(TTenantId, TRoleId, string, IReadOnlyList<string>, IReadOnlyList<string>, IReadOnlyList<string>, TenancyActor<TSeatId>?)`](#rolefolloweditsstarterrolettenantid-troleid-string-ireadonlyliststring-ireadonlyliststring-ireadonlyliststring-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role. |
| `string StarterRole { get; init; }` | The key of the starter role the role was made from, and followed. |
| `IReadOnlyList<string> Added { get; init; }` | The permissions the role grants from now on and did not before, the permissions they imply included, in ordinal order. |
| `IReadOnlyList<string> Removed { get; init; }` | The permissions the role granted before and no longer does, in ordinal order. |
| `IReadOnlyList<string> ManagingAccess { get; init; }` | The permissions of `Added` and `Removed` that manage access, as the catalogue marked them at the time, in ordinal order: empty when the change gives and takes no power over other people's access. A seat's own change of such a permission is an administrator's alone; this one the application made. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: system work, the application's own, unless it was begun for an operator. |

#### `RoleFollowedItsStarterRole(TTenantId, TRoleId, string, IReadOnlyList<string>, IReadOnlyList<string>, IReadOnlyList<string>, TenancyActor<TSeatId>?)`

```csharp
public RoleFollowedItsStarterRole(
    TTenantId TenantId,
    TRoleId RoleId,
    string StarterRole,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed,
    IReadOnlyList<string> ManagingAccess,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role.
- `StarterRole`: The key of the starter role the role was made from, and followed.
- `Added`: The permissions the role grants from now on and did not before, the permissions they imply included, in ordinal order.
- `Removed`: The permissions the role granted before and no longer does, in ordinal order.
- `ManagingAccess`: The permissions of `Added` and `Removed` that manage access, as the catalogue marked them at the time, in ordinal order: empty when the change gives and takes no power over other people's access. A seat's own change of such a permission is an administrator's alone; this one the application made.
- `By`: Who made the change: system work, the application's own, unless it was begun for an operator.

### `RoleOpenedToEveryResource<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleOpenedToEveryResource<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A role for one resource, such as a workshop, can now be given on every resource.

| Member | Summary |
|---|---|
| [`RoleOpenedToEveryResource(TTenantId, TRoleId, Guid, TenancyActor<TSeatId>?)`](#roleopenedtoeveryresourcettenantid-troleid-guid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role. |
| `Guid ResourceId { get; init; }` | The id of the resource that the role was for until this change. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor of the caller whose command raised the event ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). For system work, an operator, a token or an integration, the value is the actor that the work was begun for. The value is `null` only when code changed the role outside the services of the package and gave no actor. |

#### `RoleOpenedToEveryResource(TTenantId, TRoleId, Guid, TenancyActor<TSeatId>?)`

```csharp
public RoleOpenedToEveryResource(
    TTenantId TenantId,
    TRoleId RoleId,
    Guid ResourceId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role.
- `ResourceId`: The id of the resource that the role was for until this change.
- `By`: The actor of the caller whose command raised the event ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). For system work, an operator, a token or an integration, the value is the actor that the work was begun for. The value is `null` only when code changed the role outside the services of the package and gave no actor.

### `RolePermissionsChanged<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RolePermissionsChanged<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The permissions a role grants changed: every seat that holds the role gained `Added` and lost `Removed`, wherever it holds the role.

| Member | Summary |
|---|---|
| [`RolePermissionsChanged(TTenantId, TRoleId, IReadOnlyList<string>, IReadOnlyList<string>, TenancyActor<TSeatId>?)`](#rolepermissionschangedttenantid-troleid-ireadonlyliststring-ireadonlyliststring-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role. |
| `IReadOnlyList<string> Added { get; init; }` | The permissions the role grants from now on and did not before, the permissions they imply included, in ordinal order. |
| `IReadOnlyList<string> Removed { get; init; }` | The permissions the role granted before and no longer does, in ordinal order. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change. |

#### `RolePermissionsChanged(TTenantId, TRoleId, IReadOnlyList<string>, IReadOnlyList<string>, TenancyActor<TSeatId>?)`

```csharp
public RolePermissionsChanged(
    TTenantId TenantId,
    TRoleId RoleId,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role.
- `Added`: The permissions the role grants from now on and did not before, the permissions they imply included, in ordinal order.
- `Removed`: The permissions the role granted before and no longer does, in ordinal order.
- `By`: Who made the change.

### `RoleReactivated<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleReactivated<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An archived role was reactivated. It grants its permissions again wherever it is granted.

| Member | Summary |
|---|---|
| [`RoleReactivated(TTenantId, TRoleId, TenancyActor<TSeatId>?)`](#rolereactivatedttenantid-troleid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The role reactivated. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `RoleReactivated(TTenantId, TRoleId, TenancyActor<TSeatId>?)`

```csharp
public RoleReactivated(TTenantId TenantId, TRoleId RoleId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The role reactivated.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `RoleRenamed<TTenantId, TRoleId, TSeatId>`

```csharp
public sealed record RoleRenamed<TTenantId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A role's name changed.

| Member | Summary |
|---|---|
| [`RoleRenamed(TTenantId, TRoleId, TenancyActor<TSeatId>?)`](#rolerenamedttenantid-troleid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the role belongs to. |
| `TRoleId RoleId { get; init; }` | The renamed role. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `RoleRenamed(TTenantId, TRoleId, TenancyActor<TSeatId>?)`

```csharp
public RoleRenamed(TTenantId TenantId, TRoleId RoleId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the role belongs to.
- `RoleId`: The renamed role.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

## Invitation

Namespace `DTS.Tenancy`.

### Invitation (`InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>`)

Declared in the application with `[InvitationAggregate<InvitationId>]`.

```csharp
public abstract class InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId> : AggregateRoot<TInvitationId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An invitation into a tenant: an offer, to whoever holds its token, of a seat placed in one unit with one or more roles there. The application declares its own class with [`InvitationAggregateAttribute<TInvitationId>`](#invitationaggregateattributetinvitationid).

Issuing the invitation also makes its seat, [`SeatId`](#seatid), with the status [`SeatStatus.Invited`](#seatstatus) and no identity. The service places that seat and grants it the offered roles in the same save. A seat that is invited gets no permissions. Accepting the invitation sets the verified identity of the person who accepts on the seat and makes the seat active. Cancelling or declining the invitation deactivates the seat.

It is for an address, the one it is sent to, and that is all the address is: where to send it, and what the people who manage seats recognize it by. It never finds a person. What accepts an invitation is its token and a verified identity; an application that knows the verified address of that identity may pass it along, and an invitation sent elsewhere is then refused. The address is forgotten once the invitation is accepted, cancelled or declined.

It suggests no name for the seat: a seat has none in Tenancy. What the seat is shown by is the application's, set in the callback of `InvitationService.AcceptAsync`.

The token is not here, and neither is its digest: the repositories keep the digest apart from the invitation, so reading invitations never reads it.

It names the kind of seat it makes. A seat of a kind inside the organization is placed at [`UnitId`](#invitation-invitationaggregatetinvitationid-ttenantid-tunitid-troleid-tseatid) and holds one or more roles there. A seat of a kind outside the organization has no placement and no role, and [`UnitId`](#invitation-invitationaggregatetinvitationid-ttenantid-tunitid-troleid-tseatid) is the unit the invitation was issued at. What such a seat is for is the application's, on its own invitation class.

The tenant, the kind, the unit, the seat, the end of the invitation and its issuer do not change after it was issued. The roles and their end are grants on the seat, and change as any grant does.

**Type parameters**

- `TInvitationId`: The application's invitation id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| `MaxAddressLength = 254` | The longest address an invitation may be for: the longest an e-mail address may be. |
| [`InvitationAggregate()`](#invitationaggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `TTenantId TenantId { get; }` | The tenant the invitation is into. |
| `string? Address { get; }` | The address the invitation is for, as it was given, while the invitation is open; `null` once it was accepted, cancelled or declined. Not marked `[PersonalData]`, because whoever may read invitations needs it. |
| `string Kind { get; }` | The kind of the seat the invitation makes, one of the catalogue's kinds, as a seat stores it. |
| `bool InOrganization { get; }` | Whether [`Kind`](#invitation-invitationaggregatetinvitationid-ttenantid-tunitid-troleid-tseatid) is inside the organization, as the catalogue said when the invitation was issued: whether it offers a placement and a role. |
| `TUnitId UnitId { get; }` | For a kind inside the organization, the unit the seat is placed in, as its primary placement. For a kind outside it, the unit the invitation was issued at, where the issuer held [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions); the seat is placed nowhere. |
| [`SeatId`](#seatid) | The seat that the invitation made. |
| `InvitationState State { get; }` | Whether it is open, accepted, cancelled or declined. |
| `DateTimeOffset IssuedAt { get; }` | When it was issued. |
| `DateTimeOffset ExpiresAt { get; }` | The first moment it can no longer be accepted. |
| `TSeatId? IssuedBy { get; }` | The seat that issued it, or the seat system work issued it for; `null` when system work issued it with no seat acting. The seat a placement and a grant made from it keep as who made them. |
| `bool IssuedAsSystem { get; }` | Whether system work issued it. An invitation a seat issued gives no more than that seat may still give when it is accepted; one system work issued is not held to a seat. |
| `DateTimeOffset? AcceptedAt { get; }` | When it was accepted, or `null`. |
| `DateTimeOffset? ClosedAt { get; }` | When it was cancelled or declined, or `null`. |
| [`IsOpenAt(DateTimeOffset)`](#isopenatdatetimeoffset) | Whether the invitation can be accepted at `moment`: it is open and its time has not run out. |
| [`IsFor(string?)`](#isforstring) | Whether the invitation is for `address`: the same address, whatever the case of its letters and the space around it. |
| [`Cancel(DateTimeOffset, TenancyActor<TSeatId>?)`](#canceldatetimeoffset-tenancyactortseatid) | Cancels an open invitation, one whose time ran out included: it can no longer be accepted, and forgets the address it was for. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-5) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-5) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-5) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-5) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `InvitationAggregate()`

```csharp
protected InvitationAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `SeatId`

```csharp
public TSeatId? SeatId { get; }
```

The seat that the invitation made. The placement and the grants of that seat are what the invitation offers.

- While the invitation is open, the status of the seat is [`SeatStatus.Invited`](#seatstatus).
- When the invitation is accepted, the seat becomes active.
- When the invitation is cancelled or declined, the seat is deactivated.
- When the person who accepts has a deactivated seat, `SeatId` changes to the id of that person's seat, and the seat that the invitation made is deactivated.

`SeatId` is `null` only for an invitation that was cancelled before invitations made seats.

#### `IsOpenAt(DateTimeOffset)`

```csharp
public bool IsOpenAt(DateTimeOffset moment)
```

Whether the invitation can be accepted at `moment`: it is open and its time has not run out. Decided from the clock every time it is asked, so nothing has to mark an invitation as run out for it to be so.

**Parameters**

- `moment`: The moment to ask about, usually now.

#### `IsFor(string?)`

```csharp
public bool IsFor(string? address)
```

Whether the invitation is for `address`: the same address, whatever the case of its letters and the space around it. False once the address is forgotten.

**Parameters**

- `address`: An address, such as the verified address of the identity that accepts.

#### `Cancel(DateTimeOffset, TenancyActor<TSeatId>?)`

```csharp
public Result Cancel(DateTimeOffset at, TenancyActor<TSeatId>? by = null)
```

Cancels an open invitation, one whose time ran out included: it can no longer be accepted, and forgets the address it was for. Deactivating its seat is the service's, in the same save.

**Parameters**

- `at`: When.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Returns**: A success, or `Tenancy.Invitation.State` when it was accepted or cancelled already.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `InvitationAggregateAttribute<TInvitationId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class InvitationAggregateAttribute<TInvitationId> : Attribute
```

Declares the application's invitation class, for an application that invites people into a tenant. The generator derives it from [`InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>`](#invitation-invitationaggregatetinvitationid-ttenantid-tunitid-troleid-tseatid), closed over the invitation id given here and the tenant, unit, role and seat ids of the classes declared with the other templates:

```csharp
[InvitationAggregate<InvitationId>]
public sealed partial class ShopInvitation;
```

It is the one class of Tenancy's an application may leave out: without it there are no invitations, and nothing else changes.

**Type parameters**

- `TInvitationId`: The application's invitation id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `InvitationPreviewState`

```csharp
public enum InvitationPreviewState
```

What `InvitationService.PreviewAsync` and `DeclineAsync` answer about a token. It is the stored [`InvitationState`](#invitationstate), with [`Lapsed`](#invitationpreviewstate) for an open invitation whose time ran out and [`Unknown`](#invitationpreviewstate) for a text that is no token of an invitation.

| Member | Summary |
|---|---|
| `Unknown = 0` | The token is of no invitation, or the text is no token. |
| `Open = 1` | Open, and its time has not run out: it can be accepted or declined. |
| `Lapsed = 2` | Open, and its time ran out: it can no longer be accepted or declined. |
| `Accepted = 3` | Accepted. |
| `Cancelled = 4` | Cancelled. |
| `Declined = 5` | Declined with its token. |

### `InvitationState`

```csharp
public enum InvitationState
```

Where an invitation is in its life. It starts open and ends once: accepted, by the person who then has the seat, cancelled, or declined by the person it was sent to. An open invitation whose time ran out stays open in this column; whether it can still be accepted is decided when somebody tries, from its end and the clock.

| Member | Summary |
|---|---|
| `Open = 0` | Issued, and not accepted or cancelled since. |
| `Accepted = 1` | Accepted: it made a seat, and makes no other. |
| `Cancelled = 2` | Cancelled before anybody accepted it. |
| `Declined = 3` | Declined with its token by the person it was sent to, before anybody accepted it. |

### `InvitationAggregate.AddressIsValid`

```csharp
public sealed class AddressIsValid : IInvariant<InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>>
```

An open invitation is for one valid address; one that is over has forgotten it.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>)`](#checkinvitationaggregatetinvitationid-ttenantid-tunitid-troleid-tseatid) | Runs the rule. |

#### `Check(InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>)`

```csharp
public InvariantFailure? Check(InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `InvitationAggregate.SeatIsSet`

```csharp
public sealed class SeatIsSet : IInvariant<InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>>
```

An open or accepted invitation has its seat. Only an invitation that was cancelled before invitations made seats has none.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>)`](#checkinvitationaggregatetinvitationid-ttenantid-tunitid-troleid-tseatid-1) | Runs the rule. |

#### `Check(InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>)`

```csharp
public InvariantFailure? Check(InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `InvitationAccepted<TTenantId, TInvitationId, TSeatId>`

```csharp
public sealed record InvitationAccepted<TTenantId, TInvitationId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A person accepted an invitation. The same save raises the events of the seat, such as `SeatAdded`. A person with a deactivated seat gets that seat back, and the save raises `SeatReactivated`, `SeatPlaced` and `OrganizationRoleGranted` for that seat.

| Member | Summary |
|---|---|
| [`InvitationAccepted(TTenantId, TInvitationId, TSeatId, TenancyActor<TSeatId>?)`](#invitationacceptedttenantid-tinvitationid-tseatid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TInvitationId InvitationId { get; init; }` | The invitation. |
| `TSeatId SeatId { get; init; }` | The seat of the person who accepted. `SeatId` names the seat that the invitation made, or the deactivated seat that the person got back. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the system, for the seat that issued the invitation. The person who accepts has no seat until the save is done, so acceptance is the application's work on what the issuer offered. |

#### `InvitationAccepted(TTenantId, TInvitationId, TSeatId, TenancyActor<TSeatId>?)`

```csharp
public InvitationAccepted(
    TTenantId TenantId,
    TInvitationId InvitationId,
    TSeatId SeatId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `InvitationId`: The invitation.
- `SeatId`: The seat of the person who accepted. `SeatId` names the seat that the invitation made, or the deactivated seat that the person got back.
- `By`: Who made the change: the system, for the seat that issued the invitation. The person who accepts has no seat until the save is done, so acceptance is the application's work on what the issuer offered.

### `InvitationCancelled<TTenantId, TInvitationId, TSeatId>`

```csharp
public sealed record InvitationCancelled<TTenantId, TInvitationId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An open invitation was cancelled, and can no longer be accepted.

| Member | Summary |
|---|---|
| [`InvitationCancelled(TTenantId, TInvitationId, TenancyActor<TSeatId>?)`](#invitationcancelledttenantid-tinvitationid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the invitation was into. |
| `TInvitationId InvitationId { get; init; }` | The invitation. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `InvitationCancelled(TTenantId, TInvitationId, TenancyActor<TSeatId>?)`

```csharp
public InvitationCancelled(
    TTenantId TenantId,
    TInvitationId InvitationId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the invitation was into.
- `InvitationId`: The invitation.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `InvitationDeclined<TTenantId, TInvitationId, TSeatId>`

```csharp
public sealed record InvitationDeclined<TTenantId, TInvitationId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An open invitation was declined with its token, and can no longer be accepted.

| Member | Summary |
|---|---|
| [`InvitationDeclined(TTenantId, TInvitationId, TenancyActor<TSeatId>?)`](#invitationdeclinedttenantid-tinvitationid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the invitation was into. |
| `TInvitationId InvitationId { get; init; }` | The invitation. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `InvitationDeclined(TTenantId, TInvitationId, TenancyActor<TSeatId>?)`

```csharp
public InvitationDeclined(TTenantId TenantId, TInvitationId InvitationId, TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the invitation was into.
- `InvitationId`: The invitation.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `InvitationIssued<TTenantId, TInvitationId, TUnitId, TRoleId, TSeatId>`

```csharp
public sealed record InvitationIssued<TTenantId, TInvitationId, TUnitId, TRoleId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

An invitation was issued, with the invited seat it made: placed in a unit with roles there for a kind inside the organization, and placed nowhere for a kind outside it.

| Member | Summary |
|---|---|
| [`InvitationIssued(TTenantId, TInvitationId, string, TUnitId, TSeatId?, IReadOnlyList<TRoleId>, DateTimeOffset?, DateTimeOffset, TSeatId?, string?, TenancyActor<TSeatId>?)`](#invitationissuedttenantid-tinvitationid-string-tunitid-tseatid-ireadonlylisttroleid-datetimeoffset-datetimeoffset-tseatid-string-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant the invitation is into. |
| `TInvitationId InvitationId { get; init; }` | The invitation. |
| `string Kind { get; init; }` | The kind of the seat it would make. |
| `TUnitId UnitId { get; init; }` | The unit the seat would be placed in; for a kind outside the organization, the unit the invitation was issued at. |
| `TSeatId? SeatId { get; init; }` | The invited seat the invitation made, with its placement and grants; `null` in an event stored before invitations made seats. |
| `IReadOnlyList<TRoleId> RoleIds { get; init; }` | The roles the seat was granted at the unit, in the order offered; empty for a kind outside the organization. |
| `DateTimeOffset? GrantUntil { get; init; }` | When those grants end, or `null` for no end. |
| `DateTimeOffset ExpiresAt { get; init; }` | The first moment it can no longer be accepted. |
| `TSeatId? IssuedBy { get; init; }` | The seat the invitation keeps as its issuer, or `null` when system work issued it with no seat acting. |
| `string? ProtectedToken { get; init; }` | The token, encrypted by the registered [`IInvitationTokenProtector`](services.md#iinvitationtokenprotector), or `null` when no protector is registered. A handler decrypts it with [`IInvitationTokenProtector.Unprotect`](services.md#unprotectstring), for example to mail the link. `ToString()` prints `***` in place of the token. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change. |

#### `InvitationIssued(TTenantId, TInvitationId, string, TUnitId, TSeatId?, IReadOnlyList<TRoleId>, DateTimeOffset?, DateTimeOffset, TSeatId?, string?, TenancyActor<TSeatId>?)`

```csharp
public InvitationIssued(
    TTenantId TenantId,
    TInvitationId InvitationId,
    string Kind,
    TUnitId UnitId,
    TSeatId? SeatId,
    IReadOnlyList<TRoleId> RoleIds,
    DateTimeOffset? GrantUntil,
    DateTimeOffset ExpiresAt,
    TSeatId? IssuedBy,
    string? ProtectedToken,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant the invitation is into.
- `InvitationId`: The invitation.
- `Kind`: The kind of the seat it would make.
- `UnitId`: The unit the seat would be placed in; for a kind outside the organization, the unit the invitation was issued at.
- `SeatId`: The invited seat the invitation made, with its placement and grants; `null` in an event stored before invitations made seats.
- `RoleIds`: The roles the seat was granted at the unit, in the order offered; empty for a kind outside the organization.
- `GrantUntil`: When those grants end, or `null` for no end.
- `ExpiresAt`: The first moment it can no longer be accepted.
- `IssuedBy`: The seat the invitation keeps as its issuer, or `null` when system work issued it with no seat acting.
- `ProtectedToken`: The token, encrypted by the registered [`IInvitationTokenProtector`](services.md#iinvitationtokenprotector), or `null` when no protector is registered. A handler decrypts it with [`IInvitationTokenProtector.Unprotect`](services.md#unprotectstring), for example to mail the link. `ToString()` prints `***` in place of the token.
- `By`: Who made the change.

## Tenant domain

Namespace `DTS.Tenancy`.

### TenantDomain (`TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>`)

Declared in the application with `[TenantDomainAggregate<TenantDomainId>]`.

```csharp
public abstract class TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId> : AggregateRoot<TTenantDomainId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A mail domain that a tenant claims, such as `harbor.example`, with the proof that the tenant owns it. The application declares its own class with [`TenantDomainAggregateAttribute<TTenantDomainId>`](#tenantdomainaggregateattributettenantdomainid).

The tenant proves the domain with a DNS TXT record at the domain that holds [`VerificationToken`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid). `TenantDomainService.CheckAsync` looks the record up and sets [`VerifiedAt`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) when it finds the token. A verified domain stays verified until the tenant removes it.

Several tenants may claim one domain while it is unverified, for example a tenant and its test tenant. One tenant at most verifies it: the check of a second tenant stores [`DomainCheckResult.VerifiedElsewhere`](#domaincheckresult), and a unique index on the verified domains refuses a second verification that is saved at the same moment.

When [`IsSsoEnforced`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) is `true`, every address on the domain signs in through an identity provider, such as Microsoft. `ChangeSso` turns the setting on for a verified domain only. Tenancy stores the setting and reads it in `TenantDomainService.LoginPolicyAsync`. The hook of the identity provider refuses a password sign-in.

[`JoinPolicy`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) sets whether a person with a verified address on the domain may join the tenant, with [`JoinUnitId`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) and [`JoinRole`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) as the unit and the role that person gets. A new domain has the policy [`JoinPolicy.Closed`](#joinpolicy). Only a verified domain can have another policy. In an application without a join request class ([`JoinRequestAggregateAttribute<TJoinRequestId>`](#joinrequestaggregateattributetjoinrequestid)) every domain keeps the policy `Closed`.

The tenant, the domain and the token do not change after the domain was added. To claim another domain, the tenant removes this one and adds the other.

**Type parameters**

- `TTenantDomainId`: The application's tenant domain id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.

| Member | Summary |
|---|---|
| `MaxTokenLength = 64` | The longest verification token: the prefix, an equals sign and 32 hexadecimal characters fit in it. |
| [`TenantDomainAggregate()`](#tenantdomainaggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `TTenantId TenantId { get; }` | The tenant that claims the domain. |
| `DomainName Domain { get; }` | The domain, lowercase, such as `harbor.example`. |
| `string VerificationToken { get; }` | The value that a TXT record at [`Domain`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) holds to prove the claim, such as `dts-verify=3f9c0e7a…`. The token is no secret. The person who manages the domain places the token in public DNS. |
| `DateTimeOffset? VerifiedAt { get; }` | When a check found the token, or `null` while the domain is unverified. |
| `DateTimeOffset? LastCheckedAt { get; }` | When the last check ran, or `null` when nobody checked the domain yet. |
| `DomainCheckResult? LastCheckResult { get; }` | What the last check found, or `null` when nobody checked the domain yet. |
| `bool IsSsoEnforced { get; }` | Whether every address on the domain signs in through an identity provider. Only a verified domain has it. |
| `JoinPolicy JoinPolicy { get; }` | Whether a person with a verified address on the domain may join the tenant, and whether a seat approves the join request first. |
| `TUnitId? JoinUnitId { get; }` | The unit where a person who joins is placed, or `null` while the policy is closed. |
| `RoleKey? JoinRole { get; }` | The key of the role a person who joins gets at [`JoinUnitId`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid), or `null` while the policy is closed. The domain stores the [`RoleKey`](#rolekey), because a key is the same in every environment. |
| `bool IsVerified { get; }` | Whether a check found the token. |
| [`CheckWaitAt(DateTimeOffset, TimeSpan)`](#checkwaitatdatetimeoffset-timespan) | How long a new check of the domain waits at `moment`, when checks are at least `interval` apart. |
| [`RecordCheck(DomainCheckResult, DateTimeOffset, TenancyActor<TSeatId>?)`](#recordcheckdomaincheckresult-datetimeoffset-tenancyactortseatid) | Stores what a check found. |
| [`ChangeSso(bool, TenancyActor<TSeatId>?)`](#changessobool-tenancyactortseatid) | Switches the sign-in through an identity provider on or off for the domain. |
| [`ChangeJoinPolicy(JoinPolicy, TUnitId?, RoleKey?, TenancyActor<TSeatId>?)`](#changejoinpolicyjoinpolicy-tunitid-rolekey-tenancyactortseatid) | Changes who may join the tenant through the domain. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-6) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-6) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-6) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-6) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `TenantDomainAggregate()`

```csharp
protected TenantDomainAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `CheckWaitAt(DateTimeOffset, TimeSpan)`

```csharp
public TimeSpan CheckWaitAt(DateTimeOffset moment, TimeSpan interval)
```

How long a new check of the domain waits at `moment`, when checks are at least `interval` apart. `TimeSpan.Zero` when a check may run now.

**Parameters**

- `moment`: The moment to ask about, usually now.
- `interval`: The least time between two checks.

#### `RecordCheck(DomainCheckResult, DateTimeOffset, TenancyActor<TSeatId>?)`

```csharp
public void RecordCheck<TSeatId>(
    DomainCheckResult result,
    DateTimeOffset at,
    TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Stores what a check found. [`DomainCheckResult.Verified`](#domaincheckresult) sets [`VerifiedAt`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid) and raises [`TenantDomainVerified<TTenantId, TTenantDomainId, TSeatId>`](#tenantdomainverifiedttenantid-ttenantdomainid-tseatid). Any other result changes only the last check. `TenantDomainService.CheckAsync` looks up the token and checks whether another tenant verified the domain.

**Parameters**

- `result`: What the check found.
- `at`: When the check ran.
- `by`: Who made the check, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over.

**Exceptions**

- `InvalidOperationException`: The domain is verified already.

#### `ChangeSso(bool, TenancyActor<TSeatId>?)`

```csharp
public Result ChangeSso<TSeatId>(bool enforced, TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Switches the sign-in through an identity provider on or off for the domain. When the domain already has the setting, the method changes nothing and raises no event.

**Parameters**

- `enforced`: Whether every address on the domain signs in through an identity provider.
- `by`: Who makes the change, for the event; `null` when nobody is named.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over.

**Returns**: A success, or `Tenancy.Domain.NotVerified` to switch it on for an unverified domain.

#### `ChangeJoinPolicy(JoinPolicy, TUnitId?, RoleKey?, TenancyActor<TSeatId>?)`

```csharp
public Result ChangeJoinPolicy<TSeatId>(
    JoinPolicy policy,
    TUnitId? unit,
    RoleKey? role,
    TenancyActor<TSeatId>? by = null)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Changes who may join the tenant through the domain. Under the policy [`JoinPolicy.Closed`](#joinpolicy), `ChangeJoinPolicy` clears the unit and the role and ignores the values that the caller passes. When the policy, the unit and the role equal the values of the domain, `ChangeJoinPolicy` changes nothing and raises no event. `TenantDomainService.ChangeJoinPolicyAsync` checks that the unit and the role exist and that the caller may give the role there.

**Parameters**

- `policy`: The policy.
- `unit`: The unit where a person who joins is placed. Required for a policy other than closed.
- `role`: The key of the role a person who joins gets there. Required for a policy other than closed.
- `by`: Who makes the change, for the event, or `null`.

**Type parameters**

- `TSeatId`: The application's seat id, which the actor is closed over.

**Returns**: A success. For a policy other than closed, `Tenancy.Domain.NotVerified` on an unverified domain and `Tenancy.Domain.JoinTarget-Required` without a unit or a role.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `TenantDomainAggregateAttribute<TTenantDomainId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TenantDomainAggregateAttribute<TTenantDomainId> : Attribute
```

Declares the application's tenant domain class, for an application whose tenants prove that they own a mail domain. The generator derives the class from [`TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>`](#tenantdomain-tenantdomainaggregatettenantdomainid-ttenantid-tunitid), closed over the id given here, the tenant id of the class declared with [`TenantAggregateAttribute<TTenantId>`](#tenantaggregateattributettenantid) and the unit id of the class declared with [`OrganizationUnitAttribute<TUnitId>`](#organizationunitattributetunitid):

```csharp
[TenantDomainAggregate<TenantDomainId>]
public sealed partial class ShopTenantDomain;
```

An application may leave the class out. Without it there are no tenant domains, and nothing else changes.

**Type parameters**

- `TTenantDomainId`: The application's tenant domain id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `DomainCheckResult`

```csharp
public enum DomainCheckResult
```

What the last check of a tenant domain found, as `TenantDomainService.CheckAsync` stores it.

| Member | Summary |
|---|---|
| `Verified = 0` | A TXT record at the domain holds the verification token, and no other tenant verified the domain. |
| `RecordNotFound = 1` | The resolvers answered, and no TXT record at the domain holds the token. |
| `LookupFailed = 2` | No resolver answered, so the check found out nothing. |
| `VerifiedElsewhere = 3` | The TXT record holds the token, and another tenant verified the domain first. |

### `JoinPolicy`

```csharp
public enum JoinPolicy
```

What a tenant does with a person who has a verified address on one of its verified domains and asks to join, as `TenantDomainService.ChangeJoinPolicyAsync` sets it per domain.

| Member | Summary |
|---|---|
| `Closed = 0` | Nobody joins through the domain. A new domain has the policy `Closed`. |
| `OnApproval = 1` | `JoinAsync` makes a pending request. A seat that invites people at the join unit approves or declines the request. |
| `Open = 2` | `JoinAsync` gives a seat at once, placed at the join unit with the join role. |

### `TenantDomainAggregate.DomainIsValid`

```csharp
public sealed class DomainIsValid : IInvariant<TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>>
```

A tenant domain has a well-formed domain and a verification token.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>)`](#checktenantdomainaggregatettenantdomainid-ttenantid-tunitid) | Runs the rule. |

#### `Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>)`

```csharp
public InvariantFailure? Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `TenantDomainAggregate.JoiningNeedsATarget`

```csharp
public sealed class JoiningNeedsATarget : IInvariant<TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>>
```

A domain with a join policy other than `Closed` names the unit and the role that a person who joins gets.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>)`](#checktenantdomainaggregatettenantdomainid-ttenantid-tunitid-1) | Runs the rule. |

#### `Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>)`

```csharp
public InvariantFailure? Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `TenantDomainAggregate.SsoAndJoiningNeedVerification`

```csharp
public sealed class SsoAndJoiningNeedVerification : IInvariant<TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>>
```

A domain enforces sign-in through an identity provider, or lets people join, only when a check verified it.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>)`](#checktenantdomainaggregatettenantdomainid-ttenantid-tunitid-2) | Runs the rule. |

#### `Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>)`

```csharp
public InvariantFailure? Check(TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `TenantDomainAdded<TTenantId, TTenantDomainId, TSeatId>`

```csharp
public sealed record TenantDomainAdded<TTenantId, TTenantDomainId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant claimed a mail domain. The domain is unverified.

| Member | Summary |
|---|---|
| [`TenantDomainAdded(TTenantId, TTenantDomainId, DomainName, TenancyActor<TSeatId>?)`](#tenantdomainaddedttenantid-ttenantdomainid-domainname-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant that claims the domain. |
| `TTenantDomainId TenantDomainId { get; init; }` | The tenant domain. |
| `DomainName Domain { get; init; }` | The domain, such as `harbor.example`. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantDomainAdded(TTenantId, TTenantDomainId, DomainName, TenancyActor<TSeatId>?)`

```csharp
public TenantDomainAdded(
    TTenantId TenantId,
    TTenantDomainId TenantDomainId,
    DomainName Domain,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant that claims the domain.
- `TenantDomainId`: The tenant domain.
- `Domain`: The domain, such as `harbor.example`.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantDomainJoinPolicyChanged<TTenantId, TTenantDomainId, TUnitId, TSeatId>`

```csharp
public sealed record TenantDomainJoinPolicyChanged<TTenantId, TTenantDomainId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The tenant changed who may join the tenant through a domain.

| Member | Summary |
|---|---|
| [`TenantDomainJoinPolicyChanged(TTenantId, TTenantDomainId, DomainName, JoinPolicy, TUnitId?, RoleKey?, TenancyActor<TSeatId>?)`](#tenantdomainjoinpolicychangedttenantid-ttenantdomainid-domainname-joinpolicy-tunitid-rolekey-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant of the domain. |
| `TTenantDomainId TenantDomainId { get; init; }` | The tenant domain. |
| `DomainName Domain { get; init; }` | The domain, such as `harbor.example`. |
| `JoinPolicy Policy { get; init; }` | The policy the domain has now. |
| `TUnitId? JoinUnitId { get; init; }` | The unit where a person who joins is placed, or `null` for a closed policy. |
| `RoleKey? JoinRole { get; init; }` | The key of the role that a person who joins gets at the unit, or `null` for a closed policy. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor. |

#### `TenantDomainJoinPolicyChanged(TTenantId, TTenantDomainId, DomainName, JoinPolicy, TUnitId?, RoleKey?, TenancyActor<TSeatId>?)`

```csharp
public TenantDomainJoinPolicyChanged(
    TTenantId TenantId,
    TTenantDomainId TenantDomainId,
    DomainName Domain,
    JoinPolicy Policy,
    TUnitId? JoinUnitId,
    RoleKey? JoinRole,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant of the domain.
- `TenantDomainId`: The tenant domain.
- `Domain`: The domain, such as `harbor.example`.
- `Policy`: The policy the domain has now.
- `JoinUnitId`: The unit where a person who joins is placed, or `null` for a closed policy.
- `JoinRole`: The key of the role that a person who joins gets at the unit, or `null` for a closed policy.
- `By`: The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor.

### `TenantDomainRemoved<TTenantId, TTenantDomainId, TSeatId>`

```csharp
public sealed record TenantDomainRemoved<TTenantId, TTenantDomainId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A tenant removed a mail domain. The row is deleted in the same save.

| Member | Summary |
|---|---|
| [`TenantDomainRemoved(TTenantId, TTenantDomainId, DomainName, bool, TenancyActor<TSeatId>?)`](#tenantdomainremovedttenantid-ttenantdomainid-domainname-bool-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant that claimed the domain. |
| `TTenantDomainId TenantDomainId { get; init; }` | The tenant domain. |
| `DomainName Domain { get; init; }` | The domain, such as `harbor.example`. |
| `bool WasVerified { get; init; }` | Whether the domain was verified when it was removed. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantDomainRemoved(TTenantId, TTenantDomainId, DomainName, bool, TenancyActor<TSeatId>?)`

```csharp
public TenantDomainRemoved(
    TTenantId TenantId,
    TTenantDomainId TenantDomainId,
    DomainName Domain,
    bool WasVerified,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant that claimed the domain.
- `TenantDomainId`: The tenant domain.
- `Domain`: The domain, such as `harbor.example`.
- `WasVerified`: Whether the domain was verified when it was removed.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantDomainSsoChanged<TTenantId, TTenantDomainId, TSeatId>`

```csharp
public sealed record TenantDomainSsoChanged<TTenantId, TTenantDomainId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The sign-in through an identity provider was switched on or off for a tenant domain.

| Member | Summary |
|---|---|
| [`TenantDomainSsoChanged(TTenantId, TTenantDomainId, DomainName, bool, TenancyActor<TSeatId>?)`](#tenantdomainssochangedttenantid-ttenantdomainid-domainname-bool-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant of the domain. |
| `TTenantDomainId TenantDomainId { get; init; }` | The tenant domain. |
| `DomainName Domain { get; init; }` | The domain, such as `harbor.example`. |
| `bool IsSsoEnforced { get; init; }` | Whether every address on the domain now signs in through an identity provider. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantDomainSsoChanged(TTenantId, TTenantDomainId, DomainName, bool, TenancyActor<TSeatId>?)`

```csharp
public TenantDomainSsoChanged(
    TTenantId TenantId,
    TTenantDomainId TenantDomainId,
    DomainName Domain,
    bool IsSsoEnforced,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant of the domain.
- `TenantDomainId`: The tenant domain.
- `Domain`: The domain, such as `harbor.example`.
- `IsSsoEnforced`: Whether every address on the domain now signs in through an identity provider.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

### `TenantDomainVerified<TTenantId, TTenantDomainId, TSeatId>`

```csharp
public sealed record TenantDomainVerified<TTenantId, TTenantDomainId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A check found the verification token of a tenant domain in DNS. The domain is verified.

| Member | Summary |
|---|---|
| [`TenantDomainVerified(TTenantId, TTenantDomainId, DomainName, TenancyActor<TSeatId>?)`](#tenantdomainverifiedttenantid-ttenantdomainid-domainname-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant that verified the domain. |
| `TTenantDomainId TenantDomainId { get; init; }` | The tenant domain. |
| `DomainName Domain { get; init; }` | The domain, such as `harbor.example`. |
| `TenancyActor<TSeatId>? By { get; init; }` | Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it. |

#### `TenantDomainVerified(TTenantId, TTenantDomainId, DomainName, TenancyActor<TSeatId>?)`

```csharp
public TenantDomainVerified(
    TTenantId TenantId,
    TTenantDomainId TenantDomainId,
    DomainName Domain,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant that verified the domain.
- `TenantDomainId`: The tenant domain.
- `Domain`: The domain, such as `harbor.example`.
- `By`: Who made the change: the actor of the caller whose command raised it, a seat as itself, or the system, an operator, a token or an integration the work was begun for ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only where the aggregate was changed outside the package's services, with no actor handed to it.

## Join request

Namespace `DTS.Tenancy`.

### JoinRequest (`JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>`)

Declared in the application with `[JoinRequestAggregate<JoinRequestId>]`.

```csharp
public abstract class JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId> : AggregateRoot<TJoinRequestId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
```

A person's request to join a tenant through a verified domain. For example, a person who signs in with an address on `harborworks.example` asks to join Harbor Works. The application declares its own class with [`JoinRequestAggregateAttribute<TJoinRequestId>`](#joinrequestaggregateattributetjoinrequestid).

`JoinService.JoinAsync` makes the request. Under [`JoinPolicy.OnApproval`](#joinpolicy) the request is pending until a seat that invites people at [`UnitId`](#joinrequest-joinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid) approves or declines the request, or the person withdraws the request. Under [`JoinPolicy.Open`](#joinpolicy) the save that adds the request also approves the request. A person has at most one pending request per tenant.

[`UnitId`](#joinrequest-joinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid) and [`Role`](#joinrequest-joinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid) are the unit and the role that the policy of the domain named when the person asked. A later change of the policy to another unit or role changes no pending request. When the policy is closed by then, `JoinService.ApproveAsync` refuses with `Tenancy.Domain.Join-Closed`.

A pending request keeps the address, because the seat that approves or declines the request reads the address. `Approve`, `Decline` and `Withdraw` set [`Address`](#joinrequest-joinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid) to `null`. The application's join request class declares fields such as the name of the person. The `configure` callback of `JoinService.JoinAsync` sets these fields.

**Type parameters**

- `TJoinRequestId`: The application's join request id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TSeatId`: The application's seat id.
- `TTenantDomainId`: The application's tenant domain id.

| Member | Summary |
|---|---|
| `MaxAddressLength = 254` | The number of characters that an address has at most. |
| `MaxTenantNameLength = 200` | The number of characters that the name of a tenant has at most, the same limit as the name of an organization. |
| `MaxReasonLength = 500` | The number of characters that a decline reason has at most. |
| [`JoinRequestAggregate()`](#joinrequestaggregate) | Parameterless constructor for persistence frameworks and serializers. |
| `TTenantId TenantId { get; }` | The tenant the person asks to join. |
| `string TenantName { get; }` | The name of the tenant when the person asked. The person has no seat in the tenant and reads no other field of the tenant. |
| `TTenantDomainId TenantDomainId { get; }` | The verified domain of the address. The tenant may have removed the domain since. |
| `TUnitId UnitId { get; }` | The unit where the seat is placed, as its primary placement. |
| `RoleKey Role { get; }` | The key of the role the seat gets at [`UnitId`](#joinrequest-joinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid). |
| `Guid IdentityId { get; }` | The verified identity of the person who asks, from the subject of the token. |
| `string? Address { get; }` | The verified address of the person while the request is pending. `null` after somebody approved, declined or withdrew the request. The property has no `[PersonalData]`, because the seat that approves the request needs the address. |
| `JoinRequestState State { get; }` | Whether the request is pending, approved, declined or withdrawn. |
| `DateTimeOffset RequestedAt { get; }` | When the person asked. |
| `DateTimeOffset? DecidedAt { get; }` | When the request was approved, declined or withdrawn, or `null` while the request is pending. |
| `TSeatId? DecidedBy { get; }` | The seat that approved or declined the request. `null` while the request is pending, after the person withdrew the request, under the policy [`JoinPolicy.Open`](#joinpolicy), and after system work without an acting seat. |
| `string? DeclineReason { get; }` | Why the request was declined, for the person who asked, or `null` when nobody gave a reason. |
| `TSeatId? SeatId { get; }` | The seat the person got, or `null` while the request is not approved. |
| [`GetOwnInvariantViolations()`](#getowninvariantviolations-7) | Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. |
| [`EnsureOwnInvariants()`](#ensureowninvariants-7) | Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. |
| [`GetInvariantViolations()`](#getinvariantviolations-7) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. |
| [`EnsureInvariants()`](#ensureinvariants-7) | Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. |

#### `JoinRequestAggregate()`

```csharp
protected JoinRequestAggregate()
```

Parameterless constructor for persistence frameworks and serializers.

#### `GetOwnInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetOwnInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureOwnInvariants()`

```csharp
public override void EnsureOwnInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `GetInvariantViolations()`

```csharp
public override IReadOnlyList<InvariantViolation> GetInvariantViolations()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and returns every broken rule without throwing. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

#### `EnsureInvariants()`

```csharp
public override void EnsureInvariants()
```

Runs the rules and `CheckInvariants()` of this aggregate and of every child entity, and throws when a rule is broken. A class declared with this template gets a generated override of the method. The override runs these rules and then the rules of the class. The base method serves a class that derives from the template by hand.

### `JoinRequestAggregateAttribute<TJoinRequestId>`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class JoinRequestAggregateAttribute<TJoinRequestId> : Attribute
```

Declares the application's join request class, for an application whose tenants let people join through a verified domain. The generator derives the class from [`JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>`](#joinrequest-joinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid), closed over the id given here and the tenant, unit, seat and domain ids of the classes declared with the other templates:

```csharp
[JoinRequestAggregate<JoinRequestId>]
public sealed partial class ShopJoinRequest;
```

The join request class needs a domain class ([`TenantDomainAggregateAttribute<TTenantDomainId>`](#tenantdomainaggregateattributettenantdomainid)) in the same module. An application may leave the class out. Without the class nobody joins through a domain, and nothing else changes.

**Type parameters**

- `TJoinRequestId`: The application's join request id, a `readonly partial record struct` marked `[EntityId<T>]`. Tenancy makes a new id with `Create()`. The generator writes `Create()` for an id over a `Guid`. An id over another type declares `Create()` itself (DDD00067).

### `JoinRequestState`

```csharp
public enum JoinRequestState
```

The state of a join request.

| Member | Summary |
|---|---|
| `Pending = 0` | Nobody approved or declined the request yet. |
| `Approved = 1` | The person has a seat. Somebody approved the request, or the policy of the domain was open. |
| `Declined = 2` | A seat or system work declined the request. The person may ask again. |
| `Withdrawn = 3` | The person withdrew the request. The person may ask again. |

### `JoinRequestAggregate.AddressWhilePending`

```csharp
public sealed class AddressWhilePending : IInvariant<JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>>
```

A pending request has the address of the person. `Approve`, `Decline` and `Withdraw` set the address to `null`.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>)`](#checkjoinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid) | Runs the rule. |

#### `Check(JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>)`

```csharp
public InvariantFailure? Check(JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `JoinRequestAggregate.SeatOnceApproved`

```csharp
public sealed class SeatOnceApproved : IInvariant<JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>>
```

An approved request names the seat that the person got. A pending, declined or withdrawn request names no seat.

| Member | Summary |
|---|---|
| `string Code { get; }` | A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so the message is no part of your API. `DTS.DDD.Analyzers` reads the code to report two rules on one entity that share a code. |
| [`Check(JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>)`](#checkjoinrequestaggregatetjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid-1) | Runs the rule. |

#### `Check(JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>)`

```csharp
public InvariantFailure? Check(JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId> entity)
```

Runs the rule. `Check` returns `null` when the rule holds. Otherwise `Check` returns an `InvariantFailure` that says what is wrong and can name the values that broke the rule. A string converts to `InvariantFailure`. A rule that names values adds the values with `InvariantFailure.With`, so the message can be translated.

`Check` returns no `InvariantViolation`, because `Check` runs for every changed entity on every save. When the rule holds, `Check` returns `null` and allocates nothing. The caller pairs the failure with `IInvariant.Code`, so the code is written in one place.

**Parameters**

- `entity`: The object to check. Never `null`.

### `JoinRequestApproved<TTenantId, TJoinRequestId, TSeatId>`

```csharp
public sealed record JoinRequestApproved<TTenantId, TJoinRequestId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A person who asked to join a tenant got a seat.

| Member | Summary |
|---|---|
| [`JoinRequestApproved(TTenantId, TJoinRequestId, TSeatId, bool, TenancyActor<TSeatId>?)`](#joinrequestapprovedttenantid-tjoinrequestid-tseatid-bool-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TJoinRequestId JoinRequestId { get; init; }` | The join request. |
| `TSeatId SeatId { get; init; }` | The new seat, placed and granted its role in the same save. |
| `bool ByPolicy { get; init; }` | `true` when `JoinAsync` approved the request at once, because the policy of the domain is `Open`. `false` when a seat or system work approved the request. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor. |

#### `JoinRequestApproved(TTenantId, TJoinRequestId, TSeatId, bool, TenancyActor<TSeatId>?)`

```csharp
public JoinRequestApproved(
    TTenantId TenantId,
    TJoinRequestId JoinRequestId,
    TSeatId SeatId,
    bool ByPolicy,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `JoinRequestId`: The join request.
- `SeatId`: The new seat, placed and granted its role in the same save.
- `ByPolicy`: `true` when `JoinAsync` approved the request at once, because the policy of the domain is `Open`. `false` when a seat or system work approved the request.
- `By`: The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor.

### `JoinRequestDeclined<TTenantId, TJoinRequestId, TSeatId>`

```csharp
public sealed record JoinRequestDeclined<TTenantId, TJoinRequestId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A pending join request was declined. The reason is on the request.

| Member | Summary |
|---|---|
| [`JoinRequestDeclined(TTenantId, TJoinRequestId, TenancyActor<TSeatId>?)`](#joinrequestdeclinedttenantid-tjoinrequestid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TJoinRequestId JoinRequestId { get; init; }` | The join request. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor. |

#### `JoinRequestDeclined(TTenantId, TJoinRequestId, TenancyActor<TSeatId>?)`

```csharp
public JoinRequestDeclined(
    TTenantId TenantId,
    TJoinRequestId JoinRequestId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `JoinRequestId`: The join request.
- `By`: The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor.

### `JoinRequestWithdrawn<TTenantId, TJoinRequestId, TSeatId>`

```csharp
public sealed record JoinRequestWithdrawn<TTenantId, TJoinRequestId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The person who asked to join a tenant took the request back.

| Member | Summary |
|---|---|
| [`JoinRequestWithdrawn(TTenantId, TJoinRequestId, TenancyActor<TSeatId>?)`](#joinrequestwithdrawnttenantid-tjoinrequestid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TJoinRequestId JoinRequestId { get; init; }` | The join request. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor. |

#### `JoinRequestWithdrawn(TTenantId, TJoinRequestId, TenancyActor<TSeatId>?)`

```csharp
public JoinRequestWithdrawn(
    TTenantId TenantId,
    TJoinRequestId JoinRequestId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `JoinRequestId`: The join request.
- `By`: The actor who made the change ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)): a seat, system work, an operator, a token or an integration. `null` only when code outside the package's services changed the aggregate without an actor.

### `JoinRequested<TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TSeatId>`

```csharp
public sealed record JoinRequested<TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TSeatId> : DomainEvent
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A person asked to join a tenant through a verified domain, and somebody has to approve the request. Under [`JoinPolicy.Open`](#joinpolicy), `JoinAsync` raises only [`JoinRequestApproved<TTenantId, TJoinRequestId, TSeatId>`](#joinrequestapprovedttenantid-tjoinrequestid-tseatid). The event names no person. A pending request keeps the address.

| Member | Summary |
|---|---|
| [`JoinRequested(TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TenancyActor<TSeatId>?)`](#joinrequestedttenantid-tjoinrequestid-ttenantdomainid-tunitid-tenancyactortseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant. |
| `TJoinRequestId JoinRequestId { get; init; }` | The join request. |
| `TTenantDomainId TenantDomainId { get; init; }` | The verified domain of the address. |
| `TUnitId UnitId { get; init; }` | The unit where a seat that holds `tenancy.seats.invite` approves or declines the request. |
| `TenancyActor<TSeatId>? By { get; init; }` | The actor is system work, because the person who asks has no seat yet ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only when code outside the package's services changed the aggregate without an actor. |

#### `JoinRequested(TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TenancyActor<TSeatId>?)`

```csharp
public JoinRequested(
    TTenantId TenantId,
    TJoinRequestId JoinRequestId,
    TTenantDomainId TenantDomainId,
    TUnitId UnitId,
    TenancyActor<TSeatId>? By)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant.
- `JoinRequestId`: The join request.
- `TenantDomainId`: The verified domain of the address.
- `UnitId`: The unit where a seat that holds `tenancy.seats.invite` approves or declines the request.
- `By`: The actor is system work, because the person who asks has no seat yet ([`TenancyActor<TSeatId>`](access.md#tenancyactortseatid)). `null` only when code outside the package's services changed the aggregate without an actor.

## Shared value objects

Namespace `DTS.Tenancy`.

### `GrantPeriod`

```csharp
public readonly record struct GrantPeriod
```

When a grant applies: from [`Starts`](#grantperiod), and until [`Ends`](#grantperiod) when it has an end.

Not a toolkit value object, because it is stored as the two columns of the row that holds it rather than as a value of its own; it only makes sure the two agree when a period is made.

| Member | Summary |
|---|---|
| `DateTimeOffset Starts { get; }` | The first moment the grant applies. |
| `DateTimeOffset? Ends { get; }` | The first moment it no longer applies, or `null` when it has no end. |
| [`Open(DateTimeOffset)`](#opendatetimeoffset) | A period from `starts` with no end. |
| [`Between(DateTimeOffset, DateTimeOffset?)`](#betweendatetimeoffset-datetimeoffset) | A period from `starts` to `ends`, or with no end when that is `null`. |
| [`AppliesAt(DateTimeOffset)`](#appliesatdatetimeoffset-1) | Whether the period covers `moment`: it has started, and has not ended. |

#### `Open(DateTimeOffset)`

```csharp
public static GrantPeriod Open(DateTimeOffset starts)
```

A period from `starts` with no end.

**Parameters**

- `starts`: The first moment the grant applies.

#### `Between(DateTimeOffset, DateTimeOffset?)`

```csharp
public static Result<GrantPeriod> Between(DateTimeOffset starts, DateTimeOffset? ends)
```

A period from `starts` to `ends`, or with no end when that is `null`.

**Parameters**

- `starts`: The first moment the grant applies.
- `ends`: The first moment it no longer applies.

**Returns**: The period, or `Tenancy.Grant.Period-Invalid` when it ends at or before it starts.

#### `AppliesAt(DateTimeOffset)`

```csharp
public bool AppliesAt(DateTimeOffset moment)
```

Whether the period covers `moment`: it has started, and has not ended.

**Parameters**

- `moment`: The moment to ask about, usually now.
