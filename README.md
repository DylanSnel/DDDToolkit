# DDDToolkit

Source generators that remove the repetitive parts of domain driven design in .NET. You declare the
intent with an attribute; the generator writes the base type, the equality members, the identifier
plumbing, the persistence mapping and the API conversions.

**Documentation:** [dylanstechstack.github.io/DDDToolkit](https://dylanstechstack.github.io/DDDToolkit/), the
[`docs/`](docs) folder as a site.

```csharp
[AggregateRoot<Guid>("ORD")]
public partial class Order
{
    public Order(OrderId id, CustomerId customer) : base(id)
    {
        Customer = customer;
        RaiseDomainEvent(new OrderPlaced(id, customer));
    }

    public CustomerId Customer { get; private set; }

    public partial IReadOnlyList<OrderLine> Lines { get; }

    public void AddLine(OrderLine line) => _lines.Add(line);
}
```

That is the whole declaration. `OrderId` did not have to be written at all: naming the raw value
generates it as an allocation-free identifier with parsing, comparison and JSON support. `Order` gets
its base class, an optimistic concurrency version, a domain event list only it can write to, and a
`_lines` backing field that Entity Framework maps directly while the outside world sees a read-only
list.

Declare the identifier yourself when other aggregates, DTOs or API contracts refer to it, which gives
it a file of its own to navigate to:

```csharp
[EntityId<Guid>("ORD")]
public readonly partial record struct OrderId;

[AggregateRoot<OrderId>]
public partial class Order { }
```

## Documentation

| Page | What it covers |
|---|---|
| [Getting started](docs/getting-started.md) | One module built step by step: an id, a value object, an aggregate, a test, a database, a second module |
| [What the generator writes](docs/generated-code.md) | The generated code for one small aggregate, file by file, and why it is generated |
| [Identifiers](docs/identifiers.md) | `[EntityId<T>]`, struct versus record ids, parsing, prefixes |
| [Value objects](docs/value-objects.md) | `[ValueObject]`, `[SingleValueObject<T>]`, validation and the always-valid twin |
| [Validation rules](docs/validation-rules.md) | Rules in a nested `Validator`, written as `if` statements by the generator, with standard codes and your own errors |
| [Entities and aggregates](docs/entities-and-aggregates.md) | `[Entity<T>]`, `[AggregateRoot<T>]`, child entities, read-only collections, referencing by id |
| [Invariants](docs/invariants.md) | Named `IInvariant<T>` rules and the `CheckInvariants()` seam, the two stages, and the save that runs them |
| [Domain events](docs/domain-events.md) | Declaring, raising and draining events, and their stable names |
| [Results](docs/results.md) | `Result<T>` and the error records, how the mediator and GraphQL read them, and the log line of a failure |
| [Secrets in logs](docs/secrets.md) | `[Secret]`, the generated `PrintMembers` of a record, and `[LogProperties]` of Microsoft.Extensions.Logging |
| [Designing aggregates](docs/aggregate-design.md) | The four rules of aggregate design, and how the toolkit holds each one |
| [Testing](docs/testing.md) | The aggregate testing kit: acting on an aggregate and asserting on what it raised |
| [Failure handling](docs/value-objects.md#failure-handling) | Validating without exceptions, and when to throw anyway |
| [Entity Framework](docs/entity-framework.md) | Wiring, the generated converters, mapping, concurrency and migrations |
| [Composite keys](docs/composite-keys.md) | `[KeyPart]`: keying a table on more than the id, and carrying that into every owned table |
| [Delivering domain events](docs/event-delivery.md) | In-process dispatch or the outbox, how to choose, and sending requests through the toolkit's mediator |
| [Row level security](docs/row-level-security.md) | Running a context's queries as the caller, and row access rules written in C# as Postgres policies |
| [Supabase](docs/supabase.md) | Exporting each module's migrations for `supabase db push`, as part of the build |
| [Supabase Storage](docs/supabase-storage.md) | Signed upload and read URLs for private buckets of Supabase Storage, and the PNG header check |
| [BFF sessions in Entity Framework](docs/bff-session-store.md) | The sessions of the BFF in a Postgres table: the mapping, the encrypted tokens, the refresh under a row lock and the RLS policy |
| [Start-up checks](docs/startup-checks.md) | What the registrations check before the host serves anything, run with one call, in a fixed order, and turned off by name |
| [Modules](docs/modules.md) | `DDD_Module`, `[assembly: Module]` and the boundary the analyzer checks |
| [Module contracts](docs/module-contracts.md) | What a module publishes, why, and where to keep it |
| [Access requirements](docs/access-requirements.md) | What a command or a query requires of its caller, the checks that hold it to that before the handler, and the behavior written for the toolkit's mediator |
| [How a request is checked](docs/how-a-request-is-checked.md) | One request followed from the attribute on it to the rows it touches: the generated requirement, the module's checks, the statement the access check sends, the caller on the connection and the policies, with a walk-through to click through |
| [Rate limits](docs/rate-limits.md) | A catalogue of named limits, `[RateLimited]` on a command or a query, one limit for every HTTP request, trusted networks and numbers from configuration |
| [Traces and metrics](docs/telemetry.md) | The activity and `dts.request.duration` of each request in the mediator, the delivery of an outbox message in the trace of its request, the names in `DtsTelemetry`, object storage, and `AddDtsOpenTelemetry` of DTS Pro with the route template in `url.path`, Npgsql, HotChocolate and Communication |
| [Integration events](docs/integration-events.md) | Contracts between modules, the outbox and the inbox, versioning |
| [Transports](docs/transports.md) | Carrying integration events out of the process: pgmq, Wolverine, MassTransit, or a sink of your own |
| [Tenancy](docs/tenancy/overview.md) | The first supporting domain: what it is for, what it does and does not do, and how its pieces connect |
| [Tenancy: the tutorial](docs/tenancy/tutorial.md) | Tenancy built into an application step by step: why each step, the whole files, and what they do |
| [Tenancy: your module](docs/tenancy/your-module.md) | The module that holds Tenancy: its packages, the model, your own classes and ids, the context and the registration, and calling its services |
| [Tenancy: roles and permissions](docs/tenancy/roles-and-permissions.md) | The permission catalogue, the starter roles a new tenant gets and how they follow your changes, who may give a role, and containment |
| [Tenancy: licences for outside seats](docs/tenancy/seat-licences.md) | Free and paid seats for people from outside the organization, the class of action of a permission, and the change of a licence |
| [Tenancy: who may do what](docs/tenancy/who-may-do-what.md) | Who acts and Tenancy's queries about the caller, what a request requires of its caller, and what a module reads of Tenancy |
| [Tenancy: keeping tenants apart](docs/tenancy/keeping-tenants-apart.md) | The query filter and the save check that keep every read and save in the caller's tenant, and system work |
| [Tenancy: names and languages](docs/tenancy/names-and-languages.md) | Turning the ids a module answers into names, how a seat is shown, and refusals and role names in the reader's language |
| [Tenancy: invitations](docs/tenancy/invitations.md) | Inviting a person without an account yet into a tenant, with a unit and a role waiting |
| [Tenancy: tenant domains](docs/tenancy/domains.md) | A mail domain that a tenant verifies with a DNS TXT record, SSO for that domain, and the login policy for an address |
| [Tenancy: joining through a verified domain](docs/tenancy/joining.md) | Asking for a seat through a verified domain without an invitation, the join policies `Closed`, `OnApproval` and `Open`, and approving or declining a request |
| [Tenancy: operators and history](docs/tenancy/operators-and-history.md) | The application's operators across tenants, who wrote and changed each row, and the access history |
| [Tenancy on Postgres](docs/tenancy/postgres.md) | Tenancy's rules as row level security policies and functions in Postgres, how to set them up, and what they stop |
| [Tenancy: DataLoaders](docs/tenancy/dataloaders.md) | The GreenDonut DataLoaders of DTS Pro over Tenancy's services, what each key gets, and where the generator writes the classes |
| [Tenancy: the sample](docs/tenancy/the-sample.md) | The Tenancy sample: what is in it, the people and units of its seed, and its parts |
| [Tenancy sample: who may do what](docs/tenancy/sample/who-may-do-what.md) | The sample's modules in layers, a request from route to save, what each request declares, roles and crews, paging, operators and invitations |
| [Tenancy sample: GraphQL](docs/tenancy/sample/graphql.md) | One schema over the sample's three modules, what a query costs, the rules each module's schema keeps, and the administration's gateway |
| [Tenancy sample: try it](docs/tenancy/sample/try-it.md) | Running the sample, its UI, one call followed to its refusal, and the presets that each break one rule |
| [Tenancy sample: design choices](docs/tenancy/sample/design-choices.md) | Every Tenancy design choice with its code, something to try in the sample, and the test that holds it |
| [Tenancy: design and limits](docs/tenancy/design.md) | Why Tenancy is shaped the way it is, what it does not do, and upgrading from key to permission |
| [Tenancy API: aggregates and entities](docs/tenancy/reference/aggregates.md) | Generated from the code: the templates of tenant, organization, unit, seat, role, invitation, tenant domain and join request, with their value objects, invariants and events |
| [Tenancy API: services](docs/tenancy/reference/services.md) | Generated from the code: `TenantService`, `OrganizationService`, `SeatService`, `RoleService`, `InvitationService`, `TenantDomainService` and `JoinService`, the repositories a storage package implements, and the registration a host calls |
| [Tenancy API: catalogue and starter roles](docs/tenancy/reference/catalogue.md) | Generated from the code: permissions, the catalogue, starter roles and their sync |
| [Tenancy API: access manager and users](docs/tenancy/reference/access.md) | Generated from the code: `TenancyAccessManager`, the Tenancy user, actors, tenant selection and the requirement attributes, `[Operator]` among them |
| [Tenancy API: queries and row access](docs/tenancy/reference/queries.md) | Generated from the code: `db.Tenancy()` and its queries, the read model, the projection and the row access rules |
| [Tenancy API: refusals](docs/tenancy/reference/refusals.md) | Generated from the code: every refusal code and what it means |
| [Tenancy API: Entity Framework](docs/tenancy/reference/entity-framework.md) | Generated from the code: the public API of the Entity Framework package, with `[OfTenant]` and the mapping of a context |
| [Tenancy API: Postgres](docs/tenancy/reference/postgres.md) | Generated from the code: the public API of the Postgres package |
| [Membership](docs/membership/overview.md) | The second supporting domain: access to one thing through the people on it, what it does and does not do, how its pieces connect, and what the application decides |
| [Membership: the tutorial](docs/membership/tutorial.md) | Membership built into the Harbor application step by step: a board with its members, owner and roles, its database rules, and reach from above |
| [Membership: people from outside the organization](docs/membership/people-from-outside.md) | The Harbor application continued: kinds of seat, inviting a guest, a permission open to guests, role sets, and a guest on one board |
| [Membership: resources and members](docs/membership/resources-and-members.md) | The packages, a whole resource with members and no Tenancy, the member list written for you, names, what the member list keeps, and several kinds of resource |
| [Membership: permissions and roles](docs/membership/permissions-and-roles.md) | The settings of a permission, who holds one, who may give a role, and roles a customer makes: starter roles, changing a role, whose a role is |
| [Membership: from the check to the save](docs/membership/checks-and-saves.md) | Requirements that combine, what holds a change from the check to the save, `MembershipAccessManager` and the queries inside your own statements, system work, and the expert hold |
| [Membership on Postgres](docs/membership/postgres.md) | The functions your row access rules ask, who may ask them, the start-up check, and the lock on the member rows and the owner |
| [Membership: beside an organization](docs/membership/beside-an-organization.md) | Who a member is, where the roles come from and reach from above, with Tenancy or an organization of your own |
| [Membership: design and limits](docs/membership/design.md) | Why each piece of a resource with members is yours to write, and what the package does not do |
| [Membership API: resource and members](docs/membership/reference/resource-and-members.md) | Generated from the code: the member template and its member list, periods and roles held, what the resource's class says, and the custom role template |
| [Membership API: rules and permissions](docs/membership/reference/rules.md) | Generated from the code: `MembershipRules`, where the roles come from, the permissions on a resource and their settings, reach from above, and who a member is |
| [Membership API: services and access](docs/membership/reference/services.md) | Generated from the code: the member service, the role service, who may be a member, `MembershipAccessManager`, the requirements and the resource access contracts |
| [Membership API: refusals](docs/membership/reference/refusals.md) | Generated from the code: every refusal code, the codes of one resource, and their texts |
| [Clients](docs/clients/overview.md) | A supporting domain for the clients of an application: its scope, its packages, how the classes connect and how other modules use a client |
| [Clients: declaring and changing clients](docs/clients/using-clients.md) | The templates, the tables, the registration, `IClientService`, organizations above and below, the DataLoaders, the events and the errors |
| [Operators](docs/operators/overview.md) | A supporting domain for the people who run an application: its scope, its packages, the steps of the access check and how `[RequiresOperatorPermission]` differs from `[Operator]` |
| [Operators: declaring and changing operators](docs/operators/using-operators.md) | The templates, the roles, the registration, `IOperatorService`, the first operator, the row access rules, the events and the errors |
| [Support access](docs/support-access/overview.md) | An optional part of Tenancy for operators who read what one seat reads, with the consent of that seat: its scope, its packages and the steps of the access check |
| [Support access: asking for access and giving consent](docs/support-access/using-support-access.md) | The templates, the registration, the requests, `ISupportAccessService`, the row access rules, the events and the errors |
| [Erasure](docs/erasure/overview.md) | A supporting domain for a request to erase the personal data of a person: its scope, its packages, the classes and the integration events between the modules |
| [Erasure: requesting and carrying out an erasure](docs/erasure/using-erasure.md) | The templates, the modules of a scope, the handler of a module, the receipt, `IErasureService`, the row level security, the events and the refusals |
| [Audit](docs/audit/overview.md) | A supporting domain for the history of records. One table has the actor, the changed values and the time of each change, for every module |
| [Audit: recording changes](docs/audit/recording.md) | `[Audited]` and `[AuditScope]`, `AddAudit`, the kinds of values, hidden values and actions without a change |
| [Audit: storing and reading entries](docs/audit/storing-and-reading.md) | The table and its retention, the row access rules, `IAuditReader`, the DataLoader and Audit with Tenancy |
| [Worklist](docs/worklist/overview.md) | A supporting domain for one list with the open work of a person, with one row per person for the work of every module |
| [Worklist: publishing work](docs/worklist/publishing-work.md) | `WorkAssignment` for a person or a role, the mapping class with `WorkItemChangedV1`, and the deadline |
| [Worklist: storing and reading the list](docs/worklist/storing-and-reading.md) | The registration, the tables, the row access rules, `IWorklistReader` and the DataLoader |
| [Storage](docs/storage/overview.md) | A supporting domain for files: stored files with kinds, uploads through signed URLs, slots, usage per category and kind, and the sweep |
| [Jobs](docs/jobs/overview.md) | A supporting domain for background work: a job in the transaction of the change, claims, progress, attempts and one waiting job per key |
| [Declare, add and run jobs](docs/jobs/using-jobs.md) | The job class and its kinds, the registration, `JobQueue.EnqueueAsync`, a handler, the options and the states of a job |
| [Jobs with Tenancy](docs/jobs/tenancy.md) | `IJobScope<TJob>` for a worker that runs each job in its tenant, and the row access rules of the table `Jobs` on Supabase |
| [Realtime](docs/realtime/overview.md) | A supporting domain for live screens: a change per save of a `[Realtime]` aggregate, the subscription `nodeChanges` and the catch-up field `changes` |
| [Live objects and their changes](docs/realtime/using-realtime.md) | `[Realtime]`, the table `Changes`, `AddRealtime<TContext>()`, the source schema `realtime`, the queries of a client and the RLS of the table |
| [Document conversion](docs/document-conversion/overview.md) | `IDocumentConverter` for a Word document to a PDF, with Gotenberg as the provider |
| [Features](docs/features/overview.md) | A supporting domain for the parts of an application that a tenant can have or miss: its scope, its packages and how the classes connect |
| [Features: declaring and changing](docs/features/using-features.md) | The catalogue, the classes, the registration, `[RequiresFeature]`, `FeatureService` and features per resource |
| [Features: copy of the facts per module](docs/features/copies.md) | The events, the table `FeatureCopies` and the handlers of a module |
| [Features: when a feature is active](docs/features/rules.md) | The order of the rules, the override, the grant, the switch and the lock |
| [Branding](docs/branding/overview.md) | A supporting domain for the house style of a tenant: its scope, its packages and how the classes connect |
| [Theme colours of an owner](docs/branding/colours.md) | The class of the application, `IBrandingService`, the event and the errors |
| [Mail colours and logo slots](docs/branding/mail-colours-and-logos.md) | `MailPalette` for the colours of a mail, and `BrandImageSlots` for the logo that replaces a missing logo |
| [Extensibility](docs/extensibility/overview.md) | A supporting domain for customizable fields per tenant: its scope, its packages and how the pieces connect |
| [Declaring and changing fields](docs/extensibility/using-fields.md) | The classes, the tables, `IFieldService`, the filters, the GraphQL types and the errors |
| [Membership API: Entity Framework](docs/membership/reference/entity-framework.md) | Generated from the code: the public API of the Entity Framework package |
| [Membership API: Postgres](docs/membership/reference/postgres.md) | Generated from the code: the public API of the Postgres package |
| [Communication](docs/communication/overview.md) | A supporting domain for the messages an application sends: `MailService`, your own `IMailTransport`, secret mails, and the start-up checks |
| [Notifications](docs/communication/notifications.md) | Notifications in the application, deliveries with retries, preferences, daily, weekly and Own week overview mails, unsubscribe links and push |
| [Push messages to phones](docs/communication/phone-push.md) | `AddExpoPush`: push messages through Expo, the token of a phone, the content of a message, retries and receipts |
| [Outbound check](docs/outbound/overview.md) | The check for every message that leaves the product: the environments `Production`, `Sandbox` and development, open channels, your own allowlist and a virtual inbox |
| [What the packages guarantee](docs/package-guarantees.md) | Each rule of Tenancy and Membership about kinds of seat, role sets and places, with the test class that proves it |
| [Design principles](docs/design-principles.md) | The rules the toolkit's packages follow, each with its reason: what the application writes, how a package plugs in, the domain, access and names |
| [Writing your own supporting domain](docs/writing-a-supporting-domain.md) | Shipping a domain as a package that applications extend with their own ids and classes, without losing its rules |
| [GraphQL](docs/graphql.md) | `AddDDDToolkitTypes()`, the generated scalar bindings, errors with codes, Relay node ids, one schema over the modules |
| [Backend for frontend (BFF)](docs/bff.md) | A web app that holds no token: the API signs in at Supabase Auth, keeps the tokens and gives the browser one cookie, with the CSRF and Origin checks |
| [FluentValidation](docs/fluent-validation.md) | A value object's rules as a FluentValidation validator, and value objects inside a request validator |
| [Localization](docs/localization.md) | Validation errors and invariant violations in the reader's language, looked up by code |
| [Performance](docs/performance.md) | The benchmarks behind the struct-versus-record advice, including where they disagree with it |
| [Diagnostics](docs/diagnostics.md) | Every DDD000xx diagnostic and how to fix it |
| [Migrating to 3.0](docs/migrating-to-3.md) | Every 2.x break, with the before and the after |

## With an AI coding agent

An agent that has never seen the toolkit writes the base class the generator already writes, a
settable collection, a sealed value object. Three things teach it otherwise.

**A skill.** [`skills/dddtoolkit`](skills/dddtoolkit) holds the declarations, the rules the generators
enforce, the wiring for Entity Framework and modules, and the fix for every DDD diagnostic. It is an
[Agent Skill](https://agentskills.io), the format Claude Code, Codex, Cursor and GitHub Copilot read.
This repository is also a Claude Code plugin marketplace, so in Claude Code:

```text
/plugin marketplace add DylansTechStack/DDDToolkit
/plugin install dddtoolkit@dddtoolkit
```

For another agent, `npx skills add DylansTechStack/DDDToolkit` installs it, or copy the folder into the
agent's skills directory.

**The docs as text.** The site serves [`llms.txt`](https://dylanstechstack.github.io/DDDToolkit/llms.txt), an
index of the pages with what each covers, and
[`llms-full.txt`](https://dylanstechstack.github.io/DDDToolkit/llms-full.txt), all of them in one file. Every
page is also plain Markdown at its own address with `.md` added, such as
[`docs/invariants.md`](https://dylanstechstack.github.io/DDDToolkit/docs/invariants.md).

**The diagnostics.** Every DDD diagnostic carries a link to its entry in [Diagnostics](docs/diagnostics.md),
so an IDE opens it from the error list and an agent that reads the build output can follow it.

## Packages

Reference `DylansTechStack.DDD` and add the integrations you actually use. Each integration package brings its
own generator, so referencing it is all the configuration there is.

**Package ids and namespaces.** The packages are published as `DylansTechStack.DDD.*`, and their namespaces and
assemblies are `DTS.DDD.*`. The package `DylansTechStack.DDD.EntityFramework` holds the namespace
`DTS.DDD.EntityFramework`, so an application writes `using DTS.DDD;`. The table names each package by its id.

**0.x.** The packages start at 0.1.0 under these ids, where `Temp.DDDToolkit` 3.2.0-preview.15 stopped. Keep every
`DylansTechStack.DDD.*` package at the same version. A package of one version next to another version fails restore with
NU1605, a package downgrade, or fails at run time with a `MissingMethodException`.

| Package | Use it for |
|---|---|
| `DylansTechStack.DDD` | Base types, the core generators, and the toolkit's mediator, which hands domain events to their handlers and each request to its one handler. Start here. |
| `DylansTechStack.DDD.Abstractions` | The attributes and marker interfaces alone, for projects that must not reference the runtime. With `DylansTechStack.DDD.Analyzers` beside it the generators run there too, which is what a [contracts project](docs/modules.md#the-module-name-in-generated-code) wants. |
| `DylansTechStack.DDD.EntityFramework` | Value converters, model conventions, domain event dispatch, invariant checks, optimistic concurrency, the outbox and the inbox. |
| `DylansTechStack.DDD.Messaging.Postgres` | A [pgmq](https://github.com/pgmq/pgmq) sink, so the outbox enqueues inside the same Postgres transaction that writes the aggregate, and a consumer that reads a queue into the modules' inboxes. |
| `DylansTechStack.DDD.Messaging.Wolverine` | [Wolverine](https://wolverinefx.net/) as the transport between one process's outbox and another's inbox. |
| `DylansTechStack.DDD.Messaging.MassTransit` | [MassTransit](https://masstransit.io/) 8 as that transport, for those already on it. |
| `DylansTechStack.DDD.EntityFramework.Postgres` | Row level security on any Postgres: each connection a context opens runs as the current user (`ICurrentUser`), as PostgREST's do, and `[RowAccess]` rules written in C# become the policies. |
| `DylansTechStack.DDD.EntityFramework.Supabase` | Your Entity Framework migrations and row access rules written as Supabase migration files by the build, so `supabase db push` and branching apply them, and a CI build that fails when one is missing. |
| `DylansTechStack.DDD.Auth.Supabase` | Supabase Auth's access tokens validated in any host, against the keys the project publishes or its JWT secret, and turned into the current user row level security runs your queries as. No Entity Framework needed. For server code, a client for Auth's admin API: invite an address, make a user under an id of your own, and find or delete one by id. |
| `DylansTechStack.DDD.Auth.Supabase.AspNetCore` | The same in ASP.NET Core: a JWT bearer scheme for Supabase Auth, and each request's user as the current user. `AddSupabaseBff` and `MapSupabaseBff` put Supabase Auth behind the [BFF](docs/bff.md). |
| `DylansTechStack.DDD.AspNetCore.Bff` | The API as [backend for frontend (BFF)](docs/bff.md) of a web app: the API keeps the tokens and the browser gets one `HttpOnly` cookie. The CSRF and Origin checks, the refresh, and an identity provider behind `IBffTokenProvider`. |
| `DylansTechStack.DDD.AspNetCore.Bff.EntityFramework` | The sessions of the BFF in a Postgres table, with a refresh under a row lock ([BFF sessions](docs/bff-session-store.md)). |
| `DylansTechStack.DDD.Auth.Supabase.AzureFunctions` | The same in Azure Functions on the isolated worker: a worker middleware that makes each HTTP invocation's user the current user. |
| `DylansTechStack.DDD.FluentValidation` | A generated validator per value object. |
| `DylansTechStack.DDD.Localization` | Validation errors and invariant violations phrased in the reader's language, through `IStringLocalizer`. |
| `DylansTechStack.DDD.HotChocolate` | GraphQL scalar bindings and converters for typed identifiers, failures as coded errors and as typed errors in mutation payloads, plus a subscription sink. Needs HotChocolate 16.6.9 or later. |
| `DylansTechStack.DDD.HotChocolate.Fusion.InMemory` | One GraphQL schema over a modular monolith: each module a source schema, composed by a Fusion gateway in the process. Needs HotChocolate Fusion 16.6.9 or later. |
| `DylansTechStack.DDD.NewtonSoft.Json` | Newtonsoft converters and a contract resolver that honours `[Internal]`. |
| `DylansTechStack.DDD.Testing` | The aggregate testing kit. A test-only reference; it brings no test framework of its own. |

```bash
dotnet add package DylansTechStack.DDD --prerelease
```

There are five more packages you never reference directly: `DylansTechStack.DDD.Analyzers` and the
`.EntityFramework`, `.EntityFramework.Supabase`, `.FluentValidation` and `.HotChocolate` analyzer
packages beside it. Each one
carries the generators for its integration and arrives as a dependency of the package above, so
adding `DylansTechStack.DDD.HotChocolate` is all it takes to get the GraphQL generator.

### DTS Pro

Tenancy and Membership, the supporting domains, are part of DTS Pro. They are developed in a private repository and are
not published on nuget.org. Their docs are on this site.

| Package | Use it for |
|---|---|
| `DylansTechStack.Pro.Tenancy` | [Tenancy](docs/tenancy/overview.md), a supporting domain: tenants, their organization tree, seats and roles over a permission catalogue, a service per aggregate, and the access manager. No database in it. |
| `DylansTechStack.Pro.Tenancy.Abstractions` | Tenancy's markers for domain classes, `[OfTenant]` on the property that says which tenant a row belongs to, for a module's domain project that sees only Tenancy's ids. Tenancy's package references it. |
| `DylansTechStack.Pro.Tenancy.EntityFramework` | Tenancy in a context of your own, with its queries as Entity Framework queries (`db.Tenancy()`), on every provider, and the convention that maps `[OfTenant]`. |
| `DylansTechStack.Pro.Tenancy.Postgres` | Tenancy's queries as SQL functions, its row level security policies, and the start-up checks. |
| `DylansTechStack.Pro.Membership` | [Membership](docs/membership/overview.md), a supporting domain: access to a resource through its members, the roles they hold for a period, and roles a customer makes. No database in it. Its generator writes the member list on your aggregate. |
| `DylansTechStack.Pro.Membership.Abstractions` | Membership's markers for domain classes, `[At]` on the property that says where a resource hangs. Membership's package references it. |
| `DylansTechStack.Pro.Membership.EntityFramework` | A resource's members in a context of your own, mapped by convention, a registration named after each resource, and queries inside your own statements (`db.Boards.WhereIHold(permission)`). Its generator joins a resource to Tenancy where an application has both. |
| `DylansTechStack.Pro.Membership.Tenancy` | Connects a resource's members to the roles of Tenancy: a starter role that makes a member an owner, and which roles a member can hold. |
| `DylansTechStack.Pro.Membership.Postgres` | A resource's access queries as SQL functions for your row access rules, and a start-up check. |
| `DylansTechStack.Pro.Clients` | [Clients](docs/clients/overview.md), a supporting domain: organizations and persons with contacts, locations and a log of notes. The package contains no database code. |
| `DylansTechStack.Pro.Clients.Abstractions` | The value objects of Clients, such as `ClientName` and `PostalAddress`, for a contracts project. |
| `DylansTechStack.Pro.Clients.EntityFramework` | The tables of Clients in a context of your own, the repositories and the registration of the services. |
| `DylansTechStack.Pro.Clients.DataLoaders` | GreenDonut DataLoaders for clients, contacts, locations, notes and the clients above and below a client. |
| `DylansTechStack.Pro.Clients.Kvk` | A search for companies in the Dutch trade register, through the Zoeken API of the Dutch chamber of commerce (KVK). |
| `DylansTechStack.Pro.Clients.Tenancy` | The tenant on every new client and note. |
| `DylansTechStack.Pro.Operators` | [Operators](docs/operators/overview.md), a supporting domain for the people who run the application. The roles are in code or in a table. The package contains no database code. |
| `DylansTechStack.Pro.Operators.Abstractions` | The value objects of Operators, such as `OperatorAddress` and `OperatorRoleKey`, for a contracts project. |
| `DylansTechStack.Pro.Operators.EntityFramework` | The tables `Operators`, `OperatorRoleGrants` and `OperatorRoles`, the repositories and the registration of the services. |
| `DylansTechStack.Pro.Operators.Postgres` | The access function `holds_operator_permission` for the row access rules of an application with stored roles. |
| `DylansTechStack.Pro.Operators.DataLoaders` | A GreenDonut DataLoader for operators by id. |
| `DylansTechStack.Pro.Tenancy.SupportAccess` | [Support access](docs/support-access/overview.md), an optional part of Tenancy. An operator reads what a seat reads, after that seat gave consent. The package contains no database code. |
| `DylansTechStack.Pro.Tenancy.SupportAccess.Abstractions` | The value objects of Support access, such as `SupportReason` and `SupportOperatorName`, for a contracts project. |
| `DylansTechStack.Pro.Tenancy.SupportAccess.EntityFramework` | The tables of Support access in the context with the tables of Tenancy, the repository and the registration of the service. |
| `DylansTechStack.Pro.Erasure` | [Erasure](docs/erasure/overview.md), a supporting domain for requests to erase the personal data of a person. A request has one step per module. The package contains no database code. |
| `DylansTechStack.Pro.Erasure.Abstractions` | The value objects of Erasure, such as `ErasureScope` and `ErasureModule`, for a contracts project. |
| `DylansTechStack.Pro.Erasure.EntityFramework` | The tables of the requests in a context of your own, the table of the receipts in each module that erases rows, and the registration of the service. |
| `DylansTechStack.Pro.Audit.Abstractions` | `[Audited]`, `[AuditScope]` and `AuditCategory`, for a domain project. |
| `DylansTechStack.Pro.Audit` | [Audit](docs/audit/overview.md), a supporting domain. The package has the entry, its values and the interfaces to record and read. It references no database. |
| `DylansTechStack.Pro.Audit.EntityFramework` | Records the changes of a context through its outbox, stores the entries of every module in one table and deletes expired entries. |
| `DylansTechStack.Pro.Audit.Tenancy` | The tenant on every entry, the reader for the current tenant and `KeepAccessEvents()`. |
| `DylansTechStack.Pro.Audit.DataLoaders` | A GreenDonut DataLoader for a page of the history of a record. |
| `DylansTechStack.Pro.Audit.HotChocolate` | `AddAuditEntryType()`, which gives the fields of the GraphQL type of an entry their types and descriptions. |
| `DylansTechStack.Pro.Worklist.Abstractions` | `WorkAssignment` and its errors, for a domain project. |
| `DylansTechStack.Pro.Worklist` | [Worklist](docs/worklist/overview.md), a supporting domain. The package has the row, the integration events `WorkItemChangedV1` and `WorkItemsChangedV1` and the interface to read the list. It references no database. |
| `DylansTechStack.Pro.Worklist.EntityFramework` | The tables `WorkItems` and `WorkItemVersions` in a context of your own, the handler that stores the rows and the reader. |
| `DylansTechStack.Pro.Worklist.Tenancy` | The tenant on every row and the reader for the current tenant. |
| `DylansTechStack.Pro.Worklist.DataLoaders` | A GreenDonut DataLoader for the list of a person. |
| `DylansTechStack.Pro.Storage` | [Storage](docs/storage/overview.md), a supporting domain: stored files with kinds, uploads through signed URLs, slots, usage and the sweep. No database in it. |
| `DylansTechStack.Pro.Storage.EntityFramework` | The table `StoredFiles` in a context of your own, its repository and the registration of the service and the sweep. |
| `DylansTechStack.Pro.Storage.Tenancy` | The tenant on every new stored file and first in its object path. |
| `DylansTechStack.Pro.Jobs` | [Jobs](docs/jobs/overview.md), a supporting domain: the queue, the runner, the handlers and the progress of background work. No database in it. |
| `DylansTechStack.Pro.Jobs.EntityFramework` | The table `Jobs` in a context of your own, its repository and the registration of the queue, the runner and the worker. |
| `DylansTechStack.Pro.Realtime` | [Realtime](docs/realtime/overview.md), a supporting domain: `[Realtime]`, the kinds and the cursor of a change, and the refusals. No database in it. |
| `DylansTechStack.Pro.Realtime.EntityFramework` | The table `Changes` in a context of your own, the recorder, the reader, the outbox observer and the RLS of the table. |
| `DylansTechStack.Pro.Realtime.HotChocolate` | The subscription `nodeChanges` and the field `changes` of the tenant, in a source schema of the Fusion gateway. |
| `DylansTechStack.Pro.Realtime.Tenancy` | The tenant of the caller from Tenancy, and the system work in that tenant that reads the table `Changes`. |
| `DylansTechStack.Pro.DocumentConversion` | [Document conversion](docs/document-conversion/overview.md): `IDocumentConverter` for a Word document to a PDF, through Gotenberg. |
| `DylansTechStack.Pro.Features` | [Features](docs/features/overview.md), a supporting domain: a catalogue of features, rollout rules, grants, switches and `[RequiresFeature]`. The package contains no database code. |
| `DylansTechStack.Pro.Features.EntityFramework` | The tables of Features in a context of your own, the store of `FeatureService`, and the table `FeatureCopies` for a module with a copy. |
| `DylansTechStack.Pro.Features.Tenancy` | The tenant on every new grant, switch and label assignment. |
| `DylansTechStack.Pro.Branding` | [Branding](docs/branding/overview.md), a supporting domain: the theme colours of a tenant or another owner, the event and the errors. The package contains no database code. |
| `DylansTechStack.Pro.Branding.Abstractions` | `HexColor`, `MailPalette` and `BrandImageSlots`, for a contracts project. The package `DylansTechStack.Pro.Branding` references this package. |
| `DylansTechStack.Pro.Branding.EntityFramework` | The table `Branding` in a context of your own, its repository and the registration of the service. |
| `DylansTechStack.Pro.Branding.DataLoaders` | A GreenDonut DataLoader that reads the branding of several owners in one query. |
| `DylansTechStack.Pro.Extensibility` | [Extensibility](docs/extensibility/overview.md), a supporting domain: `[Extensible]`, the fields of a tenant, the events and the errors. The package has no database code. |
| `DylansTechStack.Pro.Extensibility.EntityFramework` | The tables and the column `Fields` in the context of the application, and the filters and sort orders on the fields. |
| `DylansTechStack.Pro.Extensibility.Tenancy` | The current tenant on every new copy of the fields. |
| `DylansTechStack.Pro.Extensibility.DataLoaders` | A GreenDonut DataLoader that reads the fields per record kind in one query. |
| `DylansTechStack.Pro.Extensibility.HotChocolate` | The GraphQL types and inputs of customizable fields. |

Requires .NET 10 or .NET 11. Every runtime package has a `net10.0` build and a `net11.0` build. The `net11.0` build
depends on Entity Framework Core 11, ASP.NET Core 11 and Npgsql 11. The generators themselves target `netstandard2.0` and carry no runtime
dependencies, so they load in any recent SDK.

The core has a mediator of its own, for domain events and for requests. Every domain event is its `INotification`,
the events of the supporting packages included, and the generator registers each module's handlers. Commands and
queries carry the names of [Mediator](https://github.com/martinothamar/Mediator), so code written for Mediator changes
only its `using`. The core depends on no mediator library. In-process event delivery is still a delegate, so another
library works as well.
[Delivering domain events](docs/event-delivery.md#why-the-toolkit-has-its-own-mediator) says why the toolkit has its
own, and shows the delegate to write for another library.

## What the generators produce

| You write | You get |
|---|---|
| `[EntityId<T>]` on a `readonly partial record struct` | `Value`, a constructor, `Empty`/`IsEmpty`, `Parse`/`TryParse`, `IParsable<T>`, `IComparable<T>`, explicit conversions, a JSON converter, and for `Guid` a time-ordered `Create()`, which implements `ICreatableEntityId<T>`, and `CreateUnique`/`CreateSequential` |
| `[EntityId<T>]` on a `partial record` | A reference type identifier: `Value`, equality over it, `Parse`/`TryParse`, for `Guid` a time-ordered `Create()` (`ICreatableEntityId<T>`) and `CreateUnique`/`CreateSequential`, and a `Valid` twin. It has `null` rather than `Empty`, and no conversion operators |
| `[SingleValueObject<T>]` on a `partial record` | A wrapper with value equality, a `Valid` twin and validation |
| `[ValueObject]` on a `partial record`, positional or with `{ get; protected init; }` properties | Structural equality across the properties you did not exclude, a `With(...)` for changed copies, and a `Valid` twin |
| `[Entity<TId>]` / `[AggregateRoot<TId>]` on a `partial class` | The base type, a persistence constructor, a `CheckInvariants()` seam, `GetInvariantViolations()` and `EnsureInvariants()` over it, over any nested `IInvariant<T>` rules and over every child entity it holds, an `EnsureOwnInvariants()` / `GetOwnInvariantViolations()` pair that stops at this object, and an implementation for every get-only partial collection property |

Add `DTS.DDD.EntityFramework` and the same declarations also produce value converters, `[Owned]`
and `[ComplexType]` annotations, and a single `Add<Module>Converters` call for your `DbContext`. Add
`DTS.DDD.HotChocolate` and they produce GraphQL type bindings. You never write that code.

## Beyond the declarations

Three things the toolkit does that are not a generated member.

**[Invariants](docs/invariants.md).** State a rule in the generated `partial void CheckInvariants()`
seam, or as a nested `IInvariant<T>` when it deserves a name, a code and a test of its own. There are
two moments to ask. `GetInvariantViolations()` answers with a list and never throws, for the
application that wants to handle "not consistent yet"; `EnsureInvariants()` throws, and an interceptor
runs the same check before every `SaveChanges` that writes the entity, child entities included, so a
broken rule stops the save. Asking the aggregate root asks the whole aggregate, its children too, each
violation naming the entity that reported it, so a handler can act on an aggregate and ask what that
broke without a `DbContext` taking part. State nothing and the compiler erases the seam, so an
aggregate with no invariants pays nothing.

**[Integration events](docs/integration-events.md).** The outbox writes one row per event in the same
transaction as the aggregate. A sink delivers it afterwards: to another module in this process, to a
pgmq queue, to a GraphQL subscription, or to one you wrote. Versioning and upcasting keep last year's
payload readable, and an inbox keyed by message id and consumer makes the receiving side idempotent.

**[Modules](docs/modules.md).** Declare a project's module with `<DDD_Module>Ordering</DDD_Module>`, once for a
folder of projects in a `Directory.Build.props`, or with `[assembly: Module("Ordering")]`, and name what it
publishes with `[ModuleContract]`. An analyzer then reports where another module reaches past the
contract. It says nothing at all until both sides opt in.

## Status

Version 3.0 is a breaking release. Identifiers may be structs, domain events moved from `Entity` to
`AggregateRoot`, `IDomainEvent` carries an id and a timestamp, aggregates gained an invariant seam and
a concurrency version, and misapplied attributes now report a diagnostic instead of silently
generating nothing.

Coming from 2.0.22, read [Migrating to 3.0](docs/migrating-to-3.md): it lists every break with the
code you have and the code you need. The [changelog](CHANGELOG.md) has the rest.

## License

MIT. See [LICENSE](LICENSE).
