---
title: "Tenancy: operators and history"
sidebar_label: Operators and history
---

# Tenancy: operators and history

This page covers operators (your staff who work across tenants), the record of who wrote and changed each row, and
the history of who changed access. Read it when support needs to see or change a tenant, or when a tenant asks who
changed what. The words are defined in the [overview](overview.md).

## Operators

An operator is a member of your staff who works across tenants, for example in support. An operator **holds no
seat**. So an operator is not an administrator of every tenant.

- **Who is an operator.** A signed-in user is an operator when the user's token carries a role listed in
  `TenancyOptions.OperatorTokenRoles` ([Registration](reference/services.md#registration)). The list is empty by
  default. Registration refuses a token role that is also a seated token role.
- **Tenant selection.** Tenant selection gives an operator no seat in any tenant. It looks up the tenant the request
  names by its slug, and keeps it for a command that acts in that tenant (below). A request that names no tenant gets
  `Tenancy.Tenant.Required`, and one that names a tenant nobody has gets `Tenancy.NotSeated`.
- **A request for operators.** `[Operator]` on a request lets an operator through. The access check refuses every
  other caller with `Tenancy.OperatorsOnly` before the handler runs, seats and system work included.
- **What an operator reads.** A query marked `[Operator]` starts no work. The operator reads as the signed-in user,
  through the database role of its token, across tenants. `TenantService.ListAsync(after, size)` returns every
  tenant by slug, 1 to 200 per page, each as a `TenantService.TenantListing` with its name and its number of active
  seats. The service refuses every other caller with `Tenancy.OperatorsOnly` too.
- **What an operator changes.** A command marked `[Operator]` runs its handler as operator work. Operator work is
  system work, recorded as the operator. The operator's identity is the current user's id, never an id the request
  sends. No method of your code starts operator work, so no code can record work as an operator who did not send the
  command.

| The command | The operator work acts in |
|---|---|
| `[Operator]`, with no `[ForTenant]` member | No tenant. Provisioning a tenant for a customer needs this. A tenant the request names is ignored. |
| `[Operator]`, with a `[ForTenant] TenantId Tenant` member | The tenant the member names. A request that names another tenant beside the command is refused with `Tenancy.Tenant.Mismatch`. |
| `[Operator(Tenant = OperatorTenant.FromRequest)]` | The tenant the request names beside the command, the `Tenant` header in the sample. |

- `Scope` names the scope of the work. Tenancy's own scope, `tenancy`, is the default, and only it writes Tenancy's
  tables on Postgres. A module's own command names its module: `[Operator(Scope = "projects")]`.
- The whole handler holds every permission in that tenant. Keep an operator's handler to the operator's act.
- The analyzer reports three mistakes. [DDD00103](../diagnostics.md#ddd00103) is `FromRequest` beside a `[ForTenant]`
  member. [DDD00104](../diagnostics.md#ddd00104) is `[Operator]` beside `[InTenant]`, `[RequiresPermission]` or a
  permission marker, which no operator meets. [DDD00105](../diagnostics.md#ddd00105), a warning, is `Tenant` or
  `Scope` on a query's `[Operator]`.

```csharp
// Support suspends a tenant for its owner. The command names the tenant.
[Operator]
public sealed record SuspendTenant([ForTenant] TenantId Tenant, string Reason) : IResultCommand<Tenant>, ITenantsRequest;

public sealed class SuspendTenantHandler(ITenantService tenants) : IResultCommandHandler<SuspendTenant, Tenant>
{
    // Runs as operator work in that tenant, recorded as the operator who sent the command.
    public async ValueTask<Result<Tenant>> Handle(SuspendTenant command, CancellationToken cancellationToken)
        => await tenants.SuspendAsync(command.Reason, cancellationToken);
}

// The operators' list of tenants. A query starts no work.
[Operator]
public sealed record AllTenants(string? After) : IQuery<TenantService.TenantPage>, ITenantsRequest;
```

[Which call for which situation](keeping-tenants-apart.md#which-call-for-which-situation) compares operator work
with the other kinds of system work.

**On Postgres** an operator's command runs as the scoped system role, `ddd_system_in`, because operator work is
system work. An operator's query runs as a database role of its own. Map the token role to that role, with
`PostgresRowLevelSecurityOptions.TokenRoles` or with `token:operator=<role>` in `SupabaseRowAccessRoles`. Mark the
token roles you give Tenancy with `[TenancyOperators]`, so the export writes policies for the same roles:

```csharp
public static class ShopOperators
{
    [TenancyOperators]
    public static IReadOnlyList<string> TokenRoles { get; } = ["operator"];
}

// Where Tenancy is registered
options.OperatorTokenRoles.UnionWith(ShopOperators.TokenRoles);
```

| Table | What the operators' database role may do |
|---|---|
| Tenancy's tables, your classes on them, and the access history | Read every row of every tenant. Write no row. |
| A module's table kept to a tenant | Read the rows that the module's rule for `RowAccessRoles.Token("operator")` allows. Write no row, whatever a rule says. |

- The export refuses an operator token role without a database role of its own. It also refuses an operator token
  role mapped to the signed-in users' role. Either one would open every tenant to callers who are not operators. A
  mapped token role that nobody marked as an operator's role stays
  [closed out](postgres.md#what-the-policies-check).
- `EnsurePoliciesAreInPlaceAsync` checks at start-up that the options and the `[TenancyOperators]` mark agree. With
  the options and no mark, an operator gets an empty directory.

### Status of a tenant

`TenantService` changes the status of a tenant. Only system work in that tenant can call `SuspendAsync`,
`ReactivateAsync`, `CloseAsync` and `ReopenAsync`. A command marked `[Operator]` with a `[ForTenant]` member runs as
operator work in the tenant that the member names. Use `SuspendAsync` for a pause, for example an unpaid invoice. Use
`CloseAsync` when the contract of a tenant ends.

The diagram shows the statuses (green: the access check lets the seats of the tenant through; red: the access check refuses
the seats of the tenant with `Tenancy.Tenant.Inactive`).

```mermaid
flowchart LR
    active["<b>Active</b><br/><small>seats can work</small>"] -->|SuspendAsync| suspended["<b>Suspended</b><br/><small>keeps a given reason</small>"]
    suspended -->|ReactivateAsync| active
    active -->|CloseAsync| closed["<b>Closed</b><br/><small>keeps a given reason</small>"]
    suspended -->|CloseAsync| closed
    closed -->|ReopenAsync| active
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class active good
    class suspended,closed bad
```

- The reason of `SuspendAsync` and `CloseAsync` can be `null`. The tenant then keeps no reason, and the events `TenantSuspended`
  and `TenantClosed` have no reason either. A command that requires a reason checks the reason itself.
- Closing a tenant deletes no rows. After `ReopenAsync`, the seats, the units, the roles and the grants are as they were
  at the closing. For example, Ada is an administrator of Harbor Works again.
- `ReopenAsync` refuses a tenant that is not closed. The refusal code is `Tenancy.Tenant.State`. Use `ReactivateAsync` for a
  suspended tenant.
- The next `SyncStarterRoles()` gives a reopened tenant the changes that the starter roles got in the meantime.
- System work can remove the last administrator of a closed tenant. `ReopenAsync` does not check that an administrator
  remains.
- `ReopenAsync` raises `TenantReopened`. The [access history](#access-history) keeps the event with its
  actor (`By`), for example the operator who reopened the tenant.

## Who changed a row

Mark an aggregate root with `[RecordsWhoChanged<SeatId>]`. Tenancy's generator adds the properties `Created` and
`Changed`. Every save writes who wrote the row first, who changed it last, and when. For example, Harbor Works sees that Leo opened the project Pier 7 and that a nightly import changed it:

```csharp
[AggregateRoot<ProjectId>]
[RecordsWhoChanged<SeatId>]
public sealed partial class Project
{
    [OfTenant] public TenantId TenantId { get; private set; }

    // Written by Tenancy's generator:
    // public Recorded<SeatId> Created { get; private set; }
    // public Recorded<SeatId> Changed { get; private set; }
}
```

- `Recorded<SeatId>` has the moment, `At`, and the actor, `By`. The actor has a `Kind`. The kind
  `seat` has a `Seat`. The kinds `operator` and `integration` have an `Identity` and a `Scope`. The kinds `system` and
  `token` have a `Scope`.
- The attribute is in `DTS.Tenancy.Abstractions`, so a Domain project needs no Entity Framework. The type argument is
  your seat id, because a module in another assembly references the seat id and cannot reference your seat class.
- `modelBuilder.AddDDDToolkitConventions()` maps both properties to ten columns of the row
  ([`TenancyAttribution`](reference/entity-framework.md#tenancyattribution)). The context has no line for them.
- Every save fills the properties from the Tenancy user and the clock of the host. No method of the aggregate sets
  `Created` or `Changed`. Read `Created` and `Changed` after the save, because a new aggregate has no value in them
  before its first save.

The diagram shows one save of Leo. Purple is the marked aggregate. Green is Leo's seat, the interceptor of the save
and the value that the save writes. Grey is the value that a later save leaves as it is:

```mermaid
flowchart LR
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    user["<b>Tenancy user</b><br/><small>Leo's seat</small>"]:::good --> save["<b>Save</b><br/><small>interceptor</small>"]:::good
    save --> project["<b>Project</b><br/><small>[RecordsWhoChanged]</small>"]:::strong
    project --> changed["<b>Changed</b><br/><small>now, by Leo's seat</small>"]:::good
    project --> created["<b>Created</b><br/><small>first save only</small>"]:::muted
```

| Who acted | `Kind` | `Seat` | `Identity` | `Scope` |
|---|---|---|---|---|
| A seat | `seat` | the seat | | |
| An operator's command (`[Operator]`) | `operator` | | the operator's verified identity | the scope of the command |
| System work (`access.BeginSystemIn`), also when it acts for a seat | `system` | | | the scope of the work |
| The member service of Membership that saves a request of a seat as system work | `seat` | the seat | | |
| A link's token (`access.BeginTokenIn`) | `token` | | | the scope of the work |
| A connection with another system (`access.BeginIntegrationIn`) | `integration` | | the id of the connection | the scope of the work |

- The columns are named after the property: `CreatedAt`, `CreatedByKind`, `CreatedBySeat`, `CreatedByIdentity` and
  `CreatedByScope`, and the same five for `Changed`. The columns hold ids and never a [name](names-and-languages.md#names).
- A query filters and sorts on them, for example
  `db.Projects.Where(project => project.Created.By.Seat == seat).OrderByDescending(project => project.Changed.At)`.
- `Created` never changes after the first save.
- `Changed` stays as it is when a save changes only the `Version` of the aggregate. That happens when a row of one of
  its entities changes in another table. For example, adding Juno to the crew of Pier 7 raises the version of the
  project, and `Changed` keeps the last change of the project itself.
- Adding the attribute to a class with a table needs a migration of yours. `CreatedAt` and `ChangedAt` are required, so
  choose in that migration what the rows that exist get, for example `defaultValueSql: "now()"`.
- In a hierarchy stored in one table, mark the root class. The build reports a class that cannot take the properties
  as [DDD10005](../diagnostics.md#ddd10005). The first save refuses a marked class that is not kept to a tenant (with
  `[OfTenant]` or `ScopeToTenant`).
- `AddTenancy` wraps the toolkit's `IActedByAccessor`, so an [event log](../entity-framework.md#an-event-log)
  records these kinds too. Register your own accessor before `AddTenancy`, as a singleton. An accessor registered
  after `AddTenancy` replaces Tenancy's accessor. `TenancyChecks.EnsureWired` then refuses a context that keeps the
  [access history](#access-history).

> [!IMPORTANT]
> `ICurrentUser.Id` is always the verified `sub` of a token. System work has no id. `ICurrentUser.IdOrNull` returns
> `null` for system work, and `ICurrentUser.Id` refuses it. The person that system work
> acts for is only recorded, and that record gives the work no rights.

**On Postgres** a trigger checks the ten columns on every write:

- A signed-in user can write only the kind `seat` and the user's own seat, with no identity and no scope.
- The scoped system role writes the kind `seat` only for the seat in the setting `tenancy.request_seat`. DTS
  Pro fills this setting when the member service saves a request of that seat as system work, for example when Rhea
  hands the board Crane schedule to Leo. The trigger refuses every other seat.
- Neither role changes the `Created…` columns.
- An update that changes only the version column passes, and leaves the `Changed…` columns as they are.
- The trigger does not check a role that no caller uses, such as the tables' owner in a migration.
- A save through the model fills the columns correctly. So the trigger refuses only a statement that goes around the
  model, such as an `ExecuteUpdate` of yours that leaves another seat in `ChangedBySeat`. The error is SQLSTATE
  `42501` ([When the database refuses](../row-level-security.md#when-the-database-refuses)).

### Who changed a row in GraphQL

The package `DylansTechStack.Pro.Tenancy.HotChocolate` has the GraphQL types of `Created` and `Changed`:

```csharp
services
    .AddGraphQLServer("projects")
    .AddTenancyRecordedTypes<SeatId>();
```

A client queries the field `changed` of a project:

```graphql
{ projects { name changed { at by { kind scope seat { displayName } } } } }
```

- The source schema of every module with a marked class calls `AddTenancyRecordedTypes`.
- `Recorded` and `Actor` are `@shareable`, so the gateway composes one type of each.
- `seat` is an entity with the key `id`. Fusion reads its other fields, such as `displayName`, through the lookup by id
  of the module that has the seats. Give that lookup a [DataLoader](dataloaders.md), so a page of projects reads its
  seats in one batch.
- `seat` is `null` for every kind but a seat. A seat that the caller may not see keeps its `id`, and its other fields
  are `null`.
- `Actor` has no field for `Identity`. `Identity` holds the verified identity of an operator, which a tenant may not
  read, or the id of a connection.
- A schema that has a class for a seat already passes a function that creates that class from the id. The schema then
  has one type `Seat`. Example: `.AddTenancyRecordedTypes((SeatId seat) => new ReferencedSeat(seat))`.

## Access history

Tenancy's events that change access can be kept in the toolkit's [event log](../entity-framework.md#an-event-log).
Each row stores its tenant in a column:

```csharp
// Tenancy's context
modelBuilder.AddTenancy(database: Database);
modelBuilder.AddDomainEventOutbox(Database);
modelBuilder.AddTenancyEventLogTable(Database);   // the event log, with a TenantId column of your tenant id

// Where Tenancy is registered: keep the events that change access
options.UseOutbox<ShopTenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .KeepEventLog(log => log.AddTenancyEventLog()));   // both calls are generated into your project, closed over your four ids
```

`AddTenancyEventLog` keeps these events, under the names the outbox stores them by:

| About | Events kept |
|---|---|
| The tenant | `tenancy.tenant-provisioned`, `tenancy.tenant-activated`, `tenancy.tenant-suspended`, `tenancy.tenant-reactivated`, `tenancy.tenant-closed`, `tenancy.tenant-reopened`, `tenancy.tenant-shape-changed` |
| A unit | `tenancy.organization-unit-added`, `tenancy.organization-unit-moved`, `tenancy.organization-unit-archived` |
| A seat | `tenancy.seat-added`, `tenancy.seat-suspended`, `tenancy.seat-reactivated`, `tenancy.seat-deactivated`, `tenancy.seat-placed`, `tenancy.seat-withdrawn`, `tenancy.primary-placement-changed` |
| A seat's roles | `tenancy.organization-role-granted`, `tenancy.organization-role-revoked` |
| A role | `tenancy.role-created`, `tenancy.role-permissions-changed`, `tenancy.role-archived`, `tenancy.role-followed-its-starter-role` |

- A new name or description changes nobody's access. Opening a role for one resource to every resource changes nobody's
  access either. So the history leaves out `tenancy.organization-renamed`, `tenancy.organization-unit-renamed`,
  `tenancy.role-renamed`, `tenancy.role-description-changed` and `tenancy.role-opened-to-every-resource`. The outbox still
  stores these events.
- To add an event of yours to the history, add one more `Keep<TEvent>()` next to the call. `KeepEventLog()` with
  nothing chosen keeps every event of the context, renames included.

**What a row holds**

- Every Tenancy domain event ends with `By`, the [actor](#who-changed-a-row). So the events about a tenant, a unit
  or a role are closed over the seat id too (`TenantSuspended<TenantId, SeatId>`). An aggregate method you call
  yourself takes the actor as its last argument. With nobody to name, name the type: `tenant.Activate<SeatId>()`.
- `RolePermissionsChanged` and `RoleFollowedItsStarterRole` list the permissions `Added` and `Removed`, implied permissions
  included.
- The save that raised an event writes the event's row, so a rollback leaves no row. The row names the event's
  tenant (or the save's tenant) and who acted.
- The payload holds ids, permissions, dates, who acted and a few facts, such as a slug, a starter role or the reason
  for a suspension. It never holds what anything is called, or why a role was given.

**Who reads the history**

- A seat reads the history when it holds **`tenancy.history.view`** for the whole tenant. This permission manages
  no access. Every administrators' starter role holds it.
- No query filter limits the history's rows to a tenant, because the toolkit's retention reads the full table. So
  code that reads the history checks the permission and filters by tenant itself.

**On Postgres** the history's policies come with Tenancy's tables. Map the history in the context that calls
`AddTenancy`. The export refuses the history in any other context.

| Who | Reads | Adds |
|---|---|---|
| A signed-in user | The tenant's rows, with `tenancy.history.view`. | Rows about the user's own seat, in the tenant the connection names. |
| System work in a tenant | The tenant's rows. | Rows in Tenancy's scope. A row has the kind `seat` only for the seat in `tenancy.request_seat`. |
| An operator's role | Every row. | Nothing. |
| Your bookkeeping role, where the export writes privileges | Every row. | Nothing. It removes rows older than the log's `keepFor`, which the log's guard allows. |

- The policies read a row's columns and never its payload. Where the two differ, trust the columns.
- Nobody can change a row, or remove a row younger than `keepFor`. The log's
  [guard](../entity-framework.md#an-event-log), a set of triggers, refuses this for every role, the tables' owner
  included.
- A seat that suspends or deactivates itself is still recorded, because its seat counts in the transaction that
  wrote the row.

The sample shows [the history as a list](sample/who-may-do-what.md#operators-who-changed-a-row-and-the-access-history).
