# DDD diagnostics: what each one means and how to fix it

Every id below comes from a DDDToolkit generator or analyzer. The build output shows the id and the
message; the full entry, with examples, is at
`https://dylanstechstack.github.io/DDDToolkit/docs/diagnostics#ddd000xx` (lower case id), and the whole page
as Markdown at `https://dylanstechstack.github.io/DDDToolkit/docs/diagnostics.md`.

How to work with them:

- **Errors mean nothing was generated for that type.** The errors that follow are the same mistake:
  a missing base class, `Id`, `_field` or `base(id)`; CS0246 for an id the short form
  (`[AggregateRoot<Guid>]`) should have generated, in every file that names it; CS9248 for a partial
  collection property with no implementation. Fix the DDD error, rebuild, then look at what is left.
  Other errors can stay hidden until then too.
- **Fix the code, do not silence the diagnostic.** Each one names code that compiles and does not do
  what it looks like it does. Suppress only a warning the user has decided to accept, and say so.
- Most ids are reported by a generator: `#pragma warning disable` and `[SuppressMessage]` do not reach
  them, only `<NoWarn>` in the project file does, for the whole project. DDD00022, DDD00023, DDD00024
  and DDD00032 come from analyzers, so pragmas work on those.
- DDD00012 and DDD00015 to DDD00019 have never been assigned; an id missing below does not exist.

## DDD00001

Error. `[ValueObject]` or `[SingleValueObject<T>]` on something other than a record class. Declare it
`public partial record Name`, not `class` or `record struct`.

## DDD00002

Error. `[Entity<T>]` or `[AggregateRoot<T>]` on a record or struct. Declare it `public partial class
Name`: entities have identity, not value equality.

## DDD00003

Error. `[EntityId<T>]` on a plain class, struct or interface. Declare it
`public readonly partial record struct NameId;` (or `public partial record NameId;` for the class form).

## DDD00004

Warning; the id is still generated. A record struct id without `readonly`. Add `readonly`.

## DDD00005

Error. A type with a DDDToolkit attribute that is not `partial`. Add `partial` to the declaration, and
to every containing type it is nested in.

## DDD00006

Error. The annotated type is generic, or nested inside a generic type. Give it a concrete, non-generic
declaration; a type nested in a non-generic container is fine.

## DDD00007

Error. `[AggregateRoot<Guid>]` or `[Entity<Guid>]` over a raw value would generate `<Name>Id`, and a
type of that name already exists in the namespace or containing type. Either declare the entity over
the existing id, `[AggregateRoot<OrderId>]` (with `[EntityId<Guid>]` on `OrderId`), or rename one of the
two. A `partial record struct OrderId` without `[EntityId]` and without a different accessibility is
allowed: it is your half of the generated id, for adding members.

## DDD00008

Error. The type argument of `[Entity<T>]` or `[AggregateRoot<T>]` is neither an identifier (a type with
`[EntityId<T>]` or implementing `IEntityId`) nor a value type or `string`. Use a declared id or a raw
value such as `Guid`, `int`, `long`, `string` or `DateOnly`. An optional id is `OrderId?`, not
`[AggregateRoot<Guid?>]`.

## DDD00009

Error. Both `[Entity<T>]` and `[AggregateRoot<T>]` on one type. Keep `[AggregateRoot<T>]` for what is
loaded, saved and referenced from elsewhere, `[Entity<T>]` for a child inside one aggregate.

## DDD00010

Error. A property declared on a `[ValueObject]` whose setter is not `protected`. Make it
`{ get; protected init; }` (`private protected init` on an `internal` property); an IDE code fix does
this. Callers that need a changed copy use the generated `With(...)`, not `with { }`.

## DDD00011

Error. A property declared on a `[ValueObject]` with a `set` rather than an `init` accessor. Make it
`{ get; protected init; }`. A `public set` reports both DDD00010 and DDD00011; the one fix clears both.

## DDD00013

Error. A `sealed` value object record, so its always-valid twin `Valid<Name>` cannot derive from it.
Remove `sealed`. The same applies to a record class id.

## DDD00014

Warning, once per project and without a line number. The generators run here but the props file of the
`DTS.DDD.Analyzers` package was not imported, so `<DDD_Module>` is ignored and `{Module}EventNames`,
`Add{Module}Converters`, `Add{Module}IntegrationEvents` and `Add{Module}GraphQlRuntimeBindings` are
named after the assembly. Look at how the project references the generators. A `PackageReference` with
`ExcludeAssets`, or with an `IncludeAssets` that leaves out `build` and `buildTransitive`: remove the
restriction (`PrivateAssets="all"` is fine). An `<Analyzer Include="...dll" />` or a project reference
with `OutputItemType="Analyzer"`: import the package's props and targets files, or add
`<ItemGroup><CompilerVisibleProperty Include="DDD_Module" /></ItemGroup>` to the project or to
`Directory.Build.props`, which brings the name back and not the module (DDD00064). Do not rename the call sites to the assembly-named
methods. Not reported for an assembly with `[assembly: Module]`, whose generated code is named after
the module.

## DDD00020

Error. A generated collection property with a setter, such as
`public partial IReadOnlyList<OrderLine> Lines { get; set; }`. Make it get-only and change the
collection through the generated field (`_lines`) inside the entity.

## DDD00021

