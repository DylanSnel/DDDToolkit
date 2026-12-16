---
name: dddtoolkit
description: Write, review and fix .NET domain code built on DDDToolkit, the source generators behind [AggregateRoot<T>], [Entity<T>], [EntityId<T>], [ValueObject] and [SingleValueObject<T>]. Use when a project references a DDDToolkit package; when code uses those attributes, IInvariant<T>, DomainEvent, [assembly: Module], [ModuleContract] or [IntegrationEvent]; when a build reports a DDD000xx diagnostic; or when modelling aggregates, value objects, identifiers, invariants, domain events, module boundaries, their Entity Framework persistence, a supporting domain such as Tenancy (tenants, seats, roles, permission keys) or a HotChocolate GraphQL schema in such a project.
---

# DDDToolkit

DDDToolkit is a set of Roslyn source generators and analyzers for domain-driven design in .NET. You put
an attribute on a `partial` type. While the project compiles, the generator writes the rest: the base
class, constructors, equality, identifier plumbing, backing fields for collections, invariant checks,
Entity Framework converters and GraphQL bindings. Nothing runs by reflection.

Three consequences for how you work:

1. **Write the declaration, not what the generator writes.** No base class on an entity, no `Id`
   property, no equality members, no backing field for a collection, no value converters, no
   Entity Framework configuration for owned types or value objects. Writing them yourself collides with
   the generated members (CS0102, CS0111) or the generated base class (CS0263).
2. **Every declaration is `partial`**, and the kind of type is fixed: a record for identifiers and value
   objects, a class for entities and aggregate roots.
3. **The build is the feedback loop.** A misused attribute reports a diagnostic whose id starts with
   `DDD`, and nothing is generated for that type. The errors that follow it (no `Id`, no `_lines`, no
   `base(id)`) are the same mistake, so fix the DDD diagnostic first. Every id, what it means and the
   fix: [references/diagnostics.md](references/diagnostics.md).

## Before writing code

- Read the project files for which DDDToolkit packages are referenced, and use only their APIs. Each
  integration is a package of its own that brings its own generator: `DylansTechStack.DDD` (core, always),
  `DylansTechStack.DDD.EntityFramework`, `.FluentValidation`, `.HotChocolate`, `.Localization`,
  `.Testing`, `.Messaging.*`, `.EntityFramework.Postgres`, `.EntityFramework.Supabase`, `.Auth.Supabase.*`.
  The packages are `DylansTechStack.DDD.*` and their namespaces are `DTS.DDD.*`: the package
  `DylansTechStack.DDD.EntityFramework` holds `DTS.DDD.EntityFramework`. Add packages by their id.
- A contracts project that must carry no runtime references `DTS.DDD.Abstractions` and
  `DTS.DDD.Analyzers` without `DylansTechStack.DDD`. That is supported: the generators run there, and the
  Analyzers package is what makes `<DDD_Module>` visible to them. Do not restrict that reference with
  `ExcludeAssets` or `IncludeAssets="analyzers"` (DDD00014).
- Follow the layout the solution already has for aggregates, invariants, events and handlers.
- When unsure what the generator produced, read it: go to definition on a generated member, or set
  `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` and look under `obj/` after a build.
  Do not guess at generated members.

Namespaces:

| Namespace | Holds |
|---|---|
| `DTS.DDD.Abstractions.Attributes` | every attribute: `[EntityId<T>]`, `[ValueObject]`, `[AggregateRoot<T>]`, `[DontCompare]`, `[Module]`, ... |
| `DTS.DDD.BaseTypes` | `DomainEvent`, `DomainEventClock` |
| `DTS.DDD.Invariants` | `IInvariant<T>`, `InvariantFailure`, `InvariantViolation` |
| `DTS.DDD.Validation` | `ValidationErrorBuilder`, `ValidationError`, `TryToValid`, `Prefixed`, `ToErrorDictionary` |
| `DTS.DDD.Exceptions` | `ConcurrencyConflictException`, `InvariantViolationException`, `InvalidValueObjectException` |
| `DTS.DDD.Abstractions.Access` | `ICurrentUser`, who the current work runs as (`Id`, `IsAuthenticated`, after which the compiler knows `Id` has a value, `IsSystem`, `SystemScope`, `Role`, `FindClaim(path)`, and `RequireId()`, the id in a handler behind `[SignedIn]`, which writes no check of its own, and `access.not-signed-in` for anyone else; it only answers, and `AccessManager` begins); `IRowUser`, the parameter of a `[RowAccess]` rule (`Id`, `IsAuthenticated`, `Role`, `FindClaim(path)`, and the questions only the database answers as extension methods, so none of them compiles on `ICurrentUser`; `RowUser.From(snapshot)` makes one for a test); `CurrentUserSnapshot`, that answer fixed at one moment (`FromClaims(claims)`, `System`, `Anonymous`); and `Sql.Call`/`Sql.Raw` |
| `DTS.DDD.Access` | `CurrentUser`, the toolkit's `ICurrentUser`, a singleton every registration that needs it adds (`services.AddCurrentUser()`), which answers a begun user first, then the host's `ICurrentUserSource`, then system work; `AccessManager`, registered beside it as a singleton, which code that begins work takes: `access.CurrentUser`, `access.BeginAs(userId)`, `access.BeginAs(snapshot)`, `access.BeginSystem(scope)` (the scope is required, and the row access rules hold the work), `access.BeginSystemBypassingRowAccess()` (system work past every row access rule, for the application's own bookkeeping; what the host answers where nothing was begun) and `access.BeginNone()`, each until its result is disposed (a supporting domain's manager derives from it, Tenancy's `TenancyAccessManager`, whose `BeginSystem(scope)` is outside every tenant, and whose `BeginSystem()` begins Tenancy's own scope, `tenancy`); `services.RequireExplicitCurrentUser()` makes it throw `NoCurrentUserException` instead of answering system work. And who may send a request: `IRequireAccess`, the attributes a request states it with (`[AllowAnonymous]`, `[SignedIn]`, `[RequiresPermission(permission)]` for a permission without a marker, a package's permission marker on the member where the permission is held (`[AtUnit(permission)]`, `[OnResource(permission)]`; a request requires every marker on it), `[OrOwn]` on the member for the caller's own or the request's only permission (`[OrOwn<TResource>]` beside several permissions), `[Own]` on the member for the caller's own alone (it states `[OwnOnly]`, which may also be written on the request); stacked attributes all hold, `AccessRequirement.All` in the order written, a derived request's after its base's; which the generator turns into `RequiredAccess` in the module's partial `[AccessRequests]` interface; one on that interface itself, `[AccessRequests, InTenant]`, is the module's default for a request that states none, on its own generated line, never stacked onto a request's own, and never `[AllowAnonymous]`, a queries-only one or `[OwnOnly]` (DDD00089); `[AllowAnonymous]` beside another is DDD00079; in a file that imports ASP.NET Core's or HotChocolate's `AllowAnonymous` too, write `[DTS.DDD.Access.AllowAnonymous]` or alias it), `AccessRequirement` (the core's `AllowAnonymous()`, `SignedIn()` and `Own(value)`, which `CurrentUserAccessCheck` decides in every module, and `All(...)`/`Any(...)`, which the set of checks decides case by case: `All` refuses with the first failing case's reason, `Any` with one `access.refused` whose `Reasons` argument lists each case's; what a case's check keeps is kept only once the whole combination let the caller through; beside `[OnResource]` the caller's own way through still sees the resource, `MemberAccess.Sees`, which compares the version and keeps the hold, and the generated member service saves a change to the caller's own place as the resource's own work, for the request whose check read the resource; what the caller's own value of a type is says an `IOwnedByCurrentUser<T>`, the core's for a `Guid`, Tenancy's for its seat id, an application's own registered with `services.AddOwnedByCurrentUser<T, THandle>()`; each way of an `Any` onto the application's own table needs a row rule of its own; system work is no requirement but a scope, `access.BeginSystem(scope)`, begun around the work, and `user.RequireSystemWork()` refuses everyone but that begun work after the access check, `access.system-only`), `IAccessCheck`, `AccessChecks<TRequests>` (`RequireAsync`, then the handler inside `BeginWork(request, isQuery)`, the work a check that is `IBeginsWork` begins: Tenancy's operator work for an `[Operator]` command, nothing for a query), `Checked<T>` (an answer a check worked out, kept for the code after it), `RequestInHand` (the request whose checks let it through, in the flow its handler and save run in, with the requirement it passed; `StillPassesAsync()` asks its check again); a handler acts on its request and takes nothing from the check; `[AccessRequests]` on a module's request interface has the pipeline behaviors of the toolkit's mediator written that ask the checks (one for requests, one for stream queries) |

