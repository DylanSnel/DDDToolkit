---
title: "Tenancy: roles and permissions"
sidebar_label: Roles and permissions
---

# Tenancy: roles and permissions

What a tenant's roles contain, where roles come from, and who may give them. Read this page when you declare
permissions, choose the roles a new tenant starts with, or decide who may give roles.

- **Permission**: one thing a caller may do, as a string such as `orders.refund`. A request requires one permission,
  and a role contains several.
- **Role**: a named set of permissions, stored per tenant. A **grant** gives a role to a **seat** (one person's place
  in one tenant) at a **unit** (a place in the tenant's organization tree).
- **Starter role**: a role that every new tenant gets a copy of (`StarterRole` in the code).

## What the catalogue is for

The **catalogue** is every permission the application knows. It combines Tenancy's permissions
(`tenancy.units.manage`), each module's permissions ([below](#declaring-a-modules-permissions)), and what your
`ApplicationCatalogue` adds. Every part of `ApplicationCatalogue` is optional:

| Part | What it sets | Default |
|---|---|---|
| `StarterRoles` | The starter roles, which shape of tenant (flat or hierarchical) gets each one, and what the first administrator holds | Tenancy's administrators' starter role only ([The administrators' starter role](#the-administrators-starter-role)) |
| `Permissions` | Permissions that belong to no module | None |
| `AccessManagingPermissions` | Permissions declared elsewhere, for example by a module, that manage access in your application | Only the permissions marked where they are declared ([Which permissions manage access](#which-permissions-manage-access)) |
| `ContainAccessManagingPermissions` | Whether a seat may give a permission that manages access only where the seat holds that permission | On ([Containment, on or off](#containment-on-or-off)) |
| `SeatKinds` | The kinds of seat, each inside or outside the organization, usually the `All` of your `[SeatKinds]` class | One kind, `member`, inside the organization ([Kinds of seat](your-module.md#kinds-of-seat)) |
| `SeatLicences` | The licences of the kinds outside the organization, which limit what the roles of a seat give | None ([Licences for outside seats](seat-licences.md)) |
| `NarrowOutsideSeats` | Whether a seat of a kind outside the organization reads only its own seats and its tenant | On ([What a seat outside the organization reads](postgres.md#what-a-seat-outside-the-organization-reads)) |

- To use no catalogue, leave `options.Catalogue` unset. Tenancy then builds `new ApplicationCatalogue()`.
- The Postgres export builds the catalogue without starting the host. It uses the part you mark `[TenancyCatalogue]`,
  or `new ApplicationCatalogue()` when you mark none ([The row access contribution](postgres.md#the-row-access-contribution)).
- A unit's kind plays no part in access. Keep the kind [on your unit class](your-module.md#the-kind-of-a-unit).
- [`ApplicationCatalogue`](reference/catalogue.md#applicationcatalogue) lists every member.

### Tenancy's permissions

Tenancy's permissions are always in the catalogue. No module may declare a permission that starts with `tenancy.`.

| Permission | Lets a seat | Held | Manages access |
|---|---|---|---|
| `tenancy.settings.manage` | Change the organization's name, and turn a flat tenant into a tree. | For the whole tenant | Yes |
| `tenancy.units.manage` | Create units below a unit, and rename, move or archive them. | At a unit | Yes |
| `tenancy.seats.manage` | Add seats, and suspend, reactivate or deactivate them, for the whole tenant. Place a seat at a unit, or withdraw it, at that unit. | For the whole tenant, or at a unit | Yes |
| `tenancy.seats.invite` | Invite a person into the organization, with a role at a unit ([Invitations](invitations.md)). `tenancy.seats.manage` implies it. | For the whole tenant; list and cancel invitations at a unit | No |
| `tenancy.grants.manage` | Give roles to seats at a unit, and take them away. | At a unit | Yes |
| `tenancy.roles.manage` | Make roles, and change their names, permissions and status. | For the whole tenant | Yes |
| `tenancy.roles.create-for-resource` | Make a role for one resource, such as a workshop ([A role for one resource](#a-role-for-one-resource)). A seat with `tenancy.roles.manage` may do so without this permission. | For the whole tenant | No |
| `tenancy.history.view` | Read the [access history](operators-and-history.md#access-history). | For the whole tenant | No |
| `tenancy.externals.invite` | Invite a person from outside the organization at a unit ([Invitations from outside the organization](invitations.md#invitations-from-outside-the-organization)). | At a unit | No |

`TenancyPermissions` has a constant for each one, such as `TenancyPermissions.ExternalsInvite`.

## Declaring a module's permissions

A module declares its permissions next to the code that requires them. Each permission is a public constant of a
static class marked `[Permissions]`. Each constant has a **level** and a `Description`. The level says where the
permission is checked. The description says what the permission lets somebody do.

**`Ordering.Application/OrderingPermissions.cs`**, in the module Ordering

```csharp
[Permissions]
public static class OrderingPermissions
{
    [AtTenant(Description = "See the orders")]
    public const string View = "orders.view";

    [AtUnit(Implies = [View], Description = "Refund an order")]
    public const string Refund = "orders.refund";
}
```

| Level | Where it is checked | Who holds it |
|---|---|---|
| `[AtTenant]` | For the whole tenant, by `TenancyAccess.AtTenant` or by `[RequiresPermission]` without a marker | A seat with a role granted at the root |
| `[AtUnit]` | At a unit, by `TenancyAccess.AtUnit` or by a request's `[AtUnit(permission)]` member. At any unit, by `TenancyAccess.AtAnyUnit` or by `[AtAnyUnit(permission)]` on a request | A seat with a role granted at that unit or above it. For any unit, a seat with a role granted at one unit or more |
| `[On<TResource>]`, [Membership's](../membership/permissions-and-roles.md#the-settings-of-a-permission) | On one resource with members | The resource's owner, its members through their roles, and a role granted at the resource's unit or above it, when the permission allows that (`FromAbove`) |

- A permission that is checked at more than one level carries each level. Put each setting on one of the levels. At
  every level the permission is in the catalogue under its module, so a role of the organization can hold it.
- A permission with only the level `[AtTenant]` gets `Permission.TenantWide` in the catalogue. A role for one resource
  cannot hold the permission ([The audience of a role](#the-audience-of-a-role)).
- `Implies` lists the permissions that come with this permission. A permission in the list can imply
  other permissions. A role with the first permission also holds those implied permissions. For example, `orders.manage` implies
  `orders.refund`, and `orders.refund` implies `orders.view`. A role with `orders.manage` then holds all three. A cycle stops the
  application at start-up. A permission with the level `[On<TResource>]` follows the rule of Membership, where
  [implication goes one step](../membership/permissions-and-roles.md#the-settings-of-a-permission).
- `Retired = true` makes the permission grant nothing. No role can receive it again, and no stored grant breaks.
  Retire a permission instead of deleting it. A permission that is declared and not retired is **live**.
- `Description` is the English text that a screen for building roles shows. Without it, the constant's
  `/// <summary>` is used. With neither, [DDD00099](../diagnostics.md#ddd00099) warns. Translate the description
  under the permission's name, in a resx that your [failure localizer](../localization.md) reads.
- [DDD00092](../diagnostics.md#ddd00092) lists the rules for the class.

### Collecting the permissions of every module

Two programs need every module's permissions. The first is the host. The second is the export, which writes the
Postgres policies without starting the host. The diagram shows where each program gets the permissions. When the two
programs disagree about a permission, follow it to find the cause. Purple: the one list that each module generates.

```mermaid
flowchart LR
    module["<b>[Permissions] classes</b><br/><small>in each module</small>"]
    declared["<b>DeclaredPermissions.All</b><br/><small>generated in the module</small>"]
    host["<b>The host</b><br/><small>AddTenancyPermissionsOfModules()</small>"]
    export["<b>The export</b><br/><small>Tenancy's contribution</small>"]
    check{"Start-up check on Postgres:<br/>the same catalogue?"}
    module --> declared
    declared --> host
    declared --> export
    host --> check
    export --> check
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    class declared strong
```

The host needs one line:

**`Shop.Host/Program.cs`**

```csharp
using Shop.Host;   // the generated class is in the assembly's namespace, and a top-level Program.cs is in none

builder.Services.AddTenancyPermissionsOfModules();
```

- **In a module's project** with a `[Permissions]` class, Tenancy's generator writes `DeclaredPermissions.All`,
  marked `[TenancyPermissions]`. That list is the module's only list. A list you mark `[TenancyPermissions]` by hand
  is [DDD00095](../diagnostics.md#ddd00095).
- **In a project that composes the modules**, the generator writes `TenancyPermissionsOfModules`. These projects are
  every application that references Tenancy, and every library that references Tenancy and declares no module. The
  class is internal and in the namespace of the assembly's name (`Shop.Host`), whatever `RootNamespace` says. Its
  `All` contains every module list in the project and in its references, ordered by the lists' names. `All` is empty
  while no module list exists.
- So no call names a module. A module you add reaches both programs at the next build.
- A program of yours that builds the catalogue without the host calls
  `TenancyCatalogue.Build(application, TenancyPermissionsOfModules.All)`. The Supabase export finds the lists itself.
- A project declares a module with `DDD_Module` ([A module named by its folder](../modules.md#a-module-named-by-its-folder))
  or `[assembly: Module]`. A project that declares no module lists its permissions under its assembly's name. So a
  library that the host and an export share to compose the modules sets no `DDD_Module`.
- A one-project application that sets `DDD_Module`, as [Getting started](../getting-started.md) does, is a module and
  a host at once. It registers its permissions with the same call.

| Mistake | Result |
|---|---|
| A module's list is also added with `AddTenancyPermissions`, which exists for permissions you add by hand | Building the catalogue fails at start-up. The message names the permissions and the call to remove. |
| The host does not call `AddTenancyPermissionsOfModules()` | When a starter role names a module's permission, building the catalogue fails at start-up. Otherwise the first query about a module's permission throws. Both messages name the fix. |
| The export references other modules than the host, or either program adds permissions by hand | The start-up check on Postgres refuses to start the host ([The start-up checks](postgres.md#the-start-up-checks)). The export can be the host itself. |

## Starter roles

- A tenant's roles start as copies of the starter roles in `StarterRoles`. After that, the copies belong to the tenant,
  which can rename and change them.
- `SeededFor` selects the tenants. Without `SeededFor`, every tenant gets a copy. With a shape, only tenants of that
  shape get a copy, whether they were provisioned with that shape or changed to it later. A role has no shape.
- A copy follows your later changes to its starter role once the host syncs them
  ([Starter roles after provisioning](#starter-roles-after-provisioning)).
- A seat that holds `tenancy.roles.manage` for the whole tenant can put any permission into any role. An
  **administrator** is an active seat, placed at the root, that holds `tenancy.roles.manage` there through a grant
  with no end.
- [`StarterRole`](reference/catalogue.md#starterrole) lists every member.

## Role keys

Every role has a key, such as `site-lead`. The key is unique in the tenant and never changes, also when the role is
renamed. A role id exists in one database only. Configuration that moves between environments, for example from a
test environment to production, refers to a role by its key.

- A key is 1 to 64 lowercase letters `a` to `z`, digits and single hyphens, with no hyphen at the start or the end.
  The value object `RoleKey` holds a key. `RoleKey.IsWellFormed` checks the rule, and `RoleKey.Create` trims and
  lowercases a typed key.
- A copy of a starter role gets the key of the starter role. Harbor Works's copy of the starter role `viewer` has the
  key `viewer`.
- A role made with `RoleService.CreateAsync` gets the key of its name. `RoleKey.FromText` removes accents, writes
  lowercase and replaces every run of other characters with one hyphen, so "Chef de chantier" gets
  `chef-de-chantier`. When another role of the tenant has the key, the service adds `-2`, `-3` and so on.
- An import passes the key in the argument `key` of `CreateAsync`. A key that does not follow the rule is refused
  with `Tenancy.Role.Key-Invalid`, and a key that another role of the tenant has with `Tenancy.Role.Key-Taken`.
- A unique index on `TenantId` and `Key` refuses a second role with the same key with `Tenancy.Role.Key-Taken`.
- On Postgres, the trigger `tenancy_role_key_is_fixed` refuses a statement that changes a key.

### Roles stored before roles had keys

The migration that adds the column `Key` leaves it empty in existing rows. The access SQL of `DTS.Tenancy.Postgres`
fills the empty keys with the steps of `RoleKey.FromText`, from the starter role key or else from the name. Two roles
of a tenant with the same key get `-2`, `-3` and so on, in the order of their ids. The statement changes no row that
has a key, so the access SQL runs on every database, also on one that is several releases behind. The role that runs
the access SQL must see every row of `Roles`. That role is a superuser, a `BYPASSRLS` role, or the table's owner
while the table does not force RLS on its owner. Any other role fills only the rows that its policies show. On
another database than Postgres, fill the empty keys in your own migration.

## The audience of a role

A role is given at a unit, or on one resource such as a workshop. `Role.Audience` holds the audience of the
role: `Organization` for a grant at a unit, `Resource` for a member of one resource, and `Outside` for a member of one
resource whose seat is outside the organization. The audience is set when the role is made and never changes. An application lists the roles of one audience on the screen where they are given.

| | `RoleAudience.Organization` | `RoleAudience.Resource` | `RoleAudience.Outside` |
|---|---|---|---|
| Meant for | a grant at a unit | a member of one resource | a guest who is a member of one resource |
| In Harbor Works | Area manager, given to Rhea at North | Workshop lead, given to Leo on the workshop Crane shed | Workshop visitor, given to Mira on the workshop Crane shed |
| May hold | every permission of the catalogue | every permission except those of Tenancy (`tenancy.*`) and those with `Permission.TenantWide` | the same permissions as `Resource` |
| Default | yes, also for roles stored before 0.63.0 | no | no |

The diagram shows where each role is given. Purple is a role, green is the place where the role is meant to be given,
and red is a permission that a role for a resource does not hold.

```mermaid
flowchart LR
    area["<b>Area manager</b><br/><small>Organization</small>"] --> north["<b>North</b><br/><small>a unit</small>"]
    lead["<b>Workshop lead</b><br/><small>Resource</small>"] --> shed["<b>Crane shed</b><br/><small>a workshop</small>"]
    visitor["<b>Workshop visitor</b><br/><small>Outside</small>"] --> shed
    lead -.- seats["<b>tenancy.seats.manage</b><br/><small>refused</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class area,lead,visitor strong
    class north,shed good
    class seats bad
```

A starter role declares its audience, and every copy gets that audience. `WorkshopMembership.LeadRole` is the constant with
the key `workshop-lead`:

```csharp
new StarterRole(WorkshopMembership.LeadRole, "Workshop lead", "Leads a workshop",
    [ProjectPermissionNames.WorkshopsView, ProjectPermissionNames.WorkshopsStaff],
    Audience: RoleAudience.Resource)
```

A handler makes a role for a resource, and lists the roles that a member can get:

```csharp
var role = await roles.CreateAsync("Planner", "Plans the repairs", permissions, cancellationToken, audience: RoleAudience.Resource);
var forWorkshops = await roles.ListAsync(RoleAudience.Resource, cancellationToken);
```

- `CreateAsync` and `SetPermissionsAsync` refuse a permission that a role for a resource does not hold, with
  `Tenancy.Role.Permission-NotForResource`. `catalogue.IsFor(audience, permission)` returns whether a role may hold a
  permission. A role screen calls `IsFor` to fill its list of permissions.
- A starter role that administers has the audience `Organization`. The catalogue refuses another audience at start-up.
- A role follows its starter role only while both have the same audience. Give a starter role a new key when its audience
  changes.
- `SeatService.GrantAsync` gives a role of every audience at a unit. An application that refuses a grant of a role for a
  resource checks `role.Audience` in its handler.
- On Postgres, the trigger `tenancy_role_audience_is_fixed` refuses a statement that changes the column
  `Audience`.
- A role with the audience `Outside` can name the kinds of seat that it is for
  ([The kinds of seat of a role](#the-kinds-of-seat-of-a-role)). The member service of Membership refuses the role for a member of
  another kind ([Tenant roles for guests](../membership/beside-an-organization.md#tenant-roles-for-guests)).
- A member class of Membership can hold the tenant's roles on a resource
  ([Resource roles and tenant roles](../membership/beside-an-organization.md#resource-roles-and-tenant-roles)).

DTS Pro 0.63.0 needs an EF Core migration for the column `Audience`. The migration gives every stored role
the audience `Organization`. Export the access file after that migration.

### The kinds of seat of a role

A tenant can have several kinds of seat outside the organization. Harbor Works has guests who visit a workshop, and
contractors who repair a crane. A guest and a contractor need different roles. `Role.Kinds` holds the kinds that a role is for:

```csharp
new StarterRole(WorkshopMembership.VisitorRole, "Workshop visitor", "Visits a workshop",
    [ProjectPermissionNames.WorkshopsView],
    Kinds: [HarborSeatKinds.Guest])
```

A tenant can also make a role for one kind. `CreateAsync` of `IRoleService` takes the kinds in the argument `kinds`.
`ListForKindAsync` returns the roles that a seat of one kind can hold, for example the list of roles for a contractor:

```csharp
var role = await roles.CreateAsync("Crane contractor", "Repairs a crane", permissions, cancellationToken,
    kinds: [HarborSeatKinds.Contractor]);
var forContractors = await roles.ListForKindAsync(HarborSeatKinds.Contractor, cancellationToken);
```

A role with `Kinds` has the audience `Outside`, so the caller can leave out `Audience`. A role with the audience `Outside` and
without `Kinds` is for every kind outside the organization.

A permission also has `Kinds`. The generator copies `Kinds` from `[On<Workshop>(Kinds = [...])]` into the catalogue. A
permission without `Kinds` is for the kinds inside the organization. The catalogue compares the kinds of the role with the
kinds of each permission:

| The role | Holds a permission when |
|---|---|
| names kinds | the permission lists every kind of the role |
| has the audience `Outside` and names no kinds | the permission lists at least one kind outside the organization |
| has another audience | the catalogue does not compare the kinds |

The sample declares only the kind `guest`. For contractors, declare the kind `contractor`, list the kind on
`projects.workshops.view`, and add a permission to report a repair:

```csharp
[On<Workshop>(EveryMember = true, Kinds = [SeatKinds.InOrganization, HarborSeatKinds.Guest, HarborSeatKinds.Contractor])]
public const string WorkshopsView = "projects.workshops.view";

[On<Workshop>(Kinds = [HarborSeatKinds.Contractor])]
public const string WorkshopsReport = "projects.workshops.report";

[On<Workshop>(ManagesMembers = true)]
public const string WorkshopsStaff = "projects.workshops.staff";
```

The diagram shows the two roles with these three permissions. Purple is a role, green is a permission that the role can hold, and red is a
permission that the role cannot hold.

```mermaid
flowchart LR
    visitor["<b>Workshop visitor</b><br/><small>Kinds: guest</small>"] --> view["<b>projects.workshops.view</b><br/><small>guest, contractor, every kind<br/>inside the organization</small>"]
    contractor["<b>Crane contractor</b><br/><small>Kinds: contractor</small>"] --> view
    contractor --> report["<b>projects.workshops.report</b><br/><small>contractor</small>"]
    visitor -. refused .-> report2["<b>projects.workshops.report</b><br/><small>contractor</small>"]
    contractor -. refused .-> staff["<b>projects.workshops.staff</b><br/><small>no Kinds</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class visitor,contractor strong
    class view,report good
    class report2,staff bad
```

- `CreateAsync` and `SetPermissionsAsync` refuse a permission of another kind with `Tenancy.Role.Permission-NotForKind`. The
  catalogue refuses a starter role with a permission of another kind at start-up.
- `CreateAsync` refuses an empty list and a kind inside the organization with `Tenancy.Role.Kinds-Invalid`, and an unknown kind
  with `Tenancy.Seat.Kind-Unknown`.
- `catalogue.PermissionsFor(RoleAudience.Outside, [HarborSeatKinds.Contractor])` returns the permissions for a role screen.
- `ListForKindAsync` returns the roles that name the kind and the roles for every kind outside the organization.
- The kinds of a role do not change once they are set. Give a starter role a new key when its kinds change.
- A role that was made before its starter role had `Kinds` gets the kinds of the starter role at the next run of
  `SyncStarterRoles`. A seat of another kind keeps its grant of the role. The access check of Membership gives a member of that
  kind only the permissions for that kind.
- On Postgres, the trigger `tenancy_role_kinds_are_fixed` refuses a statement that changes the column `Kinds`. Only system work and
  the owner of the tables can fill an empty column `Kinds`, and only for a role from a starter role.
- `SetPermissionsAsync` accepts a permission that the role already holds, also when the permission is for another kind. A role
  made before DTS Pro 0.77.0 keeps a permission of another kind until the tenant removes the permission. The access check of
  Membership does not give the permission to a member of another kind.

The column `Kinds` needs an EF Core migration. The migration leaves the column empty for every stored role, so a stored role
with the audience `Outside` is for every kind outside the organization. A role from a starter role with `Kinds` gets its kinds from the
next run of `SyncStarterRoles`. Export the access file after that migration.

### A role for one resource

A role with the audience `Resource` can be for one resource. Harbor Works makes the role Key holder for the workshop Crane
shed. `Role.ResourceId` holds the id of Crane shed. The member service of Membership gives the role to the staff of Crane
shed and refuses the role in every other workshop.

The diagram shows where a member can get the role Key holder. Purple is the role, green is the resource of the role, and red
is a place that refuses the role.

```mermaid
flowchart LR
    key["<b>Key holder</b><br/><small>ResourceId: Crane shed</small>"] --> shed["<b>Crane shed</b><br/><small>a workshop</small>"]
    key -.- slip["<b>Slipway</b><br/><small>another workshop: refused</small>"]
    key -.- north["<b>North</b><br/><small>a unit: refused</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class key strong
    class shed good
    class slip,north bad
```

```csharp
// Requires tenancy.roles.create-for-resource or tenancy.roles.manage
var keyHolder = await roles.CreateForResourceAsync(
    workshop.Id.Value, "Key holder", "Opens the workshop", [ProjectPermissionNames.WorkshopsView], cancellationToken);

// Also returns the roles for every resource, and the archived roles
var forThisWorkshop = await roles.ListForResourceAsync(workshop.Id.Value, cancellationToken);

// Cannot be undone
await roles.OpenToEveryResourceAsync(role, cancellationToken);
```

- `CreateForResourceAsync` requires `tenancy.roles.create-for-resource` or `tenancy.roles.manage`, for the whole tenant. The
  permission `tenancy.roles.create-for-resource` allows no other change of a role.
- Tenancy stores no table of the application's resources. `CreateForResourceAsync` does not check that the resource exists.
  No member can hold a role for an id that no resource has, because the member service gives the role only to members of that
  resource. A handler that can read the resource checks before the call that the resource exists in the caller's tenant.
- `ListForResourceAsync` returns the roles for this resource and the roles for every resource. Archived roles are in the list
  too.
- `OpenToEveryResourceAsync` requires `tenancy.roles.manage`. The method sets `ResourceId` to `null`, and the members keep the
  role. A role cannot go back to one resource, because members of other resources can hold the role by then.
- `SeatService.GrantAsync` refuses a role for one resource, with `Tenancy.Role.ForOneResource`. The refusal also holds for
  system work.
- The member service refuses a role for another resource, with `Membership.Role.NotForMembers`. The id of the resource
  must be an `[EntityId<Guid>]`.
- On Postgres, the trigger `tenancy_role_resource_is_fixed` refuses a statement that sets `ResourceId` to another id. The
  policies of the grants refuse a role with a `ResourceId`.

DTS Pro 0.65.0 needs an EF Core migration for the column `ResourceId`. Every stored role gets the value `null`. Export the
access file after that migration. An administrators' starter role that lists its permissions must list
`tenancy.roles.create-for-resource`, or the host does not start.

## The administrators' starter role

A tenant's first seat gets the administrators' starter role at the root. That role holds the permissions that manage
access, so its holder can give the next role. You do not need to declare it:

| You declare | Result |
|---|---|
| No starter role with `Administers: true` | Tenancy adds `TenancyStarterRoles.DefaultAdministrators`. Its key is `administrator`, its name is Administrator, it is seeded for every shape, and it holds every live permission. |
| One starter role with `Administers: true` and no `SeededFor`, or one administrators' starter role for each shape | Tenancy uses your starter role and adds no default. |
| Administrators' starter roles that leave a shape without one, give a shape two, or use `SeedOnProvision: false` | `TenancyCatalogue.Build` refuses the catalogue and names the fix. |
| No administrators' starter role, and a starter role of yours with the key `administrator`, or named Administrator or Beheerder (names compared ignoring case) | `Build` refuses that starter role. Rename it, or make it the administrators' starter role with `Administers: true`. |

- `HasDefaultAdministrators` on the built catalogue tells you which case applies.
- The default starter role lists no permissions, so it holds every live permission. This includes a permission that a module
  adds later. Tenants that have the role get the new permission at the next sync. So the smallest application
  declares no catalogue.
- A tenant provisioned in Dutch gets the role as Beheerder. Tenancy first looks up the name in your `IStarterRoleTexts`,
  by the key `administrator` ([Roles in the tenant's language](names-and-languages.md#roles-in-the-tenants-language)).
- On Postgres, `starter_role_permissions('administrator')` returns every live permission, the same set as the running
  catalogue.

<details>
<summary>Show the code: no catalogue, permissions of your own and no starter roles, and an administrators' starter role for each shape</summary>

```csharp
// No catalogue: the permissions are Tenancy's and the modules', and every tenant starts with the default
// administrators' role, given to its first seat
services.AddTenancy<ShopTenancyContext>();

// Permissions the application owns itself, and still no starter role: the default administrators' role holds them too
public static ApplicationCatalogue Application { get; } = new(Permissions: ShopPermissions.All);

// In a request that names the tenant: the tenant's role made from the default administrators' starter role
var administrators = await roles.ListAsync(cancellationToken)   // roles: RoleService
    .Single(role => role.FromStarterRole == TenancyStarterRoles.DefaultAdministratorsKey);

// Administrators of your own, one seeded for each shape of tenant, and a starter role that every tenant gets
public static ApplicationCatalogue Application { get; } = new(
    StarterRoles:
    [
        new("owner", "Owner", "Runs the shop", [], SeededFor: TenantShape.Flat, Administers: true),
        new("head-office", "Head office", "Runs every branch", [], SeededFor: TenantShape.Hierarchical, Administers: true),
        new("viewer", "Viewer", "Looks at the orders", [ShopPermissions.OrdersView]),   // no SeededFor: every tenant
    ],
    Permissions: ShopPermissions.All);
```

</details>

### What the administrators hold

- An administrators' starter role that lists no permissions holds every live permission.
- A starter role that lists permissions holds only those. Use it for administrators who run access but not the
  modules' work. The list must contain every one of Tenancy's permissions and every permission that manages access,
  directly or through a permission that implies it. Otherwise `Build` refuses the starter role. So when you mark
  another permission as managing access, start-up fails until the starter role lists it.
- In both cases an administrator can give every role. Appointing an area manager therefore needs no system work.
- The list sets what the role starts with. An administrator can still put any permission into any role.

### Switching to the default administrators' starter role

When you drop your own administrators' starter role and use the default, no tenant changes:

- Each tenant keeps the role that its old starter role gave it, with the role's permissions and holders.
- The default reaches a tenant only when the tenant changes from flat to hierarchical. That change copies every
  starter role seeded for the new shape that the tenant lacks, and gives the copies to nobody.
- When the tenant still has a role with the default's name, the copy is refused with `Tenancy.Role.Name-Taken`, and
  the change of shape is refused too. Rename that role first.

## Starter roles after provisioning

A tenant keeps the roles that its starter roles created, whatever you change in the starter roles later. When the host
runs `SyncStarterRoles()`, those roles follow their starter roles, in every tenant. What a tenant changed itself stays.
The sync also [makes the role of a starter role that you added later](#a-starter-role-that-you-add-later).
Another module's starter roles run with them ([Starter roles of another module](#starter-roles-of-another-module)).

### How a role follows its starter role

A role made from a starter role stores what the starter role gave it, in `PermissionsFromStarterRole`. The sync compares
that list with the starter role as your catalogue builds it now:

| A permission | The sync |
|---|---|
| that the starter role gained | adds it |
| that the starter role lost | removes it |
| that the tenant removed while the starter role still has it | leaves it out |
| that the tenant added and the starter role never had | leaves it in |

[`FollowStarterRole`](reference/aggregates.md#followstarterroletenancycatalogue-tenancyactortseatid) on your role covers the cases that the comparison cannot tell
apart. The cases you are likely to meet:

- When following would take `tenancy.roles.manage` from the tenant's last administrators, the sync leaves the role as
  it is and logs a warning. The role follows once the tenant has an administrator through another role.
- A role made before roles stored their starter role's permissions gets every permission of the starter role that it
  lacks, and loses none.
- A permission that is no longer live stays on the role and grants nothing.
- A role whose starter role is gone keeps its permissions. The role follows again once you declare a starter role
  with the same key.

Permissions that manage access follow the same rule. Only your code puts a permission into a starter role, so the
sync may add or remove permissions that manage access. The event lists those permissions separately, so you can tell
the tenant.

### A starter role that you add later

A later version of your application can declare a new starter role, for example "Project lead". A new tenant gets the role when
it is provisioned. An existing tenant gets the role from the sync:

- The sync makes a role for each starter role that is seeded for the tenant's shape and that the tenant has no copy of. The role
  has the name and the description of the catalogue. The sync translates neither of them.
- No seat holds the new role. An administrator grants it.
- An archived copy counts as a copy, so the sync does not make an archived role again.
- When another role of the tenant has the name, the sync makes no role and logs a warning with the id of the tenant and the
  key of the starter role. The sync makes the role once the name is free.
- The sync makes no role for an administrators' starter role. An existing tenant has an administrators' role already.
- A starter role with `SeedOnProvision: false` goes into no tenant.

The diagram shows what the sync does with one starter role in one existing tenant. Purple marks the starter role, green marks a
role that the sync makes or updates, and grey marks what the sync leaves out: an archived copy, and a starter role whose name
another role has.

```mermaid
flowchart LR
    starter["<b>Starter role</b><br/><small>seeded for the shape</small>"] --> copy{"Copy in<br/>the tenant?"}
    copy -- active --> follow["<b>Role follows</b><br/><small>its starter role</small>"]
    copy -- archived --> archived["<b>Role stays</b><br/><small>archived</small>"]
    copy -- none --> name{"Name free?"}
    name -- yes --> made["<b>New role</b><br/><small>held by nobody</small>"]
    name -- no --> waits["<b>No role</b><br/><small>warning in the log</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class starter strong
    class follow,made good
    class archived,waits muted
```

### Turning on the sync

**`Shop.Host/Program.cs`**

```csharp
builder.Services.RunStartupChecks();
builder.Services.SyncStarterRoles();   // once the host has started, every tenant's roles follow their starter roles
```

- `SyncStarterRoles()` is not a start-up check, because a start-up check changes nothing. The sync runs once per start,
  in the background. It starts after the start-up checks and after every hosted service has started, so a seeding of
  yours is done. The host serves requests while the sync runs. Calling `SyncStarterRoles()` twice runs the sync once.
- In each active or suspended tenant, the sync runs `RoleService.FollowStarterRolesAsync` as Tenancy's system work, in
  Tenancy's scope. On Postgres it runs under the policies.
- The sync saves once per tenant, after taking the tenant's access revision. So a second run, or a second host that
  starts at the same time, changes nothing more. When another change of the tenant's access commits first, the sync
  reads the tenant again, for at most three attempts.
- The sync logs a tenant that fails as an error, and tries that tenant again at the next start.
- After a tenant's own roles, the sync runs [another module's starter roles](#starter-roles-of-another-module) there.
- To sync from a deployment step or an operator's endpoint, leave out the call and run
  [`IStarterRoleSync`](reference/catalogue.md#istarterrolesync) yourself. `AddTenancy` registers it.
- To sync one tenant for an operator, write a command marked `[Operator]` that names the tenant with a `[ForTenant]`
  member. Its handler calls `RoleService.FollowStarterRolesAsync` ([Roles](reference/services.md#roles)). The handler
  runs as operator work in that tenant, and the events record the operator. No seat may run it
  (`Access.SystemOnly`).

<details>
<summary>Show the code: running the sync yourself</summary>

```csharp
// A deployment step, or an operator's endpoint for every tenant
var report = await services.GetRequiredService<IStarterRoleSync>().SyncAsync(cancellationToken);
if (!report.Succeeded)
{
    foreach (var (tenant, error) in report.Failed)
    {
        logger.LogError(error, "The roles of tenant {Tenant} did not follow their starter roles", tenant);
    }
}

// One tenant, for an operator. [Operator] runs the handler as operator work in the tenant the command names,
// so the events record the operator.
[Operator]
public sealed record FollowStarterRolesIn([ForTenant] TenantId Tenant)
    : IResultCommand<RoleService.StarterRolesFollowed>, ITenantsRequest;

public sealed class FollowStarterRolesInHandler(IRoleService roles)
    : IResultCommandHandler<FollowStarterRolesIn, RoleService.StarterRolesFollowed>
{
    // followed.Made, followed.Changed, followed.KeptForAnAdministrator, followed.WithoutTheirStarterRole, followed.NameTaken
    public async ValueTask<Result<RoleService.StarterRolesFollowed>> Handle(FollowStarterRolesIn command, CancellationToken cancellationToken)
        => await roles.FollowStarterRolesAsync(cancellationToken);
}
```

</details>

### Starter roles of another module

Tenancy knows nothing of another module. A module registers an `ITenantStarterRoles`, for "this module's starter roles in
the tenant the current work acts in", and Tenancy runs every one that is registered. Membership's generator writes one for a
role class kept for a resource, and `AddBoardMembershipWithTenancy` registers it
([Starter roles with Tenancy](../membership/permissions-and-roles.md#starter-roles-with-tenancy)).

- `TenantService.ProvisionAsync` runs them after its save, as system work in the new tenant.
- `IStarterRoleSync` runs them for each tenant, after Tenancy's own roles, as system work in that tenant.
- Each one runs in a scope of its own, which begins after that system work. So a context it takes from that scope runs as
  that work.
- It is not one transaction. A module has its own context, so the tenant is saved first. A failure after the save does not
  fail `ProvisionAsync`. It is logged as an error, the tenant is returned, and the next `SyncStarterRoles()` makes the role.
- In a sync, a failure belongs to that tenant, and `StarterRoleSyncReport.Failed` names it. The other modules and the other
  tenants go on.
- `StarterRoleSyncReport` counts them with Tenancy's own: `RolesMade`, `RolesChanged` and `RolesWithoutTheirStarterRole`.
  `StarterRolesWithTakenName` counts only Tenancy's starter roles.

To write one yourself, register it per scope with `TryAddEnumerable`, and make it save only when something changed, because
it runs again at every start. A host on other storage runs them in its own `IStarterRoleSync` with
`TenantStarterRolesRun.RunAsync(scopes, cancellationToken)`.

### Telling the tenant's administrators

- Each role that changes raises [`RoleFollowedItsStarterRole`](reference/aggregates.md#rolefolloweditsstarterrolettenantid-troleid-tseatid).
  The event has `Added`, `Removed`, the permissions among them that manage access (`ManagingAccess`), and `By`.
- The package sends no message. `AddTenancyEventLog` stores the event in the
  [access history](operators-and-history.md#access-history), where the tenant's administrators can read it.
- To e-mail the administrators, publish the event as an integration event of your own and handle that event. A
  handler receives each message at least once. So store `message.MessageId` where a second e-mail would matter
  ([Integration events](../integration-events.md)).

<details>
<summary>Show the code: mailing a tenant's administrators when a role followed its starter role</summary>

```csharp
// The contract, in the module that publishes it
[IntegrationEvent]
public sealed record RoleFollowedItsStarterRoleV1(long TenantId, Guid RoleId, string StarterRole, string[] Added, string[] Removed, string[] ManagingAccess);

// Tenancy's outbox. AddTenancyDomainEvents keeps every event without a mapping off the sinks.
options.UseOutbox<ShopTenancyContext>(outbox => outbox
    .PublishAs<RoleFollowedItsStarterRole<TenantId, RoleId, SeatId>, RoleFollowedItsStarterRoleV1>(followed => new RoleFollowedItsStarterRoleV1(
        followed.TenantId.Value, followed.RoleId.Value, followed.StarterRole, [.. followed.Added], [.. followed.Removed], [.. followed.ManagingAccess]))
    .AddTenancyDomainEvents()
    .KeepEventLog(log => log.AddTenancyEventLog()));

// Where your application sends mail. Your code finds the tenant's administrators and their addresses.
public sealed class TellTheAdministrators(IShopAdministrators administrators, IMailer mailer)
    : IIntegrationEventHandler<RoleFollowedItsStarterRoleV1>
{
    public async Task HandleAsync(RoleFollowedItsStarterRoleV1 followed, IntegrationEventMessage message, CancellationToken cancellationToken)
    {
        // One line per change that happened
        string?[] lines =
        [
            $"The role made from the starter role {followed.StarterRole} changed with the application.",
            followed.Added.Length > 0 ? $"It gained {string.Join(", ", followed.Added)}." : null,
            followed.Removed.Length > 0 ? $"It lost {string.Join(", ", followed.Removed)}." : null,
            followed.ManagingAccess.Length > 0 ? $"It changes who may manage access: {string.Join(", ", followed.ManagingAccess)}." : null,
        ];
        var body = string.Join(Environment.NewLine, lines.OfType<string>());

        foreach (var address in await administrators.AddressesAsync(followed.TenantId, cancellationToken))
        {
            await mailer.SendAsync(address, "A role changed with the application", body, cancellationToken);
        }
    }
}
```

</details>

### The PermissionsFromStarterRole column

- `PermissionsFromStarterRole` is a column on the roles table. Add it with a migration of yours. The column is nullable.
  Rows where it is null follow as described in
  [How a role follows its starter role](#how-a-role-follows-its-starter-role).
- On Postgres the export protects the column ([What the policies check](postgres.md#what-the-policies-check)). No seat
  changes it. Nobody changes the starter role a role came from. A role that a seat adds names no starter role, or is
  an exact copy of one.
- `PermissionsFromStarterRole` and `FromStarterRole` are `[Bookkeeping]`. A GraphQL type that binds by convention leaves
  them out ([Personal data and bookkeeping](../graphql.md#personal-data-and-bookkeeping-are-left-out)).

## Who may give a role

A role **manages access** when it holds a permission that gives power over other people's access
([Which permissions manage access](#which-permissions-manage-access)). These rules apply when a seat gives a role at a
unit:

- **A role that manages no access.** A seat with `tenancy.grants.manage` at the unit may give the role, without
  holding the role's permissions. The seat can give the role to any seat placed at the unit or below it, for any
  period.
- **A role for yourself.** A seat may give itself a role for no longer than it holds `tenancy.grants.manage` at the
  unit. Otherwise the refusal is `Tenancy.Grant.ExceedsOwn`. Nobody can place themselves
  (`Tenancy.Placement.SelfAssignment`), so this rule applies only where another seat placed you.
- **A role that manages access.** Only a seat that holds each of the role's access-managing permissions at the unit
  may give the role, for at least as long as the grant runs. The role's other permissions do not count. Otherwise the
  refusal is `Tenancy.Grant.ExceedsOwn`, and its `Missing` argument names what the seat lacks.
- **A role that manages access, for yourself.** A seat can never give itself a role that manages access. The refusal
  is `Tenancy.Grant.SelfAppointment`, checked before the seat's permissions are compared.
- **Every grant.** The role is an active role of the tenant. The unit is active, and the seat is placed there. The
  grant starts now, and only system work may pass `from` (`Tenancy.Grant.Start-SystemOnly`). The last administrator stays
  (`Tenancy.Seat.LastAdmin`).
- **System work** in a tenant is exempt from all of these rules.

The third and fourth rules are **containment**. Containment is on unless you turn it off
([Containment, on or off](#containment-on-or-off)).

Example: in Harbor Works, Rhea holds Area manager at North, with no end. The role contains `tenancy.grants.manage`
and `projects.crew.manage`, and both manage access. At North Coast:

- Observer manages no access. Rhea can give it to Leo and to herself.
- Crew lead manages access through `projects.crew.manage`. Rhea can give it to Leo. She cannot give it to herself
  (`Tenancy.Grant.SelfAppointment`).
- Access admin needs `tenancy.roles.manage` at North Coast, among other permissions, and Rhea lacks it. She cannot
  give Access admin even to Leo (`Tenancy.Grant.ExceedsOwn`).
- At South Bay, Rhea can give no role (`Tenancy.NotPermitted`).

```csharp
// seats: SeatService. GrantAsync finds the calling seat and applies the rules above before it saves.
var granted = await seats.GrantAsync(leo, crewLead, northCoast, until: null, reason: null, cancellationToken);   // until: null, for good
if (granted.IsFailure && granted.Error is TenancyErrors.GrantExceedsOwn refusal)
{
    var missing = refusal.Missing;   // what the caller lacks there, or lacks for long enough
}
```

`GrantAsync` takes your `Seat`, `Role` and unit objects, or their ids. It returns a `Result<Seat>`: the seat with its
new grant, or the refusal.
[`SeatService`](reference/services.md#seats) lists every parameter and refusal.

### Which permissions manage access

- All of Tenancy's permissions manage access, except four. `tenancy.history.view` reads the
  [access history](operators-and-history.md#access-history). `tenancy.roles.create-for-resource` makes a role for one
  resource, and whoever manages the members of the resource gives that role. `tenancy.seats.invite` invites a person into the
  organization, and the role on the invitation is held to the rule for giving that role. `tenancy.externals.invite`
  invites a person from outside the organization, whose seat holds no role of the organization.
- Mark a permission you own with `ManagesAccess: true`. Mark any other permission, including a module's, in
  `AccessManagingPermissions`:

```csharp
// The sample's host marks five of its Projects module's permissions
public static ApplicationCatalogue Application { get; } = new(
    StarterRoles: [/* ... */],
    AccessManagingPermissions:
    [
        ProjectPermissionNames.ChangeOwner, ProjectPermissionNames.ManageCrew,
        ProjectPermissionNames.GuestsManage, ProjectPermissionNames.WorkshopsStaff,
        ProjectPermissionNames.WorkshopsVisitors,
    ]);

// A permission of your own, marked where it is declared
new Permission("widgets.assign", "Widgets", "Hand widgets to people", ManagesAccess: true);
```

- Mark every permission that only its holder should give. Examples:
  - power over roles, grants, placements, seats or the tree;
  - deciding who works on what, or naming an owner;
  - access to credentials;
  - letting support staff into a tenant.
- A permission whose power reaches only roles that manage no access may stay unmarked.
- A permission that manages no access may not imply a permission that does. `Build` refuses that catalogue.
- Pin the set with a test of the built catalogue's `AccessManagingPermissions`. Then a mark cannot change without a
  failing test:

<details>
<summary>Show the code: the sample's test of its marks</summary>

```csharp
// ApplicationRuleScenarios.cs in the sample's tests
[Fact]
public async Task The_permissions_that_manage_access_are_exactly_these()
{
    await using var host = await sample.StartAsync();   // a host from the class's fixture, on Supabase's Postgres image

    host.Services.GetRequiredService<TenancyCatalogue>().AccessManagingPermissions.Should().BeEquivalentTo(
    [
        "tenancy.settings.manage",
        "tenancy.units.manage",
        "tenancy.seats.manage",
        "tenancy.grants.manage",
        "tenancy.roles.manage",
        "projects.owner.change",
        "projects.crew.manage",
        "projects.guests.manage",
        "projects.workshops.staff",
        "projects.workshops.visitors",
    ]);
}
```

</details>

**A forgotten mark gives access away.** Without its mark, a permission counts as one that manages no access:

- Every grants manager can give the unmarked permission to anyone placed where the service holds
  `tenancy.grants.manage`, the service included. Mark permissions before anyone manages grants.
- A module that gives permissions through its own grants, such as a crew role on one project, must apply containment
  to a marked permission itself. The sample's crews give `projects.crew.manage` only from a seat that already manages
  that crew.
- The marks are read when a role is given or taken away. They are never applied to existing grants. After changing
  marks, restart every instance before anyone grants again. A marked permission that comes out of retirement is
  marked again.

### Suspending, deactivating and reactivating a seat

Use `SuspendAsync` for a pause and `DeactivateAsync` when a person leaves. The grants of a suspended or
deactivated seat give no permissions. After `ReactivateAsync`, a suspended seat has every grant that has not ended. For a
deactivated seat, `ReactivateAsync` first removes the seat's placements and grants. The seat is then active without
roles.

The diagram shows the statuses of a seat with an identity (purple: the active seat, whose grants give permissions; red:
the access check refuses the seat).

```mermaid
flowchart LR
    active["<b>Active</b><br/><small>grants give permissions</small>"] -->|SuspendAsync| suspended["<b>Suspended</b><br/><small>placements and grants stay</small>"]
    suspended -->|ReactivateAsync| active
    active -->|DeactivateAsync| deactivated["<b>Deactivated</b><br/><small>placements and grants give nothing</small>"]
    suspended -->|DeactivateAsync| deactivated
    deactivated -->|"ReactivateAsync, no roles"| active
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class active strong
    class suspended,deactivated bad
```

- Reactivating Leo's suspended seat gives Leo back every role that has not ended.
- Reactivating Leo's deactivated seat gives Leo the same seat with the same identity and no roles. The save raises
  `OrganizationRoleRevoked` for each old grant, `SeatWithdrawn` for each old placement, and then `SeatReactivated`.
- Leo's seat then has no unit. Call `PlaceAsync` and `GrantAsync` to give Leo access again.
- The seat of a cancelled or declined invitation has no identity. `ReactivateAsync` refuses such a seat
  with `Tenancy.Seat.Identity-Required`. Invite the person again.
- Leo can also get the deactivated seat back by accepting a new invitation. The seat then has the unit and the roles of
  the invitation ([A person with a deactivated seat](invitations.md#a-person-with-a-deactivated-seat)).

### Other commands that change access

Each of these commands follows the rule for giving a role. With containment on:

| Change | The command requires | A role that manages access also requires |
|---|---|---|
| Take a role away (`SeatService.RevokeAsync`) | `tenancy.grants.manage` at the unit | The role's access-managing permissions at the unit, until at least the grant's end. A seat's current grant counts as the seat's hold, so a seat can take away its own roles. |
| Change the end of a grant (`SeatService.ChangeGrantEndAsync`) | `tenancy.grants.manage` at the unit | A later end follows the rule for giving the role, until the new end. An earlier end follows the rule for taking it away, until the old end. The new end lies after now. |
| Withdraw a placement and its grants (`SeatService.WithdrawAsync`) | `tenancy.seats.manage` at the unit, plus `tenancy.grants.manage` when the placement has grants | The same, for each grant. |
| Suspend or deactivate a seat, or reactivate a suspended seat (`SeatService.SuspendAsync`, `DeactivateAsync`, `ReactivateAsync`). Each command takes away or gives back the seat's grants. | `tenancy.seats.manage` for the whole tenant | The same, for each grant that has not ended. A seat can suspend or deactivate itself. A seat can never reactivate itself. The access check refuses a suspended or deactivated seat. |
| Reactivate a deactivated seat (`SeatService.ReactivateAsync`). The command removes the seat's placements and grants. | `tenancy.seats.manage` for the whole tenant, plus `tenancy.grants.manage` at each unit where the seat still has grants | The same, for each grant. |
| Move a unit (`OrganizationService.MoveUnitAsync`). This changes which grants reach the unit. | `tenancy.units.manage` at the old parent and at the new parent | Every access-managing permission that the move gives to anyone or takes from anyone, held by the mover at the unit until at least the end of that grant. Even with containment off, the move gives the mover nothing that the mover lacks at the unit, or for longer. |
| Add or remove an access-managing permission in a role, or archive or reactivate a role that holds one (`RoleService.SetPermissionsAsync`, `ArchiveAsync`, `ReactivateAsync`) | `tenancy.roles.manage` for the whole tenant | A caller who is an administrator, which means `tenancy.roles.manage` at the root with no end. |

- The refusal is `Tenancy.Grant.ExceedsOwn`, and it names what the seat lacks. The last administrator always stays.
- Only an administrator changes an access-managing permission in a role, because the change reaches every holder at
  once. The holders include seats that gave themselves the role while it managed no access. Check who holds a role
  before you add to it.
- `RoleGrant.GrantedBy` records who gave each grant. `RolePermissionsChanged` names the permissions that were added
  and removed.

### Preview of a grant

A screen that gives a role shows what the grant does before the caller confirms. `SeatService.PreviewGrantAsync`
returns that preview and writes nothing.

The diagram shows the preview of Crew lead for Leo at North. Purple: the unit of the grant; green: the units in
`Reaches`; grey: units the grant does not reach.

```mermaid
flowchart LR
    root["<b>Harbor Works</b><br/><small>not reached</small>"]
    north["<b>North</b><br/><small>Crew lead for Leo</small>"]
    coast["<b>North Coast</b><br/><small>reached</small>"]
    inland["<b>North Inland</b><br/><small>reached</small>"]
    south["<b>South Bay</b><br/><small>not reached</small>"]
    root --> north
    root --> south
    north --> coast
    north --> inland
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class north strong
    class coast,inland good
    class root,south muted
```

```csharp
// Rhea previews Crew lead for Leo at North. until: null means a grant with no end.
var preview = (await seats.PreviewGrantAsync(crewLead, north, leo, until: null, cancellationToken)).Value;
var reaches = preview.Reaches.Select(unit => unit.Path);          // "Harbor Works / North", "Harbor Works / North / North Coast"
var blocked = preview.Refusal;                                     // null, or a code such as "Tenancy.Grant.ExceedsOwn"
var missing = preview.Missing;                                     // the permissions Rhea lacks for this grant
```

- `Reaches` lists the unit and every active unit below it.
- `Permissions` lists each live permission of the role. `ManagesAccess` marks the permissions that need containment.
  `WorksHere` is false for a permission that applies to the whole tenant, such as `tenancy.roles.manage`, on a grant
  below the root. `Held` is true when the seat holds the permission at the unit already.
- `Refusal` is the code that `GrantAsync` would return now. `Missing` lists the permissions from
  `Tenancy.Grant.ExceedsOwn` or `Tenancy.NotPermitted`.
- Without a seat, the preview runs the checks of an invitation (`InvitationService.IssueAsync`), so it also asks
  `tenancy.seats.invite` for the whole tenant.
- The preview reads the roles, the organization the caller reads and the seat. The command checks everything again
  when it runs.

### Holders of a permission

An empty state names who can help: "Ask Rhea or Ada to invite people." `SeatService.HoldersAsync` returns the active
seats that hold a permission at a unit, or at the root without a unit. The application lists the permissions that
any member may ask about in `ApplicationCatalogue.HoldersShown`.

The diagram shows the holders of `tenancy.grants.manage` at North Coast. Purple: the unit asked about; green: grants
that make a holder; grey: a unit whose grants do not count.

```mermaid
flowchart LR
    root["<b>Harbor Works</b><br/><small>Ada, Access admin: holder</small>"]
    north["<b>North</b><br/><small>Rhea, Area manager: holder</small>"]
    coast["<b>North Coast</b><br/><small>asked here</small>"]
    south["<b>South Bay</b><br/><small>not above North Coast</small>"]
    root --> north
    root --> south
    north --> coast
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class coast strong
    class root,north good
    class south muted
```


```csharp
var catalogue = new ApplicationCatalogue(starterRoles, permissions)
{
    HoldersShown = [TenancyPermissions.SeatsInvite, TenancyPermissions.GrantsManage],
};

// Leo, a member without any management permission, asks who invites people.
var holders = (await seats.HoldersAsync([TenancyPermissions.SeatsInvite], at: null, cancellationToken)).Value;
var ask = holders.Single().Seats;          // Ada's seat, and every other seat that invites for the whole tenant
var me = holders.Single().CallerHolds;     // false for Leo
```

- A permission outside `HoldersShown` gets no entry. The default list is empty, so no member learns who holds what
  until the application chooses.
- Every member reads every holder of a listed permission, also holders whose grants the member cannot read. A seat
  outside the organization gets no entry while the catalogue narrows such seats.
- A holder holds the permission through a grant that applies now, at the unit or above it, on an active seat.
- On Postgres the function `permission_holders` runs as its owner, because the policies show a seat only its own
  rights. The export writes the list of `HoldersShown` into the function, so a change of the list needs a new
  export.
- `db.Tenancy().GrantsWithPermissionAt(permission, unit)` returns the grant of each holder at a unit: the seat, the unit of
  the grant and the role. A module calls the query on its own `DbContext`, for example to list who sees a project through a
  grant at North. For a permission in `HoldersShown` the query returns the grants of every holder. For another
  permission the query returns only the grants that the caller may read.
- `RoleService.HolderCountsAsync` counts the active holders per role. It counts the grants the caller reads.

### What grants managers can do

- A seat with `tenancy.grants.manage` can give every role that manages no access, at the units where it holds that
  permission. This includes giving those roles to itself. Give `tenancy.grants.manage` only to seats you trust with
  all of those roles.
- Grants managers can give each other roles. A grants manager can never give itself a role that manages access, even
  a role that holds only `tenancy.grants.manage`.
- Tenancy knows one person per seat. A person who adds a seat for a second account of their own can give that seat
  what they could not give themselves, within containment.

## Containment, on or off

**Containment** is the rule above for permissions that manage access. A seat gives a permission that manages access
only where the seat holds that permission, for no longer than it holds it, and never to itself. You set containment
with `ContainAccessManagingPermissions` in your catalogue. It is on by default. Who may give your users which
permission is a product decision. The rules that keep the access model consistent apply in both settings, and are
listed below.

With containment off, a role or permission that manages access is treated like one that manages no access. The third
and fourth rules of [Who may give a role](#who-may-give-a-role), and the last column of
[Other commands that change access](#other-commands-that-change-access), no longer apply. On Postgres,
`permission_is_contained(permission)` returns false. Rhea can then give herself Administrator at North, and manage
everything at North and below.

- So a seat with a permission that manages access administers everything that permission reaches.
- Turn containment off when you want that, or when your handlers decide who may give what.

In both settings:

- A seat gives itself a role for no longer than it holds `tenancy.grants.manage` at the unit. A move gives the mover
  nothing.
- Each command checks its permission at the unit where it acts. Rhea gives no role outside North and the units below
  North.
- The last administrator stays, in C# and in the database. A seat keeps its identity and its tenant
  ([What the database guards on a seat](postgres.md#who-may-change-a-seats-columns)).
- The catalogue's `AccessManagingPermissions` and `ManagesAccess` return the same results.

### When to keep containment on

Keep containment on when clients can reach the database directly, for example through Supabase's Data API:

- A client that talks to the database directly bypasses every rule in your handlers.
- With containment on, the database still refuses a seat that:
  - gives, changes or takes away a role that manages access at a unit where the seat lacks the role's
    access-managing permissions;
  - gives itself a role that manages access;
  - breaks either of these rules through an invitation;
  - changes the status of a seat whose access-managing grants it could not take away or give back.
- Only the C# managers check durations, changes to a role's permissions, and moves
  ([What stays in C#](postgres.md#rules-checked-only-in-c)).
- With containment off, a grants manager at a unit can give every role there, also through the Data API.

### Containment and system work

- System work in a tenant holds every permission in that tenant, with containment on or off.
- To give a role that manages access when a condition of yours is met, such as a passed quiz, keep containment on.
  Your handler checks the condition, then grants the role inside `access.BeginSystemIn(tenant)`. The grant names no
  giver (`GrantedBy` is empty) and stores your reason ("passed Safety quiz"). Its event records the system as `By`.
- Leave the acting seat out here. An acting seat is the person who asked for the work, such as the administrator who
  starts an import. The seat that receives the role did not ask for it; as acting seat, the history would read
  "system, for Leo", which looks as if Leo gave himself the role.
- System work gives whatever it is told to give. So take the tenant and the seat from `access.CurrentTenant`, and
  refuse a caller that is not a seat. Take the role and the unit from your records. Never take any of the four from
  the request.
  Otherwise anyone who passes the quiz gets any role they name, including the administrators' role.

### The setting in the host and the export

- The host reads the setting from `TenancyOptions.Catalogue`. The export reads the setting from the same catalogue
  part, marked `[TenancyCatalogue]` ([The row access contribution](postgres.md#the-row-access-contribution)). So the two cannot disagree.
- On Postgres, the policies on grants and invitations, and the trigger on a seat's status, call
  `permission_is_contained`. The start-up check `tenancy.policies-in-place` refuses a database exported with the
  other setting. After changing the setting, export the access files and apply them before the host starts.
- Grants made while containment was off stay when you turn containment back on. Containment is checked when a role is
  given or taken away, and never against existing grants.

<details>
<summary>Show the code: turning containment off, and a quiz handler that keeps it on</summary>

```csharp
// Your part of the catalogue, with containment off. The host passes it to TenancyOptions.Catalogue. The export
// writes the policies from it because it is marked [TenancyCatalogue]. Leave out the last line to keep containment on.
public static class ShopCatalogue
{
    [TenancyCatalogue]
    public static ApplicationCatalogue Application { get; } = new(
        StarterRoles: [/* ... */],
        AccessManagingPermissions: [ProjectPermissionNames.ChangeOwner, ProjectPermissionNames.ManageCrew],
        ContainAccessManagingPermissions: false);
}
```

```csharp
// Your request and its handler, with containment on. The request names the quiz and carries the answers. The seat
// that passed is the caller, and the role and the unit come from the quiz. System work gives whatever it is told, so
// the client chooses neither.
[InTenant]
public sealed record PassQuiz(QuizId Quiz, QuizAnswers Answers) : IResultCommand<Seat>, ITenantsRequest;

public sealed class PassQuizHandler(ISeatService seats, TenancyAccessManager access, IQuizzes quizzes)
    : IResultCommandHandler<PassQuiz, Seat>
{
    public async ValueTask<Result<Seat>> Handle(PassQuiz command, CancellationToken cancellationToken)
    {
        // The tenant the request names, and the caller's seat in it. System work in the tenant has no seat here.
        var current = access.CurrentTenant;
        if (current.IsSystem)
        {
            return new QuizErrors.SeatsOnly();
        }

        var quiz = await quizzes.FindAsync(command.Quiz, cancellationToken);
        if (quiz is null)
        {
            return new QuizErrors.NotFound();
        }

        if (!quiz.Passes(command.Answers))
        {
            return new QuizErrors.NotPassed();
        }

        // An administrator set the quiz's role and unit when making the quiz. No person asks for this grant, so
        // the system work names no acting seat. The reason says why the role was given. The seat comes back with it.
        using (access.BeginSystemIn(current.Id))
        {
            return await seats.GrantAsync(current.Seat, quiz.Role, quiz.Unit, until: null, reason: "passed " + quiz.Name, cancellationToken);
        }
    }
}
```

</details>