Warning. A field or property of an aggregate typed as another aggregate root (also in a collection, an
array, a dictionary, or as a nullable). Hold the other root's id instead, `public CustomerId Buyer
{ get; private set; }`, and take the root as a method parameter when a method needs to read it. A child
entity pointing back at the root that owns it is allowed. The project can turn the rule off with
`<NoWarn>$(NoWarn);DDD00021</NoWarn>`, but only when the user decides the two really are one unit.

## DDD00022

Warning, only when both assemblies declare a module (`<DDD_Module>` or `[assembly: Module(...)]`). A shared kernel
that sets `<DDD_Module>` only to name its code sets `<DDD_DeclareModule>false</DDD_DeclareModule>` beside it, or
it is reported as a module too. Code in one module names a type
of another module that the other module does not publish. Either depend on something it publishes (its
ids, its `[IntegrationEvent]` records, its `[ModuleContract]` read models and interfaces, or any public type of a
contracts project that sets `<DDD_ModuleContracts>true</DDD_ModuleContracts>` or `[assembly: ModuleContracts]`), or,
if the type really belongs in the contract, publish it in the module that owns it: when the owner's contracts project
says it is one, move the type there and make it public, with no mark; otherwise mark it `[ModuleContract]`. Do not add
`[ModuleContract]` to a type of a project that already says it is contracts; it changes nothing. A project named
`*.Contracts` that says neither publishes nothing by its name. That is the owning team's decision, so point it out
rather than publishing the type silently.

## DDD00023

Warning. An entity of one module stores an entity or aggregate root of another module in a field or
property. Store the other module's published id instead and react to its integration events.
Publishing the entity, with `[ModuleContract]` or in a contracts project, does not fix this and does not silence it.

## DDD00024

Warning. A type implementing `IInvariant<T>` that is not nested inside an entity or aggregate root, so
nothing ever runs it. Move it inside the entity it checks, as a nested type in a `partial` part of that
entity: `public partial class Order { public sealed class MustHaveLines : IInvariant<Order> { ... } }`.

## DDD00025

Warning. A rule nested inside one entity but implementing `IInvariant<Other>`, so the entity it sits in
never runs it. Move it into `Other`, or change the type argument to the entity it is nested in. Usually
the type argument was copied from a neighbouring rule.

## DDD00026

Warning. Two rules of the same entity return the same `Code`, so a caller cannot tell them apart. Give
each rule its own code, ideally a `public const string ViolationCode` on the rule.

## DDD00027

Error; the rule is dropped. A rule without an accessible parameterless constructor. The generator
creates one instance per entity type and reuses it, so a rule must be stateless: remove the
constructor parameters and read what the rule needs from the entity passed to `Check`. A `private`
constructor also reports; drop it or make it public.

## DDD00028

Error. `[KeyPart]` on a property of something that is not an `[AggregateRoot<T>]` or `[Entity<T>]`, such
as a value object. Remove it, or move the property to the entity that is keyed on it.

## DDD00029

Warning. A `[KeyPart]` property with a public, non-init setter. Set it once in the constructor and make
it `{ get; }` (or `private set`, `init`); a primary key value never changes.

## DDD00030

Error. `[KeyPart]` properties of one type spread over several files of a partial class, so the key's
column order is undefined. Declare them all in one part of the class, in the order the permission should have.

## DDD00031

Error. In the project of a context marked `[SupabaseMigrations]`: the build cannot write its design-time
factory, because the context is abstract or generic, has no constructor that takes its options alone (or none that
sets its `required` members), or its project does not reference `Npgsql.EntityFrameworkCore.PostgreSQL`; fix that,
or write a factory of your own beside the context, which the build then uses. In the project that turns the
Supabase export on: a marked context whose assembly has no factory or more than one, or for which that project
declares more than one itself (mark the one the export uses), or that the project cannot see, or a factory, marked
or a module's own, the build cannot create; make that a `public`, non-abstract, non-generic class with a
public parameterless constructor implementing `IDesignTimeDbContextFactory<TContext>`, for a context the exporting
project can see. The message names what is missing.

## DDD00032

Warning. `AddNodeIdValueSerializerFrom<OrderId>()` on a toolkit identifier writes a serializer that
stores nothing. Remove the call: the generated `Add{Module}GraphQlRuntimeBindings()` already registers a
working serializer for every identifier.

## DDD00033

Warning. A class is left out of the generated `Add{Module}IntegrationEvents()` registration because it
cannot be built with `new`: an outbound `IOutboundIntegrationEvent<,>` class or an
`IIntegrationEventHandler<T>` whose constructor is inaccessible, ambiguous (two longest constructors of
equal length), uses `ref`, `out` or `params`, or has parameter types the module cannot see. Give it one
public constructor whose parameters are services from the container, or register it by hand. Reported on
the `[assembly: Module]` attribute instead, it names a domain event of another project of the same module
(one without Entity Framework, such as the domain project) that this project cannot see: make the event
`public`.

## DDD00034

Warning. An event's class name ends in a version (`OrderPlacedV2`) and `[IntegrationEvent(Version = 3)]`
states another; the stated one wins and the suffix is ignored. Rename the class to the version it is
(`OrderPlacedV3`), or remove `Version` if the name was right. Code fixes do either.

## DDD00035

Error. An event's class name ends in `V0` or a version with a leading zero (`V01`), which cannot be a
version. Rename it: `V1` for a first version, or a name that does not end in `V` and digits. Digits not
after a `V`, as in `Level2Reached`, are fine.

## DDD00036

Error. Two domain events, or two contracts, of one module get the same name and version, usually two
classes of one name in different namespaces. Rename one, or pin another name on one:
`[DomainEventName("ordering.returns-order-placed")]` on a domain event, the name in
`[IntegrationEvent("...")]` on a contract. A domain event and the contract it is published as may share
a name, and so may the versions of one event.

## DDD00037

Error. Two event names that differ only in punctuation (`ordering.order-placed` and
`ordering.order.placed`) would get the same constant in the generated `{Module}EventNames`. Pin one of
them to a name that reads differently.

## DDD00038

Error. A `[RowAccess<TAggregate>]` rule has the wrong shape. Make the class `static partial` and give it
exactly one `public static bool Allows(TAggregate x, IRowUser user)` whose body is one expression (after
`=>`, or a single `return`). `IRowUser` is `DTS.DDD.Abstractions.Access.IRowUser`, and a rule that takes
`ICurrentUser` is this error. The same shape holds
for an `[AccessFunction]`, which may take `string`, `bool`, `int`, `long`, `Guid` or id parameters after the
user, and needs a one-column permission with `Shape = AccessFunctionShape.Set`. A contract declares nothing, or
one `static partial bool Allows(TKey key, IRowUser user, ...)` or `static partial AccessSet<TKey> Ids(IRowUser user, ...)`. A question
is a `static partial` extension method on `IRowUser` without a body, `this IRowUser user` first, in a top-level
`static partial [AccessFunctions]` class: `[AccessSet]`
returns `AccessSet<T>`, `[AccessScalar]` a value. A name is `schema.name`, `owner/name` or a relative
`name`, letters, digits and underscores.

## DDD00039

Error. Part of `Allows` cannot become SQL. A rule may use the aggregate's properties (including `.Value`
of a typed id and properties of a value object), constants, `user.Id`, `user.IsAuthenticated`,
`user.Role` and `user.FindClaim("path")`, `DateTimeOffset.UtcNow` (the database's `now()`), access
functions, `[AccessFunctions]` questions and `user.Sees<TKey>()`, `user.Holds<TKey>(permission)` and
`user.FellowMembers<TKey, TMemberId>()`, each asked of the rule's own `user` parameter, compared with `==`, `!=`, `<`, `<=`, `>`, `>=` and combined
with `&&`, `||`, `!`. A set-shaped question is asked only with `.Contains(...)`. Replace method calls,
locals and other objects: store the value as a property of the aggregate, or read it from a claim in
`app_metadata`.

## DDD00040

Error. The rule is on an entity of an aggregate, or on an abstract class. Put the rule on the root. The export gives
the tables of the root's entities a policy that follows the root. For a supporting domain's abstract parent, put the
rule on the application's class declared with the parent's template. A mapped class outside every aggregate, such as
the entry of a log, may have a rule.

## DDD00041

Error. A `[RowAccess]` rule reads the aggregate's entities itself, `project.Members.Any(...)`. A policy on
the aggregate's table cannot: the entities' policies ask that table back, and Postgres stops with infinite
recursion. Move the expression into an `[AccessFunction<Project>("schema.name")]` class with the same
`Allows(Project, IRowUser)` shape, and have the rule call `ThatClass.Allows(project, user)`.

## DDD00042

Error. A class marked `[AggregateRootBase]` or `[EntityBase]` has the wrong shape. A parent is an
`abstract partial class` with type parameters, the id first, constrained
`where TId : IEntityId, IEquatable<TId>`, and not nested in a generic type. The message names what is
missing; a parent that is not partial or not a class reports DDD00005 or DDD00002 instead. Classes
declared with its template get nothing generated until it is fixed, and report no diagnostic of their own; the
compiler errors in them come from the missing base class and go away once the parent is fixed.

## DDD00043

Error. The first type argument of a template attribute (`[Subscription<Guid>]`) is not an entity id.
Templates never generate an id: declare `[EntityId<Guid>] public readonly partial record struct SubscriptionId;`
(in the contracts project when other modules refer to it) and use `[Subscription<SubscriptionId>]`.

## DDD00044

Error. The template's parent takes a type argument from the class declared with another template, and
neither this project nor the projects it references declare one. Add that class, with the attribute the
message names, once, for example `[Subscription<SubscriptionId>] public sealed partial class ShopSubscription;`.
A class in a referenced project counts, so do not add a second one here if another module already has it.
The IDE offers a code fix that declares it next to the class the error is on, named with that class's
prefix and declared with the id named after the parent's id parameter (`TTenantId` gives `TenantId`), or,
when no id has that name, after the template (`OrganizationUnitId` for `[OrganizationUnit]`).

## DDD00045

Error. Two or more classes are declared with the template the message names, so the parent cannot tell
which one to take its type argument from. Keep one. A `[TemplateRegistration]` method reports it too, when
one of its `[TemplateType]` parameters finds several classes.

When the message does not end in "keep one", the template allows several classes (`AllowSeveral = true` on
its marker) and the registration is written once per class, as `AddCommentsForShopInvoiceComment()`; do not
delete a class. Two templates of the method each have several classes: call the package's generic method
for these, with the type arguments written out. Two classes share a name: rename one. "The registration of
each would be called '...'": the package names its registration after something the class says of itself,
such as the aggregate it belongs to (`[Member<..., Document>]` gives `AddDocumentMembership`), and two classes
say the same; make them differ, which for Membership means one member class per resource.

## DDD00046

Error. The template attribute does not fit its parent: the marker names no parent, a parent of the wrong
kind (`[AggregateRootTemplate]` needs an `[AggregateRootBase]` parent, `[EntityTemplate]` an
`[EntityBase]` one), or its own type arguments plus its `[TemplateArgument]`s do not fill every parent type
parameter exactly once, or a parameter that takes the application's class (`Take = TemplateArgumentKind.Type`)
is constrained `new()`, which a generated entity never meets. It is reported on the attribute when the package
is built. This is a bug in the package that declares the attribute; report it there rather than working
around it. More type arguments on the attribute than the parent takes are not this error: they are the
template's own, for a registration to take.

## DDD00047

Error. The class is declared more than one way: two of `[AggregateRoot<T>]`, `[Entity<T>]`,
`[AggregateRootBase]`, `[EntityBase]` and a package's template attributes (`[AggregateRoot<T>]` with
`[Entity<T>]` is DDD00009 instead). Each gives the class a base class. Keep one; the template when the
class extends what a package ships.

## DDD00048

Error. A class a template takes with `Take = TemplateArgumentKind.Type` does not meet a constraint of the
parent's type parameter, usually an interface the parent creates it through
(`IInvoiceLineFactory<ShopInvoiceLine, InvoiceLineId>`). The message
names the class and what it needs. Add it to that class; nothing is generated for the class that takes it
until then.

## DDD00049

Error. The project declares a class with one of the templates of a package's `[TemplateRegistration]`
method (such as `modelBuilder.AddTenancy()`), so it gets that method closed over its classes, and no class
is declared with another template the method needs, here or in a referenced project. Reported once per
missing template, naming every registration that needs it; where a class's parent takes a type from that
template, DDD00044 on that class says it instead. Declare the class the message names, once, for example `[TenantAggregate<TenantId>] public sealed partial class ShopTenant;`; the
same code fix as DDD00044 does it. Until then the call without type arguments does not exist, and its
CS0411 or CS0305 goes away with this error. Reported on the `[assembly: Module]` attribute, the project
declares none of the classes and takes them from the projects of its module (a module's infrastructure
project next to its domain project): declare the missing class in the project that declares the others;
there is no code fix, since it would declare it in the wrong project.

## DDD00050

Error. A class a `[TemplateRegistration]` method takes with `Take = TemplateArgumentKind.Type` does not meet
a constraint of the method's type parameter, usually an interface. The message names the class and what it
needs. Add it to that class; no registration is written until then. An id the method takes is reported the
same way when it is a class where the method asks for a struct, or the other way round: declare the id as a
`readonly partial record struct`. A later type argument of the template (`[Comment<CommentId, StaffId>]`,
taken with `Argument = 1`) is reported when the type written there misses a constraint of the method: use a
type that meets what the message names. "Requires an entity or an aggregate root, whose id it takes": the
type argument must be a class declared `[AggregateRoot<TId>]`, `[Entity<TId>]` or with a template, such as
the resource in `[Member<ShareId, UserId, NamedRole, Document>]`. "Requires an aggregate root": the type
argument names a child entity (`[Entity<TId>]`) where the registration needs an aggregate; name the aggregate.
"Requires a type with a name of its own": the registration is named after that type argument, so it cannot
be an array.

## DDD00051

Error. An argument of a set-shaped question (an `[AccessSet]` method, or `Ids(...)` of a set-shaped access
function or contract) reads the row: a column, or a question about the row. The policy asks the set once
per statement as `column = ANY (ARRAY(SELECT f(args)))`, so its arguments must be constants, the caller or
the enclosing access function's own parameters. Only the argument of `.Contains(...)` may read the row. To
ask about the row, use an access function's `Allows` or an `[AccessScalar]` question instead.

## DDD00052

Error. A function is named without a schema (`"tickets_i_watch"`), so its name is relative to its owner,
and there is none: the assembly has no `[assembly: Module("...")]` and the class has no
`[AccessFunctions(Owner = "...")]`. Add either, or write `schema.name`. The logical name is then
`owner/name`, which the export writes in the schema of the context that defines the function.

## DDD00053

Error. A type argument a template supplies does not meet a constraint of the parent's type parameter: one
of the attribute's own (`[TenantAggregate<TenantId>]`), the id first, or an id the template takes from
another class. Almost always the id is a `partial record`, a class, and the parent says
`where TId : struct`, as every Tenancy parent does. The message names the type, the parameter and what it
requires. Declare the id as `[EntityId<Guid>] public readonly partial record struct TenantId;`. Every class
whose parent takes that id reports it, so one change clears them all, and the errors about their missing
base classes go with it. Other constraints, such as an interface, are judged only of a type from a
referenced project or one that is not `partial`; for a `partial` type in the same project a missing
interface is still CS0315 in generated code: add the interface to the type the error names. "Requires
'IEntityId'" next to DDD00003, DDD00005 or DDD00013 on the id means the id itself was not generated: fix
that error and this one goes with it.

## DDD00054

Warning, in the project that turns the Supabase export on. A referenced package declares itself a contributor
of row level security (`[assembly: RowAccessContribution(typeof(X))]`), so its SQL is written because the project
references it, but its class takes something the application marks nothing for, so none of its SQL reaches the
migrations. Mark the static property or field the message names with the attribute it names, where the value is
declared: the resource's rules `[MembershipRules<TMember>]` for Membership on Postgres, one per member class. Do
not write a class that derives from the package's, and do not list anything with `UseRowAccessContribution`
(that is DDD00072). If the application must not have the package's SQL, add
`[assembly: LeaveOutRowAccessContribution(typeof(X))]` to the project that runs the export instead of `<NoWarn>`.

## DDD00055

Warning, in the project that turns the Supabase export on. A `[SupabaseMigrations]` context, or factory, whose
assembly and whose context's assembly both declare no module, so its migration files are named after the
context's class and the export would recognize none of them after a rename of the class. Set
`<DDD_Module>Name</DDD_Module>` in the project that holds the context, or add `[assembly: Module("Name")]`; where
files already exist under the context's name, use that name for the module, or rename the files once.

## DDD00056

Error. An interface marked `[AccessRequests]` that no access behavior can be written for: it does not derive
from `DTS.DDD.Access.IRequireAccess`, has type parameters, is nested in a type or `file`-local, or gives
its behavior the same name as another marked interface of its namespace (`IBillingRequest` and `IBilling`
both give `BillingAccessBehavior`). Declare it at namespace level as `[AccessRequests] public interface
IBillingRequest : IRequireAccess;`, or rename one of the two. Until then nothing asks the access checks for
its requests.

## DDD00057

Error, on an `[AccessRequests]` interface. The referenced `DTS.DDD.Abstractions` is of another version than the
analyzers, and declares `IPipelineBehavior<,>`, or `IStreamPipelineBehavior<,>` for the messages answered with a
stream, with a shape the generator does not know, so no behavior is written. Reference the packages of one version.
Until then, remove `[AccessRequests]` and write the behavior by hand: a class implementing
`IPipelineBehavior<TMessage, TResponse>` constrained to the interface, whose `Handle` awaits
`AccessChecks<TheInterface>.RequireAsync(message, cancellationToken)` and then awaits the next step inside
`using (checks.BeginWork(message, isQuery: message is IBaseQuery))`, in the same method (an operator's command runs as
operator work there); register it as an open generic `IPipelineBehavior<,>`, scoped. The stream behavior begins no
work. A module with stream queries needs the same for
`IStreamPipelineBehavior<,>`: they pass no `IPipelineBehavior<,>`.

## DDD00058

Error, on a class, struct or interface that implements an `[AccessRequests]` interface and the mediator's
`INotification`. The mediator publishes a notification through no pipeline, so the generated access behavior
never sees it and nothing asks the requirement it declares. Take the `[AccessRequests]` interface off the
notification. If the work needs a check, send it as a command or a query that implements the interface; if
only some callers may publish it, call `AccessChecks<TheInterface>.RequireAsync(request, cancellationToken)`
with a request of the module's before publishing.

## DDD00059

Warning, on the aggregate a `[Member<TId, TMemberId, TRoleId, TResource>]` class names as its resource
(`DTS.Membership`). The package's generator writes a private `Members` property on that
aggregate, a `MemberList<TMember, TId, TMemberId, TRoleId>`, and could not: the message lists what it could
not tell. The aggregate needs:

- One get-only `partial` collection of the member class (`IReadOnlyList<T>`, `IReadOnlyCollection<T>` or
  `IEnumerable<T>`).
- One property of `TMemberId` marked `[Owner]`. A class marked `[OwnersByRole]` has no `[Owner]` property. A class with
  both attributes gets DDD00059.
- A `Create()` on `TId`. The generator writes it for an `[EntityId<Guid>]`. An id over a `long` declares it itself.

A member id that
another generator writes, the id of an `[AggregateRoot<Guid>]`, cannot be seen by it: declare that id with
`[EntityId<Guid>]` yourself. Add what is missing,
for example `[Owner] public UserId OwnerId { get; private set; }`. If the
shape cannot be told (codes kept elsewhere), write
the property by hand on the aggregate, which also silences the warning:
`private MemberList<DocumentShare, DocumentShareId, UserId, NamedRole> Members => new(_shares, OwnerId, codes);`.
Do not rename a hand-written list to dodge the warning: any member of that `MemberList` type counts.

## DDD00060

Warning, on a `[Member<TId, TMemberId, TRoleId, TResource>]` class whose `TResource` cannot be its resource:
either `TResource` is no aggregate root (a child entity, the member class itself, a plain class), or it keeps
its members as another member class already, in a collection of that class. A resource has one member class:
name the aggregate root the members belong to, or remove the extra member class. The list of the class the
resource keeps is still written. In a project that also references `DTS.Membership.EntityFramework`
the same mistake is DDD00045 or DDD00050 instead, an error, on the same class.

## DDD00061

Warning, on a call to `Handle` of a mediator handler (`ICommandHandler`, `IQueryHandler`, `IRequestHandler`, their
stream kinds, or a class implementing one) whose message implements an `[AccessRequests]` interface, and on a
reference to such a `Handle` made into a delegate. The call skips the pipeline, so the generated access behavior
never asks what the request requires. Send the request instead: `await sender.Send(request, cancellationToken)`,
or `sender.CreateStream(...)` for a stream query, with an `ISender` injected where the handler was; the code fix
does this when an `ISender` or `IMediator` is already in reach. It is not reported in a test project
(`IsTestProject` or `IsTestingPlatformApplication` set), for `base.Handle` in an overriding handler, for a
decorator that hands its inner handler the message it was given, or for constructing or injecting a handler.
A generic dispatcher over an unconstrained message type parameter is not seen: send through `ISender` there. A call that is meant elsewhere gets `#pragma warning disable DDD00061` with
the reason. Do not hide it by calling a method of the handler's own instead: the check is skipped all the same.

