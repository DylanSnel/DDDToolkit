# Persistence, event delivery and modules

The wiring a DDDToolkit solution needs once aggregates are stored and modules talk to each other. Each
section links the docs page with the full story; fetch it when a task goes further than this. A page
named `x.md` below is `https://dylanstechstack.github.io/DDDToolkit/docs/x.md`.

Namespaces: `AddDDDToolkitEntityFramework` and `UseDDDToolkit` are in `DTS.DDD.EntityFramework`;
`AddDDDToolkitConventions` in `DTS.DDD.EntityFramework.Conventions`; `AddDomainEventOutbox` in
`DTS.DDD.EntityFramework.Outbox` and `AddDomainEventInbox` in `DTS.DDD.EntityFramework.Inbox`;
`IOutboundIntegrationEvent<,>`, `IOutboundIntegrationEvent<,,>`, `IIntegrationEventHandler<>` and `[IntegrationEventConsumer]` in
`DTS.DDD.EntityFramework.Integration`; `IntegrationEventMessage` in `DTS.DDD.BaseTypes`;
`IDomainEvent` in `DTS.DDD.Interfaces`; `DispatchWithMediator()` on the options; `INotificationHandler<>`,
`IPublisher`, `INotificationBehavior<>`, `AddNotificationBehavior`, `ICommand<>`, `IQuery<>`, `ICommandHandler<,>`,
`IQueryHandler<,>`, `ISender`, `IMediator`, `IPipelineBehavior<,>` and `AddPipelineBehavior` in `DTS.DDD.Mediator`.

## Entity Framework Core

Package `DTS.DDD.EntityFramework`. It brings its own generator, so referencing it is the only setup
for the generated parts. Full page: `https://dylanstechstack.github.io/DDDToolkit/docs/entity-framework.md`.

```csharp
using DTS.DDD.EntityFramework;

builder.Services.AddDDDToolkitEntityFramework(options => options.DispatchWithMediator());   // delivery, below

builder.Services.AddDbContext<OrderingContext>((services, options) => options
    .UseNpgsql(connectionString)
    .UseDDDToolkit(services));   // the callback's provider: handlers then get this same context instance
```

`UseDDDToolkit` is the only call a context needs, after its provider: it adds the toolkit's interceptors and
whatever a registered package brings to a context, row level security on Postgres (`AddSupabaseRowLevelSecurity`,
`AddPostgresRowLevelSecurity`) and Tenancy's save check (`AddTenancy`), each in its place. `UseDDDToolkitCore`
adds the toolkit's interceptors alone, for a context that should do without a part, such as one that runs as
the login role; it takes the parts it does want with their own `Use...` calls after it. Both keep the context's
migration history in its default schema (`HasDefaultSchema`), so never write `MigrationsHistoryTable` for that;
a design-time factory, which has no services, writes
`new DbContextOptionsBuilder<OrderingContext>().UseNpgsql("Host=unused").UseDDDToolkitDesignTime().Options`
so `dotnet ef` and the Supabase export record migrations where the host reads them (DDD00074 reports a factory
without it). For a context whose migrations Supabase applies, write no factory: put `[SupabaseMigrations]` on the
context, and the build writes `OrderingContextDesignTimeFactory` beside it, which `dotnet ef` and the export use;
the host registers every marked context for the start-up check with one `services.AddSupabaseMigrations()`, which
the build writes into it, in the namespace named after the host's assembly (`using Shop.Host;` in a top-level
`Program.cs`). That list follows the references, so the check refuses a marked context the host references and does
not register: register it, or register the contexts the host uses one by one with
`services.AddSupabaseMigrations<OrderingContext, OrderingContextDesignTimeFactory>()`. A marked context gets no
access file until it has a migration; the build after its first one writes it. A factory of the context's project's own wins, public where another project exports; so does one of
the host's own in the host, as `dotnet ef` with the host as its startup project takes it first. Write one for a
context that needs more at design time than Npgsql and the toolkit (`MapEnum`, its own history table).

```csharp
using DTS.DDD.EntityFramework.Conventions;
using Ordering.Converters;                   // generated: {AssemblyName}.Converters

public sealed class OrderingContext(DbContextOptions<OrderingContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();          // aggregate roots only

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddDDDToolkitConventions();
        configurationBuilder.AddOrderingConverters();    // one per module, and one per assembly that is no module
    }
}
```

