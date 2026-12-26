---
title: Storing and reading entries
sidebar_label: Storing and reading
---

# Storing and reading entries

One module of the application has the table with the entries of every module. The table only grows, and a background
service deletes the expired entries. [Audit](overview.md) has the overview of the classes.

## Register the store

The module Audit of the application stores the entries. The application declares the entry class `AuditEntry` over
`TenantAuditEntry<TenantId>`, which adds the tenant to the entry. `AddTenantAuditEntries` maps the table, and
`AddDomainEventInbox` maps the [inbox](../integration-events.md) that receives the entries of the other modules:

**Audit.Infrastructure/AuditContext.cs**

```csharp
public sealed class AuditEntry : TenantAuditEntry<TenantId>;

public sealed class AuditContext(DbContextOptions<AuditContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Audit");
        modelBuilder.AddDomainEventInbox(Database);
        modelBuilder.AddTenantAuditEntries<AuditEntry, TenantId>(Database, keepFor: TimeSpan.FromDays(7 * 365));
    }
}
```

`AddAuditStore` registers the handler, the reader and the background service. `AddAuditTenancy` sets the tenant of each
entry. `Around` runs the handler as system work with the scope `AuditWork.SystemScope`, which is `audit`:

**Audit.Infrastructure/AuditInfrastructure.cs**

```csharp
services.AddAuditStore<AuditContext, AuditEntry>();
services.AddAuditTenancy<AuditEntry, TenantId, SeatId>();
services.AddModuleIntegrationEvents<AuditContext>(events => events
    .Around((provider, _, _) => provider.GetRequiredService<AccessManager>().BeginSystem(AuditWork.SystemScope)));
```

- `keepFor` is the retention. The application chooses it. Without `keepFor` the table keeps every entry.
- `AddAuditStore` deletes expired entries once per hour, as system work with the scope `audit`. The parameter
  `retentionInterval` sets another interval. `Timeout.InfiniteTimeSpan` starts no background service, for an application
  that calls `AuditRetention<TContext, TEntry>.DeleteExpiredAsync()` from a job.
- An application without Tenancy uses `DTS.Audit.AuditEntry` as the entry class and `AddAuditEntries` in the context.

## Protect the table on Postgres

`AddTenantAuditEntries` marks the table with [`KeepRows`](../entity-framework.md). The access files of the context then
contain triggers that refuse an `UPDATE`, a `TRUNCATE`, and a `DELETE` of an entry younger than `keepFor`.

The application writes the
[row access rules](../row-level-security.md) for its entry class. One rule is for signed-in callers, and one rule is for
system work:

```csharp
[RowAccess<AuditEntry>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class SeatsReadTheAuditOfTheirTenant
{
    public static bool Allows(AuditEntry entry, IRowUser user) => entry.TenantId == user.CurrentTenant<TenantId>();
}

[RowAccess<AuditEntry>(RowOperations.Read | RowOperations.Create | RowOperations.Remove, To = [RowAccessRoles.SystemIn])]
public static partial class AuditWorkStoresAndExpiresEntries
{
    public static bool Allows(AuditEntry entry, IRowUser user) => user.FindClaim("scope") == AuditWork.SystemScope;
}
```

The first rule names seats, because the caller needs a seat in the tenant. The word member stands for a person on a
resource, such as a project.

With these two rules, a signed-in caller reads the entries of the current tenant and adds or deletes none. System work
with the scope `audit` stores the entries and deletes the expired ones. The policy refuses system work in every other
scope, such as `projects`.

## Read the history

`IAuditReader<TEntry>` reads the newest entry first, one page at a time. The `AuditFilter` selects the entries, here those
of one project. The `AuditPageRequest` has the size of the page and the cursor of the previous page:

```csharp
var page = await audit.ListAsync(
    new AuditFilter { Subject = new AuditSubject("Project", project.Value) },
    new AuditPageRequest(First: 25, After: cursor),
    cancellationToken: cancellationToken);
```

- `AuditFilter` also selects by scope, type of record, category, actor and period.
- A page has at most 200 entries. `EndCursor` is the `After` of the next page. A cursor that the reader did not write gets
  the refusal `Audit.Cursor.Invalid`.