## DDD00062

Error. A class marked `[GraphQLSchema("admin", OperationType.Query)]` also carries something HotChocolate's own
generator registers, which would put its fields into every schema: `[QueryType]`, `[MutationType]`,
`[SubscriptionType]`, `[ExtendObjectType]`, `[ObjectType]`, a base class such as `ObjectTypeExtension`, or a static
method marked `[Query]`, `[Mutation]` or `[Subscription]`. Remove what the message names; the attribute on the class
says what its public static methods are. Also reported when the attribute names no schema (use the name the schema
is registered under, `AddGraphQLServer("admin")`), for a generic class, a `file` class or one that is private or
protected inside another (make it a non-generic internal class), for an instance method (make it static), for a class
with no field, for two methods that are one field (two overloads, or `GetX` beside `GetXAsync`: rename one or give it
a `[GraphQLName]`), and for a method whose name another has and that takes a parameter of a type another generator
writes, such as a data loader's interface (give the method a name of its own).

## DDD00064

Warning, at the project file. `<DDD_Module>` reached the generators but the `DTS.DDD.Analyzers` package's
targets file, whose build step declares the module, was not imported: the generators arrived as an analyzer
assembly or a project reference with `OutputItemType="Analyzer"`, and the property through the props file alone
or a hand-added `<CompilerVisibleProperty Include="DDD_Module" />`. The code is named after the module and the
project is no module: events without the module's name, no boundary, no `AddTenancy()` or converters across the
module's projects. Import `DTS.DDD.Analyzers.targets` beside the props file, or add `[assembly: Module("Name")]`.
Do not silence it with `NoWarn` unless the project is meant to be no module, and then set
`<DDD_DeclareModule>false</DDD_DeclareModule>` or drop `DDD_Module` instead. An `.editorconfig` `[*.cs]` severity
does not reach it; a `.globalconfig` or `<WarningsAsErrors>` does.