- `Add{Module}Converters` takes its name from `[assembly: Module("Ordering")]` when the project declares
  one, which always wins; otherwise from `<DDD_Module>Shop</DDD_Module>` in the project file or a
  `Directory.Build.props`; otherwise from the assembly name with the dots removed. The same goes for
  `Add{Module}IntegrationEvents`, `Add{Module}GraphQlRuntimeBindings` and `{Module}EventNames`.
- A module and its contracts project share the name, and the module's method calls the contracts'
  one: the module's context calls `AddOrderingConverters()` once, and another module that references
  only the contracts calls the contracts' `AddOrderingConverters()`. Never import both generated
  namespaces in one file. A shared kernel that references Entity Framework has a method of its own, and the context
  calls it too.
- A shared kernel (a project without a module with ids and value objects that several modules use) sets
  `[assembly: SharedKernel]` and references only `DTS.DDD` and `DTS.DDD.Analyzers`. Then `Add{Module}Converters()`
  and `Add{Module}GraphQlRuntimeBindings()` of every module that references it register and bind its public ids and
  single value objects, and its `[ValueObject]` records get `[ComplexType]` from the core generator. Contracts
  projects can then use its types (`UserId`, `Locale`) without the analyzers of Entity Framework and HotChocolate.
  Keep `DTS.DDD.EntityFramework` and `DTS.DDD.HotChocolate` out of a shared kernel: their analyzers reach every
  project that references it.
- A module that declares a class with a template of a package, such as `[NotificationSettingsAggregate<TId, TRecipientId>]`
  of DTS Pro, gets the node id serializers of the package's entity ids (`NotificationPreferenceId`) in
  `Add{Module}GraphQlRuntimeBindings()`. Write no `AddNodeIdValueSerializer<...>()` for these ids.
- A project without Entity Framework, such as a module's domain or contracts project, has no converters of
  its own. The generated `Add{Module}Converters()` of a project of the same `[assembly: Module]` that does
  reference it registers them with `SingleValueConverter<T, TValue>`, through `ISingleValue<TSelf, TValue>`,
  which every generated id and single value object implements; it also registers the published ids of other
  modules (`[ModuleContract]`, or public in a contracts project that sets `DDD_ModuleContracts`) that have no
  converter of their own. So a layered module's domain and contracts
  projects need no Entity Framework, and its infrastructure project gets the method even when it declares
  no ids. A project without a module registers only its own.
- A registration a package closes over the application's classes, such as `modelBuilder.AddTenancy()` and
  `services.AddTenancy<TContext>()`, is written into the project that declares the classes, or, in a layered
  module, into the project of the same `[assembly: Module]` that references the package's registrations and
  declares none: the infrastructure project. A project of the module above that one, such as an API project
  that composes the module, gets none: call the infrastructure project's own public registration from it.
- A module that asks Tenancy inside its own queries maps Tenancy's read model (`AddTenancyReadModel`, or
  `AddTenancyReadFunctions` on Postgres) and nothing else of Tenancy's. Its rows carry access facts: ids,
  keys, periods and statuses, and no name. So the module answers ids (`unitId`, `seatId`, `roleId`), and what
  a seat, a unit or a role is called is asked of Tenancy's directory by id (`SeatsByIdAsync`,
  `UnitsByIdAsync`, `RolesByIdAsync`), by whoever shows it. Never map a type of the module's own onto one of
  Tenancy's tables to read a name; `TenancyModel.ReadsBeyondAccessFacts(model)` in a test finds it.
- `DDD_Module` names the generated code and declares the project's module: the build writes
  `[assembly: Module("Ordering")]` from it, below. In a test project, and in one that sets
  `<DDD_DeclareModule>false</DDD_DeclareModule>` beside it (rare: a shared kernel, a package of templates), it only
  names the code. The `DTS.DDD.Analyzers` package declares the property to the compiler and brings the build
  step; a build that warns DDD00014 is ignoring both, see `diagnostics.md`.
