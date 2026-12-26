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
            return new NotFoundError("Stock.Item.Unknown", $"There is no stock with SKU {command.Sku}.");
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
- `default(Result<T>)` is a failure with the code `Result.NotSet`, so a result that was never set is never read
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
    : ConflictError("Api.RateLimited", "Too many requests.", [new("NextAttemptAt", NextAttemptAt)]);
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

[ErrorCode("Item.OutOfStock", "Only {Available} left of {Sku}.")]
public sealed partial record OutOfStock(string Sku, int Available) : ConflictError;
```

- `Code` returns `Stock.Item.OutOfStock` in a project with `[assembly: Module("Stock")]`. See
  [The form of a code](#the-form-of-a-code) and [The prefix of the module](#the-prefix-of-the-module).
- `Message` fills each placeholder from the property with the same name, with the invariant culture:
  `new OutOfStock("tea", 5).Message` is `Only 5 left of tea.`. A placeholder may carry a format, such as
  `{Price:0.00}`. `{{` and `}}` are literal braces.
- A placeholder of a single value object prints its `Value`. `{Email}` of an `EmailAddress Email` prints
  `rhea@harborworks.test`. The `ToString()` of the record would print `EmailAddress { Value = ... }`.
- `Arguments` holds each public property of the record and of its own base records, by name. The properties of `Error`
  and its five kinds are no arguments, so `Failures` of `InvalidError` is not among them. Here those
  are `Sku` and `Available`. A localizer fills its translated template for `Stock.Item.OutOfStock` from them.
- The kind comes from the base record, here `ConflictError`.
- `Field = "sku"` on the attribute adds the argument `Field` with the value `sku`. `Error.Field` then returns `sku`,
  and a form shows the message under that input. Without `Field` the error names no input.

The record is a `partial record` that derives from `Error` or from one of the five kinds. A handler returns it as any
other error: `return new OutOfStock(command.Sku, stock.Available);`.

The generator reports a record that is not `partial` ([DDD00005](diagnostics.md#ddd00005)), a type that does not
derive from `Error` ([DDD00112](diagnostics.md#ddd00112)), a placeholder without a property
([DDD00113](diagnostics.md#ddd00113)) and two records with one code ([DDD00114](diagnostics.md#ddd00114)).

### The form of a code

A code has the form `Context.Type.Error`:

| Part | What it names | Example |
|---|---|---|
| Context | The module that the error comes from | `Billing`, `Tenancy`, `SiteDiary` |
| Type | The aggregate or entity the error is about | `Account`, `Tenant`, `RoleGrant` |
| Error | What is wrong | `NotFound`, `Suspended`, `TimeZone-NotSet` |

- Each part is written in PascalCase, with the names as they are in the code.
- A `-` separates two concepts inside one part: `Tenancy.Tenant.TimeZone-NotSet` is about the time zone of a tenant,
  which is not set.
- An error about no one type has two parts. The core's own codes have this form, such as `Access.NotSignedIn` and
  `Validation.MaximumLength`.

### The prefix of the module

The first part of a code names the module that the error belongs to. Two modules can use one word for two things.
Billing and Accounts can both have an account, so `Billing.Account.NotFound` and `Accounts.Account.NotFound` are two
errors.

- The generator puts the prefix of the module in front of every code. `[ErrorCode("Item.OutOfStock", ...)]` in the
  module `Stock` has the code `Stock.Item.OutOfStock`.
- The prefix is the module's name without spaces and symbols. `[assembly: Module("SiteDiary")]` and
  `<DDD_Module>SiteDiary</DDD_Module>` give `SiteDiary`.
- `ErrorPrefix` on the attribute sets another prefix for the whole module:
  `[assembly: Module("Billing", ErrorPrefix = "Invoicing")]`. Use it when two modules of one application have the same
  name, or when the codes must keep a prefix they had before.
- A package that is no module sets its prefix with `[assembly: ErrorCodePrefix("Tenancy")]`. The order is
  `ErrorPrefix` of the module, then `[ErrorCodePrefix]`, then the module's name.
- A code that starts with the prefix is [DDD00128](diagnostics.md#ddd00128), an error, because the prefix would be in
  the code twice. Write `Account.NotFound` in the module Billing.
- A project without a prefix is [DDD00127](diagnostics.md#ddd00127), an error. Declare the module, or set
  `[assembly: ErrorCodePrefix]`.

## Errors that repeat per type

Some refusals have one form for every aggregate: the item is not found, it is archived, or its state does not allow
the action. `DTS.DDD.Results` has a generic error for each form. The code comes from the prefix and the name of the type
argument:

**Billing/Accounts/CloseAccount.cs**

```csharp
var account = await accounts.FindAsync(command.Account, cancellationToken);
if (account is null)
{
    return new NotFound<Account>(command.Account);   // Billing.Account.NotFound
}