## DDD00065

Info, in the project that declares Tenancy's classes (or another package's that asks with
`[assembly: TemplateFacade]`), once per class not written: a class the package asks for, such as `SeatService` (the
package's class's name without its type parameters; Tenancy asks for `TenantService`, `OrganizationService`,
`SeatService`, `RoleService`, `InvitationService` where an invitation class is declared, `TenancyAccessManager` and
`TenantToProvision`), is not written, so every project above that takes a `SeatService` fails with CS0246. Read the
message for why. A template with no class: declare that class next to the others, once
(a module split over two projects hears this in the first and gets the class in the second; nothing to do).
Several classes of one template: keep one. A class that does not meet a constraint: give it what the message
names. A type of that name in a namespace of the project: rename it, or name the class otherwise with
`[assembly: TemplateFacadeName("SeatService", "ShopSeatManager")]` in that project. Never
answer it by writing the nine-type alias in the projects above.

## DDD00066

Error, on a package's switch such as `[assembly: GenerateTenancyClasses]`: a class or an id it would write is
not written, because something of the project is in the way. A class of the project of the class's name in the
root namespace that is meant to be the package's class: put the template on it, `[RoleAggregate<RoleId>]`, and it
is the package's. Any other type of that name, the project's or a referenced project's, or a namespace of it (a
folder `Organization/` directly under the project): declare the package's class yourself under another name
(`[RoleAggregate<RoleId>] public sealed partial class ShopRole;`) or rename what is in the way. A type of the id's
name that is no entity id: mark it `[EntityId<Guid>]` or rename it. An id of that name the generator writes for an
`[AggregateRoot<Guid>]` class of the project: rename that class, or declare the package's class under another name
with an id of its own. Several ids of one name in the project or the projects of its module: keep one. The classes
that take from the one in the way are left out with it, with no id, and nothing else reports them; DDD00049 does
not follow it. Never answer it by deleting the switch and writing every empty class by hand.

## DDD00067

Error, on a class declared with a template whose package makes the ids of new classes itself (Tenancy's tenant,
unit, seat, role and invitation). When the package's switch wrote the class it is on the id, or on the switch when
the id is another project's (the code fix still goes to the id). The id cannot make a new one with `Create()`. Ids
are made in code before the save, never by the database. The message says what is missing:

- An `[EntityId<T>]` over a `long`, an `int` or a `string` (an `[EntityId<Guid>]` gets `Create()` from the
  generator): add `public static TenantId Create() => new(...);` to its partial declaration, with a value made in
  code (a snowflake or a number of a HiLo block for a `long`; a HiLo number for an `int`, which a snowflake does not fit).
- An id written by hand, without `[EntityId<T>]`: add the `Create()` and `ICreatableEntityId<TenantId>`, since no
  generator completes it.
- A fitting `Create()` without the interface: add the interface, or, for an id of a project that does not target
  `net10.0` or `net11.0`, target one of them there; only those builds of DTS.DDD.Abstractions have the interface.
- A `Create()` that is not `public static` or answers another type: make it fit.

The code fix adds a `Create()` stub that throws, the interface, or both; replace the stub's body. Do not switch the
id to a `Guid` unless the application wants that key type, and do not bring back an option or a database default
for it. Other ids need no `Create()`.

## DDD00068

Warning, at the project file. `<DDD_ModuleContracts>true</DDD_ModuleContracts>` asks the generator to write
`[assembly: ModuleContracts]`, and the project cannot name that attribute: it references a `DTS.DDD.Abstractions`
older than the attribute, or none. The project publishes nothing by the property, and the other modules would hear
DDD00022 for each of its types. Reference the `DTS.DDD.Abstractions` of the same version as
`DTS.DDD.Analyzers` (as `DDDToolkit` brings both, a project that references `DDDToolkit` has it). Only if the
version cannot move, mark the published types `[ModuleContract]` and drop the property. Do not silence it with `NoWarn`.
An `.editorconfig` `[*.cs]` severity does not reach it; a `.globalconfig` or `<WarningsAsErrors>` does.

## DDD00069