- Mapped with no configuration: identifiers and single value objects as their raw value (generated
  converters), `[Entity<T>]` children as owned types, `[ValueObject]` records inline as complex types,
  partial collections through their backing field, `Version` as the concurrency token. Do not write
  `OwnsMany`, `HasConversion` or `ComplexProperty` for these, and give owned children no `DbSet`.
  `AddDDDToolkitConventions()` also maps the `[Entity<T>]` children of a domain project without Entity Framework as owned
  types (0.65.0).
  A generated `IReadOnlyList<T>` of ids, value objects or primitives from such a project becomes a column (0.71.0). The
  model throws an `InvalidOperationException` for a generated list of single value objects when `ConfigureConventions` does
  not call the generated `Add{Module}Converters()` of their assembly. `[NotMapped]` leaves the property out of the model.
  A `[ValueObject]` on a child entity needs no configuration either, and the model snapshot of its migration compiles
  (0.68.0).
  Column widths come from `ColumnLength:` on `[EntityId<T>]` and `[SingleValueObject<T>]`.
- `AddDDDToolkitEntityFramework` is required even when nothing raises events: it registers the
  interceptors. Each module may call it again to add its own outbox or contracts; every call
  configures the same options.
- Every save, in this order: domain events are dispatched, invariants are checked on everything the
  save writes (`InvariantViolationException` stops it), the version of each touched aggregate goes up.
  A stale version throws `ConcurrencyConflictException` with `AggregateType` and `AggregateId`. There
  is no automatic retry: reload and reapply a repeatable command, or report the conflict.
