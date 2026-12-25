---
title: "Tenancy API: Catalogue and starter roles"
sidebar_label: Catalogue and starter roles
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Tenancy API: Catalogue and starter roles

The permissions the modules declare, the catalogue the host builds from them, the starter roles a tenant's roles are copied from, and the sync that keeps those roles in line with their starter roles.

## Catalogue

Namespace `DTS.Tenancy.Catalogue`.

### `ApplicationCatalogue`

```csharp
public sealed record ApplicationCatalogue
```

What the application adds to the catalogue, besides Tenancy's own permissions and what its modules contribute: role starter roles, permissions it owns itself, marks on permissions that manage access, whether those permissions stay contained, the kinds of seat its tenants have, and what a seat outside the organization reads. It is data in code, built and checked once by [`TenancyCatalogue.Build`](#buildapplicationcatalogue-ienumerablepermission).

Every part is optional, and an application that needs none of them leaves the catalogue out: its modules contribute their permissions, every tenant starts with the role of [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), given to its first seat, and the permissions that manage access stay contained. `new ApplicationCatalogue()` is that catalogue, and Tenancy builds it when `TenancyOptions.Catalogue` is not set. Tenancy asks for nothing more, because it decides nothing more with it: what kind of unit a unit is, a region or a site, is the application's to keep, as a field of its own unit class.

```csharp
public static ApplicationCatalogue Application { get; } = new(
    StarterRoles: [new StarterRole("viewer", "Viewer", "Looks at the orders", [ShopPermissions.OrdersView])],
    AccessManagingPermissions: [ShopPermissions.Refund]);
```