Warning, in the project that turns the Supabase export on. A module (an assembly with `DDD_Module` or
`[assembly: Module]`) offers its own SQL with `[assembly: RowAccessContribution(typeof(X))]`, and this project
does not list it, so the trigger or policy it writes is not in the migrations. Add
`[assembly: UseRowAccessContribution(typeof(X))]` to the project that runs the export, as the message says (a
class derived from it, or a generic one closed with the application's types, where the message says so). Do not
take the module's declaration out to silence it: that declaration is what makes a forgotten line heard. Only if
the database must not have the module's SQL, suppress it with `<NoWarn>` and say why.

## DDD00070

Error, at a property or field in a library. It is marked for a package's row access contribution
(`[TenancyCatalogue]`, `[TenancyOperators]`, `[MembershipRules<TMember>]`, or another attribute that carries
`[ApplicationMark]`) and is not public, in public types, with a public getter, so the project that runs the export
does not see it and would make the package's contribution as if nothing were marked. Make the member public and
static in a public class, with a public getter. Do not move the mark to a copy of the value: mark the value the
host runs with.

## DDD00071

Error, in the project that turns the Supabase export on, at the marked member where it is in that project. A
package's row access contribution cannot be made from what the application marks. Two members marked with an
attribute the package takes once (two `[TenancyCatalogue]`, or two `[MembershipRules<T>]` for one member class):
keep the one the host runs with and take the mark off the other. A marked member of the wrong type: mark the
value the package takes, the `ApplicationCatalogue` you hand `TenancyOptions.Catalogue` and not a
`TenancyCatalogue` built from it. A member that is not static, has no getter or sits in a generic type: make it
a public static property or field of a public non-generic class. (One that is internal in another project is not
seen here at all; that project reports it, DDD00070.) A message
that ends "That is the package's to fix" is about the package's own class; report it, or leave the package out
with `[assembly: LeaveOutRowAccessContribution(typeof(X))]` and write those policies yourself.

## DDD00072

Error, on an `[assembly: UseRowAccessContribution(typeof(X))]` line, or about a class another project declares
with `[assembly: RowAccessContribution]`. `X` is a package's contribution, a class derived from it, or its closing
over a type the package already closes it with, and the package writes it already because the project references
it. Delete the line and the pass-through class (`public sealed class X() : TenancyRowAccessContribution(...)`),
and mark what the class handed over instead: `[TenancyCatalogue]` on the application's `ApplicationCatalogue`,
`[TenancyOperators]` on the operators' token roles, `[MembershipRules<TMember>]` on each resource's rules. Only
when the application writes the package's SQL with its own class on purpose, keep the line and add
`[assembly: LeaveOutRowAccessContribution(typeof(PackageContribution))]`.

## DDD00073

Warning, at an `[assembly: LeaveOutRowAccessContribution(...)]` line in the project that turns the Supabase export
on. The line leaves nothing out. Its `Context` is no class derived from `DbContext` (or an open generic one): name
the context whose access file the package's SQL is kept out of. Its type is no contribution a referenced package
declares, or a closing the application marks nothing for: take the line out. Its type is a module's own
contribution: take that module's `[assembly: UseRowAccessContribution]` line out instead, which is the only thing
that writes it.

## DDD00074

Warning, at `CreateDbContext` of an `IDesignTimeDbContextFactory<TContext>` in a project that references
`DTS.DDD.EntityFramework`, whose class calls none of `UseDDDToolkitDesignTime`, `UseDDDToolkit`,
`UseDDDToolkitCore` and `MigrationsHistoryTable`. `UseDDDToolkit` keeps the migration history in the context's
default schema; without the call `dotnet ef` and the Supabase export record it in `public` or `dbo`, where the
application never reads it. Add `.UseDDDToolkitDesignTime()` after the provider:
`new DbContextOptionsBuilder<OrderingContext>().UseNpgsql("Host=unused").UseDDDToolkitDesignTime().Options`; the
code fix does exactly that. Where a helper of another class makes the options, add the call after the helper. Only
for a context the host does not wire with the toolkit, name the history in both the factory's and the host's
options instead, `MigrationsHistoryTable(HistoryRepository.DefaultTableName)`. Never answer it by writing
`MigrationsHistoryTable(..., schema)` in the factory alone. A context marked `[SupabaseMigrations]` needs no factory
written by hand: the build writes one beside it that makes the call, so delete a hand-written one that adds nothing.

## DDD00075

Warning, once per name: two classes a package asks for have one name where this project sees them, `SeatService`
twice (and the other six of Tenancy's): two modules each declare Tenancy's classes. At the project file of a project that references
both modules' domain projects (the host, a test project), where naming it is CS0433; on the first Tenancy class of a
module's project that references the other module's domain project (it still gets its own, which its own code binds
to with CS0436, and every project above sees both); or on the first class of a project whose own two classes come to
one name. Copy the line the message writes out into the project it names, the one that declares that module's
classes, beside `[assembly: Module]` or the switch, with `using DTS.DDD.Abstractions.Attributes;`:
`[assembly: TemplateFacadeName("SeatService", "CustomersSeatService")]`, one line per class the message names, or any
other name a class can have that no namespace or type in the global namespace has (not the module's root namespace),
and take that module's services by it above. Where the message names an existing line, give another name in that line instead of adding one.
Never answer it with a `using` alias in the host, or by renaming a module.

## DDD00076

Warning, at an `[assembly: TemplateFacadeName("...", "...")]` line that changes nothing. The message says which case
applies:

- The line names no class that a package asks for. Write the name of the package's class without type parameters, as the
  message lists it.
- The line names two classes. Write the name of the class with its namespace.
- The line names a class and is in a project that declares none of the classes. Move the line into the project that
  declares the classes.
- The line names the alias of an interface and is outside the module. Any project of the module can name the alias. For
  example, the application project names `IStoredFileByIdDataLoader` when only that project references the package of
  the DataLoaders.
- An earlier line names the class already, in this project or in a project of the module. Keep one line.
- No class can have the name, or a namespace or a type in the global namespace has the name, such as the root namespace
  of the module. Give another name.

In a module split over two projects, either project may give the line for a class.

## DDD00077

Error, on a request whose module's interface is `partial` (so the compiler no longer asks for the property) and
that says nothing of what it requires. Put the requirement attribute on it that says who may send it: `[SignedIn]`,
`[InTenant]`, `[RequiresPermission(permission)]` for the whole tenant, a permission marker on the member where the
permission is held (`[AtUnit(permission)]`, `[OnResource(permission)]`),
`[SeenWith<TResourceId>(permission)]` on a list, `[Operator]` on a request of the application's operators (with
`[ForTenant]` on the tenant a command acts in), `[AllowAnonymous]` only
where anyone may send it, `[OrOwn]` on the member beside the permission for the caller's own or the permission. Stack
several where all must hold. Two permissions in two places need a marker on each place. Answer `RequiredAccess` instead
only for a case of the module's own, a requirement computed from the request's values, or one caller or another
(`AccessRequirement.Any`). A request of another project than its interface answers `RequiredAccess`. Never
answer it with `[AllowAnonymous]` to make it build, and never with system work: there is no such requirement. Do not
add a module default (`[AccessRequests, InTenant]` on the interface) only to silence this: a default is the module's
choice, made where nearly every request requires the same, and then a command that forgets its permission requires the
default without a word. Where the module has one, a request that states nothing is not reported.

## DDD00078

Error: a requirement attribute or a permission marker, and `RequiredAccess`, on one request. C# uses the property, and
the attribute does nothing. Keep the attribute where the requirement reads no value of the request, and delete the
property. Keep the property where it computes the requirement, and delete the attribute. "Through 'ISomeRequest'" in the message: an interface between
the request and its module's gives the property a default, which C# takes; implement the module's interface instead,
or drop the attribute.

## DDD00079

Error: `[AllowAnonymous]` beside another requirement attribute. Stacked attributes all hold
(`AccessRequirement.All`, in the order written), so anyone beside a permission contradicts it. Keep the one the request
requires; a request anyone may send says `[AllowAnonymous]` alone. Two other requirement attributes are no diagnostic:
they stack. A request holds to the attributes of the requests it derives from too, theirs first, so `[AllowAnonymous]`
on one that derives from a request carrying a requirement is reported as well: do not derive it from that request.

## DDD00080

Error, at a marker, the attribute or the request. A permission marker's argument is the permission that the caller
holds at the marked member. A request requires every marker on it, also two of one kind. The generator combines the
calls with `AccessRequirement.All`, after the attributes on the request, in the order written. The message names one
of these cases:
- a bare `[AtUnit]` on a request's member: write `[AtUnit(permission)]`. Without an argument it is a constant's level.
  A bare `[OnResource]` does not compile (CS7036);
- `[ExpectedVersion]` without `[OnResource]`: mark the resource, or remove the version;
- a bare `[ExpectedVersion]` beside `[OnResource]` on two kinds of resource: name the resource, `[ExpectedVersion<Document>]`;
- `[ExpectedVersion<TResource>]` with no `[OnResource]` on that resource's id: name a resource that a marker is on;
- a version beside two `[OnResource]` of one kind: write `RequiredAccess`;
- a version twice for one marker;
- a marker on a class's primary-constructor parameter: mark the property. A positional record parameter is fine;
- a marker on a private or protected property: give it a public or internal getter;
- `[RequiresPermission]`, a permission without a marker, where no referenced package declares where such a permission
  is held, as in a project with Membership and no Tenancy: put the permission on the marker, `[OnResource(permission)]`.

A marker that a base request declares is a requirement of every request that derives from it. So a bare marker is
reported at the base and at each derived request. A derived record's positional parameter may have
`[AtUnit(permission)]` even where its base declares the property. A module default of `[RequiresPermission(permission)]`
on the interface is held for the whole tenant, so it needs Tenancy.

## DDD00081

Error, at the marker, for each marker separately: the marker is on a member of the wrong type. `[AtUnit(permission)]` goes on the
application's unit id (the id of the class declared `[OrganizationUnit<TUnitId>]`), `[OnResource(permission)]` on the id of a
resource with members (the aggregate root a `[Member<..., TResource>]` class names), `[ExpectedVersion]` on a `long?`. Move the marker to the member the
message names, or fix the member's type. A unit or resource that may be null is computed:
`RequiredAccess => Unit is { } unit ? TenancyAccess.AtUnit(permission, unit) : TenancyAccess.AtTenant(permission)`.

## DDD00082

Error, on a message of the toolkit's mediator that is no query (a command, `ICommand` or `IStreamCommand`, or a plain
`IRequest` or `IStreamRequest`) and carries a requirement its package declares for queries only:
`[SeenWith<TResourceId>(permission)]` (refuses nobody, the query's statement filters). Make it a query (`IQuery`,
`IStreamQuery`) if it only reads. If it changes something, require the permission where it acts,
`[OnResource(permission)]` on the resource. The same requirement written as
`RequiredAccess` on a command is not reported; do not write it so. Tenancy's `[Operator]` is not queries-only: on a
command the pipeline runs the handler as operator work.

## DDD00083

Error, on a request whose requirement attributes nothing turns into `RequiredAccess`. Read the message: declare the
module's interface `partial` (`[AccessRequests] public partial interface IBillingRequest : IRequireAccess;`), implement
the module's interface, move the request into the project that declares it, or, for a generic request, one nested
private, or one that implements two partial module interfaces (C# takes neither's property, CS8705), answer
`RequiredAccess` itself (or make the nested type internal, or implement one interface). At an interface: a requirement
attribute there is a module default, read only on the module's interface, `[AccessRequests]` and `partial`; declare it
partial, or, on another interface (one between the module's and its requests), move the attribute to each request or
answer `RequiredAccess` in that interface.

## DDD00084

Warning, at a stacked requirement attribute that a neighbour already requires. Remove the attribute that the build reports. The
build reports:

- `[InTenant]` beside `[RequiresPermission]`, `[AtUnit(permission)]` or `[AtAnyUnit(permission)]`. Only a seat in the tenant or
  system work there holds a permission of Tenancy's.
- `[SignedIn]` beside `[Operator]`.
- `[SignedIn]` beside `[OwnOnly]` with `[Own]` on a `Guid`. Only a signed-in caller has an identity.
- `[InTenant]` or `[SignedIn]` beside `[OwnOnly]` with `[Own]` on the seat id.
- `[InTenant]` beside a permission of Tenancy's with `[OrOwn]` on the seat id. The caller is in the tenant in both cases.
- An attribute that the base request already has.
- An attribute on a sealed request that repeats the default of its module, such as `[InTenant]` on a request of an
  `[AccessRequests, InTenant]` module. The request takes the default. The build does not report the attribute on a request that
  another request derives from.

The build does not report:

- `[InTenant]` with a `[ForTenant]` member beside a permission. `[InTenant]` also checks the tenant that the member names, so
  keep the attribute.
- `[SignedIn]` beside `[RequiresPermission]`, with or without `[OrOwn]`. `[SignedIn]` refuses system work.
- `[InTenant]` beside a permission with `[OrOwn]` on a `Guid`.

A package declares what its requirement implies with `Implies` on its mark. A package declares what the caller's own value
implies with `Implies` on `[assembly: OwnedByCurrentUser]`.

## DDD00085

Error, at the marker or the request: a caller's-own attribute in the wrong place. The rules:
- `[OrOwn]` goes on the member that names the caller's own, beside the request's only permission, on a marker, in
  `[RequiresPermission]` or in an attribute of a package with `IsPermission = true` on its `[StatesRequirement]`, such as
  `[RequiresOperatorPermission]`. Without a permission, add one, or mark the member `[Own]` for the caller's own alone.
- Beside two or more permissions, `[OrOwn<TResource>]` names the resource of the `[OnResource]` it pairs with. A bare
  `[OrOwn]` there, `[OrOwn<TResource>]` that names a class no marker is on, and `[OrOwn]` beside two permissions of one
  kind are reported. Compute those as `RequiredAccess`.
- `[Own]` on a member that the request declares states `[OwnOnly]`. `[OwnOnly]` on the request is optional.
  `[OwnOnly]` needs a member marked `[Own]`. A member has one mark, once. A request that derives from a request with `[Own]` keeps
  that requirement. On a member inherited from a base class that is no request of a module, `[Own]` needs `[OwnOnly]`.
- `[OrOwn]` never pairs with `[AtUnit(permission)]`, because a caller could send a unit where it holds the permission
  together with another person's seat. Compute such a requirement as `RequiredAccess`.
- Beside `[OnResource]` it is allowed. Membership's `[PermissionMarker]` names
  `OwnAlternative = nameof(MemberAccess.Sees)`, so the caller's own way through must still see the resource. The line
  is `Any(All(Own(member), MemberAccess.Sees(permission, resource)), MemberAccess.On(permission, resource))`.
- A mark on a class's primary constructor parameter or a private property: mark a property with a public or internal
  getter.

## DDD00086

Error, at `[OrOwn]` or `[Own]`: nothing says what the caller's own value of the member's type is, or the member may be
null. A `Guid` is the caller's verified identity (the core), the application's seat id the caller's seat (Tenancy).
For a type of the application's own, write a small `IOwnedByCurrentUser<T>` beside the requests (`T? Find(ICurrentUser user)`,
public where another project declares it) and register it in the host, `services.AddOwnedByCurrentUser<T, THandle>()`.
A nullable member: compute the requirement as `RequiredAccess`. A `string`, a class or an enum never has an own (the
case compares a struct that is `IEquatable` of itself): mark the member that names the caller's id instead. The id of
an aggregate root that marks its owner `[Owner]` is not reported: `[Own]`/`[OrOwn]` on it is about the owner, and
the line is `AccessRequirement.OwnerOf(request.Board)`; for the id of one that marks none, mark the property that
names its owner `[Owner]`, or write a handle of the id. A handle of the id itself wins over the owner.

## DDD00087

Error, at `[Owner]` or at the request: `[Owner]` goes on one instance property of an aggregate root itself. Not on an
entity inside an aggregate (mark the root's property), not on a type that is no aggregate root, not on a static
property, and once per aggregate (several owners are members: use Membership). At a request: an id that is the id of
two aggregate roots that each mark an owner; give each aggregate an id of its own.

## DDD00088

Error, at `[Owner]` or at the request's `[Own]`/`[OrOwn]`: the owner's type has no own. At the property: a `string`,
a class or an enum can never be compared; mark the property that names the owner's id (a `Guid`, the seat id, or an
id of the application's own). At the request: nothing the requests' project sees says what the caller's own of the
owner's type is; write a small `IOwnedByCurrentUser<T>` beside the requests and register it,
`services.AddOwnedByCurrentUser<T, THandle>()`. A nullable owner is fine: a row whose owner is null is nobody's.

## DDD00089

Error, at a requirement attribute on a module's interface (`[AccessRequests, ...]`): it may not be the module's
default, which every request that states nothing takes, a command that forgot its permission included. `[AllowAnonymous]`
(a forgotten requirement would let anyone in): put it on each request anyone may send.
`[SeenWith<TResourceId>(permission)]` or another queries-only one (a command would take it): put it on each query.
`[Operator]` (its `AttributeUsage` allows no interface, CS0592 too): put it on each request of the operators. `[OwnOnly]`
(it reads a member marked `[Own]`): put it on each request about the caller's own. An attribute whose class's
`AttributeUsage` leaves out `AttributeTargets.Interface` (CS0592 too): add `Interface` to the class, where it is the
application's own and may be a default, or put it on each request. Defaults that work: `[SignedIn]`, `[InTenant]`,
`[RequiresPermission(permission)]` (for the whole tenant), and an application's own `[StatesRequirement]` attribute that allows an
interface; several are `All`, in the order written.

## DDD00090

Warning, from the build that runs the Supabase export: the names of resources with members differ from the ones the
newest access file recorded. A resource is named after its class, made plural (`Board` is `boards`), and the name
is the argument `Resource` of its refusals (`boards` on `Membership.Member.Duplicate`) and what its database functions are called
(`boards_i_see`). A class renamed on purpose that should keep its name says `[Members("Boards")]` on the class; one
that should take the new name needs nothing, and the warning is gone once the new access file is written. Do not
rename the class back to dodge it.

## DDD00091

Error, at `[Members("...")]` on a resource class: the name cannot be converted to a code and a function name. Write
it as a class's name (`People`, `CraneBoards`) or as it comes out (`crane-boards`): letters and digits, `-` or `_`
between words, starting with a letter, ending with neither separator. It is not made plural.

## DDD00092

Error, on a `[Permissions]` class or its constants (`DTS.DDD.Access`): the class is not `static`; a public
`const string` has no level; a level (`[AtTenant]`, `[AtUnit]`, `[On<TResource>]`) is on a field that is no public
`const string`, or on a constant of a class not marked `[Permissions]`; one permission is declared twice; or a level has a
permission argument, `[AtUnit(permission)]` on a constant. That form is a request's marker. On a constant, write
`[AtUnit]`. Make the class
`public static`, give each permission exactly the level where it is asked, and name a permission by its one
constant.

## DDD00093

Error, on a constant marked `[On<TResource>]`: `TResource` is no resource with members (no
`[Member<TId, TMemberId, TRoleId, TResource>]` class names it), or a second permission of that resource says
`ManagesMembers` or `NamesOwner`, or says `EveryMember` for a kind that the first one also lists, or a permission is declared
twice on it. Name the aggregate root whose members hold it, and keep one permission per setting. Two `EveryMember` permissions
are fine when their `Kinds` have no kind in common, for example `Kinds` left out (inside the organization) and
`Kinds = [HarborSeatKinds.Guest]`. Membership's analyzer also reports it at a request's
`[OnResource(permission)]` when the permission is declared only on another resource, or with no level on a resource. The
rules of the marked resource never give such a permission. Name a permission declared on the marked resource, or mark
the id of the resource it is declared on.

## DDD00094

Error, at `MembershipRules.For<TResource>(...)`: no permission is declared `[On<TResource>]` in this project or the
projects it references. Declare the permissions asked on the resource in a `[Permissions]` class:
`[On<Board>(EveryMember = true)] public const string View = "boards.view";`.

## DDD00095

Error, on a property or field a project marks `[TenancyPermissions]` by hand. Declare each permission as a
`public const string` of a `public static` class marked `[Permissions]`, with its level (`[AtTenant]`, `[AtUnit]`
or `[On<TResource>]`) and `Description = "..."` on the level for its description; Tenancy's generator writes the module's
`DeclaredPermissions.All` from it and marks that. Remove the hand-written list, and any
`services.AddTenancyPermissions(...)` call for it.

## DDD00096

Warning, at `[OrOwn]` or `[OrOwn<TResource>]` on the id of a resource with members, beside `[OnResource(permission)]` on
the same member. It is reported for each such pair. The marker's permission is one that the resource's owner holds by
owning it (declared `[On<TResource>]` with `Owner = true`, the default), so the owner passes the permission already. Remove `[OrOwn]`. Keep it only for a permission declared `Owner = false`.

## DDD00097

Error, at `[At]` (namespace `DTS.Membership`, package
`DylansTechStack.Pro.Membership.Abstractions`), reported by Membership's generator, which ships in
`DylansTechStack.Pro.Membership`: it goes on an instance property of an aggregate root, a place the root hangs at, one
per kind of place. The kind is the type of the place's id without `?`, so `OrganizationUnitId` and
`OrganizationUnitId?` are one kind. A nullable place is allowed, and an empty one reaches nothing. Not on an entity
inside an aggregate, not on a static property, not twice for one kind on one aggregate: the first stays, and each
later one is reported with the kind. Keep one `[At]` property of each kind on the root.

## DDD00098

Error, at `MembershipRules.For<TResource>(..., reachFromAbove: true)`: `TResource` marks no property `[At]`. Mark the
property that says where it hangs `[At]` (an `OrganizationUnitId` beside Tenancy, a place of your own otherwise),
or leave `reachFromAbove` out. A literal `false` is not reported.

## DDD00099

Warning, on a constant of a `[Permissions]` class whose levels say no `Description` and which has no `<summary>`:
the screens that put permissions into roles show the description. Say it on the level,
`[AtUnit(Description = "Open a board at a unit")]` (it wins over a summary), or give the constant a `<summary>`,
which is read whether the project writes a documentation file or not. Not reported for `Retired = true`.

## DDD00100

Error, at `[RowAccess<T>(..., Restrictive = true)]` where `T` derives from Tenancy's `TenantAggregate` or
`InvitationAggregate`: a restrictive rule narrows Tenancy's organization (its units and tree with it), seats (with
placements and grants) and roles, and the application's own aggregates. Tenancy's own work and a person accepting an
invitation read tenants and invitations. Move the rule to one of those, or leave `Restrictive` out.

## DDD00101

Error, at `user.CurrentSeat<T>()` where `T` is not the class declared with `[SeatAggregate]`: the function
answers a row of Tenancy's seats table. Name the seat class, `CurrentSeat<Seat>().Kind`. For the seat's id alone, in a
module whose context does not map the seats, use `user.CurrentSeatId()`.

## DDD00102

Error, at a marker whose class carries `[RequirementArgument(typeof(TAttribute))]`, such as Tenancy's `[ForTenant]`:
the request does not carry `TAttribute` (`[Operator]`), or marks two members with it, or marks a member the module's
interface cannot read. Put the attribute on the request, mark one member, and mark a property or a record's positional
parameter.

## DDD00103

Error, at `[ForTenant]` on a command marked `[Operator(Tenant = OperatorTenant.FromRequest)]`: the work would act in
two tenants. Keep `[ForTenant]` when the command names its tenant, or `FromRequest` when the tenant comes from the
request (the `Tenant` header). With neither, the work acts in no tenant. `TenancyAccess.Operator(tenant,
OperatorTenant.FromRequest)` as `RequiredAccess` throws `ArgumentException` for the same reason.

## DDD00104

Error, at `[Operator]` beside `[InTenant]`, `[RequiresPermission]` or a permission marker. An operator holds no seat and
no permission, so the request refuses every caller. Keep one. For a request an operator or a seat may send, answer `RequiredAccess` with
`AccessRequirement.Any(TenancyAccess.Operator(), TenancyAccess.AtTenant(permission))`.

## DDD00105

Warning, at `[Operator(Tenant = ...)]` or `[Operator(Scope = ...)]` on a query: nothing begins for a
query, so the arguments say nothing. Take them off. An operator's query reads across tenants through its token's
database role.

## DDD00106

Info, on the member class, the role class, or a type of the service's name: Membership's generator writes the
member service (`DocumentShareService` for `DocumentShare`) and the role service (`BoardRoleService` for
`BoardRole`) in the global namespace, and did not write this one. The message says why: a type of that name the
project declares in a namespace (rename it; one in the global namespace is the project's own service and silences
it), two member or role classes of one name (rename one), an `[Owner]` property without a setter (give it
`{ get; private set; }`), a resource whose id cannot be told (declare it `[AggregateRoot<TId>]`), or a role class
whose resource is declared in another project (declare it beside the resource). Handlers take the services to
change members and roles; never add member-changing methods to the resource instead.

## DDD00107

Error, at a call such as `services.AddBillingAccessBehavior()`, beside the compiler's CS1061. The message names the
cause. The generator declares the registration in the namespace of the `[AccessRequests]` interface. If the file does
not import that namespace, add the `using` the message names, or a `global using`. If the interface's project was
built without the toolkit's mediator, for netstandard2.0 say, build it for .NET 10 or .NET 11 with `DylansTechStack.DDD`, or remove
the call and ask `AccessChecks<TRequests>.RequireAsync` yourself.

## DDD00108

Warning, from the build that runs the Supabase export: the model of the context the message names has changes its
migrations do not make yet, such as a property added (by you or by a package upgrade) before `dotnet ef migrations
add`. The access files are written from the model, so the build writes none until a migration makes it, and reports
each as `Deferred`. Add the migration with `dotnet ef migrations add <Name>`; the next build writes the access files
after it. Do not write the access file by hand, delete the property's mapping, or turn the export off to silence it.

## DDD00109

Error, at the marker argument or at `[OrOwn]`: it stands beside `[OnResource(permission)]` on a collection of ids. That
marker becomes `MemberAccess.OnEach(permission, request.Boards)`, which takes the permission and the collection and
nothing more. `[ExpectedVersion]` names the version of one resource, and `[OrOwn]` the caller's own on one resource.
Remove the attribute, or send one request for each resource where a version or the caller's own is needed. An
`[ExpectedVersion]` beside a marker on one id of the same resource belongs to that marker and is not reported.

## DDD00110

Error, at a handler class: it is the second handler in the project of one request, command or query (or stream kind),
ordered by file and position. The toolkit's mediator sends a message to exactly one handler, and the registration
keeps the first. Delete one of the handlers. Put what should run around the handler in an
`IPipelineBehavior<TMessage, TResponse>` registered with `services.AddPipelineBehavior(typeof(...))`. A class derived
from a handler counts as a second handler: make the base abstract. Notifications may have many handlers and are not
reported.

## DDD00111

Error, at a call: the call returns a `DTS.DDD.Results.Result` or `Result<T>` and stands as a statement of its own,
directly or awaited, so its failure is lost. Read `IsSuccess` or `IsFailure`, return the result, pass it on, or call
`ThrowIfFailure()` where a failure is a bug. Write `_ = Call();` where the failure does not matter. `Tap` and
`TapError` on a result are not reported.

## DDD00112

Error, at a type with `[ErrorCode]`: the type is no record class that derives from `DTS.DDD.Results.Error`. Derive it
from `Error` or from one of the five kinds, such as `ConflictError`, and keep it a `partial record`.

## DDD00113

Error, at a record with `[ErrorCode]`: a placeholder in the message, such as `{Code}`, names no property of the record.
Rename the placeholder to a property, add the property, or write `{{` and `}}` for a literal brace.

## DDD00114

Error, at a record with `[ErrorCode]`: another error record of the assembly has the same code. Give each error record
its own code.

## DDD00115

Error, at a call in the constructor of a nested `Validator`: the generator knows no rule of that name, such as
`WithMessage` or `MustAsync`. Use `Must(v => ...)` for a check of your own and `WithError(x => new SomeError(...))` for a
code and a text of your own.

## DDD00116

Error, at a lambda of a nested `Validator`: the lambda has a block body, or `RuleFor` reads no property. Write
`RuleFor(x => x.Street)` and give every other lambda an expression body.

## DDD00117

Error, at the error that `WithError` creates: the type is no record with `[ErrorCode]` that derives from
`InvalidError`. Declare `[ErrorCode("Type.Error", "Message {Arg}.")] public sealed partial record X(...) : InvalidError;`.

## DDD00118

Error, at a statement in the constructor of a nested `Validator` that is no rule call, such as a local variable or an
`if`. Move the condition into `When`/`Unless` and the computation into `Must`.

## DDD00119

Error, at a name in a rule of a nested `Validator`: the rule uses a local or parameter of the constructor or an
instance member of the `Validator`. Use a constant or a static member.

## DDD00120

Info, at a comparison in `Handle`: the handler compares the caller's id (`ICurrentUser.Id`, `IdOrNull`, a
property generated for `[UserId]`, `IOwnedByCurrentUser<T>.Find`, `CurrentTenant.Seat`, or a value built from one of them) with a member of the request.
Remove the comparison. Put `[OrOwn]` on the member for "own data or a permission", or `[OwnOnly]` on the request and
`[Own]` on the member for "own data only". The member's type needs an `IOwnedByCurrentUser<T>`.

## DDD00121

Warning, at a `throw` in `Handle`: the response is `Result` or `Result<T>`, and the handler throws an `ErrorException`.
Return the error record instead: `return new SeatNotFound();`.

## DDD00122

Warning, at a call: `LoadAsync` on a GreenDonut DataLoader whose value is `Result` or `Result<T>`. Call
`LoadRequiredAsync` instead, because `LoadAsync` returns `default(Result<T>)` for a key the loader did not fill.

## DDD00123

Off by default, turned on with `dotnet_diagnostic.DDD00123.severity = warning`. At `[ExtendObjectType("Query")]`,
`"Mutation"` or `"Subscription"`: write the root fields as static methods with `[Query]`, `[Mutation]` or
`[Subscription]` in a static class.

## DDD00124

Off by default, turned on with `dotnet_diagnostic.DDD00124.severity = warning`. At a request type: a command's name
ends in `Command`, and a query's name ends in `Query`. Rename the type.

## Not a diagnostic: the owned type must carry the key part

An exception when the Entity Framework model is built, not at compile time: an aggregate with a
`[KeyPart]` owns a child that has no property for that key part. Give the child a `[KeyPart]` property of
the same name and type, get-only, and set it from the parent when the child is created. See
`composite-keys.md` in the docs.

## Nothing was generated and there is no diagnostic

Check that the generator's package is referenced (Entity Framework, FluentValidation and HotChocolate
each bring their own), that the type is `partial` and carries the generic attribute (`[EntityId<Guid>]`),
and read the generated files with `EmitCompilerGeneratedFiles` turned on.

