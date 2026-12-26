# Supporting domains and Tenancy

A supporting domain is a package that ships aggregates an application extends: the package states the
rules every application shares, and the application declares the classes, with its own ids, fields and
rules. Tenancy is the toolkit's first: who a person is in a tenant, and what they may do where in its
organization. Full pages: `https://dylanstechstack.github.io/DDDToolkit/docs/tenancy/overview.md`, the topic pages
beside it under `docs/tenancy/` (listed on the overview and in `llms.txt`), and
`writing-a-supporting-domain.md`. The Tenancy packages, `DylansTechStack.Pro.Tenancy` and the others, are part of DTS Pro and are not on nuget.org.
Their names can change while they are 0.x; read the project's references before writing against them.

Packages:

- `DTS.Tenancy` holds the model, its rules, a service per aggregate and the access manager. It has no database code.
- `DTS.Tenancy.Abstractions` is for a project that sees only Tenancy's ids. `DTS.Tenancy` references it.
  - `[OfTenant]` marks the tenant of a row, in the domain project of a module.
  - `[SeatKinds]`, `[InOrganization]` and `[OutsideOrganization]` declare the kinds of seat, in a contracts project.
  - An integration event carries the slug of a tenant as the value object `TenantSlug`, and a mail domain as `DomainName`.
  - Tenancy's generators ship in this package.
- `DTS.Tenancy.EntityFramework` holds `AddTenancy()`, the read model, the queries as `db.Tenancy()` and the convention
  that maps `[OfTenant]`.
- `DTS.Tenancy.Postgres` holds the same queries as SQL functions, and row level security.

## A class of a supporting domain

```csharp
[SeatAggregate<SeatId>]                     // the package's attribute, closed over your id
public sealed partial class ShopSeat
{
    public string? JobTitle { get; private set; }             // your own field, stored with the seat

    public sealed class JobTitleLength : IInvariant<ShopSeat>   // your own rule, after the package's
    {
        public string Code => "shop.seat.job-title";

        public InvariantFailure? Check(ShopSeat seat) => seat.JobTitle is { Length: > 80 } ? "A job title is at most 80 characters." : null;
    }
}
```

- Declare a class only where it adds something. `[assembly: GenerateTenancyClasses]` in the project the
  classes belong to has the generator write every class of Tenancy's the project leaves out (`Tenant`,
  `Organization`, `OrganizationUnit`, `Role`, `Seat`) and every id of theirs no project of the module declares
  (`TenantId`, `OrganizationUnitId`, `RoleId`, `SeatId`, `[EntityId<Guid>]`), public, in the root namespace. A
  class or an id you declare always wins. Never write an empty class by hand next to the switch, and never
  copy a written one into a file: declare it only to add to it, or, in a module of one project, where another
  generator of that project needs to see it (HotChocolate's `[ObjectType<Role>]`, a row access rule that names
  it), since none sees what the switch wrote; a project above sees it. Code outside the root namespace imports
  the written types with `global using <RootNamespace>;`, not a file's using. The invitation is never written; declare it
  to have invitations. A module split by layer says `[assembly: GenerateTenancyIds]` in its contracts project
  (which then references the package) or declares the four ids there, and `GenerateTenancyClasses` in its
  domain project. Without the switch, every class is declared. A missing one, or a class that does not fit the
  parent's constraints, is DDD00042 to DDD00050 and DDD00053, and what the switch cannot write is DDD00066
  ([diagnostics.md](diagnostics.md)).
- The package's rules run first and always. There is nothing to override: no virtual members, no hooks.
  Add fields, entities, invariants, and handlers of the package's domain events.
- Every seat event implements `ISeatEvent<TenantId, SeatId>`, and the tenant events and `OrganizationRenamed`
  implement `ITenantEvent<TenantId>`. Use one of these interfaces as the shared type of an
  `IOutboundIntegrationEvent<TDomainEvent, TShared, TContract>` to publish several events as one contract
  ([persistence-and-modules.md](persistence-and-modules.md)).
- The package's registrations are generated closed over your classes, internal to the project that
  declares them, or to the project of the same module that holds the context:
  `modelBuilder.AddTenancy(database: Database)` and `services.AddTenancy<TContext>(...)`. Do not write the
  generic form by hand, and call them from that project, not from an API project above it.

## Adopting Tenancy

1. `[assembly: GenerateTenancyClasses]`, and a class of your own only for an aggregate you add to, such as
   `[SeatAggregate<SeatId>]` with a job title. Or declare all four ids (`TenantId`, `SeatId`,
   `OrganizationUnitId`, `RoleId`) and a class for each aggregate yourself: `[TenantAggregate<TenantId>]`,
   `[OrganizationAggregate<TenantId>]`, `[OrganizationUnit<OrganizationUnitId>]`, `[SeatAggregate<SeatId>]`,
   `[RoleAggregate<RoleId>]`.
2. A plain context in the module, and migrations of your own. The package has none.

   ```csharp
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
       modelBuilder.HasDefaultSchema("tenancy");
       modelBuilder.AddTenancy(database: Database);          // with Database: the two unique indexes too
       modelBuilder.AddDomainEventOutbox(Database, schema: "tenancy");
   }
   ```

3. Register it, with the catalogue when the application has one; every option has a default, and a new id is
   the id's own `TenantId.Create()` (an id over a `long` declares it, [DDD00067](diagnostics.md)). `AddTenancy` brings
   Tenancy's save check, and `UseDDDToolkit` puts it on this context and on every context that keeps rows to a
   tenant: nothing more to write. A context given the base alone, `UseDDDToolkitCore`, takes it with `UseTenancy`
   after it.

   ```csharp
   services
       .AddTenancy<ShopTenancyContext>(options =>
           options.Catalogue = ShopCatalogue.Application)   // optional: starter roles, permissions of its own, permissions that manage access
       .AddDbContext<ShopTenancyContext>((serviceProvider, options) => options
           .UseNpgsql(connectionString)
           .UseDDDToolkit(serviceProvider));
   ```

   A starter role of the catalogue is `new StarterRole(permission, name, description, permissions)`. `SeededFor: TenantShape.Hierarchical`
   gives a copy only to a tenant of that shape, provisioned so or changed to it; left out, every tenant gets one.
   It filters seeding and is no property of the role: a role has no shape. Declare no administrators' starter role
   and every tenant gets Tenancy's own; declare one (`Administers: true`) and declare one for every shape, a single
   one without `SeededFor` or one seeded for each shape.

