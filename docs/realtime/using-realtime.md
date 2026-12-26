---
title: Live objects and their changes
sidebar_label: Using Realtime
---

# Live objects and their changes

Where we are: a module saves its aggregates through Entity Framework with an outbox, and the application serves its modules
through the Fusion gateway. This page makes the projects of the Tenancy sample live. A screen with the list of projects then
shows a rename by another member without a reload.

## Mark the aggregate

`[Realtime]` marks an aggregate root whose saves the clients see. A closed project stays in the list, so `Project` has no
mark for removal.

**Projects.Domain/Aggregates/Projects/Project.cs**

```csharp
[AggregateRoot<ProjectId>]
[Realtime]
public sealed partial class Project
{
    // ...
}
```

- `[Realtime(RemovedWhen = nameof(ArchivedAt))]` names a property that marks the aggregate as removed without a delete. A save
  that sets the mark writes `REMOVED`. A save that clears the mark writes `ADDED`. Without `RemovedWhen` only a delete writes
  `REMOVED`.
- `Store = false` writes no row to the table `Changes`. The subscription still gets the change.

## Map the table and register the recorder

The context maps the table `Changes` and has an outbox. `AddRealtime<TContext>()` registers the recorder, the reader and
the outbox observer of the context.

**Projects.Infrastructure/Persistence/ProjectsContext.cs**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // ...
    modelBuilder.AddRealtimeChanges(Database, change => change.ToTable("ProjectsChanges"));
}
```

**Projects.Infrastructure/ProjectsInfrastructure.cs**

```csharp
services.AddDDDToolkitEntityFramework(options => options.UseOutbox<ProjectsContext>(outbox => ...));
services.AddRealtime<ProjectsContext>();
```

- Add a migration after the mapping. The table has an index on the tenant and the transaction, and an index on the type
  and the key.
- `ExecuteUpdate`, `ExecuteDelete` and SQL by hand do not run `SaveChanges`. They write no row to the table `Changes` and
  send no change to `nodeChanges`. The section "Send a change from a handler" shows `IRealtimePublisher<TContext>` for such
  a change.

## Serve the changes in a source schema

The source schema `realtime` holds the subscription and the field `changes` of the tenant. `Node("Project")` names the
GraphQL type of each live class, and the type of its id.

**Host/GraphQL/SampleRealtime.cs**

```csharp
services.AddRealtimeTenancy<TenantId, SeatId>();

services.AddGraphQLServer("realtime")
    .AddSourceSchemaDefaults()
    .AddDefaultNodeIdSerializer()
    .AddQueryType(query => query.Name("Query"))
    .AddSubscriptionType(subscription => subscription.Name("Subscription"))
    .AddInMemorySubscriptions()
    .AddRealtimeChanges(realtime =>
    {
        realtime.TenantIdIsNodeId = false;
        realtime.PageCursors = true;
        realtime.Node("Project");
    });
