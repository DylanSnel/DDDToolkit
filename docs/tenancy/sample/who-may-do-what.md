---
title: "The sample: who may do what"
sidebar_label: Who may do what
---

# Who may do what, in the sample

How the [sample](../the-sample.md) decides who may send each request, from the layers of a module to the save, and
what its routes return. The people are in [the seed data](../the-sample.md#the-seed-data). [Who may do what](../who-may-do-what.md)
describes the same rules from Tenancy's side.

## The layers of a module

Each module is a folder with one project per layer.
`Modules/Directory.Build.props` gives each project the
module name of its folder ([A module named by its folder](../../modules.md#a-module-named-by-its-folder)).

| Project | Contains |
|---|---|
| Domain | The classes and their rules, in one folder per aggregate. |
| Application | The requests, each a command or query with its handler, in one folder per feature. Also the module's request interface, the access check for the module's own cases, and the ports. |
| Infrastructure | The context, the migrations, the port adapters and their registration. Only this project references Entity Framework. |
| API | The routes and the GraphQL fields and types, in the same feature folders, and the module's entry point. Only this project references ASP.NET Core. |
| Contracts | The types that other modules may use. Inspections publishes nothing, so it has no Contracts project. |

- `Add{Module}Module` registers the module, GraphQL included.
- The host maps the routes in groups, one group per audience, and sets the requirement of each group:
  - `Map{Module}Module` maps the routes for callers with a seat.
  - `Map{Module}Operations` maps the routes for operators, the application's staff.
  - Tenants' `MapTenantsSeatsOfMine` and `MapTenantsInvitationAcceptance` map the routes for a signed-in person who
    has no seat yet.
- The host references only the API project of each module. Inside a module, the API project references Application
  and Infrastructure. Infrastructure references Application, Application references Domain, and Domain references
  Contracts.
- The Domain projects of Projects and Inspections also reference `Tenants.Contracts` for the ids. The Domain and
  Application projects of Inspections also reference `Projects.Contracts`.
- **Two ports.** `ProjectsInfrastructure.cs`
  registers both:
  - A command that changes the project itself loads, changes and saves it through `IProjectRepository`. The repositories work
    on the request's context, which is the request's unit of work. A command on the crew or on the project roles
    calls the services the Membership package writes, `CrewMemberService` and `ProjectRoleService`. They load and
    save on the same context.
  - A query reads through `IProjectReads`, on a context of its own. The queries of one request may run at the same
    time, and a context runs one query at a time.
- A read uses Tenancy's queries as `IQueryable` sets. So "the projects a seat may see" stays one SQL statement. A read
  returns plain records. It never returns an entity.
- **Pools** (`PostgresPools.AddContext`). The host keeps one pool for requests and one for background work. A read
  borrows a context for its one query. The request's context is taken from the pool on first use and returned when
  the request ends.
- [`Examples/README.md`](../../../Examples/README.md#the-tenancy-sample) lists every project.
  [Folders inside the layers](../../modules.md#folders-inside-the-layers) shows every folder.

## From the route to the handler

A route checks nothing itself. It builds a command or query from its arguments and sends it. The request then passes
the tracing behavior and the module's access behavior. The toolkit's generator writes the access behavior from the
module's request interface ([What a request requires of its caller](../who-may-do-what.md#what-a-request-requires-of-its-caller)).
The behavior calls the module's access checks before the handler runs.

The diagram follows Leo as he closes Pier 7, and shows which class does what. The purple band is the access check:

```mermaid
sequenceDiagram
    participant Route as Route, ISender,<br/>tracing
    participant Behavior as ProjectsAccess<br/>Behavior
    participant Check as MemberAccess<br/>Check
    participant Handler as CloseProject<br/>Handler
    participant Store as IProjectRepository

    Route->>Behavior: Send(CloseProject)
    rect rgba(91, 46, 201, 0.14)
        Behavior->>Check: projects.close on Pier 7?
        Check->>Check: Leo holds projects.close<br/>as the owner. Pier 7 is at<br/>version 7, the If-Match version.
        Check-->>Behavior: allowed
    end
    Behavior->>Handler: CloseProject
    Handler->>Store: LoadAsync(Pier 7, If-Match)
    Store-->>Handler: the project, tracked
    Handler->>Handler: project.Close()
    Handler->>Store: SaveAsync()
    Handler-->>Route: done, the route returns 204
```

The command declares its requirement with attributes. The module's request interface is one line
(`CloseProject.cs`,
`IProjectsRequest.cs`):

```csharp
public sealed record CloseProject([OnResource(ProjectPermissionNames.Close)] ProjectId Id, [ExpectedVersion] long? ExpectedVersion = null) : ICommand, IProjectsRequest;

[AccessRequests, InTenant]   // the generator writes ProjectsAccessBehavior from this, with [InTenant] as the module's default
public partial interface IProjectsRequest : IRequireAccess;
```

- A refused request never reaches its handler. Its trace gets a tag with the refusal code.
- A handler saves through the repositories. One command is one unit of work.
- A handler cannot be reached another way:
  - The host does not start when a module's access behavior is missing
    ([start-up check](../../startup-checks.md) `access.behaviors-registered`).
  - Code that calls a handler directly, instead of sending the request, gets warning
    [DDD00061](../../diagnostics.md#ddd00061).

### Which check decides which case

Each module writes its request interface, marked `[AccessRequests]`, and an access check for its own cases only. The
packages and the toolkit bring the checks for the other cases:

| Case | Decided by | The check is registered for |
|---|---|---|
| A permission at a unit | Projects, in `ProjectsAccessCheck` | Projects' requests |
| A permission on a project, asked of Projects' gate | Inspections, in `InspectionsAccessCheck` | Inspections' requests |
| A permission on a project | The Membership package, in `MemberAccessCheck` | Projects' requests |
| In a tenant, a permission for the whole tenant or at a unit, or an operator | The Tenancy package | Every module's requests |
| Signed in, the caller's own value (`Own`), or `All` or `Any` of other cases | The toolkit | Every module's requests |

- The Tenants module writes no access check. Tenancy's checks and the toolkit's checks decide every case that its
  requests declare.
- Projects sets `[InTenant]` as its [module default](../../access-requirements.md#a-modules-default). So a Projects
  request that any seat may send declares nothing itself.
- When no registered check decides a case, the request is stopped where it is sent.

### From the check to the save

The Membership pages describe [the full path](../../membership/checks-and-saves.md#from-the-check-to-the-save). In the
sample:

- The handler loads the project that its command names, at the version in `If-Match`. If the project changed since,
  the response is 409 `concurrency-conflict`.
- Three things protect the write: the version, the project's rules, and the database, which checks every row as the
  caller. A caller who has lost every permission that writes the row by the time of the save gets 403
  `Access.Refused`.
- The sample leaves out [the expert hold](../../membership/checks-and-saves.md#the-expert-hold). The expert hold ties
  the save to the version that the check read.

## What each request declares

Each request declares who may send it. The handler then checks what only the handler can know. **Seen with** a
permission means that the permission filters the query's SQL statement. The query leaves out what the caller does
not reach. It refuses nobody for seeing nothing.

| Projects request | Declares | The handler also checks |
|---|---|---|
| `VisibleProjects`, `AllCrewMembers`, `PermissionOnProject` | Seen with `projects.view`. | `AllCrewMembers` and `PermissionOnProject` ask about one project, and return `Membership.Resource.NotFound` when it is out of sight. `PermissionOnProject` first returns `Tenancy.Role.Permission-Unknown` for a permission the catalogue does not know. |
| `ProjectsById`, `CrewsOfProjects`, `AbilitiesOnProjects`, `PermissionsOnProjects` | Seen with `projects.view`. | A project out of sight is left out of the result. |
| `ProjectDetail` | `projects.view` on the project. | What the caller may do, checked with the permission of each command. |
| `PermissionsHeldAtRoot`, `TenantProjectRoles`, `ProjectRolesById` | In a tenant, the module default. | A role's permissions are returned only to a caller with `tenancy.roles.manage` for the whole tenant. |
| `TenantProjects` | An operator only. | |
| `RenameTenantProject` | An operator only, in the tenant its `[ForTenant]` member names. | The project exists and is open. The handler runs as operator work in that tenant. |
| `OpenProject` | `projects.open` at the unit. A request that names an owner also needs one of these: the owner is the caller's own seat, or the caller holds `projects.owner.change` at the unit (`AccessRequirement.All`, `Any`, `Own`). | The unit is active. The number is free in the tenant (`projects.number-taken`). The crew manager admits the owner's seat. |
| `ChangeProjectName`, `PlanProject` | `projects.edit` on the project. | |
| `MoveProjectToUnit` | `projects.edit` on the project and `projects.open` at the new unit, with a marker on each (`AccessRequirement.All`). | The new unit is active. |
| `CloseProject`, `ReopenProject` | `projects.close` on the project. | |
| `AddCrewMembersCommand` | `projects.crew.manage` on the project. | The command puts several seats on the crew in one save. The crew member service does the checks of `AddCrewMember` for each seat that is not on the crew yet. A seat on the crew keeps its roles and its period. |
| `AddCrewMember`, `GiveCrewRole` | `projects.crew.manage` on the project. | The crew manager checks that a new member's seat is active, and that a role is one of the tenant's project roles in use. An end that has passed is `Membership.Period-Invalid`. |
| `ChangeCrewRolePeriodCommand` | `projects.crew.manage` on the project. | The member holds the role (`Membership.Role.NotHeld`), and the end is after the start (`Membership.Period-Invalid`). |
| `TakeCrewRole`, `RemoveCrewMember` | `projects.crew.manage` on the project. | When a seat changes its own place on the crew, the crew manager saves the change as the module's work. |
| `AddGuest`, `RemoveGuest` | `projects.guests.manage` on the project. | The crew manager takes the set from the seat's kind and asks that set's permission again. A team role for a guest is `Membership.Role.NotInSet`. |
| `ChangeProjectOwner` | `projects.owner.change` on the project. | The new owner's seat is active. The old owner stays on the crew in the project role that `FormerOwnerRole` names, or leaves the crew. |
| `ListWorkshopsQuery` | Seen with `projects.workshops.view`. | |
| `GetWorkshopQuery` | `projects.workshops.view` on the workshop. | |
| `ListWorkshopStaffQuery` | In a tenant, the module default. | The DataLoader of the members returns `Membership.Resource.NotFound` for a workshop that the caller does not see. |
| `OpenWorkshopCommand` | `projects.workshops.open` at the unit. | The unit is active. The member service admits the seat of each lead. |
| `AddWorkshopStaffCommand` | `projects.workshops.staff` on the workshop. | The member service admits the seat, and refuses a role for another workshop (`Membership.Role.NotForMembers`). |
| `AddWorkshopVisitorCommand` | `projects.workshops.visitors` on the workshop. | The member service admits the seat, and refuses a role for the other role set (`Membership.Role.NotInSet`). |
| `ChangeWorkshopLeadsCommand` | `projects.workshops.staff` on the workshop. | The last lead stays (`Membership.Owner.Last`). |
| `PlanShiftCommand` | `projects.crew.manage` on the project. | The member service admits the seat of the caller as the first foreman. |
| `GetShiftQuery` | `projects.shifts.view` on the shift. | |
| `AddShiftMemberCommand` | `projects.shifts.people` on the shift. | The member service admits the seat, refuses a guest who is not on the crew of the project (`Membership.Member.NotFromPlace`), and refuses a role for the other role set (`Membership.Role.NotInSet`). |
| `MakeProjectRoleCommand`, `RenameProjectRoleCommand`, `SetProjectRoleDescriptionCommand`, `SetProjectRolePermissionsCommand`, `ArchiveProjectRoleCommand` | `tenancy.roles.manage` for the whole tenant. | The role service checks the same permission, which the rules of the projects name in `managedWith`. |

| Inspections request | Declares | The handler also checks |
|---|---|---|
| `ProjectInspections`, `InspectionDetail` | `projects.view` on the project. | For the list: whether the caller may record an inspection. |
| `InspectionsOfProjects` | `projects.view` on each project. A project out of reach is left out. | The handler asks Projects' gate once, for all the projects. |
| `ProjectsOpenToRecording` | `inspections.record` on each project. A project out of reach is left out. | The handler asks Projects' gate once, for all the projects. |
| `RecordInspection` | `inspections.record` on the project. The project is open, and the caller is a seat. | Days outside the planned range return `inspections.outside-planned-range`. |
| `TenantProjectInspections` | An operator only. | |

Inspections checks no permission itself. Its access check calls Projects' gate, `IProjectGate.AskAsync`, and turns
the result into a refusal:

- A project out of sight returns `Membership.Resource.NotFound`.
- A closed project returns `projects.closed`, for a request that adds an inspection.
- A permission the caller does not hold returns `Membership.NotPermitted`.

Most Tenants requests hand their work to one of Tenancy's services. The service checks again what the request
declared, and then its own rules. The table names each service's method. The reference lists them under
[Tenants](../reference/services.md#tenants), [Organization](../reference/services.md#organization),
[Seats](../reference/services.md#seats), [Roles](../reference/services.md#roles) and
[Invitations](../reference/services.md#invitations):

| Tenants request | Declares | Then |
|---|---|---|
| `SeatsOfMine` | Signed in. It returns the caller's own seats, before any tenant is chosen, found by the token's verified identity. | |
| `OverviewOfMine`, `OrganizationUnits`, `TenantSeats`, `TenantRoles`, `SeatsById`, `OrganizationUnitsById`, `RolesById`, `CatalogueContents`, `UnitsWhereIHold`, `OpenInvitations` | In a tenant. | Most go to a service's reads: `SeatService.WhoAmIAsync`, `ListAsync` and `ByIdAsync`, `OrganizationService.ListUnitsAsync` and `UnitsByIdAsync`, `RoleService.ListAsync` and `ByIdAsync`. `InvitationService.ListOpenAsync` returns open invitations only for units where the caller holds `tenancy.seats.invite`. |
| `AddOrganizationUnit`, `MoveOrganizationUnit`, `ArchiveOrganizationUnit` | `AddOrganizationUnit` declares `tenancy.units.manage` at the parent. A move or an archive declares only "in a tenant". | `OrganizationService.AddUnitAsync`, `MoveUnitAsync`, `ArchiveUnitAsync`. The sample sets its `kind` field in the callback. |
| `ChangeTenantShape` | `tenancy.settings.manage` for the whole tenant. | `TenantService.ChangeShapeAsync` |
| `MakePlacement`, `WithdrawPlacement` | `tenancy.seats.manage` at the unit. | `SeatService.PlaceAsync`, `WithdrawAsync` |
| `MakeGrant`, `RevokeGrant` | `tenancy.grants.manage` at the unit. | `SeatService.GrantAsync`, `RevokeAsync` |
| `SuspendTenantSeat`, `ReactivateTenantSeat`, `DeactivateTenantSeat` | `tenancy.seats.manage` for the whole tenant. | `SeatService.SuspendAsync`, `ReactivateAsync`, `DeactivateAsync` |
| `SeatGrants` | `tenancy.seats.manage` for the whole tenant, or at the unit asked about (`?unit=`). | `SeatService.OverviewAsync` |
| `CreateTenantRoleCommand`, `SetRolePermissionsCommand`, `ArchiveTenantRoleCommand` | `tenancy.roles.manage` for the whole tenant. | `RoleService.CreateAsync`, `SetPermissionsAsync`, `ArchiveAsync` |
| `CreateRoleForResourceCommand` | `tenancy.roles.manage` or `tenancy.roles.create-for-resource` for the whole tenant (`AccessRequirement.Any`). | `RoleService.CreateForResourceAsync` |
| `OpenRoleToEveryResourceCommand` | `tenancy.roles.manage` for the whole tenant. | `RoleService.OpenToEveryResourceAsync` |
| `InvitePerson`, `CancelInvitation` | `InvitePerson` declares `tenancy.seats.invite` for the whole tenant. A cancel declares only "in a tenant". | `InvitationService.IssueAsync`, `CancelAsync` |
| `InviteGuest` | `tenancy.externals.invite` at the unit. | `InvitationService.IssueOutsideAsync`, with the kind `guest` |
| `AcceptInvitation` | Signed in, with no seat yet. | `InvitationService.AcceptAsync` |
| `ProvisionTenantCommand` | An operator only, with the operator permission `platform.tenants.manage`. | `TenantService.ProvisionAsync`, `InvitationService.IssueAsync` |
| `CloseTenantCommand`, `ReopenTenantCommand` | An operator only, in the tenant that the `[ForTenant]` member names, with the operator permission `platform.tenants.manage`. | `TenantService.CloseAsync`, `ReopenAsync` |
| `ChangeSeatLicenceCommand` | An operator only, in the tenant that the `[ForTenant]` member names, with the operator permission `platform.tenants.manage`. | `SeatService.ChangeLicenceAsync` |
| `RenameSeat` | The caller's own seat, or `tenancy.seats.manage` for the whole tenant (`[OrOwn]`). | No service. The rule is the sample's own ([How a seat is shown](../names-and-languages.md#how-a-seat-is-shown)). A column rule enforces it in the database. |
| `MarkTenantAsDemo` | In a tenant. No route sends it. | No service. The handler accepts only system work in the tenant it marks. Anyone else gets `Access.SystemOnly`. |
| `AccessHistory` | `tenancy.history.view` for the whole tenant. | |
| `AllTenants`, `TenantAccessHistory` | An operator only. | `AllTenants` uses `TenantService.ListAsync`. |

A Tenants request declares the first thing that its service checks. So the access behavior refuses with the same
code and permission as the service. Two test classes hold the tables above:

- `AccessDeclarationTests` fails for a request that declares nothing, and checks every request against these tables.
- `RequestPipelineTests` checks that the access behavior and the service refuse in the same way.

## How a seat reaches a project

A seat reaches a project in two ways. One query checks both:

- **Through the organization.** A role granted at a unit gives its permissions on every project at that unit and
  below it.
- **Through the crew.** A member sees the project while the membership lasts. A project role on the crew gives more
  permissions, on that project only, for the role's own period within the membership.

A crew role never gives `projects.open`, `projects.owner.change` or Tenancy's permissions. Only roles of the
organization give those.

Rhea holds Area manager at North. Purple: Rhea's grant; green: the units and projects it reaches; grey: what it does
not reach.

```mermaid
flowchart TD
    root["<b>Harbor Works</b><br/><small>the root</small>"]
    north["<b>North</b><br/><small>Rhea's Area manager grant</small>"]
    south["<b>South</b><br/><small>not reached</small>"]
    coast["<b>North Coast</b><br/><small>below North</small>"]
    inland["<b>North Inland</b><br/><small>below North</small>"]
    bay["<b>South Bay</b><br/><small>not reached</small>"]
    hq(["<b>HQ refit</b><br/><small>not reached</small>"])
    pier(["<b>Pier 7</b><br/><small>reached</small>"])
    depot(["<b>Inland depot</b><br/><small>reached</small>"])
    bridge(["<b>Bay bridge</b><br/><small>not reached</small>"])
    root --> north
    root --> south
    root -.- hq
    north --> coast
    north --> inland
    south --> bay
    coast -.- pier
    inland -.- depot
    bay -.- bridge
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class north strong
    class coast,inland,pier,depot good
    class root,south,bay,hq,bridge muted
```

Vic reaches a project through the crew. His Observer grant at North Inland ended yesterday, so Inland depot is out of his reach. He
still sees Pier 7, because he is on its crew.

## The organization's roles

The catalogue declares nine starter roles. Each tenant's roles start as copies of the starter roles that are seeded
for the tenant's shape.

| Starter role | Permissions | Manages access | Seeded for |
|---|---|---|---|
| Tenant admin | None listed, which means all. It is the administrators' starter role of a flat tenant. | yes | flat |
| Access admin | All of Tenancy's permissions, `projects.owner.change`, `projects.crew.manage`, `projects.guests.manage`, `projects.view`, `projects.workshops.staff`, `projects.workshops.visitors`, `projects.workshops.view`, `projects.shifts.people` and `projects.shifts.view`. A hierarchical tenant's administrators start with this role. | yes | hierarchical |
| Area manager | `projects.view`, `projects.open`, `projects.edit`, `projects.close`, `projects.crew.manage`, `projects.guests.manage`, `projects.owner.change`, `inspections.record`, `projects.workshops.view`, `projects.workshops.open`, `projects.workshops.staff`, `projects.workshops.visitors`, `tenancy.units.manage`, `tenancy.seats.manage` and `tenancy.grants.manage` | yes | hierarchical |
| Crew lead | `projects.view`, `projects.edit`, `projects.close`, `projects.crew.manage`, `projects.guests.manage` and `inspections.record`. Granted at a unit, it leads every crew there. | yes | every shape |
| Surveyor | `projects.view` and `inspections.record` | no | every shape |
| Observer | `projects.view` | no | every shape |
| People office | `tenancy.grants.manage` | yes | every shape |
| Workshop lead | `projects.workshops.view`, `projects.workshops.staff` and `projects.workshops.visitors`. The role has the audience `Resource`, for the [staff of a workshop](#workshops-and-their-leads). | yes | every shape |
| Workshop visitor | `projects.workshops.view`. The role has the audience `Outside`, for a [guest who visits a workshop](#workshops-and-their-leads). | no | every shape |

- A flat tenant that turns hierarchical gets Access admin and Area manager.
- In a **hierarchical** tenant, Access admin runs access and does none of the work. A seat with only Access admin
  cannot rename, close or record anything. It needs another role for that. For example, Maud may join Pier 7's crew
  as Crew lead.
- An administrators' starter role that lists its permissions must hold every access-managing permission. Otherwise the host
  does not start.

**Which permissions manage access.** All of Tenancy's permissions except `tenancy.history.view`,
`tenancy.roles.create-for-resource`, `tenancy.seats.invite` and `tenancy.externals.invite`, and six of Projects' permissions that the host marks (`AccessManagingPermissions` in
`SampleCatalogue.cs`):

- `projects.owner.change`, because the owner leads the crew until the organization names another owner.
- `projects.crew.manage`, because at a unit it puts anyone on every crew there, in any role, the holder included.
- `projects.guests.manage`, because at a unit it decides which guests see every project there.
- `projects.workshops.staff`, because a seat that holds this permission at a unit can change the leads of every workshop there.
- `projects.workshops.visitors`, because a seat that holds this permission at a unit can add guests to every workshop there.
- `projects.shifts.people`, because a seat that holds this permission on a shift can add people to the shift. A role at a unit does not reach a shift
  ([Shifts and their guests](#shifts-and-their-guests)).

So a seat can give Crew lead or Area manager only when it holds the role's access-managing permissions at the unit,
for at least as long. Nobody can give either role to themselves ([Who may give a role](../roles-and-permissions.md#who-may-give-a-role)).

## Crews and their roles

- **A membership** puts a seat on the crew until a given day, or for good. The membership alone lets the seat see the
  project.
- **A crew role** is given to a member beside the member's other roles, until a day of its own, or for good. It can be
  taken away while the member stays on the crew.
- A seat holds each role at most once on a crew (`projects.crew-role-held`). A role counts only while the membership
  lasts.

The diagram shows Pier 7's crew after two changes in the UI. Vic is on the crew until 1 December and holds Surveyor
until 1 November. Maud has joined with no role. Each membership and each role has its own dates. Purple: the project;
green: a project role that a member holds; grey: no project role.

```mermaid
flowchart LR
    pier["<b>Pier 7</b><br/><small>the project</small>"]
    subgraph crew ["the crew"]
        direction TB
        leo["<b>Leo</b><br/><small>owner, for good</small>"]
        juno["<b>Juno</b><br/><small>member, for good</small>"]
        vic["<b>Vic</b><br/><small>member, until 1 December</small>"]
        maud["<b>Maud</b><br/><small>member, for good</small>"]
    end
    owning(["<b>No project role</b><br/><small>holds by owning</small>"])
    junoSurveyor(["<b>Surveyor</b><br/><small>for good</small>"])
    vicObserver(["<b>Observer</b><br/><small>for good</small>"])
    vicSurveyor(["<b>Surveyor</b><br/><small>until 1 November</small>"])
    none(["<b>No project role</b><br/><small>sees the project</small>"])
    pier --> leo
    pier --> juno
    pier --> vic
    pier --> maud
    leo -.- owning
    juno --> junoSurveyor
    vic --> vicObserver
    vic --> vicSurveyor
    maud -.- none
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class pier strong
    class junoSurveyor,vicObserver,vicSurveyor good
    class owning,none muted
```

| Route | Body | Sends |
|---|---|---|
| `POST /projects/{id}/crew/people` | `{ people: [{ seatId, roleId? }], until? }` | `AddCrewMembersCommand`. |
| `POST /projects/{id}/crew` | `{ seatId, roleId?, until? }` | `AddCrewMember`. A named role is given for the same period. |
| `POST /projects/{id}/crew/{seatId}/roles` | `{ roleId, until? }` | `GiveCrewRole` |
| `PUT /projects/{id}/crew/{seatId}/roles/{roleId}/period` | `{ from?, until? }` | `ChangeCrewRolePeriodCommand`. Without `from` the role keeps its start, and without `until` the role has no end. |
| `DELETE /projects/{id}/crew/{seatId}/roles/{roleId}` | | `TakeCrewRole`. The member stays on the crew. |
| `DELETE /projects/{id}/crew/{seatId}` | | `RemoveCrewMember`, with every role the member holds there. |
| `POST /projects/{id}/guests` | `{ seatId, roleId?, until? }` | `AddGuest`. The seat is a guest's, and a named role is one of the guests' roles. |
| `DELETE /projects/{id}/guests/{seatId}` | | `RemoveGuest`, with every role the guest holds there. |

- Each of these routes returns 204.
- `GET /projects/{id}/crew` returns the crew to anyone who sees the project, each member with its `kind`. Each
  member's roles are returned only to a caller with `projects.crew.manage` on the project. For anyone else, `roles` is `null`. The query's SQL statement
  makes this check (`CrewOverview.RolesPermission`).

**Project roles** are the crews' roles. The [Membership package](../../membership/overview.md) keeps them, and the
sample is that package's worked example.

| Starter role | Permissions |
|---|---|
| Crew lead | `projects.view`, `projects.edit`, `projects.close`, `projects.crew.manage`, `projects.guests.manage` and `inspections.record`. These are all the permissions a crew can give. |
| Surveyor | `projects.view` and `inspections.record` |
| Observer | `projects.view` |
| Client contact | `projects.view`, in the role set Guests |

- A tenant has the four starter project roles right after it is provisioned, as system work in that tenant. The host's
  `SyncStarterRoles()` makes one a tenant lacks, and makes the rest follow what the application declares at every start.
- `ProjectsInfrastructure` gives the roles their names and descriptions through `makeRole`, and the seeding gives them fixed
  ids through `DemoData.ProjectRoleIdOf`.
- A role the tenant renamed follows too. A role the tenant archived follows nothing and is not made again. What the tenant
  changed itself stays. The tenant can make more project roles itself.
- A seat with `tenancy.roles.manage` for the whole tenant makes, renames and archives project roles, and sets their
  descriptions and permissions. The seat makes these changes through the `/project-roles` routes, the
  `projectRoleCreate`, `projectRoleRename`, `projectRoleDescriptionSet`, `projectRolePermissionsSet` and
  `projectRoleArchive` mutations, or the Crew roles page. Anyone in the tenant can read the names.
- A project role with a permission of the organization or of Tenancy returns 400
  `Membership.Role.Permission-NotForMembers`.
- Giving a crew member an organization role, an archived project role or another tenant's role returns 400
  `Membership.Role.NotForMembers`.
- An archived role stays with the members who hold it. It gives no permissions, and it can still be taken away.
- In the database, a seat that writes a crew's roles can write only roles of its own tenant. The Membership lock reads
  the project roles table as that seat.

**The owner.** Each project has one owner. The owner is on the crew with no end date and holds no project role.

- By owning the project, the owner holds what
  `ProjectPermissions`
  gives an owner: seeing, renaming, closing and reopening the project, and managing its crew.
- Owning the project does not let the owner:
  - record an inspection;
  - move the project, which needs `projects.open` at the new unit;
  - name another owner, which needs `projects.owner.change` at the unit or above (declared with `Owner = false`).
- The owner stays on the crew, with no role, until the organization names another owner
  (`Membership.Owner.Protected`).
- A new owner joins the crew if not on it already, and loses the project roles held there. The old owner stays on the
  crew in the project role that `formerOwnerRoleId` names, or leaves the crew.

**Giving a crew role.** Whoever manages the crew can put any active seat on it. They can give anyone on the crew,
themselves included, any project role in use. They do not need to hold the role's permissions, because no project
role gives more than Crew lead.

So a seat that holds `projects.crew.manage` on a project can make itself the project's Crew lead for good. This holds
whether the permission comes from the crew or from a role at the unit or above. A membership lasts until the end date
its giver set. It does not end when the giver's own grant ends. Give `projects.crew.manage` only to someone who may
lead those crews.

**Guests.** A guest is a seat of the kind `guest`, from outside the organization. Mira, a client's site manager, is a
guest on HQ refit as its client contact.

- The crew has two role sets. Team holds the kinds inside the organization and is managed with
  `projects.crew.manage`. Guests holds `guest` and is managed with `projects.guests.manage`.
- The seat's kind decides the set. The crew manager asks the set's permission, whichever command adds the seat.
- `projects.view` and `projects.close` list guests in their `Kinds`. Every other permission on a project stays inside the
  organization. The role Client contact gives only `projects.view`, so Mira sees the project and its crew.
- A guest's seat has the licence `free` or `paid` ([Licences for outside seats](../seat-licences.md)). Ada can add
  `projects.close` to the role Client contact. Mira then closes HQ refit only with the licence `paid`. With `free`, the refusal is
  `Tenancy.Seat.Licence-Required`.
- An operator changes the licence with `PUT /operations/tenants/{tenant}/seats/{seat}/licence`.
- A guest reads its own seat and the seats of its fellow crew members. It reads no unit and no role of the
  organization. It reads the project's inspections, because the Inspections module shows them to whoever sees the
  project.
- Ada invites a guest at a unit with `POST /tenancy/invitations/guests`. Accepting puts the guest on no project.
  Whoever holds `projects.guests.manage` on a project adds the guest there.

## Workshops and their leads

A workshop is a place at a unit where seats repair equipment. A workshop is the second resource with members in
the Projects module. A workshop differs from a project in two ways:

| | Project | Workshop |
|---|---|---|
| Owner | one seat, in the property marked `[Owner]` | every member with the role Workshop lead (`[OwnersByRole]`) |
| Roles of the members | `ProjectRole`, a class of the Projects module | roles of Tenancy (`Roles.External`), such as the tenant's copy of Workshop lead |

The diagram shows the workshop Crane shed after Rhea opened it at North Coast with two leads. Vic works there without a
role. Purple: the workshop; green: a lead; grey: a member without a role.

```mermaid
flowchart LR
    shed["<b>Crane shed</b><br/><small>a workshop at North Coast</small>"]
    leo["<b>Leo</b><br/><small>Workshop lead</small>"]
    juno["<b>Juno</b><br/><small>Workshop lead</small>"]
    vic["<b>Vic</b><br/><small>no role</small>"]
    shed --> leo
    shed --> juno
    shed -.- vic
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class shed strong
    class leo,juno good
    class vic muted
```

- `AddStarterRoleOwner<Workshop, RoleId>("workshop-lead")` makes a member with the tenant's copy of the starter role
  `workshop-lead` a lead. The tenant can rename its copy, and the copy keeps the key.
- `ProjectTenancy` calls `TenancyClient.IsActiveUnitAsync` to check that the unit is active. An archived unit gets no new workshop and
  no new project ([Reading roles and units from another module](../your-module.md#reading-roles-and-units-from-another-module)).
- `POST /workshops` opens a workshop. The body names the unit and the first leads. Without leads, the caller becomes
  the lead. Rhea may open a workshop, because Area manager holds `projects.workshops.open`.
- `GET /workshops` lists the workshops that the caller sees, by name and then by id. `size` and `after` select a page of at
  most 200 workshops.
- `PUT /workshops/{id}/leads` adds and removes leads in one change. A removed lead still works in the workshop.
- `GET /workshops/{id}/staff` returns the seats that work in the workshop, with their roles.
- `POST /workshops/{id}/staff` adds a seat to the staff, with a role.
- `POST /workshops/{id}/visitors` lets a guest visit the workshop, with a role that has the audience `Outside`, such as
  Workshop visitor. Leo adds Mira, because Workshop lead holds `projects.workshops.visitors`. Mira then reads the workshop and
  its staff ([Tenant roles for guests](../../membership/beside-an-organization.md#tenant-roles-for-guests)).
- `POST /tenancy/resources/{id}/roles` makes a role for one workshop. Access admin holds the permission
  `tenancy.roles.create-for-resource`.
- `POST /tenancy/roles/{id}/open-to-every-resource` opens that role to every workshop
  ([A role for one resource](../roles-and-permissions.md#a-role-for-one-resource)).
- The GraphQL query `workshops { nodes { name staff { seat { displayName } roleIds } } }` reads the staff of every
  workshop on the page in one SQL statement. Each `staff` field sends `ListWorkshopStaffQuery`, and its handler reads through
  `IMembersDataLoader<WorkshopId, WorkshopMember>`.
- The seed data has no workshop.

## Shifts and their guests

A shift holds the people who work on a project on one day. A shift is the third resource with members in the Projects
module, and its place is a project. `[At(MembersComeFromHere = true)]` on `Shift.ProjectId` limits the guests of a shift to
the crew of that project.

The diagram shows a shift on Pier 7 that Leo planned. Purple is the shift, green is a person with access, and red is a guest
whom the member service refuses. Grey is a guest whose row on the shift does not count.

```mermaid
flowchart LR
    pier["<b>Pier 7</b><br/><small>the project and its crew</small>"]
    shift["<b>Shift</b><br/><small>on Pier 7, 2 November</small>"]
    leo["<b>Leo</b><br/><small>foreman</small>"]
    mira["<b>Mira</b><br/><small>guest on the crew of Pier 7</small>"]
    left["<b>A guest</b><br/><small>left the crew of Pier 7</small>"]
    other["<b>Another guest</b><br/><small>only on HQ refit</small>"]
    pier -- "guests come from here" --> shift
    leo -- "counts" --> shift
    mira -- "counts" --> shift
    left -. "row does not count" .-> shift
    other -- "refused" --x shift
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class shift strong
    class leo,mira good
    class left muted
    class other bad
```

- `POST /projects/{id}/shifts` plans a shift, with the caller as its first foreman. Leo may plan a shift on Pier 7, because Leo owns
  Pier 7 and the owner holds `projects.crew.manage`.
- `POST /shifts/{id}/people` puts a seat on the shift, with the role `foreman` or `helper`. The roles are in code
  (`Roles.Fixed` in `ShiftMembership.cs`). A foreman is a seat inside the organization and holds `projects.shifts.people`.
  Every foreman owns the shift (`ForemanOwnsTheShift.cs`), and the last foreman stays. A helper is a guest.
- The member service refuses Mira with `Membership.Member.NotFromPlace` until Leo puts Mira on the crew of Pier 7. A seat inside
  the organization joins the shift without a place on the crew.
- `GET /shifts/{id}` returns the shift to the people on it. When Mira leaves the crew of Pier 7, the request returns
  `Membership.Resource.NotFound` to Mira. The row of Mira on the shift stays.
- `ShiftMembership` sets `managersWriteMembers: true`. A foreman writes the people of the shift, and no row access rule lets a
  seat change the shift.
- A role at a unit gives no access to a shift, because the rules do not set `reachFromAbove`. Access admin lists
  `projects.shifts.people`, because an administrator holds every permission that manages access. Access admin also lists
  `projects.shifts.view`, because `projects.shifts.people` implies `projects.shifts.view`.
- The seed data has no shift.

## What `GET /projects` returns

Projects and Inspections return units, seats and crew roles as ids. The
[read model](../who-may-do-what.md#what-a-module-reads-of-tenancy) has no names. A client asks
[Tenancy for the names](../names-and-languages.md#names), and asks `GET /project-roles` for the names of crew roles.

`GET /projects` returns `items` and `next`. Each item has the project's `id`, `version`, `number`, `name`, `unitId`,
`state`, `ownerSeat`, `plannedFrom` and `plannedUntil`. It also has these fields:

- `myRoleIds` holds the caller's current roles on the crew.
- `via` is `crew` or `organization`, and says how the caller reaches the project. For Rhea, `myRoleIds` is empty and
  `via` is `organization`.
- `crew` lists the members, the owner first and then by start date. The module has no names to sort by. Each member
  has `seatId`, `isOwner`, `startsAt`, `endsAt`, `appliesNow` and `roles`. Each role is a `roleId` with its own
  period. The owner's `roles` is always empty.
- `can` holds `rename`, `plan`, `move`, `close`, `reopen`, `manageCrew` and `changeOwner`, for the caller.
- `changedBy` says [who changed the project last](#who-changed-a-row). After the seeding it is
  `{ "kind": "system", "seatId": null }`.

## Paging, versions and request errors

- **Paging.** `GET /projects?size=20` returns at most twenty projects. When more follow, it also returns `next`. The
  client sends `next` back as `after`. The paging is GreenDonut's, ordered by the project number, which is unique in
  its tenant. A cursor gives no rights, because every page is filtered for the caller. A cursor from another list is
  [refused](#invalid-cursors).
- **Filters.** `state`, `unit` (the unit and the units below it) and `text` narrow the list. They never widen it.
  `count=true` adds the total. `text` matches the start of a number or any part of a name, ignoring case ("écluse"
  finds "Écluse nord").
- **Cost.** A page costs three SQL statements, however many projects it holds: `VisibleProjects`, `CrewsOfProjects`,
  and `AbilitiesOnProjects` for the `can` of each row. The [GraphQL list](graphql.md) sends the same three.
- **Permissions for a client's buttons.** `POST /access/projects/permissions` returns permission sets per project.
  `GET /access/permissions` returns the permissions held at the root. `GET /access/units?permission=` returns the units
  where one permission is held.
- **Versions.** `GET /projects/{id}` sends the `version` as the `ETag`. `If-Match: "3"` on a project that changed
  since returns 409 `concurrency-conflict`. A save that lost a race returns the same, because the client handles both
  cases the same way. The version is compared only after the access check, so a caller without access learns nothing
  from it.
- **Enums** travel as names in lower snake case (`open`, `hierarchical`). The host sets this once, in its JSON
  options.
- **The seat policy.** A route inside a tenant needs a seat. A host authorization policy checks the seat before the
  route reads its arguments. So a malformed body returns 403 `Tenancy.NotSeated` to a caller without a seat, and 400
  `invalid-request` to a caller with one.

### Invalid cursors

The project list, a project's inspections and the access history each check a page cursor against their own list
before they read (`TakingOnlyItsOwnCursors`):

| Sent as `after` or `before` | Without the check, the paging library returns | The sample |
|---|---|---|
| Text that is not a cursor | An empty page | Refuses it |
| A cursor from a list ordered by other keys | A 500, or an unexpected error in GraphQL | Refuses it |
| A cursor of this list with a header added (pages to skip, a total) | A page built from the header's values | Refuses it |

- Each list refuses with its own code: 400 `projects.cursor-invalid`, `inspections.cursor-invalid` or
  `Tenancy.Cursor-Invalid`. In GraphQL the refusal is a coded error on the field, and the rest of the response stays.
- One class does the check: `ListCursors` in `Shared/Examples.Tenancy.Shared.Infrastructure`. Only infrastructure
  projects reference it, because cursors belong to storage. It decodes the cursor with the keys of the query about to
  run, as the library will, without a database call.
- A cursor from another list whose keys have the same types decodes as a valid position here. The caller still sees
  nothing new, because a cursor gives no rights.

## Looking up names by id

Three directory routes return the names for a list of ids:

| Route | Returns |
|---|---|
| `POST /tenancy/directory/seats` | `[ { id, displayName, status } ]`, sorted by name |
| `POST /tenancy/directory/units` | `[ { id, parentId, name, kind, status, path, depth } ]`, sorted by path. `kind` is the sample's field, and `null` when unset. |
| `POST /tenancy/directory/roles` | `[ { id, name, fromStarterRole, status, permissions, managesAccess } ]`, active roles first, then by name |

The body is `{ "ids": [ ... ] }`. Any caller with a seat gets 200, with another tenant's ids left out. A body without
the list returns 400 `invalid-request`. More than 200 ids return 400 `Tenancy.Ids-TooMany`.

## Operators, who changed a row, and the access history

### Operators

An [operator](../operators-and-history.md#operators) works for the application and has no seat. In the sample the
operator is Orla. Her token carries the role `tenancy_operator`. With Supabase Auth, that role is a claim set for
staff. With the dev login, the role goes to the people that `DevLogin:Operators` lists.

| Route | Module | Returns |
|---|---|---|
| `GET /operations/tenants` | Tenants | Every tenant by slug, with its status and its number of active seats |
| `GET /operations/tenants/{tenant}/history` | Tenants | That tenant's access history |
| `POST /operations/tenants/{tenant}/close` | Tenants | The closed tenant. The body holds the `reason`. |
| `POST /operations/tenants/{tenant}/reopen` | Tenants | The tenant, active again |
| `GET /operations/tenants/{tenant}/projects` | Projects | Its projects, by number |
| `GET /operations/tenants/{tenant}/projects/{project}/inspections` | Inspections | That project's inspections, newest first |
| `PUT /operations/tenants/{tenant}/projects/{project}/name` | Projects | Nothing. It renames the project. |

- Each module owns its operator routes and [GraphQL fields](graphql.md), in an `Operators` feature. The host maps them
  outside the seated group, behind `SamplePolicies.OperatorRequired`.
- The policy is an early check only. Each request also declares `[Operator]`. The access check refuses anyone else
  with `Tenancy.OperatorsOnly`, seats and system work included.
- **The reads.** A query with `[Operator]` starts no work. It runs as Orla, through her database role, and reads past
  the tenant filter (`IgnoreTenantFilter()`) for the tenant in the path. Her database role
  holds only `SELECT`. It reads a table only where a row rule of the table's module allows it.
- **The changes.** `CloseTenantCommand`, `ReopenTenantCommand` and `RenameTenantProject` name their tenant with a
  `[ForTenant] TenantId Tenant` member. The access check runs each handler as operator work in that tenant. The work is
  recorded as `operator`, with Orla's identity. A `Tenant` header that names another tenant gets
  `Tenancy.Tenant.Mismatch`.
  - `CloseTenantCommand` and `ReopenTenantCommand` declare `[Operator]`, because the two commands change a table of
    Tenancy. The two commands also declare `[RequiresOperatorPermission(TenantOperatorPermissions.Manage)]`. The role `admin` of Orla
    has the permission `platform.tenants.manage`. After
    Orla closes Harbor Works, the access check refuses Ada with `Tenancy.Tenant.Inactive`. After Orla reopens Harbor Works,
    Ada has the same roles. The GraphQL fields are `tenantClose` and `tenantReopen`.
  - `ProvisionTenantCommand` makes a tenant that does not exist yet, so the command has no `[ForTenant]` member. The command
    declares the same two attributes as `CloseTenantCommand`. The GraphQL field is `tenantProvision`. The sample has no route for
    the command ([A tenant without an administrator](../your-module.md#a-tenant-without-an-administrator)).
  - `RenameTenantProject` declares `[Operator(Scope = ProjectMembership.Scope)]`, the scope of the Projects module. The
    GraphQL field is `tenantProjectRename`.
- Every other route inside a tenant requires a seat, so Orla gets `Tenancy.NotSeated` there.

Projects' read rule for the operators' role is below. Inspections has the same rule for its table.

**`Projects.Infrastructure/Access/OperatorsSeeEveryProject.cs`**

```csharp
[RowAccess<Project>(RowOperations.Read, To = [RowAccessRoles.TokenPrefix + SampleTokenRoles.Operator])]
public static partial class OperatorsSeeEveryProject
{
    public static bool Allows(Project project, IRowUser user) => true;
}
```

### Who changed a row

`Project` and `Inspection` are marked `[RecordsWhoChanged<SeatId>]`
([Who changed a row](../operators-and-history.md#who-changed-a-row)). A route returns `changedBy` with a `kind` and a
`seatId`. The kind is one of these:

- `seat`, with the id of the seat;
- `system`, for the seeding;
- `operator`, for an operator's command, such as `RenameTenantProject`. The operator's identity is left out, because
  a tenant may not read it;
- `integration`, for a name that `PlanningImport` takes from the planning system of a tenant. The class begins the work
  with `BeginIntegrationIn`. The id of the connection is left out of the answer.

The GraphQL field `changed` also returns the time of the last change:
`changed { at by { kind scope seat { displayName } } }`. Both modules add the types with `AddTenancyRecordedTypes`.
A change to the crew alone leaves `changed` as it was, because a crew member is a row of another table.

### The access history list

`GET /tenancy/history?size=&after=` returns the [access history](../operators-and-history.md#access-history), newest
first, to a caller with `tenancy.history.view` for the whole tenant. A row holds the event's name, the time, who
acted, and the stored event. The stored event's own field for who acted is left out, because it would name an
operator's identity. A size outside 1 to 200 returns `tenants.history.page-size-invalid`.

## Inviting a person by address

The Tenants module turns [invitations](../invitations.md) on, in its own feature folder, `Invitations`.

| Route | Sends | Returns |
|---|---|---|
| `POST /tenancy/invitations` | `InvitePerson` | The id, the end time, and the token. The token is returned this one time only. |
| `POST /tenancy/invitations/guests` | `InviteGuest` | The same, for a guest's seat. The invitation offers no role, and its `kind` is `guest`. |
| `GET /tenancy/invitations` | `OpenInvitations` | The open invitations into units where the caller manages seats |
| `DELETE /tenancy/invitations/{id}` | `CancelInvitation` | The invitation, cancelled. The token stops working. |
| `POST /invitations/accept` | `AcceptInvitation` | The tenant and the new seat. The next request names the tenant by its `slug`. The body is `{ token, displayName }`. |

- Who may invite is the [package's rule](../invitations.md#who-may-issue-an-invitation). Hana adds no seats, so she gets
  `Tenancy.NotPermitted`.
- Accepting needs a signed-in caller and no tenant. The host maps the route beside `GET /me/seats`. The handler passes
  the address in the caller's token, so only the invited account can accept (`Tenancy.Invitation.Address-Mismatch`). One save
  creates the seat, its primary placement and the grant.
- The API returns the token once and keeps only its digest. The UI shows the token as a link, with the token after the
  `#`. Browsers do not send that part of a URL to a server. Between the UI and the API, the token travels in a request
  body.

**The account.** A seat belongs to a verified identity, so the person needs an account.
`InvitePerson`
asks the toolkit's port `IIdentityAccounts` for an account only after the package has issued the invitation. So a
caller who may not invite never causes an account or a mail.

- `InvitedAccounts` makes the account with `CreateAsync` and asks for its link with `CreateInvitationLinkAsync`. The
  provider mails nobody. The sample sends the link in a mail of its own with `MailService` of
  [Communication](../../communication/overview.md). The Razor component
  `InvitationMail.razor` renders the mail, with its texts in `InvitationMail.resx` and `InvitationMail.nl.resx`. The
  mail has the language of the person who invites.
- `AddSampleMail` reads the mode from `Communication:Mail`. Without settings the mode is `Drop`, and nobody is mailed.
  The AppHost sets the mode `Live` and points `Communication:Smtp` at the mail catcher, so the mail is in `mail`.

- With `Supabase:SecretKey` set, the port is Supabase Auth's admin client. The AppHost sets the key. A new address
  gets an account and a sign-in link, which the sample mails. Without the key, and with the dev login on, the port is
  `DevIdentityAccounts`, which knows the demonstration people.
- The inviter gets the same answer whether the address already had an account or not. The account has no seat until
  the person accepts. If the provider cannot be reached, the handler cancels the invitation again and passes the
  failure on.
- **The invitation keeps the account it created** (`Invitation.InvitedAccount`). A provider cannot find an account by
  address, and its link works once. Without the kept account, a person whose mail was lost would have an account, no
  way in, and no further mail.
- So inviting the same address again asks a new link for the kept account and mails it, if nobody has signed in with
  it yet. If someone has, the inviter hands over the token instead. Cancelling deletes a kept account that nobody used,
  unless another open invitation keeps it.

**The mailed link.** With `Sample:Invitations:AcceptPage` set (`AddTenantsInvitationPage`), the mail leads to that
page as `…/invitations/accept#<token>#access_token=…&type=invite`. Nothing after a `#` reaches a server. The page
then:

1. takes the token and Auth's access token off the address;
2. starts no session until Auth confirms whose sign-in it is;
3. asks first when the browser tab is signed in as somebody else (`LinkSignIn.cs`);
4. has the person choose a password;
5. accepts the invitation.

- Auth redirects only to its site URL's host or to its redirect list. The sample names the UI as Auth's site, in the
  AppHost and in `supabase/config.toml` ([the samples' page](../../../Examples/README.md#on-the-stack-the-supabase-cli-starts)).
- The sample hands Auth the token. The token is in the `redirect_to` of the request for the link
  (`admin/generate_link`), and in the link itself. Opening the link sends it to Auth's `/verify` in the query, so the
  logs of Auth and of any gateway can hold the token, and so does the mailbox. A mailed invitation therefore depends on
  the sign-in with the invited address, which accepting also requires.
- The sample leaves out a way back for someone who followed the link and set no password, inviting a deactivated seat
  back, and removing the account of an invitation that lapsed.

## Tenant domains and the login policy

The Tenants module turns [tenant domains](../domains.md) on, in its own feature folder, `Domains`. The registration sets
`TokenPrefix` to `harbor-verify`, so a token reads `harbor-verify=` followed by 32 hexadecimal characters.

| Route | Sends | Returns |
|---|---|---|
| `GET /tenancy/domains` | `TenantDomains` | The tenant's domains. A caller without `tenancy.settings.manage` gets an empty list. |
| `POST /tenancy/domains` | `AddDomain` | The new domain with its verification token. The body is `{ domain }`. |
| `POST /tenancy/domains/{id}/check` | `CheckDomain` | The domain with the result of the TXT lookup. |
| `PUT /tenancy/domains/{id}/sso` | `ChangeDomainSso` | The domain with SSO on or off. The body is `{ enforced }`. |
| `PUT /tenancy/domains/{id}/join-policy` | `ChangeDomainJoinPolicyCommand` | The domain with its join policy. The body is `{ policy, unitId, roleKey }`. |
| `DELETE /tenancy/domains/{id}` | `RemoveDomain` | The domain as it was before the removal. |
| `POST /sign-in/policy` | `GetLoginPolicy` | The tenant's id and slug and `isSsoEnforced`, or 204 when no active tenant verified the domain. The body is `{ address }`. |

- The commands require `tenancy.settings.manage` for the whole tenant. Ada holds this permission as Harbor Works'
  administrator. Rhea does not, so `POST /tenancy/domains` refuses her with `Tenancy.NotPermitted`.
- `GetLoginPolicy` declares `[AllowAnonymous]`. The host maps `POST /sign-in/policy` outside every group that requires
  a token, because the sign-in screen sends it before the person signs in. It is the one route of the sample without a
  token.
- The address travels in the request body. A server's log keeps the path and the query string.
- The GraphQL schema has the field `tenantDomains` and the mutations `domainAdd`, `domainCheck`, `domainSsoChange`,
  `domainJoinPolicyChange` and `domainRemove`. The sign-in policy has no GraphQL field, because `/graphql` requires a token.

## Join requests

The Tenants module turns [joining through a verified domain](../joining.md) on, in the feature folder `JoinRequests`. The
join request class of the sample adds the field `DisplayName`. A name has 1 to 200 characters. A blank or longer name is
refused with `tenants.seat.display-name`, as for a seat.

| Route | Sends | Returns |
|---|---|---|
| `GET /me/joinable-tenants` | `ListJoinableTenantsQuery` | The tenant that verified the domain of the caller's address, when the join policy of the domain is not `Closed` and the caller has no seat in the tenant. |
| `GET /me/join-requests` | `ListMyJoinRequestsQuery` | The caller's requests in every tenant, newest first. |
| `POST /me/join-requests` | `JoinTenantCommand` | The request, pending or approved. The body is `{ tenantId, displayName }`. |
| `DELETE /me/join-requests/{id}` | `WithdrawJoinRequestCommand` | The request, withdrawn. |
| `GET /tenancy/join-requests` | `ListPendingJoinRequestsQuery` | The pending requests at the units where the caller holds `tenancy.seats.invite`. The access check refuses a caller without that permission at any unit with `Tenancy.NotPermitted`. |
| `POST /tenancy/join-requests/{id}/approve` | `ApproveJoinRequestCommand` | The request with its new seat. |
| `POST /tenancy/join-requests/{id}/decline` | `DeclineJoinRequestCommand` | The request, declined. The body is `{ reason }`. |

- The routes under `/me` need a token and no tenant, because the person has no seat yet. The address comes from the claim
  `email` of the token.
- The GraphQL schema has the fields `joinableTenants`, `myJoinRequests` and `pendingJoinRequests`, and the mutations
  `tenantJoin`, `joinRequestWithdraw`, `joinRequestApprove` and `joinRequestDecline`. The host lists the fields for a person
  without a seat in `SampleGraphQL.JoiningFields`.
- A role in the schema and in `GET /tenancy/roles` has a `key`. The join policy of a domain names the role by that key.
