---
title: Storing and reading the list
sidebar_label: Storing and reading
---

# Storing and reading the list

One module of the application has the table with the open work of every module. [Worklist](overview.md) has the overview of the
classes, and [Publishing work](publishing-work.md) covers the modules that have work.

## Register the store

The application declares its row class over `TenantWorkItem<TenantId, SeatId>`, which adds the tenant to the row.
`AddWorkItems` maps the tables, and `AddDomainEventInbox` maps the [inbox](../integration-events.md) that receives the events
of the other modules:

**Worklist.Infrastructure/WorklistContext.cs**

```csharp
public sealed class WorkItem : TenantWorkItem<TenantId, SeatId>;

public sealed class WorklistContext(DbContextOptions<WorklistContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Worklist");
        modelBuilder.AddDomainEventInbox(Database);
        modelBuilder.AddWorkItems<WorkItem, SeatId>(Database);
    }
}
```

The registration runs the handlers of the inbox as system work with the scope `WorklistWork.SystemScope`, a constant of the
package with the value `worklist`:

**Worklist.Infrastructure/WorklistInfrastructure.cs**

```csharp
services.AddWorklistStore<WorklistContext, WorkItem, SeatId>();
services.AddWorklistTenancy<WorkItem, TenantId, SeatId>();
services.AddWorklistDataLoaders<WorkItem, SeatId>();
services.AddModuleIntegrationEvents<WorklistContext>(events => events
    .Around((provider, _, _) => provider.GetRequiredService<AccessManager>().BeginSystem(WorklistWork.SystemScope)));
```

- `AddWorklistStore` registers the handler of `WorkItemChangedV1` and `IWorklistReader<WorkItem, SeatId>`.
- `AddWorklistTenancy` limits the reader to the rows of the current tenant.
- `AddWorklistDataLoaders` registers `IWorkItemsByPersonDataLoader<SeatId>`.
- `Around` begins the system work before the handler runs.
- An application without Tenancy derives its row class from `WorkItem<TPersonId>` and leaves out `AddWorklistTenancy`.

A row class with columns of its own overrides `Fill` and calls the base. The store calls `Fill` for a new row and for each
later change.

## The tables

| Table | Key | Contents |
|---|---|---|
| `WorkItems` | the type and the id of the work, and the person | One row per person with what the list shows. |
| `WorkItemVersions` | the type and the id of the work | The `AsOf` of the last stored event. |

The row in `WorkItemVersions` stays after the work left every list. A late event with an older state then adds no rows. When two
events of the same work are stored at the same moment, the second save fails and the outbox delivers that event again.

## Row access rules

The application writes the [row access rules](../row-level-security.md) for both tables. A seat reads the rows that are for
the seat. System work with the scope `worklist` stores the rows and the versions.

**Worklist.Infrastructure/Access/WorklistRowAccess.cs**

```csharp
[RowAccess<WorkItem>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class SeatsReadTheirWork
{
    public static bool Allows(WorkItem item, IRowUser user) => item.PersonId == user.CurrentSeatId<SeatId>();
}

[RowAccess<WorkItem>(RowOperations.All, To = [RowAccessRoles.SystemIn])]
public static partial class WorklistWorkStoresTheRows
{
    public static bool Allows(WorkItem item, IRowUser user) => user.FindClaim("scope") == WorklistWork.SystemScope;
}

[RowAccess<WorkItemVersion>(RowOperations.All, To = [RowAccessRoles.SystemIn])]
public static partial class WorklistWorkStoresTheVersions
{
    public static bool Allows(WorkItemVersion version, IRowUser user) => user.FindClaim("scope") == WorklistWork.SystemScope;
}
```

No rule on `WorkItemVersion` names a signed-in caller, so a seat reads no row of that table.

## Read the list of the caller

The handler of the request reads through the DataLoader. Two fields in one GraphQL document that select the same list
read the database once. `IWorklistRequest` is the interface that every request of the module implements. The
[access check](../access-requirements.md) of the module checks the requests with this interface.

**Worklist.Application/MyWork/ListMyWork/ListMyWork.cs**

```csharp
[InTenant]
public sealed record ListMyWorkQuery : IResultQuery<IReadOnlyList<WorkItem<SeatId>>>, IWorklistRequest;

public sealed class ListMyWorkHandler(IWorkItemsByPersonDataLoader<SeatId> work, TenancyAccessManager tenancy)
    : IResultQueryHandler<ListMyWorkQuery, IReadOnlyList<WorkItem<SeatId>>>
{
    public async ValueTask<Result<IReadOnlyList<WorkItem<SeatId>>>> Handle(ListMyWorkQuery query, CancellationToken cancellationToken)
        => Result<IReadOnlyList<WorkItem<SeatId>>>.Success(
            await work.LoadRequiredAsync(tenancy.CurrentTenant.Seat, cancellationToken));
}
```

- The interface of the DataLoader names no row class. An application project takes it without a reference to
  Entity Framework.
- `IWorklistReader<TItem, TPersonId>.ListAsync(persons, scope)` reads the rows of several persons. The parameter `scope`
  selects the work of one record, such as one project.
- The earliest `OverdueAt` comes first, and work without a deadline comes last.
- The GraphQL type of `WorkItem<SeatId>` has the name `WorkItem`, from the `[DisplayName]` of the class.
- The GraphQL type of the row class has no field for `PersonId`, `HolderId`, `ScopeType` and `ScopeId`, because these members have
  `[Bookkeeping]`. A type extension of the application reads them. In the sample, `WorkItemType` returns the
  holder as a seat and the scope as a project.
- The reader checks no permission. An access attribute on the request sets whose list a caller may read.