- A client that sends the version it read (`If-Match`, or a field of a mutation's input): after the load
  and before the change, `context.ExpectVersion(aggregate, version)`. Another loaded version throws
  `ConcurrencyConflictException` before anything changes; the same version leaves the save to compare.
  A request's `long? ExpectedVersion` goes in as it is: `null` compares nothing, and the save compares the
  version loaded.
- Prefer `SaveChangesAsync`. Migrations are ordinary `dotnet ef migrations add`.
- A context pool, for reads that run side by side: `AddPooledDbContextFactory<OrderingContext>(...)`
  (or `AddDbContextPool`) with the same `UseDDDToolkit(services)` in its callback, then
  `services.AddScopedFromPool<OrderingContext>()`. Commands take the scope's context; a read rents one
  per query from `IDbContextFactory<OrderingContext>`. The callback runs once, so it reads no caller,
  request or scope. A context rented from the factory dispatches in process only after
  `context.BindToScope(scope.ServiceProvider)`; the outbox needs no scope.
- A primary key made of more than the id: `[KeyPart]`, see `composite-keys.md`. Migrations as Supabase
  SQL files: `DTS.DDD.EntityFramework.Supabase`, see `supabase.md`. Queries run as the current user, and
  `[RowAccess]` rules as Postgres policies: `DTS.DDD.EntityFramework.Postgres`, see `row-level-security.md`.
- The policies of an entity of an entity (the parts of an order line) read the root's table directly when the foreign keys have
  the root's key, which is the default key of an owned entity. Do not give such an entity a key of only its `Id`. Its
  policies then read every table in between, and a save of many rows becomes slow. Do not write a policy for `SELECT` or `ALL` on a
  table in between by hand. The script stops at such a policy. Write the policy with an `IRowAccessContribution`. Set
  `ContributedPolicy.RepeatsTheRoot` when the contribution has a policy with the same condition on the root, and the policies of the tables
  below then skip the table. `RowAccessModel.EntityTablesOf(root)` gives a contribution the tables of the entities. `EntityTableChain.ToRoot`
  is the one step from such a table to the root, and is `null` when the foreign keys do not have the root's key. See "Entities of an entity" in `row-level-security.md`.
- A function of an `IRowAccessContribution` that a policy calls sets `KeepsPlan: true` on its `ContributedFunction`, for example
  `new ContributedFunction("open_ids", "", "SETOF uuid", select, SecurityDefiner: true, KeepsPlan: true)`. Postgres plans a `sql` function with a
  `SET` clause again in every statement, and plans a function with `KeepsPlan` once per server connection. The function still returns the rows of
  the moment of the call. It must select each column in the type that it returns, so call it once in a test. See "Functions" in `row-level-security.md`.
- The server-side sessions of the BFF (`DTS.DDD.AspNetCore.Bff`) go into a context of the application, as the outbox
  does: `modelBuilder.AddBffSessions()` maps `"Bff"."Sessions"` (table and schema are arguments), and
  `services.AddBffEntityFrameworkStore<TContext>()` registers the `IBffSessionStore` of
  `DTS.DDD.AspNetCore.Bff.EntityFramework`. Postgres only. The store runs as scoped system work in the scope `bff`, and
  the package's row access contribution gives only `ddd_system_in` of that scope the table. All instances share one
  Data Protection key ring: `modelBuilder.AddBffKeys()` maps `"Bff"."DataProtectionKeys"`, and
  `services.AddDataProtection().PersistKeysToBffTable<TContext>()` keeps the key ring there, as the same scoped system
  work. Add a key encryptor such as `ProtectKeysWithAzureKeyVault`, or the table holds the keys as plain XML. See
  `bff-session-store.md`.
- A property that never changes once its row is saved: `builder.Property(order => order.CustomerId).IsFixedAfterInsert()`.
  Entity Framework throws when a save would change it, and a policy script written with
  `RowAccessExport.WriteGrants` leaves its column out of the `UPDATE` privilege. Write the tables'
  privileges from the policies that way rather than by hand; see `row-level-security.md`.
- At start-up, `builder.Services.RunStartupChecks()` runs every check the registrations brought, before the
  server binds its port: `AddDDDToolkitEntityFramework` brings the one that refuses a context built without
  `UseDDDToolkit`, which would otherwise save without invariants, versions or events; row level security, the
  Supabase migrations, Tenancy and Membership on Postgres bring theirs, and a module's access checks bring
  `access.behaviors-registered`, which refuses a host that handles a request of an `[AccessRequests]` interface
  without the generated access behavior in its pipeline. Write no start-up class of your own for them; turn one off with `SkipStartupCheck(name, reason: ...)`.
  See `startup-checks.md`.

## Delivering domain events

A save with pending domain events throws until a delivery mode is configured, rather than dropping
them. Full page: `https://dylanstechstack.github.io/DDDToolkit/docs/event-delivery.md`.

| | In-process | Outbox |
|---|---|---|
| Handlers run | inside `SaveChanges`, before the write, in its transaction | after the commit, from a table |
| Survives a crash | no | yes |
| A failing handler | aborts the save | is recorded on the row and retried |
| Handlers must be idempotent | no | yes, keyed on `EventId` |
| Use for | side effects in the same database | anything that leaves the module or the process |

In-process, through the toolkit's own mediator, which is in the core package:

```csharp
builder.Services.AddDDDToolkitEntityFramework(options => options.DispatchWithMediator());
builder.Services.AddOrderingHandlers();   // generated: every INotificationHandler of the project, scoped

public sealed record OrderCancelled(OrderId OrderId, string Reason) : DomainEvent;   // every IDomainEvent is an INotification

internal sealed class OrderLog(ILogger<OrderLog> logger) : DTS.DDD.Mediator.INotificationHandler<OrderCancelled>
{
    public ValueTask Handle(OrderCancelled notification, CancellationToken cancellationToken) => default;
}
```

- Handlers implement `DTS.DDD.Mediator.INotificationHandler<TEvent>`. The generator registers each one in
  `Add{Module}Handlers()`. A handler of an interface runs for every event that implements it. The events of Tenancy and
  Membership are notifications too: `INotificationHandler<SeatDeactivated<TenantId, SeatId>>` works. They must not call
  `SaveChanges` in process. The save is already running and picks up their changes.
- `services.AddNotificationBehavior(typeof(MyBehavior<>))` wraps each handler call. The first registered is the outermost.
- Requests run on the same mediator, with Mediator's names: `ICommand<T>` with one `ICommandHandler<TCommand, T>`,
  `IQuery<T>` with one `IQueryHandler<TQuery, T>`, sent with `ISender.Send`. `Add{Module}Handlers()` registers the
  request handlers too. A second handler of one request is DDD00110. `services.AddPipelineBehavior(typeof(MyBehavior<,>))`
  wraps each request handler. The access behavior of an `[AccessRequests]` interface is one.
- In-process handlers run before the save checks invariants, so they also run for a save that is then
  refused. Their database changes roll back with it; an email sent or an HTTP call made does not. Keep
  in-process handlers to changes in the same database, and send anything else through the outbox.
- With another library, `options.DispatchInProcess((services, events, cancellationToken) => ...)` takes a
  delegate returning a `Task`, handed the scope of the saving context and the events in the order they
  were raised. One delegate per process.

The outbox, with the table in the context:

```csharp
services.AddDDDToolkitEntityFramework(options => options.UseOutbox<OrderingContext>(outbox =>
{
    outbox.AddOrderingIntegrationEvents();   // generated: every domain event of the module and every outbound class
    outbox.SendInProcess();                  // offer what it publishes to the modules in this process
    outbox.AlsoDispatchInProcess = true;     // optional: also run the in-process handlers at save
}));
services.AddOutboxBackgroundService<OrderingContext>(pollingInterval: TimeSpan.FromSeconds(1));

// OrderingContext
protected override void OnModelCreating(ModelBuilder modelBuilder)
    => modelBuilder.AddDomainEventOutbox(Database, schema: Schema);   // the module's own schema when modules share a database
```

A commit that wrote outbox rows wakes the background service of the same process, so the handlers run right after the
commit. The poll of `pollingInterval` delivers the retries that are due, and the rows of a process that stopped or that
runs no service. Keep `pollingInterval` at one second or more, because a shorter interval adds idle queries.

The service delivers one message at a time. `outbox.DeliverInParallel(4, domainEvent => (domainEvent as ITenantEvent<TenantId>)?.TenantId)`
delivers up to 4 messages at the same time and keeps the order of the messages with one key. For a `null` key the
messages of one aggregate keep their order. Use it when many tenants share an outbox, so that an import of one tenant does
not hold up the events of the others. Each delivery uses its own context, so keep the limit well below the size of the
connection pool. `ProcessPendingAsync` still delivers one message at a time.

`Add{Module}IntegrationEvents()` is generated into the namespace `{AssemblyName}.IntegrationEvents`.
It also registers the domain events of the module's projects that do not reference Entity Framework, such
as the domain project, under the names they would have had; those events must be `public` (DDD00033).
Each row stores the event's name, which by convention is the module and the class name in kebab case.
Renaming a stored event's class changes that name, so pin the old one with `[DomainEventName(...)]`,
or the rows already written are orphaned.

An observer gets the domain events that a batch of the processor delivered:

- `outbox.Observe<TObserver>()` registers a class that implements `IOutboxObserver`.
- The processor calls `ObserveAsync(IReadOnlyList<ObservedEvent> events, ...)` once per batch. `ObservedEvent` holds
  `MessageId`, `Event`, `AggregateType` and `AggregateId`.
- The processor logs an exception of an observer. The message stays delivered.
- Use an observer for work that may be lost, such as a push to open screens. Use a sink for work that must arrive.
- An outbox with only an observer needs no sink and no dispatch delegate.

An event that is also a record, of what happened and who did it, is kept in an event log:
`outbox.KeepEventLog(log => log.Keep<OrderPlaced>())` with `modelBuilder.AddEventLog(Database, keepFor: ...)`
in the context. The row is written with the outbox row in the same save and never updated; on Postgres the
policy scripts guard the table against updates and early deletes. The row keeps the actor in
`ActedByKind`, `ActedById` and `ActedByScope`, the three values of `ActedBy(Kind, Id, Scope)`. System work has no
id. `CurrentUserSnapshot.SystemIn(scope)` puts the scope in `ActedByScope`. System work without a scope leaves
`ActedByScope` `null`. An `IEventLogFields`, or an `IActedByAccessor` of your own, is a singleton that reads ambient state when asked
and takes no scoped service. A table of your own that only grows gets the same guard with
`entity.KeepRows(row => row.RecordedAt, keepFor)`. `entityType.RowsKeptFor()` returns the `keepFor` of the table, or
`null` when the table keeps every row or has no mark. See `entity-framework.md`.

## Modules

A module is an assembly: `<DDD_Module>Ordering</DDD_Module>` in its project file or a `Directory.Build.props`,
which has the build write `[assembly: Module("Ordering")]`, or that attribute in any file of the project, which
wins. Two assemblies with the same name, such as `Ordering` and `Ordering.Contracts`, are one module. A project
that sets `DDD_Module` and must be no module, such as a shared kernel every module uses, sets
`<DDD_DeclareModule>false</DDD_DeclareModule>` beside it, or sets no `DDD_Module`; a test project is never
declared. Full pages: `modules.md`, `module-contracts.md`.

- Everything a module declares is private to it, `public` or not, unless it is marked
  `[ModuleContract]` or is an `[IntegrationEvent]` record (types nested in those are published too), or is public
  in a contracts project that says so: `<DDD_ModuleContracts>true</DDD_ModuleContracts>` or
  `[assembly: ModuleContracts]`. Never by name: a project called `*.Contracts` is no contracts project until it
  says it. A folder that wants that convention sets the property itself, in its own props, under
  `Condition="$(MSBuildProjectName.EndsWith('.Contracts'))"`.
- A bridge is a project of one module that runs in the host of a second module, such as the endpoint of Ordering in
  `Examples.Webshop.Ordering.Shipping` that reads `ShippingContext`. The bridge declares its module and writes
  `[assembly: ModuleBridge("Shipping")]`, one attribute per module that the bridge spans. DDD00022 then reports no type of that module in
  the bridge. DDD00023 still applies. No module project references the bridge. The host references the bridge.
- Publish identifiers, integration events, and where really needed a read model or an interface. Never
  publish entities; another module holding one is DDD00023 whether published or not.
- Keep published types free of unpublished ones: a published record of primitives and published ids.
- The rules report nothing until both sides are modules. Once a project's list is empty, hold it with
  `<WarningsAsErrors>$(WarningsAsErrors);DDD00022;DDD00023</WarningsAsErrors>`.
- A common layout is a `*.Contracts` project per module holding the published ids and integration
  events; other modules reference only that project. It sets `DDD_ModuleContracts` rather than marking each type.
- A module in layers is a project per layer, every one declaring the same module: Contracts, Domain,
  Application, Infrastructure (the context, the migrations, the adapters, and the generated registrations) and
  Api (the routes and the module's entry, which the host references alone). Declare it once for the folder
  rather than with a `Module.cs` per project: a `Modules/Directory.Build.props` that imports the one above it
  and sets `<DDD_Module>` to the folder's name,
  `$([System.IO.Path]::GetFileName($([System.IO.Path]::GetDirectoryName($(MSBuildProjectDirectory)))))`. The
  build then writes `[assembly: Module]` into every project below that declares none; a project that does keep
  one is not given a second. Do not add an `<AssemblyAttribute>` item for the module: the property already
  declares it, so an existing item can go. Inside a project the thing comes first and the kind second, and a root holds only
  `GlobalUsings.cs`, the class that registers the project, and in an API project a `Module.cs` with
  HotChocolate's own assembly attributes:

  ```
  Projects.Domain/
    Aggregates/Projects/            Project.cs, ProjectRefusals.cs, ProjectFailures.cs + .resx, .nl.resx (their texts)
      Entities/  Events/  Invariants/  ValueObjects/     a type per file
  Projects.Application/
    Access/                         the access check and what it asks
    Crew/
      Commands/AddCrewMember.cs     the request, its handler and what only it answers with: one file
      Queries/AllCrewMembers.cs
    StoredProjects/                 the ports several features share, in a folder named for what it holds:
                                    never a layer's name, and never Persistence, which is the infrastructure's
  Projects.Api/
    Crew/Rest/CrewEndpoints.cs      the same feature names as the application project
  Projects.Infrastructure/
    Persistence/                    by adapter: the context, Migrations/, the adapters of the ports
  ```

  - Domain: a folder per aggregate under `Aggregates`, named in the plural; an event and an invariant
    each in a file of its own, an invariant as a partial of the class it is nested in. What several
    aggregates share goes in `ValueObjects` and `Services` at the root.
  - Shared by several modules: a domain type two or more modules use and none owns goes in a project of
    its own, `Shared.Domain/ValueObjects`, that declares no module (no `DDD_Module`, no `[assembly: Module]`)
    and references none; a module's domain and contracts projects reference it. A type one module owns stays
    in its contracts.
  - Application: a folder per feature, named by a noun of the domain, with `Commands` and `Queries` in
    it. Never a folder named `Commands`, `Queries`, `Handlers`,
    `Validators`, `Ports` or `Dtos` at a project's root. A port one feature uses lives in that feature's
    folder.
  - Api: the application project's feature names, a feature's routes in `Rest` (its GraphQL types in
    `GraphQL`), composed by the entry.
  - Tests: a folder per module and feature, mirroring what they test.
  - Namespaces: the namespace of a type is its folder, in every project, the domain included
    (`Projects.Domain.Aggregates.Projects.Events`); `GlobalUsings.cs` carries what most files need. An
    invariant's file is the exception, since a partial has its class's namespace. After moving an entity
    class, replace its full name in the EF snapshot and the migrations' designer files by hand (no new
    migration: the tables did not change), and never derive a stored or sent name from a namespace.

  Full page: `modules.md`, "Folders inside the layers".

## Integration events

A domain event is the module's own and uses its types. An integration event is a published contract
other modules deploy against, written in primitives and published ids. Full page:
`https://dylanstechstack.github.io/DDDToolkit/docs/integration-events.md`.

The contract, in the publishing module's contracts project:

```csharp
[IntegrationEvent]                    // published as "ordering.order-confirmed", version 1 from the V1 suffix
public sealed record OrderConfirmedV1(OrderId OrderId, string City, string PostalCode);
```

How a domain event becomes it, next to the aggregate that raises the domain event:

```csharp
public sealed class PublishOrderConfirmed : IOutboundIntegrationEvent<OrderConfirmed, OrderConfirmedV1>
{
    public ValueTask<OrderConfirmedV1?> CreateAsync(OrderConfirmed confirmed, CancellationToken cancellationToken)
        => new(new OrderConfirmedV1(confirmed.OrderId, confirmed.ShipTo.City, confirmed.ShipTo.PostalCode));
}
```

Several domain events that become one contract share an interface with the members the contract needs. The class
lists the three-argument form once per event and writes one method:

```csharp
public sealed class PublishProductPrice
    : IOutboundIntegrationEvent<ProductListed, IProductPriceEvent, ProductPricedV1>,
      IOutboundIntegrationEvent<ProductPriceChanged, IProductPriceEvent, ProductPricedV1>
{
    public ValueTask<ProductPricedV1?> CreateAsync(IProductPriceEvent priced, CancellationToken cancellationToken)
        => new(new ProductPricedV1(priced.Sku, priced.Price.Amount, priced.Price.Currency));
}
```

Only the listed events become the contract.

One domain event can become several contracts, for example `OrderPlacedV1` for Inventory and `PaymentRequestedV1` for
Payments. Write one class per contract:

```csharp
public sealed class PublishPaymentRequested : IOutboundIntegrationEvent<OrderPlaced, PaymentRequestedV1>
{
    public ValueTask<PaymentRequestedV1?> CreateAsync(OrderPlaced placed, CancellationToken cancellationToken)
        => new(new PaymentRequestedV1(placed.OrderId, placed.Total.Amount, placed.Total.Currency));
}
```

Each contract is a message with its own `MessageId`, and a contract that fails does not stop the others. The contracts of
one event need different published names, so `OrderPlacedV1` and `OrderPlacedV2` for one event throw at start-up.
Do not raise a second domain event only to publish a second contract.

Returning `null` skips that occurrence. The generated `Add{Module}IntegrationEvents()` on the outbox
registers the class; a domain event with no outbound class is published as it stands.

The consuming module handles the contract, never the other module's domain event:

```csharp
[IntegrationEventConsumer("shipping.booker")]           // the inbox keys on this name: keep it stable
public sealed class BookShipment(ShippingContext context) : IIntegrationEventHandler<OrderConfirmedV1>
{
    public Task HandleAsync(OrderConfirmedV1 contract, IntegrationEventMessage message, CancellationToken cancellationToken)
    {
        context.Shipments.Add(new Shipment(ShipmentId.Create(), contract.OrderId, message.OccurredAt));
        return Task.CompletedTask;                       // no SaveChanges: the inbox saves it with its own row
    }
}
```

```csharp
using Shipping.IntegrationEvents;                        // generated

services.AddDDDToolkitEntityFramework(options =>
    options.MapIntegrationEvents(contracts => contracts.AddShippingIntegrationEvents()));
services.AddModuleIntegrationEvents<ShippingContext>(module => module.AddShippingIntegrationEvents());

// ShippingContext
protected override void OnModelCreating(ModelBuilder modelBuilder)
    => modelBuilder.AddDomainEventInbox(Database, schema: Schema);
```

- Handler constructors take services from the container. The generated registration builds them with
  `new`; one it cannot build is DDD00033.
- Delivery is at least once; the inbox makes a handler run once per message and consumer.
- Never change a published contract. Breaking the payload means a new record whose suffix is the new
  version (`OrderConfirmedV2`, same name, version 2), an upcaster from the old one, and keeping the old
  record.
- Out of the process (pgmq, Wolverine, MassTransit, a custom sink): `transports.md`. To GraphQL
  subscribers: `graphql.md`.
