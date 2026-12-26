# GraphQL with HotChocolate

Package `DTS.DDD.HotChocolate`, and `DTS.DDD.HotChocolate.Fusion.InMemory` for one schema over the
modules of a monolith. Both ask for HotChocolate 16.6.9 or later, and every HotChocolate package of an
application has the same version. Full page:
`https://dylanstechstack.github.io/DDDToolkit/docs/graphql.md`. The rule: do not build what HotChocolate
already offers. The toolkit adds bindings and conventions; types, loaders, paging and authorization are
HotChocolate's own.

## Registering

```csharp
using DTS.DDD.HotChocolate;
using Ordering.Domain.GraphQl;                       // generated: {AssemblyName}.GraphQl

builder.Services
    .AddGraphQLServer()
    .AddDDDToolkitTypes()                            // once per schema: [Internal], [PersonalData], [Bookkeeping] and methods are no fields
    .AddOrderingGraphQlRuntimeBindings()             // generated, per assembly that declares ids or single value objects
    .AddDDDToolkitErrors()                           // failures as coded errors
    .AddDDDToolkitMutationConventions()              // refusals as typed errors in a mutation's payload
    .AddTypes();                                     // HotChocolate's generator: [assembly: HotChocolate.Module("Types")]
```

- An identifier is its raw value in the schema (`OrderId` is `UUID`). Write no scalar or converter for an
  id or a single value object: the generated bindings have them.
- A single value object with `public static EmailAddress Create(string value)` gets the argument of a field through
  that `Create`. Trim or change the case there, and do not repeat it in a handler. Without such a `Create` the binding
  calls the constructor. Entity Framework and JSON always read through the constructor.
- Write HotChocolate's `Module` attribute with its namespace in a project that also declares the
  toolkit's `[assembly: Module]`: the two have one name.
- Do not put a sample or an application in a namespace that starts with `DDDToolkit.`: code HotChocolate
  generates for `[ObjectType<T>]` names `HotChocolate...` without `global::`, and binds to the toolkit's
  `DTS.DDD.HotChocolate` there.

## Operations

```csharp
public static class OrderQueries
{
    [Query]
    public static Task<OrderOverview?> GetOrderAsync(OrderId id, [Service] ISender sender, CancellationToken cancellationToken)
        => sender.Send(new OrderDetail(id), cancellationToken).AsTask();
}
```

- An operation is a static method of a static class, marked `[Query]`, `[Mutation]` or `[Subscription]`.
  No `[ExtendObjectType(OperationTypeNames.Query)]`, no `[QueryType]` on a class of plain fields. The
  one exception is a paged field: HotChocolate writes the connection type only for a class it generates the
  type of, so the paged fields go in a `static partial class` marked `[QueryType]` that holds nothing else
  (`OrdersPagedQueries`). A field that does not page stays a `[Query]` method.
- Mark an injected parameter `[Service]`, so a reader sees which parameters are arguments.
- **A resolver decides nothing.** In a module whose use cases are commands and queries, it sends the one
  the feature's route sends and takes no `DbContext`, so what a caller may do is checked where it is for a
  route.
- A mutation takes its arguments and answers what it changed, read after the save. It declares nothing
  about errors: with the mutation conventions an `ErrorException` is a `RefusalError` in the payload, and
  a stale version a `ConcurrencyConflictError`. A client sends the version it read as `expectedVersion`.

## A field for one schema only

Two schemas that differ, a user's at `/graphql` and an administration's at `/admin/graphql`: mark the class of
fields that belongs to one of them, and leave the rest unmarked, which is in every schema.

```csharp
[GraphQLSchema("admin", OperationType.Query)]       // DTS.DDD.HotChocolate.Attributes; HotChocolate.Language
internal static class SeatsAdminQueries
{
    public static async Task<IReadOnlyList<SeatGrant>> GetSeatGrantsAsync(SeatId seatId, [Service] ISender sender, CancellationToken cancellationToken)
        => await sender.Send(new SeatGrants(seatId), cancellationToken);   // no [Query]: the class says what it is
}

foreach (var name in new[] { "user", "admin" })
{
    builder.Services.AddGraphQLServer(name).AddDDDToolkitTypes()
        .AddTenantsGraphQlRuntimeBindings()          // the ids, and the classes marked for this schema's name
        .AddTenantsTypes();                          // HotChocolate's: every unmarked class, in every schema
}

app.MapGraphQL("/graphql", "user").RequireAuthorization();
app.MapGraphQL("/admin/graphql", "admin").RequireAuthorization("Administrators");
```

