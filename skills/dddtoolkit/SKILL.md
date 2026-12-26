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
  `.Testing`, `.Messaging.*`, `.EntityFramework.Postgres`, `.EntityFramework.Supabase`, `.Auth.Supabase.*`,
  `.AspNetCore.Bff`, `.AspNetCore.Bff.EntityFramework`, `.Storage`, `.Storage.Supabase`,
  `.HotChocolate.Fusion.InMemory`, `.NewtonSoft.Json`.
  The packages are `DylansTechStack.DDD.*`, and their namespaces are `DTS.DDD.*`. For example, the package
  `DylansTechStack.DDD.EntityFramework` holds `DTS.DDD.EntityFramework`. Add packages by their id.
- A contracts project that must carry no runtime references `DTS.DDD.Abstractions` and
  `DTS.DDD.Analyzers` without `DylansTechStack.DDD`. That is supported: the generators run there, and the
  Analyzers package is what makes `<DDD_Module>` visible to them. Do not restrict that reference with
  `ExcludeAssets` or `IncludeAssets="analyzers"` (DDD00014).
- Follow the layout the solution already has for aggregates, invariants, events and handlers.
- When unsure what the generator produced, read it: go to definition on a generated member, or set
  `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` and look under `obj/` after a build.
  Do not guess at generated members.
- A value without arguments that can be missing is a pair of properties. `X` returns the value and throws an
  `ErrorException` when the value is missing. `XOrNull` returns the value or `null`. For example,
  `CurrentTenant<TTenantId, TSeatId>` of DTS Pro has `Id` and `IdOrNull`, and `Seat` and `SeatOrNull`. Do not write a
  `RequireX()`, `FindX()` or `TryGetX(out ...)` member for such a value. A lookup with an argument, such as
  `FindClaim(path)`, stays a method.
- A string that the code uses in one place is written inline, for example the path in `app.MapGraphQL("/graphql")`.
  A `const` holds a string that two or more places use, so the places stay equal. A `const` that carries an
  attribute, such as a limit of a `[RateLimits]` class, stays a `const`. A list of values that change together, such
  as the colours of a mail theme, stays a class of constants.

Namespaces:

| Namespace | Holds |
|---|---|
| `DTS.DDD.Abstractions.Attributes` | every attribute: `[EntityId<T>]`, `[ValueObject]`, `[AggregateRoot<T>]`, `[DontCompare]`, `[Module]`, ... |
| `DTS.DDD.BaseTypes` | `DomainEvent`, `DomainEventClock` |
| `DTS.DDD.Invariants` | `IInvariant<T>`, `InvariantFailure`, `InvariantViolation` |
| `DTS.DDD.Validation` | `ValidationErrorBuilder`, `ValidationError`, `TryToValid`, `Prefixed`, `ToErrorDictionary` |
| `DTS.DDD.Exceptions` | `ConcurrencyConflictException`, `InvariantViolationException`, `InvalidValueObjectException` |
| `DTS.DDD.Abstractions.Access` | `ICurrentUser`, `IRowUser`, `CurrentUserSnapshot`, `Sql.Call`, `Sql.Raw` (see [Who the work runs as](#who-the-work-runs-as)) |
| `DTS.DDD.Access` | `CurrentUser`, `AccessManager`, the access attributes, `AccessRequirement`, `IAccessCheck`, `AccessChecks<TRequests>`, `Checked<T>`, `RequestInHand` (see [Who may send a request](#who-may-send-a-request)) |
| `DTS.DDD.Results` | `Result`, `Result<T>`, `Error` and its five kinds, `ErrorException`, `ErrorKind`, `Errors` (see [Results and errors](#results-and-errors)) |
| `DTS.DDD.Mediator` | `IResultCommand<T>`, `IResultQuery<T>`, `IResultCommandHandler<TCommand, T>`, `IResultQueryHandler<TQuery, T>` |
| `DTS.DDD.Storage` | `IObjectStorage` (with `GetInfoAsync` for size and content type, `WriteAsync` for a file that the server made, and `ReadRangeAsync` for a part of a large file), `StorageObject`, `StorageObjectInfo`, `SignedUpload`, `PngHeader`, `JpegHeader`, `ObjectStorageException` (package `DylansTechStack.DDD.Storage`) |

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
  positional parameter). `[Internal]` also keeps a member out of Entity Framework, the System.Text.Json
  JSON of `AddDDDToolkitConverters()`, Newtonsoft JSON and the GraphQL schema.
- Validation: override `Validate(ValidationErrorBuilder errors)` to say what is wrong, or
  `bool Validate()` for a plain yes or no. With `DTS.DDD.FluentValidation` referenced, write the rules
  in a nested `partial class Validator { public Validator() => RuleFor(x => x.Value).EmailAddress(); }`
  instead. Validation is synchronous and sees one value object only.
- A value object is invalid when a value object in one of its properties is invalid. The generator writes that check,
  also without a `Validator`. A hand-written `Validate(ValidationErrorBuilder)` or the package `DTS.DDD.FluentValidation`
  turns the generated check off.
- An invalid instance may exist; `IsValid` says whether it is. The twin (`ValidEmailAddress`,
  `ValidMoney`) can only hold a value that passed. Take the twin where a method needs a checked value:
  `public Order(OrderId id, ValidAddress shipTo)`.
- Getting the twin:
  - `ToValid()` throws `InvalidValueObjectException`. Use it where an invalid value is a bug.
  - `ToValidResult()` returns `Result<TValid>`: the twin, or `Validation.Value-Invalid` with the failures. A request
    handler uses it for input from outside and returns `result.Error`.
  - `TryToValid(out var valid, out var errors)` never throws. Use it for input from outside. For a whole
    request, gather `errors.Prefixed("shipTo")` into one list and return
    `Results.ValidationProblem(errors.ToErrorDictionary())`.
- A plain value and its twin are never equal. For example, `Email == email` is false for a loaded `EmailAddress` and
  a `ValidEmailAddress` with the same `Value`. Write `Email?.Value == email.Value`, or compare the components. Diagnostic
  DDD00131 warns about the comparison.
- A single value object's `ToString()` is the record's, listing its validation state too. Print
  `email.Value`.
- Change a value with the generated `money.With(amount: 12.50m)`. A `with { }` expression only compiles
  inside the type (CS0272). That is intended, so do not widen the setters to make `with` work.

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

## Who the work runs as

`ICurrentUser` returns who the current work runs as. `AccessManager` begins work as someone.

- `ICurrentUser` has `Id`, `IdOrNull`, `Subject`, `Email`, `IsAuthenticated`, `IsSystem`, `SystemScope`, `Role` and
  `FindClaim(path)`.
- `ICurrentUser.Id` throws `Access.NotSignedIn` for a caller without an id. `ICurrentUser.IdOrNull` returns `null`.
- `Subject` is the `sub` claim as text. `Id` is that `sub` when it is a uuid. A `sub` such as `auth0|64f1c2` gives the
  name-based uuid of `SubjectIds.From(sub)`, so the user still counts as signed in.
- An application marks its user id with `[UserId]` beside `[EntityId<Guid>]` or `[EntityId<string>]`. The generator
  writes the extension properties `user.UserId` and `user.UserIdOrNull` for an id named `UserId`, and `[Own]`, `[OrOwn]` and `[Owner]`
  compare the id with no registration. One project marks one id (DDD00126).
- After `user.IsAuthenticated` is true, the compiler knows that `user.IdOrNull` has a value.
- A handler behind `[SignedIn]` reads the caller's id with `user.Id` and writes no check of its own.
- `ICurrentUser` only returns the user. Code that begins work as someone takes `AccessManager`.
- `CurrentUser` is the toolkit's `ICurrentUser`. It is a singleton, and every registration that needs it adds it with
  `services.AddCurrentUser()`. It returns a begun user first, then the host's `ICurrentUserSource`, then system work.
- `services.RequireExplicitCurrentUser()` makes `CurrentUser` throw `NoCurrentUserException` where it would return
  system work.
- `AccessManager` is a singleton next to `CurrentUser`. Each of these calls begins work until its result is disposed:
  - `access.BeginAs(userId)` and `access.BeginAs(snapshot)` begin work as a user.
  - `access.BeginSystem(scope)` begins system work. The scope is required, and the row access rules apply to the work.
  - `access.BeginSystemBypassingRowAccess()` begins system work that no row access rule limits, for the application's
    bookkeeping. The host returns this where nothing was begun.
  - `access.BeginNone()` begins work as nobody.
  - `access.CurrentUser` returns the current user.
- A supporting domain derives its manager from `AccessManager`. Tenancy has `TenancyAccessManager`. Its
  `BeginSystem(scope)` is outside every tenant, and its `BeginSystem()` begins Tenancy's scope `tenancy`.
- `CurrentUserSnapshot` holds the user at one moment: `FromClaims(claims)`, `System` and `Anonymous`.
- A `[RowAccess]` rule takes an `IRowUser`, with `Id`, `IsAuthenticated`, `Role`, `Subject` and `FindClaim(path)`. A
  rule about a `[UserId]` over a `string` compares with `user.Subject`: `note.Author.Value == user.Subject`. The questions
  that only the database answers are extension methods on `IRowUser`, so they do not compile on `ICurrentUser`.
  `RowUser.From(snapshot)` makes an `IRowUser` for a test.

## Who may send a request

A request states who may send it with attributes. The generator turns them into `RequiredAccess` in the module's
partial `[AccessRequests]` interface. `[AccessRequests]` also makes the generator write the pipeline behaviors of the
toolkit's mediator that ask the checks: one for requests and one for stream queries. A handler acts on its request
and takes nothing from the check. Do not write an access check in a handler.

| The request requires | Attribute |
|---|---|
| anyone, also a caller who did not sign in | `[AllowAnonymous]` |
| a signed-in user | `[SignedIn]` |
| a permission without a marker | `[RequiresPermission(permission)]` |
| a permission at the place the member names | a package's permission marker on the member: `[AtUnit(permission)]`, `[OnResource(permission)]` |
| a permission at one unit or more, or on one resource or more | a package's attribute on the request: `[AtAnyUnit(permission)]`, `[OnAnyResource<TResourceId>(permission)]` |
| the caller's own value, or the request's only permission | `[OrOwn]` on the member |
| the caller's own value, or one of several permissions | `[OrOwn<TResource>]` on the member |
| the caller's own value only | `[Own]` on the member. `[OwnOnly]` on the request is optional. |
| an operator of the application | `[Operator]`, with `[ForTenant]` on the tenant the request names |

- Use `[Own]` and `[OrOwn]` for "the caller's own". A handler that compares `user.Id` or the caller's
  seat with a member of the request by hand repeats what the check does, and gets the suggestion DDD00120. Example:
  `public sealed record CloseAccount([Own] UserId User) : IAccountsRequest;`.
- An `IOwnedByCurrentUser<T>` returns the caller's own value of a type. The core has one for a `Guid` and for an id
  marked `[UserId]`, and Tenancy has one for its seat id. Do not write one for the user id: mark the id `[UserId]`. For
  another type, an application registers its own with `services.AddOwnedByCurrentUser<T, THandle>()`.
- A request requires every attribute and every marker on it. Stacked attributes give `AccessRequirement.All` in the
  order written. A derived request's attributes come after those of its base.
- `[AccessRequests, InTenant]` on the interface is the module's default for a request that states nothing. The
  default goes on its own generated line and is never added to a request's own attributes. The default cannot be
  `[AllowAnonymous]`, a queries-only attribute or `[OwnOnly]` (DDD00089).
- `[AllowAnonymous]` next to another attribute is DDD00079. In a file that also imports the `AllowAnonymous` of
  ASP.NET Core or HotChocolate, write `[DTS.DDD.Access.AllowAnonymous]` or use an alias.
- `AccessRequirement` holds the cases. `CurrentUserAccessCheck` decides `AllowAnonymous()`, `SignedIn()` and
  `Own(value)` in every module. The set of checks decides `All(...)` and `Any(...)` case by case.
  - `All` refuses with the reason of the first case that fails.
  - `Any` refuses with one `Access.Refused`. Its `Reasons` argument lists the reason of each case.
  - What the check of a case keeps is kept only after the whole combination let the caller through.
- Next to `[OnResource]`, the caller's own way through still needs to see the resource (`MemberAccess.Sees`).
  `MemberAccess.Sees` compares the version and keeps the hold. The generated member service saves a change to the
  caller's own place as work of the resource, for the request whose check read the resource.
- Each way of an `Any` onto the application's table needs a row rule of its own.
- System work is a scope that trusted code begins with `access.BeginSystem(scope)`. No attribute requires system work.
  `user.RequireSystemWork()` refuses everyone but begun system work after the access check, with `Access.SystemOnly`.
- `IAccessCheck` decides cases. `AccessChecks<TRequests>` runs `RequireAsync`, then runs the handler inside
  `BeginWork(request, isQuery)`. A check that is `IBeginsWork` begins work there: Tenancy begins operator work for an
  `[Operator]` command, and nothing for a query.
- `Checked<T>` holds an answer that a check worked out, for the code after it.
- `RequestInHand` holds the request that the checks let through, with the requirement it passed, in the flow where
  its handler and save run. `StillPassesAsync()` asks its check again.

## Rate limits

- A static class marked `[RateLimits]` lists the rate limits of the application. Each `public const string` is one
  limit, with one limiter attribute: `[FixedWindow(Permits, WindowSeconds)]`, `[SlidingWindow(Permits,
  WindowSeconds, Segments)]` or `[TokenBucket(Permits, PerSeconds, Burst)]`. The abstract base is `[RateLimit]`.
  `TrustedPermits` sets the number for a caller from a trusted network.
- `[RateLimited(HarborRateLimits.PublicLookup)]` on a request takes one permit per request that the mediator sends,
  so each alias of a GraphQL field counts. A signed-in caller counts per user id. A caller without a sign-in counts
  per IP address, an IPv6 address per /64 block. System work takes no permit.
- A caller without a permit gets `Access.RateLimited` (`ToolkitRefusals.RateLimited`, a `ConflictError`) with
  `RetryAfter` in whole seconds.
- `services.AddRequestRateLimits(typeof(HarborRateLimits))` registers the catalogue, the counters, the behavior and
  `ConfiguredTrustedNetworks`. Call it before the modules, so the behavior runs before the access check.
- A module registers the limits of its own requests with `services.AddRateLimitCatalogue(typeof(BerthsRateLimits))`
  in its registration. Start such a name with the module (`Berths.Booking`). The host keeps the HTTP limits.
- Configuration changes one limit under `RateLimits:<name>`, such as `RateLimits:public-lookup:Permits`.
  `RateLimits:TrustedNetworks` lists CIDR blocks. Register another `ITrustedNetworks` to read the networks elsewhere.
- `IClientAddress` gives the address. `AddSupabaseJwtBearer` registers the one that reads `RemoteIpAddress`, so a host
  behind a proxy runs `UseForwardedHeaders` first.
- For every HTTP request: `AddRateLimiter(options => options.UseCatalogueLimiter(anonymous: ..., signedIn: ...))`
  and `app.UseRateLimiter()` after `UseAuthentication()`. A caller over the limit gets 429 with `Retry-After`.
- A limit of its own for an endpoint, such as BFF sign-in: `options.AddCatalogueLimit(HarborRateLimits.SignIn)` and
  `app.MapSupabaseBff(signInLimit: HarborRateLimits.SignIn)`.
- Write a string as the argument and DDD00129 reports it. The counters live in the memory of one process.

## Traces and metrics

- The mediator starts an activity on the source `DTS.DDD` for each command, query and request, named after the type
  (`EditSeatProfileCommand`), with `dts.request.kind`. A failed `Result` or a refusal adds `dts.error.code` and leaves
  the status unset. Any other exception sets status Error and `error.type`.
- The histogram `dts.request.duration` (seconds) on the meter `DTS.DDD` has `dts.request.name`, `dts.request.kind`,
  `dts.request.outcome` (`ok`, `failed`, `canceled`, `fault`) and `dts.error.code`. It has no tenant or user.
- `DtsTelemetry` in `DTS.DDD.Telemetry` holds the names. Add them with `tracing.AddSource(DtsTelemetry.SourceName)` and
  `metrics.AddMeter(DtsTelemetry.MeterName)`, or call `builder.AddDtsOpenTelemetry()` of the DTS Pro package
  `DylansTechStack.Pro.OpenTelemetry`, which adds every `DTS.*` source and meter and Npgsql. Do not write a pipeline
  behavior that starts an activity per request.
- The save writes the W3C `traceparent` of the current activity to `OutboxMessages.TraceParent`. `OutboxProcessor`
  delivers each row in a `Consumer` activity named `{EventName} process` with that parent, so event handlers show in
  the trace of the request. An outbox table of an earlier version needs the column (`string?`, 128).
- `TracedObjectStorage` wraps an `IObjectStorage` with one activity per call on `DTS.DDD.Storage`. `AddSupabaseStorage`
  registers it. Communication of DTS Pro writes activities on `DTS.Communication`. Neither writes an address or a path.
- For GraphQL spans call `AddDtsInstrumentation()` of `DylansTechStack.Pro.OpenTelemetry.HotChocolate` on the GraphQL
  server. `AddDtsInstrumentation()` leaves the variables and the document out of the spans, because both can hold a
  token.
- A log message names the route template (`RouteEndpoint.RoutePattern.RawText`), never `Request.Path`, because a path
  can hold a token.

## Results and errors

A handler returns a `Result<T>` (or `Result` without a value) of `DTS.DDD.Results` and does not throw for an answer
the caller can act on. Full page: `results`.

```csharp
[ErrorCode("Item.OutOfStock", "Only {Available} left of {Sku}.", Field = "sku")]   // Stock.Item.OutOfStock in the module Stock
public sealed partial record OutOfStock(string Sku, int Available) : ConflictError;

public sealed record ReserveStock(string Sku, int Quantity) : IResultCommand<Reservation>;

// in the handler
return new OutOfStock(command.Sku, item.Available);   // an error converts to Result<Reservation>
return item.Reserve(command.Quantity);                // so does a value
```

- An error derives from one of five kinds: `InvalidError`, `NotPermittedError`, `NotFoundError`, `ConflictError`,
  `UnexpectedError`. `error.Kind()` returns the `ErrorKind`.
- `[ErrorCode(code, message)]` on a `partial record` writes `Code`, `Message` and `Arguments`. A placeholder of a single
  value object, such as `{Email}`, prints its `Value`. `Field = "sku"` names
  the input, and `Error.Field` returns it. DDD00112 to DDD00114 report a wrong record.
- `SchemaErrorCodes.For(executor.Schema)` (DTS.DDD.HotChocolate) lists the error codes of the assemblies that build a
  schema and of the assemblies they reference: the `[ErrorCode]` records, the errors of each `IErrorCatalog` that
  `[assembly: ErrorCatalog(typeof(...))]` names (the core lists `Access.*`, `Validation.*`, `Validation.Value-Invalid`
  and `Result.NotSet` there, with the full code), and each generic error that `[assembly: UsesError(typeof(NotFound<Vessel>))]` names. The
  generator writes `[UsesError]` for each `new NotFound<Vessel>(...)` and the other generic errors in the source. For
  `new NotFound<TClient>(...)` in a generic class of a package the generator writes `[assembly: TemplateUsesError(...)]`, and the
  list holds the error for each application class that derives from the generic class. For
  each code of constants that a value object adds in `Validate`, directly or through a method of the same project, the
  generator writes `[assembly: UsesValidationCode(code, message)]`. Write none of the three attributes by hand. A package
  or an application lists an error without a record in an `IErrorCatalog`. `SchemaErrorCodes.ForAsync(executors, schemaNames)` merges
  the source schemas of a gateway. `SchemaErrorCodes.ToJson(codes)` writes `error-codes.json`, an array of `code`,
  `kind` (spelled as `extensions.kind`), `message` and `field`. Write the file in the schema snapshot test. A frontend
  build turns it into a union type of the codes. Write no list of codes by hand.
- An error code has the form `Context.Type.Error`, with PascalCase parts and a `-` between two concepts in one part:
  `Billing.Account.NotFound`, `Tenancy.Tenant.TimeZone-NotSet`. The context is the module. An error about no one type
  has two parts, such as `Access.NotSignedIn`.
- Write the code without the module: `[ErrorCode("Account.NotFound", ...)]` in `[assembly: Module("Billing")]` has the
  code `Billing.Account.NotFound`. The generator puts the prefix in front of every code. The prefix is `ErrorPrefix` of
  `[assembly: Module("Billing", ErrorPrefix = "Invoicing")]`, then `[assembly: ErrorCodePrefix("Tenancy")]` for a
  package that is no module, then the module's name. DDD00127 reports a project without a prefix, and DDD00128 a code
  that starts with the prefix.
- Generic errors for refusals that repeat per type: `NotFound<T>(id)`, `StateConflict<T>(state, action)`,
  `NotActive<T>`, `Archived<T>`, `NotArchived<T>`, `Duplicate<T>`. `new NotFound<Account>(id)` in the module Billing has
  the code `Billing.Account.NotFound`. The other codes end in `.State`, `.NotActive`, `.Archived`, `.NotArchived` and
  `.Duplicate`. The name is the type's name without `Aggregate`. `[ErrorName("Grant")]` on the type sets another name,
  and `[ErrorName("Seat", Prefix = "Tenancy")]` also the prefix, for a type in a package that is no module. A derived
  class inherits `[ErrorName]`. Keep an own `[ErrorCode]` record for an error with data or a rule of its own.
- A handler of a request with a result returns its errors. A `throw` of an `ErrorException` in `Handle` is DDD00121.
- Code without a result to return throws `error.ToException()`, an `ErrorException`. The access checks and the
  database interceptor do this. Inside a request with a result, the mediator turns the `ErrorException` into a failed
  result. An `InvalidValueObjectException` becomes an `InvalidError` with the code `Validation.Value-Invalid`.
- `default(Result<T>)` is a failure with the code `Result.NotSet`. A DataLoader over `Result<T>` returns `default`
  for a key it did not fill, so a handler reads it with `LoadRequiredAsync`. `LoadAsync` on such a loader is DDD00122.
- Two diagnostics are off by default, and an application turns them on in `.editorconfig`
  (`dotnet_diagnostic.DDD00124.severity = warning`). DDD00123 reports `[ExtendObjectType("Query")]` where root fields
  are static methods with `[Query]`. DDD00124 reports a command whose name does not end in `Command` and a query whose
  name does not end in `Query`.
- Hide a member of an entity from GraphQL with `[Bookkeeping]` (stored) or `[Internal]` (never stored) on the member.
  `descriptor.Field(x => x.Member).Ignore()` in the type class of an entity is DDD00130. A member of a package's
  template gets the attribute in the package. DTS Pro's Tenancy templates mark `TenantId` `[Bookkeeping]`.
- A `[NodeResolver]` returns the `Result<T>` of its query. `node(id:)` answers `null` with the coded error after a
  failure. Do not write `IsSuccess ? Value : null`, which drops the error.
- `result.FirstOr(error)` turns a `Result<IReadOnlyList<T>>` or `Result<IEnumerable<T>>` into a `Result<T>`: the first
  item, or the error for an empty list. A node resolver that reads one item through a list query returns
  `(await sender.Send(listQuery, cancellationToken)).FirstOr(new SeatNotFound())`. Do not write the same with `Bind`.
- `result.ValueOrDefault` returns the value, or `default` after a failure, without an error. Use it only where a
  failure needs no error.
- A dropped result is DDD00111. Return it, read it, call `ThrowIfFailure()` or assign it to `_`.
- With `AddDDDToolkitErrors()` a GraphQL resolver returns the `Result<T>`. A failure becomes a GraphQL error with
  `code`, `kind`, `field` and `arguments` in its extensions.

## Secrets and masked values

Mark a member whose value must not reach a log. The record is `partial`, and the generator writes `PrintMembers`.
Full page: `secrets`.

```csharp
public sealed partial record AcceptInvitationCommand([Secret] string Token, string Source) : IResultCommand<Seat>;
public sealed partial record InviteSeatCommand([MaskEmail] string Email, [Mask(4)] string Name) : IResultCommand<Invitation>;
// ToString(): AcceptInvitationCommand { Token = ***, Source = mail }
// ToString(): InviteSeatCommand { Email = r***@harborworks.test, Name = Rhea*** }
```

- `[Secret]` prints `***`. Use it for a token, a key, or a link that carries one.
- `[Mask(n)]` prints the first `n` characters, 3 by default. `[MaskEmail]` prints the first character and the domain.
- On a single value object, such as `[MaskEmail] EmailAddress Email`, the mask reads `Value`. The value object needs no
  `ToString()` override.
- The attributes can also mark the type. `[MaskEmail]` on `EmailAddress` masks every record member of that type. A
  log argument `logger.LogInformation("{Email}", email)` and a `[LogProperties]` property without the attribute still
  write the full address.
- The attributes also work in a source-generated `[LoggerMessage]` with `[LogProperties]`.
  `builder.Services.AddRedaction(redaction => redaction.SetDDDToolkitRedactors())` makes the log properties print the
  same text as `ToString()`.

## Files

Application code takes `IObjectStorage` of `DylansTechStack.DDD.Storage` and does not call a storage API directly.
The host registers a backend, such as `AddSupabaseStorage(...)` of `DylansTechStack.DDD.Storage.Supabase`. The
application checks access before it calls the storage. Full page: `supabase-storage`.

An application with a table of its files uses Storage of DTS Pro (`DylansTechStack.Pro.Storage`): a class declared
`[StoredFileAggregate<StoredFileId>]`, kinds as `FileKind` in code, `StorageService.StartUploadAsync` and
`CompleteUploadAsync` for an upload (`CompleteUploadAsync(id, kind, target)` in the command that owns the slot), slots for one file per target, `UsageAsync`, and `StorageSweep` for the clean-up.
`StorageService.StoreAsync(kind, target, name, contentType, content, ...)` stores a file that the server made, such as a PDF of a job. Do not send those bytes to an upload URL.
With `AddStorageTenancy`, `StorageSweep` runs once in each active or suspended tenant, as system work in that tenant. The sweep skips an archived tenant. Write no `[RowAccess]` rule for the sweep.
The package `DylansTechStack.Pro.Storage.DataLoaders` has three DataLoaders, registered with `services.AddStorageDataLoaders()`.
A handler takes the generic interface with the stored file class of its module: `IStoredFileByIdDataLoader<InspectionFile, InspectionFileId>`,
`IStoredFileBySlotDataLoader<InspectionFile, InspectionFileId>` (key `FileSlot(kind, targetId)`) or
`IStoredFileUrlDataLoader<InspectionFile, InspectionFileId>`. Write no `[assembly: TemplateFacadeName]` line for them.
`StorageOptions.PathPrefix` sets the first segment of every new object path, such as `tenancy`. Each module that
shares a bucket sets its own prefix. In a host with two modules that store files, each module calls
`services.AddStorage<InspectionFile>(options => ...)` with its stored file class, so each class has its own kinds and prefix.
One of the modules renames its classes with `[assembly: TemplateFacadeName("StorageService", "InspectionStorage")]`.
Do not write a table of files, a key scheme or an image check by hand. Full page:
`storage/overview`.

## Background jobs and PDF files

Work that takes too long for a request, such as the PDF of an inspection, is a job of DTS Pro (`DylansTechStack.Pro.Jobs`). Do not
write a job table or a polling `BackgroundService` by hand.

- Declare the class with `[JobAggregate<JobId>]`, map it with `modelBuilder.AddJobs(Database, scope: job => job.TenantId)`, and
  register it with `services.AddJobs<Job>(options => options.AddKind<CountInspections>("count-inspections"))` and
  `services.AddJobsEntityFramework<TContext>()`.
- `JobQueue.EnqueueAsync(new CountInspections(projectId), key: ...)` adds the job to the unit of work. The caller saves. At most one job of a
  kind waits per key. `startAt:` makes the job start later, and a second request with the key moves the start.
- The host that runs jobs sets `options.RunWorker = true` and registers `services.AddJobHandler<CountInspections, CountInspectionsHandler>()`.
- `IJobHandler<TInput>.RunAsync` returns a `Result`. An `UnexpectedError` and an exception get another attempt. Every other error
  fails the job at once. A job can run more than once, so use `run.JobId` in the path of a file.
- `ClaimedBy` of the job holds the machine name and the process id of the worker of the last attempt. Use `ClaimedBy` to find the logs of that worker.
- With Tenancy, implement `IJobScope<Job>`. `Fill` sets the tenant. `BeginSweep` returns `BeginSystemBypassingRowAccess()`.
  `BeginFor` returns `BeginSystemIn(job.TenantId, scope: "inspections-jobs")`.
- On Supabase the job class needs two `[RowAccess<Job>]` rules:
  - `Read | Create | Change` to `RowAccessRoles.User`, for the caller.
  - `Read | Remove` to `RowAccessRoles.System` with `Allows => true`, for `BeginSweep`.
- Tenancy exports the policy for the run of a job, on every table with `[OfTenant]`. A handler that reads another table needs a
  rule for `RowAccessRoles.SystemIn` on that table.

`IDocumentConverter` of `DylansTechStack.Pro.DocumentConversion` converts a Word document to a PDF. Register it with
`AddDocumentConversion()` and, when the host has Gotenberg, `AddGotenbergConversion(new GotenbergOptions { Url = ... }, password)`.
Full pages: `jobs/overview`, `jobs/using-jobs`, `jobs/tenancy` and `document-conversion/overview`.

## Live screens

A screen that shows changes while it is open uses Realtime of DTS Pro (`DylansTechStack.Pro.Realtime`). Do not write a change table,
a trigger or a subscription per type by hand.

- Mark the aggregate root with `[Realtime]`, or `[Realtime(RemovedWhen = nameof(ArchivedAt))]` for an aggregate that is archived.
  `[Realtime(Store = false)]` writes no row and sends the change only to `nodeChanges`. Use it for a list that grows without
  limit. A client that was offline reads the complete list again.
- Map the table with `modelBuilder.AddRealtimeChanges(Database, change => change.ToTable("ProjectsChanges"))` and register
  `services.AddRealtime<TContext>()`. The context needs an outbox. Add a migration and export the access file of the context.
- Serve the changes in one source schema with `AddRealtimeChanges(realtime => realtime.Node("Project"))`, a subscription provider and
  `AddDefaultNodeIdSerializer()`. With Tenancy, register `AddRealtimeTenancy<TenantId, SeatId>()`.
- The module that owns the tenant type marks the type `[EntityKey("id")]`.
- A change holds `kind` and `id`. The client reads the object with `node(id:)`. Do not add the data of the object to a change.
- A client that was offline reads `tenant { changes(after, first) }` and keeps `pageInfo.endCursor`.
- `AddRealtime<TContext>()` registers a background service that deletes the rows of the table `Changes` older than
  `keepChangesFor` (default 7 days), every `cleanupInterval` (default 1 hour). `Timeout.InfiniteTimeSpan` registers no service.
  Do not write a clean-up job by hand. A cursor to a deleted row gets the refusal `Realtime.Cursor.Expired`. The client then reads its lists
  again and calls `changes` without `after`.
- An `ExecuteUpdate`, an `ExecuteDelete` or SQL by hand writes no change. A save of another class, such as a shift of the
  project, writes no change of the project. Call `IRealtimePublisher<TContext>.Enqueue<Project>(id, tenantId)` before the
  `SaveChanges` of the handler.
  `PublishAsync<Project>(id, tenantId)` sends a change at once and writes no row. Use it for a progress.

Full pages: `realtime/overview` and `realtime/using-realtime`.

## Features

An application with parts that a tenant can have or miss uses Features of DTS Pro (`DylansTechStack.Pro.Features`).

```csharp
public static class ProjectFeatures
{
    public const string Phasing = "phasing";

    [Features]
    public static IReadOnlyList<Feature> All { get; } = [new(Phasing, "Phasing", Availability.Included) { PerResource = true }];
}

[RequiresFeature(ProjectFeatures.Phasing)]   // commands only
public sealed record SetUpPhasingCommand([OnResource(ProjectPermissions.ManagePhases)] ProjectId Project)
    : IResultCommand<Project>, IProjectsRequest;

services.AddFeatures(options => options.AddFrom(typeof(ProjectFeatures)));
services.AddFeatureCopy<IProjectsRequest, ProjectsContext, TenantFeaturesChangedV1, FeatureRulesChangedV1>("projects");
services.AddFeatureAccess<IProjectsRequest>();   // the check of [RequiresFeature]
```

- One module owns the tables. It declares `[FeatureControlAggregate<TId>]`, `[FeatureSwitchAggregate<TId>]`,
  `[FeatureRuleAggregate<TId>]`, `[FeatureLabelAggregate<TId>]` and `[LabelAssignmentAggregate<TId>]`, calls
  `modelBuilder.AddFeatures(scope: nameof(FeatureSwitch.TenantId))`, `services.AddFeaturesEntityFramework<TContext>()`
  and `services.AddFeaturesTenancy()`, and changes the rows with `FeatureService`. Its outbox registration calls
  `outbox.AddFeaturesDomainEvents()`, because the events of the package are generic.
- Another module can keep a copy. `modelBuilder.AddFeatureCopy()` maps the table `FeatureCopies`, and
  `services.AddFeatureCopy<TRequests, TContext, TTenantFeatures, TFeatureRules>("projects")` registers the handlers that write
  the copy. Do not write these handlers by hand.
- The module that owns the tables declares two integration events. The event with the facts of a tenant implements
  `ITenantFeaturesChanged`, and the event with the rules implements `IFeatureRulesChanged`. The module publishes the results of
  `IFeatureFactsReader.ReadTenantAsync` and `ReadRulesAsync` in these events.
- The module with the copy begins system work in the tenant of the event with `Around` of `AddModuleIntegrationEvents`.
- `IFeatures<TRequests>` reads the copy, or the tables of Features when the module has no copy. Do not query the
  tables of Features from another module by hand.
- A handler takes `IFeatures<TRequests>` for `IsActiveAsync`, `ListAsync` and `FindAsync`.
- A feature is active when it is released (enforced rule, override, label rule, rule for everyone, catalogue) and an
  operator locked it on, or no lock is set and the tenant has the feature with its switch on.
- A page for operators decides for several tenants with `FeatureDecision.Of(feature, new FeatureFacts(TenantFeatureFacts.Of(now,
  controls, switches, labels), rules), now)`. The rules come from `IFeatureFactsReader.ReadRulesAsync`.
- `FeatureSet` holds the features of one resource, such as a project.
- Do not write a table of flags or an `if` on a tenant id by hand. Full page: `features/overview`.

## Branding

An application that lets a tenant change its colours uses Branding of DTS Pro (`DylansTechStack.Pro.Branding`).

```csharp
public enum HarborColor { Primary, Accent, Text }

[BrandingAggregate<TenantId, HarborColor>]
public sealed partial class TenantBranding;

modelBuilder.AddBranding(Database);                       // the table Branding, one row per owner
modelBuilder.Entity<TenantBranding>().ScopeToTenant(branding => branding.Id);
services.AddBrandingEntityFramework<HarborContext>();     // IBrandingService
services.AddBrandingDataLoaders();                        // IBrandingByOwnerDataLoader
```

- `IBrandingService.ChangeColorsAsync(owner, light, dark)` replaces the colours of both themes. `GetAsync(owner)` returns
  a branding without colours for an owner without a row.
- A slot without a colour keeps the default of the user interface. Do not store the default colours.
- `HexColor` has `ContrastWith`, `InkFor` and `Mix`. `MailPalette.With(primary, accent, text)` gives the colours of a mail.
- `BrandImageSlots<TImageSlot>` holds the order of the logos that replace a missing logo. `ResolveOrNull` returns the first
  filled slot. The application stores the files, for example with Storage.
- A contracts project references `DylansTechStack.Pro.Branding.Abstractions` for `HexColor` and `BrandColor<TColorSlot>`.
- Do not write a colour type, a contrast calculation or a table of colours by hand. Full pages: `branding/colours`
  and `branding/mail-colours-and-logos`.

## Customizable fields

An application whose tenants change the fields of a record uses Extensibility of DTS Pro (`DylansTechStack.Pro.Extensibility`).

```csharp
[AggregateRoot<Guid>]
[Extensible("Works.WorkOrder")]                                  // writes RecordKind, Fields and ChangeFields
public sealed partial class WorkOrder;

[SuppliedFields<WorkOrder>]                                      // the FieldDefinition values that the application supplies
public static class WorkOrderFields;

[EntityDefinitionAggregate<EntityDefinitionId>]                  // the copy that a tenant has of the fields
public sealed partial class EntityDefinition { [OfTenant] public TenantId TenantId { get; private set; } }

modelBuilder.AddExtensibility(Database, scope: copy => copy.TenantId);
services.AddExtensibilityEntityFramework<WorksContext>();         // IFieldService
services.AddExtensibilityTenancy<EntityDefinition, EntityDefinitionId, TenantId, SeatId>();
services.AddExtensibilityDataLoaders();                          // IFieldSchemaDataLoader
```

- A tenant without a copy has the supplied fields. `IFieldService.CreateCopiesAsync()` makes the copy, and the other methods
  change it. Check the caller in the access attribute of the request.
- Call `CreateCopiesAsync()` again after a release that adds a record kind. The call makes only the missing copies.
- Change values with `workOrder.ChangeFields(await fields.GetSchemaAsync<WorkOrder>(ct), inputs)`. Read the
  values with `schema.Read(workOrder.Fields)`.
- Filter and sort with `WhereFields(schema, filters)` and `OrderByField(schema, key)`. Write no SQL on the column `Fields`.
- `FilledIn` of a value has the moment and the actor of the save that changed the value. Write no columns for the moment and
  the actor of a value. With Tenancy, `filledIn.ToRecorded<SeatId>()` returns `Recorded<SeatId>`.
- A field with `FieldType.Address` holds a postal address: `FieldInput.Address(key, new FieldPostalAddress("Quay 4", city: "Rotterdam"))`.
  Use this type for an address instead of four text fields.
- A number has a unit with `new NewField(label, FieldType.Number) { Unit = UnitKey.Create("kw") }` or `SetUnitAsync`. Keep the list
  of units with their symbols in the application, and check the key against the list.
- `MoveToEverySubtypeAsync` of the field service moves a field of one subtype to every record of the kind. The values stay.
- `AddExtensibilityTypes()` adds the GraphQL types. The schema is the same for every tenant.
  `AddExtensibilityTypes(filledIn => filledIn.ToRecorded<SeatId>())` also adds the field `filledIn`. Use the same call in every
  source schema of a gateway.
- Full pages: `extensibility/overview` and `extensibility/using-fields`.

## Clients

An application with clients uses Clients of DTS Pro (`DylansTechStack.Pro.Clients`). A client is an organization or a person
with contacts, locations and a log of notes.

```csharp
[ClientAggregate<ClientId>]
public sealed partial class Client
{
    [OfTenant, Bookkeeping]
    public TenantId TenantId { get; private set; }        // with Tenancy
}

[ClientContact<ClientContactId>]
public sealed partial class ClientContact;

[ClientLocation<ClientLocationId>]
public sealed partial class ClientLocation;

[ClientNoteAggregate<ClientNoteId>]                       // optional, the log
public sealed partial class ClientNote
{
    [OfTenant, Bookkeeping]
    public TenantId TenantId { get; private set; }
}

modelBuilder.AddClients(scope: client => client.TenantId);   // the name and the code are unique per scope
modelBuilder.AddClientNotes();
modelBuilder.AddClientTypes(scope: type => type.TenantId);   // optional, with a class [ClientTypeAggregate<ClientTypeId>]
services.AddClients();
services.AddClientsEntityFramework<ClientsContext>();        // IClientService
services.AddClientNotesEntityFramework<ClientsContext>();    // IClientNoteService
services.AddClientTypesEntityFramework<ClientsContext>();    // optional, IClientTypeService
services.AddKvkCompanyRegister(options => options.ApiKey = key); // optional, DylansTechStack.Pro.Clients.Kvk
services.AddClientsDataLoaders();
services.AddClientNoteDataLoaders();
services.AddClientsTenancy<Client, TenantId, SeatId>();
services.AddClientsTenancy<ClientNote, TenantId, SeatId>();
outbox.AddClientsDomainEvents().AddClientNoteDomainEvents();
```

- One module of the application owns the classes, the requests, the permissions and the `[RowAccess]` rules. Another module
  stores the client id and keeps a copy of the name from an integration event. The other module does not call `IClientService`.
- `IClientService` has a method per change, such as `CreateAsync(new ClientDraft(name), ct, parent, configure)`,
  `ChangeParentAsync` and `AddContactAsync`. `FindOrCreateAsync(name, ct)` returns one client for two calls at the same moment.
- An organization can have an organization above it, on any number of levels. The service refuses a cycle with
  `Clients.Parent.Cycle`.
- `ICompanyRegister.SearchAsync(text, ct)` finds companies. `FillFromRegisterAsync(client, new RegisterReference(number, branch),
  ct)` takes over the name, the number of the Dutch chamber of commerce (KVK) and the address. For a new client, set
  `Company` on the `ClientDraft`.
  `CompareWithRegisterAsync` lists the equal values after an edit in a form.
  `Client.Register` holds the date of the lookup and the values that still come from the register.
- `DeactivateAsync` sets `IsActive` of a client to `false`. Only a merge deletes a client.
- A tenant can keep a list of types, such as Customer and Supplier. `IClientTypeService.CreateAsync(name, ct)` adds one, and
  `IClientService.ChangeTypesAsync(client, keys, ct)` replaces the types of a client. A client stores the keys.
  `outbox.AddClientTypeDomainEvents()` registers the events.
- `MergeAsync(kept, merged, fromMerged, ct, configure)` keeps `kept` and deletes `merged` in one save. The contacts, locations, notes and the
  clients below move to `kept`. Write an `IClientMergePart<ClientId>` for a table of the same context that holds a client id.
  The application maps `ClientMerged` to an integration event. Another module replaces the client id in its tables when it
  handles that event.
- The application declares its properties of a contact, such as the topics for which it calls the contact, on its contact
  class. `AddContactAsync(..., configure)` sets such a property on a new contact, and
  `ChangeContactAsync(client, contact, change, ct)` changes the property. The client raises `ClientContactChanged` when `change`
  returns `true`. Clients has no list of contact roles.
- The domain events hold ids only. Map one in an `IOutboundIntegrationEvent` class to send it to another module.
- An infrastructure project references `DylansTechStack.Pro.Clients.EntityFramework` with `PrivateAssets="compile"`.
- Do not write an address type, a contact table or a check for a cycle by hand. Full pages: `clients/overview` and
  `clients/using-clients`.

## Operators

An application with operators who run it uses Operators of DTS Pro (`DylansTechStack.Pro.Operators`). An operator works for the
company behind the application and has no seat in a tenant. The package works without Tenancy.

```csharp
[OperatorAggregate<OperatorId>]
public sealed partial class Operator;

[OperatorRoleGrant<OperatorRoleGrantId>]
public sealed partial class OperatorRoleGrant;

// Constants of the application.
public static class OperatorRoles
{
    public const string Admin = "admin";
    public const string Support = "support";
}

public static class OperatorPermissionNames
{
    public const string View = "platform.operators.view";
    public const string Manage = "platform.operators.manage";
}

services.AddOperators(options => options
    .AddRole(OperatorRoles.Admin, OperatorPermissionNames.View, OperatorPermissionNames.Manage)
    .AddRole(OperatorRoles.Support, OperatorPermissionNames.View));
services.AddOperatorAccess<IBackofficeRequest>();                // checks [RequiresOperatorPermission]
services.AddOperatorsEntityFramework<BackofficeContext>();       // IOperatorService
services.AddOperatorsDataLoaders();                              // optional, IOperatorByIdDataLoader
modelBuilder.AddOperators();
outbox.AddOperatorsDomainEvents();

[RequiresOperatorPermission(OperatorPermissionNames.Manage)]
public sealed record AddOperatorCommand(OperatorAddress Address, OperatorName Name) : IResultCommand<Operator>, IBackofficeRequest;
```

- The access check reads the grants of the caller from the database at every request. After a revoke, the access
  check refuses the next request that needs a permission of the revoked role. The refusals are `Operators.Caller.NotAnOperator` and `Operators.Caller.NotPermitted`.
- `[Operator]` of Tenancy lets the handler read and change every tenant. A command of an operator that changes a tenant has
  `[Operator]` and `[RequiresOperatorPermission]`. A request about the operators needs only `[RequiresOperatorPermission]`.
- `[OrOwn]` on an operator id beside `[RequiresOperatorPermission]` lets operators through for themselves without the permission:
  `GetOperatorQuery([OrOwn] OperatorId Operator)`.
- `[NoOperatorAccount]` on a request refuses the account of an operator with `Operators.Caller.IsOperator`. Put
  `[NoOperatorAccount]` on a request that gives the caller a seat. `RecognizeAccountsBy("operator_account")` in `AddOperators`
  names the claim of the token that marks the account of an operator. The module of the request calls
  `AddOperatorAccess<TRequests>()`.
- The ids `GrantedBy` and `RevokedBy` of a grant have `[Bookkeeping]`. Add the operators to the GraphQL type of the grant with
  `IOperatorByIdDataLoader`.
- `IOperatorService` checks no permission. `IOperatorService` has `ListAsync`, `GetAsync`, `GetCallerAsync`, `AddAsync`, `GrantRoleAsync`,
  `RevokeRoleAsync` and `OffboardAsync`. An operator cannot revoke a role of themself or offboard themself. An operator grants and
  revokes only roles whose permissions the operator has (`Operators.Role.ExceedsOwn`).
- An application in which operators add and change roles declares `[OperatorRoleAggregate<OperatorRoleId>]` on a class
  `OperatorRole`. The context calls `modelBuilder.AddOperatorRoles()`. The infrastructure calls
  `services.AddOperatorRolesEntityFramework<BackofficeContext>()` after `AddOperatorsEntityFramework`. `IOperatorRoleService` has
  `ListAsync`, `AddAsync`, `RenameAsync`, `ChangePermissionsAsync` and `RemoveAsync`. A role in code is fixed.
  `new OperatorRoleDefinition(key, permissions) { Name = …, IsStarter = true }` declares a starter role that an operator can
  change. The start-up task calls `SyncAsync` before `AddFirstAsync`.
- With stored roles, a `[RowAccess]` rule calls `user.HoldsOperatorPermission(permission)` of the package
  `DylansTechStack.Pro.Operators.Postgres`. `[OperatorTokenRoles]` marks the list of token roles whose database
  role may run the function `holds_operator_permission`.
- A start-up task calls `AddFirstAsync` as system work to add the first operator. The host calls `SignInAsync` after the sign-in,
  as system work, with an address that the identity provider verified.
- Put the operators in a context with a schema separate from the schema of Tenancy. The start-up check of Tenancy refuses a
  function in its schema that the database role of an operator may run.
- The application writes the `[RowAccess]` rules of `Operator`. A rule that reads the row of the caller calls an
  `[AccessFunction<Operator>]`.
- Do not write a table of operators or a check of an operator role by hand. Full pages: `operators/overview` and
  `operators/using-operators`.

## Support access

An application whose operators help a tenant uses Support access of DTS Pro (`DylansTechStack.Pro.Tenancy.SupportAccess`). The package needs
Tenancy. An operator asks a tenant for access. A seat gives consent for 8 hours. The operator starts a session on the consent. The
operator then reads what this seat reads.

```csharp
[SupportRequestAggregate<SupportRequestId>]
public sealed partial class SupportRequest;

[SupportConsentAggregate<SupportConsentId>]
public sealed partial class SupportConsent;

[SupportSession<SupportSessionId>]
public sealed partial class SupportSession;

services.AddSupportAccess();                                     // the settings and SupportReadOnlyBehavior
services.AddSupportAccessEntityFramework<TenantsContext>();      // ISupportAccessService
modelBuilder.AddSupportAccess();                                 // in the context with the tables of Tenancy
outbox.AddSupportAccessDomainEvents();

[RequiresPermission(TenancyPermissions.SettingsManage)]
public sealed record AllowSupportAccessCommand(SupportNote? Note, SupportRequestId? Request) : IResultCommand<SupportConsent>, ITenantsRequest;
```

- The client of the operator sends the id of the session in the header `Support-Session`, next to the header `Tenant`. The cross-origin resource sharing (CORS) policy
  of the host allows the header (`TenantHeader.SupportSession`).
- An operator in a session cannot change data. `SupportReadOnlyBehavior` refuses a command with `Tenancy.Support.ReadOnly`. The client ends a session without
  the header `Support-Session`.
- A header that names no live session of the caller in the tenant gives `Tenancy.Support.Ended`. The database function `current_seat()` checks
  the session again.
- `ISupportAccessService` checks no permission. The methods for a tenant are `ListOpenRequestsAsync`, `ListLiveConsentsAsync`, `AllowAsync`,
  `DeclineAsync` and `RevokeAsync`. The methods for an operator are `RequestAsync`, `WithdrawAsync`, `StartSessionAsync` and `EndSessionAsync`.
- When an operator leaves, call `ListTenantsWithSessionOfAsync`, and `EndSessionsOfAsync` in each of these tenants.
- `SupportAccessOptions` has `RequestLifetime` (7 days) and `ConsentLifetime` (8 hours).
- The application writes the `[RowAccess]` rules of `SupportRequest` and `SupportConsent`. A restrictive rule for
  `RowAccessRoles.SystemIn` stops a command of an operator from adding a consent.
- After the insert, `AddSupportAccess` fixes the seat, the operator and the times. The access file adds policies that refuse a change of a
  revoked consent and of an ended session. Write no column rule for these columns.
- Do not write an impersonation of a seat by hand. Full pages: `support-access/overview` and `support-access/using-support-access`.

## Erasure

An application that erases the personal data of a person on request uses Erasure of DTS Pro (`DylansTechStack.Pro.Erasure`). One
module keeps the requests. Each module with personal data erases the rows of its own tables and stores a receipt.

```csharp
[ErasureRequestAggregate<ErasureRequestId>] public sealed partial class ErasureRequest;
[ErasureStep<ErasureStepId>] public sealed partial class ErasureStep;

// The module with the requests
services.AddErasure(options => options.AddModule(ErasureModules.Tenants, ErasureScopes.Seat));   // module, then its scopes
services.AddErasureEntityFramework<BackofficeContext>();                // IErasureService
modelBuilder.AddErasure();
outbox.AddErasureDomainEvents();

// Each module that erases rows
modelBuilder.AddErasureReceipts();
outbox.AddErasureReceiptEvents();
```

- `IErasureService` checks no permission. `IErasureService` has `ListAsync`, `RequestAsync`, `CompleteStepAsync` and `RejectAsync`. A request has
  one step for each module of its scope, and the last report completes the request.
- The application maps `ErasureRequested<TRequestId>` and `ErasureReported` to integration events. Both maps are
  `IOutboundIntegrationEvent` classes.
- The handler of a module begins system work in the tenant of the request, erases the rows and adds
  `new ErasureReceipt(request, module, scope, subject, rows, rejection, at)` in the same save. A receipt with a rejection says why
  the module erased nothing.
- The inbox begins its transaction before the handler begins the system work, so the handler opens a service scope for the erasure. The
  handler skips a request that has a receipt, because the inbox can deliver the event again after the save of the erasure.
- Call a service of Tenancy, such as `ISeatService.DeactivateAsync`, in a service scope of its own. When the service refuses the change,
  the service leaves its transaction open. A receipt in that scope is then lost.
- A handler that copies a person from an integration event first calls `context.IsErasedAsync(scope, subject, ct)` and skips an
  erased person.
- `seat.ForgetIdentity()` removes the user id of the person from a deactivated seat. A person who accepts a new invitation gets a
  new seat. Without the call, the invitation reactivates the erased seat.
- The project that exports the Supabase migrations references `DylansTechStack.Pro.Erasure.EntityFramework`, so the generator writes
  the policies of `ErasureReceipts`. The application writes the `[RowAccess]` rules of its requests.
- Write no name in the legal basis or the rejection, because the request stays. Full pages: `erasure/overview` and
  `erasure/using-erasure`.

## History of records

An application that shows who changed what uses Audit of DTS Pro (`DylansTechStack.Pro.Audit`). Put `[Audited]` on the
aggregate root and on each property that the audit keeps. The save records the old and the new value of each such
property. A property of a base class in a package, such as the name of a client, goes in `Properties` of `[Audited]` on
the class: `[Audited(Properties = [nameof(Client.Name), "Registration.LegalName"])]`. `[AuditScope]` marks the id of the
record above. `services.AddAudit<ProjectsContext>()` goes in each module
with an outbox, and `Keep<TEvent>()` keeps a domain event. One module has the table:
`AddTenantAuditEntries<AuditEntry, TenantId>(Database, keepFor)` in its context, `AddAuditStore<AuditContext,
AuditEntry>()` and `AddAuditTenancy<AuditEntry, TenantId, SeatId>()` in its registration, and two
`[RowAccess<AuditEntry>]` rules. The handlers of its inbox run in `BeginSystem(AuditWork.SystemScope)`. The rule for
callers lets a seat read the entries of its tenant. The rule for `RowAccessRoles.SystemIn` returns
`user.FindClaim("scope") == AuditWork.SystemScope`, so system work in another scope reads, adds and deletes no entry.
The request that reads a history has the access attribute for the record, such as `[OnResource(permission)]`. Its
handler reads through `IAuditReader<AuditEntry>` or `IAuditTrailDataLoader<AuditEntry>`. A property with `[Mask]`,
`[MaskEmail]`, `[Secret]` or `[PersonalData]` gives a change without the value. `ExecuteUpdate` gives no entry. Do not
write a history table, a trigger or a comparison of old and new values by hand. `AddDDDToolkitTypes()`
leaves the module, the record, the scope, the actor and the tenant of the entry out of the GraphQL type. These members have
`[Bookkeeping]`. `AddAuditEntryType()` of `DylansTechStack.Pro.Audit.HotChocolate` gives `id` the type `ID!` and sets the
descriptions, so write no `Configure` for the entry. The moment of the entry is `At`. Add the actor with a resolver
`GetBy([Parent] AuditEntry entry)` that returns `RecordedActor<SeatId>`. `AuditChange.ItemId` and
`AuditValue.ReferenceType` have `[Bookkeeping]` too (0.69.0). `IAuditTrailDataLoader<AuditEntry>` takes
`new AuditTrailKey(subject, paging)` with HotChocolate's `PagingArguments` and returns a `Result<Page<AuditEntry>>`
(0.69.0), so the paged field ends in `.ToConnectionAsync()`. Set `AllowBackwardPagination = false` on that field.
Full pages: `audit/overview` and `audit/storing-and-reading`.

## List of open work

An application with one list of the open work of a person uses Worklist of DTS Pro (`DylansTechStack.Pro.Worklist`). One
module has the table, and the other modules publish.

- The aggregate that is the work has a `WorkAssignment<SeatId, RoleId>` from `DylansTechStack.Pro.Worklist.Abstractions`:
  `ToPerson`, `ToRole`, `Claim`, `Release` and `MoveToRole`. `Claim` and `Release` return a `Result`. The command checks that the
  caller holds the role before it calls `Claim`.
- Each module with work maps its domain events to `WorkItemChangedV1` in an `IOutboundIntegrationEvent` class. The event has the
  current state and every person who has the work on the list. Return `WorkItemChangedV1.Removed(item, asOf)` when the work ends.
  Read the clock for `asOf` before the class reads the state. Set `TenantId` in an application with Tenancy.
- Map a change of who holds a role to `WorkItemsChangedV1`, with one `WorkItemChangedV1` per open piece of work for that role.
- The module computes `OverdueAt` in the time zone of the work. Do not write a background service that marks work as overdue.
- The module with the table declares `class WorkItem : TenantWorkItem<TenantId, SeatId>`, calls
  `AddWorkItems<WorkItem, SeatId>(Database)` and `AddDomainEventInbox(Database)` in its context, and registers
  `AddWorklistStore<WorklistContext, WorkItem, SeatId>()`, `AddWorklistTenancy<WorkItem, TenantId, SeatId>()` and
  `AddWorklistDataLoaders<WorkItem, SeatId>()`. The handlers of its inbox run in `BeginSystem(WorklistWork.SystemScope)`.
- Write `[RowAccess]` rules for the row class and for `WorkItemVersion`. A seat reads its rows and no row of `WorkItemVersion`.
- A handler reads through `IWorkItemsByPersonDataLoader<SeatId>`. A row gives no permission. The command of the module that owns the
  work checks the permission.
- `PersonId`, `HolderId`, `ScopeType` and `ScopeId` of a row have `[Bookkeeping]`. A type extension returns the holder as a seat
  and the record that the work belongs to.

Full pages: `worklist/overview`, `worklist/publishing-work` and `worklist/storing-and-reading`.

## Sign-in for a web app (BFF)

A web app that must hold no token signs in through the API. `DylansTechStack.DDD.AspNetCore.Bff` keeps the tokens on
the server and gives the browser one `HttpOnly` cookie. `DylansTechStack.DDD.Auth.Supabase.AspNetCore` adds Supabase
Auth:

```csharp
builder.Services.AddAuthentication().AddSupabaseJwtBearer(project);
builder.Services.AddSupabaseBff(project, supabase => supabase.PublishableKey = publishableKey); // calls AddBff()
builder.Services.AddBff(bff => bff.CookieDomain = ".has.example.com");                         // optional
builder.Services.AddBffEntityFrameworkStore<AuthContext>();                                    // optional
builder.Services.AddDataProtection().PersistKeysToBffTable<AuthContext>();                    // with the store

app.UseBff();               // before UseAuthentication
app.UseAuthentication();
app.MapSupabaseBff();       // also maps the endpoints of MapBff()
```

- Do not call `MapBff()` next to `MapSupabaseBff()`. The second call throws.
- The middleware hands the session's access token to the bearer scheme, so `ICurrentUser` and RLS see the same
  caller as for `Authorization: Bearer`. A request with an `Authorization` header skips the cookie.
- A cookie request sends `X-CSRF: 1`. A POST below `/bff` without the cookie also needs an allowed `Origin`.
- Without a store the tokens live in a Data Protection cookie, and a copied cookie works until its access token
  expires. `AddBffSessionStore<TStore>()` registers a store, `AddBffEntityFrameworkStore<TContext>()` the Postgres one.
- An `IBffTokenProvider` throws `BffTokenRefusedException` when the provider refuses a token, and the BFF ends the
  session. Any other exception keeps the session.
- A return path goes through `BffReturnPath.IsLocal`. Do not write a check of your own.
- A request to the API whose cookie names no session, for example a copy of the cookie after the sign-out, gets 401
  with `{ "code": "session_not_found" }`, and the BFF expires the cookie. `BffOptions.ApiPaths` limits this to paths
  such as `/graphql`. By default it covers every path outside `/bff`. `GET /bff/session` answers `signedIn: false`.
- `GET /bff/session` returns `signedIn`, `userId`, `expiresAt`, and `email` and `signInMethods` from the claims
  `email` and `amr` of the access token. Show the email from there. Do not decode a token in the browser.
- `POST /bff/recover` with `{ "email" }` sends the reset mail of Supabase Auth with a redirect to `/bff/confirm`. It
  returns 202 for a known and an unknown address.
- Auth counts its rate limits per IP address, and every call of the BFF comes from the API. On hosted Supabase, turn
  on IP forwarding in the project and set `SupabaseBffOptions.IpForwardingSecretKey` to a secret key (`sb_secret_…`)
  from user secrets or an environment variable, next to `PublishableKey`. A call with the IP address of a browser then
  sends the secret key in `apikey` and the address in `Sb-Forwarded-For`. For a self-hosted Auth, set
  `ClientIpHeader` to the value of `GOTRUE_RATE_LIMIT_HEADER`. Never put a secret key in `PublishableKey`. The start-up
  check refuses it.
- With `IpForwardingSecretKey`, Auth checks no CAPTCHA on the calls without an access token. Pass a rate limiter
  policy as `app.MapSupabaseBff(signInLimit: HarborRateLimits.SignIn)`. The policy goes on `POST /sign-in/password`,
  `/sign-up`, `/passkey/options`, `/passkey/verify`, `/recover`, `GET /confirm` and `GET /callback`. `GET /session`,
  `/sign-out`, `GET /sign-in`, `/password` and the passkey management endpoints take no permit of it. Do not put
  `RequireRateLimiting` on the whole group. `MapBff(signInLimit:)` limits `GET /callback`.

Full page: `bff`.

## Persistence, event delivery and modules

Wiring Entity Framework, choosing in-process dispatch or the outbox, declaring modules and publishing or
consuming integration events: [references/persistence-and-modules.md](references/persistence-and-modules.md).
The mistakes it prevents most often:

- `UseDDDToolkit(services)` takes the provider the registration's callback hands it,
  `AddDbContext((services, options) => ...)` or a pool's, never one built or kept by hand. A pool hands it
  the root provider, and `AddScopedFromPool<TContext>()` binds each rental to the scope that rents it.
- A context makes one call, `UseDDDToolkit`. The call adds the toolkit's interceptors and what the registered
  packages bring: row level security on Postgres, and Tenancy's save check as the last one. Do not write
  `UseSupabaseRowLevelSecurity` or `UseTenancy` next to it.
- A context that leaves out a part, such as a context that runs as the login role, calls `UseDDDToolkitCore` and the
  `Use...` calls it needs.
- A context whose model keeps rows to a tenant refuses its first save without Tenancy's save check. So a host whose
  classes mark their tenant with `[OfTenant]`, or that uses `ScopeToTenant`, registers `AddTenancy`.
- The only call after `UseDDDToolkit` is Membership's `.UseMemberHolds(services)`. A host adds it only to a context
  where every save of a resource with members must hold to the check of its request. Without it, `ExpectVersion`
  holds the change.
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
- `AddDDDToolkitConventions()` stores an enum as the name of its value, also in a value object (0.71.0). Mark an enum `[StoredAsNumber]` to keep it a
  number, for a large table or a hot index. An owned collection gets the table `{Owner}{Navigation}`, such as
  `OrderLines`.
- A value that occurs once is `[Unique<BerthNumberTaken>(nameof(HarborId))]` on the property, with no `HasIndex` in the
  context. The arguments name the properties that the value is unique within. On a child entity the owner comes first
  in the index. The save of a second row is refused with the error, also when two commands race, so the handler needs no
  check before the save. `[Unique]` without an error refuses with `Duplicate<Berth>`. `NullsAreEqual = true` lets one row
  have no value, on Postgres 15 or later. Write `HasIndex(...).IsUnique().RefusesAs(...)` only for an index with a filter
  or over a shadow property. See `entity-framework.md`, "Unique values".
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
  `builder.Services.SyncStarterRoles()`, beside `RunStartupChecks()` and not among the checks. Without that call, only
  a tenant that is provisioned later gets a permission that you add to a starter role. The same sync
  gives an existing tenant the role of a starter role that you add later (0.66.0).
- Members and custom roles change only through the services that Membership's generator writes. The services are in
  the global namespace and take the names of the member class and the role class:
  - `BoardMemberService`: `OpenAsync`, `AddAsync`, `AddMissingAsync`, `GiveRoleAsync`, `TakeRoleAsync`, `ChangePeriodAsync`,
    `ChangeRolePeriodAsync`, `RemoveAsync`, `RemoveLeaverAsync`, `LeaveAsync`, `NameOwnerAsync`, `ListAsync`,
    `HoldersAsync`, and `ChangeOwnersAsync` for a resource with several owners.
  - `AddAsync` and `GiveRoleAsync` take an end or a `MemberPeriod`, which can start later. In `ChangePeriodAsync` and
    `ChangeRolePeriodAsync`, `from: null` keeps the start and `until: null` removes the end.
  - `AddMissingAsync(board, [new(rhea, [editor]), new(leo, [])], until: null, ct)` adds several people with their roles in one
    save. Each item is a `NewMember<TMemberId, TRoleId>`. A person who is a member already keeps the same roles and period.
  - `RemoveLeaverAsync(board, member, ct)` takes a person who left the organization off. The method also removes the last owner of a
    resource with several owners. `RemoveAsync` and `LeaveAsync` refuse the last owner with `Membership.Owner.Last`.
  - `BoardRoleService`: `CreateStarterRolesAsync`, `RenameAsync`, `SetDescriptionAsync`,
    `SetPermissionsAsync`, `ArchiveAsync`, `ListAsync`.
- Every method of these services returns `Result<T>` or `Result`, except `ListAsync` of the role service. A handler
  returns what the service returns. The resource has no method that changes members. A guard goes in its
  `partial void OnChangingMembers()`, and events go in `OnMemberAdded` and the other hooks.
- A resource with several owners is marked `[OwnersByRole]` and has no `[Owner]` property. The members with the owner role
  are the owners. Register an `IOwnerRole<TResource, TRoleId>` that returns the role. When the role is the tenant's copy of a
  starter role of Tenancy, call `services.AddStarterRoleOwner<Workshop, RoleId>("workshop-lead")` of
  `DylansTechStack.Pro.Membership.Tenancy` and write no class. Open the resource with
  `OpenAsync(resource, owners, ct)`. The last owner stays (`Membership.Owner.Last`). The hook is `OnOwnersChanged(changed)`.
- `members.HoldersAsync(resource, permission, ct)` returns who holds a permission on a resource: `Members`, `FromAbove`
  and `ToNotify` (the members, or the people from above when no member holds it). Call `HoldersAsync` from system work
  to choose who gets a notification. `HoldersAsync` is no access check. `HoldersAsync` leaves out a member that
  `IMemberDirectory<TResourceId, TMemberId>.AllowedAsync` does not return, for example because of the licence of the member.
- With Tenancy, the generated class applies the licences of the seats. An application without Tenancy can limit the permissions of a
  member with these three APIs:
  - `ICurrentMember<TResourceId, TMemberId>.RefusalFor(user, permission)` returns the refusal for the caller, or `null`.
  - `IMemberDirectory<TResourceId, TMemberId>.AllowedAsync(members, permission, ct)` returns the members that can use the permission.
  - `MemberKindSource.Licence` names the function in Postgres that returns whether the caller can use the permission.
- With Tenancy, the generated class returns the holders at a unit. For a place of the application, such as a berth,
  register an `IHoldersAtPlace<TResourceId, TPlaceId, TMemberId>`. `HoldersAsync` throws an `InvalidOperationException`
  for a place of the application without this registration.
- `services.AddTenancyMemberRoles<WorkshopId, RoleId>(WorkshopMembership.Rules, "tenant-admin")` of
  `DylansTechStack.Pro.Membership.Tenancy` makes the member service refuse a role of Tenancy without a permission of the
  resource, and the copies of the named starter roles. A role picker takes `TenancyMemberRoles<WorkshopId, RoleId>` and calls
  `CanHold(role)`. A role picker for one person calls `CanHold(role, kind)` with the kind of the person's seat.
- An `IMemberRoles<TResourceId, TRoleId>` that you write for `Roles.External` returns a `FoundRole`. For a role for some kinds of seat,
  put the kinds in `FoundRole.Kinds`, for example `new FoundRole(null, Kinds: [HarborSeatKinds.Guest])`. For another role, put the
  name of the role set in `FoundRole.Set`.
- `services.AddBoardMembersDataLoader()` of `DylansTechStack.Pro.Membership.DataLoaders` registers
  `IMembersDataLoader<BoardId, BoardMember>` for a GraphQL field that shows members. Do not write that loader by hand.
- `RenameAsync` of a role service takes a name only. `SetDescriptionAsync` sets the description. The role class has
  the hooks `OnRenamed()`, `OnDescriptionSet()`, `OnPermissionsSet(set)` and `OnArchived()`. `RoleService` of Tenancy
  has the same two methods. A new name raises `RoleRenamed`. A new description raises `RoleDescriptionChanged`
  (`tenancy.role-description-changed`).
- The member service requires the permission marked `[On<T>(ManagesMembers = true)]`. `NamesOwner = true` marks the
  permission to hand a resource on. A role service requires the permission that the rules name in
  `Roles.Custom(managedWith: ...)`, held for the whole tenant with Tenancy.
- Without a `ManagesMembers` permission, only system work changes the members, in the service and on Postgres.
- A row rule takes `IRowUser`, not `ICurrentUser`, and asks a resource with members by its id, which is all a module's
  contracts publish of it: `user.Sees<ProjectId>().Contains(row.ProjectId)`, `user.Holds<ProjectId>(permission)` and
  `user.FellowMembers<ProjectId, SeatId>()`. `user.Holds<ProjectId>(permission).Any()` is `true` when the caller holds
  the permission on at least one project. Use it for a row that belongs to no project. No rule names the SQL function. The Membership
  contribution declares the function of each set. Tenancy's questions are asked of the user too, without type arguments where the module declares
  the classes or has the `[assembly: TenancyIds<...>]` line: `user.UnitsWhereIHold(permission)`, `user.CurrentSeatId()`.
- Tenancy's and Membership's SQL on Postgres comes with referencing their Postgres packages, from what the
  application marks: the catalogue `[TenancyCatalogue]`, the operators' token roles `[TenancyOperators]`, each
  resource's rules `[MembershipRules<TMember>]`. Never write a class derived from `TenancyRowAccessContribution`
  or `MembershipRowAccessContribution<T>`; `[assembly: UseRowAccessContribution]` lists only the application's
  own SQL, a module's trigger say, which the module offers with `[assembly: RowAccessContribution]` (DDD00069
  until the exporting project lists it). Marks in a library are public (DDD00070).
- In a module whose use cases are commands and queries, a route and a GraphQL resolver only send one.
  Neither decides who may do what, and neither takes a `DbContext`.
- A GraphQL type is `[ObjectType<T>]` over the application's own record. HotChocolate's paging pages a list. A nested
  list is a resolver behind a generated `[DataLoader]`.
- `AddDDDToolkitNodeIds()` on the GraphQL server publishes every field, argument and input field over a toolkit
  identifier as a Relay node id. An `OrderId` becomes an `ID` of the node type `Order`. Register it next to
  `AddGlobalObjectIdentification()`. Every source schema of a Fusion gateway makes the call.

## Attributes that an application rarely writes

These attributes are for row access rules in SQL, for GraphQL scalars and for authors of a supporting domain. Read
the page in the last column before you use one.

| Attribute | What it does | Page |
|---|---|---|
| `[AccessRow("function")]` | A row access question that returns the caller's row of a table. A rule reads a field of the row. | `row-level-security` |
| `[AccessFunction<T>("schema.name")]` | A question about an aggregate and its entities becomes a SQL function that rules call. `GrantTo = [RowAccessRoles.User]` lets C# call the function with SQL when no rule calls it. | `row-level-security` |
| `[AccessFunctionContract]` | A module's contracts declare a SQL access function by name, so a rule in another module can call it. | `row-level-security` |
| `[GraphQLType<TSchemaType>]` | Replaces the default GraphQL type of an id or a single value object. | `graphql` |
| `[AccessBehavior]` | A request interface names the access behaviors that the generator wrote and their registration. | `access-requirements` |
| `[AccessCheckRegistration]` | A requirement names the registration of the check that decides it. | `access-requirements` |
| `[AsksOwnerOf]` | An assembly lists the aggregates whose owner a request asks, for the start-up check `entity-framework.owners-mapped`. | `access-requirements` |
| `[PermissionLevel]` | The base of a permission's level, such as Tenancy's `[AtTenant]`. | `writing-a-supporting-domain` |
| `[PermissionMarkerArgument]` | Marks the member that fills a parameter of a permission marker's call. A wrong type is DDD00081. | `writing-a-supporting-domain` |
| `[PermissionWithoutMarker]` | A package says which call `[RequiresPermission]` becomes. Without one package that says it, `[RequiresPermission]` is DDD00080. | `writing-a-supporting-domain` |
| `[ModelConvention]` | A marker on a domain class names the Entity Framework convention that maps it. | `writing-a-supporting-domain` |
| `[FromApplication(typeof(TMarker))]` | A parameter of a package's row access contribution takes the static member that the application marks with `TMarker`. | `writing-a-supporting-domain` |
| `[TemplateDefaults]`, `[TemplateIds]`, `[TemplateRegistrations]` | Defaults, ids and registrations of a package's templates. | `writing-a-supporting-domain` |

## Further reading

Every page of the documentation is Markdown at `https://dylanstechstack.github.io/DDDToolkit/docs/<page>.md`,
and `https://dylanstechstack.github.io/DDDToolkit/llms.txt` lists them. Fetch the page when a task goes past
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
| `Result<T>`, the five error kinds, `[ErrorCode]`, errors in GraphQL | `results` |
| `[Secret]`, `[Mask]`, `[MaskEmail]`, redaction in logs | `secrets` |
| Rate limits per request and per HTTP request (`[RateLimits]`, `[RateLimited]`, `UseCatalogueLimiter`) | `rate-limits` |
| The activity and the duration of each request (`DtsTelemetry`), OpenTelemetry in a host | `telemetry` |
| Files through `IObjectStorage` and Supabase Storage | `supabase-storage` |
| A table of files with kinds, slots, usage and clean-up (DTS Pro Storage) | `storage/overview` |
| Background jobs with progress and attempts (DTS Pro Jobs) | `jobs/overview`, `jobs/using-jobs`, `jobs/tenancy` |
| A Word document to a PDF with Gotenberg (DTS Pro Document conversion) | `document-conversion/overview` |
| Live screens: changes of aggregates through a subscription and a catch-up field (DTS Pro Realtime) | `realtime/overview`, `realtime/using-realtime` |
| Features that a tenant can have or miss (DTS Pro Features) | `features/overview`, `features/using-features`, `features/copies`, `features/rules` |
| The colours and the logos of a tenant (DTS Pro Branding) | `branding/overview`, `branding/colours`, `branding/mail-colours-and-logos` |
| Customizable fields per tenant (DTS Pro Extensibility) | `extensibility/overview`, `extensibility/using-fields` |
| Clients with contacts, locations and a log (DTS Pro Clients) | `clients/overview`, `clients/using-clients` |
| The people who run the application, with roles in code or in a table (DTS Pro Operators) | `operators/overview`, `operators/using-operators` |
| Operators who read what a seat reads, with its consent (DTS Pro Support access) | `support-access/overview`, `support-access/using-support-access` |
| Requests to erase the personal data of a person (DTS Pro Erasure) | `erasure/overview`, `erasure/using-erasure` |
| The history of a record, who changed what and when (DTS Pro Audit) | `audit/overview` |
| One list with the open work of a person (DTS Pro Worklist) | `worklist/overview`, `worklist/publishing-work`, `worklist/storing-and-reading` |
| A web app that signs in through the API and holds no token (`AddBff`, `AddSupabaseBff`, `UseBff`, `MapSupabaseBff`) | `bff` |
| BFF sessions in a Postgres table (`AddBffSessions`, `AddBffEntityFrameworkStore<TContext>`, `AddBffKeys`, `PersistKeysToBffTable<TContext>`) | `bff-session-store` |
| Validation rules for value objects without FluentValidation (`Rules<T>`) | `validation-rules` |
| Every diagnostic, its cause and its fix | `diagnostics` |
| One request from its attribute to the rows: the generated line, the check that decides, the statement of the access check, the policies | `how-a-request-is-checked` |
| pgmq, Wolverine, MassTransit, a custom sink | `transports` |
| Tenants, the organization tree, seats and roles | `tenancy` |
| Access to a resource through its members, their roles and its owner | `membership/overview`, then its topic pages: `membership/resources-and-members`, `membership/permissions-and-roles`, `membership/checks-and-saves`, `membership/postgres`, `membership/beside-an-organization` |
| Extending a supporting domain's aggregate, or writing one (`[AggregateRootBase]`, templates) | `writing-a-supporting-domain` |
| GraphQL with HotChocolate, Fusion across modules, node ids | `graphql` |
| Value object rules as FluentValidation validators | `fluent-validation` |
| Failures in the reader's language | `localization` |
| Supabase migrations from Entity Framework | `supabase` |
| Upgrading from 2.x | `migrating-to-3` |