4. Take the services and the access manager by their own names, and write no alias. The toolkit's generator
   writes, into the project that declares your classes, a sealed class per service closed over them:
   `TenantService`, `OrganizationService`, `SeatService`, `RoleService`, and `InvitationService` where an
   invitation class is declared; `TenancyAccessManager` closed over the four ids; and the record
   `TenantToProvision`. Each has the package's class name without type parameters, whatever the module is called,
   in the global namespace, and every project above sees it. `AddTenancy` registers them per scope; the container
   makes them. A method takes your object or its id (`GrantAsync(seat, role, at, until, reason, ct)`), creating
   returns the new aggregate, changing returns the changed one, reads return your own classes
   (`seats.ByIdAsync(ids, ct)`, `roles.ListAsync(ct)`). A record nested in a service is the package's own type:
   `SeatService.SeatOverview`, `OrganizationService.UnitInTree`.
   A handler takes the interface of a service, never the class: `GrantRoleHandler(ISeatService seats)`. The generator
   writes an alias of each interface beside the class: `ITenantService`, `IOrganizationService`, `ISeatService`,
   `IRoleService`, `IInvitationService`, `ITenantDomainService`, `IJoinService`, and in DTS Pro's other packages `IStorageService` and
   `INotificationService`. The registrations register each interface to the class of the same scope.
   `TenancyAccessManager` has no interface yet.
   The stores the services save through are interfaces (`ITenancyRepositories<...>`, `IInvitationRepository<...>` in
   `DTS.Tenancy.Managers`): the generator writes `global using TenancyRepositories = ...;`, and
   `InvitationRepository` where an invitation class is declared, into the declaring project and every project above that
   sees its classes (where the toolkit's generator runs). A command that changes a field of the application's own on
   a Tenancy aggregate takes `TenancyRepositories`, loads, changes, `SaveAsync`; write no alias of the repositories either.
   A hand-written `global using SeatService = ...` above it is CS0576: delete it. Two modules that each declare
   Tenancy's classes get two classes of each name, and the host is warned once per name (DDD00075): copy the lines
   the messages write out into one module's domain project, beside `[assembly: Module]` or the switch,
   `[assembly: TemplateFacadeName("SeatService", "CustomersSeatService")]`, one per class (in
   `DTS.DDD.Abstractions.Attributes`; another name works too, but not one a namespace has), and take that
   module's services by those names above. CS0246 for a name above: read DDD00065 in that project. Only a module of
   one project with HotChocolate types over the nested records keeps one alias of exactly the class's name there,
   since another generator does not see a generated class.
   `TenancyAccessManager` says who acts and begins the work that is not the caller's own. It derives from the core's
   `AccessManager`, so a Tenancy application takes this one: `access.CurrentUser`, the
   toolkit's `ICurrentUser` (`Id`, the id behind `[SignedIn]`, read before `BeginSystem()`, `IdOrNull`, `IsAuthenticated`, `IsSystem` and `Role`), `access.CurrentTenant` (`Id`, `Seat`, `IsAvailable`,
   `Require()`), `access.BeginAs(...)`, `access.BeginSystemBypassingRowAccess()` and `access.BeginNone()` (the core's,
   which leave the tenant as it is), `access.BeginSystem()` (outside every tenant, in Tenancy's scope `tenancy`, for
   provisioning), `access.BeginSystem(scope)` (outside every tenant, in that scope),
   `access.BeginSystemIn(tenant, actingSeat, scope)`,
   `access.BeginTokenIn(tenant, seat, scope)`, `access.BeginIntegrationIn(tenant, connection, scope)` (work of a
   connection with another system) and `access.TenantsToSweepAsync(scope, ct)`. A module that sees only
   Tenancy's ids says which they are once, in its application project,
   `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]`, and gets `TenancyAccessManager` in the
   root namespace of that project and the global alias `TenancyClient`. The infrastructure project of the module gets
   `db.Tenancy()` and `services.AddTenancyAccess<TRequests, TContext>()`. Write no `TenancyWork.BeginSystem<TenantId, SeatId>()`.

   ```csharp
   public sealed class FirstTenant(TenantService tenants, TenancyAccessManager access)
   {
       public async Task<Result<Tenant>> SetUpAsync(Guid identity, CancellationToken cancellationToken)
       {
           using (access.BeginSystem())                           // provisioning is system work outside any tenant
           {
               return await tenants.ProvisionAsync(               // returns the new Tenant, or the refusal
                   new TenantToProvision(
                       "harbor", "Harbor Works", TenantShape.Hierarchical, "Harbor Works", identity,
                       ConfigureFirstSeat: seat => seat.Rename("Ada")),   // a seat's name is a field of yours
                   cancellationToken);
           }
       }
   }
   ```

5. Per request, after authentication: the token's user, then that user's seat in the tenant the request
   names. The seat is found from the verified identity, never taken from what a client sends.

   ```csharp
   var access = context.RequestServices.GetRequiredService<AccessManager>();   // the core's, a singleton
   var requestUser = context.GetSupabaseUser();
   using (access.BeginAs(requestUser))
   {
       // ITenantSelection: the selection without its ids, so the middleware names none
       var seat = await selection.ResolveAsync(requestUser, context.Request.Headers["Tenant"], context.RequestAborted);
       using (TenancyUsers.Begin(seat))
       {
           await next(context);
       }
   }
   ```

6. A module's own tables: mark the aggregate root's tenant in the domain, `[OfTenant] public TenantId TenantId
   { get; private set; }` (`DTS.Tenancy`, package `...Tenancy.Abstractions`), and call
   `configurationBuilder.AddDDDToolkitConventions()` in the context's `ConfigureConventions`: Tenancy's convention
   gives every marked class the tenant filter and the save check, with no line per class. One marked property per
   class, of the tenant id, never nullable, on the root of a hierarchy; a model that breaks this, or that marks a
   class without Tenancy's Entity Framework package referenced, is refused while it is built. A context that leaves
   the conventions out is refused at its first save. `modelBuilder.Entity<Project>().ScopeToTenant(project =>
   project.OwnerTenant)` is for a tenant held in another property, and wins over the marker. The model then requires
   the save check, so such a context without it is refused at its first save, and the start-up check `AddTenancy`
   brings holds every context that keeps rows to a tenant to it. A module's permissions,
   stated once, as the constants of a `[Permissions] public static class` with a level and a description each:
   `[AtTenant(Description = "See the orders")] public const string View = "orders.view";` (`[AtUnit]` for a
   permission asked at a unit, Membership's `[On<TResource>]` for one asked on a resource with members; the constant's
   `<summary>` is the description where no level says one, and neither is DDD00099). Tenancy's generator
   writes the module's `DeclaredPermissions.All` from it (marked `[TenancyPermissions]`, never by hand: DDD00095), and
   in the host, which references every module, `services.AddTenancyPermissionsOfModules()`, generated in every
   application (module or not) and every library that declares no module, in the namespace named after the
   project's assembly (a top-level `Program.cs` needs `using <HostAssembly>;`). The Postgres export finds the same
   lists itself, in the modules the exporting project references, and builds its catalogue from them and the
   `ApplicationCatalogue` marked `[TenancyCatalogue]` (written into that project's
   `DTS.DDD.RowAccessContributionsOfPackages.g.cs`). Do not also call `AddTenancyPermissions` with a module's
   list: the catalogue refuses it twice (DDD00092 is a `[Permissions]` class or constant of the wrong shape;
   DDD00070 a `[TenancyCatalogue]` or `[TenancyOperators]` that a library keeps internal).
7. Provisioning, seeding and jobs are system work, begun on purpose:
   `using (access.BeginSystemIn(tenant, actingSeat)) { ... }`. A job visits the tenants of
   `await access.TenantsToSweepAsync("inspections", ct)` and begins system work in each, in its own scope. A request
   is never system work; an operator's command runs as operator work, which the pipeline begins (`[Operator]`). With `services.RequireExplicitCurrentUser()` work that began no user fails instead of running
   as system work.

## The access model

