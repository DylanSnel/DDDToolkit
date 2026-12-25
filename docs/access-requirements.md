# Access requirements

Three questions decide what a caller can do with the rows of your database. Each is answered in a different place:

- **Who may send the request?** The request states a requirement. The access check holds the caller to it before the
  handler runs. A requirement can be: anyone, a signed-in user, a permission for the whole tenant, a permission at a
  unit, a permission on the thing the request is about, the caller's own, or several of these together. It is
  written as an attribute on the request, where a reviewer sees it.
- **Which caller does the code run as?** The person who sent the request, or system work. Trusted code (a handler, a
  job or a seeder) starts system work explicitly, around work that no caller may do. System work ends with that work.
- **Which rows may the code touch?** Row level security (RLS) checks every row the work reads or writes, as the
  caller the work runs as, whatever the code before it did ([Row level security](row-level-security.md)).

The three answers are independent:

- A requirement does not say what the work may do afterwards. A request that anyone may send gives its sender no
  permissions.
- No request can require system work. A caller cannot get the permissions of system work by sending a request.
- The database checks again. When the access check lets too much through, the RLS policies still apply.

The diagram shows the three questions in order. Purple: the caller. Green: the rows, reached when every step allows
it. Red: refused.

```mermaid
flowchart LR
    Caller["<b>A caller</b>"] --> Check{"<b>Who may send it?</b><br/><small>the requirement</small>"}
    Check -- "not met" --> Refused["<b>Refused</b><br/><small>with a refusal code</small>"]
    Check -- "met" --> Work["<b>Which caller?</b><br/><small>the caller, or system work</small>"]
    Work -- "a rule only the handler reads" --> Refused
    Work --> Rows[("<b>Which rows?</b><br/><small>RLS</small>")]
    Rows -- "a policy refuses" --> Refused
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Caller strong
    class Rows good
    class Refused bad
```

<details>
<summary>Show the code: the three answers for a form that anyone may send</summary>

```csharp shortened
[AllowAnonymous]                                                                // who may send it: anyone
public sealed record RequestQuote(string Email, string Product) : IBillingRequest;

public sealed class RequestQuoteHandler(AccessManager access, IQuoteStore quotes) : IHandler<RequestQuote>
{
    public async Task HandleAsync(RequestQuote command, CancellationToken cancellationToken)
    {
        using (access.BeginSystem("billing"))                                     // which caller: system work, started here
        {
            await quotes.AddAsync(command.Email, command.Product, cancellationToken);   // which rows: billing's policies
        }
    }
}
```

</details>

The namespace `DTS.DDD.Access` has the types for the first question: stating the requirement on the request, and
checking the caller before the handler runs. They are part of the core package. They depend on no dispatcher and on
no [supporting domain](writing-a-supporting-domain.md):

| Type | What it is |
|---|---|
| `IRequireAccess` | The interface a request implements. It has one member, `RequiredAccess`. |
| `[AllowAnonymous]`, `[SignedIn]`, `[RequiresPermission(permission)]`, `[OrOwn]`, `[OrOwn<TResource>]`, `[Own]` (with an optional `[OwnOnly]`) | The core's attributes for stating a requirement on a request. Packages ship more attributes the same way. Packages also ship permission markers, such as `[OnResource(permission)]`: attributes on a member of the request that name a permission. A request must meet every attribute and marker on it. |
| `AccessRequirement` | What `RequiredAccess` returns: a record that says what is required. The core defines the cases about who is calling, the caller's own, the owner of an aggregate, and the combinations `All` and `Any`. The package that decides a case defines the other cases. |
| `IOwnedByCurrentUser<TValue>` | Returns the caller's own value of a type. The core has one for `Guid`, Tenancy has one for its seat id, and an application can add one for a type it defines. |
| `[Owner]`, `IAggregateOwners<TId>` | `[Owner]` marks the property of an aggregate root that names its owner. This is a fact of the domain. `IAggregateOwners<TId>` reads that owner for a request about the owner's own. The Entity Framework package registers one for every id. |
| `IAccessCheck` | Decides the cases of one package. A package ships one, and a module writes one for its own cases. |
| `CurrentUserAccessCheck` | The core's check of who is calling. It is first in every module's set. |
| `AccessChecks<TRequests>` | The checks of one module. `RequireAsync(request)` checks a request against its requirement, and fails closed. `BeginWork(request, isQuery)` begins the work a check says the handler runs in. |
| `IBeginsWork` | A check that begins work around the handler of a request it let through, as Tenancy's check of `[Operator]` begins operator work. |
| `Checked<T>` | What a check read, kept for the code that handles the same request after it. |
| `RequestInHand` | The request that the current flow of work handles, after the access check let it through, with the requirement it passed. The handler and its save use it, and the check can be asked again through it. |