## Identifiers

```csharp
[EntityId<Guid>("ORD")]                          // the prefix is optional: ToString() gives "ORD_0199..."
public readonly partial record struct OrderId;
```

- Use `readonly partial record struct`. The record class form, `partial record OrderId`, is only for an
  id that needs inheritance or an always-valid twin, which is rare.
- Generated: `Value`, a public constructor `new OrderId(guid)`, `Empty` and `IsEmpty`, `Parse` and
  `TryParse` (prefix optional), `IParsable<T>` (so minimal API route binding works), `IComparable<T>`,
  explicit conversions to and from the raw value, and a System.Text.Json converter that writes the bare
  value. Do not add implicit conversions: they undo the type safety.
- Make a new id in code, before the save, with `OrderId.Create()`: for a `Guid` the generator writes it, a version 7
  `Guid` (index friendly, as `CreateSequential()`), and implements `ICreatableEntityId<OrderId>` with it, so code that
  is generic over ids calls `TId.Create()`. `CreateUnique()` makes a random one. An id over a `long` or a `string`
  has no `Create()` until its partial declaration declares one, which a package that makes its ids, Tenancy, asks
  for ([DDD00067](references/diagnostics.md)); construct other ids with the constructor. The database never makes an id.
- A struct id cannot be null, and `default` is `Empty`. Guard with `IsEmpty`; use `OrderId?` for an
  optional id.
- The raw type is a value type or `string` ([DDD00008](references/diagnostics.md)).
- Short form: `[AggregateRoot<Guid>("ORD")]` or `[Entity<Guid>("LINE")]` on the entity also generates
  `OrderId` or `OrderLineId` (entity name plus `Id`, same namespace). Use it for an id nobody outside the
  aggregate names. Declare the id explicitly when other aggregates, modules, DTOs or APIs use it. A type
  of the generated name that already exists is DDD00007.
- The record class form has protected constructors: add `public static CustomerId Create(Guid value) => new(value);`.

## Value objects

```csharp
[SingleValueObject<string>(ColumnLength: MaxLength)]    // ColumnLength only matters with Entity Framework
public partial record EmailAddress
{
    public const int MaxLength = 255;

    public static EmailAddress Create(string value) => new(value);     // generated constructors are protected

    protected override void Validate(ValidationErrorBuilder errors)
    {
        if (!Value.Contains('@'))
        {
            // message, property name, code (what callers branch on), attempted value
            errors.Add("An email address needs an @.", nameof(Value), "NoAtSign", Value);
        }
    }
}

[ValueObject]
public partial record Money(decimal Amount, string Currency);   // positional: properties are generated

[ValueObject]
public partial record Address
{
    public Address(string street, string city) => (Street, City) = (street, city);

    [JsonInclude] public string Street { get; protected init; }
    [JsonInclude] public string City { get; protected init; }
}
```

- A `partial record`, never a class or struct (DDD00001), never `sealed` (DDD00013): the generator
  derives the always-valid twin `Valid<Name>` from it.