| Member | Summary |
|---|---|
| [`ApplicationCatalogue(IReadOnlyList<StarterRole>?, IReadOnlyList<Permission>?, IReadOnlyList<string>?, bool, IReadOnlyList<SeatKind>?, bool, IReadOnlyList<string>?, IReadOnlyList<SeatLicence>?)`](#applicationcatalogueireadonlyliststarterrole-ireadonlylistpermission-ireadonlyliststring-bool-ireadonlylistseatkind-bool-ireadonlyliststring-ireadonlylistseatlicence) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<Permission>? Permissions { get; init; }` | The permissions the application owns itself, besides Tenancy's and the modules' contributions. A module's permissions are stated by the module, next to the code that asks for them, on a list it marks with `TenancyPermissionsAttribute`, and are not listed here. |
| `IReadOnlyList<string>? AccessManagingPermissions { get; init; }` | Permissions that manage access besides those marked where they are declared ([`Permission.ManagesAccess`](#managesaccess)): the application's own or any module's. Listing a permission that is already marked, Tenancy's included, changes nothing, so a module that starts marking its own permission breaks no application. A listed retired permission counts once it is live again. |
| [`ContainAccessManagingPermissions`](#containaccessmanagingpermissions) | Whether a seat hands on a permission that manages access only where it holds that permission itself: on unless the application turns it off. |
| `IReadOnlyList<SeatKind>? SeatKinds { get; init; }` | The kinds of seat the tenants have, as the generator writes them into the class the application marks `[SeatKinds]`: `SeatKinds: HarborSeatKinds.All`. Each kind is inside the organization or outside it. A seat inside it is placed in units and holds organization roles. A seat outside it has neither, and reads what `NarrowOutsideSeats` says. Left out, the tenants have one kind, [`SeatKind.Member`](entity-framework.md#seatkind), inside the organization. The catalogue checks a list given here by the rules the generator checks, so a list written by hand is held to them too. |
| `bool NarrowOutsideSeats { get; init; }` | Whether a seat outside the organization reads only its own seats and its tenant: on unless the application turns it off. While it is on, such a seat reads no unit, no path of the tree, no placement, no role and no other seat of its tenant. The services' reads answer so, and on Postgres restrictive policies do, which no read rule of the application's widens. Off, such a seat reads what any seat of the tenant reads. It holds no placement and no organization role either way. The export writes the setting into the access files, and on Postgres a start-up check refuses a database written with the other setting. |
| `IReadOnlyList<string>? HoldersShown { get; init; }` | The permissions whose holders every seat of the organization may see, by name. `SeatService.HoldersAsync` and `ITenancyQueries.GrantsWithPermissionAt` return those holders. An example is [`TenancyPermissions.GrantsManage`](#tenancypermissions). A screen that shows "nobody may do this here yet" can then name the seats that can give the permission. When the list is left out or empty, no holders are shown. On Postgres the export writes the list into the functions `permission_holders` and `grants_with_permission_at`. Both functions read past the policies that give a seat no other seat's rights. Each entry must be a permission of the catalogue. |
| `IReadOnlyList<SeatLicence>? SeatLicences { get; init; }` | The licences of the kinds of seat outside the organization. A licence limits what the roles of a seat give: the seat holds a permission only when its licence allows the class of the permission ([`Permission.Action`](#permission)). A kind without licences has no limit, and an application that leaves the list out limits no seat. Each kind with licences has one default licence. Each permission that lists such a kind has a class. `SeatService.ChangeLicenceAsync` changes the licence of a seat. The export writes the licences into the access files, and on Postgres a start-up check refuses a database written with other licences. |
| `IReadOnlyList<StarterRole> StarterRoles { get; init; }` | The starter roles, none when none are given: what is read is never `null`. |

#### `ApplicationCatalogue(IReadOnlyList<StarterRole>?, IReadOnlyList<Permission>?, IReadOnlyList<string>?, bool, IReadOnlyList<SeatKind>?, bool, IReadOnlyList<string>?, IReadOnlyList<SeatLicence>?)`

```csharp
public ApplicationCatalogue(
    IReadOnlyList<StarterRole>? StarterRoles = null,
    IReadOnlyList<Permission>? Permissions = null,
    IReadOnlyList<string>? AccessManagingPermissions = null,
    bool ContainAccessManagingPermissions = true,
    IReadOnlyList<SeatKind>? SeatKinds = null,
    bool NarrowOutsideSeats = true,
    IReadOnlyList<string>? HoldersShown = null,
    IReadOnlyList<SeatLicence>? SeatLicences = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `StarterRoles`: The starter roles. Either none of them is an administrators' starter role, and the catalogue adds [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), which holds every live permission in a tenant of every shape; or there is one administrators' starter role seeded for each shape of tenant ([`StarterRole.SeededFor`](#starterrole)). Left out or empty: every tenant starts with the default administrators' role alone.
- `Permissions`: The permissions the application owns itself, besides Tenancy's and the modules' contributions. A module's permissions are stated by the module, next to the code that asks for them, on a list it marks with `TenancyPermissionsAttribute`, and are not listed here.
- `AccessManagingPermissions`: Permissions that manage access besides those marked where they are declared ([`Permission.ManagesAccess`](#managesaccess)): the application's own or any module's. Listing a permission that is already marked, Tenancy's included, changes nothing, so a module that starts marking its own permission breaks no application. A listed retired permission counts once it is live again.
- `ContainAccessManagingPermissions`: Whether a seat hands on a permission that manages access only where it holds that permission itself: on unless the application turns it off. While it is on:

  - a role that holds such a permission is given and taken away only by a seat that holds each of its permissions that manage access at that unit, for at least as long as the grant runs, and never by a seat to itself;
  - only an administrator puts such a permission into a role, takes one out, or archives a role that holds one;
  - a seat suspends, deactivates or reactivates another only where it could take away or give back each grant of a role that manages access that the change takes away or gives back;
  - a move of a unit gives or takes away such a permission from nobody where the mover does not hold it.

  On Postgres the database holds a seat, behind every query of its own, to the part a single statement shows: which roles that manage access it gives, changes and takes away at a unit, never to itself, the same for an invitation, and which seats holding one it stops. How long against its own hold, the administrator, and moves stay with the services, as they do for every rule of Tenancy's that a policy cannot see.

  Off, a role or a permission that manages access goes as one that manages none: a seat that holds [`TenancyPermissions.GrantsManage`](#tenancypermissions) at a unit gives every role there, to anyone placed there for as long as it says, and to itself for no longer than it holds that permission there; so in practice whoever holds a permission that manages access administers everything that permission reaches. Roles that manage no access go as they always do, and a move still gives the mover nothing. What keeps the access model sound stays either way: each service asks its permission where it acts, a tenant keeps an administrator, and a seat keeps its identity and its tenant. Leave it on when the database can be reached without the application's handlers, through Supabase's Data API say.

  It is about a seat handing permissions on, not about the application: system work in a tenant holds every permission there and is never held to it. A handler that checked a condition of the application's own, a quiz passed say, gives the role inside `TenancyWork.BeginSystemIn`, with it on, for the calling seat and with a role the application chose, never one the request named. The export writes the setting into the access files, as it writes the marks, and on Postgres a start-up check refuses a database written with the other setting.
- `SeatKinds`: The kinds of seat the tenants have, as the generator writes them into the class the application marks `[SeatKinds]`: `SeatKinds: HarborSeatKinds.All`. Each kind is inside the organization or outside it. A seat inside it is placed in units and holds organization roles. A seat outside it has neither, and reads what `NarrowOutsideSeats` says. Left out, the tenants have one kind, [`SeatKind.Member`](entity-framework.md#seatkind), inside the organization. The catalogue checks a list given here by the rules the generator checks, so a list written by hand is held to them too.
- `NarrowOutsideSeats`: Whether a seat outside the organization reads only its own seats and its tenant: on unless the application turns it off. While it is on, such a seat reads no unit, no path of the tree, no placement, no role and no other seat of its tenant. The services' reads answer so, and on Postgres restrictive policies do, which no read rule of the application's widens. Off, such a seat reads what any seat of the tenant reads. It holds no placement and no organization role either way. The export writes the setting into the access files, and on Postgres a start-up check refuses a database written with the other setting.
- `HoldersShown`: The permissions whose holders every seat of the organization may see, by name. `SeatService.HoldersAsync` and `ITenancyQueries.GrantsWithPermissionAt` return those holders. An example is [`TenancyPermissions.GrantsManage`](#tenancypermissions). A screen that shows "nobody may do this here yet" can then name the seats that can give the permission. When the list is left out or empty, no holders are shown. On Postgres the export writes the list into the functions `permission_holders` and `grants_with_permission_at`. Both functions read past the policies that give a seat no other seat's rights. Each entry must be a permission of the catalogue.
- `SeatLicences`: The licences of the kinds of seat outside the organization. A licence limits what the roles of a seat give: the seat holds a permission only when its licence allows the class of the permission ([`Permission.Action`](#permission)). A kind without licences has no limit, and an application that leaves the list out limits no seat. Each kind with licences has one default licence. Each permission that lists such a kind has a class. `SeatService.ChangeLicenceAsync` changes the licence of a seat. The export writes the licences into the access files, and on Postgres a start-up check refuses a database written with other licences.

#### `ContainAccessManagingPermissions`

```csharp
public bool ContainAccessManagingPermissions { get; init; }
```

Whether a seat hands on a permission that manages access only where it holds that permission itself: on unless the application turns it off. While it is on:

- a role that holds such a permission is given and taken away only by a seat that holds each of its permissions that manage access at that unit, for at least as long as the grant runs, and never by a seat to itself;
- only an administrator puts such a permission into a role, takes one out, or archives a role that holds one;
- a seat suspends, deactivates or reactivates another only where it could take away or give back each grant of a role that manages access that the change takes away or gives back;
- a move of a unit gives or takes away such a permission from nobody where the mover does not hold it.

On Postgres the database holds a seat, behind every query of its own, to the part a single statement shows: which roles that manage access it gives, changes and takes away at a unit, never to itself, the same for an invitation, and which seats holding one it stops. How long against its own hold, the administrator, and moves stay with the services, as they do for every rule of Tenancy's that a policy cannot see.

Off, a role or a permission that manages access goes as one that manages none: a seat that holds [`TenancyPermissions.GrantsManage`](#tenancypermissions) at a unit gives every role there, to anyone placed there for as long as it says, and to itself for no longer than it holds that permission there; so in practice whoever holds a permission that manages access administers everything that permission reaches. Roles that manage no access go as they always do, and a move still gives the mover nothing. What keeps the access model sound stays either way: each service asks its permission where it acts, a tenant keeps an administrator, and a seat keeps its identity and its tenant. Leave it on when the database can be reached without the application's handlers, through Supabase's Data API say.

It is about a seat handing permissions on, not about the application: system work in a tenant holds every permission there and is never held to it. A handler that checked a condition of the application's own, a quiz passed say, gives the role inside `TenancyWork.BeginSystemIn`, with it on, for the calling seat and with a role the application chose, never one the request named. The export writes the setting into the access files, as it writes the marks, and on Postgres a start-up check refuses a database written with the other setting.

### `Permission`

```csharp
public sealed record Permission
```

One permission of the catalogue: what a role grants, and what a service asks for.

A permission is retired with `Retired` and never removed. A retired permission grants nothing and is not added to a role again, but a role that holds it keeps it, so retiring a permission breaks no role and no stored right.

| Member | Summary |
|---|---|
| `MaxNameLength = 128` | The longest permission: what a storage keeps a stored right's permission in. |
| [`Permission(string, string, string, IReadOnlyList<string>?, bool, int, bool, bool, IReadOnlyList<string>?, PermissionAction)`](#permissionstring-string-string-ireadonlyliststring-bool-int-bool-bool-ireadonlyliststring-permissionaction) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Name { get; init; }` | The permission, such as `projects.edit`: lowercase, dotted, with at least one dot, and at most [`MaxNameLength`](#permission) characters. |
| `string Module { get; init; }` | The module that owns it, such as `Projects`. |
| `string Description { get; init; }` | What holding it lets a seat do, for the screens that assign roles. |
| `IReadOnlyList<string>? Implies { get; init; }` | Permissions that come with this permission. For example, the permission to edit implies the permission to view. A permission in this list can imply other permissions. A role with this permission also holds those implied permissions. A cycle stops the application at start-up. |
| `bool Retired { get; init; }` | Whether the permission is retired. |
| `int Order { get; init; }` | Where it is listed within its module; lower first. |
| [`ManagesAccess`](#managesaccess) | Whether holding the permission gives power over other people's access. |
| `bool TenantWide { get; init; }` | Whether the services ask the permission for the whole tenant only, as [`TenancyPermissions.RolesManage`](#tenancypermissions). A grant at a unit below the root gives such a permission nowhere it is asked. The preview of a grant shows that (`SeatService.PreviewGrantAsync`). It changes no right: the permission is stored at the unit of the grant as any other. |
| `IReadOnlyList<string>? Kinds { get; init; }` | The kinds of seat that may hold the permission on a resource, as `[On<Project>(Kinds = [...])]` of Membership lists them. An entry is a kind by its value, such as `stakeholder`, or a group: `SeatKinds.InOrganization` or `SeatKinds.OutsideOrganization`. Tenancy's generator copies the list from the attribute. `null` means every kind inside the organization. The catalogue refuses a role for seats outside the organization that holds a permission those seats may not hold. |
| `PermissionAction Action { get; init; }` | The class of action of the permission, as `[On<Project>(Action = PermissionAction.Work)]` of Membership states it. Tenancy's generator copies the class from the attribute. A licence ([`SeatLicence`](#seatlicence)) allows classes. A permission that lists a kind of seat with licences needs a class. |

#### `Permission(string, string, string, IReadOnlyList<string>?, bool, int, bool, bool, IReadOnlyList<string>?, PermissionAction)`

```csharp
public Permission(
    string Name,
    string Module,
    string Description,
    IReadOnlyList<string>? Implies = null,
    bool Retired = false,
    int Order = 100,
    bool ManagesAccess = false,
    bool TenantWide = false,
    IReadOnlyList<string>? Kinds = null,
    PermissionAction Action = None)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Name`: The permission, such as `projects.edit`: lowercase, dotted, with at least one dot, and at most [`MaxNameLength`](#permission) characters.
- `Module`: The module that owns it, such as `Projects`.
- `Description`: What holding it lets a seat do, for the screens that assign roles.
- `Implies`: Permissions that come with this permission. For example, the permission to edit implies the permission to view. A permission in this list can imply other permissions. A role with this permission also holds those implied permissions. A cycle stops the application at start-up.
- `Retired`: Whether the permission is retired.
- `Order`: Where it is listed within its module; lower first.
- `ManagesAccess`: Whether holding the permission gives power over other people's access. A role holding such a permission is given and taken away only by a seat that holds the permission there itself, for at least as long, and never by a seat to itself, as long as the application keeps such permissions contained, which it does unless it turns [`ApplicationCatalogue.ContainAccessManagingPermissions`](#containaccessmanagingpermissions) off. Any other role is given by whoever holds [`TenancyPermissions.GrantsManage`](#tenancypermissions) where the seat is placed.

  Mark a permission when it should be given only by someone who holds it: power over roles, placements or the tree, or a decision the organization keeps for itself, such as naming a project's owner. A permission whose power reaches no further than the permissions of roles that manage no access may stay unmarked. Managing a project's crew is such a permission: a crew gives only permissions that act on its project.

  A permission nobody marks is given by every grants manager, to anyone placed where they hold [`TenancyPermissions.GrantsManage`](#tenancypermissions), themselves included. The application marks permissions it does not declare, a module's among them, with [`ApplicationCatalogue.AccessManagingPermissions`](#applicationcatalogue).
- `TenantWide`: Whether the services ask the permission for the whole tenant only, as [`TenancyPermissions.RolesManage`](#tenancypermissions). A grant at a unit below the root gives such a permission nowhere it is asked. The preview of a grant shows that (`SeatService.PreviewGrantAsync`). It changes no right: the permission is stored at the unit of the grant as any other.
- `Kinds`: The kinds of seat that may hold the permission on a resource, as `[On<Project>(Kinds = [...])]` of Membership lists them. An entry is a kind by its value, such as `stakeholder`, or a group: `SeatKinds.InOrganization` or `SeatKinds.OutsideOrganization`. Tenancy's generator copies the list from the attribute. `null` means every kind inside the organization. The catalogue refuses a role for seats outside the organization that holds a permission those seats may not hold.
- `Action`: The class of action of the permission, as `[On<Project>(Action = PermissionAction.Work)]` of Membership states it. Tenancy's generator copies the class from the attribute. A licence ([`SeatLicence`](#seatlicence)) allows classes. A permission that lists a kind of seat with licences needs a class.

#### `ManagesAccess`

```csharp
public bool ManagesAccess { get; init; }
```

Whether holding the permission gives power over other people's access. A role holding such a permission is given and taken away only by a seat that holds the permission there itself, for at least as long, and never by a seat to itself, as long as the application keeps such permissions contained, which it does unless it turns [`ApplicationCatalogue.ContainAccessManagingPermissions`](#containaccessmanagingpermissions) off. Any other role is given by whoever holds [`TenancyPermissions.GrantsManage`](#tenancypermissions) where the seat is placed.

Mark a permission when it should be given only by someone who holds it: power over roles, placements or the tree, or a decision the organization keeps for itself, such as naming a project's owner. A permission whose power reaches no further than the permissions of roles that manage no access may stay unmarked. Managing a project's crew is such a permission: a crew gives only permissions that act on its project.

A permission nobody marks is given by every grants manager, to anyone placed where they hold [`TenancyPermissions.GrantsManage`](#tenancypermissions), themselves included. The application marks permissions it does not declare, a module's among them, with [`ApplicationCatalogue.AccessManagingPermissions`](#applicationcatalogue).

### `StarterRole`

```csharp
public sealed record StarterRole
```

A ready-made role that the application offers. A new tenant gets a copy of every starter role that is seeded for its shape. The copy stores the key of its starter role. The tenant can rename the copy and change its permissions.

When the host calls `services.SyncStarterRoles()`, the copy gets the permissions that the starter role gained, and loses the permissions that the starter role lost. Changes that the tenant made stay. An existing tenant also gets a copy of a starter role that the application added later.

| Member | Summary |
|---|---|
| `MaxKeyLength = 64` | The longest permission: what a storage keeps the starter role a role was made from in. |
| [`StarterRole(string, string, string, IReadOnlyList<string>, TenantShape?, bool, bool, int, RoleAudience, IReadOnlyList<string>?)`](#starterrolestring-string-string-ireadonlyliststring-tenantshape-bool-bool-int-roleaudience-ireadonlyliststring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Key { get; init; }` | The starter role's key, unique in the catalogue, at most [`MaxKeyLength`](#starterrole) characters. |
| `string Name { get; init; }` | The name of the role made from it. |
| `string Description { get; init; }` | The description of the role made from it. |
| `IReadOnlyList<string> Permissions { get; init; }` | The permissions the role grants; the permissions they imply are added when the catalogue is built. An administrators' starter role may leave the list empty, and then holds every live permission. |
| `TenantShape? SeededFor { get; init; }` | The one shape of tenant that is given a copy, or `null`, the default, for every shape. It says which tenants the starter role is seeded into, not what the role is: a role has no shape. A tenant provisioned with that shape gets a copy, and so does one that changes to it and has none yet; a tenant of the other shape never gets one from the catalogue. A starter role that `SeedOnProvision` leaves out is seeded into no tenant. |
| [`Administers`](#administers) | Whether this is the administrators' starter role of the shapes it is seeded for: the first administrator is granted it. |
| `bool SeedOnProvision { get; init; }` | Whether a newly provisioned tenant gets a copy. |
| `int Order { get; init; }` | Where it is listed; lower first. |
| `IReadOnlyList<string>? Kinds { get; init; }` | The kinds of seat outside the organization that the role is for, such as `HarborSeatKinds.Stakeholder`. A starter role with `Kinds` has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience), also when `Audience` is left out. The catalogue refuses a permission that one of these kinds may not hold ([`Permission.Kinds`](#permission)). `null` with [`RoleAudience.Outside`](aggregates.md#roleaudience) means every kind outside the organization. The kinds and the audience of a role are fixed. A starter role that changes its kinds needs a new key. |
| `RoleAudience Audience { get; init; }` | The audience of the role that is made from this starter role ([`RoleAudience`](aggregates.md#roleaudience)). A starter role with [`Kinds`](#starterrole) has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience). A starter role with [`RoleAudience.Resource`](aggregates.md#roleaudience) lists no permission of Tenancy and none that is asked for the whole tenant, and the starter role does not administer. The audience of a role is fixed, so a role that a tenant has already keeps its audience and stops following a starter role whose audience the application changes. Give the starter role a new key in that case. |

#### `StarterRole(string, string, string, IReadOnlyList<string>, TenantShape?, bool, bool, int, RoleAudience, IReadOnlyList<string>?)`

```csharp
public StarterRole(
    string Key,
    string Name,
    string Description,
    IReadOnlyList<string> Permissions,
    TenantShape? SeededFor = null,
    bool Administers = false,
    bool SeedOnProvision = true,
    int Order = 100,
    RoleAudience Audience = Organization,
    IReadOnlyList<string>? Kinds = null)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Key`: The starter role's key, unique in the catalogue, at most [`MaxKeyLength`](#starterrole) characters.
- `Name`: The name of the role made from it.
- `Description`: The description of the role made from it.
- `Permissions`: The permissions the role grants; the permissions they imply are added when the catalogue is built. An administrators' starter role may leave the list empty, and then holds every live permission.
- `SeededFor`: The one shape of tenant that is given a copy, or `null`, the default, for every shape. It says which tenants the starter role is seeded into, not what the role is: a role has no shape. A tenant provisioned with that shape gets a copy, and so does one that changes to it and has none yet; a tenant of the other shape never gets one from the catalogue. A starter role that `SeedOnProvision` leaves out is seeded into no tenant.
- `Administers`: Whether this is the administrators' starter role of the shapes it is seeded for: the first administrator is granted it. Either it lists no permissions, and then holds every live permission of the catalogue once built, a permission declared later included, which the roles made from it before get when the host syncs the starter roles; or it lists permissions, which must include every one of Tenancy's live permissions and every live permission that manages access, directly or through a permission that implies it. With those an administrator runs the tenant's access and gives every role, since a role that manages access is given only by a seat holding its permissions that do, while the role itself holds no permission to the application's work that the starter role does not list. The catalogue refuses a listing starter role that leaves one out, so marking another permission stops the application at start-up until the starter role lists it.

  The list is what the administrators' role starts with, not a wall around the seat. An administrator still puts any permission into a role, and gives itself a role that manages no access, as every seat that manages grants may; the grant records the seat that gave it.

  An application that marks no starter role as administering gets [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), which lists no permissions, for every shape. One that marks a starter role marks one for every shape: a single one with no `SeededFor`, or one for each shape, with that shape as its `SeededFor`.
- `SeedOnProvision`: Whether a newly provisioned tenant gets a copy.
- `Order`: Where it is listed; lower first.
- `Audience`: The audience of the role that is made from this starter role ([`RoleAudience`](aggregates.md#roleaudience)). A starter role with [`RoleAudience.Resource`](aggregates.md#roleaudience) lists no permission of Tenancy and none that is asked for the whole tenant, and it does not administer. The audience of a role is fixed, so a role that a tenant has already keeps its audience and stops following a starter role whose audience the application changes. Give the starter role a new key in that case.
- `Kinds`: The kinds of seat outside the organization that the role is for, such as `HarborSeatKinds.Stakeholder`. A starter role with `Kinds` has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience), also when `Audience` is left out. The catalogue refuses a permission that one of these kinds may not hold ([`Permission.Kinds`](#permission)). `null` with [`RoleAudience.Outside`](aggregates.md#roleaudience) means every kind outside the organization. The kinds and the audience of a role are fixed. A starter role that changes its kinds needs a new key.

#### `Administers`

```csharp
public bool Administers { get; init; }
```

Whether this is the administrators' starter role of the shapes it is seeded for: the first administrator is granted it. Either it lists no permissions, and then holds every live permission of the catalogue once built, a permission declared later included, which the roles made from it before get when the host syncs the starter roles; or it lists permissions, which must include every one of Tenancy's live permissions and every live permission that manages access, directly or through a permission that implies it. With those an administrator runs the tenant's access and gives every role, since a role that manages access is given only by a seat holding its permissions that do, while the role itself holds no permission to the application's work that the starter role does not list. The catalogue refuses a listing starter role that leaves one out, so marking another permission stops the application at start-up until the starter role lists it.

The list is what the administrators' role starts with, not a wall around the seat. An administrator still puts any permission into a role, and gives itself a role that manages no access, as every seat that manages grants may; the grant records the seat that gave it.

An application that marks no starter role as administering gets [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), which lists no permissions, for every shape. One that marks a starter role marks one for every shape: a single one with no `SeededFor`, or one for each shape, with that shape as its `SeededFor`.

### `TenancyCatalogue`

```csharp
public sealed class TenancyCatalogue
```

Every permission and starter role the application has, checked once and then only read: Tenancy's permissions and the default administrators' starter role, the application's own permissions and starter roles, and what its modules contribute.

It lives in code, not in a table. [`Build`](#buildapplicationcatalogue-ienumerablepermission) checks it as a whole and reports every problem at once, so a catalogue that does not hold together stops the application at start-up rather than half way through provisioning a tenant.

A permission is retired, never removed. A retired permission, and a stored permission the catalogue no longer knows because it was removed from code against that rule, both grant nothing: they are not live. A role may keep them; nothing adds them anew.

Some permissions manage access: they give power over other people's access, and a role holding one is given and taken away only by a seat that holds it there, while the catalogue keeps them contained ([`ContainAccessManagingPermissions`](#tenancycatalogue)). Tenancy's own permissions do, all but [`TenancyPermissions.HistoryView`](#tenancypermissions), which only reads; the application marks others where they are declared ([`Permission.ManagesAccess`](#managesaccess)) or in [`ApplicationCatalogue.AccessManagingPermissions`](#applicationcatalogue). A permission that is not live manages nothing.

| Member | Summary |
|---|---|
| `IReadOnlyList<Permission> Permissions { get; }` | Every permission, retired ones included: Tenancy's, the application's and the contributions', by module, order and permission. [`Permission.ManagesAccess`](#managesaccess) is set on every permission that is marked, where it is declared or by the application. |
| `IReadOnlyList<string> LivePermissions { get; }` | Every permission that is declared and not retired, in ordinal order. |
| `IReadOnlyList<string> AccessManagingPermissions { get; }` | Every live permission that manages access, in ordinal order: marked where it is declared, or by the application in [`ApplicationCatalogue.AccessManagingPermissions`](#applicationcatalogue). |
| `IReadOnlyList<StarterRole> StarterRoles { get; }` | The starter roles as built, their permissions expanded. An administrators' starter role that lists no permissions holds [`LivePermissions`](#tenancycatalogue); one that lists permissions holds those, as any other starter role does. When the application declares no administrators' starter role, [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators) comes first, holding [`LivePermissions`](#tenancycatalogue). |
| `bool HasDefaultAdministrators { get; }` | Whether the application declared no administrators' starter role, so that [`StarterRoles`](#tenancycatalogue) holds [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), added by [`Build`](#buildapplicationcatalogue-ienumerablepermission). The starter role of that permission is then the package's, named in the languages the package ships; otherwise every starter role is the application's. |
| `bool ContainAccessManagingPermissions { get; }` | Whether a seat hands on the permissions of [`AccessManagingPermissions`](#tenancycatalogue) only where it holds them itself, as the application says in [`ApplicationCatalogue.ContainAccessManagingPermissions`](#containaccessmanagingpermissions): on unless it turns it off. The services ask it before every rule of containment, and the export writes it into the database's access files with the rest of the catalogue. It changes which permissions are marked in nothing: [`AccessManagingPermissions`](#tenancycatalogue) and [`ManagesAccess`](#managesaccessstring) answer the same either way. |
| `IReadOnlyList<SeatKind> SeatKinds { get; }` | The kinds of seat the tenants have, in the order the application lists them in [`ApplicationCatalogue.SeatKinds`](#applicationcatalogue): [`SeatKind.Member`](entity-framework.md#seatkind) alone when it lists none. Exactly one kind inside the organization has [`SeatKind.IsDefault`](entity-framework.md#seatkind) set, the one the application marks, or its only kind inside the organization. |
| `SeatKind DefaultSeatKind { get; }` | The kind a seat added or invited without a kind gets: one inside the organization. |
| `bool NarrowOutsideSeats { get; }` | Whether a seat outside the organization reads only its own seats and its tenant, as the application says in [`ApplicationCatalogue.NarrowOutsideSeats`](#applicationcatalogue): on unless it turns it off. The services' reads ask it, and the export writes it into the database's access files. |
| `IReadOnlyList<string> HoldersShown { get; }` | The permissions whose holders every seat of the organization may see, in ordinal order, as the application lists them in [`ApplicationCatalogue.HoldersShown`](#applicationcatalogue): none when it lists none. `SeatService.HoldersAsync` answers these alone, and the export writes them into the database's access files. |
| `IReadOnlyList<SeatLicence> SeatLicences { get; }` | The licences of the kinds of seat, in the order the application lists them in [`ApplicationCatalogue.SeatLicences`](#applicationcatalogue): none when it lists none. |
| [`LicenceOf(string, string?)`](#licenceofstring-string) | The licence of a seat: the one it stores, or the default licence of its kind when it stores none or one that the catalogue no longer has. |
| [`LicenceAllows(string, string?, string)`](#licenceallowsstring-string-string) | Whether the licence of a seat allows `permission`. |
| [`LicencesLimit(string, string)`](#licenceslimitstring-string) | Whether a licence can keep `permission` from seats of `kind`: the kind has licences, and the permission has another class than `PermissionAction.View`. |
| [`IsTenantWide(string)`](#istenantwidestring) | Whether the services ask `permission` for the whole tenant only ([`Permission.TenantWide`](#permission)). |
| [`Build(IEnumerable<Permission>)`](#buildienumerablepermission) | Builds the catalogue of an application that adds nothing to it, from the modules' contributions alone, as the registration does when `TenancyOptions.Catalogue` is not set: Tenancy's permissions, the modules' permissions, and [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators) as the one starter role. |
| [`Build(ApplicationCatalogue, IEnumerable<Permission>)`](#buildapplicationcatalogue-ienumerablepermission) | Builds the catalogue from the application's part and the modules' contributions, and checks it as a whole. |
| [`IsInOrganization(string)`](#isinorganizationstring) | Whether a seat of `kind` is inside the organization. |
| [`Knows(string)`](#knowsstring) | Whether the catalogue declares `permission`, retired or not. |
| [`IsLive(string)`](#islivestring) | Whether `permission` is declared and not retired. |
| [`ManagesAccess(string)`](#managesaccessstring) | Whether `permission` manages access: it is declared, not retired, and marked, where it is declared or by the application. |
| [`AccessManagingPermissionsOf(RoleFacts)`](#accessmanagingpermissionsofrolefacts) | The permissions of a role that manage access, each once, in ordinal order: none for an archived role, which grants nothing, and none that are not live. |
| [`Expand(IEnumerable<string>)`](#expandienumerablestring) | The permissions a role made of `permissions` grants: trimmed, with the live permissions each one implies added, distinct, in ordinal order. |
| [`IsFor(RoleAudience, string, IReadOnlyList<string>?)`](#isforroleaudience-string-ireadonlyliststring) | Whether a role with the audience `audience` may hold `permission`. |
| [`PermissionsFor(RoleAudience, IReadOnlyList<string>?)`](#permissionsforroleaudience-ireadonlyliststring) | The live permissions that a role with the audience `audience` can hold, in the order of [`Permissions`](#tenancycatalogue). |
| [`ExpandFor(RoleAudience, IEnumerable<string>, IReadOnlyList<string>?)`](#expandforroleaudience-ienumerablestring-ireadonlyliststring) | The permissions a role with the audience `audience` made of `permissions` grants, as [`Expand`](#expandienumerablestring) returns them. |
| [`StarterRolesFor(TenantShape)`](#starterrolesfortenantshape) | The starter roles a newly provisioned tenant of `shape` gets a copy of, in their order: those seeded on provision whose [`StarterRole.SeededFor`](#starterrole) is that shape or every shape. |
| [`AdministratorStarterRoleFor(TenantShape)`](#administratorstarterrolefortenantshape) | The starter role the first administrator of a tenant of `shape` is granted: the application's, or [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators) when it declares none. |
| [`RequireAskable(string)`](#requireaskablestring) | Checks a permission that code is about to ask about. |

#### `LicenceOf(string, string?)`

```csharp
public SeatLicence? LicenceOf(string kind, string? licence)
```

The licence of a seat: the one it stores, or the default licence of its kind when it stores none or one that the catalogue no longer has. `null` for a kind without licences.

**Parameters**

- `kind`: The kind, as the seat stores it.
- `licence`: The name of the licence, as the seat stores it, or `null`.

#### `LicenceAllows(string, string?, string)`

```csharp
public bool LicenceAllows(string kind, string? licence, string permission)
```

Whether the licence of a seat allows `permission`. It does for a kind without licences. A licence allows no permission that the catalogue does not know.

**Parameters**

- `kind`: The kind, as the seat stores it.
- `licence`: The name of the licence, as the seat stores it, or `null`.
- `permission`: The permission.

#### `LicencesLimit(string, string)`

```csharp
public bool LicencesLimit(string kind, string permission)
```

Whether a licence can keep `permission` from seats of `kind`: the kind has licences, and the permission has another class than `PermissionAction.View`.

**Parameters**

- `kind`: The kind.
- `permission`: The permission.

#### `IsTenantWide(string)`

```csharp
public bool IsTenantWide(string permission)
```

Whether the services ask `permission` for the whole tenant only ([`Permission.TenantWide`](#permission)). A permission the catalogue does not know is not.

#### `Build(IEnumerable<Permission>)`

```csharp
public static TenancyCatalogue Build(IEnumerable<Permission> contributed)
```

Builds the catalogue of an application that adds nothing to it, from the modules' contributions alone, as the registration does when `TenancyOptions.Catalogue` is not set: Tenancy's permissions, the modules' permissions, and [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators) as the one starter role. What an export that runs without the registration builds the same catalogue with: `TenancyCatalogue.Build(TenancyPermissionsOfModules.All)`, the list Tenancy's generator writes into a project that composes the modules, from the lists they mark with `TenancyPermissionsAttribute`.

**Parameters**

- `contributed`: The permissions the modules contribute.

**Exceptions**

- [`TenancyCatalogueException`](#tenancycatalogueexception): Something does not hold together; every problem found is listed.

#### `Build(ApplicationCatalogue, IEnumerable<Permission>)`

```csharp
public static TenancyCatalogue Build(
    ApplicationCatalogue application,
    IEnumerable<Permission> contributed)
```

Builds the catalogue from the application's part and the modules' contributions, and checks it as a whole. An application that declares no administrators' starter role gets [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), for every shape.

**Parameters**

- `application`: The application's starter roles, permissions and marks. An application that adds none builds with [`Build`](#buildienumerablepermission), which passes `new ApplicationCatalogue()`.
- `contributed`: The permissions the modules contribute: in an export, `TenancyPermissionsOfModules.All`, which Tenancy's generator writes into a project that composes the modules, as the host registers them.

**Exceptions**

- [`TenancyCatalogueException`](#tenancycatalogueexception): Something does not hold together; every problem found is listed.

#### `IsInOrganization(string)`

```csharp
public bool IsInOrganization(string kind)
```

Whether a seat of `kind` is inside the organization. A kind the catalogue does not know is not.

**Parameters**

- `kind`: The kind, as a seat stores it.

#### `Knows(string)`

```csharp
public bool Knows(string permission)
```

Whether the catalogue declares `permission`, retired or not.

#### `IsLive(string)`

```csharp
public bool IsLive(string permission)
```

Whether `permission` is declared and not retired. A permission the catalogue does not know is not live.

#### `ManagesAccess(string)`

```csharp
public bool ManagesAccess(string permission)
```

Whether `permission` manages access: it is declared, not retired, and marked, where it is declared or by the application. A permission the catalogue does not know manages nothing.

#### `AccessManagingPermissionsOf(RoleFacts)`

```csharp
public IReadOnlyList<string> AccessManagingPermissionsOf(RoleFacts role)
```

The permissions of a role that manage access, each once, in ordinal order: none for an archived role, which grants nothing, and none that are not live. A role manages access when this is not empty, and is then given and taken away only by a seat that holds these permissions there, while [`ContainAccessManagingPermissions`](#tenancycatalogue) is on.

**Parameters**

- `role`: What is known about the role.

#### `Expand(IEnumerable<string>)`

```csharp
public Result<IReadOnlyList<string>> Expand(IEnumerable<string> permissions)
```

The permissions a role made of `permissions` grants: trimmed, with the live permissions each one implies added, distinct, in ordinal order.

**Parameters**

- `permissions`: The permissions asked for.

**Returns**: The permissions, or `Tenancy.Role.Permission-Unknown` with the offending permissions in `Permissions` for a permission the catalogue does not know or has retired.

#### `IsFor(RoleAudience, string, IReadOnlyList<string>?)`

```csharp
public bool IsFor(RoleAudience audience, string permission, IReadOnlyList<string>? kinds = null)
```

Whether a role with the audience `audience` may hold `permission`. A role with [`RoleAudience.Resource`](aggregates.md#roleaudience) or [`RoleAudience.Outside`](aggregates.md#roleaudience) holds no permission of Tenancy and none that is asked for the whole tenant ([`Permission.TenantWide`](#permission)). A role with [`RoleAudience.Organization`](aggregates.md#roleaudience) may hold every permission.

A role with [`RoleAudience.Outside`](aggregates.md#roleaudience) holds only a permission that its seats may hold ([`Permission.Kinds`](#permission)). Every kind in `kinds` must be allowed to hold the permission. Without `kinds`, one kind outside the organization is enough.

**Parameters**

- `audience`: The audience of the role.
- `permission`: The permission.
- `kinds`: The kinds of seat that the role is for. A role with kinds has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience).

#### `PermissionsFor(RoleAudience, IReadOnlyList<string>?)`

```csharp
public IReadOnlyList<Permission> PermissionsFor(
    RoleAudience audience,
    IReadOnlyList<string>? kinds = null)
```

The live permissions that a role with the audience `audience` can hold, in the order of [`Permissions`](#tenancycatalogue). A role screen shows this list.

```csharp
var choices = catalogue.PermissionsFor(RoleAudience.Outside, [HarborSeatKinds.Contractor]);
```

**Parameters**

- `audience`: The audience of the role.
- `kinds`: The kinds of seat that the role is for, or `null`.

#### `ExpandFor(RoleAudience, IEnumerable<string>, IReadOnlyList<string>?)`

```csharp
public Result<IReadOnlyList<string>> ExpandFor(
    RoleAudience audience,
    IEnumerable<string> permissions,
    IReadOnlyList<string>? kinds = null)
```

The permissions a role with the audience `audience` made of `permissions` grants, as [`Expand`](#expandienumerablestring) returns them.

**Parameters**

- `audience`: The audience of the role.
- `permissions`: The permissions asked for.
- `kinds`: The kinds of seat that the role is for. A role with kinds has the audience [`RoleAudience.Outside`](aggregates.md#roleaudience).

**Returns**: The permissions, `Tenancy.Role.Permission-Unknown`, `Tenancy.Role.Permission-NotForResource` with the offending permissions in `Permissions` for a permission that a role with this audience does not hold, or `Tenancy.Role.Permission-NotForKind` for a permission that the seats of the role may not hold.

#### `StarterRolesFor(TenantShape)`

```csharp
public IEnumerable<StarterRole> StarterRolesFor(TenantShape shape)
```

The starter roles a newly provisioned tenant of `shape` gets a copy of, in their order: those seeded on provision whose [`StarterRole.SeededFor`](#starterrole) is that shape or every shape.

#### `AdministratorStarterRoleFor(TenantShape)`

```csharp
public StarterRole AdministratorStarterRoleFor(TenantShape shape)
```

The starter role the first administrator of a tenant of `shape` is granted: the application's, or [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators) when it declares none.

#### `RequireAskable(string)`

```csharp
public void RequireAskable(string permission)
```

Checks a permission that code is about to ask about. A permission the catalogue does not know is a mistake in code, not something a caller did, so it is an `ArgumentException` rather than a refusal: a typo, or a module's permission that never reached the catalogue, which the message names the cure of. A retired permission may be asked about, and holds nowhere.

**Exceptions**

- `ArgumentException`: The catalogue does not know `permission`.

### `TenancyPermissions`

```csharp
public static class TenancyPermissions
```

Tenancy's own permissions. They are always in the catalogue, and no other module may declare a permission under `tenancy.`.

A permission held at the root holds for the whole tenant; a permission held at a unit holds for that unit and every unit below it. The permissions that manage the tenant itself (settings, adding seats, roles) are asked for at the root.

Every one of them but [`HistoryView`](#tenancypermissions), [`SeatsInvite`](#tenancypermissions) and [`ExternalsInvite`](#tenancypermissions) manages access: a role holding one is given only by a seat that holds it there. Reading what happened changes nobody's rights. An invitation inside the organization offers a role only as [`GrantsManage`](#tenancypermissions) gives it. A seat outside the organization holds no organization role. So those three permissions are given like any other.

| Member | Summary |
|---|---|
| `SettingsManage = "tenancy.settings.manage"` | The tenant's own settings: its name, and its shape. Asked for the whole tenant. |
| `UnitsManage = "tenancy.units.manage"` | Change the tree below a unit: new units, names, parents and archiving. Asked for at a unit, and for a move at both parents. A move gives the mover no permission it lacks at the unit, and none for longer than it holds it there, and gives or takes away from anyone a permission that manages access only when the mover holds it at the unit for at least as long as that grant runs. |
| `SeatsManage = "tenancy.seats.manage"` | Add seats and suspend, reactivate or deactivate them, asked for the whole tenant; place a seat in a unit, withdraw it or make a placement primary, asked for at the unit. A seat that holds a role that manages access is suspended, reactivated or deactivated only by a seat that also holds that role's permissions that do, where and for as long as the seat holds them. |
| `SeatsInvite = "tenancy.seats.invite"` | Invite a person into the organization at a unit, with a role there, asked for the whole tenant, as adding a seat is; the role is given as [`GrantsManage`](#tenancypermissions) gives it at that unit. List and cancel the open invitations at a unit, asked for at the unit. [`SeatsManage`](#tenancypermissions) implies it, so a seat that manages seats also invites. A role that holds this permission and not [`SeatsManage`](#tenancypermissions) invites people without suspending or deactivating anyone. It manages no access, so a role that holds it is given like any other. |
| `GrantsManage = "tenancy.grants.manage"` | Give seats organization roles at a unit and take them away. Asked for at the unit. Holding it is enough to give roles: its holder gives any role that manages no access to a seat placed there or below without holding the role's permissions, and to itself for no longer than it holds this permission. A role that manages access it gives only while holding there each of its permissions that do, and never to itself. |
| `RolesManage = "tenancy.roles.manage"` | The tenant's roles: new ones, their names, their permissions and archiving. Asked for the whole tenant. |
| `ResourceRolesCreate = "tenancy.roles.create-for-resource"` | Make a role for one resource, such as a workshop (`RoleService.CreateForResourceAsync`). The service checks the permission for the whole tenant. A seat with [`RolesManage`](#tenancypermissions) can also make a role for one resource. A seat with only `tenancy.roles.create-for-resource` can make a role and cannot change a role. The permission manages no access, because the new role holds no permission of Tenancy and a member gets the role from a seat that manages the members of the resource. |
| `HistoryView = "tenancy.history.view"` | Read the tenant's access history: which seat, role, grant or unit changed, when, and who changed it. Asked for the whole tenant. It manages no access, so a role that holds it is given like any other; an administrators' starter role that lists its permissions holds it, as it holds every permission of Tenancy's. |
| `ExternalsInvite = "tenancy.externals.invite"` | Invite a person from outside the organization, as a seat of a kind outside it. Asked for at a unit: the invitation keeps the unit it was issued at, and the seat it makes is placed nowhere and holds no organization role. It manages no access, so a role that holds it is given like any other. |
| `AdministratorPermission = "tenancy.roles.manage"` | The permission that makes a seat an administrator: whoever manages roles can give themselves any permission, so that is the permission the last-administrator rule counts. |
| `Module = "Tenancy"` | The module Tenancy's permissions are listed under. |
| `static IReadOnlyList<Permission> All { get; }` | Tenancy's permissions, as the catalogue lists them. |

### `TenancyStarterRoles`

```csharp
public static class TenancyStarterRoles
```

Tenancy's own starter role, which the catalogue adds when the application declares no administrators' starter role.

A tenant cannot start without one: the first seat is granted the administrators' role, and it is that role that holds the permissions to manage access, so somebody can give the next role. Every application needs such a starter role, and most need nothing more of it than every permission, so the application need not declare it. Once it declares an administrators' starter role of its own, for any shape, it declares them for every shape, and this one is not added.

| Member | Summary |
|---|---|
| `DefaultAdministratorsKey = "administrator"` | The permission of [`DefaultAdministrators`](#defaultadministrators): the starter role its roles remember they came from, and what `TenantToProvision.RoleIds` names it by. |
| [`DefaultAdministrators`](#defaultadministrators) | The administrators' starter role [`TenancyCatalogue.Build`](#buildapplicationcatalogue-ienumerablepermission) adds when the application declares none: named "Administrator", seeded for every shape on provision and listed first. |

#### `DefaultAdministrators`

```csharp
public static StarterRole DefaultAdministrators { get; }
```

The administrators' starter role [`TenancyCatalogue.Build`](#buildapplicationcatalogue-ienumerablepermission) adds when the application declares none: named "Administrator", seeded for every shape on provision and listed first. It lists no permissions, so the role made from it holds every live permission of the catalogue as built, as an administrators' starter role of the application's own that lists none does. A permission a module declares later is the starter role's too: a tenant provisioned after that gets it with the role, and a role made from the starter role before gets it when the host syncs the starter roles (`services.SyncStarterRoles()`).

Its name and description come in English and in Dutch, the languages the package ships: a tenant provisioned in Dutch gets a role called "Beheerder". An application's [`IStarterRoleTexts`](#istarterroletexts) is asked first, by this permission, so it names the role in any language, Dutch included.

### `IStarterRoleTexts`

```csharp
public interface IStarterRoleTexts
```

A starter role's name and description in one language, for the roles a tenant is given from the starter roles.

The catalogue declares each starter role once, with one name and one description. A tenant that works in another language should not get its roles named in the catalogue's, so the services ask this when they make a role from a starter role: when a tenant is provisioned with a `Language`, and when a change of shape copies the starter roles the tenant has no copy of yet. The texts are chosen once. From then on the role is the tenant's own, renamed like any other, and a later change of the tenant's language changes no role.

The application implements it over its own resources and registers it; without a language a role gets the catalogue's texts, and so it does without one registered, the default administrators' starter role apart (below).

[`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), which the catalogue adds when the application declares no administrators' starter role, is asked for like any starter role, by [`TenancyStarterRoles.DefaultAdministratorsKey`](#tenancystarterroles). Where this answers `null` for it, or none is registered, its role gets the package's own texts in the language: English and Dutch ship with the package, and any other language gets the English.

```csharp
public sealed class ShopStarterRoleTexts(IStringLocalizer<ShopStarterRoles> texts) : IStarterRoleTexts
{
    public (string Name, string Description)? For(StarterRole starterRole, CultureInfo culture)
    {
        using (CultureScope.Use(culture))
        {
            var name = texts[starterRole.Key + ".name"];
            return name.ResourceNotFound ? null : (name.Value, texts[starterRole.Key + ".description"].Value);
        }
    }
}

services.AddSingleton<IStarterRoleTexts, ShopStarterRoleTexts>();
```

| Member | Summary |
|---|---|
| [`For(StarterRole, CultureInfo)`](#forstarterrole-cultureinfo) | The texts of `starterRole` in `culture`, or `null` to keep the catalogue's own; for [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), to keep the package's, in English or Dutch. |

#### `For(StarterRole, CultureInfo)`

```csharp
(string Name, string Description)? For(StarterRole starterRole, CultureInfo culture)
```

The texts of `starterRole` in `culture`, or `null` to keep the catalogue's own; for [`TenancyStarterRoles.DefaultAdministrators`](#defaultadministrators), to keep the package's, in English or Dutch.

What comes back is checked like any role's name and description: a name that is blank or too long is refused with `Tenancy.Name-Invalid`, and one another role of the tenant has already, ignoring case, with `Tenancy.Role.Name-Taken`. A tenant holds a copy of every starter role seeded for its shape, and a flat tenant that turns hierarchical is given the starter roles seeded for a hierarchical one next to them, so every starter role needs a name of its own in every language.

**Parameters**

- `starterRole`: The starter role a role is being made from, as the catalogue built it.
- `culture`: The language the role is for: the tenant's.

### `PermissionContribution`

```csharp
public sealed class PermissionContribution
```

Permissions added to the catalogue besides the application's own, so a module that owns permissions declares them next to the code that asks for them rather than in the application's catalogue: the host's `AddTenancyPermissionsOfModules()` adds every module's list as one, and `AddTenancyPermissions` a list by hand. Contributions add up.

| Member | Summary |
|---|---|
| [`PermissionContribution(IEnumerable<Permission>)`](#permissioncontributionienumerablepermission) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<Permission> Permissions { get; }` | The permissions. |

#### `PermissionContribution(IEnumerable<Permission>)`

```csharp
public PermissionContribution(IEnumerable<Permission> permissions)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `permissions`: The permissions.

### `TenancyCatalogueAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class TenancyCatalogueAttribute : Attribute
```

Marks the application's part of the catalogue, the one it hands Tenancy as `TenancyOptions.Catalogue`, so the program that exports the database's policies writes them from the same catalogue:

```csharp
public static class ShopCatalogue
{
    [TenancyCatalogue]
    public static ApplicationCatalogue Application { get; } = new(
        StarterRoles: [new StarterRole("viewer", "Viewer", "Looks at the orders", [ShopPermissions.OrdersView])]);
}
```

Tenancy on Postgres writes its functions, policies and triggers into every application that references it, from the catalogue the application runs with: its marks decide which roles manage access, and so which grants the policies contain, and its starter roles which roles a settings manager may add. The export runs before the application starts, so it builds that catalogue itself, as the host's registration does: this part, with the permissions of every module the exporting project references, every list marked `TenancyPermissionsAttribute`. An application that marks nothing gets what an application that leaves `TenancyOptions.Catalogue` unset gets: `new ApplicationCatalogue()`, Tenancy's permissions and the modules' and the default administrators' starter role.

The member is a static property or field of type [`ApplicationCatalogue`](#applicationcatalogue), readable from the project that runs the export, which references the project that declares it: in a library it is public, in public types, which that library's own build checks (DDD00070), since the exporting project does not see it otherwise. One member is marked in all of them: the export cannot choose between two, and reports them, as it does one of another type (DDD00071).

### `TenancyCatalogueException`

```csharp
public sealed class TenancyCatalogueException : InvalidOperationException
```

Thrown by [`TenancyCatalogue.Build`](#buildapplicationcatalogue-ienumerablepermission) when the catalogue does not hold together. Every problem found is reported at once, so one start-up shows all of them.

| Member | Summary |
|---|---|
| [`TenancyCatalogueException(IReadOnlyList<string>)`](#tenancycatalogueexceptionireadonlyliststring) | Reports `problems`. |
| `IReadOnlyList<string> Problems { get; }` | Everything that is wrong, one sentence each. |

#### `TenancyCatalogueException(IReadOnlyList<string>)`

```csharp
public TenancyCatalogueException(IReadOnlyList<string> problems)
```

Reports `problems`.

**Parameters**

- `problems`: Everything that is wrong, one sentence each.

### `SeatLicence`

```csharp
public sealed record SeatLicence
```

One licence for a kind of seat outside the organization, as the application lists it in [`ApplicationCatalogue.SeatLicences`](#applicationcatalogue). The licence of a seat limits the classes of action (`PermissionAction`) that the roles of the seat give.

```csharp
SeatLicences:
[
    new(HarborSeatKinds.Stakeholder, "free", [PermissionAction.Approve], IsDefault: true),
    new(HarborSeatKinds.Stakeholder, "paid", [PermissionAction.Approve, PermissionAction.Work]),
]
```

| Member | Summary |
|---|---|
| `MaxNameLength = 64` | The longest name of a licence. |
| [`SeatLicence(string, string, IReadOnlyList<PermissionAction>, bool)`](#seatlicencestring-string-ireadonlylistpermissionaction-bool) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Kind { get; init; }` | The kind of seat that the licence is for, by its value. |
| `string Name { get; init; }` | The name that a seat stores (`Seat.Licence`): lowercase letters, digits and dashes, starting with a letter, at most [`MaxNameLength`](#seatlicence) characters. The name is unique for the kind. |
| `IReadOnlyList<PermissionAction> Actions { get; init; }` | The classes of action that the licence allows besides `PermissionAction.View`, which every licence allows. |
| `bool IsDefault { get; init; }` | Whether a seat without a stored licence has this licence. A seat whose stored licence is no longer in the catalogue has this licence too. Each kind with licences has one default licence. |
| [`Allows(PermissionAction)`](#allowspermissionaction) | Whether the licence allows a permission of the class `action`. |

#### `SeatLicence(string, string, IReadOnlyList<PermissionAction>, bool)`

```csharp
public SeatLicence(
    string Kind,
    string Name,
    IReadOnlyList<PermissionAction> Actions,
    bool IsDefault = false)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Kind`: The kind of seat that the licence is for, by its value.
- `Name`: The name that a seat stores (`Seat.Licence`): lowercase letters, digits and dashes, starting with a letter, at most [`MaxNameLength`](#seatlicence) characters. The name is unique for the kind.
- `Actions`: The classes of action that the licence allows besides `PermissionAction.View`, which every licence allows.
- `IsDefault`: Whether a seat without a stored licence has this licence. A seat whose stored licence is no longer in the catalogue has this licence too. Each kind with licences has one default licence.

#### `Allows(PermissionAction)`

```csharp
public bool Allows(PermissionAction action)
```

Whether the licence allows a permission of the class `action`.

**Parameters**

- `action`: The class of the permission.

## Starter roles

Namespace `DTS.Tenancy`.

### `IStarterRoleSync`

```csharp
public interface IStarterRoleSync
```

Brings every tenant's roles up to the starter roles they were made from: the service behind `services.SyncStarterRoles()`, for a host that runs it itself, from a deployment step or an operator's endpoint.

```csharp
var report = await services.GetRequiredService<IStarterRoleSync>().SyncAsync(cancellationToken);
```

It visits the active and the suspended tenants, one after the other, and in each runs `RoleService.FollowStarterRolesAsync` as Tenancy's system work in that tenant: it begins that work itself, so whoever calls it needs no caller of its own, and what it may do in a tenant is what system work there may. The events it raises name the system as who made the change. Each tenant is a unit of work of its own: a tenant whose sync fails is named in the report and left for the next run, and the others go on. A tenant another run changed at the same moment is tried again, and then finds nothing left to change.

After Tenancy's own roles, it runs every registered [`ITenantStarterRoles`](#itenantstarterroles) in the tenant, as system work there, each in a scope of its own: another module's starter roles, Membership's for a board say. A failure of one is that tenant's, and goes into the report. The others go on. A host on other storage runs them with [`TenantStarterRolesRun.RunAsync`](#runasynciservicescopefactory-cancellationtoken).

Tenancy's storage package registers it with `AddTenancy`; a host on other storage registers its own.

| Member | Summary |
|---|---|
| [`SyncAsync(CancellationToken)`](#syncasynccancellationtoken) | Makes every role of every active or suspended tenant follow the starter role it was made from, and runs every [`ITenantStarterRoles`](#itenantstarterroles) there. |

#### `SyncAsync(CancellationToken)`

```csharp
Task<StarterRoleSyncReport> SyncAsync(CancellationToken cancellationToken)
```

Makes every role of every active or suspended tenant follow the starter role it was made from, and runs every [`ITenantStarterRoles`](#itenantstarterroles) there.

**Parameters**

- `cancellationToken`: Cancels the work, between two tenants or inside one.

**Returns**: What it did, counted over the tenants, with every tenant it could not sync.

### `ITenantStarterRoles`

```csharp
public interface ITenantStarterRoles
```

The starter roles of another module in the tenant the current work acts in. Tenancy knows nothing of that module. The module registers one of these, and `TenantService.ProvisionAsync` and [`IStarterRoleSync`](#istarterrolesync) run every one that is registered. Membership's generator writes it for a member class whose roles are kept per resource, and `AddBoardMembershipWithTenancy` registers it, so an application writes none for its boards.

```csharp
public sealed class ReportTemplateStarterRoles(ReportRoles roles, TenancyAccessManager access) : ITenantStarterRoles
{
    public async Task<TenantStarterRolesFollowed> FollowAsync(CancellationToken cancellationToken)
    {
        var made = await roles.MakeMissingAsync(access.CurrentTenant.Id, cancellationToken);
        return new TenantStarterRolesFollowed(made, RolesChanged: 0, RolesWithoutTheirStarterRole: 0);
    }
}
```

Register it per scope, and take what it needs from the scope: `services.TryAddEnumerable(ServiceDescriptor.Scoped<ITenantStarterRoles, ReportTemplateStarterRoles>())`. Each one runs as system work in the tenant, in a scope of its own that begins after that system work, so a context it takes from the scope runs as that work. It must make what is missing and change what has to change, and save only when something changed, because it runs again at every start of the host.

It runs in another save than the tenant's. A module has its own context, so the tenant is saved first. A failure in one of these does not fail `ProvisionAsync`. It is logged as an error, and the next `services.SyncStarterRoles()` runs it again.

| Member | Summary |
|---|---|
| [`FollowAsync(CancellationToken)`](#followasynccancellationtoken) | Makes the starter roles the current tenant lacks, and makes the rest follow their starter roles. |

#### `FollowAsync(CancellationToken)`

```csharp
Task<TenantStarterRolesFollowed> FollowAsync(CancellationToken cancellationToken)
```

Makes the starter roles the current tenant lacks, and makes the rest follow their starter roles.

**Parameters**

- `cancellationToken`: Cancels the work.

**Returns**: How many roles it made, how many changed, and how many have no starter role any more.

### `StarterRoleSyncReport`

```csharp
public sealed record StarterRoleSyncReport
```

What a sync of the starter roles did ([`IStarterRoleSync`](#istarterrolesync)), counted over every tenant it visited, Tenancy's own roles and the roles of every [`ITenantStarterRoles`](#itenantstarterroles) together. Which of Tenancy's roles gained or lost which permission is on the events it raised, one per role that changed.

| Member | Summary |
|---|---|
| [`StarterRoleSyncReport(int, int, int, int, int, int, IReadOnlyList<(string Tenant, Exception Error)>)`](#starterrolesyncreportint-int-int-int-int-int-ireadonlyliststring-tenant-exception-error) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int Tenants { get; init; }` | How many tenants it visited. |
| `int RolesMade { get; init; }` | How many roles Tenancy and the other modules made from a starter role that the tenant had no copy of. |
| `int RolesChanged { get; init; }` | How many roles gained or lost a permission. |
| `int RolesKeptForAnAdministrator { get; init; }` | How many roles it left as they were, because following their starter role would leave a tenant without an administrator. |
| `int RolesWithoutTheirStarterRole { get; init; }` | How many roles were made from a starter role that is no longer declared, and kept their permissions. |
| `int StarterRolesWithTakenName { get; init; }` | How many of Tenancy's starter roles the sync did not make in a tenant, because another role of the tenant has the name. |
| `IReadOnlyList<(string Tenant, Exception Error)> Failed { get; init; }` | Each tenant it could not sync, by its id, with what went wrong; the next run tries it again. A tenant is named once for each part that failed: Tenancy's own roles, and each [`ITenantStarterRoles`](#itenantstarterroles). |
| `bool Succeeded { get; }` | Whether every tenant was synced. |

#### `StarterRoleSyncReport(int, int, int, int, int, int, IReadOnlyList<(string Tenant, Exception Error)>)`

```csharp
public StarterRoleSyncReport(
    int Tenants,
    int RolesMade,
    int RolesChanged,
    int RolesKeptForAnAdministrator,
    int RolesWithoutTheirStarterRole,
    int StarterRolesWithTakenName,
    IReadOnlyList<(string Tenant, Exception Error)> Failed)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenants`: How many tenants it visited.
- `RolesMade`: How many roles Tenancy and the other modules made from a starter role that the tenant had no copy of.
- `RolesChanged`: How many roles gained or lost a permission.
- `RolesKeptForAnAdministrator`: How many roles it left as they were, because following their starter role would leave a tenant without an administrator.
- `RolesWithoutTheirStarterRole`: How many roles were made from a starter role that is no longer declared, and kept their permissions.
- `StarterRolesWithTakenName`: How many of Tenancy's starter roles the sync did not make in a tenant, because another role of the tenant has the name.
- `Failed`: Each tenant it could not sync, by its id, with what went wrong; the next run tries it again. A tenant is named once for each part that failed: Tenancy's own roles, and each [`ITenantStarterRoles`](#itenantstarterroles).

### `TenantStarterRolesFollowed`

```csharp
public sealed record TenantStarterRolesFollowed
```

What one [`ITenantStarterRoles`](#itenantstarterroles) did in one tenant.

| Member | Summary |
|---|---|
| [`TenantStarterRolesFollowed(int, int, int)`](#tenantstarterrolesfollowedint-int-int) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int RolesMade { get; init; }` | How many roles the module made from a starter role that the tenant had no copy of. |
| `int RolesChanged { get; init; }` | How many roles gained or lost a permission. |
| `int RolesWithoutTheirStarterRole { get; init; }` | How many roles were made from a starter role that is no longer declared, and kept their permissions. |

#### `TenantStarterRolesFollowed(int, int, int)`

```csharp
public TenantStarterRolesFollowed(int RolesMade, int RolesChanged, int RolesWithoutTheirStarterRole)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `RolesMade`: How many roles the module made from a starter role that the tenant had no copy of.
- `RolesChanged`: How many roles gained or lost a permission.
- `RolesWithoutTheirStarterRole`: How many roles were made from a starter role that is no longer declared, and kept their permissions.

### `TenantStarterRolesRun`

```csharp
public sealed record TenantStarterRolesRun
```

What running every [`ITenantStarterRoles`](#itenantstarterroles) did in one tenant ([`RunAsync`](#runasynciservicescopefactory-cancellationtoken)), added up. Tenancy's [`IStarterRoleSync`](#istarterrolesync) and `TenantService.ProvisionAsync` run them this way, and so does a host on other storage that registers its own [`IStarterRoleSync`](#istarterrolesync).

| Member | Summary |
|---|---|
| [`TenantStarterRolesRun(int, int, int, IReadOnlyList<Exception>)`](#tenantstarterrolesrunint-int-int-ireadonlylistexception) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int RolesMade { get; init; }` | How many roles were made from a starter role the tenant lacked. |
| `int RolesChanged { get; init; }` | How many roles gained or lost a permission. |
| `int RolesWithoutTheirStarterRole { get; init; }` | How many roles were made from a starter role that is no longer declared, and kept their permissions. |
| `IReadOnlyList<Exception> Failed { get; init; }` | What went wrong in each one that failed. The others ran all the same. |
| [`RunAsync(IServiceScopeFactory, CancellationToken)`](#runasynciservicescopefactory-cancellationtoken) | Runs every [`ITenantStarterRoles`](#itenantstarterroles) that is registered, for the tenant the current work acts in. |

#### `TenantStarterRolesRun(int, int, int, IReadOnlyList<Exception>)`

```csharp
public TenantStarterRolesRun(
    int RolesMade,
    int RolesChanged,
    int RolesWithoutTheirStarterRole,
    IReadOnlyList<Exception> Failed)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `RolesMade`: How many roles were made from a starter role the tenant lacked.
- `RolesChanged`: How many roles gained or lost a permission.
- `RolesWithoutTheirStarterRole`: How many roles were made from a starter role that is no longer declared, and kept their permissions.
- `Failed`: What went wrong in each one that failed. The others ran all the same.

#### `RunAsync(IServiceScopeFactory, CancellationToken)`

```csharp
public static Task<TenantStarterRolesRun> RunAsync(
    IServiceScopeFactory scopes,
    CancellationToken cancellationToken)
```

Runs every [`ITenantStarterRoles`](#itenantstarterroles) that is registered, for the tenant the current work acts in. Begin that work first, `access.BeginSystemIn(tenant)`. Each one runs in a scope of its own, made here, so a context it takes from that scope runs as that work. A failure of one is kept in [`Failed`](#tenantstarterrolesrun), and the others go on. A row another run changed between the reading and the save is read again, up to three times. A registration that cannot be made is kept in [`Failed`](#tenantstarterrolesrun) too, and ends the run, because the others cannot be told from it.

**Parameters**

- `scopes`: Makes the scopes.
- `cancellationToken`: Cancels the work, between two of them or inside one.

**Returns**: What they did, added up.

**Exceptions**

- `OperationCanceledException`: `cancellationToken` was cancelled.