if (account.Status != AccountStatus.Open)
{
    return new StateConflict<Account>("closed", "close");   // Billing.Account.State
}
```

| Error | Kind | Code | Arguments |
|---|---|---|---|
| `NotFound<T>(id)` | NotFound | `{prefix}.{name}.NotFound` | `Id` |
| `StateConflict<T>(state, action)` | Conflict | `{prefix}.{name}.State` | `State`, `Action` |
| `NotActive<T>(id)` | Conflict | `{prefix}.{name}.NotActive` | `Id` |
| `Archived<T>(id)` | Conflict | `{prefix}.{name}.Archived` | `Id` |
| `NotArchived<T>(id)` | Conflict | `{prefix}.{name}.NotArchived` | `Id` |
| `Duplicate<T>(id)` | Conflict | `{prefix}.{name}.Duplicate` | `Id` |

- The name is the type's name without the suffix `Aggregate`. `Account` gives `Account`, and `SeatAggregate` gives
  `Seat`.
- `[ErrorName("Grant")]` on the type sets another name. `RoleGrant` with this attribute gives `Grant.NotFound`.
- The prefix is the prefix of the type's assembly. See [The prefix of the module](#the-prefix-of-the-module).
- `[ErrorName("Seat", Prefix = "Tenancy")]` sets the prefix for one type. A package uses it on a base class, so the
  codes of an application class that derives from it keep the package's prefix.
- A derived class inherits `[ErrorName]`. An application class `Seat` that derives from a package's base class with
  `[ErrorName("Seat", Prefix = "Tenancy")]` gives `Tenancy.Seat.NotFound`.
- A type in an assembly without a prefix gives a code without a prefix, such as `Account.NotFound`. No diagnostic
  reports this yet.
- The id is optional. `new NotFound<Account>()` has no arguments, so the refusal repeats nothing that the caller sent.
- The English message names the type in words: `The account was not found.` and `The role grant exists already.` A
  localizer translates each code, so `Billing.Account.NotFound` and `Billing.Invoice.NotFound` each get their own text.
- `ErrorNames.CodeOf(typeof(Account), "{0}.NotFound")` returns the code without an error, for a test or a resx key.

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
  with the code `Validation.Value-Invalid`, the name of the value object as the argument `ValueObject`, and its failures.
- **A handler returns the same error for input from outside.** `ToValidResult()` converts a value object into its
  twin, or returns that `InvalidError` without a throw:

  ```csharp
  var email = EmailAddress.Create(command.Email).ToValidResult();
  if (!email.TryGetValue(out var address))
  {
      return email.Error;
  }
  ```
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
{ "message": "There is no stock with SKU tea.", "extensions": { "code": "Stock.Item.Unknown", "kind": "NOT_FOUND", "arguments": {} } }
```

A paged field returns HotChocolate's `PageConnection<T>`, because HotChocolate's generator writes the connection type only
for a resolver that returns the connection itself. `ToConnectionAsync()` in `DTS.DDD.HotChocolate.Paging` takes the
`Result<Page<T>>` of the request. A page becomes the connection. An error becomes the same coded GraphQL error:

```csharp
[UseConnection(IncludeTotalCount = true)]
public static async Task<PageConnection<Reservation>> GetReservationsAsync(
    [Parent] Warehouse warehouse, PagingArguments paging, ISender sender, CancellationToken cancellationToken)
    => await sender.Send(new ListReservationsQuery(warehouse.Id, paging), cancellationToken).ToConnectionAsync();
```

The Tenancy sample of DTS Pro pages its workshops in this way, in `WorkshopsPagedQueries`.

The diagram shows the two outcomes of `ToConnectionAsync()` for this field. Purple is the call, green is the connection of a
page, and red is the error of a failed result:

```mermaid
flowchart LR
    request["<b>ListReservationsQuery</b><br/><small>Result of a page</small>"] --> call["<b>ToConnectionAsync()</b><br/><small>in the resolver</small>"]
    call -->|page| page["<b>PageConnection</b><br/><small>nodes, pageInfo, totalCount</small>"]
    call -->|error| error["<b>GraphQL error</b><br/><small>Stock.Warehouse.NotFound</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class call strong
    class page good
    class error bad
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
`type ErrorCode = "Harbor.Berth.Taken" | "Gallery.Room.Closed"`. A `switch` on `extensions.code` without a branch for a code
then fails the type check.

`SchemaErrorCodes.For(schema)` reads the assemblies of the schema's types and resolvers, and every assembly that they
reference. The records of an application project and a domain project are found through the API project's
references. The application writes no list by hand. Assemblies whose name starts with `System`, `Microsoft`,
`netstandard` or `mscorlib` are not read.

The list has five sources in these assemblies:

| Source | Example |
|---|---|
| Each record with `[ErrorCode]`, with the prefix of its assembly in front. | `Harbor.Berth.Taken` |
| Each error of an `IErrorCatalog` that `[assembly: ErrorCatalog(typeof(...))]` names. | `Access.NotSignedIn`, `Validation.MaximumLength`, `concurrency-conflict` |
| Each closed generic error that `[assembly: UsesError(typeof(...))]` names. | `Harbor.Berth.NotFound` of `NotFound<Berth>` |
| Each generic error that `[assembly: TemplateUsesError(...)]` of a package names, for each class that derives from the package's generic class. | `Clients.Contact.NotFound` of `NotFound<TContact>` in `ClientService<...>` |
| Each code of a value object that `[assembly: UsesValidationCode(...)]` names. | `Clients.Website-Invalid` |

- The core lists its own codes in a catalog:
  - `Access.Refused`, `Access.NotOwn`, `Access.NotFound`, `Access.Role-NotAllowed`, `Access.NotSignedIn` and
    `Access.SystemOnly` of `ToolkitRefusals`.
  - The codes of the validation rules, such as `Validation.NotNull` and `Validation.MaximumLength`. The error filter
    writes the code of the first failure to `extensions.code`.
  - `Validation.Value-Invalid` and `Result.NotSet`.
- The messages of the core's catalog are the English texts of `DTS.DDD.Localization`.
- DTS.DDD.HotChocolate lists `concurrency-conflict`, the code of `ConcurrencyConflictError`.
- A package of DTS Pro lists the codes that it returns without a record in the same way.
- `SchemaErrorCodes` puts no prefix in front of the code of a catalog error. The catalog writes the full code.
- The generator writes `[assembly: UsesError(typeof(NotFound<Berth>))]` for each `new NotFound<Berth>(...)` in the
  source, and the same for `StateConflict<T>`, `NotActive<T>`, `Archived<T>`, `NotArchived<T>` and `Duplicate<T>`. The
  generator also writes `Duplicate<Berth>` for a class `Berth` with a property marked `[Unique]`. It
  skips a target-typed `new(...)`, a type parameter of a method, and a private nested type.
- A generic class of a package creates errors about its type parameters, such as `new NotFound<TContact>(contact)`. The
  generator writes `[assembly: TemplateUsesError(typeof(ClientService<,,,,,>), typeof(NotFound<>), "TContact")]` into the
  package. `SchemaErrorCodes` finds the class of the application that derives from `ClientService<...>` and lists
  the code of `NotFound<ClientContact>`. The generator writes that class for `[TemplateFacade]`. The application lists no
  error of a package by hand.
- The errors of a generic class that no class derives from are not in the list.
- The generator writes `[assembly: UsesValidationCode("Clients.Website-Invalid", "...")]` for each
  `errors.Add(message, property, code)` in the `Validate(ValidationErrorBuilder)` of a value object. The code has to be built
  from constants. The generator also reads a method of the same project that `Validate` passes `errors` to. A code that
  the method builds from a constant argument, such as `code + "-Required"`, is in the list for each call.
- A text that is not built from constants has the message `The value is not valid.` in the list.
- A code of a value object that a record or a catalog also has is in the list once, with the message and the field of that
  record or catalog. A code with two texts in `Validate` is in the list with the first text in ordinal order.
- The code of a generic error follows [Errors that repeat per type](#errors-that-repeat-per-type). The prefix comes from
  `[ErrorName]` on `Berth` or from the assembly of `Berth`.
- An application that returns an error without a record, such as `Errors.Create(kind, code, message)`, lists the error
  in a catalog of its own:

**Harbor.Application/HarborErrorCatalog.cs**

```csharp
[assembly: ErrorCatalog(typeof(HarborErrorCatalog))]

internal sealed class HarborErrorCatalog : IErrorCatalog
{
    public static IEnumerable<Error> Errors =>
    [
        new ConflictError("Harbor.Tide.TooLow", "The tide is too low for {Vessel}."),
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
    "code": "Harbor.Berth.Taken",
    "kind": "CONFLICT",
    "message": "Berth {Berth} is taken.",
    "field": null
  }
]
```

The list does not say which field can return which code. An error that code creates with a constructor, such as
`new NotFoundError("Stock.Item.Unknown", "...")`, is in the list only when a catalog lists it.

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