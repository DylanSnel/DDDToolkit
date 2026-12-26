---
title: "Tenancy API: Access manager and users"
sidebar_label: Access manager and users
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Tenancy API: Access manager and users

`TenancyAccessManager` returns the caller (`CurrentUser`, the toolkit's `ICurrentUser`) and the tenant and seat of the work (`CurrentTenant`). It derives from the core's `AccessManager`, and `CurrentUser`, `BeginAs`, `BeginSystemBypassingRowAccess` and `BeginNone` come from that class. Its `BeginSystem`, `BeginSystemIn`, `BeginTokenIn` and `BeginIntegrationIn` start system work. The row access rules apply to system work. The sections below describe the Tenancy user that the access manager reads, the actor that a change records, the selection of a seat in the tenant that a request names, and the requirements that a request states with an attribute, such as `[Operator]`.

Your code takes `TenancyAccessManager` with no type arguments. The generator writes it into the global namespace of the project that declares the application's Tenancy classes. A project of another module says which of its ids are Tenancy's with `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]`, and gets the class in its root namespace. The class derives from `TenancyAccessManager<…>` closed over the four ids:

| Type parameter | Filled with | Constraints |
|---|---|---|
| `TTenantId` | the id it is declared with, in `[TenantAggregate<TenantId>]` | `struct, IEntityId, IEquatable<TTenantId>` |
| `TSeatId` | the id it is declared with, in `[SeatAggregate<SeatId>]` | `struct, IEntityId, IEquatable<TSeatId>` |
| `TUnitId` | the id it is declared with, in `[OrganizationUnit<UnitId>]` | `struct, IEntityId, IEquatable<TUnitId>` |
| `TRoleId` | the id it is declared with, in `[RoleAggregate<RoleId>]` | `struct, IEntityId, IEquatable<TRoleId>` |

## Access manager

Namespace `DTS.Tenancy.Access`.

### `TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
public class TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId> : AccessManager
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Who acts and in which tenant, and the work that is not the caller's own. It is the core's `AccessManager` with the tenant's members besides, so a Tenancy application takes this one thing. Your code takes it as `TenancyAccessManager`, a class the generator writes, closed over your ids:

```csharp
public sealed class AddMemberHandler(IBoardRepository boards, TenancyAccessManager access) : ICommandHandler<AddMember>
{
    public async ValueTask<Unit> Handle(AddMember command, CancellationToken cancellationToken)
    {
        var tenant = access.CurrentTenant.Id;
        // ...
    }
}
```

The project that declares Tenancy's classes gets that class in the global namespace. A project of another module sees only Tenancy's ids, and says which of its ids they are with one line, `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]` ([`TenancyIdsAttribute<TTenantId, TSeatId, TUnitId, TRoleId>`](aggregates.md#tenancyidsattributettenantid-tseatid-tunitid-troleid)). It then gets the class in its root namespace. `AddTenancy` registers the class of the module that declares the classes, and `AddTenancyAccess` the class of the module it is called for. Both register it per scope.

It keeps no state of its own. `AccessManager.CurrentUser` and [`CurrentTenant`](#currenttenant) read the current flow of work each time they are asked, so they follow every `Begin` made after the service was handed out.

`BeginSystem()`, `BeginSystem(scope)`, [`BeginSystemIn`](#beginsysteminttenantid-tseatid-string), [`BeginTokenIn`](#begintokeninttenantid-tseatid-string) and [`BeginIntegrationIn`](#beginintegrationinttenantid-guid-string) each start work of another actor than the caller, for one `using`. Each of these methods sets the tenant of the work, or no tenant, and the kind of work in one step. The kind sets the actor of the work and which database role it runs as. The row access rules apply to each of them. When the result is disposed, the user before it is current again. Put the `using` around the one call that needs the work. `AccessManager.BeginAs`, with a user's id or a snapshot, `AccessManager.BeginSystemBypassingRowAccess` and `AccessManager.BeginNone` are the core's, and leave the tenant as it is.

Tenancy's queries for the current caller come from the context you query: `db.Tenancy()`, which `DTS.Tenancy.EntityFramework` writes for your ids. A read source that is not Entity Framework asks [`In`](#initenancyreadsourcettenantid-tseatid-tunitid-troleid-iqueryexecutor).

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| [`TenancyAccessManager(TenancyCatalogue, TimeProvider, IServiceProvider)`](#tenancyaccessmanagertenancycatalogue-timeprovider-iserviceprovider) | The access manager over the application's services. |
| [`CurrentTenant`](#currenttenant) | The tenant the current work acts in, and the seat in it. |
| [`BeginSystem()`](#beginsystem) | Begins system work outside any tenant in Tenancy's own scope, `tenancy`. |
| [`BeginSystem(string)`](#beginsystemstring) | Begins system work outside any tenant in `scope`, such as a module's import that makes no tenant's rows. |
| [`BeginSystemIn(TTenantId, TSeatId?, string)`](#beginsysteminttenantid-tseatid-string) | Begins system work inside one tenant: seeding, an import, a job per tenant, or a right your code grants after a condition. |
| [`BeginTokenIn(TTenantId, TSeatId, string)`](#begintokeninttenantid-tseatid-string) | Begins system work inside one tenant that answers a link carrying a token a seat made, such as a feed only its owner knows the address of. |
| [`BeginIntegrationIn(TTenantId, Guid, string)`](#beginintegrationinttenantid-guid-string) | Begins system work inside one tenant for a connection to another system, such as an import from it or a call it makes. |
| [`TenantsToSweepAsync(string, CancellationToken)`](#tenantstosweepasyncstring-cancellationtoken) | The ids of the tenants a round of system work visits: the active and the suspended ones, in no order. |
| [`In(ITenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId>, IQueryExecutor)`](#initenancyreadsourcettenantid-tseatid-tunitid-troleid-iqueryexecutor) | The access queries for the current caller over a read source that is not Entity Framework, at this moment. |

#### `TenancyAccessManager(TenancyCatalogue, TimeProvider, IServiceProvider)`

```csharp
public TenancyAccessManager(
    TenancyCatalogue catalogue,
    TimeProvider clock,
    IServiceProvider services)
```

The access manager over the application's services. The container makes it; your code takes it.

**Parameters**

- `catalogue`: The catalogue every permission asked about is checked against.
- `clock`: What "now" is, for whether a grant applies.
- `services`: The services of the scope: where `AccessManager.CurrentUser` comes from, the application's `ICurrentUser`, and the storage package's read of the tenants to visit.

**Exceptions**

- `ArgumentNullException`: An argument is null.

#### `CurrentTenant`

```csharp
public CurrentTenant<TTenantId, TSeatId> CurrentTenant { get; }
```

The tenant the current work acts in, and the seat in it. Each property reads the current flow of work when it is read. `Id` and `Seat` throw the refusal the request got. `IdOrNull` and `SeatOrNull` return `null` instead.

**Example**

```csharp
var tenant = access.CurrentTenant.Id;
var seat = access.CurrentTenant.Seat;
```

#### `BeginSystem()`

```csharp
public IDisposable BeginSystem()
```

Begins system work outside any tenant in Tenancy's own scope, `tenancy`. It is for provisioning a tenant, when no tenant exists yet, so there is no tenant to begin in and no seat whose rights could do it. Of Tenancy's managers, only provisioning accepts it. The work reads nothing inside a tenant, and is recorded as the system in Tenancy's scope. It ends when the result is disposed.

**Returns**: The work. Dispose the result to end the work. The Tenancy user from before the call is then the current user again.

**Remarks**

It is [`BeginSystem`](#beginsystemstring) with Tenancy's scope. It does what [`TenancyWork.BeginSystem<TTenantId, TSeatId>`](#beginsystemstring-1) does without a scope. The row access rules hold the work. On Postgres it runs as the toolkit's scoped system work. Under Tenancy's policies, work in the scope `tenancy` reads and writes nothing until provisioning narrows it to the tenant it makes.

**Example**

Read the signed-in user's id before the work begins. Inside it, `AccessManager.CurrentUser` reports system work and has no id. Behind `[SignedIn]`, `Id` returns the id.

```csharp
var ada = access.CurrentUser.Id;
using (access.BeginSystem())
{
    var tenant = await tenants.ProvisionAsync(
        new TenantToProvision("harbor-works", "Harbor Works", TenantShape.Hierarchical, "Harbor Works", ada),
        cancellationToken);
}
```

#### `BeginSystem(string)`

```csharp
public override IDisposable BeginSystem(string scope)
```

Begins system work outside any tenant in `scope`, such as a module's import that makes no tenant's rows. The work reads nothing inside a tenant, and is recorded as the system in its scope. It ends when the result is disposed.

**Parameters**

- `scope`: The scope of the work, such as the module's name: lower case letters, digits, `_` and `-`.

**Returns**: The work. Dispose the result to end the work. The Tenancy user from before the call is then the current user again.

**Exceptions**

- `ArgumentNullException`: `scope` is null. Nothing is begun then.
- `ArgumentException`: `scope` is not a scope. Nothing is begun then.

**Remarks**

It is the core's `AccessManager.BeginSystem` with Tenancy's user besides, system work outside every tenant. It does what [`TenancyWork.BeginSystem<TTenantId, TSeatId>`](#beginsystemstring-1) does. The row access rules hold the work. On Postgres it runs as the toolkit's scoped system work. A module's own work outside every tenant passes the module's name. Provisioning takes Tenancy's own scope, [`BeginSystem`](#beginsystem).

**Example**

```csharp
using (access.BeginSystem("imports"))
{
    await imports.ReadCatalogueAsync(cancellationToken);
}
```

#### `BeginSystemIn(TTenantId, TSeatId?, string)`

```csharp
public IDisposable BeginSystemIn(
    TTenantId tenant,
    TSeatId? actingSeat = null,
    string scope = "tenancy")
```

Begins system work inside one tenant: seeding, an import, a job per tenant, or a right your code grants after a condition. The work holds every permission in that tenant and nothing in another. The last-administrator rule still applies to it. It ends when the result is disposed.

Take the tenant, and what the work changes, from the current tenant or from your own records. Never take them from the request: system work holds every permission in the tenant, so it changes whatever the request names.

**Parameters**

- `tenant`: The tenant.
- `actingSeat`: The seat of the person who asked for the work. It is only recorded in the history, and adds no rights.
- `scope`: The scope of the work: Tenancy's own, which writes Tenancy's tables, unless a module's own work passes its name. Lower case letters, digits, `_` and `-`.

**Returns**: The work. Dispose the result to end the work. The Tenancy user from before the call is then the current user again.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. Nothing is begun then.

**Remarks**

It does what [`TenancyWork.BeginSystemIn<TTenantId, TSeatId>`](#beginsysteminttenantid-tseatid-string-1) does. The work is recorded as the system in `scope`, and `actingSeat` as who placed or granted. On Postgres it runs as the toolkit's scoped system work, a database role that cannot bypass the policies, so it reads and writes the rows of that tenant alone.

**Example**

A seat that passed a course gets the role the course gives. The seat holds no `tenancy.grants.manage`, so the handler grants the role as system work, for the calling seat and with the role from the application's own records:

```csharp
var (tenant, seat) = (access.CurrentTenant.Id, access.CurrentTenant.Seat);
using (access.BeginSystemIn(tenant, actingSeat: seat))
{
    await seats.GrantAsync(seat, course.Role, course.Unit, until: null, reason: "Course passed", cancellationToken);
}
```

#### `BeginTokenIn(TTenantId, TSeatId, string)`

```csharp
public IDisposable BeginTokenIn(TTenantId tenant, TSeatId seat, string scope)
```

Begins system work inside one tenant that answers a link carrying a token a seat made, such as a feed only its owner knows the address of. It is recorded as the token and the seat it stands for. It holds what system work in the tenant holds, so your code narrows what it reads to that seat. Begin it only once the token was checked and found to be that seat's, and the seat to be in use. It ends when the result is disposed.

**Parameters**

- `tenant`: The tenant.
- `seat`: The seat the token stands for.
- `scope`: The scope of the work, the module's name: lower case letters, digits, `_` and `-`.

**Returns**: The work. Dispose the result to end the work. The Tenancy user from before the call is then the current user again.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. Nothing is begun then.

**Remarks**

It does what [`TenancyWork.BeginTokenIn<TTenantId, TSeatId>`](#begintokeninttenantid-tseatid-string-1) does. On Postgres it runs as the toolkit's scoped system work in `scope`, as [`BeginSystemIn`](#beginsysteminttenantid-tseatid-string) does.

**Example**

A calendar feed whose address carries a token Leo made. The handler checks the token first, with the application's own records, and then reads Leo's inspections alone:

```csharp
var link = await feeds.FindByTokenAsync(token, cancellationToken) ?? throw new FeedNotFoundException();
using (access.BeginTokenIn(link.Tenant, link.Seat, scope: "inspections"))
{
    var due = await db.Inspections.Where(inspection => inspection.Inspector == link.Seat).ToListAsync(cancellationToken);
}
```

#### `BeginIntegrationIn(TTenantId, Guid, string)`

```csharp
public IDisposable BeginIntegrationIn(TTenantId tenant, Guid connection, string scope)
```

Begins system work inside one tenant for a connection to another system, such as an import from it or a call it makes. The work has the permissions of system work in the tenant. The save interceptor writes the kind `integration` and the id of the connection into `Created` and `Changed`. Before the work begins, check the credentials of a caller from outside, and check that the connection belongs to `tenant`. The work ends when the result is disposed.

**Parameters**

- `tenant`: The tenant.
- `connection`: The id of the connection. The application chooses this id and uses it to look up the name of the other system.
- `scope`: The scope of the work, such as `integrations`: lower case letters, digits, `_` and `-`.

**Returns**: The work. Dispose the result to end the work. The Tenancy user from before the call is then the current user again.

**Exceptions**

- `ArgumentException`: `connection` is empty, or `scope` is not a scope. Nothing is begun then.

**Remarks**

The method calls [`TenancyWork.BeginIntegrationIn<TTenantId, TSeatId>`](#beginintegrationinttenantid-guid-string-1). On Postgres the work runs as the toolkit's scoped system work in `scope`, as [`BeginSystemIn`](#beginsysteminttenantid-tseatid-string) does.

**Example**

A job that reads the projects of Harbor Works from another system:

```csharp
using (access.BeginIntegrationIn(connection.Tenant, connection.Id, scope: "integrations"))
{
    project.Rename(imported.Name);
    await db.SaveChangesAsync(cancellationToken);   // project.Changed.By.Kind is Integration
}
```

#### `TenantsToSweepAsync(string, CancellationToken)`

```csharp
public Task<IReadOnlyList<TTenantId>> TenantsToSweepAsync(
    string scope,
    CancellationToken cancellationToken)
```

The ids of the tenants a round of system work visits: the active and the suspended ones, in no order. A job asks this first, and then begins system work in each tenant in turn, in its own scope. The read returns ids alone, which name no person and no row. It runs on a context of its own, outside the work around it, as the system in `scope`.

**Parameters**

- `scope`: The scope of the work that asks, the module's name: lower case letters, digits, `_` and `-`.
- `cancellationToken`: Cancels the read.

**Returns**: The ids of the active and the suspended tenants.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. Nothing is read then.
- `InvalidOperationException`: No storage package registered the read: Tenancy is not registered with `AddTenancy` of `DTS.Tenancy.EntityFramework`, or of another storage package that reads the tenants.

**Example**

A nightly job closes overdue inspections in every tenant:

```csharp
foreach (var tenant in await access.TenantsToSweepAsync("inspections", cancellationToken))
{
    using (access.BeginSystemIn(tenant, scope: "inspections"))
    {
        await inspections.CloseOverdueAsync(cancellationToken);
    }
}
```

#### `In(ITenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId>, IQueryExecutor)`

```csharp
public ITenancyQueries<TTenantId, TSeatId, TUnitId, TRoleId> In(
    ITenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId> source,
    IQueryExecutor executor)
```

The access queries for the current caller over a read source that is not Entity Framework, at this moment. Over a context, ask `db.Tenancy()` instead, which `DTS.Tenancy.EntityFramework` writes for your ids.

**Parameters**

- `source`: The rows to ask over.
- `executor`: Runs the queries that answer yes or no.

**Returns**: The queries, for the caller of the current flow of work at this moment. They are composed over `source` and run by whoever runs the query they end up in.

**Exceptions**

- `ArgumentNullException`: `source` or `executor` is null.

**Example**

```csharp
var queries = access.In(readSource, executor);
var editable = await executor.ListAsync(queries.UnitsWhereIHold("projects.edit"), cancellationToken);
```

### `CurrentTenant<TTenantId, TSeatId>`

```csharp
public sealed class CurrentTenant<TTenantId, TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The tenant the current work acts in, and the seat in it. A request acts in the tenant it names, through the user's seat there. System work acts in the tenant it was begun in. Each property reads the current flow of work when it is read, so it follows every `Begin`.

```csharp
var current = access.CurrentTenant;
var board = Board.Open(BoardId.Create(), current.Id, command.Name, openedBy: current.Seat);
```

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.

**Remarks**

[`Id`](#id) and [`Seat`](#seat) throw when the work has no tenant or no seat. [`IdOrNull`](#idornull) and [`SeatOrNull`](#seatornull) return `null` in those cases.

| Member | Summary |
|---|---|
| [`IsAvailable`](#isavailable) | Whether the current work acts in a tenant: through a seat, or as system work in the tenant. |
| [`Id`](#id) | The tenant the current work acts in, for work that only makes sense inside one. |
| [`IdOrNull`](#idornull) | The tenant the current work acts in; `null` when it acts in none. |
| [`Seat`](#seat) | The seat the current work is done by: the user's seat, or for system work in the tenant the seat it acts for. |
| [`SeatOrNull`](#seatornull) | The user's seat in the tenant. |
| [`IsSystem`](#issystem) | Whether the current work is system work, in a tenant or outside any tenant. |
| [`SeatKind`](#seatkind) | The kind of the user's seat, as the seat stores it, such as [`SeatKinds.Member`](entity-framework.md#seatkinds). |
| [`InOrganization`](#inorganization) | Whether the current work acts inside the organization. |
| [`SeatLicenceIn(TenancyCatalogue)`](#seatlicenceintenancycatalogue) | The licence that the caller's seat stores, or the default licence of the kind of the seat. |

#### `IsAvailable`

```csharp
public bool IsAvailable { get; }
```

Whether the current work acts in a tenant: through a seat, or as system work in the tenant.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

**Example**

A read that returns nothing outside a tenant, where [`Id`](#id) would throw:

```csharp
if (!access.CurrentTenant.IsAvailable)
{
    return [];
}
```

#### `Id`

```csharp
public TTenantId Id { get; }
```

The tenant the current work acts in, for work that only makes sense inside one. It reads nothing from the database. A user who is nobody gets the refusal that tenant selection gave the request.

**Exceptions**

- `ErrorException`: The user is nobody, with the refusal tenant selection gave: `Tenancy.Tenant.Required`, `Tenancy.NotSeated`, `Tenancy.Tenant.Inactive`, `Tenancy.Seat.Suspended` or `Tenancy.Seat.Lookup-Failed`. Outside any request, `Tenancy.NotSeated`.
- `InvalidOperationException`: The work is system work outside any tenant, or the current user was made with other id types.

**Example**

```csharp
var settings = await tenants.LoadRequiredAsync(access.CurrentTenant.Id, cancellationToken);
```

#### `IdOrNull`

```csharp
public TTenantId? IdOrNull { get; }
```

The tenant the current work acts in; `null` when it acts in none.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

#### `Seat`

```csharp
public TSeatId Seat { get; }
```

The seat the current work is done by: the user's seat, or for system work in the tenant the seat it acts for. It reads nothing from the database. A user who is nobody gets the refusal [`Id`](#id) gives.

**Exceptions**

- `ErrorException`: The user is nobody, with the refusal [`Id`](#id) gives: `Tenancy.Tenant.Required`, `Tenancy.NotSeated`, `Tenancy.Tenant.Inactive`, `Tenancy.Seat.Suspended` or `Tenancy.Seat.Lookup-Failed`. Outside any request, `Tenancy.NotSeated`.
- `InvalidOperationException`: The work is system work that acts for no seat: begin it with the overload of `BeginSystemIn` that takes a seat. Or the work is system work outside any tenant, or the current user was made with other id types.

**Example**

```csharp
board.AddMember(command.Seat, command.Role, MemberPeriod.Open(now), now, addedBy: access.CurrentTenant.Seat);
```

#### `SeatOrNull`

```csharp
public TSeatId? SeatOrNull { get; }
```

The user's seat in the tenant. For system work in the tenant, the seat it acts for, which is only recorded in the history and gives no permissions; `null` when it acts for none. `null` as well when the work acts in no tenant.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

#### `IsSystem`

```csharp
public bool IsSystem { get; }
```

Whether the current work is system work, in a tenant or outside any tenant.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

#### `SeatKind`

```csharp
public string? SeatKind { get; }
```

The kind of the user's seat, as the seat stores it, such as [`SeatKinds.Member`](entity-framework.md#seatkinds). `null` for system work and for nobody.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

#### `InOrganization`

```csharp
public bool InOrganization { get; }
```

Whether the current work acts inside the organization. True for a seat of a kind inside it and for system work. False for a seat of a kind outside it and for nobody.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

**Example**

A handler that returns less to a seat outside the organization:

```csharp
if (!access.CurrentTenant.InOrganization)
{
    return [];
}
```

#### `SeatLicenceIn(TenancyCatalogue)`

```csharp
public SeatLicence? SeatLicenceIn(TenancyCatalogue catalogue)
```

The licence that the caller's seat stores, or the default licence of the kind of the seat. The method returns `null` for a seat of a kind without licences, for system work and for a caller without a seat.

**Parameters**

- `catalogue`: The catalogue with the licences of each kind of seat.

**Exceptions**

- `InvalidOperationException`: The current user has the id types of another Tenancy registration.

**Example**

```csharp
var licence = access.CurrentTenant.SeatLicenceIn(catalogue)?.Name;
```

### `ITenantsToSweep<TTenantId>`

```csharp
public interface ITenantsToSweep<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

Reads the tenants a round of system work visits, for [`TenancyAccessManager.TenantsToSweepAsync`](#tenantstosweepasyncstring-cancellationtoken). The storage package implements it and registers it with its `AddTenancy`. An application asks the access manager, not this.

**Type parameters**

- `TTenantId`: The application's tenant id.

| Member | Summary |
|---|---|
| [`TenantsToSweepAsync(string, CancellationToken)`](#tenantstosweepasyncstring-cancellationtoken-1) | The ids of the active and the suspended tenants, in no order. |

#### `TenantsToSweepAsync(string, CancellationToken)`

```csharp
Task<IReadOnlyList<TTenantId>> TenantsToSweepAsync(
    string scope,
    CancellationToken cancellationToken)
```

The ids of the active and the suspended tenants, in no order. The read is no seat's and no tenant's: it runs on its own, outside the work around it, as the system in `scope`.

**Parameters**

- `scope`: The scope of the work that asks: lower case letters, digits, `_` and `-`.
- `cancellationToken`: Cancels the read.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. Nothing is read then.

## Users

Namespace `DTS.Tenancy.Access`.

### `TenancyUser<TTenantId, TSeatId>`

```csharp
public sealed record TenancyUser<TTenantId, TSeatId> : ITenancyUser
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Who is asking Tenancy, with the application's ids. Tenancy never takes this from what a caller sends: a seat is found through the caller's verified identity, and system work is begun on purpose with [`TenancyWork`](#tenancywork).

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| `static TenancyUser<TTenantId, TSeatId> System { get; }` | System work outside any tenant: provisioning only. Recorded as the system, in Tenancy's own scope. |
| `TenancyUserKind Kind { get; }` | Which kind of user this is. |
| `TTenantId? Tenant { get; }` | The tenant a seat or system work in a tenant acts in. |
| `TSeatId? Seat { get; }` | The caller's seat; for system work in a tenant, the seat it acts for, if any, which is only recorded as who placed or granted something and gives no rights of its own. |
| `string? Refusal { get; }` | For [`TenancyUserKind.Nobody`](#tenancyuserkind), the refusal code that says why; otherwise `null`. |
| `TenancyActor<TSeatId>? Actor { get; }` | The actor of a change by this user. A seat is recorded as itself. System work is recorded as the system with its scope, or as the operator, the token or the integration that [`TenancyWork`](#tenancywork) began it for. System work that the member service of Membership begins to save a request of a seat is recorded as that seat. `null` when the caller is nobody ([`TenancyUserKind.Nobody`](#tenancyuserkind)). Such a caller cannot save a change. An event log's rows, the columns of [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid) and the records of Tenancy all take their actor from [`Actor`](#tenancyuserttenantid-tseatid), so they record the same actor. |
| `TTenantId? NamedTenant { get; }` | The tenant an operator's request names, as tenant selection found it: where a command marked `[Operator(Tenant = OperatorTenant.FromRequest)]` acts, and what a `[ForTenant]` member is held to. `null` for every other caller. The operator holds nothing there, and the caller is nobody. |
| `string? SeatKind { get; }` | The kind of the caller's seat, as the seat stores it, for a seat; `null` for every other caller, system work included. |
| `bool InOrganization { get; }` | Whether the caller acts inside the organization: a seat of a kind inside it, and system work, which acts inside every part of it. False for a seat of a kind outside it, and for nobody. |
| [`SupportSession`](#supportsession) | The id of the support session in which an operator reads what the seat reads. |
| `string? SupportSessionOrNull { get; }` | The id of the support session in which an operator reads what the seat reads, or `null` for every other caller. A caller with a support session changes nothing. |
| [`SeatLicenceIn(TenancyCatalogue)`](#seatlicenceintenancycatalogue-1) | The licence that the caller's seat stores, or the default licence of the kind of the seat. |
| [`Nobody(string)`](#nobodystring) | Nobody Tenancy lets in, and why. |
| [`OperatorNaming(TTenantId)`](#operatornamingttenantid) | One of the application's operators, whose request names `tenant`. |
| [`InSeat(TTenantId, TSeatId, string, bool, string?)`](#inseatttenantid-tseatid-string-bool-string) | A person, through their seat in a tenant. |
| [`InSupportOf(TTenantId, TSeatId, Guid, string, string, bool, string?)`](#insupportofttenantid-tseatid-guid-string-string-bool-string) | An operator in a support session, who reads what the seat reads and changes nothing. |
| [`SystemIn(TTenantId, TSeatId?)`](#systeminttenantid-tseatid) | System work inside one tenant, holding every permission there. |
| [`SystemIn(TTenantId, TenancyActor<TSeatId>)`](#systeminttenantid-tenancyactortseatid) | System work inside one tenant, holding every permission there, recorded as `actor`: the system in a scope of its own, an operator the work is carried out for, or the token a link carried. |
| [`SystemBy(TenancyActor<TSeatId>)`](#systembytenancyactortseatid) | System work outside any tenant, recorded as `actor`: an operator a tenant is provisioned for. |

#### `SupportSession`

```csharp
public string SupportSession { get; }
```

The id of the support session in which an operator reads what the seat reads.

**Exceptions**

- `ErrorException`: The caller has no support session (`Tenancy.Support.Required`).

#### `SeatLicenceIn(TenancyCatalogue)`

```csharp
public SeatLicence? SeatLicenceIn(TenancyCatalogue catalogue)
```

The licence that the caller's seat stores, or the default licence of the kind of the seat. The method returns `null` for a seat of a kind without licences, and for a caller without a seat.

**Parameters**

- `catalogue`: The catalogue with the licences of each kind of seat.

#### `Nobody(string)`

```csharp
public static TenancyUser<TTenantId, TSeatId> Nobody(string refusal)
```

Nobody Tenancy lets in, and why.

**Parameters**

- `refusal`: One of the codes of [`TenancyRefusals`](refusals.md#tenancyrefusals), such as [`TenancyRefusals.NotSeated`](refusals.md#tenancyrefusals).

**Exceptions**

- `ArgumentException`: `refusal` is not one of Tenancy's codes.

#### `OperatorNaming(TTenantId)`

```csharp
public static TenancyUser<TTenantId, TSeatId> OperatorNaming(TTenantId tenant)
```

One of the application's operators, whose request names `tenant`. To Tenancy the caller is nobody, refused as a person without a seat there. The tenant is kept as [`NamedTenant`](#tenancyuserttenantid-tseatid). Tenant selection answers it for an operator's token role.

**Parameters**

- `tenant`: The tenant the request names.

#### `InSeat(TTenantId, TSeatId, string, bool, string?)`

```csharp
public static TenancyUser<TTenantId, TSeatId> InSeat(
    TTenantId tenant,
    TSeatId seat,
    string kind = "member",
    bool inOrganization = true,
    string? licence = null)
```

A person, through their seat in a tenant.

**Parameters**

- `tenant`: The tenant.
- `seat`: The person's seat in it.
- `kind`: The seat's kind, as the seat stores it. Tenant selection passes the stored one. Left out, the kind of an application that declares none, [`SeatKinds.Member`](entity-framework.md#seatkinds).
- `inOrganization`: Whether the seat's kind is inside the organization, as the seat stores it. Tenant selection passes the stored one.
- `licence`: The name of the seat's licence, as the seat stores it, or `null` for the default licence of its kind.

#### `InSupportOf(TTenantId, TSeatId, Guid, string, string, bool, string?)`

```csharp
public static TenancyUser<TTenantId, TSeatId> InSupportOf(
    TTenantId tenant,
    TSeatId seat,
    Guid operatorIdentity,
    string session,
    string kind = "member",
    bool inOrganization = true,
    string? licence = null)
```

An operator in a support session, who reads what the seat reads and changes nothing. The actor is the operator. Tenant selection makes this user for a live session.

**Parameters**

- `tenant`: The tenant of the seat.
- `seat`: The seat that gave the consent.
- `operatorIdentity`: The verified identity of the operator.
- `session`: The id of the session.
- `kind`: The seat's kind, as the seat stores it.
- `inOrganization`: Whether the seat's kind is inside the organization, as the seat stores it.
- `licence`: The name of the seat's licence, as the seat stores it, or `null` for the default licence of its kind.

**Exceptions**

- `ArgumentException`: `session` is empty.

#### `SystemIn(TTenantId, TSeatId?)`

```csharp
public static TenancyUser<TTenantId, TSeatId> SystemIn(TTenantId tenant, TSeatId? actingSeat = null)
```

System work inside one tenant, holding every permission there. Recorded as the system, in Tenancy's own scope.

**Parameters**

- `tenant`: The tenant.
- `actingSeat`: The seat the work is done for, recorded as who placed or granted; it adds no rights.

#### `SystemIn(TTenantId, TenancyActor<TSeatId>)`

```csharp
public static TenancyUser<TTenantId, TSeatId> SystemIn(
    TTenantId tenant,
    TenancyActor<TSeatId> actor)
```

System work inside one tenant, holding every permission there, recorded as `actor`: the system in a scope of its own, an operator the work is carried out for, or the token a link carried. The seat the actor names, if any, is the seat the work is done for. [`TenancyWork`](#tenancywork) begins such a user together with the toolkit's own, which is how work is meant to begin it.

**Parameters**

- `tenant`: The tenant.
- `actor`: Who the work is recorded as: any kind but a seat, which acts through its own seat. Made with [`TenancyActor.OfSystem`](#ofsystemstring-tseatid), [`TenancyActor.OfOperator`](#ofoperatorguid-string) or [`TenancyActor.OfToken`](#oftokentseatid-string), which name each kind in full.

**Exceptions**

- `ArgumentException`: `actor` is a seat, an operator without an identity, a token without a seat, or an integration without a connection. The exception also occurs for an actor without a scope.

#### `SystemBy(TenancyActor<TSeatId>)`

```csharp
public static TenancyUser<TTenantId, TSeatId> SystemBy(TenancyActor<TSeatId> actor)
```

System work outside any tenant, recorded as `actor`: an operator a tenant is provisioned for. It only provisions, as [`System`](#tenancyuserttenantid-tseatid) does.

**Parameters**

- `actor`: Who the work is recorded as: any kind but a seat, which is in a tenant.

**Exceptions**

- `ArgumentException`: `actor` is a seat, an operator without an identity, a token without a seat, or an integration without a connection. The exception also occurs for an actor without a scope.

### `ITenancyUser`

```csharp
public interface ITenancyUser
```

A [`TenancyUser<TTenantId, TSeatId>`](#tenancyuserttenantid-tseatid) without its id types, for code that cannot name them: a query filter that only compares the tenant, and the save check.

| Member | Summary |
|---|---|
| `TenancyUserKind Kind { get; }` | Which kind of user this is. |
| `object? TenantId { get; }` | The tenant a seat or system work in a tenant acts in, boxed; `null` for the others. |
| `object? SeatId { get; }` | The caller's seat, or the seat system work acts for, boxed; `null` when there is none. |
| `string? Refusal { get; }` | For [`TenancyUserKind.Nobody`](#tenancyuserkind), the refusal code that says why; otherwise `null`. |
| `ITenancyActor? Actor { get; }` | Who a change this user makes is recorded as, without its id type; `null` for nobody, who changes nothing. |
| [`SupportSession`](#supportsession-1) | The id of the support session in which an operator reads what the seat reads. |
| `string? SupportSessionOrNull { get; }` | The id of the support session in which an operator reads what the seat reads, or `null` for every other caller. A caller with a support session changes nothing. |

#### `SupportSession`

```csharp
string SupportSession { get; }
```

The id of the support session in which an operator reads what the seat reads.

**Exceptions**

- `ErrorException`: The caller has no support session (`Tenancy.Support.Required`).

### `TenancyUsers`

```csharp
public static class TenancyUsers
```

The Tenancy user of the current flow of work, which every service, access question and tenant filter reads. It is kept apart from the toolkit's current user, `ICurrentUser`: that one says which person or which system is calling, this one which seat in which tenant, and system work there is never system work here.

It is stored without its id types, so a query filter that only compares the tenant can read it without knowing the application's classes. It follows the flow the way an `AsyncLocal<T>` does: into awaited calls and tasks started inside, not back out.

Nothing makes a user up. Outside any scope there is none, which every reader treats as nobody: [`TenantSelection<TTenantId, TSeatId>`](#tenantselectionttenantid-tseatid) begins a seat for a request, and [`TenancyWork`](#tenancywork) begins system work on purpose.

| Member | Summary |
|---|---|
| `static ITenancyUser? Ambient { get; }` | The user [`Begin`](#beginitenancyuser) made current for this flow of work, or `null` outside any. |
| [`Begin(ITenancyUser)`](#beginitenancyuser) | Makes `user` the Tenancy user for everything that runs until the result is disposed, and then the one before it again. |
| [`BeginNone()`](#beginnone) | Makes nobody the Tenancy user for everything that runs until the result is disposed, and then the one before it again: what runs inside acts in no tenant, whatever the flow of work around it began, as it would outside any scope. |
| [`BeginNobody(string)`](#beginnobodystring) | Makes nobody the Tenancy user until the result is disposed, with `refusal` as the refusal code. |
| [`Current()`](#current) | The current user with the application's ids; nobody, refused as not seated, outside any scope. |
| [`CurrentTenantOrNull()`](#currenttenantornull) | The tenant the current user acts in, boxed, for a seat or system work in a tenant; `null` for nobody and for system work outside any tenant, which a tenant filter then matches with nothing. |

#### `Begin(ITenancyUser)`

```csharp
public static IDisposable Begin(ITenancyUser user)
```

Makes `user` the Tenancy user for everything that runs until the result is disposed, and then the one before it again. Scopes nest.

**Exceptions**

- `ArgumentNullException`: `user` is null.

#### `BeginNone()`

```csharp
public static IDisposable BeginNone()
```

Makes nobody the Tenancy user for everything that runs until the result is disposed, and then the one before it again: what runs inside acts in no tenant, whatever the flow of work around it began, as it would outside any scope. For a read that is no seat's and no tenant's, made in the middle of somebody's work: the tenant of the user around it must not travel with it.

#### `BeginNobody(string)`

```csharp
public static IDisposable BeginNobody(string refusal)
```

Makes nobody the Tenancy user until the result is disposed, with `refusal` as the refusal code. Code that has no id types, such as the middleware `UseTenantSelection`, uses this method. [`Current<TTenantId, TSeatId>`](#current) returns [`TenancyUser.Nobody`](#nobodystring) with the same refusal code.

**Parameters**

- `refusal`: One of the codes of [`TenancyRefusals`](refusals.md#tenancyrefusals), such as [`TenancyRefusals.SeatLookupFailed`](refusals.md#tenancyrefusals).

**Exceptions**

- `ArgumentException`: `refusal` is not one of Tenancy's codes.

#### `Current()`

```csharp
public static TenancyUser<TTenantId, TSeatId> Current<TTenantId, TSeatId>()
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The current user with the application's ids; nobody, refused as not seated, outside any scope. An application asks the access manager its code takes, `access.CurrentTenant`, which reads this closed over its ids. Code that needs only what kind of user it is reads [`Ambient`](#tenancyusers), which needs no id: none there is nobody, not seated.

**Exceptions**

- `InvalidOperationException`: The current user was made with other id types: two Tenancy registrations with different ids.

#### `CurrentTenantOrNull()`

```csharp
public static object? CurrentTenantOrNull()
```

The tenant the current user acts in, boxed, for a seat or system work in a tenant; `null` for nobody and for system work outside any tenant, which a tenant filter then matches with nothing.

### `TenancyWork`

```csharp
public static class TenancyWork
```

The ways system power in Tenancy is meant to be begun. Nothing becomes system work in Tenancy by itself, whatever the toolkit's current user says. A person reaches Tenancy through a seat, and system work is begun here, on purpose. Each method begins Tenancy's user together with the toolkit's scoped system work.

```csharp
using (TenancyWork.BeginSystemIn(tenant, actingSeat))
{
    await seats.PlaceAsync(seat, unit, primary: true, cancellationToken);
}
```

Every method is generic over the application's tenant and seat ids. C# infers both where both are arguments, as above. Where one is not, as for [`BeginSystem<TTenantId, TSeatId>`](#beginsystemstring-1) or system work in a tenant for no seat, the ids are written: `TenancyWork.BeginSystemIn<TenantId, SeatId>(tenant)`. An application calls the same methods closed over its ids on the access manager its code takes, `access.BeginSystem()` and `access.BeginSystemIn(tenant)` ([`TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>`](#tenancyaccessmanagerttenantid-tseatid-tunitid-troleid)), and writes no id. Its `BeginSystem(scope)` overrides the core's, so system work begun with it always says it is outside every tenant. The core's `BeginSystemBypassingRowAccess()` begins no Tenancy user.

Who may send a request is not what its handler runs with. A handler that provisions a tenant begins system work here itself, in trusted code, whatever its request requires: `[AllowAnonymous]` for a registration form anyone may fill in, `[SignedIn]` for a signed-in user who registers an organization. A tool only the application runs is trusted code itself: it begins the work here and calls the service, or sends its request inside it. The requirement decides who gets as far as the handler; what the work may then do is what is begun here, and nothing of the caller's. System work is no requirement a request declares: it is this scope, and once its result is disposed the user before it is current again.

Each method begins two things, and ends both when its result is disposed. The Tenancy user says in which tenant the work acts. The toolkit's scoped system work, the core's `AccessManager.BeginSystem(scope)`, says what kind of work it is. Keeping them in one scope keeps them from drifting apart. None of them begins the system work that no row access rule holds, the core's `BeginSystemBypassingRowAccess()`. System work in a tenant must stay inside that tenant. On Postgres scoped system work runs as a role that cannot bypass the policies, and the tenant reaches them next to it. Tenancy's own policies come with `DTS.Tenancy.Postgres`.

They are not the only way. [`TenancyUsers.Begin`](#beginitenancyuser) with a user made by [`TenancyUser.System`](#tenancyuserttenantid-tseatid), `SystemIn` or `SystemBy` begins Tenancy's user alone, a handle for tests and for code that begins the toolkit's current user itself. It leaves the toolkit's current user, and so the role the database runs as, as it is.

Each method also sets the actor of the work ([`TenancyUser.Actor`](#tenancyuserttenantid-tseatid)). [`BeginTokenIn<TTenantId, TSeatId>`](#begintokeninttenantid-tseatid-string-1) records a link's token, and [`BeginIntegrationIn<TTenantId, TSeatId>`](#beginintegrationinttenantid-guid-string-1) records a connection to another system. The other methods record the system with its scope.

An operator's work is begun by none of them. A command marked [`OperatorAttribute`](#operatorattribute) runs as operator work. The access check begins it around the handler, recorded as the operator who sent the command. Nothing else begins it, so no code can record work as an operator who did not ask for it.

| Member | Summary |
|---|---|
| `SystemScope = "tenancy"` | The scope of Tenancy's own system work. Under the policies of `DTS.Tenancy.Postgres`, only work in this scope writes Tenancy's tables; work in another scope may read them. |
| [`BeginSystem(string)`](#beginsystemstring-1) | Begins system work outside any tenant, for provisioning a tenant. |
| [`BeginSystemIn(TTenantId, TSeatId?, string)`](#beginsysteminttenantid-tseatid-string-1) | Begins system work inside one tenant, such as an import or seeding: it holds every permission there, and nothing in any other tenant. |
| [`BeginSystemIn(TTenantId, TSeatId, string)`](#beginsysteminttenantid-tseatid-string-2) | Begins system work inside one tenant for a seat: [`BeginSystemIn<TTenantId, TSeatId>`](#beginsysteminttenantid-tseatid-string-1) with the seat given, so C# infers both ids from the arguments and the call names neither, `TenancyWork.BeginSystemIn(tenant, seat, "projects")`, in a module that sees only the ids as much as in one that sees the classes. |
| [`BeginTokenIn(TTenantId, TSeatId, string)`](#begintokeninttenantid-tseatid-string-1) | Begins system work inside one tenant that answers a link carrying a token a seat made, such as a feed only its owner knows the address of: the users of [`BeginSystemIn<TTenantId, TSeatId>`](#beginsysteminttenantid-tseatid-string-1) in the module's own scope, recorded as the token and the seat it stands for. |
| [`BeginIntegrationIn(TTenantId, Guid, string)`](#beginintegrationinttenantid-guid-string-1) | Begins system work inside one tenant for a connection to another system, such as an import from it or a call it makes. |

#### `BeginSystem(string)`

```csharp
public static IDisposable BeginSystem<TTenantId, TSeatId>(string scope = "tenancy")
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Begins system work outside any tenant, for provisioning a tenant. It reads nothing inside one: every tenant filter matches nothing for it. The toolkit's current user is scoped system work in `scope`, [`SystemScope`](#tenancywork) by default, which under the policies of `DTS.Tenancy.Postgres` reads and writes nothing until provisioning narrows it to the tenant it makes. The work is recorded as the system in that scope.

**Parameters**

- `scope`: The scope of the system work: lower case letters, digits, `_` and `-`.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. No work is begun then.

#### `BeginSystemIn(TTenantId, TSeatId?, string)`

```csharp
public static IDisposable BeginSystemIn<TTenantId, TSeatId>(
    TTenantId tenant,
    TSeatId? actingSeat = null,
    string scope = "tenancy")
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Begins system work inside one tenant, such as an import or seeding: it holds every permission there, and nothing in any other tenant. The last-administrator rule still applies to it.

Work that calls Tenancy's services keeps the default scope. A module's own system work in a tenant, that only reads Tenancy's rows next to its own, passes the module's name instead, and then cannot write Tenancy's tables under the policies of `DTS.Tenancy.Postgres`.

**Parameters**

- `tenant`: The tenant.
- `actingSeat`: The seat the work is done for, recorded as who placed or granted; it adds no rights.
- `scope`: The scope of the system work: lower case letters, digits, `_` and `-`.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. No work is begun then.

#### `BeginSystemIn(TTenantId, TSeatId, string)`

```csharp
public static IDisposable BeginSystemIn<TTenantId, TSeatId>(
    TTenantId tenant,
    TSeatId actingSeat,
    string scope = "tenancy")
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Begins system work inside one tenant for a seat: [`BeginSystemIn<TTenantId, TSeatId>`](#beginsysteminttenantid-tseatid-string-1) with the seat given, so C# infers both ids from the arguments and the call names neither, `TenancyWork.BeginSystemIn(tenant, seat, "projects")`, in a module that sees only the ids as much as in one that sees the classes. A seat that may be missing, a `TSeatId?`, goes to that one.

It yields to that one wherever both apply, which is wherever the type arguments are written: there a bare `default` for the seat would otherwise make an empty id the seat the work is recorded for, where it has always meant no seat, as it does for `access.BeginSystemIn(tenant, default)`. Where they are inferred, this is the only one that applies.

**Parameters**

- `tenant`: The tenant.
- `actingSeat`: The seat the work is done for, recorded as who placed or granted; it adds no rights.
- `scope`: The scope of the system work: lower case letters, digits, `_` and `-`.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. No work is begun then.

#### `BeginTokenIn(TTenantId, TSeatId, string)`

```csharp
public static IDisposable BeginTokenIn<TTenantId, TSeatId>(
    TTenantId tenant,
    TSeatId seat,
    string scope)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Begins system work inside one tenant that answers a link carrying a token a seat made, such as a feed only its owner knows the address of: the users of [`BeginSystemIn<TTenantId, TSeatId>`](#beginsysteminttenantid-tseatid-string-1) in the module's own scope, recorded as the token and the seat it stands for.

It is system work, not the seat: it holds what system work in the tenant holds, so the module that begins it narrows what it reads to that seat itself. Begin it only once the token was checked and found to be that seat's, and the seat to be in use.

**Parameters**

- `tenant`: The tenant.
- `seat`: The seat the token stands for.
- `scope`: The scope of the system work, the module's name: lower case letters, digits, `_` and `-`.

**Exceptions**

- `ArgumentException`: `scope` is not a scope. No work is begun then.

#### `BeginIntegrationIn(TTenantId, Guid, string)`

```csharp
public static IDisposable BeginIntegrationIn<TTenantId, TSeatId>(
    TTenantId tenant,
    Guid connection,
    string scope)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Begins system work inside one tenant for a connection to another system, such as an import from it or a call it makes. The save interceptor writes the kind `integration` and the id of the connection into `Created` and `Changed`. On Postgres the work runs as the toolkit's scoped system work in `scope`, as [`BeginSystemIn<TTenantId, TSeatId>`](#beginsysteminttenantid-tseatid-string-1) does.

The work has the permissions of system work in the tenant. Before the work begins, check the credentials of a caller from outside, and check that the connection belongs to `tenant`.

**Parameters**

- `tenant`: The tenant.
- `connection`: The id of the connection. The application chooses this id and uses it to look up the name of the other system.
- `scope`: The scope of the system work, such as `integrations`: lower case letters, digits, `_` and `-`.

**Exceptions**

- `ArgumentException`: `connection` is empty, or `scope` is not a scope. No work is begun then.

### `TenancyOperatorTokenRoles`

```csharp
public sealed class TenancyOperatorTokenRoles
```

The token roles of the application's operators, as Tenancy was registered with them (`TenancyOptions.OperatorTokenRoles`), for code that cannot name the application's id types: a start-up check that compares them with what the database has. Registered once, by `AddTenancy`.

| Member | Summary |
|---|---|
| [`TenancyOperatorTokenRoles(IEnumerable<string>)`](#tenancyoperatortokenrolesienumerablestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<string> TokenRoles { get; }` | The operators' token roles, each once, in ordinal order. Empty for an application without operators. |

#### `TenancyOperatorTokenRoles(IEnumerable<string>)`

```csharp
public TenancyOperatorTokenRoles(IEnumerable<string> tokenRoles)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `tokenRoles`: The operators' token roles, as the tokens spell them.

### `TenancyUserKind`

```csharp
public enum TenancyUserKind
```

Who is asking Tenancy, as Tenancy sees it.

| Member | Summary |
|---|---|
| `Nobody = 0` | Nobody Tenancy lets in: no tenant named, no seat in it, or a seat or tenant that is not active. Holds nothing and changes nothing; [`ITenancyUser.Refusal`](#itenancyuser) says why. |
| `Seat = 1` | A person, through a seat that is active, in a tenant that is too. Holds what the seat's roles grant. |
| `SystemInTenant = 2` | System work inside one tenant, such as an import, seeding or an operator's command. Holds every permission in that tenant and nothing in any other. |
| `System = 3` | System work outside any tenant. It only provisions tenants; it reads and changes nothing inside one. |

## Actors

Namespace `DTS.Tenancy.Access`.

### `TenancyActor<TSeatId>`

```csharp
public readonly record struct TenancyActor<TSeatId> : ITenancyActor
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Who made a change Tenancy records. The actor holds only ids: a seat, an operator's verified identity, an integration's connection, or the scope of system work. The actor holds no name and no address.

Make one with [`OfSeat`](#ofseattseatid), [`OfOperator`](#ofoperatorguid-string), [`OfSystem`](#ofsystemstring-tseatid), [`OfToken`](#oftokentseatid-string) or [`OfIntegration`](#ofintegrationguid-string). Each method takes the ids that its kind needs, for example `OfIntegration(connection, scope)`. The Tenancy user carries the actor of the work it stands for ([`TenancyUser.Actor`](#tenancyuserttenantid-tseatid)), so no code computes the actor. A request carries the actor of its seat, and [`TenancyWork`](#tenancywork) sets the actor of the work it begins.

Every domain event of Tenancy has the actor of its caller in the property `By`. A stored or published event therefore includes the actor of the change.

**Type parameters**

- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`TenancyActor(TenancyActorKind, TSeatId?, Guid?, string?, Guid?)`](#tenancyactortenancyactorkind-tseatid-guid-string-guid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TenancyActorKind Kind { get; init; }` | What kind of actor it is. |
| `TSeatId? Seat { get; init; }` | The seat that acted, the seat that a token stands for, or the seat that system work is done for. In the last two cases the seat did not act. |
| `Guid? Operator { get; init; }` | An operator's verified identity. |
| `string? Scope { get; init; }` | The scope that system work runs in. |
| `Guid? Connection { get; init; }` | The id of the connection to another system that an integration's work runs for. |
| [`OfSeat(TSeatId)`](#ofseattseatid) | A person, through `seat`. |
| [`OfOperator(Guid, string)`](#ofoperatorguid-string) | An operator of the application, by the verified identity they signed in with, in the scope of the work that carries out what they asked. |
| [`OfSystem(string, TSeatId?)`](#ofsystemstring-tseatid) | System work in `scope`. |
| [`OfToken(TSeatId, string)`](#oftokentseatid-string) | A link with a token that `seat` made. |
| [`OfIntegration(Guid, string)`](#ofintegrationguid-string) | A connection to another system, in the scope of the work that reads from it or writes to it. |
| [`ToRecorded()`](#torecorded) | The actor as a row keeps it, in the columns of [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid). |
| [`ToActedBy()`](#toactedby) | The toolkit's own `ActedBy`: `seat` with the seat's id, `operator` with the identity, `token` with the seat's id, `integration` with the connection's id, and `system` with no id. |

#### `TenancyActor(TenancyActorKind, TSeatId?, Guid?, string?, Guid?)`

```csharp
public TenancyActor(
    TenancyActorKind Kind,
    TSeatId? Seat = null,
    Guid? Operator = null,
    string? Scope = null,
    Guid? Connection = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Kind`: What kind of actor it is.
- `Seat`: The seat that acted, the seat that a token stands for, or the seat that system work is done for. In the last two cases the seat did not act.
- `Operator`: An operator's verified identity.
- `Scope`: The scope that system work runs in.
- `Connection`: The id of the connection to another system that an integration's work runs for.

#### `OfSeat(TSeatId)`

```csharp
public static TenancyActor<TSeatId> OfSeat(TSeatId seat)
```

A person, through `seat`.

#### `OfOperator(Guid, string)`

```csharp
public static TenancyActor<TSeatId> OfOperator(Guid identity, string scope)
```

An operator of the application, by the verified identity they signed in with, in the scope of the work that carries out what they asked. An operator holds no seat, so there is none to name.

**Parameters**

- `identity`: The operator's verified identity.
- `scope`: The scope of the work that acts for them.

**Exceptions**

- `ArgumentException`: `identity` is empty, or `scope` is blank.

#### `OfSystem(string, TSeatId?)`

```csharp
public static TenancyActor<TSeatId> OfSystem(string scope, TSeatId? forSeat = null)
```

System work in `scope`.

**Parameters**

- `scope`: The scope it runs in.
- `forSeat`: The seat that the system work is done for, or `null`. The record keeps the seat next to the scope. The actor is the system.

**Exceptions**

- `ArgumentException`: `scope` is blank.

#### `OfToken(TSeatId, string)`

```csharp
public static TenancyActor<TSeatId> OfToken(TSeatId seat, string scope)
```

A link with a token that `seat` made. The work that handles the link runs in `scope`.

**Parameters**

- `seat`: The seat the token stands for.
- `scope`: The scope of the work that handles the link.

**Exceptions**

- `ArgumentException`: `scope` is blank.

#### `OfIntegration(Guid, string)`

```csharp
public static TenancyActor<TSeatId> OfIntegration(Guid connection, string scope)
```

A connection to another system, in the scope of the work that reads from it or writes to it.

**Parameters**

- `connection`: The connection's id, which the application gives it.
- `scope`: The scope of the work.

**Exceptions**

- `ArgumentException`: `connection` is empty, or `scope` is blank.

#### `ToRecorded()`

```csharp
public RecordedActor<TSeatId> ToRecorded()
```

The actor as a row keeps it, in the columns of [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid). The row keeps a seat only when the seat acted. The row keeps no seat for system work that `BeginSystemIn` begins for a seat, or for a token that stands for a seat.

#### `ToActedBy()`

```csharp
public ActedBy ToActedBy()
```

The toolkit's own `ActedBy`: `seat` with the seat's id, `operator` with the identity, `token` with the seat's id, `integration` with the connection's id, and `system` with no id. Every kind but `seat` has the scope of its work. An id is written as its value, with the invariant culture and a `Guid` as `D`. A database writes the same value as text in this form, so a policy can compare the two values.

### `ITenancyActor`

```csharp
public interface ITenancyActor
```

A [`TenancyActor<TSeatId>`](#tenancyactortseatid) without its id type, for code that does not know the id type. The save interceptor uses it to fill the columns of [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid), and the accessor uses it to give an event log the actor.

| Member | Summary |
|---|---|
| `TenancyActorKind Kind { get; }` | What kind of actor it is. |
| `object? SeatId { get; }` | The seat, boxed: a seat's own, the seat a token stands for, or the seat system work is done for; `null` when there is none. |
| `Guid? Operator { get; }` | An operator's verified identity; `null` for every other kind. |
| `Guid? Connection { get; }` | The id of the connection of an integration. `null` for every other kind. |
| `string? Scope { get; }` | The scope of system work. `null` for a seat. |
| [`ToActedBy()`](#toactedby-1) | The actor as the toolkit's own records keep it: a kind, an id and a scope. |

#### `ToActedBy()`

```csharp
ActedBy ToActedBy()
```

The actor as the toolkit's own records keep it: a kind, an id and a scope.

### `TenancyActorKind`

```csharp
public enum TenancyActorKind
```

What kind of actor made a change Tenancy records. As JSON it is the word of [`TenancyActorKinds`](#tenancyactorkinds), `seat`, `operator`, `system`, `token` or `integration`. The event log and the columns of [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid) keep the same word ([`TenancyActorKindJsonConverter`](#tenancyactorkindjsonconverter)).

| Member | Summary |
|---|---|
| `Seat = 0` | A person, through their seat. |
| `Operator = 1` | An operator of the application, named by their verified identity: never a seat of any tenant. |
| `System = 2` | System work, named by the scope it runs in. |
| `Token = 3` | A link that carries a token a seat made: the seat it stands for. |
| `Integration = 4` | A connection to another system, named by the connection's id. |

### `TenancyActorKinds`

```csharp
public static class TenancyActorKinds
```

The words for the kinds of actor that Tenancy writes into a row of an event log and into the columns of [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid). The toolkit has its kinds in `ActedByKinds`.

| Member | Summary |
|---|---|
| `Seat = "seat"` | A person, through their seat. The id is the id of the seat. |
| `Operator = "operator"` | An operator of the application. The id is the verified identity of the operator. |
| `System = "system"` | System work. It has no id, and a scope when the work was begun with one. The toolkit has this kind too. |
| `Token = "token"` | A link that carries a token. The id is the seat that the token stands for. |
| `Integration = "integration"` | A connection to another system. The id is the id of the connection. |
| [`From(TenancyActorKind)`](#fromtenancyactorkind) | The word that a record stores for `kind`. |
| [`Parse(string)`](#parsestring) | The kind that a record keeps as `word`. |

#### `From(TenancyActorKind)`

```csharp
public static string From(TenancyActorKind kind)
```

The word that a record stores for `kind`.

**Exceptions**

- `ArgumentOutOfRangeException`: `kind` is none of the five.

#### `Parse(string)`

```csharp
public static TenancyActorKind Parse(string word)
```

The kind that a record keeps as `word`.

**Exceptions**

- `ArgumentOutOfRangeException`: `word` is none of the five.

### `Recorded<TSeatId>`

```csharp
public sealed record Recorded<TSeatId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

One moment at which a row was written, and who wrote it. A class marked [`RecordsWhoChangedAttribute<TSeatId>`](entity-framework.md#recordswhochangedattributetseatid) has two: `Created` for the first save, and `Changed` for the last one that changed the row.

Tenancy's save interceptor makes a [`Recorded<TSeatId>`](#recordedtseatid) from the clock and the Tenancy user of the save. The code of an application only reads the value.

**Type parameters**

- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`Recorded(DateTimeOffset, RecordedActor<TSeatId>)`](#recordeddatetimeoffset-recordedactortseatid) | A moment and who wrote the row at that moment. |
| `DateTimeOffset At { get; }` | When the row was written, in UTC. |
| `RecordedActor<TSeatId> By { get; }` | Who wrote the row. |

#### `Recorded(DateTimeOffset, RecordedActor<TSeatId>)`

```csharp
public Recorded(DateTimeOffset at, RecordedActor<TSeatId> by)
```

A moment and who wrote the row at that moment.

**Parameters**

- `at`: When the row was written.
- `by`: Who wrote the row.

**Exceptions**

- `ArgumentNullException`: `by` is null.

### `RecordedActor<TSeatId>`

```csharp
public sealed record RecordedActor<TSeatId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Who wrote a row, as the columns of the row keep it. The columns hold ids and a scope. The columns never hold a name or an address.

| Kind | The members with a value |
|---|---|
| [`TenancyActorKind.Seat`](#tenancyactorkind) | `Seat`. |
| [`TenancyActorKind.Operator`](#tenancyactorkind) | The operator's verified identity in `Identity`, and `Scope`. |
| [`TenancyActorKind.Integration`](#tenancyactorkind) | The connection's id in `Identity`, and `Scope`. |
| [`TenancyActorKind.System`](#tenancyactorkind) and [`TenancyActorKind.Token`](#tenancyactorkind) | `Scope`. |

**Type parameters**

- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`RecordedActor(TenancyActorKind, TSeatId?, Guid?, string?)`](#recordedactortenancyactorkind-tseatid-guid-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TenancyActorKind Kind { get; init; }` | What kind of actor it is. |
| `TSeatId? Seat { get; init; }` | The seat, when a seat wrote the row. `null` for every other kind. |
| `Guid? Identity { get; init; }` | An operator's verified identity, or the id of an integration's connection. |
| `string? Scope { get; init; }` | The scope of the work that wrote the row. `null` for a seat. |

#### `RecordedActor(TenancyActorKind, TSeatId?, Guid?, string?)`

```csharp
public RecordedActor(TenancyActorKind Kind, TSeatId? Seat, Guid? Identity, string? Scope)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Kind`: What kind of actor it is.
- `Seat`: The seat, when a seat wrote the row. `null` for every other kind.
- `Identity`: An operator's verified identity, or the id of an integration's connection.
- `Scope`: The scope of the work that wrote the row. `null` for a seat.

### `TenancyActorKindJsonConverter`

```csharp
public sealed class TenancyActorKindJsonConverter : JsonConverter<TenancyActorKind>
```

Writes the kind as its word of [`TenancyActorKinds`](#tenancyactorkinds), such as `seat`. An event log keeps a stored event and never changes it. A number would change its meaning when the order of the enum members changes.

The property `TenancyActor.Kind` carries this converter in a `JsonConverterAttribute`, so the word does not depend on the enum options of the serializer. An outbox whose options write every enum by its member's name still stores `seat`, and the row of an event log keeps the same word in `ActedByKind`. The converter is public, so a serializer context that the compiler generates can name the converter.

| Member | Summary |
|---|---|
| [`Read(ref Utf8JsonReader, Type, JsonSerializerOptions)`](#readref-utf8jsonreader-type-jsonserializeroptions) | Reads and converts the JSON to type `T`. |
| [`Write(Utf8JsonWriter, TenancyActorKind, JsonSerializerOptions)`](#writeutf8jsonwriter-tenancyactorkind-jsonserializeroptions) | Writes a specified value as JSON. |

#### `Read(ref Utf8JsonReader, Type, JsonSerializerOptions)`

```csharp
public override TenancyActorKind Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options)
```

Reads and converts the JSON to type `T`.

**Parameters**

- `reader`: The reader.
- `typeToConvert`: The type to convert.
- `options`: An object that specifies serialization options to use.

**Returns**: The converted value.

**Exceptions**

- `JsonException`: The value is not one of the five words.

#### `Write(Utf8JsonWriter, TenancyActorKind, JsonSerializerOptions)`

```csharp
public override void Write(
    Utf8JsonWriter writer,
    TenancyActorKind value,
    JsonSerializerOptions options)
```

Writes a specified value as JSON.

**Parameters**

- `writer`: The writer to write to.
- `value`: The value to convert to JSON.
- `options`: An object that specifies serialization options to use.

## Tenant selection

Namespace `DTS.Tenancy.Access`.

### `ISeatDirectory<TTenantId, TSeatId>`

```csharp
public interface ISeatDirectory<TTenantId, TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Finds a person's seats by their verified identity: the one lookup that looks across tenants, and only ever for the identity asking. It also finds the tenant an operator names. Tenancy's storage implements it.

| Member | Summary |
|---|---|
| [`FindAsync(Guid, string, CancellationToken)`](#findasyncguid-string-cancellationtoken) | The identity's seat in the tenant with this slug, or `null` when there is no such tenant or no seat in it for this identity; the two are not told apart. |
| [`FindTenantAsync(string, CancellationToken)`](#findtenantasyncstring-cancellationtoken) | The tenant with this slug, in any status, or `null` when there is none. |
| [`FindSeatAsync(TTenantId, TSeatId, CancellationToken)`](#findseatasyncttenantid-tseatid-cancellationtoken) | The seat with this id in the tenant, or `null`. |
| [`AllOfAsync(Guid, CancellationToken)`](#allofasyncguid-cancellationtoken) | Every seat the identity has, in every tenant and in any status, for a tenant picker: the application's own seats, whole, each beside its tenant ([`SeatInTenant<TSeat>`](#seatintenanttseat)). |

#### `FindAsync(Guid, string, CancellationToken)`

```csharp
Task<SeatOfUser<TTenantId, TSeatId>?> FindAsync(
    Guid identity,
    string tenantSlug,
    CancellationToken cancellationToken)
```

The identity's seat in the tenant with this slug, or `null` when there is no such tenant or no seat in it for this identity; the two are not told apart.

**Parameters**

- `identity`: The verified identity, the subject of the caller's token.
- `tenantSlug`: The tenant's slug, trimmed and lowercased.
- `cancellationToken`: Cancels the lookup.

#### `FindTenantAsync(string, CancellationToken)`

```csharp
Task<TTenantId?> FindTenantAsync(string tenantSlug, CancellationToken cancellationToken)
```

The tenant with this slug, in any status, or `null` when there is none. Tenant selection asks it for an operator alone, who reads every tenant, and never for a person who may hold a seat.

**Parameters**

- `tenantSlug`: The tenant's slug, trimmed and lowercased.
- `cancellationToken`: Cancels the lookup.

#### `FindSeatAsync(TTenantId, TSeatId, CancellationToken)`

```csharp
Task<SeatOfUser<TTenantId, TSeatId>?> FindSeatAsync(
    TTenantId tenant,
    TSeatId seat,
    CancellationToken cancellationToken)
```

The seat with this id in the tenant, or `null`. Tenant selection reads the seat of a support session with this method. The default finds no seat, so a directory without this method has no support sessions.

**Parameters**

- `tenant`: The tenant.
- `seat`: The seat.
- `cancellationToken`: Cancels the lookup.

#### `AllOfAsync(Guid, CancellationToken)`

```csharp
Task<IReadOnlyList<SeatInTenant<TSeat>>> AllOfAsync<TSeat>(
    Guid identity,
    CancellationToken cancellationToken)
    where TSeat : class
```

Every seat the identity has, in every tenant and in any status, for a tenant picker: the application's own seats, whole, each beside its tenant ([`SeatInTenant<TSeat>`](#seatintenanttseat)). A seat has no name in Tenancy, so a picker shows one by what the application keeps on its seat class, such as the name it is shown by in that tenant, from the seats read here, with no statement more.

**Parameters**

- `identity`: The verified identity, the subject of the caller's token.
- `cancellationToken`: Cancels the lookup.

**Type parameters**

- `TSeat`: The application's seat class, which the storage keeps; or a class it derives from.

**Exceptions**

- `InvalidOperationException`: `TSeat` is no class the storage's seats are.

### `ISupportSessionDirectory<TTenantId, TSeatId>`

```csharp
public interface ISupportSessionDirectory<TTenantId, TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Finds the live support session of an operator. In a support session the operator reads what one seat of a tenant reads, with the consent of that seat. `DTS.Tenancy.SupportAccess.EntityFramework` implements the interface. Without an implementation the application has no support sessions.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`FindAsync(Guid, string, CancellationToken)`](#findasyncguid-string-cancellationtoken-1) | The seat of the session, or `null` when the operator has no live session with this id. |

#### `FindAsync(Guid, string, CancellationToken)`

```csharp
Task<SupportedSeat<TTenantId, TSeatId>?> FindAsync(
    Guid operatorIdentity,
    string session,
    CancellationToken cancellationToken)
```

The seat of the session, or `null` when the operator has no live session with this id.

**Parameters**

- `operatorIdentity`: The verified identity of the operator.
- `session`: The id of the session as the request sent it.
- `cancellationToken`: Cancels the lookup.

### `ITenantSelection`

```csharp
public interface ITenantSelection
```

[`TenantSelection<TTenantId, TSeatId>`](#tenantselectionttenantid-tseatid) without its id types, for the code that makes a request's Tenancy user current and needs no id to do it. A host's middleware takes the Tenancy user it is answered and begins it, and [`TenancyUsers.Begin`](#beginitenancyuser) takes any [`ITenancyUser`](#itenancyuser), so the middleware names neither of the application's ids, and reads the same in every application:

```csharp
var seat = await context.RequestServices.GetRequiredService<ITenantSelection>()
    .ResolveAsync(context.GetSupabaseUser(), context.Request.Headers["Tenant"], context.RequestAborted);
using (TenancyUsers.Begin(seat))
{
    await next(context);
}
```

`AddTenancy` registers it per scope as the very selection it registers closed over the ids, so the two answer alike, unless the host registered one of its own before, which then stays. What answers records with the ids in them, a person's own seats for a tenant picker ([`TenantSelection.SeatsOfAsync<TSeat>`](#seatsofasynccurrentusersnapshot-cancellationtoken)), is that one's alone.

| Member | Summary |
|---|---|
| [`ResolveAsync(CurrentUserSnapshot, string?, CancellationToken)`](#resolveasynccurrentusersnapshot-string-cancellationtoken) | The Tenancy user for `user` in the tenant `tenantSlug` names: its active seat there, or nobody and why, as [`TenantSelection.ResolveAsync`](#resolveasynccurrentusersnapshot-string-cancellationtoken-1) answers it. |
| [`ResolveSupportAsync(CurrentUserSnapshot, string?, string, CancellationToken)`](#resolvesupportasynccurrentusersnapshot-string-string-cancellationtoken) | The Tenancy user of an operator in a support session. |

#### `ResolveAsync(CurrentUserSnapshot, string?, CancellationToken)`

```csharp
Task<ITenancyUser> ResolveAsync(
    CurrentUserSnapshot user,
    string? tenantSlug,
    CancellationToken cancellationToken)
```

The Tenancy user for `user` in the tenant `tenantSlug` names: its active seat there, or nobody and why, as [`TenantSelection.ResolveAsync`](#resolveasynccurrentusersnapshot-string-cancellationtoken-1) answers it. Every refusal comes back as nobody, with the refusal's code; nothing is thrown for a caller Tenancy does not let in.

**Parameters**

- `user`: The caller, from `ICurrentUser`.
- `tenantSlug`: The tenant the request names, by its slug; trimmed and lowercased.
- `cancellationToken`: Cancels the lookup.

#### `ResolveSupportAsync(CurrentUserSnapshot, string?, string, CancellationToken)`

```csharp
Task<ITenancyUser> ResolveSupportAsync(
    CurrentUserSnapshot user,
    string? tenantSlug,
    string session,
    CancellationToken cancellationToken)
```

The Tenancy user of an operator in a support session. The user is the seat that gave the consent, with [`ITenancyUser.SupportSessionOrNull`](#itenancyuser) set, or nobody with [`TenancyRefusals.SupportEnded`](refusals.md#tenancyrefusals). The default has no support sessions and always returns the result of [`ResolveAsync`](#resolveasynccurrentusersnapshot-string-cancellationtoken).

**Parameters**

- `user`: The caller, from `ICurrentUser`.
- `tenantSlug`: The tenant the request names, by its slug. The seat of the session must be in this tenant.
- `session`: The id of the session that the request names.
- `cancellationToken`: Cancels the lookup.

### `TenantSelection<TTenantId, TSeatId>`

```csharp
public sealed class TenantSelection<TTenantId, TSeatId> : ITenantSelection
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Turns the toolkit's current user and the tenant a request names into a Tenancy user: the caller's active seat in that tenant, or nobody and why.

The request names the tenant by its slug only. The tenant's id and the seat's id always come from the directory, found through the caller's verified identity, so nothing a caller sends picks a seat. The toolkit's system work is nobody here: system work in Tenancy is begun on purpose with [`TenancyWork`](#tenancywork), never inherited from a request.

A host's middleware, which only makes the Tenancy user it is answered current, asks the same of [`ITenantSelection`](#itenantselection), the very instance without its id types, and names no id.

Only a signed-in user whose token carries a seated role is looked up at all, [`TenantSelectionOptions.SeatedTokenRoles`](#tenantselectionoptions): `authenticated` unless the application lists others. A user with another token role is nobody in every tenant, and is told what a person without a seat is told, so the answer says nothing about the seats their identity has. The list of a person's own seats, [`SeatsOfAsync<TSeat>`](#seatsofasynccurrentusersnapshot-cancellationtoken), follows the same rule.

An operator of the application, a user whose token carries one of `operators`, holds no seat either. The tenant its request names is looked up by its slug alone, and the answer is nobody with that tenant kept ([`TenancyUser.OperatorNaming`](#operatornamingttenantid)). A command marked `[Operator(Tenant = OperatorTenant.FromRequest)]` acts in that tenant. A request that names no tenant is nobody with `Tenancy.Tenant.Required`, and one that names a tenant nobody has is nobody with `Tenancy.NotSeated`.

| Member | Summary |
|---|---|
| [`TenantSelection(ISeatDirectory<TTenantId, TSeatId>, TenantSelectionOptions?, TenancyOperatorTokenRoles?, ISupportSessionDirectory<TTenantId, TSeatId>?)`](#tenantselectioniseatdirectoryttenantid-tseatid-tenantselectionoptions-tenancyoperatortokenroles-isupportsessiondirectoryttenantid-tseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`ResolveAsync(CurrentUserSnapshot, string?, CancellationToken)`](#resolveasynccurrentusersnapshot-string-cancellationtoken-1) | The Tenancy user for `user` in the tenant `tenantSlug` names. |
| [`ResolveSupportAsync(CurrentUserSnapshot, string?, string, CancellationToken)`](#resolvesupportasynccurrentusersnapshot-string-string-cancellationtoken-1) | The Tenancy user of an operator in a support session. |
| [`SeatsOfAsync(CurrentUserSnapshot, CancellationToken)`](#seatsofasynccurrentusersnapshot-cancellationtoken) | Every seat `user` has, in every tenant and in any status, for a tenant picker: the application's own seats, whole, each beside its tenant ([`SeatInTenant<TSeat>`](#seatintenanttseat)), so a picker shows a seat by the name the application keeps on its seat class, say, as every other answer about the seat does. |

#### `TenantSelection(ISeatDirectory<TTenantId, TSeatId>, TenantSelectionOptions?, TenancyOperatorTokenRoles?, ISupportSessionDirectory<TTenantId, TSeatId>?)`

```csharp
public TenantSelection(
    ISeatDirectory<TTenantId, TSeatId> seats,
    TenantSelectionOptions? options = null,
    TenancyOperatorTokenRoles? operators = null,
    ISupportSessionDirectory<TTenantId, TSeatId>? support = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `seats`: Finds the caller's seats, and the tenant an operator names.
- `options`: Which token roles are seated; signed-in users with the role `authenticated` when left out.
- `operators`: Which token roles are operators'; none when left out.
- `support`: Finds the support session of an operator. Without a support session directory, tenant selection refuses every support session.

#### `ResolveAsync(CurrentUserSnapshot, string?, CancellationToken)`

```csharp
public Task<TenancyUser<TTenantId, TSeatId>> ResolveAsync(
    CurrentUserSnapshot user,
    string? tenantSlug,
    CancellationToken cancellationToken)
```

The Tenancy user for `user` in the tenant `tenantSlug` names. Every refusal comes back as nobody, with the refusal's code; nothing is thrown for a caller Tenancy does not let in.

**Parameters**

- `user`: The caller, from `ICurrentUser`.
- `tenantSlug`: The slug of the tenant that the request names. The method trims the slug and compares the slug without case.
- `cancellationToken`: Cancels the lookup.

#### `ResolveSupportAsync(CurrentUserSnapshot, string?, string, CancellationToken)`

```csharp
public Task<TenancyUser<TTenantId, TSeatId>> ResolveSupportAsync(
    CurrentUserSnapshot user,
    string? tenantSlug,
    string session,
    CancellationToken cancellationToken)
```

The Tenancy user of an operator in a support session. The operator reads what the seat of the session reads, and changes nothing. A caller who is no operator gets the result of [`ResolveAsync`](#resolveasynccurrentusersnapshot-string-cancellationtoken-1). The method returns nobody with `Tenancy.Support.Ended` when it finds no live session of the operator with this id in the named tenant, or when the seat or the tenant is not active.

**Parameters**

- `user`: The caller, from `ICurrentUser`.
- `tenantSlug`: The slug of the tenant that the request names. The method trims the slug and compares the slug without case.
- `session`: The id of the session that the request names.
- `cancellationToken`: Cancels the lookup.

#### `SeatsOfAsync(CurrentUserSnapshot, CancellationToken)`

```csharp
public Task<IReadOnlyList<SeatInTenant<TSeat>>> SeatsOfAsync<TSeat>(
    CurrentUserSnapshot user,
    CancellationToken cancellationToken)
    where TSeat : class
```

Every seat `user` has, in every tenant and in any status, for a tenant picker: the application's own seats, whole, each beside its tenant ([`SeatInTenant<TSeat>`](#seatintenanttseat)), so a picker shows a seat by the name the application keeps on its seat class, say, as every other answer about the seat does. Looked up by the verified identity of the caller's own token, and by nothing a request could supply. None for a caller that is no signed-in user, and none for a user whose token role holds no seat: nothing is looked up for them, and they are answered what a person without a seat is answered, as in [`ResolveAsync`](#resolveasynccurrentusersnapshot-string-cancellationtoken-1).

**Parameters**

- `user`: The caller, from `ICurrentUser`.
- `cancellationToken`: Cancels the lookup.

**Type parameters**

- `TSeat`: The application's seat class, or a class it derives from.

**Exceptions**

- `InvalidOperationException`: `TSeat` is no class the storage's seats are.

### `TenantSelectionOptions`

```csharp
public sealed class TenantSelectionOptions
```

Which signed-in users may hold a seat: those whose token carries one of the listed roles. A host that gives some of its users a token role of their own, analysts who look across tenants say, leaves that role off the list, and such a user is nobody in every tenant, whatever seats their identity has.

```csharp
services.AddTenancy<ShopTenancyContext>(options =>
{
    ...
    options.TenantSelection.SeatedTokenRoles.Add("member");
});
```

| Member | Summary |
|---|---|
| `AuthenticatedTokenRole = "authenticated"` | The role of a signed-in user whose token says nothing else, and of a caller made without a token. |
| `IList<string> SeatedTokenRoles { get; }` | The token roles whose users are seated, `ICurrentUser.Role` as the token spells it: `authenticated` by default. A caller without a role counts as `authenticated`. |

### `SeatInTenant<TSeat>`

```csharp
public sealed record SeatInTenant<TSeat>
    where TSeat : class
```

One of a person's seats, for a tenant picker: the application's own seat, whole, and only what is not on the seat itself, the tenant it is in by what a picker shows of it. The seat carries its id, its tenant's id, its status and every field the application added, such as the name the person is shown by in that tenant, so a picker shows a seat by what the application chose, as every other answer about the seat does ([`TenantSelection.SeatsOfAsync<TSeat>`](#seatsofasynccurrentusersnapshot-cancellationtoken)).

**Type parameters**

- `TSeat`: The application's seat class, or a class it derives from.

**Remarks**

The seat was read for the picker and is tracked by nobody: nothing done to it is saved. It was read across tenants, before one is picked, so where it is placed and the roles it holds are its tenant's to answer, in that tenant: a database that keeps tenants apart hands them to nobody outside it, and its placements may be missing here. What leaves is what the application selects: the seat has its identity.

| Member | Summary |
|---|---|
| [`SeatInTenant(TSeat, string, string, TenantStatus)`](#seatintenanttseat-string-string-tenantstatus) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TSeat Seat { get; init; }` | The seat, the application's own class. |
| `string Slug { get; init; }` | The slug its tenant is selected by. |
| `string OrganizationName { get; init; }` | Its tenant's name. |
| `TenantStatus TenantStatus { get; init; }` | Where its tenant is in its life. |

#### `SeatInTenant(TSeat, string, string, TenantStatus)`

```csharp
public SeatInTenant(TSeat Seat, string Slug, string OrganizationName, TenantStatus TenantStatus)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Seat`: The seat, the application's own class.
- `Slug`: The slug its tenant is selected by.
- `OrganizationName`: Its tenant's name.
- `TenantStatus`: Where its tenant is in its life.

**Remarks**

The seat was read for the picker and is tracked by nobody: nothing done to it is saved. It was read across tenants, before one is picked, so where it is placed and the roles it holds are its tenant's to answer, in that tenant: a database that keeps tenants apart hands them to nobody outside it, and its placements may be missing here. What leaves is what the application selects: the seat has its identity.

### `SeatOfUser<TTenantId, TSeatId>`

```csharp
public sealed record SeatOfUser<TTenantId, TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

A person's seat in one tenant, as the directory finds it for their verified identity when the caller's seat is selected ([`ISeatDirectory.FindAsync`](#findasyncguid-string-cancellationtoken)): the tenant and the seat, each by its id and status, and the seat's kind, which is all the selection decides by and the caller is begun with. A tenant picker is answered the application's own seats instead ([`ISeatDirectory.AllOfAsync<TSeat>`](#allofasyncguid-cancellationtoken)).

| Member | Summary |
|---|---|
| [`SeatOfUser(TTenantId, string, string, TenantStatus, TSeatId, SeatStatus, string, bool, string?)`](#seatofuserttenantid-string-string-tenantstatus-tseatid-seatstatus-string-bool-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId Tenant { get; init; }` | The tenant's id. |
| `string Slug { get; init; }` | The slug the tenant is selected by. |
| `string OrganizationName { get; init; }` | The tenant's name. |
| `TenantStatus TenantStatus { get; init; }` | Where the tenant is in its life. |
| `TSeatId Seat { get; init; }` | The seat's id. |
| `SeatStatus SeatStatus { get; init; }` | Whether the seat counts. |
| `string Kind { get; init; }` | The seat's kind, as the seat stores it. |
| `bool InOrganization { get; init; }` | Whether the seat's kind is inside the organization, as the seat stores it. |
| `string? Licence { get; init; }` | The name of the seat's licence, as the seat stores it, or `null` for the default licence of its kind. |

#### `SeatOfUser(TTenantId, string, string, TenantStatus, TSeatId, SeatStatus, string, bool, string?)`

```csharp
public SeatOfUser(
    TTenantId Tenant,
    string Slug,
    string OrganizationName,
    TenantStatus TenantStatus,
    TSeatId Seat,
    SeatStatus SeatStatus,
    string Kind = "member",
    bool InOrganization = true,
    string? Licence = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenant`: The tenant's id.
- `Slug`: The slug the tenant is selected by.
- `OrganizationName`: The tenant's name.
- `TenantStatus`: Where the tenant is in its life.
- `Seat`: The seat's id.
- `SeatStatus`: Whether the seat counts.
- `Kind`: The seat's kind, as the seat stores it.
- `InOrganization`: Whether the seat's kind is inside the organization, as the seat stores it.
- `Licence`: The name of the seat's licence, as the seat stores it, or `null` for the default licence of its kind.

### `SupportedSeat<TTenantId, TSeatId>`

```csharp
public sealed record SupportedSeat<TTenantId, TSeatId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The seat of a live support session.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`SupportedSeat(string, TTenantId, TSeatId)`](#supportedseatstring-ttenantid-tseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Session { get; init; }` | The id of the session. On Postgres, the setting `TenancyRowLevelSecurity.SupportSessionSetting` gets this value. |
| `TTenantId Tenant { get; init; }` | The tenant of the seat. |
| `TSeatId Seat { get; init; }` | The seat that gave the consent. |

#### `SupportedSeat(string, TTenantId, TSeatId)`

```csharp
public SupportedSeat(string Session, TTenantId Tenant, TSeatId Seat)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Session`: The id of the session. On Postgres, the setting `TenancyRowLevelSecurity.SupportSessionSetting` gets this value.
- `Tenant`: The tenant of the seat.
- `Seat`: The seat that gave the consent.

## Requirements

Namespace `DTS.Tenancy.Access`.

### `InTenantAttribute`

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, Inherited = false)]
public sealed class InTenantAttribute : Attribute
```

Says on a request that its caller works in the tenant the request was sent for: a seat there, or system work there. What [`TenancyAccess.InTenant`](#intenant) says, written where the request is declared:

```csharp
[InTenant]
public sealed record TenantRoles : IQuery<IReadOnlyList<RoleListing>>, ITenantsRequest;
```

**Remarks**

The toolkit's generator writes a call of `TenancyAccess.InTenant()` for the attribute, in the module's request interface (`[AccessRequests]`, declared `partial`). The check that `services.AddTenancyAccess<TRequests, TContext>()` adds refuses a caller who is not in the tenant. A service that a request is handed to can check more, such as a permission at the unit that the service reads. Beside a permission of Tenancy's, from `[RequiresPermission]`, `[AtUnit(permission)]` or `[AtAnyUnit(permission)]`, `[InTenant]` without a `[ForTenant]` member adds nothing, because only a caller in the tenant holds such a permission. The diagnostic DDD00084 reports `[InTenant]` as a warning.

On the module's interface it is the module's default, said once where nearly every request reads the tenant's data: a request of the module that states nothing of its own requires a caller in the tenant, and one that states its own, a permission say, keeps only its own.

```csharp
[AccessRequests, InTenant]
public partial interface IProjectsRequest : IRequireAccess;
```

### `AtTenantAttribute`

```csharp
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class AtTenantAttribute : PermissionLevelAttribute
```

The level of a permission that is asked for the whole tenant: held by a role of the organization granted at its root, the way [`TenancyAccess.AtTenant`](#attenantstring) asks it, and what a request's `RequiresPermissionAttribute` without a marker requires. A constant of a `PermissionsAttribute` class carries it.

```csharp
[Permissions]
public static class BoardPermissions
{
    /// <summary>Make and change the roles of boards.</summary>
    [AtTenant]
    public const string ManageRoles = "boards.roles.manage";
}
```

**Remarks**

Tenancy's generator puts it into the catalogue, under the module the project declares, with what `PermissionLevelAttribute` says of it, so an organization's role can hold it. With `[AtUnit]` beside it, a permission asked both ways, for the whole tenant and at a unit, says so. A permission with only this level gets [`Permission.TenantWide`](catalogue.md#permission), so a role with [`RoleAudience.Resource`](aggregates.md#roleaudience) cannot hold the permission.

### `AtUnitAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = false)]
public sealed class AtUnitAttribute : PermissionLevelAttribute
```

At a unit. On a member of a request, with a permission, it marks the unit at which the caller holds that permission, there or at a unit above it. On a constant of a `PermissionsAttribute` class, without a permission, it declares that the permission is asked at a unit. Both uses mean the same: the permission is held at a unit.

```csharp
[Permissions]
public static class BoardPermissions
{
    /// <summary>Open a board at a unit.</summary>
    [AtUnit]
    public const string Create = "boards.create";
}

public sealed record OpenBoardCommand([AtUnit(BoardPermissions.Create)] OrganizationUnitId Unit, string Name) : ICommand<Board>, IBoardsRequest;
```

On the request, the generator turns it into a call of [`TenancyAccess.AtUnit<TUnitId>`](#atunitstring-tunitid) on the marked member: `TenancyAccess.AtUnit(BoardPermissions.Create, request.Unit)`.

**Remarks**

On a request it goes on a positional parameter of a record, or on a property. The generator also reads `[property: AtUnit(permission)]`. The member is the application's unit id: the id that the class declared with `[OrganizationUnit<TUnitId>]` is declared over. On another id, such as a seat's id, it is DDD00081, in a project that sees that class. A unit that may be left out, `OrganizationUnitId?`, makes a requirement that depends on whether the unit is given. Such a request implements `RequiredAccess` itself: `Unit is { } unit ? TenancyAccess.AtUnit(permission, unit) : TenancyAccess.AtTenant(permission)`. On a request's member, `[AtUnit]` without a permission is DDD00080. Two unit markers on one request are both required, and the generator combines them with `AccessRequirement.All`. A request that moves a seat from one unit to another needs this.

On a permission constant it is the permission's level. Tenancy's generator reads it into the catalogue under the module, with the settings of `PermissionLevelAttribute`. These settings have no effect on a request's member. `[AtUnit(permission)]` on a constant is DDD00092, because the constant is the permission. A permission asked at a unit is held there by a role of the organization granted at that unit or above it. The grant reaches every unit below.

`[OrOwn]` does not pair with `[AtUnit(permission)]`. A caller could send the unit where the permission is checked together with another person's seat. A permission held at one unit would then act on a seat anywhere (DDD00085). Only a seat in the tenant, or system work there, holds a permission at a unit. So `[InTenant]` without a `[ForTenant]` member adds nothing beside the marker. The diagnostic DDD00084 reports `[InTenant]` as a warning.

| Member | Summary |
|---|---|
| [`AtUnitAttribute()`](#atunitattribute-1) | Declares the level of a permission constant: the permission is asked at a unit. |
| [`AtUnitAttribute(string)`](#atunitattributestring) | Marks the unit of a request at which the caller holds `permission`. |
| `string? Permission { get; }` | The permission that the caller holds at the unit, on a request's member. Null on a permission constant. |

#### `AtUnitAttribute()`

```csharp
public AtUnitAttribute()
```

Declares the level of a permission constant: the permission is asked at a unit.

#### `AtUnitAttribute(string)`

```csharp
public AtUnitAttribute(string permission)
```

Marks the unit of a request at which the caller holds `permission`.

**Parameters**

- `permission`: The permission the caller holds at the unit: a constant, one of the catalogue's.

### `OperatorAttribute`

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class OperatorAttribute : Attribute
```

Says on a request that its caller is one of the application's operators, and nobody else is: no seat, whatever it holds, and no system work. On a command, the handler runs as operator work, recorded as the operator. What [`TenancyAccess.Operator`](#operatoroperatortenant-string) says, written where the request is declared:

```csharp
[Operator]
public sealed record SuspendTenantCommand([ForTenant] TenantId Tenant, string? Reason) : ICommand<Tenant>, ITenancyRequest;

[Operator]
public sealed record AllTenants(string? After) : IQuery<TenantService.TenantPage>, ITenancyRequest;
```

**Remarks**

The access check refuses every other caller with `Tenancy.OperatorsOnly` before the handler runs. An operator is a signed-in user whose token carries one of `TenancyOptions.OperatorTokenRoles`.

On a command, the pipeline runs the handler as operator work. The work is system work, recorded as the operator. The operator's identity is the current user's id, never an id a caller sends. With a [`ForTenantAttribute`](#fortenantattribute) member, the work acts in the tenant the command names, and a request that names another tenant is refused with `Tenancy.Tenant.Mismatch`. With `Tenant = OperatorTenant.FromRequest`, it acts in the tenant the request names beside the command, as tenant selection reads it. With neither, it acts in no tenant, which is what provisioning needs, and a tenant the request names is ignored. [`Scope`](#scope) is the scope the work runs in.

The whole handler holds every permission in that tenant. Keep an operator's handler to the operator's act.

On a query nothing begins. An operator reads across tenants through the database role of its token. A message answered with a stream begins nothing either.

The toolkit's generator turns it into `TenancyAccess.Operator(...)` at compile time, in the module's request interface (`[AccessRequests]`, declared `partial`). Beside it, `[InTenant]`, `[RequiresPermission]` and a permission marker refuse every operator (DDD00104). `FromRequest` beside a `[ForTenant]` member names two tenants (DDD00103). `Tenant` or `Scope` on a query says nothing (DDD00105).

| Member | Summary |
|---|---|
| [`Tenant`](#tenant) | Where a command's operator work acts. |
| [`Scope`](#scope) | The scope a command's operator work runs in. |

#### `Tenant`

```csharp
public OperatorTenant Tenant { get; set; }
```

Where a command's operator work acts. [`OperatorTenant.FromCommand`](#operatortenant), the default, is the tenant the command names with a [`ForTenantAttribute`](#fortenantattribute) member, or no tenant where it names none. [`OperatorTenant.FromRequest`](#operatortenant) is the tenant the request names beside the command.

**Example**

A command that acts in the tenant the request names beside it, as tenant selection reads it:

```csharp
[Operator(Tenant = OperatorTenant.FromRequest)]
public sealed record ReopenTenant(string Note) : ICommand<Tenant>, ITenancyRequest;
```

#### `Scope`

```csharp
public string Scope { get; set; }
```

The scope a command's operator work runs in. It is Tenancy's own, `tenancy`, by default. A module's own command names its module's scope, `projects` say. A scope has lower case letters, digits, `_` and `-`.

**Example**

```csharp
[Operator(Scope = "projects")]
public sealed record RenameTenantProject([ForTenant] TenantId Tenant, ProjectId Project, string Name) : ICommand, IProjectsRequest;
```

### `ForTenantAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, Inherited = false)]
public sealed class ForTenantAttribute : Attribute
```

Marks the member of a request that names the tenant the request is about. It goes beside [`OperatorAttribute`](#operatorattribute) or [`InTenantAttribute`](#intenantattribute):

```csharp
[Operator]
public sealed record SuspendTenantCommand([ForTenant] TenantId Tenant, string? Reason) : ICommand<Tenant>, ITenancyRequest;

[InTenant]
public sealed record ListSeatsQuery([ForTenant] TenantId Tenant) : IResultQuery<IReadOnlyList<Seat>>, ITenancyRequest;
```

The first is `TenancyAccess.Operator(request.Tenant)`. On a command, the operator work acts in that tenant. The second is `TenancyAccess.InTenant(request.Tenant)`.

**Remarks**

Beside [`OperatorAttribute`](#operatorattribute), a request that names another tenant beside the command, as tenant selection reads it, is refused with `Tenancy.Tenant.Mismatch`. A request that names none is let through.

Beside [`InTenantAttribute`](#intenantattribute), the caller works in the tenant the request was sent for, and the member names that tenant. A member that names another tenant is refused with `Tenancy.Tenant.Mismatch`. A GraphQL field of a tenant uses it: `tenant { seats }` on a tenant object of tenant B, sent with the `Tenant` header of tenant A, would otherwise list the seats of tenant A.

It goes on a positional parameter of a record as it is, or on a property. The member is the application's tenant id, the id its class declared with `[TenantAggregate<TTenantId>]` is declared over. On another id it is DDD00081. Without [`OperatorAttribute`](#operatorattribute) or [`InTenantAttribute`](#intenantattribute) on the request it is DDD00102, and beside `[Operator(Tenant = OperatorTenant.FromRequest)]` it is DDD00103.

### `OperatorTenant`

```csharp
public enum OperatorTenant
```

Where the operator work of a command marked [`OperatorAttribute`](#operatorattribute) acts. Each command says which, so a client that always sends a tenant cannot move a command that acts in no tenant into one.

| Member | Summary |
|---|---|
| `FromCommand = 0` | The tenant the command names with a [`ForTenantAttribute`](#fortenantattribute) member, or no tenant where it names none. A tenant the request names beside a command without such a member is ignored. The default. |
| `FromRequest = 1` | The tenant the request names beside the command, as tenant selection reads it, the `Tenant` header in the sample host. The operator gets no seat there. A request that names no tenant is refused with `Tenancy.Tenant.Required`, and one that names a tenant nobody has with `Tenancy.NotSeated`, as for a seat. |

### `TenancyAccess`

```csharp
public static class TenancyAccess
```

How a request spells what it requires where Tenancy is the one that knows, beside the core's own (`AccessRequirement.SignedIn()` and the like) and Membership's (`MemberAccess.On(permission, resource)`):

```csharp
AccessRequirement IRequireAccess.RequiredAccess => TenancyAccess.InTenant();
AccessRequirement IRequireAccess.RequiredAccess => TenancyAccess.AtTenant(TenancyPermissions.RolesManage);
AccessRequirement IRequireAccess.RequiredAccess => TenancyAccess.AtUnit(TenancyPermissions.GrantsManage, Unit);
AccessRequirement IRequireAccess.RequiredAccess => TenancyAccess.Operator();
```

Each answers one of [`TenancyRequirement`](#tenancyrequirement)'s cases, which the check that `services.AddTenancyAccess<TRequests, TContext>()` adds holds the caller to. Where the requirement reads no value of the request but the permission and a unit it carries, the request says it with an attribute instead, and the toolkit's generator writes the same call: [`InTenantAttribute`](#intenantattribute), `[RequiresPermission(permission)]` for the whole tenant, `[AtUnit(permission)]` ([`AtUnitAttribute`](#atunitattribute)) on the unit for a permission at that unit, and [`OperatorAttribute`](#operatorattribute), with [`ForTenantAttribute`](#fortenantattribute) on the tenant. These methods stay for a requirement computed from the request's values: `Unit is { } unit ? TenancyAccess.AtUnit(permission, unit) : TenancyAccess.AtTenant(permission)`.

**Remarks**

They are the one spelling: the cases' constructors are internal, as the core's are, and these methods make them. Methods rather than constructors, so a case closed over the application's unit id takes it from the argument: `AtUnit(permission, unit)`.

| Member | Summary |
|---|---|
| [`InTenant()`](#intenant) | The caller works in the tenant the request was sent for: a seat there, or system work there ([`TenancyRequirement.InTenant`](#tenancyrequirementintenant)). |
| [`InTenant(TTenantId)`](#intenantttenantid) | The caller works in the tenant the request was sent for, and that tenant is `tenant` ([`TenancyRequirement.InTenant<TTenantId>`](#tenancyrequirementintenantttenantid)). |
| [`AtTenant(string)`](#attenantstring) | The caller holds `permission` for the whole tenant, at its root, now ([`TenancyRequirement.AtTenant`](#tenancyrequirementattenant)). |
| [`AtUnit(string, TUnitId)`](#atunitstring-tunitid) | The caller holds `permission` at `unit`, there or at a unit above it, now ([`TenancyRequirement.AtUnit<TUnitId>`](#tenancyrequirementatunittunitid)). |
| [`AtAnyUnit(string)`](#atanyunitstring) | The caller holds `permission` at one unit of the tenant or more, now ([`TenancyRequirement.AtAnyUnit`](#tenancyrequirementatanyunit)). |
| [`AtUnitOf(string, TId)`](#atunitofstring-tid) | The caller holds `permission` at the unit of the aggregate whose id is `id`, there or above it, now ([`TenancyRequirement.AtUnitOf<TId>`](#tenancyrequirementatunitoftid)). |
| [`Operator(OperatorTenant, string)`](#operatoroperatortenant-string) | The caller is one of the application's operators, and nobody else is: no seat, whatever it holds, and no system work ([`TenancyRequirement.Operator`](#tenancyrequirementoperator)). |
| [`Operator(TTenantId, OperatorTenant, string)`](#operatorttenantid-operatortenant-string) | The caller is one of the application's operators, and the request names `forTenant` ([`TenancyRequirement.OperatorIn<TTenantId>`](#tenancyrequirementoperatorinttenantid)). |
| [`Own(TSeatId)`](#owntseatid) | The request is about the caller's own seat: `seat` is the caller's seat in the tenant of the request. |

#### `InTenant()`

```csharp
public static InTenant InTenant()
```

The caller works in the tenant the request was sent for: a seat there, or system work there ([`TenancyRequirement.InTenant`](#tenancyrequirementintenant)).

#### `InTenant(TTenantId)`

```csharp
public static InTenant<TTenantId> InTenant<TTenantId>(TTenantId tenant)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The caller works in the tenant the request was sent for, and that tenant is `tenant` ([`TenancyRequirement.InTenant<TTenantId>`](#tenancyrequirementintenantttenantid)). A request for another tenant is refused with `Tenancy.Tenant.Mismatch`.

**Parameters**

- `tenant`: The tenant the request names, from the request.

**Type parameters**

- `TTenantId`: The application's tenant id.

**Remarks**

A request says it with [`InTenantAttribute`](#intenantattribute) and [`ForTenantAttribute`](#fortenantattribute) on the member as well.

#### `AtTenant(string)`

```csharp
public static AtTenant AtTenant(string permission)
```

The caller holds `permission` for the whole tenant, at its root, now ([`TenancyRequirement.AtTenant`](#tenancyrequirementattenant)).

**Parameters**

- `permission`: The permission the request needs for the whole tenant: one of the catalogue's.

**Exceptions**

- `ArgumentException`: `permission` is blank.

#### `AtUnit(string, TUnitId)`

```csharp
public static AtUnit<TUnitId> AtUnit<TUnitId>(string permission, TUnitId unit)
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

The caller holds `permission` at `unit`, there or at a unit above it, now ([`TenancyRequirement.AtUnit<TUnitId>`](#tenancyrequirementatunittunitid)).

**Parameters**

- `permission`: The permission the request needs at the unit: one of the catalogue's.
- `unit`: The unit, from the request.

**Type parameters**

- `TUnitId`: The application's unit id.

**Exceptions**

- `ArgumentException`: `permission` is blank.

**Remarks**

The type is taken from the argument, so the compiler does not tell a unit from another id: on a request that also carries a seat, `AtUnit(permission, Seat)` compiles. It lets nobody through, since the check decides the case for the application's unit id alone and stops every send of another with an `InvalidOperationException` that names it. Where a request carries more ids than one, write the type, `AtUnit<OrganizationUnitId>(permission, Unit)`, and the compiler catches the wrong one; a test that holds every request to the requirement it should declare catches it as well.

#### `AtAnyUnit(string)`

```csharp
public static AtAnyUnit AtAnyUnit(string permission)
```

The caller holds `permission` at one unit of the tenant or more, now ([`TenancyRequirement.AtAnyUnit`](#tenancyrequirementatanyunit)).

**Parameters**

- `permission`: The permission that the request needs at a unit. The permission is in the catalogue.

**Exceptions**

- `ArgumentException`: `permission` is blank.

**Remarks**

The attribute [`AtAnyUnitAttribute`](#atanyunitattribute) on a request declares the same requirement.

#### `AtUnitOf(string, TId)`

```csharp
public static AtUnitOf<TId> AtUnitOf<TId>(string permission, TId id)
    where TId : struct, IEntityId, IEquatable<TId>
```

The caller holds `permission` at the unit of the aggregate whose id is `id`, there or above it, now ([`TenancyRequirement.AtUnitOf<TId>`](#tenancyrequirementatunitoftid)). The check reads the unit from the module's context.

**Parameters**

- `permission`: The permission the request needs at the aggregate's unit: one of the catalogue's.
- `id`: The aggregate's id, from the request.

**Type parameters**

- `TId`: The aggregate's id type.

**Exceptions**

- `ArgumentException`: `permission` is blank.

**Remarks**

A request says it with [`AtUnitOfAttribute<TAggregate>`](#atunitofattributetaggregate) on the id as well.

#### `Operator(OperatorTenant, string)`

```csharp
public static Operator Operator(
    OperatorTenant tenant = OperatorTenant.FromCommand,
    string scope = "tenancy")
```

The caller is one of the application's operators, and nobody else is: no seat, whatever it holds, and no system work ([`TenancyRequirement.Operator`](#tenancyrequirementoperator)). On a command, the handler runs as operator work recorded as the operator, in no tenant, or with [`OperatorTenant.FromRequest`](#operatortenant) in the tenant the request names. On a query nothing begins.

**Parameters**

- `tenant`: Where a command's operator work acts: no tenant, the default, or the tenant the request names.
- `scope`: The scope a command's operator work runs in: lower case letters, digits, `_` and `-`.

**Exceptions**

- `ArgumentException`: `scope` is not a scope.

**Remarks**

Named for the one kind of caller it lets through. A request says it with [`OperatorAttribute`](#operatorattribute) as well.

#### `Operator(TTenantId, OperatorTenant, string)`

```csharp
public static OperatorIn<TTenantId> Operator<TTenantId>(
    TTenantId forTenant,
    OperatorTenant tenant = OperatorTenant.FromCommand,
    string scope = "tenancy")
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The caller is one of the application's operators, and the request names `forTenant` ([`TenancyRequirement.OperatorIn<TTenantId>`](#tenancyrequirementoperatorinttenantid)). On a command, the handler runs as operator work recorded as the operator, in that tenant. A request that names another tenant beside it is refused with `Tenancy.Tenant.Mismatch`. On a query nothing begins.

**Parameters**

- `forTenant`: The tenant the request names, from the request.
- `tenant`: With [`OperatorTenant.FromCommand`](#operatortenant), the request names its tenant. [`OperatorTenant.FromRequest`](#operatortenant) is for a request that names none, and is refused here.
- `scope`: The scope a command's operator work runs in: lower case letters, digits, `_` and `-`.

**Type parameters**

- `TTenantId`: The application's tenant id.

**Exceptions**

- `ArgumentException`: `tenant` is [`OperatorTenant.FromRequest`](#operatortenant), which would name a second tenant, or `scope` is not a scope.

**Remarks**

A request says it with [`OperatorAttribute`](#operatorattribute) and [`ForTenantAttribute`](#fortenantattribute) on the member as well.

#### `Own(TSeatId)`

```csharp
public static Owned<TSeatId> Own<TSeatId>(TSeatId seat)
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

The request is about the caller's own seat: `seat` is the caller's seat in the tenant of the request. Anyone else is refused with `Access.NotOwn`: another seat, a caller with no seat there, an operator, and system work, which holds every permission in its tenant but has no seat of its own. Spelled beside the other cases, for a requirement that combines them:

```csharp
AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.Any(
    TenancyAccess.Own(Seat),
    TenancyAccess.AtTenant(TenancyPermissions.SeatsManage));
```

which a request says with attributes as well: `[RequiresPermission(TenancyPermissions.SeatsManage)]` and `[OrOwn] SeatId Seat`.

**Parameters**

- `seat`: The seat the request names.

**Type parameters**

- `TSeatId`: The application's seat id.

**Remarks**

The case is the core's, `AccessRequirement.Own<TValue>`, decided by the core's check of who is calling: what the caller's own seat is, Tenancy says with the handle `AddTenancy` registers, from the caller's verified identity and the tenant the request names. So it reads nothing, and it is the same requirement as `AccessRequirement.Own(seat)`.

### `TenancyRequirement`

```csharp
public abstract record TenancyRequirement : AccessRequirement
```

What a request requires of its caller where Tenancy is the one that knows: a seat in the tenant, a permission for the whole of it or at one of its units, or an operator. A request says which case through `IRequireAccess`, spelled with [`TenancyAccess`](#tenancyaccess):

```csharp
public sealed record CloseTheBooks(int Year) : IBillingRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => TenancyAccess.AtTenant(BillingPermissions.CloseTheBooks);
}
```

and the check the storage package registers for the module's request interface, with `services.AddTenancyAccess<IBillingRequest, BillingContext>()`, holds the caller to it before the handler runs. A caller that does not meet a case is refused with Tenancy's own codes, whichever module the request is of.

**Remarks**

A closed set: the constructor is private, so the cases nested here are all there are, and each is a record, so two requirements that say the same are equal and a test can hold every request to the one it is meant to declare. What is about who is calling and nothing else is the core's: anyone (`AccessRequirement.AllowAnonymous`) and a signed-in user who need not have a seat yet (`AccessRequirement.SignedIn`). The application's own work is no case: it is a scope trusted code begins around the work, `access.BeginSystem()` and its kin, and what only it may do the package's managers refuse everyone else, with `Access.SystemOnly`.

A case says the first thing a request requires, the one the request itself can name. What Tenancy's own managers ask beyond it, such as who may give a role that manages access, or whether a unit may move with what hangs below it, they ask themselves, whoever calls them, and the database's policies ask again: those rules are the package's, and a request does not spell them.

The cases are about the tenant: as a whole, or at one of its units ([`TenancyRequirement.AtUnit<TUnitId>`](#tenancyrequirementatunittunitid)). What is held on one thing an application keeps at a unit is that module's own to declare and to check, with the access questions asked inside its own statements.

### `AtAnyUnitAttribute`

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class AtAnyUnitAttribute : Attribute
```

A request with this attribute requires a caller who holds the permission at one unit of the tenant or more. A request uses the attribute for something that belongs to the whole tenant and that a role at any unit gives access to:

```csharp
[AtAnyUnit(TenancyPermissions.SeatsInvite)]
public sealed record ListPendingJoinRequestsQuery : IResultQuery<IReadOnlyList<JoinRequest>>, ITenantsRequest;
```

The generator writes a call of [`TenancyAccess.AtAnyUnit`](#atanyunitstring): `TenancyAccess.AtAnyUnit(TenancyPermissions.SeatsInvite)`.

**Remarks**

A caller without the permission at any unit gets `Tenancy.NotPermitted` before the handler runs. A request that names the unit it acts at uses `[AtUnit(permission)]` on that member, because this attribute does not compare the unit of the request. Only a seat in the tenant, or system work there, holds a permission at a unit. So `[InTenant]` without a `[ForTenant]` member adds nothing beside this attribute. The diagnostic DDD00084 reports `[InTenant]` as a warning. A row access rule that calls `user.HoldsPermission(permission)` on an aggregate of the tenant allows the same callers in the database.

| Member | Summary |
|---|---|
| [`AtAnyUnitAttribute(string)`](#atanyunitattributestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; }` | The permission that the caller holds at one unit of the tenant or more. |

#### `AtAnyUnitAttribute(string)`

```csharp
public AtAnyUnitAttribute(string permission)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `permission`: The permission that the caller holds at a unit. The argument is a constant of a permission in the catalogue.

**Remarks**

A caller without the permission at any unit gets `Tenancy.NotPermitted` before the handler runs. A request that names the unit it acts at uses `[AtUnit(permission)]` on that member, because this attribute does not compare the unit of the request. Only a seat in the tenant, or system work there, holds a permission at a unit. So `[InTenant]` without a `[ForTenant]` member adds nothing beside this attribute. The diagnostic DDD00084 reports `[InTenant]` as a warning. A row access rule that calls `user.HoldsPermission(permission)` on an aggregate of the tenant allows the same callers in the database.

### `AtUnitOfAttribute<TAggregate>`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = false)]
public sealed class AtUnitOfAttribute<TAggregate> : Attribute
    where TAggregate : class
```

Marks the id of an aggregate that is kept at a unit, on a request whose caller holds [`Permission`](#atunitofattributetaggregate) at that unit. The type argument names the aggregate:

```csharp
public sealed record RevokeInvitationCommand(
    [AtUnitOf<Invitation>(TenancyPermissions.SeatsInvite)] InvitationId Invitation) : IResultCommand<Invitation>, ITenancyRequest;
```

is `TenancyAccess.AtUnitOf(TenancyPermissions.SeatsInvite, request.Invitation)`.

**Type parameters**

- `TAggregate`: The aggregate whose unit the permission is held at, such as `Invitation`.

**Remarks**

The access check reads the unit of the aggregate from the module's context before the handler runs. It reads the one property of the aggregate whose type is the application's unit id. The caller then holds the permission at that unit, there or above it, as with [`AtUnitAttribute`](#atunitattribute). An aggregate without a unit (the property is `null`) asks the permission for the whole tenant. An aggregate that the caller does not see is refused with `Access.NotFound`.

The member is the id of the class that the type argument names. On another type it is DDD00081.

| Member | Summary |
|---|---|
| [`AtUnitOfAttribute(string)`](#atunitofattributestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; }` | The permission that the caller holds at the aggregate's unit. |

#### `AtUnitOfAttribute(string)`

```csharp
public AtUnitOfAttribute(string permission)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `permission`: The permission that the caller holds at the aggregate's unit: a constant, one of the catalogue's.

**Remarks**

The access check reads the unit of the aggregate from the module's context before the handler runs. It reads the one property of the aggregate whose type is the application's unit id. The caller then holds the permission at that unit, there or above it, as with [`AtUnitAttribute`](#atunitattribute). An aggregate without a unit (the property is `null`) asks the permission for the whole tenant. An aggregate that the caller does not see is refused with `Access.NotFound`.

The member is the id of the class that the type argument names. On another type it is DDD00081.

### `TenancyRequirement.AtAnyUnit`

```csharp
public sealed record AtAnyUnit : TenancyRequirement
```

The caller holds the permission at one unit of the tenant or more, now. The check refuses another caller with `Tenancy.NotPermitted`, which names the permission and no unit. System work in the tenant holds every permission. A request declares this requirement with [`AtAnyUnitAttribute`](#atanyunitattribute) or [`TenancyAccess.AtAnyUnit`](#atanyunitstring).

**Remarks**

The check runs one SQL statement on the context that `services.AddTenancyAccess<TRequests, TContext>()` names.

| Member | Summary |
|---|---|
| `string Permission { get; }` | The permission that the request needs at one unit or more. |

### `TenancyRequirement.AtTenant`

```csharp
public sealed record AtTenant : TenancyRequirement
```

A permission is held by the caller for the whole tenant: at its root, now. Otherwise `Tenancy.NotPermitted`, naming the permission, exactly as the package's own services refuse it; nobody is refused with its own reason first. System work in the tenant holds every permission there. A request declares it with [`TenancyAccess.AtTenant`](#attenantstring).

**Remarks**

For what changes or shows something of the tenant as a whole: a service of the package that asks for the permission first, such as making a role, or the state an application adds to one of the package's aggregates. It costs one statement, on the context the check was registered over.

| Member | Summary |
|---|---|
| `string Permission { get; }` | The permission the request needs for the whole tenant. |

### `TenancyRequirement.AtUnit<TUnitId>`

```csharp
public sealed record AtUnit<TUnitId> : TenancyRequirement
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A permission is held by the caller at a unit: there, or at a unit above it, now. Otherwise `Tenancy.NotPermitted`, with the permission and the unit, exactly as the package's own services refuse it; nobody is refused with its own reason first. System work in the tenant holds every permission at every unit of its tenant. A unit of another tenant, or one that does not exist, is one where nobody holds anything, and is refused the same way. A request declares it with [`TenancyAccess.AtUnit<TUnitId>`](#atunitstring-tunitid).

**Type parameters**

- `TUnitId`: The application's unit id.

**Remarks**

For a command that acts at a unit the request names: one the package's service decides, such as placing a seat or giving a role there, and one that makes something at a unit, where there is nothing yet a permission could be held on, such as opening a project there: the check a module would otherwise write in its handler, or as a case of its own. The unit is the request's own, so the unit checked is the unit the handler acts at. It costs one statement, on the context the check was registered over, as a permission for the whole tenant does.

```csharp
AccessRequirement IRequireAccess.RequiredAccess => TenancyAccess.AtUnit(BillingPermissions.OpenLedger, UnitId);
```

The unit's id is the application's own type, so the case is closed over it: the check registered with `AddTenancyAccess` decides it for the application's unit id, and stops a request that declares it over another type rather than letting it through.

| Member | Summary |
|---|---|
| `string Permission { get; }` | The permission the request needs at the unit. |
| `TUnitId Unit { get; }` | The unit the permission is needed at, from the request. |

### `TenancyRequirement.AtUnitOf<TId>`

```csharp
public sealed record AtUnitOf<TId> : TenancyRequirement
    where TId : struct, IEntityId, IEquatable<TId>
```

The caller holds [`Permission`](#tenancyrequirementatunitoftid) at the unit of the aggregate whose id is [`Id`](#tenancyrequirementatunitoftid), there or above it, now. A request declares it with [`TenancyAccess.AtUnitOf<TId>`](#atunitofstring-tid), or with [`AtUnitOfAttribute<TAggregate>`](#atunitofattributetaggregate) on the id.

**Type parameters**

- `TId`: The aggregate's id.

**Remarks**

The check reads the aggregate's unit from the module's context. An aggregate without a unit asks the permission for the whole tenant. An aggregate that the caller does not see is refused with `Access.NotFound`.

| Member | Summary |
|---|---|
| `string Permission { get; }` | The permission the request needs at the aggregate's unit. |
| `TId Id { get; }` | The aggregate's id, from the request. |

### `TenancyRequirement.InTenant`

```csharp
public sealed record InTenant : TenancyRequirement
```

The caller works in the tenant the request was sent for: a seat there, or system work there. Nobody is refused with its own reason, such as `Tenancy.NotSeated`. A request declares it with [`TenancyAccess.InTenant`](#intenant).

**Remarks**

For a request that answers only what the caller itself holds or may see, where holding nothing is an answer and not a refusal; for one whose handler asks for whatever else it takes in plain sight; and for one handed to a service of the package whose first rule needs something read, such as the unit an invitation is for, or the parent a unit hangs under now. That service asks the rest itself.

### `TenancyRequirement.InTenant<TTenantId>`

```csharp
public sealed record InTenant<TTenantId> : TenancyRequirement
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The caller works in the tenant the request was sent for, and the request names that tenant: a seat there, or system work there. A request that names another tenant is refused with `Tenancy.Tenant.Mismatch`. A request declares it with [`TenancyAccess.InTenant<TTenantId>`](#intenantttenantid), or with [`InTenantAttribute`](#intenantattribute) and [`ForTenantAttribute`](#fortenantattribute) on the member that names the tenant.

**Type parameters**

- `TTenantId`: The application's tenant id.

| Member | Summary |
|---|---|
| `TTenantId Tenant { get; }` | The tenant the request names. |

### `TenancyRequirement.Operator`

```csharp
public sealed record Operator : TenancyRequirement
```

The caller is one of the application's operators: a signed-in user whose token carries one of [`TenancyOptions.OperatorTokenRoles`](services.md#operatortokenroles). Anyone else is refused with `Tenancy.OperatorsOnly`, a seat and system work included. A request declares it with [`TenancyAccess.Operator`](#operatoroperatortenant-string), or with [`OperatorAttribute`](#operatorattribute).

**Remarks**

On a command, the pipeline runs the handler as operator work recorded as the operator. The work acts in no tenant, or, with [`OperatorTenant.FromRequest`](#operatortenant), in the tenant the request names. On a query nothing begins. It is the toolkit's current user that is asked, never the Tenancy user, which is nobody for an operator in every tenant.

| Member | Summary |
|---|---|
| `OperatorTenant Tenant { get; }` | Where a command's operator work acts: no tenant ([`OperatorTenant.FromCommand`](#operatortenant)), or the tenant the request names ([`OperatorTenant.FromRequest`](#operatortenant)). |
| `string Scope { get; }` | The scope a command's operator work runs in. |

### `TenancyRequirement.OperatorIn<TTenantId>`

```csharp
public sealed record OperatorIn<TTenantId> : TenancyRequirement
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The caller is one of the application's operators, and the request names the tenant it is about. On a command, the operator work acts in [`Tenant`](#tenancyrequirementoperatorinttenantid). A request that names another tenant beside it, as tenant selection reads it, is refused with `Tenancy.Tenant.Mismatch`. A request declares it with [`TenancyAccess.Operator<TTenantId>`](#operatorttenantid-operatortenant-string), or with [`OperatorAttribute`](#operatorattribute) and [`ForTenantAttribute`](#fortenantattribute) on the member that names the tenant.

**Type parameters**

- `TTenantId`: The application's tenant id.

**Remarks**

The check decides the case for the application's tenant id alone. A case over another id stops the request with an `InvalidOperationException` that names it.

| Member | Summary |
|---|---|
| `TTenantId Tenant { get; }` | The tenant the request names, which a command's operator work acts in. |
| `string Scope { get; }` | The scope a command's operator work runs in. |