- A **tenant** has an **organization**, a tree of units. A **seat** stands for one person in one tenant:
  it is placed in units, with **role** grants at each. A role holds permission **permissions** from the
  **catalogue**.
- A permission held at a unit holds for every unit below it. A grant counts from its start to its end, compared
  when the question is asked: nothing is written when one runs out.
- **Kinds of seat.** Every seat has a kind, set when it is added and never changed. Each kind is inside the
  organization or outside it. A seat inside is placed at units and holds roles there. A seat outside (a client's
  site manager, say) is placed nowhere and holds no role of the organization; `PlaceAsync` refuses it with
  `Tenancy.Seat.OutsideOrganization`. An application that declares no kinds has one, `member`, inside. Declare them
  in the contracts project of the module that holds Tenancy, which needs only `DTS.Tenancy.Abstractions`:

  ```csharp
  [SeatKinds]
  public static partial class HarborSeatKinds          // DDD10001 to DDD10003 for a shape the generator cannot read
  {
      [InOrganization] public const string Employee = "employee";   // the one kind inside, so the default
      [OutsideOrganization] public const string Guest = "guest";
  }
  ```

  The generator writes `All`; give it to the catalogue, `new ApplicationCatalogue(SeatKinds: HarborSeatKinds.All)`.
  With several kinds inside, mark one `[InOrganization(Default = true)]`: a seat added or invited without a kind, and
  a new tenant's first seat, get the default. `seats.AddAsync(identity, ct, kind: HarborSeatKinds.Guest)`; an unknown
  kind is `Tenancy.Seat.Kind-Unknown`. While `ApplicationCatalogue.NarrowOutsideSeats` is on (the default), a seat
  outside the organization reads its own seats and its tenant and no unit, role or other seat, in the services' reads,
  in `db.Tenancy()` and, on Postgres, through restrictive policies no rule of yours widens. It also reads the seats of
  its fellow members on the resources it is a member of, without their placements and grants: Membership's join marks
  each such resource `[TenancyFellowSeats]`, Tenancy's services ask `ISeatFellows`, and on Postgres `fellow_seats()`
  widens the seats policy. A handler reads the
  caller's kind from `access.CurrentTenant.SeatKind` and `access.CurrentTenant.InOrganization`; a row rule asks
  `user.IsInOrganization()` or `user.SeatKind()`. The seats and invitations tables get `Kind` and `InOrganization`:
  add a migration that gives the rows stored before the default kind and `InOrganization` true.
