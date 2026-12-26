---
title: "Tenancy API: Services"
sidebar_label: Services
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Tenancy API: Services

The services, one per aggregate: `TenantService`, `OrganizationService`, `SeatService`, `RoleService` and `InvitationService`, with `TenantDomainService` for the tenant domains and `JoinService` for the join requests. Your code takes each one by that name, with no type arguments. The generator writes each one into the project that declares the application's Tenancy classes, as a sealed class that derives from the package's class closed over those classes: `SeatService` derives from `SeatService<…>`. A type nested in the package's class is named through the generated class, such as `SeatService.SeatOverview`. This page names them that way. `InvitationService` is written only where the project declares an invitation class, and `TenantDomainService` only where it declares a tenant domain class. `JoinService` needs a tenant domain class and a join request class. `AddTenancy<TContext>()` registers the first four per scope, `AddTenancyInvitations<TContext>()` registers `InvitationService`, `AddTenancyDomains<TContext>()` registers `TenantDomainService`, and `AddTenancyJoinRequests<TContext>()` registers `JoinService`.

A command that works on an aggregate has two overloads: one takes the domain objects, the other their ids. Both load the aggregate and check the caller's permissions in the same way. A command that creates an aggregate returns it, and a command that changes one returns it as changed. A read returns the application's own classes.

The nine type parameters are filled with:

| Type parameter | Filled with | Constraints |
|---|---|---|
| `TTenant` | your Tenant class, declared with `[TenantAggregate<TenantId>]` | `TenantAggregate<TTenantId>` |
| `TTenantId` | the id it is declared with, in `[TenantAggregate<TenantId>]` | `struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>` |
| `TOrganization` | your Organization class, declared with `[OrganizationAggregate<TenantId>]` | `OrganizationAggregate<TTenantId, TUnit, TUnitId>` |
| `TUnit` | your OrganizationUnit class, declared with `[OrganizationUnit<UnitId>]` | `OrganizationUnitEntity<TUnitId>` |
| `TUnitId` | the id it is declared with, in `[OrganizationUnit<UnitId>]` | `struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>` |
| `TSeat` | your Seat class, declared with `[SeatAggregate<SeatId>]` | `SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>` |
| `TSeatId` | the id it is declared with, in `[SeatAggregate<SeatId>]` | `struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>` |
| `TRole` | your Role class, declared with `[RoleAggregate<RoleId>]` | `RoleAggregate<TRoleId, TTenantId>` |
| `TRoleId` | the id it is declared with, in `[RoleAggregate<RoleId>]` | `struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>` |

The repositories a storage package implements are under [Repositories](#repositories). The registration a host calls, from all three packages, is under [Registration](#registration).

## Tenants

Namespace `DTS.Tenancy.Services`.

### `TenantService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public class TenantService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> : ITenantService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

Provisions a tenant with its roles and its first administrator, changes the shape of a tenant, and suspends, reactivates, closes and reopens a tenant. For the application's operators, the service lists the tenants. Your code takes the service as `TenantService`, a class that the generator writes, closed over your classes and ids. The container makes the service per scope. Each command returns the changed tenant of the unit of work.

Provisioning is the only change that system work outside any tenant makes. `SuspendAsync`, `ReactivateAsync`, `CloseAsync` and `ReopenAsync` accept only system work in the caller's tenant, and they change that tenant. Before the call, your code begins `access.BeginSystemIn(tenant)`. Your code can also send a command marked `[Operator]` with the tenant on a `[ForTenant]` member. The pipeline runs the handler of that command as operator work in the named tenant. A caller cannot use these methods to change another tenant.

The organization's name is the tenant's name, and `OrganizationService.RenameAsync` changes it.

| Member | Summary |
|---|---|
| `MostPerPage = 200` | How many tenants a page of [`ListAsync`](#listasyncstring-int-cancellationtoken) holds at most. |
| [`TenantService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider, TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>, ICurrentUser, IStarterRoleTexts?, NewTenantStarterRoles?)`](#tenantserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-tenancycatalogue-timeprovider-tenancyoptionsttenantid-tseatid-tunitid-troleid-icurrentuser-istarterroletexts-newtenantstarterroles) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`ProvisionAsync(TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId>, CancellationToken)`](#provisionasynctenanttoprovisionttenant-ttenantid-tunit-tunitid-tseat-tseatid-troleid-cancellationtoken) | Provisions a tenant, in one save: the tenant, its organization with the root, a role copied from every starter role seeded for its shape, and a first seat for the administrator's identity, placed at the root and granted the administrators' role there with no end. |
| [`ChangeShapeAsync(TenantShape, IReadOnlyDictionary<string, TRoleId>?, CultureInfo?, CancellationToken)`](#changeshapeasynctenantshape-ireadonlydictionarystring-troleid-cultureinfo-cancellationtoken) | Changes a flat tenant into a hierarchical one, and gives it a copy of every starter role seeded for the new shape it has no copy of yet. |
| [`SuspendAsync(string?, CancellationToken)`](#suspendasyncstring-cancellationtoken) | Suspends the caller's tenant: system work in that tenant only. |
| [`ReactivateAsync(CancellationToken)`](#reactivateasynccancellationtoken) | Puts the caller's suspended tenant back in use: system work in that tenant only. |
| [`ReopenAsync(CancellationToken)`](#reopenasynccancellationtoken) | Puts the caller's closed tenant back in use. |
| [`CloseAsync(string?, CancellationToken)`](#closeasyncstring-cancellationtoken) | Closes the caller's tenant. |
| [`ListAsync(string?, int, CancellationToken)`](#listasyncstring-int-cancellationtoken) | A page of the tenants of the application, for its operators, by slug: those after the last tenant of the page before, or the first ones. |
| [`NameAsync(TTenantId, CancellationToken)`](#nameasyncttenantid-cancellationtoken) | The name of `tenant`, which is its organization's name, for a caller outside that tenant. |

#### `TenantService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider, TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>, ICurrentUser, IStarterRoleTexts?, NewTenantStarterRoles?)`

```csharp
public TenantService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    TenancyCatalogue catalogue,
    TimeProvider clock,
    TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId> options,
    ICurrentUser user,
    IStarterRoleTexts? starterRoleTexts = null,
    NewTenantStarterRoles? otherModules = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where the tenant is loaded and saved.
- `catalogue`: The starter roles a new tenant is given.
- `clock`: What "now" is.
- `options`: Which token roles are operators', for the tenants an operator lists.
- `user`: Who is calling, as the toolkit says: the operator that lists the tenants.
- `starterRoleTexts`: The starter roles' names and descriptions in a tenant's language, when the application registered some; otherwise every role made from a starter role gets the catalogue's texts, but the role of the default administrators' starter role, which the package adds, gets the package's own texts in that language, English or Dutch.
- `otherModules`: Runs another module's starter roles after a tenant is provisioned ([`ITenantStarterRoles`](catalogue.md#itenantstarterroles)). Without it, none run.

#### `ProvisionAsync(TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId>, CancellationToken)`

```csharp
public Task<Result<TTenant>> ProvisionAsync(
    TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId> command,
    CancellationToken cancellationToken)
```

Provisions a tenant, in one save: the tenant, its organization with the root, a role copied from every starter role seeded for its shape, and a first seat for the administrator's identity, placed at the root and granted the administrators' role there with no end. That role holds what the administrators' starter role seeded for the shape holds, which is every live permission unless the starter role lists its own. The tenant is active when the save is done.

The roles are named as the catalogue names its starter roles, or, with a language and an [`IStarterRoleTexts`](catalogue.md#istarterroletexts) registered, in that language. The role of [`TenancyStarterRoles.DefaultAdministrators`](catalogue.md#defaultadministrators), for an application that declares no administrators' starter role, is named in that language by the application's texts, or else by the package's own, in English or Dutch. The fields the application added to its tenant, unit and seat classes are set by the command's callbacks, before the tenant is activated and in the same save.

Only system work outside any tenant provisions one, and it does not do so with that power: once it knows the new tenant's id, everything else, the check that the slug is free and the save included, runs as system work inside the new tenant ([`TenancyWork.BeginSystemIn<TTenantId, TSeatId>`](access.md#beginsysteminttenantid-tseatid-string-1)), so it writes that tenant's rows and nothing else. On a database that keeps tenants apart by itself, such as Postgres with row level security, the slug check then sees no other tenant, and the unique index on the slug is what refuses one that is taken.

The organization, the first seat and the roles belong to the tenant, and are read through the other services by a request that names the new tenant. Imports and seeding that need fixed ids pass them in the command.

After the save, still as system work in the new tenant, every registered [`ITenantStarterRoles`](catalogue.md#itenantstarterroles) runs, each in a scope of its own: another module's starter roles. This is not one transaction. A module has its own context, so the tenant is saved first. A failure there does not fail provisioning: it is logged as an error, the tenant is returned, and the next `services.SyncStarterRoles()` makes the role.

**Parameters**

- `command`: What to provision.
- `cancellationToken`: Cancels the work.

**Returns**: The new tenant, active.

**Exceptions**

- `InvalidValueObjectException`: The slug does not follow [`TenantSlug.Pattern`](entity-framework.md#tenantslug).
- `ArgumentException`: The command's role ids name a starter role the tenant is not given, or give one id twice.
- `InvalidOperationException`: The caller is system work in a tenant rather than outside any.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.Slug-Taken`, `Tenancy.Role.Name-Taken` when two starter roles are named alike in the tenant's language, and what the aggregates refuse: an invalid name, a starter role's translated one included, or an empty identity.

**Example**

An operator's command that names no tenant runs as operator work in no tenant, which provisioning needs. A sign-up form begins `access.BeginSystem()` around the call instead.

```csharp
[Operator]
public sealed record ProvisionTenant(string Slug, string Name, Guid Administrator) : ICommand<Tenant>, ITenancyRequest;

// In its handler:
return await tenants.ProvisionAsync(
    new TenantToProvision(command.Slug, command.Name, TenantShape.Hierarchical, RootName: command.Name, AdminIdentity: command.Administrator),
    cancellationToken);
```

#### `ChangeShapeAsync(TenantShape, IReadOnlyDictionary<string, TRoleId>?, CultureInfo?, CancellationToken)`

```csharp
public Task<Result<TTenant>> ChangeShapeAsync(
    TenantShape to,
    IReadOnlyDictionary<string, TRoleId>? roleIds,
    CultureInfo? language,
    CancellationToken cancellationToken)
```

Changes a flat tenant into a hierarchical one, and gives it a copy of every starter role seeded for the new shape it has no copy of yet. No grant changes: who held what at the root still does. Where the two shapes have administrators' starter roles of their own, the tenant gets the role of the starter role seeded for the new shape with the permissions that starter role holds, and nobody is given it: the administrators keep the role they have, and give the new one as they see fit.

**Parameters**

- `to`: The new shape.
- `roleIds`: The ids of the new roles, by starter role key, for imports and seeding; the rest get new ids.
- `language`: The language the new roles are named in, usually the tenant's, which the application keeps: each starter role's texts are asked of the application's [`IStarterRoleTexts`](catalogue.md#istarterroletexts) in it. `null`, or an application that registered no texts, keeps the catalogue's own; the default administrators' starter role, which the package adds, gets the package's own texts in that language, English or Dutch, where the application's have none for it. The roles the tenant has already keep their names.
- `cancellationToken`: Cancels the work.

**Returns**: The tenant, in its new shape.

**Exceptions**

- `ArgumentException`: `roleIds` names a starter role of no role that would be made, or gives one id twice.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Tenant.Shape-Change`, `Tenancy.Tenant.State` for a closed tenant, `Tenancy.Role.Name-Taken` when a role of the tenant, or another new role, already has a new role's name, `Tenancy.Name-Invalid` for a starter role's translated name or description.

**Example**

```csharp
var tenant = await tenants.ChangeShapeAsync(TenantShape.Hierarchical, roleIds: null, language: null, cancellationToken);
```

#### `SuspendAsync(string?, CancellationToken)`

```csharp
public Task<Result<TTenant>> SuspendAsync(string? reason, CancellationToken cancellationToken)
```

Suspends the caller's tenant: system work in that tenant only.

**Parameters**

- `reason`: Why, or `null` for no reason.
- `cancellationToken`: Cancels the work.

**Returns**: The tenant, suspended.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`, `Tenancy.Name-Invalid` for a reason that is too long.

**Example**

An operator's command. `[Operator]` runs its handler as operator work in the tenant of the `[ForTenant]` member:

```csharp
[Operator]
public sealed record SuspendTenantCommand([ForTenant] TenantId Tenant, string? Reason) : ICommand<Tenant>, ITenancyRequest;

// In its handler:
return await tenants.SuspendAsync(command.Reason, cancellationToken);
```

#### `ReactivateAsync(CancellationToken)`

```csharp
public Task<Result<TTenant>> ReactivateAsync(CancellationToken cancellationToken)
```

Puts the caller's suspended tenant back in use: system work in that tenant only.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: The tenant, active again.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`.

**Example**

A job that puts a tenant back in use once its invoice is paid:

```csharp
using (access.BeginSystemIn(invoice.Tenant))
{
    await tenants.ReactivateAsync(cancellationToken);
}
```

#### `ReopenAsync(CancellationToken)`

```csharp
public Task<Result<TTenant>> ReopenAsync(CancellationToken cancellationToken)
```

Puts the caller's closed tenant back in use. Only system work in that tenant can call this method. The seats, the units, the roles and the grants are as they were at the closing. The next `services.SyncStarterRoles()` gives the tenant the changes that the starter roles got in the meantime. System work can remove the last administrator of a closed tenant. This method does not check that an administrator remains.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: The tenant, active again.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`.

**Example**

In the handler of an operator's command marked `[Operator]`, with the tenant on a `[ForTenant]` member:

```csharp
return await tenants.ReopenAsync(cancellationToken);
```

#### `CloseAsync(string?, CancellationToken)`

```csharp
public Task<Result<TTenant>> CloseAsync(string? reason, CancellationToken cancellationToken)
```

Closes the caller's tenant. Only system work in that tenant can call this method. [`ITenantService.ReopenAsync`](#reopenasynccancellationtoken-1) puts the tenant back in use.

**Parameters**

- `reason`: Why, or `null` for no reason.
- `cancellationToken`: Cancels the work.

**Returns**: The tenant, closed.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`, `Tenancy.Name-Invalid` for a reason that is too long.

**Example**

In the handler of an operator's command marked `[Operator]`, with the tenant on a `[ForTenant]` member:

```csharp
return await tenants.CloseAsync(command.Reason, cancellationToken);
```

#### `ListAsync(string?, int, CancellationToken)`

```csharp
public Task<Result<TenantPage>> ListAsync(
    string? after,
    int size,
    CancellationToken cancellationToken)
```

A page of the tenants of the application, for its operators, by slug: those after the last tenant of the page before, or the first ones. Each comes with its name and how many of its seats are in use. It reads, and changes nothing.

Only an operator asks: a signed-in user whose token carries one of [`TenancyOptions.OperatorTokenRoles`](#operatortokenroles). An operator holds no seat and acts in no tenant, so this is the one read that asks the toolkit's current user rather than the Tenancy user. It reads as that caller, never as the system: on a database that keeps tenants apart by itself, such as Postgres with row level security, the operator's own database role and its policies decide what it reads, and a host that mapped no such role reads nothing.

The application's own work that has to visit every tenant, a sweep say, does not go through here: it asks which tenants there are in a scope of its own, `access.TenantsToSweepAsync(scope)`, and then works in each.

**Parameters**

- `after`: [`TenantService.TenantPage.Next`](#tenantservicetenantpage) of the page before, or `null` for the first page. It is a marker the service made, and means nothing to anyone else.
- `size`: How many tenants the page holds: 1 to [`MostPerPage`](#tenantservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid).
- `cancellationToken`: Cancels the read.

**Returns**: The page: each tenant with its name and its number of active seats, and the marker of the next page, or `null` on the last page.

**Remarks**

The refusals of the result: `Tenancy.OperatorsOnly` for anyone but an operator, checked before anything else, so nobody else learns what a page holds; `Tenancy.PageSize-Invalid`, with `Max`; `Tenancy.Cursor-Invalid` for a marker the service did not make. Each of the last two names its input in the argument `Field`: `size` and `after`.

**Example**

The handler of an operator's query marked `[Operator]`:

```csharp
var page = await tenants.ListAsync(query.After, size: 50, cancellationToken);
// page.Items: each listing's Tenant, Name and ActiveSeats; page.Next: the marker of the next page
```

#### `NameAsync(TTenantId, CancellationToken)`

```csharp
public Task<string?> NameAsync(TTenantId tenant, CancellationToken cancellationToken)
```

The name of `tenant`, which is its organization's name, for a caller outside that tenant. It reads, and changes nothing.

- An operator ([`TenancyOptions.OperatorTokenRoles`](#operatortokenroles)) reads the name of any tenant, past the tenant filter, as [`ITenantService.ListAsync`](#listasyncstring-int-cancellationtoken-1) reads the names.
- Anyone else reads the name of a tenant where their identity holds a seat, through the function that the tenant picker reads, and otherwise the organization the caller reads in the open tenant.

A GraphQL field `Tenant.name` calls it, so the answer of a command that a caller sends outside the tenant, such as provisioning a tenant or accepting an invitation, names the tenant.

**Parameters**

- `tenant`: The tenant.
- `cancellationToken`: Cancels the read.

**Returns**: The name, or `null` for a tenant that the caller may not read. On a database without policies of its own, the function of the tenant picker answers nothing, so a caller who is no operator reads only the name of the open tenant.

**Example**

```csharp
[ObjectType<Tenant>]
public static partial class TenantType
{
    public static Task<string?> GetNameAsync([Parent] Tenant tenant, TenantService tenants, CancellationToken cancellationToken)
        => tenants.NameAsync(tenant.Id, cancellationToken);
}
```

### `TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId>`

```csharp
public record TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

What a new tenant is provisioned with, for `TenantService.ProvisionAsync`. Your code makes it as `TenantToProvision`, a record the generator writes, closed over your classes and ids:

```csharp
var tenant = await tenants.ProvisionAsync(new TenantToProvision(
    Slug: command.Slug,
    Name: command.Name,
    Shape: TenantShape.Hierarchical,
    RootName: command.Name,
    AdminIdentity: admin), cancellationToken);
```

Imports and seeding that need fixed ids pass them in: `TenantId`, `RootId`, `AdminSeatId` and `RoleIds`.

| Member | Summary |
|---|---|
| [`TenantToProvision(string, string, TenantShape, string, Guid?, TTenantId?, TUnitId?, TSeatId?, IReadOnlyDictionary<string, TRoleId>?, CultureInfo?, Action<TTenant>?, Action<TUnit>?, Action<TSeat>?)`](#tenanttoprovisionstring-string-tenantshape-string-guid-ttenantid-tunitid-tseatid-ireadonlydictionarystring-troleid-cultureinfo-actionttenant-actiontunit-actiontseat) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Slug { get; init; }` | The slug it is selected by; trimmed and lowercased. |
| `string Name { get; init; }` | The tenant's name, which is its organization's. |
| `TenantShape Shape { get; init; }` | Whether its organization is flat or a tree. |
| `string RootName { get; init; }` | The root unit's name. |
| `Guid? AdminIdentity { get; init; }` | The verified identity of the first administrator, or `null` for a tenant without a seat. The application can invite the first administrator later, with `InvitationService.IssueAsync` as system work in the tenant. The application sets the name of the seat in `ConfigureFirstSeat` when the seat class of the application has a name. |
| `TTenantId? TenantId { get; init; }` | The tenant's id, for imports and seeding; a new one otherwise. |
| `TUnitId? RootId { get; init; }` | The root's id, for imports and seeding; a new one otherwise. |
| `TSeatId? AdminSeatId { get; init; }` | The first seat's id, for imports and seeding; a new one otherwise. |
| `IReadOnlyDictionary<string, TRoleId>? RoleIds { get; init; }` | The ids of the roles copied from the starter roles, by starter role key; the others get new ids. |
| `CultureInfo? Language { get; init; }` | The language the tenant's roles are named in: each starter role's name and description are asked of the application's [`IStarterRoleTexts`](catalogue.md#istarterroletexts) in it. `null`, or an application that registered no texts, keeps the catalogue's own; the default administrators' starter role, which the package adds, falls back to the package's own texts in it, English or Dutch. The package keeps no language itself: where the tenant remembers its language is a field of the application's tenant class, set in `ConfigureTenant`. |
| `Action<TTenant>? ConfigureTenant { get; init; }` | Sets the fields the application added to its tenant class, on the new tenant before it is activated, so they are saved in the same transaction and a domain event the class raises there goes out with the provisioning. When it throws, nothing is saved. |
| `Action<TUnit>? ConfigureRoot { get; init; }` | The same for the fields the application added to its unit class, on the root: what kind of unit it is, say, when the class keeps one. A unit raises no events of its own; the organization raises the root's. |
| `Action<TSeat>? ConfigureFirstSeat { get; init; }` | Sets the fields the application added to its seat class, on the seat of the first administrator. The service places this seat at the root and grants the administrators' role before it calls this action. For example, the action sets the name of the seat. A tenant without `AdminIdentity` has no first seat, so the service does not call this action. |

#### `TenantToProvision(string, string, TenantShape, string, Guid?, TTenantId?, TUnitId?, TSeatId?, IReadOnlyDictionary<string, TRoleId>?, CultureInfo?, Action<TTenant>?, Action<TUnit>?, Action<TSeat>?)`

```csharp
public TenantToProvision(
    string Slug,
    string Name,
    TenantShape Shape,
    string RootName,
    Guid? AdminIdentity,
    TTenantId? TenantId = null,
    TUnitId? RootId = null,
    TSeatId? AdminSeatId = null,
    IReadOnlyDictionary<string, TRoleId>? RoleIds = null,
    CultureInfo? Language = null,
    Action<TTenant>? ConfigureTenant = null,
    Action<TUnit>? ConfigureRoot = null,
    Action<TSeat>? ConfigureFirstSeat = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Slug`: The slug it is selected by; trimmed and lowercased.
- `Name`: The tenant's name, which is its organization's.
- `Shape`: Whether its organization is flat or a tree.
- `RootName`: The root unit's name.
- `AdminIdentity`: The verified identity of the first administrator, or `null` for a tenant without a seat. The application can invite the first administrator later, with `InvitationService.IssueAsync` as system work in the tenant. The application sets the name of the seat in `ConfigureFirstSeat` when the seat class of the application has a name.
- `TenantId`: The tenant's id, for imports and seeding; a new one otherwise.
- `RootId`: The root's id, for imports and seeding; a new one otherwise.
- `AdminSeatId`: The first seat's id, for imports and seeding; a new one otherwise.
- `RoleIds`: The ids of the roles copied from the starter roles, by starter role key; the others get new ids.
- `Language`: The language the tenant's roles are named in: each starter role's name and description are asked of the application's [`IStarterRoleTexts`](catalogue.md#istarterroletexts) in it. `null`, or an application that registered no texts, keeps the catalogue's own; the default administrators' starter role, which the package adds, falls back to the package's own texts in it, English or Dutch. The package keeps no language itself: where the tenant remembers its language is a field of the application's tenant class, set in `ConfigureTenant`.
- `ConfigureTenant`: Sets the fields the application added to its tenant class, on the new tenant before it is activated, so they are saved in the same transaction and a domain event the class raises there goes out with the provisioning. When it throws, nothing is saved.
- `ConfigureRoot`: The same for the fields the application added to its unit class, on the root: what kind of unit it is, say, when the class keeps one. A unit raises no events of its own; the organization raises the root's.
- `ConfigureFirstSeat`: Sets the fields the application added to its seat class, on the seat of the first administrator. The service places this seat at the root and grants the administrators' role before it calls this action. For example, the action sets the name of the seat. A tenant without `AdminIdentity` has no first seat, so the service does not call this action.

### `ITenantService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface ITenantService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The interface of `TenantService`, closed over the same classes. Your code takes it as `ITenantService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `TenantService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`ProvisionAsync(TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId>, CancellationToken)`](#provisionasynctenanttoprovisionttenant-ttenantid-tunit-tunitid-tseat-tseatid-troleid-cancellationtoken-1) | Provisions a tenant, in one save: the tenant, its organization with the root, a role copied from every starter role seeded for its shape, and a first seat for the administrator's identity, placed at the root and granted the administrators' role there with no end. |
| [`ChangeShapeAsync(TenantShape, IReadOnlyDictionary<string, TRoleId>?, CultureInfo?, CancellationToken)`](#changeshapeasynctenantshape-ireadonlydictionarystring-troleid-cultureinfo-cancellationtoken-1) | Changes a flat tenant into a hierarchical one, and gives it a copy of every starter role seeded for the new shape it has no copy of yet. |
| [`SuspendAsync(string?, CancellationToken)`](#suspendasyncstring-cancellationtoken-1) | Suspends the caller's tenant: system work in that tenant only. |
| [`ReactivateAsync(CancellationToken)`](#reactivateasynccancellationtoken-1) | Puts the caller's suspended tenant back in use: system work in that tenant only. |
| [`ReopenAsync(CancellationToken)`](#reopenasynccancellationtoken-1) | Puts the caller's closed tenant back in use. |
| [`CloseAsync(string?, CancellationToken)`](#closeasyncstring-cancellationtoken-1) | Closes the caller's tenant. |
| [`ListAsync(string?, int, CancellationToken)`](#listasyncstring-int-cancellationtoken-1) | A page of the tenants of the application, for its operators, by slug: those after the last tenant of the page before, or the first ones. |
| [`NameAsync(TTenantId, CancellationToken)`](#nameasyncttenantid-cancellationtoken-1) | The name of `tenant`, which is its organization's name, for a caller outside that tenant. |

#### `ProvisionAsync(TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId>, CancellationToken)`

```csharp
Task<Result<TTenant>> ProvisionAsync(
    TenantToProvision<TTenant, TTenantId, TUnit, TUnitId, TSeat, TSeatId, TRoleId> command,
    CancellationToken cancellationToken)
```

Provisions a tenant, in one save: the tenant, its organization with the root, a role copied from every starter role seeded for its shape, and a first seat for the administrator's identity, placed at the root and granted the administrators' role there with no end. That role holds what the administrators' starter role seeded for the shape holds, which is every live permission unless the starter role lists its own. The tenant is active when the save is done.

The roles are named as the catalogue names its starter roles, or, with a language and an [`IStarterRoleTexts`](catalogue.md#istarterroletexts) registered, in that language. The role of [`TenancyStarterRoles.DefaultAdministrators`](catalogue.md#defaultadministrators), for an application that declares no administrators' starter role, is named in that language by the application's texts, or else by the package's own, in English or Dutch. The fields the application added to its tenant, unit and seat classes are set by the command's callbacks, before the tenant is activated and in the same save.

Only system work outside any tenant provisions one, and it does not do so with that power: once it knows the new tenant's id, everything else, the check that the slug is free and the save included, runs as system work inside the new tenant ([`TenancyWork.BeginSystemIn<TTenantId, TSeatId>`](access.md#beginsysteminttenantid-tseatid-string-1)), so it writes that tenant's rows and nothing else. On a database that keeps tenants apart by itself, such as Postgres with row level security, the slug check then sees no other tenant, and the unique index on the slug is what refuses one that is taken.

The organization, the first seat and the roles belong to the tenant, and are read through the other services by a request that names the new tenant. Imports and seeding that need fixed ids pass them in the command.

After the save, still as system work in the new tenant, every registered [`ITenantStarterRoles`](catalogue.md#itenantstarterroles) runs, each in a scope of its own: another module's starter roles. This is not one transaction. A module has its own context, so the tenant is saved first. A failure there does not fail provisioning: it is logged as an error, the tenant is returned, and the next `services.SyncStarterRoles()` makes the role.

**Parameters**

- `command`: What to provision.
- `cancellationToken`: Cancels the work.

**Returns**: The new tenant, active.

**Exceptions**

- `InvalidValueObjectException`: The slug does not follow [`TenantSlug.Pattern`](entity-framework.md#tenantslug).
- `ArgumentException`: The command's role ids name a starter role the tenant is not given, or give one id twice.
- `InvalidOperationException`: The caller is system work in a tenant rather than outside any.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.Slug-Taken`, `Tenancy.Role.Name-Taken` when two starter roles are named alike in the tenant's language, and what the aggregates refuse: an invalid name, a starter role's translated one included, or an empty identity.

**Example**

An operator's command that names no tenant runs as operator work in no tenant, which provisioning needs. A sign-up form begins `access.BeginSystem()` around the call instead.

```csharp
[Operator]
public sealed record ProvisionTenant(string Slug, string Name, Guid Administrator) : ICommand<Tenant>, ITenancyRequest;

// In its handler:
return await tenants.ProvisionAsync(
    new TenantToProvision(command.Slug, command.Name, TenantShape.Hierarchical, RootName: command.Name, AdminIdentity: command.Administrator),
    cancellationToken);
```

#### `ChangeShapeAsync(TenantShape, IReadOnlyDictionary<string, TRoleId>?, CultureInfo?, CancellationToken)`

```csharp
Task<Result<TTenant>> ChangeShapeAsync(
    TenantShape to,
    IReadOnlyDictionary<string, TRoleId>? roleIds,
    CultureInfo? language,
    CancellationToken cancellationToken)
```

Changes a flat tenant into a hierarchical one, and gives it a copy of every starter role seeded for the new shape it has no copy of yet. No grant changes: who held what at the root still does. Where the two shapes have administrators' starter roles of their own, the tenant gets the role of the starter role seeded for the new shape with the permissions that starter role holds, and nobody is given it: the administrators keep the role they have, and give the new one as they see fit.

**Parameters**

- `to`: The new shape.
- `roleIds`: The ids of the new roles, by starter role key, for imports and seeding; the rest get new ids.
- `language`: The language the new roles are named in, usually the tenant's, which the application keeps: each starter role's texts are asked of the application's [`IStarterRoleTexts`](catalogue.md#istarterroletexts) in it. `null`, or an application that registered no texts, keeps the catalogue's own; the default administrators' starter role, which the package adds, gets the package's own texts in that language, English or Dutch, where the application's have none for it. The roles the tenant has already keep their names.
- `cancellationToken`: Cancels the work.

**Returns**: The tenant, in its new shape.

**Exceptions**

- `ArgumentException`: `roleIds` names a starter role of no role that would be made, or gives one id twice.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Tenant.Shape-Change`, `Tenancy.Tenant.State` for a closed tenant, `Tenancy.Role.Name-Taken` when a role of the tenant, or another new role, already has a new role's name, `Tenancy.Name-Invalid` for a starter role's translated name or description.

**Example**

```csharp
var tenant = await tenants.ChangeShapeAsync(TenantShape.Hierarchical, roleIds: null, language: null, cancellationToken);
```

#### `SuspendAsync(string?, CancellationToken)`

```csharp
Task<Result<TTenant>> SuspendAsync(string? reason, CancellationToken cancellationToken)
```

Suspends the caller's tenant: system work in that tenant only.

**Parameters**

- `reason`: Why, or `null` for no reason.
- `cancellationToken`: Cancels the work.

**Returns**: The tenant, suspended.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`, `Tenancy.Name-Invalid` for a reason that is too long.

**Example**

An operator's command. `[Operator]` runs its handler as operator work in the tenant of the `[ForTenant]` member:

```csharp
[Operator]
public sealed record SuspendTenantCommand([ForTenant] TenantId Tenant, string? Reason) : ICommand<Tenant>, ITenancyRequest;

// In its handler:
return await tenants.SuspendAsync(command.Reason, cancellationToken);
```

#### `ReactivateAsync(CancellationToken)`

```csharp
Task<Result<TTenant>> ReactivateAsync(CancellationToken cancellationToken)
```

Puts the caller's suspended tenant back in use: system work in that tenant only.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: The tenant, active again.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`.

**Example**

A job that puts a tenant back in use once its invoice is paid:

```csharp
using (access.BeginSystemIn(invoice.Tenant))
{
    await tenants.ReactivateAsync(cancellationToken);
}
```

#### `ReopenAsync(CancellationToken)`

```csharp
Task<Result<TTenant>> ReopenAsync(CancellationToken cancellationToken)
```

Puts the caller's closed tenant back in use. Only system work in that tenant can call this method. The seats, the units, the roles and the grants are as they were at the closing. The next `services.SyncStarterRoles()` gives the tenant the changes that the starter roles got in the meantime. System work can remove the last administrator of a closed tenant. This method does not check that an administrator remains.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: The tenant, active again.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`.

**Example**

In the handler of an operator's command marked `[Operator]`, with the tenant on a `[ForTenant]` member:

```csharp
return await tenants.ReopenAsync(cancellationToken);
```

#### `CloseAsync(string?, CancellationToken)`

```csharp
Task<Result<TTenant>> CloseAsync(string? reason, CancellationToken cancellationToken)
```

Closes the caller's tenant. Only system work in that tenant can call this method. [`ReopenAsync`](#reopenasynccancellationtoken-1) puts the tenant back in use.

**Parameters**

- `reason`: Why, or `null` for no reason.
- `cancellationToken`: Cancels the work.

**Returns**: The tenant, closed.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Tenant.State`, `Tenancy.Name-Invalid` for a reason that is too long.

**Example**

In the handler of an operator's command marked `[Operator]`, with the tenant on a `[ForTenant]` member:

```csharp
return await tenants.CloseAsync(command.Reason, cancellationToken);
```

#### `ListAsync(string?, int, CancellationToken)`

```csharp
Task<Result<TenantPage>> ListAsync(string? after, int size, CancellationToken cancellationToken)
```

A page of the tenants of the application, for its operators, by slug: those after the last tenant of the page before, or the first ones. Each comes with its name and how many of its seats are in use. It reads, and changes nothing.

Only an operator asks: a signed-in user whose token carries one of [`TenancyOptions.OperatorTokenRoles`](#operatortokenroles). An operator holds no seat and acts in no tenant, so this is the one read that asks the toolkit's current user rather than the Tenancy user. It reads as that caller, never as the system: on a database that keeps tenants apart by itself, such as Postgres with row level security, the operator's own database role and its policies decide what it reads, and a host that mapped no such role reads nothing.

The application's own work that has to visit every tenant, a sweep say, does not go through here: it asks which tenants there are in a scope of its own, `access.TenantsToSweepAsync(scope)`, and then works in each.

**Parameters**

- `after`: [`TenantService.TenantPage.Next`](#tenantservicetenantpage) of the page before, or `null` for the first page. It is a marker the service made, and means nothing to anyone else.
- `size`: How many tenants the page holds: 1 to [`TenantService.MostPerPage`](#tenantservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid).
- `cancellationToken`: Cancels the read.

**Returns**: The page: each tenant with its name and its number of active seats, and the marker of the next page, or `null` on the last page.

**Remarks**

The refusals of the result: `Tenancy.OperatorsOnly` for anyone but an operator, checked before anything else, so nobody else learns what a page holds; `Tenancy.PageSize-Invalid`, with `Max`; `Tenancy.Cursor-Invalid` for a marker the service did not make. Each of the last two names its input in the argument `Field`: `size` and `after`.

**Example**

The handler of an operator's query marked `[Operator]`:

```csharp
var page = await tenants.ListAsync(query.After, size: 50, cancellationToken);
// page.Items: each listing's Tenant, Name and ActiveSeats; page.Next: the marker of the next page
```

#### `NameAsync(TTenantId, CancellationToken)`

```csharp
Task<string?> NameAsync(TTenantId tenant, CancellationToken cancellationToken)
```

The name of `tenant`, which is its organization's name, for a caller outside that tenant. It reads, and changes nothing.

- An operator ([`TenancyOptions.OperatorTokenRoles`](#operatortokenroles)) reads the name of any tenant, past the tenant filter, as [`ListAsync`](#listasyncstring-int-cancellationtoken-1) reads the names.
- Anyone else reads the name of a tenant where their identity holds a seat, through the function that the tenant picker reads, and otherwise the organization the caller reads in the open tenant.

A GraphQL field `Tenant.name` calls it, so the answer of a command that a caller sends outside the tenant, such as provisioning a tenant or accepting an invitation, names the tenant.

**Parameters**

- `tenant`: The tenant.
- `cancellationToken`: Cancels the read.

**Returns**: The name, or `null` for a tenant that the caller may not read. On a database without policies of its own, the function of the tenant picker answers nothing, so a caller who is no operator reads only the name of the open tenant.

**Example**

```csharp
[ObjectType<Tenant>]
public static partial class TenantType
{
    public static Task<string?> GetNameAsync([Parent] Tenant tenant, TenantService tenants, CancellationToken cancellationToken)
        => tenants.NameAsync(tenant.Id, cancellationToken);
}
```

### `TenantService.TenantListing`

```csharp
public sealed record TenantListing
```

A tenant as [`TenantService.ListAsync`](#listasyncstring-int-cancellationtoken) lists it for an operator: the tenant, the application's own class, with what is not on it, its name and how many of its seats are in use. It names no person, and no row of the tenant's.

| Member | Summary |
|---|---|
| [`TenantListing(TTenant, string, int)`](#tenantlistingttenant-string-int) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenant Tenant { get; init; }` | The tenant, the application's own class, read for the answer and tracked by nobody. |
| `string Name { get; init; }` | Its name, which is its organization's. |
| `int ActiveSeats { get; init; }` | How many of its seats are active now. |

#### `TenantListing(TTenant, string, int)`

```csharp
public TenantListing(TTenant Tenant, string Name, int ActiveSeats)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenant`: The tenant, the application's own class, read for the answer and tracked by nobody.
- `Name`: Its name, which is its organization's.
- `ActiveSeats`: How many of its seats are active now.

### `TenantService.TenantPage`

```csharp
public sealed record TenantPage
```

One page of the tenants an operator lists.

| Member | Summary |
|---|---|
| [`TenantPage(IReadOnlyList<TenantListing>, string?)`](#tenantpageireadonlylisttenantlisting-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<TenantListing> Items { get; init; }` | The tenants of the page, by slug. |
| `string? Next { get; init; }` | What to ask the next page with, or `null` when this is the last one. |

#### `TenantPage(IReadOnlyList<TenantListing>, string?)`

```csharp
public TenantPage(IReadOnlyList<TenantListing> Items, string? Next)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Items`: The tenants of the page, by slug.
- `Next`: What to ask the next page with, or `null` when this is the last one.

## Organization

Namespace `DTS.Tenancy.Services`.

### `IOrganizationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface IOrganizationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The interface of `OrganizationService`, closed over the same classes. Your code takes it as `IOrganizationService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `OrganizationService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`RenameAsync(string, CancellationToken)`](#renameasyncstring-cancellationtoken) | Renames the organization, which is the tenant's name. |
| [`AddUnitAsync(TUnitId, string, CancellationToken, TUnitId?, Action<TUnit>?)`](#addunitasynctunitid-string-cancellationtoken-tunitid-actiontunit) | Adds a unit below `parent`. |
| [`AddUnitAsync(TUnit, string, CancellationToken, TUnitId?, Action<TUnit>?)`](#addunitasynctunit-string-cancellationtoken-tunitid-actiontunit) | Adds a unit below `parent`, as [`AddUnitAsync`](#addunitasynctunitid-string-cancellationtoken-tunitid-actiontunit) does with its id. |
| [`RenameUnitAsync(TUnitId, string, CancellationToken)`](#renameunitasynctunitid-string-cancellationtoken) | Renames a unit. |
| [`RenameUnitAsync(TUnit, string, CancellationToken)`](#renameunitasynctunit-string-cancellationtoken) | Renames a unit, as [`RenameUnitAsync`](#renameunitasynctunitid-string-cancellationtoken) does with its id. |
| [`MoveUnitAsync(TUnitId, TUnitId, CancellationToken)`](#moveunitasynctunitid-tunitid-cancellationtoken) | Moves a unit, and everything below it, under another unit. |
| [`MoveUnitAsync(TUnit, TUnit, CancellationToken)`](#moveunitasynctunit-tunit-cancellationtoken) | Moves a unit under another unit, as [`MoveUnitAsync`](#moveunitasynctunitid-tunitid-cancellationtoken) does with their ids. |
| [`ArchiveUnitAsync(TUnitId, CancellationToken)`](#archiveunitasynctunitid-cancellationtoken) | Archives a unit. |
| [`ArchiveUnitAsync(TUnit, CancellationToken)`](#archiveunitasynctunit-cancellationtoken) | Archives a unit, as [`ArchiveUnitAsync`](#archiveunitasynctunitid-cancellationtoken) does with its id. |
| [`ReactivateUnitAsync(TUnitId, CancellationToken)`](#reactivateunitasynctunitid-cancellationtoken) | Reactivates an archived unit under an active parent. |
| [`ReactivateUnitAsync(TUnit, CancellationToken)`](#reactivateunitasynctunit-cancellationtoken) | Reactivates an archived unit, as [`ReactivateUnitAsync`](#reactivateunitasynctunitid-cancellationtoken) does with its id. |
| [`ListUnitsAsync(CancellationToken)`](#listunitsasynccancellationtoken) | The units the caller reads, by path: for a seat, the units it is placed in and every unit below them; for system work in the tenant, every unit. |
| [`ListAllUnitsAsync(CancellationToken)`](#listallunitsasynccancellationtoken) | Every unit of the caller's tenant, by path, whichever units the caller is placed in: for an organization chart that every member sees. |
| [`UnitsByIdAsync(IReadOnlyCollection<TUnitId>, CancellationToken)`](#unitsbyidasyncireadonlycollectiontunitid-cancellationtoken) | What the units among `ids` that are the caller's tenant's are called, by path, whichever of them the caller is placed under: a seat that works on something at a unit it is not placed under still reads what that unit is called, and so does one an application's restrictive rule keeps out of the organization. |

#### `RenameAsync(string, CancellationToken)`

```csharp
Task<Result<TOrganization>> RenameAsync(string name, CancellationToken cancellationToken)
```

Renames the organization, which is the tenant's name.

**Parameters**

- `name`: Its new name.
- `cancellationToken`: Cancels the work.

**Returns**: The organization, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Name-Invalid`.

**Example**

```csharp
var renamed = await organization.RenameAsync("Harbor Works Group", cancellationToken);
```

#### `AddUnitAsync(TUnitId, string, CancellationToken, TUnitId?, Action<TUnit>?)`

```csharp
Task<Result<TUnit>> AddUnitAsync(
    TUnitId parent,
    string name,
    CancellationToken cancellationToken,
    TUnitId? id = null,
    Action<TUnit>? configure = null)
```

Adds a unit below `parent`.

**Parameters**

- `parent`: The unit it hangs under.
- `name`: Its name.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its unit class, such as what kind of unit it is, on the new unit once the caller and the tree are checked and before the organization takes the unit in, so they are saved in the same transaction and the class's own rules judge them there. When it throws, the unit is not added: nothing is saved, by this call or by a later save in the same scope.

**Returns**: The new unit.

**Exceptions**

- `ArgumentException`: `id` is already a unit's: a mistake in the import or seeding that gave it, not a refusal.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses, `Tenancy.Tenant.Flat` first.

**Example**

A handler that adds a unit from a request, and sets a field the application added to its unit class:

```csharp
var unit = await organization.AddUnitAsync(command.Parent, command.Name, cancellationToken, configure: added => added.SetKind(command.Kind));
```

#### `AddUnitAsync(TUnit, string, CancellationToken, TUnitId?, Action<TUnit>?)`

```csharp
Task<Result<TUnit>> AddUnitAsync(
    TUnit parent,
    string name,
    CancellationToken cancellationToken,
    TUnitId? id = null,
    Action<TUnit>? configure = null)
```

Adds a unit below `parent`, as [`AddUnitAsync`](#addunitasynctunitid-string-cancellationtoken-tunitid-actiontunit) does with its id.

**Parameters**

- `parent`: The unit it hangs under.
- `name`: Its name.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its unit class, such as what kind of unit it is, on the new unit once the caller and the tree are checked and before the organization takes the unit in, so they are saved in the same transaction and the class's own rules judge them there. When it throws, the unit is not added: nothing is saved, by this call or by a later save in the same scope.

**Returns**: The new unit.

**Exceptions**

- `ArgumentException`: `id` is already a unit's: a mistake in the import or seeding that gave it, not a refusal.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses, `Tenancy.Tenant.Flat` first.

**Example**

```csharp
var northCoast = await organization.AddUnitAsync(north, "North Coast", cancellationToken);
```

#### `RenameUnitAsync(TUnitId, string, CancellationToken)`

```csharp
Task<Result<TUnit>> RenameUnitAsync(TUnitId unit, string name, CancellationToken cancellationToken)
```

Renames a unit.

**Parameters**

- `unit`: The unit.
- `name`: Its new name.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the unit, and what the organization refuses.

**Example**

```csharp
var unit = await organization.RenameUnitAsync(command.Unit, command.Name, cancellationToken);
```

#### `RenameUnitAsync(TUnit, string, CancellationToken)`

```csharp
Task<Result<TUnit>> RenameUnitAsync(TUnit unit, string name, CancellationToken cancellationToken)
```

Renames a unit, as [`RenameUnitAsync`](#renameunitasynctunitid-string-cancellationtoken) does with its id.

**Parameters**

- `unit`: The unit.
- `name`: Its new name.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the unit, and what the organization refuses.

**Example**

```csharp
var renamed = await organization.RenameUnitAsync(northCoast, "North Coast Yard", cancellationToken);
```

#### `MoveUnitAsync(TUnitId, TUnitId, CancellationToken)`

```csharp
Task<Result<TUnit>> MoveUnitAsync(
    TUnitId unit,
    TUnitId newParent,
    CancellationToken cancellationToken)
```

Moves a unit, and everything below it, under another unit. The caller needs the permission where the unit hangs now and where it goes, so a unit only moves between parts of the tree the caller manages both of. A move changes which grants reach the unit, so a seat moves it only as far as it could give and take away what that changes: the move gives the seat itself no permission it does not hold at the unit already, and none for longer than it holds it there; and it gives or takes away no permission that manages access, from anyone, that the seat does not hold at the unit for at least as long as that grant runs. The second part is containment, which goes when the application turns it off ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)): then a permission that manages access follows a move as any other does, and the move still gives the seat itself nothing.

**Parameters**

- `unit`: The unit.
- `newParent`: The unit it hangs under from now on.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, moved.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the current parent and at the new one, what the organization refuses, and `Tenancy.Grant.ExceedsOwn` naming the permissions the move would give the calling seat, or, while containment is on, give or take away from anyone, that it lacks at the unit, or lacks for long enough.

**Example**

```csharp
var moved = await organization.MoveUnitAsync(command.Unit, command.NewParent, cancellationToken);
```

#### `MoveUnitAsync(TUnit, TUnit, CancellationToken)`

```csharp
Task<Result<TUnit>> MoveUnitAsync(TUnit unit, TUnit newParent, CancellationToken cancellationToken)
```

Moves a unit under another unit, as [`MoveUnitAsync`](#moveunitasynctunitid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `unit`: The unit.
- `newParent`: The unit it hangs under from now on.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, moved.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the current parent and at the new one, what the organization refuses, and `Tenancy.Grant.ExceedsOwn` naming the permissions the move would give the calling seat, or, while containment is on, give or take away from anyone, that it lacks at the unit, or lacks for long enough.

**Example**

North Coast moves from North to South Bay. The grants held at North no longer reach it:

```csharp
var moved = await organization.MoveUnitAsync(northCoast, southBay, cancellationToken);
```

#### `ArchiveUnitAsync(TUnitId, CancellationToken)`

```csharp
Task<Result<TUnit>> ArchiveUnitAsync(TUnitId unit, CancellationToken cancellationToken)
```

Archives a unit. The caller needs the permission at its parent: archiving takes the unit out of the part of the tree above it. Seats placed there and rights held there keep working.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, archived.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses.

**Example**

```csharp
var archived = await organization.ArchiveUnitAsync(command.Unit, cancellationToken);
```

#### `ArchiveUnitAsync(TUnit, CancellationToken)`

```csharp
Task<Result<TUnit>> ArchiveUnitAsync(TUnit unit, CancellationToken cancellationToken)
```

Archives a unit, as [`ArchiveUnitAsync`](#archiveunitasynctunitid-cancellationtoken) does with its id.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, archived.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses.

**Example**

```csharp
var archived = await organization.ArchiveUnitAsync(northCoast, cancellationToken);
```

#### `ReactivateUnitAsync(TUnitId, CancellationToken)`

```csharp
Task<Result<TUnit>> ReactivateUnitAsync(TUnitId unit, CancellationToken cancellationToken)
```

Reactivates an archived unit under an active parent. The caller needs the permission at its parent, as archiving does. New units, placements and grants go to the unit again. The units below it stay archived.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, active.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, `Tenancy.Unit.NotArchived`, `Tenancy.Unit.NotActive` when the parent is archived.

**Example**

```csharp
var reactivated = await organization.ReactivateUnitAsync(command.Unit, cancellationToken);
```

#### `ReactivateUnitAsync(TUnit, CancellationToken)`

```csharp
Task<Result<TUnit>> ReactivateUnitAsync(TUnit unit, CancellationToken cancellationToken)
```

Reactivates an archived unit, as [`ReactivateUnitAsync`](#reactivateunitasynctunitid-cancellationtoken) does with its id.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, active.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, `Tenancy.Unit.NotArchived`, `Tenancy.Unit.NotActive` when the parent is archived.

**Example**

```csharp
var reactivated = await organization.ReactivateUnitAsync(northCoast, cancellationToken);
```

#### `ListUnitsAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<UnitInTree>>> ListUnitsAsync(CancellationToken cancellationToken)
```

The units the caller reads, by path: for a seat, the units it is placed in and every unit below them; for system work in the tenant, every unit. [`ListAllUnitsAsync`](#listallunitsasynccancellationtoken) returns every unit to a seat too. Each is the application's own unit, whole, with its path and depth beside it ([`OrganizationService.UnitInTree`](#organizationserviceunitintree)), so a field the application added to its unit class, such as what kind of unit it is, is shown from the units read here, with no statement more.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The units, each with its path and depth, by path. A seat that reads no unit of the organization gets none, and so does a seat outside it while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)).

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
foreach (var (unit, path, depth) in await organization.ListUnitsAsync(cancellationToken))
{
    // path: "Harbor Works / North / North Coast", depth: 3
}
```

#### `ListAllUnitsAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<UnitInTree>>> ListAllUnitsAsync(CancellationToken cancellationToken)
```

Every unit of the caller's tenant, by path, whichever units the caller is placed in: for an organization chart that every member sees. Each is the application's own unit, whole, with its path and depth beside it ([`OrganizationService.UnitInTree`](#organizationserviceunitintree)), as [`ListUnitsAsync`](#listunitsasynccancellationtoken) returns them.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: Every unit of the tenant, archived ones included, each with its path and depth, by path. A seat outside the organization gets none while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)), and so does a seat that a restrictive rule of the application's keeps out of the organization.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

No permission is asked. Tenancy's policies on Postgres let every seat inside the organization read every unit and every path, so the method reads them as the caller. An application that does not want every member to read the tree calls [`ListUnitsAsync`](#listunitsasynccancellationtoken) instead, and can narrow the reads further with a restrictive rule on its organization class.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var chart = await organization.ListAllUnitsAsync(cancellationToken);
// Rhea, placed at North, gets Harbor Works, North, North Coast and South Bay.
```

#### `UnitsByIdAsync(IReadOnlyCollection<TUnitId>, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<NamedUnit<TUnitId>>>> UnitsByIdAsync(
    IReadOnlyCollection<TUnitId> ids,
    CancellationToken cancellationToken)
```

What the units among `ids` that are the caller's tenant's are called, by path, whichever of them the caller is placed under: a seat that works on something at a unit it is not placed under still reads what that unit is called, and so does one an application's restrictive rule keeps out of the organization. So the answer is each unit's name, path and depth, and nothing more of it: on a database that keeps its own policies it comes from Tenancy's function that runs as its owner and answers the ids asked alone. An id of another tenant, or of no unit, is left out without a word. A seat outside the organization gets none, while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)).

**Parameters**

- `ids`: The units asked about, at most [`OrganizationService.MostIds`](#organizationservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: Each unit's id, name, path and depth, by path.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusal of the result: `Tenancy.Ids-TooMany`.

**Example**

The paths of the units a page of projects sits at, in one read:

```csharp
var named = await organization.UnitsByIdAsync([.. projects.Select(project => project.UnitId)], cancellationToken);
```

### `OrganizationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public class OrganizationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> : IOrganizationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The organization and its tree: renaming the organization, adding, renaming, moving and archiving units, and reading the units. Your code takes it as `OrganizationService`, a class the generator writes, closed over your classes and ids, and the container makes per scope.

Each change of a unit takes the unit, or its id. Both check the same: the service loads the organization itself and asks the caller's rights over what it loaded, never over the state of a unit it was handed. Each returns the unit as it changed it, the one the unit of work keeps.

Each change of a unit needs [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) where the change is made, so a seat that manages a region manages the units below it and nothing beside or above it. Two edits of the tree at the same time are kept apart by the organization's version. A move also changes what every permission held above the moved unit reaches, so it takes the access revision too.

The reads answer units as the application's own class, whole, with every field of its own, beside the path and depth that are not on it ([`OrganizationService.UnitInTree`](#organizationserviceunitintree)). Each is read for the answer and tracked by nobody. Paths are written from the root down, joined with `" / "`, and come from the closure of the tree, so a unit's path names the units above it even where the caller is not placed under those.

| Member | Summary |
|---|---|
| `MostIds = 200` | How many ids one question by id takes. |
| [`OrganizationService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider)`](#organizationserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-tenancycatalogue-timeprovider) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`RenameAsync(string, CancellationToken)`](#renameasyncstring-cancellationtoken-1) | Renames the organization, which is the tenant's name. |
| [`AddUnitAsync(TUnitId, string, CancellationToken, TUnitId?, Action<TUnit>?)`](#addunitasynctunitid-string-cancellationtoken-tunitid-actiontunit-1) | Adds a unit below `parent`. |
| [`AddUnitAsync(TUnit, string, CancellationToken, TUnitId?, Action<TUnit>?)`](#addunitasynctunit-string-cancellationtoken-tunitid-actiontunit-1) | Adds a unit below `parent`, as [`IOrganizationService.AddUnitAsync`](#addunitasynctunitid-string-cancellationtoken-tunitid-actiontunit) does with its id. |
| [`RenameUnitAsync(TUnitId, string, CancellationToken)`](#renameunitasynctunitid-string-cancellationtoken-1) | Renames a unit. |
| [`RenameUnitAsync(TUnit, string, CancellationToken)`](#renameunitasynctunit-string-cancellationtoken-1) | Renames a unit, as [`IOrganizationService.RenameUnitAsync`](#renameunitasynctunitid-string-cancellationtoken) does with its id. |
| [`MoveUnitAsync(TUnitId, TUnitId, CancellationToken)`](#moveunitasynctunitid-tunitid-cancellationtoken-1) | Moves a unit, and everything below it, under another unit. |
| [`MoveUnitAsync(TUnit, TUnit, CancellationToken)`](#moveunitasynctunit-tunit-cancellationtoken-1) | Moves a unit under another unit, as [`IOrganizationService.MoveUnitAsync`](#moveunitasynctunitid-tunitid-cancellationtoken) does with their ids. |
| [`ArchiveUnitAsync(TUnitId, CancellationToken)`](#archiveunitasynctunitid-cancellationtoken-1) | Archives a unit. |
| [`ArchiveUnitAsync(TUnit, CancellationToken)`](#archiveunitasynctunit-cancellationtoken-1) | Archives a unit, as [`IOrganizationService.ArchiveUnitAsync`](#archiveunitasynctunitid-cancellationtoken) does with its id. |
| [`ReactivateUnitAsync(TUnitId, CancellationToken)`](#reactivateunitasynctunitid-cancellationtoken-1) | Reactivates an archived unit under an active parent. |
| [`ReactivateUnitAsync(TUnit, CancellationToken)`](#reactivateunitasynctunit-cancellationtoken-1) | Reactivates an archived unit, as [`IOrganizationService.ReactivateUnitAsync`](#reactivateunitasynctunitid-cancellationtoken) does with its id. |
| [`ListUnitsAsync(CancellationToken)`](#listunitsasynccancellationtoken-1) | The units the caller reads, by path: for a seat, the units it is placed in and every unit below them; for system work in the tenant, every unit. |
| [`ListAllUnitsAsync(CancellationToken)`](#listallunitsasynccancellationtoken-1) | Every unit of the caller's tenant, by path, whichever units the caller is placed in: for an organization chart that every member sees. |
| [`UnitsByIdAsync(IReadOnlyCollection<TUnitId>, CancellationToken)`](#unitsbyidasyncireadonlycollectiontunitid-cancellationtoken-1) | What the units among `ids` that are the caller's tenant's are called, by path, whichever of them the caller is placed under: a seat that works on something at a unit it is not placed under still reads what that unit is called, and so does one an application's restrictive rule keeps out of the organization. |

#### `OrganizationService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider)`

```csharp
public OrganizationService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    TenancyCatalogue catalogue,
    TimeProvider clock)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where the organization is loaded and saved.
- `catalogue`: The permissions asked for.
- `clock`: What "now" is.

#### `RenameAsync(string, CancellationToken)`

```csharp
public Task<Result<TOrganization>> RenameAsync(string name, CancellationToken cancellationToken)
```

Renames the organization, which is the tenant's name.

**Parameters**

- `name`: Its new name.
- `cancellationToken`: Cancels the work.

**Returns**: The organization, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Name-Invalid`.

**Example**

```csharp
var renamed = await organization.RenameAsync("Harbor Works Group", cancellationToken);
```

#### `AddUnitAsync(TUnitId, string, CancellationToken, TUnitId?, Action<TUnit>?)`

```csharp
public Task<Result<TUnit>> AddUnitAsync(
    TUnitId parent,
    string name,
    CancellationToken cancellationToken,
    TUnitId? id = null,
    Action<TUnit>? configure = null)
```

Adds a unit below `parent`.

**Parameters**

- `parent`: The unit it hangs under.
- `name`: Its name.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its unit class, such as what kind of unit it is, on the new unit once the caller and the tree are checked and before the organization takes the unit in, so they are saved in the same transaction and the class's own rules judge them there. When it throws, the unit is not added: nothing is saved, by this call or by a later save in the same scope.

**Returns**: The new unit.

**Exceptions**

- `ArgumentException`: `id` is already a unit's: a mistake in the import or seeding that gave it, not a refusal.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses, `Tenancy.Tenant.Flat` first.

**Example**

A handler that adds a unit from a request, and sets a field the application added to its unit class:

```csharp
var unit = await organization.AddUnitAsync(command.Parent, command.Name, cancellationToken, configure: added => added.SetKind(command.Kind));
```

#### `AddUnitAsync(TUnit, string, CancellationToken, TUnitId?, Action<TUnit>?)`

```csharp
public Task<Result<TUnit>> AddUnitAsync(
    TUnit parent,
    string name,
    CancellationToken cancellationToken,
    TUnitId? id = null,
    Action<TUnit>? configure = null)
```

Adds a unit below `parent`, as [`IOrganizationService.AddUnitAsync`](#addunitasynctunitid-string-cancellationtoken-tunitid-actiontunit) does with its id.

**Parameters**

- `parent`: The unit it hangs under.
- `name`: Its name.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its unit class, such as what kind of unit it is, on the new unit once the caller and the tree are checked and before the organization takes the unit in, so they are saved in the same transaction and the class's own rules judge them there. When it throws, the unit is not added: nothing is saved, by this call or by a later save in the same scope.

**Returns**: The new unit.

**Exceptions**

- `ArgumentException`: `id` is already a unit's: a mistake in the import or seeding that gave it, not a refusal.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses, `Tenancy.Tenant.Flat` first.

**Example**

```csharp
var northCoast = await organization.AddUnitAsync(north, "North Coast", cancellationToken);
```

#### `RenameUnitAsync(TUnitId, string, CancellationToken)`

```csharp
public Task<Result<TUnit>> RenameUnitAsync(
    TUnitId unit,
    string name,
    CancellationToken cancellationToken)
```

Renames a unit.

**Parameters**

- `unit`: The unit.
- `name`: Its new name.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the unit, and what the organization refuses.

**Example**

```csharp
var unit = await organization.RenameUnitAsync(command.Unit, command.Name, cancellationToken);
```

#### `RenameUnitAsync(TUnit, string, CancellationToken)`

```csharp
public Task<Result<TUnit>> RenameUnitAsync(
    TUnit unit,
    string name,
    CancellationToken cancellationToken)
```

Renames a unit, as [`IOrganizationService.RenameUnitAsync`](#renameunitasynctunitid-string-cancellationtoken) does with its id.

**Parameters**

- `unit`: The unit.
- `name`: Its new name.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the unit, and what the organization refuses.

**Example**

```csharp
var renamed = await organization.RenameUnitAsync(northCoast, "North Coast Yard", cancellationToken);
```

#### `MoveUnitAsync(TUnitId, TUnitId, CancellationToken)`

```csharp
public Task<Result<TUnit>> MoveUnitAsync(
    TUnitId unit,
    TUnitId newParent,
    CancellationToken cancellationToken)
```

Moves a unit, and everything below it, under another unit. The caller needs the permission where the unit hangs now and where it goes, so a unit only moves between parts of the tree the caller manages both of. A move changes which grants reach the unit, so a seat moves it only as far as it could give and take away what that changes: the move gives the seat itself no permission it does not hold at the unit already, and none for longer than it holds it there; and it gives or takes away no permission that manages access, from anyone, that the seat does not hold at the unit for at least as long as that grant runs. The second part is containment, which goes when the application turns it off ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)): then a permission that manages access follows a move as any other does, and the move still gives the seat itself nothing.

**Parameters**

- `unit`: The unit.
- `newParent`: The unit it hangs under from now on.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, moved.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the current parent and at the new one, what the organization refuses, and `Tenancy.Grant.ExceedsOwn` naming the permissions the move would give the calling seat, or, while containment is on, give or take away from anyone, that it lacks at the unit, or lacks for long enough.

**Example**

```csharp
var moved = await organization.MoveUnitAsync(command.Unit, command.NewParent, cancellationToken);
```

#### `MoveUnitAsync(TUnit, TUnit, CancellationToken)`

```csharp
public Task<Result<TUnit>> MoveUnitAsync(
    TUnit unit,
    TUnit newParent,
    CancellationToken cancellationToken)
```

Moves a unit under another unit, as [`IOrganizationService.MoveUnitAsync`](#moveunitasynctunitid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `unit`: The unit.
- `newParent`: The unit it hangs under from now on.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, moved.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the current parent and at the new one, what the organization refuses, and `Tenancy.Grant.ExceedsOwn` naming the permissions the move would give the calling seat, or, while containment is on, give or take away from anyone, that it lacks at the unit, or lacks for long enough.

**Example**

North Coast moves from North to South Bay. The grants held at North no longer reach it:

```csharp
var moved = await organization.MoveUnitAsync(northCoast, southBay, cancellationToken);
```

#### `ArchiveUnitAsync(TUnitId, CancellationToken)`

```csharp
public Task<Result<TUnit>> ArchiveUnitAsync(TUnitId unit, CancellationToken cancellationToken)
```

Archives a unit. The caller needs the permission at its parent: archiving takes the unit out of the part of the tree above it. Seats placed there and rights held there keep working.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, archived.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses.

**Example**

```csharp
var archived = await organization.ArchiveUnitAsync(command.Unit, cancellationToken);
```

#### `ArchiveUnitAsync(TUnit, CancellationToken)`

```csharp
public Task<Result<TUnit>> ArchiveUnitAsync(TUnit unit, CancellationToken cancellationToken)
```

Archives a unit, as [`IOrganizationService.ArchiveUnitAsync`](#archiveunitasynctunitid-cancellationtoken) does with its id.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, archived.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, and what the organization refuses.

**Example**

```csharp
var archived = await organization.ArchiveUnitAsync(northCoast, cancellationToken);
```

#### `ReactivateUnitAsync(TUnitId, CancellationToken)`

```csharp
public Task<Result<TUnit>> ReactivateUnitAsync(TUnitId unit, CancellationToken cancellationToken)
```

Reactivates an archived unit under an active parent. The caller needs the permission at its parent, as archiving does. New units, placements and grants go to the unit again. The units below it stay archived.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, active.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, `Tenancy.Unit.NotArchived`, `Tenancy.Unit.NotActive` when the parent is archived.

**Example**

```csharp
var reactivated = await organization.ReactivateUnitAsync(command.Unit, cancellationToken);
```

#### `ReactivateUnitAsync(TUnit, CancellationToken)`

```csharp
public Task<Result<TUnit>> ReactivateUnitAsync(TUnit unit, CancellationToken cancellationToken)
```

Reactivates an archived unit, as [`IOrganizationService.ReactivateUnitAsync`](#reactivateunitasynctunitid-cancellationtoken) does with its id.

**Parameters**

- `unit`: The unit.
- `cancellationToken`: Cancels the work.

**Returns**: The unit, active.

**Remarks**

The refusals of the result: `Tenancy.Unit.NotFound`, `Tenancy.NotPermitted` without [`TenancyPermissions.UnitsManage`](catalogue.md#tenancypermissions) at the parent, `Tenancy.Unit.NotArchived`, `Tenancy.Unit.NotActive` when the parent is archived.

**Example**

```csharp
var reactivated = await organization.ReactivateUnitAsync(northCoast, cancellationToken);
```

#### `ListUnitsAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<UnitInTree>>> ListUnitsAsync(CancellationToken cancellationToken)
```

The units the caller reads, by path: for a seat, the units it is placed in and every unit below them; for system work in the tenant, every unit. [`IOrganizationService.ListAllUnitsAsync`](#listallunitsasynccancellationtoken) returns every unit to a seat too. Each is the application's own unit, whole, with its path and depth beside it ([`OrganizationService.UnitInTree`](#organizationserviceunitintree)), so a field the application added to its unit class, such as what kind of unit it is, is shown from the units read here, with no statement more.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The units, each with its path and depth, by path. A seat that reads no unit of the organization gets none, and so does a seat outside it while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)).

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
foreach (var (unit, path, depth) in await organization.ListUnitsAsync(cancellationToken))
{
    // path: "Harbor Works / North / North Coast", depth: 3
}
```

#### `ListAllUnitsAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<UnitInTree>>> ListAllUnitsAsync(CancellationToken cancellationToken)
```

Every unit of the caller's tenant, by path, whichever units the caller is placed in: for an organization chart that every member sees. Each is the application's own unit, whole, with its path and depth beside it ([`OrganizationService.UnitInTree`](#organizationserviceunitintree)), as [`IOrganizationService.ListUnitsAsync`](#listunitsasynccancellationtoken) returns them.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: Every unit of the tenant, archived ones included, each with its path and depth, by path. A seat outside the organization gets none while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)), and so does a seat that a restrictive rule of the application's keeps out of the organization.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

No permission is asked. Tenancy's policies on Postgres let every seat inside the organization read every unit and every path, so the method reads them as the caller. An application that does not want every member to read the tree calls [`IOrganizationService.ListUnitsAsync`](#listunitsasynccancellationtoken) instead, and can narrow the reads further with a restrictive rule on its organization class.

**Example**

```csharp
var chart = await organization.ListAllUnitsAsync(cancellationToken);
// Rhea, placed at North, gets Harbor Works, North, North Coast and South Bay.
```

#### `UnitsByIdAsync(IReadOnlyCollection<TUnitId>, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<NamedUnit<TUnitId>>>> UnitsByIdAsync(
    IReadOnlyCollection<TUnitId> ids,
    CancellationToken cancellationToken)
```

What the units among `ids` that are the caller's tenant's are called, by path, whichever of them the caller is placed under: a seat that works on something at a unit it is not placed under still reads what that unit is called, and so does one an application's restrictive rule keeps out of the organization. So the answer is each unit's name, path and depth, and nothing more of it: on a database that keeps its own policies it comes from Tenancy's function that runs as its owner and answers the ids asked alone. An id of another tenant, or of no unit, is left out without a word. A seat outside the organization gets none, while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)).

**Parameters**

- `ids`: The units asked about, at most [`MostIds`](#organizationservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: Each unit's id, name, path and depth, by path.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusal of the result: `Tenancy.Ids-TooMany`.

**Example**

The paths of the units a page of projects sits at, in one read:

```csharp
var named = await organization.UnitsByIdAsync([.. projects.Select(project => project.UnitId)], cancellationToken);
```

### `OrganizationService.UnitInTree`

```csharp
public sealed record UnitInTree
```

A unit, the application's own and whole, with where it sits in the tree: its path from the root and how deep it is. The unit carries its id, its parent, its name, its status and every field the application added, such as what kind of unit it is; the path and the depth are not on it. They come from the closure and the units above it, which the answer does not carry, as a seat lists only the units under its placements, so the application would need a read more to work them out. So that is all this adds, and an application shows a unit by what it selects ([`OrganizationService.ListUnitsAsync`](#listunitsasynccancellationtoken-1)).

**Remarks**

The unit was read for this answer and is tracked by nobody: nothing done to it is saved, by this question or by a save later in the same unit of work.

| Member | Summary |
|---|---|
| [`UnitInTree(TUnit, string, int)`](#unitintreetunit-string-int) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TUnit Unit { get; init; }` | The unit, the application's own class. |
| `string Path { get; init; }` | The names of the unit and the units above it, the root first, joined with `" / "`. |
| `int Depth { get; init; }` | How deep the unit is, the root being 1. |

#### `UnitInTree(TUnit, string, int)`

```csharp
public UnitInTree(TUnit Unit, string Path, int Depth)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Unit`: The unit, the application's own class.
- `Path`: The names of the unit and the units above it, the root first, joined with `" / "`.
- `Depth`: How deep the unit is, the root being 1.

**Remarks**

The unit was read for this answer and is tracked by nobody: nothing done to it is saved, by this question or by a save later in the same unit of work.

## Seats

Namespace `DTS.Tenancy.Services`.

### `ISeatService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface ISeatService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The interface of `SeatService`, closed over the same classes. Your code takes it as `ISeatService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `SeatService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`AddAsync(Guid, CancellationToken, TSeatId?, Action<TSeat>?, string?)`](#addasyncguid-cancellationtoken-tseatid-actiontseat-string) | Adds a seat for a verified identity, placed nowhere yet, of a kind the catalogue declares. |
| [`PlaceAsync(TSeatId, TUnitId, bool, CancellationToken)`](#placeasynctseatid-tunitid-bool-cancellationtoken) | Places a seat in an active unit. |
| [`PlaceAsync(TSeat, TUnit, bool, CancellationToken)`](#placeasynctseat-tunit-bool-cancellationtoken) | Places a seat in an active unit, as [`PlaceAsync`](#placeasynctseatid-tunitid-bool-cancellationtoken) does with their ids. |
| [`WithdrawAsync(TSeatId, TUnitId, CancellationToken)`](#withdrawasynctseatid-tunitid-cancellationtoken) | Withdraws a seat from a unit, revoking every role it holds there. |
| [`WithdrawAsync(TSeat, TUnit, CancellationToken)`](#withdrawasynctseat-tunit-cancellationtoken) | Withdraws a seat from a unit, as [`WithdrawAsync`](#withdrawasynctseatid-tunitid-cancellationtoken) does with their ids. |
| [`MakePrimaryAsync(TSeatId, TUnitId, CancellationToken)`](#makeprimaryasynctseatid-tunitid-cancellationtoken) | Makes a seat's placement in a unit its primary one. |
| [`MakePrimaryAsync(TSeat, TUnit, CancellationToken)`](#makeprimaryasynctseat-tunit-cancellationtoken) | Makes a seat's placement in a unit its primary one, as [`MakePrimaryAsync`](#makeprimaryasynctseatid-tunitid-cancellationtoken) does with their ids. |
| [`GrantAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) | Grants a seat a role at an active unit where it is placed, from now until `until`. |
| [`GrantAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`](#grantasynctseat-trole-tunit-datetimeoffset-string-cancellationtoken-datetimeoffset) | Grants a seat a role at a unit, as [`GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) does with their ids. |
| [`RevokeAsync(TSeatId, TRoleId, TUnitId, CancellationToken)`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) | Revokes a role a seat holds at a unit. |
| [`RevokeAsync(TSeat, TRole, TUnit, CancellationToken)`](#revokeasynctseat-trole-tunit-cancellationtoken) | Revokes a role a seat holds at a unit, as [`RevokeAsync`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) does with their ids. |
| [`ChangeGrantEndAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken)`](#changegrantendasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken) | Changes the end of a role a seat holds at a unit, and its reason. |
| [`ChangeGrantEndAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken)`](#changegrantendasynctseat-trole-tunit-datetimeoffset-string-cancellationtoken) | Changes the end of a role a seat holds at a unit, as [`ChangeGrantEndAsync`](#changegrantendasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken) does with their ids. |
| [`SuspendAsync(TSeatId, CancellationToken)`](#suspendasynctseatid-cancellationtoken) | Suspends a seat: its grants give it nothing until it is reactivated. |
| [`SuspendAsync(TSeat, CancellationToken)`](#suspendasynctseat-cancellationtoken) | Suspends a seat, as [`SuspendAsync`](#suspendasynctseatid-cancellationtoken) does with its id. |
| [`ChangeLicenceAsync(TSeatId, string, CancellationToken)`](#changelicenceasynctseatid-string-cancellationtoken) | Gives a seat another licence of its kind. |
| [`ChangeLicenceAsync(TSeat, string, CancellationToken)`](#changelicenceasynctseat-string-cancellationtoken) | Gives a seat another licence, as [`ChangeLicenceAsync`](#changelicenceasynctseatid-string-cancellationtoken) does with its id. |
| [`ReactivateAsync(TSeatId, CancellationToken)`](#reactivateasynctseatid-cancellationtoken) | Makes a suspended or deactivated seat active again. |
| [`ReactivateAsync(TSeat, CancellationToken)`](#reactivateasynctseat-cancellationtoken) | Makes a suspended or deactivated seat active again, as [`ReactivateAsync`](#reactivateasynctseatid-cancellationtoken) does with its id. |
| [`DeactivateAsync(TSeatId, CancellationToken)`](#deactivateasynctseatid-cancellationtoken) | Deactivates a seat. |
| [`DeactivateAsync(TSeat, CancellationToken)`](#deactivateasynctseat-cancellationtoken) | Deactivates a seat, as [`DeactivateAsync`](#deactivateasynctseatid-cancellationtoken) does with its id. |
| [`WhoAmIAsync(CancellationToken)`](#whoamiasynccancellationtoken) | Who the calling seat is, and what it may do where: its own seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every live permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). |
| [`OverviewAsync(TSeatId, CancellationToken)`](#overviewasynctseatid-cancellationtoken) | Any seat of the caller's tenant and what it may do where, as [`WhoAmIAsync`](#whoamiasynccancellationtoken) answers the caller's own: the seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). |
| [`OverviewAsync(TSeat, CancellationToken)`](#overviewasynctseat-cancellationtoken) | Any seat of the caller's tenant and what it may do where, as [`OverviewAsync`](#overviewasynctseatid-cancellationtoken) answers it by its id. |
| [`ListAsync(CancellationToken)`](#listasynccancellationtoken) | The tenant's seats, the application's own class, each whole and in the order of their ids: a seat has nothing of Tenancy's a person would order it by, so a screen orders what it shows by what it shows. |
| [`ByIdAsync(IReadOnlyCollection<TSeatId>, CancellationToken)`](#byidasyncireadonlycollectiontseatid-cancellationtoken) | The seats among `ids` that are in the caller's tenant, as [`ListAsync`](#listasynccancellationtoken) answers them: the application's own, whole, in the order of their ids. |
| [`PreviewGrantAsync(TRoleId, TUnitId, TSeatId?, DateTimeOffset?, CancellationToken)`](#previewgrantasynctroleid-tunitid-tseatid-datetimeoffset-cancellationtoken) | What a grant of `role` at `at` would give, and whether the caller may make it, with nothing written: for the dialog that gives a role, before the caller confirms. |
| [`HoldersAsync(IReadOnlyCollection<string>, TUnitId?, CancellationToken)`](#holdersasyncireadonlycollectionstring-tunitid-cancellationtoken) | Who holds each permission at a unit: the active seats with a right that applies now at the unit or above it, or at the root when `at` is `null`. |

#### `AddAsync(Guid, CancellationToken, TSeatId?, Action<TSeat>?, string?)`

```csharp
Task<Result<TSeat>> AddAsync(
    Guid identity,
    CancellationToken cancellationToken,
    TSeatId? id = null,
    Action<TSeat>? configure = null,
    string? kind = null)
```

Adds a seat for a verified identity, placed nowhere yet, of a kind the catalogue declares.

**Parameters**

- `identity`: The person's verified identity, the subject of their token.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise. An id that is already a seat's is a mistake in the import, which the save reports.
- `configure`: Sets the fields the application added to its seat class, such as the name it is shown by, on the new seat once the caller is checked and before the seat is handed to the repositories, so they are saved in the same transaction and the class's own rules judge them there. When it throws, the seat is not added: nothing is saved, by this call or by a later save in the same scope.
- `kind`: The seat's kind, one of the catalogue's [`TenancyCatalogue.SeatKinds`](catalogue.md#tenancycatalogue); `null` for its [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). The seat keeps it. A seat of a kind outside the organization is placed in no unit.

**Returns**: The new seat.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Seat.Identity-HasSeat`, `Tenancy.Seat.Identity-Required`.

**Example**

A seat for Leo, with the name the application's seat class keeps:

```csharp
var leo = await seats.AddAsync(command.Identity, cancellationToken, configure: seat => seat.Rename("Leo"));
```

A seat for a contractor, outside the organization:

```csharp
var seat = await seats.AddAsync(command.Identity, cancellationToken, kind: HarborSeatKinds.Contractor);
```

#### `PlaceAsync(TSeatId, TUnitId, bool, CancellationToken)`

```csharp
Task<Result<TSeat>> PlaceAsync(
    TSeatId seat,
    TUnitId unit,
    bool primary,
    CancellationToken cancellationToken)
```

Places a seat in an active unit.

**Parameters**

- `seat`: The seat.
- `unit`: The unit.
- `primary`: Whether this becomes the seat's primary placement.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, placed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, and what the seat refuses: `Tenancy.Seat.OutsideOrganization` for a seat of a kind outside the organization, placing itself, a second placement in the unit, a second primary.

**Example**

```csharp
var seat = await seats.PlaceAsync(command.Seat, command.Unit, command.Primary, cancellationToken);
```

#### `PlaceAsync(TSeat, TUnit, bool, CancellationToken)`

```csharp
Task<Result<TSeat>> PlaceAsync(
    TSeat seat,
    TUnit unit,
    bool primary,
    CancellationToken cancellationToken)
```

Places a seat in an active unit, as [`PlaceAsync`](#placeasynctseatid-tunitid-bool-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `unit`: The unit.
- `primary`: Whether this becomes the seat's primary placement.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, placed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, and what the seat refuses: `Tenancy.Seat.OutsideOrganization` for a seat of a kind outside the organization, placing itself, a second placement in the unit, a second primary.

**Example**

```csharp
leo = await seats.PlaceAsync(leo, northCoast, primary: true, cancellationToken);
```

#### `WithdrawAsync(TSeatId, TUnitId, CancellationToken)`

```csharp
Task<Result<TSeat>> WithdrawAsync(TSeatId seat, TUnitId unit, CancellationToken cancellationToken)
```

Withdraws a seat from a unit, revoking every role it holds there. When it holds any, the caller needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) there too, and, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), for each of those roles that manages access, its permissions that do, held there until at least that grant's end: taking a placement away takes its grants away. A role that manages no access needs none of its permissions.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, withdrawn.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
var seat = await seats.WithdrawAsync(command.Seat, command.Unit, cancellationToken);
```

#### `WithdrawAsync(TSeat, TUnit, CancellationToken)`

```csharp
Task<Result<TSeat>> WithdrawAsync(TSeat seat, TUnit unit, CancellationToken cancellationToken)
```

Withdraws a seat from a unit, as [`WithdrawAsync`](#withdrawasynctseatid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, withdrawn.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`.

**Example**

Leo leaves North Coast, with the roles he held there:

```csharp
leo = await seats.WithdrawAsync(leo, northCoast, cancellationToken);
```

#### `MakePrimaryAsync(TSeatId, TUnitId, CancellationToken)`

```csharp
Task<Result<TSeat>> MakePrimaryAsync(
    TSeatId seat,
    TUnitId unit,
    CancellationToken cancellationToken)
```

Makes a seat's placement in a unit its primary one.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with its new primary placement.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`.

**Example**

```csharp
var seat = await seats.MakePrimaryAsync(command.Seat, command.Unit, cancellationToken);
```

#### `MakePrimaryAsync(TSeat, TUnit, CancellationToken)`

```csharp
Task<Result<TSeat>> MakePrimaryAsync(TSeat seat, TUnit unit, CancellationToken cancellationToken)
```

Makes a seat's placement in a unit its primary one, as [`MakePrimaryAsync`](#makeprimaryasynctseatid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with its new primary placement.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`.

**Example**

```csharp
leo = await seats.MakePrimaryAsync(leo, southBay, cancellationToken);
```

#### `GrantAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`

```csharp
Task<Result<TSeat>> GrantAsync(
    TSeatId seat,
    TRoleId role,
    TUnitId at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken,
    DateTimeOffset? from = null)
```

Grants a seat a role at an active unit where it is placed, from now until `until`. With [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, a seat gives another seat any role that manages no access, for any period, and itself one for no longer than it holds [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) there. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a role that manages access it gives only while it holds there each of the role's permissions that manage access, for at least as long as the grant lasts, and never to itself: a seat whose own grant ends next week does not give such a role for good. Off, such a role goes as any other.

**Parameters**

- `seat`: The seat.
- `role`: The role, which must be active.
- `at`: The unit of one of the seat's placements.
- `until`: When the grant ends, or `null` for no end.
- `reason`: Why, or `null`.
- `cancellationToken`: Cancels the work.
- `from`: When the grant starts, for imports and seeding: system work only. A grant a seat makes starts now, and a seat that passes this is refused rather than silently ignored.

**Returns**: The seat, with the grant.

**Remarks**

The refusals of the result: `Tenancy.Grant.Start-SystemOnly`, `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Grant.SelfAppointment` for a role that manages access given to the caller itself while containment is on, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive` for an archived unit, `Tenancy.Grant.Period-Invalid`, and what the seat refuses.

**Example**

```csharp
var seat = await seats.GrantAsync(command.Seat, command.Role, command.Unit, command.Until, command.Reason, cancellationToken);
```

#### `GrantAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`

```csharp
Task<Result<TSeat>> GrantAsync(
    TSeat seat,
    TRole role,
    TUnit at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken,
    DateTimeOffset? from = null)
```

Grants a seat a role at a unit, as [`GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) does with their ids.

**Parameters**

- `seat`: The seat.
- `role`: The role, which must be active.
- `at`: The unit of one of the seat's placements.
- `until`: When the grant ends, or `null` for no end.
- `reason`: Why, or `null`.
- `cancellationToken`: Cancels the work.
- `from`: When the grant starts, for imports and seeding: system work only. A grant a seat makes starts now, and a seat that passes this is refused rather than silently ignored.

**Returns**: The seat, with the grant.

**Remarks**

The refusals of the result: `Tenancy.Grant.Start-SystemOnly`, `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Grant.SelfAppointment` for a role that manages access given to the caller itself while containment is on, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive` for an archived unit, `Tenancy.Grant.Period-Invalid`, and what the seat refuses.

**Example**

Rhea gives Leo the role Surveyor at North, with no end:

```csharp
leo = await seats.GrantAsync(leo, surveyor, at: north, until: null, reason: "Passed the survey course", cancellationToken);
```

#### `RevokeAsync(TSeatId, TRoleId, TUnitId, CancellationToken)`

```csharp
Task<Result<TSeat>> RevokeAsync(
    TSeatId seat,
    TRoleId role,
    TUnitId at,
    CancellationToken cancellationToken)
```

Revokes a role a seat holds at a unit. With [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, a seat takes away any role that manages no access, an archived role included, which manages nothing. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a role that manages access it takes away only while it holds there each of the role's permissions that manage access, until at least the grant's end, or for good for a grant with none; off, such a role goes as any other. A seat's own grant that applies now is its own hold, so a seat may take away its current roles.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, without the grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Grant.NotFound`.

**Example**

```csharp
var seat = await seats.RevokeAsync(command.Seat, command.Role, command.Unit, cancellationToken);
```

#### `RevokeAsync(TSeat, TRole, TUnit, CancellationToken)`

```csharp
Task<Result<TSeat>> RevokeAsync(
    TSeat seat,
    TRole role,
    TUnit at,
    CancellationToken cancellationToken)
```

Revokes a role a seat holds at a unit, as [`RevokeAsync`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, without the grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Grant.NotFound`.

**Example**

```csharp
leo = await seats.RevokeAsync(leo, surveyor, at: north, cancellationToken);
```

#### `ChangeGrantEndAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken)`

```csharp
Task<Result<TSeat>> ChangeGrantEndAsync(
    TSeatId seat,
    TRoleId role,
    TUnitId at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken)
```

Changes the end of a role a seat holds at a unit, and its reason. The caller needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit. A later end, or no end, gives the role for longer, so it is held to the rules of [`GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) with the new end, and needs an active role. An earlier end takes part of the grant away, so it is held to the rules of [`RevokeAsync`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) with the old end. An end on a grant with no end at the root may take away the tenant's last administrator, which is refused. The new end lies after now.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `until`: The new end, or `null` for no end.
- `reason`: Why; `null` keeps the grant's reason.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the changed grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.NotFound`, `Tenancy.Grant.Period-Invalid` for an end at or before now, `Tenancy.Role.NotActive` for a later end of a grant of an archived role, `Tenancy.Grant.SelfAppointment`, `Tenancy.Grant.ExceedsOwn` and `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
var seat = await seats.ChangeGrantEndAsync(command.Seat, command.Role, command.Unit, command.Until, command.Reason, cancellationToken);
```

#### `ChangeGrantEndAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken)`

```csharp
Task<Result<TSeat>> ChangeGrantEndAsync(
    TSeat seat,
    TRole role,
    TUnit at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken)
```

Changes the end of a role a seat holds at a unit, as [`ChangeGrantEndAsync`](#changegrantendasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `until`: The new end, or `null` for no end.
- `reason`: Why; `null` keeps the grant's reason.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the changed grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.NotFound`, `Tenancy.Grant.Period-Invalid` for an end at or before now, `Tenancy.Role.NotActive` for a later end of a grant of an archived role, `Tenancy.Grant.SelfAppointment`, `Tenancy.Grant.ExceedsOwn` and `Tenancy.Seat.LastAdmin`.

**Example**

Leo keeps the role Surveyor at North for one more month:

```csharp
leo = await seats.ChangeGrantEndAsync(leo, surveyor, at: north, until: now.AddMonths(1), reason: "Survey runs longer", cancellationToken);
```

#### `SuspendAsync(TSeatId, CancellationToken)`

```csharp
Task<Result<TSeat>> SuspendAsync(TSeatId seat, CancellationToken cancellationToken)
```

Suspends a seat: its grants give it nothing until it is reactivated. Suspending takes away every grant that has not ended, so, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), each of a role that manages access needs its permissions that do, held by the caller at that grant's unit until at least its end, as taking the role away would. A seat may suspend itself: its own grants that apply now are its own hold.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, suspended.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
var seat = await seats.SuspendAsync(command.Seat, cancellationToken);
```

#### `SuspendAsync(TSeat, CancellationToken)`

```csharp
Task<Result<TSeat>> SuspendAsync(TSeat seat, CancellationToken cancellationToken)
```

Suspends a seat, as [`SuspendAsync`](#suspendasynctseatid-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, suspended.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
tove = await seats.SuspendAsync(tove, cancellationToken);
```

#### `ChangeLicenceAsync(TSeatId, string, CancellationToken)`

```csharp
Task<Result<TSeat>> ChangeLicenceAsync(
    TSeatId seat,
    string licence,
    CancellationToken cancellationToken)
```

Gives a seat another licence of its kind. The method writes one column of the seat and no row of a role, a grant or a member. The seat holds what the new licence allows from its next request. Only system work in the tenant changes a licence. The application decides when a seat gets another licence, for example after a payment.

**Parameters**

- `seat`: The seat.
- `licence`: The name of a licence in [`ApplicationCatalogue.SeatLicences`](catalogue.md#applicationcatalogue) for the kind of the seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the licence.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Seat.NotFound`, and `Tenancy.Seat.Licence-Unknown` for a licence that the catalogue does not have for the kind of the seat.

**Example**

```csharp
using var scope = access.BeginSystemIn(tenant);
var seat = await seats.ChangeLicenceAsync(mira, "paid", cancellationToken);
```

#### `ChangeLicenceAsync(TSeat, string, CancellationToken)`

```csharp
Task<Result<TSeat>> ChangeLicenceAsync(
    TSeat seat,
    string licence,
    CancellationToken cancellationToken)
```

Gives a seat another licence, as [`ChangeLicenceAsync`](#changelicenceasynctseatid-string-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `licence`: The name of a licence in [`ApplicationCatalogue.SeatLicences`](catalogue.md#applicationcatalogue) for the kind of the seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the licence.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Seat.NotFound`, and `Tenancy.Seat.Licence-Unknown` for a licence that the catalogue does not have for the kind of the seat.

**Example**

```csharp
var seat = await seats.ChangeLicenceAsync(mira, "paid", cancellationToken);
```

#### `ReactivateAsync(TSeatId, CancellationToken)`

```csharp
Task<Result<TSeat>> ReactivateAsync(TSeatId seat, CancellationToken cancellationToken)
```

Makes a suspended or deactivated seat active again. A suspended seat gets back every grant that has not ended. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), the caller needs each access-managing permission of the role of each returned grant at the unit of that grant, until at least the end of that grant. Giving a role needs the same permissions. A deactivated seat keeps its identity and loses its placements and grants. The caller needs the permissions that [`WithdrawAsync`](#withdrawasynctseatid-tunitid-cancellationtoken) requires for each placement. After the reactivation of a deactivated seat, place the seat in a unit and grant it roles.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, active again.

**Remarks**

The refusals of the result:

- `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant. For a deactivated seat that still has grants, the caller also needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the units of those grants.
- `Tenancy.Seat.NotFound` for an unknown seat.
- `Tenancy.Grant.ExceedsOwn` when the caller lacks an access-managing permission of a grant's role.
- `Tenancy.Seat.State` for an active or invited seat.
- `Tenancy.Seat.Identity-Required` for the seat of an invitation that nobody accepted.

**Example**

```csharp
var seat = await seats.ReactivateAsync(command.Seat, cancellationToken);
```

#### `ReactivateAsync(TSeat, CancellationToken)`

```csharp
Task<Result<TSeat>> ReactivateAsync(TSeat seat, CancellationToken cancellationToken)
```

Makes a suspended or deactivated seat active again, as [`ReactivateAsync`](#reactivateasynctseatid-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, active again.

**Remarks**

The refusals of the result:

- `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant. For a deactivated seat that still has grants, the caller also needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the units of those grants.
- `Tenancy.Seat.NotFound` for an unknown seat.
- `Tenancy.Grant.ExceedsOwn` when the caller lacks an access-managing permission of a grant's role.
- `Tenancy.Seat.State` for an active or invited seat.
- `Tenancy.Seat.Identity-Required` for the seat of an invitation that nobody accepted.

**Example**

```csharp
tove = await seats.ReactivateAsync(tove, cancellationToken);
```

#### `DeactivateAsync(TSeatId, CancellationToken)`

```csharp
Task<Result<TSeat>> DeactivateAsync(TSeatId seat, CancellationToken cancellationToken)
```

Deactivates a seat. The placements and grants of the seat stay stored, and the grants give a deactivated seat no permissions. The caller needs the same permissions as for [`SuspendAsync`](#suspendasynctseatid-cancellationtoken). A seat may deactivate itself. [`ReactivateAsync`](#reactivateasynctseatid-cancellationtoken) makes the seat active again without its placements and grants.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, deactivated.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
var seat = await seats.DeactivateAsync(command.Seat, cancellationToken);
```

#### `DeactivateAsync(TSeat, CancellationToken)`

```csharp
Task<Result<TSeat>> DeactivateAsync(TSeat seat, CancellationToken cancellationToken)
```

Deactivates a seat, as [`DeactivateAsync`](#deactivateasynctseatid-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, deactivated.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
tove = await seats.DeactivateAsync(tove, cancellationToken);
```

#### `WhoAmIAsync(CancellationToken)`

```csharp
Task<Result<SeatOverview>> WhoAmIAsync(CancellationToken cancellationToken)
```

Who the calling seat is, and what it may do where: its own seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every live permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). A seat asks this about itself; any seat of the tenant, its own included, is [`OverviewAsync`](#overviewasynctseatid-cancellationtoken).

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The calling seat's overview.

**Remarks**

The seat is read as the lists read seats, untracked, and not loaded as a command loads one: nothing done to it is saved, by this question or by a save later in the same unit of work.

**Remarks**

The refusals of the result:

- `Tenancy.Seat.Lookup-Failed`: the lookup of the caller's seat threw.
- `Tenancy.NotSeated`: the caller is nobody for any other reason, or the caller is system work. System work has no seat to show.

**Example**

Whether to show the button that edits projects at North Coast:

```csharp
var me = await seats.WhoAmIAsync(cancellationToken);
var canEdit = me.Permissions.Any(held => held.Permission == "projects.edit" && held.Reaches.Any(unit => unit.Id == northCoast));
```

#### `OverviewAsync(TSeatId, CancellationToken)`

```csharp
Task<Result<SeatOverview>> OverviewAsync(TSeatId seat, CancellationToken cancellationToken)
```

Any seat of the caller's tenant and what it may do where, as [`WhoAmIAsync`](#whoamiasynccancellationtoken) answers the caller's own: the seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). Asked about the caller's own seat, it answers what [`WhoAmIAsync`](#whoamiasynccancellationtoken) answers.

**Parameters**

- `seat`: The seat asked about.
- `cancellationToken`: Cancels the read.

**Returns**: The seat's overview, as the caller reads it.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

It asks nothing of the caller beyond what every read asks, a seat of the tenant or system work in it. Who may see another person's access is the application's choice, so the request that asks this states it (`IRequireAccess.RequiredAccess`), as a request states it for everything else: `TenancyAccess.AtTenant(TenancyPermissions.SeatsManage)` for a tenant's administration, say, or `TenancyAccess.InTenant()` where the database's read rules are the rule.

What comes back is what the caller reads, through the repositories, as the lists read seats. On Postgres Tenancy's policies give a seat another seat's grants only where it may read them: at the units where it manages grants, seats or units and below them, or all of them when it manages roles for the whole tenant; and a read rule of the application's on its seat class decides which seats it reads at all. The permissions are worked out from the grants that were read, by the rule the rights are written by, since a database that keeps the rights shows a seat its own alone: a permission is shown where the caller reads the grant that gives it, and a seat that is not active holds none. Where no policy applies, on another database or in a context without row level security, every seat comes with all its grants and permissions, and the request's requirement is the only rule: choose it as the rule you mean.

The seat is read untracked, as the lists read seats: nothing done to it is saved, by this question or by a save later in the same unit of work.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. A seat the caller does not read gives `Tenancy.Seat.NotFound`. Examples are a seat of another tenant, a seat that does not exist and a seat that a read rule of the application leaves out. The catalogue can narrow seats outside the organization ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)). A seat outside the organization then reads only its own seat and the seats of its fellow members ([`ISeatFellows<TSeatId>`](queries.md#iseatfellowstseatid)). The refusal is the same in every case, so the caller cannot tell the cases apart.

**Example**

The units a seat is placed at, by path:

```csharp
var overview = await seats.OverviewAsync(command.Seat, cancellationToken);
var paths = overview.Seat.Placements.Select(placement => overview.UnitOf(placement.UnitId).Path);
```

#### `OverviewAsync(TSeat, CancellationToken)`

```csharp
Task<Result<SeatOverview>> OverviewAsync(TSeat seat, CancellationToken cancellationToken)
```

Any seat of the caller's tenant and what it may do where, as [`OverviewAsync`](#overviewasynctseatid-cancellationtoken) answers it by its id.

**Parameters**

- `seat`: The seat asked about.
- `cancellationToken`: Cancels the read.

**Returns**: The seat's overview, as the caller reads it.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

It asks nothing of the caller beyond what every read asks, a seat of the tenant or system work in it. Who may see another person's access is the application's choice, so the request that asks this states it (`IRequireAccess.RequiredAccess`), as a request states it for everything else: `TenancyAccess.AtTenant(TenancyPermissions.SeatsManage)` for a tenant's administration, say, or `TenancyAccess.InTenant()` where the database's read rules are the rule.

What comes back is what the caller reads, through the repositories, as the lists read seats. On Postgres Tenancy's policies give a seat another seat's grants only where it may read them: at the units where it manages grants, seats or units and below them, or all of them when it manages roles for the whole tenant; and a read rule of the application's on its seat class decides which seats it reads at all. The permissions are worked out from the grants that were read, by the rule the rights are written by, since a database that keeps the rights shows a seat its own alone: a permission is shown where the caller reads the grant that gives it, and a seat that is not active holds none. Where no policy applies, on another database or in a context without row level security, every seat comes with all its grants and permissions, and the request's requirement is the only rule: choose it as the rule you mean.

The seat is read untracked, as the lists read seats: nothing done to it is saved, by this question or by a save later in the same unit of work.

**Example**

```csharp
var overview = await seats.OverviewAsync(leo, cancellationToken);
```

#### `ListAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TSeat>>> ListAsync(CancellationToken cancellationToken)
```

The tenant's seats, the application's own class, each whole and in the order of their ids: a seat has nothing of Tenancy's a person would order it by, so a screen orders what it shows by what it shows. The application selects what it shows, a name its seat class keeps, or a profile of its own found by the seat's identity, from the seats read here, with no statement more.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The seats the caller reads, the application's own class, in the order of their ids.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

One statement, which reads every seat with its identity, its placements and their grants, and every field the application added; tracked by nobody, so nothing done to a seat is saved. The identity is the application's to keep: what leaves is what it selects.

No permission is asked, and only a database's own read rules narrow what of another seat is read: on Postgres, Tenancy's policies answer another seat's grants only where the caller may read them, and elsewhere, or in a context without row level security, every seat comes with all its placements and grants. Where another seat's grants are shown, the request that asks says who may see them, as a request that answers from [`OverviewAsync`](#overviewasynctseatid-cancellationtoken) does; select a list's seats into what every member may see.

A seat outside the organization reads its own seat and the seats of its fellow members on a resource of another package ([`ISeatFellows<TSeatId>`](queries.md#iseatfellowstseatid)), on every database, while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)). Each source of fellows is one statement before the seats are read. Each seat it reads comes without placements and grants, which are the organization's.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var people = (await seats.ListAsync(cancellationToken)).Select(seat => new { seat.Id, seat.DisplayName, seat.Status });
```

#### `ByIdAsync(IReadOnlyCollection<TSeatId>, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TSeat>>> ByIdAsync(
    IReadOnlyCollection<TSeatId> ids,
    CancellationToken cancellationToken)
```

The seats among `ids` that are in the caller's tenant, as [`ListAsync`](#listasynccancellationtoken) answers them: the application's own, whole, in the order of their ids. An id of another tenant, or of no seat, is left out without a word: the answer never says which.

**Parameters**

- `ids`: The seats asked about, at most [`SeatService.MostIds`](#seatservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: The seats found, the application's own class, in the order of their ids.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

Each seat comes with its placements and grants as [`ListAsync`](#listasynccancellationtoken) reads them, narrowed by the database's own read rules alone: select what the caller is shown. A seat outside the organization reads each seat without placements and grants while the catalogue narrows such seats.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusal of the result: `Tenancy.Ids-TooMany`.

**Example**

The seats of a project's crew, to show their names:

```csharp
var crew = await seats.ByIdAsync([.. project.Crew.Select(member => member.Seat)], cancellationToken);
```

#### `PreviewGrantAsync(TRoleId, TUnitId, TSeatId?, DateTimeOffset?, CancellationToken)`

```csharp
Task<Result<GrantPreview>> PreviewGrantAsync(
    TRoleId role,
    TUnitId at,
    TSeatId? seat,
    DateTimeOffset? until,
    CancellationToken cancellationToken)
```

What a grant of `role` at `at` would give, and whether the caller may make it, with nothing written: for the dialog that gives a role, before the caller confirms. With `seat` it runs the checks of [`GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) for that seat. Without a seat it runs the checks of `InvitationService.IssueAsync` for a role offered at the unit. A check that refuses is answered in [`SeatService.GrantPreview.Refusal`](#seatservicegrantpreview) rather than thrown. The command checks everything again when it runs.

**Parameters**

- `role`: The role.
- `at`: The unit the role would be granted at.
- `seat`: The seat it would go to, or `null` for a person still to be invited.
- `until`: When the grant would end, or `null` for no end.
- `cancellationToken`: Cancels the read.

**Returns**: The preview.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

It reads the roles, the organization the caller reads with its paths, and the seat, as [`OverviewAsync`](#overviewasynctseatid-cancellationtoken) reads them, and asks the caller's own rights as the checks do.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusals of the result: `Tenancy.Role.NotFound`, `Tenancy.Unit.NotFound` for a unit the caller does not read, and `Tenancy.Seat.NotFound` for a seat the caller does not read.

**Example**

The dialog that gives Leo the role Surveyor at North:

```csharp
var preview = await seats.PreviewGrantAsync(surveyor, north, leo, until: null, cancellationToken);
var blocked = preview.Refusal is not null; // "Tenancy.Grant.ExceedsOwn", with preview.Missing
var reaches = preview.Reaches.Select(unit => unit.Path);
```

#### `HoldersAsync(IReadOnlyCollection<string>, TUnitId?, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<PermissionHolders>>> HoldersAsync(
    IReadOnlyCollection<string> permissions,
    TUnitId? at,
    CancellationToken cancellationToken)
```

Who holds each permission at a unit: the active seats with a right that applies now at the unit or above it, or at the root when `at` is `null`. It answers every seat of the tenant, whatever grants the caller reads, so an empty state can name who can help. Only the permissions of [`ApplicationCatalogue.HoldersShown`](catalogue.md#applicationcatalogue) are answered. Another permission gets no entry, and so does every permission for a seat outside the organization while the catalogue narrows such seats.

**Parameters**

- `permissions`: The permissions asked about.
- `at`: The unit, or `null` for the root.
- `cancellationToken`: Cancels the read.

**Returns**: One [`SeatService.PermissionHolders`](#seatservicepermissionholders) per permission asked that is in [`ApplicationCatalogue.HoldersShown`](catalogue.md#applicationcatalogue), in the order asked.

**Remarks**

One read. On Postgres the read calls the function `permission_holders`, which runs as its owner, because the policies show a seat only its own rights.

**Remarks**

The refusals of the result: `Tenancy.Tenant.Required` outside a tenant.

**Example**

The empty state of a screen that names who may invite:

```csharp
var holders = await seats.HoldersAsync([TenancyPermissions.SeatsInvite], at: null, cancellationToken);
var ask = holders.Single().Seats; // the seats to show as "ask one of them"
```

### `SeatService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public class SeatService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> : ISeatService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

People's seats: adding them, placing them in units, granting them roles there, and suspending, reactivating or deactivating them; and what the screens show of them, who the caller is and what any seat may do where. Your code takes it as `SeatService`, a class the generator writes, closed over your classes and ids, and the container makes per scope.

Each command takes the domain objects, `GrantAsync(seat, role, at, ...)`, or their ids, as a request carries them. Both check the same: the service loads the seat, the role and the unit itself, and asks the caller's rights over what it loaded, never over the state of an object it was handed. Each command returns the seat as it changed it, the one the unit of work keeps.

Holding [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at a unit is enough to give roles there. The holder can give any active role of the tenant that manages no access. The role goes to a seat that is placed at that unit or below that unit. The holder can also take such a role away from that seat. The holder does not need the permissions of the role. A grant to another seat can have any end. A grant to the holder's seat ends no later than the holder's [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit.

A role that manages access (see [`TenancyCatalogue.AccessManagingPermissionsOf`](catalogue.md#accessmanagingpermissionsofrolefacts)) is contained. To give or take away such a role, the caller needs each access-managing permission of the role at the unit, until at least the end of the grant. A seat never gives such a role to itself. The same rule holds for these commands:

- `WithdrawAsync` removes the grants of the placement.
- `SuspendAsync` and `DeactivateAsync` keep the grants of the seat stored. The grants then give no permissions.
- `ReactivateAsync` of a suspended seat makes its grants give permissions again.
- `ReactivateAsync` of a deactivated seat removes its placements and grants.

The rules above do not apply to system work in a tenant. An application can turn containment off with [`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions). A role that manages access then follows the rule for a role that manages none. A change of a seat's status then needs only the permission that its command requires.

A command refuses a change that would leave a tenant without its last administrator. This check runs for every caller before the seat changes. A refused command leaves no change for a later save to write. A command refuses a seat of another tenant as not found.

A seat has a kind, one of the catalogue's, set as it is added and never changed. A seat of a kind outside the organization is placed in no unit, so it holds no organization role. While the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)), the reads answer one of them its own seat alone.

Nothing here names a seat: a seat has no name in Tenancy. What the application keeps on its seat class, a name it is shown by among it, it sets in the callback of [`AddAsync`](#addasyncguid-cancellationtoken-tseatid-actiontseat-string-1), and changes with a use case of its own, under a rule of its own.

The reads answer seats as the application's own class, whole: the seat with its identity, its placements and their grants and every field the application added. Each is read for the answer and tracked by nobody, so nothing done to one is saved, by the read or by a save later in the same unit of work. Whoever works in a tenant reads it: a seat of it, or system work in it. No permission is asked, so the request that asks says who may: what another seat holds where, above all, is a choice of the application's. On Postgres a read rule of the application's on its seat class may narrow which seats the caller reads.

| Member | Summary |
|---|---|
| `MostIds = 200` | How many ids one question by id takes. |
| [`SeatService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider, IEnumerable<ISeatFellows<TSeatId>>?)`](#seatserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-tenancycatalogue-timeprovider-ienumerableiseatfellowstseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`AddAsync(Guid, CancellationToken, TSeatId?, Action<TSeat>?, string?)`](#addasyncguid-cancellationtoken-tseatid-actiontseat-string-1) | Adds a seat for a verified identity, placed nowhere yet, of a kind the catalogue declares. |
| [`PlaceAsync(TSeatId, TUnitId, bool, CancellationToken)`](#placeasynctseatid-tunitid-bool-cancellationtoken-1) | Places a seat in an active unit. |
| [`PlaceAsync(TSeat, TUnit, bool, CancellationToken)`](#placeasynctseat-tunit-bool-cancellationtoken-1) | Places a seat in an active unit, as [`ISeatService.PlaceAsync`](#placeasynctseatid-tunitid-bool-cancellationtoken) does with their ids. |
| [`WithdrawAsync(TSeatId, TUnitId, CancellationToken)`](#withdrawasynctseatid-tunitid-cancellationtoken-1) | Withdraws a seat from a unit, revoking every role it holds there. |
| [`WithdrawAsync(TSeat, TUnit, CancellationToken)`](#withdrawasynctseat-tunit-cancellationtoken-1) | Withdraws a seat from a unit, as [`ISeatService.WithdrawAsync`](#withdrawasynctseatid-tunitid-cancellationtoken) does with their ids. |
| [`MakePrimaryAsync(TSeatId, TUnitId, CancellationToken)`](#makeprimaryasynctseatid-tunitid-cancellationtoken-1) | Makes a seat's placement in a unit its primary one. |
| [`MakePrimaryAsync(TSeat, TUnit, CancellationToken)`](#makeprimaryasynctseat-tunit-cancellationtoken-1) | Makes a seat's placement in a unit its primary one, as [`ISeatService.MakePrimaryAsync`](#makeprimaryasynctseatid-tunitid-cancellationtoken) does with their ids. |
| [`GrantAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset-1) | Grants a seat a role at an active unit where it is placed, from now until `until`. |
| [`GrantAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`](#grantasynctseat-trole-tunit-datetimeoffset-string-cancellationtoken-datetimeoffset-1) | Grants a seat a role at a unit, as [`ISeatService.GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) does with their ids. |
| [`RevokeAsync(TSeatId, TRoleId, TUnitId, CancellationToken)`](#revokeasynctseatid-troleid-tunitid-cancellationtoken-1) | Revokes a role a seat holds at a unit. |
| [`RevokeAsync(TSeat, TRole, TUnit, CancellationToken)`](#revokeasynctseat-trole-tunit-cancellationtoken-1) | Revokes a role a seat holds at a unit, as [`ISeatService.RevokeAsync`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) does with their ids. |
| [`ChangeGrantEndAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken)`](#changegrantendasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-1) | Changes the end of a role a seat holds at a unit, and its reason. |
| [`ChangeGrantEndAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken)`](#changegrantendasynctseat-trole-tunit-datetimeoffset-string-cancellationtoken-1) | Changes the end of a role a seat holds at a unit, as [`ISeatService.ChangeGrantEndAsync`](#changegrantendasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken) does with their ids. |
| [`SuspendAsync(TSeatId, CancellationToken)`](#suspendasynctseatid-cancellationtoken-1) | Suspends a seat: its grants give it nothing until it is reactivated. |
| [`SuspendAsync(TSeat, CancellationToken)`](#suspendasynctseat-cancellationtoken-1) | Suspends a seat, as [`ISeatService.SuspendAsync`](#suspendasynctseatid-cancellationtoken) does with its id. |
| [`ChangeLicenceAsync(TSeatId, string, CancellationToken)`](#changelicenceasynctseatid-string-cancellationtoken-1) | Gives a seat another licence of its kind. |
| [`ChangeLicenceAsync(TSeat, string, CancellationToken)`](#changelicenceasynctseat-string-cancellationtoken-1) | Gives a seat another licence, as [`ISeatService.ChangeLicenceAsync`](#changelicenceasynctseatid-string-cancellationtoken) does with its id. |
| [`ReactivateAsync(TSeatId, CancellationToken)`](#reactivateasynctseatid-cancellationtoken-1) | Makes a suspended or deactivated seat active again. |
| [`ReactivateAsync(TSeat, CancellationToken)`](#reactivateasynctseat-cancellationtoken-1) | Makes a suspended or deactivated seat active again, as [`ISeatService.ReactivateAsync`](#reactivateasynctseatid-cancellationtoken) does with its id. |
| [`DeactivateAsync(TSeatId, CancellationToken)`](#deactivateasynctseatid-cancellationtoken-1) | Deactivates a seat. |
| [`DeactivateAsync(TSeat, CancellationToken)`](#deactivateasynctseat-cancellationtoken-1) | Deactivates a seat, as [`ISeatService.DeactivateAsync`](#deactivateasynctseatid-cancellationtoken) does with its id. |
| [`WhoAmIAsync(CancellationToken)`](#whoamiasynccancellationtoken-1) | Who the calling seat is, and what it may do where: its own seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every live permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). |
| [`OverviewAsync(TSeatId, CancellationToken)`](#overviewasynctseatid-cancellationtoken-1) | Any seat of the caller's tenant and what it may do where, as [`ISeatService.WhoAmIAsync`](#whoamiasynccancellationtoken) answers the caller's own: the seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). |
| [`OverviewAsync(TSeat, CancellationToken)`](#overviewasynctseat-cancellationtoken-1) | Any seat of the caller's tenant and what it may do where, as [`ISeatService.OverviewAsync`](#overviewasynctseatid-cancellationtoken) answers it by its id. |
| [`ListAsync(CancellationToken)`](#listasynccancellationtoken-1) | The tenant's seats, the application's own class, each whole and in the order of their ids: a seat has nothing of Tenancy's a person would order it by, so a screen orders what it shows by what it shows. |
| [`ByIdAsync(IReadOnlyCollection<TSeatId>, CancellationToken)`](#byidasyncireadonlycollectiontseatid-cancellationtoken-1) | The seats among `ids` that are in the caller's tenant, as [`ISeatService.ListAsync`](#listasynccancellationtoken) answers them: the application's own, whole, in the order of their ids. |
| [`PreviewGrantAsync(TRoleId, TUnitId, TSeatId?, DateTimeOffset?, CancellationToken)`](#previewgrantasynctroleid-tunitid-tseatid-datetimeoffset-cancellationtoken-1) | What a grant of `role` at `at` would give, and whether the caller may make it, with nothing written: for the dialog that gives a role, before the caller confirms. |
| [`HoldersAsync(IReadOnlyCollection<string>, TUnitId?, CancellationToken)`](#holdersasyncireadonlycollectionstring-tunitid-cancellationtoken-1) | Who holds each permission at a unit: the active seats with a right that applies now at the unit or above it, or at the root when `at` is `null`. |

#### `SeatService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider, IEnumerable<ISeatFellows<TSeatId>>?)`

```csharp
public SeatService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    TenancyCatalogue catalogue,
    TimeProvider clock,
    IEnumerable<ISeatFellows<TSeatId>>? fellows = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where seats and roles are loaded and saved.
- `catalogue`: The permissions asked for, and which permissions are live.
- `clock`: What "now" is.
- `fellows`: The seats a seat outside the organization works with on a resource of another package, one source for each such resource. The reads answer those seats beside the caller's own while the catalogue narrows such seats. None when left out.

#### `AddAsync(Guid, CancellationToken, TSeatId?, Action<TSeat>?, string?)`

```csharp
public Task<Result<TSeat>> AddAsync(
    Guid identity,
    CancellationToken cancellationToken,
    TSeatId? id = null,
    Action<TSeat>? configure = null,
    string? kind = null)
```

Adds a seat for a verified identity, placed nowhere yet, of a kind the catalogue declares.

**Parameters**

- `identity`: The person's verified identity, the subject of their token.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise. An id that is already a seat's is a mistake in the import, which the save reports.
- `configure`: Sets the fields the application added to its seat class, such as the name it is shown by, on the new seat once the caller is checked and before the seat is handed to the repositories, so they are saved in the same transaction and the class's own rules judge them there. When it throws, the seat is not added: nothing is saved, by this call or by a later save in the same scope.
- `kind`: The seat's kind, one of the catalogue's [`TenancyCatalogue.SeatKinds`](catalogue.md#tenancycatalogue); `null` for its [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). The seat keeps it. A seat of a kind outside the organization is placed in no unit.

**Returns**: The new seat.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Seat.Identity-HasSeat`, `Tenancy.Seat.Identity-Required`.

**Example**

A seat for Leo, with the name the application's seat class keeps:

```csharp
var leo = await seats.AddAsync(command.Identity, cancellationToken, configure: seat => seat.Rename("Leo"));
```

A seat for a contractor, outside the organization:

```csharp
var seat = await seats.AddAsync(command.Identity, cancellationToken, kind: HarborSeatKinds.Contractor);
```

#### `PlaceAsync(TSeatId, TUnitId, bool, CancellationToken)`

```csharp
public Task<Result<TSeat>> PlaceAsync(
    TSeatId seat,
    TUnitId unit,
    bool primary,
    CancellationToken cancellationToken)
```

Places a seat in an active unit.

**Parameters**

- `seat`: The seat.
- `unit`: The unit.
- `primary`: Whether this becomes the seat's primary placement.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, placed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, and what the seat refuses: `Tenancy.Seat.OutsideOrganization` for a seat of a kind outside the organization, placing itself, a second placement in the unit, a second primary.

**Example**

```csharp
var seat = await seats.PlaceAsync(command.Seat, command.Unit, command.Primary, cancellationToken);
```

#### `PlaceAsync(TSeat, TUnit, bool, CancellationToken)`

```csharp
public Task<Result<TSeat>> PlaceAsync(
    TSeat seat,
    TUnit unit,
    bool primary,
    CancellationToken cancellationToken)
```

Places a seat in an active unit, as [`ISeatService.PlaceAsync`](#placeasynctseatid-tunitid-bool-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `unit`: The unit.
- `primary`: Whether this becomes the seat's primary placement.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, placed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, and what the seat refuses: `Tenancy.Seat.OutsideOrganization` for a seat of a kind outside the organization, placing itself, a second placement in the unit, a second primary.

**Example**

```csharp
leo = await seats.PlaceAsync(leo, northCoast, primary: true, cancellationToken);
```

#### `WithdrawAsync(TSeatId, TUnitId, CancellationToken)`

```csharp
public Task<Result<TSeat>> WithdrawAsync(
    TSeatId seat,
    TUnitId unit,
    CancellationToken cancellationToken)
```

Withdraws a seat from a unit, revoking every role it holds there. When it holds any, the caller needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) there too, and, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), for each of those roles that manages access, its permissions that do, held there until at least that grant's end: taking a placement away takes its grants away. A role that manages no access needs none of its permissions.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, withdrawn.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
var seat = await seats.WithdrawAsync(command.Seat, command.Unit, cancellationToken);
```

#### `WithdrawAsync(TSeat, TUnit, CancellationToken)`

```csharp
public Task<Result<TSeat>> WithdrawAsync(
    TSeat seat,
    TUnit unit,
    CancellationToken cancellationToken)
```

Withdraws a seat from a unit, as [`ISeatService.WithdrawAsync`](#withdrawasynctseatid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, withdrawn.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`.

**Example**

Leo leaves North Coast, with the roles he held there:

```csharp
leo = await seats.WithdrawAsync(leo, northCoast, cancellationToken);
```

#### `MakePrimaryAsync(TSeatId, TUnitId, CancellationToken)`

```csharp
public Task<Result<TSeat>> MakePrimaryAsync(
    TSeatId seat,
    TUnitId unit,
    CancellationToken cancellationToken)
```

Makes a seat's placement in a unit its primary one.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with its new primary placement.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`.

**Example**

```csharp
var seat = await seats.MakePrimaryAsync(command.Seat, command.Unit, cancellationToken);
```

#### `MakePrimaryAsync(TSeat, TUnit, CancellationToken)`

```csharp
public Task<Result<TSeat>> MakePrimaryAsync(
    TSeat seat,
    TUnit unit,
    CancellationToken cancellationToken)
```

Makes a seat's placement in a unit its primary one, as [`ISeatService.MakePrimaryAsync`](#makeprimaryasynctseatid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `unit`: The unit of one of its placements.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with its new primary placement.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.NotFound`, `Tenancy.Placement.NotFound`.

**Example**

```csharp
leo = await seats.MakePrimaryAsync(leo, southBay, cancellationToken);
```

#### `GrantAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`

```csharp
public Task<Result<TSeat>> GrantAsync(
    TSeatId seat,
    TRoleId role,
    TUnitId at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken,
    DateTimeOffset? from = null)
```

Grants a seat a role at an active unit where it is placed, from now until `until`. With [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, a seat gives another seat any role that manages no access, for any period, and itself one for no longer than it holds [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) there. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a role that manages access it gives only while it holds there each of the role's permissions that manage access, for at least as long as the grant lasts, and never to itself: a seat whose own grant ends next week does not give such a role for good. Off, such a role goes as any other.

**Parameters**

- `seat`: The seat.
- `role`: The role, which must be active.
- `at`: The unit of one of the seat's placements.
- `until`: When the grant ends, or `null` for no end.
- `reason`: Why, or `null`.
- `cancellationToken`: Cancels the work.
- `from`: When the grant starts, for imports and seeding: system work only. A grant a seat makes starts now, and a seat that passes this is refused rather than silently ignored.

**Returns**: The seat, with the grant.

**Remarks**

The refusals of the result: `Tenancy.Grant.Start-SystemOnly`, `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Grant.SelfAppointment` for a role that manages access given to the caller itself while containment is on, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive` for an archived unit, `Tenancy.Grant.Period-Invalid`, and what the seat refuses.

**Example**

```csharp
var seat = await seats.GrantAsync(command.Seat, command.Role, command.Unit, command.Until, command.Reason, cancellationToken);
```

#### `GrantAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken, DateTimeOffset?)`

```csharp
public Task<Result<TSeat>> GrantAsync(
    TSeat seat,
    TRole role,
    TUnit at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken,
    DateTimeOffset? from = null)
```

Grants a seat a role at a unit, as [`ISeatService.GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) does with their ids.

**Parameters**

- `seat`: The seat.
- `role`: The role, which must be active.
- `at`: The unit of one of the seat's placements.
- `until`: When the grant ends, or `null` for no end.
- `reason`: Why, or `null`.
- `cancellationToken`: Cancels the work.
- `from`: When the grant starts, for imports and seeding: system work only. A grant a seat makes starts now, and a seat that passes this is refused rather than silently ignored.

**Returns**: The seat, with the grant.

**Remarks**

The refusals of the result: `Tenancy.Grant.Start-SystemOnly`, `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Grant.SelfAppointment` for a role that manages access given to the caller itself while containment is on, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.NotFound`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive` for an archived unit, `Tenancy.Grant.Period-Invalid`, and what the seat refuses.

**Example**

Rhea gives Leo the role Surveyor at North, with no end:

```csharp
leo = await seats.GrantAsync(leo, surveyor, at: north, until: null, reason: "Passed the survey course", cancellationToken);
```

#### `RevokeAsync(TSeatId, TRoleId, TUnitId, CancellationToken)`

```csharp
public Task<Result<TSeat>> RevokeAsync(
    TSeatId seat,
    TRoleId role,
    TUnitId at,
    CancellationToken cancellationToken)
```

Revokes a role a seat holds at a unit. With [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, a seat takes away any role that manages no access, an archived role included, which manages nothing. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a role that manages access it takes away only while it holds there each of the role's permissions that manage access, until at least the grant's end, or for good for a grant with none; off, such a role goes as any other. A seat's own grant that applies now is its own hold, so a seat may take away its current roles.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, without the grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Grant.NotFound`.

**Example**

```csharp
var seat = await seats.RevokeAsync(command.Seat, command.Role, command.Unit, cancellationToken);
```

#### `RevokeAsync(TSeat, TRole, TUnit, CancellationToken)`

```csharp
public Task<Result<TSeat>> RevokeAsync(
    TSeat seat,
    TRole role,
    TUnit at,
    CancellationToken cancellationToken)
```

Revokes a role a seat holds at a unit, as [`ISeatService.RevokeAsync`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, without the grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Grant.NotFound`.

**Example**

```csharp
leo = await seats.RevokeAsync(leo, surveyor, at: north, cancellationToken);
```

#### `ChangeGrantEndAsync(TSeatId, TRoleId, TUnitId, DateTimeOffset?, string?, CancellationToken)`

```csharp
public Task<Result<TSeat>> ChangeGrantEndAsync(
    TSeatId seat,
    TRoleId role,
    TUnitId at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken)
```

Changes the end of a role a seat holds at a unit, and its reason. The caller needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit. A later end, or no end, gives the role for longer, so it is held to the rules of [`ISeatService.GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) with the new end, and needs an active role. An earlier end takes part of the grant away, so it is held to the rules of [`ISeatService.RevokeAsync`](#revokeasynctseatid-troleid-tunitid-cancellationtoken) with the old end. An end on a grant with no end at the root may take away the tenant's last administrator, which is refused. The new end lies after now.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `until`: The new end, or `null` for no end.
- `reason`: Why; `null` keeps the grant's reason.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the changed grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.NotFound`, `Tenancy.Grant.Period-Invalid` for an end at or before now, `Tenancy.Role.NotActive` for a later end of a grant of an archived role, `Tenancy.Grant.SelfAppointment`, `Tenancy.Grant.ExceedsOwn` and `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
var seat = await seats.ChangeGrantEndAsync(command.Seat, command.Role, command.Unit, command.Until, command.Reason, cancellationToken);
```

#### `ChangeGrantEndAsync(TSeat, TRole, TUnit, DateTimeOffset?, string?, CancellationToken)`

```csharp
public Task<Result<TSeat>> ChangeGrantEndAsync(
    TSeat seat,
    TRole role,
    TUnit at,
    DateTimeOffset? until,
    string? reason,
    CancellationToken cancellationToken)
```

Changes the end of a role a seat holds at a unit, as [`ISeatService.ChangeGrantEndAsync`](#changegrantendasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken) does with their ids.

**Parameters**

- `seat`: The seat.
- `role`: The role it holds there.
- `at`: The unit it holds the role at.
- `until`: The new end, or `null` for no end.
- `reason`: Why; `null` keeps the grant's reason.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the changed grant.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Role.NotFound`, `Tenancy.Seat.NotFound`, `Tenancy.Grant.NotFound`, `Tenancy.Grant.Period-Invalid` for an end at or before now, `Tenancy.Role.NotActive` for a later end of a grant of an archived role, `Tenancy.Grant.SelfAppointment`, `Tenancy.Grant.ExceedsOwn` and `Tenancy.Seat.LastAdmin`.

**Example**

Leo keeps the role Surveyor at North for one more month:

```csharp
leo = await seats.ChangeGrantEndAsync(leo, surveyor, at: north, until: now.AddMonths(1), reason: "Survey runs longer", cancellationToken);
```

#### `SuspendAsync(TSeatId, CancellationToken)`

```csharp
public Task<Result<TSeat>> SuspendAsync(TSeatId seat, CancellationToken cancellationToken)
```

Suspends a seat: its grants give it nothing until it is reactivated. Suspending takes away every grant that has not ended, so, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), each of a role that manages access needs its permissions that do, held by the caller at that grant's unit until at least its end, as taking the role away would. A seat may suspend itself: its own grants that apply now are its own hold.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, suspended.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
var seat = await seats.SuspendAsync(command.Seat, cancellationToken);
```

#### `SuspendAsync(TSeat, CancellationToken)`

```csharp
public Task<Result<TSeat>> SuspendAsync(TSeat seat, CancellationToken cancellationToken)
```

Suspends a seat, as [`ISeatService.SuspendAsync`](#suspendasynctseatid-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, suspended.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
tove = await seats.SuspendAsync(tove, cancellationToken);
```

#### `ChangeLicenceAsync(TSeatId, string, CancellationToken)`

```csharp
public Task<Result<TSeat>> ChangeLicenceAsync(
    TSeatId seat,
    string licence,
    CancellationToken cancellationToken)
```

Gives a seat another licence of its kind. The method writes one column of the seat and no row of a role, a grant or a member. The seat holds what the new licence allows from its next request. Only system work in the tenant changes a licence. The application decides when a seat gets another licence, for example after a payment.

**Parameters**

- `seat`: The seat.
- `licence`: The name of a licence in [`ApplicationCatalogue.SeatLicences`](catalogue.md#applicationcatalogue) for the kind of the seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the licence.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Seat.NotFound`, and `Tenancy.Seat.Licence-Unknown` for a licence that the catalogue does not have for the kind of the seat.

**Example**

```csharp
using var scope = access.BeginSystemIn(tenant);
var seat = await seats.ChangeLicenceAsync(mira, "paid", cancellationToken);
```

#### `ChangeLicenceAsync(TSeat, string, CancellationToken)`

```csharp
public Task<Result<TSeat>> ChangeLicenceAsync(
    TSeat seat,
    string licence,
    CancellationToken cancellationToken)
```

Gives a seat another licence, as [`ISeatService.ChangeLicenceAsync`](#changelicenceasynctseatid-string-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `licence`: The name of a licence in [`ApplicationCatalogue.SeatLicences`](catalogue.md#applicationcatalogue) for the kind of the seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, with the licence.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat, `Tenancy.Seat.NotFound`, and `Tenancy.Seat.Licence-Unknown` for a licence that the catalogue does not have for the kind of the seat.

**Example**

```csharp
var seat = await seats.ChangeLicenceAsync(mira, "paid", cancellationToken);
```

#### `ReactivateAsync(TSeatId, CancellationToken)`

```csharp
public Task<Result<TSeat>> ReactivateAsync(TSeatId seat, CancellationToken cancellationToken)
```

Makes a suspended or deactivated seat active again. A suspended seat gets back every grant that has not ended. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), the caller needs each access-managing permission of the role of each returned grant at the unit of that grant, until at least the end of that grant. Giving a role needs the same permissions. A deactivated seat keeps its identity and loses its placements and grants. The caller needs the permissions that [`ISeatService.WithdrawAsync`](#withdrawasynctseatid-tunitid-cancellationtoken) requires for each placement. After the reactivation of a deactivated seat, place the seat in a unit and grant it roles.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, active again.

**Remarks**

The refusals of the result:

- `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant. For a deactivated seat that still has grants, the caller also needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the units of those grants.
- `Tenancy.Seat.NotFound` for an unknown seat.
- `Tenancy.Grant.ExceedsOwn` when the caller lacks an access-managing permission of a grant's role.
- `Tenancy.Seat.State` for an active or invited seat.
- `Tenancy.Seat.Identity-Required` for the seat of an invitation that nobody accepted.

**Example**

```csharp
var seat = await seats.ReactivateAsync(command.Seat, cancellationToken);
```

#### `ReactivateAsync(TSeat, CancellationToken)`

```csharp
public Task<Result<TSeat>> ReactivateAsync(TSeat seat, CancellationToken cancellationToken)
```

Makes a suspended or deactivated seat active again, as [`ISeatService.ReactivateAsync`](#reactivateasynctseatid-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, active again.

**Remarks**

The refusals of the result:

- `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant. For a deactivated seat that still has grants, the caller also needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the units of those grants.
- `Tenancy.Seat.NotFound` for an unknown seat.
- `Tenancy.Grant.ExceedsOwn` when the caller lacks an access-managing permission of a grant's role.
- `Tenancy.Seat.State` for an active or invited seat.
- `Tenancy.Seat.Identity-Required` for the seat of an invitation that nobody accepted.

**Example**

```csharp
tove = await seats.ReactivateAsync(tove, cancellationToken);
```

#### `DeactivateAsync(TSeatId, CancellationToken)`

```csharp
public Task<Result<TSeat>> DeactivateAsync(TSeatId seat, CancellationToken cancellationToken)
```

Deactivates a seat. The placements and grants of the seat stay stored, and the grants give a deactivated seat no permissions. The caller needs the same permissions as for [`ISeatService.SuspendAsync`](#suspendasynctseatid-cancellationtoken). A seat may deactivate itself. [`ISeatService.ReactivateAsync`](#reactivateasynctseatid-cancellationtoken) makes the seat active again without its placements and grants.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, deactivated.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
var seat = await seats.DeactivateAsync(command.Seat, cancellationToken);
```

#### `DeactivateAsync(TSeat, CancellationToken)`

```csharp
public Task<Result<TSeat>> DeactivateAsync(TSeat seat, CancellationToken cancellationToken)
```

Deactivates a seat, as [`ISeatService.DeactivateAsync`](#deactivateasynctseatid-cancellationtoken) does with its id.

**Parameters**

- `seat`: The seat.
- `cancellationToken`: Cancels the work.

**Returns**: The seat, deactivated.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Seat.NotFound`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`, `Tenancy.Seat.State`.

**Example**

```csharp
tove = await seats.DeactivateAsync(tove, cancellationToken);
```

#### `WhoAmIAsync(CancellationToken)`

```csharp
public Task<Result<SeatOverview>> WhoAmIAsync(CancellationToken cancellationToken)
```

Who the calling seat is, and what it may do where: its own seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every live permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). A seat asks this about itself; any seat of the tenant, its own included, is [`ISeatService.OverviewAsync`](#overviewasynctseatid-cancellationtoken).

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The calling seat's overview.

**Remarks**

The seat is read as the lists read seats, untracked, and not loaded as a command loads one: nothing done to it is saved, by this question or by a save later in the same unit of work.

**Example**

Whether to show the button that edits projects at North Coast:

```csharp
var me = await seats.WhoAmIAsync(cancellationToken);
var canEdit = me.Permissions.Any(held => held.Permission == "projects.edit" && held.Reaches.Any(unit => unit.Id == northCoast));
```

#### `OverviewAsync(TSeatId, CancellationToken)`

```csharp
public Task<Result<SeatOverview>> OverviewAsync(TSeatId seat, CancellationToken cancellationToken)
```

Any seat of the caller's tenant and what it may do where, as [`ISeatService.WhoAmIAsync`](#whoamiasynccancellationtoken) answers the caller's own: the seat, whole, as the application's class, with the tenant, the paths of the units it is placed at, the roles its grants name, and every permission it holds now with where it is granted and every unit it reaches ([`SeatService.SeatOverview`](#seatserviceseatoverview)). Asked about the caller's own seat, it answers what [`ISeatService.WhoAmIAsync`](#whoamiasynccancellationtoken) answers.

**Parameters**

- `seat`: The seat asked about.
- `cancellationToken`: Cancels the read.

**Returns**: The seat's overview, as the caller reads it.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

It asks nothing of the caller beyond what every read asks, a seat of the tenant or system work in it. Who may see another person's access is the application's choice, so the request that asks this states it (`IRequireAccess.RequiredAccess`), as a request states it for everything else: `TenancyAccess.AtTenant(TenancyPermissions.SeatsManage)` for a tenant's administration, say, or `TenancyAccess.InTenant()` where the database's read rules are the rule.

What comes back is what the caller reads, through the repositories, as the lists read seats. On Postgres Tenancy's policies give a seat another seat's grants only where it may read them: at the units where it manages grants, seats or units and below them, or all of them when it manages roles for the whole tenant; and a read rule of the application's on its seat class decides which seats it reads at all. The permissions are worked out from the grants that were read, by the rule the rights are written by, since a database that keeps the rights shows a seat its own alone: a permission is shown where the caller reads the grant that gives it, and a seat that is not active holds none. Where no policy applies, on another database or in a context without row level security, every seat comes with all its grants and permissions, and the request's requirement is the only rule: choose it as the rule you mean.

The seat is read untracked, as the lists read seats: nothing done to it is saved, by this question or by a save later in the same unit of work.

**Example**

The units a seat is placed at, by path:

```csharp
var overview = await seats.OverviewAsync(command.Seat, cancellationToken);
var paths = overview.Seat.Placements.Select(placement => overview.UnitOf(placement.UnitId).Path);
```

#### `OverviewAsync(TSeat, CancellationToken)`

```csharp
public Task<Result<SeatOverview>> OverviewAsync(TSeat seat, CancellationToken cancellationToken)
```

Any seat of the caller's tenant and what it may do where, as [`ISeatService.OverviewAsync`](#overviewasynctseatid-cancellationtoken) answers it by its id.

**Parameters**

- `seat`: The seat asked about.
- `cancellationToken`: Cancels the read.

**Returns**: The seat's overview, as the caller reads it.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

It asks nothing of the caller beyond what every read asks, a seat of the tenant or system work in it. Who may see another person's access is the application's choice, so the request that asks this states it (`IRequireAccess.RequiredAccess`), as a request states it for everything else: `TenancyAccess.AtTenant(TenancyPermissions.SeatsManage)` for a tenant's administration, say, or `TenancyAccess.InTenant()` where the database's read rules are the rule.

What comes back is what the caller reads, through the repositories, as the lists read seats. On Postgres Tenancy's policies give a seat another seat's grants only where it may read them: at the units where it manages grants, seats or units and below them, or all of them when it manages roles for the whole tenant; and a read rule of the application's on its seat class decides which seats it reads at all. The permissions are worked out from the grants that were read, by the rule the rights are written by, since a database that keeps the rights shows a seat its own alone: a permission is shown where the caller reads the grant that gives it, and a seat that is not active holds none. Where no policy applies, on another database or in a context without row level security, every seat comes with all its grants and permissions, and the request's requirement is the only rule: choose it as the rule you mean.

The seat is read untracked, as the lists read seats: nothing done to it is saved, by this question or by a save later in the same unit of work.

**Example**

```csharp
var overview = await seats.OverviewAsync(leo, cancellationToken);
```

#### `ListAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TSeat>>> ListAsync(CancellationToken cancellationToken)
```

The tenant's seats, the application's own class, each whole and in the order of their ids: a seat has nothing of Tenancy's a person would order it by, so a screen orders what it shows by what it shows. The application selects what it shows, a name its seat class keeps, or a profile of its own found by the seat's identity, from the seats read here, with no statement more.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The seats the caller reads, the application's own class, in the order of their ids.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

One statement, which reads every seat with its identity, its placements and their grants, and every field the application added; tracked by nobody, so nothing done to a seat is saved. The identity is the application's to keep: what leaves is what it selects.

No permission is asked, and only a database's own read rules narrow what of another seat is read: on Postgres, Tenancy's policies answer another seat's grants only where the caller may read them, and elsewhere, or in a context without row level security, every seat comes with all its placements and grants. Where another seat's grants are shown, the request that asks says who may see them, as a request that answers from [`ISeatService.OverviewAsync`](#overviewasynctseatid-cancellationtoken) does; select a list's seats into what every member may see.

A seat outside the organization reads its own seat and the seats of its fellow members on a resource of another package ([`ISeatFellows<TSeatId>`](queries.md#iseatfellowstseatid)), on every database, while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)). Each source of fellows is one statement before the seats are read. Each seat it reads comes without placements and grants, which are the organization's.

**Example**

```csharp
var people = (await seats.ListAsync(cancellationToken)).Select(seat => new { seat.Id, seat.DisplayName, seat.Status });
```

#### `ByIdAsync(IReadOnlyCollection<TSeatId>, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TSeat>>> ByIdAsync(
    IReadOnlyCollection<TSeatId> ids,
    CancellationToken cancellationToken)
```

The seats among `ids` that are in the caller's tenant, as [`ISeatService.ListAsync`](#listasynccancellationtoken) answers them: the application's own, whole, in the order of their ids. An id of another tenant, or of no seat, is left out without a word: the answer never says which.

**Parameters**

- `ids`: The seats asked about, at most [`MostIds`](#seatservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: The seats found, the application's own class, in the order of their ids.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

Each seat comes with its placements and grants as [`ISeatService.ListAsync`](#listasynccancellationtoken) reads them, narrowed by the database's own read rules alone: select what the caller is shown. A seat outside the organization reads each seat without placements and grants while the catalogue narrows such seats.

**Example**

The seats of a project's crew, to show their names:

```csharp
var crew = await seats.ByIdAsync([.. project.Crew.Select(member => member.Seat)], cancellationToken);
```

#### `PreviewGrantAsync(TRoleId, TUnitId, TSeatId?, DateTimeOffset?, CancellationToken)`

```csharp
public Task<Result<GrantPreview>> PreviewGrantAsync(
    TRoleId role,
    TUnitId at,
    TSeatId? seat,
    DateTimeOffset? until,
    CancellationToken cancellationToken)
```

What a grant of `role` at `at` would give, and whether the caller may make it, with nothing written: for the dialog that gives a role, before the caller confirms. With `seat` it runs the checks of [`ISeatService.GrantAsync`](#grantasynctseatid-troleid-tunitid-datetimeoffset-string-cancellationtoken-datetimeoffset) for that seat. Without a seat it runs the checks of `InvitationService.IssueAsync` for a role offered at the unit. A check that refuses is answered in [`SeatService.GrantPreview.Refusal`](#seatservicegrantpreview) rather than thrown. The command checks everything again when it runs.

**Parameters**

- `role`: The role.
- `at`: The unit the role would be granted at.
- `seat`: The seat it would go to, or `null` for a person still to be invited.
- `until`: When the grant would end, or `null` for no end.
- `cancellationToken`: Cancels the read.

**Returns**: The preview.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

It reads the roles, the organization the caller reads with its paths, and the seat, as [`ISeatService.OverviewAsync`](#overviewasynctseatid-cancellationtoken) reads them, and asks the caller's own rights as the checks do.

**Example**

The dialog that gives Leo the role Surveyor at North:

```csharp
var preview = await seats.PreviewGrantAsync(surveyor, north, leo, until: null, cancellationToken);
var blocked = preview.Refusal is not null; // "Tenancy.Grant.ExceedsOwn", with preview.Missing
var reaches = preview.Reaches.Select(unit => unit.Path);
```

#### `HoldersAsync(IReadOnlyCollection<string>, TUnitId?, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<PermissionHolders>>> HoldersAsync(
    IReadOnlyCollection<string> permissions,
    TUnitId? at,
    CancellationToken cancellationToken)
```

Who holds each permission at a unit: the active seats with a right that applies now at the unit or above it, or at the root when `at` is `null`. It answers every seat of the tenant, whatever grants the caller reads, so an empty state can name who can help. Only the permissions of [`ApplicationCatalogue.HoldersShown`](catalogue.md#applicationcatalogue) are answered. Another permission gets no entry, and so does every permission for a seat outside the organization while the catalogue narrows such seats.

**Parameters**

- `permissions`: The permissions asked about.
- `at`: The unit, or `null` for the root.
- `cancellationToken`: Cancels the read.

**Returns**: One [`SeatService.PermissionHolders`](#seatservicepermissionholders) per permission asked that is in [`ApplicationCatalogue.HoldersShown`](catalogue.md#applicationcatalogue), in the order asked.

**Remarks**

One read. On Postgres the read calls the function `permission_holders`, which runs as its owner, because the policies show a seat only its own rights.

**Example**

The empty state of a screen that names who may invite:

```csharp
var holders = await seats.HoldersAsync([TenancyPermissions.SeatsInvite], at: null, cancellationToken);
var ask = holders.Single().Seats; // the seats to show as "ask one of them"
```

### `SeatService.GrantPreview`

```csharp
public sealed record GrantPreview
```

What a grant of a role at a unit would give, and whether the caller may make it ([`SeatService.PreviewGrantAsync`](#previewgrantasynctroleid-tunitid-tseatid-datetimeoffset-cancellationtoken-1)).

| Member | Summary |
|---|---|
| [`GrantPreview(TRole, UnitRef, IReadOnlyList<UnitRef>, IReadOnlyList<PreviewedPermission>, string?, IReadOnlyList<string>)`](#grantpreviewtrole-unitref-ireadonlylistunitref-ireadonlylistpreviewedpermission-string-ireadonlyliststring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TRole Role { get; init; }` | The role, the application's own class. |
| `UnitRef Unit { get; init; }` | The unit of the grant, by its path. |
| `IReadOnlyList<UnitRef> Reaches { get; init; }` | The unit and every active unit below it, by path: where the grant's permissions hold. |
| `IReadOnlyList<PreviewedPermission> Permissions { get; init; }` | Each live permission of the role, in ordinal order. |
| `string? Refusal { get; init; }` | The code the grant would be refused with, such as `Tenancy.Grant.ExceedsOwn`, or `null` when the caller may make it now. |
| `IReadOnlyList<string> Missing { get; init; }` | The permissions the caller lacks for the grant, from `Tenancy.Grant.ExceedsOwn` or `Tenancy.NotPermitted`; empty otherwise. |

#### `GrantPreview(TRole, UnitRef, IReadOnlyList<UnitRef>, IReadOnlyList<PreviewedPermission>, string?, IReadOnlyList<string>)`

```csharp
public GrantPreview(
    TRole Role,
    UnitRef Unit,
    IReadOnlyList<UnitRef> Reaches,
    IReadOnlyList<PreviewedPermission> Permissions,
    string? Refusal,
    IReadOnlyList<string> Missing)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Role`: The role, the application's own class.
- `Unit`: The unit of the grant, by its path.
- `Reaches`: The unit and every active unit below it, by path: where the grant's permissions hold.
- `Permissions`: Each live permission of the role, in ordinal order.
- `Refusal`: The code the grant would be refused with, such as `Tenancy.Grant.ExceedsOwn`, or `null` when the caller may make it now.
- `Missing`: The permissions the caller lacks for the grant, from `Tenancy.Grant.ExceedsOwn` or `Tenancy.NotPermitted`; empty otherwise.

### `SeatService.PermissionHolders`

```csharp
public sealed record PermissionHolders
```

The holders of one permission at a unit, as [`SeatService.HoldersAsync`](#holdersasyncireadonlycollectionstring-tunitid-cancellationtoken-1) answers them.

| Member | Summary |
|---|---|
| [`PermissionHolders(string, IReadOnlyList<TSeatId>, bool)`](#permissionholdersstring-ireadonlylisttseatid-bool) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; init; }` | The permission. |
| `IReadOnlyList<TSeatId> Seats { get; init; }` | The active seats that hold it at the unit, each once. |
| `bool CallerHolds { get; init; }` | Whether the calling seat is one of them; `false` for system work. |

#### `PermissionHolders(string, IReadOnlyList<TSeatId>, bool)`

```csharp
public PermissionHolders(string Permission, IReadOnlyList<TSeatId> Seats, bool CallerHolds)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Permission`: The permission.
- `Seats`: The active seats that hold it at the unit, each once.
- `CallerHolds`: Whether the calling seat is one of them; `false` for system work.

### `SeatService.PermissionReach`

```csharp
public sealed record PermissionReach
```

A permission a seat holds now: the units it is granted at, every unit it reaches (those and every unit below them), and whether it holds for the whole tenant, which is being granted at the root.

| Member | Summary |
|---|---|
| [`PermissionReach(string, bool, IReadOnlyList<UnitRef>, IReadOnlyList<UnitRef>)`](#permissionreachstring-bool-ireadonlylistunitref-ireadonlylistunitref) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; init; }` | The permission. |
| `bool AtTenant { get; init; }` | Whether the seat holds it for the whole tenant: one of its grants is at the root. |
| `IReadOnlyList<UnitRef> GrantedAt { get; init; }` | The units a grant of the seat gives it at, each once, by its path from the root. |
| `IReadOnlyList<UnitRef> Reaches { get; init; }` | Every unit it holds the permission at: those, and every unit below them, each once, by path. |

#### `PermissionReach(string, bool, IReadOnlyList<UnitRef>, IReadOnlyList<UnitRef>)`

```csharp
public PermissionReach(
    string Permission,
    bool AtTenant,
    IReadOnlyList<UnitRef> GrantedAt,
    IReadOnlyList<UnitRef> Reaches)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Permission`: The permission.
- `AtTenant`: Whether the seat holds it for the whole tenant: one of its grants is at the root.
- `GrantedAt`: The units a grant of the seat gives it at, each once, by its path from the root.
- `Reaches`: Every unit it holds the permission at: those, and every unit below them, each once, by path.

### `SeatService.PreviewedPermission`

```csharp
public sealed record PreviewedPermission
```

A permission of a previewed grant.

| Member | Summary |
|---|---|
| [`PreviewedPermission(string, bool, bool, bool)`](#previewedpermissionstring-bool-bool-bool) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; init; }` | The permission. |
| `bool ManagesAccess { get; init; }` | Whether it manages access ([`TenancyCatalogue.ManagesAccess`](catalogue.md#managesaccessstring)). |
| `bool WorksHere { get; init; }` | Whether a request asks it at the unit of the grant: false for a permission asked for the whole tenant ([`Permission.TenantWide`](catalogue.md#permission)) on a grant below the root. |
| `bool Held { get; init; }` | Whether the seat holds it at the unit now already; false for a preview without a seat. |

#### `PreviewedPermission(string, bool, bool, bool)`

```csharp
public PreviewedPermission(string Permission, bool ManagesAccess, bool WorksHere, bool Held)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Permission`: The permission.
- `ManagesAccess`: Whether it manages access ([`TenancyCatalogue.ManagesAccess`](catalogue.md#managesaccessstring)).
- `WorksHere`: Whether a request asks it at the unit of the grant: false for a permission asked for the whole tenant ([`Permission.TenantWide`](catalogue.md#permission)) on a grant below the root.
- `Held`: Whether the seat holds it at the unit now already; false for a preview without a seat.

### `SeatService.SeatOverview`

```csharp
public sealed record SeatOverview
```

A seat and what it may do where: the application's own seat, whole, with only what is not on the seat itself beside it. The seat carries its id, its identity, its status, where it is placed with the roles granted there for which period, and every field the application added; Tenancy adds the tenant it is in and that tenant's name, the path of each unit it is placed at, the roles its grants name, and every permission it holds at [`AsOf`](#seatserviceseatoverview) with where that permission reaches. [`SeatService.WhoAmIAsync`](#whoamiasynccancellationtoken-1) answers it for the calling seat, and [`SeatService.OverviewAsync`](#overviewasynctseatid-cancellationtoken-1) for any seat of the tenant.

Nothing of it is the seat a second time, so an application shows the seat by what it chose, a name its seat class keeps or a profile found by the identity, from the seat itself, and puts its placements beside the paths and roles with [`UnitOf`](#unitoftunitid) and [`RoleOf`](#roleoftroleid). What leaves is what the application selects: the seat has its identity.

The seat and the roles were read for the overview and are tracked by nobody: nothing done to them is saved, by this question or by a save later in the same unit of work. The tenant is loaded as a command loads it. Nothing in the record is the caller's own but the question that made it, so it shows any seat the same way. What it holds of a seat is what the caller reads: where a database's policies give the caller only some of another seat's grants, as Tenancy's do on Postgres, the seat comes with those, and the roles and permissions are those that they name and give.

| Member | Summary |
|---|---|
| [`SeatOverview(TTenant, string, TSeat, IReadOnlyList<UnitRef>, IReadOnlyList<TRole>, IReadOnlyList<PermissionReach>, DateTimeOffset)`](#seatoverviewttenant-string-tseat-ireadonlylistunitref-ireadonlylisttrole-ireadonlylistpermissionreach-datetimeoffset) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenant Tenant { get; init; }` | The tenant the seat is in, the application's own class. |
| `string TenantName { get; init; }` | The tenant's name, which is its organization's. |
| `TSeat Seat { get; init; }` | The seat, the application's own class, with its placements and the grants the caller reads. |
| `IReadOnlyList<UnitRef> Units { get; init; }` | Each unit the seat is placed at, once, by its path from the root. |
| `IReadOnlyList<TRole> Roles { get; init; }` | Each role the seat's grants name, once, the application's own class, by name, whether or not the grant applies now; a role the repositories do not answer, one a filter of the application's own hides, is left out rather than made up. |
| `IReadOnlyList<PermissionReach> Permissions { get; init; }` | Every permission the seat holds at `AsOf` from those grants, where it is granted and every unit it reaches: none while the seat is not active. |
| `DateTimeOffset AsOf { get; init; }` | The moment the overview holds for: the permissions are those held then, and a grant of the seat applies then when `grant.AppliesAt(AsOf)`. |
| [`UnitOf(TUnitId)`](#unitoftunitid) | A unit the seat is placed at, by its path: what [`Units`](#seatserviceseatoverview) holds for it. |
| [`RoleOf(TRoleId)`](#roleoftroleid) | A role the seat's grants name: what [`Roles`](#seatserviceseatoverview) holds for it. |

#### `SeatOverview(TTenant, string, TSeat, IReadOnlyList<UnitRef>, IReadOnlyList<TRole>, IReadOnlyList<PermissionReach>, DateTimeOffset)`

```csharp
public SeatOverview(
    TTenant Tenant,
    string TenantName,
    TSeat Seat,
    IReadOnlyList<UnitRef> Units,
    IReadOnlyList<TRole> Roles,
    IReadOnlyList<PermissionReach> Permissions,
    DateTimeOffset AsOf)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenant`: The tenant the seat is in, the application's own class.
- `TenantName`: The tenant's name, which is its organization's.
- `Seat`: The seat, the application's own class, with its placements and the grants the caller reads.
- `Units`: Each unit the seat is placed at, once, by its path from the root.
- `Roles`: Each role the seat's grants name, once, the application's own class, by name, whether or not the grant applies now; a role the repositories do not answer, one a filter of the application's own hides, is left out rather than made up.
- `Permissions`: Every permission the seat holds at `AsOf` from those grants, where it is granted and every unit it reaches: none while the seat is not active.
- `AsOf`: The moment the overview holds for: the permissions are those held then, and a grant of the seat applies then when `grant.AppliesAt(AsOf)`.

#### `UnitOf(TUnitId)`

```csharp
public UnitRef UnitOf(TUnitId unit)
```

A unit the seat is placed at, by its path: what [`Units`](#seatserviceseatoverview) holds for it.

**Parameters**

- `unit`: The unit of one of the seat's placements.

**Exceptions**

- `KeyNotFoundException`: The seat is placed at no such unit.

#### `RoleOf(TRoleId)`

```csharp
public TRole? RoleOf(TRoleId role)
```

A role the seat's grants name: what [`Roles`](#seatserviceseatoverview) holds for it.

**Parameters**

- `role`: The role of one of the seat's grants.

**Returns**: The role; or `null` when a grant of the seat names it and the repositories answered no such role, as a filter of the application's own on its role class does, a soft delete say. The grant is the seat's own all the same, so a screen shows it with what the application chooses for a role it cannot name.

**Exceptions**

- `KeyNotFoundException`: No grant of the seat names such a role.

### `SeatService.UnitRef`

```csharp
public sealed record UnitRef
```

A unit, with its path from the root, such as `Harbor Works / North / North Coast`: the units an overview names, whichever of them the caller reads whole.

| Member | Summary |
|---|---|
| [`UnitRef(TUnitId, string)`](#unitreftunitid-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TUnitId Id { get; init; }` | The unit. |
| `string Path { get; init; }` | The names of the unit and the units above it, the root first, joined with `" / "`. |

#### `UnitRef(TUnitId, string)`

```csharp
public UnitRef(TUnitId Id, string Path)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Id`: The unit.
- `Path`: The names of the unit and the units above it, the root first, joined with `" / "`.

## Roles

Namespace `DTS.Tenancy.Services`.

### `IRoleService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface IRoleService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The interface of `RoleService`, closed over the same classes. Your code takes it as `IRoleService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `RoleService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`CreateAsync(string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?, RoleAudience, IReadOnlyCollection<string>?)`](#createasyncstring-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey-roleaudience-ireadonlycollectionstring) | Makes a role by hand; it comes from no starter role. |
| [`CreateForResourceAsync(Guid, string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?)`](#createforresourceasyncguid-string-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey) | Makes a role for one resource, such as a workshop. |
| [`OpenToEveryResourceAsync(TRoleId, CancellationToken)`](#opentoeveryresourceasynctroleid-cancellationtoken) | Opens a role for one resource to every resource. |
| [`OpenToEveryResourceAsync(TRole, CancellationToken)`](#opentoeveryresourceasynctrole-cancellationtoken) | Opens a role for one resource to every resource. |
| [`RenameAsync(TRoleId, string, CancellationToken)`](#renameasynctroleid-string-cancellationtoken) | Renames a role. |
| [`RenameAsync(TRole, string, CancellationToken)`](#renameasynctrole-string-cancellationtoken) | Renames a role, as [`RenameAsync`](#renameasynctroleid-string-cancellationtoken) does with its id. |
| [`SetDescriptionAsync(TRoleId, string, CancellationToken)`](#setdescriptionasynctroleid-string-cancellationtoken) | Sets the description of a role. |
| [`SetDescriptionAsync(TRole, string, CancellationToken)`](#setdescriptionasynctrole-string-cancellationtoken) | Sets the description of a role, as [`SetDescriptionAsync`](#setdescriptionasynctroleid-string-cancellationtoken) does with its id. |
| [`SetPermissionsAsync(TRoleId, IReadOnlyCollection<string>, CancellationToken)`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) | Sets the permissions a role grants, for every seat that holds it. |
| [`SetPermissionsAsync(TRole, IReadOnlyCollection<string>, CancellationToken)`](#setpermissionsasynctrole-ireadonlycollectionstring-cancellationtoken) | Sets the permissions a role grants, as [`SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) does with its id. |
| [`ArchiveAsync(TRoleId, CancellationToken)`](#archiveasynctroleid-cancellationtoken) | Archives a role: it stays where it was granted, and grants nothing from now on. |
| [`ArchiveAsync(TRole, CancellationToken)`](#archiveasynctrole-cancellationtoken) | Archives a role, as [`ArchiveAsync`](#archiveasynctroleid-cancellationtoken) does with its id. |
| [`ReactivateAsync(TRoleId, CancellationToken)`](#reactivateasynctroleid-cancellationtoken) | Reactivates an archived role. |
| [`ReactivateAsync(TRole, CancellationToken)`](#reactivateasynctrole-cancellationtoken) | Reactivates an archived role, as [`ReactivateAsync`](#reactivateasynctroleid-cancellationtoken) does with its id. |
| [`FollowStarterRolesAsync(CancellationToken)`](#followstarterrolesasynccancellationtoken) | Every active role of the caller's tenant that was made from a starter role follows that starter role, as the catalogue the application runs with builds it now ([`RoleAggregate.FollowStarterRole<TSeatId>`](aggregates.md#followstarterroletenancycatalogue-tenancyactortseatid)): a permission the starter role gained since is added, a permission it lost is taken out, and what the tenant changed itself stays. |
| [`ListAsync(CancellationToken)`](#listasynccancellationtoken-2) | The tenant's roles, the application's own class, the active ones first, each by name. |
| [`ListForResourceAsync(Guid, CancellationToken)`](#listforresourceasyncguid-cancellationtoken) | The roles that a member of one resource can hold, the active ones first, each by name. |
| [`ListForKindAsync(string, CancellationToken)`](#listforkindasyncstring-cancellationtoken) | The roles that a seat of one kind outside the organization can hold on a resource, the active ones first, each by name. |
| [`ListAsync(RoleAudience, CancellationToken)`](#listasyncroleaudience-cancellationtoken) | The tenant's roles with the audience `audience`, the active ones first, each by name. |
| [`ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#byidasyncireadonlycollectiontroleid-cancellationtoken) | The roles among `ids` that are the caller's tenant's, the application's own class, the active ones first, each by name. |
| [`HolderCountsAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#holdercountsasyncireadonlycollectiontroleid-cancellationtoken) | How many seats hold each role in `ids`: the active seats with a grant of the role that applies now, at any unit, each seat once. |
| [`ManagesAccess(TRole)`](#managesaccesstrole) | Whether a role manages access: whether the catalogue marks one of its live permissions as managing access, which an archived role never does. |

#### `CreateAsync(string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?, RoleAudience, IReadOnlyCollection<string>?)`

```csharp
Task<Result<TRole>> CreateAsync(
    string name,
    string description,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken,
    TRoleId? id = null,
    RoleKey? key = null,
    RoleAudience audience = RoleAudience.Organization,
    IReadOnlyCollection<string>? kinds = null)
```

Makes a role by hand; it comes from no starter role.

**Parameters**

- `name`: Its name, unique in the tenant, ignoring case.
- `description`: What the role is for.
- `permissions`: The permissions it grants; the permissions they imply are added.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise. An id that is already a role's is a mistake in the import, which the save reports.
- `key`: Its key ([`RoleKey`](aggregates.md#rolekey)), for an import of configuration from another environment. Without a key the role gets the key of its name, with `-2`, `-3` and so on added when another role of the tenant has that key.
- `audience`: What the role is meant for ([`RoleAudience`](aggregates.md#roleaudience)). The audience never changes after the role is made.
- `kinds`: The kinds of seat outside the organization that the role is for, such as `stakeholder`. A role with kinds has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience), also when `audience` is left out. The kinds never change after the role is made.

**Returns**: The new role.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.Name-Taken`, `Tenancy.Role.Key-Taken` and `Tenancy.Role.Key-Invalid` for a given key, `Tenancy.Name-Invalid`, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) or [`RoleAudience.Outside`](aggregates.md#roleaudience), and `Tenancy.Role.Permission-NotForKind` for a permission that the seats of the role may not hold. For `kinds`, the refusals are `Tenancy.Seat.Kind-Unknown` and `Tenancy.Role.Kinds-Invalid`.

**Example**

```csharp
var planner = await roles.CreateAsync("Planner", "Opens and edits projects", ["projects.open", "projects.edit"], cancellationToken);
```

#### `CreateForResourceAsync(Guid, string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?)`

```csharp
Task<Result<TRole>> CreateForResourceAsync(
    Guid resource,
    string name,
    string description,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken,
    TRoleId? id = null,
    RoleKey? key = null)
```

Makes a role for one resource, such as a workshop. The role has the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) and keeps the id in `Role.ResourceId`. The member service of Membership gives the role to members of that resource and refuses the role for every other resource. `SeatService.GrantAsync` refuses the role at a unit.

**Parameters**

- `resource`: The value of the resource's id. Tenancy stores no table of resources. The service does not check that the resource exists. No member can hold a role for an id that no resource has, because the member service gives the role only to members of that resource. An application can check before the call that the resource exists in the caller's tenant.
- `name`: The name of the role, unique in the tenant, ignoring case.
- `description`: What the role is for.
- `permissions`: The permissions of the role. The service adds the permissions that these permissions imply.
- `cancellationToken`: Cancels the work.
- `id`: The id of the role, for imports and seeding. Without an id the role gets a new id.
- `key`: The key of the role ([`RoleKey`](aggregates.md#rolekey)). Without a key the role gets the key of its name.

**Returns**: The new role.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) and without [`TenancyPermissions.ResourceRolesCreate`](catalogue.md#tenancypermissions) for the whole tenant, and the other refusals of [`CreateAsync`](#createasyncstring-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey-roleaudience-ireadonlycollectionstring) for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience).

**Example**

```csharp
var keyHolder = await roles.CreateForResourceAsync(workshop.Id.Value, "Key holder", "Opens the workshop", ["projects.workshops.view"], cancellationToken);
```

#### `OpenToEveryResourceAsync(TRoleId, CancellationToken)`

```csharp
Task<Result<TRole>> OpenToEveryResourceAsync(TRoleId role, CancellationToken cancellationToken)
```

Opens a role for one resource to every resource. The members that hold the role keep the role. A role cannot go back to one resource. A role that is not for one resource does not change.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, without a `ResourceId`.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound` and `Tenancy.Role.Archived`.

#### `OpenToEveryResourceAsync(TRole, CancellationToken)`

```csharp
Task<Result<TRole>> OpenToEveryResourceAsync(TRole role, CancellationToken cancellationToken)
```

Opens a role for one resource to every resource. The members that hold the role keep the role. A role cannot go back to one resource. A role that is not for one resource does not change.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, without a `ResourceId`.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound` and `Tenancy.Role.Archived`.

#### `RenameAsync(TRoleId, string, CancellationToken)`

```csharp
Task<Result<TRole>> RenameAsync(TRoleId role, string name, CancellationToken cancellationToken)
```

Renames a role. The description stays as it is.

**Parameters**

- `role`: The role.
- `name`: The new name of the role, unique in the tenant, ignoring case.
- `cancellationToken`: Cancels the work.

**Returns**: The role, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Name-Taken`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
var role = await roles.RenameAsync(command.Role, command.Name, cancellationToken);
```

#### `RenameAsync(TRole, string, CancellationToken)`

```csharp
Task<Result<TRole>> RenameAsync(TRole role, string name, CancellationToken cancellationToken)
```

Renames a role, as [`RenameAsync`](#renameasynctroleid-string-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `name`: The new name of the role, unique in the tenant, ignoring case.
- `cancellationToken`: Cancels the work.

**Returns**: The role, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Name-Taken`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
planner = await roles.RenameAsync(planner, "Project planner", cancellationToken);
```

#### `SetDescriptionAsync(TRoleId, string, CancellationToken)`

```csharp
Task<Result<TRole>> SetDescriptionAsync(
    TRoleId role,
    string description,
    CancellationToken cancellationToken)
```

Sets the description of a role. The name stays as it is.

**Parameters**

- `role`: The role.
- `description`: What the role is for. An empty string clears the description.
- `cancellationToken`: Cancels the work.

**Returns**: The role with its new description.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
var role = await roles.SetDescriptionAsync(command.Role, command.Description, cancellationToken);
```

#### `SetDescriptionAsync(TRole, string, CancellationToken)`

```csharp
Task<Result<TRole>> SetDescriptionAsync(
    TRole role,
    string description,
    CancellationToken cancellationToken)
```

Sets the description of a role, as [`SetDescriptionAsync`](#setdescriptionasynctroleid-string-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `description`: What the role is for. An empty string clears the description.
- `cancellationToken`: Cancels the work.

**Returns**: The role with its new description.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
planner = await roles.SetDescriptionAsync(planner, "Opens and edits projects", cancellationToken);
```

#### `SetPermissionsAsync(TRoleId, IReadOnlyCollection<string>, CancellationToken)`

```csharp
Task<Result<TRole>> SetPermissionsAsync(
    TRoleId role,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

Sets the permissions a role grants, for every seat that holds it. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a seat that adds or takes out a permission that manages access must be an administrator: hold [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions) at the root with no end.

**Parameters**

- `role`: The role.
- `permissions`: The permissions it grants from now on; the permissions they imply are added.
- `cancellationToken`: Cancels the work.

**Returns**: The role, with its new permissions.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience), `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator adds or takes out a permission that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin` when the last administrators' role would lose the administrator permission.

**Example**

```csharp
var role = await roles.SetPermissionsAsync(command.Role, command.Permissions, cancellationToken);
```

#### `SetPermissionsAsync(TRole, IReadOnlyCollection<string>, CancellationToken)`

```csharp
Task<Result<TRole>> SetPermissionsAsync(
    TRole role,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

Sets the permissions a role grants, as [`SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `permissions`: The permissions it grants from now on; the permissions they imply are added.
- `cancellationToken`: Cancels the work.

**Returns**: The role, with its new permissions.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience), `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator adds or takes out a permission that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin` when the last administrators' role would lose the administrator permission.

**Example**

```csharp
planner = await roles.SetPermissionsAsync(planner, ["projects.open", "projects.edit", "projects.close"], cancellationToken);
```

#### `ArchiveAsync(TRoleId, CancellationToken)`

```csharp
Task<Result<TRole>> ArchiveAsync(TRoleId role, CancellationToken cancellationToken)
```

Archives a role: it stays where it was granted, and grants nothing from now on. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a seat that archives a role that manages access must be an administrator: hold [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions) at the root with no end.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, archived.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator archives a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
var role = await roles.ArchiveAsync(command.Role, cancellationToken);
```

#### `ArchiveAsync(TRole, CancellationToken)`

```csharp
Task<Result<TRole>> ArchiveAsync(TRole role, CancellationToken cancellationToken)
```

Archives a role, as [`ArchiveAsync`](#archiveasynctroleid-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, archived.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator archives a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
planner = await roles.ArchiveAsync(planner, cancellationToken);
```

#### `ReactivateAsync(TRoleId, CancellationToken)`

```csharp
Task<Result<TRole>> ReactivateAsync(TRoleId role, CancellationToken cancellationToken)
```

Reactivates an archived role. The role grants its permissions again at every grant of the role, from the next save. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a seat that reactivates a role with a permission that manages access must be an administrator: hold [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions) at the root with no end. The role keeps its name: an archived role keeps its name taken, so no other role took it meanwhile.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, active.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.NotArchived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator reactivates a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions).

**Example**

```csharp
var role = await roles.ReactivateAsync(command.Role, cancellationToken);
```

#### `ReactivateAsync(TRole, CancellationToken)`

```csharp
Task<Result<TRole>> ReactivateAsync(TRole role, CancellationToken cancellationToken)
```

Reactivates an archived role, as [`ReactivateAsync`](#reactivateasynctroleid-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, active.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.NotArchived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator reactivates a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions).

**Example**

```csharp
planner = await roles.ReactivateAsync(planner, cancellationToken);
```

#### `FollowStarterRolesAsync(CancellationToken)`

```csharp
Task<Result<StarterRolesFollowed>> FollowStarterRolesAsync(CancellationToken cancellationToken)
```

Every active role of the caller's tenant that was made from a starter role follows that starter role, as the catalogue the application runs with builds it now ([`RoleAggregate.FollowStarterRole<TSeatId>`](aggregates.md#followstarterroletenancycatalogue-tenancyactortseatid)): a permission the starter role gained since is added, a permission it lost is taken out, and what the tenant changed itself stays. Each role whose permissions change raises [`RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`](aggregates.md#rolefolloweditsstarterrolettenantid-troleid-tseatid), and the change reaches every seat that holds the role at the save, the one save of the command.

The tenant also gets a role for every starter role that is seeded for its shape and that the tenant has no copy of. The role has the name and the description of the catalogue. No seat holds the new role. The method makes no role for an administrators' starter role, because a new tenant already gets an administrators' role. An archived role counts as the tenant's copy, so the method does not make that role again. When another role of the tenant has the name, the method makes no role, and the result names the starter role.

System work in the tenant alone runs it, as `services.SyncStarterRoles()` does for every tenant once the host has started, through [`IStarterRoleSync`](catalogue.md#istarterrolesync); an operator's command marked `[Operator]` runs it for one tenant, as operator work there, and the events name the operator. No seat runs it: what a starter role holds is the application's decision, permissions that manage access included, and an administrator changes a role with [`SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken).

It takes the tenant's access revision first, as every change of rights does, and saves only when a role changed: a second run in a row reads, and writes nothing. Two runs at the same time cannot both commit; the one that fails on the revision changes nothing when it runs again. The last-administrator rule holds for it as for anyone: a role whose following would take the administrator permission from the tenant's last administrators is left as it is, and named in the answer.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: The roles that the method made, the roles that changed, the roles kept for an administrator, the roles whose starter role is gone, and the starter roles whose name another role has.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat.

**Example**

```csharp
using (access.BeginSystemIn(tenant))
{
    var followed = await roles.FollowStarterRolesAsync(cancellationToken);
}
```

#### `ListAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TRole>>> ListAsync(CancellationToken cancellationToken)
```

The tenant's roles, the application's own class, the active ones first, each by name.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included. None for a seat outside the organization, while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)).

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var active = (await roles.ListAsync(cancellationToken)).Where(role => role.Status == RoleStatus.Active);
```

#### `ListForResourceAsync(Guid, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TRole>>> ListForResourceAsync(
    Guid resource,
    CancellationToken cancellationToken)
```

The roles that a member of one resource can hold, the active ones first, each by name. The list holds the roles with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) that are for every resource, and the roles that are for `resource` alone. The refusals are those of [`ListAsync`](#listasynccancellationtoken-2).

**Parameters**

- `resource`: The value of the resource's id.
- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

#### `ListForKindAsync(string, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TRole>>> ListForKindAsync(
    string kind,
    CancellationToken cancellationToken)
```

The roles that a seat of one kind outside the organization can hold on a resource, the active ones first, each by name. The list holds the roles with the audience [`RoleAudience.Outside`](aggregates.md#roleaudience) that name `kind`, and those that name no kinds. The refusals are those of [`ListAsync`](#listasynccancellationtoken-2), `Tenancy.Seat.Kind-Unknown`, and `Tenancy.Role.Kinds-Invalid` for a kind inside the organization.

**Parameters**

- `kind`: The kind of seat, such as `stakeholder`.
- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Example**

```csharp
var choices = await roles.ListForKindAsync(HarborSeatKinds.Stakeholder, cancellationToken);
```

#### `ListAsync(RoleAudience, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TRole>>> ListAsync(
    RoleAudience audience,
    CancellationToken cancellationToken)
```

The tenant's roles with the audience `audience`, the active ones first, each by name. The list for [`RoleAudience.Resource`](aggregates.md#roleaudience) also holds the roles that are for one resource. The refusals are those of [`ListAsync`](#listasynccancellationtoken-2).

**Parameters**

- `audience`: The audience of the roles to list.
- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Example**

The roles that a role screen lists under "Workshops":

```csharp
var workshopRoles = await roles.ListAsync(RoleAudience.Resource, cancellationToken);
```

#### `ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TRole>>> ByIdAsync(
    IReadOnlyCollection<TRoleId> ids,
    CancellationToken cancellationToken)
```

The roles among `ids` that are the caller's tenant's, the application's own class, the active ones first, each by name. An id of another tenant, or of no role, is left out without a word.

**Parameters**

- `ids`: The roles asked about, at most [`RoleService.MostIds`](#roleservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: The roles found.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusal of the result: `Tenancy.Ids-TooMany`.

**Example**

The names of the roles that grant `projects.edit`:

```csharp
var ids = await db.Tenancy().RolesWithPermission("projects.edit").ToListAsync(cancellationToken);
var names = (await roles.ByIdAsync(ids, cancellationToken)).Select(role => role.Name);
```

#### `HolderCountsAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
Task<Result<IReadOnlyDictionary<TRoleId, int>>> HolderCountsAsync(
    IReadOnlyCollection<TRoleId> ids,
    CancellationToken cancellationToken)
```

How many seats hold each role in `ids`: the active seats with a grant of the role that applies now, at any unit, each seat once. A role of another tenant, or of no role, counts 0.

**Parameters**

- `ids`: The roles asked about, at most [`RoleService.MostIds`](#roleservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: A count for every role asked, 0 for a role nobody holds.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

One statement for all roles asked, over the grants by role. The count holds the grants the caller reads. On Postgres Tenancy's policies give a seat another seat's grants only at the units where it manages grants, seats or units, and below them, or all of them when it manages roles for the whole tenant. So an administrator counts every holder, and a seat that manages part of the tree counts the holders in that part.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusal of the result: `Tenancy.Ids-TooMany`.

**Example**

The column "holders" of a list of roles:

```csharp
var listed = await roles.ListAsync(cancellationToken);
var holders = await roles.HolderCountsAsync([.. listed.Select(role => role.Id)], cancellationToken);
var rows = listed.Select(role => new { role.Name, Holders = holders[role.Id] });
```

#### `ManagesAccess(TRole)`

```csharp
bool ManagesAccess(TRole role)
```

Whether a role manages access: whether the catalogue marks one of its live permissions as managing access, which an archived role never does. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), such a role is given only by a seat that holds those permissions, rather than by whoever holds `tenancy.grants.manage` where the seat is placed. Once the application turns it off, it is given as any other role, and this still says it manages access. It reads nothing.

**Parameters**

- `role`: The role.

**Returns**: `true` when one of the role's live permissions manages access.

**Exceptions**

- `ArgumentNullException`: `role` is null.

**Example**

A role list that marks the roles only some seats may give:

```csharp
var list = (await roles.ListAsync(cancellationToken)).Select(role => new { role.Id, role.Name, Restricted = roles.ManagesAccess(role) });
```

### `RoleService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public class RoleService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> : IRoleService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The tenant's roles: making them, renaming them, changing their permissions and archiving them, and reading them. Your code takes it as `RoleService`, a class the generator writes, closed over your classes and ids, and the container makes per scope.

Each change of a role takes the role, or its id. Both check the same: the service loads the role itself and asks the caller's rights over what it loaded, never over the state of a role it was handed. Each returns the role as it changed it, the one the unit of work keeps.

Each change needs [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant. A caller with [`TenancyPermissions.ResourceRolesCreate`](catalogue.md#tenancypermissions) for the whole tenant may call [`CreateForResourceAsync`](#createforresourceasyncguid-string-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey-1) too. [`FollowStarterRolesAsync`](#followstarterrolesasynccancellationtoken-1) gives the roles the changes of their starter roles. The method refuses every caller except system work.

A holder of [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) may put any live permission into any role, also a permission that the holder does not hold. The administrators have this permission, and an administrator can already give themselves any permission. Only an administrator, who holds [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) at the root with no end, may change which permissions that manage access a role holds. Such a change adds a permission that manages access, removes one, or archives a role that holds one.

A role that gains a permission gives the permission to every seat that holds the role, also to a seat that gave itself the role. A role that loses a permission takes the permission from every holder at once. A change of a role's permissions reaches every seat that holds the role at the next save.

A seat that holds [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for a limited time, for example for one week, cannot add a permission that manages access to a role. The role would keep the permission after the grant of that seat ends. The seat cannot remove such a permission from a role either, because the seat could not revoke the grants of the role one by one. The service refuses both with `Tenancy.Grant.ExceedsOwn`.

The service checks that the tenant keeps an administrator before the role changes, so a refused command leaves no change for a later save.

This rule for permissions that manage access is containment. An application turns containment off with [`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions). Every change of a role then needs only [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant. A tenant keeps an administrator in both cases.

The reads return the roles of the caller's tenant as the application's role class. A seat of the tenant and system work in the tenant need no permission to read. [`ManagesAccess`](#managesaccesstrole-1) returns whether a role manages access.

| Member | Summary |
|---|---|
| `MostIds = 200` | How many ids one question by id takes. |
| [`RoleService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider)`](#roleserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-tenancycatalogue-timeprovider) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`CreateAsync(string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?, RoleAudience, IReadOnlyCollection<string>?)`](#createasyncstring-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey-roleaudience-ireadonlycollectionstring-1) | Makes a role by hand; it comes from no starter role. |
| [`CreateForResourceAsync(Guid, string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?)`](#createforresourceasyncguid-string-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey-1) | Makes a role for one resource, such as a workshop. |
| [`OpenToEveryResourceAsync(TRoleId, CancellationToken)`](#opentoeveryresourceasynctroleid-cancellationtoken-1) | Opens a role for one resource to every resource. |
| [`OpenToEveryResourceAsync(TRole, CancellationToken)`](#opentoeveryresourceasynctrole-cancellationtoken-1) | Opens a role for one resource to every resource. |
| [`RenameAsync(TRoleId, string, CancellationToken)`](#renameasynctroleid-string-cancellationtoken-1) | Renames a role. |
| [`RenameAsync(TRole, string, CancellationToken)`](#renameasynctrole-string-cancellationtoken-1) | Renames a role, as [`IRoleService.RenameAsync`](#renameasynctroleid-string-cancellationtoken) does with its id. |
| [`SetDescriptionAsync(TRoleId, string, CancellationToken)`](#setdescriptionasynctroleid-string-cancellationtoken-1) | Sets the description of a role. |
| [`SetDescriptionAsync(TRole, string, CancellationToken)`](#setdescriptionasynctrole-string-cancellationtoken-1) | Sets the description of a role, as [`IRoleService.SetDescriptionAsync`](#setdescriptionasynctroleid-string-cancellationtoken) does with its id. |
| [`SetPermissionsAsync(TRoleId, IReadOnlyCollection<string>, CancellationToken)`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken-1) | Sets the permissions a role grants, for every seat that holds it. |
| [`SetPermissionsAsync(TRole, IReadOnlyCollection<string>, CancellationToken)`](#setpermissionsasynctrole-ireadonlycollectionstring-cancellationtoken-1) | Sets the permissions a role grants, as [`IRoleService.SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) does with its id. |
| [`ArchiveAsync(TRoleId, CancellationToken)`](#archiveasynctroleid-cancellationtoken-1) | Archives a role: it stays where it was granted, and grants nothing from now on. |
| [`ArchiveAsync(TRole, CancellationToken)`](#archiveasynctrole-cancellationtoken-1) | Archives a role, as [`IRoleService.ArchiveAsync`](#archiveasynctroleid-cancellationtoken) does with its id. |
| [`ReactivateAsync(TRoleId, CancellationToken)`](#reactivateasynctroleid-cancellationtoken-1) | Reactivates an archived role. |
| [`ReactivateAsync(TRole, CancellationToken)`](#reactivateasynctrole-cancellationtoken-1) | Reactivates an archived role, as [`IRoleService.ReactivateAsync`](#reactivateasynctroleid-cancellationtoken) does with its id. |
| [`FollowStarterRolesAsync(CancellationToken)`](#followstarterrolesasynccancellationtoken-1) | Every active role of the caller's tenant that was made from a starter role follows that starter role, as the catalogue the application runs with builds it now ([`RoleAggregate.FollowStarterRole<TSeatId>`](aggregates.md#followstarterroletenancycatalogue-tenancyactortseatid)): a permission the starter role gained since is added, a permission it lost is taken out, and what the tenant changed itself stays. |
| [`ListAsync(CancellationToken)`](#listasynccancellationtoken-3) | The tenant's roles, the application's own class, the active ones first, each by name. |
| [`ListAsync(RoleAudience, CancellationToken)`](#listasyncroleaudience-cancellationtoken-1) | The tenant's roles with the audience `audience`, the active ones first, each by name. |
| [`ListForKindAsync(string, CancellationToken)`](#listforkindasyncstring-cancellationtoken-1) | The roles that a seat of one kind outside the organization can hold on a resource, the active ones first, each by name. |
| [`ListForResourceAsync(Guid, CancellationToken)`](#listforresourceasyncguid-cancellationtoken-1) | The roles that a member of one resource can hold, the active ones first, each by name. |
| [`ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#byidasyncireadonlycollectiontroleid-cancellationtoken-1) | The roles among `ids` that are the caller's tenant's, the application's own class, the active ones first, each by name. |
| [`HolderCountsAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#holdercountsasyncireadonlycollectiontroleid-cancellationtoken-1) | How many seats hold each role in `ids`: the active seats with a grant of the role that applies now, at any unit, each seat once. |
| [`ManagesAccess(TRole)`](#managesaccesstrole-1) | Whether a role manages access: whether the catalogue marks one of its live permissions as managing access, which an archived role never does. |

#### `RoleService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, TenancyCatalogue, TimeProvider)`

```csharp
public RoleService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    TenancyCatalogue catalogue,
    TimeProvider clock)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where roles are loaded and saved.
- `catalogue`: The permissions a role may hold.
- `clock`: What "now" is.

#### `CreateAsync(string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?, RoleAudience, IReadOnlyCollection<string>?)`

```csharp
public Task<Result<TRole>> CreateAsync(
    string name,
    string description,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken,
    TRoleId? id = null,
    RoleKey? key = null,
    RoleAudience audience = RoleAudience.Organization,
    IReadOnlyCollection<string>? kinds = null)
```

Makes a role by hand; it comes from no starter role.

**Parameters**

- `name`: Its name, unique in the tenant, ignoring case.
- `description`: What the role is for.
- `permissions`: The permissions it grants; the permissions they imply are added.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise. An id that is already a role's is a mistake in the import, which the save reports.
- `key`: Its key ([`RoleKey`](aggregates.md#rolekey)), for an import of configuration from another environment. Without a key the role gets the key of its name, with `-2`, `-3` and so on added when another role of the tenant has that key.
- `audience`: What the role is meant for ([`RoleAudience`](aggregates.md#roleaudience)). The audience never changes after the role is made.
- `kinds`: The kinds of seat outside the organization that the role is for, such as `stakeholder`. A role with kinds has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience), also when `audience` is left out. The kinds never change after the role is made.

**Returns**: The new role.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.Name-Taken`, `Tenancy.Role.Key-Taken` and `Tenancy.Role.Key-Invalid` for a given key, `Tenancy.Name-Invalid`, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) or [`RoleAudience.Outside`](aggregates.md#roleaudience), and `Tenancy.Role.Permission-NotForKind` for a permission that the seats of the role may not hold. For `kinds`, the refusals are `Tenancy.Seat.Kind-Unknown` and `Tenancy.Role.Kinds-Invalid`.

**Example**

```csharp
var planner = await roles.CreateAsync("Planner", "Opens and edits projects", ["projects.open", "projects.edit"], cancellationToken);
```

#### `CreateForResourceAsync(Guid, string, string, IReadOnlyCollection<string>, CancellationToken, TRoleId?, RoleKey?)`

```csharp
public Task<Result<TRole>> CreateForResourceAsync(
    Guid resource,
    string name,
    string description,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken,
    TRoleId? id = null,
    RoleKey? key = null)
```

Makes a role for one resource, such as a workshop. The role has the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) and keeps the id in `Role.ResourceId`. The member service of Membership gives the role to members of that resource and refuses the role for every other resource. `SeatService.GrantAsync` refuses the role at a unit.

**Parameters**

- `resource`: The value of the resource's id. Tenancy stores no table of resources. The service does not check that the resource exists. No member can hold a role for an id that no resource has, because the member service gives the role only to members of that resource. An application can check before the call that the resource exists in the caller's tenant.
- `name`: The name of the role, unique in the tenant, ignoring case.
- `description`: What the role is for.
- `permissions`: The permissions of the role. The service adds the permissions that these permissions imply.
- `cancellationToken`: Cancels the work.
- `id`: The id of the role, for imports and seeding. Without an id the role gets a new id.
- `key`: The key of the role ([`RoleKey`](aggregates.md#rolekey)). Without a key the role gets the key of its name.

**Returns**: The new role.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) and without [`TenancyPermissions.ResourceRolesCreate`](catalogue.md#tenancypermissions) for the whole tenant, and the other refusals of [`IRoleService.CreateAsync`](#createasyncstring-string-ireadonlycollectionstring-cancellationtoken-troleid-rolekey-roleaudience-ireadonlycollectionstring) for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience).

**Example**

```csharp
var keyHolder = await roles.CreateForResourceAsync(workshop.Id.Value, "Key holder", "Opens the workshop", ["projects.workshops.view"], cancellationToken);
```

#### `OpenToEveryResourceAsync(TRoleId, CancellationToken)`

```csharp
public Task<Result<TRole>> OpenToEveryResourceAsync(
    TRoleId role,
    CancellationToken cancellationToken)
```

Opens a role for one resource to every resource. The members that hold the role keep the role. A role cannot go back to one resource. A role that is not for one resource does not change.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, without a `ResourceId`.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound` and `Tenancy.Role.Archived`.

#### `OpenToEveryResourceAsync(TRole, CancellationToken)`

```csharp
public Task<Result<TRole>> OpenToEveryResourceAsync(TRole role, CancellationToken cancellationToken)
```

Opens a role for one resource to every resource. The members that hold the role keep the role. A role cannot go back to one resource. A role that is not for one resource does not change.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, without a `ResourceId`.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound` and `Tenancy.Role.Archived`.

#### `RenameAsync(TRoleId, string, CancellationToken)`

```csharp
public Task<Result<TRole>> RenameAsync(
    TRoleId role,
    string name,
    CancellationToken cancellationToken)
```

Renames a role. The description stays as it is.

**Parameters**

- `role`: The role.
- `name`: The new name of the role, unique in the tenant, ignoring case.
- `cancellationToken`: Cancels the work.

**Returns**: The role, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Name-Taken`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
var role = await roles.RenameAsync(command.Role, command.Name, cancellationToken);
```

#### `RenameAsync(TRole, string, CancellationToken)`

```csharp
public Task<Result<TRole>> RenameAsync(TRole role, string name, CancellationToken cancellationToken)
```

Renames a role, as [`IRoleService.RenameAsync`](#renameasynctroleid-string-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `name`: The new name of the role, unique in the tenant, ignoring case.
- `cancellationToken`: Cancels the work.

**Returns**: The role, renamed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Name-Taken`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
planner = await roles.RenameAsync(planner, "Project planner", cancellationToken);
```

#### `SetDescriptionAsync(TRoleId, string, CancellationToken)`

```csharp
public Task<Result<TRole>> SetDescriptionAsync(
    TRoleId role,
    string description,
    CancellationToken cancellationToken)
```

Sets the description of a role. The name stays as it is.

**Parameters**

- `role`: The role.
- `description`: What the role is for. An empty string clears the description.
- `cancellationToken`: Cancels the work.

**Returns**: The role with its new description.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
var role = await roles.SetDescriptionAsync(command.Role, command.Description, cancellationToken);
```

#### `SetDescriptionAsync(TRole, string, CancellationToken)`

```csharp
public Task<Result<TRole>> SetDescriptionAsync(
    TRole role,
    string description,
    CancellationToken cancellationToken)
```

Sets the description of a role, as [`IRoleService.SetDescriptionAsync`](#setdescriptionasynctroleid-string-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `description`: What the role is for. An empty string clears the description.
- `cancellationToken`: Cancels the work.

**Returns**: The role with its new description.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Name-Invalid`.

**Example**

```csharp
planner = await roles.SetDescriptionAsync(planner, "Opens and edits projects", cancellationToken);
```

#### `SetPermissionsAsync(TRoleId, IReadOnlyCollection<string>, CancellationToken)`

```csharp
public Task<Result<TRole>> SetPermissionsAsync(
    TRoleId role,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

Sets the permissions a role grants, for every seat that holds it. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a seat that adds or takes out a permission that manages access must be an administrator: hold [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions) at the root with no end.

**Parameters**

- `role`: The role.
- `permissions`: The permissions it grants from now on; the permissions they imply are added.
- `cancellationToken`: Cancels the work.

**Returns**: The role, with its new permissions.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience), `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator adds or takes out a permission that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin` when the last administrators' role would lose the administrator permission.

**Example**

```csharp
var role = await roles.SetPermissionsAsync(command.Role, command.Permissions, cancellationToken);
```

#### `SetPermissionsAsync(TRole, IReadOnlyCollection<string>, CancellationToken)`

```csharp
public Task<Result<TRole>> SetPermissionsAsync(
    TRole role,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

Sets the permissions a role grants, as [`IRoleService.SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `permissions`: The permissions it grants from now on; the permissions they imply are added.
- `cancellationToken`: Cancels the work.

**Returns**: The role, with its new permissions.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience), `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator adds or takes out a permission that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin` when the last administrators' role would lose the administrator permission.

**Example**

```csharp
planner = await roles.SetPermissionsAsync(planner, ["projects.open", "projects.edit", "projects.close"], cancellationToken);
```

#### `ArchiveAsync(TRoleId, CancellationToken)`

```csharp
public Task<Result<TRole>> ArchiveAsync(TRoleId role, CancellationToken cancellationToken)
```

Archives a role: it stays where it was granted, and grants nothing from now on. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a seat that archives a role that manages access must be an administrator: hold [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions) at the root with no end.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, archived.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator archives a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
var role = await roles.ArchiveAsync(command.Role, cancellationToken);
```

#### `ArchiveAsync(TRole, CancellationToken)`

```csharp
public Task<Result<TRole>> ArchiveAsync(TRole role, CancellationToken cancellationToken)
```

Archives a role, as [`IRoleService.ArchiveAsync`](#archiveasynctroleid-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, archived.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.Archived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator archives a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions), and `Tenancy.Seat.LastAdmin`.

**Example**

```csharp
planner = await roles.ArchiveAsync(planner, cancellationToken);
```

#### `ReactivateAsync(TRoleId, CancellationToken)`

```csharp
public Task<Result<TRole>> ReactivateAsync(TRoleId role, CancellationToken cancellationToken)
```

Reactivates an archived role. The role grants its permissions again at every grant of the role, from the next save. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), a seat that reactivates a role with a permission that manages access must be an administrator: hold [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions) at the root with no end. The role keeps its name: an archived role keeps its name taken, so no other role took it meanwhile.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, active.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.NotArchived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator reactivates a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions).

**Example**

```csharp
var role = await roles.ReactivateAsync(command.Role, cancellationToken);
```

#### `ReactivateAsync(TRole, CancellationToken)`

```csharp
public Task<Result<TRole>> ReactivateAsync(TRole role, CancellationToken cancellationToken)
```

Reactivates an archived role, as [`IRoleService.ReactivateAsync`](#reactivateasynctroleid-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, active.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.RolesManage`](catalogue.md#tenancypermissions) for the whole tenant, `Tenancy.Role.NotFound`, `Tenancy.Role.NotArchived`, `Tenancy.Grant.ExceedsOwn` when a seat that is not an administrator reactivates a role that manages access while containment is on, naming [`TenancyPermissions.AdministratorPermission`](catalogue.md#tenancypermissions).

**Example**

```csharp
planner = await roles.ReactivateAsync(planner, cancellationToken);
```

#### `FollowStarterRolesAsync(CancellationToken)`

```csharp
public Task<Result<StarterRolesFollowed>> FollowStarterRolesAsync(CancellationToken cancellationToken)
```

Every active role of the caller's tenant that was made from a starter role follows that starter role, as the catalogue the application runs with builds it now ([`RoleAggregate.FollowStarterRole<TSeatId>`](aggregates.md#followstarterroletenancycatalogue-tenancyactortseatid)): a permission the starter role gained since is added, a permission it lost is taken out, and what the tenant changed itself stays. Each role whose permissions change raises [`RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`](aggregates.md#rolefolloweditsstarterrolettenantid-troleid-tseatid), and the change reaches every seat that holds the role at the save, the one save of the command.

The tenant also gets a role for every starter role that is seeded for its shape and that the tenant has no copy of. The role has the name and the description of the catalogue. No seat holds the new role. The method makes no role for an administrators' starter role, because a new tenant already gets an administrators' role. An archived role counts as the tenant's copy, so the method does not make that role again. When another role of the tenant has the name, the method makes no role, and the result names the starter role.

System work in the tenant alone runs it, as `services.SyncStarterRoles()` does for every tenant once the host has started, through [`IStarterRoleSync`](catalogue.md#istarterrolesync); an operator's command marked `[Operator]` runs it for one tenant, as operator work there, and the events name the operator. No seat runs it: what a starter role holds is the application's decision, permissions that manage access included, and an administrator changes a role with [`IRoleService.SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken).

It takes the tenant's access revision first, as every change of rights does, and saves only when a role changed: a second run in a row reads, and writes nothing. Two runs at the same time cannot both commit; the one that fails on the revision changes nothing when it runs again. The last-administrator rule holds for it as for anyone: a role whose following would take the administrator permission from the tenant's last administrators is left as it is, and named in the answer.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: The roles that the method made, the roles that changed, the roles kept for an administrator, the roles whose starter role is gone, and the starter roles whose name another role has.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

The refusals of the result: `Access.SystemOnly` for a seat.

**Example**

```csharp
using (access.BeginSystemIn(tenant))
{
    var followed = await roles.FollowStarterRolesAsync(cancellationToken);
}
```

#### `ListAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TRole>>> ListAsync(CancellationToken cancellationToken)
```

The tenant's roles, the application's own class, the active ones first, each by name.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included. None for a seat outside the organization, while the catalogue narrows such seats ([`ApplicationCatalogue.NarrowOutsideSeats`](catalogue.md#applicationcatalogue)).

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var active = (await roles.ListAsync(cancellationToken)).Where(role => role.Status == RoleStatus.Active);
```

#### `ListAsync(RoleAudience, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TRole>>> ListAsync(
    RoleAudience audience,
    CancellationToken cancellationToken)
```

The tenant's roles with the audience `audience`, the active ones first, each by name. The list for [`RoleAudience.Resource`](aggregates.md#roleaudience) also holds the roles that are for one resource. The refusals are those of [`IRoleService.ListAsync`](#listasynccancellationtoken-2).

**Parameters**

- `audience`: The audience of the roles to list.
- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Example**

The roles that a role screen lists under "Workshops":

```csharp
var workshopRoles = await roles.ListAsync(RoleAudience.Resource, cancellationToken);
```

#### `ListForKindAsync(string, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TRole>>> ListForKindAsync(
    string kind,
    CancellationToken cancellationToken)
```

The roles that a seat of one kind outside the organization can hold on a resource, the active ones first, each by name. The list holds the roles with the audience [`RoleAudience.Outside`](aggregates.md#roleaudience) that name `kind`, and those that name no kinds. The refusals are those of [`IRoleService.ListAsync`](#listasynccancellationtoken-2), `Tenancy.Seat.Kind-Unknown`, and `Tenancy.Role.Kinds-Invalid` for a kind inside the organization.

**Parameters**

- `kind`: The kind of seat, such as `stakeholder`.
- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Example**

```csharp
var choices = await roles.ListForKindAsync(HarborSeatKinds.Stakeholder, cancellationToken);
```

#### `ListForResourceAsync(Guid, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TRole>>> ListForResourceAsync(
    Guid resource,
    CancellationToken cancellationToken)
```

The roles that a member of one resource can hold, the active ones first, each by name. The list holds the roles with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) that are for every resource, and the roles that are for `resource` alone. The refusals are those of [`IRoleService.ListAsync`](#listasynccancellationtoken-2).

**Parameters**

- `resource`: The value of the resource's id.
- `cancellationToken`: Cancels the read.

**Returns**: The roles, archived ones included.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

#### `ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TRole>>> ByIdAsync(
    IReadOnlyCollection<TRoleId> ids,
    CancellationToken cancellationToken)
```

The roles among `ids` that are the caller's tenant's, the application's own class, the active ones first, each by name. An id of another tenant, or of no role, is left out without a word.

**Parameters**

- `ids`: The roles asked about, at most [`MostIds`](#roleservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: The roles found.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`. The other refusal of the result: `Tenancy.Ids-TooMany`.

**Example**

The names of the roles that grant `projects.edit`:

```csharp
var ids = await db.Tenancy().RolesWithPermission("projects.edit").ToListAsync(cancellationToken);
var names = (await roles.ByIdAsync(ids, cancellationToken)).Select(role => role.Name);
```

#### `HolderCountsAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
public Task<Result<IReadOnlyDictionary<TRoleId, int>>> HolderCountsAsync(
    IReadOnlyCollection<TRoleId> ids,
    CancellationToken cancellationToken)
```

How many seats hold each role in `ids`: the active seats with a grant of the role that applies now, at any unit, each seat once. A role of another tenant, or of no role, counts 0.

**Parameters**

- `ids`: The roles asked about, at most [`MostIds`](#roleservicettenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid) different ones.
- `cancellationToken`: Cancels the read.

**Returns**: A count for every role asked, 0 for a role nobody holds.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

One statement for all roles asked, over the grants by role. The count holds the grants the caller reads. On Postgres Tenancy's policies give a seat another seat's grants only at the units where it manages grants, seats or units, and below them, or all of them when it manages roles for the whole tenant. So an administrator counts every holder, and a seat that manages part of the tree counts the holders in that part.

**Example**

The column "holders" of a list of roles:

```csharp
var listed = await roles.ListAsync(cancellationToken);
var holders = await roles.HolderCountsAsync([.. listed.Select(role => role.Id)], cancellationToken);
var rows = listed.Select(role => new { role.Name, Holders = holders[role.Id] });
```

#### `ManagesAccess(TRole)`

```csharp
public bool ManagesAccess(TRole role)
```

Whether a role manages access: whether the catalogue marks one of its live permissions as managing access, which an archived role never does. While containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), such a role is given only by a seat that holds those permissions, rather than by whoever holds `tenancy.grants.manage` where the seat is placed. Once the application turns it off, it is given as any other role, and this still says it manages access. It reads nothing.

**Parameters**

- `role`: The role.

**Returns**: `true` when one of the role's live permissions manages access.

**Exceptions**

- `ArgumentNullException`: `role` is null.

**Example**

A role list that marks the roles only some seats may give:

```csharp
var list = (await roles.ListAsync(cancellationToken)).Select(role => new { role.Id, role.Name, Restricted = roles.ManagesAccess(role) });
```

### `RoleService.StarterRolesFollowed`

```csharp
public sealed record StarterRolesFollowed
```

What following the starter roles did in one tenant ([`RoleService.FollowStarterRolesAsync`](#followstarterrolesasynccancellationtoken-1)). A role that follows its starter role already, one made by hand and one that is archived are in none of the lists.

| Member | Summary |
|---|---|
| [`StarterRolesFollowed(IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>, IReadOnlyList<string>)`](#starterrolesfollowedireadonlylisttroleid-ireadonlylisttroleid-ireadonlylisttroleid-ireadonlylisttroleid-ireadonlyliststring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<TRoleId> Made { get; init; }` | The roles that the method made, each from a starter role that is seeded for the tenant's shape and that the tenant had no copy of. |
| `IReadOnlyList<TRoleId> Changed { get; init; }` | The roles whose permissions changed, each with a [`RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`](aggregates.md#rolefolloweditsstarterrolettenantid-troleid-tseatid) raised. A role that only got the kinds of its starter role is not in this list. |
| `IReadOnlyList<TRoleId> KeptForAnAdministrator { get; init; }` | The roles left as they were, permissions and record, because following their starter role would take the administrator permission from the tenant's last administrators. Each follows at a later run, once the tenant has an administrator through another role. |
| `IReadOnlyList<TRoleId> WithoutTheirStarterRole { get; init; }` | The roles made from a starter role the catalogue no longer has, or now declares with another audience. A role with kinds of seat is also in this list when its starter role has other kinds. A role without kinds gets the kinds of its starter role and is not in this list. These roles keep their permissions. A role follows its starter role again when the catalogue declares a starter role with the same key, the same audience and the same kinds again. |
| `IReadOnlyList<string> NameTaken { get; init; }` | The keys of the starter roles that the tenant has no copy of, because another role of the tenant has the name. A later run makes the role once the name is free. |

#### `StarterRolesFollowed(IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>, IReadOnlyList<string>)`

```csharp
public StarterRolesFollowed(
    IReadOnlyList<TRoleId> Made,
    IReadOnlyList<TRoleId> Changed,
    IReadOnlyList<TRoleId> KeptForAnAdministrator,
    IReadOnlyList<TRoleId> WithoutTheirStarterRole,
    IReadOnlyList<string> NameTaken)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Made`: The roles that the method made, each from a starter role that is seeded for the tenant's shape and that the tenant had no copy of.
- `Changed`: The roles whose permissions changed, each with a [`RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`](aggregates.md#rolefolloweditsstarterrolettenantid-troleid-tseatid) raised. A role that only got the kinds of its starter role is not in this list.
- `KeptForAnAdministrator`: The roles left as they were, permissions and record, because following their starter role would take the administrator permission from the tenant's last administrators. Each follows at a later run, once the tenant has an administrator through another role.
- `WithoutTheirStarterRole`: The roles made from a starter role the catalogue no longer has, or now declares with another audience. A role with kinds of seat is also in this list when its starter role has other kinds. A role without kinds gets the kinds of its starter role and is not in this list. These roles keep their permissions. A role follows its starter role again when the catalogue declares a starter role with the same key, the same audience and the same kinds again.
- `NameTaken`: The keys of the starter roles that the tenant has no copy of, because another role of the tenant has the name. A later run makes the role once the name is free.

## Invitations

Namespace `DTS.Tenancy.Services`.

### `InvitationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId>`

```csharp
public class InvitationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId> : IInvitationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, ICreatableEntityId<TInvitationId>, IEquatable<TInvitationId>
```

Invitations into a tenant: issuing one for an address, which makes an invited seat with its placement and grants, listing the open ones, cancelling one, and accepting one, which gives the invited seat the identity that accepts. Your code takes it as `InvitationService`, a class the generator writes, closed over your classes and ids, in a project that declares an invitation class; the container makes it per scope.

An invitation offers what adding a seat, placing it and granting it a role would give, so issuing one takes what those take: [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant, as adding a seat does ([`TenancyPermissions.SeatsManage`](catalogue.md#tenancypermissions) implies it), and [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, with the rule for giving a role there. A role that manages no access is offered freely, and may outlast the issuer's own grants. A role that manages access is offered only by a seat that holds each of its permissions that do at the unit, until at least the end of the grant, unless the application turns containment off ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), and then as freely as any other. Nobody invites themself into one: an identity that has a seat in the tenant cannot accept.

A person from outside the organization is invited with [`IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat), which takes [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at a unit. The seat it makes is of a kind outside the organization, placed nowhere and with no organization role. The invitation keeps the unit it was issued at. A seat that holds the same permission there lists such invitations and cancels them.

The invited seat ([`SeatStatus.Invited`](aggregates.md#seatstatus)) has no identity, and its grants give nobody anything until the invitation is accepted. Its grants are checked when the invitation is issued, as every grant is, and they stay as any grant does when the issuer loses rights later. Cancelling the invitation deactivates the seat.

The token is returned once, by [`IssueAsync`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat), and kept nowhere: the repositories hold its digest. It is in no event, no refusal and no log of the package. Sending it to the address is the application's to do.

| Member | Summary |
|---|---|
| [`InvitationService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, IInvitationRepository<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>, TenancyCatalogue, TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>, TenancyInvitationOptions<TInvitationId>, ICurrentUser, TimeProvider, IInvitationTokenProtector?)`](#invitationserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-iinvitationrepositorytinvitation-tinvitationid-ttenantid-tunitid-troleid-tseatid-tenancycatalogue-tenancyoptionsttenantid-tseatid-tunitid-troleid-tenancyinvitationoptionstinvitationid-icurrentuser-timeprovider-iinvitationtokenprotector) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`IssueAsync(string, TUnitId, IReadOnlyCollection<TRoleId>, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueasyncstring-tunitid-ireadonlycollectiontroleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat) | Issues an invitation for an address. |
| [`IssueAsync(string, TUnitId, TRoleId, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat) | Issues an invitation for an address with one role, as [`IInvitationService.IssueAsync`](#issueasyncstring-tunitid-ireadonlycollectiontroleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with a list of that role. |
| [`IssueOutsideAsync(string, string, TUnitId, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat) | Issues an invitation for an address to a person from outside the organization: a seat of `kind`, placed nowhere and with no organization role, for whoever accepts it with the token this returns. |
| [`IssueOutsideAsync(string, string, TUnit, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueoutsideasyncstring-string-tunit-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat) | Issues an invitation to a person from outside the organization, as [`IInvitationService.IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1) does with the unit's id. |
| [`IssueAsync(string, TUnit, TRole, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueasyncstring-tunit-trole-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat) | Issues an invitation for an address, as [`IInvitationService.IssueAsync`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with the ids of the unit and the role. |
| [`CancelAsync(TInvitationId, CancellationToken)`](#cancelasynctinvitationid-cancellationtoken) | Cancels an open invitation, so its token no longer works, and deactivates its invited seat. |
| [`CancelAsync(TInvitation, CancellationToken)`](#cancelasynctinvitation-cancellationtoken) | Cancels an open invitation, as [`IInvitationService.CancelAsync`](#cancelasynctinvitationid-cancellationtoken-1) does with its id. |
| [`DeclineAsync(string, CancellationToken, Action<TInvitation>?)`](#declineasyncstring-cancellationtoken-actiontinvitation) | Declines the invitation `token` is for, for the person it was sent to: in one save it marks an open invitation whose time has not run out as declined, forgets its address, and deactivates its invited seat. |
| [`ReissueAsync(TInvitationId, TimeSpan?, CancellationToken, Action<TInvitation, TInvitation>?)`](#reissueasynctinvitationid-timespan-cancellationtoken-actiontinvitation-tinvitation) | Cancels an open invitation, one whose time ran out included, and issues a new one in its place, in one save: the same address, unit, kind, roles and end of the roles, with a new token and a new invited seat. |
| [`AcceptAsync(string, string?, CancellationToken, Action<TSeat>?)`](#acceptasyncstring-string-cancellationtoken-actiontseat) | Accepts the invitation `token` is for, as the signed-in identity that is calling: in one save it gives the invitation's invited seat that identity, which makes the seat active with the placement and grants the invitation gave it, and marks the invitation as accepted. |
| [`AcceptAsync(string, string?, CancellationToken, Action<TSeat, TInvitation>)`](#acceptasyncstring-string-cancellationtoken-actiontseat-tinvitation) | Accepts the invitation `token` is for, as [`IInvitationService.AcceptAsync`](#acceptasyncstring-string-cancellationtoken-actiontseat-1) does, and hands `configure` the invitation as well: an application that added fields to its invitation class, such as the name the person was invited under, copies them to the seat there. |
| [`ListOpenAsync(CancellationToken)`](#listopenasynccancellationtoken) | The tenant's invitations that can still be accepted, the soonest to end first, the application's own class: for a seat, those into the units where it holds [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions), which may be none, the invitations from outside the organization at the units where it holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions), and those from outside it issued itself; for system work in the tenant, all of them. |
| [`ListAsync(bool, CancellationToken)`](#listasyncbool-cancellationtoken) | The tenant's invitations the caller manages, as [`IInvitationService.ListOpenAsync`](#listopenasynccancellationtoken-1) chooses them, and with `includeClosed` also those whose time ran out and those that were accepted, cancelled or declined. |
| [`PreviewAsync(string, CancellationToken)`](#previewasyncstring-cancellationtoken) | What the invitation `token` is for says to the person who holds the link, before anybody signs in: its state, the name of the tenant, the invitation and the seat that issued it. |

#### `InvitationService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, IInvitationRepository<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>, TenancyCatalogue, TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>, TenancyInvitationOptions<TInvitationId>, ICurrentUser, TimeProvider, IInvitationTokenProtector?)`

```csharp
public InvitationService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    IInvitationRepository<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId> invitations,
    TenancyCatalogue catalogue,
    TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId> options,
    TenancyInvitationOptions<TInvitationId> invitationOptions,
    ICurrentUser user,
    TimeProvider clock,
    IInvitationTokenProtector? tokenProtector = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where seats, roles and the rest are loaded, and where the unit of work is saved.
- `invitations`: Where invitations are loaded and kept, in that unit of work.
- `catalogue`: The permissions asked for, and which roles manage access.
- `options`: Which signed-in users may hold a seat: whom an acceptance seats.
- `invitationOptions`: How long an invitation stays open.
- `user`: Who is calling, as the toolkit's current user answers: the signed-in identity that accepts.
- `clock`: What "now" is.
- `tokenProtector`: Encrypts the token of a new invitation into [`InvitationIssued.ProtectedToken`](aggregates.md#invitationissuedttenantid-tinvitationid-tunitid-troleid-tseatid), or `null` when none is registered. The event then has no token.

#### `IssueAsync(string, TUnitId, IReadOnlyCollection<TRoleId>, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
public Task<Result<IssuedInvitation>> IssueAsync(
    string address,
    TUnitId unit,
    IReadOnlyCollection<TRoleId> roles,
    DateTimeOffset? grantUntil,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    string? kind = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address. In one save it makes an invited seat, places it in `unit` as its primary placement, grants it each of `roles` there until `grantUntil`, and makes the invitation for whoever accepts it with the token this returns. Each role is checked as `SeatService.GrantAsync` checks a role, in the order given; a role named twice is granted once.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `unit`: The unit the seat is placed in, which must be active.
- `roles`: The roles the seat is granted there, at least one, each active.
- `grantUntil`: When the grants end, later than the invitation itself, or `null` for no end.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds inside the organization; `null` for [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). A kind outside the organization is invited with [`IInvitationService.IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1).
- `configure`: Sets the fields the application added to its invitation class, such as the name the person is invited under, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class, such as the name the person is shown by until they accept, on the invited seat before it is handed to the repositories. When it throws, nothing is issued.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant or [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind outside the organization or no role, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Role.NotFound`, `Tenancy.Grant.ExceedsOwn` for a role that manages access the caller could not give there for that long, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotActive`, `Tenancy.Invitation.Address-Invalid`, `Tenancy.Invitation.Grant-EndsFirst`.

**Example**

```csharp
var issued = await invitations.IssueAsync(command.Address, command.Unit, command.Roles, command.Until, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueAsync(string, TUnitId, TRoleId, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
public Task<Result<IssuedInvitation>> IssueAsync(
    string address,
    TUnitId unit,
    TRoleId role,
    DateTimeOffset? grantUntil,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    string? kind = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address with one role, as [`IInvitationService.IssueAsync`](#issueasyncstring-tunitid-ireadonlycollectiontroleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with a list of that role.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `unit`: The unit the seat is placed in, which must be active.
- `role`: The role the seat is granted at the unit, which must be active.
- `grantUntil`: When the grants end, later than the invitation itself, or `null` for no end.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds inside the organization; `null` for [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). A kind outside the organization is invited with [`IInvitationService.IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1).
- `configure`: Sets the fields the application added to its invitation class, such as the name the person is invited under, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class, such as the name the person is shown by until they accept, on the invited seat before it is handed to the repositories. When it throws, nothing is issued.
- `roles`: The roles the seat is granted there, at least one, each active.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant or [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind outside the organization or no role, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Role.NotFound`, `Tenancy.Grant.ExceedsOwn` for a role that manages access the caller could not give there for that long, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotActive`, `Tenancy.Invitation.Address-Invalid`, `Tenancy.Invitation.Grant-EndsFirst`.

**Example**

```csharp
var issued = await invitations.IssueAsync(command.Address, command.Unit, command.Roles, command.Until, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueOutsideAsync(string, string, TUnitId, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
public Task<Result<IssuedInvitation>> IssueOutsideAsync(
    string address,
    string kind,
    TUnitId at,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address to a person from outside the organization: a seat of `kind`, placed nowhere and with no organization role, for whoever accepts it with the token this returns. The invitation makes an invited seat of that kind, with no placement. What the seat is for, a project say, is the application's: fields of its own invitation class, set in `configure`, and its handler of the acceptance.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds outside the organization.
- `at`: The unit the invitation is issued at, which must be active: the caller holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) there, and the invitation keeps it. The seat is not placed there.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its invitation class, such as the project the person is invited to, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class on the invited seat before it is handed to the repositories. When it throws, nothing is issued.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind inside the organization, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Invitation.Address-Invalid`.

**Example**

A contractor invited at North:

```csharp
var issued = await invitations.IssueOutsideAsync("rhea@example.com", HarborSeatKinds.Contractor, north, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueOutsideAsync(string, string, TUnit, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
public Task<Result<IssuedInvitation>> IssueOutsideAsync(
    string address,
    string kind,
    TUnit at,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation to a person from outside the organization, as [`IInvitationService.IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1) does with the unit's id.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds outside the organization.
- `at`: The unit the invitation is issued at, which must be active: the caller holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) there, and the invitation keeps it. The seat is not placed there.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its invitation class, such as the project the person is invited to, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class on the invited seat before it is handed to the repositories. When it throws, nothing is issued.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind inside the organization, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Invitation.Address-Invalid`.

**Example**

A contractor invited at North:

```csharp
var issued = await invitations.IssueOutsideAsync("rhea@example.com", HarborSeatKinds.Contractor, north, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueAsync(string, TUnit, TRole, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
public Task<Result<IssuedInvitation>> IssueAsync(
    string address,
    TUnit unit,
    TRole role,
    DateTimeOffset? grantUntil,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    string? kind = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address, as [`IInvitationService.IssueAsync`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with the ids of the unit and the role.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `unit`: The unit the seat is placed in, which must be active.
- `role`: The role the seat is granted at the unit, which must be active.
- `grantUntil`: When the grants end, later than the invitation itself, or `null` for no end.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds inside the organization; `null` for [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). A kind outside the organization is invited with [`IInvitationService.IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1).
- `configure`: Sets the fields the application added to its invitation class, such as the name the person is invited under, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class, such as the name the person is shown by until they accept, on the invited seat before it is handed to the repositories. When it throws, nothing is issued.
- `roles`: The roles the seat is granted there, at least one, each active.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant or [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind outside the organization or no role, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Role.NotFound`, `Tenancy.Grant.ExceedsOwn` for a role that manages access the caller could not give there for that long, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotActive`, `Tenancy.Invitation.Address-Invalid`, `Tenancy.Invitation.Grant-EndsFirst`.

**Example**

Tove is invited as Surveyor at North Coast. The invitation stays open for a week:

```csharp
var issued = await invitations.IssueAsync("tove@example.com", northCoast, surveyor, grantUntil: null, lifetime: TimeSpan.FromDays(7), cancellationToken);
```

#### `CancelAsync(TInvitationId, CancellationToken)`

```csharp
public Task<Result<TInvitation>> CancelAsync(
    TInvitationId invitation,
    CancellationToken cancellationToken)
```

Cancels an open invitation, so its token no longer works, and deactivates its invited seat. A seat needs [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) at the invitation's unit, whoever issued it. An invitation from outside the organization a seat also cancels with [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at its unit, the permission it is issued with. An invitation the seat may not cancel is not found, as it is not among the ones it lists.

**Parameters**

- `invitation`: The invitation.
- `cancellationToken`: Cancels the work.

**Returns**: The invitation, cancelled.

**Remarks**

The refusals of the result: `Tenancy.Invitation.NotFound`, `Tenancy.Invitation.State` for one that was accepted or cancelled already.

**Example**

```csharp
var cancelled = await invitations.CancelAsync(command.Invitation, cancellationToken);
```

#### `CancelAsync(TInvitation, CancellationToken)`

```csharp
public Task<Result<TInvitation>> CancelAsync(
    TInvitation invitation,
    CancellationToken cancellationToken)
```

Cancels an open invitation, as [`IInvitationService.CancelAsync`](#cancelasynctinvitationid-cancellationtoken-1) does with its id.

**Parameters**

- `invitation`: The invitation.
- `cancellationToken`: Cancels the work.

**Returns**: The invitation, cancelled.

**Remarks**

The refusals of the result: `Tenancy.Invitation.NotFound`, `Tenancy.Invitation.State` for one that was accepted or cancelled already.

**Example**

```csharp
var cancelled = await invitations.CancelAsync(issued.Invitation, cancellationToken);
```

#### `DeclineAsync(string, CancellationToken, Action<TInvitation>?)`

```csharp
public Task<InvitationPreview> DeclineAsync(
    string token,
    CancellationToken cancellationToken,
    Action<TInvitation>? configure = null)
```

Declines the invitation `token` is for, for the person it was sent to: in one save it marks an open invitation whose time has not run out as declined, forgets its address, and deactivates its invited seat.

Any caller may decline, signed in or not: the token is the proof, as it is for accepting. The work runs as system work in the invitation's tenant for the seat that issued it, as accepting does, so the events name the system acting for that seat.

An invitation in any other state is left as it is, and the answer says its state. A second decline changes nothing and raises no event. A text that is no token is answered [`InvitationPreviewState.Unknown`](aggregates.md#invitationpreviewstate).

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `cancellationToken`: Cancels the work.
- `configure`: Changes the fields the application added to its invitation class, after the invitation is declined and before the save. It runs only when this call declines the invitation.

**Returns**: The invitation as [`IInvitationService.PreviewAsync`](#previewasyncstring-cancellationtoken-1) reads it after the save. [`InvitationService.InvitationPreview.Declined`](#invitationserviceinvitationpreview) says whether this call declined it.

**Exceptions**

- `ConcurrencyConflictException`: Another change of the invitation was saved first.

**Example**

```csharp
var declined = await invitations.DeclineAsync(command.Token, cancellationToken);
if (declined.Declined) { /* tell declined.Issuer */ }
```

#### `ReissueAsync(TInvitationId, TimeSpan?, CancellationToken, Action<TInvitation, TInvitation>?)`

```csharp
public Task<Result<IssuedInvitation>> ReissueAsync(
    TInvitationId invitation,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    Action<TInvitation, TInvitation>? configure = null)
```

Cancels an open invitation, one whose time ran out included, and issues a new one in its place, in one save: the same address, unit, kind, roles and end of the roles, with a new token and a new invited seat. The roles are the grants that the old invited seat holds at the invitation's unit now. Use it to send an invitation again: the old token stops working, since only its digest is kept.

The caller needs what [`IInvitationService.CancelAsync`](#cancelasynctinvitationid-cancellationtoken-1) and `IssueAsync` (or `IssueOutsideAsync` for a kind outside the organization) need, and the new invitation is checked as a new one is.

**Parameters**

- `invitation`: The open invitation.
- `lifetime`: How long the new invitation stays open, or `null` for the default.
- `cancellationToken`: Cancels the work.
- `configure`: Copies the fields the application added to its invitation class from the old invitation (first argument) to the new one (second argument), before the save.

**Returns**: The new invitation and its token, shown once.

**Remarks**

The refusals of the result: `Tenancy.Invitation.NotFound` for an invitation the caller may not cancel; `Tenancy.Invitation.State` for one that was accepted, cancelled or declined; and what `IssueAsync` refuses, such as `Tenancy.Invitation.Kind-Mismatch` when the old seat holds no role any more.

**Example**

```csharp
var issued = await invitations.ReissueAsync(command.Invitation, lifetime: null, cancellationToken,
    configure: (old, fresh) => fresh.CopyInviteeFrom(old));
```

#### `AcceptAsync(string, string?, CancellationToken, Action<TSeat>?)`

```csharp
public Task<Result<AcceptedInvitation>> AcceptAsync(
    string token,
    string? verifiedAddress,
    CancellationToken cancellationToken,
    Action<TSeat>? configure = null)
```

Accepts the invitation `token` is for, as the signed-in identity that is calling: in one save it gives the invitation's invited seat that identity, which makes the seat active with the placement and grants the invitation gave it, and marks the invitation as accepted.

A person whose seat in the tenant is deactivated gets that seat back when the invitation was issued after the deactivation. The seat keeps its id and identity. `AcceptAsync` removes the old placements and grants of the seat. The seat gets the placement and grants of the invitation. `AcceptAsync` deactivates the seat that the invitation made. [`InvitationAggregate.SeatId`](aggregates.md#seatid) changes to the id of the person's seat.

The caller is the toolkit's current user, read here and never handed in: a signed-in user with a verified identity, whose token role may hold a seat, and who did not sign in anonymously. It names no tenant and needs no seat: the token says which invitation, and so which tenant. Nothing is found by an address.

From there the work is the application's own, inside that tenant alone, for the seat that issued the invitation: the events name the system acting for it.

Accepting again as the same identity answers the same seat. Two acceptances at the same moment are kept apart by the invitation's own version and by the tenant's access revision: one is saved, and the other fails as any save that came second does, and is answered what the first made of the invitation when it is sent again.

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `verifiedAddress`: The address the application knows the calling identity to have, verified by its identity provider, or `null` when the application does not hold an invitation to its address. Given, it only narrows: an invitation for another address is refused. It never finds an invitation or a person.
- `cancellationToken`: Cancels the work.
- `configure`: Sets the fields that the application added to its seat class, such as the display name. `configure` runs on the invited seat after the checks of the invitation, and before the seat becomes active. For a person who gets a deactivated seat back, `configure` runs on the deactivated seat. The fields are saved in the same transaction, and the invariants of the seat class check the fields in that save. When `configure` throws, nothing is accepted and the invitation stays open. When the same identity accepted the invitation before, `configure` does not run, and `AcceptAsync` returns the seat of that acceptance.

**Returns**: The tenant, whose slug the next request selects it by, and the seat the caller now has in it.

**Exceptions**

- `ConcurrencyConflictException`: Another change of access in the tenant, another acceptance included, was saved first.

**Remarks**

The result can hold these refusals:

- `Tenancy.Seat.Identity-Required`: the caller is not signed in with an identity that may hold a seat.
- `Tenancy.Invitation.NotFound`: no invitation has this token, or the text is not a token.
- `Tenancy.Invitation.Cancelled`: the invitation was cancelled.
- `Tenancy.Invitation.Declined`: the invitation was declined.
- `Tenancy.Invitation.Used`: another person accepted the invitation.
- `Tenancy.Invitation.Lapsed`: the end of the invitation has passed.
- `Tenancy.Invitation.Address-Mismatch`: the invitation is for another address.
- `Tenancy.Tenant.Inactive`: the tenant is not active.
- `Tenancy.Seat.Identity-HasSeat`: the person has an active or a suspended seat.
- `Tenancy.Seat.Identity-HasSeat`: the person has a deactivated seat and issued the invitation.
- `Tenancy.Seat.Identity-HasSeat`: the invitation was issued before the seat was deactivated.
- `Tenancy.Seat.Identity-HasSeat`: the deactivated seat has no value in `DeactivatedAt`.
- `Tenancy.Invitation.SeatKind-Mismatch`: the deactivated seat has another kind than the invitation.
- `Tenancy.Unit.NotFound` or `Tenancy.Unit.NotActive`: the unit of the invitation is gone or not active.
- `Tenancy.Seat.Kind-Unknown`: the catalogue no longer declares the kind.
- `Tenancy.Invitation.Kind-Mismatch`: the kind is now on the other side of the organization.

**Example**

The handler of a request marked `[SignedIn]`, which names no tenant:

```csharp
var accepted = await invitations.AcceptAsync(command.Token, verifiedAddress: null, cancellationToken, configure: seat => seat.Rename(command.DisplayName));
// accepted.Tenant.Slug selects the tenant on the next request
```

#### `AcceptAsync(string, string?, CancellationToken, Action<TSeat, TInvitation>)`

```csharp
public Task<Result<AcceptedInvitation>> AcceptAsync(
    string token,
    string? verifiedAddress,
    CancellationToken cancellationToken,
    Action<TSeat, TInvitation> configure)
```

Accepts the invitation `token` is for, as [`IInvitationService.AcceptAsync`](#acceptasyncstring-string-cancellationtoken-actiontseat-1) does, and hands `configure` the invitation as well: an application that added fields to its invitation class, such as the name the person was invited under, copies them to the seat there.

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `verifiedAddress`: The address the application knows the calling identity to have, verified by its identity provider, or `null`. Given, it only narrows: an invitation for another address is refused.
- `cancellationToken`: Cancels the work.
- `configure`: Sets the fields the application added to its seat class from the invitation, at the moment and with the effect described for the `configure` of the other overload. The invitation is still open when it runs.

**Returns**: The tenant, whose slug the next request selects it by, and the seat the caller now has in it.

**Exceptions**

- `ConcurrencyConflictException`: Another change of access in the tenant, another acceptance included, was saved first.

**Remarks**

The refusals of the result: As [`IInvitationService.AcceptAsync`](#acceptasyncstring-string-cancellationtoken-actiontseat-1).

**Example**

```csharp
var accepted = await invitations.AcceptAsync(command.Token, address, cancellationToken, configure: (seat, invitation) => seat.Rename(invitation.DisplayName));
```

#### `ListOpenAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TInvitation>>> ListOpenAsync(CancellationToken cancellationToken)
```

The tenant's invitations that can still be accepted, the soonest to end first, the application's own class: for a seat, those into the units where it holds [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions), which may be none, the invitations from outside the organization at the units where it holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions), and those from outside it issued itself; for system work in the tenant, all of them. They are read for the answer, and tracked by nobody. An invitation holds no token: the repositories keep its digest apart.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The open invitations the caller manages, the soonest to end first.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var open = await invitations.ListOpenAsync(cancellationToken);
```

#### `ListAsync(bool, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TInvitation>>> ListAsync(
    bool includeClosed,
    CancellationToken cancellationToken)
```

The tenant's invitations the caller manages, as [`IInvitationService.ListOpenAsync`](#listopenasynccancellationtoken-1) chooses them, and with `includeClosed` also those whose time ran out and those that were accepted, cancelled or declined. The open ones come first, the soonest to end first; the others follow, the last to close first.

**Parameters**

- `includeClosed`: Whether to add the invitations that can no longer be accepted.
- `cancellationToken`: Cancels the read.

**Returns**: The invitations the caller manages.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var history = await invitations.ListAsync(includeClosed: true, cancellationToken);
```

#### `PreviewAsync(string, CancellationToken)`

```csharp
public Task<InvitationPreview> PreviewAsync(string token, CancellationToken cancellationToken)
```

What the invitation `token` is for says to the person who holds the link, before anybody signs in: its state, the name of the tenant, the invitation and the seat that issued it. Any caller may ask, signed in or not: the token is the proof. It reads as system work in the invitation's tenant, and changes nothing.

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `cancellationToken`: Cancels the read.

**Returns**: The preview. A text that is no token, or the token of no invitation, is answered [`InvitationPreviewState.Unknown`](aggregates.md#invitationpreviewstate) with nothing else, and never refused.

**Example**

```csharp
var preview = await invitations.PreviewAsync(query.Token, cancellationToken);
// preview.State, preview.TenantName, preview.Invitation?.Address
```

### `IInvitationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId>`

```csharp
public interface IInvitationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, ICreatableEntityId<TInvitationId>, IEquatable<TInvitationId>
```

The interface of `InvitationService`, closed over the same classes. Your code takes it as `IInvitationService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `InvitationService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`IssueAsync(string, TUnitId, IReadOnlyCollection<TRoleId>, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueasyncstring-tunitid-ireadonlycollectiontroleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) | Issues an invitation for an address. |
| [`IssueAsync(string, TUnitId, TRoleId, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) | Issues an invitation for an address with one role, as [`IssueAsync`](#issueasyncstring-tunitid-ireadonlycollectiontroleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with a list of that role. |
| [`IssueOutsideAsync(string, string, TUnitId, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1) | Issues an invitation for an address to a person from outside the organization: a seat of `kind`, placed nowhere and with no organization role, for whoever accepts it with the token this returns. |
| [`IssueOutsideAsync(string, string, TUnit, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueoutsideasyncstring-string-tunit-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1) | Issues an invitation to a person from outside the organization, as [`IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1) does with the unit's id. |
| [`IssueAsync(string, TUnit, TRole, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`](#issueasyncstring-tunit-trole-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) | Issues an invitation for an address, as [`IssueAsync`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with the ids of the unit and the role. |
| [`CancelAsync(TInvitationId, CancellationToken)`](#cancelasynctinvitationid-cancellationtoken-1) | Cancels an open invitation, so its token no longer works, and deactivates its invited seat. |
| [`CancelAsync(TInvitation, CancellationToken)`](#cancelasynctinvitation-cancellationtoken-1) | Cancels an open invitation, as [`CancelAsync`](#cancelasynctinvitationid-cancellationtoken-1) does with its id. |
| [`DeclineAsync(string, CancellationToken, Action<TInvitation>?)`](#declineasyncstring-cancellationtoken-actiontinvitation-1) | Declines the invitation `token` is for, for the person it was sent to: in one save it marks an open invitation whose time has not run out as declined, forgets its address, and deactivates its invited seat. |
| [`ReissueAsync(TInvitationId, TimeSpan?, CancellationToken, Action<TInvitation, TInvitation>?)`](#reissueasynctinvitationid-timespan-cancellationtoken-actiontinvitation-tinvitation-1) | Cancels an open invitation, one whose time ran out included, and issues a new one in its place, in one save: the same address, unit, kind, roles and end of the roles, with a new token and a new invited seat. |
| [`AcceptAsync(string, string?, CancellationToken, Action<TSeat>?)`](#acceptasyncstring-string-cancellationtoken-actiontseat-1) | Accepts the invitation `token` is for, as the signed-in identity that is calling: in one save it gives the invitation's invited seat that identity, which makes the seat active with the placement and grants the invitation gave it, and marks the invitation as accepted. |
| [`AcceptAsync(string, string?, CancellationToken, Action<TSeat, TInvitation>)`](#acceptasyncstring-string-cancellationtoken-actiontseat-tinvitation-1) | Accepts the invitation `token` is for, as [`AcceptAsync`](#acceptasyncstring-string-cancellationtoken-actiontseat-1) does, and hands `configure` the invitation as well: an application that added fields to its invitation class, such as the name the person was invited under, copies them to the seat there. |
| [`ListOpenAsync(CancellationToken)`](#listopenasynccancellationtoken-1) | The tenant's invitations that can still be accepted, the soonest to end first, the application's own class: for a seat, those into the units where it holds [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions), which may be none, the invitations from outside the organization at the units where it holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions), and those from outside it issued itself; for system work in the tenant, all of them. |
| [`ListAsync(bool, CancellationToken)`](#listasyncbool-cancellationtoken-1) | The tenant's invitations the caller manages, as [`ListOpenAsync`](#listopenasynccancellationtoken-1) chooses them, and with `includeClosed` also those whose time ran out and those that were accepted, cancelled or declined. |
| [`PreviewAsync(string, CancellationToken)`](#previewasyncstring-cancellationtoken-1) | What the invitation `token` is for says to the person who holds the link, before anybody signs in: its state, the name of the tenant, the invitation and the seat that issued it. |

#### `IssueAsync(string, TUnitId, IReadOnlyCollection<TRoleId>, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
Task<Result<IssuedInvitation>> IssueAsync(
    string address,
    TUnitId unit,
    IReadOnlyCollection<TRoleId> roles,
    DateTimeOffset? grantUntil,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    string? kind = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address. In one save it makes an invited seat, places it in `unit` as its primary placement, grants it each of `roles` there until `grantUntil`, and makes the invitation for whoever accepts it with the token this returns. Each role is checked as `SeatService.GrantAsync` checks a role, in the order given; a role named twice is granted once.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `unit`: The unit the seat is placed in, which must be active.
- `roles`: The roles the seat is granted there, at least one, each active.
- `grantUntil`: When the grants end, later than the invitation itself, or `null` for no end.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds inside the organization; `null` for [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). A kind outside the organization is invited with [`IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1).
- `configure`: Sets the fields the application added to its invitation class, such as the name the person is invited under, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class, such as the name the person is shown by until they accept, on the invited seat before it is handed to the repositories. When it throws, nothing is issued.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant or [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind outside the organization or no role, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Role.NotFound`, `Tenancy.Grant.ExceedsOwn` for a role that manages access the caller could not give there for that long, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotActive`, `Tenancy.Invitation.Address-Invalid`, `Tenancy.Invitation.Grant-EndsFirst`.

**Example**

```csharp
var issued = await invitations.IssueAsync(command.Address, command.Unit, command.Roles, command.Until, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueAsync(string, TUnitId, TRoleId, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
Task<Result<IssuedInvitation>> IssueAsync(
    string address,
    TUnitId unit,
    TRoleId role,
    DateTimeOffset? grantUntil,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    string? kind = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address with one role, as [`IssueAsync`](#issueasyncstring-tunitid-ireadonlycollectiontroleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with a list of that role.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `unit`: The unit the seat is placed in, which must be active.
- `role`: The role the seat is granted at the unit, which must be active.
- `grantUntil`: When the grants end, later than the invitation itself, or `null` for no end.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds inside the organization; `null` for [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). A kind outside the organization is invited with [`IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1).
- `configure`: Sets the fields the application added to its invitation class, such as the name the person is invited under, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class, such as the name the person is shown by until they accept, on the invited seat before it is handed to the repositories. When it throws, nothing is issued.
- `roles`: The roles the seat is granted there, at least one, each active.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant or [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind outside the organization or no role, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Role.NotFound`, `Tenancy.Grant.ExceedsOwn` for a role that manages access the caller could not give there for that long, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotActive`, `Tenancy.Invitation.Address-Invalid`, `Tenancy.Invitation.Grant-EndsFirst`.

**Example**

```csharp
var issued = await invitations.IssueAsync(command.Address, command.Unit, command.Roles, command.Until, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueOutsideAsync(string, string, TUnitId, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
Task<Result<IssuedInvitation>> IssueOutsideAsync(
    string address,
    string kind,
    TUnitId at,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address to a person from outside the organization: a seat of `kind`, placed nowhere and with no organization role, for whoever accepts it with the token this returns. The invitation makes an invited seat of that kind, with no placement. What the seat is for, a project say, is the application's: fields of its own invitation class, set in `configure`, and its handler of the acceptance.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds outside the organization.
- `at`: The unit the invitation is issued at, which must be active: the caller holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) there, and the invitation keeps it. The seat is not placed there.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its invitation class, such as the project the person is invited to, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class on the invited seat before it is handed to the repositories. When it throws, nothing is issued.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind inside the organization, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Invitation.Address-Invalid`.

**Example**

A contractor invited at North:

```csharp
var issued = await invitations.IssueOutsideAsync("rhea@example.com", HarborSeatKinds.Contractor, north, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueOutsideAsync(string, string, TUnit, TimeSpan?, CancellationToken, TInvitationId?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
Task<Result<IssuedInvitation>> IssueOutsideAsync(
    string address,
    string kind,
    TUnit at,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation to a person from outside the organization, as [`IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1) does with the unit's id.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds outside the organization.
- `at`: The unit the invitation is issued at, which must be active: the caller holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) there, and the invitation keeps it. The seat is not placed there.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its invitation class, such as the project the person is invited to, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class on the invited seat before it is handed to the repositories. When it throws, nothing is issued.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind inside the organization, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Invitation.Address-Invalid`.

**Example**

A contractor invited at North:

```csharp
var issued = await invitations.IssueOutsideAsync("rhea@example.com", HarborSeatKinds.Contractor, north, lifetime: null, cancellationToken);
// Send issued.Token to the address. Tenancy keeps only its digest.
```

#### `IssueAsync(string, TUnit, TRole, DateTimeOffset?, TimeSpan?, CancellationToken, TInvitationId?, string?, Action<TInvitation>?, TSeatId?, Action<TSeat>?)`

```csharp
Task<Result<IssuedInvitation>> IssueAsync(
    string address,
    TUnit unit,
    TRole role,
    DateTimeOffset? grantUntil,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    TInvitationId? id = null,
    string? kind = null,
    Action<TInvitation>? configure = null,
    TSeatId? seat = null,
    Action<TSeat>? configureSeat = null)
```

Issues an invitation for an address, as [`IssueAsync`](#issueasyncstring-tunitid-troleid-datetimeoffset-timespan-cancellationtoken-tinvitationid-string-actiontinvitation-tseatid-actiontseat-1) does with the ids of the unit and the role.

**Parameters**

- `address`: The address the invitation is for. The package sends nothing to it.
- `unit`: The unit the seat is placed in, which must be active.
- `role`: The role the seat is granted at the unit, which must be active.
- `grantUntil`: When the grants end, later than the invitation itself, or `null` for no end.
- `lifetime`: How long the invitation stays open, within [`TenancyInvitationOptions.MinLifetime`](#tenancyinvitationoptionstinvitationid) and [`TenancyInvitationOptions.MaxLifetime`](#tenancyinvitationoptionstinvitationid), or `null` for [`TenancyInvitationOptions.DefaultLifetime`](#tenancyinvitationoptionstinvitationid).
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `kind`: The kind of the seat it makes, one of the catalogue's kinds inside the organization; `null` for [`TenancyCatalogue.DefaultSeatKind`](catalogue.md#tenancycatalogue). A kind outside the organization is invited with [`IssueOutsideAsync`](#issueoutsideasyncstring-string-tunitid-timespan-cancellationtoken-tinvitationid-actiontinvitation-tseatid-actiontseat-1).
- `configure`: Sets the fields the application added to its invitation class, such as the name the person is invited under, on the new invitation before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is issued.
- `seat`: The invited seat's id, for imports and seeding; a new one otherwise.
- `configureSeat`: Sets the fields the application added to its seat class, such as the name the person is shown by until they accept, on the invited seat before it is handed to the repositories. When it throws, nothing is issued.
- `roles`: The roles the seat is granted there, at least one, each active.

**Returns**: The new invitation, and its token, which is shown this once.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted` without [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) for the whole tenant or [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at the unit, `Tenancy.Seat.Kind-Unknown`, `Tenancy.Invitation.Kind-Mismatch` for a kind outside the organization or no role, `Tenancy.Invitation.Lifetime-Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Role.NotFound`, `Tenancy.Grant.ExceedsOwn` for a role that manages access the caller could not give there for that long, while containment is on ([`ApplicationCatalogue.ContainAccessManagingPermissions`](catalogue.md#containaccessmanagingpermissions)), `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotActive`, `Tenancy.Invitation.Address-Invalid`, `Tenancy.Invitation.Grant-EndsFirst`.

**Example**

Tove is invited as Surveyor at North Coast. The invitation stays open for a week:

```csharp
var issued = await invitations.IssueAsync("tove@example.com", northCoast, surveyor, grantUntil: null, lifetime: TimeSpan.FromDays(7), cancellationToken);
```

#### `CancelAsync(TInvitationId, CancellationToken)`

```csharp
Task<Result<TInvitation>> CancelAsync(TInvitationId invitation, CancellationToken cancellationToken)
```

Cancels an open invitation, so its token no longer works, and deactivates its invited seat. A seat needs [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) at the invitation's unit, whoever issued it. An invitation from outside the organization a seat also cancels with [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions) at its unit, the permission it is issued with. An invitation the seat may not cancel is not found, as it is not among the ones it lists.

**Parameters**

- `invitation`: The invitation.
- `cancellationToken`: Cancels the work.

**Returns**: The invitation, cancelled.

**Remarks**

The refusals of the result: `Tenancy.Invitation.NotFound`, `Tenancy.Invitation.State` for one that was accepted or cancelled already.

**Example**

```csharp
var cancelled = await invitations.CancelAsync(command.Invitation, cancellationToken);
```

#### `CancelAsync(TInvitation, CancellationToken)`

```csharp
Task<Result<TInvitation>> CancelAsync(TInvitation invitation, CancellationToken cancellationToken)
```

Cancels an open invitation, as [`CancelAsync`](#cancelasynctinvitationid-cancellationtoken-1) does with its id.

**Parameters**

- `invitation`: The invitation.
- `cancellationToken`: Cancels the work.

**Returns**: The invitation, cancelled.

**Remarks**

The refusals of the result: `Tenancy.Invitation.NotFound`, `Tenancy.Invitation.State` for one that was accepted or cancelled already.

**Example**

```csharp
var cancelled = await invitations.CancelAsync(issued.Invitation, cancellationToken);
```

#### `DeclineAsync(string, CancellationToken, Action<TInvitation>?)`

```csharp
Task<InvitationPreview> DeclineAsync(
    string token,
    CancellationToken cancellationToken,
    Action<TInvitation>? configure = null)
```

Declines the invitation `token` is for, for the person it was sent to: in one save it marks an open invitation whose time has not run out as declined, forgets its address, and deactivates its invited seat.

Any caller may decline, signed in or not: the token is the proof, as it is for accepting. The work runs as system work in the invitation's tenant for the seat that issued it, as accepting does, so the events name the system acting for that seat.

An invitation in any other state is left as it is, and the answer says its state. A second decline changes nothing and raises no event. A text that is no token is answered [`InvitationPreviewState.Unknown`](aggregates.md#invitationpreviewstate).

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `cancellationToken`: Cancels the work.
- `configure`: Changes the fields the application added to its invitation class, after the invitation is declined and before the save. It runs only when this call declines the invitation.

**Returns**: The invitation as [`PreviewAsync`](#previewasyncstring-cancellationtoken-1) reads it after the save. [`InvitationService.InvitationPreview.Declined`](#invitationserviceinvitationpreview) says whether this call declined it.

**Exceptions**

- `ConcurrencyConflictException`: Another change of the invitation was saved first.

**Example**

```csharp
var declined = await invitations.DeclineAsync(command.Token, cancellationToken);
if (declined.Declined) { /* tell declined.Issuer */ }
```

#### `ReissueAsync(TInvitationId, TimeSpan?, CancellationToken, Action<TInvitation, TInvitation>?)`

```csharp
Task<Result<IssuedInvitation>> ReissueAsync(
    TInvitationId invitation,
    TimeSpan? lifetime,
    CancellationToken cancellationToken,
    Action<TInvitation, TInvitation>? configure = null)
```

Cancels an open invitation, one whose time ran out included, and issues a new one in its place, in one save: the same address, unit, kind, roles and end of the roles, with a new token and a new invited seat. The roles are the grants that the old invited seat holds at the invitation's unit now. Use it to send an invitation again: the old token stops working, since only its digest is kept.

The caller needs what [`CancelAsync`](#cancelasynctinvitationid-cancellationtoken-1) and `IssueAsync` (or `IssueOutsideAsync` for a kind outside the organization) need, and the new invitation is checked as a new one is.

**Parameters**

- `invitation`: The open invitation.
- `lifetime`: How long the new invitation stays open, or `null` for the default.
- `cancellationToken`: Cancels the work.
- `configure`: Copies the fields the application added to its invitation class from the old invitation (first argument) to the new one (second argument), before the save.

**Returns**: The new invitation and its token, shown once.

**Remarks**

The refusals of the result: `Tenancy.Invitation.NotFound` for an invitation the caller may not cancel; `Tenancy.Invitation.State` for one that was accepted, cancelled or declined; and what `IssueAsync` refuses, such as `Tenancy.Invitation.Kind-Mismatch` when the old seat holds no role any more.

**Example**

```csharp
var issued = await invitations.ReissueAsync(command.Invitation, lifetime: null, cancellationToken,
    configure: (old, fresh) => fresh.CopyInviteeFrom(old));
```

#### `AcceptAsync(string, string?, CancellationToken, Action<TSeat>?)`

```csharp
Task<Result<AcceptedInvitation>> AcceptAsync(
    string token,
    string? verifiedAddress,
    CancellationToken cancellationToken,
    Action<TSeat>? configure = null)
```

Accepts the invitation `token` is for, as the signed-in identity that is calling: in one save it gives the invitation's invited seat that identity, which makes the seat active with the placement and grants the invitation gave it, and marks the invitation as accepted.

A person whose seat in the tenant is deactivated gets that seat back when the invitation was issued after the deactivation. The seat keeps its id and identity. `AcceptAsync` removes the old placements and grants of the seat. The seat gets the placement and grants of the invitation. `AcceptAsync` deactivates the seat that the invitation made. [`InvitationAggregate.SeatId`](aggregates.md#seatid) changes to the id of the person's seat.

The caller is the toolkit's current user, read here and never handed in: a signed-in user with a verified identity, whose token role may hold a seat, and who did not sign in anonymously. It names no tenant and needs no seat: the token says which invitation, and so which tenant. Nothing is found by an address.

From there the work is the application's own, inside that tenant alone, for the seat that issued the invitation: the events name the system acting for it.

Accepting again as the same identity answers the same seat. Two acceptances at the same moment are kept apart by the invitation's own version and by the tenant's access revision: one is saved, and the other fails as any save that came second does, and is answered what the first made of the invitation when it is sent again.

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `verifiedAddress`: The address the application knows the calling identity to have, verified by its identity provider, or `null` when the application does not hold an invitation to its address. Given, it only narrows: an invitation for another address is refused. It never finds an invitation or a person.
- `cancellationToken`: Cancels the work.
- `configure`: Sets the fields that the application added to its seat class, such as the display name. `configure` runs on the invited seat after the checks of the invitation, and before the seat becomes active. For a person who gets a deactivated seat back, `configure` runs on the deactivated seat. The fields are saved in the same transaction, and the invariants of the seat class check the fields in that save. When `configure` throws, nothing is accepted and the invitation stays open. When the same identity accepted the invitation before, `configure` does not run, and `AcceptAsync` returns the seat of that acceptance.

**Returns**: The tenant, whose slug the next request selects it by, and the seat the caller now has in it.

**Exceptions**

- `ConcurrencyConflictException`: Another change of access in the tenant, another acceptance included, was saved first.

**Remarks**

The result can hold these refusals:

- `Tenancy.Seat.Identity-Required`: the caller is not signed in with an identity that may hold a seat.
- `Tenancy.Invitation.NotFound`: no invitation has this token, or the text is not a token.
- `Tenancy.Invitation.Cancelled`: the invitation was cancelled.
- `Tenancy.Invitation.Declined`: the invitation was declined.
- `Tenancy.Invitation.Used`: another person accepted the invitation.
- `Tenancy.Invitation.Lapsed`: the end of the invitation has passed.
- `Tenancy.Invitation.Address-Mismatch`: the invitation is for another address.
- `Tenancy.Tenant.Inactive`: the tenant is not active.
- `Tenancy.Seat.Identity-HasSeat`: the person has an active or a suspended seat.
- `Tenancy.Seat.Identity-HasSeat`: the person has a deactivated seat and issued the invitation.
- `Tenancy.Seat.Identity-HasSeat`: the invitation was issued before the seat was deactivated.
- `Tenancy.Seat.Identity-HasSeat`: the deactivated seat has no value in `DeactivatedAt`.
- `Tenancy.Invitation.SeatKind-Mismatch`: the deactivated seat has another kind than the invitation.
- `Tenancy.Unit.NotFound` or `Tenancy.Unit.NotActive`: the unit of the invitation is gone or not active.
- `Tenancy.Seat.Kind-Unknown`: the catalogue no longer declares the kind.
- `Tenancy.Invitation.Kind-Mismatch`: the kind is now on the other side of the organization.

**Example**

The handler of a request marked `[SignedIn]`, which names no tenant:

```csharp
var accepted = await invitations.AcceptAsync(command.Token, verifiedAddress: null, cancellationToken, configure: seat => seat.Rename(command.DisplayName));
// accepted.Tenant.Slug selects the tenant on the next request
```

#### `AcceptAsync(string, string?, CancellationToken, Action<TSeat, TInvitation>)`

```csharp
Task<Result<AcceptedInvitation>> AcceptAsync(
    string token,
    string? verifiedAddress,
    CancellationToken cancellationToken,
    Action<TSeat, TInvitation> configure)
```

Accepts the invitation `token` is for, as [`AcceptAsync`](#acceptasyncstring-string-cancellationtoken-actiontseat-1) does, and hands `configure` the invitation as well: an application that added fields to its invitation class, such as the name the person was invited under, copies them to the seat there.

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `verifiedAddress`: The address the application knows the calling identity to have, verified by its identity provider, or `null`. Given, it only narrows: an invitation for another address is refused.
- `cancellationToken`: Cancels the work.
- `configure`: Sets the fields the application added to its seat class from the invitation, at the moment and with the effect described for the `configure` of the other overload. The invitation is still open when it runs.

**Returns**: The tenant, whose slug the next request selects it by, and the seat the caller now has in it.

**Exceptions**

- `ConcurrencyConflictException`: Another change of access in the tenant, another acceptance included, was saved first.

**Remarks**

The refusals of the result: As [`AcceptAsync`](#acceptasyncstring-string-cancellationtoken-actiontseat-1).

**Example**

```csharp
var accepted = await invitations.AcceptAsync(command.Token, address, cancellationToken, configure: (seat, invitation) => seat.Rename(invitation.DisplayName));
```

#### `ListOpenAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TInvitation>>> ListOpenAsync(CancellationToken cancellationToken)
```

The tenant's invitations that can still be accepted, the soonest to end first, the application's own class: for a seat, those into the units where it holds [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions), which may be none, the invitations from outside the organization at the units where it holds [`TenancyPermissions.ExternalsInvite`](catalogue.md#tenancypermissions), and those from outside it issued itself; for system work in the tenant, all of them. They are read for the answer, and tracked by nobody. An invitation holds no token: the repositories keep its digest apart.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The open invitations the caller manages, the soonest to end first.

**Exceptions**

- `InvalidOperationException`: The caller is system work outside any tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var open = await invitations.ListOpenAsync(cancellationToken);
```

#### `ListAsync(bool, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TInvitation>>> ListAsync(
    bool includeClosed,
    CancellationToken cancellationToken)
```

The tenant's invitations the caller manages, as [`ListOpenAsync`](#listopenasynccancellationtoken-1) chooses them, and with `includeClosed` also those whose time ran out and those that were accepted, cancelled or declined. The open ones come first, the soonest to end first; the others follow, the last to close first.

**Parameters**

- `includeClosed`: Whether to add the invitations that can no longer be accepted.
- `cancellationToken`: Cancels the read.

**Returns**: The invitations the caller manages.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var history = await invitations.ListAsync(includeClosed: true, cancellationToken);
```

#### `PreviewAsync(string, CancellationToken)`

```csharp
Task<InvitationPreview> PreviewAsync(string token, CancellationToken cancellationToken)
```

What the invitation `token` is for says to the person who holds the link, before anybody signs in: its state, the name of the tenant, the invitation and the seat that issued it. Any caller may ask, signed in or not: the token is the proof. It reads as system work in the invitation's tenant, and changes nothing.

**Parameters**

- `token`: The token, as `IssueAsync` returned it.
- `cancellationToken`: Cancels the read.

**Returns**: The preview. A text that is no token, or the token of no invitation, is answered [`InvitationPreviewState.Unknown`](aggregates.md#invitationpreviewstate) with nothing else, and never refused.

**Example**

```csharp
var preview = await invitations.PreviewAsync(query.Token, cancellationToken);
// preview.State, preview.TenantName, preview.Invitation?.Address
```

### `IInvitationTokenProtector`

```csharp
public interface IInvitationTokenProtector
```

Encrypts the token of a new invitation for [`InvitationIssued.ProtectedToken`](aggregates.md#invitationissuedttenantid-tinvitationid-tunitid-troleid-tseatid). The invitation store keeps only the digest of the token. A handler of the event, such as the one that mails the link, reads the token back with [`Unprotect`](#unprotectstring). Without a registered protector the event has no token. `AddInvitationTokenProtection()` of `DTS.Tenancy.AspNetCore` registers one on ASP.NET Core Data Protection.

| Member | Summary |
|---|---|
| [`Protect(string)`](#protectstring) | Encrypts `token`. |
| [`Unprotect(string)`](#unprotectstring) | Decrypts what [`Protect`](#protectstring) returned. |

#### `Protect(string)`

```csharp
string Protect(string token)
```

Encrypts `token`.

**Parameters**

- `token`: The token that `IssueAsync` returns.

**Returns**: The ciphertext, as text.

#### `Unprotect(string)`

```csharp
string Unprotect(string protectedToken)
```

Decrypts what [`Protect`](#protectstring) returned.

**Parameters**

- `protectedToken`: The ciphertext from the event.

**Returns**: The token.

**Exceptions**

- `CryptographicException`: The ciphertext is not valid for this key ring.

### `InvitationService.AcceptedInvitation`

```csharp
public sealed record AcceptedInvitation
```

What accepting an invitation gives the person who accepted.

| Member | Summary |
|---|---|
| [`AcceptedInvitation(TTenant, TSeat)`](#acceptedinvitationttenant-tseat) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenant Tenant { get; init; }` | The tenant they now have a seat in, whose slug the next request selects it by. |
| `TSeat Seat { get; init; }` | Their seat, the application's own class. |

#### `AcceptedInvitation(TTenant, TSeat)`

```csharp
public AcceptedInvitation(TTenant Tenant, TSeat Seat)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenant`: The tenant they now have a seat in, whose slug the next request selects it by.
- `Seat`: Their seat, the application's own class.

### `InvitationService.InvitationPreview`

```csharp
public sealed record InvitationPreview
```

What [`InvitationService.PreviewAsync`](#previewasyncstring-cancellationtoken) and [`InvitationService.DeclineAsync`](#declineasyncstring-cancellationtoken-actiontinvitation) answer about a token.

| Member | Summary |
|---|---|
| [`InvitationPreview(InvitationPreviewState, string?, TInvitation?, TSeat?, bool)`](#invitationpreviewinvitationpreviewstate-string-tinvitation-tseat-bool) | The primary constructor. The summary of the type describes what the constructor makes. |
| `InvitationPreviewState State { get; init; }` | The state, with [`InvitationPreviewState.Lapsed`](aggregates.md#invitationpreviewstate) for an open invitation whose time ran out. |
| `string? TenantName { get; init; }` | The name of the tenant, its organization's name; `null` for an unknown token. |
| `TInvitation? Invitation { get; init; }` | The invitation, the application's own class, or `null` for an unknown token. Its address is `null` once it was accepted, cancelled or declined. The GraphQL type leaves the invitation out. |
| `TSeat? Issuer { get; init; }` | The seat that issued it, or `null` when system work issued it with no seat acting. The GraphQL type leaves the seat out. |
| `bool Declined { get; init; }` | Whether the call that answered declined the invitation. Always false for a preview. |
| `static InvitationPreview None { get; }` | The answer for a text that is no token of an invitation. |

#### `InvitationPreview(InvitationPreviewState, string?, TInvitation?, TSeat?, bool)`

```csharp
public InvitationPreview(
    InvitationPreviewState State,
    string? TenantName,
    TInvitation? Invitation,
    TSeat? Issuer,
    bool Declined)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `State`: The state, with [`InvitationPreviewState.Lapsed`](aggregates.md#invitationpreviewstate) for an open invitation whose time ran out.
- `TenantName`: The name of the tenant, its organization's name; `null` for an unknown token.
- `Invitation`: The invitation, the application's own class, or `null` for an unknown token. Its address is `null` once it was accepted, cancelled or declined. The GraphQL type leaves the invitation out.
- `Issuer`: The seat that issued it, or `null` when system work issued it with no seat acting. The GraphQL type leaves the seat out.
- `Declined`: Whether the call that answered declined the invitation. Always false for a preview.

### `InvitationService.IssuedInvitation`

```csharp
public sealed record IssuedInvitation
```

An invitation as `IssueAsync` returns it: the one time its token is shown.

| Member | Summary |
|---|---|
| [`IssuedInvitation(TInvitation, string)`](#issuedinvitationtinvitation-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TInvitation Invitation { get; init; }` | The new invitation, the application's own class: its id, its address, and when it ends. |
| `string Token { get; init; }` | The token whoever accepts needs. Send it to the person, in the fragment of a link or in a message's text, and keep it nowhere. |
| [`ToString()`](#tostring) | Says which invitation and not its token: a record prints its members, and this one must not end up in a log. |

#### `IssuedInvitation(TInvitation, string)`

```csharp
public IssuedInvitation(TInvitation Invitation, string Token)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Invitation`: The new invitation, the application's own class: its id, its address, and when it ends.
- `Token`: The token whoever accepts needs. Send it to the person, in the fragment of a link or in a message's text, and keep it nowhere.

#### `ToString()`

```csharp
public override string ToString()
```

Says which invitation and not its token: a record prints its members, and this one must not end up in a log.

## Tenant domains

Namespace `DTS.Tenancy.Services`.

### `TenantDomainService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId>`

```csharp
public class TenantDomainService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId> : ITenantDomainService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
```

Adds a domain of a tenant with a verification token, checks the TXT record of the token in DNS, switches the sign-in through an identity provider (SSO) on or off, changes who may join through a domain, removes a domain, and returns the sign-in policy of an address. Your code takes the service as `TenantDomainService`, a class the generator writes, closed over your classes and ids, in a project that declares a domain class with [`TenantDomainAggregateAttribute<TTenantDomainId>`](aggregates.md#tenantdomainaggregateattributettenantdomainid). The container makes one `TenantDomainService` per scope.

Every method except [`LoginPolicyAsync`](#loginpolicyasyncstring-cancellationtoken) needs [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant. System work in the tenant holds it. An operator reads the domains through RLS on Postgres and changes nothing through this service, unless the application runs the service in system work.

| Member | Summary |
|---|---|
| [`TenantDomainService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>, TenancyCatalogue, TenancyDomainOptions<TTenantDomainId>, IDomainTxtLookup, TimeProvider)`](#tenantdomainserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-itenantdomainrepositoryttenantdomain-ttenantdomainid-ttenantid-tunitid-tenancycatalogue-tenancydomainoptionsttenantdomainid-idomaintxtlookup-timeprovider) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`ListAsync(CancellationToken)`](#listasynccancellationtoken-4) | The domains of the current tenant, ordered by domain name, read for the answer and tracked by nobody. |
| [`LoginPolicyAsync(string, CancellationToken)`](#loginpolicyasyncstring-cancellationtoken) | The tenant that verified the domain of `address`, with its slug and whether it enforces SSO, or `null` when no tenant verified the domain or the address has no valid domain. |
| [`AddAsync(string, CancellationToken, TTenantDomainId?, Action<TTenantDomain>?)`](#addasyncstring-cancellationtoken-ttenantdomainid-actionttenantdomain) | Adds an unverified domain to the current tenant, with a new verification token. |
| [`CheckAsync(TTenantDomainId, CancellationToken)`](#checkasyncttenantdomainid-cancellationtoken) | Looks up the TXT record of the domain's token and stores the result. |
| [`ChangeSsoAsync(TTenantDomainId, bool, CancellationToken)`](#changessoasyncttenantdomainid-bool-cancellationtoken) | Switches SSO on or off for a domain. |
| [`ChangeJoinPolicyAsync(TTenantDomainId, JoinPolicy, TUnitId?, RoleKey?, CancellationToken)`](#changejoinpolicyasyncttenantdomainid-joinpolicy-tunitid-rolekey-cancellationtoken) | Changes who may join the tenant through a verified domain, and which unit and role a person who joins gets. |
| [`RemoveAsync(TTenantDomainId, CancellationToken)`](#removeasyncttenantdomainid-cancellationtoken) | Removes a domain from the current tenant. |

#### `TenantDomainService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>, TenancyCatalogue, TenancyDomainOptions<TTenantDomainId>, IDomainTxtLookup, TimeProvider)`

```csharp
public TenantDomainService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId> domains,
    TenancyCatalogue catalogue,
    TenancyDomainOptions<TTenantDomainId> domainOptions,
    IDomainTxtLookup lookup,
    TimeProvider clock)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where the tenant is loaded and where the unit of work is saved.
- `domains`: Where domains are loaded and kept, in that unit of work.
- `catalogue`: The permissions asked for.
- `domainOptions`: The token prefix and the time between two checks.
- `lookup`: The TXT lookup.
- `clock`: What "now" is.

#### `ListAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TTenantDomain>>> ListAsync(CancellationToken cancellationToken)
```

The domains of the current tenant, ordered by domain name, read for the answer and tracked by nobody. A seat without [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant gets an empty list.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The domains of the tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var list = await domains.ListAsync(cancellationToken);
```

#### `LoginPolicyAsync(string, CancellationToken)`

```csharp
public Task<LoginPolicy<TTenantId>?> LoginPolicyAsync(
    string address,
    CancellationToken cancellationToken)
```

The tenant that verified the domain of `address`, with its slug and whether it enforces SSO, or `null` when no tenant verified the domain or the address has no valid domain. It needs no caller, so a sign-in screen asks it before anybody signs in. It reads across tenants as system work and returns only the fields of [`LoginPolicy<TTenantId>`](#loginpolicyttenantid).

**Parameters**

- `address`: An e-mail address, such as `ada@harborworks.example`.
- `cancellationToken`: Cancels the read.

**Returns**: The login policy, or `null`.

**Example**

```csharp
var policy = await domains.LoginPolicyAsync("ada@harborworks.example", cancellationToken);
// policy.IsSsoEnforced: show only the button of the identity provider.
```

#### `AddAsync(string, CancellationToken, TTenantDomainId?, Action<TTenantDomain>?)`

```csharp
public Task<Result<TTenantDomain>> AddAsync(
    string domain,
    CancellationToken cancellationToken,
    TTenantDomainId? id = null,
    Action<TTenantDomain>? configure = null)
```

Adds an unverified domain to the current tenant, with a new verification token. The person who manages the domain places the token as a TXT record in DNS, and [`ITenantDomainService.CheckAsync`](#checkasyncttenantdomainid-cancellationtoken-1) looks for it. Another tenant may hold the same unverified domain, for example a production tenant and its test tenant.

**Parameters**

- `domain`: The domain, such as `HarborWorks.example`. The service trims it and writes it lowercase.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its domain class on the new domain before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is added.

**Returns**: The new domain, with its token.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Domain.Taken` when the tenant has the domain already.

**Example**

```csharp
var added = await domains.AddAsync("harborworks.example", cancellationToken);
// Show added.VerificationToken. The person places it as a TXT record at harborworks.example.
```

#### `CheckAsync(TTenantDomainId, CancellationToken)`

```csharp
public Task<Result<TTenantDomain>> CheckAsync(
    TTenantDomainId domain,
    CancellationToken cancellationToken)
```

Looks up the TXT record of the domain's token and stores the result.

- A verified domain is returned as it is, with no lookup.
- A check within [`TenancyDomainOptions.CheckInterval`](#tenancydomainoptionsttenantdomainid) of the last one is refused.
- A record with the token gives [`DomainCheckResult.Verified`](aggregates.md#domaincheckresult), unless another tenant verified the domain, which gives [`DomainCheckResult.VerifiedElsewhere`](aggregates.md#domaincheckresult).
- No record gives [`DomainCheckResult.RecordNotFound`](aggregates.md#domaincheckresult), and no answer of any resolver [`DomainCheckResult.LookupFailed`](aggregates.md#domaincheckresult).

**Parameters**

- `domain`: The domain.
- `cancellationToken`: Cancels the work.

**Returns**: The domain, with the result of the check.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`, `Tenancy.Domain.Check-TooSoon` with `RetryAfterSeconds`, `Tenancy.Domain.VerifiedElsewhere` when another tenant verified the domain at the same moment.

**Example**

```csharp
var checkedDomain = await domains.CheckAsync(command.Domain, cancellationToken);
// checkedDomain.LastCheckResult is Verified once the record is in DNS.
```

#### `ChangeSsoAsync(TTenantDomainId, bool, CancellationToken)`

```csharp
public Task<Result<TTenantDomain>> ChangeSsoAsync(
    TTenantDomainId domain,
    bool enforced,
    CancellationToken cancellationToken)
```

Switches SSO on or off for a domain. With SSO on, every address on the domain signs in through an identity provider. The application enforces that where tokens are issued, for example in an access token hook of its identity provider that reads [`ITenantDomainService.LoginPolicyAsync`](#loginpolicyasyncstring-cancellationtoken-1) or its SQL function.

**Parameters**

- `domain`: The domain.
- `enforced`: Whether SSO is on.
- `cancellationToken`: Cancels the work.

**Returns**: The domain, changed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`, `Tenancy.Domain.NotVerified` to switch it on for an unverified domain.

**Example**

```csharp
var changed = await domains.ChangeSsoAsync(command.Domain, enforced: true, cancellationToken);
```

#### `ChangeJoinPolicyAsync(TTenantDomainId, JoinPolicy, TUnitId?, RoleKey?, CancellationToken)`

```csharp
public Task<Result<TTenantDomain>> ChangeJoinPolicyAsync(
    TTenantDomainId domain,
    JoinPolicy policy,
    TUnitId? unit,
    RoleKey? role,
    CancellationToken cancellationToken)
```

Changes who may join the tenant through a verified domain, and which unit and role a person who joins gets. A policy other than [`JoinPolicy.Closed`](aggregates.md#joinpolicy) also needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at `unit`. The caller must be able to give the role at `unit` by the rules of `SeatService.GrantAsync`. Under [`JoinPolicy.Open`](aggregates.md#joinpolicy), `JoinService.JoinAsync` gives the role and does not check a caller again. A pending request keeps the unit and the role of the policy at the moment that the person asked. Under [`JoinPolicy.Closed`](aggregates.md#joinpolicy) a pending request stays pending, and `JoinService.ApproveAsync` refuses the request with `Tenancy.Domain.Join-Closed`.

**Parameters**

- `domain`: The domain.
- `policy`: The policy.
- `unit`: The unit where a person who joins is placed. `ChangeJoinPolicyAsync` ignores the unit when `policy` is `Closed`.
- `role`: The key of the role a person who joins gets at the unit. `ChangeJoinPolicyAsync` ignores the role when `policy` is `Closed`.
- `cancellationToken`: Cancels the work.

**Returns**: The domain, changed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`, `Tenancy.Domain.NotVerified`, `Tenancy.Domain.JoinTarget-Required` without a unit or a role, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotFound`, `Tenancy.Role.NotActive`, `Tenancy.Role.NotForUnit` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience), `Tenancy.Grant.ExceedsOwn`.

**Example**

```csharp
var changed = await domains.ChangeJoinPolicyAsync(command.Domain, JoinPolicy.OnApproval, north, RoleKey.Create("observer"), cancellationToken);
```

#### `RemoveAsync(TTenantDomainId, CancellationToken)`

```csharp
public Task<Result<TTenantDomain>> RemoveAsync(
    TTenantDomainId domain,
    CancellationToken cancellationToken)
```

Removes a domain from the current tenant. The save deletes its row.

**Parameters**

- `domain`: The domain.
- `cancellationToken`: Cancels the work.

**Returns**: The removed domain, as it was.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`.

**Example**

```csharp
await domains.RemoveAsync(command.Domain, cancellationToken);
```

### `DnsOverHttpsTxtLookup`

```csharp
public sealed class DnsOverHttpsTxtLookup : IDomainTxtLookup
```

The default [`IDomainTxtLookup`](#idomaintxtlookup). It asks the JSON API of every resolver in [`TenancyDomainOptions.Resolvers`](#tenancydomainoptionsttenantdomainid) in parallel, with [`TenancyDomainOptions.ResolverTimeout`](#tenancydomainoptionsttenantdomainid) each. A record that one resolver returns counts. A second resolver lowers the chance that a cached answer from before the record was added hides the record.

It uses the named `HttpClient` [`HttpClientName`](#dnsoverhttpstxtlookup), so the host needs outbound HTTPS to the resolvers. The host configures that client with `services.AddHttpClient(DnsOverHttpsTxtLookup.HttpClientName)`.

| Member | Summary |
|---|---|
| `HttpClientName = "DTS.Tenancy.DnsOverHttps"` | The name of the `HttpClient` the lookup uses. |
| [`DnsOverHttpsTxtLookup(IHttpClientFactory, IEnumerable<Uri>, TimeSpan, ILogger<DnsOverHttpsTxtLookup>)`](#dnsoverhttpstxtlookupihttpclientfactory-ienumerableuri-timespan-iloggerdnsoverhttpstxtlookup) | Makes the lookup. |
| [`FindAsync(DomainName, string, CancellationToken)`](#findasyncdomainname-string-cancellationtoken) | Looks up the TXT records of `domain` and compares each with `value`. |

#### `DnsOverHttpsTxtLookup(IHttpClientFactory, IEnumerable<Uri>, TimeSpan, ILogger<DnsOverHttpsTxtLookup>)`

```csharp
public DnsOverHttpsTxtLookup(
    IHttpClientFactory clients,
    IEnumerable<Uri> resolvers,
    TimeSpan timeout,
    ILogger<DnsOverHttpsTxtLookup> logger)
```

Makes the lookup. `AddTenancyDomains` calls it with the options of the application.

**Parameters**

- `clients`: Makes the named `HttpClient`.
- `resolvers`: The address of the JSON API of each resolver.
- `timeout`: The time one resolver gets to answer.
- `logger`: Logs a resolver that gives no answer.

#### `FindAsync(DomainName, string, CancellationToken)`

```csharp
public Task<DomainTxtLookupResult> FindAsync(
    DomainName domain,
    string value,
    CancellationToken cancellationToken)
```

Looks up the TXT records of `domain` and compares each with `value`.

**Parameters**

- `domain`: The domain, lowercase, such as `harborworks.example`.
- `value`: The value of the record, such as `dts-verify=3f9c0e7a…`. The comparison is exact after trimming.
- `cancellationToken`: Cancels the lookup.

**Returns**: [`DomainTxtLookupResult.Found`](#domaintxtlookupresult) when a record has the value, [`DomainTxtLookupResult.LookupFailed`](#domaintxtlookupresult) when no resolver answered, and [`DomainTxtLookupResult.NotFound`](#domaintxtlookupresult) otherwise.

### `IDomainTxtLookup`

```csharp
public interface IDomainTxtLookup
```

Looks up whether a domain publishes a TXT record with a given value. [`TenantDomainService.CheckAsync`](#checkasyncttenantdomainid-cancellationtoken) calls it. `AddTenancyDomains` registers [`DnsOverHttpsTxtLookup`](#dnsoverhttpstxtlookup). A test or a development host registers its own lookup after that call, because a test cannot place a record in public DNS.

| Member | Summary |
|---|---|
| [`FindAsync(DomainName, string, CancellationToken)`](#findasyncdomainname-string-cancellationtoken-1) | Looks up the TXT records of `domain` and compares each with `value`. |

#### `FindAsync(DomainName, string, CancellationToken)`

```csharp
Task<DomainTxtLookupResult> FindAsync(
    DomainName domain,
    string value,
    CancellationToken cancellationToken)
```

Looks up the TXT records of `domain` and compares each with `value`.

**Parameters**

- `domain`: The domain, lowercase, such as `harborworks.example`.
- `value`: The value of the record, such as `dts-verify=3f9c0e7a…`. The comparison is exact after trimming.
- `cancellationToken`: Cancels the lookup.

**Returns**: [`DomainTxtLookupResult.Found`](#domaintxtlookupresult) when a record has the value, [`DomainTxtLookupResult.LookupFailed`](#domaintxtlookupresult) when no resolver answered, and [`DomainTxtLookupResult.NotFound`](#domaintxtlookupresult) otherwise.

### `ITenantDomainService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId>`

```csharp
public interface ITenantDomainService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
```

The interface of `TenantDomainService`, closed over the same classes. Your code takes it as `ITenantDomainService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `TenantDomainService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`ListAsync(CancellationToken)`](#listasynccancellationtoken-5) | The domains of the current tenant, ordered by domain name, read for the answer and tracked by nobody. |
| [`LoginPolicyAsync(string, CancellationToken)`](#loginpolicyasyncstring-cancellationtoken-1) | The tenant that verified the domain of `address`, with its slug and whether it enforces SSO, or `null` when no tenant verified the domain or the address has no valid domain. |
| [`AddAsync(string, CancellationToken, TTenantDomainId?, Action<TTenantDomain>?)`](#addasyncstring-cancellationtoken-ttenantdomainid-actionttenantdomain-1) | Adds an unverified domain to the current tenant, with a new verification token. |
| [`CheckAsync(TTenantDomainId, CancellationToken)`](#checkasyncttenantdomainid-cancellationtoken-1) | Looks up the TXT record of the domain's token and stores the result. |
| [`ChangeSsoAsync(TTenantDomainId, bool, CancellationToken)`](#changessoasyncttenantdomainid-bool-cancellationtoken-1) | Switches SSO on or off for a domain. |
| [`ChangeJoinPolicyAsync(TTenantDomainId, JoinPolicy, TUnitId?, RoleKey?, CancellationToken)`](#changejoinpolicyasyncttenantdomainid-joinpolicy-tunitid-rolekey-cancellationtoken-1) | Changes who may join the tenant through a verified domain, and which unit and role a person who joins gets. |
| [`RemoveAsync(TTenantDomainId, CancellationToken)`](#removeasyncttenantdomainid-cancellationtoken-1) | Removes a domain from the current tenant. |

#### `ListAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TTenantDomain>>> ListAsync(CancellationToken cancellationToken)
```

The domains of the current tenant, ordered by domain name, read for the answer and tracked by nobody. A seat without [`TenancyPermissions.SettingsManage`](catalogue.md#tenancypermissions) for the whole tenant gets an empty list.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The domains of the tenant.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

**Example**

```csharp
var list = await domains.ListAsync(cancellationToken);
```

#### `LoginPolicyAsync(string, CancellationToken)`

```csharp
Task<LoginPolicy<TTenantId>?> LoginPolicyAsync(string address, CancellationToken cancellationToken)
```

The tenant that verified the domain of `address`, with its slug and whether it enforces SSO, or `null` when no tenant verified the domain or the address has no valid domain. It needs no caller, so a sign-in screen asks it before anybody signs in. It reads across tenants as system work and returns only the fields of [`LoginPolicy<TTenantId>`](#loginpolicyttenantid).

**Parameters**

- `address`: An e-mail address, such as `ada@harborworks.example`.
- `cancellationToken`: Cancels the read.

**Returns**: The login policy, or `null`.

**Example**

```csharp
var policy = await domains.LoginPolicyAsync("ada@harborworks.example", cancellationToken);
// policy.IsSsoEnforced: show only the button of the identity provider.
```

#### `AddAsync(string, CancellationToken, TTenantDomainId?, Action<TTenantDomain>?)`

```csharp
Task<Result<TTenantDomain>> AddAsync(
    string domain,
    CancellationToken cancellationToken,
    TTenantDomainId? id = null,
    Action<TTenantDomain>? configure = null)
```

Adds an unverified domain to the current tenant, with a new verification token. The person who manages the domain places the token as a TXT record in DNS, and [`CheckAsync`](#checkasyncttenantdomainid-cancellationtoken-1) looks for it. Another tenant may hold the same unverified domain, for example a production tenant and its test tenant.

**Parameters**

- `domain`: The domain, such as `HarborWorks.example`. The service trims it and writes it lowercase.
- `cancellationToken`: Cancels the work.
- `id`: Its id, for imports and seeding; a new one otherwise.
- `configure`: Sets the fields the application added to its domain class on the new domain before it is handed to the repositories, so they are saved in the same transaction. When it throws, nothing is added.

**Returns**: The new domain, with its token.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.Invalid`, `Tenancy.Tenant.Inactive`, `Tenancy.Domain.Taken` when the tenant has the domain already.

**Example**

```csharp
var added = await domains.AddAsync("harborworks.example", cancellationToken);
// Show added.VerificationToken. The person places it as a TXT record at harborworks.example.
```

#### `CheckAsync(TTenantDomainId, CancellationToken)`

```csharp
Task<Result<TTenantDomain>> CheckAsync(TTenantDomainId domain, CancellationToken cancellationToken)
```

Looks up the TXT record of the domain's token and stores the result.

- A verified domain is returned as it is, with no lookup.
- A check within [`TenancyDomainOptions.CheckInterval`](#tenancydomainoptionsttenantdomainid) of the last one is refused.
- A record with the token gives [`DomainCheckResult.Verified`](aggregates.md#domaincheckresult), unless another tenant verified the domain, which gives [`DomainCheckResult.VerifiedElsewhere`](aggregates.md#domaincheckresult).
- No record gives [`DomainCheckResult.RecordNotFound`](aggregates.md#domaincheckresult), and no answer of any resolver [`DomainCheckResult.LookupFailed`](aggregates.md#domaincheckresult).

**Parameters**

- `domain`: The domain.
- `cancellationToken`: Cancels the work.

**Returns**: The domain, with the result of the check.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`, `Tenancy.Domain.Check-TooSoon` with `RetryAfterSeconds`, `Tenancy.Domain.VerifiedElsewhere` when another tenant verified the domain at the same moment.

**Example**

```csharp
var checkedDomain = await domains.CheckAsync(command.Domain, cancellationToken);
// checkedDomain.LastCheckResult is Verified once the record is in DNS.
```

#### `ChangeSsoAsync(TTenantDomainId, bool, CancellationToken)`

```csharp
Task<Result<TTenantDomain>> ChangeSsoAsync(
    TTenantDomainId domain,
    bool enforced,
    CancellationToken cancellationToken)
```

Switches SSO on or off for a domain. With SSO on, every address on the domain signs in through an identity provider. The application enforces that where tokens are issued, for example in an access token hook of its identity provider that reads [`LoginPolicyAsync`](#loginpolicyasyncstring-cancellationtoken-1) or its SQL function.

**Parameters**

- `domain`: The domain.
- `enforced`: Whether SSO is on.
- `cancellationToken`: Cancels the work.

**Returns**: The domain, changed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`, `Tenancy.Domain.NotVerified` to switch it on for an unverified domain.

**Example**

```csharp
var changed = await domains.ChangeSsoAsync(command.Domain, enforced: true, cancellationToken);
```

#### `ChangeJoinPolicyAsync(TTenantDomainId, JoinPolicy, TUnitId?, RoleKey?, CancellationToken)`

```csharp
Task<Result<TTenantDomain>> ChangeJoinPolicyAsync(
    TTenantDomainId domain,
    JoinPolicy policy,
    TUnitId? unit,
    RoleKey? role,
    CancellationToken cancellationToken)
```

Changes who may join the tenant through a verified domain, and which unit and role a person who joins gets. A policy other than [`JoinPolicy.Closed`](aggregates.md#joinpolicy) also needs [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at `unit`. The caller must be able to give the role at `unit` by the rules of `SeatService.GrantAsync`. Under [`JoinPolicy.Open`](aggregates.md#joinpolicy), `JoinService.JoinAsync` gives the role and does not check a caller again. A pending request keeps the unit and the role of the policy at the moment that the person asked. Under [`JoinPolicy.Closed`](aggregates.md#joinpolicy) a pending request stays pending, and `JoinService.ApproveAsync` refuses the request with `Tenancy.Domain.Join-Closed`.

**Parameters**

- `domain`: The domain.
- `policy`: The policy.
- `unit`: The unit where a person who joins is placed. `ChangeJoinPolicyAsync` ignores the unit when `policy` is `Closed`.
- `role`: The key of the role a person who joins gets at the unit. `ChangeJoinPolicyAsync` ignores the role when `policy` is `Closed`.
- `cancellationToken`: Cancels the work.

**Returns**: The domain, changed.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`, `Tenancy.Domain.NotVerified`, `Tenancy.Domain.JoinTarget-Required` without a unit or a role, `Tenancy.Unit.NotFound`, `Tenancy.Unit.NotActive`, `Tenancy.Role.NotFound`, `Tenancy.Role.NotActive`, `Tenancy.Role.NotForUnit` for a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience), `Tenancy.Grant.ExceedsOwn`.

**Example**

```csharp
var changed = await domains.ChangeJoinPolicyAsync(command.Domain, JoinPolicy.OnApproval, north, RoleKey.Create("observer"), cancellationToken);
```

#### `RemoveAsync(TTenantDomainId, CancellationToken)`

```csharp
Task<Result<TTenantDomain>> RemoveAsync(TTenantDomainId domain, CancellationToken cancellationToken)
```

Removes a domain from the current tenant. The save deletes its row.

**Parameters**

- `domain`: The domain.
- `cancellationToken`: Cancels the work.

**Returns**: The removed domain, as it was.

**Remarks**

The refusals of the result: `Tenancy.NotPermitted`, `Tenancy.Domain.NotFound`.

**Example**

```csharp
await domains.RemoveAsync(command.Domain, cancellationToken);
```

### `LoginPolicy<TTenantId>`

```csharp
public sealed record LoginPolicy<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The tenant that verified the domain of an address, as `TenantDomainService.LoginPolicyAsync` returns it. A sign-in screen reads it before anybody is signed in: it shows the tenant and offers only the identity provider when [`IsSsoEnforced`](#loginpolicyttenantid) is `true`.

**Type parameters**

- `TTenantId`: The id of the tenant.

| Member | Summary |
|---|---|
| [`LoginPolicy(TTenantId, TenantSlug, bool)`](#loginpolicyttenantid-tenantslug-bool) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant that verified the domain. The GraphQL type leaves the id out, because a client selects the tenant by its slug. |
| `TenantSlug TenantSlug { get; init; }` | The slug of that tenant. |
| `bool IsSsoEnforced { get; init; }` | Whether the tenant allows only a sign-in through its identity provider for the domain. |

#### `LoginPolicy(TTenantId, TenantSlug, bool)`

```csharp
public LoginPolicy(TTenantId TenantId, TenantSlug TenantSlug, bool IsSsoEnforced)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant that verified the domain. The GraphQL type leaves the id out, because a client selects the tenant by its slug.
- `TenantSlug`: The slug of that tenant.
- `IsSsoEnforced`: Whether the tenant allows only a sign-in through its identity provider for the domain.

### `DomainTxtLookupResult`

```csharp
public enum DomainTxtLookupResult
```

The result of a TXT lookup.

| Member | Summary |
|---|---|
| `Found = 0` | A TXT record of the domain has the value. |
| `NotFound = 1` | At least one resolver answered, and no TXT record has the value. |
| `LookupFailed = 2` | No resolver answered, so the lookup does not know. |

## Join requests

Namespace `DTS.Tenancy.Services`.

### `JoinService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId>`

```csharp
public class JoinService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId> : IJoinService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, ICreatableEntityId<TJoinRequestId>, IEquatable<TJoinRequestId>
```

Lists the tenants that a person may join through a verified domain, makes a join request, and approves, declines and withdraws a request. Your code takes the service as `JoinService`, a class the generator writes, closed over your classes and ids, in a project that declares a join request class with [`JoinRequestAggregateAttribute<TJoinRequestId>`](aggregates.md#joinrequestaggregateattributetjoinrequestid). The container makes one `JoinService` per scope.

The policy per domain is set with `TenantDomainService.ChangeJoinPolicyAsync`. The person who asks has no seat. The service reads the identity of the caller from `ICurrentUser`, and the application passes the verified address.

`ApproveAsync` and `DeclineAsync` first check the permissions of the seat at the unit of the request. The writes then run as system work in the tenant for that seat. Adding a seat takes a permission for the whole tenant, and a seat that invites people at one unit does not have that permission.

| Member | Summary |
|---|---|
| [`JoinService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>, IJoinRequestRepository<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>, TenancyCatalogue, TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>, ICurrentUser, TimeProvider)`](#joinserviceitenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid-itenantdomainrepositoryttenantdomain-ttenantdomainid-ttenantid-tunitid-ijoinrequestrepositorytjoinrequest-tjoinrequestid-ttenantid-tunitid-tseatid-ttenantdomainid-tenancycatalogue-tenancyoptionsttenantid-tseatid-tunitid-troleid-icurrentuser-timeprovider) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`ListJoinableAsync(string?, CancellationToken)`](#listjoinableasyncstring-cancellationtoken) | The tenants that the signed-in person may join through the domain of `verifiedAddress`. |
| [`ListMineAsync(CancellationToken)`](#listmineasynccancellationtoken) | The requests of the signed-in person in every tenant, newest first, decided and withdrawn ones included. |
| [`JoinAsync(TTenantId, string?, CancellationToken, Action<TJoinRequest>?, Action<TSeat, TJoinRequest>?, TJoinRequestId?)`](#joinasyncttenantid-string-cancellationtoken-actiontjoinrequest-actiontseat-tjoinrequest-tjoinrequestid) | Asks to join a tenant, for the signed-in person. |
| [`WithdrawAsync(TJoinRequestId, CancellationToken)`](#withdrawasynctjoinrequestid-cancellationtoken) | Takes a pending request back, for the person who made it. |
| [`ListPendingAsync(CancellationToken)`](#listpendingasynccancellationtoken) | The pending requests of the current tenant, oldest first. |
| [`ApproveAsync(TJoinRequestId, CancellationToken, Action<TSeat, TJoinRequest>?)`](#approveasynctjoinrequestid-cancellationtoken-actiontseat-tjoinrequest) | Approves a pending request. |
| [`DeclineAsync(TJoinRequestId, string?, CancellationToken, Action<TJoinRequest>?)`](#declineasynctjoinrequestid-string-cancellationtoken-actiontjoinrequest) | Declines a pending request. |

#### `JoinService(ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>, ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>, IJoinRequestRepository<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>, TenancyCatalogue, TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>, ICurrentUser, TimeProvider)`

```csharp
public JoinService(
    ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> repositories,
    ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId> domains,
    IJoinRequestRepository<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId> requests,
    TenancyCatalogue catalogue,
    TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId> options,
    ICurrentUser user,
    TimeProvider clock)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `repositories`: Where seats, roles and the rest are loaded, and where the unit of work is saved.
- `domains`: Where the policy of a domain is read.
- `requests`: Where join requests are loaded and kept, in that unit of work.
- `catalogue`: The permissions asked for, and the kind of a new seat.
- `options`: Which signed-in users may hold a seat.
- `user`: The caller, whose signed-in identity joins.
- `clock`: The clock that gives the current time.

#### `ListJoinableAsync(string?, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<JoinableTenant<TTenantId>>>> ListJoinableAsync(
    string? verifiedAddress,
    CancellationToken cancellationToken)
```

The tenants that the signed-in person may join through the domain of `verifiedAddress`. A tenant where the person has a seat is left out. One tenant at most verifies a domain, so the list has one entry at most.

**Parameters**

- `verifiedAddress`: The address of the signed-in identity, which the identity provider verified. `null` when the identity has no verified address, which gives an empty list. Tenancy cannot check the verification, so pass no address that a person typed.
- `cancellationToken`: Cancels the read.

**Returns**: The tenants, or an empty list for a caller that is no signed-in person.

**Example**

```csharp
var joinable = await joining.ListJoinableAsync(user.Email, cancellationToken);
```

#### `ListMineAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TJoinRequest>>> ListMineAsync(CancellationToken cancellationToken)
```

The requests of the signed-in person in every tenant, newest first, decided and withdrawn ones included.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The requests, or an empty list for a caller that is no signed-in person.

#### `JoinAsync(TTenantId, string?, CancellationToken, Action<TJoinRequest>?, Action<TSeat, TJoinRequest>?, TJoinRequestId?)`

```csharp
public Task<Result<TJoinRequest>> JoinAsync(
    TTenantId tenant,
    string? verifiedAddress,
    CancellationToken cancellationToken,
    Action<TJoinRequest>? configure = null,
    Action<TSeat, TJoinRequest>? configureSeat = null,
    TJoinRequestId? id = null)
```

Asks to join a tenant, for the signed-in person. `JoinAsync` acts on the [`JoinPolicy`](aggregates.md#joinpolicy) of the verified domain:

- Under [`JoinPolicy.OnApproval`](aggregates.md#joinpolicy), `JoinAsync` makes a pending request, and raises [`JoinRequested<TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TSeatId>`](aggregates.md#joinrequestedttenantid-tjoinrequestid-ttenantdomainid-tunitid-tseatid).
- Under [`JoinPolicy.Open`](aggregates.md#joinpolicy), `JoinAsync` makes an approved request with a new seat, placed at the unit and with the role of the policy, in one save.

`JoinAsync` runs as system work in the tenant, because the person has no seat there yet.

**Parameters**

- `tenant`: The tenant, from [`IJoinService.ListJoinableAsync`](#listjoinableasyncstring-cancellationtoken-1).
- `verifiedAddress`: The address of the signed-in identity, which the identity provider verified.
- `cancellationToken`: Cancels the work.
- `configure`: Sets the fields the application added to its join request class, such as the name of the person. The callback runs while the request is pending and still has the address. When the callback throws, nothing is saved.
- `configureSeat`: Sets the application's fields on the new seat, under the policy `Open` only. The callback runs after `configure`.
- `id`: The id of the request. Without an id, Tenancy makes a new id.

**Returns**: The request, pending or approved.

**Remarks**

The refusals of the result: `Tenancy.Seat.Identity-Required` for a caller that is no signed-in person, `Tenancy.JoinRequest.Address-Unverified` without an address, `Tenancy.Domain.Join-Closed` when nobody can join the tenant through the domain, `Tenancy.Seat.Identity-HasSeat`, `Tenancy.JoinRequest.AlreadyPending`.

**Example**

```csharp
var joined = await joining.JoinAsync(
    command.Tenant,
    user.Email,
    cancellationToken,
    configure: request => request.SetDisplayName(command.DisplayName),
    configureSeat: (seat, request) => seat.Rename(request.DisplayName));
```

#### `WithdrawAsync(TJoinRequestId, CancellationToken)`

```csharp
public Task<Result<TJoinRequest>> WithdrawAsync(
    TJoinRequestId request,
    CancellationToken cancellationToken)
```

Takes a pending request back, for the person who made it.

**Parameters**

- `request`: The request.
- `cancellationToken`: Cancels the work.

**Returns**: The request, withdrawn.

**Remarks**

The refusals of the result: `Tenancy.Seat.Identity-Required` for a caller that is no signed-in person, `Tenancy.JoinRequest.NotFound` for a missing request and for a request of another person, `Tenancy.JoinRequest.State` for a request that is not pending.

#### `ListPendingAsync(CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TJoinRequest>>> ListPendingAsync(CancellationToken cancellationToken)
```

The pending requests of the current tenant, oldest first. A seat gets the requests at the units where the seat holds [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions).

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The pending requests.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

#### `ApproveAsync(TJoinRequestId, CancellationToken, Action<TSeat, TJoinRequest>?)`

```csharp
public Task<Result<TJoinRequest>> ApproveAsync(
    TJoinRequestId request,
    CancellationToken cancellationToken,
    Action<TSeat, TJoinRequest>? configureSeat = null)
```

Approves a pending request. One save makes the seat of the person, places the seat at the unit of the request as its primary placement and grants the seat the role of the request there. The caller needs [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) and [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at that unit, and may give the role there by the rules of `SeatService.GrantAsync`.

**Parameters**

- `request`: The request.
- `cancellationToken`: Cancels the work.
- `configureSeat`: Sets the application's fields on the new seat from the request, which still has the address. When the callback throws, nothing is saved.

**Returns**: The request, with its seat.

**Remarks**

The refusals of the result: `Tenancy.JoinRequest.NotFound` for a missing request and for a caller without `tenancy.seats.invite` at the unit, `Tenancy.NotPermitted`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.JoinRequest.State`, `Tenancy.Domain.Join-Closed` when the tenant closed the policy or removed the domain after the person asked, `Tenancy.Seat.Identity-HasSeat`, `Tenancy.Role.NotFound`, `Tenancy.Role.NotActive`, `Tenancy.Unit.NotActive`.

**Example**

```csharp
var approved = await joining.ApproveAsync(command.JoinRequest, cancellationToken, (seat, request) => seat.Rename(request.DisplayName));
```

#### `DeclineAsync(TJoinRequestId, string?, CancellationToken, Action<TJoinRequest>?)`

```csharp
public Task<Result<TJoinRequest>> DeclineAsync(
    TJoinRequestId request,
    string? reason,
    CancellationToken cancellationToken,
    Action<TJoinRequest>? configure = null)
```

Declines a pending request. The caller needs [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) at the unit of the request. The person reads the reason in [`IJoinService.ListMineAsync`](#listmineasynccancellationtoken-1) and may ask again.

**Parameters**

- `request`: The request.
- `reason`: The reason, which the person who asked reads, or `null`.
- `cancellationToken`: Cancels the work.
- `configure`: The callback runs while the request still has the address. The application can raise an event with the address there.

**Returns**: The request, declined.

**Remarks**

The refusals of the result: `Tenancy.JoinRequest.NotFound` for a missing request and for a caller without `tenancy.seats.invite` at the unit, `Tenancy.JoinRequest.State`, `Tenancy.Name-Invalid` for a reason that is too long.

### `IJoinService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId>`

```csharp
public interface IJoinService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, ICreatableEntityId<TJoinRequestId>, IEquatable<TJoinRequestId>
```

The interface of `JoinService`, closed over the same classes. Your code takes the interface as `IJoinService`, an alias the generator writes, so a handler depends on the interface and a test can pass a fake of the interface. The registration that registers `JoinService` registers the interface to the same instance.

| Member | Summary |
|---|---|
| [`ListJoinableAsync(string?, CancellationToken)`](#listjoinableasyncstring-cancellationtoken-1) | The tenants that the signed-in person may join through the domain of `verifiedAddress`. |
| [`ListMineAsync(CancellationToken)`](#listmineasynccancellationtoken-1) | The requests of the signed-in person in every tenant, newest first, decided and withdrawn ones included. |
| [`JoinAsync(TTenantId, string?, CancellationToken, Action<TJoinRequest>?, Action<TSeat, TJoinRequest>?, TJoinRequestId?)`](#joinasyncttenantid-string-cancellationtoken-actiontjoinrequest-actiontseat-tjoinrequest-tjoinrequestid-1) | Asks to join a tenant, for the signed-in person. |
| [`WithdrawAsync(TJoinRequestId, CancellationToken)`](#withdrawasynctjoinrequestid-cancellationtoken-1) | Takes a pending request back, for the person who made it. |
| [`ListPendingAsync(CancellationToken)`](#listpendingasynccancellationtoken-1) | The pending requests of the current tenant, oldest first. |
| [`ApproveAsync(TJoinRequestId, CancellationToken, Action<TSeat, TJoinRequest>?)`](#approveasynctjoinrequestid-cancellationtoken-actiontseat-tjoinrequest-1) | Approves a pending request. |
| [`DeclineAsync(TJoinRequestId, string?, CancellationToken, Action<TJoinRequest>?)`](#declineasynctjoinrequestid-string-cancellationtoken-actiontjoinrequest-1) | Declines a pending request. |

#### `ListJoinableAsync(string?, CancellationToken)`

```csharp
Task<Result<IReadOnlyList<JoinableTenant<TTenantId>>>> ListJoinableAsync(
    string? verifiedAddress,
    CancellationToken cancellationToken)
```

The tenants that the signed-in person may join through the domain of `verifiedAddress`. A tenant where the person has a seat is left out. One tenant at most verifies a domain, so the list has one entry at most.

**Parameters**

- `verifiedAddress`: The address of the signed-in identity, which the identity provider verified. `null` when the identity has no verified address, which gives an empty list. Tenancy cannot check the verification, so pass no address that a person typed.
- `cancellationToken`: Cancels the read.

**Returns**: The tenants, or an empty list for a caller that is no signed-in person.

**Example**

```csharp
var joinable = await joining.ListJoinableAsync(user.Email, cancellationToken);
```

#### `ListMineAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TJoinRequest>>> ListMineAsync(CancellationToken cancellationToken)
```

The requests of the signed-in person in every tenant, newest first, decided and withdrawn ones included.

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The requests, or an empty list for a caller that is no signed-in person.

#### `JoinAsync(TTenantId, string?, CancellationToken, Action<TJoinRequest>?, Action<TSeat, TJoinRequest>?, TJoinRequestId?)`

```csharp
Task<Result<TJoinRequest>> JoinAsync(
    TTenantId tenant,
    string? verifiedAddress,
    CancellationToken cancellationToken,
    Action<TJoinRequest>? configure = null,
    Action<TSeat, TJoinRequest>? configureSeat = null,
    TJoinRequestId? id = null)
```

Asks to join a tenant, for the signed-in person. `JoinAsync` acts on the [`JoinPolicy`](aggregates.md#joinpolicy) of the verified domain:

- Under [`JoinPolicy.OnApproval`](aggregates.md#joinpolicy), `JoinAsync` makes a pending request, and raises [`JoinRequested<TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TSeatId>`](aggregates.md#joinrequestedttenantid-tjoinrequestid-ttenantdomainid-tunitid-tseatid).
- Under [`JoinPolicy.Open`](aggregates.md#joinpolicy), `JoinAsync` makes an approved request with a new seat, placed at the unit and with the role of the policy, in one save.

`JoinAsync` runs as system work in the tenant, because the person has no seat there yet.

**Parameters**

- `tenant`: The tenant, from [`ListJoinableAsync`](#listjoinableasyncstring-cancellationtoken-1).
- `verifiedAddress`: The address of the signed-in identity, which the identity provider verified.
- `cancellationToken`: Cancels the work.
- `configure`: Sets the fields the application added to its join request class, such as the name of the person. The callback runs while the request is pending and still has the address. When the callback throws, nothing is saved.
- `configureSeat`: Sets the application's fields on the new seat, under the policy `Open` only. The callback runs after `configure`.
- `id`: The id of the request. Without an id, Tenancy makes a new id.

**Returns**: The request, pending or approved.

**Remarks**

The refusals of the result: `Tenancy.Seat.Identity-Required` for a caller that is no signed-in person, `Tenancy.JoinRequest.Address-Unverified` without an address, `Tenancy.Domain.Join-Closed` when nobody can join the tenant through the domain, `Tenancy.Seat.Identity-HasSeat`, `Tenancy.JoinRequest.AlreadyPending`.

**Example**

```csharp
var joined = await joining.JoinAsync(
    command.Tenant,
    user.Email,
    cancellationToken,
    configure: request => request.SetDisplayName(command.DisplayName),
    configureSeat: (seat, request) => seat.Rename(request.DisplayName));
```

#### `WithdrawAsync(TJoinRequestId, CancellationToken)`

```csharp
Task<Result<TJoinRequest>> WithdrawAsync(
    TJoinRequestId request,
    CancellationToken cancellationToken)
```

Takes a pending request back, for the person who made it.

**Parameters**

- `request`: The request.
- `cancellationToken`: Cancels the work.

**Returns**: The request, withdrawn.

**Remarks**

The refusals of the result: `Tenancy.Seat.Identity-Required` for a caller that is no signed-in person, `Tenancy.JoinRequest.NotFound` for a missing request and for a request of another person, `Tenancy.JoinRequest.State` for a request that is not pending.

#### `ListPendingAsync(CancellationToken)`

```csharp
Task<Result<IReadOnlyList<TJoinRequest>>> ListPendingAsync(CancellationToken cancellationToken)
```

The pending requests of the current tenant, oldest first. A seat gets the requests at the units where the seat holds [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions).

**Parameters**

- `cancellationToken`: Cancels the read.

**Returns**: The pending requests.

**Remarks**

A caller that is neither an active seat nor system work in the tenant gets a refusal, such as `Tenancy.NotSeated` or `Tenancy.Seat.Suspended`.

#### `ApproveAsync(TJoinRequestId, CancellationToken, Action<TSeat, TJoinRequest>?)`

```csharp
Task<Result<TJoinRequest>> ApproveAsync(
    TJoinRequestId request,
    CancellationToken cancellationToken,
    Action<TSeat, TJoinRequest>? configureSeat = null)
```

Approves a pending request. One save makes the seat of the person, places the seat at the unit of the request as its primary placement and grants the seat the role of the request there. The caller needs [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) and [`TenancyPermissions.GrantsManage`](catalogue.md#tenancypermissions) at that unit, and may give the role there by the rules of `SeatService.GrantAsync`.

**Parameters**

- `request`: The request.
- `cancellationToken`: Cancels the work.
- `configureSeat`: Sets the application's fields on the new seat from the request, which still has the address. When the callback throws, nothing is saved.

**Returns**: The request, with its seat.

**Remarks**

The refusals of the result: `Tenancy.JoinRequest.NotFound` for a missing request and for a caller without `tenancy.seats.invite` at the unit, `Tenancy.NotPermitted`, `Tenancy.Grant.ExceedsOwn`, `Tenancy.JoinRequest.State`, `Tenancy.Domain.Join-Closed` when the tenant closed the policy or removed the domain after the person asked, `Tenancy.Seat.Identity-HasSeat`, `Tenancy.Role.NotFound`, `Tenancy.Role.NotActive`, `Tenancy.Unit.NotActive`.

**Example**

```csharp
var approved = await joining.ApproveAsync(command.JoinRequest, cancellationToken, (seat, request) => seat.Rename(request.DisplayName));
```

#### `DeclineAsync(TJoinRequestId, string?, CancellationToken, Action<TJoinRequest>?)`

```csharp
Task<Result<TJoinRequest>> DeclineAsync(
    TJoinRequestId request,
    string? reason,
    CancellationToken cancellationToken,
    Action<TJoinRequest>? configure = null)
```

Declines a pending request. The caller needs [`TenancyPermissions.SeatsInvite`](catalogue.md#tenancypermissions) at the unit of the request. The person reads the reason in [`ListMineAsync`](#listmineasynccancellationtoken-1) and may ask again.

**Parameters**

- `request`: The request.
- `reason`: The reason, which the person who asked reads, or `null`.
- `cancellationToken`: Cancels the work.
- `configure`: The callback runs while the request still has the address. The application can raise an event with the address there.

**Returns**: The request, declined.

**Remarks**

The refusals of the result: `Tenancy.JoinRequest.NotFound` for a missing request and for a caller without `tenancy.seats.invite` at the unit, `Tenancy.JoinRequest.State`, `Tenancy.Name-Invalid` for a reason that is too long.

### `JoinableTenant<TTenantId>`

```csharp
public sealed record JoinableTenant<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

A tenant that a person may join through the verified domain of their address, from `JoinService.ListJoinableAsync`. The person has no seat in the tenant and reads only these fields of the tenant.

**Type parameters**

- `TTenantId`: The id of the tenant.

| Member | Summary |
|---|---|
| [`JoinableTenant(TTenantId, string, TenantSlug, DomainName, JoinPolicy)`](#joinabletenantttenantid-string-tenantslug-domainname-joinpolicy) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId TenantId { get; init; }` | The tenant, which `JoinService.JoinAsync` takes. |
| `string Name { get; init; }` | What the tenant is called. |
| `TenantSlug Slug { get; init; }` | The slug of the tenant. |
| `DomainName Domain { get; init; }` | The verified domain, such as `harborworks.example`. |
| `JoinPolicy Policy { get; init; }` | [`JoinPolicy.Open`](aggregates.md#joinpolicy) when `JoinService.JoinAsync` gives a seat at once, [`JoinPolicy.OnApproval`](aggregates.md#joinpolicy) when a seat approves the request first. |

#### `JoinableTenant(TTenantId, string, TenantSlug, DomainName, JoinPolicy)`

```csharp
public JoinableTenant(
    TTenantId TenantId,
    string Name,
    TenantSlug Slug,
    DomainName Domain,
    JoinPolicy Policy)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `TenantId`: The tenant, which `JoinService.JoinAsync` takes.
- `Name`: What the tenant is called.
- `Slug`: The slug of the tenant.
- `Domain`: The verified domain, such as `harborworks.example`.
- `Policy`: [`JoinPolicy.Open`](aggregates.md#joinpolicy) when `JoinService.JoinAsync` gives a seat at once, [`JoinPolicy.OnApproval`](aggregates.md#joinpolicy) when a seat approves the request first.

## The client for another module

Namespace `DTS.Tenancy.Client`.

### `ITenancyClient<TSeatId, TUnitId, TRoleId>`

```csharp
public interface ITenancyClient<TSeatId, TUnitId, TRoleId> : ITenancyRoleClient<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Reads the shape, the roles, the permissions and the units of the current tenant for a module that does not own them. The module keeps no copy and maps no table of Tenancy. Your code takes the interface as `TenancyClient`, an alias that the generator writes, closed over your ids:

```csharp
public sealed class OpenWorkshopHandler(IWorkshopRepository workshops, TenancyClient tenancy)
{
    // ...
    if (!await tenancy.IsActiveUnitAsync(command.Unit, cancellationToken))
    {
        return new UnitNotActive();
    }
}
```

The client writes nothing. A module changes a role or a unit with a command of the module that owns Tenancy.

`AddTenancy` registers an implementation that reads the database of Tenancy, over a context of its own for each call. Calls can therefore run at the same time in one scope. A module that runs in a process without Tenancy registers another implementation, for example one that calls a service with gRPC, and its handlers stay the same.

Each method reads as the current caller, with the row access rules of that caller. System work in a tenant reads that tenant. A caller who is nobody reads nothing. [`TenantAsync`](#tenantasynccancellationtoken) throws the refusal of a caller who is nobody, such as `Tenancy.NotSeated`. Every method except [`TenantOrNullAsync`](#tenantornullasynccancellationtoken) throws an `InvalidOperationException` for system work outside every tenant.

Every method returns a finished list or record. A call is no part of a transaction of the module. Another caller can archive a role or a unit right after the call.

To filter a list of a module in the database of Tenancy, compose `db.Tenancy().UnitsWhereIHold(...)` into the query of the module. The database then filters in one statement. A module in another database uses [`ListUnitsWhereIHoldAsync`](#listunitswhereiholdasyncstring-cancellationtoken). A role or a unit comes back without its name. The services of Tenancy return the names.

**Type parameters**

- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| [`TenantAsync(CancellationToken)`](#tenantasynccancellationtoken) | The shape and the status of the tenant that the current work acts in. |
| [`TenantOrNullAsync(CancellationToken)`](#tenantornullasynccancellationtoken) | The shape and the status of the tenant that the current work acts in, or `null` for a caller who is nobody and for system work outside every tenant. |
| [`FindUnitAsync(TUnitId, CancellationToken)`](#findunitasynctunitid-cancellationtoken) | The unit `unit`, archived or not, or `null` when the current tenant has no such unit. |
| [`IsActiveUnitAsync(TUnitId, CancellationToken)`](#isactiveunitasynctunitid-cancellationtoken) | Whether `unit` is an active unit of the current tenant. |
| [`ListActiveUnitsAsync(CancellationToken)`](#listactiveunitsasynccancellationtoken) | The active units of the current tenant, in the order of their ids. |
| [`HoldsAtAsync(string, TUnitId, CancellationToken)`](#holdsatasyncstring-tunitid-cancellationtoken) | Whether the caller holds `permission` now at `unit` or at a unit above it. |
| [`ListUnitsWhereIHoldAsync(string, CancellationToken)`](#listunitswhereiholdasyncstring-cancellationtoken) | The ids of every unit where the caller holds `permission` now: the units of the caller's grants and every unit below them. |
| [`HoldsAtTenantAsync(string, CancellationToken)`](#holdsattenantasyncstring-cancellationtoken) | Whether the caller holds `permission` now for the whole tenant. |
| [`ListGrantsWithPermissionAtAsync(string, TUnitId, CancellationToken)`](#listgrantswithpermissionatasyncstring-tunitid-cancellationtoken) | The grants that give `permission` at `unit` now, each with its seat, unit and role. |
| [`ListGrantsReachingAsync(TUnitId, CancellationToken)`](#listgrantsreachingasynctunitid-cancellationtoken) | The grants at `unit` and at the units above it that count now. |

#### `TenantAsync(CancellationToken)`

```csharp
Task<TenancyTenant> TenantAsync(CancellationToken cancellationToken)
```

The shape and the status of the tenant that the current work acts in. A seat outside the organization also gets the record while `NarrowOutsideSeats` of the catalogue is on.

**Parameters**

- `cancellationToken`: Cancels the read.

**Exceptions**

- `ErrorException`: The caller is nobody. The error is the refusal that `CurrentTenant.Id` gives.

**Example**

A module that adds everybody to a new project of a tenant without units below the root:

```csharp
var tenant = await tenancy.TenantAsync(cancellationToken);
if (tenant.Shape == TenantShape.Flat)
{
    // add everybody to the project
}
```

#### `TenantOrNullAsync(CancellationToken)`

```csharp
Task<TenancyTenant?> TenantOrNullAsync(CancellationToken cancellationToken)
```

The shape and the status of the tenant that the current work acts in, or `null` for a caller who is nobody and for system work outside every tenant.

**Parameters**

- `cancellationToken`: Cancels the read.

#### `FindUnitAsync(TUnitId, CancellationToken)`

```csharp
Task<TenancyUnit<TUnitId>?> FindUnitAsync(TUnitId unit, CancellationToken cancellationToken)
```

The unit `unit`, archived or not, or `null` when the current tenant has no such unit.

**Parameters**

- `unit`: The id of the unit.
- `cancellationToken`: Cancels the read.

#### `IsActiveUnitAsync(TUnitId, CancellationToken)`

```csharp
Task<bool> IsActiveUnitAsync(TUnitId unit, CancellationToken cancellationToken)
```

Whether `unit` is an active unit of the current tenant. A unit of another tenant gives `false`.

**Parameters**

- `unit`: The id of the unit.
- `cancellationToken`: Cancels the read.

#### `ListActiveUnitsAsync(CancellationToken)`

```csharp
Task<IReadOnlyList<TenancyUnit<TUnitId>>> ListActiveUnitsAsync(CancellationToken cancellationToken)
```

The active units of the current tenant, in the order of their ids.

**Parameters**

- `cancellationToken`: Cancels the read.

#### `HoldsAtAsync(string, TUnitId, CancellationToken)`

```csharp
Task<bool> HoldsAtAsync(string permission, TUnitId unit, CancellationToken cancellationToken)
```

Whether the caller holds `permission` now at `unit` or at a unit above it. To protect a request, put `[AtUnit(permission)]` on its unit instead.

**Parameters**

- `permission`: A permission of the catalogue.
- `unit`: The id of the unit.
- `cancellationToken`: Cancels the read.

**Exceptions**

- `ArgumentException`: The catalogue does not know `permission`.

#### `ListUnitsWhereIHoldAsync(string, CancellationToken)`

```csharp
Task<IReadOnlyList<TUnitId>> ListUnitsWhereIHoldAsync(
    string permission,
    CancellationToken cancellationToken)
```

The ids of every unit where the caller holds `permission` now: the units of the caller's grants and every unit below them. A module in another database filters its rows on these ids.

**Parameters**

- `permission`: A permission of the catalogue.
- `cancellationToken`: Cancels the read.

**Exceptions**

- `ArgumentException`: The catalogue does not know `permission`.

#### `HoldsAtTenantAsync(string, CancellationToken)`

```csharp
Task<bool> HoldsAtTenantAsync(string permission, CancellationToken cancellationToken)
```

Whether the caller holds `permission` now for the whole tenant.

**Parameters**

- `permission`: A permission of the catalogue.
- `cancellationToken`: Cancels the read.

**Exceptions**

- `ArgumentException`: The catalogue does not know `permission`.

#### `ListGrantsWithPermissionAtAsync(string, TUnitId, CancellationToken)`

```csharp
Task<IReadOnlyList<PermissionGrant<TSeatId, TUnitId, TRoleId>>> ListGrantsWithPermissionAtAsync(
    string permission,
    TUnitId unit,
    CancellationToken cancellationToken)
```

The grants that give `permission` at `unit` now, each with its seat, unit and role. A seat reads every such grant for a permission in [`ApplicationCatalogue.HoldersShown`](catalogue.md#applicationcatalogue), and for another permission the grants that it may read, as with [`ITenancyQueries.GrantsWithPermissionAt`](queries.md#grantswithpermissionatstring-tunitid).

**Parameters**

- `permission`: A permission of the catalogue.
- `unit`: The id of the unit.
- `cancellationToken`: Cancels the read.

**Exceptions**

- `ArgumentException`: The catalogue does not know `permission`.

#### `ListGrantsReachingAsync(TUnitId, CancellationToken)`

```csharp
Task<IReadOnlyList<TenancyGrant<TSeatId, TUnitId, TRoleId>>> ListGrantsReachingAsync(
    TUnitId unit,
    CancellationToken cancellationToken)
```

The grants at `unit` and at the units above it that count now. The list has only grants of an active seat with an active role. System work in the tenant reads all the grants. A seat reads its own grants, and the grants at the units where the seat holds `tenancy.grants.manage`, `tenancy.seats.manage` or `tenancy.units.manage`. A seat that holds `tenancy.roles.manage` for the whole tenant reads all the grants. A seat outside the organization reads no grant while `NarrowOutsideSeats` of the catalogue is on.

**Parameters**

- `unit`: The id of the unit.
- `cancellationToken`: Cancels the read.

**Example**

The people with a role at the unit of a new project, without an end:

```csharp
var grants = await tenancy.ListGrantsReachingAsync(project.Unit, cancellationToken);
var people = grants.Where(grant => grant.EndsAt is null).Select(grant => grant.SeatId).Distinct();
```

### `ITenancyRoleClient<TRoleId>`

```csharp
public interface ITenancyRoleClient<TRoleId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

The part of [`ITenancyClient<TSeatId, TUnitId, TRoleId>`](#itenancyclienttseatid-tunitid-troleid) that reads the roles of the current tenant. A package that needs only the role id takes this interface. `AddTenancy` registers it.

**Type parameters**

- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| [`FindRoleAsync(TRoleId, CancellationToken)`](#findroleasynctroleid-cancellationtoken) | The role `role`, archived or not, or `null` when the current tenant has no such role. |
| [`FindRoleToAdmitAsync(TRoleId, CancellationToken)`](#findroletoadmitasynctroleid-cancellationtoken) | The active role `role` of the current tenant, also when the caller may not list the roles, or `null` for an archived role and an unknown id. |
| [`RolesByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#rolesbyidasyncireadonlycollectiontroleid-cancellationtoken) | The roles of `roles` that the current tenant has, archived ones included, by their id. |
| [`ListActiveRolesAsync(CancellationToken)`](#listactiverolesasynccancellationtoken) | The active roles of the current tenant, in the order of their ids. |
| [`FindStarterRoleAsync(string, CancellationToken)`](#findstarterroleasyncstring-cancellationtoken) | The active role that the current tenant has as its copy of the starter role `starterRole`, or `null` when the tenant has no such role or archived it. |

#### `FindRoleAsync(TRoleId, CancellationToken)`

```csharp
Task<TenancyRole<TRoleId>?> FindRoleAsync(TRoleId role, CancellationToken cancellationToken)
```

The role `role`, archived or not, or `null` when the current tenant has no such role.

**Parameters**

- `role`: The id of the role.
- `cancellationToken`: Cancels the read.

#### `FindRoleToAdmitAsync(TRoleId, CancellationToken)`

```csharp
Task<TenancyRole<TRoleId>?> FindRoleToAdmitAsync(TRoleId role, CancellationToken cancellationToken)
```

The active role `role` of the current tenant, also when the caller may not list the roles, or `null` for an archived role and an unknown id. Call this method for a role that the caller gives to a member. [`FindRoleAsync`](#findroleasynctroleid-cancellationtoken) returns no role to a seat outside the organization while `ApplicationCatalogue.NarrowOutsideSeats` is on.

**Parameters**

- `role`: The id of the role.
- `cancellationToken`: Cancels the read.

#### `RolesByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
Task<IReadOnlyDictionary<TRoleId, TenancyRole<TRoleId>>> RolesByIdAsync(
    IReadOnlyCollection<TRoleId> roles,
    CancellationToken cancellationToken)
```

The roles of `roles` that the current tenant has, archived ones included, by their id. Use it in a DataLoader.

**Parameters**

- `roles`: The ids of the roles. The result leaves out an id that is no role of the tenant.
- `cancellationToken`: Cancels the read.

#### `ListActiveRolesAsync(CancellationToken)`

```csharp
Task<IReadOnlyList<TenancyRole<TRoleId>>> ListActiveRolesAsync(CancellationToken cancellationToken)
```

The active roles of the current tenant, in the order of their ids.

**Parameters**

- `cancellationToken`: Cancels the read.

#### `FindStarterRoleAsync(string, CancellationToken)`

```csharp
Task<TenancyRole<TRoleId>?> FindStarterRoleAsync(
    string starterRole,
    CancellationToken cancellationToken)
```

The active role that the current tenant has as its copy of the starter role `starterRole`, or `null` when the tenant has no such role or archived it. Each tenant has its copy with an id of its own, and can rename the copy.

**Parameters**

- `starterRole`: The key of the starter role, such as `"workshop-lead"`.
- `cancellationToken`: Cancels the read.

### `TenancyGrant<TSeatId, TUnitId, TRoleId>`

```csharp
public sealed record TenancyGrant<TSeatId, TUnitId, TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A grant of a role to a seat at a unit, as [`ITenancyClient<TSeatId, TUnitId, TRoleId>`](#itenancyclienttseatid-tunitid-troleid) returns it. The record has no name of the seat, the unit or the role.

**Type parameters**

- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| [`TenancyGrant(TSeatId, TUnitId, TRoleId, DateTimeOffset, DateTimeOffset?)`](#tenancygranttseatid-tunitid-troleid-datetimeoffset-datetimeoffset) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TSeatId SeatId { get; init; }` | The seat that has the grant. |
| `TUnitId UnitId { get; init; }` | The unit of the grant. The role also counts at every unit below it. |
| `TRoleId RoleId { get; init; }` | The role of the grant. |
| `DateTimeOffset StartsAt { get; init; }` | The first moment the grant counts. |
| `DateTimeOffset? EndsAt { get; init; }` | The first moment the grant no longer counts, or `null` for a grant without an end. |

#### `TenancyGrant(TSeatId, TUnitId, TRoleId, DateTimeOffset, DateTimeOffset?)`

```csharp
public TenancyGrant(
    TSeatId SeatId,
    TUnitId UnitId,
    TRoleId RoleId,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `SeatId`: The seat that has the grant.
- `UnitId`: The unit of the grant. The role also counts at every unit below it.
- `RoleId`: The role of the grant.
- `StartsAt`: The first moment the grant counts.
- `EndsAt`: The first moment the grant no longer counts, or `null` for a grant without an end.

### `TenancyRole<TRoleId>`

```csharp
public sealed record TenancyRole<TRoleId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

A role of the current tenant, as [`ITenancyRoleClient<TRoleId>`](#itenancyroleclienttroleid) returns it. The record has no name of the role.

**Type parameters**

- `TRoleId`: The application's role id.

| Member | Summary |
|---|---|
| [`TenancyRole(TRoleId, RoleAudience, Guid?, string?, RoleStatus, IReadOnlyList<string>, IReadOnlyList<string>?)`](#tenancyroletroleid-roleaudience-guid-string-rolestatus-ireadonlyliststring-ireadonlyliststring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TRoleId Id { get; init; }` | The id of the role. |
| `RoleAudience Audience { get; init; }` | What the role is meant for: a unit, or one resource such as a workshop. |
| `Guid? ResourceId { get; init; }` | The id of the one resource that the role is for, or `null` for a role that a member of every resource can hold. |
| `string? FromStarterRole { get; init; }` | The key of the starter role that the role was copied from, or `null`. A tenant can rename its copy, and the key stays. |
| `RoleStatus Status { get; init; }` | Whether the role is in use. |
| `IReadOnlyList<string> Permissions { get; init; }` | The permissions that the role grants. |
| `IReadOnlyList<string>? Kinds { get; init; }` | The kinds of seat outside the organization that the role is for. `null` with [`RoleAudience.Outside`](aggregates.md#roleaudience) means every kind outside the organization. |

#### `TenancyRole(TRoleId, RoleAudience, Guid?, string?, RoleStatus, IReadOnlyList<string>, IReadOnlyList<string>?)`

```csharp
public TenancyRole(
    TRoleId Id,
    RoleAudience Audience,
    Guid? ResourceId,
    string? FromStarterRole,
    RoleStatus Status,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string>? Kinds = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Id`: The id of the role.
- `Audience`: What the role is meant for: a unit, or one resource such as a workshop.
- `ResourceId`: The id of the one resource that the role is for, or `null` for a role that a member of every resource can hold.
- `FromStarterRole`: The key of the starter role that the role was copied from, or `null`. A tenant can rename its copy, and the key stays.
- `Status`: Whether the role is in use.
- `Permissions`: The permissions that the role grants.
- `Kinds`: The kinds of seat outside the organization that the role is for. `null` with [`RoleAudience.Outside`](aggregates.md#roleaudience) means every kind outside the organization.

### `TenancyTenant`

```csharp
public sealed record TenancyTenant
```

The current tenant, as [`ITenancyClient<TSeatId, TUnitId, TRoleId>`](#itenancyclienttseatid-tunitid-troleid) returns it. The record has no name and no slug of the tenant.

| Member | Summary |
|---|---|
| [`TenancyTenant(TenantShape, TenantStatus)`](#tenancytenanttenantshape-tenantstatus) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TenantShape Shape { get; init; }` | Whether the organization of the tenant is only its root or a tree of units. |
| `TenantStatus Status { get; init; }` | The status of the tenant: `Provisioning`, `Active`, `Suspended` or `Closed`. |

#### `TenancyTenant(TenantShape, TenantStatus)`

```csharp
public TenancyTenant(TenantShape Shape, TenantStatus Status)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Shape`: Whether the organization of the tenant is only its root or a tree of units.
- `Status`: The status of the tenant: `Provisioning`, `Active`, `Suspended` or `Closed`.

### `TenancyUnit<TUnitId>`

```csharp
public sealed record TenancyUnit<TUnitId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

A unit of the current tenant, as [`ITenancyClient<TSeatId, TUnitId, TRoleId>`](#itenancyclienttseatid-tunitid-troleid) returns it. The record has no name of the unit.

**Type parameters**

- `TUnitId`: The application's unit id.

| Member | Summary |
|---|---|
| [`TenancyUnit(TUnitId, TUnitId?, UnitStatus)`](#tenancyunittunitid-tunitid-unitstatus) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TUnitId Id { get; init; }` | The id of the unit. |
| `TUnitId? ParentId { get; init; }` | The unit above it, or `null` for the root. |
| `UnitStatus Status { get; init; }` | Whether the unit is in use. |

#### `TenancyUnit(TUnitId, TUnitId?, UnitStatus)`

```csharp
public TenancyUnit(TUnitId Id, TUnitId? ParentId, UnitStatus Status)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Id`: The id of the unit.
- `ParentId`: The unit above it, or `null` for the root.
- `Status`: Whether the unit is in use.

## Repositories

Where the services load and save: a repository per aggregate, `ITenancyRepositories` with all four and the reads, and `ITenancyUnitOfWork`, whose `SaveAsync` writes what the command changed. A storage package implements these interfaces and registers them. `DTS.Tenancy.EntityFramework` registers them in `AddTenancy`, `AddTenancyInvitations`, `AddTenancyDomains` and `AddTenancyJoinRequests`. Your code takes the services. A command of yours that changes a field of your own on one of the aggregates takes a repository by the name that the generator writes, such as `SeatRepository` or `TenancyRepositories`. The generator writes `InvitationRepository` for an invitation class, `TenantDomainRepository` for a tenant domain class and `JoinRequestRepository` for a join request class. Each name is an alias closed over your classes.

Namespace `DTS.Tenancy.Services`.

### `ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> : ITenancyUnitOfWork<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The repositories of Tenancy together, with the reads of the access questions and the unit of work: what the services and their gate load and save through, one per command. The storage package implements it, closed over the application's classes and ids, and registers it and each repository with `AddTenancy`.

Every lookup keeps to the current caller's tenant, as the storage's tenant filter does: a seat or a role of another tenant is not found. Two lookups go across tenants: `Tenants.SlugTakenAsync`, which answers yes or no, and `Tenants.ListAsync`, which is an operator's and reads what the operator may read.

The project that declares the application's classes, and every project above it that sees them, names it `TenancyRepositories`, and each repository by its own name, such as `SeatRepository`: global aliases the toolkit's generator writes, closed over those classes. A command of the application's that changes a field of its own on one of Tenancy's aggregates loads it from its repository and saves it with `SaveAsync`.

| Member | Summary |
|---|---|
| `ITenantRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> Tenants { get; }` | The tenants. |
| `IOrganizationRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> Organizations { get; }` | The organizations and their units. |
| `ISeatRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> Seats { get; }` | The seats. |
| `IRoleRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId> Roles { get; }` | The roles. |
| `ITenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId> Reads { get; }` | The rows the access questions read, as last saved. |
| `IQueryExecutor Queries { get; }` | Runs queries over [`Reads`](#itenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid). |

### `ITenantRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface ITenantRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The repository of tenants: finds, lists and adds them. The services save through [`ITenancyUnitOfWork<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#itenancyunitofworkttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid).

| Member | Summary |
|---|---|
| [`FindAsync(TTenantId, CancellationToken)`](#findasyncttenantid-cancellationtoken) | The tenant, or `null` when it is not the current caller's. |
| [`SlugTakenAsync(string, CancellationToken)`](#slugtakenasyncstring-cancellationtoken) | Whether any tenant, the caller's or not, has the slug. |
| [`ListAsync(string?, int, CancellationToken)`](#listasyncstring-int-cancellationtoken-2) | The tenants there are, past the tenant filter, in the order of their slugs: those whose slug comes after `afterSlug`, at most `take` of them, each with its organization's name and the number of its active seats. |
| [`NameAsync(TTenantId, CancellationToken)`](#nameasyncttenantid-cancellationtoken-2) | What `tenant`, the calling seat's, is called, whatever the seat reads of its organization: on a database that keeps its own policies, where an application's restrictive rule may keep the seat out of the organization, through Tenancy's function that runs as its owner and answers the tenants of the caller's identity, as the tenant picker reads them. |
| [`OrganizationNameAsync(TTenantId, CancellationToken)`](#organizationnameasyncttenantid-cancellationtoken) | The organization name of `tenant`, past the tenant filter, as [`ListAsync`](#listasyncstring-int-cancellationtoken-2) reads the names for an operator. |
| [`Add(TTenant)`](#addttenant) | Adds a new tenant to the unit of work. |

#### `FindAsync(TTenantId, CancellationToken)`

```csharp
Task<TTenant?> FindAsync(TTenantId id, CancellationToken cancellationToken)
```

The tenant, or `null` when it is not the current caller's.

#### `SlugTakenAsync(string, CancellationToken)`

```csharp
Task<bool> SlugTakenAsync(string slug, CancellationToken cancellationToken)
```

Whether any tenant, the caller's or not, has the slug.

#### `ListAsync(string?, int, CancellationToken)`

```csharp
Task<IReadOnlyList<TenantListing>> ListAsync(
    string? afterSlug,
    int take,
    CancellationToken cancellationToken)
```

The tenants there are, past the tenant filter, in the order of their slugs: those whose slug comes after `afterSlug`, at most `take` of them, each with its organization's name and the number of its active seats. What `TenantService.ListAsync` shows an operator, and read as that operator: a storage that keeps tenants apart by itself answers what the caller may read there, which for anyone else is nothing, or their own tenant.

**Parameters**

- `afterSlug`: The slug the page comes after, or `null` for the first tenants.
- `take`: How many tenants to answer at most.
- `cancellationToken`: Cancels the read.

#### `NameAsync(TTenantId, CancellationToken)`

```csharp
Task<string?> NameAsync(TTenantId tenant, CancellationToken cancellationToken)
```

What `tenant`, the calling seat's, is called, whatever the seat reads of its organization: on a database that keeps its own policies, where an application's restrictive rule may keep the seat out of the organization, through Tenancy's function that runs as its owner and answers the tenants of the caller's identity, as the tenant picker reads them. `null` from a storage that keeps no policies of its own, where the caller reads the organization, and for a tenant without a name.

**Parameters**

- `tenant`: The tenant, which is the calling seat's.
- `cancellationToken`: Cancels the read.

#### `OrganizationNameAsync(TTenantId, CancellationToken)`

```csharp
Task<string?> OrganizationNameAsync(TTenantId tenant, CancellationToken cancellationToken)
```

The organization name of `tenant`, past the tenant filter, as [`ListAsync`](#listasyncstring-int-cancellationtoken-2) reads the names for an operator. A storage that keeps tenants apart by itself answers only what the caller may read there. `null` for a tenant that the caller cannot read or that does not exist.

**Parameters**

- `tenant`: The tenant.
- `cancellationToken`: Cancels the read.

#### `Add(TTenant)`

```csharp
void Add(TTenant tenant)
```

Adds a new tenant to the unit of work.

### `IOrganizationRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface IOrganizationRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The repository of organizations and their units.

| Member | Summary |
|---|---|
| [`FindAsync(TTenantId, CancellationToken)`](#findasyncttenantid-cancellationtoken-1) | The tenant's organization with all its units, or `null` when it is not the current caller's. |
| [`ReadAsync(TTenantId, CancellationToken)`](#readasyncttenantid-cancellationtoken) | The tenant's organization with all its units, for the services' reads to answer, or `null` when it is not the current caller's. |
| [`UnitsNamedAsync(TTenantId, IReadOnlyCollection<TUnitId>, CancellationToken)`](#unitsnamedasyncttenantid-ireadonlycollectiontunitid-cancellationtoken) | The units among `ids` that are `tenant`'s, by name and path and nothing more, whatever the calling seat reads of the organization: on a database that keeps its own policies, where an application's restrictive rule may keep the seat out of the units, through Tenancy's function that runs as its owner and answers those ids alone. |
| [`RightsAMoveChangesAsync(TTenantId, TSeatId, TUnitId, TUnitId, IReadOnlyCollection<string>, DateTimeOffset, CancellationToken)`](#rightsamovechangesasyncttenantid-tseatid-tunitid-tunitid-ireadonlycollectionstring-datetimeoffset-cancellationtoken) | Every right that has not ended at `now`, one still to start included, held at a unit at or above `parent` or `newParent`, of `seat` or of a permission in `managing`, once for each of the two it reaches. |
| [`Add(TOrganization)`](#addtorganization) | Adds a new organization to the unit of work. |

#### `FindAsync(TTenantId, CancellationToken)`

```csharp
Task<TOrganization?> FindAsync(TTenantId id, CancellationToken cancellationToken)
```

The tenant's organization with all its units, or `null` when it is not the current caller's.

#### `ReadAsync(TTenantId, CancellationToken)`

```csharp
Task<TOrganization?> ReadAsync(TTenantId id, CancellationToken cancellationToken)
```

The tenant's organization with all its units, for the services' reads to answer, or `null` when it is not the current caller's. Read as the application's own classes, with every field it added to its unit class, since the reads hand the units to the application; and read only, never for a save, as `Seats.ListAsync` reads seats: a change made to a unit is not written, by this unit of work or another.

**Parameters**

- `id`: The tenant, which is the current caller's.
- `cancellationToken`: Cancels the read.

#### `UnitsNamedAsync(TTenantId, IReadOnlyCollection<TUnitId>, CancellationToken)`

```csharp
Task<IReadOnlyList<NamedUnit<TUnitId>>?> UnitsNamedAsync(
    TTenantId tenant,
    IReadOnlyCollection<TUnitId> ids,
    CancellationToken cancellationToken)
```

The units among `ids` that are `tenant`'s, by name and path and nothing more, whatever the calling seat reads of the organization: on a database that keeps its own policies, where an application's restrictive rule may keep the seat out of the units, through Tenancy's function that runs as its owner and answers those ids alone. `null` from a storage that keeps no policies of its own, where the caller reads every unit of its tenant, so the service reads them whole.

**Parameters**

- `tenant`: The tenant, which is the calling seat's.
- `ids`: The units asked about, at least one.
- `cancellationToken`: Cancels the read.

#### `RightsAMoveChangesAsync(TTenantId, TSeatId, TUnitId, TUnitId, IReadOnlyCollection<string>, DateTimeOffset, CancellationToken)`

```csharp
Task<IReadOnlyList<MoveReach<TUnitId>>> RightsAMoveChangesAsync(
    TTenantId tenant,
    TSeatId seat,
    TUnitId parent,
    TUnitId newParent,
    IReadOnlyCollection<string> managing,
    DateTimeOffset now,
    CancellationToken cancellationToken)
```

Every right that has not ended at `now`, one still to start included, held at a unit at or above `parent` or `newParent`, of `seat` or of a permission in `managing`, once for each of the two it reaches. What the check of a move reads. Another seat's right is answered only where it reaches one of the two and not the other, which is a right the move changes: one that reaches both reaches the unit wherever it hangs, so the check never weighs it, and a seat that manages only part of the tree learns nothing of the rights above that part that stay. Like `Seats.AdministratorsAsync`, it is about every seat's rights, and the storage answers it whole. The service asks once it has found `seat` to hold `tenancy.units.manage` at both parents, so the seat's own rights for that permission are always among the rows: a storage that cannot tell so much has no answer, and fails rather than answer with less, which would read as a move that changes nothing.

**Parameters**

- `tenant`: The tenant, which is the current caller's.
- `seat`: The seat that moves the unit, whose own rights count whatever their permission.
- `parent`: The unit the moved unit hangs under.
- `newParent`: The unit it would hang under.
- `managing`: The permissions that manage access, whose rights count whoever holds them.
- `now`: The moment a right must not have ended at.
- `cancellationToken`: Cancels the read.

#### `Add(TOrganization)`

```csharp
void Add(TOrganization organization)
```

Adds a new organization to the unit of work.

### `ISeatRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface ISeatRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The repository of seats, with their placements and grants.

| Member | Summary |
|---|---|
| [`FindAsync(TSeatId, CancellationToken)`](#findasynctseatid-cancellationtoken) | The seat, or `null` when it is not in the current caller's tenant. |
| [`ListAsync(TTenantId, IReadOnlyCollection<TSeatId>?, bool, CancellationToken)`](#listasyncttenantid-ireadonlycollectiontseatid-bool-cancellationtoken) | The tenant's seats, for the services' reads to answer: all of them, or those among `only`; an id that is no seat of the tenant is simply not among the answer. |
| [`IdentityHasSeatAsync(TTenantId, Guid, CancellationToken)`](#identityhasseatasyncttenantid-guid-cancellationtoken) | Whether the identity already has a seat in the tenant. |
| [`FindByIdentityAsync(TTenantId, Guid, CancellationToken)`](#findbyidentityasyncttenantid-guid-cancellationtoken) | Returns the seat of the identity in the tenant, or `null` when the identity has no seat there. |
| [`AdministratorsAsync(TTenantId, DateTimeOffset, CancellationToken)`](#administratorsasyncttenantid-datetimeoffset-cancellationtoken) | The tenant's administrators as last saved, as (seat, role) pairs: a right at the root for `tenancy.roles.manage`, with no end, applying at `now`. |
| [`HoldersAsync(TTenantId, IReadOnlyCollection<string>, TUnitId?, DateTimeOffset, CancellationToken)`](#holdersasyncttenantid-ireadonlycollectionstring-tunitid-datetimeoffset-cancellationtoken) | The active seats that hold each of `permissions` at `unit` at `now`, as (permission, seat) pairs: a right at the unit or above it, or at the root when `unit` is `null`. |
| [`Add(TSeat)`](#addtseat) | Adds a new seat to the unit of work. |

#### `FindAsync(TSeatId, CancellationToken)`

```csharp
Task<TSeat?> FindAsync(TSeatId id, CancellationToken cancellationToken)
```

The seat, or `null` when it is not in the current caller's tenant. A storage that keeps grants to the seats that may read them, as Tenancy's policies on Postgres do, loads it with the grants the caller may read: all of its own seat's, and another seat's at the units where the caller manages grants, seats or units, or every one when it manages roles for the whole tenant. Each command acts only on grants at a unit where it asked one of those permissions first, or for the whole tenant, so they are among them.

#### `ListAsync(TTenantId, IReadOnlyCollection<TSeatId>?, bool, CancellationToken)`

```csharp
Task<IReadOnlyList<TSeat>> ListAsync(
    TTenantId tenant,
    IReadOnlyCollection<TSeatId>? only,
    bool withPlacements,
    CancellationToken cancellationToken)
```

The tenant's seats, for the services' reads to answer: all of them, or those among `only`; an id that is no seat of the tenant is simply not among the answer. Read as the application's own seats, with every field it added, since the reads hand them to the application whole; and read only, never for a save: a change made to one is not written, by this unit of work or another. A storage that keeps grants to the seats that may read them loads each seat's grants as [`FindAsync`](#findasynctseatid-cancellationtoken) does.

**Parameters**

- `tenant`: The tenant, which is the current caller's.
- `only`: The seats asked about, or `null` for every seat of the tenant.
- `withPlacements`: Whether each seat comes with its placements and their grants. `false` answers each seat with none, as a seat outside the organization reads another seat while the catalogue narrows such seats.
- `cancellationToken`: Cancels the read.

#### `IdentityHasSeatAsync(TTenantId, Guid, CancellationToken)`

```csharp
Task<bool> IdentityHasSeatAsync(
    TTenantId tenant,
    Guid identity,
    CancellationToken cancellationToken)
```

Whether the identity already has a seat in the tenant.

#### `FindByIdentityAsync(TTenantId, Guid, CancellationToken)`

```csharp
Task<TSeat?> FindByIdentityAsync(
    TTenantId tenant,
    Guid identity,
    CancellationToken cancellationToken)
```

Returns the seat of the identity in the tenant, or `null` when the identity has no seat there. The seat can have any status. The seat has its placements and grants, and the unit of work tracks the seat for a change.

#### `AdministratorsAsync(TTenantId, DateTimeOffset, CancellationToken)`

```csharp
Task<IReadOnlyList<(TSeatId Seat, TRoleId Role)>> AdministratorsAsync(
    TTenantId tenant,
    DateTimeOffset now,
    CancellationToken cancellationToken)
```

The tenant's administrators as last saved, as (seat, role) pairs: a right at the root for `tenancy.roles.manage`, with no end, applying at `now`. What the rule that a tenant keeps an administrator reads. It is about every seat's rights, which a storage may keep from a seat that reads `ITenancyRepositories.Reads`: the storage answers it from wherever it can, as far as the caller may read the grants at the root. That is whole for every command that asks: each one that could take an administrator away asks a permission at the root first, and one that acts below the root does not ask.

**Parameters**

- `tenant`: The tenant, which is the current caller's.
- `now`: The moment a right must apply at.
- `cancellationToken`: Cancels the read.

#### `HoldersAsync(TTenantId, IReadOnlyCollection<string>, TUnitId?, DateTimeOffset, CancellationToken)`

```csharp
Task<IReadOnlyList<(string Permission, TSeatId Seat)>> HoldersAsync(
    TTenantId tenant,
    IReadOnlyCollection<string> permissions,
    TUnitId? unit,
    DateTimeOffset now,
    CancellationToken cancellationToken)
```

The active seats that hold each of `permissions` at `unit` at `now`, as (permission, seat) pairs: a right at the unit or above it, or at the root when `unit` is `null`. Every seat of the tenant is answered, whatever grants the caller reads. A storage with row policies answers through its own function, which lists only the permissions of `ApplicationCatalogue.HoldersShown`. `SeatService.HoldersAsync` asks only for those.

**Parameters**

- `tenant`: The tenant, which is the current caller's.
- `permissions`: The permissions asked about, each from `ApplicationCatalogue.HoldersShown`.
- `unit`: The unit, or `null` for the root.
- `now`: The moment a right must apply at.
- `cancellationToken`: Cancels the read.

#### `Add(TSeat)`

```csharp
void Add(TSeat seat)
```

Adds a new seat to the unit of work.

### `IRoleRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface IRoleRepository<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The repository of roles.

| Member | Summary |
|---|---|
| [`FindAsync(TRoleId, CancellationToken)`](#findasynctroleid-cancellationtoken) | The role, or `null` when it is not in the current caller's tenant. |
| [`ListAsync(TTenantId, CancellationToken)`](#listasyncttenantid-cancellationtoken) | Every role of the tenant, archived ones included. |
| [`NameTakenAsync(TTenantId, string, TRoleId?, CancellationToken)`](#nametakenasyncttenantid-string-troleid-cancellationtoken) | Whether another role of the tenant than `except` has the name, ignoring case. |
| [`FindByKeyAsync(TTenantId, RoleKey, CancellationToken)`](#findbykeyasyncttenantid-rolekey-cancellationtoken) | The role of the tenant with the key, or `null`. |
| [`KeyTakenAsync(TTenantId, RoleKey, CancellationToken)`](#keytakenasyncttenantid-rolekey-cancellationtoken) | Whether a role of the tenant has the key. |
| [`HolderCountsAsync(TTenantId, IReadOnlyCollection<TRoleId>, DateTimeOffset, CancellationToken)`](#holdercountsasyncttenantid-ireadonlycollectiontroleid-datetimeoffset-cancellationtoken) | How many active seats of `tenant` hold each role in `roles` at `now`: with a grant of the role at any unit that has started and not ended, each seat once. |
| [`Add(TRole)`](#addtrole) | Adds a new role to the unit of work. |

#### `FindAsync(TRoleId, CancellationToken)`

```csharp
Task<TRole?> FindAsync(TRoleId id, CancellationToken cancellationToken)
```

The role, or `null` when it is not in the current caller's tenant.

#### `ListAsync(TTenantId, CancellationToken)`

```csharp
Task<IReadOnlyList<TRole>> ListAsync(TTenantId tenant, CancellationToken cancellationToken)
```

Every role of the tenant, archived ones included.

#### `NameTakenAsync(TTenantId, string, TRoleId?, CancellationToken)`

```csharp
Task<bool> NameTakenAsync(
    TTenantId tenant,
    string name,
    TRoleId? except,
    CancellationToken cancellationToken)
```

Whether another role of the tenant than `except` has the name, ignoring case.

#### `FindByKeyAsync(TTenantId, RoleKey, CancellationToken)`

```csharp
Task<TRole?> FindByKeyAsync(TTenantId tenant, RoleKey key, CancellationToken cancellationToken)
```

The role of the tenant with the key, or `null`.

#### `KeyTakenAsync(TTenantId, RoleKey, CancellationToken)`

```csharp
Task<bool> KeyTakenAsync(TTenantId tenant, RoleKey key, CancellationToken cancellationToken)
```

Whether a role of the tenant has the key.

#### `HolderCountsAsync(TTenantId, IReadOnlyCollection<TRoleId>, DateTimeOffset, CancellationToken)`

```csharp
Task<IReadOnlyList<(TRoleId Role, int Holders)>> HolderCountsAsync(
    TTenantId tenant,
    IReadOnlyCollection<TRoleId> roles,
    DateTimeOffset now,
    CancellationToken cancellationToken)
```

How many active seats of `tenant` hold each role in `roles` at `now`: with a grant of the role at any unit that has started and not ended, each seat once. A role nobody holds may be left out. One statement for all roles, over the grants by role.

**Parameters**

- `tenant`: The tenant.
- `roles`: The roles.
- `now`: The moment the grants apply at.
- `cancellationToken`: Cancels the read.

**Returns**: The count of each role that has a holder.

#### `Add(TRole)`

```csharp
void Add(TRole role)
```

Adds a new role to the unit of work.

### `ITenancyUnitOfWork<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`

```csharp
public interface ITenancyUnitOfWork<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

The unit of work of Tenancy: one per command. [`SaveAsync`](#saveasynccancellationtoken) writes everything the repositories added or loaded and changed, in one transaction, with the tenant's access revision when rights changed.

| Member | Summary |
|---|---|
| [`AddAccessRevision(TTenantId)`](#addaccessrevisionttenantid) | Adds a new tenant's access revision, which every later change of rights in it takes first. |
| [`SerializeAccessChangesAsync(TTenantId, CancellationToken)`](#serializeaccesschangesasyncttenantid-cancellationtoken) | Takes the tenant's access revision for this unit of work: reads it and bumps it, so the save fails when another change of rights in the tenant was saved after it was read. |
| [`FlushAsync(CancellationToken)`](#flushasynccancellationtoken) | Writes the changes so far in the transaction that [`SaveAsync`](#saveasynccancellationtoken) commits. |
| [`SaveAsync(CancellationToken)`](#saveasynccancellationtoken) | Saves the unit of work, in one transaction. |

#### `AddAccessRevision(TTenantId)`

```csharp
void AddAccessRevision(TTenantId tenant)
```

Adds a new tenant's access revision, which every later change of rights in it takes first.

#### `SerializeAccessChangesAsync(TTenantId, CancellationToken)`

```csharp
Task SerializeAccessChangesAsync(TTenantId tenant, CancellationToken cancellationToken)
```

Takes the tenant's access revision for this unit of work: reads it and bumps it, so the save fails when another change of rights in the tenant was saved after it was read.

#### `FlushAsync(CancellationToken)`

```csharp
Task FlushAsync(CancellationToken cancellationToken)
```

Writes the changes so far in the transaction that [`SaveAsync`](#saveasynccancellationtoken) commits. The caller calls [`SaveAsync`](#saveasynccancellationtoken) after `FlushAsync`. Without the call to [`SaveAsync`](#saveasynccancellationtoken), the changes are rolled back.

#### `SaveAsync(CancellationToken)`

```csharp
Task SaveAsync(CancellationToken cancellationToken)
```

Saves the unit of work, in one transaction.

### `IInvitationRepository<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>`

```csharp
public interface IInvitationRepository<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Where the invitation service loads and keeps invitations, in the unit of work of [`ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#itenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid): what is added or changed here is saved by the repositories' save, with everything else the command changed. The storage package implements it.

A token's digest is handed over with its invitation and never comes back. The repositories keep it where reading invitations does not read it, and answers one question about it: which invitation it belongs to.

Where the application declares an invitation class, the project that declares it, and every project above that sees it, names this interface `InvitationRepository`, a global alias the toolkit's generator writes, closed over the application's classes.

**Type parameters**

- `TInvitation`: The application's invitation class.
- `TInvitationId`: The application's invitation id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`FindAsync(TInvitationId, CancellationToken)`](#findasynctinvitationid-cancellationtoken) | The invitation, or `null` when it is not in the current caller's tenant. |
| [`ListOpenAsync(TTenantId, DateTimeOffset, CancellationToken)`](#listopenasyncttenantid-datetimeoffset-cancellationtoken) | The tenant's invitations that can still be accepted at `now`: open, and not run out. |
| [`ListAsync(TTenantId, CancellationToken)`](#listasyncttenantid-cancellationtoken-1) | Every invitation of the tenant, open, run out, accepted, cancelled and declined. |
| [`FindByDigestAsync(byte[], CancellationToken)`](#findbydigestasyncbyte-cancellationtoken) | Which invitation the token with this digest is for, in whatever tenant, as ids only; or `null` when there is none. |
| [`Add(TInvitation, byte[])`](#addtinvitation-byte) | Adds a new invitation to the unit of work, with the digest of its token. |

#### `FindAsync(TInvitationId, CancellationToken)`

```csharp
Task<TInvitation?> FindAsync(TInvitationId id, CancellationToken cancellationToken)
```

The invitation, or `null` when it is not in the current caller's tenant.

#### `ListOpenAsync(TTenantId, DateTimeOffset, CancellationToken)`

```csharp
Task<IReadOnlyList<TInvitation>> ListOpenAsync(
    TTenantId tenant,
    DateTimeOffset now,
    CancellationToken cancellationToken)
```

The tenant's invitations that can still be accepted at `now`: open, and not run out. For reading only: they are not part of the unit of work.

**Parameters**

- `tenant`: The tenant, which is the current caller's.
- `now`: The moment an invitation must still be open at.
- `cancellationToken`: Cancels the read.

#### `ListAsync(TTenantId, CancellationToken)`

```csharp
Task<IReadOnlyList<TInvitation>> ListAsync(TTenantId tenant, CancellationToken cancellationToken)
```

Every invitation of the tenant, open, run out, accepted, cancelled and declined. For reading only: they are not part of the unit of work.

**Parameters**

- `tenant`: The tenant, which is the current caller's.
- `cancellationToken`: Cancels the read.

#### `FindByDigestAsync(byte[], CancellationToken)`

```csharp
Task<InvitationOfToken<TInvitationId, TTenantId, TSeatId>?> FindByDigestAsync(
    byte[] digest,
    CancellationToken cancellationToken)
```

Which invitation the token with this digest is for, in whatever tenant, as ids only; or `null` when there is none. It is the one read of invitations across tenants: whoever accepts an invitation names no tenant, the token does. It runs apart from the unit of work, as nobody in particular, and answers nothing else about the invitation.

**Parameters**

- `digest`: The digest of the token somebody sent.
- `cancellationToken`: Cancels the read.

#### `Add(TInvitation, byte[])`

```csharp
void Add(TInvitation invitation, byte[] digest)
```

Adds a new invitation to the unit of work, with the digest of its token.

**Parameters**

- `invitation`: The invitation.
- `digest`: The digest of its token: `BearerTokens.DigestLength` bytes.

### `InvitationOfToken<TInvitationId, TTenantId, TSeatId>`

```csharp
public sealed record InvitationOfToken<TInvitationId, TTenantId, TSeatId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Which invitation a token is for, as the invitation store answers it across tenants: ids, and nothing else of it.

**Type parameters**

- `TInvitationId`: The application's invitation id.
- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.

| Member | Summary |
|---|---|
| [`InvitationOfToken(TTenantId, TInvitationId, TSeatId?)`](#invitationoftokenttenantid-tinvitationid-tseatid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TTenantId Tenant { get; init; }` | The tenant the invitation is into. |
| `TInvitationId Invitation { get; init; }` | The invitation. |
| `TSeatId? IssuedBy { get; init; }` | The seat that issued it, or that system work issued it for; `null` for none. |

#### `InvitationOfToken(TTenantId, TInvitationId, TSeatId?)`

```csharp
public InvitationOfToken(TTenantId Tenant, TInvitationId Invitation, TSeatId? IssuedBy)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenant`: The tenant the invitation is into.
- `Invitation`: The invitation.
- `IssuedBy`: The seat that issued it, or that system work issued it for; `null` for none.

### `ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>`

```csharp
public interface ITenantDomainRepository<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

Loads and keeps the domains of tenants, in the unit of work of [`ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#itenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid): its `SaveAsync` saves them. The storage package implements it. The two reads across tenants run as system work and return only what their names say.

**Type parameters**

- `TTenantDomain`: The application's domain class.
- `TTenantDomainId`: Its id.
- `TTenantId`: The id of the tenant.
- `TUnitId`: The id of a unit.

| Member | Summary |
|---|---|
| [`FindAsync(TTenantDomainId, CancellationToken)`](#findasyncttenantdomainid-cancellationtoken) | The domain with `id` in the current tenant, tracked, or `null`. |
| [`ListAsync(TTenantId, CancellationToken)`](#listasyncttenantid-cancellationtoken-2) | The domains of `tenant`, untracked. |
| [`VerifiedElsewhereAsync(DomainName, TTenantId, CancellationToken)`](#verifiedelsewhereasyncdomainname-ttenantid-cancellationtoken) | Whether a tenant other than `tenant` verified `domain`. |
| [`LoginPolicyAsync(DomainName, CancellationToken)`](#loginpolicyasyncdomainname-cancellationtoken) | The tenant that verified `domain`, with its slug and whether it enforces SSO for the domain, or `null` when no tenant verified it. |
| [`Add(TTenantDomain)`](#addttenantdomain) | Adds a new domain to the unit of work. |
| [`Remove(TTenantDomain)`](#removettenantdomain) | Removes a domain from the unit of work. |

#### `FindAsync(TTenantDomainId, CancellationToken)`

```csharp
Task<TTenantDomain?> FindAsync(TTenantDomainId id, CancellationToken cancellationToken)
```

The domain with `id` in the current tenant, tracked, or `null`.

#### `ListAsync(TTenantId, CancellationToken)`

```csharp
Task<IReadOnlyList<TTenantDomain>> ListAsync(TTenantId tenant, CancellationToken cancellationToken)
```

The domains of `tenant`, untracked.

#### `VerifiedElsewhereAsync(DomainName, TTenantId, CancellationToken)`

```csharp
Task<bool> VerifiedElsewhereAsync(
    DomainName domain,
    TTenantId tenant,
    CancellationToken cancellationToken)
```

Whether a tenant other than `tenant` verified `domain`.

#### `LoginPolicyAsync(DomainName, CancellationToken)`

```csharp
Task<LoginPolicy<TTenantId>?> LoginPolicyAsync(
    DomainName domain,
    CancellationToken cancellationToken)
```

The tenant that verified `domain`, with its slug and whether it enforces SSO for the domain, or `null` when no tenant verified it.

#### `Add(TTenantDomain)`

```csharp
void Add(TTenantDomain domain)
```

Adds a new domain to the unit of work.

#### `Remove(TTenantDomain)`

```csharp
void Remove(TTenantDomain domain)
```

Removes a domain from the unit of work. The save deletes its row.

### `IJoinRequestRepository<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>`

```csharp
public interface IJoinRequestRepository<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
```

Loads and keeps join requests in the unit of work of [`ITenancyRepositories<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#itenancyrepositoriesttenant-ttenantid-torganization-tunit-tunitid-tseat-tseatid-trole-troleid). `SaveAsync` saves the join requests. The storage package implements this interface.

**Type parameters**

- `TJoinRequest`: The application's join request class.
- `TJoinRequestId`: The id of a join request.
- `TTenantId`: The id of the tenant.
- `TUnitId`: The id of a unit.
- `TSeatId`: The id of a seat.
- `TTenantDomainId`: The id of a tenant domain.

| Member | Summary |
|---|---|
| [`FindAsync(TJoinRequestId, CancellationToken)`](#findasynctjoinrequestid-cancellationtoken) | The request with `id` in the current tenant, tracked, or `null`. |
| [`ReadAsync(TJoinRequestId, CancellationToken)`](#readasynctjoinrequestid-cancellationtoken) | The request with `id` in the current tenant, untracked, or `null`. |
| [`ListPendingAsync(TTenantId, IQueryable<TUnitId>?, CancellationToken)`](#listpendingasyncttenantid-iqueryabletunitid-cancellationtoken) | The pending requests of `tenant` at the units in `units`, untracked. |
| [`HasPendingAsync(TTenantId, Guid, CancellationToken)`](#haspendingasyncttenantid-guid-cancellationtoken) | Whether `identity` has a pending request in `tenant`. |
| [`ListOfIdentityAsync(Guid, CancellationToken)`](#listofidentityasyncguid-cancellationtoken) | The requests of `identity` in every tenant, untracked. |
| [`ListJoinableAsync(DomainName, Guid, CancellationToken)`](#listjoinableasyncdomainname-guid-cancellationtoken) | The active tenants that verified `domain` and whose policy for the domain is not closed, without a tenant where `identity` has a seat. |
| [`Add(TJoinRequest)`](#addtjoinrequest) | Adds a new request to the unit of work. |

#### `FindAsync(TJoinRequestId, CancellationToken)`

```csharp
Task<TJoinRequest?> FindAsync(TJoinRequestId id, CancellationToken cancellationToken)
```

The request with `id` in the current tenant, tracked, or `null`.

#### `ReadAsync(TJoinRequestId, CancellationToken)`

```csharp
Task<TJoinRequest?> ReadAsync(TJoinRequestId id, CancellationToken cancellationToken)
```

The request with `id` in the current tenant, untracked, or `null`.

#### `ListPendingAsync(TTenantId, IQueryable<TUnitId>?, CancellationToken)`

```csharp
Task<IReadOnlyList<TJoinRequest>> ListPendingAsync(
    TTenantId tenant,
    IQueryable<TUnitId>? units,
    CancellationToken cancellationToken)
```

The pending requests of `tenant` at the units in `units`, untracked. The storage package puts `units` into the statement as a subquery. `null` gives the requests at every unit, for system work.

#### `HasPendingAsync(TTenantId, Guid, CancellationToken)`

```csharp
Task<bool> HasPendingAsync(TTenantId tenant, Guid identity, CancellationToken cancellationToken)
```

Whether `identity` has a pending request in `tenant`.

#### `ListOfIdentityAsync(Guid, CancellationToken)`

```csharp
Task<IReadOnlyList<TJoinRequest>> ListOfIdentityAsync(
    Guid identity,
    CancellationToken cancellationToken)
```

The requests of `identity` in every tenant, untracked. The service passes the identity of the caller only.

#### `ListJoinableAsync(DomainName, Guid, CancellationToken)`

```csharp
Task<IReadOnlyList<JoinableTenant<TTenantId>>> ListJoinableAsync(
    DomainName domain,
    Guid identity,
    CancellationToken cancellationToken)
```

The active tenants that verified `domain` and whose policy for the domain is not closed, without a tenant where `identity` has a seat. `ListJoinableAsync` reads across tenants as system work and returns only the fields of [`JoinableTenant<TTenantId>`](#joinabletenantttenantid).

#### `Add(TJoinRequest)`

```csharp
void Add(TJoinRequest request)
```

Adds a new request to the unit of work.

## Registration

What a host registers, from all three packages: Tenancy's services and options, the access checks of a module's requests, and Postgres. The calls in a context's model that map Tenancy's tables are with Entity Framework, under [Mapping](entity-framework.md#mapping).

### `TenancyDomainOptions<TTenantDomainId>`

```csharp
public sealed class TenancyDomainOptions<TTenantDomainId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
```

Namespace `DTS.Tenancy`.

The settings of tenant domains, set in the configure callback of `AddTenancyDomains`. The type parameter is the id of the application's domain class, so two modules with a domain class each keep their own settings.

**Type parameters**

- `TTenantDomainId`: The id of the application's domain class.

| Member | Summary |
|---|---|
| `string TokenPrefix { get; set; }` | The text before the `=` of a verification token. The default is `dts-verify`, which gives tokens such as `dts-verify=3f9c0e7a…`. An application that moves domains from an older system keeps that system's prefix, so the TXT records of its customers stay valid. |
| `TimeSpan CheckInterval { get; set; }` | The time between two checks of one domain. The default is 30 seconds. |
| `IList<Uri> Resolvers { get; }` | The DNS-over-HTTPS resolvers that [`DnsOverHttpsTxtLookup`](#dnsoverhttpstxtlookup) asks, each the address of its JSON API. The default asks Cloudflare and Google. A record that one of them returns counts. |
| `TimeSpan ResolverTimeout { get; set; }` | The time one resolver gets to answer. The default is 5 seconds. |

### `TenancyInvitationOptions<TInvitationId>`

```csharp
public sealed class TenancyInvitationOptions<TInvitationId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
```

Namespace `DTS.Tenancy`.

What an application that invites people may tell Tenancy: how long an invitation stays open, which has defaults. A new invitation's id is made by the id itself, with its `Create()`, as every id of Tenancy's is.

**Type parameters**

- `TInvitationId`: The application's invitation id.

| Member | Summary |
|---|---|
| `TimeSpan DefaultLifetime { get; set; }` | How long an invitation stays open when whoever issues it does not say: seven days. |
| `TimeSpan MinLifetime { get; set; }` | The shortest an invitation may stay open: ten minutes. |
| `TimeSpan MaxLifetime { get; set; }` | The longest an invitation may stay open: thirty days. A token that is never used should not stay good for ever. |

### `TenancyOperatorsAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class TenancyOperatorsAttribute : Attribute
```

Namespace `DTS.Tenancy`.

Marks the token roles of the application's operators, the ones it adds to `TenancyOptions.OperatorTokenRoles`, so the program that exports the database's policies writes them for the same roles:

```csharp
public static class ShopOperators
{
    [TenancyOperators]
    public static IReadOnlyList<string> TokenRoles { get; } = ["operator"];
}

// Where Tenancy is registered
options.OperatorTokenRoles.UnionWith(ShopOperators.TokenRoles);
```

Tenancy on Postgres gives the database role of each a policy that reads every tenant and writes nothing, and the host's start-up check stops a host that runs with other operators than its database was written for. An application without operators marks nothing, and nothing is written for them.

The member is a static property or field of a collection of `string`, readable from the project that runs the export: in a library it is public, in public types, which that library's own build checks (DDD00070). One member is marked in all the projects it references: the export reports two, and one of another type (DDD00071).

### `TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
public sealed class TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Namespace `DTS.Tenancy`.

What the application tells Tenancy, all of it with a default: what it adds to the catalogue ([`Catalogue`](#tenancyoptionsttenantid-tseatid-tunitid-troleid)), which signed-in users may hold a seat ([`TenantSelection`](#tenancyoptionsttenantid-tseatid-tunitid-troleid)), and who its operators are ([`OperatorTokenRoles`](#operatortokenroles), empty unless it has any).

How a new id is made is no option: each id says it itself, with its `Create()`, which Tenancy calls as `TTenantId.Create()`, in code and before the save. The generator writes it for an id over a `Guid`, a time-ordered one, and an id over anything else declares its own (DDD00067 says so where it has none). A command that is given an id, an import or fixed seed data, uses that one instead.

| Member | Summary |
|---|---|
| `ApplicationCatalogue? Catalogue { get; set; }` | What the application adds to the catalogue: starter roles, permissions of its own and marks on permissions that manage access. Left unset, it adds none: the permissions are Tenancy's and what the modules contribute, and every tenant starts with the default administrators' role ([`TenancyStarterRoles.DefaultAdministrators`](catalogue.md#defaultadministrators)). |
| `TenantSelectionOptions TenantSelection { get; }` | Which signed-in users may hold a seat, by the role their token carries: those with `authenticated` unless the application lists others in [`TenantSelectionOptions.SeatedTokenRoles`](access.md#tenantselectionoptions). |
| [`OperatorTokenRoles`](#operatortokenroles) | The token roles whose users are operators of the application: staff who look across tenants, by the role their token carries (`ICurrentUser.Role`, as the host's token role map spells it). |
| [`IsOperator(CurrentUserSnapshot?)`](#isoperatorcurrentusersnapshot) | Whether `user` is one of the application's operators: a signed-in user whose token carries one of [`OperatorTokenRoles`](#operatortokenroles). |

#### `OperatorTokenRoles`

```csharp
public ISet<string> OperatorTokenRoles { get; }
```

The token roles whose users are operators of the application: staff who look across tenants, by the role their token carries (`ICurrentUser.Role`, as the host's token role map spells it). Empty by default: an application without operators has none.

```csharp
options.OperatorTokenRoles.Add("operator");
```

An operator holds no seat. Its token role is never one of [`TenantSelectionOptions.SeatedTokenRoles`](access.md#tenantselectionoptions), so tenant selection answers nobody for it whatever tenant the request names, keeping that tenant, and registration refuses a role that is on both lists. An operator reads: the tenants, through `TenantService`, and on Postgres whatever the policies of its own database role let it read. It changes nothing as itself. A command marked [`OperatorAttribute`](access.md#operatorattribute) runs as operator work, which is system work that names it.

#### `IsOperator(CurrentUserSnapshot?)`

```csharp
public bool IsOperator(CurrentUserSnapshot? user)
```

Whether `user` is one of the application's operators: a signed-in user whose token carries one of [`OperatorTokenRoles`](#operatortokenroles). The one place that says so: `TenantService.ListAsync` and the check of [`OperatorAttribute`](access.md#operatorattribute) both ask here, so they mean the same caller by it. System work is never one, whoever it is recorded as, and neither is anyone without an identity.

**Parameters**

- `user`: Who is calling, as the toolkit's current user answers: the user of the request, not the Tenancy user.

### `TenancyServiceCollectionExtensions`

```csharp
public static class TenancyServiceCollectionExtensions
```

Namespace `DTS.Tenancy`.

Registration of Tenancy's storage-agnostic parts. The storage package registers the rest, the repositories and the seat directory, and calls [`AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid) itself; an application calls the storage package's registration, and adds its modules' permissions once, from the host: `services.AddTenancyPermissionsOfModules()`, which Tenancy's generator writes from the lists the modules mark with `TenancyPermissionsAttribute`. [`AddTenancyPermissions`](#addtenancypermissionsiservicecollection-ienumerablepermission) adds a list by hand.

| Member | Summary |
|---|---|
| [`AddTenancyCore(IServiceCollection, Action<TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>>?)`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid) | Registers the catalogue, the access manager, tenant selection and the services, everything except the repositories and the seat directory. |
| [`AddTenancyInvitationsCore(IServiceCollection, Action<TenancyInvitationOptions<TInvitationId>>?)`](#addtenancyinvitationscoreiservicecollection-actiontenancyinvitationoptionstinvitationid) | Registers the invitation service, closed over the application's invitation class, for an application that invites people into a tenant: everything of invitations except their repositories, which the storage package registers; that package calls this itself. |
| [`AddTenancyDomainsCore(IServiceCollection, Action<TenancyDomainOptions<TTenantDomainId>>?)`](#addtenancydomainscoreiservicecollection-actiontenancydomainoptionsttenantdomainid) | Registers the domain service, closed over the application's domain class, for an application whose tenants verify their sign-in domains: everything of domains except their repository, which the storage package registers. |
| [`AddTenancyJoinRequestsCore(IServiceCollection)`](#addtenancyjoinrequestscoreiservicecollection) | Registers the join service, closed over the application's join request class, for an application whose tenants let people join through a verified domain. |
| [`AddTenancyOperatorAccess(IServiceCollection)`](#addtenancyoperatoraccessiservicecollection) | Registers the check of Tenancy's operator cases for the requests of `TRequests`: [`TenancyRequirement.Operator`](access.md#tenancyrequirementoperator) and [`TenancyRequirement.OperatorIn<TTenantId>`](access.md#tenancyrequirementoperatorinttenantid), which a request declares with [`OperatorAttribute`](access.md#operatorattribute). |
| [`AddTenancyAccess(IServiceCollection)`](#addtenancyaccessiservicecollection) | Adds Tenancy's access check for the requests of a module without a context. |
| [`AddTenancyPermissions(IServiceCollection, IEnumerable<Permission>)`](#addtenancypermissionsiservicecollection-ienumerablepermission) | Adds permissions to the catalogue by hand. |
| [`SyncStarterRoles(IServiceCollection)`](#syncstarterrolesiservicecollection) | Brings every tenant's roles up to the starter roles they were made from, in the background, once the host has started: after its start-up checks, when it runs them, and after every hosted service has started. |

#### `AddTenancyCore(IServiceCollection, Action<TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>>?)`

```csharp
public static IServiceCollection AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>(
    this IServiceCollection services,
    Action<TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>>? configure = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
```

Registers the catalogue, the access manager, tenant selection and the services, everything except the repositories and the seat directory.

- The catalogue is built once, from [`TenancyOptions.Catalogue`](#tenancyoptionsttenantid-tseatid-tunitid-troleid), or from none when it is not set, and every [`PermissionContribution`](catalogue.md#permissioncontribution), the first time it is asked for; resolve it at start-up to have a catalogue that does not hold together stop the application there.
- The access manager, [`TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>`](access.md#tenancyaccessmanagerttenantid-tseatid-tunitid-troleid), selection and the managers are made per scope. The storage package's `AddTenancy` registers the application's own `TenancyAccessManager`, `TenantService`, `OrganizationService`, `SeatService` and `RoleService` beside them. Selection is registered without its id types as well, [`ITenantSelection`](access.md#itenantselection), the same instance, unless a host registered its own before: that one stays.
- The toolkit's `ICurrentUser` a host registered before stays; otherwise `CurrentUser` is registered.
- What the caller's own seat is, for a request about it (`[OrOwn] SeatId Seat`, `TenancyAccess.Own(seat)`): the caller's seat in the tenant, unless a host registered its own before with `AddOwnedByCurrentUser`.
- A `TimeProvider` registered before stays; otherwise the system clock is used.
- A new id is made by the id itself, `TTenantId.Create()`, which every id of the application's classes has: the generator writes it for an id over a `Guid`, and DDD00067 asks for it on any other.

**Parameters**

- `services`: The service collection.
- `configure`: Changes the options, every one of which has a default; leave it out to keep them all.

**Exceptions**

- `InvalidOperationException`: A token role is an operator's and seated as well.

#### `AddTenancyInvitationsCore(IServiceCollection, Action<TenancyInvitationOptions<TInvitationId>>?)`

```csharp
public static IServiceCollection AddTenancyInvitationsCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId>(
    this IServiceCollection services,
    Action<TenancyInvitationOptions<TInvitationId>>? configure = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, ICreatableEntityId<TInvitationId>, IEquatable<TInvitationId>
```

Registers the invitation service, closed over the application's invitation class, for an application that invites people into a tenant: everything of invitations except their repositories, which the storage package registers; that package calls this itself. Call it after [`AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid), which registers what the services share: the catalogue, the options, the clock and who is calling.

**Parameters**

- `services`: The service collection.
- `configure`: Changes how long an invitation stays open, which has defaults; leave it out to keep them.

**Exceptions**

- `InvalidOperationException`: Tenancy itself is not registered yet; or the lifetimes are out of order.

#### `AddTenancyDomainsCore(IServiceCollection, Action<TenancyDomainOptions<TTenantDomainId>>?)`

```csharp
public static IServiceCollection AddTenancyDomainsCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId>(
    this IServiceCollection services,
    Action<TenancyDomainOptions<TTenantDomainId>>? configure = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
```

Registers the domain service, closed over the application's domain class, for an application whose tenants verify their sign-in domains: everything of domains except their repository, which the storage package registers. That package calls this itself. Call it after [`AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid). It registers [`DnsOverHttpsTxtLookup`](#dnsoverhttpstxtlookup) as the [`IDomainTxtLookup`](#idomaintxtlookup), with its named `HttpClient`, unless a lookup is registered already.

**Parameters**

- `services`: The service collection.
- `configure`: Changes the token prefix, the time between two checks or the resolvers; leave it out to keep the defaults.

**Exceptions**

- `InvalidOperationException`: Tenancy itself is not registered yet; or an option is invalid.

#### `AddTenancyJoinRequestsCore(IServiceCollection)`

```csharp
public static IServiceCollection AddTenancyJoinRequestsCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId>(this IServiceCollection services)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, ICreatableEntityId<TJoinRequestId>, IEquatable<TJoinRequestId>
```

Registers the join service, closed over the application's join request class, for an application whose tenants let people join through a verified domain. `AddTenancyJoinRequestsCore` registers everything of joining except the repository. The storage package registers the repository and calls this method. Call this method after [`AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid) and the registration of domains.

**Parameters**

- `services`: The service collection.

**Exceptions**

- `InvalidOperationException`: Tenancy itself or its domains are not registered yet.

#### `AddTenancyOperatorAccess(IServiceCollection)`

```csharp
public static IServiceCollection AddTenancyOperatorAccess<TTenantId, TSeatId, TUnitId, TRoleId, TRequests>(this IServiceCollection services)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TRequests : class, IRequireAccess
```

Registers the check of Tenancy's operator cases for the requests of `TRequests`: [`TenancyRequirement.Operator`](access.md#tenancyrequirementoperator) and [`TenancyRequirement.OperatorIn<TTenantId>`](access.md#tenancyrequirementoperatorinttenantid), which a request declares with [`OperatorAttribute`](access.md#operatorattribute). The check refuses every caller who is no operator, and runs a command an operator sends as operator work. `AddTenancyAccess<TRequests, TContext>()` and `AddTenancyAccess<TRequests>()` call `AddTenancyOperatorAccess` beside the check of Tenancy's other cases. An application calls one of the two `AddTenancyAccess` methods instead. A second call for the same interface adds nothing.

**Parameters**

- `services`: The service collection.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TRequests`: The module's request interface.

#### `AddTenancyAccess(IServiceCollection)`

```csharp
public static IServiceCollection AddTenancyAccess<TTenantId, TSeatId, TUnitId, TRoleId, TAccessManager, TRequests>(this IServiceCollection services)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TAccessManager : TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>
    where TRequests : class, IRequireAccess
```

Adds Tenancy's access check for the requests of a module without a context. An example is a module that only calls a tide service:

```csharp
services.AddTenancyAccess<ITidesRequest>();
```

The checks decide `[InTenant]` and `[Operator]`, with or without `[ForTenant]`, and query no database.

The checks decide no permission, because the check of a permission queries the context of the module. A request with `[RequiresPermission]`, `[AtUnit]` or `[AtAnyUnit]` stops with an `InvalidOperationException` that names `AddTenancyAccess<TRequests, TContext>()`. A module with a request that declares a permission calls `AddTenancyAccess<TRequests, TContext>()` of `DTS.Tenancy.EntityFramework`.

The generator writes `AddTenancyAccess<TRequests>()` into each project of a module that declares Tenancy's classes, or that names Tenancy's ids with `[assembly: TenancyIds<...>]`. The method is in the namespace `DTS.Tenancy`. `AddTenancy` registers Tenancy itself in the same container. A second call for the same interface adds nothing.

**Parameters**

- `services`: The service collection.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TAccessManager`: The access manager of the module, `TenancyAccessManager`. `AddTenancyAccess<TRequests>()` registers the access manager per scope.
- `TRequests`: The module's request interface, which every command and query of the module implements.

**Exceptions**

- `ArgumentNullException`: `services` is null.

#### `AddTenancyPermissions(IServiceCollection, IEnumerable<Permission>)`

```csharp
public static IServiceCollection AddTenancyPermissions(
    this IServiceCollection services,
    IEnumerable<Permission> permissions)
```

Adds permissions to the catalogue by hand. Contributions add up. A permission may be declared only once in the whole catalogue, and never under `tenancy.`.

A module declares its permissions once, as the constants of a static class marked `[Permissions]`, and the host adds every module's with the call Tenancy's generator writes into it, `services.AddTenancyPermissionsOfModules()`, which calls this; an export builds the same catalogue from `TenancyPermissionsOfModules.All`. So a module's permissions are not added with this as well: the same list added twice stops the catalogue when it is built. This is for permissions no generator collects, such as those of a module the host composes by hand.

**Parameters**

- `services`: The service collection.
- `permissions`: The module's permissions.

#### `SyncStarterRoles(IServiceCollection)`

```csharp
public static IServiceCollection SyncStarterRoles(this IServiceCollection services)
```

Brings every tenant's roles up to the starter roles they were made from, in the background, once the host has started: after its start-up checks, when it runs them, and after every hosted service has started. A role made from a starter role gets the permissions the starter role gained since the role was made or last followed it, a module's new permissions in an administrators' starter role that lists none among them, and loses the permissions the starter role lost; what the tenant changed itself stays. Each role that changes raises [`RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`](aggregates.md#rolefolloweditsstarterrolettenantid-troleid-tseatid), for the host to tell the tenant's administrators; the package sends no message itself. Every registered [`ITenantStarterRoles`](catalogue.md#itenantstarterroles) runs as well, in each tenant, so another module's roles follow the same way and a role a tenant lacks is made.

```csharp
builder.Services.RunStartupChecks();
builder.Services.SyncStarterRoles();
```

It runs [`IStarterRoleSync`](catalogue.md#istarterrolesync), which Tenancy's storage package registers with `AddTenancy`, once per start of the host, as Tenancy's system work in each tenant, one tenant after the other. A second run changes nothing, and so does a run on another instance of the host at the same time as this one: whichever commits second finds the roles following their starter roles already. A tenant it cannot sync is logged and left for the next start, and the host keeps serving meanwhile. A host that wants it elsewhere, in a deployment step or behind an operator's endpoint, leaves this call out and runs [`IStarterRoleSync`](catalogue.md#istarterrolesync) itself.

It is a call of its own, and not a start-up check: a check reads and changes nothing, and stops a start that would go wrong, while this changes the tenants' roles, and the host may serve without it. Calling it more than once runs it once.

**Parameters**

- `services`: The application's services.

**Exceptions**

- `ArgumentNullException`: `services` is null.

### `TenancyDbContextOptionsExtensions`

```csharp
public static class TenancyDbContextOptionsExtensions
```

Namespace `DTS.Tenancy.EntityFramework`.

Adds Tenancy's part of every save to a context.

| Member | Summary |
|---|---|
| [`UseTenancy(DbContextOptionsBuilder, IServiceProvider)`](#usetenancydbcontextoptionsbuilder-iserviceprovider) | Adds the [`TenancySaveInterceptor`](entity-framework.md#tenancysaveinterceptor) that `AddTenancy` registered. |

#### `UseTenancy(DbContextOptionsBuilder, IServiceProvider)`

```csharp
public static DbContextOptionsBuilder UseTenancy(
    this DbContextOptionsBuilder optionsBuilder,
    IServiceProvider serviceProvider)
```

Adds the [`TenancySaveInterceptor`](entity-framework.md#tenancysaveinterceptor) that `AddTenancy` registered. `UseDDDToolkit` calls it for every context once Tenancy is registered, so a context wired with that one call needs nothing more:

```csharp
services.AddDbContext<ProjectsContext>((serviceProvider, options) => options
    .UseNpgsql(connectionString)
    .UseDDDToolkit(serviceProvider));
```

The interceptor goes on every context the one call wires, Tenancy's own and a module's alike: the options do not know the model yet, and the interceptor does, at every save. It checks the saves of a context whose model keeps rows to a tenant, Tenancy's own or those of `ScopeToTenant`, writes RolePermissions where the model maps Tenancy's own classes, and does nothing where the model has neither.

Call it yourself after `UseDDDToolkitCore`, for a context that takes the parts it wants one by one, and last: after the toolkit's interceptors, the save check sees what the domain event handlers changed, and only aggregates that passed their invariants; and a row an interceptor after it added would be saved unchecked. [`TenancyChecks.EnsureWired`](entity-framework.md#ensurewireddbcontext) refuses a context that has it the other way round, or not at all. It adds nothing to options that already have the interceptor, so a chain that calls it after `UseDDDToolkit` gives it once.

The same call serves a context pool (`AddPooledDbContextFactory`, `AddDbContextPool`): the save check reads the caller of each save, not of the options, so a context taken from a pool checks each renter's saves against that renter's tenant.

**Parameters**

- `optionsBuilder`: The context's options.
- `serviceProvider`: The provider handed to the options callback, of `AddDbContext` or of a context pool: the interceptor is one instance for the application, so the root provider a pool hands its callback serves as well as a scope's.

**Exceptions**

- `ArgumentNullException`: `optionsBuilder` or `serviceProvider` is null.
- `InvalidOperationException`: Tenancy is not registered in `serviceProvider`.

### `TenancyEntityFrameworkServiceCollectionExtensions`

```csharp
public static class TenancyEntityFrameworkServiceCollectionExtensions
```

Namespace `DTS.Tenancy.EntityFramework`.

Registers Tenancy, stored with Entity Framework.

| Member | Summary |
|---|---|
| [`AddTenancy(IServiceCollection, Action<TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>>?)`](#addtenancyiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid) | Registers Tenancy over `TContext`, the context whose model calls `AddTenancy`: everything [`TenancyServiceCollectionExtensions.AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid) registers, the repositories the managers load and save through, the seat directory tenant selection asks, the save interceptor, brought to every context `UseDDDToolkit` wires as Tenancy's part ([`TenancySaveInterceptor.PartName`](entity-framework.md#tenancysaveinterceptor)), the query executor, and what an event log asks: who acted, as Tenancy knows the caller ([`TenancyActedByAccessor`](entity-framework.md#tenancyactedbyaccessor), put around the accessor registered before this call, or around the toolkit's default), and the tenant of each row of the log `AddTenancyEventLogTable` maps. |
| [`AddTenancyInvitations(IServiceCollection, Action<TenancyInvitationOptions<TInvitationId>>?)`](#addtenancyinvitationsiservicecollection-actiontenancyinvitationoptionstinvitationid) | Registers invitations over `TContext`, the context whose model calls `AddTenancyInvitations`, for an application that invites people into a tenant: the invitation manager, `TInvitationService`, the application's `InvitationService`, and the repositories it loads and keeps invitations through. |
| [`AddTenancyDomains(IServiceCollection, Action<TenancyDomainOptions<TTenantDomainId>>?)`](#addtenancydomainsiservicecollection-actiontenancydomainoptionsttenantdomainid) | Registers tenant domains over `TContext`, the context whose model calls `AddTenancyDomains`, for an application whose tenants verify their sign-in domains: the domain service, `TTenantDomainService`, the application's `TenantDomainService`, the repository, and the TXT lookup over DNS-over-HTTPS. |
| [`AddTenancyJoinRequests(IServiceCollection)`](#addtenancyjoinrequestsiservicecollection) | Registers joining a tenant through a verified domain over `TContext`, the context whose model calls `AddTenancyJoinRequests`. |
| [`AddTenancyAccess(IServiceCollection)`](#addtenancyaccessiservicecollection-1) | Adds Tenancy's access check to the checks the requests of one module are held to (`AccessChecks<TRequests>`): what decides the cases of [`TenancyRequirement`](access.md#tenancyrequirement) a request of that module declares, before its handler runs. |

#### `AddTenancy(IServiceCollection, Action<TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>>?)`

```csharp
public static IServiceCollection AddTenancy<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TAccessManager, TTenantService, TOrganizationService, TSeatService, TRoleService, TContext>(
    this IServiceCollection services,
    Action<TenancyOptions<TTenantId, TSeatId, TUnitId, TRoleId>>? configure = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TAccessManager : TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>
    where TTenantService : TenantService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TOrganizationService : OrganizationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TSeatService : SeatService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TRoleService : RoleService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>
    where TContext : DbContext
```

Registers Tenancy over `TContext`, the context whose model calls `AddTenancy`: everything [`TenancyServiceCollectionExtensions.AddTenancyCore<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancycoreiservicecollection-actiontenancyoptionsttenantid-tseatid-tunitid-troleid) registers, the repositories the managers load and save through, the seat directory tenant selection asks, the save interceptor, brought to every context `UseDDDToolkit` wires as Tenancy's part ([`TenancySaveInterceptor.PartName`](entity-framework.md#tenancysaveinterceptor)), the query executor, and what an event log asks: who acted, as Tenancy knows the caller ([`TenancyActedByAccessor`](entity-framework.md#tenancyactedbyaccessor), put around the accessor registered before this call, or around the toolkit's default), and the tenant of each row of the log `AddTenancyEventLogTable` maps.

```csharp
services.AddTenancy<TenancyContext>(options =>
    options.Catalogue = ShopCatalogue.Application);   // optional: starter roles, permissions of its own, marks
services.AddDbContext<TenancyContext>((serviceProvider, options) => options
    .UseNpgsql(connectionString)
    .UseDDDToolkit(serviceProvider));
```

Every option has a default, so `services.AddTenancy<TenancyContext>()` is enough. A new id is made by the id itself, `TSeatId.Create()`, in code and before the save: the generator writes it for an id over a `Guid`, and an id over anything else declares its own. The repositories and the directory are scoped, like the context they use. The repositories offers a save that fails to every registered [`ITenancySaveFailures`](entity-framework.md#itenancysavefailures), which a package for one database adds, and leaves to the database what [`TenancyDatabaseOptions`](entity-framework.md#tenancydatabaseoptions) says, which such a package sets.

`AddTenancy<TenancyContext>` is generated into the project that declares the classes, closed over them (`TemplateRegistrationAttribute`), or into a project of the same `[assembly: Module]` that declares none, such as the module's infrastructure project next to its domain project. It calls this method with the classes and ids filled in; the context is still the caller's to name. This method can be called as well, with all fifteen.

It registers the access manager per scope: `TAccessManager`, the application's `TenancyAccessManager`, which the generator writes into the project that declares the classes and fills in here, or the package's class itself where a call names it; and the package's [`TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>`](access.md#tenancyaccessmanagerttenantid-tseatid-tunitid-troleid) it derives from. It registers the read of the tenants a round of system work visits over the context as well, which the access manager asks.

It registers the services per scope the same way: `TTenantService`, `TOrganizationService`, `TSeatService` and `TRoleService`, the application's `TenantService`, `OrganizationService`, `SeatService` and `RoleService`, and the package's classes they derive from.

It brings the start-up checks of [`TenancyChecks`](entity-framework.md#tenancychecks), which a host runs with `services.RunStartupChecks()`: the catalogue builds, every context that keeps rows to a tenant checks its saves, and a permission a role holds that the catalogue has lost is logged.

And it registers [`IStarterRoleSync`](catalogue.md#istarterrolesync) over the context, which brings every tenant's roles up to the starter roles they were made from: `services.SyncStarterRoles()` runs it once the host has started, and a host may run it itself.

**Parameters**

- `services`: The service collection.
- `configure`: Changes Tenancy's options, every one of which has a default; leave it out to keep them all.

**Exceptions**

- `ArgumentNullException`: `services` is null.
- `InvalidOperationException`: A token role is an operator's and seated as well.

#### `AddTenancyInvitations(IServiceCollection, Action<TenancyInvitationOptions<TInvitationId>>?)`

```csharp
public static IServiceCollection AddTenancyInvitations<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId, TInvitationService, TContext>(
    this IServiceCollection services,
    Action<TenancyInvitationOptions<TInvitationId>>? configure = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, ICreatableEntityId<TInvitationId>, IEquatable<TInvitationId>
    where TInvitationService : InvitationService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TInvitation, TInvitationId>
    where TContext : DbContext
```

Registers invitations over `TContext`, the context whose model calls `AddTenancyInvitations`, for an application that invites people into a tenant: the invitation manager, `TInvitationService`, the application's `InvitationService`, and the repositories it loads and keeps invitations through. Call it after `AddTenancy`, with the context:

```csharp
services.AddTenancy<TenancyContext>();
services.AddTenancyInvitations<TenancyContext>();
```

That call is generated into the project that declares Tenancy's classes, closed over them, as `AddTenancy<TenancyContext>` is (`TemplateRegistrationAttribute`), invitation class included. An application may have no invitation class: then no project gets the call, and none is told of it. This method can be called as well, with all thirteen. A new invitation's id is made by the id itself, `InvitationId.Create()`.

The repositories are scoped, and work in the unit of work of Tenancy's own repositories: an invitation is saved, and its acceptance with the seat it makes, by the repositories' one save.

**Parameters**

- `services`: The service collection.
- `configure`: Changes how long an invitation stays open, which has defaults; leave it out to keep them.

**Exceptions**

- `ArgumentNullException`: `services` is null.
- `InvalidOperationException`: Tenancy itself is not registered yet; or the lifetimes are out of order.

#### `AddTenancyDomains(IServiceCollection, Action<TenancyDomainOptions<TTenantDomainId>>?)`

```csharp
public static IServiceCollection AddTenancyDomains<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TTenantDomainService, TContext>(
    this IServiceCollection services,
    Action<TenancyDomainOptions<TTenantDomainId>>? configure = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
    where TTenantDomainService : TenantDomainService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId>
    where TContext : DbContext
```

Registers tenant domains over `TContext`, the context whose model calls `AddTenancyDomains`, for an application whose tenants verify their sign-in domains: the domain service, `TTenantDomainService`, the application's `TenantDomainService`, the repository, and the TXT lookup over DNS-over-HTTPS. Call it after `AddTenancy`, with the context:

```csharp
services.AddTenancy<TenancyContext>();
services.AddTenancyDomains<TenancyContext>(options => options.TokenPrefix = "harbor-verify");
```

That call is generated into the project that declares Tenancy's classes, closed over them, domain class included. An application without a domain class gets no call. A test registers its own [`IDomainTxtLookup`](#idomaintxtlookup) after this call, because a test cannot place a record in public DNS.

**Parameters**

- `services`: The service collection.
- `configure`: Changes the token prefix, the time between two checks or the resolvers; leave it out to keep the defaults.

**Exceptions**

- `ArgumentNullException`: `services` is null.
- `InvalidOperationException`: Tenancy itself is not registered yet; or an option is invalid.

#### `AddTenancyJoinRequests(IServiceCollection)`

```csharp
public static IServiceCollection AddTenancyJoinRequests<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId, TJoinService, TContext>(this IServiceCollection services)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, ICreatableEntityId<TTenantId>, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, ICreatableEntityId<TUnitId>, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, ICreatableEntityId<TSeatId>, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, ICreatableEntityId<TRoleId>, IEquatable<TRoleId>
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, ICreatableEntityId<TTenantDomainId>, IEquatable<TTenantDomainId>
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, ICreatableEntityId<TJoinRequestId>, IEquatable<TJoinRequestId>
    where TJoinService : JoinService<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId, TTenantDomain, TTenantDomainId, TJoinRequest, TJoinRequestId>
    where TContext : DbContext
```

Registers joining a tenant through a verified domain over `TContext`, the context whose model calls `AddTenancyJoinRequests`. The method registers the join service, `TJoinService` as the application's `JoinService`, and the repository. Call `AddTenancyJoinRequests` after `AddTenancy` and `AddTenancyDomains`, with the context:

```csharp
services.AddTenancy<TenancyContext>();
services.AddTenancyDomains<TenancyContext>();
services.AddTenancyJoinRequests<TenancyContext>();
```

The generator writes this call into the project that declares the Tenancy classes, closed over those classes. The generator writes no call for an application without a join request class.

**Parameters**

- `services`: The service collection.

**Exceptions**

- `ArgumentNullException`: `services` is null.
- `InvalidOperationException`: Tenancy's domains are not registered yet.

#### `AddTenancyAccess(IServiceCollection)`

```csharp
public static IServiceCollection AddTenancyAccess<TTenantId, TSeatId, TUnitId, TRoleId, TAccessManager, TRequests, TContext>(this IServiceCollection services)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TAccessManager : TenancyAccessManager<TTenantId, TSeatId, TUnitId, TRoleId>
    where TRequests : class, IRequireAccess
    where TContext : DbContext
```

Adds Tenancy's access check to the checks the requests of one module are held to (`AccessChecks<TRequests>`): what decides the cases of [`TenancyRequirement`](access.md#tenancyrequirement) a request of that module declares, before its handler runs.

```csharp
services.AddTenancyAccess<IBillingRequest, BillingContext>();
```

A module calls it for its own request interface and its own context, once, next to the checks for the cases only it has. The check asks a permission for the whole tenant over `TContext`, so that is Tenancy's own context or one that maps Tenancy's read model (`AddTenancyReadModel`, or `AddTenancyReadFunctions` where the database keeps the rights), and so is a permission at a unit ([`TenancyRequirement.AtUnit<TUnitId>`](access.md#tenancyrequirementatunittunitid), closed over `TUnitId`); a module whose requests declare neither is never read for, whatever its context maps. The statement runs on a context of its own where the application registered a factory for the context (`IDbContextFactory<TContext>`), a pooled one say, and on the scope's own context otherwise.

The check is free of any dispatcher, as the package is: whatever calls `AccessChecks.RequireAsync` in front of the module's handlers holds the requests to it. In an application that uses the Mediator library that is the pipeline behavior the generator writes for an interface marked `[AccessRequests]`.

The operator cases, `[Operator]`, are decided by the check `AddTenancyOperatorAccess` adds, which this adds as well. That check reads nothing, and begins the operator work a command an operator sends runs in, through `AccessChecks.BeginWork`.

`AddTenancyAccess<IBillingRequest, BillingContext>` is generated into the project that declares Tenancy's classes, closed over their four ids (`TemplateRegistrationAttribute`), or into a project of the same `[assembly: Module]` that declares none. A module that only asks Tenancy declares none of the classes, and says which of its ids are Tenancy's once, with `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]` in its application project: the project of the module that holds its context then gets it too. Tenancy itself is registered by `AddTenancy`, in the same container; adding the check for an interface more than once is harmless.

It registers the module's access manager per scope as well: `TAccessManager`, the `TenancyAccessManager` the generator writes for the module and fills in here.

A module without a context calls `services.AddTenancyAccess<ITidesRequest>()` of `DTS.Tenancy`. `AddTenancyAccess<TRequests>()` adds the checks of `[InTenant]` and `[Operator]` only.

**Parameters**

- `services`: The service collection.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TAccessManager`: The access manager the module's code takes: the module's `TenancyAccessManager`, or the package's class itself.
- `TRequests`: The module's request interface, which every command and query of the module implements.
- `TContext`: The module's context, which a permission for the whole tenant is asked over.

**Exceptions**

- `ArgumentNullException`: `services` is null.

### `TenancyOutboxExtensions`

```csharp
public static class TenancyOutboxExtensions
```

Namespace `DTS.Tenancy.EntityFramework`.

Registers Tenancy's domain events with the outbox of Tenancy's context.

| Member | Summary |
|---|---|
| [`AddTenancyDomainEvents(OutboxOptions)`](#addtenancydomaineventsoutboxoptions) | Registers every domain event Tenancy raises, closed over the application's ids, under the name its `[DomainEventName]` gives it (`tenancy.seat-placed` and the like), so the outbox stores and reads them. |
| [`AddTenancyInvitationEvents(OutboxOptions)`](#addtenancyinvitationeventsoutboxoptions) | Registers the domain events of invitations, closed over the application's ids, under the names their `[DomainEventName]` gives them: `tenancy.invitation-issued`, `tenancy.invitation-accepted` and `tenancy.invitation-cancelled`. |
| [`AddTenancyTenantDomainEvents(OutboxOptions)`](#addtenancytenantdomaineventsoutboxoptions) | Registers the events of tenant domains with Tenancy's outbox, next to [`AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancydomaineventsoutboxoptions) in an application that maps domains: |
| [`AddTenancyJoinRequestEvents(OutboxOptions)`](#addtenancyjoinrequesteventsoutboxoptions) | Registers the events of join requests with Tenancy's outbox, next to [`AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancydomaineventsoutboxoptions) in an application that maps join requests: |

#### `AddTenancyDomainEvents(OutboxOptions)`

```csharp
public static OutboxOptions AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>(this OutboxOptions outbox)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Registers every domain event Tenancy raises, closed over the application's ids, under the name its `[DomainEventName]` gives it (`tenancy.seat-placed` and the like), so the outbox stores and reads them. The package's events are generic, so no generated registration can find them.

Each one is kept off the sinks until the application maps it to an integration event (`OutboxOptions.DoNotPublishUnlessMapped`). The mapping can come before or after this call. To publish one, write an `IOutboundIntegrationEvent<TDomainEvent, TContract>` for it, which the generated `Add{Module}IntegrationEvents()` registers:

```csharp
internal sealed class PublishSeatAdded : IOutboundIntegrationEvent<SeatAdded<TenantId, SeatId>, SeatJoined>
{
    public ValueTask<SeatJoined?> CreateAsync(SeatAdded<TenantId, SeatId> added, CancellationToken cancellationToken)
        => new(new SeatJoined(added.TenantId.Value, added.SeatId.Value));
}

options.UseOutbox<TenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .AddShopIntegrationEvents());
```

The call without type arguments is generated into the project that declares the application's classes, closed over their four ids, or into a project of the same module that declares none, such as the module's infrastructure project, where the context is (`TemplateRegistrationAttribute`). This is the method it calls, which can be called as well, with the four ids written out.

Every event carries who made the change as `By`, so every one of them is closed over the seat id as well, an event about a tenant, a unit or a role included: `TenantSuspended<TenantId, SeatId>`. To keep the ones that change access as a history, see [`TenancyEventLogExtensions.AddTenancyEventLog<TTenantId, TSeatId, TUnitId, TRoleId>`](entity-framework.md#addtenancyeventlogeventlogoptions).

**Parameters**

- `outbox`: The outbox of Tenancy's context.

**Exceptions**

- `ArgumentNullException`: `outbox` is null.

#### `AddTenancyInvitationEvents(OutboxOptions)`

```csharp
public static OutboxOptions AddTenancyInvitationEvents<TTenantId, TInvitationId, TUnitId, TRoleId, TSeatId>(this OutboxOptions outbox)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Registers the domain events of invitations, closed over the application's ids, under the names their `[DomainEventName]` gives them: `tenancy.invitation-issued`, `tenancy.invitation-accepted` and `tenancy.invitation-cancelled`. Call it next to [`AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancydomaineventsoutboxoptions) in an application that maps invitations:

```csharp
options.UseOutbox<TenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .AddTenancyInvitationEvents<InvitationId>());
```

That call is generated as [`AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancydomaineventsoutboxoptions)'s is, closed over the four ids of the application's classes; the invitation's id is named, since an application may have no invitations, as it is named where invitations are registered. As the others, each one is kept off the sinks until the application maps it to an integration event, before or after this call. They carry ids and dates, and who made the change: never a token, a digest or an address.

None of them is among the events the access history keeps: an invitation changes nobody's access until it is accepted, and then the seat's own events, added, placed and granted its role, say what changed.

**Parameters**

- `outbox`: The outbox of Tenancy's context.

**Exceptions**

- `ArgumentNullException`: `outbox` is null.

#### `AddTenancyTenantDomainEvents(OutboxOptions)`

```csharp
public static OutboxOptions AddTenancyTenantDomainEvents<TTenantId, TTenantDomainId, TUnitId, TSeatId>(this OutboxOptions outbox)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Registers the events of tenant domains with Tenancy's outbox, next to [`AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancydomaineventsoutboxoptions) in an application that maps domains:

```csharp
options.UseOutbox<TenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .AddTenancyTenantDomainEvents<TenantDomainId>());
```

The domain's id is named, since an application may have no domains. Each event is kept off the sinks until the application maps it to an integration event. None of them is among the events the access history keeps, because a domain changes no seat's permissions.

**Parameters**

- `outbox`: The outbox of Tenancy's context.

**Exceptions**

- `ArgumentNullException`: `outbox` is null.

#### `AddTenancyJoinRequestEvents(OutboxOptions)`

```csharp
public static OutboxOptions AddTenancyJoinRequestEvents<TTenantId, TJoinRequestId, TTenantDomainId, TUnitId, TSeatId>(this OutboxOptions outbox)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Registers the events of join requests with Tenancy's outbox, next to [`AddTenancyDomainEvents<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancydomaineventsoutboxoptions) in an application that maps join requests:

```csharp
options.UseOutbox<TenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .AddTenancyJoinRequestEvents());
```

Each event is kept off the sinks until the application maps it to an integration event. The access history keeps no event of a join request. The seat, the placement and the grant raise their own events in the same save.

**Parameters**

- `outbox`: The outbox of Tenancy's context.

**Exceptions**

- `ArgumentNullException`: `outbox` is null.

### `TenancyPostgresServiceCollectionExtensions`

```csharp
public static class TenancyPostgresServiceCollectionExtensions
```

Namespace `DTS.Tenancy.Postgres`.

Registers what Tenancy needs on Postgres with row level security.

| Member | Summary |
|---|---|
| [`AddTenancyPostgres(IServiceCollection)`](#addtenancypostgresiservicecollection) | Sets [`TenancyRowLevelSecurity.TenantSetting`](postgres.md#tenantsetting) to the current Tenancy user's tenant whenever a context under row level security connects, next to the caller's role and claims and in the same statement; turns the last administrator the trigger keeps at commit, which no index states, into the refusal the service gives for the same rule (a slug another tenant has, which the policies hide from the manager's own check, is refused by its unique index on any database, with no help from here); requires an explicit current user (`CurrentUserServiceCollectionExtensions.RequireExplicitCurrentUser`), so work nobody said anything about fails rather than running as the login role, past every policy; and leaves the rights to the database ([`TenancyDatabaseOptions.DatabaseKeepsRights`](entity-framework.md#tenancydatabaseoptions)), whose trigger writes them and whose policies let a seat read only its own, so the save writes none, the repositories ask the database's functions about other seats, and Tenancy's few reads across tenants ask its functions as scoped system work in no tenant, rather than run as the application itself, past the policies. |

#### `AddTenancyPostgres(IServiceCollection)`

```csharp
public static IServiceCollection AddTenancyPostgres(this IServiceCollection services)
```

Sets [`TenancyRowLevelSecurity.TenantSetting`](postgres.md#tenantsetting) to the current Tenancy user's tenant whenever a context under row level security connects, next to the caller's role and claims and in the same statement; turns the last administrator the trigger keeps at commit, which no index states, into the refusal the service gives for the same rule (a slug another tenant has, which the policies hide from the manager's own check, is refused by its unique index on any database, with no help from here); requires an explicit current user (`CurrentUserServiceCollectionExtensions.RequireExplicitCurrentUser`), so work nobody said anything about fails rather than running as the login role, past every policy; and leaves the rights to the database ([`TenancyDatabaseOptions.DatabaseKeepsRights`](entity-framework.md#tenancydatabaseoptions)), whose trigger writes them and whose policies let a seat read only its own, so the save writes none, the repositories ask the database's functions about other seats, and Tenancy's few reads across tenants ask its functions as scoped system work in no tenant, rather than run as the application itself, past the policies. Call it next to `AddSupabaseRowLevelSecurity` or `AddPostgresRowLevelSecurity`:

```csharp
builder.Services.AddSupabaseRowLevelSecurity();
builder.Services.AddTenancyPostgres();
```

The policies themselves come with the access files the export writes, which makes [`TenancyRowAccessContribution`](postgres.md#tenancyrowaccesscontribution) from the catalogue the application marks; [`TenancyPostgresChecks`](postgres.md#tenancypostgreschecks) checks at start-up that the database and the host are set up as they rely on. This registers those checks as start-up checks, which the host runs with `services.RunStartupChecks()`. Calling it more than once is harmless.

**Parameters**

- `services`: The application's services.

**Exceptions**

- `ArgumentNullException`: `services` is null.