The host provides the caller ([Running queries as the caller](row-level-security.md#running-queries-as-the-caller)).
[How a request is checked](how-a-request-is-checked.md) follows six requests through all three questions, from the
attribute to the row. Four of them are the Tenancy sample's. On the docs site it has a walk-through you can click
through.

## What a request declares

Each module declares one interface that derives from `IRequireAccess`. Every command and query of the module
implements it. You write this interface yourself, because it separates one module's requests from another's. The
checks are registered for the interface, so a billing request is never checked by the checks of the shipping module.
Mark the interface `[AccessRequests]` and declare it `partial`. The generator then writes into it what the requests'
attributes require.

Most requests state their requirement with an attribute, because the requirement only names a permission and an id
the request carries. A request implements `RequiredAccess` itself in two cases: when the requirement is computed from
the request's values, and for a case of your module's own that has no attribute:

```csharp
[EntityId<Guid>] public readonly partial record struct InvoiceId;

[AccessRequests]
public partial interface IBillingRequest : IRequireAccess;      // one interface per module

[SignedIn]
public sealed record MyInvoices : IBillingRequest;

[AllowAnonymous]
public sealed record ListPlans : IBillingRequest;

public sealed record CloseInvoice(InvoiceId Invoice) : IBillingRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => new BillingAccess.OnInvoice("billing.close", Invoice);
}
```

- **The generator turns attributes into code.** At compile time it writes the call each attribute stands for, one
  line per request, into the module's interface. The interface implements `RequiredAccess` with these lines, for
  example `MyInvoices => AccessRequirement.SignedIn()`. No reflection runs, and nothing is looked up when a request
  is sent. The request itself does not need to be `partial`. A request that implements `RequiredAccess` itself
  returns its own requirement, because C# uses the class's implementation over the interface's. So every reader of the
  property gets the same requirement: the module's checks, a handler that asks them again, and a test.
- **One way per request, and stacked attributes all hold.** A request with both an attribute and the property is
  [DDD00078](diagnostics.md#ddd00078). Several requirement attributes on one request must all hold, like several
  `[Authorize]` attributes in ASP.NET Core. The generated line is `AccessRequirement.All` of their calls, in the
  order they are written ([Stacked attributes](#stacked-attributes)). `[AllowAnonymous]` next to any other
  requirement attribute is a contradiction, reported as [DDD00079](diagnostics.md#ddd00079). The generator writes
  nothing into an interface that is not `partial`. The requirement attributes of its requests are then
  [DDD00083](diagnostics.md#ddd00083), and the message shows the line to write.
- **Implement the member explicitly.** A request that implements `RequiredAccess` does it explicitly, as
  `AccessRequirement IRequireAccess.RequiredAccess => ...`. The requirement then does not become a field of the
  request. It is not serialized, and it is not part of the request's shape.
- **A requirement names the permission and the ids.** It carries a permission and the ids the request names. The
  check reads everything else, such as who holds the permission and where, from where it is stored. A rule that a
  requirement cannot express, such as a rule about what is given to whom or about the current state, belongs in the
  handler, or in the method of the package that the handler calls, such as a method of Tenancy's services.
- **Every request declares a requirement.** A request that declares none is stopped when it is sent, so a forgotten
  requirement lets nobody through. When the interface is `partial`, the build reports it as
  [DDD00077](diagnostics.md#ddd00077). When it is not, the compiler reports CS0535. A request that anyone may send
  says so with `[AllowAnonymous]` or `AccessRequirement.AllowAnonymous()`. In a review this reads as a decision,
  where a `None` would look forgotten. A module whose requests nearly all require the same can state it once, on its
  interface. A request that declares nothing then requires that default ([A module's default](#a-modules-default)).
- **`[AllowAnonymous]` has the same name as the attributes of ASP.NET Core and HotChocolate.** It goes on a request
  in the application layer, which references neither library, so the name is free there. A file that imports
  `Microsoft.AspNetCore.Authorization` or `HotChocolate.Authorization` next to `DTS.DDD.Access` sees two
  attributes with that name, and the compiler reports CS0104. This happens, for example, in a route or a resolver
  that declares its own request. Write the attribute in full, `[DTS.DDD.Access.AllowAnonymous]`, or add an alias
  at the top of that file: `using AllowAnonymous = DTS.DDD.Access.AllowAnonymousAttribute;`.
- **A requirement is a record.** Two requirements with the same values are equal, so a test can compare each
  request's requirement with the one it should declare.

<details>
<summary>Show the code: what the generator writes into the interface</summary>

```csharp title="BillingAccessBehavior.g.cs, shortened"
partial interface IBillingRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => this switch
    {
        ListPlans => AccessRequirement.AllowAnonymous(),
        MyInvoices => AccessRequirement.SignedIn(),
        _ => throw new InvalidOperationException("... declares no access requirement ..."),   // a request of another project
    };
}
```

`CloseInvoice` has no line, because it implements the property itself. The same file also contains the
[behavior](#the-generated-behavior). Whatever asks the checks reads the lines through the property.

</details>

### A module's default

In a module that reads a tenant's data, nearly every request requires a seat in the tenant, `[InTenant]`. A request
that requires a permission already requires a seat. So `[InTenant]` appears alone on the requests that any seat may
send. Such a module can state it once, on its interface. A requirement attribute on the interface is the module's
default. A request of the module that states nothing requires the default. The Tenancy sample's Projects module does
this.

```csharp
[AccessRequests, InTenant]                                                   // the module's default: a caller in the tenant
public partial interface IBoardsRequest : IRequireAccess;

public sealed record ListBoards : IBoardsRequest;                            // states nothing: takes the default

[RequiresPermission(BoardPermissions.Archive)]                                             // states its own: the permission, and only the permission
public sealed record ArchiveBoard(BoardId Board) : IBoardsRequest;

[SignedIn]                                                                   // its own too: a signed-in user, a seat or not
public sealed record MyInvitations : IBoardsRequest;
```

The diagram shows which requirement a request gets. Purple: the request. Green: the request gets a requirement. Red:
the request has no requirement.

```mermaid
flowchart LR
    Request["<b>A request</b><br/><small>of the module</small>"] --> Own{"states its own?<br/>attribute, property<br/>or a base request"}
    Own -- "yes" --> Its["<b>Its own</b><br/><small>and only its own</small>"]
    Own -- "no" --> Default{"interface has<br/>a default?"}
    Default -- "yes" --> Taken["<b>The default</b><br/><small>on a line of its own</small>"]
    Default -- "no" --> Stopped["<b>DDD00077</b><br/><small>at build, and stopped when sent</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Request strong
    class Its,Taken good
    class Stopped bad
```

- **A request that states its own requirement does not get the default.** This holds for an attribute, a permission
  marker, the property, and the attributes and markers of a base request. The default does not replace a stated
  requirement and does not add to it. `MyInvitations` lets a signed-in user without a seat through, as it states. `ArchiveBoard` requires only
  the permission. Several attributes on the interface must all hold, as `AccessRequirement.All` in the order written,
  as on a request.
- **The `switch` shows what each request gets.** A request that takes the default gets its own line with the
  default's call, such as `ListBoards => TenancyAccess.InTenant()`. So the generated file still lists every request
  of the module with its requirement. A request that no line can name, such as a request of another project or one
  with type parameters, gets the default in the last arm. Without a default, the last arm stops such a request.
- **A default must suit every request.** These attributes can be a default:
  - `[SignedIn]`;
  - `[InTenant]`;
  - `[RequiresPermission(permission)]`, with the permission held for the whole tenant. A default reads no member of a
    request, so it cannot use a permission marker;
  - an attribute of your own whose `AttributeUsage` allows `AttributeTargets.Interface`.

  These cannot, and are reported as [DDD00089](diagnostics.md#ddd00089):
  - `[AllowAnonymous]`, because every request that forgot its own requirement would let anyone in;
  - `[SeenWith<TResourceId>(permission)]`, because it is for queries only, and a command that states nothing would
    get it;
  - `[OwnOnly]`, because it reads a member of the request;
  - `[Operator]`, because its `AttributeUsage` allows no interface. The compiler reports CS0592 as well.

  A default on an interface that is not `partial`, or on an interface that is not the module's, is
  [DDD00083](diagnostics.md#ddd00083).
- **Repeating the default is a warning.** An attribute on a request that repeats the default, such as `[InTenant]` on
  `ListBoards`, adds nothing. The build reports it as the warning [DDD00084](diagnostics.md#ddd00084). On a request
  that another request derives from, the attribute is not reported, because the derived request must meet it next to
  its own.
- **The cost: a forgotten permission is not reported.** With a default, [DDD00077](diagnostics.md#ddd00077) no longer
  reports a request that states nothing, because the request gets the default. A command that forgets its permission
  then lets every seat in the tenant through, and the build reports nothing. For this reason the default is opt-in, for a module whose requests nearly all need it, and the generated `switch` shows what each
  request gets. A test that compares each request's requirement with the expected one
  ([Testing the requirements](#testing-the-requirements)) finds the forgotten permission.

<details>
<summary>Show the code: what the generator writes for a module with a default</summary>

```csharp title="BoardsAccessBehavior.g.cs, with the module's default, shortened"
partial interface IBoardsRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => this switch
    {
        ArchiveBoard => TenancyAccess.AtTenant("boards.archive"),
        ListBoards => TenancyAccess.InTenant(),
        MyInvitations => AccessRequirement.SignedIn(),
        // A request this project cannot name, one of another project say, takes the module's default as well.
        _ => TenancyAccess.InTenant(),
    };
}
```

Without a default, the last arm stops a request that has no line. With a default, the last arm returns the same call
as the lines of the requests that take the default.

</details>

## Requirements and their attributes

The table lists every requirement. Each requirement is a method on the class of the package that decides it. The
attribute is the short form. The call next to it is what the attribute stands for, and what a request writes when it
computes its requirement:

| A request requires | Its attribute | Or computed, `RequiredAccess =>` | Let through | Anyone else is refused with |
|---|---|---|---|---|
| anyone, also a caller who did not sign in | `[AllowAnonymous]` | `AccessRequirement.AllowAnonymous()` | everyone, without asking a check | |
| a signed-in user, who does not need to hold anything yet | `[SignedIn]` | `AccessRequirement.SignedIn()` | a user who signed in, including an anonymous sign-in of the identity provider | `Access.NotSignedIn` |
| a caller in the tenant | `[InTenant]`, from [Tenancy](tenancy/who-may-do-what.md#what-a-request-requires-of-its-caller), with `[ForTenant]` on the tenant the request names | `TenancyAccess.InTenant()`, `TenancyAccess.InTenant(tenant)` | a seat in the tenant the request was sent for, and system work there | the caller's own reason, such as `Tenancy.NotSeated`; `Tenancy.Tenant.Mismatch` for a `[ForTenant]` member that names another tenant |
| a permission for the whole tenant | `[RequiresPermission(permission)]` | `TenancyAccess.AtTenant(permission)` | whoever holds the permission at the tenant's root now | `Tenancy.NotPermitted`, naming the permission |
| a permission at a unit | `[AtUnit(permission)]` on the unit | `TenancyAccess.AtUnit(permission, unit)` | whoever holds the permission now at that unit or at a unit above it | `Tenancy.NotPermitted`, with the permission and the unit |
| a permission on a resource | `[OnResource(permission)]` on the resource, and `[ExpectedVersion]` on the version read, from [Membership](membership/resources-and-members.md#a-document-and-the-people-it-is-shared-with) | `MemberAccess.On(permission, resource, expectedVersion)` | whoever holds the permission on it, through its members or from above | the resource's `not-found` or `not-permitted` |
| a permission on any resource of a kind | `[OnAnyResource<TResourceId>(permission)]`, from [Membership](membership/checks-and-saves.md#a-permission-on-any-resource) | `MemberAccess.OnAny<TResourceId>(permission)` | whoever holds the permission on one resource of the kind or more, and system work | the resource's `not-permitted`, naming the permission |
| a query that shows the resources a permission is held on | `[SeenWith<TResourceId>(permission)]`, from [Membership](membership/checks-and-saves.md#access-in-your-own-queries) | `MemberAccess.SeenWith<TResourceId>(permission)` | every caller who signed in, and system work. The query's own statement leaves out the resources where the caller does not hold the permission. | the caller's own reason for a caller who is nobody; the resource's `not-permitted`, naming the permission, for a caller who did not sign in |
| one of the application's operators | `[Operator]`, with `[ForTenant]` on the tenant the request names ([An operator's request](#an-operators-request)) | `TenancyAccess.Operator()`, `TenancyAccess.Operator(tenant)` | a signed-in user with an [operator's token role](tenancy/operators-and-history.md#operators). On a command, the handler runs as operator work. | `Tenancy.OperatorsOnly`; `Tenancy.Tenant.Mismatch` for a request that names another tenant than its `[ForTenant]` member |
| the caller's own, or a permission | `[OrOwn]` on the member that names the value, beside the request's only permission | `AccessRequirement.Any(AccessRequirement.Own(seat), ...)` | the caller the member names, and whoever holds the permission | one `Access.Refused`, with `Access.NotOwn` and the permission's reason |
| only the caller's own | `[Own]` on the member that names the value. `[OwnOnly]` on the request is optional. | `AccessRequirement.Own(seat)` | the caller the member names | `Access.NotOwn` |
| the owner of an aggregate, or a permission | `[OrOwn]` on the aggregate's id, beside the request's only permission. The aggregate marks its owner with `[Owner]`. | `AccessRequirement.Any(AccessRequirement.OwnerOf(board), ...)` | the aggregate's owner, and whoever holds the permission | one `Access.Refused`, with `Access.NotOwn` or `Access.NotFound` and the permission's reason |
| only the owner of an aggregate | `[Own]` on the aggregate's id. `[OwnOnly]` on the request is optional. | `AccessRequirement.OwnerOf(board)` | the aggregate's owner | `Access.NotOwn`; `Access.NotFound` for a row the caller cannot see |
| several of these, all of them | the attributes, stacked, and a permission marker on each member where a permission is held | `AccessRequirement.All(...)` | whoever meets every one | the reason of the first one that fails |
| one of several | | `AccessRequirement.Any(...)` | whoever meets one | one `Access.Refused`, with each one's reason |
| something only your module knows | `[YourOwn]`, declared with `[StatesRequirement]` | a record of your own | what your check lets through | your module's refusal code |

The cases of `AccessRequirement` are about who is calling, or they combine other cases. The core decides them, so a host
without any supporting domain has them. `ICurrentUser` returns the current user. The set of checks asks it once, before
any check, whatever the request requires. In a host that [requires an explicit current
user](row-level-security.md#requiring-an-explicit-current-user), work that began no user fails with `NoCurrentUserException` before
it is let through or refused. This includes a request of `[InTenant]`, whose check asks Tenancy's own caller, and a
request of `[AllowAnonymous]`.

- **`[SignedIn]`** checks whether the caller's token names a user. An anonymous sign-in, which Supabase Auth makes for
  a visitor who has not registered, also names a user. Its token has the `is_anonymous` claim. A handler that accepts
  only a registered user with a verified identity refuses that claim itself. The registration that
  [provisions a tenant](tenancy/who-may-do-what.md#requests-that-provision-a-tenant) does this, and so does Tenancy's
  acceptance of an invitation. System work is not a signed-in user, so `[SignedIn]` refuses it. The handler reads the
  caller's id with `user.Id` ([The id of the signed-in user](#the-id-of-the-signed-in-user)).
- **No requirement exists for system work.** System work is a scope that trusted code starts.
  [System work](#system-work) shows how to write a request that system work sends, and a handler that needs system
  work.

Each call is a static method on the class of the package that decides it, so requirements look alike:
`AccessRequirement.SignedIn()`, `TenancyAccess.InTenant()`, `MemberAccess.On(permission, resource)`.

- They are static methods, because C# infers type arguments from the arguments of a method, and not from those of a
  constructor. So `TenancyAccess.AtUnit(permission, unit)` is closed over your unit id type without you writing it.
- `AllowAnonymous()` and `SignedIn()` are named after who is let through, which is what a reviewer looks for.
- Each package declares what its attributes stand for, with a core attribute on the attribute's class:
  `[StatesRequirement]` or `[PermissionMarker]`. The generator knows no attribute by name. A module declares an
  attribute or a marker for its own case the same way ([Writing your own supporting domain](writing-a-supporting-domain.md)).
  The Projects module of the Tenancy sample declares `[AtProjectUnit(permission)]` for its own case at a unit.

### The id of the signed-in user

A handler behind `[SignedIn]` reads the caller's id with `user.Id` on `ICurrentUser`. The access check has refused
every caller without an id, so the handler writes no check of its own. `ICurrentUser` follows the naming rule of the
toolkit for a value that can be missing. The property `Id` throws, and the property `IdOrNull` returns `null`.

- **`Id` returns the id as a `Guid`.** For a caller who is no signed-in user, it throws `Access.NotSignedIn`, the
  refusal of `[SignedIn]`. So a handler that runs without the access check, such as one a test calls directly,
  refuses that caller in the same way. It does not fail with a server error.
- **`IdOrNull` returns a `Guid?`.** It is `null` for system work and for somebody who has not signed in. Read it where
  both cases happen, such as behind `[AllowAnonymous]`.
- **`IsAuthenticated` narrows `IdOrNull`.** After `user.IsAuthenticated` is true, the compiler knows that
  `user.IdOrNull` has a value, so `user.IdOrNull.Value` gives no warning CS8629. `CurrentUserSnapshot.IsAuthenticated`
  does the same for `CurrentUserSnapshot.Id`.
- **A row access rule compares `user.Id`.** A rule's user is an
  [`IRowUser`](row-level-security.md#row-access-rules-written-in-c). `IRowUser.Id` is a `Guid?`, because the
  generator translates it to SQL, where a caller without an id gives `null`.

```csharp
// Behind [SignedIn], the access check let only a signed-in user through.
var customer = user.Id;

// Behind [AllowAnonymous], a guest and a signed-in user both get here.
if (user.IdOrNull is { } id)
{
    // a signed-in user
}
```

### Where the permission is held

A permission marker is an attribute on one of the request's members. Its argument is the permission, and the member
is the place where the caller must hold it:

- `[AtUnit(permission)]`, from Tenancy: at that unit, or at a unit above it;
- `[OnResource(permission)]`, from Membership: on that resource, through its members. Add `[ExpectedVersion]` on the
  member that holds the version the caller read. The check compares the version only after it finds that the caller
  may act.

`[RequiresPermission(permission)]` on the request names a permission without a marker. A package declares where such a
permission is held. Tenancy declares that it is held for the whole tenant. In a project where no package declares it,
`[RequiresPermission]` is [DDD00080](diagnostics.md#ddd00080).

A marker goes on a positional parameter of a record, or on a property. The generator also reads
`[property: AtUnit(permission)]`. No attribute names a member with a string or with `nameof`.

```csharp
[RequiresPermission(BillingPermissions.CloseTheBooks)]                                     // for the whole tenant
public sealed record CloseTheBooks(int Year) : IBillingRequest;

public sealed record OpenLedger(                                                           // at the unit, or above it
    string Name, [AtUnit(BillingPermissions.OpenLedger)] OrganizationUnitId Unit) : IBillingRequest;

public sealed record ShareDocument(                                                        // on the document, through its members
    [OnResource(DocumentPermissions.Share)] DocumentId Document, UserId With, [ExpectedVersion] long? ExpectedVersion = null) : IDocumentsRequest;

public sealed class ArchiveLedger : IBillingRequest                                       // an ordinary property takes a marker too
{
    [AtUnit(BillingPermissions.ArchiveLedger)] public required OrganizationUnitId Unit { get; init; }
}
```

Each marker is one requirement. A request with two markers requires both. The generator combines their calls with
`AccessRequirement.All`, in the order the markers are written. Attaching an asset to a board needs the permission that
edits the board and the permission that uses the asset:

```csharp
public sealed record AttachAssetCommand(
    [OnResource(BoardPermissions.Edit)] BoardId Board,
    [OnResource(AssetPermissions.Use)] AssetId Asset,
    [ExpectedVersion<Board>] long? Version = null) : ICommand<Board>, IBoardsRequest;
```

```csharp title="the line the generator writes into IBoardsRequest, shortened"
AttachAssetCommand request => AccessRequirement.All(
    MemberAccess.On("boards.edit", request.Board, request.Version),
    MemberAccess.On("assets.use", request.Asset)),
```

- **Each call checks its own resource.** The board's check reads the board, and the asset's check reads the asset.
  The access check runs the calls in order and stops at the first refusal. That refusal has the codes of its
  resource. Each check keeps a hold on its own resource ([The request in hand](#the-request-in-hand)).
- **`[ExpectedVersion<Board>]` names the resource.** Beside markers on two kinds of resource, the type argument says
  whose version it is. The board's check compares the version, and the asset's check only reads the asset. Beside one
  `[OnResource]`, the bare `[ExpectedVersion]` belongs to that marker, and `[ExpectedVersion<Board>]` is allowed too.
- **Two markers of one kind are allowed.** Both are required, for example two boards, or the unit a seat leaves and
  the unit it moves to. A version or `[OrOwn]` cannot say which of two markers of one kind it belongs to. Such a
  request implements `RequiredAccess` ([DDD00080](diagnostics.md#ddd00080), [DDD00085](diagnostics.md#ddd00085)).

The permission is a constant from the catalogue, because an attribute argument must be a constant. The marker names
that constant, for example `[OnResource(ProjectPermissionNames.Edit)]`.

### An operator's request

An operator is one of the application's own staff. An operator is a signed-in user whose token carries one of the
operators' token roles ([Operators](tenancy/operators-and-history.md#operators)). An operator holds no seat in any
tenant and no permission. `[Operator]`, from Tenancy, lets an operator through. The access check refuses every other caller with
`Tenancy.OperatorsOnly`, before the handler runs. A seat is refused whatever it holds, and so is system work.

What happens after the access check depends on the kind of request:

- **A command runs as operator work.** The pipeline begins the work around the handler and ends it when the handler
  returns. Operator work is system work, recorded as the operator. The operator's identity is the current user's id,
  never an id that the request carries. The work holds every permission in its tenant, so a handler of an operator's
  command does the operator's act and nothing more. The handler writes no `using` for it.
- **A query begins nothing.** An operator reads across tenants through the database role of its token,
  `tenancy_operator` in the sample.

A command states the tenant its operator work acts in. There are three choices:

| The command | The operator work acts in | Refused before the handler with |
|---|---|---|
| marks a member `[ForTenant]` | the tenant that the member names | `Tenancy.Tenant.Mismatch`, when the request names another tenant beside the command |
| carries `[Operator(Tenant = OperatorTenant.FromRequest)]` | the tenant that the request names beside the command, as tenant selection reads it (the `Tenant` header in the sample). The operator gets no seat there. | `Tenancy.Tenant.Required` for a request that names no tenant; `Tenancy.NotSeated` for a tenant that does not exist |
| does neither | no tenant, as provisioning needs. A tenant that the request names is ignored. | nothing more |

A command that does both names two tenants. The build reports it as [DDD00103](diagnostics.md#ddd00103). `[ForTenant]`
goes on a positional parameter of a record as written, without a `property:` target, or on a property. It marks the
application's tenant id. Without `[Operator]` on the request it is [DDD00102](diagnostics.md#ddd00102).

`Scope` names the scope of the work. The default is Tenancy's own scope, `tenancy`, which writes Tenancy's tables. A
module's own command names the module's scope, such as `[Operator(Scope = "projects")]`. On a query nothing begins, so
`Tenant` and `Scope` there are the warning [DDD00105](diagnostics.md#ddd00105).

```csharp shortened
[Operator(Scope = "projects")]                       // operator work in the tenant the command names, scope projects
public sealed record RenameTenantProject([ForTenant] TenantId Tenant, ProjectId Project, string Name) : ICommand, IProjectsRequest;

[Operator(Tenant = OperatorTenant.FromRequest)]      // operator work in the tenant of the Tenant header, scope tenancy
public sealed record CloseStaleInvitations : ICommand, ITenantsRequest;

[Operator]                                           // operator work in no tenant: provisioning
public sealed record ProvisionTenant(string Slug, string Name, Guid Administrator) : ICommand<Tenant>, ITenantsRequest;

[Operator]                                           // a query: nothing begins
public sealed record AllTenants(string? After = null) : IQuery<TenantService.TenantPage>, ITenantsRequest;
```

The generator writes `[Operator]` with `[ForTenant]` as `TenancyAccess.Operator(request.Tenant)`, and a property set
on the attribute as a named argument: `TenancyAccess.Operator(request.Tenant, scope: "projects")`. The sample's
`RenameTenantProject` is the first command above. Its handler loads the project, renames it and saves, with no `using`
of its own.

### Valid combinations of attributes

A request must meet every requirement attribute and marker on it. Each marker names its own permission.
`[RequiresPermission]` names a permission without a marker. The build reports attributes that do not go together as an
error, where they are written. Such a request would look correct in a review while it requires something else. An
attribute that adds nothing to its neighbour is a warning.

| The request's only permission | `[RequiresPermission(permission)]` | `[AtUnit(permission)]` | `[OnResource(permission)]` | `[OnResource(permission)]` and `[ExpectedVersion]` |
|---|---|---|---|---|
| is | `AtTenant(permission)` | `AtUnit(permission, unit)` | `On(permission, resource)` | `On(permission, resource, version)` |
| and `[OrOwn]` on a member | `Any(Own(member), AtTenant(permission))` | not allowed: [DDD00085](diagnostics.md#ddd00085) | `Any(All(Own(member), Sees(permission, resource)), On(permission, resource))` | `Any(All(Own(member), Sees(permission, resource, version)), On(permission, resource, version))` |

Next to `[OnResource]`, the caller's own alternative is also checked against the resource. The caller must see the
resource, its version is compared, and the check keeps what the save is checked against, as for the permission
([The caller's own on a resource](#the-callers-own-on-a-resource)). On the id of an aggregate that marks its owner
with `[Owner]`, `[OrOwn]` produces the same with `OwnerOf(member)` instead of `Own(member)`
([The owner of an aggregate](#the-owner-of-an-aggregate)).

A request with several permissions requires all of them. The generator combines them with `All`, in the order they are
written: the attributes on the request first, then the markers on its members. A version and the caller's own each
belong to one of the permissions:

| Beside several permissions | Belongs to | Reported otherwise |
|---|---|---|
| `[ExpectedVersion]` | The request's only `[OnResource]`. | [DDD00080](diagnostics.md#ddd00080) |
| `[ExpectedVersion<TResource>]` | The `[OnResource]` on the id of `TResource`, such as `Board`. Required beside markers on two kinds of resource, allowed beside one. | [DDD00080](diagnostics.md#ddd00080) |
| `[OrOwn]` | The request's only permission, on a marker, in `[RequiresPermission]` or in an attribute of a package that states a permission. | [DDD00085](diagnostics.md#ddd00085) |
| `[OrOwn<TResource>]` | The `[OnResource]` on the id of `TResource`. The `Any` takes the place of that marker's call in the `All`. Required beside two or more permissions, allowed beside one. | [DDD00085](diagnostics.md#ddd00085) |

A version or `[OrOwn]` beside two markers of one kind, such as two boards, cannot say which marker it belongs to. Such
a request implements `RequiredAccess` ([Any and All in RequiredAccess](#any-and-all-in-requiredaccess)).

| On one request | Goes with | Reported otherwise |
|---|---|---|
| `[AllowAnonymous]` | No other requirement attribute, on the request or on a base request, and not the property. | [DDD00079](diagnostics.md#ddd00079), [DDD00078](diagnostics.md#ddd00078) |
| any other requirement attribute | Other requirement attributes, on the request and on its base requests. All of them must hold. Not the property. | [DDD00078](diagnostics.md#ddd00078) |
| `[InTenant]`, `[SignedIn]` | A neighbour that does not already require the attribute. The build reports `[InTenant]` without a `[ForTenant]` member next to a permission of Tenancy's. The build reports `[SignedIn]` next to `[Operator]`. The build reports each of the two next to `[OwnOnly]` with `[Own]` on a member whose own value already requires the attribute. The build reports an attribute that a base request already has. On a sealed request, the build reports an attribute that repeats the default of the module. | [DDD00084](diagnostics.md#ddd00084), a warning |
| `[RequiresPermission]` | A package that declares where a permission without a marker is held, such as Tenancy. Beside markers, and on a base request, it adds one more permission. | [DDD00080](diagnostics.md#ddd00080) |
| `[AtUnit(permission)]` or `[OnResource(permission)]` | A permission, on a member of the id type that the marker takes, which is never null. A request may have any number of markers, also two of one kind. For `[OnResource]`, a permission declared `[On<TResource>]` for that resource. | [DDD00080](diagnostics.md#ddd00080), [DDD00081](diagnostics.md#ddd00081), [DDD00093](diagnostics.md#ddd00093) |
| `[ExpectedVersion]`, `[ExpectedVersion<TResource>]` | The `[OnResource]` it belongs to, on a `long?`. Once for that marker. | [DDD00080](diagnostics.md#ddd00080), [DDD00081](diagnostics.md#ddd00081) |
| `[OrOwn]`, `[OrOwn<TResource>]` | The permission it belongs to, except the permission of `[AtUnit]`. Once per request, on a member that is never null. The member's type has an own value, or is the id of an aggregate whose owner's type has one. Not on the id of a resource with members next to a permission that its owner already holds. | [DDD00085](diagnostics.md#ddd00085), [DDD00086](diagnostics.md#ddd00086), [DDD00088](diagnostics.md#ddd00088), [DDD00096](diagnostics.md#ddd00096) (a warning) |
| `[Own]` | Any other requirement, or none. `[Own]` on a member that the request declares states `[OwnOnly]`. Once, on a member that is never null. The member's type has an own value, or is the id of an aggregate whose owner's type has one. | [DDD00085](diagnostics.md#ddd00085), [DDD00086](diagnostics.md#ddd00086), [DDD00088](diagnostics.md#ddd00088) |
| `[Owner]`, on a property of an aggregate | The aggregate root itself, once, on a property of a type with an own value. The property may be nullable. | [DDD00087](diagnostics.md#ddd00087), [DDD00088](diagnostics.md#ddd00088) |
| `[At]`, from Membership's markers, on a property of an aggregate | The aggregate root itself, once per kind of place, on an instance property. The kind is the type of the place's id, and the property may be nullable. It names a place the aggregate hangs at, such as its unit. The rules of a resource with members read it when the resource is reached from above. | [DDD00097](diagnostics.md#ddd00097), and [DDD00098](diagnostics.md#ddd00098) for rules that reach a class that marks none |
| `[Permissions]`, on a class | A static class whose public constants each have a level, written without a permission: `[AtTenant]`, `[AtUnit]` or `[On<TResource>]`. | [DDD00092](diagnostics.md#ddd00092), [DDD00093](diagnostics.md#ddd00093) |
| `[SeenWith<TResourceId>(permission)]` | A query. | [DDD00082](diagnostics.md#ddd00082) on a command, or on a plain request of the mediator |
| `[Operator]` | Neither `[InTenant]`, `[RequiresPermission]` nor a permission marker, because an operator holds no seat and no permission. On a query, no `Tenant` and no `Scope`. | [DDD00104](diagnostics.md#ddd00104), [DDD00105](diagnostics.md#ddd00105) (a warning) |
| `[ForTenant]` | `[Operator]` without `Tenant = OperatorTenant.FromRequest`. Once per request, on a member of the application's tenant id. | [DDD00102](diagnostics.md#ddd00102), [DDD00103](diagnostics.md#ddd00103), [DDD00081](diagnostics.md#ddd00081) |
| any of them | One module interface of the same project, with `[AccessRequests]` and `partial`. | [DDD00083](diagnostics.md#ddd00083) |

| On the module's interface | Goes with | Reported otherwise |
|---|---|---|
| `[SignedIn]`, `[InTenant]`, `[RequiresPermission(permission)]`, an attribute of your own that allows an interface | `[AccessRequests]` and `partial`. Each other, and all of them must hold. A permission without a marker, held where a package says, such as Tenancy. | [DDD00083](diagnostics.md#ddd00083), [DDD00080](diagnostics.md#ddd00080), [DDD00084](diagnostics.md#ddd00084) |
| `[AllowAnonymous]`, `[Operator]`, `[SeenWith<TResourceId>(permission)]`, `[OwnOnly]` | Nothing, because they cannot be a default. | [DDD00089](diagnostics.md#ddd00089) |

Why these combinations are reported:

- `[AllowAnonymous]` next to a permission would let anyone in where the permission should keep them out. The build
  cannot know which one was meant.
- `[InTenant]` without a `[ForTenant]` member adds nothing next to `[RequiresPermission]`, `[AtUnit(permission)]` or
  `[AtAnyUnit(permission)]`, because only a seat in the tenant, or system work there, holds a permission of Tenancy's.
- `[Operator]` next to `[InTenant]` or a permission refuses every caller. An operator holds no seat and no
  permission, and a seat is no operator. A request that either may send implements the property with
  `AccessRequirement.Any` ([Any and All in RequiredAccess](#any-and-all-in-requiredaccess)).
- `[SignedIn]` next to a permission does add something, and is not reported. System work holds every permission, but
  it is not a signed-in user.
- A version or the caller's own beside two markers of one kind cannot say which marker it belongs to. Beside markers
  of two kinds, the generic form names the resource.
- The caller's own also requires something. Only a signed-in user has a verified identity, so `[SignedIn]` next to
  `[OwnOnly]` with `[Own]` on a `Guid` is a warning. Only a seat in the tenant has its own seat there, so `[InTenant]`
  next to `[OwnOnly]` with `[Own]` on the seat id is a warning too.
- For the permission that `[OrOwn]` pairs with, only what both alternatives require counts. `[InTenant]` next to a
  Tenancy permission with `[OrOwn]` on the seat id adds nothing. `[SignedIn]` there adds something, because system work
  holds the permission. Every other permission of the request counts in full.

### A requirement computed from the request

When the request's values decide the requirement, no attribute can express it, and the request implements the
property itself. The Tenancy sample's `SeatGrants` does this. Without a unit, it lists a seat's roles at every unit
and requires the permission for the whole tenant. With a unit, it lists the roles at that unit and requires the
permission there. The same pattern in a billing request:

```csharp
public sealed record ListLedgers(OrganizationUnitId? Unit) : IBillingRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => Unit is { } unit
        ? TenancyAccess.AtUnit(BillingPermissions.Read, unit)
        : TenancyAccess.AtTenant(BillingPermissions.Read);
}
```

For this reason, `[AtUnit(permission)]` on a unit that may be null is [DDD00081](diagnostics.md#ddd00081). The requirement
depends on whether the unit is given, so the request must compute it.

## Requirements that combine

Some requests require more than one thing:

- Several things at once: a plan the tenant pays for and a permission, or a permission on a project and a permission
  at the unit the project moves to.
- One caller or another: one of the application's operators, or a seat that manages the tenant's seats.
- The caller's own: a person renames their own seat, and somebody with a permission renames any seat.

Each of these is one requirement record. The access check holds the caller to it before the handler runs:

| Written as | Holds when | Refused with |
|---|---|---|
| `AccessRequirement.All(a, b)`, stacked requirement attributes, and several permission markers | Every case holds. The cases are asked in the order they are written. | The refusal of the first failing case. The cases after it are not asked. |
| `AccessRequirement.Any(a, b)` | The first case that holds. The cases after it are not asked. | One `Access.Refused`. Its argument `Reasons` lists each case's refusal, with its refusal code and arguments, in order. |
| `AccessRequirement.Own(value)`, `[OwnOnly]` with `[Own]` on the member | The value is the caller's own. | `Access.NotOwn` |
| `[OrOwn]` on the member, beside a permission | The value is the caller's own, or the caller holds the permission: `Any(Own(value), the permission's case)`. | One `Access.Refused`, with both reasons |
| `AccessRequirement.OwnerOf(id)`, `[OwnOnly]` with `[Own]` on the id of an aggregate | The aggregate's owner, read from its row as the caller, is the caller's own value. | `Access.NotOwn`, or `Access.NotFound` for a row the caller cannot see |

The set gives each case of a combination to the check that decides that case. So cases of different packages
combine: a Membership permission on a project with a Tenancy permission at a unit, or a module's own case with
either. A combination can contain another, as in `Any(All(a, b), c)`. Every case needs a check before any case is
asked. When no check of the module decides one case, the set stops the request, as it would stop that case alone,
even when another case would have let the caller through. `AllowAnonymous()` cannot be combined, because next to
another case it would let in callers that the other case refuses.

A check can keep what it read for the handler and its save ([The request in hand](#the-request-in-hand)). In a
combination, this is kept only after the whole combination let the caller through, and only for the cases that let
the caller through: every case of an `All`, and the one case of an `Any` that passed. A refused combination keeps
nothing, even from cases that passed before the refusal. A branch of an `Any` that refused keeps nothing either. A
permission on each of two resources of one kind keeps a hold on each resource, and each save is checked against its
own hold.

The diagram shows how `Any(a, All(b, c))` is decided. Purple: the requirement. Green: let through. Red: refused.

```mermaid
flowchart LR
    Sent["<b>Any(a, All(b, c))</b>"] --> A{"a"}
    A -- "holds" --> Through["<b>Let through</b>"]
    A -- "refuses" --> B{"b"}
    B -- "holds" --> C{"c"}
    C -- "holds" --> Through
    B -- "refuses" --> Refused["<b>One Access.Refused</b><br/><small>the reason of a, then of All(b, c)</small>"]
    C -- "refuses" --> Refused
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Sent strong
    class Through good
    class Refused bad
```

- **`All` refuses with the refusal of the failing case.** A client reads the same refusal code as when the request
  requires only that case.
- **`Any` refuses with one `Access.Refused`.** It is a `NotPermittedError`, a 403 at the edge, because no
  single case's reason is the answer. Its argument `Reasons` lists each case's reason with its refusal code and
  arguments. Its message names them for a log.
- **Another exception ends the combination.** When a case fails with something other than an `ErrorException`, such as a
  version conflict, that exception is the result, and the cases after it are not asked.
- **`RequestInHand.ToString()` names a combination by the types of its cases**, for example
  `RenameSeat (AccessRequirement.Any(AccessRequirement.Owned<SeatId>, TenancyRequirement.AtTenant))`.

<details>
<summary>Show the code: an Any refusal, and how the edge writes it</summary>

```csharp shortened
// The request: one of the application's operators, or a seat that manages seats for the whole tenant
AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.Any(
    TenancyAccess.Operator(),
    TenancyAccess.AtTenant(TenancyPermissions.SeatsManage));

// A client that wants each reason reads them from the refusal's arguments
if (result.Error is { Code: ToolkitRefusals.Refused } refused
    && refused.Arguments.TryGetValue(ToolkitRefusals.ReasonsArgument, out var value)
    && value is IReadOnlyList<RefusalReason> reasons)
{
    // reasons[0].Code == "Tenancy.OperatorsOnly", reasons[1].Code == "Tenancy.NotPermitted"
}
```

```json
{
  "status": 403,
  "code": "Access.Refused",
  "title": "Access to this was refused.",
  "arguments": {
    "Reasons": [
      { "code": "Tenancy.OperatorsOnly", "arguments": {} },
      { "code": "Tenancy.NotPermitted", "arguments": { "Permission": "tenancy.seats.manage" } }
    ]
  }
}
```

</details>

### Stacked attributes

Requirement attributes stacked on one request must all hold, like several `[Authorize]` attributes in ASP.NET Core.
The generator writes `AccessRequirement.All` of their calls, in the order they are written above the request. The
first attribute is checked first, and when it fails, its refusal is the one the caller gets. The calls of the markers
on the request's members come after the attributes, in the order the markers are written. Each marker call has the
marker's own permission. A module's own attribute, declared with `[StatesRequirement]` as a package declares one
([Writing your own supporting domain](writing-a-supporting-domain.md)), stacks the same way:

```csharp
[RequiresPlan(Plan.Pro)]                                                     // the module's own: the tenant's plan
[RequiresPermission(BoardPermissions.Export)]                                              // Tenancy's: a permission for the whole tenant
public sealed record ExportBoard(BoardId Board) : IBoardsRequest;
```

The generator writes this into the module's interface as `ExportBoard =>
AccessRequirement.All(PlanAtLeast.RequiresPlan(Plan.Pro), TenancyAccess.AtTenant("boards.export"))`. Put the case that
reads nothing first, because a refusal there costs no statement. [A requirement of your
own](how-a-request-is-checked.md#a-requirement-of-your-own) builds this example completely: the requirement, the
attribute, `PlanCheck` and its registration.

- **`[AllowAnonymous]` with another attribute is an error.** The two contradict each other, and the build reports
  [DDD00079](diagnostics.md#ddd00079).
- **An attribute that adds nothing is a warning.** `[InTenant]` without a `[ForTenant]` member next to a permission of Tenancy's, and `[SignedIn]`
  next to `[Operator]`, add nothing to what the other attribute already requires. The build reports
  [DDD00084](diagnostics.md#ddd00084). A package states what its requirement already requires with `Implies` on its
  `[StatesRequirement]` or `[PermissionMarker]`, so a module's own attribute follows the same rule.
- **Two permissions at two places need a marker on each place.** Each marker names its own permission, and the request
  requires both. Two markers of one kind are allowed, such as the unit a seat leaves and the unit it moves to.
- **A derived request adds to its base.** A request that derives from a request with requirement attributes, and has
  attributes of its own, must meet both, the base's first. This works like `[Authorize]` on a controller and on its
  base controller. For example, `[SignedIn] MyReport : Report`, where `Report` has `[InTenant]`, requires
  `All(InTenant(), SignedIn())`, and never `SignedIn()` alone. The base's markers are requirements of the derived
  request too, including a marker without a target on the base record's parameter. A derived request without
  attributes or markers of its own gets the line of its base unchanged. A derived request that inherits a marker gets a
  line of its own with the same calls. A derived request cannot remove what its base requires:
  - `[AllowAnonymous]` on it, below a base that requires something, is DDD00079;
  - a `[RequiresPermission]` of its own adds one more permission to its base's;
  - an attribute that its base already has is DDD00084.
- **A module's default does not stack.** The default is not an attribute of the request. A request that states
  nothing gets the default. A request that states its own requirement, or derives from one that does, gets only that
  requirement ([A module's default](#a-modules-default)).

<details>
<summary>Show the code: a module's own requirement attribute, declared and stacked</summary>

```csharp
public enum Plan { Free, Team, Pro }

// The requirement: a record, so two that say the same are equal
public sealed record PlanAtLeast(Plan Plan) : AccessRequirement
{
    public static PlanAtLeast RequiresPlan(Plan plan) => new(plan);
}

// The attribute names the call it stands for: its constructor's arguments are the call's
[StatesRequirement(typeof(PlanAtLeast), nameof(PlanAtLeast.RequiresPlan))]
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class RequiresPlanAttribute(Plan plan) : Attribute
{
    public Plan Plan { get; } = plan;
}

// The module's check decides PlanAtLeast, beside Tenancy's, for the same interface
services.AddAccessCheck<IBoardsRequest, PlanCheck>();
services.AddTenancyAccess<IBoardsRequest, BoardsContext>();
```

```csharp title="BoardsAccessBehavior.g.cs, shortened"
partial interface IBoardsRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => this switch
    {
        ExportBoard => AccessRequirement.All(
            PlanAtLeast.RequiresPlan((Plan)(2)),
            TenancyAccess.AtTenant("boards.export")),
        // ...
    };
}
```

</details>

A request that needs two permissions at two places has a marker on each place:

- **Two units.** Moving a seat from one unit to another requires the permission that manages seats at both units. The
  access check tested the units the request names, so the handler acts on those units. It removes the seat from
  `From`, and refuses a seat that is not placed there. If the handler moved the seat from wherever it is, a caller with
  the permission at two units could move a seat away from a third unit.
- **A permission from each package.** Moving a project to another unit requires two permissions. The edit permission
  on the project is Membership's. The permission that opens a project at the target unit is Tenancy's. The version
  belongs to the project, the only resource. The Tenancy sample's `MoveProjectToUnit` does the same with its module's
  own marker at the unit, `[AtProjectUnit(permission)]`, which refuses with `Tenancy.NotPermitted`.
- **Two resources.** Attaching an asset to a board requires a permission on each. `[ExpectedVersion<Board>]` names
  the resource whose version the caller read ([Where the permission is held](#where-the-permission-is-held)).

<details>
<summary>Show the code: moving a seat, moving a project</summary>

```csharp
public sealed record MoveSeat(
    SeatId Seat,
    [AtUnit(TenancyPermissions.SeatsManage)] OrganizationUnitId From,
    [AtUnit(TenancyPermissions.SeatsManage)] OrganizationUnitId To) : IResultCommand, ISeatsRequest;

public sealed class MoveSeatHandler(ISeatService seats) : IResultCommandHandler<MoveSeat>
{
    public async ValueTask<Result> Handle(MoveSeat command, CancellationToken cancellationToken)
    {
        // Only the units the access check tested: a seat placed elsewhere is not moved from there.
        var withdrawn = await seats.WithdrawAsync(command.Seat, command.From, cancellationToken);   // refuses a seat not placed at From
        if (withdrawn.IsFailure)
        {
            return withdrawn.Error;
        }

        return await seats.PlaceAsync(command.Seat, command.To, primary: true, cancellationToken);
    }
}

public sealed record MoveProject(
    [OnResource(ProjectPermissionNames.Edit)] ProjectId Project,
    [AtUnit(ProjectPermissionNames.Open)] OrganizationUnitId To,
    [ExpectedVersion] long? ExpectedVersion = null) : ICommand, IProjectsRequest;
```

```csharp title="the lines the generator writes for moving a seat and a project, shortened"
MoveSeat request => AccessRequirement.All(
    TenancyAccess.AtUnit("tenancy.seats.manage", request.From),
    TenancyAccess.AtUnit("tenancy.seats.manage", request.To)),
MoveProject request => AccessRequirement.All(
    MemberAccess.On("projects.edit", request.Project, request.ExpectedVersion),
    TenancyAccess.AtUnit("projects.open", request.To)),
```

</details>

### Any and All in RequiredAccess

Stacked attributes and markers cannot express one caller or another, or a requirement that depends on the request's
values. A version or the caller's own beside two markers of one kind cannot say which marker it belongs to. For these
cases, the request implements the property with `Any` or `All`:

- **One caller or another.** The application's operators read a tenant's audit log across tenants. A seat that manages
  the tenant's seats reads it too: `Any(TenancyAccess.Operator(),
  TenancyAccess.AtTenant(TenancyPermissions.SeatsManage))`. The first case lets an operator through without reading
  anything. The second case lets a seat manager through, with one statement.
- **A version on one of two resources of one kind.** Merging one board into another checks the version of the board
  that receives the merge: `All(MemberAccess.On(BoardPermissions.Edit, Into, Version),
  MemberAccess.On(BoardPermissions.Edit, From))`. `[ExpectedVersion<Board>]` beside two boards cannot say which board
  the version belongs to.

<details>
<summary>Show the code: the audit log, merging two boards</summary>

```csharp
public sealed record TenantAuditLog(TenantId Tenant, PagingArguments Paging) : IQuery<Page<AuditEntry>>, IAuditRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.Any(
        TenancyAccess.Operator(),
        TenancyAccess.AtTenant(TenancyPermissions.SeatsManage));
}

public sealed record MergeBoards(BoardId Into, BoardId From, long? Version = null) : ICommand<Board>, IBoardsRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.All(
        MemberAccess.On(BoardPermissions.Edit, Into, Version),
        MemberAccess.On(BoardPermissions.Edit, From));
}
```

</details>

### The caller's own, or a permission

A request about the caller's own names the value, such as a seat or a user. The check compares that value with the
caller's own value of the same type. The request never states whose value it is. The check takes the caller from the
token, so nobody can act for somebody else by naming them. `[OrOwn]` on that member, next to the request's only
permission, makes the caller's own an alternative to that permission. A person renames their own seat, and whoever holds the
permission renames any seat. The check tests the caller's own first, because that reads nothing. It tests the
permission only when the value is not the caller's.

The diagram shows how the requirement of `RenameSeat` is checked. Purple: the request. Green: let through. Red:
refused.

```mermaid
flowchart LR
    Sent["<b>RenameSeat</b><br/><small>seat S</small>"] --> Own{"S is the<br/>caller's own seat?"}
    Own -- "yes" --> Through["<b>Let through</b><br/><small>nothing read</small>"]
    Own -- "no" --> Permission{"caller holds<br/>tenancy.seats.manage?"}
    Permission -- "yes" --> Through2["<b>Let through</b><br/><small>one statement</small>"]
    Permission -- "no" --> Refused["<b>One Access.Refused</b><br/><small>both reasons</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Sent strong
    class Through,Through2 good
    class Refused bad
```

An `IOwnedByCurrentUser<TValue>` returns the caller's own value of a type. The type decides who provides it:

| The member is a | The caller's own value is | Provided by |
|---|---|---|
| `Guid` | the caller's verified identity: the id the token names | the core, with nothing registered |
| the application's seat id | the caller's seat in the request's tenant, when the seat is active and the tenant is active | Tenancy. `AddTenancy` registers it. |
| the application's user id, marked `[UserId]` | the `sub` claim of the token in that id | the core, with nothing registered ([The user id of the identity provider](#the-user-id-of-the-identity-provider)) |
| another type the application defines | what the application's handle returns | a small handle next to the requests, registered by the host: `services.AddOwnedByCurrentUser<TValue, THandle>()` |
| the id of an aggregate with an `[Owner]` property | the aggregate, when its owner, read from its row as the caller, is the caller's own value of the owner's type | the aggregate, which marks the property. The Entity Framework package reads it, with nothing registered ([The owner of an aggregate](#the-owner-of-an-aggregate)). |

A caller who did not sign in has no own value, and neither has system work. System work holds every permission in its
tenant, but has no seat. An operator has no seat either, so an operator has no own seat id. `[Own]` on the
member requires the caller's own value with no permission as alternative. `[Own]` states `[OwnOnly]`, so `[OwnOnly]`
on the request is optional. Use `[Own]` for leaving a tenant, or for `CloseAccount` below.

- **Next to `[OnResource]`, never next to `[AtUnit]`.** `[OrOwn]` can go next to `[OnResource]`.
  `LeaveCrew([OnResource(ProjectPermissionNames.ManageCrew)] ProjectId Project, [OrOwn] SeatId Seat)` lets callers take
  themselves off the crew of a project they can see, and lets anybody with the permission on the project take anyone
  off. The handler still checks that the seat is on that crew
  ([The caller's own on a resource](#the-callers-own-on-a-resource)). Next to `[AtUnit]` it is
  [DDD00085](diagnostics.md#ddd00085). The unit names where the permission is checked, but the request does not act on
  the unit. A caller could send a unit where they hold the permission together with another person's seat, so a
  permission held at one unit would act on a seat anywhere. A package states which of its markers allow `[OrOwn]`,
  and what the caller's own alternative must still meet there, with `OwnAlternative` on `[PermissionMarker]`.
- **One permission, or a named resource.** The bare `[OrOwn]` pairs with the request's only permission, on a marker
  or in `[RequiresPermission]`. An attribute of a package that states a permission counts too, such as
  `[RequiresOperatorPermission]` of [Operators](operators/using-operators.md#a-request-that-requires-an-operator-permission). The package marks such an attribute with
  `IsPermission = true` on `[StatesRequirement]`. Beside two or more permissions, `[OrOwn<TResource>]` names the resource of the
  `[OnResource]` it pairs with. The caller's own is then an alternative to that permission only. The `Any` takes the
  place of that marker's call among the request's requirements, and the request still requires every other
  permission. `DetachAssetCommand` below lets the seat that attached the asset through on the board. Every caller
  still needs the permission that uses the asset.
- **One mark, on a suitable member.** These are [DDD00085](diagnostics.md#ddd00085):
  - `[OrOwn]` beside no permission;
  - a bare `[OrOwn]` beside two permissions;
  - `[OrOwn<TResource>]` that names a class no marker is on;
  - `[OrOwn]` beside two permissions of one kind;
  - `[OwnOnly]` without `[Own]`, and `[Own]` without `[OwnOnly]` on a member inherited from a base class
    that is no request of a module;
  - one member with both marks;
  - two members with the same mark.

  A mark on a member that may be null, or on a member of a type that has no own value, is
  [DDD00086](diagnostics.md#ddd00086), because the request would be stopped every time. The id of an aggregate that
  marks its owner counts as a type with an own value, through its owner.
- **Written as the property.** The case is `AccessRequirement.Own(value)`. `TenancyAccess.Own(seat)` is the same case,
  next to Tenancy's other calls: `Any(TenancyAccess.Own(Seat), TenancyAccess.AtTenant(permission))`.

<details>
<summary>Show the code: own or a permission, only own, and a handle of the application</summary>

```csharp
[RequiresPermission(TenancyPermissions.SeatsManage)]                                       // rename yourself, or any seat with the permission
public sealed record RenameSeat([OrOwn] SeatId Seat, string? DisplayName) : ITenantsRequest;

public sealed record LeaveCrew(                                                           // take yourself off, or manage the crew
    [OnResource(ProjectPermissionNames.ManageCrew)] ProjectId Project, [OrOwn] SeatId Seat) : IProjectsRequest;

public sealed record DetachAssetCommand(                                                  // the one who attached it, on the board, or the board's editors
    [OnResource(BoardPermissions.Edit)] BoardId Board,
    [OnResource(AssetPermissions.Use)] AssetId Asset,
    [OrOwn<Board>] SeatId AttachedBy) : ICommand<Board>, IBoardsRequest;

public sealed record CloseAccount([Own] UserId User) : IAccountsRequest;    // The caller's own user id only. No permission replaces it.

// The user id, marked [UserId]: the core reads the caller's own from the sub claim, with nothing registered
[EntityId<Guid>("USR"), UserId]
public readonly partial record struct UserId;

// A handle for another type of your own, beside the requests, where the generator sees it
public sealed class CurrentCustomerNumber : IOwnedByCurrentUser<CustomerNumber>
{
    public CustomerNumber? Find(ICurrentUser user) => user.FindClaim("customer_number") is { } number ? new CustomerNumber(number) : null;
}

// The host registers it, once; a later registration for the same type takes the place of an earlier one
services.AddOwnedByCurrentUser<CustomerNumber, CurrentCustomerNumber>();
```

```csharp title="the lines the generator writes, each into its module's interface, shortened"
RenameSeat request => AccessRequirement.Any(
    AccessRequirement.Own(request.Seat),
    TenancyAccess.AtTenant("tenancy.seats.manage")),
LeaveCrew request => AccessRequirement.Any(
    AccessRequirement.All(AccessRequirement.Own(request.Seat), MemberAccess.Sees("projects.crew.manage", request.Project)),
    MemberAccess.On("projects.crew.manage", request.Project)),
DetachAssetCommand request => AccessRequirement.All(
    AccessRequirement.Any(
        AccessRequirement.All(AccessRequirement.Own(request.AttachedBy), MemberAccess.Sees("boards.edit", request.Board)),
        MemberAccess.On("boards.edit", request.Board)),
    MemberAccess.On("assets.use", request.Asset)),
CloseAccount request => AccessRequirement.Own(request.User),
```

</details>

The generator finds an application's handle in the requests' project, or in a project it references when the handle
is public there. A package names the types of its own handles with `[assembly: OwnedByCurrentUser(...)]`. It names them by
type, or by the template the application declares its class with, as Tenancy does for the seat id. `Implies` on that
attribute states what the caller's own already requires: a sign-in for a `Guid`, and a seat in the tenant for the seat
id. A handle answers only from what is already known about the caller, because the check that asks it reads nothing.

A handler that compares the caller's id with a member of its request by hand, such as
`if (query.Account != new AccountId(user.Id))`, gets [DDD00120](diagnostics.md#ddd00120). Put `[OrOwn]` or
`[OwnOnly]` with `[Own]` on the member instead.

#### The owner of an aggregate

A row can have an owner too. A board belongs to its owner, and an order to the customer who placed it.
The ownership is a fact of the domain. The access rule belongs to the request.

- The aggregate root marks the property that names its owner with `[Owner]`. This states a fact about the aggregate.
  It says nothing about who may do what.
- A request marks the aggregate's id with `[Own]` for the owner only, or with `[OrOwn]` next to a
  permission for the owner or the permission. This works as for a value of the caller's own.

The generator sees both. It sees the domain through the project the requests reference. It writes
`AccessRequirement.OwnerOf(request.Board)` when nothing returns the caller's own value of the id type itself.

```csharp
[AggregateRoot<BoardId>]
public sealed partial class Board
{
    public Board(BoardId id, UserId owner) : base(id) => Owner = owner;

    [Owner] public UserId Owner { get; private set; }                       // the fact: whose board it is
}

public sealed record ArchiveBoard([Own] BoardId Board) : IBoardsRequest;    // The board's owner only.

[RequiresPermission(BoardPermissions.Manage)]                                              // the owner, or the permission for every board
public sealed record RenameBoard([OrOwn] BoardId Board, string Name) : IBoardsRequest;
```

```csharp title="the lines the generator writes into IBoardsRequest, shortened"
ArchiveBoard request => AccessRequirement.OwnerOf(request.Board),
RenameBoard request => AccessRequirement.Any(
    AccessRequirement.OwnerOf(request.Board),
    TenancyAccess.AtTenant("boards.manage")),
```

The check works in this order:

1. It gets the caller's own value of the owner's type, as for a value. A caller without one, such as a caller who did
   not sign in or system work, is refused with `Access.NotOwn`, and nothing is read.
2. It reads the owner column of the one row the id names, in one statement, as the caller.
3. A row the caller cannot see, because RLS or a query filter hides it, counts as missing, and the check refuses with
   `Access.NotFound`. Membership does the same for a resource the caller cannot see, with the resource's `not-found`.
4. A row owned by somebody else is `Access.NotOwn`. A row whose owner is null belongs to nobody, and is
   `Access.NotOwn` too.

Next to a permission, each of these refusals lets the check test the permission. When the caller does not hold the
permission either, the caller gets one `Access.Refused` with both reasons.

The diagram shows `ArchiveBoard`. Purple: the request. Green: let through. Red: refused.

```mermaid
flowchart LR
    Sent["<b>ArchiveBoard</b><br/><small>board</small>"] --> Own{"caller has<br/>a UserId?"}
    Own -- "no" --> NotOwn["<b>Access.NotOwn</b><br/><small>nothing read</small>"]
    Own -- "yes" --> Read[("<b>The board's Owner</b><br/><small>read as the caller</small>")]
    Read -- "no row" --> NotFound["<b>Access.NotFound</b>"]
    Read -- "another's, or null" --> NotOwn2["<b>Access.NotOwn</b>"]
    Read -- "the caller's" --> Through["<b>Let through</b>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Sent strong
    class Through good
    class NotOwn,NotFound,NotOwn2 bad
```

- **The storage reads the owner. You write nothing.** An `IAggregateOwners<TId>` reads the owner. The Entity Framework
  package registers one for every id in `AddDDDToolkitEntityFramework`, which a host on Entity Framework already calls.
  It finds the context that maps the aggregate among the registered contexts, once per host. It reads the column of the
  `[Owner]` property. It reads with a context of its own when the host registered a factory for that context, and with
  the request's context otherwise. Another kind of storage registers its own `IAggregateOwners<TId>` for the id. One
  that the host registers replaces the package's. When nothing reads the owner, the request is stopped, as for any
  requirement that no check decides, and the exception names the registration.
- **Problems are found when the host starts.** The generator records in the requests' assembly which aggregates the
  requests ask the owner of: `[assembly: AsksOwnerOf(typeof(BoardId))]`. It does this for its own lines, and for every
  `OwnerOf` call the project writes itself. `AddDDDToolkitEntityFramework` adds the [start-up check](startup-checks.md)
  `entity-framework.owners-mapped`. This check reads the attribute from the assembly of every request interface the host
  registered checks for. It finds the context and the owner column of each aggregate, and keeps them for the requests.
  The host does not start when an owner cannot be read: no context maps the aggregate, two contexts map it, the
  aggregate marks no owner or two, or nothing can compare the owner's type. The message is the one the first request
  would have failed with. A call of `OwnerOf` in a project that declares no request interface is found by its first
  request, with the same message.
- **An own value of the id type comes first.** When something returns the caller's own value of the id type itself, such
  as an `IOwnedByCurrentUser` for that id or Tenancy for its seat id, the line compares the id directly, as `Own(request.Seat)`.
  The owner is then not read. That handle reads nothing, so it is used first.
- **Next to a resource too.** `[OrOwn]` on the id of an aggregate that marks its owner, next to `[OnResource]`, works
  like the caller's own on a resource, with the owner instead of the value: `Any(All(OwnerOf(member), Sees(permission,
  resource)), On(permission, resource))`. The handler still checks that the aggregate belongs to that resource.
- **The owner of a resource with members already holds its permissions.** On a [Membership](membership/overview.md)
  resource, the property marked `[Owner]` names the member who owns the resource. The owner holds every permission
  declared for the owner. So `[OrOwn]` on the resource's own id, next to `[OnResource]` and a permission the owner
  holds, lets nobody through that the permission does not let through. The build reports this as the warning
  [DDD00096](diagnostics.md#ddd00096). Remove `[OrOwn]` in that case. It is useful only for a permission declared with
  `Owner = false`.
- **One owner, of a type with an own value.** For several owners of one aggregate, use a resource with members, which
  [Membership](membership/overview.md) manages, with the permissions each member's roles give. `[Owner]` twice on one
  aggregate, on an entity inside it, or on a type that is not an aggregate root is [DDD00087](diagnostics.md#ddd00087).
  `[Owner]` on a type that has no own value is [DDD00088](diagnostics.md#ddd00088). The build reports it where `[Owner]`
  is declared, for a `string`, a class or an enum. It also reports it at the request, when the requests' project sees no
  handle for the owner's type. An owner that may be null is allowed. A row whose owner is null belongs to nobody.
- **The policies still decide about the rows.** The owner is read as the caller, so the access check never reveals a row
  that the policies hide. Whether the work may then change that row is still up to the policies. Write a row rule for
  it, such as `[RowAccess<Order>]` with `order.PlacedBy?.Value == user.Id`, as the Webshop sample does.

In the Webshop sample, only the customer who placed an order can send it to another address with `ShipElsewhere`.
`Order.PlacedBy` is marked `[Owner]` and may be null. A guest's order therefore belongs to nobody, and nobody can send
it to another address, not even someone with a link to it. Its endpoint asks the checks itself, as an endpoint that sends
nothing does ([Asking the checks yourself](#asking-the-checks-yourself)).

#### The user id of the identity provider

The identity provider writes the user id into the `sub` claim of the token. Supabase Auth and Keycloak write a uuid.
Auth0 writes text, such as `auth0|64f1c2`. Mark the application's user id with `[UserId]`, over the type that the
provider writes:

**Shared/UserId.cs**

```csharp
[EntityId<Guid>("USR"), UserId]                                  // Supabase Auth: the sub is a uuid
public readonly partial record struct UserId;

[EntityId<string>("USR"), UserId]                                // Auth0: the sub is text
public readonly partial record struct UserId;
```

For an id marked `[UserId]` the generator writes:

- `IUserId<UserId>`, so `[Own]`, `[OrOwn]` and `[Owner]` compare the id with the caller's `sub`. The host registers
  nothing.
- The extension properties `user.UserId` and `user.UserIdOrNull` on `ICurrentUser`. The property `user.UserId`
  refuses anyone but a signed-in user with `Access.NotSignedIn`, as `[SignedIn]` does. The property
  `user.UserIdOrNull` returns `null` for system work and for somebody who has not signed in.

```csharp
public sealed class RenameMeHandler(ICurrentUser user, IAccounts accounts) : IResultCommandHandler<RenameMeCommand, Account>
{
    public async ValueTask<Result<Account>> Handle(RenameMeCommand command, CancellationToken cancellationToken)
    {
        var me = user.UserId;   // the request has [SignedIn], so a signed-in user sent it
        // ...
    }
}
```

`ICurrentUser.Subject` returns the `sub` as text. `ICurrentUser.Id` stays a `Guid`, and `ICurrentUser.IdOrNull` is its nullable form. For a `sub` that is no uuid,
`Id` is the name-based uuid of `SubjectIds.From(sub)`, so the same `sub` gives the same `Id` on every request. On a
Postgres of your own, the interceptor writes that uuid as the claim `ddd_user_id`, and `"ddd".current_user_id()`
returns it. A row access rule about a `[UserId]` over a `string` compares with `user.Subject`, which is the claim
`sub` in the policy: `note.Author.Value == user.Subject`.

The Webshop sample marks `CustomerId` with `[UserId]`. The endpoint that places an order writes
`user.CustomerIdOrNull` into `Order.PlacedBy`. A guest has no customer id, so the order of a guest has no owner.
`ShipElsewhere` has `[OwnOnly]` and `[Own] OrderId Order`, so the access check compares `Order.PlacedBy` with the
caller's `sub`. The Webshop registers no `IOwnedByCurrentUser<CustomerId>`.

**Examples/Modules/Ordering/Examples.Webshop.Ordering/Domain/ValueObjects/CustomerId.cs**

```csharp
[EntityId<Guid>, UserId]
public readonly partial record struct CustomerId;
```

**Examples/Modules/Ordering/Examples.Webshop.Ordering/Api/OrderingEndpoints.cs**

```csharp
var order = new Order(OrderId.Create(), shipTo!, priced.Lines, user.CustomerIdOrNull);
```

One project marks one id with `[UserId]` ([DDD00126](diagnostics.md#ddd00126)). The id is a `readonly partial record
struct` over `Guid` or `string` ([DDD00125](diagnostics.md#ddd00125)).

#### The caller's own on a resource

Next to `[OnResource]`, the caller's own alternative is also checked against the resource, like the permission. With
only the test of the caller's own seat, a seat could send the id of any project together with its own seat. So the own
alternative also requires Membership's `MemberAccess.Sees(permission, resource, version)`, which holds when the caller
can see the resource, whether or not they hold the permission there. The resource's check:

- reads this in one statement;
- refuses a resource the caller cannot see with the resource's `not-found`;
- compares the version that `[ExpectedVersion]` names;
- keeps what the [expert hold](membership/checks-and-saves.md#the-expert-hold) checks the save against, as for the
  permission.

So a save that uses `UseMemberHolds` is checked against what the access check read, whichever alternative let the
caller through. A package names this case with `OwnAlternative` on its `[PermissionMarker]`. Tenancy's `[AtUnit]`
names none.

The diagram shows `LeaveCrew`. Purple: the request. Green: let through. Red: refused.

```mermaid
flowchart LR
    Sent["<b>LeaveCrew</b><br/><small>project, seat</small>"] --> Own{"seat is the<br/>caller's own?"}
    Own -- "yes" --> Sees{"Sees: caller<br/>sees the project?"}
    Sees -- "yes, hold kept" --> Mine["<b>Let through</b><br/><small>the handler saves the own place<br/>as system work</small>"]
    Own -- "no" --> Permission{"On: crew permission<br/>on the project?"}
    Sees -- "no" --> Permission
    Permission -- "yes, hold kept" --> Theirs["<b>Let through</b><br/><small>the handler saves as the caller</small>"]
    Permission -- "no" --> Refused["<b>One Access.Refused</b><br/><small>both reasons</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Sent strong
    class Mine,Theirs good
    class Refused bad
```

The database can still require the permission for the save. A resource can mark a permission `ManagesMembers`. This
is the permission that the member service requires to change the members. Membership then adds a restrictive policy
on the member tables, the lock. A member row changes only for a caller who holds that permission, and no row rule of
the application widens this. A caller who takes themselves off passes the access check, and then the database refuses
their row.

So the member service saves the caller's own place as the resource's own work, begun for that one save. It does this
only when the request in hand is the one whose check read the resource, because then its check let it through in
this handling. It saves anybody else's place as the caller, and the database checks that save like every other save
([The caller's own place](membership/resources-and-members.md#the-callers-own-place)).

<details>
<summary>Show the code: taking yourself off, saved as the document's own work</summary>

```csharp
public sealed record LeaveDocument(                                                      // take yourself off, or anybody with the permission
    [OnResource(DocumentPermissions.Share)] DocumentId Document, [OrOwn] UserId Member, [ExpectedVersion] long? ExpectedVersion = null) : IDocumentsRequest;

public sealed class LeaveDocumentHandler(DocumentShareService shares, ICurrentUser user)
{
    public Task<Document> HandleAsync(LeaveDocument command, CancellationToken cancellationToken)
        => user.IdOrNull is { } id && new UserId(id) == command.Member
            ? shares.LeaveAsync(command.Document, cancellationToken, command.ExpectedVersion)                    // the caller's own place: no permission, saved as the document's own work
            : shares.RemoveAsync(command.Document, command.Member, cancellationToken, command.ExpectedVersion);  // anybody else's: documents.share, saved as the caller
}
```

</details>

### Access checks and row policies

The access check decides per request. It reads the caller's permissions once, and at most the owner of the one
aggregate that a request about the owner names, as the caller. It reads no other row of the request. The RLS
policies decide per row, as the caller, for every statement the work sends, whatever the access check decided. So a
combination in a requirement decides who may send the request. The policies decide which rows the work then reads.

Postgres lets a row through when one permissive policy for the caller's role allows it. Tenancy's restrictive
policies also keep a seat to its own tenant. So each alternative of an `Any` that reaches a table of the application
needs its own row rule. Without that rule, the caller passes the access check and then cannot read the table at all,
or reads no rows from it.

The diagram shows the two alternatives of the audit log. Purple: the requirement. Green: rows reached. Red: an
alternative without a row rule.

```mermaid
flowchart LR
    Operator["<b>An operator</b>"] --> Check{"<b>TenantAuditLog</b><br/><small>Any(operator, seats.manage)</small>"}
    Manager["<b>A seat service</b>"] --> Check
    Check -- "operator" --> OperatorRule["<b>Operators read<br/>the audit log</b><br/><small>row rule</small>"]
    Check -- "seats.manage" --> ManagerRule["<b>Seat managers read<br/>the audit log</b><br/><small>row rule</small>"]
    OperatorRule --> Rows[("<b>Audit rows</b><br/><small>of every tenant</small>")]
    ManagerRule --> Own[("<b>Audit rows</b><br/><small>of their own tenant</small>")]
    Check -- "an alternative<br/>without a row rule" --> None["<b>No privilege, or no rows</b>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Check strong
    class Rows,Own good
    class None bad
```

The audit log has one row rule on its table for each alternative:

- one for the operators' token role, which reads the rows of every tenant;
- one for a signed-in seat that manages seats for the whole tenant. Tenancy keeps that seat to its own tenant.

The export writes each rule as a policy for its own role. Postgres allows a row when either policy allows it.

Remove the seat managers' rule, and the access check still lets a seat manager through. What the read then does
depends on who grants the table's privileges:

- The Supabase export writes the privileges from the permissive policies
  ([Privileges from the policies](row-level-security.md#privileges-from-the-policies)). Without the rule, no policy
  gives `authenticated` a privilege on the table. The read fails with 42501, `permission denied`. The toolkit does
  not turn this error into a refusal.
- When the host grants the privileges itself, as with the Postgres export, which writes no grants unless
  `WriteGrants` is set, the read succeeds and returns no rows, with no reason given. Tenancy's
  `OneUserOrAnotherTests` test this case on Postgres.

<details>
<summary>Show the code: the request, its two row rules, and the policies the export writes</summary>

```csharp
// Who may send it: one way or the other. An operator works in no tenant, so the request names the one it reads;
// a seat that names another tenant than its own reads no row of it, since Tenancy keeps a seat to its tenant.
public sealed record TenantAuditLog(TenantId Tenant, PagingArguments Paging) : IQuery<Page<AuditEntry>>, IAuditRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.Any(
        TenancyAccess.Operator(),
        TenancyAccess.AtTenant(TenancyPermissions.SeatsManage));
}

// Which rows: a rule for each way, each for its own role
[RowAccess<AuditEntry>(RowOperations.Read, To = [RowAccessRoles.TokenPrefix + "operator"])]
public static partial class OperatorsReadTheAuditLog
{
    public static bool Allows(AuditEntry entry, IRowUser user) => true;
}

[RowAccess<AuditEntry>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class SeatManagersReadTheAuditLog
{
    public static bool Allows(AuditEntry entry, IRowUser user) => user.HoldsAtTenant(TenancyPermissions.SeatsManage);
}
```

```sql
CREATE POLICY "Operators read the audit log (select) for tenancy_operator" ON "audit"."AuditEntries" FOR SELECT TO tenancy_operator
    USING (TRUE);

CREATE POLICY "Seat managers read the audit log (select) for authenticated" ON "audit"."AuditEntries" FOR SELECT TO authenticated
    USING ((SELECT "tenancy".holds_at_tenant('tenancy.seats.manage')));

-- Tenancy's own, on every table kept to a tenant: a seat reads its tenant's rows alone, and an operator writes none
CREATE POLICY "Kept to its tenant (all) for authenticated" ON "audit"."AuditEntries" AS RESTRICTIVE FOR ALL TO authenticated
    USING ("TenantId" = (SELECT "tenancy".current_tenant()))
    WITH CHECK ("TenantId" = (SELECT "tenancy".current_tenant()));
CREATE POLICY "Operators only read (insert) for tenancy_operator" ON "audit"."AuditEntries" AS RESTRICTIVE FOR INSERT TO tenancy_operator
    WITH CHECK (false);
-- ... and the same for update and delete
```

`tenancy_operator` is the database role that the host maps the operators' token role to
([Token roles](row-level-security.md#token-roles)). The export adds the comment `DDDToolkit row access rule` to each
policy, and uses it to find the policy again.

</details>

The same applies to the caller's own. `RenameSeat` lets a seat rename itself, or any seat with the permission. The
Tenancy sample's column rule on the seat's name, `NameChangesByTheSeatOrWithTheSeatsPermission`, repeats both
alternatives for each row:
`seat.Id == user.CurrentSeatId() || user.HoldsAtTenant(RenameSeat.RequiredPermission)`.

## System work

A requirement says who may send a request. It says nothing about the user the work then runs as. System work is not
a requirement. It is a scope that trusted code starts explicitly around the work, with one of these calls:

- `access.BeginSystem(scope)` on the core's `AccessManager`, system work in a module's scope, which the row access
  rules hold;
- `access.BeginSystemBypassingRowAccess()` on the core's `AccessManager`, system work that no row access rule holds;
- a call of a supporting domain's access manager, which derives from `AccessManager`, such as `access.BeginSystem()`
  and `access.BeginSystemIn(tenant)` on Tenancy's `TenancyAccessManager`.

When the result is disposed, the previous user is current again. `ICurrentUser` only answers who the work runs as. It
begins nothing. Tenancy's `BeginSystem()` begins system work outside every tenant in Tenancy's scope. No `BeginSystem`
call begins system work past the row access rules. Only `BeginSystemBypassingRowAccess()` does.

The pipeline begins one kind of system work itself: the operator work of a command marked `[Operator]`
([An operator's request](#an-operators-request)). The operator sends a request, and the access check lets only an
operator through. The work is recorded as that operator.

- **Trusted code starts it, around the send or inside the handler.** A seeder, a job or an import starts it. Inside
  it, the code either calls the package's service directly, without a request, or sends a request. The sample's seeding does
  both. It provisions its tenants without a request, and sends `MarkTenantAsDemo` in each tenant. A handler starts
  system work itself for the one step its caller may not do, as the registration that
  [provisions a tenant](tenancy/who-may-do-what.md#requests-that-provision-a-tenant) does.
- **The request states who may send it, like any other request.**
  - A request that system work sends in a tenant requires `[InTenant]`. System work in that tenant passes it.
  - A development route that provisions tenants requires `[AllowAnonymous]`. A registration that a signed-in person
    sends requires `[SignedIn]`.
  - System work is not a signed-in user. So a request that only system work outside any tenant sends, or a request of
    a module without Tenancy, passes only `[AllowAnonymous]`. Declare `[AllowAnonymous]`. Add the request to your
    test's list of requests that anyone may send ([Testing the requirements](#testing-the-requirements)), so a review
    sees the decision. Refuse everyone else in the handler.
  - When only trusted code ever runs the work, call the work inside the scope. No request is needed.
- **The handler refuses everyone except system work.** The handler, or the service of the package it calls, checks
  which caller it runs as. It refuses every other caller with `Access.SystemOnly` (`ToolkitRefusals.SystemOnly`).
  - `user.RequireSystemWork()` on `ICurrentUser` does this in any host.
  - In a tenant, Tenancy's access manager has `access.CurrentTenant.IsSystem`. The sample's `MarkTenantAsDemo` reads
    `access.CurrentTenant.Id` first, so a caller without a seat gets its own refusal, and then reads `IsSystem`.
  - Tenancy's provisioning refuses every other caller itself.

  The caller who sent the request gets no extra permissions from it, because only the handler decides what the system
  work does.
- **Use `user.RequireSystemWork()`, and do not test `user.IsSystem` yourself.** In a host that does not
  [require an explicit current user](row-level-security.md#requiring-an-explicit-current-user), `ICurrentUser` answers system
  work for any flow that began no user, including a web request that no source knows. Only a begun user,
  `user.IsBegun`, shows that trusted code started the work. `RequireSystemWork` checks both.

The diagram shows the seeding. The shaded part runs as system work.

```mermaid
sequenceDiagram
    participant Seeder
    participant Check as The access check
    participant Handler as MarkTenantAsDemo's handler
    rect rgba(91, 46, 201, 0.12)
    Seeder->>Seeder: starts system work in the tenant
    Seeder->>Check: MarkTenantAsDemo
    Check->>Handler: [InTenant] lets it through
    Handler->>Handler: checks IsSystem, which is true
    Handler-->>Seeder: the tenant is marked
    end
    Seeder->>Seeder: the scope ends
```

<details>
<summary>Show the code: system work started around the send, and a handler that accepts only system work</summary>

```csharp shortened
// The seeding, trusted code: system work in the tenant, around what it sends
using (access.BeginSystemIn(tenant.Id))
{
    await sender.Send(new MarkTenantAsDemo(), cancellationToken);
}

// Who may send it: a caller in the tenant, which the system work there is
[InTenant]
public sealed record MarkTenantAsDemo : ICommand<Tenant>, ITenantsRequest;

public sealed class MarkTenantAsDemoHandler(TenancyRepositories store, TenancyAccessManager access) : ICommandHandler<MarkTenantAsDemo, Tenant>
{
    public async ValueTask<Tenant> Handle(MarkTenantAsDemo command, CancellationToken cancellationToken)
    {
        var current = access.CurrentTenant;
        var tenant = current.Id;
        if (!current.IsSystem)
        {
            throw ToolkitRefusals.Refuse(ToolkitRefusals.SystemOnly).ToException();           // what only system work may do
        }

        // ... load the tenant, mark it, save, and return it
    }
}

// A module without Tenancy: an import a job sends inside access.BeginSystem("billing")
[AllowAnonymous]                                                              // system work is nobody's sign-in
public sealed record ImportPrices(string File) : ICommand, IBillingRequest;

public sealed class ImportPricesHandler(ICurrentUser user, IPriceList prices) : ICommandHandler<ImportPrices>
{
    public async ValueTask<Unit> Handle(ImportPrices command, CancellationToken cancellationToken)
    {
        user.RequireSystemWork();                                             // Access.SystemOnly for anyone else
        await prices.ImportAsync(command.File, cancellationToken);
        return Unit.Value;
    }
}
```

</details>

## What answers it

Each case is a record that derives from `AccessRequirement`. The package that can decide the case owns it, and ships
the `IAccessCheck` that decides it:

| The case is about | Its requirement | Its check is added with |
|---|---|---|
| who is calling: anyone, a signed-in user | `[AllowAnonymous]` and `[SignedIn]`, `AccessRequirement.AllowAnonymous()` and `SignedIn()`, from the core | Nothing. Every module's set asks the core's `CurrentUserAccessCheck` first, and `AllowAnonymous()` needs no check at all. |
| the caller's own | `[OrOwn]`, `[OwnOnly]` with `[Own]`, `AccessRequirement.Own(value)`, from the core | Nothing for a `Guid` or for Tenancy's seat id. `services.AddOwnedByCurrentUser<TValue, THandle>()` for a type you define. |
| the owner of an aggregate | `[OrOwn]`, or `[OwnOnly]` with `[Own]`, on the id of an aggregate that marks its owner `[Owner]`; `AccessRequirement.OwnerOf(id)`; from the core | Nothing more on Entity Framework, whose `AddDDDToolkitEntityFramework` registers what reads the owner. The caller's own value of the owner's type, as in the row above. |
| several cases at once, or one of several | stacked attributes and markers, `AccessRequirement.All(...)` and `Any(...)`, from the core | Nothing. The set gives each case to the check that decides it. |
| a tenant: a seat in it, a permission for the whole tenant or at a unit, operators | `[InTenant]`, `[RequiresPermission(permission)]` for the whole tenant, `[AtUnit(permission)]` on a unit, `[Operator]` with `[ForTenant]`; `TenancyAccess.InTenant()` and the other cases of `TenancyRequirement`; from [Tenancy](tenancy/who-may-do-what.md#what-a-request-requires-of-its-caller) | `services.AddTenancyAccess<TRequests, TContext>()`, once per module. It adds Tenancy's check and the check of the operator cases. |
| a resource with members: a permission held on it | `[OnResource(permission)]` on the resource, `[OnAnyResource<TResourceId>(permission)]`, `[SeenWith<TResourceId>(permission)]`; `MemberAccess.On(permission, resource)`, `OnAny` and `SeenWith`; from [Membership](membership/resources-and-members.md#a-document-and-the-people-it-is-shared-with) | `services.AddDocumentMemberAccess<IFilingRequest>()`, generated for each resource. A module that does not own the resource adds `services.AddAccessCheck<IClientsRequest, MemberOnAnyCheck<ProjectId>>()` for `OnAny`. |
| something only your module knows | a record of your own | `services.AddAccessCheck<IBillingRequest, BillingAccessCheck>()` |

A check of your own has two methods:

- `Decides` returns whether a requirement is one of the check's cases. It looks only at the requirement.
- `RequireAsync` checks the caller against the requirement. It returns to let the caller through. It throws a refusal
  with your module's refusal code to refuse.

So a branch the check forgets lets the caller through. With several cases, end the `switch` with `default: throw`,
as the packages' checks do. A case added later without its branch then refuses. The example below has one case, and
the cast does the same.

```csharp
public abstract record BillingAccess : AccessRequirement
{
    public sealed record OnInvoice(string Permission, InvoiceId Invoice) : BillingAccess;
}

// Yours: whatever answers whether the caller holds a permission on an invoice
public interface IInvoiceAccess
{
    ValueTask<bool> HoldsPermissionAsync(string permission, InvoiceId invoice, CancellationToken cancellationToken);
}

public sealed class BillingAccessCheck(IInvoiceAccess invoices) : IAccessCheck
{
    public bool Decides(AccessRequirement requirement) => requirement is BillingAccess;

    public async ValueTask RequireAsync(AccessRequirement requirement, IRequireAccess request, CancellationToken cancellationToken)
    {
        var required = (BillingAccess.OnInvoice)requirement;
        if (!await invoices.HoldsPermissionAsync(required.Permission, required.Invoice, cancellationToken))
        {
            throw new NotPermittedError("Billing.Invoice.NotPermitted", "That takes a permission on the invoice.").ToException();
        }
    }
}

public static class BillingModule
{
    public static IServiceCollection AddBilling(this IServiceCollection services)
        => services.AddAccessCheck<IBillingRequest, BillingAccessCheck>();
}
```

`AddAccessCheck` registers three things, each per scope: the check, the set of checks of the interface
(`AccessChecks<IBillingRequest>`), and `Checked<T>`. A check added for one interface is not asked about the requests
of another interface. A module that uses a package's check adds it for its own interface. Adding the same check for
the same interface again changes nothing.

**It fails closed.** `AccessChecks<IBillingRequest>.RequireAsync` stops two kinds of request with an exception: a
request that declares nothing, and a request whose requirement none of the interface's checks decides. A case added
without its check lets nobody in. The exception names the missing registration. For a package's case it names the
package's call, for example `services.AddTenancyAccess<IBillingRequest, TContext>()` for Tenancy. The package states
this call with `[AccessCheckRegistration]` on its requirement. For a case of your own, the exception names
`AddAccessCheck<IBillingRequest, TCheck>()`.

**The handler acts on its request.** The check tested the ids the request names. So the handler takes its ids from
the request, and loads what it changes as the caller can see it now:

```csharp
public interface IInvoiceStore
{
    Task CloseAsync(InvoiceId invoice, CancellationToken cancellationToken);
}

public sealed class CloseInvoiceHandler(IInvoiceStore store)
{
    public Task HandleAsync(CloseInvoice command, CancellationToken cancellationToken)
        => store.CloseAsync(command.Invoice, cancellationToken);
}
```

The permission is only about who is calling. Other checks happen elsewhere:

- The aggregate keeps its own data valid.
- The version detects a change since the caller read the data: `ExpectVersion` at the load, and the comparison of the
  save.
- When the database checks every row, it checks the write again as the caller.

**A check can keep what it read for the handler.** When a check computes an answer that the handler also needs, it
keeps the answer in `Checked<T>`, so the handler does not ask again:

- The check calls `KeepFor(request, answer)`.
- The handler calls `TakeFor(request)`. It returns what the request's latest pass kept, once. It throws for a request
  that passed no check that keeps a `T`.
- A request is found by reference, so declare it as a class or a record class.
- What a check keeps is also stored with the [request in hand](#the-request-in-hand). Code that is not handed the
  request finds it there. The [expert hold](membership/checks-and-saves.md#the-expert-hold) of the Membership package
  uses this to check a save against what its check read, with no line in the handler.
- When several cases of a [combination](#requirements-that-combine) each keep a `T`, for example a permission on each
  of two documents, each is kept, in the order the cases were asked. `TakeAllFor(request)` returns all of them.
  `TakeFor` throws, because it cannot know which one the handler means. `Checked<T>.TryFindInHand(each => ..., out var
  kept)` finds the one that the code is about, such as the hold on the document a save changes.

The diagram shows how the checks of `IBillingRequest` handle `CloseInvoice`. Purple: the request. Green: the handler
runs. Red: refused or stopped.

```mermaid
flowchart LR
    Request["<b>CloseInvoice</b><br/><small>a permission on an invoice</small>"] --> Checks["<b>The checks</b><br/><small>of IBillingRequest</small>"]
    Checks -- "who is calling" --> Core["<b>The core's check</b>"]
    Checks -- "a package's case" --> Package["<b>The package's check</b>"]
    Checks -- "the module's own case" --> Own["<b>The module's check</b>"]
    Checks -- "no check decides it" --> Stopped["<b>Stopped</b>"]
    Core -- "met" --> Handler["<b>The handler</b>"]
    Package -- "met" --> Handler
    Own -- "met" --> Handler
    Core -- "not met" --> Refused["<b>Refused</b><br/><small>with a refusal code</small>"]
    Package -- "not met" --> Refused
    Own -- "not met" --> Refused
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Request strong
    class Handler good
    class Stopped,Refused bad
```

<details>
<summary>Show the code: how the set asks the checks</summary>

```csharp shortened
// AccessChecks<TRequests>.RequireAsync, the package's, shortened
// The first check that decides a requirement holds the caller to it
var requirement = request.RequiredAccess
    ?? throw new InvalidOperationException("CloseInvoice declares no access requirement. ...");

if (requirement is AccessRequirement.Anyone)                    // AllowAnonymous()
{
    return;                                                     // decided here, by asking nobody
}

var check = checks.FirstOrDefault(candidate => candidate.Decides(requirement))
    ?? throw new InvalidOperationException("CloseInvoice declares 'BillingAccess.OnInvoice', which none of the access checks registered for IBillingRequest decides. ...");

await check.RequireAsync(requirement, request, cancellationToken);  // in hand for the flow that handles the request
```

</details>

**The passed check stays available to the handler.** The request is [in hand](#the-request-in-hand) for the flow of
work that handles it, with the requirement it passed. So the check can be [asked again](#asking-the-check-again) later
in that flow. The toolkit does this when the policies refuse a save that the check allowed.

## Asking the checks yourself

Something must ask the checks before every handler. On the toolkit's mediator the
[generated behavior](#the-generated-behavior) asks them. Where a request reaches its handler another way, whatever
hands it over makes one call: your own dispatcher, an endpoint filter, or a behavior of another library.

```csharp
public interface IHandler<TRequest>
{
    Task HandleAsync(TRequest request, CancellationToken cancellationToken);
}

public sealed class BillingDispatcher(AccessChecks<IBillingRequest> checks, IServiceProvider services)
{
    public async Task SendAsync<TRequest>(TRequest request, CancellationToken cancellationToken)
        where TRequest : class, IBillingRequest
    {
        await checks.RequireAsync(request, cancellationToken);                              // returns, or refuses
        using (checks.BeginWork(request, isQuery: false))                                   // the work a check begins, or none
        {
            await services.GetRequiredService<IHandler<TRequest>>().HandleAsync(request, cancellationToken);
        }
    }
}
```

The checks, the dispatcher and the handlers come from one scope, the scope of the request. What a check keeps is taken
by a handler of the same scope. Ask the checks and run the handler in one `async` method, as above. The request is
then [in hand](#the-request-in-hand) for the handler and its save, with the check it passed, until the method returns.
A method without `async` that returns the task of the checks leaves the request in hand for its caller instead.

`BeginWork` begins the work that a check says the handler runs in, and returns `null` when no check begins any. Call
it after `RequireAsync`, in the same method, and run the handler inside it. Tenancy's check of `[Operator]` begins
operator work here for an operator's command ([An operator's request](#an-operators-request)). `isQuery` says whether
the request only reads. Pass `true` for a query, and a check begins no work for it. `BeginWork` throws for a request
that is not in hand in this flow of work.

## The request in hand

`AccessChecks<TRequests>.RequireAsync(request)` puts the request *in hand* for the flow of work that asked, from the
moment the checks let it through. In the method that asked, and in whatever that method runs next (the handler, and
the save the handler ends with), two properties are available:

- `RequestInHand.Current.Request`: the request;
- `RequestInHand.Current.Requirement`: the requirement it declared.

A request that the checks refused is not in hand. Code can find what a check kept for the request without being handed
the request, with `Checked<T>.TryFindInHand(out var kept)`. This leaves the value where it is. For several values, use
`Checked<T>.FindAllInHand()` and `TryFindInHand(match, out var kept)`.

```csharp
await checks.RequireAsync(command, cancellationToken);    // in hand from here, once it passed
await handler.HandleAsync(command, cancellationToken);    // and here, down to the save
// RequestInHand.Current.Request is command; Checked<T>.TryFindInHand(out var kept) finds what its check kept
```

- **It follows the flow of work, as a user begun with `access.BeginAs` does.** It flows into what the method runs after
  the checks, and into tasks started there. It does not flow back out. Once the method that asked returns, its caller
  has nothing in hand. So two requests sent side by side each have their own request in hand. A request sent from
  inside the handling of another request, through its own sender, is in hand for its own handling. The outer request
  is in hand again once it returns.
- **Ask in an `async` method.** Only an `async` method restores the flow of its caller when it returns. A method that
  is not `async`, asks the checks, and returns the task of the handling leaves the request in hand for its caller.
  Whatever that caller runs next, including a handler it calls directly, then counts as part of the request's
  handling.
- **A helper that only asks the checks** has the request in hand only inside itself. Code that relies on the request
  in hand, such as the expert hold, then finds none, and reports this.
- **Code after the handling has nothing in hand.** So a save that relies on the request in hand must happen inside
  the handling. Register a unit-of-work behavior that saves after the handler after the access behavior. An endpoint
  must not save after `Send`.
- **A streamed query** has its request in hand until its handler returns the first item. The reader of the stream
  asks for every later item, in the reader's own flow.
- **It is separate from the scope.** One scope can handle several requests, such as the mutations of one GraphQL
  request. The request in hand is the one whose handling the code is in. Nothing that an earlier request left in the
  scope is in hand.

### Asking the check again

`RequestInHand.Current.StillPassesAsync()` asks the check the request passed again, now, as the same caller. It keeps
nothing for a handler while it does this. It returns:

- `true` when the check still lets the caller through;
- `false` when the check refuses.

Any other exception the check throws comes out unchanged. This includes a `ConcurrencyConflictException`, which means
the resource changed since the version the request named. It says nothing about whether the caller may act. A request
that anyone may send passed without asking a check, and passes again the same way. Only the requirement the request
declared is asked again. A rule that a handler or a package's service checks itself is not part of it.

The toolkit calls it when the policies or a guard refuse a save that the check allowed. The answer tells two cases
apart: the caller's permissions changed in the meantime, or C# and the policies apply a rule differently
([When the policies refuse what C# allowed](row-level-security.md#when-the-policies-refuse-what-c-allowed)). For a
log line, `ToString()` names the request and its requirement by their types, never by their values:
`ChangeProjectName (MemberAccess<ProjectId>.On)`.

## The generated behavior

Mark the interface, and the generator writes the pipeline behavior of the toolkit's mediator that asks the checks, and
its registration. The behavior runs in front of every request of the interface that is sent through `ISender`
([Sending requests](event-delivery.md#sending-requests)).

```csharp
[AccessRequests]
public partial interface IBillingRequest : IRequireAccess;

// Written beside the interface: BillingAccessBehavior<TMessage, TResponse>, for every message that implements
// it and for no other, and the call that puts it in the pipeline with the set of checks it asks.
services.AddBillingAccessBehavior();
```

<details>
<summary>Show the code: what the generator writes</summary>

```csharp title="BillingAccessBehavior.g.cs, shortened"
public sealed class BillingAccessBehavior<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
    where TMessage : notnull, IBillingRequest, IMessage
{
    private readonly AccessChecks<IBillingRequest> _checks;

    public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        await _checks.RequireAsync(message, cancellationToken).ConfigureAwait(false);
        using (_checks.BeginWork(message, isQuery: message is IBaseQuery))
        {
            return await next(message, cancellationToken).ConfigureAwait(false);
        }
    }
}

public static class BillingAccessBehaviorRegistration
{
    public static IServiceCollection AddBillingAccessBehavior(this IServiceCollection services)
    {
        services.AddAccessChecks<IBillingRequest>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(BillingAccessBehavior<,>)));
        return services;
    }
}
```

</details>

- The behavior is named after the interface: `IBillingRequest` gives `BillingAccessBehavior`. It is in the
  interface's namespace and has the interface's visibility. An interface the behavior cannot be written for is
  [DDD00056](diagnostics.md#ddd00056).
- The registration, `AddBillingAccessBehavior`, is also in the interface's namespace. Code in that namespace and in
  the namespaces inside it sees the call. Code anywhere else needs a using directive, and this includes a registration
  class one namespace up. Without it the call is CS1061, and [DDD00107](diagnostics.md#ddd00107) names the namespace.
- The behavior runs the next step inside `BeginWork`, so the work a check begins reaches the handler and ends with it.
  A command an operator sends runs as operator work this way. A message that implements `IBaseQuery` is passed as a
  query, and a check begins nothing for it.
- A streamed message, such as an `IStreamQuery<T>`, passes its own pipeline, `IStreamPipelineBehavior<,>`.
  No `IPipelineBehavior<,>` is part of that pipeline. So the generator writes a second class,
  `BillingAccessStreamBehavior<TMessage, TResponse>`, and the same call registers it. The checks of a stream query that
  implements the interface run before its handler streams anything. The stream behavior begins no work, because the
  reader of the stream asks for each item in its own flow.
- Both behaviors are registered per scope, like the checks and the handlers. Behaviors run in the order they were
  registered.
- The generator reads the shape of `IPipelineBehavior<TMessage, TResponse>` and
  `IStreamPipelineBehavior<TMessage, TResponse>` from the DTS.DDD.Abstractions the project references. An
  Abstractions of another version, with a shape the generator does not know, is [DDD00057](diagnostics.md#ddd00057),
  and nothing is written.
- A notification reaches its handlers through neither pipeline, so nothing would check its requirement. A
  notification that implements the interface is [DDD00058](diagnostics.md#ddd00058). Send work that needs a check as
  a command or a query.
- The mediator is declared for .NET 10 and .NET 11. A project for netstandard2.0 gets no behavior and no registration. You call
  `RequireAsync` yourself there, [as described above](#asking-the-checks-yourself). The generator still writes the
  requirements of the attributes into a `partial` interface, because your call reads them. A call to the registration
  of such a project is [DDD00107](diagnostics.md#ddd00107).

The registration adds both behaviors open, so they stand in front of every message of the interface. A host may
register a behavior closed over one message instead, with
`services.AddPipelineBehavior(typeof(BillingAccessBehavior<CloseInvoice, Unit>))`. That registration holds that
message only. The [start-up check](#handlers-reached-without-the-access-check) then names every message of the
interface that the host left out.

## Handlers reached without the access check

The checks run only when something asks them. The behavior asks them in the pipeline that a sent request passes. A
request that reaches its handler another way is not checked. A handler that takes what its check kept, with
`Checked<T>`, fails, because nothing was kept. Any other handler runs, and only the database checks it. Per table, the
database check is coarser than the requirement of a request. A policy must let every member who may write a project's
row write it, whether to close the project or to rename it. So the policy lets a rename through for a member who may
only close the project.

The toolkit detects two ways around the behavior:

- A missing behavior stops the host at start-up, in a host that calls `RunStartupChecks()`.
- A handler called directly in code is reported when the code builds.

In detail:

- **The behavior is missing from the pipeline.** This happens when a module registers its checks but not the
  behavior, when a host forgets the registration of a module completely, or when a host registers the behaviors closed
  over their messages and leaves one out. Registering the checks adds the [start-up check](startup-checks.md)
  `access.behaviors-registered` for each interface the generator wrote a behavior for. A host that calls
  `RunStartupChecks()` then does not start. The message names the behavior, its interface, and the line that adds it.
  You write nothing for this check: `AddAccessCheck`, `AddTenancyAccess`, the generated `AddDocumentMemberAccess` and
  `AddBillingAccessBehavior` itself all add it.
- **How the start-up check works.** The generated registration registers every handler as its handler interface,
  closed over its message. So the check reads from the host's registrations which commands and queries the host can handle. For each
  of them whose interface has a generated behavior, in any module, the behavior must be in its pipeline. It counts
  when it is registered open, as the generated call registers it, or closed over that message, as `AddPipelineBehavior`
  registers a closed behavior. A streamed query needs the stream behavior. A module without streamed queries needs nothing in that
  pipeline. A behavior registered as a service that no pipeline asks for, such as the behavior type itself, does not
  count, and the message states this. One registration adds the check for every module. So a module whose registration
  was forgotten is found, as long as any other module registered its checks. A host that registered no checks of any
  module has no start-up check at all, because no part of the toolkit's access is in it.
- **Code calls a handler directly.** `handler.Handle(request, cancellationToken)` with a request of a marked
  interface is the warning [DDD00061](diagnostics.md#ddd00061), at the call. A code fix sends the request through an
  `ISender` that the code can reach. Only the call is reported, not constructing or injecting a handler. These calls
  are not reported:
  - a decorator that passes the request it was given to its inner handler, because that request already passed the
    pipeline;
  - any call in a test project, where a test calls a handler on purpose to test it alone.
- **A transport that skips the pipeline.** A route, a GraphQL resolver or a message consumer that sends through
  `ISender` passes the behavior like any other caller. One that calls a handler of a marked request directly is the
  case above, and is reported where it is written. A transport that dispatches in another way must ask the checks
  itself with `AccessChecks<IBillingRequest>.RequireAsync`, [as described above](#asking-the-checks-yourself).
  Neither the build nor the start-up check can detect such a transport. This includes a dispatcher that calls
  `Handle` on a handler of a type parameter without a constraint to a marked interface, because the build cannot tell
  which requests pass through it.

The diagram shows the three paths. Purple: the access behavior, which asks the checks. Red: the two ways around it
that the toolkit reports.

```mermaid
flowchart TB
    Sent["<b>Sent</b><br/><small>sender.Send(request)</small>"] --> Behavior["<b>The access behavior</b><br/><small>asks the checks</small>"] --> Handler["<b>The handler</b>"]
    Direct["<b>Called directly</b><br/><small>handler.Handle(request)</small>"] -- "DDD00061, a warning<br/>at build" --> Handler
    Missing["<b>Handler registered,<br/>behavior not</b>"] -- "access.behaviors-registered<br/>in RunStartupChecks()" --> Stopped["<b>The host does not start</b>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class Behavior strong
    class Direct,Missing,Stopped bad
```

<details>
<summary>Show the code: the message of the start-up check, and a call the build reports</summary>

```csharp
// A module that registers its check and forgot the behavior
services.AddAccessCheck<IBillingRequest, BillingAccessCheck>();
// services.AddBillingAccessBehavior();

builder.Services.RunStartupChecks();
```

```text
System.InvalidOperationException: BillingAccessBehavior<TMessage, TResponse>, the pipeline behavior the toolkit
wrote to ask the access checks of IBillingRequest, is not in the pipeline: every command and query that implements
IBillingRequest reaches its handler with nothing asking what it requires, held only by what the database checks.
Add services.AddBillingAccessBehavior() where the module registers its checks.
```

A host that registers the behaviors closed over their messages, and leaves one out, gets a message that names the
open registration. Calling the generated registration as well would put the other behavior in the pipeline twice:

```text
System.InvalidOperationException: BillingAccessStreamBehavior<TMessage, TResponse>, the behavior the toolkit wrote
to ask the access checks of IBillingRequest of a query answered with a stream, is not in the pipeline of streams:
every such query that implements IBillingRequest is streamed with nothing asking what it requires. The host
registers its behaviors closed over their messages: add
services.AddStreamPipelineBehavior(typeof(BillingAccessStreamBehavior<,>)), which puts it in front of every message
of the pipeline.
```

```csharp
// A command of IBillingRequest, marked [AccessRequests] as above, and its handler
public sealed record CloseOverdueInvoice(InvoiceId Invoice) : ICommand, IBillingRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => new BillingAccess.OnInvoice("billing.close", Invoice);
}

public sealed class CloseOverdueInvoiceHandler(IInvoiceStore store) : ICommandHandler<CloseOverdueInvoice>
{
    public async ValueTask<Unit> Handle(CloseOverdueInvoice command, CancellationToken cancellationToken)
    {
        await store.CloseAsync(command.Invoice, cancellationToken);
        return Unit.Value;
    }
}

public sealed class InvoiceReminders(CloseOverdueInvoiceHandler handler, ISender sender)
{
    public async Task CloseOverdueAsync(InvoiceId invoice, CancellationToken cancellationToken)
    {
        await handler.Handle(new CloseOverdueInvoice(invoice), cancellationToken);   // DDD00061: past the behavior
        await sender.Send(new CloseOverdueInvoice(invoice), cancellationToken);      // through it, as the fix writes it
    }
}
```

The generator records which behaviors it wrote for an interface, in an attribute of the assembly that declares the
interface. The start-up check reads this attribute:

```csharp title="BillingAccessBehavior.g.cs, its first line"
[assembly: AccessBehavior(typeof(IBillingRequest), typeof(BillingAccessBehavior<,>),
    StreamBehavior = typeof(BillingAccessStreamBehavior<,>), Registration = "services.AddBillingAccessBehavior()")]
```

</details>

## Testing the requirements

Some mistakes no check can detect. Write a test of your own for them, over the requests of every module:

- **Every command and query declares a requirement.** A request that implements no interface derived from
  `IRequireAccess` is never checked. List the request types of a module by reflection, and assert that each
  implements the module's interface.
- **Every requirement has a check.** `AccessChecks<TRequests>.Decides(requirement)` returns whether a request with that
  requirement can pass at all, without reading anything. For a combination it tests every case. For the caller's own
  it tests whether something returns the caller's own value of the type. Call it for every requirement the module's
  requests declare. A case added without its check then fails the test, instead of a request.
- **A requirement that never refuses for a missing permission belongs on a query.**
  `[SeenWith<TResourceId>(permission)]` lets every signed-in caller through, even one who holds nothing. It refuses a
  caller who did not sign in, who could not reach anything with any rule. It states what the query's own statement
  filters by, and that filter is the real check. On a message of the mediator that is not a query, such as a command or a
  plain `IRequest`, the build reports [DDD00082](diagnostics.md#ddd00082). The build cannot catch three cases: a
  requirement of your own that works the same way, the same requirement returned from `RequiredAccess`, and a request
  of another dispatcher, which the build cannot identify as a query. Test these yourself, as the Tenancy sample's
  `AccessDeclarationTests.Only_a_query_declares_what_it_shows` does.
- **Every request that anyone may send is intended.** List the requests that declare
  `AccessRequirement.AllowAnonymous()`, with the attribute or with the property, and compare them with a list in the
  test. A new one then shows up in review as a decision. The Tenancy sample's list is empty, because every route of
  the sample requires a token.
- **The property is only for what attributes cannot express.** Assert that every request that implements
  `RequiredAccess` itself uses one of these: a case of your module's own, a requirement computed from the request's
  values, or a combination that stacked attributes and markers cannot express (one case or another). The Tenancy
  sample's `AccessDeclarationTests` does this, so a requirement that could be an attribute is written as one. The
  sample's test also checks for three combinations that attributes express:
  - `All` of a sign-in and a permission is the stack `[SignedIn] [RequiresPermission(permission)]`.
  - `All` of two permissions at two places is a marker on each place.
  - `Any` of the caller's own and a permission is `[OrOwn]`.

A requirement is a record, so the same test can compare each request's requirement with the expected one: a table of
request types, and the requirement each should return. In a module with a [default](#a-modules-default), this table
finds a command that forgot its permission, which the build does not report. The command gets the default, and the
table expects the permission. The Tenancy sample's `AccessDeclarationTests` checks its Projects module, whose default
is `[InTenant]`, against such a table.