- Tenancy's queries are about the organization and nothing else, `db.Tenancy()` over a context. The module that
  owns a resource decides who may open it, with what they return and what it knows itself (a project's crew, say).

  | Query | Returns |
  |---|---|
  | `UnitsWhereIHold(permission)` | the units where the calling seat holds the permission, and every unit below them |
  | `HoldsAtAsync(permission, unit)`, `HoldsAtTenantAsync(permission)` | whether it holds the permission there, or for the whole tenant |
  | `UnitsWhereIHold(permissions)` | every pair of a unit and a permission, for several permissions in one query |
  | `RolesWithPermission(permission)`, `RolesWithPermission(permissions)` | the active roles that grant a permission, or pairs of role and permission |

- **Ask inside the module's own statement.** The module's context maps Tenancy's read model
  (`AddTenancyReadModel`, or `AddTenancyReadFunctions` on Postgres), and
  `db.Tenancy().UnitsWhereIHold(permission)` is a query, not a list: use it in `Where(project =>
  held.Contains(project.UnitId))` and it becomes a subquery. Do not fetch the units first, and do not ask
  `HoldsAtAsync` per row. A read source that is not Entity Framework asks `access.In(source, executor)`.
- **A handler of another module reads the tenant, roles and units through `TenancyClient`**, the alias of
  `ITenancyClient<...>` that the `TenancyIds` line writes. `AddTenancy` registers it. The methods are `TenantAsync`,
  `TenantOrNullAsync`, `IsActiveUnitAsync`, `FindUnitAsync`, `ListActiveUnitsAsync`, `FindRoleAsync`, `FindRoleToAdmitAsync`,
  `RolesByIdAsync`, `FindStarterRoleAsync(key)`, `ListActiveRolesAsync`, `HoldsAtAsync`, `HoldsAtTenantAsync`, `ListUnitsWhereIHoldAsync`,
  `ListGrantsWithPermissionAtAsync` and `ListGrantsReachingAsync(unit)`, which returns the grants at the unit and above it
  with their start and end. The methods return `TenancyTenant`, `TenancyUnit`, `TenancyRole` and `TenancyGrant` records
  without names. `FindRoleToAdmitAsync(role, ct)` returns one active role by its id, also to a seat outside the organization while
  `NarrowOutsideSeats` is on. `TenancyTenant` has the `TenantShape` and the `TenantStatus`. `TenantAsync` throws the refusal of a
  caller who is nobody. `TenantOrNullAsync` returns `null` for a caller who is nobody and for system work outside every
  tenant. Use `db.Tenancy()` only inside a query of the module that filters rows on what the caller may see. Keep no copy
  of the shape, the roles and the units in the module.
- **Permission sets draw a screen; a command asks again.** A list may carry what the caller can do with each row.
  The service still checks when it runs.
- **A module answers ids, never Tenancy's names.** The read model has ids, permissions, periods and statuses, and
  no name. What a unit or a role is called is asked of the services by id (`OrganizationService.UnitsByIdAsync`,
  `RoleService.ByIdAsync`) by whoever shows it.
- **The services' reads return the application's own classes, whole.** `seats.ListAsync(ct)` and
  `seats.ByIdAsync(ids, ct)` return the module's `Seat`s, `organization.ListUnitsAsync(ct)` its units as
  `OrganizationService.UnitInTree` (the unit, its `Path`, its `Depth`), `roles.ListAsync(ct)` and
  `roles.ByIdAsync(ids, ct)` its `Role`s (`roles.ManagesAccess(role)` for whether one manages access), all untracked;
  `organization.UnitsByIdAsync(ids, ct)` names units alone, as `NamedUnit` (`Id`, `Name`, `Path`, `Depth`),
  through a function that runs as its owner on Postgres, so a seat that a restrictive rule of yours keeps out of the
  organization still reads what its unit is called. A seat of a kind outside the organization reads no unit name
  while `NarrowOutsideSeats` is on. The operators' `tenants.ListAsync(after, size, ct)` returns a
  `TenantService.TenantPage` of `TenantListing(Tenant, Name, ActiveSeats)`. Whoever wants fewer fields selects
  them. `seats.WhoAmIAsync(ct)` returns a `SeatService.SeatOverview`: the `Seat` with its placements and grants,
  and only what is not on it (`Tenant`, `TenantName`, `Units` by path, `Roles` its grants name, `Permissions`,
  `AsOf`; `UnitOf(id)` and `RoleOf(id)` look them up). The tenant picker's
  `TenantSelection.SeatsOfAsync<Seat>(user.Snapshot, ct)` returns `SeatInTenant<Seat>` (the seat, `Slug`,
  `OrganizationName`, `TenantStatus`). A seat carries its identity: decide what leaves, in a route's select or in
  the GraphQL type over the class. `seats.OverviewAsync(seat, ct)` returns the same `SeatOverview` for any seat of
  the tenant and asks no permission: the request that sends it says who may ask (the sample's `SeatGrants`,
  `tenancy.seats.manage` for the whole tenant), and the read rules what comes back. A listed seat and an overview
  carry its placements and grants, and only Postgres's policies narrow another seat's grants, with the permissions worked
  out from the grants read; elsewhere the request is the only rule. A seat the caller does not read is
  `Tenancy.Seat.NotFound`. `RoleOf(id)` is `null` for a role the application's own filter hides.
- **A seat has no name in Tenancy.** What a person is shown by is the application's: a field of its seat
  class (set in `ConfigureFirstSeat`, `seats.AddAsync(..., configure:)` and `invitations.AcceptAsync(..., configure:)`,
  renamed by a command of its own), the identity provider's name, or a profile of its own by `Identity`.
  Never add a name back to Tenancy.
- **Who may give a role.** `tenancy.grants.manage` at the unit gives any role that manages no access. A
  role that manages access is given only by a seat that holds each of its permissions that do, there and for at
  least as long, and never to itself. A tenant always keeps an administrator. Mark your own permissions that give
  power over other people's access (`ManagesAccess: true`, or `AccessManagingPermissions` in the catalogue), and
  pin the set with a test: a forgotten mark fails open.
- **Suspend, deactivate and reactivate a seat.** `seats.ReactivateAsync(seat, ct)` makes a suspended or a deactivated
  seat active again. A suspended seat keeps its placements and gets back every grant that has not ended. A deactivated
  seat keeps its id and identity. The seat loses its placements and grants. After the reactivation, call
  `seats.PlaceAsync` and `seats.GrantAsync`. Use suspending for a pause and deactivating for a person who leaves.
  `ReactivateAsync` refuses a seat without an identity (a cancelled or declined invitation) with
  `Tenancy.Seat.Identity-Required`. Invite the person again.
- **Provision a tenant without an administrator.** `new TenantToProvision(...)` with `AdminIdentity: null` makes a tenant without a seat. System
  work in the tenant invites the first administrator with `InvitationService.IssueAsync`.
  Choose the ids first. Pass `RootId` and `RoleIds` with `[catalogue.AdministratorStarterRoleFor(shape).Key] = administrators`.
  Then call `IssueAsync(address, root, administrators, ...)` inside `access.BeginSystemIn(tenant.Id)`. The handler of an
  `[Operator]` command writes this `using` too, because the operator work of the command runs in no tenant. The history
  records the operator as the actor of the new tenant, and the system as the actor of the invitation.
- **Suspend, close and reopen a tenant.** `tenants.SuspendAsync(reason, ct)`, `ReactivateAsync(ct)`, `CloseAsync(reason, ct)`
  and `ReopenAsync(ct)` accept only system work in the caller's tenant, and they change the caller's tenant. The
  `reason` of `SuspendAsync` and `CloseAsync` can be `null`. Call these
  methods inside `access.BeginSystemIn(tenant)`, or from the handler of a command marked `[Operator]` with a
  `[ForTenant] TenantId Tenant` member. The access check refuses the seats of a suspended or closed tenant with
  `Tenancy.Tenant.Inactive`. A closed tenant keeps every row. `ReopenAsync` makes the tenant active again with the seats,
  units, roles and grants that the tenant had at the closing. `ReopenAsync` does not check that an administrator remains.
- **Role keys.** Every role has a `Key` (the value object `RoleKey`, such as `site-lead`), unique in the tenant and
  fixed when the role is made. Refer to a role by its key in configuration that moves between environments, never by
  its id. A copy of a starter role gets the starter role's key. `roles.CreateAsync(name, ..., key:)` takes a key for
  an import, and without one derives it from the name with `RoleKey.FromText` and adds `-2`, `-3` when it is taken.
  A bad key is refused with `Tenancy.Role.Key-Invalid`, a taken one with `Tenancy.Role.Key-Taken`.
- **Containment is a setting**, `ApplicationCatalogue.ContainAccessManagingPermissions`, on by default: off, a role that
  manages access goes as one that manages none, so a seat with a permission that manages access hands out every permission it
  reaches, in C# and in the exported SQL alike (a seat's grant to itself still ends when its grants permission does).
  Leave it on when the database can be reached without the handlers (Supabase's Data API). A handler that gives a
  role after a check of its own (a quiz) keeps it on and grants inside `access.BeginSystemIn(tenant)`, which
  containment never holds: the seat comes from `access.CurrentTenant.Seat` and the role from the application,
  never from the request. The setting is on the part marked `[TenancyCatalogue]`, so the host and the
  export read one value. On Postgres export and apply the access files after changing it:
  `tenancy.policies-in-place` refuses a database written the other way round.
- **A role has an audience, fixed when the role is made.** `RoleAudience.Organization` (the default) is for a grant at a
  unit. `RoleAudience.Resource` is for a member of one resource, such as a workshop lead. A role for a resource holds no
  permission of Tenancy and no permission with `Permission.TenantWide`. The generator sets `TenantWide` for a permission
  with only the level `[AtTenant]`. The refusal is `Tenancy.Role.Permission-NotForResource`. Set the audience with
  `Audience: RoleAudience.Resource` on the `StarterRole` or `roles.CreateAsync(..., audience:)`. List the roles of one
  audience with `roles.ListAsync(RoleAudience.Resource, ct)`. `catalogue.IsFor(audience, permission)` returns
  whether a role with that audience may hold the permission. A role screen calls `IsFor` to build its list of
  permissions. `SeatService.GrantAsync` gives a role of every audience at a unit. A handler that refuses a role for a
  resource checks `role.Audience`. The column `Roles.Audience` needs an EF Core migration.
- **A licence limits what the roles of an outside seat give.** List the licences in the catalogue:
  `SeatLicences: [new(HarborSeatKinds.Guest, "free", [], IsDefault: true), new(HarborSeatKinds.Guest, "paid",
  [PermissionAction.Approve])]`. Each kind with licences has one default licence. A kind inside the organization has no licences. Set a class on each
  permission that lists the kind: `[On<Project>(Action = PermissionAction.Approve, Kinds = [...])]`. The classes are `View`, `Approve`,
  `Work` and `Manage`, and every licence allows `View`. Change a licence as system work with
  `seats.ChangeLicenceAsync(seat, "paid", ct)`, which writes one column of the seat. A seat that calls
  `ChangeLicenceAsync` gets the refusal `Access.SystemOnly`. `ChangeLicenceAsync` refuses an unknown name with
  `Tenancy.Seat.Licence-Unknown`. The access check refuses with `Tenancy.Seat.Licence-Required` when a role of the seat gives the
  permission and the licence does not allow it. The refusal has the arguments `Permission` and `Licence`. The column `Seats.Licence` needs an EF Core migration. Export the
  access files after a change of the licences or of a class.
- **A role for a guest on a resource names the kinds of seat in `Kinds`.** Write `Kinds: [HarborSeatKinds.Guest]` on the
  `StarterRole`, or call `roles.CreateAsync(..., kinds: [HarborSeatKinds.Guest])`. The role gets the audience
  `RoleAudience.Outside`, so leave `Audience` out. `RoleAudience.Outside` without `Kinds` is a role for every kind outside the
  organization. The kinds do not change once they are set. `SyncStarterRoles` gives a role without kinds the kinds of its
  starter role. The column `Roles.Kinds` needs an EF Core migration.
- **Every permission of a role with `Kinds` lists every kind of the role in the `Kinds` of the permission.** `CreateAsync` and
  `SetPermissionsAsync` refuse a permission of another kind with `Tenancy.Role.Permission-NotForKind`. The catalogue refuses a
  starter role with a permission of another kind at start-up. `CreateAsync` refuses an empty list and a kind inside the organization
  with `Tenancy.Role.Kinds-Invalid`.
- `roles.ListForKindAsync(kind, ct)` returns the roles for one kind. `catalogue.PermissionsFor(RoleAudience.Outside, kinds)` returns
  the permissions for a role screen.
- **Declare a role set for each kind on the resource.** The first set is for the kinds inside the organization:
  `Roles.External(TenancyFunctions.RolesWithPermission, sets: [RoleSet.Named("Staff", kinds: [SeatKinds.InOrganization]),
  RoleSet.Named("Visitors", kinds: [HarborSeatKinds.Guest], membersManagedWith: WorkshopPermissions.Visitors)])`. The member service
  gives a role with `Outside` only to a member of the kinds of the role. The member service refuses the role for another member with
  `Membership.Role.NotInSet`. A permission that a guest holds lists the guest's kind in `Kinds`.
- **A kind outside the organization manages members only with `membersMayManage: true` on its `RoleSet.Named`.** The host refuses to
  start when a permission that manages access lists a kind outside the organization without the setting. With `Roles.External`, a
  manager outside the organization also gives a role by its id. `NarrowOutsideSeats` (on by default) still hides the list of roles, so a
  role picker for a manager outside the organization needs a query of the application.
- **`[At(MembersComeFromHere = true)] public ProjectId ProjectId` on `Shift` limits the guests of a shift to the crew of that project.**
  The project is a resource with members in the same `DbContext`. The member service refuses another guest with
  `Membership.Member.NotFromPlace`. A guest who leaves the crew has no access to the shift, and no member row changes. Write no
  event handler that removes the guest from each shift.
- **`managersWriteMembers: true` on `MembershipRules.For<Workshop>(...)` lets a seat that manages members save them on Postgres without a
  `[RowAccess<Workshop>(RowOperations.Change)]` rule.** The seat can change only the
  `Version` column of the workshop. The default is `false`.
- **A limit on roles per resource or per giver is an `IMemberRolePolicy<WorkshopId, RoleId>`** with
  `MayHoldAsync(workshop, role, giver, cancellationToken)`. `giver` is the kind of the seat of the caller, and `null` for system work.
- **A query for an access check takes `db.Tenancy().RolesThatGive(permission)`.** `RolesWithPermission` returns nothing to a seat
  outside the organization while `NarrowOutsideSeats` is on.
- **A class that you write for `IPlacesReached` or `IRolesWithPermission` can add the method with several permissions.**
  The method returns `IQueryable<IdWithPermission<TId>>`, and the default returns `null`. Add the method when
  `WhereIHold(permissions)` reads several permissions. `WhereIHold(permissions)` then calls the method once and reads
  those permissions in one part of its SQL statement. Without the method, the statement has a `UNION ALL` part per
  permission, and on Postgres each part repeats the RLS policies. The generated class for a resource with the roles of
  Tenancy has the method.
- **A role can be for one resource.** `roles.CreateForResourceAsync(workshop.Id.Value, name, description, permissions, ct)`
  makes a role with the audience `Resource` and the id in `Role.ResourceId`. The method requires
  `tenancy.roles.create-for-resource` or `tenancy.roles.manage`, for the whole tenant. The method does not check that the
  resource exists. No member can hold a role for an id that no resource has, because the member service gives the role only to
  members of that resource. A handler that can read the resource checks before the call that the resource exists in the
  caller's tenant. The member service refuses the role on another resource, with `Membership.Role.NotForMembers`. `GrantAsync`
  refuses the role at a unit, with `Tenancy.Role.ForOneResource`. `roles.ListForResourceAsync(id, ct)` lists the roles that a
  member of the resource can hold. `roles.OpenToEveryResourceAsync(role, ct)` opens the role to every resource, requires
  `tenancy.roles.manage`, and cannot be undone. The column `Roles.ResourceId` needs an EF Core migration (0.65.0).
- **Starter roles after provisioning.** A tenant's roles start as copies of the catalogue's starter roles, and
  are the tenant's own to rename and to give other permissions. `builder.Services.SyncStarterRoles()` in the host,
  beside `RunStartupChecks()` and not a check, since it changes roles, makes every role made from a starter role
  follow it once the host has started, tenant by tenant as system work: what the starter role gained is added,
  what it lost is taken out, what the tenant changed itself stays, and each role that changes raises `RoleFollowedItsStarterRole`,
  which the access history keeps. It needs the roles' nullable `PermissionsFromStarterRole` column: add a migration. A host
  that syncs from a deployment step runs `IStarterRoleSync` instead; one tenant is `RoleService.FollowStarterRolesAsync`.
  The sync also makes the role of a starter role that you add later, in each existing tenant without a copy (0.66.0). It
  leaves out an administrators' starter role, a copy that the tenant archived, and a starter role whose name another role of
  the tenant has.
- **Events that change who may do what.** `TenancyAccessEvents.Of<TTenantId, TSeatId, TUnitId, TRoleId>()` lists the classes
  of these domain events. `AddTenancyEventLog` and `KeepAccessEvents()` of `DTS.Audit.Tenancy` keep the events of the list.
- **A refusal is an `Error` with a code**: `Tenancy.NotPermitted`, `Tenancy.NotSeated`,
  `Tenancy.Grant.ExceedsOwn`, `Tenancy.Seat.LastAdmin`. Branch on `Error.Code` or on the record type
  (`TenancyErrors.GrantExceedsOwn`), never on the message. A request gets
  `Tenancy.Seat.Lookup-Failed` when the seat lookup in `UseTenantSelection` throws, for example because Postgres has no
  free connection. This error has the kind Unexpected. A refusal about one input names it in its `Field` argument.
  Every method of Tenancy's services (`SeatService`, `RoleService`, `OrganizationService`, `TenantService`,
  `InvitationService`, `TenantDomainService`, `JoinService`) returns `Result<T>` or `Result`, and a handler returns it as its own
  result: `IResultCommandHandler<GrantRole, Seat>` with `=> await seats.GrantAsync(...)`. Two calls in a row check the
  first: `if (!placed.TryGetValue(out var seat)) return placed.Error;`. `.Value` throws the refusal as an
  `ErrorException`, for code that has no result to return, such as a REST route. The access check, the database's
  save refusals and an aggregate's invariants still throw an `ErrorException`, and `ResultBoundary` turns it into a
  failed result. An error is a record of `TenancyErrors`, `return new TenancyErrors.IdentityRequired();`, and a
  module's own does the same with its records; a method that converts is `From`, one that looks up `For`.
- **Membership refuses with fixed codes** of `MembershipErrors`: `Membership.Resource.NotFound`,
  `Membership.NotPermitted`, `Membership.Member.Duplicate`, `Membership.Owner.Protected`. Every refusal carries the
  resource's name in its `Resource` argument (`boards`), and a refusal about a member carries `Member`. The generated
  member and role services (`BoardMemberService`, `BoardRoleService`) and the `MembershipAccessManager` methods
  (`RequireAsync`, `ViaAsync`) return `Result<T>` or `Result`. `ListAsync` of a role service returns a plain list. A
  handler that refuses a resource it cannot find returns
  `new MembershipErrors.NotFound(MembershipRules.NameOf<Board>())`, so the code equals the access check's.
- **Operators** are the application's own staff: a token role listed in `TenancyOptions.OperatorTokenRoles`.
  They hold no seat and no permission. A request for them carries `[Operator]`; every other caller is refused with
  `Tenancy.OperatorsOnly`. On a query nothing begins: an operator reads across tenants through its token's database
  role. On a command the pipeline runs the handler as operator work, system work recorded as the operator: in the
  tenant of the command's `[ForTenant] TenantId Tenant` member (another tenant beside it is
  `Tenancy.Tenant.Mismatch`), with `[Operator(Tenant = OperatorTenant.FromRequest)]` in the tenant the request
  names, with neither in no tenant (provisioning). `[Operator(Scope = "projects")]` for a module's own command. The
  handler writes no `using`, and does the operator's act and nothing more. The one exception is an invitation in a tenant that
  the same handler provisions. See "Provision a tenant without an administrator". Not beside `[InTenant]` or
  `[RequiresPermission]` (DDD00104); for an operator or a seat, `AccessRequirement.Any(TenancyAccess.Operator(),
  TenancyAccess.AtTenant(permission))`.