## DDD00125

Error, at an id marked `[UserId]` that cannot hold the `sub` claim: a record class, an id over another type than
`Guid` or `string`, or a project without `DTS.DDD`. Make it a `readonly partial record struct` over `Guid` or `string`.

## DDD00126

Error, at the second id of a project marked `[UserId]`. Keep the attribute on one id, and convert to it where an
older id is stored.

## DDD00127

Error, at a record with `[ErrorCode]` in a project without a prefix: no module and no `[assembly: ErrorCodePrefix]`.
Declare the module with `[assembly: Module("Billing")]` or `DDD_Module`, or set `[assembly: ErrorCodePrefix("Billing")]`.

## DDD00128

Error, at a record with `[ErrorCode]` whose code starts with the prefix that the generator adds. Write the code without
the prefix, such as `Account.NotFound` in the module Billing.

## DDD00129

Error, at the argument of `[RateLimited]` that is a string or a constant of a class without `[RateLimits]`. Name a
constant of a static class marked `[RateLimits]`, such as `[RateLimited(HarborRateLimits.PublicLookup)]`.

## DDD00130

Warning, at `descriptor.Field(x => x.Member).Ignore()` in the type class of an entity or aggregate root. Remove the
call and put `[Bookkeeping]` (stored, kept for a package's own work) or `[Internal]` (never stored) on the member.
`AddDDDToolkitTypes()` then hides it in every type. For a member of a package's template, change the template in the
package. Do not write `Ignore()` for a member of an entity.

## DDD00131

Warning, at `==`, `!=` or `Equals` between a value object and its always-valid twin, such as a loaded `EmailAddress` and a
`ValidEmailAddress`. The two are never equal. Compare `Value`, compare the components, or call `ToValid()` on the plain
value. A comparison in an expression tree is not reported.

## DDD00132

Warning, at `INodeIdSerializer.Format(typeName, id)` with a `Guid` as the id. For a `Guid` with the byte `0x3A` the node id
differs from the node id of the identifier, and the module of the type refuses it. Pass the identifier, such as an
`OrderId`. With the type name as text and no reference to the identifier, declare an `[EntityId<Guid>]` record struct for the
call and pass that.

## DDD10004

Error, at the creation of a request in a method with a `[Parent]` tenant parameter (the class marked
`[TenantAggregate<TTenantId>]`, or a class with `[GraphQLName("Tenant")]`). The request has no `[ForTenant]` member.
Mark the request `[InTenant]`, add `[ForTenant] TenantId Tenant`, and pass `tenant.Id`. A request marked
`[RequiresOperatorPermission]` or `[Operator]` is not reported.

## DDD10005

Error, at a class marked `[RecordsWhoChanged<SeatId>]` that the generator cannot write `Created` and `Changed` into. Make
the class and the types around it `partial`, without type parameters. Rename a member of yours called `Created` or
`Changed`. In a hierarchy, mark the root class alone.

## DDD12001

Error, at a class marked `[Extensible]` that the generator cannot write the fields into. Make the class and the types around it
`partial`, without type parameters. Rename a member called `RecordKind`, `Fields`, `ChangeFields` or `ChangeFieldsByModule`.
Write the record kind as the module and the kind, such as `Works.WorkOrder`.

## DDD12002

Error, at a class marked `[SuppliedFields<TRecord>]` that the generator cannot read. Make the class static, and public or
internal. Put the class in the project of `TRecord`, which is marked `[Extensible]`.