```

- `AddRealtimeTenancy` reads the tenant of the caller from Tenancy. A caller without a tenant gets the refusal
  `Realtime.Tenant.Required`.
- `AddInMemorySubscriptions()` fits one host process. A host with more than one replica uses `AddRedisSubscriptions(...)`.
- `TenantIdIsNodeId = false` reads the id of the tenant as a UUID. The default reads a node id.
- `PageCursors = true` adds `forwardCursors` and `backwardCursors` to `PageInfo`. The gateway needs these fields in every
  source schema when one module writes its connections with `[UseConnection]`.
- `PageSize` limits a page of `changes` to 50 changes by default. The cost analysis of HotChocolate counts this number for
  every page.

The module that owns the tenant type gives the type the key `id`. The gateway then reaches the field `changes` through the
internal lookup `realtimeTenantById`.

**Tenants.Api/Tenant/GraphQL/TenantType.cs**

```csharp
[ObjectType<Tenant>]
[EntityKey("id")]
internal static partial class TenantType
{
    // ...
}
```

## Read the changes in a client

A screen subscribes to `nodeChanges`. Each change holds the kind and the node id.

```graphql
subscription {
  nodeChanges { kind id }
}
```

```json
{ "data": { "nodeChanges": { "kind": "CHANGED", "id": "UHJvamVjdDoAAADw..." } } }
```

The client reads the object with `node(id:)`. The module of the object checks the access of the caller and returns `null`
for an object that the caller may not see. A `REMOVED` change needs no read.

```graphql
query($id: ID!) {
  node(id: $id) { id ... on Project { name } }
}
```

A client that was offline reads the changes after the cursor of its last change. `endCursor` stays the same on a page
without changes. The client keeps `endCursor` for the next read.

```graphql
query($after: String) {
  overviewOfMine {
    tenant {
      changes(first: 50, after: $after) {
        edges { cursor node { kind id } }
        pageInfo { hasNextPage endCursor }
      }
    }
  }
}
```

- `changes` returns the last change of each object after the cursor. An object that changed twice gives one change.
- A cursor that `changes` did not write gets the refusal `Realtime.Cursor.Invalid`.
- A cursor to a row that the clean-up deleted gets the refusal `Realtime.Cursor.Expired`.
- The field `changes` of another tenant gets the refusal `Realtime.Tenant.Other`.

## Send a change from a handler

A save of an aggregate with `[Realtime]` writes its change, and the handler calls nothing. `IRealtimePublisher<TContext>`
sends a change that no save of the aggregate writes. Three cases need the service:

- A save of another aggregate changes what a screen of the aggregate shows.
- An `ExecuteUpdate` or an `ExecuteDelete` changes the rows without a `SaveChanges`.
- A handler sends a progress that the clients see before a commit.

`AddRealtime<TContext>()` registers the service.

`Enqueue` adds the change to the next save of the context. In the Tenancy sample Leo plans a shift on the project Pier 7.
The class `Shift` has no `[Realtime]`, and the save of a shift saves no project. `PlanShiftHandler` adds the change of the
project, so a screen of Pier 7 reads its shifts again.

The application project references no Entity Framework. The handler calls the port `IProjectChanges`, and the
infrastructure project implements the port with the service.

**Modules/Projects/Examples.Tenancy.Projects.Infrastructure/Persistence/ProjectChanges.cs**

```csharp
internal sealed class ProjectChanges(IRealtimePublisher<ProjectsContext> realtime) : IProjectChanges
{
    public void Changed(ProjectId project, TenantId tenant) => realtime.Enqueue<Project>(project, tenant.Value);
}
```

**Modules/Projects/Examples.Tenancy.Projects.Application/Shifts/Commands/PlanShift.cs**

```csharp
public sealed class PlanShiftHandler(ShiftMemberService people, TenancyAccessManager tenancy, IProjectChanges changes)
    : IResultCommandHandler<PlanShiftCommand, ShiftId>
{
    public async ValueTask<Result<ShiftId>> Handle(PlanShiftCommand command, CancellationToken cancellationToken)
    {
        var current = tenancy.CurrentTenant;
        changes.Changed(command.Project, current.Id);
        var planned = await people.OpenAsync(
            new Shift(ShiftId.Create(), current.Id, command.Project, command.Day),
            [current.Seat],
            cancellationToken);
        return planned.Map(shift => shift.Id);
    }
}
```

`OpenAsync` saves the shift on the context of the request. That save writes the row of the project to `ProjectsChanges` in
the transaction of the shift. A handler with an `ExecuteUpdate` calls `Enqueue` for each changed id and then
`SaveChangesAsync`.

- `Enqueue<TAggregate>(id, tenantId, kind)` takes the id of the aggregate, the tenant and the kind. The default kind is
  `CHANGED`.
- The next `SaveChanges` of the context writes one row to the table `Changes` per enqueued aggregate and puts the changes in
  the outbox event of that save. The subscribers get the changes after the commit.
- A save that also saves the aggregate writes one change, with the kind of that save.
- A save that fails keeps the enqueued changes for the next save of the same context.
- `Enqueue` throws an `ArgumentException` for a class without `[Realtime]`.

`PublishAsync` sends the change to `nodeChanges` at once. It writes no row and uses no transaction, so a client that is
offline does not get the change. Use it for a progress, such as the percentage of a long import.

```csharp
await realtime.PublishAsync<Project>(project, tenant.Value, cancellationToken: cancellationToken);
```

## Clean-up of the table `Changes`

`AddRealtime<TContext>()` registers a background service that deletes the rows older than 7 days, at the start of the
host and then once per hour.

```csharp
services.AddRealtime<ProjectsContext>(keepChangesFor: TimeSpan.FromDays(14), cleanupInterval: TimeSpan.FromMinutes(15));
```

| Argument | Default | Effect |
|---|---|---|
| `keepChangesFor` | 7 days | The age after which the clean-up deletes a row. |
| `cleanupInterval` | 1 hour | The time between two runs. `Timeout.InfiniteTimeSpan` registers no background service. |

- The clean-up deletes the rows in the order of their cursor, 1000 rows per statement.
- The clean-up keeps the newest row of the table, also when that row is older than `keepChangesFor`.
- The service runs as system work in the scope `realtime`.
- An application with more than one replica runs the service in every replica. Two runs at the same time delete each row
  once. To run the clean-up from a job, pass `Timeout.InfiniteTimeSpan` and call `ChangesCleanup<TContext>.DeleteExpiredAsync`
  inside `AccessManager.BeginSystem(IRealtimeScope.SystemScope)`.

## An expired cursor

A client that was offline for longer than `keepChangesFor` holds a cursor to a deleted row. The field `changes` refuses
that cursor with `Realtime.Cursor.Expired`.

```json
{ "errors": [{ "message": "The changes after this cursor are deleted. Read the objects again.",
               "path": ["tenant", "changes"], "extensions": { "code": "Realtime.Cursor.Expired", "field": "after" } }] }
```

- The reader compares the cursor with the cursor of the oldest row of the table. A cursor below that row is expired.
- The client then reads its lists again, and calls `changes` without `after` to get a new `endCursor`.
- A call without `after` never gets this refusal.
- Leo was offline for 8 days. His cursor points to a row that the clean-up deleted, so `changes` refuses his cursor. Leo's
  client reads the projects again.

## Row level security of the table `Changes`

`ChangesRowAccess` writes the RLS of the table into the access file of each context that maps the table. The Supabase build
reads the class from the package.

- A save adds rows as a signed-in user or as system work in a scope.
- Both roles read the rows of their transaction. The `INSERT` of the save returns the `Id` and the `TransactionId` of the new
  row with `RETURNING`.
- A token role, such as the role of an operator, gets no policy. A save of a `[Realtime]` class by a token role fails.
- System work in the scope `realtime` reads every row. `IRealtimeScope` begins that work. `AddRealtimeTenancy` begins it in
  the tenant of the caller.
- System work in the scope `realtime` deletes rows. The clean-up runs in that scope. No other role deletes a row, and no
  role changes a row.

Export the access file of each context after the migration that adds the table, and again after the upgrade to
DTS Pro 0.82.0. The new access file adds the `DELETE` policy.