- **Who acted** is a seat, an operator, the system, a token or an integration, on every event of Tenancy's (`By`) and on
  the rows of an aggregate root marked `[RecordsWhoChanged<SeatId>]`. The generator writes
  `Recorded<SeatId> Created` and `Changed` into the class (`At`, and `By` with `Kind`, `Seat`, `Identity` and `Scope`),
  `AddDDDToolkitConventions()` maps them, and every save fills them. Write no `CreatedAt`, `CreatedBy` or `ChangedBy` of
  your own. `Changed` stays when only the version changes. When the member service of Membership saves a request of the
  caller as system work, `Changed` names the caller's seat, and so does `Created` on a new row. Keep an owner or an
  approver as a property of the aggregate. Do not read it from `Created` or `Changed`. In GraphQL
  call `AddTenancyRecordedTypes<SeatId>()` (`DTS.Tenancy.HotChocolate`) on every source schema with a marked class, or
  `AddTenancyRecordedTypes((SeatId seat) => new ReferencedSeat(seat))` where the schema has a seat type.
  Never put whoever work acts for into the toolkit's `ICurrentUser`.
- **Invitations** are optional (`AddTenancyInvitations`). The token is a bearer credential: show it once,
  store its digest, keep it out of logs and query strings. `invitations.IssueOutsideAsync(address, kind, unit,
  lifetime, ct, configure:)` invites a person of a kind outside the organization: it takes
  `tenancy.externals.invite` at the unit (a permission that manages no access), offers no role, and accepting makes a
  seat with no placement and no grant. What the invitation is for is a field of your invitation class, set in
  `configure` and kept fixed by a column rule of yours. A seat with `tenancy.externals.invite` at the unit lists and
  cancels such invitations, beside the seats that manage seats there. A seat is linked to a verified identity, never
  found by an e-mail address. A person with a deactivated seat who accepts an invitation gets that seat back, with only
  the unit and roles of the invitation. The invitation must be issued after the deactivation, by someone else and for
  the same kind. `AcceptAsync` refuses an invitation for another kind with
  `Tenancy.Invitation.SeatKind-Mismatch`. The account a person signs in with is asked for through `IIdentityAccounts`,
  after the invitation is issued; to have the provider's mail carry the token, pass the accept page's
  address with the token after the `#` as the redirect. To mail the link from a handler of
  `InvitationIssued`, register `AddInvitationTokenProtection()` (`DTS.Tenancy.AspNetCore`). The event then carries
  `ProtectedToken`. The handler puts `ProtectedToken` into the notification facts. The `NotificationText` reads the
  token with `IInvitationTokenProtector.Unprotect` when it composes the mail. Mark the notification type with
  `Secret = true`. The invited seat has no mail destination yet, so the handler publishes to the invited seat with
  `ToAddress = new NotificationAddress(address, culture) { Tenant = ... }`. `PublishAsync` refuses `ToAddress` together
  with more than one recipient. To show the mail status of a page of invitations, a DataLoader calls
  `ICommunicationRepositories.ListDeliveriesAboutAsync(subjectKind, subjectIds, typeKeys)` once per batch. One statement
  reads the deliveries of all invitations, each with its notification.
