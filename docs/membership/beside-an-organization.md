---
title: "Membership: beside an organization"
sidebar_label: Beside an organization
---

# Membership: beside an organization

Read this page when your resources belong to the people of an organization. It covers who a resource's members are,
where their roles come from, and reach from above, beside Tenancy or beside an organization of your own.

## Three settings of the rules

The rules declare three things. Each setting is independent, so any choice for one goes with any choice for the
others:

| The rules say | When left out | When set, and what you implement |
|---|---|---|
| **Who a member is** | It follows from the member id: the user id for an id over a `Guid`, the seat for [Tenancy's seat id](#with-tenancy). | `members: MemberSource.Resolved(...)` takes an id you resolve for the caller. You implement `ICurrentMember<TResourceId, TMemberId>`. |
| **Where the roles come from** | The rules always declare it. | `Roles.Fixed` or [`Roles.Custom`](permissions-and-roles.md#roles-a-customer-makes) need nothing from you. `Roles.External(...)` takes roles from rows you keep. You implement `IRolesWithPermission<TResourceId, TRoleId>` and `IMemberRoles<TResourceId, TRoleId>`. |
| **Whether something above reaches the resource** | Nothing above reaches it. Only the members and the owner hold permissions on it. | `reachFromAbove: true`, a permission marked `EveryMember`, and `[At]` on each property that says where the resource hangs, one per kind of place. You implement an `IPlacesReached<TResourceId, TPlaceId>` for each kind you answer. |

## Reach from above

Reach from above lets the people who run a part of the organization act on what hangs there, without being added to
each resource. It also keeps a resource reachable after its owner has left, so somebody can still hand the resource on
([in Harbor](overview.md#reach-from-above-a-permission-held-at-the-boards-unit),
[tutorial step 8](tutorial.md#step-8-reach-from-above)). These rules apply:

- **The permission every member holds is the one that sees from above.** A caller who holds that permission where
  the resource hangs, or above, sees the resource the way its members do. That caller also holds, on the resource,
  every other permission it holds above. A permission marked `FromAbove = false` is reached from no place. Rules that
  reach from above without an `EveryMember` permission are refused when they are made. So are rules whose
  `EveryMember` permission is marked `FromAbove = false`.
- **`WhereIHold` and a reach cover one permission, and ignore whether the caller sees the resource.** A caller who
  holds `boards.edit` above a board, without the permission that sees, is inside `db.Boards.WhereIHold(BoardPermissions.Edit)`
  and still does not see the board. The access manager's `HoldAsync` and `PermissionsOnAsync`, and the pairs of
  `WhereIHold([...])`, return results only for resources the caller sees. In your own query, put the permission that
  sees first: `db.Boards.WhereIHold(BoardPermissions.View).WhereIHold(BoardPermissions.Edit, db)`.
- **`InRoles = false` does not limit what is held above.** So an administrator at the root can also decide who is on
  a resource, and can hand it on.
- **Members come first.** For a caller who holds the permission both as a member and from above, `Via` is
  `Members`.
- **`[At]`** marks a property that says where the aggregate root hangs. The marker comes from the package
  `DTS.Membership.Abstractions`, which the Membership package references. Its namespace is `DTS.Membership`.
  - A root marks one place of each kind. The kind is the type of the place's id, without the `?` of a nullable one.
    A second place of the same kind is [DDD00097](../diagnostics.md#ddd00097).
  - A place may be nullable. An empty place reaches nothing.
  - The kind decides who answers where a caller holds a permission there. Tenancy answers its unit id. You answer a
    kind of your own. A place that nothing answers reaches nothing.
  - Reach from above on a class without `[At]` is [DDD00098](../diagnostics.md#ddd00098).
  - [A resource at several places](#a-resource-at-several-places) shows a board at a unit and at a berth.
- **`[At(Fixed = true)]`** fixes the place once the row exists. Entity Framework throws on a save that changes it.
  The privileges a Postgres export writes leave the column out of `UPDATE`. `Fixed` holds for the property it is on.
  A nullable fixed place keeps what it was inserted with, an empty one included. `Fixed` is false by default, so a
  resource marked `[At]` alone can move to another place.
- **A permission held from above lasts as long as the caller sees the resource.** The organization keeps the end of
  that permission, outside Membership. So `MemberHold.Until` is `null` for a caller who sees the resource from
  above. For a caller who sees the resource only as a member, `Until` is the end of the membership.
- **Reach from above still runs in one statement.** What you return is a query over rows your context maps
  ([on the context the query runs on](checks-and-saves.md#the-context-a-question-runs-on)).

## A resource at several places

A resource can hang at places of several kinds, one place of each kind. Each kind of place is a tree of its own. A
permission held at a place, or above it, reaches every resource that hangs there.

Harbor Works has its organization, with North and North Coast below the root. Beside it, the harbor keeps its own
berths: Quay 1, with Berth 4 below it. The board Crane schedule hangs at North and at Berth 4. The board Quay plan
hangs at North Coast and at no berth. Sam is the berth master of Quay 1. He holds `boards.view` there, in the
harbor's berth table, and nothing in the organization. Rhea holds `boards.view` at North. Leo is a member of Crane
schedule and holds nothing above it.

```mermaid
flowchart TD
    root["<b>Harbor Works</b>"]
    north["<b>North</b>"]
    coast["<b>North Coast</b>"]
    quay1["<b>Quay 1</b><br/><small>Sam: boards.view</small>"]
    berth4["<b>Berth 4</b>"]
    crane("<b>Crane schedule</b><br/><small>at North and at Berth 4</small>")
    plan("<b>Quay plan</b><br/><small>at North Coast, at no berth</small>")
    root --> north --> coast
    quay1 --> berth4
    north -.- crane
    berth4 -.- crane
    coast -.- plan
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class crane strong
    class quay1,berth4 good
    class plan muted
```

The board marks both places. The berth is nullable, because a board may hang at no berth:

```csharp
// A berth of the harbor's own: a second kind of place, beside the units of the organization
[EntityId<Guid>]
public readonly partial record struct BerthId;

[AggregateRoot<BoardId>]
public sealed partial class Board
{
    [At] public OrganizationUnitId UnitId { get; private set; }   // Tenancy answers the unit
    [At] public BerthId? BerthId { get; private set; }            // the harbor answers the berth, where there is one

    public void MoveTo(BerthId? berth) => BerthId = berth;
}
```

The rules say only that the board is reached from above. They name no place and no function:

```csharp
public static class BoardMembership
{
    public static MembershipRules Rules { get; } = MembershipRules.For<Board>(
        Roles.Custom(starters: [new("editor", [BoardPermissions.View, BoardPermissions.Edit])]),
        reachFromAbove: true);
}
```

The harbor answers its berths in C# with an `IPlacesReached<BoardId, BerthId>`. It returns each berth where the
caller holds the permission, and every berth below:

```csharp
public sealed class BerthsOfTheHarbor : IPlacesReached<BoardId, BerthId>
{
    public IQueryable<BerthId> PlacesReached(DbContext context, CurrentUserSnapshot user, string permission)
    {
        var id = user.Id;
        return from hold in context.Set<BerthHold>()
               where hold.UserId == id && hold.Permission == permission
               join path in context.Set<BerthPath>() on hold.BerthId equals path.AboveId
               select path.BerthId;
    }
}
```

`db.Boards.WhereIHold([...])` reads several permissions in one SQL statement. `IPlacesReached` has a second `PlacesReached`
method that takes a list of permissions. The method returns each berth where the caller holds one of the permissions, and every
berth below, together with that permission:

```csharp
    public IQueryable<IdWithPermission<BerthId>> PlacesReached(DbContext context, CurrentUserSnapshot user, IReadOnlyCollection<string> permissions)
    {
        var id = user.Id;
        return from hold in context.Set<BerthHold>()
               where hold.UserId == id && permissions.Contains(hold.Permission)
               join path in context.Set<BerthPath>() on hold.BerthId equals path.AboveId
               select new IdWithPermission<BerthId> { Id = path.BerthId, Permission = hold.Permission };
    }
```

- The second method is optional. Without it the statement has one `UNION ALL` part for each permission.
- On Postgres each part repeats the row level security (RLS) policies of its tables. In one application, a statement for 32
  permissions on one resource took 5 seconds.
- Write the second method when one `WhereIHold` call reads several permissions, for example the permissions behind the buttons
  of a screen.
- `WhereIHold([...])` reads the permissions in one part only when each `IPlacesReached` of the resource has
  the second method.
- `IRolesWithPermission` has the same second method, `RolesWith` with several permissions. The class that the generator writes for a
  resource with the roles of Tenancy has both methods.

On Postgres the harbor marks the function that answers its berths, once for the kind. Every resource that hangs at
a berth is reached through it:

```csharp
public static class HarborFunctions
{
    [PlacesWhereIHold]
    public static PlacesWhereIHold Berths { get; } = PlacesWhereIHold.Of<BerthId>(new("harbor", "berths_where_i_hold"));
}
```

| Person | Holds | Sees Crane schedule | Sees Quay plan | Why |
|---|---|---|---|---|
| Rhea | `boards.view` at North | yes | yes | Both units are at North or below it. |
| Sam | `boards.view` at Quay 1, in the berth table | yes | no | Berth 4 is below Quay 1. Quay plan hangs at no berth. |
| Leo | nothing above | yes, as a member | no | He is a member of Crane schedule only, and holds nothing in the organization or in the berth table. |

The rules say whether something above reaches the board. The kind of each place says who answers:

- **Tenancy answers its unit id**, through the class the generator writes ([What the generated class does](#what-the-generated-class-does)).
- **You answer a kind of your own**, in C# with an `IPlacesReached<TResourceId, TPlaceId>` for each resource, and on
  Postgres with one marked function for the kind ([Your functions on Postgres](#your-functions-on-postgres)).
- **A place that nothing answers reaches nothing**, and nothing is said about it. Rules that reach from above a
  resource none of whose places is answered are refused, at registration and when the access files are written.
- **An empty place reaches nothing.** Quay plan is reached from North Coast alone.
- **`FromAbove = false` keeps a permission from every place.**
- **`Via` is `Above` from any place.** It does not say which place. `MemberHold.Until` is `null` from any place.

### Registering the answer of a place

Register each answer before the resource. The registration counts the kinds answered when it runs, and an answer
registered after it is not counted:

```csharp
services.AddScoped<IPlacesReached<BoardId, BerthId>, BerthsOfTheHarbor>();
services.AddBoardMembershipWithTenancy<BoardsContext>(BoardMembership.Rules);
```

C# and Postgres must reach a resource from the same places. The start-up check compares them, and refuses a database
written for other places than C# reaches from ([The start-up check](postgres.md#the-start-up-check)).

### Holders at a place

`IPlacesReached` returns the places of one caller. `IHoldersAtPlace` returns the people who hold a permission at one place,
or above it. `HoldersAsync` of the member service queries `IHoldersAtPlace` for each place of the resource
([Holders of a permission on a resource](permissions-and-roles.md#holders-of-a-permission-on-a-resource)).
Register an `IHoldersAtPlace` for each kind of place of your own when you call `HoldersAsync`. In the harbor
example, a hold on a berth has no end, and the class `PeopleOfTheBerth` returns the active people of a berth:

```csharp
public sealed class PeopleOfTheBerth : IHoldersAtPlace<BoardId, BerthId, UserId>
{
    public IQueryable<UserId> HoldersAt(DbContext context, CurrentUserSnapshot user, string permission, BerthId place)
        => from path in context.Set<BerthPath>()
           where path.BerthId == place
           join hold in context.Set<BerthHold>() on path.AboveId equals hold.BerthId
           where hold.Permission == permission
           join person in context.Set<Person>() on hold.UserId equals person.Id
           where person.Active
           select person.Id;
}

services.AddScoped<IHoldersAtPlace<BoardId, BerthId, UserId>, PeopleOfTheBerth>();
```

With Tenancy, the class that Membership's generator writes for the member class implements
`IHoldersAtPlace<TResourceId, UnitId, SeatId>` for the unit ([With Tenancy](#with-tenancy)).

## Members from the crew of a project

A project in the Tenancy sample has a crew, and a guest can be on that crew. A shift holds the people who work on a project on
one day. Leo plans a shift on Pier 7. Mira works for a client of Harbor Works and is a guest on the crew of Pier 7, so Leo can add
Mira to the shift. A guest who is on the crew of another project cannot join the shift. When Mira leaves the crew of Pier 7, Mira has
no access to the shift from that moment.

`[At(MembersComeFromHere = true)]` marks the project as the place of the members from outside the organization:

```csharp
[OwnersByRole]
[AggregateRoot<ShiftId>]
public sealed partial class Shift
{
    [At(MembersComeFromHere = true)]
    public ProjectId ProjectId { get; private set; }

    public DateOnly Day { get; private set; }

    public partial IReadOnlyList<ShiftMember> Workers { get; }
}
```

The diagram shows who has access to the shift. Purple is the shift, green is a person with access, and red is a person whom the
member service refuses. Grey is a person with a member row that does not count.

```mermaid
flowchart LR
    pier["<b>Pier 7</b><br/><small>the project and its crew</small>"]
    shift["<b>Shift</b><br/><small>ProjectId: Pier 7</small>"]
    mira["<b>Mira</b><br/><small>guest on the crew of Pier 7</small>"]
    leo["<b>Leo</b><br/><small>inside the organization</small>"]
    left["<b>A guest</b><br/><small>left the crew of Pier 7</small>"]
    other["<b>Another guest</b><br/><small>on the crew of HQ refit</small>"]
    pier -- "guests come from here" --> shift
    mira -- "counts" --> shift
    leo -- "counts" --> shift
    left -. "row does not count" .-> shift
    other -- "refused" --x shift
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class shift strong
    class mira,leo good
    class left muted
    class other bad
```

- **The setting limits only seats outside the organization.** A seat inside the organization joins the shift without a place on the
  crew of Pier 7.
- **The member service refuses a guest who is not on the crew** with `Membership.Member.NotFromPlace`. `AddAsync`, `AddMissingAsync` and
  `GiveRoleAsync` check the crew.
- **The access check reads the crew for each request.** Membership stores no copy of the crew, so a change of the crew changes no row
  of a shift. A guest who manages members and leaves the crew can no longer manage members.
- **The member row stays.** Mira's row on the shift counts again when Mira returns to the crew. Call `RemoveAsync` to remove the row.
- **An empty place has no members.** When the property is nullable and empty, nobody from outside the organization counts.
- **On Postgres, `shifts_as_member`, `shifts_as_member_with`, `shifts_fellow_members` and `shifts_hold` count the row of a guest only
  while the guest is on the crew.** A restrictive policy refuses a new member row of a guest who is not on the crew
  ([Members from a place](postgres.md#members-from-a-place)).

The project needs the same member id as the shift (`SeatId`), and `HasMembers` in the same `DbContext`. One property of an aggregate
can have the setting. The project cannot take its members from another place. The routes of the sample are in
[Shifts and their guests](../tenancy/sample/who-may-do-what.md#shifts-and-their-guests).

## With Tenancy

The two packages do not reference each other. In a project that references both, Membership's generator writes these
for each member class whose members are seats: a class that returns what the rules and the services need from Tenancy, the
registration `Add{Resource}MembershipWithTenancy`, and, for a role class kept for the resource, a class that makes the
tenant's starter roles ([Starter roles with Tenancy](permissions-and-roles.md#starter-roles-with-tenancy)). The tutorial uses
them throughout:

- the member class over `SeatId` ([step 1](tutorial.md#step-1-the-board-its-members-and-its-roles));
- the context ([step 3](tutorial.md#step-3-where-it-is-stored));
- the registration ([step 5](tutorial.md#step-5-the-modules-registration-and-the-host));
- a tenant's starter roles ([step 7](tutorial.md#step-7-members));
- reach from above ([step 8](tutorial.md#step-8-reach-from-above));
- the access manager over seats ([step 9](tutorial.md#step-9-what-the-caller-may-do-on-a-board)).

The [Tenancy sample](../tenancy/the-sample.md#who-may-do-what-in-the-sample) uses them at scale: a project's crew, with
project roles that each tenant makes from three starter roles.

### What the generated class does

- **A member is the caller's seat**, as Tenancy found it. A caller without an active seat in the tenant is refused
  before anything is read, with Tenancy's code: `Tenancy.NotSeated`, `Tenancy.Seat.Suspended` or
  `Tenancy.Tenant.Required`. This applies to lists (`[SeenWith]`) as well. A suspended seat reaches nothing, whatever
  rows name it.
- **System work is nobody's member.** It holds every permission where the rules let its scope
  through. So Tenancy's own work, in the `tenancy` scope, holds nothing on a board
  ([System work](checks-and-saves.md#system-work)).
- **A new member's seat must be active in the caller's tenant.** Otherwise the member service refuses with
  `Membership.Member.NotActive`. The class reads that one seat by its id, through Tenancy's `SeatToAdmitAsync`. It reads
  the seat whatever seats the caller reads, so a [read rule on your seat class](../tenancy/postgres.md#default-read-policies-for-seats-and-invitations)
  and `NarrowOutsideSeats` leave it as it is. A seat of another tenant, one that is not active and an id no seat has
  get the same refusal.
- **A permission held at the resource's unit or above reaches the resource**, with `Via` set to `Above`. Tenancy
  answers the place of its unit kind, the property marked `[At]` whose type is the unit id, nullable or not. A place of
  another kind is answered by something else, or by nothing. Only a permission in Tenancy's catalogue can be held there. A module's `[Permissions]` classes are part of the catalogue
  ([Declaring a module's permissions](../tenancy/roles-and-permissions.md#declaring-a-modules-permissions)).
  Asking about a permission marked `FromAbove = false` is not an error. Nobody holds such a permission from above.
- **A role given for a limited time** reaches the resource until the role ends. The hold does not name that moment,
  so a rule that needs that moment reads it from Tenancy.
- **The tenant's roles.** When the member class holds the tenant's roles, the class returns which roles in use give
  a permission, and whether a role exists. An archived role gives nothing, even where it is still held.
- **The permission that changes the custom roles** (`Roles.Custom(managedWith: ...)`) is held for the whole tenant
  or not at all. The role service refuses a caller without it with `Tenancy.NotPermitted`, and a caller without an
  active seat with Tenancy's own code. A permission that is not in Tenancy's catalogue is held by nobody.
- **A change to the caller's own place** is saved as system work in the caller's tenant, in the resource's scope, for
  the caller's seat ([The caller's own place](resources-and-members.md#the-callers-own-place)). The history names the
  seat.
- **Rules that take the member from the token are refused** when you register: `MemberSource.CurrentUserId` and
  `MemberSource.Claim(...)`. A seat id is over the same type of value as a user id, so the registration would read a
  user id as a seat id.
- **A port you registered earlier is kept.**

### Kinds of seat and fellow members

The generated class implements two more ports, so the two packages share what a seat's kind decides:

- **`IMemberKinds<TResourceId, SeatId>`** answers a seat's kind and whether it is inside the organization, from
  Tenancy's read of that one seat. The member service copies both onto the member row
  ([The member's kind](resources-and-members.md#the-members-kind)).
- **Tenancy's `ISeatFellows<SeatId>`** forwards to Membership's `IFellowMembers`. It answers the members now of every
  resource the caller is a member of now. Tenancy's `SeatService` reads those seats for a seat outside the organization
  ([What a seat outside the organization reads](../tenancy/postgres.md#what-a-seat-outside-the-organization-reads)).

The generator also writes a public class of marks per resource, such as `GeneratedBoardMembershipMarks`, which the
export finds without a line of yours:

| Mark | Property | Read by |
|---|---|---|
| `[TenancyFellowSeats]` | `FellowSeatsOf`, the resource's id type | Tenancy's contribution, which lets a seat outside the organization read the seats of its fellow members |
| `[MemberKindSource]` | `Kinds`, a `MemberKindSource` that names the member class and `seat_to_admit` | Membership's contribution, which writes the kind guard on Postgres ([The kind guard](postgres.md#the-kind-guard)) |

The registration also adds the start-up check `membership.kinds-fit-the-catalogue.<name>`. The check refuses rules that
name a kind the catalogue does not declare, and a kind in two role sets. The check also refuses a permission that manages
access and lists a kind outside the organization, unless the role set of that kind has `membersMayManage: true`
([Kinds of seat and role sets](permissions-and-roles.md#kinds-of-seat-and-role-sets)).

A member class that holds the tenant's roles (`Roles.External`) and declares no `sets` has one role set, for the kinds inside
the organization. The member service refuses to add a seat outside the organization to a
resource with only this role set. The refusal is `Membership.Member.Kind-InNoSet`.

### Resource roles and tenant roles

The organization's roles live in Tenancy. They are given at a unit and count below it. A resource's own roles live in
Membership and count on that resource alone. A member class that holds roles by Tenancy's role id holds the tenant's
roles instead:

| | Resource roles | Tenant roles on the member list |
|---|---|---|
| The member class | `[Member<BoardMemberId, SeatId, BoardRoleId, Board>]` | `[Member<LabTechnicianId, SeatId, RoleId, Lab>]` |
| The rules say | `Roles.Custom(...)` | `Roles.External(TenancyFunctions.RolesWithPermission)` |
| A role of the organization | reaches the resource from above | reaches the resource from above, and also gives its permissions where it is given on the member list, limited to what a role may give |

A role of the tenant for a resource has the audience `RoleAudience.Resource`
([The audience of a role](../tenancy/roles-and-permissions.md#the-audience-of-a-role)). List the roles that a member can get
with `roles.ListAsync(RoleAudience.Resource, cancellationToken)`. The member service accepts a role of either audience. An
application that refuses an `Organization` role on a resource checks `role.Audience` in its handler, or registers an
`IMemberRolePolicy`. [Roles that a member can hold](#roles-that-a-member-can-hold) describes a policy on the permissions of
the role. A resource with guests also has roles for guests ([Tenant roles for guests](#tenant-roles-for-guests)).

A role of the tenant can be for one resource
([A role for one resource](../tenancy/roles-and-permissions.md#a-role-for-one-resource)). `FoundRole.ResourceId` holds the id
of that resource. The member service refuses the role on another resource, with `Membership.Role.NotForMembers`. List the
roles for the members of one lab with `roles.ListForResourceAsync(lab.Id.Value, cancellationToken)`.

### Tenant roles for guests

A guest is a seat outside the organization, such as Mira, who works for a client of Harbor Works. A workshop can have guests
beside its staff. The rules then declare two role sets under `Roles.External`:

```csharp
Roles.External(
    TenancyFunctions.RolesWithPermission,
    sets:
    [
        RoleSet.Named("Staff", kinds: [SeatKinds.InOrganization]),
        RoleSet.Named("Visitors", kinds: [HarborSeatKinds.Guest], membersManagedWith: WorkshopPermissions.Visitors),
    ])
```

- The sets hold names, kinds and a permission. The sets hold no roles, because the tenant makes its roles in Tenancy.
- Declare the set of the staff first. A member of the first set gets the tenant's roles with the audience `Organization` or
  `Resource`. A member of another set gets the roles with the audience `RoleAudience.Outside`.
- A role with the audience `Outside` can name kinds of seat
  ([The kinds of seat of a role](../tenancy/roles-and-permissions.md#the-kinds-of-seat-of-a-role)). The member service gives the role
  only to a member of these kinds. A role without kinds is for every kind outside the organization.
- The rules can have more sets, one for each kind outside the organization
  ([Several kinds outside the organization](#several-kinds-outside-the-organization)).
- The member service takes the set from the kind of the seat. The member service refuses a role of the other set with
  `Membership.Role.NotInSet`.
- Changing the members of the first set requires the permission marked `ManagesMembers`. Changing the members of another
  set requires its `membersManagedWith`. On Postgres the policy of the member table checks the same permission for each row.
- Rules without `sets` have one set, for the kinds inside the organization. A role with the audience `Outside` is then in no
  set, so nobody can hold that role on the resource.
- `Kinds` on a permission lists the kinds of seat that can hold the permission
  ([Kinds of seat and role sets](permissions-and-roles.md#kinds-of-seat-and-role-sets)). A role for guests gives a guest only the permissions
  that list the kind of the guest.

The diagram shows who can hold which role in the workshop Crane shed. Purple is a role, green is a member who can hold the
role, and red is a member for whom the member service refuses the role.

```mermaid
flowchart LR
    lead["<b>Workshop lead</b><br/><small>audience Resource</small>"] --> leo["<b>Leo</b><br/><small>set Staff</small>"]
    visitor["<b>Workshop visitor</b><br/><small>audience Outside</small>"] --> mira["<b>Mira</b><br/><small>set Visitors</small>"]
    visitor -. refused .-> tove["<b>Tove</b><br/><small>set Staff</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class lead,visitor strong
    class leo,mira good
    class tove bad
```

A guest and a seat inside the organization can hold different permissions to see the same resource. For example, a guest such as Mira visits a quay
without reading the list of the crew. Mark one `EveryMember` permission for each side. The generator reports
[DDD00093](../diagnostics.md#ddd00093) when the two permissions have a kind in common:

```csharp
[On<Quay>(EveryMember = true, Description = "See a quay and its crew")]
public const string View = "quays.view";

[On<Quay>(EveryMember = true, Kinds = [HarborSeatKinds.Guest], Description = "See a quay as a guest")]
public const string Visit = "quays.visit";
```

- A guest sees the quay with `quays.visit` and does not hold `quays.view`. The access check refuses a guest who sends a
  request that requires `quays.view`, such as the list of the crew.
- `MembershipRules.EveryMemberPermissions` lists both permissions. `EveryMemberPermission` is the permission for the kinds
  inside the organization. A caller above the resource sees the resource only with `EveryMemberPermission`.

### Several kinds outside the organization

Harbor Works has guests who visit a workshop and contractors who repair a crane there. Each kind gets a role set with a
permission that manages the set:

```csharp
Roles.External(
    TenancyFunctions.RolesWithPermission,
    sets:
    [
        RoleSet.Named("Staff", kinds: [SeatKinds.InOrganization]),
        RoleSet.Named("Visitors", kinds: [HarborSeatKinds.Guest], membersManagedWith: WorkshopPermissions.Visitors),
        RoleSet.Named("Contractors", kinds: [HarborSeatKinds.Contractor], membersManagedWith: WorkshopPermissions.Contractors),
    ])
```

The member service compares the kind of the seat with `Role.Kinds`:

| The role | A guest | A contractor | A seat inside the organization |
|---|---|---|---|
| Workshop lead, with the audience `Resource` | refused | refused | gets the role |
| Workshop visitor, with `Kinds: [guest]` | gets the role | refused | refused |
| A role with the audience `Outside` and without `Kinds` | gets the role | gets the role | refused |

- The refusal is `Membership.Role.NotInSet`.
- A role picker filters on the kind of the person: `roles.Where(role => memberRoles.CanHold(role, kind))`
  ([Roles that a member can hold](#roles-that-a-member-can-hold)).
- A member of a set can manage the set when the set has `membersMayManage: true`
  ([A kind outside the organization that manages members](permissions-and-roles.md#a-kind-outside-the-organization-that-manages-members)).
- While `NarrowOutsideSeats` is on (the default), a seat outside the organization lists no roles of the tenant. A manager
  outside the organization still gives one of the tenant's roles to a member of the set. The member service reads that role by its id
  through `RoleToAdmitAsync(role)`, and on Postgres through the function `role_to_admit(role)`.
- A screen where that manager picks a role needs a query of your application. The handler lists the roles as system work and returns
  the names that the manager may see.

### Roles that a member can hold

A tenant makes its roles and changes their permissions. A role such as People office holds permissions of Tenancy only, so it
gives a member of a workshop nothing. `AddTenancyMemberRoles` of the package `DylansTechStack.Pro.Membership.Tenancy` makes
the member service refuse such a role with `Membership.Role.NotForMembers`:

```csharp
services.AddTenancyMemberRoles<WorkshopId, RoleId>(WorkshopMembership.Rules, "tenant-admin");
```

- A member can hold a role with at least one permission of the resource, and a role without permissions.
- A member cannot hold a role that has only other permissions.
- A member cannot hold the tenant's copy of a starter role that the registration names. In the example that is `tenant-admin`.
- The registration reads the permissions that the role has at that moment, through
  [`TenancyClient`](../tenancy/your-module.md#reading-roles-and-units-from-another-module).

A role picker shows the same roles. Take `TenancyMemberRoles<WorkshopId, RoleId>` and filter the active roles with `CanHold`:

```csharp
var roles = (await tenancy.ListActiveRolesAsync(cancellationToken)).Where(memberRoles.CanHold);
```

`CanHold(role, kind)` also compares the kind of the person with the kinds of the role. A picker for one person calls this overload.

### Where the class is generated

- **In the project that gets `Add{Resource}Membership`.** That is the member class's project, or the project of its
  module that holds the context. The project must reference Tenancy's Entity Framework package. Without Tenancy,
  nothing is generated.
- **Only for seats.** The generator reads Tenancy's ids from your classes declared with Tenancy's templates, in the
  project or in a project it references. A member id that is not the id of your `[SeatAggregate<SeatId>]` class gets
  nothing.
- **A module that refers to the organization only by its ids**, as Boards does, sees none of Tenancy's classes. One
  line in the module names Tenancy's ids, `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]`
  ([tutorial step 2](tutorial.md#step-2-the-permissions-and-the-rules)). The generator then writes the registration
  only for a member class whose member id is the seat id, and the registration names only the context:

  ```csharp
  services.AddBoardMembershipWithTenancy<BoardsContext>(BoardMembership.Rules);
  ```

- **Without that line**, the generator cannot tell which ids are Tenancy's, or a seat id from another id. So each
  member class of the module gets the registration, and the registration takes the tenant, unit and role id types.
  The role id type is left out where members hold the tenant's roles. Call the registration only for a resource whose
  members are seats. For a role class kept for the resource, `makeRole` is required, because the generator does not know
  the tenant id:

  ```csharp
  services.AddBoardMembershipWithTenancy<BoardsContext, TenantId, OrganizationUnitId, RoleId>(
      BoardMembership.Rules,
      makeRole: (provider, tenant, draft) => new BoardRole(BoardRoleId.Create(), tenant, draft, BoardMembership.Rules));
  ```

### What you still write

- **The rules.** A resource of a tenant may take its members from elsewhere, keep roles any of the three ways, or
  have no reach from above. Tenancy's `CurrentSeat` and `UnitsWhereIHold` functions are found without being named. The
  tenant's roles are named: `Roles.External(TenancyFunctions.RolesWithPermission)`.
- **The context**, which maps Tenancy's rows beside the resource:

  | Database | Map with |
  |---|---|
  | Postgres with `AddTenancyPostgres()`, which keeps the rights in the database | `modelBuilder.AddTenancyReadFunctions("tenancy")`, which the generator writes from the `TenancyIds` line. Without the line, the call names the four ids: `AddTenancyReadFunctions<TenantId, SeatId, OrganizationUnitId, RoleId>("tenancy")` ([Read functions for modules](../tenancy/postgres.md#read-functions-for-modules)). `AddTenancyReadModel` is refused there. |
  | a database that does not keep the rights, such as SQLite | `AddTenancyReadModel<...>(...)`, which maps views over Tenancy's tables |

- **Where a resource hangs.** Put `[At]` on its unit property, and on one property for each other kind of place it hangs at.
- **The tenant on your rows.** Membership stores no tenant. Mark the tenant property of the resource and of your role
  class `[OfTenant]`, from `Supporting.Tenancy.Abstractions`. Tenancy's convention keeps both classes inside their
  tenant, and Membership's mapping gives the role class its two unique indexes per tenant
  ([Which customer a role belongs to](permissions-and-roles.md#which-customer-a-role-belongs-to)). The generator writes
  what makes a tenant's starter roles
  ([Starter roles with Tenancy](permissions-and-roles.md#starter-roles-with-tenancy)).
- **Handlers that need the caller's tenant or seat** take Tenancy's access manager, `TenancyAccessManager`, as the
  tutorial's `OpenBoardHandler` does. It also begins system work in the module's scope
  ([System work](checks-and-saves.md#system-work)).
- **On Postgres**, the export writes Tenancy's contribution (from your `[TenancyCatalogue]`) and each resource's
  contribution together. So a resource's function finds Tenancy's functions in any schema. A function name that
  nothing defines is refused. What a seat reads inside its tenant is your
  [row access rule](postgres.md#the-six-functions).

## An organization of your own

You implement the ports the rules need, in one class that you pass to the registration. The registration registers
each port the class implements, for that resource. A port registered earlier is kept. A port that nothing implements
is refused at start-up, with a message that names what to register. This example is a crate in a depot, with all
three settings used:

```csharp
// A member is a porter of the depot, and a role is one of the depot's
[Member<CratePorterId, PorterId, DepotRoleId, Crate>]
public sealed partial class CratePorter;

[AggregateRoot<CrateId>]
public sealed partial class Crate
{
    [At] public BayId BayId { get; private set; }               // the bay the crate stands in
    [Owner] public PorterId OwnerId { get; private set; }
    public partial IReadOnlyList<CratePorter> Porters { get; }
}

[Permissions]
public static class CratePermissions
{
    [On<Crate>(EveryMember = true, Description = "See a crate")] public const string See = "crates.see";
    [On<Crate>(Description = "Pack a crate")] public const string Pack = "crates.pack";
    [On<Crate>(Owner = false, InRoles = false, Description = "Move a crate")] public const string Move = "crates.move";   // held only from above
    [On<Crate>(Description = "Scrap a crate")] public const string Scrap = "crates.scrap";
}

// The depot's functions in the database, each named once, by its logical name. The one that answers the bays is
// marked once for the bay's kind: every resource that stands in a bay is reached through it.
public static class DepotFunctions
{
    public static DatabaseFunction CurrentPorter { get; } = new("depot", "current_porter");
    public static DatabaseFunction RolesWithPermission { get; } = new("depot", "roles_with_permission");
    public static DatabaseFunction BaysWhereIHold { get; } = new("depot", "bays_where_i_hold");

    [PlacesWhereIHold]
    public static PlacesWhereIHold Bays { get; } = PlacesWhereIHold.Of<BayId>(BaysWhereIHold);
}

public static MembershipRules Rules { get; } = MembershipRules.For<Crate>(
    Roles.External(DepotFunctions.RolesWithPermission, otherPermissions: OtherPermissions.AllBut("depot.manage")),   // the depot's roles, without the depot's own permission
    members: MemberSource.Resolved(DepotFunctions.CurrentPorter),
    reachFromAbove: true);                                       // the bay's kind says who answers it

// The context's AddDDDToolkitConventions() maps the porters. Where a crate stands comes from its [At] property.

// Services: the resource, with the class that implements the depot's ports
services.AddCrateMembership<DepotContext, CratesInTheDepot>(CrateMembership.Rules);
```

The class that implements the ports for the depot:

```csharp
public sealed class CratesInTheDepot(DepotDesk desk, DepotContext db)
    : ICurrentMember<CrateId, PorterId>, IMemberRoles<CrateId, DepotRoleId>,
      IRolesWithPermission<CrateId, DepotRoleId>, IPlacesReached<CrateId, BayId>
{
    // The caller's member id, or null. Uses only what is already known of the caller.
    public PorterId? Find(CurrentUserSnapshot user) => desk.ActivePorterOf(user);

    // The roles that give a permission, as a query that runs inside the statement that asks
    public IQueryable<DepotRoleId> RolesWith(DbContext context, CurrentUserSnapshot user, string permission)
        => context.Set<DepotRolePermission>().Where(given => given.Permission == permission).Select(given => given.RoleId);

    // The places where the caller holds a permission, and every place below them
    public IQueryable<BayId> PlacesReached(DbContext context, CurrentUserSnapshot user, string permission)
    {
        var id = user.Id;
        return from porter in context.Set<Porter>()
               where porter.UserId == id && porter.Active       // a porter the depot let go holds nothing
               join hold in context.Set<BayHold>() on porter.Id equals hold.PorterId
               where hold.Permission == permission
               join path in context.Set<BayPath>() on hold.BayId equals path.AboveId
               select path.BayId;
    }

    // The role, where it exists, in the first role set. The member service calls this before a role is given.
    public async ValueTask<FoundRole?> FindAsync(DepotRoleId role, CancellationToken cancellationToken)
        => await db.Roles.AnyAsync(kept => kept.Id == role && kept.InUse, cancellationToken) ? new FoundRole(null) : null;
}
```

- **You decide who a member is.** The package calls `Find` for every signed-in caller. Return `null` for a caller who
  does not count, whatever rows name that caller. `Find` reads nothing from the database. Look the caller up once,
  where the request begins. `Require` refuses a caller outright, before anything is read. By default `Require`
  refuses nobody.
- **The package calls `PlacesReached` for every signed-in caller**, including the callers `Find` returns `null` for.
  So check there too whether the caller still counts. If you answer from the user id alone, somebody you let go keeps
  what they held.
- **A role gives a permission of the crate only where a role may give it** (`InRoles`), or where `otherPermissions`
  lets it through. `AllBut("depot.manage")` lets through the permissions of every other module, except the depot's
  own permission. Without `otherPermissions`, a role gives no permission of another module. Nothing held from above is
  limited this way.

### Your functions on Postgres

The six functions call yours by their logical names (`owner/name`). The rules name two of them. The third answers a
kind of place, and you mark it once for that kind. You write three functions:

- one without parameters that returns the caller's member id, or `NULL`;
- one that takes a permission and returns the role ids;
- one that takes a permission and returns the places, marked `[PlacesWhereIHold]` for its kind of place.

One marked function answers a kind of place of your own for every resource that hangs at a place of that kind. A crate
and a pallet that both stand in bays share `depot/bays_where_i_hold`. In C# each resource keeps its own
`IPlacesReached<TResourceId, BayId>` beside it.

Define them in [a contribution of your own](../row-level-security.md#policies-a-package-ships). The project that runs
the export lists it with `[assembly: UseRowAccessContribution(typeof(DepotRowAccess))]`. The example is shortened to
the first function:

```csharp
public sealed class DepotRowAccess : IRowAccessContribution
{
    public string Owner => "depot";

    public RowAccessContributionResult? Contribute(DbContext context, RowAccessExport export)
    {
        if (context.Model.FindEntityType(typeof(Porter)) is not { } porters)
        {
            return null;                                        // this context does not map the depot
        }

        var id = RowAccessModel.Column(porters, nameof(Porter.Id));
        var user = RowAccessModel.Column(porters, nameof(Porter.UserId));
        var active = RowAccessModel.Column(porters, nameof(Porter.Active));
        return new(
            Functions:
            [
                // depot/current_porter: runs as its owner, and is granted to nobody
                new ContributedFunction(DepotFunctions.CurrentPorter.Name, "", "uuid",
                    $"SELECT p.{id} FROM {RowAccessModel.Table(porters)} p WHERE p.{user} = {{user:uid}} AND p.{active}",
                    SecurityDefiner: true),
                // depot/roles_with_permission and depot/bays_where_i_hold: each takes the permission as text, and returns a set
            ],
            Policies: [],
            Statements: []);
    }
}
```

- **Name each function once**, as a `DatabaseFunction` that the rules, the mark and the contribution read. The export
  refuses a name that nothing defines. The start-up check refuses functions written from rules that name other
  functions.
- **Mark one function for each kind of place.** The export refuses two marks for a kind that a resource's place has.
  It refuses a mark for a kind that a package answers as well, such as Tenancy's unit id. A mark for a kind that no
  resource hangs at is not used.
- **Grant your functions to nobody.** The six functions run as their owner, so no caller needs yours. Without a
  grant, no caller can ask who it is or which roles give what.
- **Select the caller's rows with a condition of your own**, such as the caller's id or a claim. Do not rely on a
  policy. The six functions call yours as their owner, past your tables' policies, so a policy that limits rows to
  the caller has no effect there. The two functions that take a permission are never called without one.
- **On a database without Membership's functions, the rules name no function.** Write `MemberSource.Resolved()` and
  `Roles.External()`. The rules always say `reachFromAbove: true`, and a mark does nothing in C#.