- Properties you declare are `{ get; protected init; }` (DDD00010, DDD00011; a code fix exists). Put
  `[JsonInclude]` on them when the value object goes through System.Text.Json, for example inside a
  domain event stored in the outbox. Without it they deserialize as defaults. Positional records get it
  generated.
- Equality covers every property. Leave one out with `[DontCompare]` (`[property: DontCompare]` on a
  positional parameter). `[Internal]` also keeps a member out of Entity Framework, Newtonsoft JSON and
  the GraphQL schema.
- Validation: override `Validate(ValidationErrorBuilder errors)` to say what is wrong, or
  `bool Validate()` for a plain yes or no. With `DTS.DDD.FluentValidation` referenced, write the rules
  in a nested `partial class Validator { public Validator() => RuleFor(x => x.Value).EmailAddress(); }`
  instead. Validation is synchronous and sees one value object only.
- An invalid instance may exist; `IsValid` says whether it is. The twin (`ValidEmailAddress`,
  `ValidMoney`) can only hold a value that passed. Take the twin where a method needs a checked value:
  `public Order(OrderId id, ValidAddress shipTo)`.
- Getting the twin:
  - `ToValid()` throws `InvalidValueObjectException`. Use it where an invalid value is a bug.
  - `TryToValid(out var valid, out var errors)` never throws. Use it for input from outside. For a whole
    request, gather `errors.Prefixed("shipTo")` into one list and return
    `Results.ValidationProblem(errors.ToErrorDictionary())`.
- A single value object's `ToString()` is the record's, listing its validation state too. Print
  `email.Value`.
- Change a value with the generated `money.With(amount: 12.50m)`. A `with { }` expression only compiles
  inside the type (CS0272). That is intended, so do not widen the setters to make `with` work.
- A handler answers with `Result<T>` of `DTS.DDD.Results` (`ICommand<Result<T>>`) and returns an error record
  (`InvalidError`, `NotPermittedError`, `NotFoundError`, `ConflictError`, `UnexpectedError`) instead of throwing.
  The mediator turns a thrown refusal or invalid value object into a failed result. See `docs/results.md`.

## Entities and aggregates

```csharp
[AggregateRoot<OrderId>]
public partial class Order
{
    public Order(OrderId id, CustomerId customer, ValidAddress shipTo) : base(id)
    {
        Customer = customer;
        ShipTo = shipTo;
        Status = OrderStatus.Draft;
        RaiseDomainEvent(new OrderPlaced(id, customer));
    }

    public CustomerId Customer { get; private set; }         // another aggregate: hold its id

    public Address ShipTo { get; private set; }

    public OrderStatus Status { get; private set; }

    public partial IReadOnlyList<OrderLine> Lines { get; }   // the generator writes _lines and the view

    public void AddLine(ProductId product, int quantity)
    {
        if (Status != OrderStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft order takes new lines.");
        }

        _lines.Add(new OrderLine(OrderLineId.Create(), product, quantity));
        RaiseDomainEvent(new LineAdded(Id, product, quantity));
    }
}

[Entity<Guid>("LINE")]                                         // also generates OrderLineId
public partial class OrderLine
{
    public OrderLine(OrderLineId id, ProductId product, int quantity) : base(id)
        => (Product, Quantity) = (product, quantity);

    public ProductId Product { get; private set; }

    public int Quantity { get; private set; }
}
```

- A `partial class` (DDD00002, DDD00005), not generic (DDD00006). `[AggregateRoot<T>]` for what is
  loaded, saved and referenced from elsewhere; `[Entity<T>]` for a child that only exists inside one
  aggregate. Never both (DDD00009).
- Do not declare a base class: the generator writes `AggregateRoot<OrderId>` or `Entity<OrderLineId>`,
  and a second one is CS0263. Share behaviour through an interface instead. The generator also writes
  the protected parameterless constructor Entity Framework and serializers use; your constructor calls
  `: base(id)`.
- Setters are private. State changes through methods on the root, which check the rules; a child is
  changed through its root.