- **Joining through a verified domain** is optional and needs the tenant domains. Declare
  `[JoinRequestAggregate<JoinRequestId>] partial class JoinRequest`, and call `modelBuilder.AddTenancyJoinRequests(database:
  Database)`, `services.AddTenancyJoinRequests<TContext>()` and `outbox.AddTenancyJoinRequestEvents()`, each after its call for
  the domains. `domains.ChangeJoinPolicyAsync(domain, JoinPolicy.OnApproval, unit, RoleKey.Create("observer"), ct)` sets who
  may join, and the unit and the role that a person who joins gets. The method refuses a role with
  `RoleAudience.Resource` (`Tenancy.Role.NotForUnit`). A request of a person without a seat declares
  `[SignedIn]`, and its handler calls `IJoinService`: `ListJoinableAsync(address, ct)`, `JoinAsync(tenant, address, ct, configure, configureSeat)`, `ListMineAsync(ct)` and `WithdrawAsync(request, ct)`. A
  seat with `tenancy.seats.invite` at the unit uses `ListPendingAsync(ct)` and `DeclineAsync(request, reason, ct, configure)`.
  `ApproveAsync(request, ct, configureSeat)` also needs `tenancy.grants.manage` at the unit, and the caller must be able to
  give the role there. Pass only an address that the identity provider verified, from the token and
  never from the request. The events carry no address. See `docs/tenancy/joining.md`.
- **Write a mail as a Razor component with its sentences in resource files.** `RazorNotificationText<TModel, TComponent>`
  (`DTS.Communication.Razor`) renders the component in the recipient's language, inside the layout of `AddRazorMails`.
  The component injects `IStringLocalizer<TheMail>` and fills the placeholders of a sentence:
  `@T["Intro"].With(("unit", Bold(Model.Unit)))`. Use `ToText` for a subject or a preheader, and
  `T.Plural("Open", count)` for the keys `Open.One` and `Open.Other`. A test calls
  `MailTranslations.Check("en", "nl").In(assembly).Verify()`. `<Outlook>` renders its content only in classic Outlook
  for Windows, and `<NotOutlook>` in every other mail client. The plain text part leaves out the content of `<Outlook>`
  and `<HtmlOnly>`.
