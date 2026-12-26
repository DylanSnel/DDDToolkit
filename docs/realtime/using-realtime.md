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
  send no change to `nodeChanges`.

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
- The field `changes` of another tenant gets the refusal `Realtime.Tenant.Other`.

## Row level security of the table `Changes`

`ChangesRowAccess` writes the RLS of the table into the access file of each context that maps the table. The Supabase build
reads the class from the package.

- A save adds rows as the role of the caller: a signed-in user, system work in a scope or a token role.
- Each of these roles reads the rows of its own transaction. The `INSERT` of the save returns the `Id` and the `TransactionId` of
  the new row with `RETURNING`.
- System work in the scope `realtime` reads every row. `IRealtimeScope` begins that work. `AddRealtimeTenancy` begins it in
  the tenant of the caller.

Export the access file of each context after the migration that adds the table. The package deletes no rows yet.
