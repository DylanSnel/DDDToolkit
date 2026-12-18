# Results

A handler can answer with a `Result<T>` instead of throwing. The result holds the value or an `Error`. The mediator,
the GraphQL schema and the logging read the error from the result, so a refusal is a normal answer and no exception.

```csharp
public sealed record ReserveStock(string Sku, int Quantity) : IResultCommand<Reservation>;

public sealed class ReserveStockHandler(IStockStore stock) : IResultCommandHandler<ReserveStock, Reservation>
{
    public async ValueTask<Result<Reservation>> Handle(ReserveStock command, CancellationToken cancellationToken)
    {
        if (await stock.FindAsync(command.Sku, cancellationToken) is not { } item)
        {
            return new NotFoundError("stock.unknown", $"There is no stock with SKU {command.Sku}.");
        }

        return item.Reserve(command.Quantity);   // a Reservation, converted to a success
    }
}
```

`Result`, `Result<T>` and the errors are in `DTS.DDD.Results`, in the package `DylansTechStack.DDD`.

## The types

- `Result<T>` is a struct with a value of `T` or an `Error`. A value and an error both convert to it, so a handler
  writes `return reservation;` or `return error;`.
- `Result` is the same without a value, for a command that answers nothing: `ICommand<Result>`.
- `default(Result<T>)` is a failure with the code `ddd.result-not-set`, so a result that was never set is never read
  as a success. `default(Result)` is a success.
- `Value` of a failure throws an `ErrorException` with the error. `Error` of a success throws an
  `InvalidOperationException`.

## Requests that answer a result

A request answers a result when its response type is `Result` or `Result<T>`. The short interfaces of
`DTS.DDD.Mediator` say the same with less text:

| Short | Long |
|---|---|
| `IResultCommand<T>` | `ICommand<Result<T>>` |
| `IResultCommand` | `ICommand<Result>` |
| `IResultQuery<T>` | `IQuery<Result<T>>` |
| `IResultCommandHandler<TCommand, T>` | `ICommandHandler<TCommand, Result<T>>` |
| `IResultCommandHandler<TCommand>` | `ICommandHandler<TCommand, Result>` |
| `IResultQueryHandler<TQuery, T>` | `IQueryHandler<TQuery, Result<T>>` |

Both spellings are the same type to the mediator and to the generated `Add{Module}Handlers()`. A request that answers
anything else keeps throwing, so a project chooses per request.

## The errors

An error has a `Code`, a `Message` and `Arguments`. The code is stable across releases and languages, and a client
branches on it. The arguments are the values the message was built from, by name. The localizer fills a template from
them, as it does for a refusal (see [Localization](localization.md)). The argument `Field` names the input the error is
about, and `Error.Field` reads it.

The toolkit has five error types. The type is the kind of the error:

| Type | Kind | HTTP | Example |
|---|---|---|---|
| `InvalidError` | `INVALID` | 400 | A value is missing or malformed. `Failures` holds one failure per input. |
| `NotPermittedError` | `NOT_PERMITTED` | 403 | The caller has no seat or no permission. |
| `NotFoundError` | `NOT_FOUND` | 404 | The SKU names no stock. |
| `ConflictError` | `CONFLICT` | 409 | The slug is taken. |
| `UnexpectedError` | `UNEXPECTED` | 500 | Another service or the database does not answer. |

An application derives its own error from one of the five and adds the data it carries:

```csharp
public sealed record RateLimitedError(DateTimeOffset NextAttemptAt)
    : ConflictError("api.rate-limited", "Too many requests.", [new("NextAttemptAt", NextAttemptAt)]);
```

The signature stays `Result<T>`. Code that wants the kind tests the type, `if (result.Error is NotFoundError)`, or
reads `error.Kind()`, which returns an `ErrorKind` such as `ErrorKind.NotFound`. `Errors.Create(kind, code, message)`
makes an error of a kind that the code reads from data, such as the kind that a unique index declares.

`InvalidError.ForField(code, message, field)` makes an error about one input.

## An error type per code

`[ErrorCode]` gives an error record its code and its English message. The record declares only its data, and the
generator writes `Code`, `Message` and `Arguments`:

**Stock/OutOfStock.cs**

```csharp
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Results;

[ErrorCode("out-of-stock", "Only {Available} left of {Sku}.")]
public sealed partial record OutOfStock(string Sku, int Available) : ConflictError;
```

- `Code` returns `stock.out-of-stock` in a project with `[assembly: Module("Stock")]`. See
  [The prefix of the module](#the-prefix-of-the-module).
- `Message` fills each placeholder from the property with the same name, with the invariant culture:
  `new OutOfStock("tea", 5).Message` is `Only 5 left of tea.`. A placeholder may carry a format, such as
  `{Price:0.00}`. `{{` and `}}` are literal braces.
- `Arguments` holds each public property of the record and of its own base records, by name. The properties of `Error`
  and its five kinds are no arguments, so `Failures` of `InvalidError` is not among them. Here those
  are `Sku` and `Available`. A localizer fills its translated template for `stock.out-of-stock` from them.
- The kind comes from the base record, here `ConflictError`.
- `Field = "sku"` on the attribute adds the argument `Field` with the value `sku`. `Error.Field` then returns `sku`,
  and a form shows the message under that input. Without `Field` the error names no input.

The record is a `partial record` that derives from `Error` or from one of the five kinds. A handler returns it as any
other error: `return new OutOfStock(command.Sku, stock.Available);`.

The generator reports a record that is not `partial` ([DDD00005](diagnostics.md#ddd00005)), a type that does not
derive from `Error` ([DDD00112](diagnostics.md#ddd00112)), a placeholder without a property
([DDD00113](diagnostics.md#ddd00113)) and two records with one code ([DDD00114](diagnostics.md#ddd00114)).

### The prefix of the module

The first part of a code names the module that the error belongs to. Two modules can use one word for two things.
Billing and Accounts can both have an account, so `billing.account-not-found` and `accounts.account-not-found` are two
errors.

- A code without a dot gets the prefix of the module in front. `[ErrorCode("out-of-stock", ...)]` in the module `Stock`
  has the code `stock.out-of-stock`.
- The prefix is the module's name in kebab case. `[assembly: Module("SiteDiary")]` and `<DDD_Module>SiteDiary</DDD_Module>`
  give `site-diary`.
- `ErrorPrefix` on the attribute sets another prefix for the whole module:
  `[assembly: Module("Billing", ErrorPrefix = "invoicing")]`. Use it when two modules of one application have the same
  name, or when the codes must keep a prefix they had before.
- A code with a dot is the full code, and the generator writes it as it is. A full code with another prefix than the
  module's is [DDD00128](diagnostics.md#ddd00128), a warning.
- A code without a dot in a project that is no module is [DDD00127](diagnostics.md#ddd00127), an error. Declare the
  module, set `DDD_ErrorPrefix`, or write the full code.

### One prefix for the whole application

Some applications give every code the name of the application as its prefix, such as `harbor.berth-taken` in each
module of Harbor Works. The MSBuild property `DDD_ErrorPrefix` sets this prefix for each project that the property
reaches:

**Directory.Build.props**

```xml
<Project>
  <PropertyGroup>
    <DDD_ErrorPrefix>harbor</DDD_ErrorPrefix>
  </PropertyGroup>
</Project>
```

- The prefix of a project is `ErrorPrefix` on `[assembly: Module]`, then `DDD_ErrorPrefix`, then the module's name in
  kebab case. The first one that is set wins.
- `[ErrorCode("berth-taken", ...)]` gets the code `harbor.berth-taken`, also in a project that is no module.
- `[ErrorCode("harbor.berth-taken", ...)]` gets no DDD00128. A full code with another prefix, such as
  `billing.berth-taken`, still gets DDD00128.
- The generator writes `[assembly: AssemblyMetadata("DDD_ErrorPrefix", "harbor")]` into the project. `NotFound<T>`
  and the other generic errors read this attribute, so `new NotFound<Berth>(7)` has the code `harbor.berth-not-found`.
- The property reaches the generator through `CompilerVisibleProperty` in the props file of the DTS.DDD.Analyzers
  package. A project that sets the property in its own project file gets the prefix for that project only.

## Errors that repeat per type

Some refusals have one form for every aggregate: the item is not found, it is archived, or its state does not allow
the action. `DTS.DDD.Results` has a generic error for each form. The code comes from the prefix and the name of the type
argument:

**Billing/Accounts/CloseAccount.cs**

```csharp
var account = await accounts.FindAsync(command.Account, cancellationToken);
if (account is null)
{
    return new NotFound<Account>(command.Account);   // billing.account-not-found
}

if (account.Status != AccountStatus.Open)
{
    return new StateConflict<Account>("closed", "close");   // billing.account-state
}
```

| Error | Kind | Code | Arguments |
|---|---|---|---|
| `NotFound<T>(id)` | NotFound | `{prefix}.{name}-not-found` | `Id` |
| `StateConflict<T>(state, action)` | Conflict | `{prefix}.{name}-state` | `State`, `Action` |
| `NotActive<T>(id)` | Conflict | `{prefix}.{name}-not-active` | `Id` |
| `Archived<T>(id)` | Conflict | `{prefix}.{name}-archived` | `Id` |
| `NotArchived<T>(id)` | Conflict | `{prefix}.{name}-not-archived` | `Id` |
| `Duplicate<T>(id)` | Conflict | `{prefix}.duplicate-{name}` | `Id` |

- The name is the type's name in kebab case without the suffix `Aggregate`. `Account` gives `account`, and
  `SeatAggregate` gives `seat`.
- `[ErrorName("grant")]` on the type sets another name. `RoleGrant` with this attribute gives `grant-not-found`.
- The prefix is the prefix of the module of the type's assembly. See [The prefix of the module](#the-prefix-of-the-module)
  and [One prefix for the whole application](#one-prefix-for-the-whole-application).
- `[ErrorName("seat", Prefix = "tenancy")]` sets the prefix for one type. A package that is no module uses it, so its
  codes have the same prefix in every application.
- A derived class inherits `[ErrorName]`. An application class `Seat` that derives from a package's base class with
  `[ErrorName("seat", Prefix = "tenancy")]` gives `tenancy.seat-not-found`.
- A type without a prefix gives a code without a prefix, such as `account-not-found`. No diagnostic reports this yet.
- The id is optional. `new NotFound<Account>()` has no arguments, so the refusal repeats nothing that the caller sent.
- The English message names the type in words: `The account was not found.` A localizer translates each code, so
  `billing.account-not-found` and `billing.invoice-not-found` each get their own text.
- `ErrorNames.CodeOf(typeof(Account), "{0}-not-found")` returns the code without an error, for a test or a resx key.

An error with data or a rule of its own, such as the last administrator who cannot leave, keeps its own record with
`[ErrorCode]`.

## Combining results

| Method | What it does |
|---|---|
| `Map(value => ...)` | A success with a new value. A failure passes on. |
| `Bind(value => result)` | The next result after a success. A failure passes on. |
| `Ensure(predicate, value => error)` | The error when the predicate is false for the value. |
| `Tap(value => ...)`, `TapError(error => ...)` | Runs an action and returns the same result. |
| `Match(value => ..., error => ...)` | One answer for either side. |
| `FirstOr(error)` | On a `Result<IReadOnlyList<T>>` or `Result<IEnumerable<T>>`: the first item, or the error for an empty list. A failure passes on. |
| `ValueOrDefault` | The value, or `default` after a failure (`null` for a class). |
| `TryGetValue(out value)`, `GetValueOrDefault(fallback)` | Reads the value without throwing. |
| `ThrowIfFailure()` | Throws the error as an `ErrorException`, for a failure that is a bug. |

A `Result<T>` converts to a `Result` with the same success or failure.

A node resolver that reads one item through a list query returns `FirstOr`. The list query `ListSeatsByIdQuery`
returns `Result<IReadOnlyList<Seat>>`. `FirstOr(new SeatNotFound())` returns the seat, `SeatNotFound` for an empty
list, or the failure of the query.

```csharp
[NodeResolver]
public static async Task<Result<Seat>> GetSeatByIdAsync(SeatId id, ISender sender, CancellationToken cancellationToken)
    => (await sender.Send(new ListSeatsByIdQuery([id]), cancellationToken)).FirstOr(new SeatNotFound());
```

## In the mediator

A request whose response is a `Result` or `Result<T>` passes the toolkit's mediator like any other. The mediator adds
two things for such a request:

- **A thrown error becomes a failed result.** An access check that refuses, a save that the database refuses, or other
  code that throws an `ErrorException` gives a failed result with the error of the exception. The handler does not run
  after a refused check. An invalid value object that throws an `InvalidValueObjectException` gives an `InvalidError`
  with the code `ddd.value-invalid`, the name of the value object as the argument `ValueObject`, and its failures.
- **Every failure is logged.** The line names the request, the error type and the code:
  `ReserveStock gave NotFoundError stock.unknown`. It leaves out the message and the arguments, because they may hold
  personal data such as an address.

A request with another response throws as before. So a module can move one command at a time.

The log level depends on the error type. The defaults: `UnexpectedError` at Error, `NotPermittedError` at Warning,
every other error at Information. The application sets its own levels; the most specific type wins, and
`LogLevel.None` leaves a type out:

```csharp
services.AddDDDToolkitResultLogging(options => options
    .Level<NotFoundError>(LogLevel.Debug)
    .Level<RateLimitedError>(LogLevel.Warning));
```

## In GraphQL

With `AddDDDToolkitErrors()` a resolver may return a `Result<T>`, also in a `Task` or `ValueTask`. The field has the
type of `T`, and a field of a `Result` is a `Boolean` that is `true` after a success:

```csharp
[Mutation]
public static async Task<Result<Reservation>> ReserveStockAsync(string sku, int quantity, ISender sender, CancellationToken cancellationToken)
    => await sender.Send(new ReserveStock(sku, quantity), cancellationToken);
```

```graphql
type Mutation {
  reserveStock(sku: String!, quantity: Int!): Reservation!
}
```

A failure is a GraphQL error with the code, the kind, the field and the arguments in its extensions, as a refusal
is. An `InvalidError` with failures is one error with the first failure, and every failure in
`extensions.failures`:

```json
{ "message": "There is no stock with SKU tea.", "extensions": { "code": "stock.unknown", "kind": "NOT_FOUND", "arguments": {} } }
```

A `[NodeResolver]` may return a `Result<T>` as well. `node(id:)` and `nodes(ids:)` answer the value of a success. A
failure is `null` with the same coded error. A `NotFoundError` for an id that does not exist is `null` with the code,
and an `UnexpectedError` is `null` with the kind `UNEXPECTED`:

```csharp
[NodeResolver]
public static async Task<Result<Role>> GetRoleByIdAsync(RoleId id, ISender sender, CancellationToken cancellationToken)
    => await sender.Send(new GetRoleQuery(id), cancellationToken);
```

Write the resolver this way, and not as `result.IsSuccess ? result.Value : null`. That form turns every failure into
`null` without an error, also a database that is down.

## Error codes for a frontend

`SchemaErrorCodes` lists the error codes that a GraphQL schema can return. `SchemaErrorCodes.ToJson` writes
the list as the file `error-codes.json`. A frontend build reads the file and writes a union type of the codes, such as
`type ErrorCode = "harbor.berth-taken" | "room.closed"`. A `switch` on `extensions.code` without a branch for a code
then fails the type check.

`SchemaErrorCodes.For(schema)` reads the assemblies of the schema's types and resolvers, and every assembly that they
reference. The records of an application project and a domain project are found through the API project's
references. The application writes no list by hand. Assemblies whose name starts with `System`, `Microsoft`,
`netstandard` or `mscorlib` are not read.

The list has three sources in these assemblies:

| Source | Example |
|---|---|
| Each record with `[ErrorCode]`. | `harbor.berth-taken` |
| Each error of an `IErrorCatalog` that `[assembly: ErrorCatalog(typeof(...))]` names. | `access.not-signed-in`, `ddd.value-invalid`, `concurrency-conflict` |
| Each closed generic error that `[assembly: UsesError(typeof(...))]` names. | `harbor.berth-not-found` of `NotFound<Berth>` |

- The core lists its refusals in a catalog: `access.refused`, `access.not-own`, `access.not-found`,
  `access.role-not-allowed`, `access.not-signed-in` and `access.system-only` of `ToolkitRefusals`, and
  `ddd.value-invalid` and `ddd.result-not-set`. DTS.DDD.HotChocolate lists `concurrency-conflict`. A package of DTS Pro
  lists the codes that it returns without a record in the same way.
- The generator writes `[assembly: UsesError(typeof(NotFound<Berth>))]` for each `new NotFound<Berth>(...)` in the
  source, and the same for `StateConflict<T>`, `NotActive<T>`, `Archived<T>`, `NotArchived<T>` and `Duplicate<T>`. It
  skips a target-typed `new(...)`, a type parameter such as `NotFound<T>`, and a private nested type.
- An application that returns an error without a record, such as `Errors.Create(kind, code, message)`, lists the error
  in a catalog of its own:

**Harbor.Application/HarborErrorCatalog.cs**

```csharp
[assembly: ErrorCatalog(typeof(HarborErrorCatalog))]

internal sealed class HarborErrorCatalog : IErrorCatalog
{
    public static IEnumerable<Error> Errors =>
    [
        new ConflictError("harbor.tide-too-low", "The tide is too low for {Vessel}."),
    ];
}
```

Each entry has four values:

- `code`: the code, as the error filter writes it to `extensions.code`.
- `kind`: the kind of the error, spelled as the error filter writes it to `extensions.kind`. The spelling is
  `NOT_FOUND` by default, and `not_found` after `AddDDDToolkitEnumValues(EnumValueSpelling.LowerSnakeCase)`.
- `message`: the English message, with its placeholders. A generic error has a placeholder for each text argument,
  such as `The berth is {State}, so it cannot {Action}.`.
- `field`: the `Field` of the attribute, or `null`.

```json
[
  {
    "code": "harbor.berth-taken",
    "kind": "CONFLICT",
    "message": "Berth {Berth} is taken.",
    "field": null
  }
]
```

The list does not say which field can return which code. An error that code creates with a constructor, such as
`new NotFoundError("stock.unknown", "...")`, is in the list only when a catalog lists it.

Write the file in the test that compares the schema snapshot. For a gateway, pass the names of its source schemas to
`SchemaErrorCodes.ForAsync`:

**Tests/GraphQL/ErrorCodesTests.cs**

```csharp
var schemas = app.Services.GetRequiredService<InMemoryFusionSchemas>();
var executors = app.Services.GetRequiredService<IRequestExecutorProvider>();

var codes = await SchemaErrorCodes.ForAsync(executors, schemas.SourceSchemaNamesOf("user"), cancellationToken);
Compare(SchemaErrorCodes.ToJson(codes), Path.Combine(apiFolder, "error-codes.json"));
```

For a single schema, `SchemaErrorCodes.For(executor.Schema)` returns the same list.

## A dropped result

A call that returns a result as a statement of its own loses the failure. [DDD00111](diagnostics.md#ddd00111)
reports it. Read the result, return it, call `ThrowIfFailure()`, or assign it to the discard (`_ = Call();`) where the
failure does not matter.

## Results and exceptions

- Return a result for an answer the caller can act on: not found, not allowed, taken, invalid.
- Throw for a bug, such as an argument that may not be null or a state the code never reaches.
- Code without a result to return throws the error as an `ErrorException`: `throw error.ToException();`. The access
  checks and the database interceptor do this. Inside a request with a result the mediator turns the exception into a
  failed result, so a handler calls such code without a try.
- A handler of a request with a result returns its errors. A `throw` of an `ErrorException` in its `Handle` is
  [DDD00121](diagnostics.md#ddd00121).
- A GreenDonut DataLoader of `Result` values is read with `LoadRequiredAsync`. `LoadAsync` returns
  `default(Result<T>)` for a key that the loader did not fill, and a call to it is [DDD00122](diagnostics.md#ddd00122).