- **Send push messages to an Expo app with `AddExpoPush`.** `services.AddExpoPush(expo => expo.AccessToken = ...)`
  (`DTS.Communication.Expo`) sends the deliveries on `OutboundChannel.Push` to phones. The access token is optional. The
  app sends its token and a random install id each time it opens, and your handler calls
  `RegisterExpoPushTokenAsync(owner, token, installId, ct)` of `INotificationService`. Call
  `UnregisterExpoPushTokenAsync(owner, token, ct)` at sign-out. A mutation can return the
  `PushSubscription`. Its GraphQL type has `id`, `installId`, `provider`, `createdAt` and `confirmedAt`. These members
  have `[Bookkeeping]`: `Endpoint` (the push token), `EndpointHash`, `Owner`, `P256dh`, `Auth`, `TicketId`, `TicketSentAt`,
  `TicketCheckAt`, `LastSuccessAt`, `LastFailureAt`, `LastStatusCode` and `FailureCount`. The message holds `HiddenTitle`, the id of the
  notification and the tenant. Set `ShowContent` to send the title and the text. With row level security, register a
  phone in `tenancy.BeginSystemIn(tenant, scope: ...)`, because the row can belong to the previous person on the phone. The
  `[RowAccess<PushSubscription>]` rule has `RowOperations.All`, with `RowAccessRoles.SystemIn` for the registration and
  `RowAccessRoles.System` for the receipts in `To`. See `docs/communication/phone-push.md`.
- **Keep access out of the domain project.** `ScopeToTenant` and `[RowAccess]` rules go
  in the infrastructure project, permissions and the access check in the application project. Facts about the
  aggregate stay on it: `[OfTenant]`, `[RecordsWhoChanged<SeatId>]`, Membership's `[At]` and the core's `[Owner]`.

On Postgres, `services.AddTenancyPostgres()`, with the catalogue marked `[TenancyCatalogue]` (and the operators' token
roles `[TenancyOperators]`), which the Supabase export writes Tenancy's policies from because the exporting project
references the package: no class and no `UseRowAccessContribution` line for it,
puts the same rules in row level security under the application's checks, and brings the `TenancyPostgresChecks`
as start-up checks, which `services.RunStartupChecks()` runs with the others. A module's rule asks through `user.UnitsWhereIHold<TUnitId>(permission)`, which is
set-shaped: once per statement, never per row. There a seat reads its own rights and grants, and another seat's
grants only at the units where it holds `tenancy.grants.manage`, `tenancy.seats.manage` or `tenancy.units.manage`,
or all of them with `tenancy.roles.manage` for the whole tenant; `db.Tenancy().SeatsHoldingPermissionAt` returns by the
same rule on every database. `GrantsWithPermissionAt` returns the seat, the unit and the role of each grant, and for a
permission in `HoldersShown` the grants of every seat of the tenant. The database guards Tenancy's own columns of a seat (no seat changes its id, identity
or tenant; its status only as the services do) and none of yours: a field you add to the seat class is as writable
as the row, by the seat itself and by a seat that manages seats or grants anywhere in the tenant, until a column
rule of yours holds it to your command's rule, beside your infrastructure:
`[RowAccess<Seat>(RowOperations.Change, To = [RowAccessRoles.User], Columns = [nameof(Seat.DisplayName)])]`.
Who reads the seats, and who besides the seats managers reads an invitation, are defaults: a read rule on your seat
or invitation class, `[RowAccess<Seat>(RowOperations.Read)]` (without `To` it is for signed-in users, as the
default is), takes the place of one, held to the tenant, beside what Tenancy's own work reads (a person's own seats;
every seat of the tenant to a seat that manages seats, grants or units anywhere, or roles for the whole tenant),
which no rule takes away. Write it with the questions Tenancy adds to the rule's `IRowUser` (`user.CurrentSeatId()`, `user.CurrentTenant()`,
`user.UnitsWhereIHold(permission)`, `user.SeatsInMyUnits()`: the seats placed at or below the caller's units; `user.CurrentSeat<Seat>().Onboarding`, a
field of the caller's own seat; `user.IsInOrganization()` and `user.SeatKind()`, the caller's kind of seat), or `user.FellowMembers<ProjectId, SeatId>()`, the people on the caller's projects. It changes what a read of the
seats returns, a direct read, the services' reads, `tenant_seats_with_kinds()` and `db.Tenancy().Seats()`; never Tenancy's
queries about the caller and rights, the placements (every member still reads each seat's id and units), or who writes.
Membership's member service and its kind guard admit a seat by its id past the rule, through `db.Tenancy().SeatToAdmitAsync(seat)`
and `seat_to_admit(seat)`, which answer an active seat of the caller's tenant and its kind alone (`member-not-active` otherwise).
`db.Tenancy().RoleToAdmitAsync(role)` and `role_to_admit(role)` return one active role of the caller's tenant by its id in the same
way, so a member manager outside the organization can give a role that the list of roles hides. A read
rule on any other class of Tenancy's is refused.
To take away what Tenancy allows, write a restrictive rule, `[RowAccess<Organization>(RowOperations.Read, Restrictive = true)]`:
AND-ed with Tenancy's policies, it narrows and never grants (`CurrentSeat<Seat>().Onboarding == OnboardingState.Done`
keeps a seat whose onboarding is not done out of the organization, its units and its tree). It goes on the
organization, seat or role class; a tenant or invitation is DDD00100. Tenancy's own work and its owner-run functions
keep working. A person from outside the organization needs no such rule: give that person a kind of seat outside
it, and Tenancy's own restrictive policies "Outside seats read only themselves" keep the seat out while
`NarrowOutsideSeats` is on. See `tenancy/postgres.md` ("Row level security on Postgres"): "Default read policies for
seats and invitations", "Restrictive rules", "What a seat outside the organization reads", "Who reads which grants"
and "Who may change a seat's columns".

## A module on Tenancy, as the sample lays it out

`Examples/Tenancy` in the repository is the worked example. Its layout, which
[persistence-and-modules.md](persistence-and-modules.md) shows as a tree:

- **A project per layer**, every one declaring the module, which the sample does once for the folder with
  `DDD_Module` in `Modules/Directory.Build.props`: Contracts, Domain, Application, Infrastructure, Api. The host references the Api project alone, and calls `Add{Module}Module` and
  `Map{Module}Module`. Only Infrastructure names Entity Framework, only Api names ASP.NET Core.
- **Feature folders, with `Commands` and `Queries` inside.** `Crew/Commands/AddCrewMember.cs`,
  `Crew/Queries/AllCrewMembers.cs`. A use case is one file: the request, its handler, and what only it
  returns. Never a folder named after a kind of class at a project's root.
- **`Rest` and `GraphQL` per feature in the Api project**, under the application project's feature names:
  `Crew/Rest/CrewEndpoints.cs`, `Crew/GraphQL/CrewMutations.cs`. A route and a field only send the
  feature's command or query.