- Collections: declare `public partial IReadOnlyList<T> Name { get; }` (or `IReadOnlyCollection<T>`,
  `IEnumerable<T>`, `IReadOnlySet<T>`), get-only (DDD00020). Mutate the generated field inside the
  entity: `Lines` gives `_lines`, `OrderLines` gives `_orderLines`. Do not declare the field. With
  Entity Framework, a set of primitives cannot be mapped; use `IReadOnlyList<string>`.
- A computed property that returns entities, such as `IEnumerable<OrderLine> OpenLines => _lines.Where(...)`,
  is a navigation to Entity Framework and fails the first save ("Collection navigations must implement
  'ICollection<>'"). Make it a method, or mark it `[Internal]`, which keeps it out of the model.
- Reference another aggregate by its id, never the object (DDD00021). The one allowed reference is a
  child pointing back at the root that owns it.
- Equality compares ids. Every root has a `long Version` for optimistic concurrency; do not add another.
- There are no audit fields (`CreatedAt`, `UpdatedBy`) and no soft delete, on purpose. A fact the
  domain uses is an ordinary property set by the method that does the thing; row bookkeeping belongs in
  Entity Framework shadow properties and an interceptor of your own.

## Invariants

An invariant is a rule about the state of the whole aggregate, not about input. There are two shapes,
and one entity may use both.

The seam, the default for a small rule:

```csharp
public partial class Order
{
    partial void CheckInvariants()                // exactly this: partial void, no access modifier
    {
        if (_lines.Select(line => line.Product).Distinct().Count() != _lines.Count)
        {
            throw InvariantViolation("An order may not name the same product on two lines.");
        }
    }
}
```

A named rule, when it deserves a name, a code a caller branches on, or a test of its own:

```csharp
public partial class Order                                     // e.g. Invariants/MustHaveLines.cs
{
    public sealed class MustHaveLines : IInvariant<Order>      // nested in the entity it is about
    {
        public const string ViolationCode = "ORDER_HAS_NO_LINES";

        public string Code => ViolationCode;

        public InvariantFailure? Check(Order order)            // null means the rule holds
            => order.Status != OrderStatus.Draft && order._lines.Count == 0
                ? "A placed order must have at least one line."
                : null;
    }
}
```

- A named rule is nested in the entity it checks (DDD00024), is about that entity (DDD00025), has a
  code no other rule of that entity has (DDD00026), is stateless and has an accessible parameterless
  constructor (DDD00027). Attach values for translation with
  `new InvariantFailure("...").With("CreditLimit", limit)`.
- Nothing checks invariants while a method runs. They are checked when asked:
  `order.GetInvariantViolations()` returns `IReadOnlyList<InvariantViolation>` (each with `Code`,
  `Message`, `EntityType`, `EntityId`) without throwing, `order.EnsureInvariants()` throws
  `InvariantViolationException`, and with Entity Framework every `SaveChanges` runs the check on what
  it writes, so a broken aggregate is never stored. Asking the root covers every child in its
  collections as well.
- So a command that must be refused needs a guard in its method too: check, throw, and only then
  change state or raise an event. The invariant is the rule that holds whichever method ran; the guard
  is what makes the method refuse cleanly, with nothing raised and nothing changed.
- Do not call `child.EnsureInvariants()` from the root's seam; the generated walk already asks every
  child. A rule about how children relate to each other belongs in the root.
- Branch on `Code`, never on the message. Violations from a seam all carry `InvariantViolation.SeamCode`.
- A rule across two aggregates cannot be an invariant: either they are one aggregate, or the rule is
  eventually consistent and a handler of a domain event checks it and reacts.
- An `InvariantViolationException` in production is a bug in an aggregate method, not a message for a
  user. A handler can ask `GetInvariantViolations()` after acting and before saving, and answer with
  the codes; the aggregate it acted on is then broken, so it must not be saved or reused.

## Domain events

```csharp
public sealed record OrderCancelled(OrderId OrderId, string Reason) : DomainEvent;   // stored as "ordering.order-cancelled"
```

- An ordinary `sealed record` deriving from `DomainEvent`, with no attribute required and no `partial`.
  `EventId` and `OccurredAt` come from the base.
- Its stored and published name is a convention: the module, from `<DDD_Module>Ordering</DDD_Module>` or
  `[assembly: Module("Ordering")]`, and the class name, both in kebab case (`order-cancelled` without a
  module). A class name ending in `V` and a number is that version: `OrderPlacedV2` is version 2 of
  `ordering.order-placed`. Do not write names by hand.
- Renaming a class changes its name, so pin the old one when the event has been stored or published:
  `[DomainEventName("ordering.order-cancelled")]` on a domain event,
  `[IntegrationEvent("ordering.order-cancelled")]` on a contract. The generated `{Module}EventNames`
  class holds every name as a constant (`OrderingEventNames.OrderCancelled`) for topic bindings, tests
  and logs, but not for the event's own attribute. Name clashes and bad version suffixes are
  DDD00034 to DDD00037.
- Only an aggregate root raises, with `RaiseDomainEvent(...)` from its own methods (it is protected).
  Children have no events; their root raises. Raise after the change, not before a check that can
  still throw.
- Do not drain or clear events in application code: the Entity Framework integration takes them during
  the save. `order.DomainEvents` is a read-only view.
- With Entity Framework, an aggregate with pending events refuses to save until a delivery mode is
  configured; see [references/persistence-and-modules.md](references/persistence-and-modules.md).

## Testing

With `DTS.DDD.Testing` in the test project (`using DTS.DDD.Testing;`; it brings no test framework):

```csharp
AggregateScenario.Given(order)
    .When(o => o.Cancel("out of stock"))
    .RaisedExactly<OrderCancelled>();

AggregateScenario.Given(order)
    .WhenThrows<InvalidOperationException>(o => o.AddLine(product, 1));   // and asserts nothing was raised

var scenario = AggregateScenario.Given(Draft());               // several steps: keep the scenario
scenario.When(o => o.AddLine(product, 2)).RaisedExactly<LineAdded>();
Assert.Single(scenario.Subject.Lines);                         // Subject is on the scenario, not on what When returns

Assert.Single(order.GetInvariantViolations(), v => v.Code == Order.MustHaveLines.ViolationCode);
```

- `Given` returns an `AggregateScenario<T>`, with `Subject` (the aggregate), `When`, `WhenThrows`,
  `WhenAsync`, `WhenThrowsAsync`, `PendingEvents` and `IgnorePendingEvents()`. `When` returns
  `RaisedEvents`, the batch of events that call raised, and the assertions are on it.
- `Given` takes an aggregate built with its real constructor and methods. There is no event replay.
- Assertions on the batch: `RaisedExactly<T>()`, `Raised<T>()`, `Raised(expected)` (compares the
  payload, never `EventId` or `OccurredAt`), `RaisedNo<T>()`, `RaisedNothing()`, `SingleEvent<T>()`,
  `EventsOf<T>()`. They throw `AggregateAssertionException`. Assertions on state and invariants use the
  project's own test framework; the kit adds none.
- To assert on event timestamps: `using var clock = DomainEventClock.Use(timeProvider);`.

## Persistence, event delivery and modules

Wiring Entity Framework, choosing in-process dispatch or the outbox, declaring modules and publishing or
consuming integration events: [references/persistence-and-modules.md](references/persistence-and-modules.md).
The mistakes it prevents most often:

- `UseDDDToolkit(services)` takes the provider the registration's callback hands it,
  `AddDbContext((services, options) => ...)` or a pool's, never one built or kept by hand. A pool hands it
  the root provider, and `AddScopedFromPool<TContext>()` binds each rental to the scope that rents it.
- `UseDDDToolkit` is the one call per context: it adds the toolkit's interceptors and what the registered
  packages bring, row level security on Postgres and Tenancy's save check, each in its place, the save check
  last. Do not write `UseSupabaseRowLevelSecurity` or `UseTenancy` next to it. A context that should do without
  a part, one that runs as the login role, takes `UseDDDToolkitCore` and the `Use...` calls it does want; a
  context whose model keeps rows to a tenant is refused at its first save without Tenancy's save check, so a
  host whose classes mark their tenant `[OfTenant]` (or that uses `ScopeToTenant`) registers `AddTenancy`. The one call after it is Membership's expert hold,
  `.UseMemberHolds(services)`, and only on a context the host wants every save of a resource with members held to
  its request's check; without it the default path holds the change (`ExpectVersion`).
- `ConfigureConventions` calls `AddDDDToolkitConventions()` and one generated `Add{Module}Converters()`
  per module, plus one per assembly that is no module and declares identifiers or single value objects.
  The conventions map a package's markers on the domain classes (Tenancy's `[OfTenant]`, Membership's member and
  role templates) with no line per class; a marked class whose package's Entity Framework assembly the context's
  project lacks refuses the model, naming the assembly to reference.
  Only a project that references Entity Framework gets the method. A module's projects without it
  (domain, contracts) get none: the method of the module's project that holds the context registers
  their ids, and the published ids of other modules, itself.