- `AddAuditDataLoaders<AuditEntry>()` registers `IAuditTrailDataLoader<AuditEntry>`. Its key is
  `AuditTrailKey(subject, paging)`. See [Page the history in GraphQL](#page-the-history-in-graphql).

The request that reads the history states the permission on the record with an access attribute, such as
`[OnResource(permission)]`. The reader checks no permission.

## Show the entries in GraphQL

`AddDDDToolkitTypes()` leaves the members of an entry with
[`[Bookkeeping]`](../graphql.md#personal-data-and-bookkeeping-are-left-out) out of the GraphQL type. These members are
`Module`, `SubjectType`, `SubjectId`, `ScopeType`, `ScopeId`, `ActedByKind`, `ActedById`, `ActedByScope` and `TenantId`.
`AuditChange.ItemId` and `AuditValue.ReferenceType` have `[Bookkeeping]` too.

`AddAuditEntryType()` of `DylansTechStack.Pro.Audit.HotChocolate` gives the field `id` the type `ID!`. It also sets the
descriptions of `id`, `at`, `action` and `traceId`. The method applies to every class that derives from `AuditEntry`:

```csharp
graphql.AddDDDToolkitTypes().AddAuditEntryType();
```

The type has the name of the application's class. An application whose entry class has a name other than `AuditEntry`, such as
`TenantEntry`, puts [`[DisplayName("AuditEntry")]`](../graphql.md#display-names-of-the-packages-classes) on the class.

`At` is the moment of the change. Its column in the table `AuditEntries` has the name `OccurredAt`.

The application adds the actor with a resolver. In an application with Tenancy, the resolver returns
`RecordedActor<SeatId>`. `AddTenancyRecordedTypes` declares the GraphQL type `Actor` for `RecordedActor<SeatId>`. The Fusion
gateway combines the GraphQL schemas of the modules into one schema. The gateway reads `displayName` of the seat through the
seat lookup of the module that has the seats. See [Who changed a row in GraphQL](../tenancy/operators-and-history.md#who-changed-a-row-in-graphql).

**Audit.Api/AuditEntryType.cs**

```csharp
[ObjectType<AuditEntry>]
public static partial class AuditEntryType
{
    public static RecordedActor<SeatId> GetBy([Parent] AuditEntry entry)
    {
        var kind = TenancyActorKinds.Parse(entry.ActedByKind);
        Guid? id = entry.ActedById is { } text ? Guid.Parse(text) : null;
        return kind switch
        {
            TenancyActorKind.Seat => new(kind, new SeatId(id!.Value), Identity: null, Scope: null),
            TenancyActorKind.Operator or TenancyActorKind.Integration => new(kind, Seat: null, id, entry.ActedByScope),
            _ => new(kind, Seat: null, Identity: null, entry.ActedByScope),
        };
    }
}
```

The type `AuditEntry` in this example is `DTS.Audit.AuditEntry`. `Actor` has no field for the identity of an operator.

### Show a reference in GraphQL

A value with the kind `Reference` has the id of another record in `Value`, and the name of the record's type in
`ReferenceType`. The application adds a resolver that returns the node id of that record. The client then reads the name of
the record with `node(id:)`:

**Audit.Api/AuditValueType.cs**

```csharp
[EntityId<Guid>("RECORD")]
public readonly partial record struct RecordId;

[ObjectType<AuditValue>]
public static partial class AuditValueType
{
    [GraphQLType<IdType>]
    public static string? GetReference([Parent] AuditValue value, INodeIdSerializer ids)
        => value is { Kind: AuditValueKind.Reference, ReferenceType: { } type } ? ids.Format(type, new RecordId(Guid.Parse(value.Value))) : null;
}
```

The generator writes the node id serializer of `RecordId`. A `RecordId` and a `ProjectId` over the same `Guid` therefore give
the same node id for the type `Project`.

### Page the history in GraphQL

`IAuditTrailDataLoader<AuditEntry>` takes the `PagingArguments` of a GraphQL field and returns a `Result<Page<AuditEntry>>`.
The handler of the query returns that result:

**Audit.Application/ListProjectHistory/ListProjectHistory.cs**

```csharp
public async ValueTask<Result<Page<AuditEntry>>> Handle(ListProjectHistoryQuery query, CancellationToken cancellationToken)
    => await trails.LoadRequiredAsync(
        new AuditTrailKey(new AuditSubject("Project", query.Project.Value), query.Paging), cancellationToken);
```

The field sends the query and returns the connection of the page:

**Audit.Api/ProjectType.cs**

```csharp
[UseConnection(IncludeTotalCount = false, AllowBackwardPagination = false, MaxPageSize = 100)]
public static async Task<PageConnection<AuditEntry>> GetHistoryAsync(
    [Parent] Project project, PagingArguments paging, ISender sender, CancellationToken cancellationToken)
    => await sender.Send(new ListProjectHistoryQuery(project.Id, paging), cancellationToken).ToConnectionAsync();
```

- A page has 25 entries without `first`. The reader returns at most 200 entries. `MaxPageSize = 100` limits the field in this
  example to 100 entries.
- The reader does not count the entries, so the page has no total count. The connection type has no field `totalCount`. See
  [Total count of a connection](../graphql.md#total-count-of-a-connection).
- `AuditTrailKey` throws an `ArgumentException` for paging arguments with `last` or `before`. The history is read from the
  newest entry to the oldest.

## Audit with Tenancy

`AddAuditTenancy` sets the tenant of an entry from the first of these that has a value:

1. the property with `[OfTenant]` of the kept event or of the aggregate root
2. the property `TenantId`
3. the id of the aggregate root, when the root is the tenant
4. the tenant that the caller works in

The overload with the entry class also limits `IAuditReader` to the entries of the current tenant.

`KeepAccessEvents()` keeps the 26 events of Tenancy that change who may do what, with the category `Access`:

```csharp
services.AddAudit<TenancyContext>(audit => audit.KeepAccessEvents());
```

The [access history](../tenancy/operators-and-history.md#access-history) of Tenancy is an event log in the context of
Tenancy. An application that keeps the access events in Audit needs no event log for them.