- A marked class carries nothing HotChocolate's generator registers: no `[Query]` on its methods, no
  `[QueryType]` or `[ExtendObjectType]` on it (DDD00062). Every public static method is a field; an instance method
  is refused.
- Nothing more to call: the bindings every schema already calls register the marked classes by `builder.Name`.
- The form with an operation type, `[GraphQLSchema(name, OperationType.Query)]`, makes root fields only. A field of one schema on a shared type goes into a second type class
  with a mark by name: `[GraphQLSchema("admin")] [ObjectType<Seat>] public static partial class SeatForAdminType`.
- A record only an administration field answers needs no `[ObjectType<T>]` class: a type class is in every schema.
- The schema decides who is offered a field; the request's access check still decides who may read it.
- With `DTS.DDD.HotChocolate.Fusion.InMemory`, make both schemas source schemas (`AddSourceSchemaDefaults()`) and
  give each surface a gateway that lists its schemas: `AddInMemoryFusionGateway("user", ["tenants", "projects"])`,
  `AddInMemoryFusionGateway("admin", ["admin", "projects"])`. The attribute says which schema a class belongs to; a
  gateway which schemas form one endpoint. Mark a class of lookups for every schema a gateway composes with the
  modules that reference it.

## Types, loaders and paging

```csharp
[ObjectType<ProjectOverview>]                       // the record the application's query answers: nothing is mapped
[EntityKey("id")]
internal static partial class ProjectType
{
    static partial void Configure(IObjectTypeDescriptor<ProjectOverview> descriptor) => descriptor.Name("Project");

    public static async Task<IReadOnlyList<CrewOverview>?> GetCrewAsync(     // asked for, it costs one read for a batch: a page, as a rule
        [Parent] ProjectOverview project, ICrewByProjectIdDataLoader crews, CancellationToken cancellationToken)
        => (await crews.LoadAsync(project.Id, cancellationToken))?.Members;
}

[DataLoader]                                         // HotChocolate writes ICrewByProjectIdDataLoader from this
public static async Task<IReadOnlyDictionary<ProjectId, ProjectCrew>> GetCrewByProjectIdAsync(
    IReadOnlyList<ProjectId> projects, ISender sender, CancellationToken cancellationToken)
    => await sender.Send(new CrewsOfProjects(projects), cancellationToken);
```

- Declare a type over the application's own record with `[ObjectType<T>]`. No output record, no `From(...)`
  mapping. The exception is a reference to another module's entity, which is a record of its key alone.