- A package's registration closed over the module's classes, such as `modelBuilder.AddTenancy()`, is
  generated into the module's project that holds the context, and into no project above it: an API project
  that composes the module calls that project's own public registration, not the generated one.
- Child entities, value objects and collections need no mapping code, and child entities get no `DbSet`.
- A module never holds another module's entity (DDD00023) or names what it does not publish (DDD00022).

## Supporting domains, Tenancy and GraphQL

Tenants, seats, roles and who may do what on the Tenancy package, and how a module on it is laid out:
[references/tenancy.md](references/tenancy.md). A GraphQL schema with HotChocolate, in one module or
composed over several: [references/graphql.md](references/graphql.md). The mistakes they prevent most often:

- A class declared with a package's template (`[SeatAggregate<SeatId>]`) gets the package's rules first and
  adds its own. Its registrations (`modelBuilder.AddTenancy()`) are generated: do not write them by hand.
- Code takes Tenancy's services (`SeatService`, `RoleService`, ...) and `TenancyAccessManager` by those names,
  generated closed over the module's classes; a module that sees only Tenancy's ids writes
  `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]` once. Never write their type arguments.
- A module asks Tenancy inside its own query, `db.Tenancy().UnitsWhereIHold(permission)` as a subquery, and
  returns ids. The application's own seats and units, whole, and a role's name are asked of Tenancy's services,
  by id; a seat has no name of Tenancy's, only what the application keeps on its seat class.