- **The namespace of a type is its folder**, in every project and in the tests.
- **A request says who may send it**, by implementing its module's request interface and carrying
  requirement attributes, which all hold where several are stacked. The interface is marked `[AccessRequests]` and declared `partial`, so the module's
  pipeline behavior is generated, which asks the module's checks before the handler runs, and `RequiredAccess` is
  written into it from the attributes. A module writes a check (`IAccessCheck`) only for cases of its own;
  `AddTenancyAccess<TRequests, TContext>()` adds the package's checks for Tenancy's cases (the operator cases among
  them). A module without a context calls `AddTenancyAccess<TRequests>()` of `DTS.Tenancy`.
  `AddTenancyAccess<TRequests>()` decides `[InTenant]` and `[Operator]` only. The module needs no Entity Framework.
  `AddProjectMemberAccess<IProjectsRequest>()`, generated for the Membership package's member class, adds the check
  for a permission held on a project. The attributes:
  - the toolkit's `[AllowAnonymous]` and `[SignedIn]`;
  - Tenancy's `[InTenant]` and `[Operator]`, with `[ForTenant]` on the tenant the request names. Beside `[Operator]`
    the command acts in that tenant. Beside `[InTenant]` a member that names another tenant than the `Tenant` header is
    refused with `Tenancy.Tenant.Mismatch`. A query behind a GraphQL field of a tenant object uses it:
    `[InTenant] ListSeatsQuery([ForTenant] TenantId Tenant)`. A field with a `[Parent]` tenant that sends a request
    without a `[ForTenant]` member is DDD10004. A request marked `[RequiresOperatorPermission]` or `[Operator]` is not reported;
  - `[RequiresPermission(permission)]` for the whole tenant;
  - Tenancy's `[AtAnyUnit(permission)]` on a request about something of the whole tenant, for a caller who holds the permission
    at one unit or more: `[AtAnyUnit(TenancyPermissions.SeatsInvite)] ListPendingJoinRequestsQuery`. The row access rule with
    the same callers uses `user.HoldsPermission(permission)`. A role on a resource with members does not count. A request that
    accepts a role on a resource uses `[OnAnyResource<TResourceId>(permission)]`;
  - permission markers on the member where the permission is held: Tenancy's `[AtUnit(permission)]` on a unit, and
    Tenancy's `[AtUnitOf<TAggregate>(permission)]` on the id of an aggregate kept at a unit, such as
    `[AtUnitOf<Invitation>(TenancyPermissions.SeatsInvite)] InvitationId Invitation` (the check reads the
    aggregate's one unit property; no unit asks for the whole tenant; an unseen row is `Access.NotFound`), and
    Membership's `[OnResource(permission)]` on a resource, with `[ExpectedVersion]` on the version read. A request
    requires every marker on it. Beside markers on two kinds of resource, use `[ExpectedVersion<TResource>]`.
    `[OnResource(permission)]` on a collection of ids, `IReadOnlyCollection<BoardId> Boards`, requires the permission on
    each, in one statement for every 200 ids; it takes no `[ExpectedVersion]` and no `[OrOwn]` (DDD00109);
  - Membership's `[SeenWith<TResourceId>(permission)]` for a query that shows the resources the permission is held on;
  - Membership's `[OnAnyResource<TResourceId>(permission)]` on a request about no single resource, for a caller who holds the
    permission on one resource of the kind or more. The refusal is `Membership.NotPermitted`. A module that does not own the
    resource registers `services.AddAccessCheck<IClientsRequest, MemberOnAnyCheck<ProjectId>>()`. A request that
    accepts the permission at a unit or on any project writes `IRequireAccess.RequiredAccess` in code, as
    `AccessRequirement.Any(TenancyAccess.AtAnyUnit(permission), MemberAccess.OnAny<ProjectId>(permission))`. The row access rule with the same callers uses `user.Holds<ProjectId>(permission).Any()`;
  - the core's `[OrOwn]` on a seat beside the request's only permission, for the caller's own seat or the permission
    (`RenameSeat`). It does not pair with `[AtUnit]`. Beside several permissions, use `[OrOwn<TResource>]`;
  - `[Own]` for the seat alone.

  Where nearly every request of a module requires a caller in the
  tenant, the interface says it once, `[AccessRequests, InTenant]` (the sample's Projects module): a request that
  states nothing takes it, on a generated line of its own, and one that states its own keeps only its own; a
  command that forgets its permission then requires a seat, so give every command its permission. A request answers
  `RequiredAccess` itself only in three cases. The first is a case of the module's own that has no marker. The second
  is a requirement computed from its values (`SeatGrants`, `OpenProject`). The third is a combination that stacked
  attributes cannot express, one caller or another: `AccessRequirement.Any(TenancyAccess.Operator(),
  TenancyAccess.AtTenant(permission))`, with a row rule for each way onto the module's own table. None leaves the decision to a package: a request handed to Tenancy's service says what that
  service asks first, and the service keeps the rest. System work is no requirement: trusted code begins it around
  the work (`access.BeginSystemIn(tenant)`), a request it sends in a tenant is `[InTenant]`, and the
  handler refuses everyone else (`Access.SystemOnly`). A request that declares nothing is DDD00077.

  ```csharp
  public sealed record CloseProject(                                                          // the Membership package's case
      [OnResource(ProjectPermissionNames.Close)] ProjectId Id, [ExpectedVersion] long? ExpectedVersion = null) : ICommand, IProjectsRequest;
  ```

- **GraphQL reads Tenancy through DTS Pro's DataLoaders.** Reference `DylansTechStack.Pro.Tenancy.DataLoaders` in the
  application project and call `services.AddTenancyDataLoaders()` (and `AddTenancyInvitationDataLoaders()`,
  `AddTenancyDomainDataLoaders()`, `AddTenancyJoinRequestDataLoaders()`). The generator writes `SeatByIdDataLoader`, `SeatOverviewByIdDataLoader`,
  `SeatsByTenantDataLoader`, `RoleByIdDataLoader`, `RolesByTenantDataLoader`, `RoleHolderCountByIdDataLoader`,
  `UnitByIdDataLoader`, `UnitsByTenantDataLoader`, `AllUnitsByTenantDataLoader`, `OpenInvitationsByTenantDataLoader`,
  `AllInvitationsByTenantDataLoader`, `TenantDomainsByTenantDataLoader` and `PendingJoinRequestsByTenantDataLoader` into that project, and an alias of each interface with its `I` (`ISeatByIdDataLoader`). A handler takes the
  interface. Each fills every key
  with the value or the refusal (`Tenancy.Seat.NotFound`; another tenant's key is `Tenancy.Tenant.Mismatch`), so a
  handler returns `await seats.LoadRequiredAsync(id, cancellationToken)`. Do not write these loaders by hand. See
  `docs/tenancy/dataloaders.md`.
- **A command saves through the repositories port, a query reads through a read port** on a context of its own
  from a pool, so the queries of one request can run side by side. A query answers data, never an entity.
- **Scenario tests run on the real database, from one fixture.** A scenario class takes the fixture
  (`SampleHosts`) and asks it for its host; it never makes one. The fixture starts Supabase's own images
  through Testcontainers, so the class carries the traits that keep it out of a build without Docker:

  ```csharp
  [Trait("Category", "Samples")]
  [Trait("Sample", "Tenancy.Supabase")]
  public sealed class ClosingAndReopeningScenarios(SampleHosts sample) : IClassFixture<SampleHosts>
  {
      [Fact]
      public async Task Leo_closes_Pier_7_as_its_owner_and_reopens_it()
      {
          await using var host = await sample.StartAsync();      // a host of this test's own; SharedAsync() for a test that changes nothing
          /* the test */
      }
  }
  ```

  No scenario moves a clock on to see a period end: a database compares periods with its own. Such a test
  gives the period an end a few seconds ahead and waits for it.
- **Architecture tests hold the layout**: which project references which, every request in its feature's
  `Commands` or `Queries`, every namespace its folder, every request declaring its access. Add to them
  when the layout gains a rule.

`tenancy/sample/design-choices.md`, "Design choices and where to see them", lists each choice with its code,
something to try and its test.