- A type class binds by convention unless it says otherwise. `AddDDDToolkitTypes()` leaves out `[Internal]` members,
  the methods of entities and value objects (the packages' `RoleGrant` and `MemberRole` included), and members marked
  `[PersonalData]` or `[Bookkeeping]`. A class with `[DisplayName]` names its type, as `Placement`. Put
  `[DisplayName("AuditEntry")]` on a class of the application too, instead of `descriptor.Name(...)` in a `Configure`
  method. `[DisplayName("{TStoredFile}Upload")]` on a generic class takes the name of the type argument, so
  `FileUpload<ProjectFile>` of Storage is `ProjectFileUpload`. Write only
  the differences: `descriptor.Ignore(...)` for a property the application does not show, a resolver for a marked
  member it does show, and `descriptor.Name(...)` for Membership's `MemberRole`, which has no display name.
- `[BindMember(nameof(Board.UnitId))]` on `GetUnit` puts `unit` in the place of `unitId`. Never put `[BindMember]` on
  a resolver named like the member it binds (`GetAddedBy` for `AddedBy`). HotChocolate's generator ignores the bound
  field by name and removes the resolver's field with it. The method alone already replaces the property's field.
- A field a client may not ask for is a resolver behind a generated `[DataLoader]`, never a list loaded
  with its parent. No hand-written `BatchDataLoader` class.
- A list is paged by HotChocolate: the query takes GreenDonut's `PagingArguments` and answers `Page<T>`,
  the read orders by keys that together are unique and calls `ToPageAsync`, and the field answers
  `PageConnection<T>` (`[UseConnection]` for page sizes or a total count). `AddDDDToolkitTypes()` leaves `totalCount` out of a
  connection when `IncludeTotalCount` is `false` for every field that returns the connection (0.69.0). A field without the
  option has the value of `ModifyPagingOptions`, which is `false` by default. A field cannot return
  `Result<PageConnection<T>>`. For a query that returns `Result<Page<T>>`, write
  `=> await sender.Send(query, ct).ToConnectionAsync();` (`DTS.DDD.HotChocolate.Paging`, 0.65.0). A failed result
  becomes the coded GraphQL error. A REST route maps `size` and
  `after` to the same arguments. No cursor type of your own. A struct id is a paging key as it is:
  `.ThenBy(order => order.Id)`.
  The field `changes` of DTS Pro Realtime has a cursor format of its own. One page of `changes` holds the rows of the table
  `Changes` of several contexts, so the cursor of `changes` holds one `ChangeCursor` per context.
- A cursor comes from a client, and the paging library reads it leniently: a text that is no cursor is an
  empty page, a cursor of a list with other keys fails inside the read, and a cursor's head is believed.
  Check it against the query's own keys before paging and refuse it with the list's code, as `ListCursors`
  in the Tenancy sample does (`Examples/Tenancy/Shared/Examples.Tenancy.Shared.Infrastructure/Paging`).
- A field that needs a permission carries HotChocolate's `[Authorize("<permission>")]`. The module answers
  who holds it with one `IFieldPermissions<TParent>` per type, registered in its services and awaited through a
  data loader, and the schema calls `AddDDDToolkitPermissionAuthorization()`. The field has to be nullable. It
  stands beside the request's own access check, never in its place. When the value is part of a record a
  query answers, hold the rule in the query (answer `null` without the permission), or a REST route over the same
  record gives it away; the attribute then only declares the rule.
- Enum values in one spelling for REST and GraphQL: `AddDDDToolkitEnumValues(EnumValueSpelling.LowerSnakeCase)`,
  once; `AddDDDToolkitErrors()` spells a refusal's `kind` extension the same way.

## One schema over several modules

Each module serves a source schema from its API project, and the host composes them in the process:
`AddInMemoryFusionGateway()` and `MapInMemoryFusionGateway()` for one gateway of every schema, or a named gateway per
endpoint with the schemas it composes, `AddInMemoryFusionGateway("user", [...])` and
`MapInMemoryFusionGateway("/graphql", "user").RequireAuthorization()`.

- **The host gives every source schema the same conventions**, in one method: `AddDDDToolkitTypes()`,
  the errors, the mutation conventions, the enum spelling, `AddDDDToolkitEntityNullability()` and
  `AddDDDToolkitPermissionAuthorization()`. Schemas that spell an enum differently do not compose.
- **A module names another module's entity by its key and nothing else**: a record of the key with
  `[GraphQLName("Seat")]` and `[EntityKey("id")]`. The owner declares the same key and a lookup, marked
  `[Lookup]` and `[Internal]` unless a client needs it on its own. No resolver sends another module's
  query, and no root field exists only to join two modules.
- **A module adds its own fields to a type another module owns** by declaring that type as the key and
  those fields: a project's inspections come from the Inspections schema. Load them through a data loader
  that takes the parents of a batch, so a batch, as a rule a page, costs one access question and one
  statement.
- **Every field of an entity but its key may be null** (`AddDDDToolkitEntityNullability()`), so a
  reference the owner answers nothing for is its key with empty fields and no error. A lookup answers
  nothing for what the caller may not read, exactly as for what is not there.
- **Scopes**: a scope per resolver for queries, the request's for mutations
  (`DefaultQueryDependencyInjectionScope`, `DefaultMutationDependencyInjectionScope`). Fields run side by
  side, so a read takes a context of its own from a pool.
- **A gateway is an endpoint.** Require a token or a policy on it as on a route, `RequireAuthorization(...)`;
  authentication, the current user (`AccessManager.BeginAs`) and request localization are middleware, which runs
  before it.
- **Tools read the schema with a key.** GraphQL Codegen and the Relay compiler send `X-GraphQL-Schema-Key` with the
  key the host reads at `GraphQL:SchemaKey` (never code, 32 characters at least): a deployed host from
  `GraphQL__SchemaKey` or its secret store, the tool from the same secret in its own environment. In Development they
  need none. The key reads the schema and nothing else; elsewhere nobody reads the schema without it. A gateway's
  `SchemaReaders` (`DevelopmentOrKey`, `KeyOnly`, `Everyone`, `Nobody`) change who reads it, introspection and the
  file alike; `DisableIntrospection` does not.
- **Register an `IAuthorizationMiddlewareResultHandler` of the host's before `AddInMemoryFusionGateway`**, which wraps
  it so the key passes the endpoint's authorization; after it, mapping a gateway by name fails.
- Commit each schema as `schema.graphql` and compare it in a test, so a change of the API is seen.
- Write `error-codes.json` in the same test with `SchemaErrorCodes.ToJson(await SchemaErrorCodes.ForAsync(executors,
  schemas.SourceSchemaNamesOf(gateway)))`, so the frontend build reads every `[ErrorCode]` of the schema.