- Whether a command may run is asked when it runs, by the service. A permission set only draws a screen.
- A request of the application's operators carries `[Operator]`; on a command the pipeline runs the handler as
  operator work, in the tenant of its `[ForTenant]` member, so the handler begins nothing itself.
- A role a tenant got from a starter role follows a starter role you change later only where the host calls
  `builder.Services.SyncStarterRoles()`, beside `RunStartupChecks()` and not among the checks. Without it a permission
  added to a starter role, or a module's new permissions, reach the tenants provisioned afterwards alone.
- Members and custom roles change only through the services Membership's generator writes, in the global
  namespace, named after the member class and the role class: `BoardMemberService` (`OpenAsync`, `AddAsync`,
  `GiveRoleAsync`, `TakeRoleAsync`, `RemoveAsync`, `LeaveAsync`, `NameOwnerAsync`, `ListAsync`) and
  `BoardRoleService` (`CreateStarterRolesAsync`, `RenameAsync`, `SetPermissionsAsync`, `ArchiveAsync`,
  `ListAsync`). A handler returns what the service returns. The resource writes no member-changing method; a guard
  goes in its `partial void OnChangingMembers()`, events in `OnMemberAdded` and the other hooks. The member service
  requires the permission marked `[On<T>(ManagesMembers = true)]` (`NamesOwner = true` to hand a resource on), and a
  role service the one the rules name, `Roles.Custom(managedWith: ...)`, held for the whole tenant with Tenancy.
  Without a `ManagesMembers` permission only system work changes the members, in the service and on Postgres.
- A row rule takes `IRowUser`, not `ICurrentUser`, and asks a resource with members by its id, which is all a module's
  contracts publish of it: `user.Sees<ProjectId>().Contains(row.ProjectId)`, `user.Holds<ProjectId>(permission)` and
  `user.FellowMembers<ProjectId, SeatId>()`. No rule names the SQL function: the Membership contribution says which of
  its functions answers. Tenancy's questions are asked of the user too, without type arguments where the module declares
  the classes or has the `[assembly: TenancyIds<...>]` line: `user.UnitsWhereIHold(permission)`, `user.CurrentSeatId()`.
- Tenancy's and Membership's SQL on Postgres comes with referencing their Postgres packages, from what the
  application marks: the catalogue `[TenancyCatalogue]`, the operators' token roles `[TenancyOperators]`, each
  resource's rules `[MembershipRules<TMember>]`. Never write a class derived from `TenancyRowAccessContribution`
  or `MembershipRowAccessContribution<T>`; `[assembly: UseRowAccessContribution]` lists only the application's
  own SQL, a module's trigger say, which the module offers with `[assembly: RowAccessContribution]` (DDD00069
  until the exporting project lists it). Marks in a library are public (DDD00070).
- In a module whose use cases are commands and queries, a route and a GraphQL resolver only send one.
  Neither decides who may do what, and neither takes a `DbContext`.
- A GraphQL type is `[ObjectType<T>]` over the application's own record, a list is paged by HotChocolate's
  own paging, and a nested list is a resolver behind a generated `[DataLoader]`.

## Further reading

Every page of the documentation is Markdown at `https://dylansnel.github.io/DDDToolkit/docs/<page>.md`,
and `https://dylansnel.github.io/DDDToolkit/llms.txt` lists them. Fetch the page when a task goes past
this skill:

| Task | Page |
|---|---|
| A whole module end to end, as a worked example | `getting-started` |
| What exactly is generated for a declaration | `generated-code` |
| Identifiers, value objects, entities in depth | `identifiers`, `value-objects`, `entities-and-aggregates` |
| Invariants, their two stages and their limits | `invariants` |
| Deciding what belongs in one aggregate | `aggregate-design` |
| Events, testing | `domain-events`, `testing` |
| Entity Framework mapping, concurrency, migrations | `entity-framework` |
| What the registrations check at start-up, `RunStartupChecks`, turning one off | `startup-checks` |
| Running queries as the caller, row access rules in C#, column rules | `row-level-security` |
| Tables keyed on more than the id (`[KeyPart]`) | `composite-keys` |
| In-process dispatch versus the outbox | `event-delivery` |
| Modules, contracts, integration events, versioning | `modules`, `module-contracts`, `integration-events` |
| What a request requires of its caller, access checks, the generated behavior | `access-requirements` |
| One request from its attribute to the rows: the generated line, the check that decides, the statement of the access check, the policies | `how-a-request-is-checked` |
| pgmq, Wolverine, MassTransit, a custom sink | `transports` |
| Tenants, the organization tree, seats and roles | `tenancy` |
| Access to a resource through its members, their roles and its owner | `membership/overview`, then its topic pages: `membership/resources-and-members`, `membership/permissions-and-roles`, `membership/checks-and-saves`, `membership/postgres`, `membership/beside-an-organization` |
| Extending a supporting domain's aggregate, or writing one (`[AggregateRootBase]`, templates) | `writing-a-supporting-domain` |
| GraphQL with HotChocolate, Fusion across modules | `graphql` |
| Value object rules as FluentValidation validators | `fluent-validation` |
| Failures in the reader's language | `localization` |
| Supabase migrations from Entity Framework | `supabase` |
| Upgrading from 2.x | `migrating-to-3` |
