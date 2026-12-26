# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Releases before 3.0.0 have no changelog entry. Their history is in the
[commit log](https://github.com/DylansTechStack/DDDToolkit/commits/main) and the
[git tags](https://github.com/DylansTechStack/DDDToolkit/tags).

## [Unreleased]

### Added

- `[Unique]` on a property of an aggregate root or a child entity makes a unique index and names its refusal.
  `[Unique<BerthNumberTaken>(nameof(HarborId))]` replaces `HasIndex(...).IsUnique().RefusesAs(...)` in the context.
  `[Unique]` without an error refuses with `Duplicate<T>`. On a child entity the index starts with the foreign key to the
  owner. `NullsAreEqual` gives `NULLS NOT DISTINCT` on Postgres.
- `RefusesAs(error)` on an index takes the code, the message, the kind and the field from an error, such as
  `RefusesAs(new BerthNumberTaken())`.
- `Product.Sku` of the webshop sample is `[Unique]`. `POST /products` returns a 409 with the code
  `Catalog.Product.Duplicate` for a SKU that exists.
- `[DisplayName]` takes the name of a type parameter in braces. `[DisplayName("{TStoredFile}Upload")]` on
  `FileUpload<TStoredFile>` names `FileUpload<ProjectFile>` `ProjectFileUpload`. The name of the type argument is its own
  `[DisplayName]`, or the name of its class.
- The pages of Audit, Storage, Worklist and Tenancy and the agent skill describe `AddAuditEntryType()`, `AuditEntry.At` and the
  GraphQL names of `FileUpload`, `WorkItem`, `LoginPolicy` and `JoinableTenant` of DTS Pro.
- The Clients pages and the agent skill describe the types of a client and `MergeAsync`, which come out with DTS Pro 0.86.0.
- The Extensibility pages and the agent skill describe `FieldType.Address`, which comes out with DTS Pro 0.86.0.
- The page Copy per module of Features and the agent skill describe `AddFeatureCopy` with the two integration events.
  `AddFeatureCopy` registers the handlers that write the copy. The method comes out with DTS Pro 0.88.0.

### Fixed

- The refusal of a unique index has a `Field` when the error of the index names one. Before, an index could declare only
  a code, a message and a kind, so a form could not show the message next to its input.

## [0.86.0] - 2026-12-26

DTS Pro 0.86.0 comes out after this release.

### Added

- `IObjectStorage.WriteAsync(storageObject, content, contentType, overwrite, cancellationToken)` writes bytes that the server has,
  such as a PDF. `SupabaseStorage` sends the bytes in one `POST`. `TracedObjectStorage` starts the activity `storage write`.
- `IObjectStorage.ReadRangeAsync(storageObject, offset, length, cancellationToken)` reads a part of an object with a range request.
  `SupabaseStorage` throws `SupabaseStorageException` when Storage answers a range after the start with the complete object, and
  then reads no byte of the body. `TracedObjectStorage` starts the activity `storage read-range`.
- A class of the application that implements `IObjectStorage` needs the two new methods.
- The Storage page describes `StoreAsync`, and the Jobs pages describe `startAt` of `EnqueueAsync`, both of DTS Pro 0.86.0.

### Fixed

- `JsonSerializerOptions.AddDDDToolkitConverters()` leaves out the members with `[Internal]` of a value object, an entity and an id,
  as the Newtonsoft.Json package does. The JSON of a value object with two or more members had `isValidated`, which changed after the first
  read of `IsValid`. Equal value objects now give the same JSON.

## [0.85.0] - 2026-12-26

DTS Pro 0.85.0 comes out after this release.

### Added

- The generator writes `[assembly: UsesValidationCode(code, message)]` for each code that a value object adds in
  `Validate(ValidationErrorBuilder)`. The generator follows a method of the same project that `Validate` passes the
  builder to. `SchemaErrorCodes` lists these codes with the kind `INVALID`, so a package or an application needs no
  `IErrorCatalog` for the codes of its value objects.
- The generator writes `[assembly: TemplateUsesError(typeof(ClientService<,,,,,>), typeof(NotFound<>), "TContact")]` for a
  generic error that a generic class creates about its type parameter, and the same for `NotFound<RoleGrant<TSeatId, TRoleId>>`.
  `SchemaErrorCodes` lists the error for each class of the application that derives from the generic class.
- An application needs no `[assembly: UsesError(typeof(NotFound<Client>))]` for an error that a service of DTS Pro returns,
  when the package is built with this version. `SchemaErrorCodes.ToJson` writes the codes of the generic errors of these
  services, such as `Clients.Contact.NotFound`, into `error-codes.json`.

### Changed

- The page `storage/overview` and the agent skill show the generic interfaces of the DataLoaders of DTS Pro Storage, such as
  `IStoredFileBySlotDataLoader<InspectionFile, InspectionFileId>`. DTS Pro 0.85.0 writes no short names for these DataLoaders.
- The pages `clients/overview` and `clients/using-clients` and the agent skill describe Clients of DTS Pro without contact
  roles. The page `clients/using-clients` has the section "Properties of the application on a contact", with
  `ChangeContactAsync(client, contact, change, cancellationToken)` of `IClientService`.

## [0.84.0] - 2026-12-26

DTS Pro 0.84.0 comes out after this release.

### Fixed

- The GraphQL binding reads the argument of a field through the static `Create` of a single value object, when the
  `Create` takes the value and returns the value object. A `Create` that trims the value or changes its case now does
  so for a GraphQL argument. Before, the binding called the constructor, and `Validate` refused a value that `Create`
  accepts, such as a colour in upper case. The always-valid twin is read through the same `Create`.

### Added

- `ISingleValue<TSelf, TValue>.FromInput` builds the type from a value that a caller sent. The default calls
  `FromValue`. The generator implements `FromInput` with the `Create` of a single value object.
  `SingleValueChangeTypeProvider<T, TValue>` reads with `FromInput`. Entity Framework and `System.Text.Json` read
  through the constructor, as before.

## [0.83.0] - 2026-12-26

DTS Pro 0.83.0 comes out after this release.

### Added

- `ContributedFunction.KeepsPlan` writes a `sql` function of one `SELECT` inside a PL/pgSQL block, with
  `SET plan_cache_mode = force_generic_plan`. Postgres then plans the `SELECT` once per server connection. A `sql` function
  with a `SET` clause is planned again in every statement that calls it. The function returns the same rows as before at
  every call. The script refuses `KeepsPlan` on a function that is `Inlinable`, `VOLATILE`, in `plpgsql`, or not one `SELECT`.
- `PostgresRowAccess.SelectOf` returns the `SELECT` of a function as `pg_proc.prosrc` stores it, with or without the block.

### Changed

- The script writes the access functions of the rules, and the functions that call a function of another context, in the
  same way as a function with `KeepsPlan`. Export the access files again and apply them. The policies and the grants do
  not change.
- The page `how-a-request-is-checked`, its walk-through and the page `tenancy/postgres` show the functions as PL/pgSQL
  blocks.
- The page `how-a-request-is-checked` names the access files `20261226115629_access.tenants.ddd.sql` and
  `20261226115630_access.projects.ddd.sql` of the Tenancy sample.

## [0.82.0] - 2026-12-26

DTS Pro 0.82.0 comes out after this release.

### Changed

- The docs page `realtime/using-realtime` has three new sections for Realtime of DTS Pro 0.82.0. "Send a change from a handler"
  describes `IRealtimePublisher<TContext>` with `Enqueue` and `PublishAsync`. "Clean-up of the table `Changes`" describes
  `keepChangesFor` and `cleanupInterval` of `AddRealtime<TContext>()`. "An expired cursor" describes the refusal
  `Realtime.Cursor.Expired`.
- The section "Row level security of the table `Changes`" of that page names the `DELETE` policy of system work in the scope
  `realtime`. The section no longer says that a token role adds rows. A token role gets no policy since DTS Pro 0.81.0.
- The page `realtime/overview` and its class diagram name `ChangesCleanup` and `IRealtimePublisher<TContext>`.
- The agent skill names the clean-up, `Realtime.Cursor.Expired` and `IRealtimePublisher<TContext>` in "Live screens".
- The page `how-a-request-is-checked` names the access file `20261226111029_access.projects.ddd.sql` of the Tenancy sample.

## [0.81.1] - 2026-12-26

DTS Pro 0.81.1 comes out after this release. The packages of the core have no change.

### Changed

- The page "Push messages to phones" and the agent skill say which members of `PushSubscription` a GraphQL schema has.

## [0.81.0] - 2026-12-26

DTS Pro 0.81.0 comes out after this release.

### Added

- Diagnostic `DDD00132` warns about `INodeIdSerializer.Format` with a `Guid` as the id. For a `Guid` with a colon byte
  (`0x3A`), the serializer of an identifier such as `OrderId` refuses that node id.
- `docs/diagnostics.md`, `docs/graphql.md` and the agent skill describe DDD00132.
- `EntityTableChain.ToRoot` is one step from the table of an entity to the table of the root. It is `null` when a foreign key in
  between does not have the root's key.
- `ContributedPolicy.RepeatsTheRoot` marks a policy on an entity's table that has the condition of the same contribution's
  policy on the root. The policies of the tables below then skip the entity's table.
- A mark by name, `[GraphQLSchema(name)]` or an attribute that derives from it, works on an `[ObjectType<T>]` class. The fields of
  the class are then in the marked schemas only. Before this version the fields were in every schema.
- The page "Declaring and changing features" and the agent skill show how a page for operators decides the features of several tenants, with
  `TenantFeatureFacts.Of` of DTS Pro.

### Changed

- The policies on the table of an entity of an entity read the root's table directly when the foreign keys have the root's
  key. Until now each policy read every table in between, and Postgres checked the policies of those tables for every row.
  In a test with 600 inserted rows on three levels, the time went from 21 to 4 seconds. A script of such an aggregate changes, so
  the next export writes a new access file. See "Entities of an entity" in the docs page `row-level-security`.
- The page "How a request is checked" copies `20261226074217_access.projects.ddd.sql`, the newest access file of the projects of
  the DTS Pro sample.
- The script stops when the database has no validated foreign key to a table that the policies skip.
- The script stops when a table that the policies skip has a policy for `SELECT` or `ALL` that you wrote by hand. Write that
  policy with an `IRowAccessContribution`. The policies of the tables below then read the table.

## [0.80.1] - 2026-12-26

DTS Pro 0.80.1 comes out after this release. DTS Pro 0.80.0 does not come out.

### Fixed

- The page "How a request is checked" copies `20261226052234_access.projects.ddd.sql`, the newest access file of the projects of
  the DTS Pro sample.

## [0.80.0] - 2026-12-26

DTS Pro 0.80.0 comes out after this release.

### Added

- `GrantTo` of `[AccessFunction<T>]` names the roles that may execute the function besides the roles of the policies that
  call it. Use `GrantTo = [RowAccessRoles.User]` for a function that an access check in C# calls with SQL. Until now the
  export took back every grant that no policy needed.
- `RowAccessFunction.For` has the parameter `grantTo`, and `RowAccessFunction` has the property `GrantTo`.
- The docs pages `realtime/overview` and `realtime/using-realtime` describe Realtime of DTS Pro: `[Realtime]`, the table `Changes`, the
  subscription `nodeChanges`, the catch-up field `changes` and the RLS of the table. The agent skill has the section "Live screens".

### Changed

- The docs and the agent skill describe the methods of `IPlacesReached` and `IRolesWithPermission` for several permissions, and
  `RolesThatGive(permissions)`, of DTS Pro 0.79.0.

## [0.79.0] - 2026-12-26

DTS Pro 0.79.0 comes out after this release.

### Added

- `IOutboxObserver` receives the domain events that a batch of `OutboxProcessor<TContext>` delivered, once per batch
  and after the batch saved its marks. `ObservedEvent` holds `MessageId`, `Event`, `AggregateType` and
  `AggregateId`.
- `outbox.Observe<TObserver>()`, `Observe<TObserver>(Func<IServiceProvider, TObserver>)` and
  `Observe(IOutboxObserver)` register an observer. `OutboxOptions.Observers` and `HasObservers` list them.
- The processor logs an exception of an observer and calls the next observer. The messages stay delivered.
- An outbox with only an observer is valid. The processor no longer requires a sink or `DispatchInProcess` for it.

## [0.78.0] - 2026-12-26

DTS Pro 0.78.0 comes out with this release.

### Added

- `outbox.DeliverInParallel(maxDeliveries, orderKey)` lets the `OutboxBackgroundService<TContext>` deliver messages with different
  keys at the same time. Messages with the same key are delivered one after the other, oldest first.
- For an event without a key, the messages of its aggregate keep their order.
- Without `DeliverInParallel`, the service delivers one message at a time, as before.
- The enum `PermissionAction` has the classes of action of a permission: `View`, `Approve`, `Work` and `Manage`.
- `Action` of `[On<T>]` in DTS Pro Membership takes a class of `PermissionAction`.
- The page [Licences for outside seats](docs/tenancy/seat-licences.md) describes `SeatLicences` and `ChangeLicenceAsync` of DTS Pro
  Tenancy.
- The agent skill describes the licences of a seat in DTS Pro Tenancy.
- The page [Push messages to phones](docs/communication/phone-push.md) and the agent skill describe `AddExpoPush` of DTS Pro
  Communication. The page and the skill register the phone in a handler as system work, because the row can belong to the
  previous person on the phone.

### Changed

- The page [Roles and permissions](docs/tenancy/roles-and-permissions.md) and the agent skill say that `SyncStarterRoles` of DTS Pro
  gives a role without `Kinds` the kinds of its starter role once.

## [0.77.1] - 2026-12-25

### Changed

- The page of Storage and the agent skill say that the sweep of DTS Pro 0.77.1 runs once in each active or suspended
  tenant with `AddStorageTenancy`, and skips an archived tenant. A module needs no `[RowAccess]` rule for the sweep.

## [0.77.0] - 2026-12-25

DTS Pro 0.77.0 comes out with this release.

### Added

- The docs and the agent skill describe `Kinds` on a role and on a permission of DTS Pro Tenancy.
- The docs and the agent skill describe `membersMayManage` on a role set of DTS Pro Membership.
- The docs and the agent skill describe `[At(MembersComeFromHere = true)]` of DTS Pro Membership.
- The docs and the agent skill describe `managersWriteMembers` of `MembershipRules.For` in DTS Pro Membership.
- The docs and the agent skill describe the overload of `IMemberRolePolicy` that takes the resource, in DTS Pro Membership.
- The docs and the agent skill describe `role_to_admit(role)` of DTS Pro Tenancy.

### Changed

- A commit that wrote rows to an outbox wakes the `OutboxBackgroundService<TContext>` of the same process. The service delivers
  the events right after the commit. Before this version the events waited for the next poll.
- For a save inside a transaction, the commit of that transaction wakes the service.
- `pollingInterval` of `AddOutboxBackgroundService` is now the longest wait between two drains. The poll delivers retries, and the
  rows of a process that stopped or that runs no service.
- Two replicas on one outbox claim their rows as before, so a signal adds no second delivery.

## [0.76.0] - 2026-12-25

DTS Pro 0.76.0 comes out with this release.

### Added

- The docs and the agent skill describe the new packages `DylansTechStack.Pro.Jobs`, `DylansTechStack.Pro.Jobs.EntityFramework` and
  `DylansTechStack.Pro.DocumentConversion` of DTS Pro.

## [0.75.0] - 2026-12-25

DTS Pro 0.75.0 comes out with this release.

### Added

- The pages `docs/operators/overview.md` and `docs/operators/using-operators.md` describe Operators of DTS Pro, a supporting
  domain for the people who run an application.
- The agent skill has the section Operators.
- The pages `docs/erasure/overview.md` and `docs/erasure/using-erasure.md` describe Erasure of DTS Pro, a supporting domain for a
  request to erase the personal data of a person.
- The agent skill has the section Erasure.
- `IsPermission = true` on `[StatesRequirement]` states that the attribute of a package requires a permission.
- `[OrOwn]` on a member pairs with an attribute that has `IsPermission = true`.
- `[OrOwn]` beside an attribute without `IsPermission` stays `DDD00085`.
- The pages `docs/support-access/overview.md` and `docs/support-access/using-support-access.md` describe Support access of DTS Pro, an
  optional part of Tenancy for operators who read what a seat reads, with the consent of that seat.
- The agent skill has the section Support access.

### Fixed

- A restrictive rule for only `RowOperations.Create` puts its policy on the table of the aggregate, and puts no policy on the
  tables of its entities.
- Before this version the policy also refused a new entity in an aggregate that existed, which is a change of the aggregate.
- The next build writes a new access migration for a context with such a rule.

### Changed

- The pages of Tenancy and the agent skill describe `SuspendAsync` and `CloseAsync` of DTS Pro with a `null` reason.
- The pages of Tenancy and the agent skill describe `TenantToProvision` of DTS Pro with a `null` `AdminIdentity`, which makes a
  tenant without an administrator.

## [0.74.1] - 2026-12-25

DTS Pro 0.74.1 comes out with this release.

### Fixed

- A module handles an integration event that the same module publishes. `OutboxProcessor` keeps the stored `Attempts` on
  the outbox row while the sinks run, so the save of the inbox writes no outbox row. Before, that save wrote the raised
  `Attempts` as the scoped system role. Postgres refused the save with `42501 permission denied` when that role held no
  `UPDATE` privilege on the outbox table.

## [0.74.0] - 2026-12-25

DTS Pro 0.74.0 comes out with this release. This version changes only the docs and the agent skill.

### Added

- The pages below `worklist/` and the agent skill describe Worklist, a new supporting domain of DTS Pro.
- The page `communication/notifications` describes `DueAt`, `ChangeDueAtAsync` and `NotificationPage.WithRetracted` of DTS Pro.

## [0.73.1] - 2026-12-25

DTS Pro 0.73.1 comes out with this release. This version changes only the docs and the agent skill.

### Changed

- The docs and the agent skill describe `TenantAsync` and `TenantOrNullAsync` of `TenancyClient` in DTS Pro. These two methods
  replace `FindTenantAsync`, the name in the docs of 0.73.0. A seat outside the organization gets the record from both methods
  while `NarrowOutsideSeats` of the catalogue is on. The docs of 0.73.0 say that a seat outside the organization gets `null`.

## [0.73.0] - 2026-12-25

DTS Pro has no version 0.73.0. This version changes only the docs and the agent skill.

### Added

- The docs and the agent skill describe `FindTenantAsync` of `TenancyClient` in DTS Pro. The method returns the shape and the
  status of the current tenant.

## [0.72.0] - 2026-12-25

DTS Pro 0.72.0 comes out with this release.

### Added

- The docs and the agent skill describe three additions to Extensibility of DTS Pro: the unit of a number field, who filled in a
  value, and `MoveToEverySubtypeAsync`.

### Fixed

- `Add{Module}GraphQlRuntimeBindings()` binds the identifiers of a package when the module declares a class with an
  aggregate or entity template of that package. Before this version the field `id` of a child entity of the package, such as
  `NotificationPreference` of DTS Pro Communication, failed with `No serializer registered for type`.

## [0.71.1] - 2026-12-25

DTS Pro 0.71.1 comes out with this release. This version changes only the docs and the agent skill.

### Changed

- The pages `docs/tenancy/who-may-do-what.md` and `docs/how-a-request-is-checked.md` and the agent skill describe
  `AddTenancyAccess<TRequests>()` of DTS Pro. The method adds the access check for a module without a context.

## [0.71.0] - 2026-12-25

DTS Pro has no version 0.71.0. DTS Pro 0.71.1 is the first version that uses these changes.

### Added

- Diagnostic `DDD00131` warns about `==`, `!=` and `Equals` between a value object and its always-valid twin, such as an
  `EmailAddress` and a `ValidEmailAddress`. The two are never equal. A project with `TreatWarningsAsErrors` fails its build on
  such a comparison.

### Changed

- **Breaking:** `EnumNameConvention` also stores an enum in a value object as the name of its value. Before this version such
  an enum was stored as a number, and only an enum of an entity was stored as its name. The next migration of an application
  with such an enum changes the column from a number to text. Add SQL to that migration that turns each number into its name,
  for example `USING CASE "Terms_Kind" WHEN 0 THEN 'Fixed' ELSE 'Open' END` on Postgres. Put `[StoredAsNumber]` on the enum to
  keep the number and to get no migration.
- The page `docs/audit/recording.md` and the agent skill describe `[Audited(Properties = [...])]` of DTS Pro, which names the
  properties of a base class that the audit keeps.
- The page `docs/membership/resources-and-members.md` and the agent skill describe `AddMissingAsync` of DTS Pro. The method
  adds several people with their roles to a resource in one save.
- The page `docs/membership/resources-and-members.md` and the agent skill describe `RemoveLeaverAsync` of DTS Pro. The method
  takes a person who left the organization off a resource. The method also removes the last owner of a resource with several
  owners.
- The page `docs/tenancy/your-module.md` and the agent skill describe `ListGrantsReachingAsync` of DTS Pro. The method returns
  the grants that count at a unit, with the start and the end of each grant.

### Fixed

- `AddDDDToolkitConventions()` maps a generated `IReadOnlyList<T>` of ids, value objects or primitives from a domain project
  without a reference to Entity Framework. Before this version such a list got no column and no warning, and a save lost its
  values. An application with such a list gets a new column in its next migration.
- `ReadOnlyCollectionConvention` throws an `InvalidOperationException` for a generated list of single value objects without a
  converter in the context, and for a generated list that Entity Framework refuses to map.
- `Product.ChangePrice` of the webshop example compares the amount and the currency. A loaded product raised
  `ProductPriceChanged` for the price that the product already had.

## [0.70.0] - 2026-12-24

DTS Pro 0.70.0 comes out with this release.

### Added

- The pages `docs/extensibility/overview.md` and `docs/extensibility/using-fields.md` describe Extensibility of DTS Pro, a
  supporting domain for customizable fields per tenant.
- The diagnostics page and the agent skill describe `DDD12001` and `DDD12002`. The agent skill has the section Customizable
  fields.

### Changed

- The page `docs/membership/beside-an-organization.md` describes the roles of Tenancy for guests on a resource, with
  `RoleAudience.Outside` and the parameter `sets` of `Roles.External` of DTS Pro.
- The page of DDD00093 and the agent skill describe two permissions with `EveryMember` for different kinds of seat.

## [0.69.0] - 2026-12-24

DTS Pro 0.69.0 comes out with this release.

### Changed

- `AddDDDToolkitTypes()` registers `ConnectionTotalCountInterceptor`. The interceptor removes `totalCount` from the connection
  type of a `PageConnection<T>` when `IncludeTotalCount` is `false` for every field that returns the connection. `false` is
  the default of HotChocolate. Before this version a query for `totalCount` on such a field got an error when the query ran.
  An application that keeps `totalCount` sets `[UseConnection(IncludeTotalCount = true)]` on a field that returns the
  connection, or calls `ModifyPagingOptions(options => options.IncludeTotalCount = true)`.
- The page `docs/audit/storing-and-reading.md` and the agent skill describe the paging of DTS Pro 0.69.0. The key of
  `IAuditTrailDataLoader<TEntry>` takes `PagingArguments`, and the DataLoader returns a `Result<Page<TEntry>>`.

### Fixed

- `DomainEventInbox` also removes an entity that Entity Framework refused to track, because the context tracks another
  instance with the same key. Before this version, a message whose handler failed on a tracked key left the entity in the
  change tracker. Every later message of the batch on the same context then failed with "Unexpected entry.EntityState:
  Detached". The outbox delivered the failed messages again after the retry delay.

### Documentation

- The Tenancy docs and the skill describe `TenantService.ReopenAsync` of DTS Pro, with a diagram of the statuses of a tenant.

## [0.68.0] - 2026-12-24

DTS Pro 0.68.0 comes out with this release.

### Added

- `DylansTechStack.DDD.EntityFramework` adds the extension method `OwnedNavigationBuilder.ComplexProperty(...)`. The model
  snapshot of a migration calls this method for a `[ValueObject]` on a child entity. Before this version the build failed on
  a model snapshot with `b1.ComplexProperty(...)`, because Entity Framework Core 10 and 11 have no method `ComplexProperty` on
  `OwnedNavigationBuilder`.

## [0.67.0] - 2026-12-24

DTS Pro 0.67.0 comes out with this release. DTS Pro has the new supporting domain Features, for the parts of an application
that a tenant can have or miss.

### Added

- The pages in `docs/features/` describe the catalogue, the packages, `[RequiresFeature]`, the copy per module and the order
  of the rules.
- The agent skill has the section Features.

### Changed

- The page `docs/audit/storing-and-reading.md` and the agent skill describe the GraphQL type of an audit entry. DTS Pro 0.67.0
  marks the module, the record, the scope, the actor and the tenant of the entry with `[Bookkeeping]`.

## [0.66.0] - 2026-12-24

DTS Pro 0.66.0 comes out with this release.

### Added

- The outbox publishes one domain event as several contracts. Write one `IOutboundIntegrationEvent<TDomainEvent, TContract>`
  class per contract, or call `PublishAs` once per contract. Each contract needs a published name of its own.
- Each of several contracts is a message with its own `MessageId`, derived from the `EventId` and the published name. An
  event with one contract keeps the `EventId` as its `MessageId`.
- A contract that cannot be created or sent does not stop the other contracts of the event. The outbox row is retried.
- `IntegrationEventMap.ConvertAllAsync` returns every contract of a domain event.
- An assembly line of a supporting domain with `[TemplateIds]`, such as `[assembly: TenancyIds<...>]`, also gives the project
  the `global using` alias of each interface whose type parameters all take ids. A module of DTS Pro takes
  `ITenancyClient<...>` as `TenancyClient`.
- In the webshop example, Ordering publishes `OrderPlaced` as `OrderPlacedV1` for Inventory and as `PaymentRequestedV1` for
  Payments.

### Changed

- `ConvertAsync`, `TryDescribeContract` and `TryConvert` of `IntegrationEventMap` throw an `InvalidOperationException` for
  an event with several contracts.
- Two mappings of one domain event to contracts with different published names no longer throw at start-up.
- The pages of Tenancy and the agent skill describe `[AtAnyUnit(permission)]` and permissions that imply others in a chain, both
  new in DTS Pro 0.66.0.
- The page `docs/tenancy/roles-and-permissions.md` and the agent skill describe that `SyncStarterRoles()` of DTS Pro 0.66.0 makes
  the role of a starter role that the application added later, in each existing tenant.

### Fixed

- The diagnostic DDD00084 no longer reports a requirement attribute whose call takes a marked member of the request. An example is Tenancy's
  `[InTenant]` with a `[ForTenant]` member beside `[RequiresPermission]`.

## [0.65.0] - 2026-12-24

DTS Pro 0.65.0 comes out with this release. DTS Pro has no version 0.64.0, so DTS Pro 0.65.0 also has the changes that 0.64.0 of
this changelog lists for DTS Pro. DTS Pro 0.65.0 has these other changes:

- Clients is a new supporting domain.
- Breaking: `DomainName` is in the package `DylansTechStack.Pro.Tenancy.Abstractions`.
- Breaking: a GraphQL field of the type `DomainName` is a `String`.
- Breaking: the events of a tenant domain, `IDomainTxtLookup` and `JoinableTenant` have a `DomainName` in place of a string.
- Breaking: `TenantDomainJoinPolicyChanged.JoinRole` is a `RoleKey`.
- Breaking: `JoinableTenant.Slug` and `LoginPolicy.TenantSlug` are a `TenantSlug`.

### Added

- In a row access rule, `AccessSet<T>.Any()` returns `true` when the set holds at least one value. For example,
  `user.Holds<ProjectId>("clients.view").Any()` allows a caller that holds the permission on at least one project. The
  generator writes `EXISTS (SELECT 1 FROM ...)`, which Postgres runs once per statement.
- The pages below `clients/` and the agent skill describe Clients, a new supporting domain of DTS Pro.
- `AddDDDToolkitConventions()` has the new convention `ChildEntityConvention`. The convention maps a class marked
  `[Entity<TId>]` as an owned type of its aggregate, also when the domain project references no Entity Framework.
- The Tenancy docs and the agent skill describe `GrantsWithPermissionAt` of DTS Pro. The query returns the seat, the unit and
  the role of each grant that gives a permission at a unit.
- The agent skill describes `TenancyAccessEvents` of DTS Pro, which lists the events of Tenancy that change who may do what.
- `ToConnection()` and `ToConnectionAsync()` in `DTS.DDD.HotChocolate.Paging` turn a `Result<Page<T>>` into the
  `PageConnection<T>` of a GraphQL field. A failed result becomes a GraphQL error with the code of its error.

### Changed

- The Tenancy docs, the Tenancy reference and the skill page `references/tenancy.md` describe `DomainName` in the package
  `DylansTechStack.Pro.Tenancy.Abstractions`.
- Breaking: a child entity of a domain project without Entity Framework was a separate entity type when the context did not
  map it. The child entity is now an owned type. Remove `OwnsMany` and `OwnsOne` without other configuration from
  `OnModelCreating`. Declare a `DbSet` or call `Entity<T>()` for a child entity that keeps its own entity type.

## [0.64.0] - 2026-12-23

DTS Pro has no version 0.64.0. DTS Pro 0.65.0 has these changes:

- Branding is a new supporting domain for the colours and the logo slots of a tenant or another owner.
- Audit is a new supporting domain for the history of a record.
- `RoleService.CreateForResourceAsync` makes a role for one resource, such as one project.
- `ChangePeriodAsync` and `ChangeRolePeriodAsync` of the member service change the start and the end of a member and of a role
  of the member.
- Breaking: the table `Roles` has the new column `ResourceId`. An application needs a migration.
- Breaking: the read function `tenant_roles_with_resource()` replaces `tenant_roles_with_audience()`.
- Breaking: an administrators' starter role that lists its permissions must list `tenancy.roles.create-for-resource`.
- Breaking: `StorageService` and `StorageSweep` take `StorageSettings<TStoredFile>`.

### Added

- The page `docs/branding/overview.md` describes the scope and the packages of Branding.
- The page `docs/branding/colours.md` describes the template `[BrandingAggregate]`, `IBrandingService` and the errors.
- The page `docs/branding/mail-colours-and-logos.md` describes `MailPalette` and `BrandImageSlots`.
- The agent skill has the section Branding.
- The section "A role for one resource" in `docs/tenancy/roles-and-permissions.md` describes
  `RoleService.CreateForResourceAsync`, `ListForResourceAsync` and `OpenToEveryResourceAsync` of DTS Pro.
- The agent skill describes these three methods and `Role.ResourceId`.
- The page `docs/storage/overview.md` describes `AddStorage<TStoredFile>` of DTS Pro, for two modules in one host that
  store files.
- `KeepRows(row => row.RecordedAt, keepFor)` on an `EntityTypeBuilder` marks a table that only grows. The scripts of
  policies of Postgres then contain the triggers that also guard the event log. The triggers refuse an `UPDATE`, a
  `TRUNCATE`, and a `DELETE` of a row younger than `keepFor`.
- `RowsKeptFor()` on an entity type returns the `keepFor` of the table.
- `[RowAccess<T>]` accepts a class that belongs to no aggregate and has a table, such as the entry of a log. Before this
  version the generator reported DDD00040, with the severity Error, for such a rule. The generator still reports DDD00040
  for a rule on a child entity or on an abstract class.
- The pages below `audit/` describe Audit, a new supporting domain of DTS Pro.
- The Membership docs and the agent skill describe `ChangePeriodAsync` and `ChangeRolePeriodAsync` of the member service, which
  change the start and the end of a member and of a role of the member.
- The Membership docs and the agent skill describe `AddAsync` and `GiveRoleAsync` with a `MemberPeriod`.

### Fixed

- `[assembly: TemplateFacadeName]` in any project of a module names the alias of a package's interface in that project and
  in every project above it. Before, a line in the domain project had no effect on the host when the application project
  also had a generated class, and the host reported DDD00075.
- `[assembly: TemplateFacadeName]` in an application project names an interface of a package that only the application project
  references, such as `IStoredFileByIdDataLoader`. Before, the line reported DDD00076 in the application project and in the
  domain project.

## [0.63.0] - 2026-12-23

DTS Pro 0.63.0 comes out with this release. DTS Pro 0.63.0 has these changes:

- A role of Tenancy has an `Audience`. `RoleAudience.Organization` is for a grant at a unit, and
  `RoleAudience.Resource` is for a member of one resource.
- A permission with only the level `[AtTenant]` gets `Permission.TenantWide`. A role for a resource
  cannot hold such a permission.
- `[OwnersByRole]` marks a resource of Membership whose owners are the members with one role. The application
  registers an `IOwnerRole<TResource, TRoleId>` that returns this role.
- `HoldersAsync` of the member service returns who holds a permission on a resource.
- `IHoldersAtPlace<TResourceId, TPlaceId, TMemberId>` returns the holders at a place of the application.
- `Add{Resource}MembersDataLoader()` registers the DataLoader for the members of a resource.
- Breaking: the table `Roles` has the new column `Audience`. An application needs a migration.
- Breaking: the read function `tenant_roles_with_audience()` replaces `tenant_roles_with_starter_roles()`.
- Breaking: `IMemberRepository` has a fourth type parameter, `TRoleId`.
- Breaking: `IMemberRepository` has the new methods `RolesWithAsync` and `HoldersFromAboveAsync`.
- Breaking: `MemberMapping.Owner` can be `null`.

### Added

- The Tenancy docs describe the audience of a role (`Role.Audience`).
- The Membership docs describe a resource with several owners (`[OwnersByRole]`).
- The Membership docs describe the holders of a permission on a resource (`HoldersAsync`).
- The Membership docs describe the DataLoader for the members of a resource.
- The docs of the Tenancy sample describe workshops, a resource with several leads.
- The agent skill covers `RoleAudience`, `[OwnersByRole]`, `HoldersAsync`, `IHoldersAtPlace` and
  `Add{Resource}MembersDataLoader()`.

### Changed

- `[Own]` on a member that a request declares states `[OwnOnly]`. `[OwnOnly]` on the request is optional.
- A request that derives from a request with `[Own]` keeps that requirement.
- DDD00085 reports `[Own]` without `[OwnOnly]` only on a member inherited from a base class that is no request of a
  module.
- DDD00085 also reports an inherited `[Own]` or `[OrOwn]` that no class of the request reads when the request takes the
  default of its module. Before this version such a request got the default alone, without a diagnostic.
- `[InTenant]` or `[SignedIn]` beside `[Own]` alone reports the diagnostic DDD00084, with the severity Warning, where
  the caller's own already requires it. Before this version such a request reported DDD00085, with the severity Error.

## [0.62.0] - 2026-12-23

DTS Pro 0.62.0 comes out with this release. DTS Pro 0.62.0 adds `[RecordsWhoChanged<TSeatId>]`, the actor kind
`integration` and the package `DylansTechStack.Pro.Tenancy.HotChocolate`.
In DTS Pro 0.62.0, a request that needs a seat fails with the server error `Tenancy.Seat.Lookup-Failed` when the seat
lookup throws. A request that needs no seat runs as nobody.

### Changed

- Breaking: `ActedBy` is `ActedBy(Kind, Id, Scope)`.
- System work in a scope is `ActedBy("system", null, scope)`.
- Before 0.62.0, `ActedBy.Id` held the scope of system work.
- Breaking: the event log has the column `ActedByScope`, at most 256 characters.
- An application with an event log needs a migration that adds `ActedByScope`.
- The migration does not move the scopes of existing rows.
- The system rows from before 0.62.0 keep their scope in `ActedById`.

### Added

- The Tenancy docs describe `[RecordsWhoChanged<SeatId>]`, `BeginIntegrationIn` and the GraphQL types `Recorded` and
  `Actor`, with a diagram, in "Who changed a row".
- The agent skill describes `[RecordsWhoChanged<SeatId>]`, `BeginIntegrationIn` and `AddTenancyRecordedTypes`.
- The diagnostics page describes DDD10005 of DTS Pro.
- The section "Passing the tenant to Postgres" of the page "Row level security on Postgres" describes a seat lookup that
  throws.
- The agent skill describes the code `Tenancy.Seat.Lookup-Failed`.

## [0.61.0] - 2026-12-23

### Added

- The Tenancy docs have a page on joining through a verified domain (`docs/tenancy/joining.md`). The page describes the
  join policy of a tenant domain, `JoinService` and the join requests of DTS Pro.
- The skill page `references/tenancy.md` and the API reference of Tenancy describe `ChangeJoinPolicyAsync`, `JoinService`
  and `JoinRequestAggregate` of DTS Pro.

## [0.60.0] - 2026-12-22

DTS Pro releases 0.60.0 on this release. The packages of the core have no code changes. DTS Pro has these
changes:

- `AcceptAsync` gives a person with a deactivated seat that seat back.
- Breaking: `SeatAggregate.Deactivate(at, by)` takes the time of the deactivation.
- Breaking: the table `Seats` has the new column `DeactivatedAt`. An application needs a migration.
- Breaking: `ISeatRepository` has the new method `FindByIdentityAsync`.
- Breaking: `ITenancyUnitOfWork` has the new method `FlushAsync`.

### Changed

- The Tenancy docs describe a person with a deactivated seat who accepts a new invitation, with a diagram, in
  "Invitations".
- The agent skill describes when an invitation gives a deactivated seat back.
- The agent skill describes the code `Tenancy.Invitation.SeatKind-Mismatch`.

## [0.59.0] - 2026-12-22

DTS Pro releases 0.59.0 on this release. In DTS Pro 0.59.0, `SeatService.ReactivateAsync` also makes a deactivated seat
active again, without its placements and grants. The packages of the core have no code changes.

### Changed

- The Tenancy docs describe the difference between a suspended and a deactivated seat, with a diagram, in "Roles and
  permissions".
- The agent skill describes `SeatService.ReactivateAsync` for both statuses.

## [0.58.0] - 2026-12-22

DTS Pro releases 0.58.0 on this release. The packages of DTS Pro have no changes of their own.

### Added

- `value.ToValidResult()` in `DTS.DDD.Validation` returns `Result<TValid>`: the always-valid twin, or an `InvalidError`
  with the code `Validation.Value-Invalid`, the argument `ValueObject` and the failures. A request handler uses it for
  input from outside, such as `EmailAddress.Create(command.Email).ToValidResult()`, and returns the error.
- `Errors.InvalidValueObject(type, failures)` makes that `InvalidError`. `Errors.FromInvalidValueObject` returns the
  same error for an `InvalidValueObjectException`.

### Changed

- A placeholder in the message of `[ErrorCode]` prints the `Value` of a single value object. `{Email}` of an
  `EmailAddress Email` printed the `ToString()` of the record before, such as `EmailAddress { Value = ... }`.

## [0.57.0] - 2026-12-22

DTS Pro releases 0.57.0 on this release. In DTS Pro 0.57.0, `RenameAsync` of the
role services takes no `description`, and `SetDescriptionAsync` sets the description.

### Changed

- Breaking: a `[ValueObject]` without a `Validator` is invalid when a value object in one of its properties is invalid.
  Before, only a value object with rules checked its nested value objects. The property name of the failure is the path,
  such as `PostalCode.Value`. A value object with a hand-written `Validate(ValidationErrorBuilder)` does not change.

### Added

- The Membership docs and the skill describe `SetDescriptionAsync` and the hook `OnDescriptionSet()` of a custom role in
  DTS Pro.
- The Tenancy docs describe the event `tenancy.role-description-changed` of DTS Pro.

## [0.56.0] - 2026-12-22

DTS Pro releases 0.56.0 on this release. DTS Pro 0.56.0 adds `ISeatEvent` and `ITenantEvent`.

### Added

- `IOutboundIntegrationEvent<TDomainEvent, TShared, TContract>` creates one contract for several domain events with one
  `CreateAsync`. `TShared` is an interface that the domain events implement. The class lists
  `IOutboundIntegrationEvent<TDomainEvent, TShared, TContract>` once per domain event, and the generated
  `Add{Module}IntegrationEvents()` registers each listed event.
- The page Integration events and the skill page `references/persistence-and-modules.md` describe this form.
- `docs/tenancy/your-module.md` and the skill page `references/tenancy.md` describe `ISeatEvent` and `ITenantEvent` of
  DTS Pro, which the seat events and the tenant events implement.

### Changed

- In the shop sample, Catalog publishes `ProductListed` and `ProductPriceChanged` as one contract, `ProductPricedV1`.
  `ProductPricedV1` replaces `ProductListedV1` and `ProductPriceChangedV1`, and Ordering handles it in `RecordPrice`.

## [0.55.1] - 2026-12-22

### Fixed

- The mask generator writes `protected override` for `PrintMembers` of a `[ValueObject]` or `[SingleValueObject<T>]`
  record. The value object generators add the base record in another part. Before this fix, the mask
  generator wrote `protected virtual`. A value object with a member of a type with `[MaskEmail]`, `[Mask]` or `[Secret]` gave
  CS8871.

## [0.55.0] - 2026-12-22

DTS Pro releases 0.55.0 on this release. DTS Pro 0.55.0 adds texts per language to the Razor mails of
`DTS.Communication.Razor`.

### Added

- The Communication docs describe the texts of a Razor mail per language, `MailTranslations`, `<Outlook>`,
  `<NotOutlook>` and `<HtmlOnly>` of DTS Pro.
- The skill page `references/tenancy.md` names the same features.

## [0.54.0] - 2026-12-22

DTS Pro releases 0.54.0 on this release. DTS Pro 0.54.0 adds `IStorageService.CompleteUploadAsync` with the expected
kind and target of the file.

### Added

- `[assembly: ModuleBridge("Name")]` declares a bridge. A bridge is a project of one module that runs in the host of the named
  module. DDD00022 reports no type of the named module in the bridge. DDD00023 still applies. A bridge no longer
  needs `DDD_DeclareModule` set to false.

### Changed

- `[Mask]` and `[MaskEmail]` on a single value object mask its `Value`. Before, they masked the `ToString()` of the
  record, which starts with the type name. A value object no longer needs a `ToString()` override for a mask.
- `[Secret]`, `[Mask]` and `[MaskEmail]` can mark a class or a struct. A record masks every member of a marked type,
  also a member without an attribute. `[MaskEmail]` on `EmailAddress` masks `Me(EmailAddress? Email)`. An attribute
  on the member wins over the one on its type. A record that is not `partial` and holds such a member gets DDD00005.

## [0.53.0] - 2026-12-22

DTS Pro releases 0.53.0 on this release. DTS Pro 0.53.0 moves `TenantSlug` to `DTS.Tenancy.Abstractions`.

### Changed

- The Tenancy docs and the skill page `references/tenancy.md` describe `TenantSlug` in the package
  `DylansTechStack.Pro.Tenancy.Abstractions`, with an integration event that carries the slug.

## [0.52.0] - 2026-12-22

DTS Pro releases 0.52.0 on this release. DTS Pro 0.52.0 changes only `core/`.

### Changed

- Breaking: `OutboxOptions.SendToModules()` is now `SendInProcess()`. Replace `outbox.SendToModules()` with
  `outbox.SendInProcess()`. The delivery to the modules in the same process does not change.
- Breaking: the class `ModuleIntegrationEventSink` is now `InProcessSink`, in the same namespace
  `DTS.DDD.EntityFramework.Integration`.
- The docs, the samples and the skill call this sink the in-process sink.

## [0.51.0] - 2026-12-22

DTS Pro releases 0.51.0 on this release. DTS Pro 0.51.0 adds `ICommunicationRepositories.ListDeliveriesAboutAsync`,
which reads the deliveries of several subjects with one statement.

### Added

- The Communication docs describe `ListDeliveriesAboutAsync`, with an example that reads the newest delivery of each
  subject in a list.
- The skill page `references/tenancy.md` names `ListDeliveriesAboutAsync` for a DataLoader of the mail status.

## [0.50.0] - 2026-12-21

DTS Pro releases 0.50.0 on this release. DTS Pro 0.50.0 adds spans for Npgsql, HotChocolate and Communication, an
encrypted invitation token on `InvitationIssued`, the address of a notification, and `StorageOptions.PathPrefix`.

### Added

- `OutboxMessage.TraceParent` keeps the W3C `traceparent` of the activity that was current at the save. The
  migration helper `CreateDomainEventOutbox` creates the column. An outbox table of an earlier version needs the
  column: `AddColumn<string>("TraceParent", "OutboxMessages", schema: "ddd", maxLength: 128, nullable: true)`.
- `OutboxProcessor` starts a `Consumer` activity on `DTS.DDD` for each row that it delivers, named
  `{EventName} process`, with the `traceparent` of the row as its parent. A failed delivery sets the status to Error.
- `DtsTelemetry.Attributes` has the messaging attributes `messaging.system`, `messaging.operation.type`,
  `messaging.destination.name`, `messaging.message.id` and `dts.outbox.attempt`.
- `TracedObjectStorage` in `DTS.DDD.Storage` starts an activity per call of an `IObjectStorage` on the source
  `DTS.DDD.Storage`, with the operation and the bucket. `StorageTelemetry` holds the names.
- `docs/telemetry.md` describes the delivery of an outbox message, Npgsql, HotChocolate, Communication and object
  storage.
- `docs/tenancy/invitations.md` describes the encrypted token of `InvitationIssued` (`ProtectedToken`,
  `IInvitationTokenProtector`), so a module mails the link from an integration event.
- `docs/communication/notifications.md` describes a notification to an address (`NotificationToPublish.ToAddress`)
  and the property `NotificationType.Secret`.
- `docs/storage/overview.md` describes `StorageOptions.PathPrefix`, the first part of every object path of a module.

### Changed

- `AddSupabaseStorage` registers the `IObjectStorage` as a `TracedObjectStorage` around the `SupabaseStorage`.
- The warning of the rate limiter for a refused request names the route template in place of the path.
- `DTS.DDD.AspNetCore.Bff` and `DTS.DDD.Auth.Supabase` reference `Microsoft.Bcl.Cryptography` 11.0.1 or later on
  net11.0. Microsoft.IdentityModel depends on version 10.0.2, which has the advisory GHSA-jhxf-6qff-p2jg.
- `DTS.DDD.HotChocolate.Fusion.InMemory` references `System.Security.Cryptography.Pkcs` 11.0.0 or later on net11.0.
  Fusion depends on a preview version, which has the advisories GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7.

## [0.49.0] - 2026-12-21

DTS Pro releases 0.49.0 on this release. DTS Pro 0.49.0 marks `TenantId` of the Tenancy templates `[Bookkeeping]`.

### Changed

- The Tenancy overview and the agent skill say that `TenantId` of the seat, the role, the invitation and the tenant
  domain is `[Bookkeeping]` in DTS Pro.

## [0.48.0] - 2026-12-21

DTS Pro releases 0.48.0 on this release. DTS Pro 0.48.0 adds an interface per service, such as `ISeatService`.

### Changed

- The docs and the agent skill show a handler that takes the interface of a DTS Pro service, such as `ISeatService`,
  in place of the class. `docs/tenancy/your-module.md` describes the interfaces in "The interface of each service".

### Removed

- The workflows `SupabaseLive.yml` and `SupabaseAwake.yml`. Supabase paused the free test project, so every run of
  Supabase Live failed. The job `ModularMonolith.Supabase.Pgmq` of Sample Tests keeps testing the shop on Postgres 17
  with pgmq 1.5.1.

## [0.47.0] - 2026-12-21

DTS Pro releases 0.47.0 on this release. DTS Pro 0.47.0 adds the package `DylansTechStack.Pro.OpenTelemetry`.

### Added

- The mediator starts an activity on the source `DTS.DDD` for each command, query and request. The activity has the
  type name of the request, `dts.request.kind`, and `dts.error.code` for a failed result or a refusal.
- An exception other than a refusal sets the status of the activity to Error and writes `error.type`.
- The histogram `dts.request.duration` on the meter `DTS.DDD` records the seconds of each request with
  `dts.request.name`, `dts.request.kind`, `dts.request.outcome` and `dts.error.code`.
- `DtsTelemetry` in `DTS.DDD.Telemetry` holds the names of the source, the meter and the attributes.
- `docs/telemetry.md` and the agent skill describe the activity and the histogram.

## [0.46.0] - 2026-12-21

### Added

- `[assembly: SharedKernel]` in `DTS.DDD.Abstractions` marks a project without a module as a shared kernel.
- `Add{Module}Converters()` of every module that references a shared kernel registers a `SingleValueConverter<T, TValue>`
  for each public id and single value object of the shared kernel that has no converter of its own.
- `Add{Module}GraphQlRuntimeBindings()` of every module that references a shared kernel binds those types to the
  default scalar of their value.
- A shared kernel can therefore leave out `DTS.DDD.EntityFramework` and `DTS.DDD.HotChocolate`. A contracts project
  that references it gets no analyzers of those packages.
- The webshop's shared kernel uses the attribute and references neither package.

### Changed

- The core generator in `DTS.DDD.Analyzers` writes `[ComplexType]` on every `[ValueObject]` record and its valid twin,
  in every project that can name `System.ComponentModel.DataAnnotations.Schema.ComplexTypeAttribute`. Before, the
  generator of `DTS.DDD.EntityFramework.Analyzers` wrote it, only in a project that references Entity Framework.
- The generated file of the attribute is `{Type}.ComplexType.{hash}.g.cs`, where it was `{Type}.EntityFramework.{hash}.g.cs`.

## [0.45.0] - 2026-12-20

DTS Pro releases 0.45.0 on this release. DTS Pro 0.45.0 adds DDD10004, which reports a GraphQL field of the tenant that
sends a request without a `[ForTenant]` member.

### Added

- DDD00130 (warning, analyzer of `DTS.DDD.HotChocolate`) reports `descriptor.Field(x => x.Member).Ignore()` on an
  `IObjectTypeDescriptor<T>` when `T` is an entity or an aggregate root. The fix is `[Bookkeeping]` or `[Internal]` on
  the member. `Ignore(false)` is not reported.
- `docs/diagnostics.md`, `docs/graphql.md` and the agent skill describe DDD00130.
- `docs/diagnostics.md` and the agent skill describe DDD10004 of DTS Pro: a GraphQL field of the tenant sends a request
  without a `[ForTenant]` member.

## [0.44.0] - 2026-12-20

DTS Pro releases 0.44.0 on this release. DTS Pro 0.44.0 adds the package `DylansTechStack.Pro.Storage.DataLoaders` and
marks the storage columns of `[StoredFileAggregate]` `[Bookkeeping]` and `[Internal]`. It also adds
`FileKind.AsPrivate()` with the column `Private`.

### Added

- `docs/storage/overview.md` lists the package `DylansTechStack.Pro.Storage.DataLoaders` and has the section
  "DataLoaders for files" with `StoredFileByIdDataLoader`, `StoredFileBySlotDataLoader`, `StoredFileUrlDataLoader` and
  `AddStorageDataLoaders`.
- The skill describes the Storage DataLoaders.
- `docs/storage/overview.md` describes `FileKind.AsPrivate()` and a read rule on the column `Private`.

## [0.43.0] - 2026-12-20

DTS Pro releases 0.43.0 on this release. DTS Pro 0.43.0 adds the Communication module (mail, notifications, overview
mails and push) and the package `DylansTechStack.Pro.Outbound`.

### Added

- `IIdentityAccounts.CreateInvitationLinkAsync(identity, signInRedirect, ct)` returns the invitation link of an account
  and mails nobody. The application sends the link in a mail of its own.
- The result is `IdentityInvitationLink`: `Made` with the link, `AlreadyProven` or `NoSuchAccount`. `Made.ToString()`
  prints no link.
- `SupabaseIdentityAccounts` implements it with `SupabaseAuthAdmin.CreateInvitationLinkAsync`, which calls
  `POST admin/generate_link` with the type `invite` for the address Auth has for the id.
- The docs have pages for Communication (`docs/communication/overview.md`, `docs/communication/notifications.md`) and
  for the outbound check of DTS Pro (`docs/outbound/overview.md`).
- The Tenancy sample pages describe the sample's own invitation mail, sent with `MailService`.

### Changed

- `IIdentityAccounts` has one more member. An adapter of your own implements `CreateInvitationLinkAsync`.

## [0.42.0] - 2026-12-20

DTS Pro releases 0.42.0 on this release. In DTS Pro 0.42.0 Membership refuses with fixed `Membership.*` codes, and
its services return `Result<T>` or `Result`.

### Changed

- The Membership docs, the Membership examples on the access pages and the Tenancy sample pages use the codes
  `Membership.Resource.NotFound`, `Membership.NotPermitted`, `Membership.Member.Duplicate` and the others of DTS Pro
  0.42.0. Each refusal names the resource in its argument `Resource`.
- The Membership docs show the member and role services returning `Result<T>`. The tutorial, which builds a REST
  application, calls `.Value`.
- The agent skill says that Membership's services return `Result<T>` and names Membership's codes.
- DDD00059, DDD00090 and DDD00091 speak of the resource name that a refusal carries in `Resource`. The diagnostics
  keep their ids and severities.
- The board explorer and the request walkthrough on the site show the new codes.
- The Membership API reference is written again from DTS Pro 0.42.0.
- The repository moved from `DylanSnel/DDDToolkit` to `DylansTechStack/DDDToolkit` on GitHub. GitHub redirects links to
  the old repository.
- The documentation site moved to [dylanstechstack.github.io/DDDToolkit](https://dylanstechstack.github.io/DDDToolkit/).
  The help link of every diagnostic points to the new site.

## [0.41.0] - 2026-12-20

DTS Pro releases 0.41.0 on this release. In DTS Pro 0.41.0 every method of Tenancy's services that can refuse returns
`Result<T>` or `Result`.

### Changed

- The Tenancy docs and the Tenancy page of the agent skill show the services returning `Result<T>`. A handler
  implements `IResultCommandHandler<TCommand, T>` and returns the service's result. The tutorials, which build a REST
  application, call `.Value`, which throws the refusal as an `ErrorException` for the host to turn into a status code.
- The Tenancy API reference is written again from DTS Pro 0.41.0.
- `RegisterOrganization` on "Who may do what" and "How a request is checked" returns
  `new TenancyErrors.IdentityRequired()` for an anonymous sign-in.

## [0.40.0] - 2026-12-20

DTS Pro releases 0.40.0 on this release. DTS Pro has no changes of its own in 0.40.0.

### Added

- `modelBuilder.AddBffKeys()` maps the Data Protection key ring to `"Bff"."DataProtectionKeys"` (table and schema are
  arguments). Every column is fixed after the insert.
- `AddDataProtection().PersistKeysToBffTable<TContext>()` keeps the key ring in that table through
  `EntityFrameworkBffKeyRepository<TContext>`. The repository runs as scoped system work in the scope `bff`, so every
  instance of an API and every restart reads the same keys.
- `BffSessionRowAccess` also writes the policy `BFF system work keeps the keys` for the key table. The scoped system
  role gets `SELECT`, `INSERT` and `DELETE` on it. `authenticated` and `anon` get no privilege.

## [0.39.0] - 2026-12-19

DTS Pro releases 0.39.0 on this release. DTS Pro 0.39.0 targets `net10.0` and `net11.0` as well.

### Added

- Every runtime package targets `net11.0` beside `net10.0`. The `net11.0` build depends on Entity Framework Core 11,
  ASP.NET Core 11, Microsoft.Extensions 11 and Npgsql 11. The `net10.0` build keeps the 10.0 versions.
- `DylansTechStack.DDD.Abstractions` targets `netstandard2.0`, `net10.0` and `net11.0`.

### Changed

- `global.json` names the .NET 11 SDK (11.0.100). The workflows install the .NET 10 runtime beside it, and `dotnet test`
  runs every test project for `net10.0` and for `net11.0`.
- `Directory.Build.targets` sets the package versions for `net11.0`. `Directory.Packages.props` keeps the versions for
  `net10.0`.
- The examples, the samples, the benchmarks and the package consumers target `net11.0` only.

### Fixed

- The Supabase export compares an exported file without the statements that create `__EFMigrationsHistory`. Npgsql 11
  wraps them in a `DO $EFHistory$` block, so the first file of each context no longer counts as changed after a move
  to Entity Framework 11.
- `ReadOnlyCollectionConvention` adds a get-only collection as a primitive collection on Entity Framework 11.
  Entity Framework 11 no longer has `SetElementType` on the property builder.
- The refusal of a unique index reads the column names on Entity Framework 11, where the properties of an index are
  `IReadOnlyPropertyBase`.

## [0.38.0] - 2026-12-19

DTS Pro releases 0.38.0 on this release.

### Added

- `AddRateLimitCatalogue(type)` adds the limits of one `[RateLimits]` class to `RateLimitCatalogue`. A module calls it
  in its own registration for the limits of its requests.

### Changed

- `RateLimitCatalogue` holds the classes of every `AddRequestRateLimits` and `AddRateLimitCatalogue` call. A second
  call of `AddRequestRateLimits` took no classes and registered `RateLimitBehavior` twice before.

## [0.37.0] - 2026-12-19

DTS Pro releases 0.37.0 on this release. DTS Pro 0.37.0 adds an interface for each DataLoader of Tenancy.

### Changed

- The alias of a package's interface keeps its `I` when the package also asks a class of the name without the `I`.
  `ISeatByIdDataLoader<...>` beside the class `SeatByIdDataLoader<...>` gives the alias `ISeatByIdDataLoader`. Before,
  both came to the name `SeatByIdDataLoader`.
- `docs/tenancy/dataloaders.md` and the skill's Tenancy reference describe the interface of each DataLoader of DTS Pro.
  A handler takes `ISeatByIdDataLoader`.

## [0.36.0] - 2026-12-19

DTS Pro releases 0.36.0 on this release.

### Added

- `MapSupabaseBff(signInLimit:)` puts a rate limiter policy on the BFF endpoints that call Supabase Auth without an
  access token: `POST /sign-in/password`, `/sign-up`, `/passkey/options`, `/passkey/verify`, `/recover`,
  `GET /confirm` and `GET /callback`.
- `MapBff(signInLimit:)` puts the policy on `GET /callback`.
- `GET /session`, `/sign-out`, `GET /sign-in`, `/password` and the passkey management endpoints get no policy.
- `docs/bff.md` lists the endpoints under "Rate limits on the sign-in endpoints". `docs/rate-limits.md` and the skill
  show `app.MapSupabaseBff(signInLimit: HarborRateLimits.SignIn)`.

### Fixed

- A project above a module's domain project and its application project writes the alias of a package's interface,
  such as `TenancyRepositories`, once. Since 0.35.0 both projects can hold classes of `[assembly: TemplateFacade]`
  closed over the same classes. The project above then reported DDD00075 for each alias and wrote none.

## [0.35.0] - 2026-12-19

DTS Pro releases 0.35.0 on this release with the package `DylansTechStack.Pro.Tenancy.DataLoaders`.

### Added

- A class of `[assembly: TemplateFacade]` from a package that the project declaring the classes does not reference is
  written into the lowest project of the same module that references the package. A module's application project
  that references a package of DataLoaders gets `SeatByIdDataLoader` and the others, closed over the classes of the
  domain project. A project above it sees that class and gets no second one.
- `docs/tenancy/dataloaders.md` describes the DataLoaders of DTS Pro over Tenancy's services, and the skill's Tenancy
  reference names them.

## [0.34.0] - 2026-12-19

DTS Pro releases 0.34.0 on this release with `RoleAggregate.Key` and the value object `RoleKey`. The release also holds the BFF changes below.

### Added

- The Tenancy docs describe role keys (`RoleAggregate.Key`, `RoleKey`) and the refusals `Tenancy.Role.Key-Taken`
  and `Tenancy.Role.Key-Invalid` of DTS Pro.
- `[RateLimits]` marks a static class whose constants are rate limits. `[FixedWindow]`, `[SlidingWindow]` and
  `[TokenBucket]` on a constant give the limiter and its numbers. `TrustedPermits` sets the number for a caller from a
  trusted network.
- `[RateLimited(limit)]` on a request takes one permit per request that the mediator sends. A signed-in caller counts
  per user id, a caller without a sign-in per IP address, and an IPv6 address per /64 block. System work takes no
  permit.
- `AddRequestRateLimits(params Type[])` registers `RateLimitCatalogue`, `RequestRateLimiter`, `RateLimitBehavior` and
  `ConfiguredTrustedNetworks`. Configuration changes a limit under `RateLimits:<name>`, and
  `RateLimits:TrustedNetworks` lists CIDR blocks.
- The refusal `Access.RateLimited` (`ToolkitRefusals.RateLimited`) is a `ConflictError` with the argument
  `RetryAfter` in whole seconds. `DTS.DDD.Localization` has the English and the Dutch text.
- `IClientAddress` gives the IP address of the caller. `AddSupabaseJwtBearer` registers the implementation that reads
  `RemoteIpAddress`.
- `UseCatalogueLimiter(anonymous, signedIn)` on the `RateLimiterOptions` of ASP.NET Core counts each HTTP request per
  IP address or per `sub` claim, and answers 429 with `Retry-After`. `AddCatalogueLimit(limit)` adds one limit as a
  named policy for `RequireRateLimiting`, such as on the endpoints of `MapSupabaseBff()`.
- DDD00129 reports a `[RateLimited]` whose argument is no constant of a class marked `[RateLimits]`.
- The page "Rate limits" (`docs/rate-limits.md`) and a section of the agent skill.
- `MapSupabaseBff()` maps `POST {BasePath}/recover`. The endpoint sends `POST /recover` to Supabase Auth with
  `redirect_to` set to `{BasePath}/confirm` and the IP address of the browser in `ClientIpHeader`.
- `POST {BasePath}/recover` returns 202 for a known and an unknown address, also when Auth refuses the call or cannot
  be reached. An empty address returns 400 with `validation_failed`.
- `SupabaseBffOptions.IpForwardingSecretKey` takes a secret key (`sb_secret_…`) for IP forwarding on hosted
  Supabase. The option carries `[Secret]`.
- With `IpForwardingSecretKey` set, every call of the BFF to Auth that has the IP address of a browser sends the
  secret key in `apikey` and the address in `Sb-Forwarded-For`. Hosted Auth then counts its rate limits per browser.
- A call without the IP address of a browser, such as a refresh outside a request, sends `PublishableKey` and no
  `Sb-Forwarded-For`.
- `AddSupabaseBff` refuses an `IpForwardingSecretKey` that does not start with `sb_secret_`, one without
  `PublishableKey`, and the combination with `ClientIpHeader` set to `Sb-Forwarded-For`.
- `GET {BasePath}/session` returns `email` from the `email` claim and `signInMethods` from the `amr` claim of the
  access token. The endpoint reads an `amr` entry as a string or as an object with a `method`.
- `BffOptions.ApiPaths` lists the paths where a cookie that names no session gets 401. The default is empty, which
  means every path outside `BasePath`.
- `IErrorCatalog` and `[assembly: ErrorCatalog(typeof(...))]` list the errors that an assembly returns without an
  `[ErrorCode]` record. The core lists `Access.Refused`, `Access.NotOwn`, `Access.NotFound`, `Access.Role-NotAllowed`,
  `Access.NotSignedIn`, `Access.SystemOnly`, the `Validation.<Rule>` codes, `Validation.Value-Invalid` and
  `Result.NotSet`. DTS.DDD.HotChocolate lists its concurrency code.
- `[assembly: UsesError(typeof(NotFound<T>))]` names a closed generic error that an assembly creates. The new
  `ErrorUseGenerator` writes the attribute for each `new NotFound<T>(...)`, `new StateConflict<T>(...)`,
  `new NotActive<T>(...)`, `new Archived<T>(...)`, `new NotArchived<T>(...)` and `new Duplicate<T>(...)`.

### Changed

- `UseBff()` answers 401 with `{ "code": "session_not_found" }` to a request to the API whose session cookie names no
  session, for example a copy of the cookie after the sign-out or a cookie that does not decrypt. The request ran
  without a caller before. The answer expires the cookie.
- `GET {BasePath}/session` keeps the answer 200 with `signedIn: false` for such a cookie.
- `SchemaErrorCodes.For` and `ForAsync` list the errors of each `IErrorCatalog` and each `[UsesError]` next to the
  `[ErrorCode]` records. A generic error has the code of its type argument, such as `Harbor.Vessel.NotFound`. The
  JSON of `ToJson` keeps the fields `code`, `kind`, `message` and `field`.
- The `Email` of `SupabasePasswordSignIn` and `SupabaseSignUp` carries `[MaskEmail]`.

## [0.33.0] - 2026-12-19

DTS Pro releases 0.33.0 on this release.

### Changed

- Breaking: an error code has the form `Context.Type.Error`, with PascalCase parts and a `-` between two concepts in
  one part, such as `Billing.Account.NotFound` and `Tenancy.Tenant.TimeZone-NotSet`. The context is the module.
- Breaking: the generator puts the prefix in front of every `[ErrorCode]`. `[ErrorCode("Account.NotFound")]` in the
  module Billing has the code `Billing.Account.NotFound`. A code with a dot is no longer a full code.
- Breaking: the prefix of a module is its name without spaces and symbols. `SiteDiary` gives `SiteDiary`, where 0.30.0
  gave `site-diary`.
- Breaking: the generic errors have the codes `{prefix}.{name}.NotFound`, `.State`, `.NotActive`, `.Archived`,
  `.NotArchived` and `.Duplicate`. The name is the type's name without `Aggregate`, such as `Seat`.
- Breaking: the core's own codes have the new form. `access.refused` is `Access.Refused`, and so on for
  `Access.NotOwn`, `Access.NotFound`, `Access.Role-NotAllowed`, `Access.NotSignedIn` and `Access.SystemOnly`. The
  validation rules use `Validation.NotNull`, `Validation.MaximumLength` and the other rule names, and
  `Validation.Value-Invalid`. A default `Result<T>` has the code `Result.NotSet`. The resx keys of
  `DTS.DDD.Localization` follow.
- DDD00127 reports a project with `[ErrorCode]` and without a prefix. DDD00128 reports a code that starts with the
  prefix, and is an error now. The generator writes nothing for such a record.
- The hint `ddd:access.refused` of the database guards keeps its text, so guards in applied migrations still work.

### Added

- `[assembly: ErrorCodePrefix("Tenancy")]` sets the prefix of the error codes of a package that is no module. The
  generic errors read it from the assembly of their type argument.

## [0.32.0] - 2026-12-19

DTS Pro releases 0.32.0 on this release, with the Storage supporting domain.

### Added

- `IObjectStorage.GetInfoAsync` returns a `StorageObjectInfo` with the size and the content type of an object, or
  `null` for a missing object. `SupabaseStorage` reads them from the route `object/info` of Storage. An implementation
  of `IObjectStorage` outside the toolkit must add the method.
- `JpegHeader` reads the width and height of a JPEG from the start of the file, also after an EXIF segment.
  `JpegHeader.ReadLength` is 128 KiB.
- The page Supabase Storage shows the size check after an upload and the JPEG check.
- The docs and the skill describe Storage of DTS Pro: stored files with kinds, slots, usage and the sweep.

### Changed

- DDD00120 is a suggestion (`Info`) instead of a warning. The IDE still marks a handler that compares the caller's id
  with a member of the request, and the build shows no warning. An application raises it with
  `dotnet_diagnostic.DDD00120.severity = warning`.

## [0.31.0] - 2026-12-18

DTS Pro releases 0.31.0 on this release.

### Changed

- A derived class inherits `[ErrorName]`. `NotFound<Seat>` for an application class `Seat` keeps the name and prefix
  of its base class, such as `tenancy.seat-not-found`.
- `NotFound<T>`, `NotActive<T>`, `Archived<T>`, `NotArchived<T>` and `Duplicate<T>` add the argument `Id` only when
  an id is given. A refusal without an id repeats nothing that the caller sent.

## [0.30.0] - 2026-12-18

DTS Pro releases 0.30.0 on this release.

### Added

- `DTS.DDD.AspNetCore.Bff` makes the API the backend for frontend (BFF) of a web app. The API keeps the access token
  and the refresh token, and the browser gets one `HttpOnly`, `Secure`, `SameSite=Strict` cookie.
- `AddBff()`, `UseBff()` and `MapBff()` register the BFF, add the middleware before `UseAuthentication()`, and map
  `GET /bff/session`, `POST /bff/sign-out`, `GET /bff/sign-in` and `GET /bff/callback`.
- `UseBff()` hands the access token of the session to the JWT bearer scheme in `OnMessageReceived`. A request with an
  `Authorization` header skips the cookie.
- `UseBff()` refuses with 403 a cookie request without `X-CSRF: 1` or with a foreign `Origin`, a POST below `/bff`
  without `X-CSRF: 1` or an allowed `Origin` when it has no cookie, and a websocket handshake with the cookie and
  without an allowed `Origin`.
- `IBffTokenProvider` is the identity provider behind the BFF. A provider throws `BffTokenRefusedException` for a
  refused token, and the BFF then ends the session.
- `AddBffSessionStore<TStore>()` registers an optional `IBffSessionStore`. Without a store the tokens live in a cookie
  encrypted with Data Protection. `InMemoryBffSessionStore` is a store for tests.
- `BffReturnPath.IsLocal` and `BffReturnPath.Clean` hold the rule for a return path on the same host.
- `AddSupabaseBff()` and `MapSupabaseBff()` in DTS.DDD.Auth.Supabase.AspNetCore put Supabase Auth behind the BFF.
  `AddSupabaseBff()` calls `AddBff()`, and `MapSupabaseBff()` calls `MapBff()`.
- `MapSupabaseBff()` maps `POST /bff/sign-in/password`, `POST /bff/sign-up`, the passkey endpoints, `GET /bff/confirm`
  for the mail links with `token_hash`, and `POST /bff/password`. No endpoint returns a token.
- `SupabaseBffTokenProvider` throws `BffTokenRefusedException` for a 4xx answer of Auth other than 408 and 429, with a
  `SupabaseAuthException` that keeps `Status` and `AuthErrorCode` as its inner exception.
- `SupabaseBffOptions.ClientIpHeader` sends the IP address of the browser to Auth, for `GOTRUE_RATE_LIMIT_HEADER`.
- `DTS.DDD.AspNetCore.Bff.EntityFramework` implements `IBffSessionStore` on Postgres with Entity Framework.
- `modelBuilder.AddBffSessions()` maps the table `"Bff"."Sessions"` into a context. The table and the schema are
  arguments.
- `AddBffEntityFrameworkStore<TContext>()` registers `EntityFrameworkBffSessionStore<TContext>` as the scoped
  `IBffSessionStore` through `AddBffSessionStore`.
- The store encrypts the access token and the refresh token with ASP.NET Core Data Protection, under a purpose and the
  row's key.
- `RefreshAsync` refreshes under `SELECT … FOR UPDATE`, so ten parallel refreshes of one session call the provider
  once.
- `TouchAsync` writes `LastSeenAt` only when the stored value is older than `TouchInterval`, 5 minutes by default.
- The store runs as scoped system work in the scope `bff`. `BffSessionRowAccess` writes the table's policy and
  privileges for the scoped system role, and `authenticated` and `anon` get none.
- `SchemaErrorCodes.For(schema)` in DTS.DDD.HotChocolate lists the `[ErrorCode]` records of the assemblies that build
  a schema and of every assembly they reference.
- `SchemaErrorCodes.ForAsync(executors, schemaNames)` merges the lists of several schemas, such as the source schemas
  of a gateway.
- `SchemaErrorCodes.ToJson(codes)` writes `error-codes.json`: an array with `code`, `kind`, `message` and `field` per
  record. The kind is spelled as the error filter writes `extensions.kind`.
- `[ErrorCode]` puts the prefix of the module before a code without a dot. `[ErrorCode("account-not-found", ...)]` in
  `[assembly: Module("Billing")]` has the code `billing.account-not-found`.
- The prefix is the module's name in kebab case. `ErrorPrefix` on `[assembly: Module]` sets another prefix.
- DDD00127 (error) reports a code without a dot in a project that is no module.
- DDD00128 (warning) reports a full code that starts with another prefix than the module's.
- Generic errors in `DTS.DDD.Results`: `NotFound<T>`, `StateConflict<T>`, `NotActive<T>`, `Archived<T>`,
  `NotArchived<T>` and `Duplicate<T>`. Each builds its code from the prefix and the name of `T`, such as
  `billing.account-not-found`.
- `[ErrorName(name)]` sets the name of a type in these codes. `Prefix` on the attribute sets the prefix for that type.
- `ErrorNames.PrefixOf`, `NameOf` and `CodeOf` return the parts of a code for a type.

## [0.29.0] - 2026-12-18

DTS Pro releases 0.29.0 on this release.

### Added

- `[RequirementArgument]` may go on one marker once for each requirement attribute it goes with. The generator hands
  the marked member to the call of the attribute that the request carries. DDD00102 names every attribute the marker
  goes with.
- A generic permission marker without `IdOf` names the class with its type argument. DDD00081 holds the marked
  member to the id of that class. Tenancy's `[AtUnitOf<Invitation>(permission)]` goes on an `InvitationId`.
- The docs and the skill show Tenancy's `[ForTenant]` beside `[InTenant]` and `[AtUnitOf<TAggregate>(permission)]`.
  The Tenancy API reference is regenerated.

## [0.28.0] - 2026-12-18

DTS Pro releases 0.28.0 on this release.

### Added

- `FirstOr(error)` on `Result<IReadOnlyList<T>>` and `Result<IEnumerable<T>>` returns the first item, or the error for
  an empty list. A failure passes on.

## [0.27.0] - 2026-12-18

DTS Pro releases 0.27.0 on this release.

### Changed

- **Breaking.** `ICurrentUser.Id` is a `Guid` and throws `access.not-signed-in` for a caller without an id, as
  `RequireId()` did. `ICurrentUser.IdOrNull` is the `Guid?` that `Id` returned before. `RequireId()` is gone.
  Replace `user.RequireId()` with `user.Id`, and a nullable read of `user.Id` with `user.IdOrNull`. A class that
  implements `ICurrentUser` itself must rename its `Id` to `IdOrNull` and add the throwing `Id`.
- **Breaking.** The generator writes the extension properties `user.{Name}` and `user.{Name}OrNull` for an id marked
  `[UserId]`, in place of the methods `user.Require{Name}()` and `user.Find{Name}()`. The properties use a C# 14
  extension block. C# 14 is the default on .NET 10. Under an older
  `LangVersion` the generator writes no properties, and `CurrentUserIds.IdOf<T>(user)` reads the id.
- **Breaking.** `CurrentUserIds.Require<T>` and `CurrentUserIds.Find<T>` are renamed to `CurrentUserIds.IdOf<T>` and
  `CurrentUserIds.IdOrNullOf<T>`.
- DDD00120 recognises `ICurrentUser.IdOrNull` and the properties that the generator writes for `[UserId]` as the
  caller's id.
- The Webshop sample places an order with `user.CustomerIdOrNull`.
- `SKILL.md` and `CLAUDE.md` state the rule for a value that can be missing. A property `X` throws an
  `ErrorException`, and a property `XOrNull` returns `null`. A `RequireX()` or `FindX()` method is not written for such a
  value.

## [0.26.1] - 2026-12-18

DTS Pro releases 0.26.1 on this release. DTS Pro 0.26.0 was not released.

### Fixed

- Under a naming convention such as `UseSnakeCaseNamingConvention()`, the table of an owned collection takes the name
  of the aggregate and the navigation in the form of the column names, such as `order_lines`. In 0.26.0 the table
  took the name `OrderLines` in Pascal case.

## [0.26.0] - 2026-12-18

DTS Pro releases 0.26.0 on this release.

### Added

- `AddDDDToolkitSourceSchemaDefaults(schemaKind)` registers a Fusion source schema with `AddSourceSchemaDefaults()`,
  `AddDDDToolkitErrors()` and `AddDDDToolkitTypes(schemaKind)` in one call.
- `[StoredAsNumber]` on an enum keeps it as a number in the database.
- `ICurrentUser.Email` returns the `email` claim of a signed-in user's token, and null for system work and anonymous
  callers.
  A class that implements `ICurrentUser` itself must add the property, because `netstandard2.0` has no default
  interface members. `CurrentUser` implements it.
- `[UserId]` marks the application's user id beside `[EntityId<Guid>]` or `[EntityId<string>]`. The generator
  implements `IUserId<TSelf>` and writes `user.Require{Name}()` and `user.Find{Name}()` on `ICurrentUser`.
- `[Own]`, `[OrOwn]` and `[Owner]` compare an id marked `[UserId]` with the `sub` claim, with no
  `AddOwnedByCurrentUser` call.
- `ICurrentUser.Subject` and `IRowUser.Subject` return the `sub` claim as text. A row access rule reads
  `user.Subject` as the claim `sub`.
- The Webshop sample marks `CustomerId` with `[UserId]`. `CurrentCustomer`, `CustomerId.From` and the call
  `AddOwnedByCurrentUser<CustomerId, CurrentCustomer>()` are gone. The endpoints place an order with
  `user.FindCustomerId()`.
- DDD00125 reports `[UserId]` on an id that is no record struct over `Guid` or `string`. DDD00126 reports a second id
  marked `[UserId]` in one project.

### Changed

- A token whose `sub` is no uuid, such as `auth0|64f1c2`, signs the user in. `ICurrentUser.Id` is the name-based uuid
  of `SubjectIds.From(sub)`. Before, such a user had no `Id` and counted as not signed in.
- `"ddd".current_user_id()` returns the claim `ddd_user_id` for a `sub` that is no uuid. The interceptor writes that
  claim and replaces one that the token carries. Run the setup script of `PostgresRowAccess` again on a Postgres of
  your own.
- **Breaking.** `ICurrentUser` and `IRowUser` have the new member `Subject`. A class that implements one of them
  itself must add it.
- **Breaking.** `AddDDDToolkitConventions()` stores an enum as the name of its value, such as `Placed`, in a text
  column with the length of the longest name. An enum marked `[StoredAsNumber]` or `[Flags]` stays a number. A property
  with a converter or a column type of its own keeps it. A database with enums stored as numbers needs a migration
  that maps each number to its name. The examples' migrations `EnumNamesAndChildTables` show the SQL for Postgres and
  SQL Server.
- **Breaking.** `AddDDDToolkitConventions()` names the table of an owned collection after the aggregate and the
  navigation, such as `OrderLines` for `Order.Lines`. Entity Framework named it after the class, `OrderLine`. A table
  named with `ToTable` keeps that name. A database with the old names needs a migration that renames the tables and
  their keys.

## [0.25.1] - 2026-12-18

DTS Pro releases 0.25.1 on this release.

### Fixed

- DDD00120 matches DTS Pro's `CurrentTenant<TTenantId, TSeatId>` by its name and its two type parameters. The core
  analyzers name no namespace of DTS Pro, which the test `PackagesStayApartTests` of DTS Pro requires.

## [0.25.0] - 2026-12-18

DTS Pro releases 0.25.0 on this release. DTS Pro has no changes of its own in that release.

### Added

- `Result<T>.ValueOrDefault` returns the value after a success and `default` after a failure. The failure gives no
  error, so use it only where a failure needs none.
- With `AddDDDToolkitErrors()` a `[NodeResolver]` may return a `Result<T>`. `node(id:)` and `nodes(ids:)` answer the
  value of a success, and `null` with a coded GraphQL error after a failure. Before, the resolver failed with
  "Could not resolve the actual object type".
- DDD00120, a warning: `Handle` compares the caller's id (`ICurrentUser.Id`, `RequireId()`,
  `IOwnedByCurrentUser<T>.Find`, `CurrentTenant.Seat`) with a member of the request. Use `[OrOwn]`, or `[OwnOnly]` with
  `[Own]`.
- DDD00121, a warning: `Handle` of a request whose response is `Result` or `Result<T>` throws an `ErrorException`.
  Return the error record.
- DDD00122, a warning: `LoadAsync` on a GreenDonut DataLoader of `Result` values. Use `LoadRequiredAsync`.
- DDD00123, off by default: `[ExtendObjectType]` names `Query`, `Mutation` or `Subscription`. Turn it on with
  `dotnet_diagnostic.DDD00123.severity = warning` where root fields are static methods with `[Query]`.
- DDD00124, off by default: a command's name does not end in `Command`, or a query's name does not end in `Query`.
- The diagnostics table in `docs/diagnostics.md` lists DDD00111 to DDD00124.

## [0.24.0] - 2026-12-17

DTS Pro releases 0.24.0 on this release. Membership of DTS Pro answers `HoldAsync` on Postgres with a
PL/pgSQL function per resource in that release.

### Changed

- The agent skill `skills/dddtoolkit/SKILL.md` has new sections "Who the work runs as", "Who may send a request",
  "Results and errors", "Secrets and masked values", "Files" and "Attributes that an application rarely writes".
- The skill names `AddDDDToolkitNodeIds()`, `IObjectStorage`, `[Secret]`, `[Mask]`, `[MaskEmail]` and the error
  types of 0.23.0.
- The namespace table of the skill has one short row per namespace. The access facts moved to their own sections.

### Added

- `AgentSkillTests` fails when a public attribute class under `Source/` is not named in `skills/dddtoolkit`.
- `ContributedFunction` takes `Language`, `sql` or `plpgsql`. The default is `sql`. The export writes
  `LANGUAGE plpgsql` for a PL/pgSQL function and grants it like any contributed function.
- The export refuses a language other than `sql` or `plpgsql`, and an `Inlinable` function that is not `sql`.
- The Membership docs describe `<resource>_hold`, the function `HoldAsync` calls on Postgres, and
  `MembershipFilterInDatabase`.

### Fixed

- The docs append `.ToException()` where a snippet throws the result of `TenancyRefusals.Refuse`,
  `ToolkitRefusals.Refuse` or `Codes.Refuse`. These methods return an `Error` since 0.23.0, and the tutorials did not
  build.

## [0.23.0] - 2026-12-16

DTS Pro releases 0.23.0 on this release. Tenancy and Membership of DTS Pro return `Result<T>` with error records in
that release.

### Removed

- **Breaking.** `RefusalException` and `RefusalKind` are gone. Code that threw
  `new RefusalException(code, RefusalKind.Conflict, message)` throws `new SomeConflict().ToException()` with an
  `[ErrorCode]` record, or returns the record as a failed `Result<T>`.
- **Breaking.** `Errors.FromRefusal` and `IFailureLocalizer.Localize(RefusalException)` are gone.

### Changed

- **Breaking.** `ErrorException` is sealed and carries an `Error`. A thrown error reads as `exception.Error.Code`.
- **Breaking.** `ToolkitRefusals` and `RefusalReason` moved from `DTS.DDD.Exceptions` to `DTS.DDD.Access`.
- **Breaking.** `ToolkitRefusals.Refuse(code)` returns an `Error`. A caller that throws it writes
  `throw ToolkitRefusals.Refuse(code).ToException();`.
- **Breaking.** The access checks throw an `ErrorException`. `CombinedAccessCheck` catches it and reads the reasons
  with `RefusalReason.From(exception.Error)`.
- **Breaking.** `IFieldPermissions.RefusedAsync` returns `ValueTask<Error?>`.
- **Breaking.** The GraphQL enum `RefusalKind` is now `ErrorKind`, with a fifth value `UNEXPECTED`.
  `RefusalError.kind` is of type `ErrorKind`.
- **Breaking.** `RefusesAs` on an index takes an `ErrorKind`. The default stays `Conflict`, and `Unexpected` is
  refused.
- The database refusals of the EF interceptor throw an `ErrorException` with the same codes as before.
- `FailureLocalizer` fills `{Kind}` in a template with the kind of the error.

### Added

- `ErrorKind` names the five error bases: `Invalid`, `NotPermitted`, `NotFound`, `Conflict` and `Unexpected`.
- `Errors.Create(kind, code, message, arguments)` builds an error of the base for that kind.
- `Errors.KindOf(error)` and the extension `error.Kind()` return the `ErrorKind` of an error.
- `[ErrorCode]` takes `Field = "name"`. The generator adds the argument `Field` with that value to `Arguments`.

## [0.22.0] - 2026-12-16

DTS Pro releases 0.22.0 on this release with no change of its own.

### Added

- `AddDDDToolkitNodeIds()` on `IRequestExecutorBuilder` registers `IdentifierNodeIdsInterceptor`.
- The interceptor publishes every field, argument and input field over a toolkit identifier as a Relay node id. A
  `SeatId` becomes an `ID` of the node type `Seat`.
- The interceptor reads the CLR type of a field of an `[ObjectType<T>]` class too, where HotChocolate's source generator
  writes a type reference without it.
- A member that HotChocolate already publishes as `ID` keeps its configuration. An identifier whose name does not end
  in `Id` stays a scalar.

### Fixed

- The docs no longer say that the node id of a `Guid` identifier is byte for byte the node id of the bare `Guid`. The
  serializer puts a backslash in front of a colon byte of the `Guid`.

## [0.21.0] - 2026-12-15

DTS Pro releases 0.21.0 on this release with no change of its own.

### Added

- `[Mask]`, `[Mask(n)]` and `[MaskEmail]` mark a record member that `ToString()` shows in part. `[Mask(4)]` prints
  `Rhea***`, `[Mask]` keeps 3 characters, and `[MaskEmail]` prints `a***@harborworks.test`.
- `MaskAttribute` derives from `DataClassificationAttribute` with the classification `DTS:Masked`.
  `MaskEmailAttribute` has `DTS:MaskedEmail`.
- The static class `Masking` holds the two forms, `Masking.Start` and `Masking.Email`.
- The generator of `[Secret]` writes `PrintMembers` for a `partial record` with `[Mask]` or `[MaskEmail]` too.
  `[Secret]` wins over a mask on the same member.
- `SetDDDToolkitRedactors` on the builder of `AddRedaction` registers `SecretRedactor` (`***`), `MaskRedactor` and
  `EmailMaskRedactor`. A `[LoggerMessage]` with `[LogProperties]` then writes the same text as `ToString()`.
  `MaskRedactor` keeps 3 characters by default, and `SetDDDToolkitRedactors(keep: n)` changes the number.
- `DylansTechStack.DDD` depends on `Microsoft.Extensions.Compliance.Redaction`.

## [0.20.0] - 2026-12-15

DTS Pro releases 0.20.0 on this release with no change of its own.

### Added

- New package `DylansTechStack.DDD.Storage` with `IObjectStorage`: `CreateUploadUrlAsync`, `SignUrlsAsync`,
  `ReadStartAsync`, `CopyAsync` and `DeleteAsync`. The package has no dependencies.
- `ObjectStorageException` is the base of every refusal of an `IObjectStorage`, with `Status` and `Code`.

### Changed

- `StorageObject`, `SignedUpload` and `PngHeader` move to `DylansTechStack.DDD.Storage`. Their namespace is
  `DTS.DDD.Storage` instead of `DTS.DDD.Storage.Supabase`.
- `SupabaseStorage` implements `IObjectStorage`. `AddSupabaseStorage` also registers the instance as `IObjectStorage`.
- `SupabaseStorageException` derives from `ObjectStorageException`.

## [0.19.0] - 2026-12-15

DTS Pro releases 0.19.0 on this release with no change of its own.

### Added

- `SupabaseStorage.CopyAsync` copies an object, also into another bucket. With `overwrite` the copy replaces an
  object at the destination. The method returns `false` when Storage has no object at the source.
- The page [Supabase Storage](docs/supabase-storage.md) uploads to a path of its own and copies the checked file to
  the path that the aggregate keeps. A refused upload leaves the old object as it was.

## [0.18.0] - 2026-12-15

### Added

- `[Secret]` marks a positional parameter, a property or a field whose value must not appear in a log.
- The generator writes `PrintMembers` for a `partial record` with a member marked `[Secret]`. `ToString()` prints
  `***` for the value of the marked member.
- The generator writes nothing for a record that declares `ToString()` or `PrintMembers` itself.
- A record with a marked member that is not `partial` gets DDD00005.
- `SecretAttribute` derives from `DataClassificationAttribute` with the classification `DTS:Secret`. A
  `[LoggerMessage]` with `[LogProperties]` writes `<omitted>` for the marked property.
- `DylansTechStack.DDD.Abstractions` depends on `Microsoft.Extensions.Compliance.Abstractions` 10.0.0 or later.
- `BearerToken.Token` has `[Secret]`.
- The docs have a page on secrets in logs (`docs/secrets.md`).

## [0.17.0] - 2026-12-15

DTS Pro releases invitation decline, preview and reissue in Tenancy as 0.17.0 on this release.

### Added

- New package `DylansTechStack.DDD.Storage.Supabase`. `SupabaseStorage` calls Supabase Storage with the project's
  secret key. `CreateUploadUrlAsync` signs an upload URL, `SignUrlsAsync` signs read URLs with one request per bucket,
  `ReadStartAsync` reads the first bytes of an object with a range request, and `DeleteAsync` deletes an object.
- `StorageObject` names a bucket and a path, and checks the rules of both. `ToString()` writes `bucket/path`.
- `PngHeader.TryRead` reads the width and height of a PNG from its first 24 bytes.
- `AddSupabaseStorage` registers the client and checks the address and the key at start-up.
- New page [Supabase Storage](docs/supabase-storage.md).
- The Tenancy docs describe `InvitationService.DeclineAsync`, `PreviewAsync`, `ReissueAsync` and
  `ListAsync(includeClosed)` of DTS Pro. `docs/tenancy/invitations.md` has a section on previewing, declining and
  sending an invitation again.
- The Tenancy refusal table lists `tenancy.invitation-declined`, and the API reference lists `InvitationPreview` and
  `InvitationPreviewState`.

## [0.16.0] - 2026-12-14

No change to the code of DTS.DDD. DTS Pro releases a breaking change to `CurrentTenant` of Tenancy as 0.16.0 on this
release.

### Changed

- The Tenancy docs read the tenant and the seat as `access.CurrentTenant.Id` and `access.CurrentTenant.Seat`. Both
  throw the caller's refusal outside a tenant.
- The Tenancy docs use `IdOrNull` and `SeatOrNull` where work outside a tenant is valid.
- The Tenancy docs read `IsSystem`, `SeatKind` and `InOrganization` from `access.CurrentTenant`.
- The Tenancy API reference drops `Require()`, `RequireSeat()`, `TenantInScope` and `SeatInScope`.

## [0.15.0] - 2026-12-12

No change to the code. DTS Pro releases tenant domains as 0.15.0 on this release.

### Added

- The Tenancy docs have a page on tenant domains (`docs/tenancy/domains.md`): adding a mail domain, verifying it with a
  DNS TXT record, enforcing SSO and reading the login policy of an address.
- The Tenancy API reference lists `TenantDomainAggregate`, `TenantDomainService`, `ITenantDomainRepository` and their
  registration.

## [0.14.0] - 2026-12-12

No change to the code. DTS Pro releases `OrganizationService.ListAllUnitsAsync` as 0.14.0 on this release.

### Changed

- The Tenancy docs describe `OrganizationService.ListAllUnitsAsync` of DTS Pro: the overview's table of choices,
  "Who may do what" and the API reference.

## [0.13.1] - 2026-12-08

No change to the code. The page "How a request is checked" and its walk-through show the newest access file of
the DTS Pro sample (`20261208172908_access.tenants.ddd.sql`). DTS Pro releases its 0.13 work as 0.13.1 on this
release, because its release checks that `core/` is the core's tag of the same version.

## [0.13.0] - 2026-12-08

No change to the code. The docs describe DTS Pro 0.13.0: roles, units, grants, the grant preview, permission
holders and the invited seat of an invitation. DTS Pro 0.13.0 is built on this release, so the core and DTS Pro keep the
same version.

## [0.12.3] - 2026-12-08

### Fixed

- A field of a type class (`[ObjectType<T>]`) whose resolver returns `Result<T>` or `Result` now has the type of its value
  in the schema. HotChocolate's source generator writes the type of such a field as a `FactoryTypeReference`, and
  `ResultFieldsInterceptor` skipped that reference. The schema then showed the members of `Result<T>`.
- A failure of a synchronous resolver of a type class becomes a coded GraphQL error. The generator gave such a resolver a
  pure resolver, whose context throws `NotSupportedException` on `ReportError`. The interceptor now removes the pure
  resolver of a field that returns a result.

## [0.12.2] - 2026-12-08

No change to the code. DTS Pro 0.12.2 is built on this release, so the core and DTS Pro keep the same version.

## [0.12.1] - 2026-12-08

No change to the code. DTS Pro 0.12.1 is built on this release, so the core and DTS Pro keep the same version.

## [0.12.0] - 2026-12-07

No change to the code. DTS Pro 0.12.0 is built on this release, so the core and DTS Pro keep the same version.

## [0.11.1] - 2026-12-07

### Changed

- `FailureErrorFilter` turns an `InvalidValueObjectException`, an `InvalidError` with failures or an
  `InvariantViolationException` into one GraphQL error instead of one error per failure.
- The error has the code, message, arguments and `field` (or `entity` and `entityId`) of the first failure.
- The new extension `failures` lists every `ValidationError`, each with `code`, `message`, `field` and `arguments`.
- The new extension `violations` lists every `InvariantViolation`, each with `code`, `message`, `entity`,
  `entityId` and `arguments`.
- A client that read `errors[1]` for the second failure reads `extensions.failures[1]` instead.

### Fixed

- A Fusion gateway kept one error per path, so a client behind the gateway received only the last failure of an
  invalid value. The one error of `FailureErrorFilter` now reaches the client with every failure.

- `[ErrorCode]` on a record that derives from `InvalidError` no longer puts `Failures` in `Arguments`. A GraphQL client
  received the type name `DTS.DDD.Validation.ValidationError[]` as the argument `Failures`.

## [0.11.0] - 2026-12-07

### Added

- Validation rules in a nested `Validator` of a value object, without FluentValidation. The rules are
  `DTS.DDD.Validation.Rules<T>` with `RuleFor`, `RuleForEach`, `When` and `Unless`, and the extension methods of
  `RuleChainExtensions`: `NotNull`, `NotEmpty`, `Length`, `Matches`, `EmailAddress`, the comparisons, `IsInEnum`,
  `Must` and `WithError`.
- `ValidatorGenerator` writes each rule as an `if` statement in a static `Validator.Check` and overrides both
  `Validate` methods of the value object. The generator writes nothing in a project that references
  `DTS.DDD.FluentValidation`.
- Each rule fails with a `ValidationError` that has a standard code, such as `ddd.not-empty`, and its arguments, such
  as `MaxLength`. `WithError(x => new SomeError(...))` gives the failure the code, the message and the arguments of an
  `[ErrorCode]` record that derives from `InvalidError`.
- A property that holds another value object adds that value object's failures, with the property name as a prefix.
- English and Dutch texts for the codes of the rules in `FailureMessages.resx`.
- `ValueObject.CollectsFailuresOnlyWhenInvalid`. When it is `true`, the base skips the `ValidationErrorBuilder` for a
  valid value. The rule generator sets it, so validating a valid value allocates nothing.
- DDD00115 to DDD00119 for rules the generator cannot copy into `Check`.

## [0.10.0] - 2026-11-24

### Added

- `[ErrorCode(code, message)]` on a `partial record` that derives from `Error`. The generator writes `Code`,
  `Message` and `Arguments` from the attribute and the properties of the record. `Message` fills the placeholders with
  the invariant culture.
- `Error` and its five kinds have a protected constructor without parameters, and `Code`, `Message` and `Arguments`
  are `virtual`. `Error.ArgumentsFrom` builds arguments whose names are matched without regard to case.
- DDD00112: `[ErrorCode]` is on a type that is no record class deriving from `Error`.
- DDD00113: a placeholder in the message of `[ErrorCode]` names no property of the record.
- DDD00114: two error records of an assembly have the same code.

## [0.9.0] - 2026-11-22

### Added

- `AddDDDToolkitTypes(schemaKind: ...)`. A mark by name, `[GraphQLSchema(name)]`, compares with the schema's kind, which is
  its name unless the host gives one. An operator schema per module, each of the kind `operator`, shares one mark.

## [0.8.0] - 2026-11-22

### Added

- `[GraphQLSchema(name)]` with a name only. The methods of the class carry HotChocolate's `[Query]`, `[Mutation]` or
  `[Subscription]`, and `SchemaFieldsInterceptor` removes them from every schema but the one named. An application
  may derive an attribute of its own: `public sealed class OperatorSchemaAttribute() : GraphQLSchemaAttribute("operator");`.
  `AddDDDToolkitTypes()` adds the interceptor.

### Changed

- `GraphQLSchemaAttribute` is no longer sealed, and its `Operation` is an `OperationType?`: null for a mark by name
  only. The form with an operation type works as before.

## [0.7.0] - 2026-11-22

### Changed

- A failed `Result` or `Result<T>` of a GraphQL field is reported as an error without a throw. The field answers
  null and the response has the same coded error as before, with `code`, `kind`, `field` and `arguments`. Before
  0.7.0 the formatter threw an `ErrorException` for every failure.

## [0.6.0] - 2026-11-22
 change to the code of the packages.

### Changed

- The docs and the skill name DTS Pro's packages by their new ids, `DylansTechStack.Pro.Tenancy`,
  `DylansTechStack.Pro.Membership` and the others, as in DTS Pro 0.6.0.

## [0.5.0] - 2026-11-22

### Changed

- `AggregateRoot.Version` is marked `[Bookkeeping]`. A GraphQL type that binds its fields by convention no longer
  shows `version`. A type that takes an expected version shows it with a resolver in its type class:
  `GetVersion([Parent] Order order) => order.Version`.

## [0.4.0] - 2026-11-22

### Added

- `OutboxOptions.DoNotPublishUnlessMapped<TDomainEvent>()` and `IntegrationEventMap.DoNotPublishUnlessMapped<TDomainEvent>()`
  keep a domain event off the sinks until a `PublishAs` or `PublishWith` maps it. The mapping can be registered
  before or after the call. A second call for the same event is allowed.

### Changed

- `IntegrationEventMap.IsMapped` also returns `true` for an event kept inside with `DoNotPublishUnlessMapped`.
- The Tenancy docs describe DTS Pro 0.4.0. `AddTenancyDomainEvents()` uses `DoNotPublishUnlessMapped`, so a mapping of
  a Tenancy event can come before or after it. The docs map Tenancy's events with an `IOutboundIntegrationEvent` class
  in place of a `PublishAs` lambda.

## [0.3.0] - 2026-11-21

No change to the code of the packages.

### Changed

- The Tenancy docs say that `SeatAdded` carries the seat's identity, as in DTS Pro 0.3.0, and what a module can do
  with it.

## [0.2.0] - 2026-11-20

No change to the code of the packages. The docs and the messages follow the names of DTS Pro 0.2.0.

### Changed

- The docs, the skill and the diagnostics' examples name Tenancy's and Membership's domain services `TenantService`,
  `SeatService`, `MemberService` and so on. They were `TenantManager`, `SeatManager` and `MemberManager`.
- The docs name the ports repositories: `ITenancyRepositories` with a repository per aggregate (`ITenantRepository`,
  `ISeatRepository`, ...) and `ITenancyUnitOfWork`, `IInvitationRepository`, `IMemberRepository`. They were
  `ITenancyStore`, `IInvitationStore` and `IMemberStore`. The pages on the Tenancy sample name its ports `IProjectRepository` and
  `IInspectionRepository`.
- The reference pages `docs/tenancy/reference/managers.md` and `docs/membership/reference/managers.md` are now
  `services.md`.

## [0.1.5] - 2026-11-20

### Added

- **Results.** `Result` and `Result<T>` in `DTS.DDD.Results`: a struct with a value or an `Error`. A value and an error
  convert to a result, and `Map`, `Bind`, `Ensure`, `Tap`, `TapError`, `Match`, `TryGetValue` and `ThrowIfFailure`
  combine and read it. See `docs/results.md`.
  - Five error records: `InvalidError` (with `Failures`, one per input), `NotPermittedError`, `NotFoundError`,
    `ConflictError` and `UnexpectedError`. An application derives its own errors from them.
  - `default(Result<T>)` is a failure with the code `ddd.result-not-set`.
- **Results in the mediator.** A request whose response is a `Result` or `Result<T>` gets a `RefusalException` or an
  `InvalidValueObjectException` thrown in its pipeline as a failed result, by the refusal's kind. A refused access
  check does not run the handler. A request with another response throws as before.
  - Every failure is logged as `<request> gave <error type> <code>`, without the message and the arguments.
    `AddDDDToolkitResultLogging(options => options.Level<TError>(level))` sets the level per error type. The defaults:
    `UnexpectedError` at Error, `NotPermittedError` at Warning, the rest at Information.
- **Results in GraphQL.** With `AddDDDToolkitErrors()` a resolver may return a `Result<T>`, also in a `Task` or
  `ValueTask`. The field has the type of `T`, a field of a `Result` is a `Boolean`, and a failure is a coded GraphQL
  error with `kind` (`INVALID`, `NOT_PERMITTED`, `NOT_FOUND`, `CONFLICT` or `UNEXPECTED`), `field` and `arguments`.
- Short interfaces for requests that answer a result: `IResultCommand<T>`, `IResultCommand`, `IResultQuery<T>` and their
  handlers `IResultCommandHandler<TCommand, T>`, `IResultCommandHandler<TCommand>` and `IResultQueryHandler<TQuery, T>`.
- `IFailureLocalizer.Localize(Error)`, which `DTS.DDD.Localization` fills from the error's code and arguments.
- **DDD00111**: a call that returns a `Result` and stands as a statement of its own, directly or awaited, is an error.

### Changed

- `ValidationError.UnspecifiedCode`, the code of a `Validate()` that says no without a reason, is `ddd.value-invalid`
  instead of `Unspecified`. The translations in `DTS.DDD.Localization` use the new key.
- In GraphQL a class of a package that names itself with `[DisplayName]`, such as Tenancy's `SeatOverview`, shows no
  methods as fields, as an entity or a value object does.
- Code in a namespace under `DTS.DDD` sees the new namespace `DTS.DDD.Results` before ASP.NET Core's static class
  `Results`. Such code writes `Microsoft.AspNetCore.Http.Results.Ok(...)` in full. Code in other namespaces is not affected.

## [0.1.4] - 2026-11-20

### Changed

- The Tenancy docs describe `app.UseTenantSelection()` of the new DTS Pro package `DylansTechStack.Tenancy.AspNetCore`:
  `tenancy/postgres.md`, `how-a-request-is-checked.md`, `tenancy/sample/design-choices.md` and `Examples/README.md`.

## [0.1.3] - 2026-11-20

### Added

- **Implicit conversions for single value objects.** Every `[SingleValueObject<T>]` converts to and from its value, and
  a value converts to its always-valid twin, which validates and throws `InvalidValueObjectException` for an invalid
  value. On by default. The MSBuild property `DDD_ImplicitConversions` set to `false` turns them off.
  - The conversion from the value to the plain record does not validate.
  - A record that declares a conversion operator of its own gets none from the generator on the record.
  - A value of an interface type or `object` gets no conversion.

## [0.1.2] - 2026-11-19

### Changed

- The Tenancy docs describe `tenancy.seats.invite`, the permission to invite people into the organization, which DTS Pro
  0.1.2 adds: `tenancy/roles-and-permissions.md`, `tenancy/invitations.md`, `tenancy/postgres.md`, the sample pages and
  `tenancy/reference/catalogue.md` and `managers.md`.
- `how-a-request-is-checked.md` shows the sample's newest access files of Tenants and Projects.

## [0.1.1] - 2026-11-19

No change to the packages. DTS Pro 0.1.1 depends on the core packages of the same version, so the core is released
at 0.1.1 too.

### Changed

- `DDDToolkit.slnx` groups the projects in solution folders per package family.

## [0.1.0] - 2026-11-18

### Added

#### Core

- **The toolkit's own mediator for notifications.** New in 0.1.0. It replaces the `Temp.DDDToolkit.Mediator`
  package and depends on no mediator library.
  - The interfaces are in `DylansTechStack.DDD.Abstractions`, in the namespace `DTS.DDD.Mediator`, for .NET 10:
    `INotification`, `INotificationHandler<TNotification>`, `IPublisher`, `INotificationBehavior<TNotification>` and
    `NotificationHandlerDelegate<TNotification>`. Their names and signatures are Mediator's.
  - The core package implements them. `IPublisher` is scoped and resolves every handler and behavior from its scope.
    `services.AddNotificationHandler<TNotification, THandler>()` registers a handler, `services.AddNotificationBehavior(type)`
    a behavior, and `services.AddDDDToolkitMediator()` the publisher alone.
  - A notification is published by its runtime type. The handlers of that type, of its base classes and of its
    interfaces run once each, one after another, in registration order. The first exception propagates. A
    notification without a handler is published to nobody.
  - A behavior runs around each handler call and is resolved for the type the handler is declared for. An open
    generic behavior with a constraint applies to the types that meet it. The behavior registered first is the
    outermost.
  - The core generator writes `Add{Module}Handlers()` into every project with a handler, internal handlers and closed
    generic events of a package included, such as `INotificationHandler<MemberJoined<PlayerId>>`. The
    generics are closed when the project compiles, so a dispatch calls no handler through reflection. The method calls
    the registrations of the module's other projects that the project references.

  See [Dispatching with the toolkit's mediator](docs/event-delivery.md#dispatching-with-the-toolkits-mediator) and
  [Notification behaviors](docs/event-delivery.md#notification-behaviors).

- **Requests, commands and queries on the toolkit's mediator.** New in 0.1.0. The Mediator library leaves the
  repository, and no package or sample references it.
  - `DylansTechStack.DDD.Abstractions` declares the messages, the handlers and the pipeline in `DTS.DDD.Mediator`, for
    .NET 10, with Mediator 3.0's names and signatures: `IMessage`, `IRequest<T>`, `ICommand<T>`, `IQuery<T>`, the stream
    kinds `IStreamRequest<T>`, `IStreamCommand<T>` and `IStreamQuery<T>`, a handler interface for each, `ISender`,
    `IMediator`, `IPipelineBehavior<TMessage, TResponse>`, `IStreamPipelineBehavior<TMessage, TResponse>`, their
    delegates, `Unit`, `MissingMessageHandlerException` and `InvalidMessageException`. Code written for Mediator changes
    only its `using`. `INotification` derives from `IMessage`, as in Mediator.
  - The core package implements them. `ISender` and `IMediator` are one scoped object. A message is sent to the one
    handler of its exact runtime type, as in Mediator. A handler of a base type or an interface does not handle it. A
    message without a handler throws `MissingMessageHandlerException`, which names its type.
  - `services.AddCommandHandler<TCommand, TResponse, THandler>()` and its siblings for requests, queries and the stream
    kinds register a handler, scoped. A second handler of one message throws and names both handlers.
  - `services.AddPipelineBehavior(type)` and `services.AddStreamPipelineBehavior(type)` register a behavior. An open
    behavior runs around every message that meets its constraints, and a closed one around its own message. The
    behavior registered first is the outermost.
  - The generated `Add{Module}Handlers()` registers a project's request handlers beside its notification handlers.
    A response type keeps its `?`, so a query declared `IQuery<Invoice?>` is registered with `Invoice?`.
  - Left out from Mediator: `MessagePreProcessor`, `MessagePostProcessor`, `MessageExceptionHandler` and
    `INotificationPublisher`. A pipeline behavior does the work of the first three.

  See [Sending requests](docs/event-delivery.md#sending-requests).

- **DDD00110: a request, a command or a query has one handler.** New in 0.1.0. The generator reports the second handler
  of one message in a project, by file and position, and the registration keeps the first. See
  [DDD00110](docs/diagnostics.md#ddd00110).

- **Three marks for the classes an API returns, in `DDDToolkit.Abstractions.Attributes`.** New in 3.2.0-preview.14.
  - `[PersonalData]` marks a stored member that holds data about a person that no reader of the object needs, such as
    an account id.
  - `[Bookkeeping]` marks a stored member that a package keeps for its own work.
  - `[DisplayName("Placement")]` gives a class the type name that every API layer uses. The name has no spaces.

  Each API layer decides what it does with a mark. `DDDToolkit.HotChocolate` reads all three
  ([Binding fields by convention](docs/graphql.md#binding-fields-by-convention)). `[Internal]` keeps its meaning. It
  marks a member that is never stored or serialized. `DisplayNameAttribute` shares its simple name with
  `System.ComponentModel.DisplayNameAttribute`, so a file that imports both namespaces needs an alias.

  Preview.14 had a fourth mark, `[assembly: ToolkitPackage]`. Preview.15 removes it. The packages' plain classes with
  methods are entities and implement `IEntity` instead.

- **Several permission markers on one request.** The generator combines the calls of all permission markers on a
  request with `AccessRequirement.All`, in the order they are written. The calls of the request's own requirement
  attributes come first. Two markers of the same kind are allowed, such as two boards or two units.
  - Attaching an asset to a board:
    `AttachAssetCommand([OnResource(BoardPermissions.Edit)] BoardId Board, [OnResource(AssetPermissions.Use)] AssetId Asset)`.
  - Moving a seat between two units: `[AtUnit(permission)]` on both units.
  - Moving a project to another unit: `[OnResource(permission)]` on the project and `[AtUnit(permission)]` on the unit.

  Each `MemberAccess.On` call checks its own resource. A refusal contains the refusal codes of the resource that
  failed. The check keeps a hold on each resource. See
  [Where the permission is held](docs/access-requirements.md#where-the-permission-is-held).
- **A permission marker on a collection of ids: `EachMethod` on `[PermissionMarker]`.** New in 3.2.0-preview.13. A
  package names the method for a member that is a collection of ids. The generator then holds the collection's element
  to `IdOf` (DDD00081) and writes that method with the permission and the collection. A marker argument beside such a
  marker, or `[OrOwn]` paired with it, is DDD00109. Membership's `[OnResource]` names `MemberAccess.OnEach`.
- **`[ExpectedVersion<TResource>]` and `[OrOwn<TResource>]`.** The type argument is the aggregate root of the id on an
  `[OnResource]` member, for example `Board` for a `BoardId`. `[ExpectedVersion<Board>]` passes the version to the call
  of the marker on the `BoardId`. `[OrOwn<Board>]` makes the caller's own an alternative to that marker's permission
  only. A request with markers on two kinds of resource needs the generic form. A package declares a generic marker
  argument with `[PermissionMarkerArgument]`, the same way as the bare one.
- **New cases in the diagnostics of permission markers.**
  - DDD00080: a marker without a permission, and an `[ExpectedVersion]` or `[ExpectedVersion<TResource>]` that
    matches no marker or more than one.
  - DDD00085: a bare `[OrOwn]` beside two permissions, an `[OrOwn<TResource>]` for a class that no marker is on, and
    an `[OrOwn]` beside two permissions of the same kind.
  - DDD00092: `[AtUnit(permission)]` on a permission constant.
  - DDD00093: an `[OnResource(permission)]` whose permission is declared on another resource only.
  - DDD00104: a permission marker beside `[Operator]`.
  - DDD00081, DDD00084 and DDD00096 check each marker and each pair separately.

- **An id makes a new one of itself: `TId.Create()`.** Ids are made in code before the save, never by the database,
  so a change and every event of it know the id from the start. Every id the generator writes over a `Guid`, declared
  with `[EntityId<Guid>]`, asked for by `[AggregateRoot<Guid>]` or written by a package's switch, gets `Create()`,
  which makes what `CreateSequential()` makes, and implements the new `ICreatableEntityId<TSelf>` with it, so code
  that is generic over ids makes one with `TId.Create()`. A `Create()` the id declares in its partial declaration
  wins and the generator writes none; an id over a `long`, an `int` or a `string` gets one only that way, and is
  given the interface with it. `DDDToolkit.Abstractions` ships a `net10.0` build beside the `netstandard2.0` one,
  which carries the interface; a project that sees it gets it implemented. See
  [Creating identifiers](docs/identifiers.md#creating-identifiers).
- **A package says it makes the ids of its classes, and DDD00067 asks the application's ids for a `Create()`.**
  `[AggregateRootTemplate(..., CreatesIds = true)]` and `[EntityTemplate(..., CreatesIds = true)]` mark a template
  whose package makes the ids of new classes itself, as Tenancy's do. A class declared with such a template over an
  id that cannot make a new one is DDD00067, an error, on the class where it names the id; for a class a package's
  switch writes, on the id, or on the switch when the id is another project's. The message says what the id lacks
  and what to write: a `Create()` in the partial declaration of an `[EntityId<T>]`, with an example for its key type
  (a snowflake or a HiLo block for a `long`, a HiLo block for an `int`); the `Create()` and `ICreatableEntityId<T>`
  for an id written by hand, which no generator completes; the interface alone for one with a `Create()`; or, for an
  id of a project that does not target `net10.0`, that project's target. Its code fix adds what is missing to the
  id's declaration, wherever in the solution it is: a `Create()` that throws until its body is written, the
  interface, or both. The class is generated all the same. The registrations and the classes `[TemplateFacade]` asks
  for, whose type parameters ask for `ICreatableEntityId<T>`, are not written for it and report nothing, so nothing
  fails in generated code. Where the template does not say so, they report it themselves, DDD00050 and DDD00065. No
  other id needs a `Create()`. See
  [A package that makes the ids of its classes](docs/writing-a-supporting-domain.md#ids-the-package-creates).
- **A package's switch writes the classes an application adds nothing to, and their ids.** A package marks an
  assembly attribute of its own `[TemplateDefaults(typeof(SubscriptionAttribute<>), ...)]`, and an application that
  writes it, `[assembly: GenerateBillingClasses]`, gets a class of each template it declares none of, called after
  the template's noun and declared with the template, and an `[EntityId<Guid>]` for each id no type of its name
  stands for, published with `[ModuleContract]`; both public, in the project's `RootNamespace`, each documented as
  written by the switch, with how to declare it yourself. Nothing is written without the switch, and a class or an
  id the project declares, or a project of its module that it references, wins: the switch writes the rest around
  it, takes an id it finds by name, and binds a class of the project's own declared over an id only the switch
  writes. `IdsOnly = true` makes a switch for the ids alone, for a module's contracts project. A generator never
  sees another's output, so the shared providers hand the written classes and ids on beside the declared ones:
  they get their base class, converters, registrations and the classes `[TemplateFacade]` asks for from the
  toolkit's generators that write those, in a project of one and in a module split by layer. A template of
  another package that names a written id as a later type argument is closed over it too: a Membership member
  class over the `SeatId` Tenancy's switch writes gets its registrations and its member list, and a
  `[ResourceAccessContract]` keyed by a written id, and a rule that asks it, are written over that id. Generators that are
  not the toolkit's, HotChocolate's say, see what a switch wrote from the project above only, and code outside the
  root namespace imports it with a `global using`. DDD00066 reports, once, on the switch, a class or an id it
  cannot write: a type or a namespace of the class's name (a class of the project's own becomes the package's
  with the template), a type of the id's name that is no id, an id of one name found twice, or one the generator
  writes for an `[AggregateRoot<Guid>]` of that name. A class that takes from one kept out is kept out with it, no
  id is written for either, and the registrations and the classes `[TemplateFacade]` asks for are left out without
  reporting it missing.
  See [What the application should not have to write](docs/writing-a-supporting-domain.md#code-the-package-writes-for-the-application).

- **Supporting domains.** A package can ship an abstract generic parent for aggregate roots
  (`[AggregateRootBase]`) or child entities (`[EntityBase]`), and an attribute of its own, marked
  `[AggregateRootTemplate]` or `[EntityTemplate]`, that an application declares its class with:
  `[Subscription<SubscriptionId>] partial class ShopSubscription`. The generator writes the base class, closed
  over the application's own ids, and the parent's invariants, seam and child entities are checked together with
  the class's own, parent first, so an application extends a package's aggregate without losing its rules.
  `[TemplateArgument]` fills a further type parameter of the parent from the class declared with another
  template, in the project or in one it references, such as the subscription's id or the application's own
  invoice line class. A parent's `[KeyPart]`s join the key in front of the class's own. See
  [Writing your own supporting domain](docs/writing-a-supporting-domain.md). The toolkit's own supporting
  domains ship as `DDDToolkit.Supporting.*`, starting with [Tenancy](docs/tenancy/overview.md), described under Tenancy
  below.
- DDD00042 to DDD00048 report a parent or a template that cannot be generated, a template over a raw
  value instead of an id, a template argument no class or several classes provide, a class a template
  takes that does not meet the parent's constraints, and a class declared more than one way.
- DDD00053 reports a type argument a template supplies that does not meet the parent's constraints, most often
  an id declared as a record class for a parent that says `where TId : struct`. It is reported on the class
  declared with the template, and on every class that takes the id, rather than as a compile error inside
  generated code.
- **Registrations closed over the application's classes.** A package marks a generic registration method
  `[TemplateRegistration]` and its type parameters `[TemplateType]`, names the declaring type in
  `[assembly: TemplateRegistrations]`, and every project that declares a class with one of its templates
  gets an internal wrapper closed over its classes: `modelBuilder.AddSubscriptions()` instead of six type
  arguments. Type parameters without a template stay open, and default values are kept. DDD00049 reports a
  template the registration needs and nobody declared, once for the project, naming every registration that
  needs it, and not at all where DDD00044 says it already of a class whose parent takes from that template;
  DDD00050 reports a class, or an id, that does not meet the method's constraints, once however many of the
  package's registrations refuse it. See
  [A registration closed over your classes](docs/writing-a-supporting-domain.md#a-registration-closed-over-your-classes).
- **A registration takes every type argument of a template.** A template may have more type arguments than
  the id, such as what an application identifies an author by in `[Comment<CommentId, StaffId>]`, and
  `[TemplateType(typeof(CommentAttribute<,>), Argument = 1)]` hands the second one to a registration, and so
  on. A method that takes the class takes them all, or its wrapper does not compile: a type argument left open
  could not be closed over a class that is its parent over exactly the types it was declared with, and the
  generator writes such a wrapper as the package declares it, for the package's own tests to fail on. DDD00050 reports
  a later type argument that misses a constraint of the method. See
  [A template with more than one type argument](docs/writing-a-supporting-domain.md#a-template-with-more-than-one-type-argument).
- **A template says more than its parent takes, and a registration is named after it.** A template attribute
  may have more type arguments than its parent has type parameters: those are the template's own, such as the
  aggregate a class belongs to in `[Discount<InvoiceDiscountId, ShopInvoice>]`. A registration takes one by
  position, and with `IdOfArgument = true` on its `[TemplateType]` the id of the entity or aggregate root it
  names, read from how that class is declared, the id generated for a class over a raw value included.
  `[TemplateRegistration(Name = "Add{TOwner}Discounts")]` says what the wrapper is called, with the name of the
  type that fills a type parameter where the braces are: the application calls
  `modelBuilder.AddShopInvoiceDiscounts()`, with one class of the template and with several, so a second
  class changes no call. Classes whose registrations would be called the same are DDD00045, reported once, on
  the class to fix: one the type the registrations are named after holds no property of, or the one declared
  last. DDD00050
  reports a type argument whose id is taken and that is no entity, a child entity named where the
  registration asks for an aggregate root, and a type a registration is named after that has no name. See
  [A registration named after what it is for](docs/writing-a-supporting-domain.md#naming-a-registration).
- **A template declared more than once.** A package marks a template an application declares once per thing
  it has, the comments on a subscription and the comments on an invoice, with `AllowSeveral = true` on
  `[AggregateRootTemplate]` or `[EntityTemplate]`. A project with several such classes gets each registration
  once per class, named after the class, `AddCommentsForShopInvoiceComment()`; with one class the registration
  keeps the method's name, unless the method says what its registration is called. For a template that does
  not say so, a second class is DDD00045. So are two templates of one method that each have several classes,
  and two classes of one name, and the message says what to do about each. See
  [A template declared more than once](docs/writing-a-supporting-domain.md#a-template-declared-more-than-once).
- **A class closed over the application's classes: `[TemplateFacade]`.** A package names a generic class of its own
  in `[assembly: TemplateFacade(typeof(SeatManager<,,,,,,,,>))]`, with `[TemplateType]` on every type parameter. The
  project that declares the application's classes with the package's templates gets a class in the global namespace.
  It has the package's class's name without the type parameters, and derives from the package's class closed over
  the application's classes. C# tells the two apart by their type parameters, so that project and every project that
  references it write `SeatManager` with no type argument. C# finds a nested type and a static member through a
  derived class, so `SeatManager.SeatOverview` is the package's own type. What the application gets follows the
  package's class:
  - A class that is not abstract gets a sealed class with each of its public constructors, which the container makes.
    A type parameter of a `[TemplateRegistration]` method marked `[TemplateFacade(typeof(...))]` is filled with that
    class: the project's own, or the one a project of its module below it has. So the registration registers the
    class the application's code takes. Where there is none, the type parameter is filled with the package's class
    itself. Tenancy's managers and its access manager are written this way.
  - A record that is not sealed gets a sealed record with each of its public constructors. The application writes
    `new TenantToProvision(...)` with no type argument.
  - An abstract class with a protected constructor gets an abstract class with a private constructor. It is a name
    alone, through which the application names the package's nested types and static members:
    `SubscriptionUseCases.Dunning`.
  - `OnlyWith = typeof(...)`, on the assembly's `[TemplateFacade]` and on a `[TemplateRegistration]`, names the
    template of a class an application may leave out, such as Tenancy's invitation. The class and the registration
    are written only where that template has a class. A project without one is told nothing, where it would get
    DDD00065 or DDD00049.
  - The class is written once and read through the reference, so the other generators of the projects above see it.
    They would not see a generated `using` alias. In the project that declares the classes they do not see the class
    either. A module of one project that needs them to keeps an alias of exactly that name, and the generator writes
    no class there.
  - The new `[assembly: TemplateFacadeName("SeatManager", "ShopSeats")]`, beside `[assembly: Module]`, gives the class
    another name in the project that declares the classes. A module split over two projects may give it in either.
    A line that changes nothing is the new DDD00076, a warning: a line in a project that declares none of the
    classes, one that names a class no package asks for, and one that gives a name a namespace or a type in the
    global namespace has.
  - Two modules that each declare the classes get two classes of one name, which meet in the projects that see both.
    The new DDD00075, a warning, says so there and writes out the line that names one of them. It is reported at the
    host's project file, or on the classes of a module whose project references the other module's. That module
    still gets its own class, so its code is never closed over the other module's classes.
  - A template with no class or several, or a class that does not meet the class's constraints, leaves the class
    out. The new DDD00065, information, says so where the classes are declared, unless a class or a registration of
    that project reports it as an error already. A type of that name the project declares in a namespace is DDD00065
    too, since the class would hide it wherever that namespace is imported. A type, a namespace or an alias the
    project keeps in the global namespace under the package's name stays the project's own, and nothing is
    reported.
  - A generic interface in `[assembly: TemplateFacade(typeof(ITenancyStore<,,,,,,,,>))]`, such as a store the storage
    package implements, gets a global alias instead of a class, named without the leading `I`:
    `global using TenancyStore = global::...ITenancyStore<...>;`. No class can stand for an interface the container
    hands out. An alias holds in its own project only, so it is written into the project that declares the classes
    and into every project above it that sees the classes written there, closed over the same types, where the
    toolkit's generator runs. `[assembly: TemplateFacadeName("TenancyStore", "...")]` in the declaring project names
    it in all of them. A project that sees two modules' classes gets neither alias of one name, and DDD00075 says so
    at its project file. A type of the name a project declares in a namespace keeps the alias out of that project,
    with DDD00065. The aliases are written into `{Name}.TemplateAlias.g.cs`.

  See [A class closed over your classes](docs/writing-a-supporting-domain.md#a-class-closed-over-your-classes).
- A code fix for DDD00044 and DDD00049 declares the missing class, named after the class the error is on
  and declared with the id named after the parent's id parameter, or, when no id has that name, after the
  template (`OrganizationUnitId` for `[OrganizationUnit]`).
- A project of a module that declares none of a package's template classes, such as a module's
  infrastructure project next to its domain project, gets the registrations built from the classes the
  module's other projects declare: `modelBuilder.AddTenancy()` is written where the context is, and the
  domain project needs no Entity Framework. Only projects with the same `[Module]` are looked in; a project
  of another module, or of none, still gets nothing. DDD00049, DDD00045 and DDD00050 are reported on its
  `[assembly: Module]` attribute there. Only the lowest such project gets them: a project of the module above
  it, such as an API project that references the infrastructure project to compose the module, gets none, and
  calls the lower project's own public registration.
- **Refusals.** `RefusalException` says a command was refused, before anything changed: a stable `Code`,
  a `RefusalKind` (`Invalid`, `NotPermitted`, `NotFound`, `Conflict`) for the edge to choose a status
  from, and the `Arguments` its message was built from. `IFailureLocalizer.Localize(RefusalException)` is
  a default interface member, so existing localizers keep compiling; `FailureLocalizer` looks a refusal up
  by its code, and `DDDToolkit.HotChocolate`'s error filter turns one into a single coded GraphQL error
  with `kind` and `arguments`.
- `RefusalException.FieldArgument` (`"Field"`), the argument by which a refusal of kind `Invalid` names the
  input it is about, so a form can put the text under that input.
- **`ToolkitRefusals`**, the refusals the toolkit makes itself: `ToolkitRefusals.Refused`, `access.refused`,
  of the kind `NotPermitted`. `DDDToolkit.Localization` carries its text in English and Dutch.
- `ToolkitRefusals.RoleNotAllowed`, `access.role-not-allowed`, of the kind `NotPermitted`, with the argument
  `Role`, in English and Dutch; and `ToolkitRefusals.Refuse(code, arguments)`, which fills a text from its
  arguments.
- **Texts outside a request.** `CultureScope.Use(culture)`, in the core package, makes a culture the current
  culture and UI culture of a flow of work until it is disposed, and puts back the two before, also after an
  exception: for a mail, a notice or a job's result in its reader's language. `IFailureLocalizer` gains
  `Localize(refusal, culture)`, `Localize(error, culture)` and `Localize(violation, culture)` as extensions,
  which phrase one failure in the culture named whatever the current one is, a localizer of the application's
  own included; an exception handler needs them, because the culture a request's middleware chose is gone
  where the handler runs. See [Texts outside a request](docs/localization.md#texts-outside-a-request).
- **A resx read under other codes.** `AddResource<TResource>(entries)` on the localization options adds a
  resx for failures that carry other codes than its entries are named by: for each code a failure carries,
  the name of the entry that holds its text. It is for a package that names its texts once while the
  application chooses the codes, a prefix per module or per resource. Only the codes given are answered,
  several may read one entry, and `FailureTranslations` checks them language by language like any other
  source. See [A package's texts under your own codes](docs/localization.md#a-packages-texts-under-your-own-codes).
- **Texts a package's registration offers.** `services.AddFailureTexts<TResource>(entries)`, in the core, is what
  a package's registration calls to offer its texts, under the codes it was given: an application that
  localizes its failures with `AddDDDToolkitLocalization()` then adds no line for them. The localizer asks the
  application's own sources first, wherever they were added, then the offers in the order they were made,
  then the toolkit's own messages. An offer is read from the package's assembly by its marker type, without
  `AddLocalization()`, and gives nothing to an application that does not localize. See
  [Texts a package's registration offers](docs/localization.md#texts-a-packages-registration-offers).
- **Bearer tokens.** `BearerTokens.New()` in `DDDToolkit.Security` makes a token for a link or a message, 32
  random bytes as 43 characters that fit a URL, with its SHA-256 digest; `TryDigest` gives the digest of a
  token somebody sent, and refuses every spelling but the one it wrote, and `Matches` compares a token with a
  stored digest in constant time. Store the digest, send the token, keep the token nowhere: `BearerToken`
  does not print it.
- `ActedBy`, in `DDDToolkit.Abstractions`, is who acted as a record keeps it, a kind and an id, and
  `IActedByAccessor`, in `DDDToolkit`, answers it. The one `AddDDDToolkitEntityFramework` registers reads
  the caller. It and every `IEventLogFields` are singletons that read what they answer when asked, so the
  log is written from a pooled context without a scope as well.
- **Access requirements.** A request says what it requires of its caller, and the checks of its module hold it to that
  before its handler runs, without the toolkit knowing how requests are dispatched. A command or query implements its
  module's interface, which derives from `IRequireAccess`, and says who may send it with an attribute, or answers
  `RequiredAccess` with an `AccessRequirement` where it computes the requirement (see Requirements as attributes,
  below). The vocabulary is small: the core's own two, which are about who is calling and nothing else,
  `[AllowAnonymous]` or `AccessRequirement.AllowAnonymous()` (anyone, a caller who did not sign in too) and `[SignedIn]`
  or `AccessRequirement.SignedIn()` (a signed-in user, who need not hold anything yet), and the cases a package or a
  module declares. There is no requirement that says nothing, none that leaves the decision to a package, and none for
  the application's own work, which is a scope trusted code begins around the work. A request that declares nothing is
  stopped, and a request anyone may send says so. `CurrentUserAccessCheck` decides `SignedIn()` from
  `ICurrentUser`, and every module's set asks it first, so a host without any supporting domain has it and no check
  of a module can take it over; a caller who is not a signed-in user is refused with `access.not-signed-in`
  (`ToolkitRefusals.NotSignedIn`, of the kind `NotPermitted`, in English and Dutch). What only system work may do is
  refused after the access check, by a supporting domain's manager or a handler, with `access.system-only`
  (`ToolkitRefusals.SystemOnly`): in any host `user.RequireSystemWork()` does it, which lets through only system work
  trusted code began for the flow, never the host's answer for a flow that began no user, which in a host that does not
  require an explicit current user is system work, a web request the host's source does not know included. Who may send
  a request is not what its handler runs with: a handler that does what no caller of its request
  could, such as provisioning a tenant for a registration form, begins system work itself, in trusted code. An
  `IAccessCheck` decides the cases of one owner, `services.AddAccessCheck<TRequests, TCheck>()` adds it to the set of
  one request interface, and `AccessChecks<TRequests>.RequireAsync(request)` asks the first check that decides the
  requirement. It fails closed: a request that declares nothing, or something no check of its module decides, is stopped
  rather than let through, with a message that names the call that adds the missing check: a package's own, which
  `[AccessCheckRegistration]` on its requirement says, `services.AddTenancyAccess<IBillingRequest, TContext>()` for
  Tenancy's cases, and otherwise `AddAccessCheck<IBillingRequest, TCheck>()`. A handler acts on its request: the check
  was asked about what the request names. `Checked<T>` keeps what a check worked out for the code after it that handles
  the same request, an answer the handler would otherwise ask for a second time, and `TakeFor` hands it out once. What
  is kept is what the request's latest pass read: a request that passed, never reached its handler and is sent again in
  the same scope is handed what the second pass read, and nothing of the first stays behind.
  `AccessChecks<TRequests>.RequireAsync(request)` puts the request in hand for the flow of work that asked, from the
  moment the checks let it through: `RequestInHand.Current.Request` is that request in the method that asked and in what
  it runs after, the handler and its save included, and what a check kept is found there without the request,
  `Checked<T>.TryFindInHand(out var kept)`. Ask the checks and run the handler in one `async` method, as the generated
  behavior does: only an `async` method gives its caller the flow back as it was, and what runs after it returned has
  nothing in hand. `services.AddAccessChecks<TRequests>()` registers the set alone, for whoever asks it in front of the
  handlers of a module that adds no check, since its requests require only what the core decides. All of it is in
  `DDDToolkit.Access`. See [Access requirements](docs/access-requirements.md) and [the
  vocabulary](docs/access-requirements.md#requirements-and-their-attributes).
- **Requirements as attributes.** A request says who may send it with an attribute where the requirement reads no value
  of the request but a permission and an id it carries: the core's `[AllowAnonymous]`, `[SignedIn]` and one
  `[RequiresPermission(permission)]`, whose marker on one of the request's members says where the permission is held
  (none for the whole tenant, Tenancy's `[AtUnit]` at a unit, Membership's `[OnResource]` on a resource, with
  `[ExpectedVersion]` on the version read), Tenancy's `[InTenant]` and `[Operator]`, and Membership's
  `[SeenWith<TResourceId>(permission)]`. A marker goes on a positional parameter of a record as it is, or on a property,
  and `[property: X]` is read as well; nothing names a member by a string. The generator turns the attributes into plain
  C# at compile time: a module's interface marked `[AccessRequests]` and declared `partial` gets
  `IRequireAccess.RequiredAccess` implemented with one line per request of its project that states its requirement so,
  `AddUnit request => TenancyAccess.AtUnit("units.manage", request.Parent)`, in the file of the access behavior where
  the project uses Mediator and in a file of its own where it does not. Nothing is read by reflection, nothing costs
  anything when a request is sent, the request need not be partial, and a request that answers `RequiredAccess` itself,
  for a requirement computed from its values or a case of its module's own, answers with its own, which C# takes over
  the interface's. So every reader of the property reads the same requirement: the checks, a handler that asks them
  again, a test. `[AllowAnonymous]` is named as ASP.NET Core's and HotChocolate's are: it goes on requests, in the
  application layer, which references neither; a file that imports either namespace beside `DDDToolkit.Access` writes
  `[DDDToolkit.Access.AllowAnonymous]` or an alias, `using AllowAnonymous = DDDToolkit.Access.AllowAnonymousAttribute;`
  (CS0104 otherwise). Stacked requirement attributes all hold (see Requirements that combine, below). What an attribute
  stands for is its package's to say, with the core's `[StatesRequirement(typeof(Factory), "Method", QueriesOnly =
  ...)]` on the attribute's class, `[PermissionMarker(..., IdOf = ...)]` and `[PermissionMarkerArgument(...)]` on a
  marker's, and `[assembly: PermissionWithoutMarker(...)]` for a permission without a marker, which Tenancy says; the
  generator knows no package's attribute by name. DDD00077 to DDD00083 report, as errors: a request that says nothing of
  what it requires where its interface is partial (DDD00077, as the compiler's CS0535 still does where it is not), an
  attribute and the property on one request (DDD00078), `[AllowAnonymous]` beside another requirement attribute
  (DDD00079), a marker without `[RequiresPermission]`, two markers of where, `[ExpectedVersion]` without `[OnResource]`,
  a marker on a member the requirement cannot read, and a permission without a marker where no package says where it is
  held (DDD00080), a marker on a member of another id than it marks, the application's unit id for `[AtUnit]` and a
  resource with members for `[OnResource]`, or on one that may be null (DDD00081), a requirement for queries only on a
  message of Mediator's that is no query, a command or a plain `IRequest` (DDD00082), and attributes on a request whose
  interface is not partial, implements no marked interface, has type parameters, is hidden from it, or implements two
  partial module interfaces (DDD00083). A request declared in parts is read whichever part carries its attributes, an
  abstract record may carry the marked unit its requests share, a derived record's parameter may be marked where its
  base declares the property, and an interface between a request and its module's that answers `RequiredAccess` counts
  as the request answering it. The line is written through a using alias of `IRequireAccess`, so a module's own
  namespace called `DDDToolkit`, `Contoso.DDDToolkit.Billing`, takes nothing from it. See [What a request
  declares](docs/access-requirements.md#what-a-request-declares) and [What goes
  together](docs/access-requirements.md#valid-combinations-of-attributes).
- **Requirements that combine.** `AccessRequirement.All(params AccessRequirement[])` holds when every case does, asked
  in their order, and a refusal is the first failing case's own; `AccessRequirement.Any(params AccessRequirement[])`
  lets the first case that holds through, asks nothing after it, and where none does refuses with one `access.refused`
  (`ToolkitRefusals.Refused`, `NotPermitted`), whose argument `Reasons` (`ToolkitRefusals.ReasonsArgument`) lists each
  case's own refusal as a `RefusalReason`, its code and its arguments, in order, and whose message names them for a log.
  A combination may hold another, and cases of different owners combine, Tenancy's with Membership's or a module's own:
  each case is decided by the check that decides it alone, and every case needs its check before any is asked, so a
  combination with a case nothing decides is stopped. `AllowAnonymous()` combines with nothing. Both are records with
  value equality over their cases (`AllOf`, `AnyOf`, `Combined.Cases`), `AccessChecks<TRequests>.Decides` answers for
  every case, `RequestInHand.ToString()` names their cases' types, and HotChocolate's error filter writes the reasons as
  a list of objects. Requirement attributes stacked on one request are `All` of their calls, in the order they are
  written above it, as several `[Authorize]` are in ASP.NET Core: `[RequiresPlan(Plan.Pro)]
  [RequiresPermission(BoardPermissions.Export)]` is `All(PlanAtLeast.RequiresPlan(Plan.Pro),
  TenancyAccess.AtTenant("boards.export"))`, a module's own attribute stacking as a package's does, and a marker keeps
  saying where the permission of `[RequiresPermission]` is held. A request with attributes of its own that derives from
  one carrying them holds to both, its base's first, as `[Authorize]` on a controller and on the one it derives from do,
  with the base's markers, a bare one on the base record's parameter too; one without attributes of its own takes its
  base's line. `Any` and two permissions stay the property, and so a second `[RequiresPermission]` below a base's is
  DDD00080. DDD00084, a warning, reports a stacked attribute its neighbour already requires, `[InTenant]` beside a
  permission of Tenancy's and `[SignedIn]` beside `[Operator]`, which a package says with the new `Implies` on
  `[StatesRequirement]`, `[PermissionMarker]` and `[PermissionWithoutMarker]`, and one its base carries already. What a
  case's check keeps (`Checked<T>`) is held back until the whole combination is decided: kept for the cases the caller
  was let through by, every case of an `All` and the one of an `Any` that let it in, and nothing of a combination that
  refused, whichever of its cases passed. Cases that each keep a `T`, a permission on each of two documents for example,
  keep one each, in order: `Checked<T>.TakeAllFor(request)` hands them out, `TakeFor` refuses to pick one of several,
  `Checked<T>.FindAllInHand()` and `Checked<T>.TryFindInHand(match, out var kept)` find them in the handling, and
  Membership's expert hold holds each save to the hold on its own resource. A nested combination's reasons are written
  in the log line, `access.refused (Reasons = [...])`, and compared one by one. See [Requirements that
  combine](docs/access-requirements.md#requirements-that-combine) and [Access checks and row
  policies](docs/access-requirements.md#access-checks-and-row-policies), which says why each way of an `Any` onto a
  table of the application's own needs a row rule of its own.
- **The caller's own, or a permission.** `AccessRequirement.Own(value)` is a request about the caller's own: the check
  compares the value the request names with the caller's own value of its type in the access check, so the request never
  says whose it is; anyone else is refused with `access.not-own` (`ToolkitRefusals.NotOwn`, in English and Dutch).
  `[OrOwn]` on the member beside `[RequiresPermission(permission)]` is `Any(Own(member), the permission's case)`, the
  caller's own first, never with `[AtUnit]`; beside `[OnResource]` the caller's own way through still sees the resource,
  `Any(All(Own(member), MemberAccess.Sees(permission, resource, version)), MemberAccess.On(permission, resource,
  version))`, so the resource is read, refused as `not-found` where the caller does not see it, its version compared and
  its hold kept for the expert hold on either way. `MemberAccess.Sees` is Membership's new case for it, and a resource
  with a permission marked `ManagesMembers` has its member rows locked to it in the database, so the member manager
  saves the caller's own place as the resource's own work once the request is the one in hand (the docs show it). `[OwnOnly]`
  on the request with `[Own]` on the member is `Own(member)` alone. What the caller's own is, an `IOwnedByCurrentUser<TValue>`
  says (`TValue? Find(ICurrentUser user)`): the core for a `Guid`, the caller's verified identity, with nothing
  registered;
  Tenancy for the application's seat id, the caller's seat in the tenant of the request, which `AddTenancy` registers,
  and `TenancyAccess.Own(seat)` spells beside its other cases; an application for a kind of its own with a small handle
  of its own beside its requests, registered by the host with `services.AddOwnedByCurrentUser<UserId, CurrentUserId>()`, which
  takes the place of one registered before. The core's `CurrentUserAccessCheck` decides the case, and now takes the
  scope's
  services, `new CurrentUserAccessCheck(user, services)`. A package names the types its handles are for with `[assembly:
  OwnedByCurrentUser(typeof(...))]` or, for an id of the application's class, `[assembly: OwnedByCurrentUser(IdOf =
  typeof(Template<>))]`, with `Implies` there for what its caller's own requires already (the core's `Guid`
  `[SignedIn]`, Tenancy's seat id `[InTenant]` and `[SignedIn]`, which DDD00084 counts beside `[OwnOnly]`, and beside a
  permission with `[OrOwn]` where the permission requires it too), and says a marker may stand beside `[OrOwn]` by
  naming the case its caller's own way through still meets there with `OwnAlternative = nameof(...)` on
  `[PermissionMarker]`, as Membership's `[OnResource]` names `MemberAccess.Sees`. DDD00085 reports `[OrOwn]` without a
  permission or beside a marker that names none, `[AtUnit]`, `[Own]` without `[OwnOnly]` and the other way round, and a
  member marked twice; DDD00086 `[OrOwn]` or `[Own]` on a type nothing says the caller's own of, one that may be null,
  or a `string`, a class or an enum, which never has one. See [The caller's own, or a
  permission](docs/access-requirements.md#the-callers-own-or-a-permission).
- **The owner of an aggregate: the fact in the domain, the policy in the access check.** An aggregate root marks the
  property that names its owner `[Owner]`, `[Owner] public UserId Owner { get; private set; }`, a fact about what it is
  and no rule; it may be nullable, and a row whose owner is null is nobody's. A request about the owner's own says the
  policy in the words it says the caller's own with: `[OwnOnly]` with `[Own] BoardId Board` for the owner alone,
  `[OrOwn] BoardId Board` beside `[RequiresPermission(permission)]` for the owner or the permission. The generator sees
  the aggregate, in the project or one it references, and writes `AccessRequirement.OwnerOf(request.Board)`, the new
  case `AccessRequirement.OwnedAggregate<TId>`; beside `[OnResource]` it stands in the place of `Own(member)`. A handle
  of the id's own wins over the owner, so where an `IOwnedByCurrentUser` of the id, or Tenancy for its seat id, says the
  caller's own, the line compares the id as before; DDD00086 stays for a type that is neither, and says where an
  aggregate's owner would be marked. The core's `CurrentUserAccessCheck` decides the case: it asks the caller's own of
  the
  owner's type first, refusing a caller with none, one who did not sign in or the application's own work, with
  `access.not-own` before anything is read; then the owner is read, the one column of the one row the id names, as the
  caller. No row for the caller is `access.not-found`, a new code of the toolkit's (`ToolkitRefusals.NotFound`,
  `RefusalKind.NotFound`, in English and Dutch), as Membership's `not-found` for a resource the caller does not see; a
  row that is somebody else's, or nobody's, is `access.not-own`. What reads the owner is the storage's,
  `IAggregateOwners<TId>`, which answers the owner's type and an `AggregateOwner` read of one row; without one, the case
  is decided by nothing, and the request is stopped naming the registration. DDD00087 reports `[Owner]` on anything but
  one instance property of an aggregate root itself, and an id two aggregate roots with an owner share; DDD00088 an
  owner of a type nothing could say the caller's own of, at the property for a `string`, a class or an enum, and at the
  request where the requests' project can tell that nothing says it of the owner's type. Several owners are still
  members, Membership's. See [The owner of an aggregate](docs/access-requirements.md#the-owner-of-an-aggregate).
- **A module's default: a requirement said once, on its interface.** A requirement attribute on the module's interface,
  `[AccessRequests, InTenant] public partial interface IProjectsRequest : IRequireAccess;`, is the default of its
  requests: a request of the module that states nothing of its own, by attribute, by answering `RequiredAccess` or
  through a request it derives from, requires it, on a line of its own with the default's call, `TenantProjectRoles =>
  TenancyAccess.InTenant()`, so the generated switch shows per request what it got. A request that states its own keeps
  only its own: the default replaces nothing and stacks onto nothing. Several attributes on the interface are `All` of
  their calls, in the order written. The interface's last arm answers the default for a request no line names, one of
  another project or one with type parameters, where it throws without a default. `[SignedIn]`, `[InTenant]` and
  `[RequiresPermission(permission)]` now allow `AttributeTargets.Interface`. A permission as the default is held for the
  whole tenant, since a default reads no member of a request. An attribute of the application's own is a default where
  its class allows an interface. DDD00077 no longer reports a request of a module with a default, which is the price the
  module pays on purpose: a command that forgets its `[RequiresPermission]` requires what the default says, and the
  build says nothing of it; the generated switch shows it, and a test that pins what each request requires finds it.
  DDD00089, new, refuses what may not be a default: `[AllowAnonymous]`, since a forgotten requirement would let anyone
  in; a requirement for queries only, `[SeenWith<TResourceId>(permission)]`, which a command that says nothing would
  take; `[OwnOnly]`, which reads a member; and an attribute whose class leaves out interfaces, beside the compiler's
  CS0592. DDD00083 reports a default on an interface that is not `partial` or is not the module's, DDD00080 a permission
  as the default where no package says where a permission without a marker is held, and DDD00084 a sealed request's own
  attributes that say what the default says, call for call, and an attribute of the default that another there requires
  already. See [A module's default](docs/access-requirements.md#a-modules-default).
- **An access behavior, written where the Mediator library is used.** Mark a module's request interface,
  `[AccessRequests] public partial interface IBillingRequest : IRequireAccess;`, and in a project that references
  [Mediator](https://github.com/martinothamar/Mediator) (`Mediator.Abstractions`) the generator writes
  `BillingAccessBehavior<TMessage, TResponse>` beside it, for every message that implements the interface and
  for no other, and `services.AddBillingAccessBehavior()`, which puts it in the pipeline, per scope, with the
  set of checks it asks. The behavior calls `AccessChecks<IBillingRequest>.RequireAsync` and then the next
  step, and is as visible as the interface. A message answered with a stream passes a pipeline of its own in
  Mediator, so `BillingAccessStreamBehavior<TMessage, TResponse>` is written for `IStreamPipelineBehavior<,>`
  and registered by the same call: a stream query of the module is asked about before its handler streams
  anything. How the library's behaviors are implemented is read from the version the project references: the
  constraints on a message, the order of `Handle`'s parameters and what it answers. The toolkit references no
  dispatcher: the library is noticed by its type, and a project that cannot see it gets nothing written and
  calls `RequireAsync` itself. A host of one project, where Mediator's own generator runs beside the
  toolkit's, adds the behavior with the generated registration and cannot name it in
  `MediatorOptions.PipelineBehaviors`. See
  [The generated behavior, with Mediator](docs/access-requirements.md#the-generated-behavior-with-mediator).
- DDD00056 reports an `[AccessRequests]` interface no behavior can be written for: one that does not derive
  from `IRequireAccess`, has type parameters, is nested or file-local, or gives its behavior the name another
  marked interface of its namespace gives. DDD00057 reports a version of the Mediator library whose
  `IPipelineBehavior<,>` or `IStreamPipelineBehavior<,>` the generator does not know; nothing is written for
  it. DDD00058 reports a notification of the library that implements such an interface: a notification is
  published through no pipeline, so nothing would ask what it requires. It is reported once, a partial type
  at the part that lists what it implements.
- **Start-up checks, brought by the registrations and run with one call.** Every registration that brings
  something to check at start-up now registers the check with it (`services.AddStartupCheck(...)`), and
  `services.RunStartupChecks()` runs them all with one runner, so a host writes no start-up class of its own and a
  check a package adds later reaches it without a change. The runner is a hosted lifecycle service that does its
  work in `StartingAsync`, so the checks run before any hosted service starts and before the server binds its
  port, in a `WebApplication` and a generic host alike. Among the lifecycle services it sits where
  `RunStartupChecks()` is called, so one the host registers before the call, its own migration say, starts
  first. Each check runs as system work, begun for that check alone, in four stages
  (`StartupCheckStage`): what the services say, then whether the login role may become every caller, then the
  migrations, then the database, each before the next because a failure of the earlier hides the cause of the
  later; within a stage as registered, and a check may say by name which checks of its stage it runs before
  (`StartupCheck.RunsBefore`). The first that fails stops the start with what it threw, unchanged, and its name in
  the exception's `Data` and the log. `SkipStartupCheck(name, reason)` turns one off and `SkipStartupChecks(reason)`
  every one, each with a reason the log repeats. The registrations' checks: `entity-framework.toolkit-wired`
  (`AddDDDToolkitEntityFramework`); `postgres.row-level-security-wired`, `postgres.login-role-may-switch-to-user-roles`,
  `postgres.login-role-owns-nothing` and `postgres.definer-owners-bypass` (`AddPostgresRowLevelSecurity`, and so
  `AddSupabaseRowLevelSecurity`); `supabase.migrations-applied` (`AddSupabaseMigrations`);
  `access.behaviors-registered`, Tenancy's and Membership's below; and `pgmq.extension-installed` (`AddPgmqSink`,
  `AddPgmqConsumer`). The methods behind them
  stay, for a host that calls them by hand; one that keeps its own class and asks for the runner too runs those
  checks twice, which reads the catalogs twice and changes nothing. The checks are off until the host asks for
  them, pgmq's included: a registration brings its checks and runs none, so whether a host runs them is one line
  in its own code. The core package now depends on `Microsoft.Extensions.Hosting.Abstractions` and
  `Microsoft.Extensions.Logging.Abstractions` for it. See [Start-up checks](docs/startup-checks.md).
- **A request that goes round its access behavior no longer goes unnoticed.** Nothing noticed a module whose checks
  were registered and whose generated behavior was not, nor a handler called in code instead of sent: the request
  reached its handler with nothing asking what it requires, held only by what the database checks, which per table
  is coarser than one request's requirement. Now `AddAccessChecks<TRequests>()`, and so `AddAccessCheck`, a
  package's registration of its check (`AddTenancyAccess`, the generated `Add{Resource}MemberAccess`) and the
  generated `Add{Module}AccessBehavior()`, brings the start-up check `access.behaviors-registered`
  (`AccessBehaviorChecks.BehaviorsRegisteredCheck`, in the Services stage) for an interface the toolkit wrote a
  behavior for. It reads from the host's registrations every command and query the host can handle, by the
  handler Mediator registered for it, and a host that calls `RunStartupChecks()` does not start while one of an
  interface the toolkit wrote a behavior for lacks that behavior in its pipeline, or a stream query the one for
  streams. That holds every module, one whose registration was forgotten altogether included. The message names
  the behavior, its interface and the line that adds it, `services.AddBillingAccessBehavior()`. A behavior counts
  registered open, as the generated call adds it, or closed over the message, as Mediator registers one listed in
  `MediatorOptions.PipelineBehaviors`, so a module without a stream query needs nothing in the pipeline of
  streams, and a host that lists its behaviors is told to list the one it left out. One registered as itself, or
  under a key, does not count. `AccessBehaviorChecks.EnsureBehaviorsAreRegistered(services)` asks the same of a
  collection a test composes. The generator says what it wrote in a new assembly attribute beside the behavior,
  `[assembly: AccessBehavior(typeof(IBillingRequest), typeof(BillingAccessBehavior<,>), ...)]`, which is what the
  check reads; an interface without one, of a project without Mediator, is held to nothing. See
  [When nothing asks the checks](docs/access-requirements.md#handlers-reached-without-the-access-check).
- DDD00061, a warning, reports a request of an `[AccessRequests]` interface handed to its handler directly:
  `Handle` of one of Mediator's handlers (`ICommandHandler`, `IQueryHandler`, `IRequestHandler`, their stream
  kinds, or a class that implements one or derives from one), called or made into a delegate, which passes no
  pipeline. A code fix sends the request with an `ISender` or `IMediator` the code can use where the call is,
  `Send`, or `CreateStream` for a stream query, with the arguments in the order of the handler's parameters.
  Constructing or injecting a handler is not reported, nor `base.Handle` in an overriding handler, nor a
  decorator that hands its inner handler the message it was given, nor generated code, nor anything in a test
  project: the toolkit's props now make `IsTestProject` and `IsTestingPlatformApplication` visible to its
  analyzers, and a test that calls a handler on purpose hears nothing. Elsewhere a call that is meant takes
  `#pragma warning disable DDD00061` with its reason.
- **The check a request passed stays with its handler, to be asked again.** The request in hand carries the
  requirement it passed with, `RequestInHand.Current.Requirement`, and the check that decided it: the handler and
  everything it awaits find it, what sent the request does not, a request the handler sends in turn has its own,
  and one whose check refused and a handler called directly have none. `StillPassesAsync()` asks the check
  again, now, as the same caller: `true` when it still lets the caller through, `false` when it refuses with a
  `RefusalException`, and whatever else the check throws comes out as it is, a `ConcurrencyConflictException`
  too, which says nothing about the caller's rights; a request anyone may send passes again by asking nobody.
  Asked again, a check keeps nothing for a handler: `Checked<T>.KeepFor` does nothing while it is asked again.
  Nothing to write for it where the checks are awaited in an `async` method that then calls the handler, as the
  generated behavior does; a dispatcher of your own is written that way, and the message of DDD00057 now says
  so. The toolkit asks it when the policies refuse a save, below. See
  [Access requirements](docs/access-requirements.md#asking-the-check-again).
- **A module declared by its folder: `DDD_Module`.** A project that sets `DDD_Module` is a project of that module,
  as `[assembly: Module]` makes it one, so a `Directory.Build.props` that names the module of every project below
  a folder replaces a `Module.cs` in each project of a module in layers. The build writes the property into the
  project as `[assembly: AssemblyMetadata("DDD_Module", ...)]`, in `obj/<Project>.DDDToolkitModule.g.cs`, which
  every generator of it reads (a name with a `"` or a `\` stops the build with the reason, on every platform), and the toolkit's generator writes `[assembly: Module("Ordering")]` from it, which
  the analyzers, the runtime and every project that references the assembly read: the referencing project's
  generators take it for one of the module's projects, and `modelBuilder.AddTenancy()` and the converters are
  written there. The attribute is written only where the project declares none, in a file of its own or through an
  `<AssemblyAttribute>` item, so it is never declared twice (no CS0579), and one the project declares always wins.
  A test project is never declared this way. The rare project that wants the name for its generated code and is
  meant to be no module, a shared kernel or a package of templates, says so with
  `<DDD_DeclareModule>false</DDD_DeclareModule>` beside it, as Tenancy's and Membership's packages and
  `DDDToolkit.ExampleLibrary` do. The build step ships in the `DDDToolkit.Analyzers` package, as `build/` and
  `buildTransitive/` targets beside its props file. See
  [A module named by its folder](docs/modules.md#a-module-named-by-its-folder).
- DDD00064, at the project file: `DDD_Module` reached the generators and the build step that declares the module
  did not run, because the generators arrived as an analyzer assembly or a project reference and the package's
  targets file was not imported, while the property came through the props file alone or a
  `CompilerVisibleProperty` listed by hand, as DDD00014 suggests. The code was named after the module and the
  project was no module, without a word. The targets file now hands the generators `DDD_DeclareModule`, which is
  how they tell it ran; a test project is not reported.
- **A contracts project says once that it is one: `[assembly: ModuleContracts]` or `DDD_ModuleContracts`.** Every
  public type of a project that carries the new assembly attribute is part of its module's published contract, so
  another module names its ids, read models, permissions and interfaces without DDD00022 and without a `[ModuleContract]`
  on each; a type the project keeps to itself is `internal`, and is not published even to a project its
  `InternalsVisibleTo` lets in. `<DDD_ModuleContracts>true</DDD_ModuleContracts>`, in the project file or a
  `Directory.Build.props`, has the toolkit's generator write the attribute, in `ModuleContracts.g.cs`, unless the
  project declares it itself, so it is never declared twice; only `true` counts, in any case. The property is
  declared in the props file of the `DDDToolkit.Analyzers` package beside `DDD_Module`, and needs no build step:
  the other modules read what a project publishes from the compiled assembly, and the one generator of the project
  itself that asks, the one that marks `{Module}EventNames` `[ModuleContract]`, reads the property as well, so the
  property and the attribute in source write the same class. A type's own
  `[ModuleContract]` keeps working, and an entity in a contracts project is still DDD00023 in a module that holds
  it. The toolkit never takes a project for contracts because of its name, since a module may be about contracts
  of another kind; a codebase that wants its `*.Contracts` projects to be contracts says so in its own props, with
  `Condition="$(MSBuildProjectName.EndsWith('.Contracts'))"`, which the docs give as a tip. The converters and
  GraphQL bindings a module writes for the published ids of the modules it references read the attribute too. A
  project that sets the property and references a `DDDToolkit.Abstractions` older than the attribute, or none, has
  nothing to write it with, and hears the new warning DDD00068 at its project file, rather than the other modules
  hearing DDD00022 for each of its types without a word about why. See
  [A contracts project](docs/modules.md#a-contracts-project).
- What a project of a module hears about the module's other projects, DDD00033 about their domain events and
  DDD00045, DDD00049 or DDD00050 about their template classes, points at the project file where no file of the
  project that somebody edits declares the module: a module the build declared, which has no attribute to point
  at, and one an `<AssemblyAttribute>` item declares, where it pointed at the `AssemblyInfo.cs` that item writes
  into `obj/`. A project with a `Module.cs` is told on its `[assembly: Module]` as before. The project file is
  outside every source file, so a `[*.cs]` section of `.editorconfig` does not set the severity of these:
  `<NoWarn>`, `<WarningsAsErrors>` or a `.globalconfig` with `is_global = true` does. A `[*.cs]`
  severity that reached the file in `obj/` moves there.
- **Parts of a context, which a package brings and the host's one call applies.** `services.AddContextPart(...)`,
  in `DDDToolkit.Composition`, registers what a package adds to a context's options, a `ContextPart<TBuilder>`
  with a name and a position, once per name however often its registration runs. `ContextParts<TBuilder>.ApplyTo`
  applies every registered part that belongs on the builder at hand, the lowest position first and two of one
  position as registered; a part says whether it belongs from what the builder holds (`AppliesTo`), and where the
  builder cannot tell yet it goes on, and what it adds passes over at use what it has nothing to do for.
  `services.GetContextParts<TBuilder>()` reads them before the host is built. `UseDDDToolkit` applies the parts
  of a context's options, below. See [A part of your own](docs/entity-framework.md#writing-a-context-part).
- **A permission says what it lets somebody do, and DDD00099 says when it does not.** New in 3.2.0-preview.5.
  The `Description` said on a permission's level, `[On<Board>(Description = "Change a board")]`, is the primary way
  and the one the samples and the docs show; it wins where the constant has a `/// <summary>` too. Where no level says
  one, the summary is the description, read from the comment above the constant whether the project writes a
  documentation file or not, as before. A permission with neither is DDD00099, a warning on the constant, since the
  screens that put permissions into roles show the description; a description of white space alone is none, and a
  retired permission needs none. A translation under the permission's name is read on top of either, as before. The
  Tenancy sample's `ProjectPermissions` and `InspectionPermissions` say their descriptions on their levels. See
  [DDD00099](docs/diagnostics.md#ddd00099).
- **A line that says which of a project's ids are a package's: `[TemplateIds]`.** A package marks a generic assembly
  attribute of its own `[TemplateIds]`, and each of its type parameters with the `[TemplateType]` of the template whose
  class's id it is. Tenancy's `TenancyIds<TTenantId, TSeatId, TUnitId, TRoleId>` is one. A module that sees those ids
  and none of the classes writes the line once, `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]`.
  It then gets what the package closes over ids alone, as the module that declares the classes does:
  - each class the package asks for with `[TemplateFacade]` whose type parameters take only ids, in the project with
    the line, in its root namespace, so it never meets the declaring module's class in the global namespace;
  - each `[TemplateRegistration]` whose type parameters take only ids, in the project of the module that holds its
    context.

  What takes a class is not written there. A class a project or its module declares with a template wins over the
  line.
- **A check begins work around the handler of a request it let through: `IBeginsWork`.** A check that implements
  `IBeginsWork` beside `IAccessCheck` begins work for a case it decides and let through.
  `AccessChecks<TRequests>.BeginWork(request, isQuery)` asks each such check of the request's requirement, after
  `RequireAsync` let the request through. The behavior the generator writes runs the next step inside it:
  `using (_checks.BeginWork(message, isQuery: message is IBaseQuery))`. What a check begins reaches the handler and
  ends with it. A query reads and changes nothing, so a check begins no work for it that changes anything, and a
  message answered with a stream begins none. Tenancy's check of `[Operator]` begins operator work this way, on a
  command. A dispatcher of your own calls `BeginWork` after `RequireAsync`, in the same method, and runs the handler
  inside it. See [Asking the checks without Mediator](docs/access-requirements.md#asking-the-checks-without-mediator).
- **A requirement attribute's call takes a member of the request and the attribute's properties.** A marker whose
  class carries `[RequirementArgument(typeof(TAttribute))]` hands the member it marks to the call of `TAttribute`,
  after the attribute's constructor arguments. `[Operator]` with `[ForTenant] TenantId Tenant` is
  `TenancyAccess.Operator(request.Tenant)`. A property set on a requirement attribute goes to the call as a named
  argument, its name with a lower case first letter. `[Operator(Scope = "projects")]` is
  `TenancyAccess.Operator(scope: "projects")`. The new DDD00102 reports a marker without its attribute, two members
  marked with one marker, and a member the module's interface cannot read. DDD00081 reports a member of another id
  than `IdOf` names.
- **A package's marker names the convention that maps it: `[ModelConvention]`.** A package declares a marker, an
  attribute that domain classes carry without Entity Framework. It marks the marker with the assembly-qualified name
  of an `IModelFinalizingConvention` in its Entity Framework package:
  `[ModelConvention("Billing.EntityFramework.BilledToConvention, Billing.EntityFramework")]`. The marker's assembly does
  not reference the convention's. Tenancy and Membership keep their markers in packages of their own that reference
  `DDDToolkit.Abstractions` alone: `[OfTenant]` in `Temp.DDDToolkit.Supporting.Tenancy.Abstractions` and `[At]` in
  `Temp.DDDToolkit.Supporting.Membership.Abstractions` (see Tenancy and Membership). Membership's templates name its
  convention on their definitions.
  - `AddDDDToolkitConventions()` adds `MarkerConvention`, which runs each convention a marker names once per model, in
    every model that maps a class with the marker, on the class or on one of its properties. Every class the model maps
    counts: one the context names, one Entity Framework reaches only through a navigation of another, and one the model
    owns, also where two owners share it. A generic marker, such as a template attribute, names the convention on its
    definition. A model without a marked class is not touched.
  - It runs when the model is finished, after `OnModelCreating`, so what a context maps by hand wins. It runs before
    the version and key parts, so what a package maps is keyed as the rest is. It runs before the check of the indexes
    that say what they refuse with, so an index a package adds is checked.
  - A model with a marked class whose convention the application does not have is refused while it is built. The
    message names the class, the marker and the assembly to reference. A module whose infrastructure project lacks the
    package's Entity Framework assembly is told so, and never runs without the mapping.
  - The conventions follow from the classes a model maps and from nothing registered. So `dotnet ef` and the Supabase
    export build the model the application runs with.
  - The convention has a public constructor that takes nothing, and may be internal to its package. It states the part
    of a context its model requires with the new overload on `IConventionModel`,
    `modelBuilder.Metadata.RequireContextPart(...)`, as a mapping does on `IMutableModel`.

  See [A marker mapped by a convention](docs/writing-a-supporting-domain.md#a-marker-mapped-by-a-convention).
- **`ICurrentUser.RequireId()` returns the id of the signed-in user.** A handler behind `[SignedIn]` reads the id with
  `var admin = access.CurrentUser.RequireId();` and writes no check of its own. For a caller who is no signed-in
  user it throws the refusal `[SignedIn]` gives, `access.not-signed-in` (`ToolkitRefusals.NotSignedIn`), so a
  handler that runs without the access check refuses that caller in the same way and does not fail with a server
  error. In a host that requires an explicit current user, work that began no user fails with
  `NoCurrentUserException`, as with the other members. `CurrentUser` implements it, so an implementation of
  `ICurrentUser` of your own adds it. A row access rule cannot call it. The generator reports DDD00039 on the call,
  as for `RequireSystemWork()`, and a rule compares `user.Id`.
- **`IsAuthenticated` tells the compiler that `Id` has a value.** `IsAuthenticated` on `ICurrentUser` and on
  `CurrentUserSnapshot` carries `[MemberNotNullWhen(true, nameof(Id))]`. Where both cases happen, such as behind
  `[AllowAnonymous]`, code reads `user.Id.Value` after `if (user.IsAuthenticated)` without CS8629. The
  `netstandard2.0` build of `DDDToolkit.Abstractions` declares the attribute internally. The docs, the Tenancy
  tutorial, the samples and the skill read the id with `RequireId()` where they threw on a missing id behind
  `[SignedIn]`. See [The id of the signed-in user](docs/access-requirements.md#the-id-of-the-signed-in-user).
- **DDD00107 names why a call to an access behavior's registration does not compile.** The compiler reports only
  CS1061 at `services.AddBillingAccessBehavior()`. An analyzer now reports the error DDD00107 beside it, at the same
  call. The generator declares the registration in the namespace of the `[AccessRequests]` interface, and the message
  names the `using` that a file outside that namespace needs. A registration class one namespace up is such a file. The
  generator writes the registration only in a project that references the Mediator library, and the message names the
  project that lacks `Mediator.Abstractions`. A project without the library that asks
  `AccessChecks<TRequests>.RequireAsync` itself writes no such call, so nothing is reported there. The docs now say
  where the registration is declared. See [DDD00107](docs/diagnostics.md#ddd00107).

#### Entity Framework and row level security

- **`context.ScopeOf()`.** The services of the scope a context was bound to for the rental it is in, by `BindToScope`
  or by `AddScopedFromPool`, or `null`: what a package asks first for the application's scoped services about a
  statement of that context, as Membership's queries on a resource's set do.
- **The owner of an aggregate is read with nothing written.** `AddDDDToolkitEntityFramework` registers
  `IAggregateOwners<TId>` for every id, so a host on Entity Framework writes nothing for a request about an
  aggregate's owner: the context that maps the aggregate is found among the registered ones the first time such a
  request is checked, once for the host, from the models and the property the aggregate marks `[Owner]`, and the
  owner's one column of the one row is read in one statement, `AsNoTracking`, as the caller, so row level security
  and the aggregate's query filters decide whether the row is there. It runs on a context of its own where the host
  registered a factory for the context, and on the request's otherwise, or where a query filter reads the context.
  What cannot be told fails rather than letting anybody through, saying which: no context maps such an aggregate,
  two do, it marks no owner or two, its owner is of a type nothing could compare, or its context does not map the
  property. The new start-up check `entity-framework.owners-mapped` (`EntityFrameworkChecks.OwnersMappedCheck`), which
  `AddDDDToolkitEntityFramework` brings, finds it when the host starts, with the message the first request would get:
  the generator says of a project which aggregates its requests ask the owner of, `[assembly: AsksOwnerOf(typeof(BoardId))]`
  for its lines and for every call of `AccessRequirement.OwnerOf` the project writes, and the check reads that from the
  assembly of every request interface the host registered checks for, and keeps what it found for the requests. A call
  in a project that declares no request interface is found by its first request, as before. A reader the host
  registers for an id is asked instead, and the check passes over that id. See
  [The owner of an aggregate](docs/access-requirements.md#the-owner-of-an-aggregate).
- **`UseDDDToolkitDesignTime()`: what a design-time factory gives its context of the toolkit.** `dotnet ef` and the
  Supabase export make a context through its `IDesignTimeDbContextFactory`, before any host exists, so they have
  no services to hand `UseDDDToolkit`. This call adds what `UseDDDToolkit` adds that needs none, which is the
  migration history in the context's default schema (see Changed), so their scripts and the exported files record
  each migration in the table the running application reads:
  `new DbContextOptionsBuilder<OrderingContext>().UseNpgsql("Host=unused").UseDDDToolkitDesignTime().Options`. It
  adds no interceptor, and nothing options already have. See
  [The migration history](docs/entity-framework.md#the-migration-history).
- **DDD00074, a warning, reports a design-time factory that leaves the call out**, at its `CreateDbContext`, in a
  project that references `DDDToolkit.EntityFramework`: one whose class calls none of `UseDDDToolkitDesignTime`,
  `UseDDDToolkit`, `UseDDDToolkitCore` and `MigrationsHistoryTable`. Such a factory's `dotnet ef database update`,
  scripts, bundles and exported files record the migrations in the provider's default schema, where the running
  application does not look, and on a host that applies its own migrations nothing else would say so before the
  first migration failed on a table that is there. A code fix adds `.UseDDDToolkitDesignTime()` in front of the
  options' `.Options`. See [DDD00074](docs/diagnostics.md#ddd00074).
- **`UseDDDToolkitCore`: the toolkit's own interceptors, and nothing a package brings**, which is what
  `UseDDDToolkit` added up to 3.1. It is for a context that should do without a part the host registered, one on
  Postgres that runs as the role the application logged in as while the others run as their caller, say, and
  that takes the parts it does want with their own `Use...` calls after it. It adds the interceptors the options
  do not have yet, so a second call adds nothing, and leaves in the options that the base alone was asked for,
  which the start-up check of row level security reads. See
  [`UseDDDToolkitCore`](docs/entity-framework.md#usedddtoolkitcore).
- **A part a model cannot do without.** `model.RequireContextPart(part, interceptor, registeredWith, addedWith)`
  states, as text in a model annotation, that a context of the model needs a part: the toolkit's first interceptor
  refuses its first save where the context's options lack the part's interceptor, before anything is written,
  naming the registration where nothing registered the part and `UseDDDToolkit`, or the part's own call after
  `UseDDDToolkitCore`, where something did. `entity-framework.toolkit-wired`, and
  `ContextPartRequirements.EnsureRequiredParts`, hold every registered context to the same at start-up. See
  [A part a model cannot do without](docs/entity-framework.md#parts-a-model-requires).
- **Row level security comes with `UseDDDToolkit`.** `AddPostgresRowLevelSecurity`, and so
  `AddSupabaseRowLevelSecurity`, bring it to every context on Postgres that `UseDDDToolkit` wires, as the part
  `postgres.row-level-security` at position 100 (`PostgresRowLevelSecurityInterceptor.PartName` and
  `PartPosition`), after the toolkit's own interceptors. A context whose provider is configured and is not
  Postgres's is passed over. One whose provider comes later, further down the options callback or in
  `OnConfiguring`, gets the interceptor, which passes over every connection and save of a context that turns out
  not to be on Postgres, before it asks who is calling: so the 3.1 chain works whatever the order, and a context on
  Postgres runs as its caller wherever its provider was set. `UsePostgresRowLevelSecurity` and
  `UseSupabaseRowLevelSecurity` stay, for a context without the toolkit or one given the base alone, and add
  nothing to options that already have the interceptor. See
  [Running queries as the caller](docs/row-level-security.md#running-queries-as-the-caller).
- The first time the options of a context type are built with any part, one information line, of the category
  `DDDToolkit.EntityFramework.ContextParts`, names the context and the parts, and says how a context does without
  one. It is written once per context type, however many scopes build the options: at start for a host that runs
  its start-up checks, which build every registered context, and otherwise when the context is first used.
- `postgres.row-level-security-wired`, and `PostgresRowAccessChecks.EnsureRowLevelSecurityWired`, take a context
  given the base alone, `UseDDDToolkitCore`, as one that runs as the login role on purpose, by what that call
  leaves in its options. Every other context on Postgres without row level security is refused, one that added
  the toolkit's interceptors by hand included, and the message names both calls.
- `ISingleValue<TSelf, TValue>`, implemented explicitly by every generated id, single value object and
  always-valid twin, and `SingleValueConverter<T, TValue>`, which stores any of them. The generated
  `Add{Module}Converters()` also registers, with it, those of the module's other projects that have no
  converter of their own, and the published ones of other modules, with their own converter where their
  project references Entity Framework, so a module's one call covers every id it may store and its domain and
  contracts projects need no Entity Framework reference. The converter registrations of projects that reference
  Entity Framework themselves do not change, and where the module has such a project, whose registration
  this one calls, what that one registered is not registered again.
- `Add{Module}IntegrationEvents()` also registers the domain events of the module's projects that do not
  reference Entity Framework, under the names they had; such an event this project cannot see is DDD00033.
- **Timestamps SQLite can compare.** `configurationBuilder.StoreDateTimeOffsetsAsUtc()` stores every
  `DateTimeOffset` and `DateTimeOffset?` property of a model, owned and keyless types included, as its UTC
  instant in a `DateTime` column, so a query that compares or orders one runs in SQL on SQLite too. The
  two converters the outbox already used for this, `UtcDateTimeOffsetConverter` and
  `NullableUtcDateTimeOffsetConverter`, are public. See
  [Your own timestamps on SQLite](docs/entity-framework.md#datetimeoffset-properties-on-sqlite).
- **A unique index says what it refuses with.** `index.RefusesAs(code, message, kind)`, next to `IsUnique()`
  in the mapping, makes a save that breaks the index a `RefusalException` with that code instead of a
  `DbUpdateException`: the answer of the check in C# that lost a race, a conflict unless the index says
  otherwise. The message may name properties of the row in braces, `{Number}`, the index's own or any other
  the entity type maps; each is filled from the row that broke the index and is an argument of the refusal,
  through the property's value converter, so an id shows as the value underneath. It is configuration of the
  mapping and needs no migration. `IndexRefusalConvention`, part of `AddDDDToolkitConventions`, fails the
  model for a message that names, in braces, something the entity type does not map, and for an index that is
  not unique. Read on Npgsql,
  SQLite and SQL Server, by the names of each provider's own exception, so `DDDToolkit.EntityFramework`
  references no provider. When one save writes several rows of the entity type that differ in what the
  message names and the database does not say which one it refused, as Npgsql's batches do not, the refusal
  keeps its code and leaves the placeholders as written.
- **`DatabaseRefusalInterceptor`**, which `UseDDDToolkit` adds after the other three, makes those refusals,
  and answers a row a policy denied with `access.refused` (see Changed). `DatabaseRefusal.From(exception)`
  gives what it reads from a failed save, a duplicate key or a policy's denial with the index, table and
  columns the database named, for a translation of your own.
- **`ExpectVersion`.** `context.ExpectVersion(aggregate, version)` in `DDDToolkit.EntityFramework` says
  which version of an aggregate the client last saw: another loaded version is a
  `ConcurrencyConflictException` before anything changes, and the same version leaves the save to compare
  as it does, so a change made after the load is the same conflict. A request's `long? ExpectedVersion` goes
  in as it is, `context.ExpectVersion(aggregate, command.ExpectedVersion)`: `null` compares nothing, and the
  save compares the version loaded, so one line after the load serves a client that names a version and one
  that does not. See [The version the client saw](docs/entity-framework.md#the-version-the-client-saw).
- `IsFixedAfterInsert()`, in `DDDToolkit.EntityFramework`, says a property never changes once its row is
  saved: Entity Framework throws when a save would change it, and a script with `WriteGrants` leaves its
  column out of the `UPDATE` grant.
- **Contexts from a pool.** A context registered with `AddPooledDbContextFactory` or `AddDbContextPool` is
  supported, with the same `UseDDDToolkit(services)` in its options callback: the whole save pipeline, the
  outbox, the outbox processor, the inbox and retention, and row level security, where each rental runs as
  its own caller and nothing of one renter is left for the next. `services.AddScopedFromPool<TContext>()`
  makes the context a scope asks for one taken from the pool, bound to that scope and given back with it:
  it binds the scoped context Entity Framework 10 registers for both pool registrations (10.0.0 and
  10.0.12 both do), and registers one where there is only a factory a host registered itself.
  `context.BindToScope(scopedServices)` names the scope whose services the in-process handlers of a context
  get, for a context rented from the factory, and `context.IsPooled()` says whether a context's options are
  a pool's. A binding lasts as long as its scope, also under a container that hands a registration a
  provider of its own rather than the scope itself: the scope keeps what was bound. See
  [Contexts from a pool](docs/entity-framework.md#contexts-from-a-pool).
- **An event log.** `outbox.KeepEventLog()` keeps the events a context saves in a table of its own,
  `modelBuilder.AddEventLog(Database)`: one `EventLogEntry` per kept event, written with the event's outbox
  row in the same save, with who acted, and never updated. `Keep<TEvent>()` and `Only(...)` choose the
  events, `IEventLogFields` fills columns of the module's own, and `KeepEventLogFor` gives retention a
  window for it. On Postgres every script of policies and every Supabase access file of the context ends
  with the table's guard: triggers that refuse an update, a truncate and the delete of a row younger than
  `keepFor`, for every role, the owner and a superuser included. Other providers have no guard. See
  [An event log](docs/entity-framework.md#an-event-log).
- `EntityFrameworkChecks.EnsureToolkitWired(context)` throws at start-up for a context built without
  `UseDDDToolkit`, or whose model and outbox disagree about an event log or an outbox table, and
  `RegisteredContexts` lists every context type of the container to check. See
  [Checking the wiring](docs/entity-framework.md#checking-the-wiring).
- **A scope around each inbound handler.** `ModuleIntegrationEvents<TContext>.Around(scope)` begins an
  `IntegrationEventScope` around each delivery to the module's handlers: before the inbox reads whether the
  message was applied, until its transaction committed, so the inbox's read, the handler's work and the
  inbox row run as one user. `IntegrationEventScopes.SystemBypassingRowAccess` runs them as system work past every
  row access rule. With
  `RequireExplicitCurrentUser`, a module without a scope does not run its handlers: the delivery fails with a
  `NoCurrentUserException` naming the module, and is tried again. See
  [Who the handlers run as](docs/integration-events.md#who-the-handlers-run-as).
- **An explicit current user, opt-in.** `services.RequireExplicitCurrentUser()` registers `CurrentUserOptions` with
  `RequireExplicitCurrentUser` on. `CurrentUser` then throws the new `NoCurrentUserException` where nothing was begun
  and the host knows no user, instead of answering system work. That covers work outside a request in ASP.NET Core
  with the Supabase scheme, and `GetSupabaseUser()` of `DDDToolkit.Auth.Supabase.AzureFunctions` outside an HTTP
  trigger. The toolkit's own bookkeeping begins system work for itself: the outbox processor, retention and the
  receiver that pgmq, Wolverine and MassTransit deliver through. The handlers it calls run with nobody begun, inside
  the new `access.BeginNone()`, until something begins a user for them. The outbox poller, `OutboxBackgroundService`,
  begins system work before it resolves its processor, and with it its context. So whatever makes that context, such
  as a factory that chooses a data source by who is calling, sees the poller's rental as system work. An in-process
  handler that leaves changes unsaved on the outbox processor's context fails the message instead of having them
  saved with the mark as system work. The interceptor refuses system work without a scope unless code began it with
  `access.BeginSystemBypassingRowAccess()`, whichever source answered it. `PostgresRowLevelSecurityInterceptor.RequireExplicitCurrentUser`
  says whether the interceptor the contexts use was built with the option, for a start-up check. Without the option
  nothing changes. See
  [Requiring an explicit current user](docs/row-level-security.md#requiring-an-explicit-current-user).
- **Scoped system work.** `access.BeginSystem(scope)` begins system work inside a scope a module chose, such as its
  name. It runs as `PostgresRowLevelSecurityOptions.SystemInRole`, `ddd_system_in`, with the claims
  `{"role":"ddd_system_in","scope":"…"}`, so a policy can ask whose work it is. Its kind is
  `CurrentUserKind.SystemIn`. `CurrentUserKind.System` is system work without a scope, which runs past the policies.
  `access.BeginSystemBypassingRowAccess()` begins it. `BeginSystem` always takes a scope. With `SystemInRole` set to `null`, scoped system work fails before its query connects. See
  [The scoped system role](docs/row-level-security.md#the-scoped-system-role).
- **The scoped system role.** `ddd_system_in`, `PostgresRowLevelSecurityOptions.SystemInRole`, is a role
  that can neither log in nor bypass row level security, for the application's own work that should stay
  inside the policies. `PostgresRowAccess.SetupScript()` makes it and grants it to the login role, and a
  script or access file whose policies are for it makes it where it is missing and grants it to the role
  running the file; making it needs a role that may create roles. Both fail when a role of that name
  exists that can log in or bypass row level security, is a superuser, or has the privileges of a role
  that owns tables, and when the user's or the anonymous caller's role has its privileges. Like `anon` and
  `authenticated`, it needs privileges on your tables before its policies let it read or write anything.
  See [The scoped system role](docs/row-level-security.md#the-scoped-system-role).
- **Row access rules name roles by what they are for.** `RowAccessRoles.User`, `Anonymous` and `SystemIn` in a
  rule's `To` stand for the roles the host configures for those callers, and a script writes the roles a
  `RowAccessRoleNames` gives them: `authenticated`, `anon` and `ddd_system_in` by default, or with
  `RowAccessRoleNames.From(options)` the roles `PostgresRowLevelSecurityOptions` configures.
  `RowAccessRoleNames.From(options)` validates the options as the registration does, and throws
  `ArgumentException` for a role they would refuse. A role's own name keeps working. `PostgresRowAccess.Script`
  and `CreateStatements` take a `RowAccessExport` with the roles and the current user functions, and
  `PostgresRowAccess.Scripts` writes several contexts' scripts in the order to run them. See
  [One policy per command and role](docs/row-level-security.md#one-policy-per-command-and-role).
- **Row level security: token roles.** `PostgresRowLevelSecurityOptions.TokenRoles` maps the roles a
  signed-in user's token may carry besides `authenticated` to the database roles their queries run as,
  `options.TokenRoles["analyst"] = "desk_analyst"`, and a rule names such a role by the token role,
  `RowAccessRoles.Token("analyst")`, or `RowAccessRoles.TokenPrefix + "analyst"` in an attribute, so no role name
  is compiled into a module. `RowAccessRoleNames.TokenRoles` carries the map to a script,
  `RowAccessRoleNames.From(options)` fills it in, and the Supabase export takes it from
  `token:<role>=<database role>` pairs of `SupabaseRowAccessRoles`; a rule or a contribution for a token role
  nobody mapped is refused when the script is written. `PostgresRowAccess.SetupScript(options)` makes each
  mapped role `NOLOGIN NOINHERIT` and grants it to the login role, and a script whose policies name one
  makes it where it is missing. Both refuse a mapped role that can log in, can bypass row level security, is a
  superuser, has the privileges of a role that owns tables, or whose privileges the user's or the anonymous
  caller's role has, and refuse a scoped system role whose privileges a mapped role has. A mapped role is
  kept apart from the user's and the anonymous caller's role in the other direction too: both scripts refuse
  one that has the privileges of either, `grant authenticated to desk_analyst` say, since the holder of its
  token would then get every policy and every privilege written for those callers. A map to
  `SystemRole`, to the scoped system role or to `AnonymousRole` is refused where the options are registered.
  See [Token roles](docs/row-level-security.md#token-roles).
- `PostgresRowLevelSecurityOptions.UnknownTokenRole` says what a signed-in user gets whose token carries a
  role on no list: `Refuse`, the default (see Changed), or `Anonymous`, the anonymous caller's role and
  claims, with the modules' settings asked for an anonymous caller.
- **Settings of your own on the connection.** An `IRowLevelSecuritySettings`, registered with
  `services.AddRowLevelSecuritySettings<TSettings>()`, puts settings next to the role and the claims, in the
  same statement: every name it declares, to its value or to `''`. Names are checked when the interceptor is
  built, `prefix.name` in lower case, not `request.*`, one owner each, and not `ddd.current_user_mark`, which marks a
  transaction the caller was set for; a value for a name a provider did not declare fails the connection. See
  [Settings of your own](docs/row-level-security.md#custom-connection-settings).
- **Row level security through a transaction pooler.** `PostgresRowLevelSecurityOptions.Scope`, set to
  `RowLevelSecurityScope.Transaction`, sets the caller's role, claims and settings for one transaction at a
  time, so nothing lives on a session and a pooler that hands each transaction another server connection,
  PgBouncer in transaction mode or Supabase's transaction pooler, carries nothing from one client to the
  next. A command outside a transaction gets `RESET ROLE; CALL "ddd".use_current_user(…);` in front of its text, in
  the same round trip; a transaction a context begins, or is handed with `UseTransaction`, gets the settings
  as its first statement, and so does a `TransactionScope`; a save always runs in a transaction, the
  context's `AutoTransactionBehavior` being set to `Always`; and a
  command that would end the transaction or change the role itself, `COMMIT` or `SET ROLE` in SQL of your
  own, is refused. `No Reset On Close` and port 6543 are allowed in that scope. `PostgresRowAccess.SetupScript`,
  every script of policies and every exported access file make the procedure `ddd.use_current_user`, which only
  the role the application logs in as may call. `Connection`, as before, stays the default. See
  [How the settings travel](docs/row-level-security.md#settings-per-connection-or-per-transaction) and, for Supabase,
  [Through the transaction pooler](docs/supabase.md#the-transaction-pooler).
- `PostgresRowLevelSecurityInterceptor.Scope` says how long the settings last, as the interceptor read it
  when it was built.
- **A statement timeout per kind of caller.** `PostgresRowLevelSecurityOptions.StatementTimeouts` gives a
  user's, an anonymous caller's or the system's statements a `statement_timeout` of their own, in the
  statement that sets the caller. Postgres applies a timeout stored on a role when that role logs in, not
  when a session switches to it, so without this every caller ran under the login role's. A kind left out
  gets the login role's own again. See
  [A statement timeout per caller](docs/row-level-security.md#a-statement-timeout-per-caller).
- **Connections for SQL of your own.** `CurrentUserConnections`, registered with
  `services.AddCurrentUserConnections(provider => dataSource)`, opens a connection, or begins a transaction, with
  the current caller set as a context's connections have it, for SQL a module sends outside Entity
  Framework. A context handed such a connection or transaction finds the caller there. See
  [SQL of your own](docs/row-level-security.md#raw-sql).
- **Set-shaped questions in row access rules.** A question only the database answers may answer with a
  set, an `AccessSet<T>`, which a rule asks with `Contains`: `TicketsIWatch.Ids().Contains(ticket.Id)`
  becomes `"Id" = ANY (ARRAY(SELECT "desk".tickets_i_watch()))`, which Postgres asks once per statement, as
  an InitPlan, and answers through the key's index. An access function with
  `Shape = AccessFunctionShape.Set` answers with the keys of every aggregate it allows, as
  `RETURNS SETOF`, and gets `Ids(...)` in place of `Allows(key)`; one whose whole question is about the
  aggregate's entities reads their table alone. `[AccessFunctions]` classes declare questions of their own
  without a body, `[AccessSet]` for a set and `[AccessScalar]` for one value, which the generator implements
  to throw `DatabaseOnlyException`; a scalar question with no argument that reads the row is asked once, as
  `(SELECT f())`. A comparison with a scalar question is SQL's own, `=`, `<>`, `<` and so on, which is
  unknown for a caller the question does not know, a policy's no, and stays unknown under `!`. See
  [Set-shaped questions](docs/row-level-security.md#set-shaped-access-functions).
- **Access functions over the entities of an entity.** Inside an `Any` over one of the aggregate's
  collections, an access function may ask the entity about its own entities in the same way, as deep as the
  model goes: `ticket.Comments.Any(comment => comment.Reactions.Any(reaction => reaction.User == user.Id))`.
  The inner question becomes an `EXISTS` inside the outer one, joined to the entity it is asked of, and reads
  that entity, the caller and the function's parameters. A set-shaped function over them still starts from the
  first entities' table and never reads the aggregate's. Asking one of the aggregate's own collections from
  inside another stays DDD00039. See
  [Asking the aggregate's entities](docs/row-level-security.md#access-functions).
- **Access functions that take more than the aggregate.** `Allows(aggregate, caller, ...)` may take strings,
  numbers, flags, `Guid`s and ids after the caller, which become the SQL function's parameters after the
  key, and the generated `Allows(key, ...)` takes them too. A contract declares such a question,
  `static partial bool Allows(TKey key, ...)` or `static partial AccessSet<TKey> Ids(...)`, and the
  generator implements it. The generated class also has `RowAccessOwner`, `RowAccessParameters` and
  `RowAccessShape`, which the Supabase build hands to `RowAccessFunction.For`.
- **Function names relative to the module.** A function named without a schema, `tickets_i_watch`, is
  relative to its owner, the module its assembly declares or the `Owner` of the class's
  `[AccessFunctions]`: its logical name is `desk/tickets_i_watch`, and a script creates it in the schema of
  the context that maps its aggregate. A contract's generated `Name` is its logical name, so a definition in
  another module matches it. `PostgresRowAccess.Scripts` and the Supabase build resolve a logical name a
  rule of one module asks to the function another module defines; `PostgresRowAccess.FunctionNamesOf`,
  which names the functions of the contributions of a `RowAccessExport` too, and
  `RowAccessExport.FunctionNames` do it for a script of one context. Two functions that would be one in the
  database, one `schema.name`, are refused, whichever contexts write them. A module's schema may have any
  name Postgres keeps (see Changed, every schema the toolkit writes is in double quotes). See
  [Names relative to the module](docs/row-level-security.md#function-names-relative-to-the-module).
- `DateTimeOffset.UtcNow` and `DateTime.UtcNow` in a rule are the database's `now()`, where they were
  DDD00039.
- DDD00051 reports an argument of a set-shaped question that reads the row, which would make the database
  ask the set once per row, and DDD00052 a function named without its schema in an assembly that declares
  no module, on a class without an `[AccessFunctions]` owner.
- **Column rules: a stricter permission for one column.** A policy cannot see which column a statement changes, so a
  rule for changing a row has to let through whoever holds any permission that changes it, and whoever holds one then
  changes every column. `Columns` on a row access rule, `[RowAccess<Project>(RowOperations.Change, Columns =
  [nameof(Project.State)])]`, makes it a column rule: one condition more, for a change of those columns alone. The rule
  is written where the other rules are, and nothing goes on the aggregate. The export writes it as a trigger, `BEFORE
  UPDATE OF` the columns, firing only where one of them changes, that asks the rule of the row as it was and as it is
  about to be, as a policy for `UPDATE` asks a rule, and raises `42501` with a message that names the rule. The row's
  policies still apply: a column rule allows nothing they refuse. Several column rules on one column add up, and the
  columns the same rules hold share one trigger. A value object is every column it is stored in, and `"Planned.From"`
  one of them. Every role a caller's statement runs as is held, the roles the rules are for, the user's, the anonymous
  caller's, each mapped token role's and any other role a policy lets change the table, and a held role no column rule
  is for may not change the column; the application's own work, the scoped system role and the bookkeeping role, passes
  unless a rule names it, and so does the tables' owner. A rule that reads only the row's key, as a set-shaped question
  about its id does, is asked once per changed row while the key stays, rather than twice; a trigger runs per row, so a
  statement that changes the column in many rows asks a set once for each, where a policy asks it once per statement.
  The trigger's function has an empty search path: DDD00038 reports a `Sql.Call` in a column rule that names its
  function without a schema, and a `Sql.Raw` there names every table and function with one. A column rule's
  `RowAccessSql` starts with `{columns}`: `RowAccessRule.ForColumns` makes one from it for a script of your own,
  `RowAccessRule.For` refuses it, and an export of an earlier version stops at the placeholder it does not know rather
  than write the rule as a policy for the whole row. `RowAccessRule.Columns` and `IsColumnRule` say what a rule is; the
  Supabase build lists a rule's columns from its attribute. DDD00038 reports `Columns` with an operation besides
  `Change`, and a name that is no property of the aggregate or of a value object it holds, or is a collection of its
  entities; a collection of values stored in the row, such as an array of strings, is one column. The export refuses a
  property the model stores in no column of the aggregate's table, naming the rule. See [Column
  rules](docs/row-level-security.md#column-rules).
- **An access guard of the database refuses as a policy does.** A trigger that raises SQLSTATE `42501` with the hint
  `ddd:access.refused` (`DatabaseRefusal.GuardHint`) is an access guard's refusal: through `UseDDDToolkit` a save it
  refuses throws a `RefusalException` with the code `access.refused` and the kind `NotPermitted`, a 403 from a route and
  a `RefusalError` from a mutation, with what the save threw as its inner exception, where it ended as a
  `DbUpdateException`, a 500. The log line names the guard by the constraint it raised with, and the table where it is
  known: "the guard projects_owner_stays"; like a policy's refusal, it is an information line when the request's access
  check, asked again, refuses as well (`RequestInHand.StillPassesAsync`), and a warning otherwise.
  `RowAccessModel.Refusal(guard, message)` writes the statement for a trigger written in a contribution, `RAISE
  EXCEPTION USING ERRCODE = 'insufficient_privilege', CONSTRAINT = ..., HINT = 'ddd:access.refused', MESSAGE = ...;`,
  and a trigger written by hand says the same; one that raises `42501` without the hint fails as before. Every access
  guard the toolkit writes raises it: the trigger of a column rule, the Membership package's lock on an owner column,
  and Tenancy's triggers on what a seat is, on a seat's status, on what a role's starter role gave it and on who changed
  a row; the triggers that hold what may never be, whoever writes, keep their codes. The code stays `42501`, which the
  Data API answers with a 403 and a pgTAP test expects, and the caller learns nothing of the guard: its name belongs to
  the schema, and the warning carries it. The mark is the hint, which a `RAISE` hands on as written and Postgres never
  translates, so it reads the same in any server language. `DatabaseRefusal.From` reads such a failure as
  `DatabaseRefusalKind.GuardRefused`, with the guard's name as `Constraint`, for a save and for a statement of your own,
  such as an `ExecuteUpdate`, which no interceptor answers. The Membership start-up check refuses a database whose owner
  lock was written without the hint, until the new access file is applied. The other guards are not compared at
  start-up: a database whose access files an earlier build wrote refuses without the hint, a failure of the server,
  until the new ones are applied. See [When the database refuses](docs/row-level-security.md#when-the-database-refuses).
- **Row access contributions: policies a package ships.** A package declares itself a contributor with
  `[assembly: RowAccessContribution(typeof(X))]`, a class that implements `IRowAccessContribution`, and the
  Supabase export of every application that references the package, directly or through another project, writes
  it: referencing the package is the consent. The build makes the class in the project that runs the export, in
  a class it writes into `DDDToolkit.RowAccessContributionsOfPackages.g.cs`, from the static members the
  application marks with the attributes the class's constructor names with `[FromApplication(typeof(TMark))]`:
  exactly one member marked, or the parameter's default where none is; every member marked, `Every = true`; or,
  with a generic mark, the class closed over the mark's type arguments once for every member so marked.
  `[assembly: LeaveOutRowAccessContribution(typeof(X))]` leaves a package's out, or, with `Context`, out of one
  context's access file. The application's own contributions, a module's trigger say, it lists with
  `[assembly: UseRowAccessContribution(typeof(X))]` in that project; an assembly that declares a module offers
  its contribution with `[assembly: RowAccessContribution]` rather than writing it, so a module's SQL is written
  only where it is listed, and DDD00069, a warning, reports one the project does not list. DDD00054, a warning,
  reports a package's contribution whose data the application does not mark, DDD00071 a marked member it cannot
  use or two marked where it takes one, DDD00072 a package's contribution the project lists again, or a class
  derived from it, and DDD00073, a warning, a line to leave out that names no contribution a package writes or a
  `Context` that is no context. A package puts `[ApplicationMark]` on each of its marks, as Tenancy's and
  Membership's have it, and a library that marks a member it does not make public, which the exporting project
  would not see, is DDD00070 where the member is declared.
  For every context, the export asks each contribution for SQL functions, policies and statements written from the context's model
  (`RowAccessModel` writes the table and column names, column types and stored values), and writes them into
  that context's access file under a comment naming the contribution, its assembly and the assembly's version,
  and for a package's the package's class and assembly without a version (`IPackageRowAccessContribution`, which
  the class the build writes implements), so a release that writes the same SQL leaves the file as it is:
  the functions with the access functions, in the order they ask each other; the policies with the rules', a
  permissive one merged with theirs for the same table, command and role, a restrictive one apart; and the
  statements last. A contributed function is created in the context's default schema with
  `SET search_path = ''`, runs as its caller unless it says `SecurityDefiner`, is asked by its logical name,
  `owner/name`, and is executable by its `GrantTo` and no other role but its owner: a policy for another role
  that asks it, itself or through an access function, is refused, naming the rule and the function. A
  contribution can keep tables to itself, and a rule or another contribution that would add a policy to one is
  refused, as are two policies of one name on a table; a statement may make a `SECURITY DEFINER` function only
  for a trigger, with `SET search_path = ''`. A context whose only row access is a contribution gets an access
  file, and its migrations start with the drop. `RowAccessExport.Contributions` and `SupabaseMigrationOptions.RowAccessContributions`
  hand contributions to a script of your own and to an export by hand. An access file is normalized to the
  files' own line endings before it is written or compared, so a contribution whose SQL carries the platform's
  line endings, as SQL taken from Entity Framework does on Windows, does not make every build write another
  file. See [Policies a package ships](docs/row-level-security.md#policies-a-package-ships).
- **A contributed function may return rows of named columns.** `ContributedFunction.Returns` takes
  `TABLE ("TicketId" uuid, due timestamp with time zone)` next to a type and `SETOF` a type: each column a name,
  in double quotes or plain, and a type, and nothing else. The Supabase export's check that a function keeps
  what it returns covers the columns.
- **A contributed function Postgres folds into the query that asks it.** `ContributedFunction.Inlinable` is for
  a function that answers rows for other queries to read, as a view would: the script writes it without
  `SET search_path = ''`, which Postgres does not fold a function with, so a query over it is planned over the
  tables it reads, with their indexes and the caller's policies. Only a function that runs as its caller, is
  `STABLE` or `IMMUTABLE` and is one `SELECT` may say so; anything else is refused. See
  [Policies a package ships](docs/row-level-security.md#policies-a-package-ships).
- **A contributed policy may be a default, which a rule of the application takes the place of.** Who may see which
  rows is often the application's choice rather than a package's, so a contribution marks what a role reads a
  default: a permissive policy for `SELECT` with `Default = new ContributedDefault(Kept, Within)`. Without a rule
  about it nothing changes, and the script writes the policy as it always did. A `[RowAccess]` rule about the
  aggregate on that table that allows `Read` to the same role takes its place: the script writes the rule held to
  `Within`, AND-ed, and beside `Kept`, OR-ed, the rows the package's own work reads whatever the rule says, under a
  comment that names the rule, the default it replaced and the contribution. On a table the contribution keeps to
  itself that is the one rule taken, and it replaces the read of the aggregate's own table alone: a rule that allows
  anything but `Read`, or whose `To` names a role the default is not for, is refused, saying what the contribution
  lets a rule replace. A rule there that names no role is taken for the roles of the default rather than for the
  signed-in and the anonymous caller, so it is written in its usual form and a role the table is closed to stays
  closed; the comment above its policy says so. The tables of the aggregate's entities keep the policies of the
  contribution that keeps them, and a rule whose aggregate has an entity table that no contribution keeps is
  refused, naming that table, since there it would allow reading and nothing else. A default for another command,
  or a restrictive one, is refused. See
  [Policies a package ships](docs/row-level-security.md#policies-a-package-ships).
- `{user:claims}` in a rule's or a contribution's SQL is the caller's claims, `(SELECT auth.jwt())` on
  Supabase.
- **A resource's access, asked by its id.** `[ResourceAccessContract<TKey>(ResourceAccessSet.Seen)]` on an empty static
  partial class, in the contracts of the module that owns a resource, publishes the resources the caller sees, `Ids()`,
  and `ResourceAccessSet.HeldOn` those it holds a permission on, `Ids(string permission)`, for row access rules of any
  module to ask with `Contains`. The contract names the resource's id and the set, and no function: the generator writes
  the set into the rule's SQL by the id's full name, and the export writes the policy with the function a contribution
  says answers that set for the resource with that id, `Answers` on its `ContributedFunction` (`ResourceAccessAnswer`).
  A rule that asks a set no contribution of the export answers is refused when its file is written, naming the rule and
  the resource, and saying to write the contexts or modules together where the one that keeps the resource is left out;
  so are two functions that answer one set for a resource, or one whose parameters or result cannot answer it. The key
  is an id declared with `[EntityId<T>]`, the one `[AggregateRoot<Guid>]` has the toolkit write in the same project, or
  one a package's switch writes there, `[assembly: GenerateTenancyIds]` in a contracts project say, which a rule in that
  project asks as well. A contract of another shape, keyed by something that is no id, or declared in another module
  than the one whose assembly holds the id, is DDD00038: what a module publishes of its resources is its own to say.
  DDD00039 names the contract among what a rule may ask. See [A resource's access, asked by its
  id](docs/row-level-security.md#asking-about-a-resource-by-its-id).
- **Privileges from the policies.** `RowAccessExport.WriteGrants` has a script of policies write the
  privileges of its tables as well, read from the policies it holds: every privilege the script's roles and
  `PUBLIC` held on a table is taken back, and a role gets each command a permissive policy allows it,
  `USAGE` on the schema and on the sequences of a table it may add rows to, and `UPDATE` on the columns that
  may change. An outbox table and an event log take `INSERT` from whoever saves, an inbox table gives
  `SELECT` and `INSERT` to the scoped system role, and a rule that lets a role change rows it may not read is
  refused when the script is written. Those three tables have no policies, so on them a script also takes
  back what a role an earlier script named still holds: every holder that cannot log in and is held to row
  level security. Off by default for a script, which is then what it was. The Supabase build writes the
  privileges unless the project sets `<SupabaseRowAccessGrants>None</SupabaseRowAccessGrants>` (see Changed),
  and a module without a rule then gets an access file for its outbox. See
  [Privileges from the policies](docs/row-level-security.md#privileges-from-the-policies).
- **A login that owns nothing.** `RowAccessRoles.System`, `@system`, is the role the application's own
  bookkeeping runs as, `RowAccessRoleNames.System`, which `RowAccessRoleNames.From(options)` takes from
  `SystemRole` and the Supabase build from `system=<role>` in `SupabaseRowAccessRoles`. A script that names it
  makes the role, without a login and without `BYPASSRLS`, refuses one that is another caller's role, and with
  `WriteGrants` gives it the outbox, the inbox, the migration history and the rows of an event log that may go,
  and nothing else; on the outbox it updates only the four columns that say how a delivery went. Nothing a
  script writes changes while no rule or contribution is for `RowAccessRoles.System` and `WriteGrants` is off,
  also where a rule or a grant spells that role's name out. A host whose `SystemRole` bypasses row level
  security and that turns `WriteGrants` on writes its scripts with
  `RowAccessRoleNames.From(options) with { System = null }`, because such a role is refused as a bookkeeping role.
  `PostgresRowAccessChecks.EnsureLoginRoleOwnsNothingAsync` checks at start-up that the role the application
  logged in as owns and holds nothing, may create nothing in the schemas, may neither create roles nor
  replicate, and may switch to no role that is a superuser, bypasses row level security or owns something
  there, naming the role and every finding with its
  fix; a login role that owns a schema there is the role the migrations run as, and that is the one finding,
  with the one fix, to log in as a role of its own, and
  `EnsureRowLevelSecurityWired` that a context runs its commands as the caller. See
  [A login that owns nothing](docs/row-level-security.md#a-login-that-owns-nothing).
- `PostgresRowAccessChecks.EnsureLoginRoleMaySwitchToUserRolesAsync` checks at start-up that the role the
  application logged in as may switch to every role the context's interceptor switches to: the user's, the
  anonymous caller's, the scoped system role, `SystemRole` and the role of every mapped token role, and, where the
  settings last one transaction, that it may call `ddd.use_current_user`. The scoped system role is asked about where it
  exists: Supabase's access files make it only where a rule is for it or the grants are written, as they are
  unless the project turns that off, so an application whose rules name it nowhere and that writes its privileges
  itself starts without one. A role is switched to when a caller of its kind
  connects, so without the check a grant left out passes the start and fails that caller's first request. It
  asks as the login role itself, on the context's connection opened past the interceptor, because the system
  caller's role is one of those it asks about, and names each role that is missing or not granted with the
  statement that fixes it and, for a host whose Supabase build writes the login role's migration, the pair of
  `SupabaseRowAccessRoles` that maps the role, since there a role left out is a pair left out.
- **Forced row level security.** `RowAccessExport.ForceRowLevelSecurity` writes `FORCE ROW LEVEL SECURITY`
  after every `ENABLE` of a script, so a table's owner is held to its policies too. Off by default for a script;
  the Supabase build forces the policies unless the project sets
  `<SupabaseForceRowLevelSecurity>false</SupabaseForceRowLevelSecurity>` (see Changed).
  `PostgresRowAccessChecks.EnsureDefinerOwnersBypassAsync` checks that the functions that run as their
  owner are owned by a role that may bypass it, without which they would answer that nobody may do
  anything; it passes while no table is forced. See
  [Forcing row level security](docs/row-level-security.md#forcing-row-level-security).
- **Migrations of several services on one Postgres database wait for each other.** Entity Framework's migration lock
  on Npgsql is the context's history table, and the toolkit keeps a history per module, so two modules migrated side
  by side; where both made the same thing, a schema such as `ddd`, the second failed now and then with
  `23505: duplicate key value violates unique constraint "pg_namespace_nspname_index"`. Every context the toolkit wires
  on Postgres, with `UseDDDToolkit`, `UseDDDToolkitCore` or a design-time factory's `UseDDDToolkitDesignTime()`, now
  also takes one advisory lock for the whole database, in the migration's transaction before Npgsql's own:
  `DatabaseMigrationLock.PostgresStatement`, key `DatabaseMigrationLock.PostgresKey`. It holds for `Migrate()`,
  `MigrateAsync()`, `dotnet ef database update` and a migration bundle, lasts until the transaction ends, and is the
  database's alone, so services on another database never wait for it. On by default; a context leaves it out with
  `WithoutDatabaseMigrationLock()` after the toolkit's call. SQL Server and SQLite are unchanged: their lock is the
  database's already. See [Several services on one database](docs/entity-framework.md#several-services-on-one-database).
- **Rules that only narrow: `Restrictive = true`.** New in 3.2.0-preview.5. A row access rule marked
  `[RowAccess<T>(..., Restrictive = true)]` is written as a Postgres `AS RESTRICTIVE` policy: AND-ed with every
  permissive one, a package's included, so it takes away from what they allow ("only if") and never allows anything
  itself, where every other rule is OR-ed with the rest ("this is also allowed"). It gets a policy of its own per
  command and role, on the aggregate's table and its entities' tables, and on a table a package says follows the
  aggregate (`RowAccessContributionResult.Following`) with a condition about the caller alone. One that names no role
  narrows those of the signed-in and the anonymous caller that something lets use the table; one where nothing lets
  anyone use it is refused, naming it, and so is one with `Columns`. A question may now answer a row of the caller's
  own: `[AccessRow("name")]` on a method of an `[AccessFunctions]` class that returns the class a table is mapped to,
  read by field, `(SELECT q1."Region" FROM ...current_profile() q1)`, once per statement. See
  [Rules that only narrow](docs/row-level-security.md#restrictive-rules).

#### Supabase and Auth

- **`[SupabaseMigrations]` goes on the context, and the build writes its design-time factory.** The export always
  builds a context on Npgsql, pointing nowhere, with `UseDDDToolkitDesignTime()`, so the factory every module wrote
  by hand for `dotnet ef` and the export was the same eight lines. Marked, the context gets it from the package's
  generator: `OrderingContextDesignTimeFactory`, an `IDesignTimeDbContextFactory<OrderingContext>` beside the context,
  in its project, in a file of that name, public where the context is. `dotnet ef` finds it as it finds one written
  by hand, in the startup project or else in the context's assembly, and the export and the start-up check make the
  context as `dotnet ef` does with the host as its startup project: with a factory of the host's own for the
  context where it has one, and with the one beside the context otherwise. The factory calls
  `UseDDDToolkitDesignTime()` where the project references `DDDToolkit.EntityFramework`, and leaves the history where
  Entity Framework keeps it in a project that does not, as DDD00074 does. A factory of the project's own for the
  context wins, whatever else it makes: the build writes none and says nothing; for an export or a check in another
  project it is public, with a public parameterless constructor. Write one for a context that needs more at design
  time than Npgsql and the toolkit, `MapEnum` or a history table of its own; the start-up check's advice for a
  history recorded elsewhere says so for a marked context. A context the build cannot write one for, abstract,
  generic, without a constructor `new TContext(options)` reaches, with `required` members that constructor does not
  set, or in a project without `Npgsql.EntityFrameworkCore.PostgreSQL`, and that has none of its own, is DDD00031 at
  the context. The marker on a factory works as it did, for a factory in another project than its context, and a
  marked factory wins over every other factory of its context. See
  [Exporting as part of the build](docs/supabase.md#exporting-as-part-of-the-build) and
  [The design-time factory](docs/entity-framework.md#the-design-time-factory).
- **One `services.AddSupabaseMigrations()` registers every marked context for the start-up check.** The package's
  generator writes it into every application that is not a test project, whether the export is on there or not,
  with the list of every marked context, and every marked factory, the application references, each made by the
  factory beside it: `SupabaseMigrationsOfModules`, internal, in the namespace named after the application's
  assembly, with `All()` and the extension method, which calls `AddSupabaseMigrations(source)` for each; a top-level
  `Program.cs` imports that namespace for the call. A module that is added is checked with no change in the host,
  and no module registers its own. The list follows the references, not the registrations, so the check now names a
  registered context the application's services do not resolve, in its own words and with the per-context call to
  use instead, where it threw the container's error. A host with a parameterless `AddSupabaseMigrations()` of its own
  keeps it: the build writes the list alone, and no ambiguous call. Both generated classes carry `[GeneratedCode]`,
  so an architecture test tells them from the host's own code. `AddSupabaseMigrations<TContext, TFactory>()` and
  `AddSupabaseMigrations(source)` stay, for a host that checks some contexts and not others. See
  [Checking at start-up](docs/supabase.md#checking-at-start-up).
- **Roles and current user functions for the Supabase export.** `SupabaseMigrationOptions.Roles` and
  `SupabaseMigrationOptions.CurrentUserFunctions`, and in the build the project properties
  `SupabaseRowAccessRoles` (`user=…|anonymous=…|system-in=…|system=…`) and `SupabaseCurrentUserFunctions`
  (`uid=…|role=…|claims=…`). The pairs are separated by `|`, because MSBuild splits the export's variables
  at every `;`; a `;` fails the build, and an unknown key, a malformed pair, a role no policy can be for
  or a current user function that is not a call without arguments is an `error :` line. See
  [Roles and current user functions of your own](docs/supabase.md#custom-roles-and-current-user-functions).
- **The roles are said once, in the project file, and the host checks them against the database.** The build
  records `SupabaseRowAccessRoles` in an application whose project sets it, and that is not a test project, as
  `[assembly: AssemblyMetadata("SupabaseRowAccessRoles", "...")]` in a file of its own under `obj`, the way
  `DDD_Module` declares a module; a value with a `"`, a `\` or a `;` stops the build with the reason, since it
  is written as it is on every platform, and a value written over several lines is recorded on one.
  `AddSupabaseRowLevelSecurity` takes what it recorded as its defaults, read from the assembly whose code calls it,
  else from the application the host's environment names (`IHostEnvironment.ApplicationName`, the host's also where
  a library registers row level security or `WebApplicationFactory` runs the host in a test), else from the entry
  assembly, so a host whose export runs in it says a custom role or a token role there and nowhere in code; what the
  host's own code sets still wins, and a recorded value the export would refuse stops the registration with the
  export's message. Where the export runs in a project of its own, the property in a `Directory.Build.props` above
  both says it once. Every access file now ends by recording the roles it was written for as the comment on the
  `ddd` schema, and the start-up check `supabase.roles-match-access-files`
  (`SupabaseRowAccessChecks.RolesMatchAccessFilesCheck`, `EnsureRolesMatchAccessFilesAsync(context, cancellationToken)`
  by hand, which reads the roles from the context's interceptor), which `AddSupabaseRowLevelSecurity` brings,
  compares the roles each context on Postgres that runs as its caller switches to with that record. It runs as the
  login role, in the stage of the login and before `postgres.login-role-may-switch-to-user-roles`, and names each
  difference with the fixes on both sides: the pair of the host's own `SupabaseRowAccessRoles` or the line of its
  code, and the pair of the exporter's. A database without a record passes, and so does a host without a scoped
  system role, for that one; files without a bookkeeping role expect system work that runs as the login role or
  as one of the platform's roles. The next build writes a new access file for every module, which adds the record
  and nothing else. `PostgresRowLevelSecurityInterceptor.Options` is public, so such a check reads the roles a
  context really runs with. See
  [Roles and current user functions of your own](docs/supabase.md#custom-roles-and-current-user-functions).
- **The role the application logs in as, written by the export.** `<SupabaseLoginRole>sample_api</SupabaseLoginRole>`
  in the project that exports, beside `SupabaseRowAccessRoles`, and `SupabaseMigrationOptions.LoginRole` by hand,
  write the migration that makes that role, `{version}_login_role.sample_api.ddd.sql`: `NOLOGIN NOINHERIT`,
  and granted the roles the policies are written for, the user's, the anonymous caller's, the scoped system
  role, the bookkeeping role and the roles of the mapped token roles, and nothing else: no table, schema or
  function. A role of that name that is there already is refused, with a hint that names the fix, where it is a
  superuser, may bypass row level security, create roles or replicate, or has the privileges of a role without
  switching to it, also by a grant made while it inherited. Each role is granted in a statement of its own
  unless the role may switch to it already, so the file runs again without harm, and beside the migration of
  another database on the server that grants the same at the same moment. It makes the roles the access files
  make where none has yet, and needs the user's and the anonymous caller's to exist. The login and its
  password stay the deployment's. The file is written after every other file of the
  build and, as an access file, never again: when the roles change, the next build writes a new one that grants
  them as they are and takes back what the one before granted and no caller runs as any more, and `Check` fails
  until it is there. A name that is not a plain lowercase identifier, is a word SQL keeps, is one of Postgres's or
  Supabase's own roles or is one of the mapped roles is an `error :` line that says what to use; unset, nothing
  is written and every file is what it was. `Export` and `Compare` of the sources report it in one more report,
  after the sources'. See
  [The role the application logs in as](docs/supabase.md#the-role-the-application-logs-in-as).
- DDD00055 warns about a `[SupabaseMigrations]` factory whose assembly and whose context's assembly both
  declare no module: its files are named after the context's class, so the export would recognize none of
  them once the class is renamed.
- **Accounts before the first sign-in.** `IIdentityAccounts`, in `DDDToolkit.Identity`, is a port for the
  accounts people sign in with, as an application's own server code needs them: `InviteByEmailAsync` makes
  an account and has the identity provider mail the person, `CreateAsync` makes one under an id the
  application chose and mails nobody, `InviteAccountAsync` has an account the application made mailed by its
  id, the first time or again, and answers with an `IdentityInvitation`, `FindAsync` says whether an account
  was ever used, and `DeleteAsync` deletes one, for an erasure or for an account nobody came for. An account is known by its id: nothing looks one up
  by an address and no answer carries one. `IdentityAccountOutcome.Created` is answered only for an account
  the call made itself, just now, so an id the application holds is never that of an account somebody else
  registered first. An address that already has an account is an answer,
  `IdentityAccountOutcome.AddressTaken`, rather than an error, also for the later of two calls that arrive
  together, so the application goes on in its own way and tells whoever asked the same as for a new address.
  An account an invitation made, could not have mailed and could not take away again is an
  `IdentityAccountLeftBehindException` with its id.
- `DDDToolkit.Auth.Supabase`: `SupabaseAuthAdmin`, a client for Supabase Auth's admin API, for server code:
  `CreateUserAsync` makes a user, under an id of your own when you give one, `InviteUserAsync` has Auth mail
  a user its invitation by id, `InviteByEmailAsync` is Auth's own invitation of an address, and
  `FindUserAsync`, `UpdateUserAsync` and `DeleteUserAsync` work by id. An invited address that has an
  account is `SupabaseInvitationResult.AlreadyRegistered`. Nothing is
  retried and nothing is logged, and a refusal is a `SupabaseAuthAdminException` with the status and Auth's
  error code and none of Auth's text, so neither an address nor the secret key reaches a log; its
  `DuplicateKey` says the database refused a taken id, or an address that another call registered at the
  same moment. `SupabaseIdentityAccounts` is the adapter of `IIdentityAccounts` over it, and
  `services.AddSupabaseAuthAdmin(projectUrl, secretKey)` registers both. It takes the project as the bearer
  does, by the URL its tokens name, and calls Auth at `{projectUrl}/auth/v1`, where the bearer finds the
  project's keys, so a host writes one form of the address for both. An Auth server reached without the
  project's gateway is the one exception: the host hands the admin client the `SupabaseAuthOptions` it hands
  the bearer, `AddSupabaseAuthAdmin(supabase, secretKey)`, whose `AuthUrl` says where Auth answers for both.
  No redirect is followed, so the key goes to Auth's address alone: a handler of the host's own that follows
  redirects is refused, and so is an address in plain http to another machine unless the host sets
  `SupabaseAuthOptions.AllowPlainHttp`, for an Auth server on a private network of its own. Its
  invitation makes the user first and has Auth mail it after, because Auth's own invitation also mails a
  user who was there already, who in a project that lets anybody sign up can be a stranger's; a user whose
  mail could not be sent is taken away again, so the invitation can be repeated. See
  [Users before their first sign-in](docs/supabase.md#users-before-their-first-sign-in).
- `DDDToolkit.Auth.Supabase`: `SupabaseTokenHandler`, the token handler behind both the bearer scheme and
  `SupabaseTokenValidator`, for a host that checks tokens in a place of its own;
  `SupabaseAuthOptions.AuthUrl`, for an Auth server that answers elsewhere than `{ProjectUrl}/auth/v1`;
  `SupabaseAuthOptions.AllowPlainHttp`, for one that is reached in plain http on a private network of the
  host's own; and `SupabaseTokens.KeysAddressOf(authUrl)`. Every Supabase registration takes the project's URL,
  or one `SupabaseAuthOptions` that a host builds once and hands to each: `AddSupabaseJwtBearer` in
  `DDDToolkit.Auth.Supabase.AspNetCore`, `AddSupabaseAuth` and `AddSupabaseAuthAdmin`. Each reads it when it
  is called. See [Where Auth answers](docs/supabase.md#the-address-of-supabase-auth).
- `context.GetSupabaseUser()`, in `DDDToolkit.Auth.Supabase.AspNetCore`, is a request's own user: the user of its
  validated token, or `CurrentUserSnapshot.Anonymous`, whatever user was begun. So a host can begin it at the start of
  every request.

#### HotChocolate

- **Defaults for the packages' classes in a type that binds by convention.** New in 3.2.0-preview.14.
  `AddDDDToolkitTypes()` registers two more interceptors and extends one.
  - Membership's `MemberRole` and Tenancy's `RoleGrant` implement `IEntity`, so `DomainBehaviourFieldsInterceptor`
    removes their method fields. They no longer print `appliesAt(moment: DateTime!): Boolean!`. In preview.14 the
    interceptor read `[assembly: ToolkitPackage]` instead.
  - `PersonalDataAndBookkeepingFieldsInterceptor` removes the fields of members marked `[PersonalData]` or
    `[Bookkeeping]` from object, interface and input object types that bind by convention. A type class shows such a
    member with a resolver, or with `BindFieldsExplicitly()` that lists it.
  - `DisplayNameTypesInterceptor` names an object type or an interface type after the `[DisplayName]` of its class.
    `Placement<SeatId, OrganizationUnitId, RoleId>` is the type `Placement`. A name the application gives with
    `descriptor.Name(...)` wins. A display name that is no GraphQL name fails the schema build and names the class.

  The GraphQL docs gain a section on binding by convention. It also describes a trap in HotChocolate's generator. A
  resolver bound with `[BindMember]` to a member of its own name, such as `GetAddedBy` to `AddedBy`, disappears from the
  schema. See [Binding fields by convention](docs/graphql.md#binding-fields-by-convention).

- **Typed errors in mutation payloads.** `AddDDDToolkitMutationConventions()` in `DDDToolkit.HotChocolate`
  turns on HotChocolate's mutation conventions for every mutation and gives every payload an `errors` list
  typed by the toolkit: `RefusalError` (code, kind, and `field` from the refusal's `Field` argument),
  `InvalidValuesError` (code `invalid-value`, one `ValueFailure` per validation error), `BrokenRulesError`
  (its first violation, and every `RuleViolation`) and `ConcurrencyConflictError` (code
  `concurrency-conflict`), all implementing the interface `CodedError` (`ICodedError`): a code, a message
  in the reader's language and the arguments as `FailureArgument`s. A resolver declares nothing and only
  throws. An exception of a derived type is not matched and stays a top-level error, which
  `AddDDDToolkitErrors()` codes for a class derived from a refusal, an invalid value or a broken rule; queries
  keep `AddDDDToolkitErrors()`, whose error for a refusal that names its input carries it as
  `extensions.field`. In a Fusion source schema the error types are `@shareable`
  (`ShareableErrorTypesInterceptor`), so every module can have the conventions. See
  [Typed errors in mutation payloads](docs/graphql.md#typed-errors-in-mutation-payloads).
- **Enum values, spelled the host's way.** `AddDDDToolkitEnumValues(EnumValueSpelling.LowerSnakeCase)`
  spells the values of the application's enums `not_permitted`, as `JsonNamingPolicy.SnakeCaseLower` does
  for a REST API beside the schema; `UpperSnakeCase` is HotChocolate's own. A member with `[GraphQLName]`
  keeps its name, HotChocolate's own enums keep its spelling, and a member the lower spelling would turn
  into `true`, `false` or `null` fails the schema's build. `AddDDDToolkitErrors()` spells a refusal's `kind`
  extension the same way, from that one call, and as HotChocolate does, `NOT_PERMITTED`, in a schema that does
  not call it. See
  [Enum values, spelled your way](docs/graphql.md#spelling-of-enum-values).
- **GraphQL bindings for ids of other projects.** The generated `Add{Module}GraphQlRuntimeBindings()` also
  binds the ids and single value objects of the module's other projects that have no nested provider of
  their own, and the published ones of other modules (`[ModuleContract]`, or every public type of a contracts
  project): each to the default scalar of its
  value, with `SingleValueChangeTypeProvider<T, TValue>` as its converter and, for an identifier over a value
  a node id can carry, `SingleValueNodeIdSerializer<T, TValue>`, both new in `DDDToolkit.HotChocolate.Types`
  and both through `ISingleValue`. A module's domain and contracts projects therefore need no HotChocolate
  reference, and so no ASP.NET Core, and a project that declares no id of its own, such as a module's API
  project, still gets the method. An assembly that declares no module is left alone, and the bindings of
  projects that reference HotChocolate themselves do not change; where the module has such a project, whose
  bindings this one calls, what that one bound is not bound again. See
  [Bound by a project that does not declare it](docs/graphql.md#binding-ids-from-other-projects).
- **GraphQL types over an application's own records.** `AddDDDToolkitEntityNullability()` in
  `DDDToolkit.HotChocolate` makes every field of an object type with a key (`[EntityKey]`) nullable in the
  schema, except the fields of the key, whatever the type it is declared over says
  (`EntityFieldsNullableInterceptor`). A module can then declare its GraphQL types with HotChocolate's
  `[ObjectType<T>]` over the records its application layer answers, with nothing said per field, and a
  reference a gateway cannot resolve reaches the client as the object with its key and every other field
  `null`, without an entry in `errors`. Only the outermost nullability changes, and a type without a key and
  a type that is only its key are not touched. See
  [Types over your own records](docs/graphql.md#types-over-application-records).
- **A permission on a GraphQL field.** `AddDDDToolkitPermissionAuthorization()` in `DDDToolkit.HotChocolate` registers
  `PermissionAuthorizationHandler` on HotChocolate's own authorization: the policy of `[Authorize("<permission>")]` on a
  field is a permission, asked of the `IFieldPermissions<TParent>` a module registers for the type of the object the
  field belongs to. A refused field is `null` with the module's `RefusalException` at its path, coded by
  `AddDDDToolkitErrors()` as a refused query is, and the object and its other fields stay; an `IFieldPermissions` that
  asks through a data loader makes a batch of parents, as a rule a page, one question. A rule nobody can answer is
  refused, never allowed: a parent type with nothing registered, a field without a parent, a rule that names roles or is
  applied after the resolver or during validation. It replaces any other authorization handler of the application,
  HotChocolate's ASP.NET Core policies included. See [A permission on a field](docs/graphql.md#a-permission-on-a-field).
- **Paging by an id.** A generated struct identifier is a key HotChocolate's paging can order a list by:
  `OrderBy(order => order.Id)` and `ThenBy(order => order.Id)` in front of `ToPageAsync`, where HotChocolate
  answered "The key type is not supported". `SingleValueCursorKeySerializer<T, TValue>`, new in
  `DDDToolkit.HotChocolate.Paging`, writes the id into a cursor as HotChocolate writes its value, and the
  page after a cursor compares the column itself. The generated `Add{Module}GraphQlRuntimeBindings()` gains a
  line per struct identifier it binds, its own and those of other projects, that registers it when the method
  is called; `SingleValueCursorKeySerializer<T, TValue>.Register()` does the same by hand. A class
  identifier is not comparable and is not registered. The package gains no dependency: `ToPageAsync` itself
  is in `GreenDonut.Data.EntityFramework`, which the project that holds the context references. See
  [Paging by an id](docs/graphql.md#paging-by-an-id).
- **The schemas of a modular monolith, printed for tests.** `InMemoryFusionSchemas`, a singleton
  `AddInMemoryFusionGateway` registers: `PrintGatewayAsync(name)` is a gateway's composed schema as its endpoint
  serves it (`PrintGatewayAsync()` the one gateway's), `PrintSourceAsync(name)` one module's source schema with the
  directives the gateways compose by, `GatewayNames` the gateways, `SourceSchemaNames` every schema some gateway
  composes and `SourceSchemaNamesOf(gateway)` one gateway's, so a test compares each with a committed file. See
  [Your schemas in a test](docs/graphql.md#testing-your-schemas).
- **A field for one schema only.** `[GraphQLSchema("admin", OperationType.Query)]`, new in
  `DDDToolkit.HotChocolate.Attributes`, says that a class of fields belongs to the schema of that name and to no
  other: an administration schema at `/admin/graphql` beside the one every user is offered at `/graphql`. Its public
  static methods are fields of the operation type it names, bound as HotChocolate binds a `[Query]` method, data
  loaders and `[Lookup]` included. The module's `Add{Module}GraphQlRuntimeBindings()`, which every schema calls
  already, registers each marked class for the schema whose name the builder has (`IRequestExecutorBuilder.Name`),
  with no reflection over the assembly, so marking a class asks nothing more of the host; a project with a marked
  class gets the bindings even when it declares no id. A class without the attribute is in every schema, as before,
  and a project without a marked class is generated exactly as before. HotChocolate's own generator finds nothing
  in a marked class, which carries no `[Query]` and no `[QueryType]`, so it puts none of it into the schemas that
  call its registration. DDD00062 (an error) reports a marked class that carries something that generator
  registers, a blank schema name, a class generated code cannot name (generic, `file`, or private inside another),
  and what would lose a field without a word: an instance method, a class with no field, two methods that are one
  field, and an overload that takes a type another generator writes. See
  [A field for one schema only](docs/graphql.md#a-field-for-one-schema-only).
- **Several in-memory gateways in one application.** `AddInMemoryFusionGateway("user", ["tenants", "projects"])`
  registers a gateway by name that composes the source schemas listed for it and no other, each with options of its
  own, and `MapInMemoryFusionGateway("/graphql", "user")` serves it as an endpoint, answering the endpoint's builder,
  so `RequireAuthorization(...)` and a group's requirements apply as on a route. A schema may be in several gateways:
  `[GraphQLSchema]` says which schema a class belongs to, a gateway which schemas form one endpoint. A listed name no
  schema is registered under fails the mapping with the names there are; a second gateway of one name fails its
  registration; a gateway registered and not mapped fails the start, and so does one whose schemas do not compose,
  naming it. `InMemoryFusionGateway.DefaultName` is the name of the one gateway of every schema
  `AddInMemoryFusionGateway()` registers. See [Several gateways](docs/graphql.md#several-gateways).
- **A schema key, for the tools that read a gateway's schema.** GraphQL Codegen and the Relay compiler read a schema
  without a user. A request that carries the key the host reads at `GraphQL:SchemaKey` (never code: the environment
  variable `GraphQL__SchemaKey` or the host's secret store, and the same secret in the tool's environment) in
  `X-GraphQL-Schema-Key` reads a gateway's schema, by introspection or as the file at `?sdl` and `/schema.graphql`
  (behind a group's prefix in a group), past the endpoint's authorization, and reads nothing else: an ordinary
  operation still needs what the endpoint requires, and a document that could be read two ways, or that is no text,
  is decided by the endpoint. In Development a schema request needs no key. Elsewhere one without it is refused, a
  signed-in user's too: the file with 403, every `GET` that asks for it whatever operation it carries besides, and
  introspection with an error that names the header. `InMemoryFusionGatewayOptions.SchemaReaders` says otherwise per
  gateway: `DevelopmentOrKey` by default, `KeyOnly`, `Everyone` or `Nobody`, for the authorization, introspection
  and the file alike; `DisableIntrospection` in `ConfigureGateway` does not overrule it. The key is compared in
  constant time, has at least 32 characters or the mapping fails, and is never logged; a wrong one is logged as a
  warning without either key. It passes authorization through the application's
  `IAuthorizationMiddlewareResultHandler`, which `AddInMemoryFusionGateway` wraps for as long as the host's own lives,
  so a handler registered before it, a scoped one too, still answers every other refusal; one registered after it
  fails the mapping of a gateway by name and says so. A plain schema mapped with `MapGraphQL` does not take the key.
  See [Reading the schema from a tool](docs/graphql.md#reading-the-schema-from-a-tool).

#### Tenancy

- **Marks for the API layers on Tenancy's classes.** New in 3.2.0-preview.14.
  - `[PersonalData]` on the seat's `Identity`. The invitation's `Address` is not marked, because whoever may read
    invitations needs it.
  - `[Bookkeeping]` on the role's `FromStarterRole` and `PermissionsFromStarterRole`.
  - `[DisplayName]` on `Placement`, `RoleGrant`, `NamedUnit`, `SeatInTenant`, and on the managers' records
    `SeatOverview`, `PermissionReach`, `UnitRef`, `UnitInTree`, `TenantListing`, `TenantPage`, `IssuedInvitation` and
    `AcceptedInvitation`.
  - `[Internal]` on the role's computed `Facts`. The managers still read it in code.

  See [Tenancy's overview](docs/tenancy/overview.md) and [GraphQL](docs/graphql.md#binding-fields-by-convention).
- **`Placement` and `RoleGrant` implement `IEntity`.** New in 3.2.0-preview.15. They are entities with no id of their
  own. A seat and a unit identify a placement. A seat, a unit and a role identify a grant. Code that reads `IEntity`
  now treats them as entities. `DDDToolkit.HotChocolate` leaves their methods out of a type that binds by convention.
  `DDDToolkit.NewtonSoft.Json` fills their private setters. Preview.14 put `[assembly: ToolkitPackage]` on the package
  instead.

- **Tenancy**, the toolkit's first supporting domain: who somebody is in a tenant, and what they may do where in its
  organization. It comes in four packages:
  - `DDDToolkit.Supporting.Tenancy` holds the model, its rules, the managers and the access manager, with no
    database in it.
  - `DDDToolkit.Supporting.Tenancy.Abstractions` holds `[OfTenant]`, the marker a domain class of another module
    carries.
  - `DDDToolkit.Supporting.Tenancy.EntityFramework` holds `AddTenancy()` for a context of the application's own, the
    organization tree as a closure table, and the access queries as Entity Framework queries, on every provider.
  - `DDDToolkit.Supporting.Tenancy.Postgres` holds the same queries as SQL functions, and row level security policies.

  An application has its own ids and a class of its own for each of the package's aggregates: the tenant, the
  organization, the seat and the role. It declares a class where the class adds something, and the generator writes
  the class from one line where it adds nothing (below). The application may add to the catalogue: the starter roles a
  tenant starts with, permissions of its own, and marks on permissions that manage access. The managers provision a
  tenant, place seats, give roles and change them. Each change is held to who may give a role, and a tenant keeps an
  administrator. `TenantSelection` finds the seat a request's verified identity has in the tenant the request names.
  `[OfTenant]` on a class, or `ScopeToTenant` in a context, and Tenancy's save check keep a class's rows to a tenant,
  with a filter and a save check. A module asks where the caller holds a permission inside a query of its own, through
  `db.Tenancy()`. Every refusal has a code, with texts in English and Dutch. See [Tenancy](docs/tenancy/overview.md).
- **The supporting domains are published**: Tenancy as `Temp.DDDToolkit.Supporting.Tenancy`, `.Abstractions`,
  `.EntityFramework` and `.Postgres`, and Membership as `Temp.DDDToolkit.Supporting.Membership`, `.Abstractions`,
  `.EntityFramework` and `.Postgres`, at the toolkit's version. Each `.Abstractions` package holds the package's markers
  for domain classes and references `DDDToolkit.Abstractions` alone. Tenancy's generator and Membership's two
  generators ship inside their packages, not as packages of their own.
- **Tenancy: `TenancyAccessManager` says who acts and in which tenant, and begins the work that is not the caller's
  own.** Your code takes `TenancyAccessManager`, a class the generator writes closed over your ids, with no type
  argument. It is written in the global namespace of the project that declares Tenancy's classes, and in the root
  namespace of a project of another module that names its ids with `[assembly: TenancyIds<...>]` (below).
  `AddTenancy<TContext>()` registers the declaring module's class per scope, and `AddTenancyAccess<TRequests,
  TContext>()` the class of the module it is called for. The class keeps no state. It reads the current flow of work
  each time it is asked, so it follows every `Begin` made after it was handed out.
  - `access.CurrentUser` says who acts: `Id`, which is `null` for system work and for somebody who has not signed in,
    `IsAuthenticated`, `IsSystem` and `Role`.
  - `access.CurrentTenant` says which tenant the work acts in, and the seat in it: `Id`, `Seat` and `IsAvailable`.
    `Require()` returns the tenant, the seat and whether the work is system work (`BySystem`). It refuses a caller who
    is nobody with the refusal that caller was given, such as `tenancy.not-seated`.
  - `access.BeginSystem()` begins system work outside any tenant, for provisioning, in Tenancy's own scope, `tenancy`.
    `access.BeginSystem(scope)` overrides the core's `AccessManager.BeginSystem(scope)`, from which the access manager
    derives, and begins system work outside any tenant in that scope. `access.BeginSystemIn(tenant,
    actingSeat, scope)` begins system work in one tenant. `access.BeginTokenIn(tenant, seat, scope)` begins system work
    that answers a link carrying a token a seat made. Each lasts until its `using` ends.
  - `access.TenantsToSweepAsync(scope, cancellationToken)` reads the ids of the active and the suspended tenants, for a
    round of system work in each. It reads over Tenancy's own context, on a context of its own. On Postgres the
    function `tenants_to_sweep` returns them, to scoped system work of every scope, in no tenant.
  - Tenancy's queries over a context are `db.Tenancy()`, which the generator writes for your ids into the project that
    holds the context. `access.In(source, executor)` asks over a read source that is not Entity Framework.

  See [Keeping tenants apart](docs/tenancy/keeping-tenants-apart.md).
- **Tenancy: a manager per aggregate.** `TenantManager`, `OrganizationManager`, `SeatManager`, `RoleManager` and,
  where the application declares an invitation class, `InvitationManager` hold each aggregate's commands and reads.
  The generator writes each one closed over your classes, in the project that declares them, with no type argument
  (see Core, `[TemplateFacade]`). `AddTenancy<TContext>()` and `AddTenancyInvitations<TContext>()` register them per
  scope. Every project that sees the module's classes takes a `SeatManager` and names `SeatManager.SeatOverview`, the
  package's own types, without writing the nine types.
  - A method does not repeat its manager's noun: `seats.AddAsync(...)`, `roles.CreateAsync(...)`,
    `seats.OverviewAsync(seat)`.
  - A method that creates returns the new aggregate, and a method that changes returns the changed one:
    `ProvisionAsync` returns the `Tenant`, `AddUnitAsync` the `OrganizationUnit`, `GrantAsync` the `Seat`.
  - The reads return your own classes: `seats.ByIdAsync(ids)` the seats, `roles.ListAsync()` the roles, and
    `SeatManager.SeatOverview` your `Tenant`, `Seat` and `Role` objects. `roles.ManagesAccess(role)` says whether a
    role manages access.
  - A method that takes an aggregate takes your object or its id: `GrantAsync(Seat seat, Role role, OrganizationUnit
    at, ...)` beside `GrantAsync(SeatId seat, RoleId role, OrganizationUnitId at, ...)`. The object overload reads its
    id alone, and the manager loads and checks the aggregate as it does for the id.
  - `new TenantToProvision(...)` needs no type argument. It takes the ids an import or seeding fixes: `TenantId`,
    `RootId`, `AdminSeatId` and `RoleIds`.
  - The stores, `ITenancyStore<...>` and `IInvitationStore<...>`, and the token's `InvitationOfToken<...>`, are in
    `DDDToolkit.Supporting.Tenancy.Managers`, with the managers. A storage package implements them. The generator
    names the stores `TenancyStore` and, where an invitation class is declared, `InvitationStore`: global aliases
    closed over the application's classes, in the project that declares them and in every project above that sees
    them. A command that changes a field of the application's own on one of Tenancy's aggregates takes the store by
    that name.
  - HotChocolate's generator reads a manager's nested types in an API project as any type, so
    `[ObjectType<SeatManager.PermissionReach>]` works there. A `SeatOverview` carries the application's seat, identity
    included, so it is selected into a record of the application's rather than returned itself.
  - In the project that declares the classes the other generators do not see the managers. A module of one project
    with GraphQL types over the managers' records keeps one alias there, of exactly the manager's name, and gets no
    class.
  - Two modules that both declare Tenancy's classes name one module's managers with one line per manager,
    `[assembly: TemplateFacadeName("SeatManager", "CustomersSeatManager")]`, in that module's domain project, as
    DDD00075 in the host says.
  - A project above that gets CS0246 for a manager's name reads DDD00065 in the project that declares the classes. An
    alias of a manager's own name above that project is the compiler's error CS0576. An alias of another name still
    compiles, beside the class.

  See [The managers and the access manager](docs/tenancy/your-module.md#the-managers-and-the-access-manager).
- **Tenancy: `[Operator]` on a request, and operator work around the handler.** A request marked `[Operator]` lets
  through one of the application's operators and nobody else. Anyone else is refused with `tenancy.operators-only`
  before the handler runs. An operator is a signed-in user whose token carries one of
  `TenancyOptions.OperatorTokenRoles`.
  - On a command, the pipeline runs the handler as operator work. Operator work is system work recorded as the
    operator. The operator's identity is the current user's id, never an id a caller sends.
  - The work acts in the tenant of the command's `[ForTenant] TenantId Tenant` member. A request that names another
    tenant beside the command is refused with the new `tenancy.tenant-mismatch` (`TenancyRefusals.TenantMismatch`, of
    the kind `Invalid`).
  - With `[Operator(Tenant = OperatorTenant.FromRequest)]`, the work acts in the tenant the request names beside the
    command, without a seat. A request that names no tenant is refused with `tenancy.tenant-required`, and one that
    names a tenant nobody has with `tenancy.not-seated`.
  - With neither, the work acts in no tenant, which provisioning needs.
  - `Scope` names the scope of the work. The default is Tenancy's own, `tenancy`. A module's own command names its
    module's scope: `[Operator(Scope = "projects")]`.
  - On a query nothing begins. An operator reads across tenants through the database role of its token.
  - `[Operator]` stands for `TenancyAccess.Operator(tenant, scope)`. With a `[ForTenant]` member it stands for
    `TenancyAccess.Operator(forTenant, ...)`, which returns the new case `TenancyRequirement.OperatorIn<TTenantId>`.
    `TenancyRequirement.Operator` carries `Tenant` and `Scope`.
  - Tenant selection keeps the tenant an operator names. For a user with an operator's token role, selection looks the
    slug up and returns nobody with that tenant kept, `TenancyUser.OperatorNaming(tenant)`, whose `NamedTenant` is
    the tenant. `ISeatDirectory<TTenantId, TSeatId>` has `FindTenantAsync(slug, cancellationToken)` for it, and
    `TenantSelection` takes the operators' token roles.
  - The operator cases have a check of their own. `AddTenancyAccess<TRequests, TContext>()` adds it beside Tenancy's
    other check, and `AddTenancyOperatorAccess<...>()` adds it alone.
  - DDD00103 reports `FromRequest` beside a `[ForTenant]` member. DDD00104 reports `[Operator]` beside `[InTenant]` or
    `[RequiresPermission]`, which no operator meets. DDD00105, a warning, reports `Tenant` or `Scope` on a query's
    `[Operator]`.

  See [Operators](docs/tenancy/operators-and-history.md#operators).
- **Tenancy's ids are named once.** What an application calls of Tenancy is closed over its ids as far as each kind
  reaches. The managers and the access manager are classes the generator writes closed over the application's classes
  and ids (below), so the host, the tests and every project that sees the module's classes name no id.
  `AddTenancyDomainEvents`, `AddTenancyEventLog`, `AddTenancyReadModel`, `AddTenancyReadFunctions`,
  `AddTenancyInvitationEvents` and `db.Tenancy()` are template registrations, generated as `AddTenancy` is. Each is
  internal to the project that declares the classes, or to a project of their module where the context is:
  `outbox.AddTenancyDomainEvents()`, `log.AddTenancyEventLog()`, and `outbox.AddTenancyInvitationEvents<InvitationId>()`,
  whose invitation id is named as where invitations are registered. `ITenantSelection` is tenant selection without
  its id types. It is registered per scope as the same instance, unless a host registered its own before, so a host's
  middleware names no id. `TenancyWork.BeginSystemIn(tenant, seat)` infers both ids where a seat is given. That
  overload yields to the one for a seat that may be missing wherever the type arguments are written, so a bare
  `default` there still means no seat. A module that sees only Tenancy's ids says which of its ids they are with one
  line, `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId, RoleId>]` (see Core, `[TemplateIds]`). Its project
  with the line gets `TenancyAccessManager` in its root namespace. Its project that holds the context gets
  `db.Tenancy()`, `services.AddTenancyAccess<TRequests, TContext>()` and `modelBuilder.AddTenancyReadFunctions()`. The
  types generic over the ids keep their type arguments: `ITenancyQueries<…>`, the read model's rows,
  `TenantSelection<,>` for a person's own seats and `EfTenancyReadSource<,,,>`. See
  [Your ids, named once](docs/tenancy/your-module.md#calls-closed-over-your-ids).
- **Tenancy makes a new id with the id's own `Create()`, and the id options are gone.** `NewTenantId`, `NewSeatId`,
  `NewUnitId` and `NewRoleId` of `TenancyOptions`, and `NewInvitationId` of `TenancyInvitationOptions`, are removed. A
  manager makes the id of a new tenant, unit, seat, role or invitation with `TTenantId.Create()` and the rest, in code
  before the save. One given an id, for an import or seed data, still uses that one. Every option has a default, so
  `services.AddTenancy<TContext>()` and `services.AddTenancyInvitations<TContext>()` need no callback. The ids the
  switch writes and every `[EntityId<Guid>]` have a `Create()`. An id over a `long` declares its own, and a class over
  one that has none is DDD00067, since Tenancy's templates say `CreatesIds = true`. The managers, the stores and the
  registrations that make ids ask for `ICreatableEntityId<T>` of their id type parameters. See
  [How a new id is made](docs/tenancy/your-module.md#how-a-new-id-is-made).
- **One line instead of the classes that add nothing.** `[assembly: GenerateTenancyClasses]` has the generator
  write each of Tenancy's classes a project leaves out, `Tenant`, `Organization`, `OrganizationUnit`, `Role` and
  `Seat`, as the package ships it, and `TenantId`, `OrganizationUnitId`, `RoleId` and `SeatId` where no project of
  the module declares them; an organization shares its tenant's id. A class declared for its fields wins, and the
  switch writes the rest: `[SeatAggregate<SeatId>] public sealed partial class Seat` with a job title is declared
  over the `SeatId` the switch writes. `[assembly: GenerateTenancyIds]` writes the ids alone, for a module's
  contracts project that references the package; one that does not declares the ids, and the domain project's
  switch takes them. The invitation is never written: declaring it is what turns invitations on. See
  [Quick start](docs/tenancy/your-module.md#quick-start).
- **Tenancy's checks are start-up checks.** `AddTenancy` brings `tenancy.catalogue-builds`, `tenancy.contexts-wired` and
  `tenancy.unknown-stored-permissions`, which logs a permission a role holds that the catalogue has lost.
  `AddTenancyPostgres` brings `tenancy.explicit-current-user`, `tenancy.seated-token-roles`,
  `tenancy.system-in-role-confined`, `tenancy.system-reads-across-tenants` and `tenancy.policies-in-place`. The last
  three run before the read of the stored permissions, whatever order the two were registered in. A host runs them with
  `RunStartupChecks()`. The methods of `TenancyChecks` and `TenancyPostgresChecks` stay. See [The start-up
  checks](docs/tenancy/postgres.md#the-start-up-checks).
- **Tenancy: the save check comes with `UseDDDToolkit`.** `AddTenancy` brings it as the part `tenancy.save-check`,
  last, at the highest position there is (`TenancySaveInterceptor.PartName` and `PartPosition`). So it runs after the
  toolkit's own interceptors, after row level security and after any part of a host's own, and a row such a part adds
  is checked like any other. It goes on every context `UseDDDToolkit` wires: Tenancy's own context, where it also
  writes the closure and the rights a save changes, a module's context that keeps rows to a tenant, and a context that
  keeps none, which it passes over at its first save. No registration names the contexts Tenancy is for, because the
  options are built before the model that decides it. A module added later is kept to the tenant by the same call.
  `UseTenancy` stays, after `UseDDDToolkitCore`, and adds nothing to options that already have the interceptor. A
  context that keeps rows to a tenant cannot do without the save check, and `[OfTenant]` and `ScopeToTenant` state so
  in the model. Such a context without the save check, because nothing registered Tenancy or it was given the base
  alone, is refused at its first save, naming `AddTenancy` or `UseTenancy`. `UseTenancy` used to throw there.
  `tenancy.contexts-wired` and `TenancyChecks.EnsureWired` hold the contexts to the same, in the same words. They also
  check what only Tenancy checks: the save check after the toolkit's interceptors, and who acted where the history is
  kept. See [Keeping tenants apart](docs/tenancy/keeping-tenants-apart.md).
- **Tenancy: an administrators' starter role may list its permissions.** A `StarterRole` with `Administers` that lists
  no permissions makes a role that holds every live permission. One that lists permissions makes a role that holds
  those and no others, so an application can have administrators who run access without holding the permissions of
  its modules' work. The list must include every one of Tenancy's own permissions, `tenancy.history.view` among them,
  and every permission that manages access, itself or through a permission that implies it. `TenancyCatalogue.Build`
  refuses a starter role that leaves one out, and names each permission. A role that manages access is given only by
  a seat that holds its permissions that manage access, and an administrator gives every role. With a starter role
  that lists, marking another permission as managing access stops the application at start-up until the starter role
  lists that permission too. The list is what the administrators' role starts with. An administrator still puts any
  permission into a role, and gives itself a role that manages no access. On Postgres `starter_role_permissions`
  returns the listed permissions for such a starter role, so the access file written from the catalogue is the
  migration, as for any change of a starter role.
- **Tenancy: an administrators' starter role when the application declares none.** A catalogue that declares no
  administrators' starter role gets `TenancyStarterRoles.DefaultAdministrators` from `TenancyCatalogue.Build`: key
  `administrator`, named Administrator, for every shape, seeded on provision and listed first, with no permissions.
  So it holds every live permission, one a module adds later included. A tenant provisioned after that gets the
  permission with the role, and a tenant that has the role already gets it when the host syncs the starter roles
  (below). A tenant's first seat is given its role, so a catalogue need not name a starter role:
  `new ApplicationCatalogue(Permissions: ...)`, or `StarterRoles: []`. A catalogue that declares an administrators'
  starter role for one shape and not the other is still refused, and the problem says the default is added only when
  none is declared. While the default is added, a starter role of the application's with its key, or with one of its
  names ignoring case, Administrator or the Dutch Beheerder, is refused. The fix is to rename the starter role, or to
  declare it with `Administers: true`. `TenancyCatalogue.HasDefaultAdministrators` says whether a built catalogue has
  it. Its role is named by the application's `IStarterRoleTexts` first, by the starter role's key. Otherwise the
  package names it, in English or Dutch, from `TenancyStarterRoleTexts.resx` and its Dutch twin. On Postgres the access
  file written from the catalogue has the starter role, so `starter_role_permissions('administrator')` returns every
  live permission and `EnsurePoliciesAreInPlaceAsync` agrees with the catalogue the application runs. An application
  that switches to the default keeps its tenants' old administrators' roles. A change of shape then copies the
  default, and is refused while the tenant has a role of the same name.
- **Tenancy: a role made from a starter role follows its starter role.** A permission added to the catalogue later,
  a module's new permission in an administrators' starter role that lists none, or a permission added to a starter
  role, used to reach the tenants provisioned after it and never the roles tenants already had. Now a role remembers
  what its starter role gave it, `RoleAggregate.PermissionsFromStarterRole`. `FollowStarterRole` compares that with
  the starter role as the catalogue builds it now: a permission the starter role gained is added, one it lost is taken
  out, and what the tenant changed itself stays.
  - What a role remembers is always its starter role's permissions, so a role an import made from a starter role with
    permissions of its own keeps them.
  - A permission the tenant added that the starter role gains later is the starter role's from then on.
  - A permission the tenant took out that the starter role loses and gains again comes back.
  - A permission that is no longer live is never taken out.
  - An archived role, and a role whose starter role the catalogue no longer has, are left as they are.
  - A role stored before the column, or made from a starter role the catalogue did not have, has no record. It
    follows as if its starter role had given it nothing yet: it gains every permission of the starter role it lacks
    and loses none.
  - Each role whose permissions change raises `RoleFollowedItsStarterRole`: the tenant, the role, the starter role,
    the permissions `Added` and `Removed`, those of them that manage access, and who made the change. It is kept in
    the access history. The package sends no message.
  - The host turns it on with `builder.Services.SyncStarterRoles()`, a call of its own and no start-up check. It runs
    `IStarterRoleSync` once the host has started, in the background: every active and suspended tenant, one after the
    other, as Tenancy's system work in each. Each tenant gets one save that takes the access revision first, so a
    second run changes nothing and two instances at once commit a tenant once.
  - `AddTenancy` registers `IStarterRoleSync` for a host that runs it from a deployment step or an operator's
    endpoint. `RoleManager.FollowStarterRolesAsync` follows the starter roles in one tenant, for system work alone.
  - A role whose following would leave the tenant without an administrator is left as it is, and named in the
    answer. A permission that manages access follows the same rule.
  - The roles' table has a column more on every database, `PermissionsFromStarterRole`, nullable, which a migration of
    the application's adds. On Postgres no seat changes it (`tenancy_role_follows_its_starter_role`), and a role keeps
    the starter role it was made from (`tenancy_role_starter_role_is_fixed`). A role a seat adds names no starter
    role, or is an exact copy of one that remembers exactly the starter role's permissions. The sync writes under the
    policies, forced ones included.

  See [Starter roles after provisioning](docs/tenancy/roles-and-permissions.md#starter-roles-after-provisioning).
- **Tenancy: a unit has no kind, and an application needs no catalogue.** No access rule read a unit's kind. Tenancy
  only checked that it was one of the catalogue's, and kept it. So the package keeps none. An application that tells
  its units apart adds a field of its own to its unit class, an enum for example. It sets the field in a callback of
  the manager method that makes the unit: `TenantToProvision.ConfigureRoot` for the root, next to `ConfigureTenant`
  and `ConfigureFirstSeat`, and the new `configure` of `OrganizationManager.AddUnitAsync` (and of
  `OrganizationAggregate.AddUnit`) for every other unit. Each callback runs on the application's own class before the
  save. So the field is written with the unit, the class's rules judge it there, and a callback that throws saves
  nothing. `configure` runs before the organization takes the unit in, so one that throws leaves the organization as
  it was, for a later save in the same scope too. `OrganizationManager.ListUnitsAsync` returns the application's own
  units, whole, so a field of the application's is shown with a plain `Select` and no read more. With the kinds gone,
  and the default administrators' starter role above, every part of `ApplicationCatalogue` is optional,
  `new ApplicationCatalogue()` included, and so is `TenancyOptions.Catalogue`. Left unset, Tenancy builds the
  catalogue from its own permissions and the modules', and every tenant starts with the default administrators'
  role. A program that builds the catalogue without the host's services calls
  `TenancyCatalogue.Build(TenancyPermissionsOfModules.All)`, the same catalogue (the modules' permissions, below). A
  catalogue holds what Tenancy decides access with and cannot know by itself: the starter roles a tenant starts with,
  permissions no module owns, and marks on permissions that manage access. See
  [What the catalogue is for](docs/tenancy/roles-and-permissions.md#what-the-catalogue-is-for) and
  [The kind of a unit](docs/tenancy/your-module.md#the-kind-of-a-unit). From 3.2.0-preview.1 or 3.2.0-preview.2:
  - Drop `UnitKinds` from `ApplicationCatalogue`, and the `UnitKind` records with it. `StarterRoles` may go too when
    it is empty. A positional `new ApplicationCatalogue(packs, kinds, ...)` becomes `new(starterRoles, ...)`.
  - Drop the root's kind from `TenantToProvision` (the fifth argument, `RootKind`) and the kind from
    `AddUnitAsync(parent, name, kind, ...)`, `OrganizationAggregate.AddUnit` and
    `TenancyInstances.NewOrganization`. To keep a kind, add the field to your unit class and set it with
    `ConfigureRoot: root => root.SetKind(...)` and `configure: unit => unit.SetKind(...)`.
  - `OrganizationUnitEntity.Kind`, `MaxKindLength`, its rule `KindIsSet`, `UnitSummary.Kind`,
    `OrganizationUnitAdded.Kind`, `TenancyCatalogue.UnitKinds` and `KnowsUnitKind`, and the refusals
    `tenancy.kind-invalid` and `tenancy.unknown-unit-kind` are gone. An event already stored keeps its `Kind`
    in its payload.
  - `AddTenancy()` no longer maps the units' `Kind` column, which holds your catalogue's keys. Add a migration.
    Without a field of that name on your unit class, it drops the column and the kinds with it. To keep them,
    add a field named `Kind` and map it as text (`HaveConversion<string>()` or a converter of your own). Mapped
    as a number, the migration cannot turn the stored keys into integers. Then make every stored key read as a
    member of the field's enum, because Entity Framework refuses a value the enum has no member for, and with it
    every load of that tenant's organization. Either store the enum by the keys you had, as the sample's
    `UnitKindKeyConverter` does for keys that are its members' names in lower case (a read ignores case), or
    have the migration rewrite the keys to the members' names before the column changes
    (`UPDATE ... SET "Kind" = 'HeadOffice' WHERE "Kind" = 'head-office'`), as a role that row level security
    lets through. On Postgres the package's export forces row level security on the table, so its owner is held to
    it as well.
- **Tenancy: a seat has no name, and the application shows it as it chooses.** No access rule read a seat's name.
  Tenancy kept one for convenience, though it owns no users. So the package keeps none, and what a person is shown by
  is the application's to decide, with a rule of its own: a name per tenant on its own seat class, the person's own
  name from the identity provider, or a profile of its own, the last two found by the seat's `Identity`. A field of
  the seat class is set in a callback of the manager method that makes the seat: `TenantToProvision.ConfigureFirstSeat`
  as before, and the new `configure` of `SeatManager.AddAsync` and of `InvitationManager.AcceptAsync`. Each runs once
  the caller and the invitation are checked and before the store has the seat. So the field is written with the
  seat, the class's rules judge it there, an event the class raises leaves with the seat's own, and a callback that
  throws saves nothing and leaves an invitation open. `SeatManager.ListAsync`, `ByIdAsync` and `WhoAmIAsync`, and the
  lookup of a person's own seats for a tenant picker, return the application's own seat class, whole, read in one
  statement and tracked by nobody. So a screen shows what the application chose with a plain `Select` and no read
  more. Seats come in the order of their ids, by the id's own comparison, so ids that are numbers come as numbers do.
  Renaming is a command of the application's own. See
  [How a seat is shown](docs/tenancy/names-and-languages.md#how-a-seat-is-shown). From 3.2.0-preview.1 or 3.2.0-preview.2:
  - Drop the first administrator's name from `TenantToProvision` (the seventh argument, `AdminDisplayName`,
    after `AdminIdentity`), the name from `AddSeatAsync(identity, displayName, ...)`,
    `AcceptAsync(token, displayName, ...)` and `TenancyInstances.NewSeat`, and the suggested name from
    `IssueAsync(..., displayName, ...)` and `TenancyInstances.NewInvitation`. To keep a name, add it to your seat
    class and set it with `ConfigureFirstSeat: seat => seat.Rename(...)` and `configure: seat => seat.Rename(...)`.
  - `SeatAggregate.DisplayName`, `MaxDisplayNameLength`, `Rename` and its rule `DisplayNameIsValid`,
    `SeatCommands.RenameAsync`, the event `SeatRenamed` (`tenancy.seat-renamed`), the invitation's
    `DisplayName`, `MaxDisplayNameLength` and rule, `OpenInvitation.DisplayName`, `SeatSummary.DisplayName` and
    `SeatOfUser.DisplayName` are gone, and `tenancy.name-invalid` no longer refuses a seat's name (`What`
    `display-name`, `Field` `displayName`). An event already stored keeps its payload. A `tenancy.seat-renamed`
    the outbox has not delivered yet fails as a name it does not know, so let the outbox empty before upgrading.
  - A storage of your own implements `ITenancyStore.ListSeatsAsync` as returning the seats themselves, read only.
  - `AddTenancy()` no longer maps the seats' `DisplayName` column, nor `AddTenancyInvitations()` the
    invitations'. Add a migration. To keep the seats' names, add a field named `DisplayName` to your seat class
    and map it as the package did, `HasMaxLength(200)`. The migration then leaves the seats' rows as they are, and
    drops the invitations' column with the names they suggested. On Postgres, export the access files again: the
    privileges on the invitations name one column less, and those on the seats one less too when you do not keep
    the name.
- **Tenancy: the overview of any seat of the tenant.** `SeatManager.OverviewAsync(seat, ct)` returns, for any seat of
  the caller's tenant, the `SeatOverview` that `WhoAmIAsync` returns for the calling seat: the application's seat,
  whole, with the tenant, the paths of the units it is placed at, the roles its grants name, every permission it holds
  now with where it reaches, and `AsOf`. Asked about the caller's own seat, it returns what `WhoAmIAsync` returns. It
  asks for nothing beyond what every read of the seat manager asks for, a seat of the tenant or system work in it. Who
  may see another person's access is the application's choice, which the request states:
  `[RequiresPermission(TenancyPermissions.SeatsManage)]` for an administration, for example, or `[InTenant]` where the
  database's read rules are the rule. What comes back is what the caller reads through the store, as the lists read
  seats:
  - On Postgres the policies give another seat's grants only where the caller may read them, and a read rule on the
    seat class decides which seats it reads. The roles and permissions are those of the grants that were read.
  - On another database, or in a context without row level security, every seat comes with all its grants and
    permissions, and the request's requirement is the only rule.
  - A seat the caller does not read is refused with `tenancy.seat-not-found`, which does not say why: one of another
    tenant, one that does not exist, or one a read rule leaves out.

  The permissions of an overview, a seat's own included, are worked out from the grants that were read, by the rule
  the rights are written by. They are no longer read from the rights, of which a database that keeps them shows a seat
  only its own. A seat's own overview holds the same permissions as before, in as many statements. The Tenancy
  sample's `SeatGrants`, which `GET /tenancy/seats/{seatId}/grants` and `seatGrants(seatId:)` at `/admin/graphql`
  send, selects its rows from it and states its own choice, `tenancy.seats.manage` for the whole tenant. The read it
  wrote itself, `ITenancyReads.GrantsOfAsync`, is gone, and a seat of another tenant is refused with
  `tenancy.seat-not-found`, a 404, where it returned no roles. See
  [Another seat's overview](docs/tenancy/names-and-languages.md#another-seats-overview).
- **Tenancy on Postgres: the database guards a seat's own columns, and leaves the application's columns to it.** The
  policy on the seats lets a seat change its own row, and lets a seat that manages seats or grants anywhere in the
  tenant change any seat's row. Every save of a seat writes its version, for a grant and a placement as much as for a
  status, so each of those commands needs the row. The policy stays that wide on purpose. The grants permission could
  be asked at the seat's units, but the policy is also all that lets the application's own commands write the row.
  The application cannot widen it, and narrows it column by column, so holding it to the units would decide for the
  application which of its fields a grants manager writes. The cost is that such a seat may write the version of any
  seat, as a seats manager anywhere could already. A policy cannot say which columns, so Tenancy holds its own columns
  beside it, one by one:
  - The id, the identity and the tenant change for no seat, whatever it manages, its own row included, and not for
    the tables' owner either. The trigger `tenancy_seat_identity_is_fixed` now holds the id as well, and refuses as an
    access guard, `42501` with the toolkit's hint, where it raised `check_violation`. So a save that changes one of
    them behind the aggregate's back is `access.refused`.
  - No manager of Tenancy changes them. Only Tenancy's system work in the seat's tenant passes, so a one-off of yours
    inside `access.BeginSystemIn(tenant)` can link a seat to the identity another sign-in provider gives the same
    person. The policies keep that to Tenancy's scope and its tenant. System work without a scope, a migration and the
    SQL editor change none of them.
  - The status stays held by `tenancy_seat_status_is_managed`, and the version is the row's.
  - Tenancy decides nothing about the columns your seat class adds, a job title for example. Each is as writable as
    the row until a [column rule](docs/row-level-security.md#column-rules) of yours holds it to the rule of your
    command. A table Tenancy keeps to itself takes column rules, since a column rule adds no policy.
  - An entity your seat class holds, a collection, is written with the seat's row by the same callers, and no column
    rule holds its table. Data that needs a narrower rule goes in a table of your own, or is held by a trigger in a
    contribution of yours.
  - Where the export writes privileges, the id and the tenant are no column a caller may update, as before, and
    Postgres refuses them before the trigger is asked.

  The next build writes the access file that changes the trigger. See
  [What the database guards on a seat](docs/tenancy/postgres.md#who-may-change-a-seats-columns).
- **Tenancy: containment is a setting, on unless you turn it off.** Containment is the rule that a seat hands on a
  permission that manages access only where it holds that permission itself. It is a rule of the access model, and the
  data stays sound without it, so the application decides it: `ApplicationCatalogue.ContainAccessManagingPermissions`,
  `true` by default, which `TenancyCatalogue.ContainAccessManagingPermissions` carries.
  - On, nothing changes. A role that manages access is given and taken away only by a seat that holds its permissions
    that manage access, there and for long enough, and never to itself. Only an administrator changes such a
    permission in a role or archives a role that holds one. Stopping or restarting a seat that holds one, and moving a
    unit, follow the same rule.
  - Off, a role or permission that manages access goes as one that manages none. A grants manager gives every role
    there, to anyone placed there for as long as it says, and to itself for no longer than it holds
    `tenancy.grants.manage` there. So whoever holds a permission that manages access administers what it reaches.
  - Either way, roles that manage no access go as before, a move gives the mover nothing, a tenant keeps its last
    administrator, a seat keeps its identity and tenant, and which permissions are marked stays as marked.
  - System work in a tenant is never held to it. A handler that checked something of the application's own, a quiz
    passed for example, gives the role inside `access.BeginSystemIn(tenant, seat)` with containment on, for the calling
    seat and with a role the application chose, never one the request named.
  - On Postgres the database holds a seat to the part a statement shows: which roles that manage access it gives,
    changes and takes away where, never to itself, such invitations, and stopping a seat that holds one. How long,
    changes of a role's permissions and moves stay with the managers, as before.
  - The export reads the setting where it reads the rest of the catalogue, on the part marked `[TenancyCatalogue]`,
    and writes it into the access files. On Postgres the policies on the grants and the invitations, and the trigger on
    a seat's status, ask the new function `permission_is_contained(permission)`, where they asked
    `permission_manages_access`. It returns the permissions that manage access while containment is on, and none once
    it is off.
  - `EnsurePoliciesAreInPlaceAsync`, the start-up check `tenancy.policies-in-place`, compares that function with the
    catalogue the host runs with. It refuses a database written with containment the other way round, and says which
    way each one is and what the difference would let through or refuse.

  The next build writes the access file with the function. An application that leaves the setting alone applies it
  and changes nothing else. The sample keeps containment on, writes nothing for it, and pins it with its marks in a
  test. See [Containment, on or off](docs/tenancy/roles-and-permissions.md#containment-on-or-off).
- **Tenancy on Postgres: who reads the seats is the application's to say.** What a member may see of the other people
  in its tenant is a product choice. So Tenancy's read of the seats is a default, and so is who besides the seats
  managers at its unit reads an invitation. Without a rule nothing changes, and the access files are what they were.
  - A read rule on the application's own seat or invitation class, written in the usual form,
    `[RowAccess<Seat>(RowOperations.Read)]`, takes the place of the default for signed-in users, held to the calling
    seat's tenant.
  - What Tenancy's own work reads stays, whatever the rule says: a person's own seats in every tenant, which the
    tenant picker and the history's policy read; every seat of the tenant to a seat that manages seats, grants or units
    anywhere or roles for the whole tenant, which the managers load and the policies on the placements and the grants
    read; and an invitation to the seats managers at its unit. So a rule stricter than the default breaks none of
    Tenancy's own commands, and a rule that lets every seat through stays in the tenant.
  - A rule changes what a read of the seats returns: a query of yours, the seat manager's lists and lookups,
    `tenant_seats()`, which modules read Tenancy through, and `db.Tenancy().Seats()`, which reads it. So Membership's
    admission on a member list joined to Tenancy takes only a seat the caller reads, and refuses another with
    `member-not-active`, as it refuses a seat that does not exist.
  - A rule changes nothing Tenancy's queries about the caller and about rights return, since `current_seat`,
    `units_where_i_hold_permission`, `seats_holding_permission_at`, `tenant_administrators` and the others run as their
    owner. It hides a seat's row, and the seat is still there: the placements keep Tenancy's read, so every member
    still reads every seat's id and where it is placed.
  - Who writes a seat or an invitation stays Tenancy's, and so do the reads of its other tables. The tenants and the
    organizations are read as the tenant picker needs. The roles are read by Tenancy's queries as their caller. The
    units, the tree, the placements, the grants and the rights are no aggregate's own table of the application's. A
    read rule on the tenant, the organization or the role class is refused, naming the table.
  - The building blocks are `TenancyRowAccess`'s functions: the caller's tenant and seat, where it holds a permission,
    and the new `SeatsInMyUnits<TSeatId>()`. That is the seats placed at a unit the caller is placed at or at a unit
    below one, so every placed seat to a seat placed at the root, which the new function `seats_in_my_units()`
    returns. The docs write Tenancy's own default with them.

  The next build writes the access file with the function. The sample keeps both defaults: its people work across
  units and see each other, which is the default. Its `TenancyChoicesExportTests` run the exporter's build step with a
  read rule on its seat, and with containment off, and find the default's policy and `permission_is_contained`, the
  one change to the access file. See
  [Who reads the seats](docs/tenancy/postgres.md#default-read-policies-for-seats-and-invitations).
- **Tenancy on Postgres: narrowing the organization.** New in 3.2.0-preview.5. A restrictive rule on the application's
  organization, seat or role class narrows Tenancy's own policies there: on the organization its units and the closure
  of its tree as well, and on the seats their placements and grants (see Entity Framework and row level security,
  `Restrictive = true`).
  - `TenancyRowAccess.CurrentSeat<Seat>()` is the calling seat's own row, through the new `current_seat_row()`, which
    runs as its owner. So a rule reads a field of the application's seat class,
    `CurrentSeat<Seat>().Kind == SeatKind.Employee`.
  - A restrictive rule on a tenant or an invitation is the new DDD00100. `CurrentSeat<T>()` over another class than the
    seat class is the new DDD00101. Both are errors.
  - Tenancy's own work keeps working under such a rule, every command of it. A seat the rule keeps out of the
    organization still reads what a unit is called: `OrganizationManager.UnitsByIdAsync` reads through the new
    `units_named()`, which runs as its owner, for the ids asked alone, and returns a name, a path and a depth.
    `OrganizationManager.ListUnitsAsync` returns such a seat no units, and its overview names the units it is placed
    at.
  - The tenant picker, the seat a request acts as, and the overview of a seat kept out of the organization read what
    each of the person's tenants is called through the new `identity_tenant_names()`. It runs as its owner and returns
    a tenant's id, slug and organization's name, and nothing more. So the picker names every tenant, to an employee
    and to a seat the rule keeps out alike, before a tenant is chosen. At that moment a rule that asks the caller's
    seat has no seat to ask about. The organizations themselves stay closed to that seat.
  - On a provider without policies the names are read from the organizations, as before.

  See [Rules that narrow the organization](docs/tenancy/postgres.md#restrictive-rules).
- **Tenancy: a module states its permissions once.** A module declares its permissions as the public constants of a
  static class marked `[Permissions]`, each with its level, the attribute that says where it is asked: `[AtTenant]`
  for the whole tenant, `[AtUnit]` at a unit, or Membership's `[On<TResource>]` on a resource with members. It states
  them nowhere else.
  - Tenancy's generator ships inside `DDDToolkit.Supporting.Tenancy`, in `analyzers/dotnet/cs`, and is no package of
    its own. It writes the module's list from the constants, `DeclaredPermissions.All`, under the module the project
    declares. Each permission gets its summary, or its level's `Description`, as its text, and the `Implies` and
    `Retired` its level says. The text is translated as a refusal's text is, under the permission's name
    (`IFailureLocalizer.Text`).
  - It writes `TenancyPermissionsOfModules` into every application that references Tenancy, the program the modules
    are composed in, whether it declares a module or not. It writes it as well into every library that references
    Tenancy and declares no module with `DDD_Module` or `[assembly: Module]`. The class is internal, in the namespace
    named after the project's assembly, with `All`, every module's permissions one list after the other, and
    `services.AddTenancyPermissionsOfModules()`, which adds them as one contribution.
  - The host makes that one call, and the Supabase export hands Tenancy's row access contribution the same lists (see
    Changed). So neither names a module, and a module that is added reaches both with the next build. While no module
    declares a permission, `All` is empty and both still compile.
  - A `[Permissions]` class that is not static, a constant without a level and a permission declared twice are the
    new error DDD00092. A list a module marks `[TenancyPermissions]` by hand would state its permissions a second
    time, and is DDD00095.
  - The same list added twice, by the host's call and by the module's own `AddTenancyPermissions`, is refused at
    start-up with one problem that names its permissions and the call to take out.
  - A starter role that names a permission the catalogue does not know, and a query about one, say how a module's
    permissions reach the catalogue. A host that leaves the call out meets that message.
  - `AddTenancyPermissions` stays, for permissions added by hand. The start-up check on Postgres that compares the
    database's functions with the catalogue the host runs with stays as well. The host and the export are two
    programs, and build the same catalogue only while they reference the same modules.

  See [A module states its permissions once](docs/tenancy/roles-and-permissions.md#declaring-a-modules-permissions).
  From 3.2.0-preview.1 or 3.2.0-preview.2:
  - Declare each module's permissions as the constants of a `[Permissions]` class, each with its level, and take
    `services.AddTenancyPermissions(thatList)` out of the module's registration.
  - Call `services.AddTenancyPermissionsOfModules()` once in the host, with `using <the host's assembly name>;`
    in a top-level `Program.cs`. The export lists no permissions either. It finds the modules' lists itself, and the
    application marks its own part of the catalogue `[TenancyCatalogue]` (see Changed).
- `ITenancyStore<…>` is what the managers ask of a storage. The Entity Framework store implements it, and so does a
  store of your own. Among its members are `ListSeatsAsync(tenant, only, ...)` and `ReadOrganizationAsync(tenant,
  ...)`, the application's own seats, all or the ones among the ids given, and its organization with its units, each
  read only; `ListTenantsAsync`, for `TenantManager.ListAsync`; and `AdministratorsAsync` and
  `RightsAMoveChangesAsync`, which returns `MoveReach` rows. What the managers ask about every seat's rights, they ask
  the store, which a storage answers from wherever it can. `ITenancyReadSource.SeatsHoldingPermissionAt` is a default
  interface member, so a read source of your own need not implement it.
- `db.Tenancy().SeatsHoldingPermissionAt(permission, unit)`: the active seats that hold a permission at a unit now,
  held there or above it, as a query that composes into a module's own. A seat learns about each holder whose grant
  it may read: itself, any other seat at a unit where it manages grants, seats or units, and every holder when it
  manages roles for the whole tenant. System work in a tenant learns every holder of that tenant. On Postgres the
  function `seats_holding_permission_at` returns it for a seat, by the same rule.
- **Tenancy: sets of permissions in one statement.** `db.Tenancy().UnitsWhereIHold(permissions)` returns every pair of
  a unit and a permission the caller holds there. `RolesWithPermission(permissions)` returns every pair of an active
  role and a permission it grants, and `UnitsUnder(unit)` the unit and every unit below it. Each is one query, composes
  into a module's own, and checks its permissions against the catalogue. Each returns nothing to nobody and the whole
  tenant to system work in it. See
  [Showing what a caller may do in a list](docs/tenancy/who-may-do-what.md#showing-what-a-caller-may-do-in-a-list).
- **Tenancy: the read model carries access facts only.** The rows a module maps of Tenancy's, the views of
  `AddTenancy` and `AddTenancyReadModel` and the read functions of `AddTenancyReadFunctions`, carry ids, permissions,
  periods, statuses, a unit's parent, and a role's starter role and permissions. They carry no text that is shown to
  people. So a module cannot read a name of Tenancy's in a query of its own. It returns ids, and asks the managers for
  the names, by id. The managers' lists and `WhoAmIAsync` read Tenancy's own seats, roles and units.
- **Tenancy: names, by id.** `SeatManager.ByIdAsync`, `RoleManager.ByIdAsync` and `OrganizationManager.UnitsByIdAsync`
  return the seats, roles and units with the ids given, to whoever works in the tenant, a seat or system work, with no
  permission asked. A seat comes as the application's own seat, whole. A role comes as the application's own role,
  with `roles.ManagesAccess(role)` for whether it manages access. A unit comes as a `NamedUnit<TUnitId>`, its id, name,
  path from the root and depth, whichever unit the caller is placed under. An id of another tenant, or of nothing, is
  left out of the answer without a word. A read takes at most `MostIds` ids, 200. More is the new refusal
  `tenancy.too-many-ids`, with texts in English and Dutch. A read costs the same statements however many ids it
  carries. See [Names](docs/tenancy/names-and-languages.md#names).
- `TenancyModel.ReadsBeyondAccessFacts(model, schema, tables)`: what a module's model maps of Tenancy's beyond
  the rows of the read model, one sentence per finding: a type of the module's own on a table, view or function
  of Tenancy's, or a property added to a row, a shadow property included. Empty for a model that reads the
  read model alone, and for Tenancy's own. A test of the application holds every module's context to it. See
  [What a module reads of Tenancy](docs/tenancy/who-may-do-what.md#what-a-module-reads-of-tenancy).
- **Tenancy: which token roles hold seats.** `TenancyOptions.TenantSelection.SeatedTokenRoles`
  (`TenantSelectionOptions`) lists the token roles `TenantSelection` seats, `authenticated` by default. A signed-in user
  whose token carries another role is nobody in every tenant, `tenancy.not-seated`, and nothing is looked up for them.
  On Postgres, Tenancy's contribution closes its own tables and every table kept to a tenant to the database role of
  each mapped token role, with a restrictive policy. `EnsureSystemInRoleIsConfinedAsync` also fails when such a role
  has the scoped system role's privileges, or the privileges of the user's role, or may execute a function in
  Tenancy's schema, by a grant of its own or with the privileges of another role it was given. The access files give
  Tenancy's functions to signed-in users and to the scoped system role alone.
  `TenantSelection.SeatsOfAsync<TSeat>(caller)` lists a person's own seats in every tenant by the same rule, none for
  a token role that holds no seat. `TenancyPostgresChecks.EnsureSeatedTokenRolesAreSignedInUsers` fails at start-up
  for a seated token role that reaches the database as any role but a signed-in user's.
- **Tenancy: operators.** `TenancyOptions.OperatorTokenRoles` lists the token roles of your own staff who look across
  tenants. An operator holds no seat. Tenant selection returns nobody for it, and registration refuses a token role
  that is on both lists. `TenancyOptions.IsOperator(caller)` says who an operator is, for the access check and for
  `TenantManager.ListAsync` alike.
  - `TenantManager.ListAsync(after, size)` lists every tenant by slug, a page at a time, with its name and its count
    of active seats, to an operator and to nobody else (`tenancy.operators-only`). A page it cannot give is
    `tenancy.page-size-invalid` or `tenancy.cursor-invalid`. It reads as the operator and never as the system.
  - A request an operator sends is marked `[Operator]`, and a command marked so runs as operator work (above).
  - On Postgres, `TenancyRowAccessContribution` takes the operators' token roles, which the application marks
    `[TenancyOperators]`, and writes their policies. The role each is mapped to reads every row of Tenancy's tables
    and of the access history, and writes none. On a module's table kept to a tenant it reads what a rule of the
    module admits, and writes nothing. Operator work writes as scoped system work.
  - The export refuses an operator's token role that is mapped to no database role, to the role of a signed-in user
    or to a role another token role shares. `EnsurePoliciesAreInPlaceAsync` checks that the options and the database
    agree.

  See [Operators](docs/tenancy/operators-and-history.md#operators).
- **Tenancy: what a request requires, and the check that decides it.** `TenancyRequirement` is the set of cases a
  command or query declares where Tenancy is the one that knows, spelled with `TenancyAccess`:
  - `InTenant()`, a caller who works in the tenant;
  - `AtTenant(permission)`, a permission held at the tenant's root;
  - `AtUnit(permission, unit)`, a permission held at a unit or above it, closed over the application's unit id from
    the argument;
  - `Operator(...)`, one of the application's operators (above).

  Each is refused with Tenancy's own refusal codes. A request handed to a manager states the first thing that manager
  asks, which the request itself can name. The manager asks again after the access check, and keeps the rules only it
  can read, such as who may give a role that manages access or whether a unit may move. So a caller it would refuse
  first is refused by the access check with the same refusal code and permission. A request states each case with
  Tenancy's attributes: `[InTenant]`, `[RequiresPermission(permission)]` for the whole tenant or with `[AtUnit]` on the
  unit, and `[Operator]`, with `[ForTenant]` on the tenant a command names. The generator turns them into the call.
  - System work is no requirement but a scope, begun around the work with `access.BeginSystemIn(tenant)` and the
    other `Begin` methods. A request system work sends in a tenant states `[InTenant]`. A handler that acts in a tenant
    asks `access.CurrentTenant.Require()` which, and whether it runs as system work (`BySystem`). Tenancy refuses system
    work outside any tenant there.
  - Tenancy's own commands that only system work may call, provisioning a tenant and suspending, reactivating or
    closing one, refuse everyone else with `access.system-only`.
  - Every name for system work in the C# API follows the core's `AccessManager.BeginSystem(scope)`:
    `BeginSystemBypassingRowAccess()`, Tenancy's `access.BeginSystem()` and `access.BeginSystemIn(...)`, and
    `TenancyWork.BeginSystem` and `TenancyWork.BeginSystemIn` for code generic over the ids. The database roles `ddd_system` and `ddd_system_in` keep their names.
  - `services.AddTenancyAccess<TRequests, TContext>()`, in `DDDToolkit.Supporting.Tenancy.EntityFramework`, adds the
    checks that decide the cases to the checks of one module's request interface. It is generated closed over the
    application's four ids in the module that declares Tenancy's classes, and in a module with
    `[assembly: TenancyIds<...>]`. Only a permission for the whole tenant or at a unit reads: one statement, over the
    module's own context, on a context of its own where a factory is registered. The packages reference no
    dispatcher.

  See [What a request requires of its caller](docs/tenancy/who-may-do-what.md#what-a-request-requires-of-its-caller).
- **Tenancy: who acted.** `TenancyActor` names who made a change, with ids only: a seat, an operator's verified
  identity, the system with its scope, or a link's token. Every Tenancy user that can change something carries one,
  `TenancyUser.Actor`. Operator work, which `[Operator]` begins on a command, is recorded as the operator it is
  carried out for. `access.BeginTokenIn` begins system work that answers a link's token. `AddTenancy` puts
  `TenancyActedByAccessor` around the `IActedByAccessor` registered before it, so an event log says `seat`,
  `operator`, `system` or `token`. An accessor registered as a scoped service is refused there, since the wrapper is a
  singleton. `TenancyChecks.EnsureWired` refuses a context that keeps the access history when an accessor registered
  after `AddTenancy` took its place.
- **Tenancy: every event says who made the change.** Each domain event of Tenancy's ends with `By`, the
  `TenancyActor` of the caller whose command raised it. So an event about a tenant, a unit or a role is closed over
  the seat id as well: `TenantSuspended<TenantId, SeatId>`, `OrganizationUnitAdded<TenantId, OrganizationUnitId,
  SeatId>`, `RoleCreated<TenantId, RoleId, SeatId>`. `AddTenancyDomainEvents` takes the four id types.
  `RolePermissionsChanged` names the permissions that came in and went out, `Added` and `Removed`. The methods of the
  aggregates that raise an event take the actor as a last argument, `by`, which the managers fill. On a tenant, an
  organization and a role those methods are generic over the seat id, so a call that names nobody names the type
  (`tenant.Activate<SeatId>()`). `TenancyInstances.NewTenant`, `NewOrganization` and `NewRole` take the seat id as a
  type argument. As JSON, a `TenancyActorKind` is its word, `seat`, `operator`, `system` or `token`
  (`TenancyActorKindJsonConverter`), whatever the serializer's options say about enums.
- **Tenancy: who changed a row.** `entity.RecordsWhoChanged()` adds six shadow columns to an entity kept to a
  tenant, who wrote the row first and who changed it last, each as a kind, a seat and an operator's identity,
  and Tenancy's save interceptor fills them from the Tenancy user. Who wrote a row first is fixed
  once the row is there. On Postgres the contribution writes a trigger on every such table that holds a
  signed-in user to its own seat, keeps scoped system work from writing a seat's kind, and lets neither change
  who wrote the row first. The first save refuses a model that calls it on an entity that is not kept to a
  tenant, or on a derived type alone in a hierarchy stored in one table. See
  [Who changed a row](docs/tenancy/operators-and-history.md#who-changed-a-row).
- **Tenancy: the tenant of a row is fixed.** `[OfTenant]`, `ScopeToTenant`, and `AddTenancy` for Tenancy's own tables,
  mark the property that holds a row's tenant with `IsFixedAfterInsert()`. The save check refuses a row moved to
  another tenant, Entity Framework refuses the change as well, and privileges written from the policies leave the
  column out of `UPDATE`. It is configuration of the mapping, and needs no migration.
- **Tenancy: an access history.** `modelBuilder.AddTenancyEventLogTable(Database)` maps the event log with the
  tenant of each event on its row and an index on the tenant and the time, and `AddTenancy` registers what fills the
  tenant in. The new permission `tenancy.history.view`, which manages no access, reads it. On Postgres the
  contribution keeps the table to itself:
  - a person adds rows about their own seat in the tenant the connection names;
  - a seat with the permission for the whole tenant reads its tenant's rows;
  - system work reads its tenant's rows and adds rows in Tenancy's own scope, never as a seat;
  - an operator's role reads every row;
  - where the export writes privileges and the table lets rows go, the role of your own bookkeeping finds and removes
    the old ones.

  The history belongs in the context that maps Tenancy's tables, and the export refuses it in any other. See
  [Access history](docs/tenancy/operators-and-history.md#access-history).
- **Tenancy: the events that change access.** `log.AddTenancyEventLog()`, inside the outbox's `KeepEventLog`, keeps in
  the access history every event of Tenancy's that changes who may do what, in the save that raised it, with who made
  the change. The four renames change nobody's access and are left out. The outbox still stores them.
- **Tenancy's unique indexes say their own refusal.** A tenant's slug, a person's seat in a tenant, a role's name in a
  tenant, a tenant's root and a seat's primary placement each declare the refusal the manager gives for the same rule
  (`tenancy.slug-taken`, `tenancy.identity-has-seat`, `tenancy.role-name-taken`, the refusal of a second root and
  `tenancy.second-primary`). So a save that lost a race is refused the same way on SQLite and SQL Server as on
  Postgres, with nothing registered to translate it. The Tenancy sample's unique project number returns
  `projects.number-taken` the same way.
- **Tenancy: roles in the tenant's language.** `IStarterRoleTexts` gives a starter role's name and description in one
  language. The managers ask it when they make a role from a starter role: with `TenantToProvision.Language` at
  provisioning, and with the language passed to `TenantManager.ChangeShapeAsync` when a change of shape copies starter
  roles, `null` for the catalogue's own texts. Without texts or without a language a role gets the catalogue's. A
  translated name is checked like any role's name. See
  [Roles in the tenant's language](docs/tenancy/names-and-languages.md#roles-in-the-tenants-language).
- **Tenancy: the application's own fields at provisioning.** `TenantToProvision.ConfigureTenant` and
  `ConfigureFirstSeat` are called on the new tenant and its first seat before the tenant is activated. So the fields
  the application added to its classes are written in the save that provisions, and a callback that throws leaves
  nothing saved.
- Tenancy's refusals of kind `Invalid` name the input they are about in the `Field` argument: `name`, `description`,
  `reason`, `slug`, `until`, `permissions`, `identity`, `ids`, and `size` and `after` of `TenantManager.ListAsync`.
  `tenancy.tenant-required` names none, and no header either, in either language: "This request names no tenant.".
  How a request names its tenant is the host's choice. The Dutch texts have no word for the reader, neither the
  familiar nor the formal one. Which of the two fits is the application's choice, in a resx of its own added before
  the package's. `tenancy.not-permitted`, for example, is "Hiervoor is het recht {Permission} nodig." See
  [Refusals in English and Dutch](docs/tenancy/names-and-languages.md#refusals-in-english-and-dutch).
- **Tenancy: invitations.** Declare a class with `[InvitationAggregate<InvitationId>]`, map it with
  `modelBuilder.AddTenancyInvitations<TInvitation, TInvitationId>()` and register it with
  `services.AddTenancyInvitations<TContext>(...)`. `InvitationManager` issues an invitation for an address into a
  unit, with a role and an end for its grant. It lists a tenant's open invitations, cancels one, and accepts one with
  its token as a signed-in identity, which makes the seat, its primary placement and the grant in one save.
  - Issuing takes what adding the seat and giving the role take. A role that manages access is offered only by a seat
    that holds its permissions that manage access. Accepting asks the issuer's rights again, so an invitation never
    gives more than its issuer could give at that moment.
  - An invitation ends after `TenancyInvitationOptions.DefaultLifetime`, works once, forgets its address when it is
    over, and is refused for another address than the one the host says the identity has.
  - Its token is stored as a digest only, in a table of its own.
  - New events `tenancy.invitation-issued`, `tenancy.invitation-cancelled` and `tenancy.invitation-accepted`
    (`outbox.AddTenancyInvitationEvents`), each with who acted.
  - New refusals with English and Dutch texts: `tenancy.invitation-not-found`, `invitation-lapsed`,
    `invitation-used`, `invitation-cancelled`, `invitation-state`, `invitation-unbacked`, `address-mismatch`, and,
    with a `Field`, `address-invalid`, `invitation-lifetime` and `invitation-grant-ends-first`.
  - `TenancyTableNames` has `Invitations` and `InvitationDigests` as its last two names, and `TenancyTable` has
    `InvitationDigest`.
  - On Postgres the contribution writes the policies for both tables where the model maps them. An invitation is read
    by the seats that manage seats at its unit, and added by a seat that could make the grant itself. A trigger keeps
    what it offers as it was issued. The digests are read by no caller's role, and `invitation_of_digest` returns
    which invitation a token is for to Tenancy's own system work alone. The start-up checks cover them.

  A context that adds invitations needs a migration for the two tables and a new export of the access files. See
  [Invitations](docs/tenancy/invitations.md).
- **Tenancy under a naming of your own.** `TenancyTableNames.SnakeCase` names Tenancy's tables, and the two
  filtered indexes `AddTenancy` names itself, in snake_case, for a context that names everything else with a
  naming convention such as `UseSnakeCaseNamingConvention()`. `TenancyTableNames.RootIndex` and `PrimaryIndex`
  name those two indexes under any other naming; left out, they are named after their tables. Every
  other name, and every stored status, in the SQL Tenancy writes is the model's:
  - the conditions of the two filtered indexes read their columns by the names the model has when
    `AddTenancy` maps them;
  - the two indexes keep the names they are given, whatever a convention would name them after their table
    and columns, which for the root's index is the name of the plain index on the same column;
  - a row the store or a module reads from one of Tenancy's functions is mapped to no table, so a convention
    that names every entity type has no migration create one;
  - on Postgres the functions, policies and triggers name your tables and columns and compare a status with
    the value as it is stored, while the functions keep their own names and the columns they answer under, so
    a module's model is the same under every naming.

  Tenancy's tests on Postgres run under both namings. See [Your own naming](docs/tenancy/postgres.md#naming-tables-and-columns).
- Tenancy works with contexts from a pool: its tenant filter, its save check and its rights writer read the
  caller at each use, which its tests hold for saves through a pooled context, on SQLite and on Postgres, and on
  a data source of one connection. Its messages for a read across tenants that finds no context to make, and for
  a start-up check on Postgres that finds no context with Tenancy's tables, name `AddScopedFromPool`.
- `TenancyUsers.BeginNone()`: no Tenancy user until it is disposed, for a read that is no seat's and no
  tenant's made in the middle of somebody's work, as `access.BeginNone()` is for the toolkit's current user.
- **Tenancy on Postgres**, in `DDDToolkit.Supporting.Tenancy.Postgres`. Tenancy's rules as row level security, under
  the tenant filter and the save check. `TenancyRowAccessContribution` is written into every application that
  references the package, from the catalogue the application marks `[TenancyCatalogue]`. It writes Tenancy's queries
  as SQL functions, the policies on its tables and on every table kept to a tenant, and triggers. The triggers keep a
  tenant's administrator, back every right with a grant, keep the closure to the tree, and keep a seat, a placement and
  a grant to what they are about. The policies know which permissions manage access and which permissions a copy of
  each starter role holds, from functions written from the catalogue. `AddTenancyPostgres()` carries the tenant in the
  setting `tenancy.current_tenant`, turns the last administrator its trigger keeps into Tenancy's refusal, and requires
  an explicit current user. `TenancyPostgresChecks` checks at start-up that the host and the database are set up as the
  policies rely on. Modules ask Tenancy's functions in their rules through `TenancyRowAccess`. See
  [Row level security on Postgres](docs/tenancy/postgres.md).
- `TenancyStoreOptions`, with `DatabaseKeepsRights`: the database writes the rights and answers the questions
  about other seats' rights, so the save writes none and Tenancy's store asks the database's functions, which
  `TenancyFunctionNames` names. `AddTenancyPostgres()` turns it on. On SQLite, and on a Postgres without the
  package, nothing changes.
- **Tenancy on Postgres: a seat reads only its own rights, and the database writes them.** The policies let a seat
  read its own rights and no other seat's, whatever it manages. A grant is read by its own seat, by the seats that
  manage grants, seats or units at the grant's unit, held there or above it, and by the seats that manage roles for
  the whole tenant. Units, seats, placements, roles and the tree are every member's to read.
  - No caller writes a right, system work included. A trigger on the grants, the seats and the roles writes each right
    as the row it follows from is written, in the same statement, from `permission_is_live`, a function written from
    the catalogue like `permission_manages_access`. So retiring a permission writes a new access file, after which no
    function in SQL answers for it, whatever rights rows were written before.
  - A seat's status, which the rights follow, changes only by a seat that holds `tenancy.seats.manage` for the whole
    tenant and, at each grant of the seat that has not ended, the permissions that manage access of its role. The
    trigger `tenancy_seat_status_is_managed` refuses with `42501` and the toolkit's hint, so a command whose seat lost a
    permission between its check and its save is refused with `access.refused`. The triggers that hold what may never
    be raise `check_violation`.
  - A unit that has a parent is never left without one.
  - `rewrite_tenant_rights()` writes a tenant's rights again for Tenancy's own system work, after rows were written
    past the trigger.
  - The rule that a tenant keeps an administrator, and the check of a move, ask the database about other seats through
    `tenant_administrators()` and `permissions_a_unit_move_changes(...)`. They return ids, permissions and dates. The first
    returns each administrator whose grant at the root the caller may read. The second returns, to a seat that manages
    units at both parents of the move, the rights of other seats that the move changes.
  - Where the database returns nothing about a move, because it does not see the calling seat, the store fails and the
    move does not go through. Where it does see the seat, a grant started or ended between the check and the answer
    makes the move a `ConcurrencyConflictException`.
  - `EnsurePoliciesAreInPlaceAsync` checks `permission_is_live`, the trigger, those functions and that the store
    leaves the rights to the database. `EnsureSystemInRoleIsConfinedAsync` checks that no function of Tenancy's that
    runs as its owner is executable by every role.
- **Tenancy on Postgres: the unique index on a tenant's root is required.** `EnsurePoliciesAreInPlaceAsync` refuses a
  database whose units' table has no unique index that keeps a tenant's organization to a single root, the one
  `AddTenancy(database: Database)` maps. The policies keep a seat from making a second root. They do not hold
  Tenancy's own system work and the tables' owner, and a permission held at any unit without a parent is held for the
  whole tenant. The check finds the index by what it does, whatever it is called, and says which half is missing: the
  migration, where the model maps the index, or the context's `Database` in the call to `AddTenancy`, where it does
  not. See [The index on a tenant's root](docs/tenancy/postgres.md#the-index-on-a-tenants-root).
- Tenancy on Postgres: a unit is changed with the units permission at the unit itself or at its parent, which is the
  same rule by the tree. So a move by a seat that holds the permission at the old parent through one grant and at the
  new parent through another goes through, although the save removes the unit's old paths before it changes the unit.
- `AddTenancyReadFunctions` and the six read functions of Tenancy on Postgres, which `TenancyFunctionNames` names:
  `current_permissions`, `tenant_unit_paths`, `tenant_units`, `tenant_roles_with_starter_roles`, `tenant_placements`
  and `tenant_seats`. A module's context maps its read model to them in place of the views of `AddTenancyReadModel`, so
  its model names no table of Tenancy's, and `db.Tenancy()` asks in one statement all the same. Where the database keeps
  the rights, as `AddTenancyPostgres()` says it does, `db.Tenancy()` refuses a module's context that maps the views, and
  names `AddTenancyReadFunctions`. Tenancy's own context and every other database are asked through the views. The
  functions return the read rows' own column names, with a status as the name of its enum member, whatever Tenancy's
  tables and columns are called and however they store them. `TenancyModel.ReadsThroughFunctions` says whether a model
  does. `EnsurePoliciesAreInPlaceAsync` checks that the six functions are in the database as the contribution writes
  them, and that each returns exactly the columns of its row of the read model, in order. It names the function that
  differs. See [Modules read through functions](docs/tenancy/postgres.md#read-functions-for-modules).
- **Tenancy's functions that take the tenant as an argument**, for a policy that runs where the connection names no
  tenant, such as one on the path of a stored file or on a channel: `seat_in_tenant`, `seated_in_tenant`,
  `holds_permission_in_tenant`, `units_where_i_hold_permission_in_tenant` and `roles_with_permission_in_tenant` on
  Postgres, and `TenancyRowAccess.SeatInTenant`, `SeatedInTenant`, `HoldsPermissionInTenant`, `UnitsWhereIHoldInTenant`
  and `RolesWithPermissionInTenant` for a module's rules and access functions. They read no setting, and may be run by
  signed-in users alone. They answer for the seat the caller's verified identity has in that tenant, only while that
  seat and the tenant are active. A suspended seat, a suspended or closed tenant, a tenant the caller has no seat in
  and someone without a seat learn nothing, the tenant's roles included. See
  [Where the connection names no tenant](docs/tenancy/postgres.md#functions-that-take-the-tenant-as-an-argument).
- **Tenancy on Postgres: the reads across tenants run without a bypass.** The few reads Tenancy makes before any
  tenant is known do not run as system work without a scope, past the policies. Where the database keeps the rights,
  each runs as Tenancy's scoped system work, `BeginSystem(scope)`, in no tenant, where the policies show it
  no row. It asks a function that runs as its owner and returns ids or permissions only:
  - `role_permissions_in_use()`, which `TenancyChecks.UnknownStoredPermissionsAsync` asks, and
    `seats_of_identity(identity)` answer Tenancy's own scope alone;
  - `tenants_to_sweep()`, which `access.TenantsToSweepAsync` asks, answers every scope.

  None may be run by a signed-in user or by `anon`. So the role the application logs in as needs no reach past the
  policies for Tenancy, and nothing in Tenancy begins system work without a scope there but the start-up checks' reads
  of
  Postgres's catalog. On SQLite, and on a Postgres without the package, the reads run as the system.
  `EnsureSystemReadsAcrossTenantsAsync` proves those functions: each is there, runs as its owner with an empty
  `search_path`, has an owner that reads the table it answers from past the policies, and may be run by the scoped
  system role and by neither the user's role, `anon` nor `PUBLIC`. It also checks that the context that maps Tenancy's
  tables says who is calling, and that the permissions in use are answered to Tenancy's own scope and to no other. A
  host whose system role is not the tables' owner passes it. `EnsurePoliciesAreInPlaceAsync` checks that these
  functions and the ones that take the tenant are in the database, running as their owner.
- **The tenant of a row, said in the domain: `[OfTenant]`.** `[OfTenant]` marks the property of an aggregate root
  that says which tenant the aggregate belongs to, `[OfTenant] public TenantId TenantId { get; private set; }`. It is a
  fact about the aggregate, beside its `[Owner]`, so it goes on the domain class. It is in
  `Temp.DDDToolkit.Supporting.Tenancy.Abstractions`, namespace `DDDToolkit.Supporting.Tenancy`, a package of Tenancy's
  markers for domain classes that references `DDDToolkit.Abstractions` alone and no Entity Framework. Tenancy's package
  references it, so a project with Tenancy has the marker. A module's domain project that sees only Tenancy's ids
  references the new package and nothing else of Tenancy's.
  - The marker names Tenancy's convention with `[ModelConvention]` (see Core). `OfTenantConvention`, which
    `AddDDDToolkitConventions()` runs, gives every class with an `[OfTenant]` property what
    `ScopeToTenant(row => row.TenantId)` gives: the tenant filter beside the class's other named filters, the property
    for the save check that `UseDDDToolkit` adds, the requirement of that save check, and the property fixed once the
    row is there. So the context writes no line for the class.
  - A context that calls `ScopeToTenant` on the class keeps its own mapping. The call wins, for a tenant held in
    another property.
  - The marked property is the application's tenant id, never nullable, one per class, on the root of a hierarchy
    stored in one table. A type the context owns is kept to its tenant through its owner, so a marker on it maps
    nothing. A model that breaks one of these rules is refused while it is built.
  - A model with a marked class and without Tenancy's Entity Framework package in the application is refused while it
    is built. A context whose `ConfigureConventions` leaves `AddDDDToolkitConventions()` out is refused at its first
    save, since nothing keeps its marked classes to a tenant.

  See [Keeping tenants apart](docs/tenancy/keeping-tenants-apart.md).
- **`IgnoreTenantFilter()` skips the tenant filter.** It keeps every other named filter, as
  `IgnoreQueryFilters([TenancyQueryFilter.Name])` does. It passes the same static array of keys on every call, so
  Entity Framework finds the compiled query in its cache. With a new collection per call, Entity Framework 10.0.0 to
  10.0.2 compiled the query again on every call, because its query cache compares the keys by reference unless they
  are an array. The docs and the Tenancy sample use it. See
  [Keeping tenants apart](docs/tenancy/keeping-tenants-apart.md).

#### Membership

- **Marks for the API layers on Membership's classes.** New in 3.2.0-preview.14. `[Bookkeeping]` is on the custom
  role's `FromStarterRole` and `PermissionsFromStarterRole`. `MemberRole` has no `[DisplayName]`, because an
  application with two resources closes it twice. A type class names it
  ([Several kinds of resource](docs/membership/resources-and-members.md#several-kinds-of-resource)).
- **`MemberRole` implements `IEntity`.** New in 3.2.0-preview.15. It is an entity with no id of its own. A member and
  a role identify it. `DDDToolkit.HotChocolate` leaves its `AppliesAt` out of a type that binds by convention.
  Preview.14 put `[assembly: ToolkitPackage]` on the package instead.

- **Membership**, the toolkit's second supporting domain. `DDDToolkit.Supporting.Membership` is access to one
  resource through its members: a document shared with people, a folder with staff on it. An application
  declares a member class with `[Member<TId, TMemberId, TRoleId, TResource>]`, naming the resource it is a
  member of, keeps its aggregate as it was, and changes the members through the member manager the package's
  generator writes for it (below). The manager changes them through a `MemberList`, which the generator writes on
  that aggregate as a private `Members` property, from the one collection of the member class and the one property
  the aggregate marks `[Owner]`, of the member's id. It writes the
  resource's codes with it, `Codes`, under the resource's name, the plural of its class's (`Document` is
  `documents`, `[Members("People")]` says another), unless the aggregate declares a static `MembershipCodes` of its
  own. An aggregate that declares a list itself is left alone, and one
  that has none and cannot be given one is told what stands in the way, DDD00059. A member class that names no
  aggregate root, or a resource that keeps its members as another member class, is DDD00060, on the member
  class; the list of the class the resource keeps is still written.
  The list keeps the
  rules: a member is on the list once and holds a role once, each for a period of its own, a role counts only
  inside its membership, and the owner stays, with no end, holding no role: it holds what the permissions give an
  owner, by owning, and `Members.Open(now)` puts it on the list. Adding a member and giving
  a role take the moment they are done at, next to the period: what has ended by then is replaced, and a
  membership or a role that still runs, or is still to start, is not, whenever the new one would start.
  Naming an owner, `NameOwner(member, formerOwner, now)`, takes the roles the new owner held and makes the owner
  before what the command says, `FormerOwner.StaysAs(role)` or `FormerOwner.Leaves`, and answers everything it
  changed (`OwnerNamed`): whether the new owner was added or its membership began anew, the roles that went, the
  end it lifted, the start it moved and what the owner before became. An owner's place has no end and keeps none
  after the resource is handed on. A resource's permissions are declared once, as the constants of a
  `[Permissions]` class marked `[On<TResource>]`, each saying whether the owner holds it by owning (`Owner`, unless
  said), whether every member does (`EveryMember`), whether a role can give it (`InRoles`), whether it reaches from
  above (`FromAbove`), and whether it is the one that manages the members or names the owner (`ManagesMembers`,
  `NamesOwner`), which the member manager requires and the database locks the member rows and the owner column to.
  The generator hands them to the rules. `MembershipRules.For<TResource>(roles, ...)` declares once,
  as data, who holds which permission: the resource's permissions, and where the roles come from. `Roles.Fixed`
  declares them in code, `Roles.Custom` has a customer make them, and `Roles.External` keeps them elsewhere, with
  `OtherPermissions` for permissions of other modules a role may give. `MembershipAccessManager<TResource>`,
  `MemberAccess.On` and `SeenWith` with their check, and the managers are each asked for by the resource, so an
  application has as many kinds of resource with members as it needs, in one project too. A resource is seen by its
  members now, and by its owner from the moment its row names the owner. `SeenWith` refuses nobody for want of the
  permission. It refuses a caller who did not sign in, who reaches nothing under any rules, before the query's
  statement is sent. Which permission adds a member or gives a role is the application's to decide: it marks one of
  its own `ManagesMembers`, and the package has no rule about who gives what beyond it. The access manager says until when its caller holds that permission (`HoldAsync`, `MemberHold.Until`, no
  end for the owner and for system work), for a rule the application writes itself, such as that nobody gives a role
  for longer than they hold the permission. System work past the row access rules
  (`access.BeginSystemBypassingRowAccess()`) holds every permission.
  System work in a scope (`access.BeginSystem(scope)`) holds every permission on a resource whose rules let that scope
  through, the scope of
  the resource's own module unless `systemScopes` names others, and nothing on any other. Refusals carry the
  resource's own codes, in English and Dutch, and registering a resource offers the texts under them, so
  an application that localizes its failures adds no line for them. The package needs no dispatcher and no
  Tenancy: who a member is follows from the member id, the caller's user id for one over a `Guid`, or a claim only
  the server can change (one in `user_metadata` is refused), unless the application says who else they are. For a
  screen that lists the members of a resource, the member manager's `ListAsync` answers them in one order, the owner
  first, each with its roles. It comes in four packages, `[At]` in `.Abstractions` among them. See
  [Membership](docs/membership/overview.md).
- **Membership: the managers.** Membership's generator writes two classes for a resource, in the global namespace,
  and the resource's registration adds both per scope. The member manager is named after the member class,
  `BoardMemberManager` for `BoardMember`, over `MemberManager<TResource, TResourceId, TMember, TId, TMemberId,
  TRoleId>`: `OpenAsync` adds a new resource with its owner on it, `AddAsync`, `GiveRoleAsync`, `TakeRoleAsync`,
  `RemoveAsync`, `LeaveAsync` and `NameOwnerAsync` change the members, and `ListAsync` answers the members of one
  resource, or of up to 200 in one statement, the owner first. The role manager is named after a role class of
  `[CustomRole<TRoleId, TResource>]`, `BoardRoleManager` for `BoardRole`, over `CustomRoleManager<TRole, TRoleId,
  TResource>`: `CreateAsync`, `CreateStarterRolesAsync`, `RenameAsync`, `SetPermissionsAsync`, `ArchiveAsync`,
  `ListAsync` and `ByIdAsync`. The base classes are in `DDDToolkit.Supporting.Membership.Managers`, with the ports a
  storage package implements, `IMemberStore`, `ICustomRoleStore` and `IOwnPlaceWork`, and the ports an application
  or the join with Tenancy implements, `IMemberDirectory`, `IMemberRolePolicy` and `ICustomRoleAccess<TResource>`.
  Each change takes the resource or its id, and the version the caller read, loads, checks, changes, saves, and
  returns what it saved. A change of the members requires the permission marked `ManagesMembers`, and naming an owner
  the one marked `NamesOwner`; where the request in hand was checked for that permission on that resource, the
  manager takes the check's answer and sends no statement, and where the rules mark none only system work makes the
  change. Then the member and the role are admitted, the resource's guard runs and the member list keeps its rules.
  A change to the caller's own place, a role taken from itself, itself taken off, leaving, or an owner handing on its
  own resource, is saved as the resource's own work in its scope for the caller, where a database that checks every
  row would refuse the rest of the save, and only when the request in hand is the one whose check read the resource
  and the unit of work holds nothing else. A role change requires the permission the rules name in
  `Roles.Custom(managedWith: ...)`; rules that name none let only system work change the roles. A role that is not
  there for the caller is the new refusal `role-not-found`, under the resource's codes. The resource writes no
  member-changing method: the generator declares `partial` hooks on it, `OnChangingMembers()` for a guard of its own,
  and `OnMemberAdded`, `OnMemberRemoved`, `OnRoleGiven`, `OnRoleTaken` and `OnOwnerNamed` for its events, and on a
  role class `OnRenamed`, `OnPermissionsSet` and `OnArchived`, which run only when the role changed. A manager the
  generator does not write is the new DDD00106, information: a type of its name in a namespace of the project, two
  classes that would give one name, an owner property without a setter, a resource whose id cannot be told, or a
  role class whose resource is another project's. A type of the name in the global namespace is the project's own
  manager, and nothing is written or reported. See [The managers](docs/membership/resources-and-members.md#the-managers).
- **Membership: `MembershipAccessManager<Board>` says what the current caller may do on the resources of one kind.**
  Your code takes `MembershipAccessManager<Board>`, generic over the resource alone, which the resource's registration
  adds per scope. Its methods take the resource, and an overload of each takes its id, for a caller that has only the
  id, as a request does:
  - `HoldAsync`, `RequireAsync` and `ViaAsync` take a permission.
  - `PermissionsOnAsync` takes several resources and permissions, and keys its answer by the resources or by the ids it
    was given.
  - An answer names the resource as it was asked about: `MemberHold<Board>` for a board, and `MemberHold<BoardId>` for
    an id.
  - `Rules`, `RequireCurrentUser()`, `Reach(permission)` and `ReachSeen()`, the reach of what the caller sees, are the lower
    level, for a statement of your own (`Within`, `Reached`).
  - `MembershipAccessManager.MostResources` is the most resources one call takes.
  - What a storage returns is `IMembershipStorage<TResource, TResourceId>`, which an application never takes.
    `MemberAccessCheck<TResource, TResourceId>` takes the access manager.

  See [Checks and saves](docs/membership/checks-and-saves.md).
- **Queries on the resource's own set: `db.Boards.WhereIHold(BoardPermissions.View)`.** The boards the caller holds a
  permission on, as part of a query of your own, one statement and never a list of ids fetched first. On the set the
  query finds its context; a query that does not start at a set hands it over, `query.WhereIHold(permission, db)`.
  Several permissions at once are an overload, `db.Boards.WhereIHold([BoardPermissions.Edit, BoardPermissions.Archive])`,
  which answers pairs of resource and permission (`PermissionOn<Board>`: `Resource`, `Permission`) for the resources
  the caller sees, for a list that shows what may be done with each row. The rules, and what they ask of the
  application, come from the services the context was made with: the scope it is bound to, or the services its
  options were built with, which for `AddDbContext` are the scope's; a context of a pool or a factory that a query
  asks the application's scoped services through is bound to the scope first, `context.BindToScope(scope)`.
- **Mapping by convention.** A context that calls `AddDDDToolkitConventions()` maps a resource's collection of a
  `[Member<...>]` class as `HasMembers(row => row.People)` maps it, and a `[CustomRole<...>]` class as `IsCustomRole()`
  maps it, with no call in the context. Both templates name Membership's convention with `[ModelConvention]`, so a
  model that maps such a class without Membership's Entity Framework package is refused while it is built, naming the
  package. A hand-written `HasMembers` or `IsCustomRole` still works and wins, for table names of your own
  (`MemberTableNames`), and a members collection the context ignores stays ignored. The model a convention builds is
  the one the calls by hand build, to the last annotation.
- **A role of a tenant has a name and a starter role once per tenant, with no line in its context.** Membership's
  mapping of a role class, by convention or by `IsCustomRole()`, adds two unique indexes where the class marks its
  tenant with Tenancy's `[OfTenant]`: the tenant and `Name`, and the tenant and `FromStarterRole`. Entity Framework names
  them as it names the indexes a context wrote by hand, `IX_{table}_TenantId_Name` and `IX_{table}_TenantId_FromStarterRole`,
  so an application's migrations stay as they are. The marker is read by its name, and no Membership package
  references Tenancy. A context gives the name's index a refusal of its own on the same index,
  `role.HasIndex(row => new { row.TenantId, row.Name }).RefusesAs(code, message)`. A role class kept to a customer of
  another kind keeps its indexes in its context.
- **A member list makes a new row's id with `TId.Create()`.** `MemberList` takes no id factory any more,
  `new(members, owner, codes)`, and asks `ICreatableEntityId<TId>` of the member class's own id. The generated list is
  written for any row id with a `Create()`, one over a `long` that declares it included, and DDD00059 says when the
  row's id has none, and what to write, as DDD00067 does; a row id written by hand without one gets the warning
  rather than a list that would not compile.
- **`AddMembershipPostgres()`.** It registers the package's start-up check, `membership.functions-in-place`, which
  a host runs with its other checks (`RunStartupChecks()`): the functions and the lock of every registered
  resource's membership are written from its rules. `MembershipPostgresChecks.EnsureFunctionsAreInPlaceAsync` stays
  for a host that calls it by hand. See [The five functions](docs/membership/postgres.md#the-five-functions).
- **Membership stored with Entity Framework.** `DDDToolkit.Supporting.Membership.EntityFramework` maps a resource's
  members into the application's own context, by convention or with `modelBuilder.Entity<Document>().HasMembers(document
  => document.Shares)` (above), with the owner the property the resource marks `[Owner]`, as two tables owned by the
  resource, under the application's names (`MemberTableNames`) and the resource's whole key, the parts it declares with
  `[KeyPart]` included, with who a member's row is of fixed once the row is there (`IsFixedAfterInsert`: a save that
  changed it is refused, and exported privileges leave it out of UPDATE), and registers a resource with a call named
  after it, `services.AddDocumentMembership<TContext>(rules)`: generated for each member class, closed over the class,
  the resource it names and the resource's id, under the same name with one member class in a project as with several,
  and callable once for each kind of resource in one container. Beside it,
  `services.AddDocumentMemberAccess<TRequests>()` adds the resource's access check to the checks of the request
  interface a module names, closed over the resource and its id. What is held on one resource and until when, and the
  permissions held on up to 200, are one statement each. `WhereIHold` on the resource's set, and `Within` and `Reached`
  with a reach, put the question into a statement of the module's own. So a list of what a caller may see is one query,
  and a resource's own columns are read next to how a permission is held. What the application answers, the roles that
  give a permission and where a permission is held above, is a query the access manager puts into that one statement,
  asked for the context it runs on. A query of the module's own on another context than the request's hands that context
  over, `Within(reach, context)`. `AddDocumentMembership<TContext, TPorts>(rules)` takes the application's class that
  answers and registers each port of the resource it implements. Rules the registration cannot answer are refused when
  the application starts, with what to register: a member id that is not what its source answers, roles the rules
  declare that are not `NamedRole`, and anything the rules have the application answer that nobody registered.
- **Membership: from the check to the save.** A handler of a command on a resource with members takes nothing
  from the check: it loads the resource its request names, which is the one that was checked, and holds it to
  the version the caller named, `context.ExpectVersion(document, command.ExpectedVersion)`. The rest holds the
  change already: the save compares the version it loaded, the aggregate keeps its rules, and a database that
  checks every row checks the write again as the caller, so one who lost every permission that writes the resource
  since the check is refused, `access.refused`. The permission is about who acts, and the version is about what the
  caller read. A rule that needs how or until when the caller holds the permission asks the access manager for it, in
  one statement. See [From the check to the save](docs/membership/checks-and-saves.md#from-the-check-to-the-save).
- **Membership: the expert hold.** `options.UseMemberHolds(serviceProvider)`, one line on a context after
  `UseDDDToolkit` (or `UseDDDToolkitCore`), holds every save that changes a resource with members, a member or a
  role of one included, to what the access check of the request in hand read of it, with nothing written in a
  handler: a resource changed since the check is a `ConcurrencyConflictException`, whether the caller named a
  version or not; one no check of the request in hand read, a handler called directly, a transport around the
  checks, another resource than the request names, is refused with an `InvalidOperationException` and nothing is
  saved; the application's own work that trusted code began, and a new resource, pass. `MemberAccessCheck` keeps
  what it read with the request in hand, in `Checked<MemberHold<TResourceId>>`, and the interceptor finds it
  there at the save: the request in hand, not the scope, so a hold another request of the same scope left, a
  query's say, lets nothing through. It costs no statement and works with context pools. A handling that saves
  twice is held to the check at its first save and, once that succeeded, to the version it left; a save that
  failed counts for nothing, so one tried again after it lost the race loses again. A save after the request's
  handling returned, in a unit-of-work behavior outside the access behavior or an endpoint after `Send`, has no
  request in hand and is refused, with a message that says so. A model that does not compare `Version` is refused
  at the first held save, and `UseMemberHolds` before `UseDDDToolkit` or `UseDDDToolkitCore` where the context is
  built. It is no part `UseDDDToolkit` puts on: no registration brings it, a host writes it per context, and a
  second call adds nothing. See [The expert hold](docs/membership/checks-and-saves.md#the-expert-hold).
- **Membership on Postgres.** `DDDToolkit.Supporting.Membership.Postgres` declares
  `MembershipRowAccessContribution<TMember>`: for each kind of resource whose rules the application marks
  `[MembershipRules<TMember>]`, the export of every application that references the package writes four set functions
  named after the resource: the resources the caller is a member of, those where a role gives it a permission, those
  it sees, as a member or as the owner, so a read rule that asks it lets an owner write the member rows of a resource
  it has just opened, and those it holds a permission on, as a member, as the owner or from above.
  What the rules
  have the application answer, the functions ask of functions the application defines, each by the
  `DatabaseFunction` the rules name, its logical name `owner/name`, which the application declares once, so
  nothing refers to what defines them, and the export refuses a name nothing it is written with defines. The
  four run as their owner with an empty search path and are executable by the database roles the application's
  row access rules on the resource are written for, never `anon`, and by `ddd_system_in` while the rules let a
  scope through; the application's own need be executable by no
  caller, and the two that take a permission are never asked without one. The application's own row access rules
  ask the functions, and the member tables follow the resource's rules. Since those rules let whoever may
  change a resource write its member rows and its owner column, past the application, the permissions mark the
  ones the member manager requires for that, and a lock is written from them for every role that may ask
  the functions: `ManagesMembers` gives a restrictive policy on both member tables, and `NamesOwner`
  a trigger that keeps the owner column as it was unless the caller held the permission, refusing as the toolkit's
  access guards do, so a save it refuses is `access.refused` rather than a failure of the server. Where a customer
  makes the roles, `ManagesMembers` gives a second restrictive policy, on the table of the roles a member
  holds: a role added or changed there is one the caller sees in the application's role table, asked as the
  caller, so the application's own rule on that table, which shows a caller its own customer's roles, keeps
  another customer's off a member list written past the application. All of it only narrows what the
  application's rules allow, and no code of the package gates a command by it. Work in a scope the rules
  let through is answered every resource by the functions, as in C#, and work in another scope writes no member
  row.
  `MembershipPostgresChecks.EnsureFunctionsAreInPlaceAsync` refuses, at start-up, a database that lacks a
  function of a registered resource, has one written from other rules than the resource runs with or by
  another version of the package, the names of the application's functions and what a member's role gives
  among them, or lets other roles execute one than its `-- Executed by:` line names; one whose lock is not in
  place; and one whose table of a customer's roles has no row security and may be written by a role that may ask
  the functions. It returns, and logs as a warning, a line for each resource whose permissions mark none for the
  lock, and refuses nothing for that.
- **A membered resource's functions are asked by its id, and named by its rules.** The two functions that answer
  access, the resources the caller sees and those it holds a permission on, say so for the resource's id, so a rule asks
  them through a one-line `[ResourceAccessContract<DocumentId>(ResourceAccessSet.Seen)]` and never by name; the
  `[AccessFunctions(Owner = "documents")]` class with the functions' names in it is no longer needed, and still
  works. The names follow from the resource's name alone, `documents_i_see` and so on: nothing of the
  application's names them. A rule that asks a resource whose
  contribution the export is not written with is refused, naming the rule and the resource. See
  [The five functions](docs/membership/postgres.md#the-five-functions).
- **Membership beside an organization.** A resource's rules say three things apart from each other, each with
  the default a resource of plain users has, and any of the one goes with any of the others. Who a member is:
  what follows from the member id, a claim, or an id the application resolves for the caller,
  `MemberSource.Resolved(...)`, answered through `ICurrentMember<TResourceId, TMemberId>`. Where the roles come
  from: declared in the rules, `Roles.Fixed`, or kept elsewhere, `Roles.External(...)`, where the application
  answers which of them give a permission (`IRolesWithPermission<TResourceId, TRoleId>`) and which there are
  (`IMemberRoles`); what such a role gives a member is still cut to what a role may give, `InRoles` and
  `OtherPermissions`. And whether a permission held where the resource hangs, or above it, reaches the resource:
  `reachFromAbove`, with the resource's class
  marking where it hangs `[At]`, answered through `IPlacesReached<TResourceId, TPlaceId>`. A function of the
  application's database is named once, as a `DatabaseFunction`, which the rules and the contribution that
  defines it both read. A caller that holds a permission both ways holds it as a member
  (`MemberVia.Members` before `MemberVia.Above`). A permission held from above is held for as long as the caller
  sees the resource: with no end the package knows where it sees it from above as well, and until its
  membership ends where it sees it as a member alone (`MemberHold.Until`). So the people of an organization
  can be the members of a resource with roles of its own, or with the organization's roles, with reach from
  above or without, and the package references no package that keeps an organization. See
  [Beside an organization](docs/membership/beside-an-organization.md#three-settings-of-the-rules).
- **Roles a customer makes.** A third place a resource's roles can come from, next to the rules and to roles kept
  elsewhere: rows kept for the resource, `Roles.Custom(starters: [...])`. An application declares a role class with
  `[CustomRole<TRoleId, TResource>]`, an aggregate of its own named for the resource it is a role of, so several kinds
  of resource in one project each have theirs, and a member holds a role by that class's id. A role has a name, a
  description and the permissions it gives, and is in use or archived. It is made with the application's constructor,
  from a `CustomRoleDraft`, and changed through the role manager, which calls `Rename`, `SetPermissions` and `Archive`
  under the resource's rules; the role's hooks say what happened (`RolePermissionsSet`), so the application raises
  its own events. A permission must
  be one the rules let a member's role give (`InRoles`, `OtherPermissions`), which is asked again where the permissions
  are read; a name is trimmed and not empty; an archived role gives nothing from then on, is not given again and stays
  on the members that hold it. No role is the owner's, so every role is archived alike. Its refusals come with it, under
  the resource's codes, in English and Dutch. The starter roles: the role manager's `CreateStarterRolesAsync(make)`
  makes the ones a scope does not have yet, each made once and told by what it was made from (`FromStarterRole`). Whose a role is, is
  the application's: it adds its own column, keeps the rows apart by its own rule, and declares its own unique indexes
  over that column with `Name` and with `FromStarterRole`. The package assumes no customer, except that it adds the two indexes
  itself where the role class marks its tenant with Tenancy's `[OfTenant]` (above). `IsCustomRole()` maps the package's
  part of the role class, with `FromStarterRole` fixed once the row is there (`IsFixedAfterInsert`: a save that changed it is
  refused, and the privileges an export writes leave it out of what a caller may update), and marks whose roles they
  are, so `services.AddPlotMembership<TContext>(rules)` registers the resource as before and nothing is registered for
  the roles. A role's permissions are read from its row inside the one statement that reads the members, and on Postgres
  the four functions join the role table of the same context: no port, and no function of the application's. The
  functions' fingerprint covers that a customer makes the roles and what a member's role can give, and the start-up
  check refuses rules whose roles a customer makes over a context that maps no role class. Who may make, change or
  archive a role is the application's to decide. See [Roles a customer
  makes](docs/membership/permissions-and-roles.md#roles-a-customer-makes).
- **Membership with Tenancy.** In an application that has both supporting domains, a member of a resource can be a seat
  of a tenant, and what joins the two is written into the application. Membership's Entity Framework package ships a
  generator of its own, which notices Tenancy by its types and, for each member class whose member id is the id of the
  application's seat class, writes `services.AddCourseMembershipWithTenancy<TContext>(rules)` and the class it
  registers: a member is the caller's seat, somebody is made a member while their seat is active, a permission held at
  an organization unit reaches the resources at that unit and below it, and, where a member holds roles by Tenancy's
  role id, the roles are the tenant's own. The permission that changes the custom roles is held for the whole tenant,
  and a change to the caller's own place is saved as system work in the tenant for the caller's seat. Who a member is follows from the seat id; the rules say where the roles come
  from and, with `reachFromAbove: true`, that a permission held at a unit reaches. Tenancy's functions answer both in
  the database without being named, except for the tenant's roles,
  `Roles.External(TenancyFunctions.RolesWithPermission)`. The one registration refuses rules that take a member from the
  caller's token. A module that knows the organization only by its ids says which of its ids are Tenancy's with
  `[assembly: TenancyIds<...>]`, and calls `Add{Resource}MembershipWithTenancy<TContext>(rules)` with no id. Nothing is
  written without Tenancy, or, where a project sees the application's seat class, for a member class whose members are
  not seats. Neither package references the other, and the toolkit's own generator names neither. See [With
  Tenancy](docs/membership/beside-an-organization.md#with-tenancy).
- **A resource with members is named after its class.** `Board` is `boards`, `CraneBoard` `crane-boards`: the
  plural of the class's name, which its codes start with, `boards.already-member`, and its four functions in the
  database are named after, `boards_i_see`. `[Members("People")]` on the class says another, and keeps the name a
  renamed class had; one that cannot be converted to a code is DDD00091, an error. The build that runs the Supabase
  export compares the names it writes with those the newest access file recorded, and says once which are gone and
  which are new, DDD00090, a warning, since a client reads other codes and the database gets new functions. See
  [Names](docs/membership/resources-and-members.md#names).
- **Permissions on a resource, declared once.** `[On<TResource>]` is the level of a permission asked on a resource
  with members, a constant of a `[Permissions]` class: `Owner` (the owner holds it by owning, unless `Owner =
  false`), `EveryMember`, `InRoles`, `ManagesMembers`, `NamesOwner` and `FromAbove` say how it is held there, and every
  level's `Description`, `Implies` and `Retired` what it is. The package's generator hands each project's
  permissions to `MembershipRules.For<TResource>` when the project is first used. A level on a class that is no
  resource with members, and a second permission that says `EveryMember`, `ManagesMembers` or `NamesOwner` on one
  resource, are DDD00093; rules made for a resource no permission is declared on, DDD00094. See
  [The settings of a permission](docs/membership/permissions-and-roles.md#the-settings-of-a-permission).
- **Where an aggregate hangs: `[At]`, in `Temp.DDDToolkit.Supporting.Membership.Abstractions`.** `[At]` marks the one
  property of an aggregate root that says where it hangs, a unit of an organization or a bay of a depot. The property
  is never nullable (DDD00097 otherwise). Rules that reach a resource from above read it:
  `reachFromAbove: true` beside a package that keeps the places, or `reachFromAbove: DepotFunctions.BaysWhereIHold`
  beside a place of the application's own. Rules that reach a class that marks none are DDD00098. `[At]` is in a
  package of Membership's markers for domain classes, namespace `DDDToolkit.Supporting.Membership`, which references
  `DDDToolkit.Abstractions` alone and no Entity Framework. Membership's package references it. Membership's generator,
  which ships in that package, reports both diagnostics. `[Owner]` stays the core's, since the core's owner checks read
  it. See [Beside an organization](docs/membership/beside-an-organization.md#reach-from-above).
- **A place that never changes: `[At(Fixed = true)]`.** New in 3.2.0-preview.12. `HasMembers` then calls
  `IsFixedAfterInsert` on the `[At]` property. Entity Framework throws on a save that changes the place. The
  privileges a Postgres export writes leave the column out of `UPDATE`. `Fixed` is false by default, so `[At]` alone
  lets a resource move. The context needs no `IsFixedAfterInsert` call for the place. See
  [Beside an organization](docs/membership/beside-an-organization.md#reach-from-above).
- **A permission on each resource of a list: `[OnResource(p)]` on a collection of ids.** New in 3.2.0-preview.13. The
  member can be any type that implements `IEnumerable<TId>`, such as `IReadOnlyCollection<BoardId>`, an array or a set.
  The generator writes `MemberAccess.OnEach(p, request.Boards)`.
  - `MemberAccessCheck` reads the resources in one statement for every 200 ids, through the new
    `IMembershipStorage.HoldEachAsync`. A resource named twice is read once.
  - One resource that is refused refuses the request. Every `not-found` comes before any `not-permitted`, and the
    refusal names no resource. An empty collection lets the caller through and reads nothing.
  - The check keeps a hold on each resource, so the expert hold holds each save to its own.
  - `MembershipAccessManager<TResource>` has the same questions for a handler: `HoldEachAsync(ids, p)` and
    `RequireEachAsync(ids, p)`.
  - `[ExpectedVersion]` or `[OrOwn]` beside a marker on a collection is DDD00109.

  See [Requirements that combine](docs/membership/checks-and-saves.md#requirements-that-combine).
- **`[OrOwn]` on a resource whose owner holds the permission says nothing: DDD00096.** A warning at `[OrOwn]` on the
  id of a resource with members beside `[OnResource]`, where the required permission is one its owner holds by
  owning. The owner passes the permission check already.
- **The people the caller works with: `ResourceAccessSet.FellowMembers`.** New in 3.2.0-preview.5. A
  `[ResourceAccessContract<ProjectId>(ResourceAccessSet.FellowMembers)]` declares `static partial AccessSet<SeatId> Ids();`
  and answers the members now of every resource the caller is a member of now, the caller among them, which
  Membership writes as `<name>_fellow_members()` beside the other four functions of a resource; a contract that does
  not declare its `Ids` is DDD00038, since the members' id is no resource's. A read rule on Tenancy's seats asks it:
  `CurrentSeat<Seat>().Kind == SeatKind.Employee || PeopleOnMyProjects.Ids().Contains(seat.Id)`. Such a rule asks a
  module whose functions ask Tenancy's in turn, and Postgres refuses a policy that asks a function that does not
  exist yet, so the export writes the asking context's file first with a function of its own, of the same name, that
  asks the other one when it runs: made with the check of its body turned off, it breaks the circle, and the rule is
  written as any other. Only a function a contribution writes is asked that way; a circle of access functions or of
  contributed functions' bodies is refused as before. See
  [A resource's access, asked by its id](docs/row-level-security.md#asking-about-a-resource-by-its-id).

#### Starter roles of a resource

- **A tenant's roles of a resource work as Tenancy's do.** In an application joined to Tenancy, a host writes nothing new:
  `BoardRole` and its constructor stay, `SyncStarterRoles()` stays, `services.AddBoardMembershipWithTenancy<BoardsContext>(BoardMembership.Rules)`
  stays, and a new migration adds a column. A new tenant has `editor` right after `ProvisionAsync`. A host that starts makes
  a starter role a tenant lacks. A permission the starter role gains or loses reaches the role. What the tenant changed
  stays. An archived role follows nothing and is not made again, and a renamed role follows. A role with no record yet gets
  what it lacks and loses nothing. A role whose starter role the rules no longer declare keeps its permissions, and is
  counted. See [Starter roles with Tenancy](docs/membership/permissions-and-roles.md#starter-roles-with-tenancy).
- **`CustomRoleAggregate.FollowStarterRole(rules)` and `PermissionsFromStarterRole`.** The same three-way comparison as
  Tenancy's role. A change in permissions calls the existing `OnPermissionsSet` hook. A permission the rules no longer let
  a role give stays on the row and gives nothing, as `Gives` already answers.
- **`CustomRoleManager.FollowStarterRolesAsync(make, cancellationToken, scope)`** makes what is missing and makes the rest
  follow, in one save, and saves only when something changed. It answers `StarterRolesFollowed<TRole, TRoleId>`, with `Made`,
  `Changed` and `WithoutTheirStarterRole`. It is system work's alone: `access.system-only` for a seat. `CreateStarterRolesAsync`
  stays, for an application without Tenancy, where the toolkit cannot know when a scope begins.
- **`ITenantStarterRoles`: another module's starter roles in the tenant this work acts in.** Tenancy knows nothing of
  Membership. `TenantManager.ProvisionAsync` runs every registered one after its save, inside the system work in the new
  tenant, and `IStarterRoleSync` runs them for each tenant, after Tenancy's own roles. Each runs in a scope of its own, begun
  after the user. It is not one transaction: a failure after the tenant's save does not fail `ProvisionAsync`, it is logged as
  an error, and the next `SyncStarterRoles()` makes the role. In a sync, a failure belongs to that tenant and goes into the
  report. `TenantStarterRolesRun.RunAsync` runs them for a host on other storage.
- **The generator writes it for a role class kept for a resource.** For a member class whose role id belongs to a class
  declared with `[CustomRole<TRoleId, TResource>]`, `Add{Resource}MembershipWithTenancy` registers a class that calls the role
  class's public constructor, found by parameter types in any order: the role id, the tenant id, `CustomRoleDraft`, and
  optionally `MembershipRules`. The new parameter `makeRole`, `Func<IServiceProvider, TTenantId, CustomRoleDraft, TRole>`, gives
  names, descriptions or ids of your own. Where no constructor fits, or the role id has no `Create()`, `makeRole` is required,
  with no default, so the failure shows at the call. No diagnostic fires on the role class. A member that holds the tenant's
  own roles, or named roles, gets nothing of this.
- **`CurrentTenant.RequireSeat()`** beside `Require()`, answering a new `SeatInScope<TTenantId, TSeatId>(Id, Seat, BySystem)`
  with a `Seat` that is not nullable. A user who is nobody gets the refusal `Require()` gives. System work in the tenant acting
  for a seat answers that seat, with `BySystem` true. System work acting for no seat is an `InvalidOperationException` that
  names the overload of `BeginSystemIn` that takes a seat.

#### Samples

- **The webshop and the example API publish their events through the toolkit's mediator.** New in
  0.1.0. Their hosts no longer reference Mediator. `OrderLog` and the example API's handlers implement the
  toolkit's `INotificationHandler`, and `AddOrderingHandlers()` and `AddApiHandlers()` register them. The events drop
  their `INotification` and `IBaseDomainEvent` markers.
- **The webshop's order is its customer's, in the access check too.** `Order.PlacedBy` is marked `[Owner]`, and
  `POST /orders/{id}/ship-to` sends an order elsewhere with `ShipElsewhere`, `[OwnOnly]` with `[Own]` on the order's
  id: Ordering's first request with an access requirement, whose endpoint asks the checks itself, with Ordering's
  `AccessChecks<IOrderingRequest>` and its handle `CurrentCustomer` registered by `AddOrderingModule`. Only the
  customer who placed an order sends it elsewhere, and only while it is placed: `Order.DeliverTo` refuses a confirmed
  or cancelled one with `ordering.no-longer-placed`. A guest's order is nobody's, so it is 403 for everybody; on
  Supabase another customer's is 404, since the policy keeps it from the caller the owner is read as.
- **The Tenancy sample's Projects module says `[InTenant]` once.** `IProjectsRequest` is `[AccessRequests, InTenant]`,
  and `PermissionsHeldAtRoot`, `TenantProjectRoles`, `ProjectRolesById` and `SetUpProjectRoles` carry no attribute any
  more: they take the module's default. Every other request of the module states its own and keeps only that.
  `AccessDeclarationTests` names the four that take it, beside its table of what each request requires, so a command
  that forgot its permission fails a test where the build says nothing.
- **The samples write no design-time factory for Supabase, and register its check once.** The Tenancy sample's
  three contexts and the webshop's five are marked `[SupabaseMigrations]`, and their hand-written Postgres factories,
  `TenantsContextFactory.cs`, `ProjectsContextFactory.cs`, `InspectionsContextFactory.cs` and the webshop's five
  beside their contexts, are gone: the build writes `TenantsContextDesignTimeFactory` and the rest. The webshop's
  SQL Server factories stay, the SQL Server migrations projects' own, which `dotnet ef` takes with that project as its
  startup project. `PostgresPools.AddContext` and `ModuleDatabase.AddContext` lost their factory type argument and
  register no migrations: the Tenancy host calls `AddSupabaseMigrations()` once, and the webshop's host does when it
  runs on Supabase. `Examples.Hosting` no longer references the Supabase package. The exported files did not
  change. `MigrationTests` holds that `dotnet ef`'s own design-time services make each module's context through the
  build's factory, with the module or the host as the startup project, and the architecture tests tell the list the
  generator writes into the host, the one thing there that names a module's context, from the host's own code, as
  they tell the Mediator's.
- **The samples name no migration history table.** The toolkit keeps every module's history in its schema, so
  `ModuleDatabase.UsePostgres`, which only named it, is gone, `ModuleDatabase.UseSqlServer` lost its schema
  argument, `PostgresPools.AddContext` lost it as well, and each design-time factory written by hand, the webshop's
  five for SQL Server, writes `UseDDDToolkitDesignTime()` after its provider; the Postgres ones are the build's now,
  which call it too (see the entry above). The migrations, their snapshots and the exported files are unchanged:
  the history is the same table in the same schema.
- **The Tenancy sample syncs its starter roles.** Its host calls `SyncStarterRoles()` after `RunStartupChecks()`. So a
  permission a module brings later reaches the flat tenants' Tenant admin, and a permission added to a starter role
  reaches every role made from it, at the next start. A role that followed its starter role is kept in the access
  history, which the tenant's administrators read on the History page. The Tenants module has a migration for the
  roles' new column, `PermissionsFromStarterRole`, and the exported files follow. The host without a database leaves
  the sync out with the other hosted services that ask the database something.
- **The Tenancy sample names Tenancy's ids only where nothing else can.** The host seeds inside
  `access.BeginSystem()` and `access.BeginSystemIn(tenant, seat)`, on its `TenancyAccessManager`. Its gates read the
  caller from `TenancyUsers.Ambient`, as an `ITenancyUser`. Its tenant header asks `ITenantSelection`, and begins
  nobody with `TenancyUsers.BeginNone()` where the lookup fails, so it names no id. The Tenants module registers its
  domain events and its access history with `AddTenancyDomainEvents()`, `AddTenancyInvitationEvents<InvitationId>()`
  and `AddTenancyEventLog()`, and the tests begin their system work on the access manager. Projects and Inspections,
  which see the ids alone, name them once each, with `[assembly: TenancyIds<TenantId, SeatId, OrganizationUnitId,
  RoleId>]` in their application projects, and register with `AddTenancyAccess<TRequests, TContext>()`. A source test
  holds every project that sees the Tenants module's classes to naming no id where it begins system work, asks the
  current caller or registers Tenancy. The Tenants module's reads still name the ids where they are a type's: the
  selection asked for a person's own seats, and the source of Tenancy's rows a reading makes.
- **The Tenancy sample's contracts projects publish every public type, and mark none.** The modules'
  `Directory.Build.props` sets `DDD_ModuleContracts` for each project whose name ends in `.Contracts`, a convention of
  the sample's own beside the `DDD_Module` it names each module with, and the thirteen `[ModuleContract]`s of the
  Tenants and Projects contracts are gone: the ids, the permissions, the gate, the token roles, `ChangedBy` and the
  access functions other modules ask. The package consumers' contracts project sets the property too, and the package
  check asserts the attribute it writes.
- **The samples make new ids with `TId.Create()`.** The Tenancy sample's registration sets no id options, and its
  modules, the webshop's and the example API's make the ids of their new aggregates and rows with
  `ProjectId.Create()` and the rest, where they called `CreateSequential()` or `CreateUnique()`. The Tenancy test
  host's tenant id, a `long`, declares the `Create()` Tenancy asks of it.
- **The Tenancy sample writes no class that adds nothing.** Its Tenants domain project says `[assembly:
  GenerateTenancyClasses]` in `Module.cs`, and its `Organization` and `Role`, which added nothing to the package's, are
  gone: the switch writes them, in the project's root namespace. The tenant, the unit, the seat and the invitation stay
  declared, each for what it adds, and the ids stay the contracts project's, with their prefixes, which the switch
  takes. The migrations name the two classes by their new namespace, the role with its `PermissionsFromStarterRole`. The
  written role is the package's whole, so it follows its starter role when the host syncs, as `StarterRoleSyncScenarios`
  shows. A test application of one project, `DDDToolkit.Supporting.Tenancy.Switch.Tests`, writes the switch and no class
  or id of Tenancy's, and provisions a tenant through `TenantManager` on SQLite.
- **Every sample context is wired with one call.** The Tenancy sample's three modules write
  `UseDDDToolkit(application)` where they wrote `UseDDDToolkit`, `UseSupabaseRowLevelSecurity` and `UseTenancy`,
  and the webshop's Supabase host registers row level security and nothing per context:
  `ModuleDatabase.WithRowLevelSecurity()` is gone, since `UseDDDToolkit` brings it to every module's context on
  Postgres once the host registers it.
- **The Tenancy sample has no start-up class of its own.** `PostgresStartupCheck`, `TenancyStartupCheck` and
  `ProjectFunctionsCheck` are gone: the host calls `RunStartupChecks()`, and the checks are the ones the
  registrations of its modules bring, Membership's through `AddMembershipPostgres()` in the Projects module. The
  tests that start it on a database made wrong in one respect, a policy written from another catalogue among them,
  now say which check stopped it.
- **The Tenancy sample's host is held to its modules' access behaviors.** Its modules' registrations bring
  `access.behaviors-registered`, which runs with its other start-up checks; a test takes the Projects behavior out
  and reads the refusal that names `services.AddProjectsAccessBehavior()`, and the test of what a handler does
  when nothing asks its request's checks turns the check off, with that reason, to get there.
- **The webshop's Supabase host runs its start-up checks with `RunStartupChecks()`**, where it called
  `EnsureSupabaseMigrationsAppliedAsync` by hand. Signed in with row level security, it logs in as `postgres`,
  the owner of its tables, so it turns `postgres.login-role-owns-nothing` off, with that reason: the one opt-out
  the Supabase page shows, until a host logs in as a role of its own.
- `Examples/Tenancy`, a second sample, on Tenancy: crews that work on projects, in two tenants, in three modules that
  share one Postgres database. Its host signs seeded people in with a dev login that issues Supabase access tokens and
  picks the tenant from a header, and its Blazor UI shows each person what they may do and lets them try what they may
  not, with the status and the code of every refusal. The host requires an explicit current user: each request runs as
  its own
  token's user, and the seeding as system work begun in each tenant. Each module is split into a domain, an application,
  an infrastructure and an API project, and Tenants, the module that holds the application's tenancy classes, and
  Projects into a contracts project besides: the application project declares the ports it reads and saves through, the
  infrastructure project implements them with Entity Framework, and the domain, application and contracts projects
  reference neither Entity Framework nor ASP.NET Core. The API project holds the module's entry, which calls the
  infrastructure project's registration and the application project's and maps the routes, so the host references each
  module's API project and nothing else of it, and still registers each module with one call. Every use case is a
  command or a query of the source-generated [Mediator](https://github.com/martinothamar/Mediator) with a handler of its
  own, and a route only sends one. A request declares what it requires of its caller, a permission and the project or
  unit it is held on, and its module's pipeline behavior, which the toolkit generates from the module's request
  interface, asks the module's checks before the handler runs; the handler then acts on what its request names. Commands
  save through a write port on the request's context; queries read through a read port, each on a context of its own, so
  the queries of one request can run side by side: each module's contexts come from a pool. `PostgresPools.AddContext`,
  in the samples' hosting project, registers the pools and `AddScopedFromPool`: a read takes a context from the pool for
  its one query, and the request's own context, the unit of work of its commands, is taken from the same pool and bound
  to the request's scope. The options callback a module passes runs once per pool, with the application's services, so
  it reads no caller and nothing scoped. The webshop's modules keep `AddDbContext`. The sample is in the namespace
  `Examples.Tenancy` and its settings are under `Sample:`. See [Who may do what, in the
  sample](docs/tenancy/the-sample.md#who-may-do-what-in-the-sample).
- **Tenancy sample: no module writes its access behavior.** A module's request interface is one line,
  `[AccessRequests] public partial interface IProjectsRequest : IRequireAccess;`. A request states what it
  requires, with an attribute or as the property: one of the Tenancy package's cases, which the package's check
  decides in every module, or a case of the module's own, which a check of the module decides
  (`ProjectsAccessCheck`, `InspectionsAccessCheck`; Tenants has none). A handler takes nothing from its check: it acts on what its
  request names, loads a project with the version its caller named, and asks Projects' gate itself for what it
  needs of a project. A request that declares a case no check of its module decides is stopped where it is
  sent, and a test holds every declared case to having a check. The sample ships without the expert hold;
  `AccessHoldScenarios` switches it on and plays the races between a check and its handler both ways.
- **Tenancy sample: deep folders.** Every project of the sample is laid out with the thing first and the kind
  second, and one type per file. A domain project has a folder per aggregate, `Aggregates/Projects`, with
  `Entities`, `Events`, `Invariants` and `ValueObjects` beside the aggregate and its refusals. An application
  project has a folder per feature with `Commands` and `Queries` in it (`Crew/Commands/AddCrewMember.cs`), and
  the ports several features share in a folder named for what it holds, `StoredProjects` and `StoredTenancy`,
  or, in Inspections, in the one feature that uses them. An API project has the same feature folders, each
  with its routes in `Rest` and its GraphQL in `GraphQL`. The tests follow the modules and their features.
  The namespace of a type is its folder in every project, the domain included:
  `...Projects.Domain.Aggregates.Projects.Project`, `...Projects.Application.Crew.Commands`. The names the
  outbox stores events under do not follow the namespaces. `FeatureFolderTests`, `SourceTreeTests`,
  `MigrationTests` and `StoredNameTests` hold it. See
  [Folders inside the layers](docs/modules.md#folders-inside-the-layers).
- **Tenancy sample: answers carry ids.** A project names its unit, its crew and their roles by id (`unitId`,
  `myRoleIds`, and `seatId` and each role's `roleId` on a crew member), and `GET /access/units?permission=` answers unit
  ids. A crew comes the owner first, then by when each membership starts. Listing the projects is one statement. The
  Tenants module answers what ids are called, `POST /tenancy/directory/seats`, `/units` and `/roles`, and the UI asks it
  for the names a page shows (`DirectoryNames`): once per id per load, and only for what the page did not list already.
  A crew's project roles are named by `GET /project-roles`, once per load.
- **Tenancy sample: crew memberships with dated roles, and an access admin.**
  - A seat is on a project's crew for a period, and holds crew roles there, each for a period of its own.
    Being on the crew lets it see the project. Every other permission comes from a role it holds there, while the
    membership lasts. `POST /projects/{id}/crew` takes an optional `roleId`,
    `POST /projects/{id}/crew/{seatId}/roles` gives a role next to the ones held, and
    `DELETE /projects/{id}/crew/{seatId}/roles/{roleId}` takes one away. An answer carries `myRoleIds`, and
    `roles` on each crew member. A role held already is 409 `projects.crew-role-held`.
  - A membership that ended can begin again. `POST /projects/{id}/crew` for a seat whose membership has ended
    puts it on the crew anew, without the roles of the ended membership; giving such a seat a role is 404
    `projects.member-not-found`; and an owner named from an ended membership holds no role.
    In the UI a day picked as "until" counts through that day, and the owner picker marks a seat that is not
    active.
  - A project's owner is on the crew holding no project role, and holds what the permissions Projects declares
    give an owner. Naming another owner, `formerOwnerRoleId` says the project role the old owner stays on the crew
    in; left out, the old owner leaves the crew.
  - A hierarchical tenant's administrators' starter role is Access admin, which lists its permissions: Tenancy's own,
    `projects.owner.change`, `projects.crew.manage` and `projects.view`. Tenant admin is the flat tenants'.
    One of the demonstration's people, maud, holds Access admin in harbor, next to ada, and her rename of a
    project is refused.
  - `GET /projects/{id}/crew` answers what `GET /projects/{id}` carries as `crew`, for whoever may see the
    project, in one statement: the query `AllCrewMembers`. Each member's roles are answered to a caller who
    manages the crew, and are `null` for anybody else.
- **Tenancy sample: crews on the Membership package, with the project roles each tenant keeps.** A crew member is
  declared with the [Membership](docs/membership/overview.md) package's member template, `[Member<CrewMemberId, SeatId,
  ProjectRoleId, Project>]`, and a project keeps its crew through the member list the package writes on it. The
  projects' permissions, `ProjectPermissions`, say what an owner holds, what a crew role may give, and which permissions
  change a crew and name an owner, and the rules, `ProjectMembership`, are made from them. The roles a crew holds are
  project roles, `[CustomRole<ProjectRoleId, Project>]`: each tenant's own, made from three starter roles when it is set
  up (`SetUpProjectRoles`, system work in the tenant, which the seeding sends), and made, renamed, given other
  permissions and archived by whoever holds `tenancy.roles.manage` for the whole tenant: `GET` and `POST
  /project-roles`, `PUT /project-roles/{id}`, `PUT /project-roles/{id}/permissions`, `POST /project-roles/{id}/archive`,
  the field `projectRoles` and the mutations `projectRoleCreate`, `projectRoleRename`, `projectRolePermissionsSet` and
  `projectRoleArchive`, and the UI's Crew roles page. A role of the organization is refused on a crew, 400
  `projects.role-not-for-members`, a project role with a permission no crew gives is not made, 400
  `projects.permission-not-for-members`. The access check for a permission on a project, the reaches and the four
  functions the database asks are the package's, named after the projects: `AddProjectMembershipWithTenancy` and
  `AddProjectMemberAccess<IProjectsRequest>()` register them, and the exported access file writes the functions and the
  lock that holds a crew's rows to `projects.crew.manage` (or `projects.owner.change`, which writes them too) and to the
  project roles the seat sees, its own tenant's, and a project's owner to `projects.owner.change`; and no caller changes
  where a project role came from. Two rules of the module's own hold the rest of what a crew and an owner are: a seat
  opens a project for itself unless it may name owners at the unit, as `OpenProject` asks, and a crew takes only seats
  of the project's tenant (`CrewSeatsOfTheProjectsTenant`). The rule that lets a seat change the project roles asks
  whether it manages the tenant's roles, and Tenancy's own policy keeps the rows to the tenant. The Tenants module keeps
  nothing about crews any more: what a role is used for, `PUT /tenancy/roles/{id}/use`, the mutation `roleUseChange`,
  the contract `ICrewRoleUses` and `projects.role-not-for-crews` are gone, and a migration drops the column.
- **Tenancy sample: a date range two modules share.** `DateRange`, a range of calendar days, is a value object
  in a project of its own, `Examples/Tenancy/Shared/Examples.Tenancy.Shared.Domain`: what several modules share
  and none owns, referenced by a module's domain and contracts projects and referencing no module. A project may
  have a planned range, given when it is opened (`plannedFrom`, `plannedUntil`) or with
  `PUT /projects/{id}/planned-range` under `projects.edit`; an inspection covers a range of days (`from`,
  `until`, today when left out). When the project is planned, an inspection's days lie within its planned range:
  Projects' gate answers the range and Inspections refuses with `inspections.outside-planned-range`.
- **Tenancy sample: REST conventions.**
  - The seat a route inside a tenant requires is an authorization policy, `SamplePolicies.SeatRequired`, and
    tenant selection runs before authorization. Authorization runs before a route reads its arguments, so a
    malformed id or body from a caller without a seat is 403 `tenancy.not-seated`, not 400 `invalid-request`.
  - Enum values are written and read by name in lower snake case, by the host's JSON options: `"state":
    "closed"`, `"via": "crew"`, `"status": "active"`, `"shape": "hierarchical"`, `{ "use": "both" }`. A number
    is not read for a shape.
  - `GET /projects` answers a page, `{ items, next, total? }`, takes `after`, `size`, `state`, `unit`, `text`
    and `count`, and every item carries `can`. `GET /projects/{id}/inspections` is paged too,
    `{ items, next, canRecord }`, newest first.
  - A project carries `version`, sent as `ETag` by `GET /projects/{id}`; the routes that change a project or
    its crew take `If-Match`, and a project that changed since is 409 `concurrency-conflict`. The commands
    behind them take `ExpectedVersion`.
  - `GET /access/permissions?permissions=` and `POST /access/projects/permissions` return the permissions a caller holds
    at the tenant's root and on each of up to 200 projects, the latter in one statement.
  - CORS for a browser client, from `Sample:Cors:Origins`; none when it is empty.
  - A body that does not read is answered where it is wrong, by its path (`$.use`), without the name of the
    type it was read into, and a request without the body its route takes is answered in the host's own
    words.
- **Tenancy sample: GraphQL, one schema composed from a source schema per module.** The host serves `/graphql` next
  to its routes. Each module's API project holds a source schema of its own, in a `GraphQL` folder per feature
  beside `Rest`, and the host composes them in the process with the in-memory gateway, one for the users and one
  for the tenant's administration (below). Every
  query and mutation sends the command or query its route sends. See
  [GraphQL in the sample](docs/tenancy/the-sample.md#graphql-in-the-sample).
  - A query or a mutation is a static method marked `[Query]` or `[Mutation]`, with `[Service]` on what is
    injected, and HotChocolate's generated `Add{Name}Types()` registers them.
  - A type of a schema is declared over the record the application's query answers with, in a static partial
    class marked `[ObjectType<T>]`, so a module has no output records and no mappings, and what the record
    holds the type shows: `Seat`, `OrganizationUnit`, `Role`, the catalogue and the calling seat's overview
    in Tenants, `ProjectOverview` in Projects, `Inspection` in Inspections; no schema has a record of its own.
    The host's conventions add
    `AddDDDToolkitEntityNullability()` and `AddDDDToolkitPermissionAuthorization()` to every module's schema.
  - A module names another module's entity by its id (`[EntityKey]`), and Tenants answers seats, units and
    roles through three lookups that are there for the gateway alone (`[Lookup]`, `[Internal]`), each behind a
    data loader that HotChocolate's generator writes from a method marked `[DataLoader]` and that asks the
    managers once per kind, in parts no larger than one read takes. `project(id:)` is a lookup clients
    ask too, and a project is a node, so `node(id:)` finds one through the same read.
  - Every field but the key of a type another module refers to may be null: an entity that is not there, or
    not the caller's to see, is its id with nothing else, and no error.
  - A mutation answers what it changed, read after the save, with typed errors in its payload. A project's
    mutations take `expectedVersion` and answer the new `version`.
  - A request to `/graphql` needs a token (`RequireAuthorization()` on the gateway's endpoint) and a seat in the
    tenant it names (`SeatGate`, which answers the refusals of the routes' policy), except for the fields
    `SeatGate` is told need no seat, `seatsOfMine` and `invitationAccept`, and the fields that ask for an
    operator instead, which answer anybody else `tenancy.operators-only`.
  - `projects` is a connection: `first`/`after` and `last`/`before`, `nodes`, `edges`, `pageInfo` and
    `totalCount`, ten to a page and fifty at most. `VisibleProjects` takes GreenDonut's `PagingArguments` and
    answers a `Page<T>`, the read adapter calls `ToPageAsync`, and `GET /projects` pages through the same
    query and answers `{ items, next, total? }`: its `next` is the cursor GraphQL gives as `endCursor`.
  - A project's `crew`, `myRoles` and `can` are resolvers behind generated data loaders, over three queries
    that answer for the projects of a page at once, `CrewsOfProjects`, `AbilitiesOnProjects` and
    `ProjectsById`. A list that asks for none of them costs one statement, and with all of them three;
    `project(id:)` and `node(id:)` ask one loader. `ProjectOverview` is the project's own row and how the
    caller reaches it, and `GET /projects` and `GET /projects/{id}` send the same queries.
  - A project's inspections are a field of the project. The Inspections schema adds the paged field
    `inspections` to the type `Project`, which Projects owns, and the gateway composes the two: a client asks
    for projects with their inspections in one query, and there is no root field for them. The list pages by
    HotChocolate's own paging (`PagingArguments`, `Page<T>`, `ToPageAsync`, a connection with `first`/`after`
    and `last`/`before`), newest first with the inspection's id as the second key, and the route
    `GET /projects/{id}/inspections` reads the same pages: its `next` is the cursor of the page's last row,
    and a cursor is HotChocolate's to write. The field loads through a generated data loader that pages every
    project at once (`ToBatchPageAsync`), and Projects' gate has a question about many projects,
    `IProjectGate.AskAsync(projects, permission)`, answered in one statement, so a batch of projects, as a rule a
    page, costs one access question and one statement. A project the caller may not see gets no inspections,
    and no error. The query `InspectionDetail` reads one inspection of a project: what `inspectionRecord`
    answers.
  - A field can ask for a permission, with `[Authorize]` and the toolkit's permission authorization. `Role.permissions`
    asks for `tenancy.roles.manage`. A seat that does not manage the tenant's roles gets the roles with `permissions:
    null`, and `tenancy.not-permitted` at each refused field. `CrewMember.roles`, which is nullable, asks for
    `projects.crew.manage`: who does not manage the crew gets `roles: null` with one `projects.not-permitted` error at
    the field, and keeps the member.
  - A rule on a field guards that field alone, so the two rules are held where the data is read, and the attribute
    declares them (`RoleListing.ManageRolesPermission`, `CrewOverview.RolesPermission`). `TenantRoles` and `RolesById`
    ask `tenancy.roles.manage` for the whole tenant, and `RoleListing.Permissions`, in the application's own flat record
    of a role, is `null` without it. `GET /tenancy/roles` and `POST /tenancy/directory/roles` return a role's
    permissions only to a seat that holds `tenancy.roles.manage`, and `"permissions": null` to any other, and asking for
    the permission costs `RolesById` a third statement. `CrewsOfProjects` and `AllCrewMembers` read, in their one
    statement, whether the caller holds `projects.crew.manage` on each project, and `CrewOverview.Roles` is `null`
    without it: `GET /projects`, `GET /projects/{id}` and `GET /projects/{id}/crew` answer a member's roles only to who
    manages that crew. A seat still reads its own crew roles (`myRoleIds`) and the permissions of the roles it holds
    (`GET /me`).
  - The gateway bounds a request as a whole, ten levels deep and at most 200 fields
    (`AddSampleRequestBounds`).
  - `Project` and `Inspection` answer `changedBy`, with `kind` and `seat`, as the routes do. `ChangedBy` is
    one value object, in the contracts of the Tenants module, that Projects and Inspections both answer; a
    value object is shareable, so the composed schema has one type and a client reads both with one
    fragment. A project answers `planned`, a `DateRange` of `from` and `until`, `projectPlan` plans one and
    `projectOpenAtUnit` takes one, each as a `DateRangeInput`; an inspection answers `days`, the same type,
    and `inspectionRecord` takes them.
  - Invitations are fields: `personInvite`, `invitationCancel` and `invitationAccept`, with a refusal as a
    typed error in the payload, and `openInvitations`, whose `Invitation` is declared over the package's
    record and shows the unit, the role and who issued it through the directory's data loaders. Accepting
    needs a token and no seat.
  - `accessHistory` is a connection over the query `GET /tenancy/history` sends, declared as the project list
    is: a page of the field is the page of the route, ten rows by default and fifty at most. Each row says who
    acted, `byKind` and for a seat `bySeat` and `bySeatId`.
  - What the four routes of the operators answer is a field each, in the `Operators` feature of the module
    that owns it: `tenants` and `tenantAccessHistory(tenant:)` in Tenants, `tenantProjects(tenant:)` in
    Projects and `tenantProjectInspections(tenant:, project:)` in Inspections. An operator has no seat for
    Tenancy's directory to answer, so a unit and a seat are their ids there.
  - In GraphQL a project's inspections come ten to a page and fifty at most, HotChocolate's own sizes, as the
    list of projects does; the route keeps fifty and two hundred, sizes at which a page of projects that asked
    its inspections by their nodes and by their edges would be estimated to cost more than a request may. A
    field that loads through a data loader says that it weighs one (`[Cost(1)]`): a project's `inspections`,
    `canRecord`, `crew`, `myRoles` and `can`, the lookup `project(id:)` and Tenants' three lookups.
  - A refusal's `message` is in the language the request asks for, as the `title` of a route's refusal is.
  - The composed schema and each module's source schema are committed as `schema.graphql` and compared by
    `GraphQLSchemaTests`. Tenants' schema declares `@authorize`, and every source schema the `ApplyPolicy`
    enum that comes with it.
- **Tenancy sample: a paged list refuses a marker that is not its own cursor, and a page asked for from both
  ends.**
  - The lists of projects, of a project's inspections and of the access history hold the marker a page is
    asked with to their own list, before any statement runs. A text that is no cursor, a cursor of a list
    ordered by other keys and a cursor whose head was written by hand are 400 `projects.cursor-invalid`,
    `inspections.cursor-invalid` or `tenancy.cursor-invalid` from a route, and a coded error at the field in
    GraphQL. GreenDonut's paging by itself answers the first an empty page, fails inside the read on the
    second, and believes the third. One class checks it for all three, `ListCursors`, in a project that the
    modules' infrastructure projects share and nothing else references,
    `Examples/Tenancy/Shared/Examples.Tenancy.Shared.Infrastructure`. A cursor of another list that is
    ordered by keys of the same types is read as the place it names.
  - `first` with `last` would reach the paging library, which throws. The paged lists refuse it with
    `projects.page-from-both-ends`, `inspections.page-from-both-ends` and
    `tenants.history.page-from-both-ends`, and hold a size from either end to their range, through one check,
    `PageSizes`, in a project the modules' application projects share,
    `Examples/Tenancy/Shared/Examples.Tenancy.Shared.Application`. Each of the four connections says its
    sizes on the field (`DefaultPageSize = 10, MaxPageSize = 50`).
- **Tenancy sample: an operator who only reads, who changed a row, and the access history as a list.**
  - A person whose token carries the operators' role, `tenancy_operator`, lists every tenant with its active
    seats (`GET /operations/tenants`) and reads one tenant's projects, a project's inspections and the
    tenant's access history (`GET /operations/tenants/{tenant}/projects`, `.../projects/{project}/inspections`
    and `.../history`). Each module maps its own of these, behind a host policy, `SamplePolicies.OperatorRequired`,
    and every query declares that it is for operators only. An operator has no seat, so every route inside a
    tenant refuses it with `tenancy.not-seated`. In the database the read rules `OperatorsSeeEveryProject` and
    `OperatorsSeeEveryInspection` let the operators' database role read, and it holds no privilege to write;
    the exported access files have them. The dev login signs a person in as an operator when
    `DevLogin:Operators` lists them; the development settings list `orla`, who has no seat.
  - `GET /projects`, `GET /projects/{id}` and `GET /projects/{id}/inspections` answer `changedBy`: the kind of
    actor that changed the row last, `seat`, `system`, `operator` or `token`, and for a seat its id. The
    project's page in the UI shows it by the name the directory gives.
  - `GET /tenancy/history?size=&after=` answers the tenant's access history, newest first, with who made each
    change, to whoever holds `tenancy.history.view` for the whole tenant. It is paged with GreenDonut's
    `PagingArguments`, `ToPageAsync` and `Page<T>`; `GreenDonut.Data.Primitives` is the one package the
    application project references for it. A size outside 1 to 200 is 400 `tenants.history.page-size-invalid`,
    and a marker the list did not give 400 `tenancy.cursor-invalid`. The UI has a page for it, and the try-it
    presets read it once with the key and once without.
- **Tenancy sample: a person is invited by address and gets a seat when they accept.**
  - The Tenants module has the package's invitations: `Invitation` and `InvitationId`,
    `AddTenancyInvitations` on the model and the services, `AddTenancyInvitationEvents` on the outbox, a
    migration for the two tables, and their policies in the exported access files.
  - `POST /tenancy/invitations` invites a person by address into a unit, with a role there until a moment or
    for good, and answers the invitation's token once; `GET /tenancy/invitations` lists the open ones for
    whoever manages seats at their unit, and `DELETE /tenancy/invitations/{id}` revokes one. The package
    decides who may: whoever could add the seat and give the role.
  - The handler asks the identity provider for an account at the address through `IIdentityAccounts`: Supabase
    Auth's admin client when the host has `Supabase:SecretKey`, which mails a new address a link that lets
    its person in, and `DevIdentityAccounts` with the dev login alone. Whoever invites is answered the same
    whether or not the address had an account.
  - An invitation keeps the id of the account the identity provider made for its address
    (`Invitation.InvitedAccount`, with a migration of its own). Inviting an address again whose account
    nobody signed in with has that account mailed again (`InviteAccountAsync`), and cancelling deletes such
    an account unless another open invitation keeps it. Auth's request log and the mail hold the token of an
    invitation that is mailed, so it rests on the sign-in with the invited address.
  - `POST /invitations/accept` gives the signed-in caller the seat, its placement and its role in one save.
    It needs a token and no tenant, and the address in the caller's token must be the invitation's:
    otherwise 403 `tenancy.address-mismatch`. A revoked, used or run-out invitation is 409 with its own code.
  - The UI has the pages **Invitations** and **Accept an invitation**, the `.http` file the requests, and the
    try-it page two presets.
- **Tenancy sample: a person invited by mail chooses a password and accepts, through the UI.** With
  `Sample:Invitations:AcceptPage` set to the address of the UI's page, the mail Supabase Auth sends a new
  account leads to that page with the invitation's token after the `#`, so nobody hands the token over. The page
  takes the sign-in Auth's link gives, once Auth has said whose it is, and asks first in a tab that is signed in
  as somebody else (`Ui/Auth/LinkSignIn.cs`); it has the person choose a password (Auth's own `PUT user`), and
  shows the invitation with its token filled in; both are read from the part of the address a browser sends to
  no server, and taken off it at once. The page opens signed out, and a link Auth no longer takes is told as
  such. With the dev login, and without the setting, the token reaches the person from whoever invited them. The
  AppHost sets it and names the UI as Auth's site, and `supabase/config.toml` names the UI as
  the site of the stack the Supabase CLI starts: Auth sends a browser on only to its site, told by host name.
  See [Inviting a person by address](docs/tenancy/sample/who-may-do-what.md#inviting-a-person-by-address).
- **The Tenancy sample runs on Postgres, as Supabase runs it, and on no other database.** Its host logs in at
  `ConnectionStrings:Supabase` as a login role that owns nothing, `tenancy_api`, under forced policies and privileges
  written from them; without that setting it stops before it is built and says how to get one. The files under
  `Examples/Tenancy/supabase/migrations` are written by the build of a program of its own, `Examples.Tenancy.Exporter`;
  the catalogue is in `Examples.Tenancy.Catalogue`, which the exporter and the host both reference. Projects'
  infrastructure project has a version of its own, because an access file names it with its version and a release of the
  toolkit is no reason for a new one. The host's connections are two data sources, for requests and for background work,
  each with its own maximum (`PostgresPools` and `PostgresPoolBudget` in the samples' hosting project). Projects
  publishes two row access contracts, `ProjectsISee` and `ProjectsWhereIHold`, a line each that names the project's id
  and no function, which Inspections' rules and Projects' own ask; the functions that answer them keep the names the
  sample's database had, in `ProjectMembership.Functions` alone, so its access files are what they were; a seat opens
  and changes projects and records inspections under rules of their own. Projects' context maps Tenancy's read functions
  and none of its tables. A project's and an inspection's rows say who wrote and who changed them, a project's number
  and an inspection's project are fixed once saved, and Tenancy's events that change access are kept in an access
  history, each with who made the change (`AddTenancyEventLog` inside `KeepEventLog`). A trigger of the Projects module,
  `UnitChangesWithItsPermissions`, written into the module's exported access file, holds a project's unit closer than
  the policy does: it changes only to a unit of its tenant, for a seat with `projects.edit` on the project and
  `projects.open` where it goes; its owner changes only with `projects.owner.change` on it, by the Membership package's
  lock; its name and planned days only with `projects.edit`, and its state only with `projects.close`, by two column
  rules, `NameAndPlanChangeWithTheEditPermission` and `StateChangesWithTheClosePermission`, so a seat that only manages
  a crew or only names owners, or only opens projects at the project's unit, renames, plans, closes and reopens nothing,
  by a statement of its own, an insert that turns into an update, or a handler that skipped its check, and neither does
  one whose role lost the permission between the check and the handler. Each of these refuses with the toolkit's hint, the
  module's trigger through `RowAccessModel.Refusal`, so a save one of them refuses is `access.refused`, a 403 from a
  route and a `RefusalError` from a mutation, where an owner named by a seat that lost the permission after the check ended as
  a failure of the server; [What stays in C#](docs/tenancy/postgres.md#rules-checked-only-in-c) lists what the policy
  still lets a statement do that goes round the application. A statement that runs for a signed-in user has a timeout of
  ten seconds (`StatementTimeouts[CurrentUserKind.User]`). At start-up the host checks that every migration is applied,
  that
  the login role owns nothing and that Tenancy's second lock is in place. A field of `/graphql` reads through the same
  contexts as a route, on the connections for requests and as its caller. The names are as Entity Framework gives them.
- **Tenancy sample: a module's migrations are in its infrastructure project.** A module has one set, beside
  its context in `Persistence/Migrations`, and its context is marked `[SupabaseMigrations]`, so the build writes the
  design-time factory beside it (`TenantsContextDesignTimeFactory`, `ProjectsContextDesignTimeFactory`,
  `InspectionsContextDesignTimeFactory`) that `dotnet ef`, the export and the host's start-up check all build the
  context with. The module registers its context with `PostgresPools.AddContext<TContext>`, and the migrations are
  found in the context's own assembly.
  `MigrationTests` holds each module to it without a connection: no pending model change, the ids a database
  already holds, and each module's own tables and no other's.
- **The Tenancy sample's AppHost starts Supabase's own images, with the real login.** One command,
  `dotnet run --project Examples/Tenancy/Examples.Tenancy.AppHost`, with Docker running and nothing to
  configure, starts Supabase's Postgres and Auth images and a mail
  catcher, a step that applies `Examples/Tenancy/supabase/migrations` as the role that owns the database and
  turns the login role on, and the API logged in as that role. With `Sample:SeedAuthUsers` the host makes the
  demonstration people users of Auth through the Auth admin client, under the ids their seats are found by, and
  with `Supabase:AuthUrl` the UI's login page offers Auth's sign-in with a password beside the dev login, in
  English and Dutch as the page's own texts are. The AppHost starts no gateway in front of Auth: it has the link
  in a mail name Auth's own address, so the link opens as it is written. Without Aspire the sample runs on the
  stack the Supabase CLI starts. The AppHost and the stack the sample's tests start give Auth a signing key,
  made up for each run, the way the Supabase CLI gives one to the Auth server it starts (`AuthSigningKeys`).
  A person's token is then signed with that key (ES256) and checked by the host with the public half Auth
  publishes, so the scenarios on Supabase's images take the path a hosted project with signing keys takes,
  with real Auth. `SupabaseStackTests` pins what Auth signs with and what it publishes.
- **Tenancy sample: its tests run on Supabase's own images.** A test class that needs the host with a database
  asks one fixture for its hosts (`SampleHosts`) and never makes one. The fixture starts Supabase's own
  images through Testcontainers, once for a run, and gives every host a copy of a database that the
  exported files made and a host seeded once, so a scenario runs under the exported policies and
  privileges, as the login role that owns nothing. A period that has to run out is given an end a few seconds
  ahead and waited for: no test moves a clock on to see one end. What starts no database carries no trait:
  the architecture tests read the host's registrations from a host that connects to nothing
  (`SampleWithoutDatabase`), and `ContainerTraitTests` holds every class to one side or the other.
- **Tenancy sample: where its tests run.** The classes on Supabase's images carry `Category=Samples`, so the
  release workflow and both jobs of Build and Test, which filter that category out, no longer run the sample's
  host tests: they run what starts no database. The Sample Tests workflow runs the host tests, as
  `Tenancy.Supabase`, and once more against the oldest dependency versions the packages allow, as
  `Tenancy.Supabase.Floor`. It runs on the events Build and Test runs on, a pull request and a push to `main`;
  it does not run when a release is created.
- **Tenancy sample: a seat's own place on a crew.** A seat that takes its own role on a crew, or itself off
  the crew, is saved as the application's work for the seat: the save removes the rows its right comes from
  before it writes the project's own row, which the database would refuse a seat. The two commands,
  `TakeCrewRole` and `RemoveCrewMember`, call the crew manager, `CrewMemberManager`, which saves so only for the
  request whose check read the project, and only when the unit of work holds no change to anything else.
- **Every project fits a path budget.** The longest path a build writes for a project is at most 200
  characters below the repository's root, held for every project of the repository by
  `SourceTreeTests.Every_project_of_the_repository_fits_the_path_budget` in the Tenancy sample's tests. Visual
  Studio's MSBuild writes no path over 259 characters, and the command line builds a longer one all the same.
- **Tenancy sample: on the stack the Supabase CLI starts.** `supabase start` in `Examples/Tenancy` applies the
  sample's files, and the steps `Examples/README.md` gives from there lead to a running host and a person
  signed in at the stack's Auth; `SampleOnTheCliStackTests` takes them against a running stack, and the Sample
  Tests workflow starts one and runs it as `Tenancy.SupabaseCli`. That stack's Auth signs a person's token with
  a key it publishes, where the dev login signs with the local secret, and the sample's host takes both under
  one issuer, each checked with its own kind of key, through the toolkit's bearer scheme (see "Supabase Auth:
  two kinds of token" under Changed). The sample's `config.toml` turns the e-mail provider on, with signing
  up closed, and analytics off.
- **The Tenancy sample in English and Dutch.** A refusal is answered in the language its request asks for in
  `Accept-Language`: each module keeps the texts of its codes in two resource files beside them and adds them
  to the toolkit's localizer with its own registration, the host chooses the language per request and its
  exception handler names it, and the UI has a language switch for its own pages that it sends with every call. See
  [A sample in two languages](docs/localization.md#a-sample-in-two-languages).
- **The Tenancy sample's login role is written by its export.** `Examples.Tenancy.Exporter` sets
  `SupabaseLoginRole` to `tenancy_api`, so a token role added to its roles reaches the login role with the next
  build. The migration that made the role by hand, `*_tenancy_login_role.sql`, stays, since a database that
  applied it keeps its version in its history; the two say the same and both run again without harm. The host
  checks first, before anything runs as system work, that `tenancy_api` may switch to every role its
  callers run as; `LoginRoleFileTests` applies the file the export writes to Supabase's own Postgres and starts
  the host as the role it made.
- **The Tenancy sample: every request says what it requires.** The Tenants module's requests declare the first
  thing the package's manager asks, with an attribute: `[InTenant]` for the managers' reads,
  `[RequiresPermission(permission)]` for the whole tenant or with `[AtUnit]` on the unit the request names for the
  commands, `[SignedIn]` for a person's own seats and for accepting an invitation, and `[InTenant]` for marking a
  tenant as a demonstration and for setting up its project roles. The seeding sends those two as system work in the
  tenant, begun around the send, and their handlers let only that system work through. Archiving and moving a unit,
  and cancelling an invitation, declare a caller of the tenant, since the permission they take is at a unit only the
  manager reads. The operators' requests declare `[Operator]`. Projects' requests declare
  `[RequiresPermission(RequiredPermission)]` with `[OnResource]` and `[ExpectedVersion]`, or
  `[SeenWith<ProjectId>(RequiredPermission)]`. `SeatGrants` computes its requirement, the permission for the whole
  tenant or at the unit it is asked about, and answers `RequiredAccess` itself, as the cases of Projects' and
  Inspections' own do. `AccessDeclarationTests` holds every request to what it declares, finds no request anyone may
  send, holds every request handed to the package to a requirement the manager asks first, and every request that
  answers the property itself to a reason to. `RequestPipelineTests` holds the access check and the manager to
  refusing a caller alike.
- **The Tenancy sample keeps a unit's kind itself.** Its `OrganizationUnit` has a `UnitKind` enum (company, region,
  area, site), stored by its key in lower case (`UnitKindKeyConverter`), as the rows from before hold it and as REST
  spells it; `AddOrganizationUnit` sets it in the package's callback, and the seeder sets the root's when it provisions.
  Its queries return the unit class as `OrganizationManager` returns it, so `GET /tenancy/units`,
  `/tenancy/directory/units` and GraphQL's `OrganizationUnit` still carry `kind`, with no read more; in
  GraphQL it is now the enum `UnitKind`, and `organizationUnitAdd` takes it as one, optional. A kind the enum does not
  have is a 400 `invalid-request` where it was `tenancy.unknown-unit-kind`, and the catalogue's answer has no
  `unitKinds`. The migration `UnitKindAsEnum` makes the column the enum's, nullable, and leaves the stored keys as they
  are; its exported file follows.
- **The Tenancy sample keeps a seat's name itself.** Its people sign in through Supabase Auth, and the same person may
  be called differently in each tenant, so its `Seat` keeps a name per tenant, `DisplayName`, with a rule of its own,
  `tenants.seat.display-name` (1 to 200 characters, in English and Dutch), which `Rename` asks before anything changes.
  The demo seeder names each seat in the package's callbacks, and `POST /invitations/accept` and the mutation
  `invitationAccept` take the name the person gives (`displayName: String!` in GraphQL, as in `seatRename`); an
  invitation suggests none any more, so `POST /tenancy/invitations`, `personInvite` and the open invitations have no
  `displayName`, nor the UI's invite form. Its queries return the seat class as `SeatManager` and the tenant picker's
  lookup return it, so `GET /me`, `GET /me/seats`, `GET /tenancy/seats`,
  `/tenancy/directory/seats`, GraphQL's `Seat` and `seatsOfMine` (in the administration schema too), the access
  history's `bySeat` and the UI carry `displayName` as before, with no read more. Renaming is the module's own command,
  `RenameSeat`, at `PUT /tenancy/seats/{seatId}/name` and as `seatRename`: a seat renames itself, another seat takes
  `tenancy.seats.manage` for the whole tenant. The migration `InvitationsSuggestNoName` drops the invitations' name and
  leaves the seats' column, now the seat class's own, as it was; its exported file and the access file after it follow.
- **The Tenancy sample holds a seat's name in the database to the rule of its command.** Tenancy guards its own
  columns of a seat and none of the sample's, and its policy lets a seat that gives roles at one unit write every
  seat's row, so such a seat renamed every seat of the tenant with a statement of its own, past the check in
  `RenameSeat`. `NameChangesByTheSeatOrWithTheSeatsPermission`, a column rule in the Tenants module's infrastructure
  (`Access`), holds the name to that command's rule: the seat itself, or a seat that manages seats for the whole
  tenant. The job title has no command and no rule, and is as writable as the row. The exporter writes the access
  file `*_access.tenants.ddd.sql` that adds the rule's trigger, with Tenancy's own changed one.
- **The Tenancy sample states each module's permissions once.** `ProjectPermissions` and `InspectionPermissions`, two
  `[Permissions]` classes, declare them, and neither module's registration adds them any more. The host adds both with
  the generated `AddTenancyPermissionsOfModules()`. The program that exports finds the same lists, and writes Tenancy's
  policies from them and from the part of the catalogue `SampleCatalogue` marks `[TenancyCatalogue]`. The catalogue's
  project no longer lists the modules' permissions. `ModulePermissionsTests` holds the host to one contribution of
  every module's permissions, and every module's list to the one Tenancy's generator writes.
- **The Tenancy sample declares its modules by folder.** `Examples/Tenancy/Modules/Directory.Build.props` names
  every project's module after the folder it is in with `DDD_Module`, which declares it, and holds
  DDD00022 and DDD00023 as errors for all of them; the projects' `Module.cs` files are gone, and an API project's
  keeps only HotChocolate's attributes. `LayerReferenceTests` holds every project to the module of its folder,
  declared by the build and by no file of its own.
- **Every sample project that sets `DDD_Module` is a module, or says it is none.** `DDDToolkit.ExampleLibrary`,
  which the example API uses without either publishing anything, keeps the name its `AddCommonConverters` is
  called by and sets `DDD_DeclareModule` to false. The webshop's shared kernel, whose generated code needs no
  name, sets no `DDD_Module` any more, and the Tenancy sample's shared projects set neither `DDD_Module` nor
  `[assembly: Module]`. `DDDToolkit.ExampleApi` is module Api, the benchmarks module Benchmarks, and the docs
  site's sample module Shop, so the homepage shows its generated `Module.g.cs` as well.
- **The Tenancy sample serves the tenant's administration a gateway of its own.** `/admin/graphql` offers everything
  `/graphql` offers, and `seatGrants(seatId:)` besides: the roles another seat holds, where and for when, which
  `SeatGrants` answers for `tenancy.seats.manage` held for the whole tenant, and `GET /tenancy/seats/{seatId}/grants`
  answers over REST. Its class, `SeatsAdminQueries`, is marked `[GraphQLSchema("admin", OperationType.Query)]`, and the
  gateways' lookups, `DirectoryQueries`, are marked for both of Tenancy's schemas. The Tenants module registers both
  as source schemas from the same calls in `TenantsGraphQL.AddTenantsGraphQL`, and names them, as Projects and
  Inspections name theirs (`TenantsModule.SourceSchema`, `TenantsModule.AdministrationSchema`,
  `ProjectsModule.SourceSchema`, `InspectionsModule.SourceSchema`). The host composes two gateways
  (`SampleGateways`): the user's of Tenancy's schema for a seat, Projects and Inspections at `/graphql`, which
  requires a token, and the administration's of Tenancy's administration schema and the same two at
  `/admin/graphql`, which requires a seat; both bounded alike by `AddSampleRequestBounds`, whose depth now leaves
  introspection to HotChocolate's own bound, so GraphQL Codegen's query is answered. `UseSignedInOnly` is gone: the
  gateways are endpoints. A tool reads either schema without a token, in Development with nothing and elsewhere
  with the key at `GraphQL:SchemaKey`. The committed `Host/schema.graphql` and `Host/admin.graphql` are the two
  gateways' schemas and `Tenants.Api/GraphQL/admin.graphql` the administration's source schema;
  `GraphQLSchemaTests` holds the administration's gateway to the user's plus `seatGrants`,
  `GraphQLSchemaKeyTests` runs the host in Production and downloads both schemas with the key and is refused
  without it, `GraphQLSeatGateScenarios` asks every root field of every schema without a seat, and
  `AdministrationSchemaScenarios` shows maud reading another person's roles there, leo refused, a seat of another
  tenant not found (`tenancy.seat-not-found`), the handler reading none of another person's roles as leo past the
  mediator too, and `/graphql` refusing the field to everybody.
- **The Tenancy sample writes no alias of Tenancy's managers.** The Tenants module's application, infrastructure and
  API projects, the host and the sample's tests take `TenantManager`, `OrganizationManager`, `SeatManager`,
  `RoleManager`, `InvitationManager` and `TenancyAccessManager`, the classes the generator writes into the Tenants
  domain project. Projects and Inspections see only the ids, and take the `TenancyAccessManager` their
  `[assembly: TenancyIds<...>]` line gets them. Projects keeps one alias over the four ids, `SampleTenancyQueries`
  for `ITenancyQueries<…>`. The Tenants application project and the sample's tests take the stores as `TenancyStore`
  and `InvitationStore`, the aliases the generator writes into them, so the tests' project runs the toolkit's
  generator too. `SourceTreeTests` holds every file of the sample and of its tests to closing the managers and the
  stores nowhere. Tenancy's own test host names its role manager `HostRoleManager` with one
  `[assembly: TemplateFacadeName]`.
- **The Tenancy sample answers Tenancy's classes as the managers return them.** The Tenants module's queries answer
  the seat, role, unit, tenant and invitation classes, and the managers' records that hold them beside what they lack: `SeatManager.SeatOverview`, `OrganizationManager.UnitInTree`,
  `TenantManager.TenantPage` with its `TenantListing`, `NamedUnit`, `SeatInTenant<Seat>` and
  `InvitationManager.IssuedInvitation`. The sample's records that only re-shaped them are gone: `SeatListing`,
  `UnitListing`, `UnitName`, `SeatOfMine`, `TenantOfSeat`, `TenantOfMine`, `RoleOfMine`, `SeatOverviewListing`,
  `PlacementListing`, `GrantListing`, `ListedTenant`, `ListedTenants`, `OpenInvitationListing` and
  `IssuedInvitationListing`. `RoleListing` stays, and holds the `Role`, whether it manages access and whether the
  caller reads its permissions.
  - In GraphQL a type class over each class lists the fields it shows with `BindFieldsExplicitly()`, so a seat's
    identity and an invitation's account never reach the schema. A field the class lacks is a resolver on the type
    class, loaded through a data loader that asks the manager: a unit's `path` and `depth`, a role's `managesAccess`,
    an invitation's `unit`, `role` and `issuedBy`. `Tenant`, `Placement`, `RoleGrant` and `TenantPage` are new types.
  - REST writes each object with the fields of its GraphQL type, under the class's names. `GET /me` is the overview,
    and its roles carry no permissions and no `managesAccess`. `GET /me/seats` is each seat beside its tenant's slug,
    name and status. `GET /operations/tenants` is each tenant beside its name and active seats. `POST
    /tenancy/invitations` is the invitation and its token. An open invitation's end is `grantUntil`.
  - The UI's wire records, the `.http` file, the schema snapshots and the tests follow. See [The sample's
    GraphQL](docs/tenancy/sample/graphql.md).
- **The Tenancy sample's commands answer the aggregate.** A Tenants command answers what its manager answers, as the
  managers do: a command that creates answers the new object, and a command that changes answers the changed
  aggregate. `AddOrganizationUnit`, `MoveOrganizationUnit` and `ArchiveOrganizationUnit` answer the unit;
  `CreateTenantRole`, `SetRolePermissions` and `ArchiveTenantRole` the role; `MakePlacement`, `WithdrawPlacement`,
  `MakeGrant`, `RevokeGrant`, `RenameSeat` and suspending, reactivating and deactivating a seat the seat;
  `ChangeTenantShape` and `MarkTenantAsDemo` the tenant; `CancelInvitation` the invitation; and `AcceptInvitation`
  the invitation manager's `AcceptedInvitation`, the tenant and the new seat.
  - The mutations answer that object and read nothing again. `tenantShapeChange` answers `tenant` where it answered
    `shape`, `invitationCancel` answers `invitation` where it answered `invitationId`, and `invitationAccept` answers
    `acceptedInvitation { tenant seat }` where it answered `seatId`. The resolvers that read what a class lacks, a
    unit's `path` and a role's `managesAccess`, still run.
  - The routes answer the same object with the fields of its type, `200` where they answered `204`: a seat as
    `{ id, displayName, status }`, a role with its `permissions`, a unit without `path` and `depth`, the tenant and
    the invitation. `POST /tenancy/units` and `POST /tenancy/roles` answer `201` with the new unit or role where they
    answered `{ id }`. `POST /invitations/accept` answers `{ tenant, seat }` where it answered `{ seatId }`, and the
    UI takes the tenant's slug from it.
  - Projects and Inspections keep their answers: a project mutation reads the project's overview again, since the
    overview holds what the caller may do with it. See [What a mutation
    returns](docs/tenancy/sample/graphql.md#what-a-mutation-returns).
  - The tutorials do the same. In [Tenancy's](docs/tenancy/tutorial.md), `AddUnit` returns the new unit, `CreateRole`
    the new role, and `AddSeat` and `GrantRole` the seat. In [Membership's](docs/membership/tutorial.md), `OpenBoard`,
    `AddMember` and `RenameBoard` return the board, and `SetUpBoardRoles` the roles it made. Their routes answer `200`
    with the object's fields where they answered `204`, an id or a count.
- **Docs: Tenancy's API reference follows the managers.** [Tenancy API: managers](docs/tenancy/reference/managers.md)
  is the page that was `use-cases.md`, with `TenantManager`, `OrganizationManager`, `SeatManager`, `RoleManager`,
  `InvitationManager`, the stores and the registration. [Tenancy API: access manager and
  users](docs/tenancy/reference/access.md) opens with `TenancyAccessManager`, and [Tenancy API: queries and row
  access](docs/tenancy/reference/queries.md) with `db.Tenancy()`. Membership's [managers and
  access](docs/membership/reference/managers.md) is the page that was its `use-cases.md`, with the member manager, the
  role manager, who may be a member, and the access manager.
- **The Tenancy sample's classes mark their tenant in the domain.** `Project`, `ProjectRole` and `Inspection` mark their
  `TenantId` `[OfTenant]`, and `ProjectsContext` and `InspectionsContext` drop their `ScopeToTenant` calls: the
  toolkit's conventions keep them to the caller's tenant. The Projects and Inspections domain projects reference
  `Temp.DDDToolkit.Supporting.Tenancy.Abstractions` for the marker, and nothing else of Tenancy's. Membership's
  convention maps the project roles, their two unique indexes included, under the names the migrations have.
  `ProjectsContext` keeps one line for a project role, the module's own refusal on the name's index. The Membership
  tutorial's board and board role do the same, as does the application the package check builds, and their contexts
  write no line for either.


#### Docs

- **Docs: design principles.** New in 0.1.0. [Design principles](docs/design-principles.md) lists the rules
  that the toolkit's packages follow, each with its reason and a link to the page that shows it. It covers what the
  application writes, how a package plugs in, the domain, access, and names. It sits under Supporting domains, and
  [Writing your own supporting domain](docs/writing-a-supporting-domain.md) links to it.
- **Docs: the access check of `[Own]`.** [Access checks](docs/performance.md#access-checks) measures the check before
  and after its compiled query, on SQLite in memory and on Postgres in a container. `OwnerCheckBenchmarks` takes the
  database as a parameter, shows the minimum and the median, and starts the Postgres container itself.
- **Docs: the access checks of Membership and Tenancy.** [Access checks](docs/performance.md#access-checks) measures
  the checks of Membership and Tenancy beside `[Own]`, before and after their compiled queries in DTS Pro.
  [Several requirements on one request](docs/performance.md#several-requirements-on-one-request) measures a request
  with a marker on each of two resources against one marker on a list of both. On Postgres every case that reads costs
  a statement, and one statement for both resources costs as much as one for one resource. The benchmarks are in DTS
  Pro's `Benchmarks/DTS.Pro.Benchmarks`. The Tenancy reference pages list the three new members of
  `ITenancyReadSource`.
- **Docs: a module's default.** [A module's default](docs/access-requirements.md#a-modules-default) says what an
  attribute on the module's interface does, with a diagram of which requirement a request gets, what may be a default
  and what it costs; its example is read from the page by a docs test and compiled as it stands. What goes together,
  Holding it with a test, Tenancy's requirements, How a request is checked and the diagnostics say it where they meet it.
- **Docs: your ids, named once.** [Your ids, named once](docs/tenancy/your-module.md#calls-closed-over-your-ids) has
  which call of Tenancy's is closed over your ids where, with a diagram, and why another module writes them; the System
  work, Operators, Access history and tenant selection sections show the closed calls, and [A class closed over your
  classes](docs/writing-a-supporting-domain.md#a-class-closed-over-your-classes) says a package may put static members
  on a class it asks for, which the generated class's documentation now says too.
- **Docs: how a new id is made.** [Creating identifiers](docs/identifiers.md#creating-identifiers) and
  [The identifier](docs/generated-code.md#the-identifier) show `Create()` and `ICreatableEntityId<TSelf>`,
  [How a new id is made](docs/tenancy/your-module.md#how-a-new-id-is-made) draws how Tenancy gets one, and
  [Ids the database never makes](docs/entity-framework.md#ids-made-in-code) says why Entity Framework
  stores the key of an id as it is given, on every provider, which new tests on Postgres and SQLite hold it to.
- **Docs: Start-up checks, a page of its own.** [Start-up checks](docs/startup-checks.md) says what each
  registration brings, the order and why, how to turn one off, why they wait for the host to ask, and how a
  package registers one of its own. Row level security, Supabase, Tenancy, Membership, Entity Framework, Transports
  and Getting started show the one call where they showed the methods, and the methods by hand after it.
- **Docs: Access requirements, a page of its own.** [Access requirements](docs/access-requirements.md) says
  what a request declares, what answers it, how the checks are asked without a dispatcher and the behavior
  written for Mediator, once, and the Tenancy and Membership pages link to it for their own cases. Its
  examples, and the first example of [Membership](docs/membership/overview.md), are read from the pages by docs tests
  and compiled as they stand.
- **Docs: Tenancy's design choices, each with where to see it.**
  [The Tenancy page](docs/tenancy/the-sample.md#design-choices-and-where-to-see-them) lists every choice with its code,
  something to try on the sample and the test that holds it, and a docs test fails for a path, a test or a
  preset it names that is gone. The page goes from what Tenancy is, through adopting it step by step and the
  sample, to the reference for Postgres, and the agent skill has a reference for supporting domains and Tenancy
  and one for GraphQL.
- **Docs: one call per context.** [Entity Framework](docs/entity-framework.md#usedddtoolkit) says what
  `UseDDDToolkit` adds, in which order and on which contexts, with a diagram, and has `UseDDDToolkitCore`, a part
  of your own and a part a model cannot do without. Getting started, Row level security, Supabase, Tenancy,
  Membership, Start-up checks and the agent skill show the one call where they showed the chain; Row level
  security and Supabase install and register `DDDToolkit.EntityFramework` where they use it, and say what a
  context given the base alone may do where the login role owns and holds nothing.
- **Docs: How a request is checked, from the attribute to the row.** [How a request is
  checked](docs/how-a-request-is-checked.md), beside Access requirements in the sidebar and linked from it and from Row
  level security, follows six requests, four of them the Tenancy sample's own, and six callers of the sample's seed
  through seven layers: what you write, the line the generator writes into the module's interface, the module's set of
  checks and the type test that picks one, what the core's, Tenancy's and Membership's checks do, the one statement of
  the access check, the caller on the connection, what the access check says, and the privileges and policies of the
  rows, with what a caller meets who goes round the access check, system work as a scope and back, and a requirement of
  a module's own (`PlanAtLeast`, `[RequiresPlan(Plan.Pro)]`, `PlanCheck`, stacked with `[RequiresPermission]`), whose
  check asks who is calling before it reads a tenant's plan, so a caller who is nobody in the tenant is refused with its
  own reason and learns nothing. Its tables give, for every request and caller, what the access check says, what it
  reads, the rows, and what Postgres answers a refused caller who goes round the access check. On the docs site a
  walk-through to click through draws the same: pick a request, a caller and a situation, and step through the layers,
  in the site's colours, light and dark, by keyboard and at phone width; it is loaded with that page alone. A page in
  `docs/` marks such a part with `<div data-interactive="...">` around what GitHub and the Markdown for language models
  show instead (`website/src/remark/interactive.js`). Docs tests compile the page's requests and hold them to the
  sample's source, what it shows the generator writes to what the generator writes, the policies to the sample's newest
  export, every line of code the walk-through shows to a line of the page, and every answer it gives to its row of the
  page's tables. Access requirements now says what a way through the access check with no row rule of its own meets: on
  the Supabase export, which writes the privileges from the permissive policies, 42501, `permission denied`, an error
  rather than a refusal; where the host grants the privileges itself, no row. Its own requirement attribute example uses
  the same `PlanAtLeast` as the new page. On a phone a wide table in the docs scrolls inside its border instead of
  widening the page.

### Changed

- **Kinds of seat in the core: `[At]` allows one place of each kind, and a nullable place.** New in 0.1.0.
  - DDD00097 allows one `[At]` property of each kind of place on an aggregate root. The kind of place is the type of
    the place's id.
  - DDD00097 accepts a nullable `[At]` property. An aggregate with an empty place is reached from no place above it.
  - DDD00097 still refuses a static `[At]` property, an `[At]` property on a type that is no aggregate root, and a
    second `[At]` property of the same kind.
  - The message of DDD00101 names `user.IsInOrganization()` and `user.SeatKind()` for the kind of the seat.
  - The examples of `[RowAccess]` and `[AccessRow]` read an `Onboarding` field instead of a seat `Kind`.
  - New docs pages: [People from outside the organization](docs/membership/people-from-outside.md), a tutorial part,
    and [What the packages guarantee](docs/package-guarantees.md), the rules on kinds of seat, role sets and places
    with the test class of each rule.

- **New package ids and namespaces: `DylansTechStack.DDD.*` and `DTS.DDD.*`, from 0.1.0.**
  - The packages are published as `DylansTechStack.DDD`, `DylansTechStack.DDD.EntityFramework` and so on. They replace
    `Temp.DDDToolkit.*`, whose last version is 3.2.0-preview.15.
  - The namespaces and the assemblies are `DTS.DDD.*`. `using DDDToolkit;` becomes `using DTS.DDD;`, and
    `DDDToolkit.EntityFramework` becomes `DTS.DDD.EntityFramework`.
  - The version starts again at 0.1.0. Every `DylansTechStack.*` package has the same version.
  - These names stay: the product name DDDToolkit, the API names that carry it (`UseDDDToolkit()`,
    `AddDDDToolkitEntityFramework()`, `DDDToolkitException` and the others), the Entity Framework annotations
    (`DDDToolkit:AppendOnly` and the others), the diagnostic ids `DDD00001` to `DDD00107`, and the MSBuild properties
    `DDD_Module`, `DDD_DeclareModule` and `DDD_ModuleContracts`.
  - Tenancy and Membership are `DylansTechStack.Tenancy` and `DylansTechStack.Membership`, with the namespaces
    `DTS.Tenancy` and `DTS.Membership`. They are part of DTS Pro and are not published on nuget.org.
  - The projects and folders of this repository follow the namespaces, such as `Source/DTS.DDD.EntityFramework`. The
    solution file stays `DDDToolkit.slnx`.
  - `Directory.Build.props` makes the id from the project name, `DylansTechStack.` and the name without `DTS.`. The
    `DDDPackageIdPrefix` property is gone.

- **The access behavior is written for the toolkit's mediator.** New in 0.1.0. An `[AccessRequests]` interface gets
  its behaviors in every project for .NET 10, without a package of Mediator. The analyzers read the toolkit's
  `ISender`, handlers and pipeline in place of Mediator's.
  - A project for netstandard2.0 cannot see the mediator and gets no behavior. [DDD00107](docs/diagnostics.md#ddd00107)
    names that cause at a call of the missing registration.
  - [DDD00057](docs/diagnostics.md#ddd00057) now reports a `DTS.DDD.Abstractions` of another version, whose pipeline
    the generator does not know.
  - The start-up check `access.behaviors-registered` reads the handlers that `Add{Module}Handlers()` registered. A
    host that registers a behavior closed over its messages is told the open `AddPipelineBehavior` call.
  - Docs: [The generated behavior](docs/access-requirements.md#the-generated-behavior) and
    [Asking the checks yourself](docs/access-requirements.md#asking-the-checks-yourself) replace the sections that
    named Mediator.

- **The outbox processor claims its rows with a lease.** Before, every host that polled one outbox table read the
  same due rows, so with more than one replica a message could be delivered twice. Now `ProcessPendingAsync` starts
  each batch with one `UPDATE` that writes a claim on the oldest due rows that no other processor holds. The
  statement checks that condition again on each row it changes, so two processors that claim at once never take the
  same row. Postgres and SQL Server tests run two processors on one table, and each message is delivered once.
  - `OutboxMessage` has two new nullable columns: `LockedBy`, a string of at most 128 characters, and `LockedUntil`.
    `AddDomainEventOutbox` maps `LockedBy` as a concurrency token, and `CreateDomainEventOutbox` creates both.
  - Every mark, delivered or failed, has the claim in its `WHERE` clause and clears it. A mark that changes no row
    means another processor claimed the message after this lease ended. The message then counts neither as delivered
    nor as failed, and the changes of the failed save come off the processor's context. A handler's change on that
    context still commits with the mark.
  - `OutboxOptions.LeaseDuration` sets how long a claim holds its rows, 5 minutes by default, at most a day. The
    processor starts a message only while at least half the lease is left. It releases the rows it did not reach
    when it stops early, is cancelled or throws.
  - The bookkeeping role gets `UPDATE` on `LockedBy` and `LockedUntil` in the scripts written with `WriteGrants`.
  - Every module of the webshop sample that has an outbox has a migration `OutboxLease`, with its Supabase SQL. The
    Ordering module, which has row access rules, has a new access file after it.
  - The claim adds two statements per batch. A batch of 1,000 messages allocates about 2.8 KB more per message. See
    [Performance](docs/performance.md#the-cost-of-the-claim).

  An existing outbox table needs the two columns before the new processor polls. No package has users yet, so the
  claim has no opt-out. See [Several processors on one table](docs/event-delivery.md#several-processors-on-one-table)
  and [The outbox `LockedBy` and `LockedUntil` columns](docs/migrating-to-3.md#the-outbox-lockedby-and-lockeduntil-columns).

- **`IDomainEvent` derives from `INotification`.** New in 0.1.0. Every domain event is a notification of the
  toolkit's mediator, the events of Tenancy and Membership included, so an event needs no marker of its own.
- **`DispatchWithMediator()` publishes through the toolkit's mediator.** New in 0.1.0. It is a method of
  `DDDEntityFrameworkOptions` and needs no using. Calling it again changes nothing, so every module whose outbox
  delivers in process may call it. It is refused beside a `DispatchInProcess` delegate of the host's own.
  `AddDDDToolkitEntityFramework` registers the publisher.
- **The save interceptors call `DetectChanges` once and read only the changed entries.** Each interceptor used to
  call `DetectChanges()` and then `ChangeTracker.Entries()`. `Entries()` calls `DetectChanges` again and creates an
  `EntityEntry` for every tracked entity. One save called `DetectChanges` 7 times. Now each interceptor calls it once
  and reads the added, modified and deleted entries from Entity Framework's state manager. A save without events calls
  it 4 times, including Entity Framework's own call.
  - The event interceptor creates an `EntityEntry` only for an aggregate with pending events. It no longer calls
    `DetectChanges` after a round of handlers, because the next round calls it first.
  - `AggregateRoot.DomainEvents` returns the same read-only view on every read.
  - The invariant and the version interceptor share one walk from a child to its aggregate root.
  - Tenancy's save interceptor and Membership's hold interceptor read the changed entries in the same way. Tenancy's
    save interceptor uses one list for its check and for the columns that record who changed a row. Tenancy's
    projection writer creates an `EntityEntry` only for Tenancy's own classes.

  On a context that tracks 1,000 aggregates, a save of one changed aggregate went from 1,443 μs and 2.4 MB to 442 μs
  and 1.3 MB. See [Performance](docs/performance.md#a-save-on-a-context-that-tracks-many-aggregates).
- **The outbox processor reads a batch untracked and resolves each sink once per batch.** The processor read the
  batch tracked and saved each message on its own. So every save compared all rows of the batch with their snapshots.
  Now the processor attaches a row while it delivers the row, and detaches it after the save. A row that the context
  already tracks keeps its entry.
  - The processor resolved every sink for every message. Now it resolves a sink when the first message of a batch
    reaches the sink. A sink registered as transient serves the whole batch. A sink that fails to resolve is resolved
    again for the next message.
  - Where the host requires an explicit current user, the check for changes that a handler left on the context reads
    only the changed entries.

  A batch of 1,000 messages went from 2.8 s and 2.9 GB to 46 ms and 15 MB. See
  [Performance](docs/performance.md#delivering-a-batch-of-outbox-messages).
- **The access check of `[Own]` runs a compiled query.** The check built a LINQ query, and Entity Framework walked it
  and looked it up in its query cache on every check. Now the query is compiled once with `EF.CompileAsyncQuery`, when
  the owner's column is found, and a check sends the aggregate's id as its parameter. `[OrOwn]` on an aggregate's id
  reads the owner in the same way. The query filters and row level security apply as before.

  A check went from 17.0 μs and 13.6 KB to 6.0 μs and 3.9 KB on SQLite in memory. See
  [Performance](docs/performance.md#access-checks).
- **A `[ValueObject]` compares its properties directly.** The generated `Equals` compares each compared property with
  `EqualityComparer<T>.Default` of its type, and `GetHashCode` adds each one to a `HashCode`. Before, both walked
  `GetEqualityComponents()` with LINQ, so every comparison allocated two iterators and boxed each value-type property
  twice. `Equals` gives the same answer. The hash is a different number: it now depends on the order of the
  properties, where the XOR before gave (a, b) and (b, a) the same hash. `GetEqualityComponents()` is still written.
  See [Performance](docs/performance.md#value-object-equality).
- **The FluentValidation generator builds one validator per type.** The generated `Validate()` built a new
  `Validator` on every validation, which ran every rule declaration in its constructor. Now the first validation of a
  type builds it, and every value of the type shares it. A value no longer allocates an empty list of failures, and
  `Errors` no longer makes a new wrapper on every read. A rule that reads a changing value in the constructor, such
  as `LessThan(DateTime.Today)`, now reads it once. Write it with a lambda, `LessThan(_ => DateTime.Today)`, to read
  it on every validation. See [FluentValidation](docs/fluent-validation.md) and
  [Performance](docs/performance.md#fluentvalidation).
- **An id's `TryParse` reads the value past its prefix in place.** For a value type with a `TryParse` over
  `ReadOnlySpan<char>`, such as `Guid`, `long` and `int`, the generated `TryParse` slices the input past the prefix.
  Before, it cut the value out as a new string first. See [Performance](docs/performance.md#parse-without-a-substring).
- **The permission moves from `[RequiresPermission]` to the permission marker.** Before, `[RequiresPermission(permission)]`
  named the permission and a bare `[OnResource]` or `[AtUnit]` named where it is held. A request could require one
  permission in one place. A request with a permission on two resources needed a hand-written `RequiredAccess`. Now the
  marker's constructor takes the permission, for example
  `EditBoardCommand([OnResource(BoardPermissions.Edit)] BoardId Board, string Name)`.
  - `[OnResource]` without a permission no longer compiles.
  - `[AtUnit]` without a permission is still the level attribute on a permission constant. On a request member it is
    DDD00080.
  - `[RequiresPermission(permission)]` stays for a permission without a marker and as a module's default. Tenancy holds
    such a permission in the whole tenant. Beside markers it adds one more requirement.
  - A request with its own `[RequiresPermission]` and a base request with another `[RequiresPermission]` requires both.
  - Membership's `OwnAlternativeAnalyzer` is renamed to `OnResourceAnalyzer`.
  - The Tenancy sample's Projects requests name `ProjectPermissionNames` constants on their markers. Their own
    `RequiredPermission` constants are removed. `MoveProjectToUnit` uses `[OnResource]` on the project and the module's
    own `[AtProjectUnit]` marker on the unit.
  - No package has users yet, so there is no shim for the old form.
- **`MadeFrom` is `FromStarterRole`**, on `CustomRoleAggregate` and on `CustomRoleDraft`, through the mapping, its indexes
  (`IX_{table}_TenantId_FromStarterRole`), the samples, the test hosts and the docs: the word Tenancy uses. Committed
  migrations stay as they are. A new migration renames the column. No package has users yet, so there is no alias.
- **`StarterRoleSyncReport` counts other modules' roles too**, and has a new `RolesMade` after `Tenants`. The log line of
  `SyncStarterRoles()` says it: "The starter roles are synced in 2 tenants: 2 roles were made, ...".
- **`TenantManager`'s constructor** takes an optional `NewTenantStarterRoles`, which `AddTenancyCore` registers.
- **The Tenancy sample's project roles follow their starter roles.** `SetUpProjectRoles` is gone, with its caller and its
  tests. The sample's names and descriptions for its starter roles go through `makeRole`. The demonstration's fixed role ids
  go through `AddProjectsModule(host, starterRoles, DemoData.ProjectRoleIdOf)`. The Projects module has a migration, and the
  GraphQL field `madeFrom` is `fromStarterRole`.
- **The docs tutorials match the application they build.** Handlers answer the aggregate, queries too, and the route picks
  what leaves the API through one `Describe`. `BoardDetails`, `BoardMemberDetails`, `BoardListing` and `BoardRoleListing` are
  gone. A list on a database with row level security is `db.Boards` with `[InTenant]`. `WhereIHold` stays for the boards a
  caller may edit and for a database without row level security. Requests are named `<Feature>Query` and `<Feature>Command`,
  and reading one thing is `Get`. Step 4's rules say who may do what to which rows. Step 7's `SetUpBoardRoles` is gone.
- **Everything a row access rule asks, it asks of its user: `Allows(Board board, IRowUser user)`.** A rule takes the new
  `IRowUser`, in `DDDToolkit.Abstractions.Access`, and no longer `ICurrentUser`. It holds `Id`, `IsAuthenticated`, `Role`
  and `FindClaim`, what the generator translates, so `user.RequireId()`, `user.IsSystem` and `user.Kind` no longer compile
  in a rule. `ICurrentUser` does not derive from it, and it does not derive from `ICurrentUser`. A question only the
  database answers is an extension method on it, so it does not compile where there is no rule. `Allows` over an
  `ICurrentUser` is DDD00038, with the signature it needs. `RowUser.From(snapshot)` makes the user a test hands a rule to
  run it in C#. The policies do not change. No package has users yet, so there is no old form to keep.
- **A rule asks about a resource by its id: `user.Sees<BoardId>()`, `user.Holds<BoardId>(permission)` and
  `user.FellowMembers<BoardId, SeatId>()`.** `[ResourceAccessContract<TKey>]` is removed, with the classes it asked for in
  a module's contracts. A module publishes the id, and a rule of any module asks the question. Each question answers
  only for the caller, and a question nothing answers is refused when the access file is written, as before. SQL of a
  contribution names a set with `ResourceAccessAnswer.NameOf`. See
  [Asking about a resource by its id](docs/row-level-security.md#asking-about-a-resource-by-its-id).
- **The questions of an `[AccessFunctions]` class take the user: `this IRowUser user`, first.** Without it a question is
  DDD00038. So a host's own question reads `user.TicketsIWatch().Contains(ticket.Id)`. The generated questions of an
  `[AccessFunction]` and an `[AccessFunctionContract]` take it too: `TicketsIWatch.Ids(user)`,
  `ProjectMembers.Allows(task.ProjectId, user)`. A question asked of anything but the rule's own `user` parameter is
  DDD00039. The user adds nothing to the SQL. `Sql.Call` and `Sql.Raw` stay as they are.
- **Tenancy's questions are extension methods on `IRowUser`, closed over the module's ids:** `user.UnitsWhereIHold(permission)`,
  `user.CurrentSeatId()`, `user.CurrentTenant()` and the others. `TenancyRowAccess` moved to the namespace
  `DDDToolkit.Abstractions.Access`, so a rule's one `using` finds them. A module that declares Tenancy's classes, or has
  the `[assembly: TenancyIds<...>]` line, gets a wrapper without type arguments of every question whose type parameters
  are all ids, in each of its projects. The generic form keeps working, and `user.CurrentSeat<Seat>()` stays generic.
- **`[TemplateRegistration(Shorthand = true)]`:** a wrapper that only saves type arguments. Each project of a module gets
  its own, since a wrapper is internal and what calls it may sit in any project, and nothing is reported when it cannot
  be closed.

- **The current user is `ICurrentUser`.** Code that needs to know who it runs for takes `ICurrentUser` from dependency
  injection and asks it: `user.Id`, `user.IsAuthenticated`, `user.IsSystem`, `user.SystemScope`, `user.Role`,
  `user.FindClaim(path)` and `user.Kind`. It reads the current flow of work each time it is asked. It only answers.
  Work without a request begins its user on the new `AccessManager`, which code takes from dependency injection.
  `using (access.BeginAs(userId))` begins a user, `using (access.BeginSystem(scope))` system work, and
  `access.BeginNone()` nobody. `access.CurrentUser` is the `ICurrentUser`. Beginning system work needs no user, and
  the work does not run as the user who began it. There is no static API to begin work. The toolkit registers its
  `CurrentUser` as the `ICurrentUser`, and `AccessManager` beside it, both singletons, wherever it needs them: the
  access checks, Entity Framework, row level security, Supabase Auth, Tenancy and Membership.
  `services.AddCurrentUser()` registers both in any other host. A user that code began wins over the host's answer. A host that knows its requests says who a request runs as with an
  `ICurrentUserSource`, as `AddSupabaseJwtBearer` does. `CurrentUserSnapshot` is the current user at one moment, for
  code that keeps the answer or passes it on: a host, row level security, a test. See
  [Running queries as the caller](docs/row-level-security.md#running-queries-as-the-caller).
  - **Breaking.** From 3.1.0 and the 3.2.0 previews, was, now:
    - `Caller`: `ICurrentUser` where code asks, and `CurrentUserSnapshot` where code keeps or passes a user. Its
      `UserId`: `Id`. `IsSignedIn`: `IsAuthenticated`. `Claim(path)`: `FindClaim(path)`. `Scope`: `SystemScope`.
      `IsSystemIn`: `Kind == CurrentUserKind.SystemIn`. `Kind`, `Role` and `Claims` keep their names.
    - `Caller.IsSystem` was true for system work without a scope only. `IsSystem` is true for scoped system work as
      well, and `Kind == CurrentUserKind.System` asks for system work without a scope.
    - `Caller.System`, `Caller.Anonymous`, `Caller.SystemIn(scope)` and `Caller.User(userId, ...)`:
      `CurrentUserSnapshot.System`, `Anonymous`, `SystemIn(scope)` and `User(id, ...)`.
    - `CallerKind`: `CurrentUserKind`, with the same values.
    - `ICallerAccessor` and its `Current`: `ICurrentUser` and its `Snapshot`, for code that takes it. A host that
      registered an accessor of its own implements `ICurrentUserSource` instead. Its `Current` answers the user of the
      host's current request, or `null` outside one. `AddPostgresRowLevelSecurity<TAccessor>()` and
      `AddSupabaseRowLevelSecurity<TAccessor>()`: `AddPostgresRowLevelSecurity<TSource>()` and
      `AddSupabaseRowLevelSecurity<TSource>()`, which register the source.
    - `AmbientCallerAccessor`: `CurrentUser`, which asks the host's source where nothing was begun.
    - `Callers.Begin(Caller.User(id))`: `access.BeginAs(id)`, on the `AccessManager` code takes.
      `Callers.Begin(Caller.System)`: `access.BeginSystemBypassingRowAccess()`. `Callers.Begin(Caller.SystemIn(scope))`:
      `access.BeginSystem(scope)`. `Callers.Begin(caller)`: `access.BeginAs(snapshot)`. `Callers.BeginNone()`:
      `access.BeginNone()`. `ICurrentUser` only answers, and has no `Begin` method.
    - `access.BeginSystem(scope)` takes a scope always, and the row access rules hold the work. A null scope throws
      `ArgumentNullException`, and nothing is begun. System work past every row access rule has a name of its own,
      `access.BeginSystemBypassingRowAccess()`, which says so where it is called. It is the system work the host answers
      where nothing was begun. On Postgres it runs as the host's system role, and Membership gives it every permission.
    - `IntegrationEventScopes.System`: `IntegrationEventScopes.SystemBypassingRowAccess`.
    - The texts that told you to call `BeginSystem()` name `BeginSystem(scope)` and `BeginSystemBypassingRowAccess()`:
      `NoCurrentUserException.DefaultMessage`, the refusals of `PostgresRowLevelSecurityInterceptor`, of
      `GetSupabaseUser()` in Azure Functions and of `UseMemberHolds`, and the message of a module without a scope.
    - `Callers.Ambient`: `user.IsBegun`, and `user.Snapshot` for what was begun. `Callers.FromClaims(claims)`:
      `CurrentUserSnapshot.FromClaims(claims)`. `Callers.RequireSystemWork(callers)`: `user.RequireSystemWork()`.
    - A row access rule takes `ICurrentUser user` where it took `Caller caller`:
      `Allows(Order order, ICurrentUser user) => order.PlacedBy?.Value == user.Id`. The generator translates
      `user.Id`, `user.IsAuthenticated`, `user.Role` and `user.FindClaim(path)` into the same SQL as before.
    - `services.RequireExplicitCallers()`: `services.RequireExplicitCurrentUser()`. `CallerOptions` and its
      `RequireExplicitCallers`: `CurrentUserOptions` and `RequireExplicitCurrentUser`. `NoCallerException`:
      `NoCurrentUserException`. `PostgresRowLevelSecurityInterceptor.RequireExplicitCallers`:
      `RequireExplicitCurrentUser`. The interceptor's constructor takes `ICurrentUser user` and
      `CurrentUserOptions? userOptions`.
    - `CallerAccessCheck`: `CurrentUserAccessCheck`. `CallerActedByAccessor`: `CurrentUserActedByAccessor`.
      `CallerConnections` and `AddCallerConnections`: `CurrentUserConnections` and `AddCurrentUserConnections`.
    - `ICallersOwn<TValue>.Find(Caller caller)`: `Find(ICurrentUser user)`. `IRowLevelSecuritySettings.For(Caller)`:
      `For(CurrentUserSnapshot)`. `ActedBy.From(Caller)`: `ActedBy.From(CurrentUserSnapshot)`.
      `PostgresRowLevelSecurityOptions.StatementTimeouts` is keyed by `CurrentUserKind`.
    - `GetSupabaseCaller()`, of an `HttpContext` and of a `FunctionContext`: `GetSupabaseUser()`.
      `SupabaseTokenValidator.CallerOfAsync`: `UserOfAsync`. `SupabaseTokenValidation.Caller`: `User`.
      `SupabaseAuthMiddleware` takes the `AccessManager`, which begins the request's user, and `UseSupabaseAuth()`
      registers it.
    - Tenancy: `TenancyAccessManager` derives from the core's `AccessManager`, so a Tenancy application takes one
      class. Its `CurrentUser` is the core's `ICurrentUser`, and Tenancy's own `CurrentUser` class is gone. Its
      `BeginAs`, `BeginSystemBypassingRowAccess` and `BeginNone` are the core's and leave Tenancy's user as it is. Its
      `BeginSystem()` begins system work outside every tenant in Tenancy's own scope, `tenancy`, as before. Its new
      `BeginSystem(scope)` overrides the core's, and begins system work outside every tenant in that scope. Neither
      begins system work past the row access rules. `TenancyWork.BeginSystem<TTenantId, TSeatId>()` takes an optional
      scope. The core's
      `AccessManager` resolves in a Tenancy application too, a singleton for code without a scope, such as a host's
      middleware. `ITenantSelection.ResolveAsync`, `TenantSelection.SeatsOfAsync` and `TenancyOptions.IsOperator`
      take a `CurrentUserSnapshot`. `TenantManager` and `InvitationManager` take an `ICurrentUser`. The start-up check
      `tenancy.explicit-callers`, `TenancyPostgresChecks.ExplicitCallersCheck` and `EnsureExplicitCallers`:
      `tenancy.explicit-current-user`, `ExplicitCurrentUserCheck` and `EnsureExplicitCurrentUser`.
    - Membership: `ICallerMember.Find` and `Require`, `IPlacesReached.PlacesReached`, `IRolesWithPermission.RolesWith`
      and `MembershipRules.IsOwnWork` take a `CurrentUserSnapshot`. `MemberAccessCheck` takes an `ICurrentUser`.
    - The texts of exceptions and log lines say user where they said caller, such as "The current user changed from
      ... while a transaction was open on this connection".
    - The user's own: `ICallersOwn<TValue>`: `IOwnedByCurrentUser<TValue>`. `[assembly: CallersOwn(...)]` and
      `CallersOwnAttribute`: `[assembly: OwnedByCurrentUser(...)]` and `OwnedByCurrentUserAttribute`.
      `services.AddCallersOwn<TValue, TCallersOwn>()`: `services.AddOwnedByCurrentUser<TValue, THandle>()`.
    - Row level security: `PostgresCallerFunctions`: `PostgresCurrentUserFunctions`. `ICallerFunctions`, its
      `CallerAs` and its `PlacesWhereCallerHolds`: `ICurrentUserFunctions`, `CurrentUserAs` and
      `PlacesWhereCurrentUserHolds`. `RowAccessExport.CallerFunctions`, `SupabaseMigrationOptions.CallerFunctions` and
      `SupabaseRowLevelSecurity.CallerFunctions`: `CurrentUserFunctions`. The parameter `callerFunctions` of
      `PostgresRowAccess.Script` and `CreateStatements`: `currentUserFunctions`. The project property
      `SupabaseCallerFunctions`: `SupabaseCurrentUserFunctions`.
    - `PostgresRowAccessChecks.EnsureLoginRoleMaySwitchToCallersAsync` and `LoginRoleMaySwitchToCallersCheck`:
      `EnsureLoginRoleMaySwitchToUserRolesAsync` and `LoginRoleMaySwitchToUserRolesCheck`. The start-up check
      `postgres.login-role-may-switch-to-callers`: `postgres.login-role-may-switch-to-user-roles`.
    - The toolkit's SQL: `ddd.caller_id()`, `ddd.caller_role()` and `ddd.caller_claims()`: `ddd.current_user_id()`,
      `ddd.current_user_role()` and `ddd.current_user_claims()`. The procedure `ddd.use_caller(...)`:
      `ddd.use_current_user(...)`. The setting `ddd.caller_mark`: `ddd.current_user_mark`. The places
      `{caller:uid}`, `{caller:signedin}`, `{caller:role}`, `{caller:claims}` and `{caller:claim:path}` in the SQL of a
      contribution: `{user:uid}`, `{user:signedin}`, `{user:role}`, `{user:claims}` and `{user:claim:path}`.
    - Tenancy's user: `TenancyCaller<TTenantId, TSeatId>`, `ITenancyCaller`, `TenancyCallerKind` and `TenancyCallers`:
      `TenancyUser<TTenantId, TSeatId>`, `ITenancyUser`, `TenancyUserKind` and `TenancyUsers`.
      `SeatOfCaller<TTenantId, TSeatId>`: `SeatOfUser<TTenantId, TSeatId>`. The name of the query filter,
      `tenancy.caller-tenant`: `tenancy.current-tenant`.
    - Tenancy's row access: `TenancyRowAccess.CallerSeat<TSeat>()`, `CallerSeatId<TSeatId>()` and
      `CallerTenant<TTenantId>()`: `CurrentSeat<TSeat>()`, `CurrentSeatId<TSeatId>()` and `CurrentTenant<TTenantId>()`.
      `TenancyFunctions.CallerSeat`: `TenancyFunctions.CurrentSeat`. `TenancyFunctionNames.CallerPermissions` and
      `PermissionsAMoveChanges`: `CurrentPermissions` and `PermissionsAUnitMoveChanges`. `MoveReach.OfCaller`:
      `OfCurrentSeat`. The descriptor of DDD00101, `CallerSeatOfAnotherType`: `CurrentSeatOfAnotherType`.
    - Tenancy's SQL: `tenancy.caller_seat()`, `caller_seat_row()`, `caller_tenant()` and `caller_permissions()`:
      `tenancy.current_seat()`, `current_seat_row()`, `current_tenant()` and `current_permissions()`. The setting
      `tenancy.caller_tenant`, `TenancyRowLevelSecurity.TenantSetting`: `tenancy.current_tenant`.
      `permissions_a_move_changes(...)`, which answered `"OfCaller"`: `permissions_a_unit_move_changes(...)`, which
      answers `"OfCurrentSeat"`. The export refuses a function whose answer changed under the same name, so the
      function has a new one. The trigger `tenancy_attribution_matches_caller` and its function
      `attribution_matches_caller()` in the module's schema: `tenancy_attribution_matches_current_user` and
      `attribution_matches_current_user()`.
    - Membership: `ICallerMember<TResourceId, TMemberId>`: `ICurrentMember<TResourceId, TMemberId>`.
      `MemberSource.CallerId` and `MemberSourceKind.CallerId`: `MemberSource.CurrentUserId` and
      `MemberSourceKind.CurrentUserId`. `RequireCaller()` of `MembershipAccessManager` and of `IMembershipStorage`:
      `RequireCurrentUser()`. Membership's SQL is written in form 9, so a database that holds form 8 is found by the
      start-up check until the new access file is applied.
    - The page of Tenancy's API reference `docs/tenancy/reference/callers.md`: `docs/tenancy/reference/access.md`.
  - **Breaking, for a host with an accessor of its own.** A user that code began always wins over the host's answer.
    An accessor of the host's own used to decide that itself, and one that did not ask `Callers.Ambient` answered the
    request's user inside `Callers.Begin(...)` as well. The toolkit's own accessors already let a begun user win.
  - The samples follow. The Tenancy sample's `TenantHeader` and the shared `ModuleDatabase` begin their user on
    `AccessManager`. The Webshop's `CallersCustomer` is `CurrentCustomer`. Each sample has the access files the
    export writes with the new names, and after them a migration written by hand that drops what the earlier files
    made under the old names: `*_current_user_names.sql` in `Examples/Tenancy/supabase/migrations` and in
    `Examples/ModularMonolith.Supabase/supabase/migrations`.
  - **Upgrading.** Rebuild, and rename as the list says. A handler that took `ICallerAccessor callers` takes
    `ICurrentUser user` and reads `user.Id` where it read `callers.Current.UserId`. Code that began work with
    `Callers.Begin(...)` takes `AccessManager access` and calls `access.BeginAs(...)` or `access.BeginSystem(scope)`.
    Code that began `Caller.System` calls `access.BeginSystemBypassingRowAccess()`, or `access.BeginSystem(scope)` with
    the module's scope where the module's policies hold that scope. A
    Tenancy application calls them on the `TenancyAccessManager` it takes. A rule changes its second parameter
    and its members. A host that turned off `tenancy.explicit-callers` by name turns off
    `tenancy.explicit-current-user`, and one that turned off `postgres.login-role-may-switch-to-callers` turns off
    `postgres.login-role-may-switch-to-user-roles`. A project that sets `SupabaseCallerFunctions` sets
    `SupabaseCurrentUserFunctions`. A contribution's SQL writes `{user:...}` where it wrote `{caller:...}`.
  - **Upgrading the database.** Let the export write the new access files. They make the new functions, and no
    policy asks an old one after them. A database made by the earlier files still holds the old ones:
    `ddd.use_caller(text, text, text[], text[])`; Tenancy's `caller_seat()`, `caller_seat_row()`, `caller_tenant()` and
    `caller_permissions()` where a policy of a module whose file came later used them; and on each table that
    records who changed it, the trigger `tenancy_attribution_matches_caller`, whose function asks `caller_seat()`.
    Drop them in a migration of your own after the new access files, as the samples' `*_current_user_names.sql` do.
    On a Postgres of your own, `PostgresRowAccess.SetupScript()` makes `ddd.current_user_id()`,
    `ddd.current_user_role()`, `ddd.current_user_claims()` and `ddd.use_current_user(...)`. Drop
    `ddd.caller_id()`, `ddd.caller_role()`, `ddd.caller_claims()` and `ddd.use_caller(...)` after it runs.
- **For the 3.2.0 previews: Tenancy and Membership as 3.2.0 ships them.** After 3.2.0-preview.5 the API of the two
  supporting domains was regrouped. Tenancy has a manager per aggregate and an access manager, Membership has an
  access manager, a member manager and a role manager per kind of resource, an operator's command says `[Operator]`, the markers for domain classes are in
  packages of their own, and the code calls a starter role a starter role, as the docs do. Added, under Core, Tenancy
  and Membership, describes the result. Nobody uses the packages yet, so the old names are gone with no alias.
  - **Breaking.** From 3.2.0-preview.5, was, now:
    - Who acts, in which tenant, and Tenancy's queries:
      - `ITenancyAnswers<TTenantId, TSeatId, TUnitId, TRoleId>` and its implementation `TenancyAnswers<…>`:
        `TenancyAccessManager`, a class the generator writes closed over your ids. `AddTenancy<TContext>()` and
        `AddTenancyAccess<TRequests, TContext>()` register it.
      - `answers.RequireTenant()`: `access.CurrentTenant.Require()`, whose tenant is `Id`, where it was `Tenant`.
      - `answers.Over(db)`, the Entity Framework extension `Over(context)` and its class
        `TenancyAnswersEntityFrameworkExtensions`: `db.Tenancy()`, which the generator writes for your ids, in
        `TenancyEntityFrameworkExtensions`. `answers.Over(source, executor)`: `access.In(source, executor)`.
      - `ITenancyQuestions<…>`: `ITenancyQueries<…>`. Its `WhereIHold(permissions)` is `UnitsWhereIHold(permissions)`,
        and its `RolePermissions(permissions)` is `RolesWithPermission(permissions)`.
      - `TenancyUseCases.BeginSystem()`, `BeginSystemIn(...)` and `BeginTokenIn(...)`: `access.BeginSystem()`,
        `access.BeginSystemIn(...)` and `access.BeginTokenIn(...)`. `TenancyUseCases.CurrentCaller()`:
        `access.CurrentTenant` and `access.CurrentUser`, or `TenancyUsers.Ambient` where the ids are not known.
      - `TenancySystemReads.TenantsToSweepAsync<TTenant, TTenantId>(context, scope, ...)`:
        `access.TenantsToSweepAsync(scope, ...)`, which reads over Tenancy's own context.
      - `AddTenancy` and `AddTenancyAccess` take the access manager to register as a type parameter. The generated
        calls fill it in. A call that names every type argument passes the application's `TenancyAccessManager`, or
        the package's class closed over the ids.
      - A module that wrote its ids where it registered, `AddTenancyAccess<TenantId, SeatId, OrganizationUnitId,
        RoleId, IBillingRequest, BillingContext>()`, writes `[assembly: TenancyIds<TenantId, SeatId,
        OrganizationUnitId, RoleId>]` once instead. It then calls `AddTenancyAccess<IBillingRequest, BillingContext>()`,
        `modelBuilder.AddTenancyReadFunctions()` and `AddBillingMembershipWithTenancy<BillingContext>(rules)`.
    - Tenancy's managers:
      - `TenancyUseCases` and every class nested in it are gone. `TenantCommands`, `OrganizationCommands`,
        `SeatCommands`, `RoleCommands` and `InvitationCommands<TInvitation, TInvitationId>`: `TenantManager`,
        `OrganizationManager`, `SeatManager`, `RoleManager` and `InvitationManager`.
      - `TenancyDirectory`'s reads moved to the manager of what they read. `WhoAmIAsync`, `SeatOverviewAsync`,
        `ListSeatsAsync` and `SeatsByIdAsync`: `SeatManager.WhoAmIAsync`, `OverviewAsync`, `ListAsync` and
        `ByIdAsync`. `ListRolesAsync` and `RolesByIdAsync`: `RoleManager.ListAsync` and `ByIdAsync`.
        `ListUnitsAsync` and `UnitsByIdAsync`: `OrganizationManager.ListUnitsAsync` and `UnitsByIdAsync`.
        `TenancyDirectory.MostIds`: each manager's `MostIds`.
      - `TenantDirectory.ListAsync`, which returned a `TenantDirectoryPage` of `TenantListing(Id, Slug, Name, Status,
        ActiveSeats)`: `TenantManager.ListAsync`, which returns a `TenantManager.TenantPage` of
        `TenantListing(Tenant, Name, ActiveSeats)`.
      - `TenantCommands.RenameOrganizationAsync`: `OrganizationManager.RenameAsync`. `SeatCommands.AddSeatAsync`:
        `SeatManager.AddAsync`. `RoleCommands.FollowPacksAsync`: `RoleManager.FollowStarterRolesAsync`.
      - `GrantAsync(seat, unit, role, until, reason, ...)` and `RevokeAsync(seat, unit, role, ...)`:
        `GrantAsync(seat, role, at, until, reason, ...)` and `RevokeAsync(seat, role, at, ...)`, the role before the
        unit. Each command also takes your object in place of an id.
      - A command returned an id or nothing. It returns the aggregate it made or changed: `ProvisionAsync` the
        `Tenant`, `AddUnitAsync` the `OrganizationUnit`, `AddAsync` and `GrantAsync` the `Seat`, `CreateAsync` the
        `Role`.
      - `ProvisionedTenant` is gone. Give the ids you need in `TenantToProvision` (`TenantId`, `RootId`,
        `AdminSeatId`, `RoleIds`), which is `new TenantToProvision(...)` with no prefix.
      - `RoleSummary`: your `Role`, with `roles.ManagesAccess(role)` for its `ManagesAccess`. `TenantSummary`: your
        `Tenant`, and the overview's `TenantName` its name.
      - `OpenInvitation<TInvitationId>`: your `Invitation`. `IssuedInvitation<TInvitationId>(Id, Token, ExpiresAt)`:
        `InvitationManager.IssuedInvitation(Invitation, Token)`. `AcceptedInvitation(Tenant, Slug, Seat)`:
        `InvitationManager.AcceptedInvitation(Tenant, Seat)`, of your `Tenant` and `Seat`.
      - `AddTenancyInvitations<TInvitation, TInvitationId, TContext>()`: `AddTenancyInvitations<TContext>()`.
      - `TenancyUseCases.IStore`, `IInvitationStore<TInvitation, TInvitationId>` and `InvitationOfToken<TInvitationId>`:
        `ITenancyStore<...>`, `IInvitationStore<...>` and `InvitationOfToken<...>`, in
        `DDDToolkit.Supporting.Tenancy.Managers` and no longer nested. A storage package implements them as before,
        and the application takes them as `TenancyStore` and `InvitationStore`, the aliases the generator writes.
      - The namespace `DDDToolkit.Supporting.Tenancy.UseCases`: `DDDToolkit.Supporting.Tenancy.Managers`, with the
        managers, the stores and `TenantToProvision` in it.
      - `UnitInTree`, `SeatOverview`, `PermissionReach` and `UnitRef`: `OrganizationManager.UnitInTree`,
        `SeatManager.SeatOverview`, `SeatManager.PermissionReach` and `SeatManager.UnitRef`.
      - `[assembly: TemplateFacadeName("TenancyUseCases", "...")]`: one line per manager to name,
        `[assembly: TemplateFacadeName("SeatManager", "...")]`.
    - Operators:
      - `[RequiresOperator]`: `[Operator]`, which is no longer for queries only. `TenancyAccess.RequiresOperator()`:
        `TenancyAccess.Operator(tenant, scope)`, with `TenancyAccess.Operator(forTenant, ...)` beside it, which
        returns the new case `TenancyRequirement.OperatorIn<TTenantId>`. `TenancyRequirement.Operator` carries
        `Tenant` and `Scope`.
      - `TenancyUseCases.BeginOperator(identity)` and `BeginOperatorIn(tenant, identity, scope)`, and
        `TenancyWork.BeginOperator<TTenantId, TSeatId>(identity)` and `TenancyWork.BeginOperatorIn<TTenantId,
        TSeatId>(...)`, are gone from the public API. Put `[Operator]` on the command, with `[ForTenant]` on the
        tenant it names or `Tenant = OperatorTenant.FromRequest`, and take the `using` out of the handler.
      - `ISeatDirectory<TTenantId, TSeatId>` has `FindTenantAsync(slug, cancellationToken)`, which a seat directory
        of your own implements. `TenantSelection` takes the operators' token roles.
    - Starter roles, in the types, their members, the event and the name it is stored under, the catalogue's
      problems, the sync's log lines, and the SQL functions, triggers and columns:
      - `RolePack`: `StarterRole`. `TenancyPacks`: `TenancyStarterRoles`. `IRolePackTexts`: `IStarterRoleTexts`, whose
        `For` takes `StarterRole starterRole`.
      - `ApplicationCatalogue(Packs: ...)` and `ApplicationCatalogue.Packs`: `StarterRoles:` and `StarterRoles`.
        `TenancyCatalogue.Packs`, `PacksFor(shape)` and `AdministratorPackFor(shape)`: `StarterRoles`,
        `StarterRolesFor(shape)` and `AdministratorStarterRoleFor(shape)`.
      - `services.SyncRolePacks()`: `services.SyncStarterRoles()`. `IRolePackSync`: `IStarterRoleSync`.
        `RolePackSyncReport` and its `RolesWithoutTheirPack`: `StarterRoleSyncReport` and
        `RolesWithoutTheirStarterRole`.
      - `PacksFollowed` and its `WithoutTheirPack`: `RoleManager.StarterRolesFollowed` and `WithoutTheirStarterRole`.
      - A role's `FromPack`, `PermissionsFromPack` and `FollowPack(catalogue, by)`: `FromStarterRole`,
        `PermissionsFromStarterRole` and `FollowStarterRole(catalogue, by)`. `FromPack` of `RoleDraft`, `RoleRow` and
        `RoleCreated`: `FromStarterRole`.
      - `RoleFollowedItsPack<TTenantId, TRoleId, TSeatId>`, stored as `tenancy.role-followed-its-pack`, and its
        `Pack`: `RoleFollowedItsStarterRole<TTenantId, TRoleId, TSeatId>`, stored as
        `tenancy.role-followed-its-starter-role`, and its `StarterRole`.
      - The catalogue's problems and the sync's log lines say starter role where they said pack.
      - Tenancy's SQL: `pack_permissions(pack)`: `starter_role_permissions(starter_role)`.
        `tenant_roles_with_permissions()`: `tenant_roles_with_starter_roles()`, which returns `"FromStarterRole"` where
        it returned `"FromPack"`. The triggers `tenancy_role_pack_is_fixed` and `tenancy_role_follows_its_pack`, and their
        functions: `tenancy_role_starter_role_is_fixed` and `tenancy_role_follows_its_starter_role`. The export
        refuses a function whose answer changed under the same name, so the read function has a new name. The access
        file drops the functions it no longer writes, but not the old triggers (below).
      - Tenancy's columns: `Roles."FromPack"` and `Roles."PermissionsFromPack"`: `"FromStarterRole"` and
        `"PermissionsFromStarterRole"`.
    - Markers for domain classes:
      - `[At]`, which was the core's, in `DDDToolkit.Abstractions.Attributes`: Membership's, in
        `Temp.DDDToolkit.Supporting.Membership.Abstractions`, namespace `DDDToolkit.Supporting.Membership`.
        Membership's generator reports DDD00097 and DDD00098. `[Owner]` stays the core's.
      - `[OfTenant]` is new, in `Temp.DDDToolkit.Supporting.Tenancy.Abstractions`. `ScopeToTenant`, `HasMembers` and
        `IsCustomRole` still work, and a context that calls them keeps its own mapping.
    - Membership's access:
      - `IMemberQuestions<TResourceId>` and the static `MemberQuestions`: `MembershipAccessManager<TResource>`.
        The extensions in `MemberQuestions`, `questions.RequireAsync(id, ...)` and `questions.ViaAsync(id, ...)`:
        `access.RequireAsync(id, ...)` and `access.ViaAsync(id, ...)` on the access manager.
        `MemberQuestions.MostResources`: `MembershipAccessManager.MostResources`.
      - `db.Boards.Within(questions.Reach(p))`: `db.Boards.WhereIHold(p)`.
      - `PermissionReach(permissions)`, `MemberPermissionReach<TResourceId>` and `PermissionsOn(reach)`:
        `WhereIHold(permissions)`, which returns the resource in each pair, `PermissionOn<TResource>`, where
        `MemberPermissionOn<TResourceId>` held its id.
      - `MemberReach<TResourceId>`: `MemberReach<TResource>`. `MemberHold<TResourceId>`: `MemberHold<TResource>` or
        `MemberHold<TResourceId>`, of what was asked about.
      - `MemberAccessCheck<TResource, TResourceId>` takes the access manager. What a storage returns is
        `IMembershipStorage<TResource, TResourceId>`, which an application never takes.
    - Membership's managers:
      - A resource's own methods that changed its members go. A handler that loaded the resource, called such a
        method and saved calls the member manager the generator writes, `BoardMemberManager`:
        `members.AddAsync(board, seat, role, until, cancellationToken)`, and `GiveRoleAsync`, `TakeRoleAsync`,
        `RemoveAsync`, `LeaveAsync` and `NameOwnerAsync`. A new resource is added with `members.OpenAsync(resource)`.
        The guard the method held goes into `partial void OnChangingMembers()`, and its events into `OnMemberAdded`,
        `OnMemberRemoved`, `OnRoleGiven`, `OnRoleTaken` and `OnOwnerNamed`. A type of the manager's name that the
        project declares in a namespace is renamed (DDD00106).
      - `[On<T>(LocksMembers = true, LocksOwner = true)]`: `ManagesMembers = true, NamesOwner = true`, which the member
        manager requires as well as the database. `ResourcePermission`'s `LocksMembers` and `LocksOwner`:
        `ManagesMembers` and `NamesOwner`. `rules.MembersLockPermission` and `rules.OwnerLockPermission`:
        `rules.ManagesMembersPermission` and `rules.NamesOwnerPermission`. A resource that marks none changes its
        members only as system work.
      - A role's `Rename`, `SetPermissions` and `Archive`, called by a handler: the role manager the generator writes,
        `BoardRoleManager`, with `RenameAsync`, `SetPermissionsAsync` and `ArchiveAsync`, which require the
        permission `Roles.Custom(managedWith: ...)` names. Rules without `managedWith` let only system work change a
        role. Events go into the role's `OnRenamed`, `OnPermissionsSet` and `OnArchived`.
      - The namespace `DDDToolkit.Supporting.Membership.UseCases` is gone. `IMemberDirectory` and
        `IMemberRolePolicy` are in `DDDToolkit.Supporting.Membership.Managers`, and `IMemberRoles` in
        `DDDToolkit.Supporting.Membership.Access`. `MemberAdmission<TResourceId, TMemberId, TRoleId>`: the member
        manager admits the member and the role itself, and the class is internal. `NamedRoles<TResourceId>` is
        internal. `StarterRoles.Missing(rules, roles)`: `roles.CreateStarterRolesAsync(make)` on the role manager,
        and the class is internal. `MemberOverviews.From(members, owner, now)`, `MemberOverview<TMemberId, TRoleId>`
        and `MemberRoleOverview<TRoleId>`: `members.ListAsync(resource)`, which answers your member rows in the same
        order, with `member.AppliesAt(now)` and `member.HoldsAt(role, now)` for what counts now.
      - The API reference page `membership/reference/use-cases.md`: `membership/reference/managers.md`.
      - DDD00093 and the Postgres start-up check's warning name `ManagesMembers` and `NamesOwner`. The SQL the export
        writes is the same.
  - The Tenancy sample follows:
    - The modules take the managers and `TenancyAccessManager`. Projects and Inspections name Tenancy's ids once,
      with `[assembly: TenancyIds<...>]`. The alias `SampleAnswers` is gone, `SampleQuestions` is
      `SampleTenancyQueries`, and Projects asks `access.TenancyIn(reading)` where it asked
      `access.Questions(reading)`.
    - `Project`, `ProjectRole` and `Inspection` mark their tenant `[OfTenant]`, and their contexts no longer call
      `ScopeToTenant` (see Added, Samples).
    - The Projects module has an operator's command, `RenameTenantProject`, at
      `PUT /operations/tenants/{tenant}/projects/{project}/name` and as the mutation `tenantProjectRename`.
    - The GraphQL type `RolePack` is `StarterRole`, the catalogue's field `packs` is `starterRoles`, and a role's
      field `fromPack` is `fromStarterRole`, in the REST bodies as well. `PackOverview` is `StarterRoleOverview`.
    - The Tenants module has a migration, `StarterRolesRenamed`, and so has the Projects module, whose model reads the
      roles through the renamed function and changes no table.
    - The Projects module changes its crews through `CrewMemberManager` and its project roles through
      `ProjectRoleManager`. `Project` loses `AddToCrew`, `GiveCrewRole`, `TakeCrewRole`, `RemoveFromCrew` and
      `ChangeOwner`, and raises its events from the hooks; `ProjectRole` raises its events from its hooks.
      `OwnPlaceOnTheCrew`, `CrewPeriod`, and `IProjectStore`'s `Add`, `SaveOnlyAsync` and role methods are gone.
      `ProjectMembership.Rules` names `managedWith: TenancyPermissions.RolesManage`. An end that has passed is
      `projects.invalid-period`, the crew's own code, where it was `tenancy.invalid-period`. A crew handler reached
      around its check is refused by the crew manager, `projects.not-permitted`, before the expert hold would refuse
      the save. A seat's own place with another change in the unit of work is saved as the seat, where the store
      refused it.
  - **Upgrading.** Rebuild. Add one migration to the context that maps Tenancy's tables. Entity Framework writes it as
    `RenameColumn` for `"FromPack"` and `"PermissionsFromPack"`, so no row is lost. On Postgres, add to it by hand the
    drop of the two old triggers and their functions, which still fire on the renamed columns:
    `DROP TRIGGER IF EXISTS tenancy_role_pack_is_fixed ON "tenancy"."Roles";`, then
    `DROP FUNCTION IF EXISTS "tenancy".role_pack_is_fixed();`, and the same for `tenancy_role_follows_its_pack` and
    `role_follows_its_pack()`. Add the stored name of the renamed event and the renamed members of the two events,
    for the rows the event log and the outbox hold already: `"EventName"` from `tenancy.role-followed-its-pack` to
    `tenancy.role-followed-its-starter-role`, `"Pack":` to `"StarterRole":` in its payload, and `"FromPack":` to
    `"FromStarterRole":` in the payload of `tenancy.role-created`. The sample's `StarterRolesRenamed` does all of it.
    Then let the export write the new access file after it. A domain project that marks a property `[At]`
    references `Temp.DDDToolkit.Supporting.Membership.Abstractions` and imports `DDDToolkit.Supporting.Membership`.
- **`UseDDDToolkit` keeps a context's migration history in its default schema.** A context whose model has a
  default schema, `modelBuilder.HasDefaultSchema("ordering")`, keeps its history in
  `ordering."__EFMigrationsHistory"` without its options naming it, so the modules that share a database each keep
  a history of their own, where they shared the provider's one in `public` or `dbo` unless every module repeated
  its schema in `MigrationsHistoryTable`. `UseDDDToolkitCore` does the same, and a design-time factory says it with
  the new `UseDDDToolkitDesignTime()` (see Added), so `dotnet ef`, the Supabase export and the running application
  read and write one table. Options that name a history table keep it where they name it, a model without a
  default schema keeps the provider's, a history repository the host put in with `ReplaceService`, in either of
  its forms, keeps its own place, and it works on every relational provider, configured before the call, after it
  or in `OnConfiguring`. Options with an internal service provider of their own (`UseInternalServiceProvider`),
  which the toolkit cannot reach, are refused as the context is made unless they name the history table. The grant
  an exported access file gives the bookkeeping role on the history names the table the context's history
  repository records the migrations in. When the Supabase start-up check finds migrations missing because the
  running context and its design-time factory look in different tables, its message names both, and says what to
  do where the exported files were applied already and where they were not. See
  [The migration history](docs/entity-framework.md#the-migration-history).
  - **Breaking, for a context with a default schema whose options named no history table.** Its history was in the
    provider's default schema and is now looked for in its own: `Migrate()` would try to apply every migration again
    and fail on the first table that is there, and the Supabase check would report every migration missing. Before
    upgrading, keep it where it is by naming it in the application's options and the factory's,
    `UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName))`,
    which is the way for a context exported to Supabase, whose files already record their migrations in that table.
    A context whose migrations Entity Framework applies may instead move the table into the schema once, where it
    holds that context's migrations alone, and add `UseDDDToolkitDesignTime()` to its factory:
    `ALTER TABLE public."__EFMigrationsHistory" SET SCHEMA ordering;` on Postgres,
    `ALTER SCHEMA ordering TRANSFER dbo.__EFMigrationsHistory;` on SQL Server.
- **`UseDDDToolkit` adds what the registered packages bring, after the toolkit's own interceptors.** Up to 3.1 it
  added the toolkit's interceptors and nothing else, and a context ran as its caller only with
  `UseSupabaseRowLevelSecurity` or `UsePostgresRowLevelSecurity` in its own options. Now, once
  `AddSupabaseRowLevelSecurity` or `AddPostgresRowLevelSecurity` is registered, every context on Postgres that
  `UseDDDToolkit` wires runs as its caller, and once `AddTenancy` is registered every context has Tenancy's save
  check, each in the order the toolkit holds a context to. A context's options are one call,
  `UseNpgsql(...).UseDDDToolkit(services)`, and a module added later is wired like the others. The chain written
  out, `UseDDDToolkit(services).UseSupabaseRowLevelSecurity(services).UseTenancy(services)`, keeps working
  unchanged and gives each interceptor once. See [`UseDDDToolkit`](docs/entity-framework.md#usedddtoolkit).
  - **Breaking, for one kind of context.** A context on Postgres that was left without row level security on
    purpose, in an application that registered it for its other contexts, now runs as its caller. Configure it
    with `UseDDDToolkitCore(services)` and the `Use...` calls of the parts it does want, before upgrading. Until
    then its queries run as their caller's role instead of the role the application logged in as. Where that
    login role owns the tables or is a superuser, that takes rights away: the caller sees and changes what the
    policies let it. Where it was a restricted role, it can give more: background work runs as `SystemRole`, on
    Supabase often `service_role`, which passes every policy, and a request as `authenticated` or `anon` with what
    those roles were granted. The information line of `UseDDDToolkit` names such a context the first time its
    options are built: at start in a host that adds `builder.Services.RunStartupChecks()`, and otherwise when the
    context is first used. A context on any other database is not touched, wherever its provider is configured.
- **A project that sets `DDD_Module` is a module.** Up to 3.1 the property only named the generated code; now it
  declares the project's module as well, as `[assembly: Module]` does (see Added, Core). A project that set it and
  was no module is a module from this release: its domain events are stored and published under the module's name
  (`shop.order-placed` where they were `order-placed`, unless `[DomainEventName]` pins them), its Supabase
  migration files are named after the module, and DDD00022 and DDD00023 hold it to the boundary of the modules it
  references. A library that sets it and references Tenancy no longer gets `TenancyPermissionsOfModules`; an
  application, such as a host, still does. A test project is not declared, and a project meant to be no module
  sets `<DDD_DeclareModule>false</DDD_DeclareModule>` beside the property.
- **Methods named `Of` are named after what they do.** `Of` told a reader nothing: `throw TenancyRefusals.Of(code)`
  made a refusal, `ActedBy.Of(caller)` turned a caller into who did something, and `DomainEventName.Of(type)`
  looked a name up. A method that makes a refusal is now `Refuse`, one that turns a value into another `From`,
  and one that looks something up `For`, so a handler reads
  `throw TenancyRefusals.Refuse(TenancyRefusals.SeatNotFound)`. The old names are gone, with no alias left behind;
  only the names change, not what the methods do. See [Refusals](docs/localization.md#refusals).
  - **Breaking, for code that calls `DomainEventName.Of`,** which 3.0.0 to 3.1.0 have: `DomainEventName.Of(type)`,
    `DomainEventName.Of<TEvent>()` and `DomainEventName.Of(domainEvent)` are `DomainEventName.For(...)`. Replace
    the name where you call it; the names events are stored and published under stay the same. Upgrade every
    `Temp.DDDToolkit.*` package together: a package of 3.1.0 or before still calls `DomainEventName.Of`
    (`Temp.DDDToolkit.EntityFramework` does when it delivers domain events and when it registers an event type),
    and next to this release's `Temp.DDDToolkit` that call fails with a `MissingMethodException`.
  - From 3.2.0-preview.1 or 3.2.0-preview.2: `ToolkitRefusals.Of(code, ...)` is `ToolkitRefusals.Refuse(code, ...)`,
    `TenancyRefusals.Of` is `TenancyRefusals.Refuse`, `MembershipCodes.Of` is `MembershipCodes.Refuse`
    (`throw Document.Codes.Refuse(MembershipRefusals.NotFound)`), `ActedBy.Of(caller)` is `ActedBy.From(caller)`,
    `RowAccessRoleNames.Of(options)` is `RowAccessRoleNames.From(options)`, `TenancyActorKinds.Of(kind)` is
    `TenancyActorKinds.From(kind)`, `MemberOverviews.Of(members, owner, now)` is the member manager's `ListAsync` (see
    Membership's managers above), and `MembershipModel.Of(model, memberClass)` is `MembershipModel.For(model, memberClass)`.
  - The samples follow, so code copied from them reads the same. A module's own refusal class makes its refusal
    with `Refuse`: `ProjectRefusals.Refuse(ProjectRefusals.NotFound)`, `InspectionRefusals.Refuse(...)`. The
    Webshop's `CustomerId.Of(caller)` is `CustomerId.From(caller)`. The Tenancy sample's `DateRange.Of(day)` is
    `DateRange.OneDay(day)` and `DateRange.Of(from, until)` is `DateRange.FromOptional(from, until)`, since `From`
    is a range's first day; `CrewOverviews.Of`, `RoleListing.Of` and `ActingSeat.Of` are `From`; and its UI's
    `UiTexts.Of(key, language)` is `UiTexts.For(key, language)`, `TenantChoice.Of(slug)` is
    `TenantChoice.From(slug)` and `ApiProblem.Of(code, title)` is `ApiProblem.WithoutArguments(code, title)`.
    The sample's tests, which the docs send a reader to, follow as well: `TypeScan.Of` and `Markers.Of` are
    `From`, `SentRequests.Of<TRequest>()` is `OfType<TRequest>()`, as LINQ calls that filter, and
    `WholeBatches.Of(keys)` is `WholeAt(keys)`.
- **For the 3.2.0 previews: the permissions that manage grants, seats or units read the grants only where they apply.**
  On Postgres a seat that held `tenancy.grants.manage`, `tenancy.seats.manage` or `tenancy.units.manage` anywhere read
  every grant of the tenant, so a seat that manages units at one unit read the administrator's grants at the root, which
  no request of Tenancy's lets it read. Now the policy on the grants lets such a seat read its own and those at the unit
  where it holds the permission and below it, the units `units_where_i_hold_permission(permission)` returns;
  `tenancy.roles.manage` for the whole tenant still reads every grant, and held below the root nothing but its own.
  Every other permission, `tenancy.settings.manage` and your catalogue's permissions that manage access included, reads
  no other seat's grants, as before. The seats permission at a unit reads the grants there because withdrawing a
  placement takes them with it: the manager reads them to ask for the grants permission too, and the policy on the
  placements reads them to keep a placement that has any. `tenant_administrators()`,
  `seats_holding_permission_at(permission, unit)` and `db.Tenancy().SeatsHoldingPermissionAt` return a right only where
  the caller may read the grant that gives it, from the same definition as the policy: a seat that manages one part of
  the tree no longer learns who holds a permission from above it. `permissions_a_unit_move_changes(parent, new_parent)`,
  which the check of a move needs wherever a right is held, answers another seat's right only where it reaches one
  parent and not the other, which is a right the move changes; one above both parents it no longer answers, and the
  store does the same on every database. Every manager works as before for every caller its request admits, since each
  command asks its permission where it acts, and a change of a seat's status asks `tenancy.seats.manage` for the whole
  tenant. The next build writes the access file that changes the policy and the three functions; the start-up check
  compares them as before. See [Who reads which grants](docs/tenancy/postgres.md#who-reads-which-grants).
- **For the 3.2.0 previews: the managers return the application's own seats and units, whole.** A seat and a unit are
  the application's classes, with every field it added, so Tenancy no longer answers half of one for the application to
  put beside the other. `SeatManager.ListAsync(ct)` and `ByIdAsync(ids, ct)` return the application's seats,
  `IReadOnlyList<TSeat>`, with their identity, placements and grants, in the order of their ids.
  `OrganizationManager.ListUnitsAsync(ct)` returns `UnitInTree`, by path: the application's unit, with its `Path` and
  `Depth` beside it, which are not on the unit. `SeatManager.WhoAmIAsync(ct)` returns `SeatOverview`: the application's
  seat, with its placements and grants, and beside it only what is not on it, the tenant, each unit it is placed at by
  path (`Units`, `UnitOf(id)`), the roles its grants name (`Roles`, `RoleOf(id)`), every permission it holds with where
  it reaches (`Permissions`), and the moment those hold for (`AsOf`, so `grant.AppliesAt(AsOf)` says whether a grant
  applies); nothing in it is the caller's own, so it can show any seat. The tenant picker's
  `TenantSelection.SeatsOfAsync<TSeat>(caller, ct)`, over `ISeatDirectory.AllOfAsync<TSeat>(identity, ct)`, answers
  `SeatInTenant<TSeat>`: the seat, and its tenant's slug, name and status. Each is read in the statements it was read in
  before and tracked by nobody, so nothing done to a seat or a unit is saved, by the question or by a later save in the
  same unit of work; the units come from the new `ITenancyStore.ReadOrganizationAsync`, which reads the organization
  read only. The access rules are the ones before: each question's requirement in C#, and on Postgres the policies,
  which answer another seat's grants only where the caller may read them; elsewhere a listed seat comes with all its
  grants, so the request that shows another seat's grants says who may see them, as the sample's `SeatGrants` does with
  a permission. A seat carries its identity, so what leaves is what the application lists. The Tenancy sample's
  queries answer these classes and records as they are, and its GraphQL types list the fields they show (see The
  Tenancy sample answers Tenancy's classes, above). See [Names](docs/tenancy/names-and-languages.md#names) and [How a
  seat is shown](docs/tenancy/names-and-languages.md#how-a-seat-is-shown). From 3.2.0-preview.1 or 3.2.0-preview.2:
  - `SeatSummary`, `UnitSummary`, `PlacementSummary` and `GrantSummary` are gone. Read the seat's own fields
    where you read a seat summary's, and a unit's own fields where you read a unit summary's `Name`, `ParentId`
    or `Status`, with `Path` and `Depth` beside it as before:
    `(await seats.ListAsync(ct)).Select(seat => new { seat.Id, seat.DisplayName, seat.Status })`.
  - `SeatOverview.Placements` is gone: read `overview.Seat.Placements`, a unit's path with
    `overview.UnitOf(placement.UnitId).Path`, a role's name with `overview.RoleOf(grant.RoleId)?.Name` (`null` for a
    role a filter of your own on the role class hides, whose name a grant summary gave as empty), and whether a
    grant applies with `grant.AppliesAt(overview.AsOf)`.
  - `TenantSelection.SeatsOfAsync(caller)` and `ISeatDirectory.AllOfAsync(identity)` take the seat class,
    `SeatsOfAsync<Seat>(caller, ct)`, and answer `SeatInTenant<Seat>`. `SeatOfUser` stays what `FindAsync`
    answers, for selecting the caller's seat. A seat directory of your own implements `AllOfAsync<TSeat>`, and a
    store of your own `ITenancyStore.ReadOrganizationAsync`.
  - Never let a route or a GraphQL type write every field of the seat class: it carries the identity. List the
    fields you show, as the sample's GraphQL types do with `BindFieldsExplicitly()`, and its routes with the same
    fields.
- **For the 3.2.0 previews: `UseTenancy` names its parameters `optionsBuilder` and `serviceProvider`**, as
  `UseDDDToolkit` and the row level security calls it is chained with do; a call that named them by the old names
  changes with it. `UseMemberHolds` names them the same.
- **For the 3.2.0 previews: the access hold is no longer the default.** A handler on a resource with members no longer
  takes what the check read, `Checked<MemberHold<TResourceId>>.TakeFor(command)`, to load the resource at that version:
  it loads the resource its request names and holds it to the request's own `ExpectedVersion` with `ExpectVersion`,
  which now takes a `long?`. A change between the check and the load is then a lost race only where the caller named a
  version; otherwise it is the last write that wins, which is what a caller that names no version asks for, and a caller
  that lost the permission by then is refused by a database that checks every row. `TakeFor` still works, and
  `MemberAccessCheck` still keeps the hold; a host that wants the save tied to it adds `UseMemberHolds(serviceProvider)`
  to its context, and its handlers drop the line. The Tenancy sample's handlers take nothing from their checks any more:
  `IProjectStore.LoadAsync(id, expectedVersion)`, `ProjectsAccessCheck` keeps no unit, `InspectionsAccessCheck` keeps no
  project, and `GatedProject` and `GatedProjects` are gone; a handler called directly is held by the database, where it
  threw before, and recording an inspection asks Projects' gate a second time, in the handler, for the project's planned
  range, and holds that answer to the check's own rule. The database knows nothing of a closed project, so that rule is
  the application's: a handler of inspections called directly, or one whose project was closed after its check, is
  refused with `projects.closed` in the handler. A seat that gives up its own place on a crew is saved as the
  application's work only for the command whose check let it through, the request in hand, and as the caller otherwise,
  so a handler reached around its check is refused by the database there too. `AccessChecks.RequireAsync` puts the
  request in hand for the flow that asked (`RequestInHand`).
- **For the 3.2.0 previews: system work is no requirement, and a request says what it requires with an attribute.**
  `3.2.0-preview.3` had every request answer `AccessRequirement IRequireAccess.RequiredAccess => ...`, and a requirement
  for the application's own work. System work is a scope trusted code begins around the work, and no requirement, so
  `AccessRequirement.RequiresSystemWork()` and its case `AccessRequirement.SystemWork` are gone, and a request that
  still declares it no longer compiles; `CurrentUserAccessCheck` decides `SignedIn()` alone. From 3.2.0-preview.3:
  - `AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.RequiresSystemWork();` says who may send the
    request instead: `[InTenant]` where system work in a tenant sends it, as the seeding does, `[AllowAnonymous]` for a
    development route, `[SignedIn]` for a signed-in person's registration. Begin the system work around the send or
    inside the handler, `using (access.BeginSystemIn(tenant)) { ... }`, and refuse everyone else where only system work
    may go on, `if (!access.CurrentTenant.Require().BySystem) throw
    ToolkitRefusals.Refuse(ToolkitRefusals.SystemOnly);`, as the sample's `MarkTenantAsDemo` does; Tenancy's
    provisioning refuses everyone else itself. A job that sends nothing calls the manager inside the scope.
  - A request that only system work outside any tenant sends, or one of a module without Tenancy, passes
    `[AllowAnonymous]` alone, since system work is nobody's sign-in: declare that, hold it to the list of requests
    anyone may send, and refuse everyone else in its handler with `user.RequireSystemWork()`, which throws
    `access.system-only` unless trusted code began system work for the flow, as the removed requirement did in the
    access check. Never test `user.Kind` for it: a host that does not require an explicit current user answers system
    work for any flow that began no user.
  - What a client is answered changes where a caller who is no system work sends such a request. After the access check
    it is the handler's `access.system-only`, as before, and in the access check the requirement's own refusal,
    `tenancy.not-seated` for a caller in no tenant where it was `access.system-only`.
  - `AccessRequirement IRequireAccess.RequiredAccess => AccessRequirement.AllowAnonymous();` is `[AllowAnonymous]` on
    the request, `=> AccessRequirement.SignedIn();` is `[SignedIn]`, `=> TenancyAccess.InTenant();` is `[InTenant]`, `=>
    TenancyAccess.Operator();` is `[Operator]`, `=> TenancyAccess.AtTenant(permission);` is
    `[RequiresPermission(permission)]`, `=> TenancyAccess.AtUnit(permission, Unit);` is
    `[RequiresPermission(permission)]` with `[AtUnit]` on `Unit`, `=> MemberAccess.On(permission, Document,
    ExpectedVersion);` is `[RequiresPermission(permission)]` with `[OnResource]` on `Document` and `[ExpectedVersion]`
    on `ExpectedVersion`, and `=> MemberAccess.SeenWith<DocumentId>(permission);` is
    `[SeenWith<DocumentId>(permission)]`; declare the module's interface `partial`, `[AccessRequests] public partial
    interface IBillingRequest : IRequireAccess;`. The property still compiles and means what it meant, and stays the way
    for a requirement computed from the request's values; the attributes are the shorter way for the rest. A request
    that keeps the property where its interface is partial needs nothing else.
  - `RequiredAccess` no longer has to be written on every request where the module's interface is partial, so a
    request that says nothing is DDD00077 there instead of the compiler's CS0535.
  - The message of a request that declares nothing names the attributes: `state what it requires with an attribute,
    such as [SignedIn], or answer RequiredAccess with it, and say [AllowAnonymous] where anyone may send it`.
  - The Tenancy sample follows: every request that reads no computed value says its requirement with an attribute,
    its three request interfaces are partial, `SeatGrants(SeatId Seat, OrganizationUnitId? At = null)` reads the roles
    at one unit for a caller who manages seats there (`GET /tenancy/seats/{seatId}/grants?unit=`) and computes its
    requirement, and `MarkTenantAsDemo` and `SetUpProjectRoles` declare `[InTenant]`. The Tenancy and Membership test
    hosts' request interfaces are marked and partial, and their requests say what they require with attributes.
    See [System work is a scope](docs/access-requirements.md#system-work).
- **For the 3.2.0 previews: requirements combine, and the caller's own is a requirement.** From 3.2.0-preview.3:
  - A rule a handler asked by hand beside its request's requirement, a second permission or the caller's own, is the
    requirement now, checked in the access check before the handler: `if (!own && !await PermissionIsHeldAsync(...))
    throw ...` in a handler is `[RequiresPermission(permission)]` with `[OrOwn]` on the member, and a second permission
    a handler asked at another place is `AccessRequirement.All(first, second)` as the property.
  - What a client is answered changes for such a request: a caller who meets neither way is refused with one
    `access.refused`, a 403, whose `arguments.Reasons` lists each way's own refusal, `access.not-own` and the
    permission's, where the handler answered the permission's refusal alone, `tenancy.not-permitted` say. A combination
    of `All` refuses with the failing case's own code, as before.
  - `access.refused`'s text is `Access to this was refused.` (Dutch `De toegang hiertoe is geweigerd.`), where it was
    `The database refused this change.`: the code is the database's refusal of a save, as before, and the access check's
    refusal of a request none of whose ways was met. Its code and kind are as they were.
  - `new CurrentUserAccessCheck(user)` still compiles; given the scope's services, `new CurrentUserAccessCheck(user,
    services)`, it decides the caller's own of every type a handle is registered for, and without them a `Guid`'s
    alone. The set `AddAccessChecks` makes gives it the scope's services.
  - The access check asks the host who is calling once, before any check, whatever the request requires. In a host that
    requires an explicit current user (`RequireExplicitCurrentUser`), work that began no user now fails with
    `NoCurrentUserException` for every request sent through the checks, where a request of `TenancyAccess.InTenant()` or
    a
    permission of Tenancy's was refused with `tenancy.not-seated`, since Tenancy's check asks its own caller, and one of
    `AccessRequirement.AllowAnonymous()` was let through. Begin the user in that work, `access.BeginAs(...)`,
    `access.BeginSystem(scope)`, `access.BeginSystemBypassingRowAccess()` or a supporting domain's own way, as such a host requires everywhere else. A set of checks
    made by hand asks it of the `CurrentUserAccessCheck` it holds; one without it asks nobody.
  - `Checked<T>.KeepFor` called by the check of a case of a combination keeps nothing until the combination let the
    caller through, and `TakeFor` throws where the cases of one kept several of `T`, pointing at the new `TakeAllFor`.
    A requirement of one case keeps and hands out as before.
  - The Tenancy sample follows: `RenameSeat` is `[RequiresPermission(TenancyPermissions.SeatsManage)]` with `[OrOwn]` on
    the seat, and its handler asks nothing of the caller; `MoveProjectToUnit` requires
    `AccessRequirement.All(MemberAccess.On(ProjectPermissionNames.Edit, Id, ExpectedVersion), new
    ProjectsRequirement.AtUnit(ProjectPermissionNames.Open, UnitId))`, and its handler no longer asks the permission at
    the destination; `OpenProject` computes its requirement, the permission at the unit and, for an owner it names, the
    caller's own seat or `projects.owner.change` there, and its handler no longer asks that permission.
    `ProjectAccess.RequireAtAsync(reading, unit, permission, cancellationToken)` is gone: only the check asks a
    permission at a unit. The Together test host's `ICampusRequest` combines a course's permission with a permission at
    a unit, the Tenancy test host states `[OrOwn]`, `[OwnOnly]` and stacked attributes, and the Membership test host's
    `LeaveDocument` takes a member off a document with `[OrOwn]` beside `[OnResource]`, its handler saving the caller's
    own place as the application's own work under the database's member lock. The sample's scenarios send `OpenProject`
    for another owner without `projects.owner.change`, over REST and GraphQL, and its guard of the property form takes
    no combination a stack of attributes says. See [Requirements that
    combine](docs/access-requirements.md#requirements-that-combine).
- **For the 3.2.0 previews: every request says what it requires.** `3.2.0-preview.1` and `3.2.0-preview.2`
  shipped `AccessRequirement.Open(reason)` and Tenancy's `DecidedByThePackage`, `SystemWorkInTenant` and
  `OperatorsOnly`. They are gone, so a request that still declares one no longer compiles; each maps onto the
  [vocabulary](docs/access-requirements.md#requirements-and-their-attributes):
  - `new AccessRequirement.Open(reason)`: `AccessRequirement.AllowAnonymous()` where anyone may send the
    request, or `AccessRequirement.SignedIn()` where the caller only had to be signed in.
  - `new TenancyRequirement.DecidedByThePackage()`: what the package's manager asks first and the request can name,
    `TenancyAccess.InTenant()`, `TenancyAccess.AtTenant(permission)` or `TenancyAccess.AtUnit(permission, unit)`, and
    `AccessRequirement.SignedIn()` for accepting an invitation or listing one's own seats. The manager still asks the
    rest. The sample's requests show each ([What a request requires of its
    caller](docs/tenancy/who-may-do-what.md#what-a-request-requires-of-its-caller)).
  - `new TenancyRequirement.SystemWorkInTenant()`: `[InTenant]`, with system work in the tenant begun around the send,
    since 3.2.0 has no requirement for system work (see the entry above). A handler that must act in a tenant as system
    work asks Tenancy which (`access.CurrentTenant.Require()`, and `BySystem` where only system work may go on), as the
    sample's `MarkTenantAsDemo` does.
  - `new TenancyRequirement.OperatorsOnly()`: `TenancyAccess.Operator()`, whose record is now
    `TenancyRequirement.Operator`, or `[Operator]` on the request.
  - `new TenancyRequirement.InTenant()`, `new TenancyRequirement.AtTenant(permission)` and `new
    TenancyRequirement.AtUnit<TUnitId>(permission, unit)` are spelled `TenancyAccess.InTenant()`,
    `.AtTenant(permission)` and `.AtUnit(permission, unit)` now.
  - What a client is answered changes in three places. `access.system-only` where `tenancy.system-only` was, from the
    access check and from Tenancy's provisioning, suspending, reactivating and closing a tenant
    (`TenancyRefusals.SystemOnly` is gone). `access.not-signed-in` for a caller who did not sign in, on a request that
    requires a signed-in user, where listing one's own seats answered `tenancy.not-seated` and accepting an invitation
    `tenancy.identity-required`. And in a host that requires an explicit current user, a request that requires a
    signed-in user and runs as nobody fails with `NoCurrentUserException`.
- **For the 3.2.0 previews: a package's row access contribution is written because the application references
  the package.** `3.2.0-preview.1` and `3.2.0-preview.2` wrote one only when the project that runs the export
  listed it, through a class of the application's that handed it the catalogue or a resource's rules, and warned
  (DDD00054) about one it did not list. Tenancy on Postgres and Membership on Postgres now write their SQL into
  every application that references them, from what it marks, so the class and its line go:
  - `public sealed class ShopTenancyRowAccess() :
    TenancyRowAccessContribution(TenancyCatalogue.Build(ShopCatalogue.Application, ShopModules.Permissions),
    ["operator"])` and its `[assembly: UseRowAccessContribution(...)]`: mark the application's part
    `[TenancyCatalogue]`, a static `ApplicationCatalogue`, and the operators' token roles `[TenancyOperators]`, a static
    list of strings; the modules' permissions are found in the lists Tenancy's generator writes from their
    `[Permissions]` classes. With nothing marked the policies are written from `new ApplicationCatalogue()`, as a host
    that leaves `TenancyOptions.Catalogue` unset runs with.
  - `public sealed class DocumentMembershipFunctions() : MembershipRowAccessContribution<DocumentShare>(DocumentMembership.Rules)`
    and its line: mark the rules `[MembershipRules<DocumentShare>]`, once for each kind of resource.
  - A class and a line that are still there are DDD00072, an error, since the SQL would be written twice. A
    module that offers a contribution of its own with `[assembly: RowAccessContribution]` still offers it: its
    assembly declares a module, so its SQL is the application's and is written where the project that runs the
    export lists it, as before, and DDD00069 (where DDD00054 was) reports one that project does not list.
    DDD00054 now reports a package's contribution whose data the application does not mark, and is answered by
    marking it or by leaving the package's SQL out with `[assembly: LeaveOutRowAccessContribution(typeof(X))]`,
    not with `<NoWarn>`.
  - The comment above what such a contribution writes names the package's class and assembly without a version,
    `DDDToolkit.Supporting.Tenancy.Postgres.TenancyRowAccessContribution in DDDToolkit.Supporting.Tenancy.Postgres`,
    where it named the application's class with its project's version, so the next build writes each access file
    the contribution writes into once more, with nothing but that comment changed. After that a release of the
    application or of the package that writes the same SQL leaves the files as they are, and the project that
    held the class needs no version of its own for them. The Tenancy sample's three are `20261006170417` to
    `20261006170419`, which record the roles they were written for as well (see Added, Supabase and Auth), and its
    catalogue's project keeps no version any more. The Tenants one, after the migration `InvitationsSuggestNoName`,
    also holds what this release's entries on a seat write: the guards on a seat's own columns, the sample's rule
    on a seat's name, `key_is_contained` and `seats_in_my_units`.
  - The start-up checks of both packages, and the export's refusal of a rule that asks a set nothing answers,
    say to mark the catalogue, the operators or the rules where they said to list a class; the check that finds
    Tenancy's functions written from another catalogue names `[TenancyCatalogue]` and where the export must see it.
- **For the 3.2.0 previews: `RolePack.Shape` is `SeededFor`.** The name read as if a role had a shape, and a role has
  none. The property says which tenants are given a copy of the starter role, one provisioned with that shape or changed
  to it, and `null` still means every shape. Nothing else changes. A catalogue writes `new StarterRole(..., SeededFor:
  TenantShape.Hierarchical)` where it wrote `Shape:`, and `starterRole with { SeededFor = ... }` where it wrote `Shape
  =` (the type is `StarterRole` since the starter role rename, above). The problem `TenancyCatalogue.Build` reports for
  a shape without exactly one administrators' starter role names what to write: the `SeededFor` of the starter role the
  shape lacks, or the starter role that would be it but is declared with `SeedOnProvision: false`. For more than one, it
  says to keep one of them by seeding the others for another shape, or by declaring them without `Administers`. The
  Tenancy sample's catalogue query follows it: `StarterRoleOverview.SeededFor`, returned as `seededFor` over REST and as
  `StarterRole.seededFor` in GraphQL, where both returned `shape`. See [The administrators' starter
  role](docs/tenancy/roles-and-permissions.md#the-administrators-starter-role).
- **For the 3.2.0 previews: `AddSupabaseAuthAdmin` takes the project's URL**, as `AddSupabaseJwtBearer` does,
  and calls Auth at `{projectUrl}/auth/v1`. `3.2.0-preview.1` and `3.2.0-preview.2` took Auth's own address
  there. A call that passes a project's `https://<ref>.supabase.co/auth/v1` works as before, because a URL that
  already ends in `/auth/v1` is taken as it is. A call that passes a bare Auth server's address still compiles,
  but its calls then go to `{address}/auth/v1/...`, where that server has nothing, and every one of them fails
  with a `SupabaseAuthAdminException`, at the first invitation and not when the host starts. That address moves
  to `SupabaseAuthOptions.AuthUrl`, registered with `AddSupabaseAuthAdmin(supabase, secretKey)`, the object the
  bearer is given (see [Where Auth answers](docs/supabase.md#the-address-of-supabase-auth)).
  - `allowPlainHttp: true` is `SupabaseAuthOptions.AllowPlainHttp`, the one setting for the bearer's keys and
    the admin client's secret key alike.
  - `new SupabaseAuthAdmin(authUrl, secretKey, handler)` is `new SupabaseAuthAdmin(supabase, secretKey,
    handler)`, with a `SupabaseAuthOptions` that names the project, and its `AuthUrl` for a bare Auth server.
  - `new SupabaseAuthAdmin(http, allowPlainHttp)` is `new SupabaseAuthAdmin(supabase, http)`, over a client
    without a `BaseAddress`: where the calls go is the options' to say, and a client that has one is refused.
  - The Tenancy sample's `SampleAuthentication.AuthUrlOf(configuration)` is
    `SampleAuthentication.ProjectOf(configuration)`, which reads `Supabase:Url`, `Supabase:JwtSecret` and
    `Supabase:AuthUrl` into a `SupabaseAuthOptions` for the bearer and the admin client alike.
- **For the 3.2.0 previews: Tenancy's id options are gone.** `TenancyOptions.NewTenantId`, `NewSeatId`, `NewUnitId`
  and `NewRoleId`, and `TenancyInvitationOptions.NewInvitationId`, with which the previews made a new id, are
  removed: Tenancy makes one with the id's own `Create()` (see Added, Tenancy). Delete the lines that set them;
  `services.AddTenancy<TContext>()` needs no callback. An id the generator writes over a `Guid` has the method
  already; one over a `long`, an `int` or a `string` declares it in its partial declaration, or the class over it is
  DDD00067, whose code fix adds a `Create()` for you to write. See
  [How a new id is made](docs/tenancy/your-module.md#how-a-new-id-is-made).
- **Every schema the toolkit writes is in double quotes, so a module's schema may be any name Entity Framework
  takes.** `HasDefaultSchema("Tenancy")`, `"Help_Desk"` and `"order"` work as `HasDefaultSchema("tenancy")` does. A
  script, and so every Supabase access file, the setup script and the statement the interceptor sends name every
  schema in double quotes, a lower-case one and the toolkit's own `ddd` included: `"tenancy".current_seat()`,
  `"desk"."Tickets"`, `GRANT USAGE ON SCHEMA "ddd"`, `CALL "ddd".use_current_user(...)`. One helper writes them, and nothing
  decides any more whether a name needs the quotes. Two members are new: `RowAccessModel.Schema(model)`, the schema a
  contribution's statements make a function of their own in, a trigger's say, and `RowAccessModel.Schema(name)`, for
  any other schema. The quotes hold for the access functions named relative to their module, the functions a
  contribution writes, Tenancy's and Membership's among them, the functions and triggers of column rules, the name a
  rule's `{fn:owner/name}` becomes and what `PostgresRowAccess.FunctionNamesOf` answers, the policies, grants and
  comments, the `ENABLE ROW LEVEL SECURITY` line the Supabase export adds to a migration's file for a new table of a
  schema the Data API serves, `ALTER TABLE "desk"."Tickets" ENABLE ROW LEVEL SECURITY;`, and
  `PostgresCurrentUserFunctions.Toolkit`, which asks `"ddd".current_user_id()` and its two siblings. Where a script finds what an
  earlier one made, to drop it, keep it or take back its grants, it compares the schema and the name the catalog
  keeps, as strings, capitals and all, and two names are one function where Postgres keeps them as one; a script
  writes its functions in the order it always did. The start-up checks name a schema the same way,
  `"tenancy".key_is_live`, `REVOKE CREATE ON SCHEMA "ddd" FROM PUBLIC;`, so a fix they name runs as it is written. A
  table, a column and a function keep their own names, and what the toolkit does not name is written as it was given:
  an access function named `schema.name`, `Sql.Call`, current user functions of your own, a hand-given
  `RowAccessExport.FunctionNames`, Supabase's `auth.uid()` and pgmq's functions; the rest of a migration's file is
  Entity Framework's SQL and names a schema as Entity Framework does. A migration file exported before this change
  whose new table names a schema now compares as `Changed`, so delete it and export it again (no sample has one). Up
  to `3.2.0-preview.3` a script refused a function it would make in a schema that was not lower case letters, digits
  and underscores; that refusal is gone, and a schema longer than the 63 bytes Postgres keeps of a name is the only
  one refused. Since the quotes change every access file's SQL, the next build writes one new access file per module,
  which differs from the one before it in the quotes alone: the Tenancy sample's are `20261023170856` to
  `20261023170858`, the webshop's Ordering file is `20261023170858`, and the files before them stay, as a database may
  have applied them. The login role's file names no schema, and has no new one. On Supabase, a schema the Data API
  serves goes into `[api] schemas` as the model spells it, without quotes. See
  [Schema names](docs/row-level-security.md#schema-names) and
  [A schema of any name](docs/supabase.md#schema-names-with-capitals-or-sql-keywords).
  - From `3.2.0-preview.3`: what the toolkit writes says `"tenancy".current_seat()` where it said
    `tenancy.caller_seat()`, `GRANT USAGE ON SCHEMA "ddd"` where it said `GRANT USAGE ON SCHEMA ddd`, and
    `CALL "ddd".use_current_user(...)` where it said `CALL ddd.use_caller(...)`. Postgres reads a lower-case schema the
    same either way, so no caller gains or loses a row: commit the new access files (`Check` fails in CI until they
    are there) and apply them with `supabase db push`. A test of your own that compares the toolkit's text, a
    script, a start-up check's message or the interceptor's statement, compares the quoted form.
- **The pgmq check is one of the start-up checks, and runs once the host asks for them.** `AddPgmqSink` and
  `AddPgmqConsumer` register it with the others, where they registered a hosted service of its own that ran in
  every host with a sink or a consumer. It now runs, in `StartingAsync` as before, in a host that calls
  `RunStartupChecks()`, and not in one that does not: a host that relied on it calls that once. It turns off by its
  name, `pgmq.extension-installed`, and `CheckExtensionOnStart = false` leaves one sink's or consumer's database out
  of it. It runs as system work, as every start-up check does.
- **The drop at the start of every script of policies takes the triggers of column rules away too,** found by
  the comment each carries, `PostgresRowAccess.ColumnRuleComment`, as the policies are found by theirs, so a
  column rule taken out loses its trigger with the next script, and a migration of a module with rules may
  drop or change a column a column rule holds. The next build of an application that exports its migrations
  writes a new access file for every module that has one; a migration exported before is compared without its
  drop, as it always was.
- **DDD00031 covers a marked context as well as a marked factory**, and is titled "A [SupabaseMigrations] context
  or factory must be one the build can make". Besides a factory the generated code cannot create, it reports, in
  the context's project, a marked context the build cannot write a factory for and that has none of its own, and,
  where the export runs, a marked context whose assembly, or the exporting application itself, holds more than one
  factory for it, whose assembly holds none, or that the project cannot see. The export's warning for a project
  that references nothing to export now says "No context or factory marked [SupabaseMigrations]".
- **The Supabase export writes the privileges and forces the policies unless a project turns them off.**
  `SupabaseMigrationOptions.WriteGrants` and `SupabaseMigrationOptions.ForceRowLevelSecurity` are `true` by
  default, and the build reads an unset `SupabaseRowAccessGrants` as `Write` and an unset
  `SupabaseForceRowLevelSecurity` as `true`, so a project that logs in as a role that owns nothing, as the docs
  and the Tenancy sample do, sets neither. Every access file then ends with the privileges of its tables, read
  from its policies, forces every table it turns row level security on for, and makes the scoped system role,
  `ddd_system_in`; a module with an outbox, an inbox or an event log and no rule gets an access file for them.
  Forcing takes nothing from a host that logs in as `postgres`, which owns the tables Supabase's CLI makes and may
  bypass row level security. `RowAccessExport`, for a Postgres of your own, keeps both off. The error for an
  unknown value of either property names the default. See
  [Privileges, forced policies and the bookkeeping role](docs/supabase.md#privileges-forced-policies-and-the-bookkeeping-role).
  - **Breaking, for a host that exports Supabase migrations and relied on the old defaults.** 3.1.0 wrote
    neither, and the 3.2.0 previews only when asked. The host's next build writes a new access file for every
    module with rules, and one for every module with an outbox, an inbox or an event log. A host that grants
    the privileges of its tables by hand and has to keep doing so sets
    `<SupabaseRowAccessGrants>None</SupabaseRowAccessGrants>` (`WriteGrants = false` when it exports by hand),
    and so does one whose callers write tables without rules under such grants: with the privileges written, a
    module's outbox takes rows only from the signed-in user, the scoped system role and the roles its policies
    let write. A host whose tables' owner may not bypass row level security while its own work runs as that
    owner sets `<SupabaseForceRowLevelSecurity>false</SupabaseForceRowLevelSecurity>`
    (`ForceRowLevelSecurity = false`). A project that set `Write` and `true` may drop both lines; its files stay
    as they are. A host that logs in as a role of its own made by hand grants that role `ddd_system_in` in a
    migration of its own (`grant ddd_system_in to <login role>;`), or names it with `SupabaseLoginRole`, whose
    migration does: every access file now makes the scoped system role, and
    `EnsureLoginRoleMaySwitchToUserRolesAsync` asks about it wherever it exists.
  - While the access files write the privileges, `Roles.System` set to one of Postgres's or Supabase's own
    roles, `service_role` for one, fails an export by hand before anything is written: every file makes the
    bookkeeping role and holds it to the policies, so such a role would fail every file where it was applied. The
    build's `system=service_role` says another thing since, below.
  - `Examples/ModularMonolith.Supabase` keeps its grants written by hand with `SupabaseRowAccessGrants` set to
    `None`, since a guest reprices products in Catalog, which has no rules, and its new Ordering access file,
    `20261006170415`, forces the policies and records its roles (see Added, Supabase and Auth).
    `Examples.Tenancy.Exporter` drops both properties, which changes none of its files.
- **On Supabase every kind of user has a default role, system work's included.** `SupabaseRowAccessRoles`
  takes `user=authenticated|anonymous=anon|system-in=ddd_system_in|system=ddd_system` for every pair it leaves out,
  and so do `SupabaseMigrationOptions.Roles` by hand, now `SupabaseRowLevelSecurity.DefaultRoles`, and
  `AddSupabaseRowLevelSecurity`, whose `SystemRole` is `ddd_system` (`SupabaseRowLevelSecurity.DefaultSystemRole`)
  where it was `null`. The access files make that role and give it the toolkit's bookkeeping and nothing else, so
  an application that logs in as a role that owns nothing writes neither the property nor `SystemRole`. Every
  module gets an access file for it, also one without a rule or any of the toolkit's tables, since system work
  reads each module's migration history at start-up (`PostgresRowAccess.WritesFor` says so for a script that writes
  privileges and has a bookkeeping role). `system=none` runs system work as the role the application logs in
  as, and `system=service_role`, or another of the platform's roles, runs it as that role, past the policies: either
  way the files make no bookkeeping role. That pair was refused while the files wrote the privileges, and is the way
  to say it now. With the `system` pair left out, a pair that gives a caller `ddd_system`, `anonymous=ddd_system` for
  one, fails the export and the registration as `system=anon` does. With `SupabaseRowAccessGrants` set to `None`
  and the `system` pair left out, the build warns that no file makes `ddd_system`. See
  [Privileges, forced policies and the bookkeeping role](docs/supabase.md#privileges-forced-policies-and-the-bookkeeping-role).
  - **Breaking, for a host that registers `AddSupabaseRowLevelSecurity` and left `SystemRole` unset.** 3.1.0 ran its
    work outside a request as the role it logged in as, and now runs it as `ddd_system`, which reads the outbox,
    the inbox and the migration history and nothing else, and exists only where the access files made it. A host
    that logs in as the tables' owner and runs its background work as that owner on purpose says
    `<SupabaseRowAccessRoles>system=none</SupabaseRowAccessRoles>` in its own project file, which the build records
    in it, and in the exporter's as well where the export runs in a project of its own, so the files make no
    bookkeeping role and record that they made none. `options.SystemRole = null` in code alone is enough only where
    the database has no access file of this version, a host without the export: the files of an export that left
    the pair out give the bookkeeping to `ddd_system`, and the start-up check stops a host whose system work runs
    as the login role against them. One whose system work runs as `service_role` says `system=service_role` in
    the same places. A project that wrote the default pairs out may drop them, and a host that set
    `SystemRole = "ddd_system"` may drop that line; its files and its roles stay as they are. An export that left
    the pair out writes `ddd_system` into every access file with its next build.
  - `Examples/ModularMonolith.Supabase` says `system=none` in its host's project file, since it logs in as
    `postgres` and its work outside a request runs as that owner on purpose. `Examples.Tenancy.Exporter` maps the
    operators' token role and nothing else, and the Tenancy host maps it in code and sets no `SystemRole`.
- **Supabase Auth: two kinds of token, each checked with its own kind of key.** Auth signs a user's token
  with a signing key whose public half it publishes (ES256 or RS256), or with the project's JWT secret
  (HS256). A host given the secret, with `UseSupabaseJwtSecret` or `SupabaseAuthOptions.JwtSecret`, used to
  check every token with it, and so refused the tokens of a stack whose Auth signs with a key, as the one
  the Supabase CLI starts does. It now takes both: a token whose header says HS256 is checked with the
  secret and nothing else, and one that says ES256 or RS256 with the keys Auth publishes. A host without
  the secret takes published keys only, as before. Each kind keeps to its own algorithms, so a published
  key is never taken for a secret, and a token signed any other way is refused without asking anybody.
  Nothing is fetched for a token signed with the secret. This holds for `AddSupabaseJwtBearer` and for
  `SupabaseTokenValidator`, and so for the Azure Functions middleware. See
  [Two kinds of token](docs/supabase.md#signing-keys-and-the-jwt-secret).
  - The published keys are fetched from `{Auth}/.well-known/jwks.json` directly, where the project's
    discovery document was read first, when the first token needs them and not before. They are kept and
    fetched again as ASP.NET Core's JWT bearer does, by the scheme's `AutomaticRefreshInterval`,
    `RefreshInterval` and `RefreshOnIssuerKeyNotFound`, through its `Backchannel`. A key Auth stopped
    publishing is refused from the next fetch on. A request for the keys ends with the timeout of the
    client that fetches them, and a token that waits behind another token's fetch stops waiting after as
    long.
  - The published keys are fetched over https. Plain http is taken for an Auth server on the same machine,
    `localhost` or a loopback address. A project URL or an Auth URL in plain http to another machine is
    refused when the host starts, where it used to be asked in the clear: whoever answers for the keys
    decides who is signed in. A host whose Auth server is on a private network of its own says so with
    `SupabaseAuthOptions.AllowPlainHttp`, the setting the admin client reads for its secret key as well.
  - `AddSupabaseJwtBearer` no longer sets `JwtBearerOptions.Authority`, and `UseSupabaseJwtSecret` no
    longer sets `ValidAlgorithms` or clears the authority: it adds the secret as the scheme's
    `IssuerSigningKey`. A host that sets an authority or a metadata address itself has the published keys
    come from there. `TokenValidationParameters.ValidAlgorithms`, where a host sets them, narrow both kinds.
  - The scheme's token handlers are replaced by `SupabaseTokenHandler`. A scheme with
    `JwtBearerOptions.UseSecurityTokenValidators` on would pass it by, and is refused when its options are
    first read.
  - The webshop's Supabase host (`Examples/ModularMonolith.Supabase`) and the Tenancy sample's host use the
    same registration.
- `PostgresRowLevelSecurityOptions.SystemRole`'s documentation recommends a role without `BYPASSRLS` that
  holds only the toolkit's own tables, where the login role holds nothing.
- **A connection opened outside Entity Framework gets the caller.** A connection passed to
  `UseNpgsql(connection)` already open used to get nothing and run as the login role. It now gets the caller
  before the context's first command, which costs one round trip, once. Where a transaction is
  already open on it, the command is refused with `RequireExplicitCurrentUser`, and logged once per connection
  without, because the caller cannot be set safely there. What a connection carries is remembered for the
  whole process, so a connection one context opened carries its caller into another context with another
  instance of the interceptor, and it is forgotten when the connection closes, whoever closes it. See
  [A connection you pass in](docs/row-level-security.md#a-connection-you-pass-in).
- Every script of policies and every exported access file makes `ddd.use_current_user` in its prelude, so the next
  build of an application that exports its migrations writes a new access file for every module that has one. The setup script
  gives the login role `USAGE` on the `ddd` schema, which the procedure needs.
- The refusals of `No Reset On Close` and of Supabase's transaction pooler name the `Transaction` scope as a way
  out.
- **Samples: a GraphQL operation of the webshop is a static method.** A query, a mutation or a subscription is a
  static method marked `[Query]`, `[Mutation]` or `[Subscription]`, with `[Service]` on what is injected, and
  HotChocolate's generated `Add{Name}Types()` registers them; a class no longer extends `Query` with
  `[ExtendObjectType]`. Every schema holds the fields it held. In a module's source schema the fields of `Query`
  and `Mutation` now come in the order of their classes' names, and the webshop's `AddInventoryProductStock`,
  `AddPaymentsOrderStub` and `AddShippingOrderStub` are gone, because the generated registration adds what they
  added. See [Register](docs/graphql.md#register).
- **Samples: the webshop is `Examples.Webshop`.** Its modules, hosts and services are projects and namespaces
  `Examples.Webshop.*` (`Examples.Webshop.Ordering`, `Examples.Webshop.Host`,
  `Examples.Webshop.Pgmq.Storefront`), in the folders they were in; its tests are `Tests/Examples.Webshop.Tests`
  and, with the Tenancy sample's AppHost, `Tests/Examples.AppHost.Tests`; and the two projects the samples share
  are `Examples.Hosting` and `Examples.ServiceDefaults`. No module, event, schema or migration changed its name.
  A sample is an application, and an application is not in the toolkit's namespace: inside `DDDToolkit.*` the
  code HotChocolate generates for an `[ObjectType<T>]` class takes `HotChocolate` for the toolkit's
  `DDDToolkit.HotChocolate`. Each storefront service now adds a line's product to `OrderLine` in a static
  partial class with `[ObjectType<OrderLine>]`, `GraphQL/OrderLineProduct.cs`, where it had a class with
  `[ExtendObjectType]`.
- **Samples: the shared hosting opens SQLite without the driver's connection pool**
  (`ModuleDatabase.SqliteConnectionString`), for the webshop's modules: with the
  pool on, Microsoft.Data.Sqlite can hand one native connection to two connections opened at the same moment.
- The parameterless constructor generated for a `sealed` entity or aggregate root is `private` instead
  of `protected`. A protected member of a sealed class is warning CS0628, in generated code, where a
  project building with `TreatWarningsAsErrors` could not get rid of it. Entity Framework uses either.
- **A save a row level security policy denies is refused with `access.refused`.** Through `UseDDDToolkit`,
  an insert or an update whose new row a policy refuses used to throw a `DbUpdateException` around
  Postgres's `42501`, and an update or a delete of a row a policy hides from the statement, which finds no
  row, used to throw a `ConcurrencyConflictException`, sending a client into a retry that could never
  succeed. Both now throw a `RefusalException` with the code `access.refused` and the kind `NotPermitted`,
  with what the save threw as its inner exception. To tell a denial from a lost race,
  `AggregateVersionInterceptor` reads each row the failed statement was for again, by its key and as the same
  caller: its own concurrency tokens, or its aggregate root's `Version` for a child that has none. A row
  that is gone, hidden or changed stays the `ConcurrencyConflictException` it was. That is one query for each
  row of a save that found no row, on every database, and none for a save that succeeds. A policy's denial of
  a new row is known by the routine Postgres names with the error, `ExecWithCheckOptions`, untranslated, and
  never by the words of its message, so a server whose `lc_messages` answers in another language is read the
  same; the log line names the table the message quotes, or, where it cannot be read, the one table the failed
  save wrote. A missing privilege, which is `42501` as well, is not a refusal and fails as before, and neither
  is a statement with `row_security` off by a role the policies hold, whose `42501` names row level security
  too. Code that caught either exception to detect a policy's denial catches the refusal instead. A refusal,
  a policy's or a guard's, is logged through the context's logger factory, under the category of
  `DatabaseRefusalInterceptor`, as what it was. Where the request being handled passed an access check
  (`RequestInHand`, under Added), the check is asked again first. When it refuses now, the caller's rights
  changed between the check and the save, a key taken from its role say, and C# and the database agreed: an
  information line says so, with no stack trace. When it still lets the caller through, or the flow passed no
  check, the application allowed what the database does not, and that is a warning: "C# and the policies
  disagree", or the guards, naming the request and its requirement when there is one, so whoever reads it sees
  what was asked again. A check that gives no answer when it is asked again, a failure or a
  `ConcurrencyConflictException`, leaves the warning, which says why. The check is asked only for a refused
  save, and only when a logger listens. See
  [When the policies refuse what C# allowed](docs/row-level-security.md#when-the-policies-refuse-what-c-allowed).
- `UseDDDToolkit` adds a fourth interceptor, `DatabaseRefusalInterceptor`, after
  `AggregateVersionInterceptor`. A context that adds the toolkit's interceptors by hand adds it too, or
  keeps the failures it had.
- **`UseDDDToolkit` builds its domain event interceptor instead of resolving it**, so it works in the
  options callback of a context pool, which is handed the root provider; the scoped registration of
  `PublishDomainEventsInterceptor` stays for a host that adds it by hand. Which services the in-process
  handlers get is decided per save: the scope the context was bound to, or, for a context that is not
  pooled, the provider its options were built with, as before. Two refusals follow from it, both an
  `InvalidOperationException` thrown before any event leaves its aggregate. A pooled context that was given
  no scope refuses to dispatch in process; the outbox needs no scope and is not affected. And with options
  built once without a pool, `AddDbContext(..., optionsLifetime: ServiceLifetime.Singleton)` or
  `AddDbContextFactory`, a container that validates scopes used to refuse while the options were built;
  it now refuses at the first in-process dispatch, and a save with nothing to dispatch goes through.
- `FailureTranslations.ToolkitCodes()` expects `access.refused`, `access.role-not-allowed`,
  `access.not-signed-in`, `access.system-only` and `access.not-own` as well. They ship in English and Dutch; for any other
  language your check now reports them until your own resource has the keys.
- **Row level security: a token's role claim no longer runs as a signed-in user whatever it says.** A
  signed-in user's queries ran as `UserRole` for any `role` claim. The claim now picks the database role
  only through a list: `authenticated`, or no claim, is `UserRole`; a role in `TokenRoles` is the role it
  is mapped to; a token that names `UserRole` or `AnonymousRole` itself, or `anon`, runs as that role; and
  any other role is refused with a `RefusalException`, `access.role-not-allowed`, before the context
  connects, so a token that names the system's role or the login role runs as neither. A host whose tokens
  carry `authenticated` or no role is not affected. One whose tokens carry a role of their own maps it:
  `options.TokenRoles["member"] = options.UserRole` keeps what it had.
- `CurrentUserSnapshot.FromClaims` gives a user whose `role` claim is not text, a list of roles say, that claim as it
  is written for its `Role`, where it gave no role at all: such a token is no longer read as one without a
  role claim, which is a signed-in user's.
- `PostgresRowLevelSecurityInterceptor` reads its options once, when it is built: changing the options
  object afterwards no longer changes the roles of later connections. The anonymous and the system claims
  were already read once, so such a change gave a connection one role and another's claims.
- **Row level security: every policy is for one command and one role.** The policies of an aggregate's
  own table are now written like its entities': one per command and role, and never `FOR ALL`. Where
  several rules grant a role the same command on a table, they share one policy whose condition is theirs
  OR-ed together, which Postgres did with the separate policies anyway, so no caller gains or loses a row.
  Every policy therefore has a new name:
  - a policy from one rule is `"<rule> (<command>) for <role>"`, for example
    `"A customer has their orders (select) for anon"`, where 3.0.0 wrote `"A customer has their orders (read)"`
    for `anon, authenticated` together, or `"Nobody orders for somebody else"` for a rule with one
    operation;
  - a policy several rules share is `"<table> (<command>) for <role>"`, for example
    `"Orders (select) for authenticated"`, with a comment above it naming the rules;
  - the commands are `select`, `insert`, `update` and `delete`, where 3.0.0 wrote `read`, `create`,
    `change` and `remove`, or nothing for a rule with one operation or all four.

  The next script or access file drops the old policies, found by their comment, and makes the new ones.
  SQL, a test or a pgTAP check of your own that names a generated policy needs the new name: find it with
  `select policyname from pg_policies where schemaname = '<schema>' and tablename = '<table>'
  and cmd = '<SELECT|INSERT|UPDATE|DELETE>' and '<role>' = any(roles)`, and prefer asking that over a
  name, because a policy's name changes when another rule starts or stops granting the same command to the
  same role. A Supabase host's next build writes a new access file to commit; a host on a Postgres of its
  own renders its script again, as a new migration.
- A rule's roles are written as they are spelled, in double quotes where Postgres would otherwise fold them,
  so `To = ["Moderator"]` is the role `Moderator`, where 3.0.0's unquoted name meant `moderator`. A rule
  for `PUBLIC`, in any spelling, is refused when its policies are written, and so is a role whose name has
  a `$` or is longer than the 63 bytes Postgres keeps. `PostgresRowLevelSecurityOptions` refuses the same
  for its roles, and a `pg_` name as well.
- `PostgresRowAccess.SetupScript()` also makes `ddd_system_in`, checks it, and grants it to the login role,
  so it now needs a role that may create roles even where `anon` and `authenticated` exist already; set
  `PostgresRowLevelSecurityOptions.SystemInRole` to `null` to leave the role out. Where the setup and the
  migrations run as different roles, run this version's `SetupScript()` first, as the role that ran it
  before, so a script whose policies are for `ddd_system_in` finds the role made and granted.
- `PostgresRowAccess.Script` and `CreateStatements` have overloads that take a `RowAccessExport`, so a call
  that passes `null` for the current user functions by position, `Script(context, rules, functions, null)`, is
  ambiguous now and no longer compiles. Pass it by name, `currentUserFunctions: null`, or leave it out.
- `CurrentUserKind`, which was `CallerKind`, has a fourth value, `SystemIn`. A `switch` of your own over it that has no
  default arm
  misses a case, and the interceptor refuses a kind it has no role for rather than running it as the
  system.
- `EnsureSupabaseMigrationsAppliedAsync` reads the migration history as system work, whatever user is current, so it
  works on a context with row level security in a host that requires an explicit current user.
- `PostgresRowLevelSecurityInterceptor` is a command and a transaction interceptor as well, and has a
  constructor that takes the settings, the `CurrentUserOptions` and a logger, which dependency injection uses.
  `CurrentUser`, which was `AmbientCallerAccessor`, takes the `CurrentUserOptions` and the host's `ICurrentUserSource`.
- A role named `none` is refused where a role is configured, in `PostgresRowLevelSecurityOptions` and
  `RowAccessRoleNames`: switching to it goes back to the role the application logged in as.
- **Row level security: `==` between values that cannot be null is `=`.** A rule's `==` and `!=` between two
  operands whose C# types are value types that are not nullable, an enum, a number, a flag, a `Guid` or an
  id that is a struct, are now `=` and `<>`, which an index can answer, where 3.0.0 wrote
  `IS NOT DISTINCT FROM` and `IS DISTINCT FROM` for every comparison. No row changes its answer: neither
  side can be null. With a nullable operand they stay as they were. The policies' text changes with it: a
  Supabase host's next build writes a new access file for a module whose rules compare such values, and a
  host on a Postgres of its own renders its script again, as a new migration.
- `RowAccessFunction` takes a logical name, `owner/name`, or a name relative to an owner it is given, as
  well as `schema.name`, and has `LogicalName`, `Owner`, `IsQualified`, `Parameters` and `Shape`. Two access
  functions are one name when their logical names are, whatever schema they would be created in.
  `RowAccessFunction.For(aggregate, name, sql)` keeps its meaning.
- DDD00038's title and message cover access functions' parameters, contracts' questions, `[AccessFunctions]`
  questions and function names, and DDD00039's message names what a rule may ask besides the aggregate and
  the caller.
- **Row level security: access functions are executable by the roles that ask them, and no others.** A
  script, and so every Supabase access file, now revokes each access function from `PUBLIC`, takes back
  every other grant on it but its owner's, what a schema's default privileges gave included, and grants it
  to the roles of the policies that ask it; before, every role could execute it. A script of one context,
  `PostgresRowAccess.Script`, knows only that context's policies: a policy of another module that asks one
  of its functions, through a contract, for a role this context's policies are not for fails with
  "permission denied for function" until the modules are written together, with `PostgresRowAccess.Scripts`
  as the Supabase build does, or the function is granted after the script. A `GRANT EXECUTE` of your own on
  an access function is taken back by the next script, so SQL of your own that calls one as a role no policy
  asks it for needs that grant after every script. A host's next build writes a new access file for every
  module with access functions, and a host on a Postgres of its own renders its script again, as a new
  migration.
- **Functions are created in the order they ask each other**, within a script, rather than by name: a
  function whose body asks one that sorts after it was refused where Postgres checks function bodies when
  it creates them, as the Supabase CLI does. Functions that ask each other in a circle are refused, naming
  them.
- **Scripts and access files are ordered by what they ask.** `PostgresRowAccess.Scripts` and the Supabase
  export put a context before every context whose rules, access functions or contributions ask a function
  it defines, and otherwise keep the order given, where they put every context that defines an access
  function first. Contexts that ask each other's functions are refused, naming them and the functions.
  `SupabaseMigrations.Export` and `Compare` of several sources report them in that order.
- **The Supabase export refuses an access function whose parameters or return type changed** against the
  module's newest access file, with a message that says to give it a new name: Postgres cannot change
  either in place, and cannot drop the function while other modules' policies use it.
- **A script leaves a function it no longer writes while something still asks it**, a policy of a module
  whose script comes later, rather than failing to drop it; the context's next script drops it once
  nothing does.
- The code the Supabase build generates into a host calls
  `SupabaseMigrationBuild.RunIfRequested(All, Rules, Functions, Contributions)`, with the contributions the
  host lists; `RunIfRequested` and `Run` have overloads that take them.
- **`DDDToolkit.HotChocolate` and `DDDToolkit.HotChocolate.Fusion.InMemory` ask for HotChocolate 16.6.9 or
  later**, where 3.1.0 asked for 16.0.0 and 16.6.6, and `3.2.0-preview.3` for 16.6.6 in both: they declare
  `HotChocolate.AspNetCore`, `HotChocolate.Types.Analyzers` and the two Fusion packages at 16.6.9. HotChocolate
  asks that all of its packages in one application are the same version, and a module compiled against 16.0.0 did
  not run under
  the in-memory gateway, which brought 16.6.6: a field paged with a total count threw a
  `MissingMethodException`. 16.6.9 is the first release whose Fusion packages bring a
  `System.Security.Cryptography.Pkcs` without the advisories
  [GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx) and
  [GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7): 10.0.13, where 16.6.8 and
  before bring 10.0.0. An application on an older HotChocolate 16 moves its HotChocolate packages to 16.6.9
  or later, all of them to one version; from `3.2.0-preview.3` that is every HotChocolate, GreenDonut and Fusion
  package it references, from 16.6.6 to 16.6.9.
- **`DDDToolkit.HotChocolate.Fusion.InMemory`: source schemas that do not compose fail the start at once,
  and say why.** The start used to wait out `CompositionTimeout` and then, more often than not, report only
  that there was no schema: HotChocolate's in-memory connector composes in its constructor and tells only
  who is listening at that moment. The package now listens before the composer starts, stops waiting when
  the composer refuses, and lists every error it found, where the composer's own exception names the first.
- **`DDDToolkit.HotChocolate.Fusion.InMemory`: the gateway is an endpoint, and its schema is a tool's to read.**
  Up to 3.1 `MapInMemoryFusionGateway()` added a branch of the pipeline, which nothing could require authorization
  of, served the schema file to whoever reached it, and allowed introspection nowhere, Development included, since
  the gateway's own container knew no environment. Now it maps an endpoint at `{path}/{**slug}`, so it runs after
  every middleware of the pipeline, wherever it is mapped; introspection follows the application's environment by
  default, as HotChocolate's own schemas do; and outside Development the schema, file and introspection alike, takes
  the schema key, from a signed-in user as well. `AddInMemoryFusionGateway()` and `MapInMemoryFusionGateway(path)`
  keep their signatures, and name the one gateway of every schema `InMemoryFusionGateway.DefaultName`; calling
  `AddInMemoryFusionGateway()` twice fails, where it registered two gateways that fought over one container. The
  endpoint `MapInMemoryFusionGateway(path)` maps requires nothing, so a host's own `IAuthorizationMiddlewareResultHandler`
  may still be registered before or after `AddInMemoryFusionGateway()`.
  - **Breaking, for a tool that downloads the schema outside Development.** `/graphql?sdl` without the key is a 403
    there; give the tool the key ([Reading the schema from a tool](docs/graphql.md#reading-the-schema-from-a-tool)).
  - **Breaking, for middleware mapped after the gateway.** Middleware added after `MapInMemoryFusionGateway()` ran
    only for requests the branch did not take; as with any endpoint it now runs before the gateway too.
- **`DDDToolkit.HotChocolate`: the error types describe themselves in the schema.** `CodedError`, the four
  error types, `ValueFailure`, `RuleViolation`, `FailureArgument` and `RefusalKind`, with every field and value,
  carry a description written for the client that reads the schema, where they had none, so a schema snapshot
  of your own changes once. The toolkit gives them itself rather than leaving them to its XML documentation,
  which the packages now ship: that is written for the C# reader, and HotChocolate finds it only where the build
  put the file beside the assembly, so the source schemas of one gateway could describe a type they share
  differently. Every schema with the conventions now describes them alike, whether it reads XML documentation or
  not. Your own types are described from your own XML documentation, as before. See
  [Typed errors in mutation payloads](docs/graphql.md#typed-errors-in-mutation-payloads).

- **Membership: an owner holds no role, and a resource's rules are made from its permissions.** New in
  3.2.0-preview.5. The owner of a resource holds the permissions said for the owner, by owning it, and nothing
  through a role: there is no owner's role anywhere, so a project, a board or a document opens with its owner on
  the list holding none, a customer archives any role, and naming another owner says what the owner before
  becomes. A resource's permissions are constants of a `[Permissions]` class marked `[On<TResource>]`, and its rules
  are made through its type, which says its name and codes. Who may ask the database's functions follows from the
  application's row access rules on the resource, and the scope whose system work holds every permission is the module's
  own unless the rules say otherwise. Nobody uses the packages yet, so the old names are gone with no alias.
  - From 3.2.0-preview.4, was, now:
    - `new MembershipRules("documents", keys: [...], roles: [...], ...)`: `MembershipRules.For<Document>(Roles.Fixed([...]))`,
      with the permissions declared as constants of a `[Permissions]` class marked `[On<Document>]`. Rules declared by hand
      with a name are `MembershipRules.Declare`, hidden, for tests.
    - the rules' name, `"documents"`: the class's name made plural; `[Members("Documents")]` on the class where it differs.
    - `codes: Document.Codes`: the `Codes` the generator writes on the resource, or a static `MembershipCodes` the
      resource declares itself.
    - `keys:`, every one of which the owner held: `[On<Document>]` on each permission, `Owner = false` for one the
      owner does not hold by owning; `rules.Keys`: `rules.Permissions`, and `rules.OwnerPermissions` for those the owner holds.
    - `seeKey: "documents.view"`: `[On<Document>(EveryMember = true)]`; `rules.SeeKey`: `rules.EveryMemberPermission`.
    - `memberKeys: MemberKeys.Only(...)` and `MemberKeys.AllBut(...)`: `InRoles = false` on a permission no role gives,
      and `otherPermissions: OtherPermissions.AllBut(...)` or `OtherPermissions.All` on `Roles.Custom` or
      `Roles.External` for permissions of other modules; `MemberKeys` is gone, and `rules.MemberKeys` is
      `rules.RolePermissions`.
    - `roles: [...]`: `Roles.Fixed([...])`; `rolesKept: true` with the roles as starters:
      `Roles.Custom(starters: [...])`; `rolesKeptElsewhere: new("tenancy/roles_with_key")`:
      `Roles.External(TenancyFunctions.RolesWithPermission)`; `RolesKeptElsewhere` is gone; `rules.RolesKept` is
      `rules.Roles.Kind == RolesKind.Custom`.
    - `above: new("tenancy/units_where_i_hold")`: `reachFromAbove: true`, beside Tenancy, or
      `reachFromAbove: DepotFunctions.BaysWhereIHold` beside a place of the application's own; `rules.Above` is
      `rules.ReachFromAbove`; and `HasMembers(..., at: row => row.UnitId)`: `[At]` on `UnitId`.
    - `members: MemberSource.Resolved("tenancy/caller_seat")`: left out, since who a member is follows from the
      seat id (`MemberSource.Inferred`); `MemberSource.Resolved("depot/caller_porter")`:
      `MemberSource.Resolved(DepotFunctions.CurrentPorter)`, a `DatabaseFunction`.
    - `changeMembersKey:` and `changeOwnerKey:`: `[On<Document>(ManagesMembers = true)]` and `NamesOwner = true`;
      `rules.ChangeMembersKey` and `rules.ChangeOwnerKey`: `rules.ManagesMembersPermission` and
      `rules.NamesOwnerPermission`.
    - `grantTo: [...]`: gone; the roles the application's row access rules on the resource are written for, never
      `anon`, and `ddd_system_in` while the rules let a scope through.
    - `functions: new MembershipFunctions(...)`: gone; the functions are named after the resource, and
      `MembershipFunctions.For(name)` answers their names.
    - `systemScopes:` left out, no scope: the scope of the resource's own module; `systemScopes: []` for none.
    - `ownerRole: "..."`, `rules.OwnerRole`, `IMemberRoles.FindOwnerRoleAsync`, `MemberAdmission.OwnerRoleAsync`, the
      refusals `no-owner-role` and `owner-role-stays` and the trigger that kept the owner's role in use: gone.
    - `HasMembers(resource => resource.Members, resource => resource.OwnerId, names)`:
      `HasMembers(resource => resource.Members, names)`, with `[Owner]` on `OwnerId`.
    - `Members.Open(ownerRole, now)` in the resource's constructor: `Members.Open(now)`;
      `Members.NameOwner(member, ownerRole, now)`: `Members.NameOwner(member, FormerOwner.StaysAs(role), now)` or
      `FormerOwner.Leaves`; `Members.TakeRole(member, role, ownerRole)`: `Members.TakeRole(member, role)`.
    - `[KeptRole<TRoleId, TResource>]`: `[CustomRole<TRoleId, TResource>]`, with `KeptRoleAggregate`,
      `KeptRoleDraft` and `KeptRoleStatus` as `CustomRoleAggregate`, `CustomRoleDraft` and `CustomRoleStatus`, and
      `IsKeptRole()`: `IsCustomRole()`.
    - A list of keys marked `[TenancyPermissions]` by hand: a `[Permissions]` class (DDD00095 for the list); DDD00063
      is gone with it.
    - `TenancyAccess.ForTheWholeTenant(key)`: `TenancyAccess.AtTenant(permission)`, whose case is
      `TenancyRequirement.AtTenant`; `KeyReach.WholeTenant`: `PermissionReach.AtTenant`;
      `ITenancyQuestions.HoldsTenantWideAsync` and `RequireTenantWideAsync`: `HoldsAtTenantAsync` and
      `RequireAtTenantAsync`; `TenancyRowAccess.HoldsTenantWide`: `HoldsAtTenant`.
  - The Tenancy sample follows: `ProjectCatalogue` and `InspectionCatalogue` are `ProjectPermissions` and
    `InspectionPermissions`, `[Permissions]` classes; a project's owner holds no project role, and records an
    inspection only through a role; `ChangeProjectOwner` takes `FormerOwnerRoleId`, which the REST body and the
    GraphQL input carry as `formerOwnerRoleId`; `TakeCrewRole` takes no lead role; the projects' functions are
    `projects_as_member`, `projects_as_member_with`, `projects_i_see` and `projects_where_i_hold`; and the projects'
    system work runs in the scope `projects`, Tenancy's holding nothing on a project.
  - An application on Postgres rebuilds, and lets the export write the new access file: it writes the functions
    under the resource's name and drops the old ones, writes the grants from the row access rules, and drops the
    trigger that kept an owner's role in use. Rows of an owner's role that were held stay as they were: the role
    gives what it gives, and the owner holds what it holds by owning.

- **"Key" is "permission" everywhere, the database included.** New in 3.2.0-preview.5. What a role gives and a
  request requires was called a key in one place and a permission in the next; it is a permission now, in the
  types, their members, the refusals' arguments, the SQL functions, the columns and the docs. A key that is not a
  permission stays one: a primary key, a pack's key, a resx key, the schema key, a signing key. Nobody uses the
  packages yet, so the old names are gone with no alias.
  - From 3.2.0-preview.4, was, now:
    - `[RequiresKey(key)]`: `[RequiresPermission(permission)]`; `[KeyMarker]`, `[KeyMarkerArgument]` and `[assembly: KeyWithoutMarker]`:
      `[PermissionMarker]`, `[PermissionMarkerArgument]` and `[assembly: PermissionWithoutMarker]`.
    - `Permission.Key`: `Permission.Name`, and `Permission.MaxKeyLength`: `Permission.MaxNameLength`;
      `RolePack.Key` stays, a pack's key, and `RolePack.Keys` is `RolePack.Permissions`.
    - Tenancy: `TenancyKeys`: `TenancyPermissions`, and its list `TenancyKeys.Permissions`: `TenancyPermissions.All`;
      `ApplicationCatalogue.AccessManagingKeys` and `ContainAccessManagingKeys`: `AccessManagingPermissions` and
      `ContainAccessManagingPermissions`; `TenancyCatalogue.LiveKeys`: `LivePermissions`; `KeyReach`:
      `PermissionReach`; `ITenancyQuestions.KeysIHoldAt`, `KeysHeldAtRoot`, `KeysOn` and `HoldsKey`:
      `PermissionsIHoldAt`, `PermissionsHeldAtRoot`, `PermissionsOn` and `HoldsPermission`; `RoleWithKey`:
      `RoleWithPermission`; `RoleKeysChanged`: `RolePermissionsChanged`, stored as `tenancy.role-permissions-changed`;
      the roles' use case `SetKeysAsync`: `SetPermissionsAsync`; a role's, a draft's and a seat overview's `Keys`:
      `Permissions`; `SeatRight.Key`, `RoleRow.Keys` and `Role.KeysFromPack`: `Permission`, `Permissions` and
      `PermissionsFromPack`.
    - Membership: `OtherKeys`: `OtherPermissions`, and `otherKeys:` on `Roles.Custom` and `Roles.External`:
      `otherPermissions:`; `rules.KeysOf(role)`: `rules.PermissionsOf(role)`; `IRolesWithKey`:
      `IRolesWithPermission`; `MemberKeyReach` and `IEfMemberKeyReach`: `MemberPermissionReach` and
      `IEfMemberPermissionReach`; `MemberAccess.On(key, ...)`, `MemberReach.Key` and `SeenWith<TResourceId>(key)`:
      `permission` and `Permission`; a custom role's `Keys`, its draft's and its `SetKeys`: `Permissions` and
      `SetPermissions`.
    - HotChocolate: `IFieldKeys<TParent>`: `IFieldPermissions<TParent>`; `AddDDDToolkitKeyAuthorization()`:
      `AddDDDToolkitPermissionAuthorization()`.
    - The refusals' argument `Key`: `Permission`, and `Keys`: `Permissions`, so `tenancy.not-permitted` names
      `{Permission}`; the codes that said key say permission: `tenancy.unknown-stored-permissions`,
      `tenancy.role-permissions-changed`, `tenancy.permissions-not-normalized`,
      `membership.permission-not-for-members` and the like.
    - The diagnostics say permission where they said key, and `[RequiresPermission]` where they said
      `[RequiresKey]`; nothing else about them changed.
    - Tenancy's functions: `caller_rights`: `current_permissions`; `holds_key` and `holds_key_in_tenant`:
      `holds_permission` and `holds_permission_in_tenant`; `holds_tenant_wide`: `holds_at_tenant`;
      `units_where_i_hold` and `units_where_i_hold_in_tenant`: `units_where_i_hold_permission` and
      `units_where_i_hold_permission_in_tenant`; `roles_with_key` and `roles_with_key_in_tenant`:
      `roles_with_permission` and `roles_with_permission_in_tenant`; `key_is_live`, `key_is_contained`,
      `manages_access` and `pack_keys`: `permission_is_live`, `permission_is_contained`,
      `permission_manages_access` and `pack_permissions`; `role_keys_in_use`: `role_permissions_in_use`;
      `seats_holding_at`: `seats_holding_permission_at`; `tenant_roles`: `tenant_roles_with_permissions`;
      `rights_a_move_changes`: `permissions_a_unit_move_changes`. The columns they answer, `"Key"` and `"Keys"`, are
      `"Permission"` and `"Permissions"`. The export refuses a function whose arguments or answer changed under
      the same name, so each of these has a new one; the access file drops the old ones.
    - Tenancy's columns: `SeatRights."Key"`, with its index `IX_SeatRights_SeatId_Key`: `"Permission"` and
      `IX_SeatRights_SeatId_Permission`; `Roles."Keys"` and `Roles."KeysFromPack"`: `"Permissions"` and
      `"PermissionsFromPack"`. A custom role's column `"Keys"`: `"Permissions"`. Membership's SQL is written in
      form 7, so a database that holds form 6 is found by the start-up check until the new access file is applied.
  - The Tenancy sample follows: `ProjectKeys` and `InspectionKeys` are `ProjectPermissionNames` and
    `InspectionPermissionNames`, in `Contracts.Permissions`; the REST routes take `?permission=` and
    `/permissions` where they took `?key=` and `/keys`, and their bodies `permissions` where they had `keys`; the
    GraphQL fields `keys`, `keySets` and the mutations `roleKeysSet` and `projectRoleKeysSet` are `permissions`,
    `permissionSets`, `rolePermissionsSet` and `projectRolePermissionsSet`, and the type `KeyOfMine` is
    `PermissionOfMine`; `ProjectRoleKeysChanged` is `ProjectRolePermissionsChanged`. Each module whose tables
    changed has a migration, `PermissionsRenamed`.
  - **Upgrading.** Rebuild. Add one migration to the context that maps Tenancy's tables, and to each context with a
    custom role class: Entity Framework writes it as renames, `RenameColumn` for `"Key"`, `"Keys"` and
    `"KeysFromPack"` and `RenameIndex` for the seat rights' index, so no row is lost. Add to it, by hand, the stored
    name of the event that was renamed, for the rows the event log and the outbox hold already:
    `UPDATE ... SET "EventName" = 'tenancy.role-permissions-changed' WHERE "EventName" = 'tenancy.role-keys-changed'`
    on Tenancy's event log and outbox. On Postgres, let the export write the new access file after it. See
    [Upgrading from key to permission](docs/tenancy/design.md#upgrading-from-key-to-permission).

- **Tenancy: `CallerSeat<TSeatId>()` is `CurrentSeatId<TSeatId>()`, and a unit asked for by id is named alone.**
  New in 3.2.0-preview.5, with the restrictive rules above. Nobody uses the packages yet, so the old names are
  gone with no alias.
  - From 3.2.0-preview.4, was, now:
    - `TenancyRowAccess.CallerSeat<SeatId>()`, the calling seat's id: `CurrentSeatId<SeatId>()`. `CurrentSeat<Seat>()`
      is now the calling seat's row, over the application's seat class.
    - `TenancyDirectory.UnitsByIdAsync(ids, ct)` answered the application's units, whole, as `UnitInTree`: it answers
      `NamedUnit<TUnitId>`, a unit's `Id`, `Name`, `Path` and `Depth`, and nothing more, also to a seat a restrictive
      rule keeps out of the organization. `ListUnitsAsync` answers `UnitInTree` as before.
    - `TenancyUseCases.IStore` has `UnitsNamedAsync`, which a storage that keeps its own policies answers through
      `units_named()`, and any other with `null`.
    - `MembershipFunctions` takes a fifth name, `FellowMembers`; Membership's SQL is written in form 8.
    - A row access contribution's function that answers a resource access set is refused, naming the set, with
      "permission" where the message said "key".
  - The Tenancy sample follows: `OrganizationUnitsById` answers `NamedUnit` (`Id`, `Name`, `Path`, `Depth`), and so
    do the routes and fields that name a unit by id: `POST /tenancy/directory/units` answers `{ id, name, path, depth }`,
    the GraphQL lookup is `organizationUnitName(id)`, and a project's and an invitation's `unit` is an
    `OrganizationUnitName`. `OrganizationUnit`, with its kind and status, is what `organizationUnits` and the
    mutations of the tree answer, and its fields are no longer nullable. A mutation of the tree answers the unit its
    command answers (see The Tenancy sample's commands answer the aggregate, above).
  - **Upgrading.** Rebuild, and on Postgres let the export write the new access files: Tenancy's has
    `current_seat_row()`, `units_named()` and `identity_tenant_names()`, and each resource with members
    `<name>_fellow_members()`. No table changes; the next migration you add names Tenancy's new rows, `NamedUnit` and
    the tenant names the picker reads, in its snapshot.

- **`supabase.migrations-applied` says how to register a context the host does not register yet.** The generated
  `AddSupabaseMigrations()` lists every context marked `[SupabaseMigrations]` in the projects the host references.
  The check still refuses a listed context that the application's services do not register, because it cannot read
  the history of a context it cannot make. A host meets this when it references a module before it registers the
  module's context, as a tutorial does between two steps. The message now names both ways out. Register the context
  with `AddDbContext<TContext>()` or the registration of its module. Or register only the contexts the host uses, and
  for those the message writes out each call, `services.AddSupabaseMigrations<TenancyContext, TenancyContextDesignTimeFactory>();`,
  with the factory the generated list builds the context with. See
  [Checking at start-up](docs/supabase.md#checking-at-start-up).

### Removed

- **Tenancy and Membership leave this repository.** The supporting domains are developed in a separate, private
  repository from the next release on.
  - Their packages, `Temp.DDDToolkit.Supporting.Tenancy`, `Temp.DDDToolkit.Supporting.Membership` and their
    Abstractions, Analyzers, EntityFramework and Postgres packages, get no new versions on nuget.org. The versions up to
    3.2.0-preview.15 stay available.
  - The Tenancy sample, `Examples/Tenancy`, moved with them, and so did its tests.
  - The core's tests that compile against Tenancy or Membership moved with them. They run in the private repository's
    CI, against the code of this repository. `GeneratorTestHost` and `ReferenceSets` are partial classes for that.
  - `build/verify-docs-tutorials.sh` and `build/generate-api-reference.sh` moved with them. So did the part of
    `build/verify-package-consumption.sh` that builds an application with both domains.
  - The docs of Tenancy and Membership stay on the docs site. A link from the docs to a file of the sample is plain text
    now.
  - The Auth tests keep their own copies of `SupabaseImages` and `AuthSigningKeys`, which they took from the sample.
- **The `Temp.DDDToolkit.Mediator` package.** Removed in 0.1.0, so it has no `DylansTechStack.DDD.Mediator` id. Its `DispatchWithMediator()` published through
  Mediator's `IPublisher` and required every event to implement Mediator's `INotification`. The core package now has
  its own mediator, and `DispatchWithMediator()` is on `DDDEntityFrameworkOptions`. A host that keeps Mediator for its
  events writes a `DispatchInProcess` delegate
  ([The dispatch delegate](docs/event-delivery.md#the-dispatch-delegate)). Mediator's handlers of domain events become
  `DTS.DDD.Mediator.INotificationHandler<TEvent>`, registered by the generated `Add{Module}Handlers()`.

### Fixed

- **`GetHashCode()` no longer throws for a value object without compared properties.** It threw an
  `InvalidOperationException` for a `[ValueObject]` without properties, or with only `[DontCompare]` and `[Internal]`
  ones, and for a hand-written value object whose `GetEqualityComponents()` yields nothing. `Aggregate` had no seed,
  so it threw on an empty sequence. The generated hash and the hash of `ValueObject` now start from a `HashCode`.
- **Tenancy's seat lookup is compiled once.** The seat directory and the tenant listing skipped the tenant filter with
  a new collection of keys on every call. On Entity Framework 10.0.0 to 10.0.2 that compiled the seat lookup again on
  every authenticated request, and added a new entry to the query cache each time. They use `IgnoreTenantFilter()`
  now. See [Performance](docs/performance.md#skipping-a-named-query-filter).
- **The outbox processor saves the outcome of a finished delivery after cancellation.** The processor saved the mark
  with the batch's cancellation token. When the host stopped during a delivery, the save was cancelled, and the
  message was delivered again later. Now the save of the outcome may run for 5 seconds after cancellation was
  requested. See [Running the processor](docs/event-delivery.md#running-the-processor).

- **The Supabase export writes no access file for a context without a migration.** A context marked
  `[SupabaseMigrations]` whose first migration was not added yet got `{version}_access.{module}.ddd.sql` all the same,
  whenever its rules, a contribution or its outbox had something to write. Tenancy's contribution has something for
  every table kept to a tenant, so a module with such a table got one. The file turned on row level security and made
  policies on tables no migration had made, so `supabase db reset` and `supabase migration up` failed on it. The
  module's first migration, added later, also sorted after the file. The export now writes nothing for such a
  context, and `Check` asks for nothing. The build after the first migration writes the module's access file, numbered
  after that migration. The export has written these files since row access rules came to it in 3.0.0. See
  [Row access rules in the build](docs/supabase.md#row-access-rules-in-the-build).

- **The Supabase export writes no access file from a model its migrations do not make yet.** The access file is
  written from the context's model, and the migrations make the tables. A property added before its migration got a
  grant in the next build. After an upgrade to 3.2.0-preview.9, which added `PermissionsFromStarterRole` to
  `CustomRoleAggregate`, a module's access file granted `UPDATE` on that column of its role table. The migration that
  adds the column came later, so its file sorted after the access file, and `supabase migration up` failed on the
  grant. The export now asks Entity Framework whether the model has changes that the migrations' model snapshot
  lacks. While a context has such changes, the export writes no access file for any module it exports. It reports
  each file it would have written as `Deferred`, in `SupabaseMigrationStatus`, and names the contexts in
  `SupabaseMigrationReport.ContextsWithPendingModelChanges`. The build warns with DDD00108, and `Check` does not
  fail. The build after `dotnet ef migrations add` writes the access files, numbered after the new migration. A
  context whose migrations have no model snapshot is exported as before. An access file that an earlier build wrote
  before its migration stays in the directory. Delete it where it was never applied, since the export wrote another
  one after the migration. See [DDD00108](docs/diagnostics.md#ddd00108).

- **Tenancy's messages about system work name a call that compiles.** System work asked about outside any tenant,
  or a tenant provisioned from inside one, told you to begin `TenancyWork.BeginSystemIn(tenant)` or
  `TenancyWork.BeginSystem()`, which do not compile: C# infers no id that is not an argument. They now name
  `access.BeginSystemIn(tenant)` and `access.BeginSystem()`, on the `TenancyAccessManager` your code takes.

- **Membership no longer has Entity Framework warn of a limit without an order.** Finding the role made from a
  starter role, as opening a resource with an owner does, read at most two rows in no order, which Entity
  Framework logs as a warning the first time a process compiles the query: the Tenancy sample's seeding did,
  whenever its host was the first to open a project. The rows are read in the order of their ids.

- **Membership no longer has Entity Framework warn of a query that loads two collections.** The member manager loads
  a resource with its members and each member's roles. Those are two collections, and Entity Framework logs
  `MultipleCollectionIncludeWarning` the first time a process compiles a query that loads them without saying how.
  Giving or taking a crew role in the Tenancy sample did, whenever its host was the first to compile that query.
  The member store now asks for one query, as Tenancy's seat store does.

- **The packages ship their XML documentation.** No package carried the XML documentation file beside its
  assembly in `lib/`, so Visual Studio and other editors showed none of the toolkit's `///` comments, however
  well the source is documented. Every package now does, and the consumption check fails a package that does
  not. A parent the generator writes for `[AggregateRootBase]` or `[EntityBase]` now documents every parameter
  of the method its derived class calls, so a package of your own that generates its documentation gets no
  CS1573 from it.

- **The Supabase export given for a whole build.** `SupabaseMigrationsExport` given on the command line, in a
  `Directory.Build.props` or by CI reached every project that references `DDDToolkit.EntityFramework.Supabase`,
  or a project that does, because the package's build step and generator arrive through `buildTransitive`.
  Each module wrote the export's list into itself, reported DDD00054 for what only the host lists, and then the
  step started the module's library, which failed with `MissingMethodException` and MSB3073. The step and the
  generator now run only in an application that is not a test project: an `OutputType` of `Exe` or `WinExe`,
  and neither `IsTestProject` nor `IsTestingPlatformApplication` set to `true`. A value given for the whole
  build reaches the host, and every library and test project ignores it, without a warning. Another
  application in the same build that references the modules still exports, so a solution with more than
  one keeps the property in the host's project file.
- **`DDDToolkit.HotChocolate.Fusion.InMemory`: two lookups of one module in one answer, each for several
  keys.** A query that named, say, the seats and the roles of a list of crews answered "Unexpected Execution
  Error" for every field their owner was to fill. HotChocolate's in-memory client (16.6.6 and 16.6.7) writes
  the variables of every request of a batch into one buffer, and reads those of a request with several sets
  of variables from the start of it, so the second such request read the first one's as well. The gateway now
  sends the requests of such a batch one after the other. The remarks of `CompositionTimeout` now say what
  it does not bound: a source schema that never finishes building holds the start in HotChocolate's own
  warm-up, before the gateway's check runs.
- **Row level security: a condition in parentheses that are not its own.** A policy wants its condition in
  parentheses of its own, and a script kept a pair a condition already started and ended with. That pair can be
  a subquery's: a rule that is one scalar question and nothing else, `=> Questions.OnDuty()`, is
  `(SELECT f())`, and was written `USING (SELECT f())` and `WITH CHECK (SELECT f())`, which Postgres refuses as
  a syntax error, so the whole access file failed. Such a condition now gets a pair of its own,
  `USING ((SELECT f()))`, and one whose own pair holds more than the subquery, `((SELECT f()) = 1)`, keeps
  it. A quote of the other kind inside a literal or a quoted name, such as `'5"'`, no longer throws the
  count of parentheses off, and neither does a parenthesis in a comment: the pair is counted outside
  literals, quoted names and comments, a literal with escapes, `E'it\'s'`, and one between dollar quotes,
  `$$it's$$`, included; a comment inside a comment is not told apart. A condition with a `--` comment, which
  runs to the end of its line, was written with the closing parenthesis inside the comment, and the access
  file failed: such a condition now gets its closing parenthesis on a line of its own. Every other condition
  is written as it was.
- **Row level security: a caller that changes while a connection is open.** The interceptor set the caller
  only when a context opened a connection, so a caller begun while it was open, on a connection opened with
  `OpenConnection()` or inside a transaction, was ignored, and the work ran as the caller before it. Before
  every command, and before a transaction begins, it now compares the caller and the settings with what it
  set: outside a transaction a change is set first, in one extra round trip; inside one it is logged as a
  warning, once per connection, and the transaction goes on as before, or, with `RequireExplicitCurrentUser`,
  refused with an `InvalidOperationException` naming both callers. See
  [A caller that changes on an open connection](docs/row-level-security.md#a-caller-that-changes-on-an-open-connection).
- **Row level security: settings left on a server connection.** Supabase's `auth.uid()`, `auth.role()`,
  `auth.email()` and `auth.jwt()` read `request.jwt.claim.sub`, `request.jwt.claim.role`,
  `request.jwt.claim.email` and `request.jwt.claim` before the claims, so a value something else left on the
  server connection decided who a query ran as, or whose e-mail a policy saw. The interceptor's statement
  now empties the four.
- **Row level security: a connection the caller could not be set on.** When the statement that sets the
  caller failed, a role the login role may not switch to for one, Entity Framework kept the connection open
  without counting it as opened, and the context's next query ran on it as the login role. The interceptor
  now closes the connection when the statement fails, so the next query opens it and sets the caller again.
- **Row level security: a caller undone by a rollback.** A connection opened inside a `TransactionScope`
  sets the caller inside that transaction, and a rollback undid the setting while the connection stayed
  open; its next command ran as the login role. The caller is now set again before that command.
- **Row level security: a hierarchy mapped to one table.** A rule about a type derived in a hierarchy that
  Entity Framework maps to one table was written as a policy on the whole table, so it let a caller read or
  write the rows of every type there; a rule about priority orders reached every order. Its condition now
  also asks the table's discriminator, so it holds for the rows of that type and the types derived from it
  only. The types of such a hierarchy also share the policies of their entities' tables, which a script
  wrote once for each type before, and Postgres refused the second.
- **Row level security: an aggregate's entities follow its write rules.** In 3.0.0 the table of each of an
  aggregate's entities got one `FOR ALL` policy that only asked whether the row it belongs to was visible,
  so a caller who could read an aggregate could also add, change and remove its entities, with SQL of its
  own or through the Data API; Entity Framework's version bump of the root hid most of it. Each such table
  now gets one policy per command and role that a rule of the root grants, and each asks the root's rules
  about the root row: reading follows the row the entity belongs to, as before; inserting needs a `Change`
  rule, or a `Create` rule and a root row the running transaction wrote; updating needs `Change`; deleting
  needs `Change` or `Remove`. An entity of an entity goes up through its parent to the root. A command no
  rule grants gets no policy, and Postgres refuses it. This fix leaves the root's own policies as they
  were; they changed separately, see Changed.
  Right after its drop, every script and every access file now makes what these policies ask, where the
  database does not have it as it should: the `ddd` schema, `ddd.written_in_this_transaction(xid)`, and
  the right to use both for every role a policy names. It leaves what is already right alone, so a script
  run by the application's own role still works after somebody else ran `PostgresRowAccess.SetupScript()`,
  which makes the function as well. See
  [The aggregate's entities](docs/row-level-security.md#policies-on-entity-tables).
  - The entity tables' policies have new names, one per command and role, `"<table> (<command>) for <role>"`,
    for example `"OrderLine (insert) for anon"`, instead of `"OrderLine goes with its Orders"`. The next
    script or access file drops the old one, found by its comment; SQL or a test of your own that names it
    needs the new names.
  - Each entity policy is for the roles of the rules that grant its command. A rule without `To` now gives
    `anon` and `authenticated` their entity policies even next to a rule for a role of your own, which in
    3.0.0 left them none. Reading an entity needs a `Read` rule for the role: a role that reads the root
    only through a policy you wrote by hand no longer reads its entities, until it gets a `Read` rule or a
    `SELECT` policy of your own on the entity's table as well.
  - A host that relied on "may read the root, may write its entities" says so with a rule now: `Change`
    for the callers who write the entities of existing roots, or `Create` for those who only add them to
    a root they create, in the same save. A later save in the same transaction bumps the root's version,
    which is an update and needs `Change`.
  - The `Create` case counts a root row as written when the running transaction inserted it, or updated it
    in any way: through an `UPDATE` policy you wrote by hand, a trigger, a `SECURITY DEFINER` function or a
    foreign key's `ON UPDATE` or `ON DELETE` action. The rules' own policies are not such a way, because
    updating the root needs `Change`.
  - Nothing changes in a database until the new policies are applied. A Supabase host's next build writes a
    new access file: commit it (`Check` fails in CI until it is there) and apply it with `supabase db push`.
    A host on a Postgres of its own renders `PostgresRowAccess.Script(context, rules, ...)` again and adds
    it as a new migration, although its rules did not change: its drop takes the old policy off, and its
    prelude makes the function. Where `SetupScript()` ran as another role than the migrations run as, run
    this version's `SetupScript()` again first, as that role, which owns `ddd` and so may add the function
    to it.

- **The pgmq sample's services no longer fail to start when two of them migrate at once.** The three services of
  `Microservices.Pgmq` share one database and migrate it as they start. The first migrations of Ordering, in the
  storefront, and of Shipping, in the fulfilment service, both make the schema `ddd`, each in a transaction, and
  Entity Framework's lock, the module's own history table, keeps neither from running beside the other. Now and
  then the second asked for `ddd` while the first had made it and not committed, made it too and failed on
  `pg_namespace`'s unique index (23505): that service stopped, the gateway did not start, and all seven scenarios
  of `MicroservicesOverPgmq` failed. The services now migrate one at a time, with the toolkit's lock of the whole
  database that `UseDDDToolkit` brings on Postgres (see Added); a service on another database does not wait for it.

## [3.1.0] - 2026-10-01

The module names its generated code. This renames generated methods in a project that declares
`[assembly: Module]` and sets no `DDD_Module`, or sets another name;
[The names of generated registrations](docs/migrating-to-3.md#the-names-of-generated-registrations)
has the cases and what to do in each. A project without the attribute is not affected.

### Changed

- **The module names its generated code, and `DDD_Module` is the default beneath it.**
  `Add{Module}Converters`, `Add{Module}IntegrationEvents` and `Add{Module}GraphQlRuntimeBindings` now
  take their name from `[assembly: Module]` first, then from `DDD_Module`, then from the assembly name,
  the order `{Module}EventNames` already had. A `Directory.Build.props` can set `DDD_Module` for a
  whole folder, and an assembly that declares a module still gets the module's name. This renames
  generated methods in a project that declares a module and either sets no `DDD_Module` or sets
  another name; a project without the attribute is not affected.
  [The names of generated registrations](docs/migrating-to-3.md#the-names-of-generated-registrations)
  has the three cases and what to do in each.
- Two assemblies of one module, such as a module and its contracts project, give their registrations
  the same name. `Add{Module}Converters` and `Add{Module}GraphQlRuntimeBindings` therefore call the
  ones of the module's other assemblies they reference, so a context or a schema makes one call for
  the module. Another module that references only the contracts calls the contracts' method, under
  that same name. See [Two assemblies, one module](docs/modules.md#two-assemblies-one-module).
- The example modules no longer set `DDD_Module`. Ordering's context and schema make one generated
  call where they made two, and the modules that store an `OrderId` call `AddOrderingConverters`.

## [3.0.1] - 2026-10-01

`DDD_Module` now reaches the generators wherever they run. Nothing to change in a project that
references `DDDToolkit`; a project that references only `DDDToolkit.Abstractions` and
`DDDToolkit.Analyzers` gets the names it asked for after the update.

### Fixed

- `DDD_Module` was ignored in a project that had the generators without the `DDDToolkit` package. The
  property was declared to the compiler by a props file in `DDDToolkit`, while the generators that
  read it ship in `DDDToolkit.Analyzers`. A contracts project referencing `DDDToolkit.Abstractions`
  and `DDDToolkit.Analyzers` therefore ran the generators without the property, and
  `{Module}EventNames` was named after the assembly without a word. The same held for a project that
  got the generators through another project, because the file was only in `build/`, which does not
  travel past the project that references the package. `DDDToolkit.Analyzers` now carries the props
  file itself, in `build/` and in `buildTransitive/`, and `DDDToolkit` no longer has one.
  See [DDD_Module, and the package that brings it](docs/modules.md#the-module-name-in-generated-code).

### Added

- [DDD00014](docs/diagnostics.md#ddd00014), a warning for a project the generators run in while the
  props file was not imported, for example because the reference excludes the package's build assets.
  `DDD_Module` is ignored there, and the build now says so. A project that imports the file and sets
  no `DDD_Module` is not reported, and neither is an assembly that declares `[assembly: Module]`.
- `build/verify-package-consumption.sh` builds three more consumers against the packed packages: one
  with only `DDDToolkit.Abstractions` and `DDDToolkit.Analyzers`, one with only `DDDToolkit`, and one
  that gets the toolkit through a project reference. Each has to name its generated class after
  `DDD_Module`. It also checks that DDD00014 appears without the props file and stays away with it.

### Changed

- The MSBuild properties the generators read are declared in the props file of `DDDToolkit.Analyzers`,
  the package the generators ship in. Referencing `DDDToolkit.Abstractions` and
  `DDDToolkit.Analyzers` without `DDDToolkit` is a supported setup.

## [3.0.0] - 2026-09-27

A breaking release. Upgrading from 2.0.22 needs code changes in every project that raises a domain
event, and a retarget to .NET 10. [Migrating to 3.0](docs/migrating-to-3.md) walks through each break
with the before and the after.

The theme is removing silence. In 2.x a misapplied attribute generated nothing and said nothing, a
generic type produced a second unrelated type, colliding hint names threw inside the generator and
left you with no code and no error, and the generators did not load at all under current SDKs. Every
one of those now either works or reports a diagnostic that names the type and the fix.

The packages are published as `Temp.DDDToolkit.*` for now; see
[The package ids](docs/migrating-to-3.md#the-package-ids).

The release was written in two stages. What each section lists under *Later in this release* came
after the first 3.0 builds. Where it changes what such a build did, to a database or to the names on
messages, [From an earlier 3.0 build](docs/migrating-to-3.md#from-an-earlier-30-build) says what to do.

### Added

**Identifiers**

- `[EntityId<T>]` on a `readonly partial record struct` generates a complete, allocation-free
  identifier: `Value`, a constructor, `Empty`/`IsEmpty`, `CreateUnique`/`CreateSequential` for
  `Guid`, `ToString()` with the optional prefix, `Parse`/`TryParse` accepting the value with or
  without the prefix, `IParsable<T>`, `IComparable<T>`, explicit conversions in both directions, and
  a nested `System.Text.Json` converter. This is now the recommended shape for an id.
- An id can be generated from the entity that owns it. `[AggregateRoot<Guid>("ORD")]` on `Order` also
  produces `OrderId`; `[Entity<T>]` does the same for a child. Naming an existing id type keeps
  working exactly as before.
- `IEntityId<TValue>`, `IEntity<TId>` and `IAggregateRoot` marker interfaces in
  `DDDToolkit.Abstractions`.

**Entities and aggregates**

- Get-only `partial` collection properties on `[Entity<T>]` and `[AggregateRoot<T>]` classes.
  `IReadOnlyList<T>`, `IReadOnlyCollection<T>` and `IEnumerable<T>` are backed by a `List<T>`,
  `IReadOnlySet<T>` by a `HashSet<T>`. The generator writes the `_camelCase` backing field, the
  read-only view, and Entity Framework's `[BackingField]` when Entity Framework is referenced.
- `AggregateRoot<TId>.Version`, a `long` optimistic concurrency token, and
  `ConcurrencyConflictException` naming the aggregate type and id.

**Domain events**

- `IDomainEvent` now carries `EventId` and `OccurredAt`, and the `DomainEvent` record base supplies
  both. `EventId` is a version 7 `Guid`, so events sort in the order they happened.
- `[DomainEventName]` gives an event a stable wire name, and `DomainEventName.Of` resolves it from a
  type, a generic argument or an instance.
- `DomainEventClock.Use(timeProvider)` replaces the clock those defaults read, for the current
  asynchronous flow only, so a test can make the timestamp of an event raised inside an aggregate
  deterministic. It also accepts an id factory when the whole `EventId` has to be predictable.

**Entity Framework**

- `AddDDDToolkitConventions()`: maps `Version` as a concurrency token, maps generated read-only
  collections of primitives and identifiers as primitive collections, and ignores `[Internal]`
  members.
- `AddDDDToolkitEntityFramework(options => ...)` and `UseDDDToolkit(serviceProvider)`, replacing the
  2.x pair of registration calls.
- A transactional outbox: `OutboxMessage`, `modelBuilder.AddDomainEventOutbox(Database)`,
  `DomainEventTypeRegistry`, `OutboxProcessor<TContext>` and `OutboxBackgroundService<TContext>`.
  Events are written in the same transaction as the aggregate and delivered at least once
  afterwards.
- `AggregateVersionInterceptor`, which bumps `Version` once per root per save (including saves that
  only changed something the root owns) and translates concurrency failures into
  `ConcurrencyConflictException`.
- `options.MaxDispatchRounds`, which caps the in-process dispatch loop and throws naming the events
  still pending, and `options.TimeProvider` for outbox timestamps.
- `DomainEventTimestamps`, which decides what the outbox and inbox timestamp columns become.
  `AddDomainEventOutbox` and `AddDomainEventInbox` take the context's `Database` and default to the
  provider's own instant type: `datetimeoffset` on SQL Server, `timestamp with time zone` on
  PostgreSQL, and a UTC `DateTime` on SQLite, which cannot order by a `DateTimeOffset`. Pass
  `DomainEventTimestamps.UtcDateTime` for the UTC `DateTime` column on every provider.
  <br>**If you have a database from an earlier 3.0 build on SQL Server, read
  [Outbox and inbox timestamps](docs/migrating-to-3.md#outbox-and-inbox-timestamps) before upgrading.** The column moves from
  `datetime2` to `datetimeoffset`, which needs a migration; without one, reading the outbox throws.
  The stored instant does not change, and PostgreSQL and SQLite are unaffected.

**Read-only collections**

- The generated view is held in a field rather than rebuilt on every read. `AsReadOnly()` allocates a
  new wrapper per call, so reading `order.Lines` cost 24 bytes every time; sixteen reads went from
  68 ns and 384 bytes to 10 ns and none. Safe because the backing field is `readonly`, so the
  collection the view wraps cannot be replaced, and the view is a window rather than a copy.
- Behaviour change worth knowing: `ReferenceEquals(order.Lines, order.Lines)` is now `true` where it
  used to be `false`. Code that leans on reference equality of a view is rare and was already wrong,
  but the difference is real.

**Invariants**

- Two stages rather than one. `GetInvariantViolations()` asks what is broken and never throws;
  `EnsureInvariants()` throws `InvariantViolationException`, and is the shape the save insists on,
  because at the save "not yet consistent" is no longer an answer. Both are on `IHasInvariants`, both
  are generated from the same routine so they can never disagree about what counts as broken, and both
  run the rules and then the seam.
- Both of them answer for the whole aggregate. Asking an aggregate root runs its own rules and its
  seam, and then asks every child entity it holds, each of which answers for its own children the same
  way. That is the consistency boundary written down: a handler acts on an aggregate in memory, asks
  one question, and is told about a broken line without knowing the line has rules. No `DbContext` is
  involved, because none is needed. Only child entity collections are walked and never a single
  reference to another entity: a child pointing back at its parent would recurse, and the visited set
  that would stop it costs an allocation on the consistent path, which is the path that runs every
  time.
- `EnsureOwnInvariants()` and `GetOwnInvariantViolations()`, the same two stages asked about one
  object alone. For a caller that is already walking the graph and would otherwise hear about a child
  twice, once from the child and once from its root. `InvariantInterceptor` is that caller. An entity
  written by hand rather than generated should state its rules in these two, because the walking pair
  on `Entity<TId>` delegates to them.
- A generated `partial void CheckInvariants()` seam on every `[Entity<T>]` and `[AggregateRoot<T>]`.
  The seam is a `partial void` so the compiler erases it, and every call to it, when a type states no
  invariants. What it throws is caught by the check stage and reported as violations carrying
  `InvariantViolation.SeamCode`, so one call reports both kinds of rule.
- `IInvariant<TEntity>`, one rule as a type of its own: a `Code` to branch on and a `Check` returning
  `null` when the rule holds. Write these as nested types of the entity they are about, one per file
  under an `Invariants` folder. Nesting is what lets a rule read the entity's private state, and what
  lets the generator find rules without scanning the compilation. The generator builds one instance
  of each per entity type and reuses it, so a rule must be stateless.
- `InvariantViolation`, a `Code`, a `Message`, and the `EntityType` and `EntityId` of whatever
  reported it, so a violation found while walking an aggregate says which child is the problem rather
  than only that something is. `ToString()` reads
  `OrderLine LINE_0199 LINE_HAS_NO_SKU: A line must name the thing it is ordering.` Not a
  `ValidationError` and not a `Result<T>`: you are handed the failures and you put them in whatever
  result type your application already uses.
- `InvariantViolationException`, carrying `AggregateType`, `AggregateId` and `Violations`, and the
  `protected InvariantViolation(...)` helpers on `Entity<TId>` that build one already naming the
  aggregate. There is an overload for several broken rules found in one check. With named rules in
  play, `EnsureInvariants()` throws once with every broken rule's message and keeps whatever the seam
  threw as the inner exception. The exception names the boundary that was asked, so a child's message
  is prefixed with that child's own type and id and the root's own are not.
- `IHasInvariants`, with all four members, so the persistence layer can ask a tracked object to prove
  it is consistent without knowing its id type.
- `InvariantInterceptor`, registered by `UseDDDToolkit`. It runs `EnsureOwnInvariants()` on every
  entity a `SaveChanges` adds or modifies, **child entities included**, and on the aggregate root of
  each changed child. It runs after event dispatch so it sees what handlers changed, and before
  versioning so a rejected save leaves no version bumped. It skips deletions and aggregates the save
  does not touch. Who gets asked is read from the change tracker and never from a navigation property,
  so the pass cannot trigger a lazy load and cannot fail on a graph whose children were never loaded,
  and asking each of them about itself alone is what keeps a changed child from being counted twice.
  A root rule that spans its children is therefore still the root's own work. The domain walk asks
  more than this does, so an aggregate that answers clean is never contradicted by the save.
- `InvariantInterceptor.CheckInvariants(context)` runs the save-time pass on demand, and
  `InvariantInterceptor.GetInvariantViolations(context)` runs the asking stage over a whole unit of
  work, returning every violation in order, roots before the children they own, and writing nothing.
- Four diagnostics for the one failure this feature can have, which is a rule that is written,
  tested, and never run: DDD00024 to DDD00027. See [Invariants](docs/invariants.md).

**Validation**

- A failure model that is not only exceptions: `ValidationError` with `Message`, `PropertyName`,
  `Code` and `AttemptedValue`, and `ValidationErrorBuilder` for the
  `protected override void Validate(ValidationErrorBuilder)` overload.
- `TryToValid`, `TryValidate` and `ValidationErrors`, so a value object can report every failure
  without throwing. They are extension methods on the generated `IValidatable<TValid>` interface, so
  nothing new lands on your types and nothing new reaches an Entity Framework model or a GraphQL
  schema.
- `Prefixed()` and `ToErrorDictionary()` for collecting failures across a request and answering with
  `Results.ValidationProblem`, and `ToValidationErrors()` in `DDDToolkit.FluentValidation`.
- `InvalidValueObjectException` now carries `Errors` and `ObjectType`, so the throwing path says why.

**Modules**

- `[assembly: Module("Name")]` declares an assembly to be a module, and `[ModuleContract]` publishes
  a type from it. A type marked `[IntegrationEvent]`, and anything nested inside a published type,
  is published too.
- `ModuleBoundaryAnalyzer`, reporting DDD00022 where one module names another module's unpublished
  type and DDD00023 where it holds another module's entity as stored state. Both are warnings, both
  are silent unless both assemblies declare a module, and both come from a real analyzer, so
  `#pragma warning disable`, `[SuppressMessage]`, `NoWarn` and `WarningsAsErrors` all work on them.

**Integration events**

- `IIntegrationEventSink` and the `IntegrationEventMessage` envelope, which lives in the core package
  and carries `MessageId`, `Name`, `Version`, `Payload`, `ContentType`, `OccurredAt`,
  `AggregateType`, `AggregateId` and `Body`. `outbox.SendTo<TSink>()` and `outbox.SendTo(sink)`
  attach one; every sink is attempted, and a failure fails the message without stopping the sinks
  behind it.
- `outbox.PublishAs<TEvent, TContract>(...)` maps a domain event to the contract that leaves the
  process, and `outbox.DoNotPublish<TEvent>()` keeps one in. Returning `null` from the mapping drops
  that occurrence. With nothing mapped the domain event is published as it stands, reusing the JSON
  already in the row.
- `ModuleIntegrationEventSink` and `outbox.SendToModules()`, for the common case of another module in
  the same process. The producing module does not name its consumers: each consuming module registers
  itself with `services.AddModuleIntegrationEvents<TContext>(module => module.Handle<TContract, THandler>())`,
  and its handlers run under its own inbox. Handlers implement `IIntegrationEventHandler<TContract>`,
  are typed on the contract rather than on the domain event, and each gets its own inbox row, so a
  retry re-runs only the handlers that failed. They are called through delegates captured at
  registration, without reflection. `[IntegrationEventConsumer("name")]` pins the inbox key.
- An inbox: `InboxMessage`, `modelBuilder.AddDomainEventInbox()` and
  `DomainEventInbox<TContext>.ExecuteOnceAsync`, which writes the handler's changes and the row that
  says "applied" in one `SaveChanges` inside one transaction. The key is the message and the
  consumer, so adding a consumer later does not replay its backlog through the others.
- Versioning and upcasting. `[IntegrationEvent(name, Version = n)]` pins the published name and the
  schema version, the outbox stores the version in the row, and
  `contracts.UpcastFrom<TOld, TNew>(...)` converts an older payload on both read paths. Registration
  refuses a `[DomainEventName]` and an `[IntegrationEvent]` name that disagree.
- `outbox.DeliverInTransaction`, which wraps one message's delivery and its "processed" mark in a
  single transaction, and `outbox.AlsoDispatchInProcess`, which runs the in-process delegate before
  the sinks.

**New packages**

- `DDDToolkit.Mediator`, which adds `options.DispatchWithMediator()` over
  [martinothamar/Mediator](https://github.com/martinothamar/Mediator). An event that does not
  implement `INotification` makes the dispatch throw naming the event type rather than being
  silently skipped.
- `DDDToolkit.Testing`, an aggregate testing kit. `AggregateScenario.Given(...).When(...)` returns
  only the events that call raised, and `Raised`, `RaisedNo`, `RaisedNothing`, `RaisedExactly`,
  `RaisedExactlyThese`, `SingleEvent` and `EventsOf` assert on them. `WhenThrows` also asserts that
  nothing was raised on the way out. Payload comparison ignores `EventId` and `OccurredAt`, because
  record equality never matches two events that mean the same thing. It references `DDDToolkit` and
  nothing else, so it brings no test framework and no assertion library.
- `DDDToolkit.Messaging.Postgres`, a [pgmq](https://github.com/pgmq/pgmq) sink. `pgmq.send` is
  an ordinary insert, so `PgmqSink<TContext>` enqueues inside the transaction that writes the
  aggregate. `PgmqQueue` exposes send, read, archive and delete directly, queues are created on
  first use unless you turn that off, and a missing extension reports `PgmqNotInstalledException`
  naming the database instead of failing somewhere inside the driver.

**GraphQL**

- `GraphQlSubscriptionSink` and `AddIntegrationEventSubscriptions(map => ...)`, an integration event
  sink that publishes a contract to HotChocolate's `ITopicEventSender`. Nothing is pushed until the
  map names the message's name and version. It publishes the contract rather than the domain event,
  because a subscription payload is a schema type that the schema's own authorisation applies to, and
  it does no upcasting, because the payload was produced seconds ago by this process.

**Everything else**

- `ValueObjectRules.MustBeValid()` in `DDDToolkit.FluentValidation`, for folding a value object's own
  rules into a validator you write yourself.
- Fifteen new diagnostics: DDD00003 to DDD00009, DDD00020, DDD00021 and DDD00025 to DDD00027 from the
  generators, and DDD00022 to DDD00024 from the two new analyzers. They join DDD00001, DDD00002,
  DDD00010, DDD00011 and DDD00013 from 2.x. DDD00004 and DDD00021 to DDD00026 are warnings; the rest
  are errors.
- `Benchmarks/DDDToolkit.Benchmarks`, a BenchmarkDotNet suite measuring the struct identifier against
  the record one: construction, iteration, dictionary and set lookup, equality, hashing, text, and an
  Entity Framework round trip. Writing it found the two performance defects listed under *Fixed*.
  [Performance](docs/performance.md) is the write-up, including the two places where the measurement
  disagrees with the advice.
- `Tests/DDDToolkit.EntityFramework.Providers.Tests`, which runs the mapping, concurrency, outbox and
  inbox suites against real PostgreSQL 17 and SQL Server 2022 in
  [Testcontainers](https://dotnet.testcontainers.org). Without Docker every test in it skips with a
  message naming the reason. It pins down three things SQLite never could: the `ddd` schema is real,
  a struct id and a record id produce the same column, and the outbox's UTC `DateTime` timestamps
  land in `datetime2` on SQL Server where a `DateTimeOffset` would have been `datetimeoffset`.
- Documentation: a page per feature under [docs/](docs/), this changelog, and a
  [migration guide](docs/migrating-to-3.md).
- Central package management, an `.slnx` solution, and a CI job that packs every package on every
  pull request.

**Later in this release**

- `DDDToolkit.EntityFramework.Postgres`: row level security for an application's own queries, on any
  Postgres. An application that connects as the tables' owner is not subject to their policies, so they
  used to guard everything but the application. `options.UsePostgresRowLevelSecurity(provider)` on a
  context now sets the caller's role and token claims on every connection it opens, as PostgREST does for
  each request, so every policy applies to the application's queries too: a signed-in user runs as
  `authenticated`, a request without a token as `anon`, and background work as the login role or
  `SystemRole`. It refuses `No Reset On Close`, `Multiplexing` and Supabase's transaction pooler, which
  would hand one caller's settings to another. Registered with `services.AddPostgresRowLevelSecurity()`;
  on Supabase, `AddSupabaseRowLevelSecurity()` and `UseSupabaseRowLevelSecurity(provider)` do the same
  with Supabase's roles. `PostgresRowAccess.SetupScript()` makes the roles and the `ddd.caller_id()`,
  `ddd.caller_role()` and `ddd.caller_claims()` functions on a Postgres that is not Supabase's. See
  [Row level security](docs/row-level-security.md).
- Who the application is acting for, in the toolkit itself: `Caller` (a user, somebody who has not signed
  in, or the system), an `ICallerAccessor` that says which one it is now, and `Callers.Begin(caller)`,
  which makes one current for a flow of work, so a queued job can keep the user it was queued for.
  `Callers.FromClaims(claims)` makes a user of a validated token's claims.
- Row access rules written in C#. `[RowAccess<TAggregate>(RowOperations.Read | ...)]` on a
  `static partial class` whose `static bool Allows(TAggregate, Caller)` is one expression: the generator
  translates it into SQL when it compiles, with C#'s equality and nulls, columns from the Entity
  Framework model and enum constants as the column stores them, and reports what it cannot translate
  ([DDD00038](docs/diagnostics.md#ddd00038) to [DDD00041](docs/diagnostics.md#ddd00041)). `Sql.Call<T>`
  and `Sql.Raw<T>` put SQL of your own in a rule, which then holds in the database only.
  `PostgresRowAccess.Script(context, rules)` writes the policies, the tables of an aggregate's entities
  following their root. The rule stays a method, so a handler asks the same rule in C#. See
  [Row access rules written in C#](docs/row-level-security.md#row-access-rules-written-in-c).
- Access functions, for rules about an aggregate's entities: `[AccessFunction<Project>("projects.is_member")]`
  on a class shaped like a rule, whose `Allows` may ask `project.Members.Any(member => ...)`. It becomes
  one `SECURITY DEFINER` function with an empty search path, which reads the entities without their
  policies, so a rule that calls it, `ProjectMembership.Allows(project, caller)`, does not make Postgres
  recurse; a rule that reads the entities itself is [DDD00041](docs/diagnostics.md#ddd00041). Only the
  context that maps the aggregate writes the function, before its policies, and replaces it in place
  later so other modules' policies that call it keep working. The generator adds `Name` and
  `Allows(key)`, so a rule holding only an id asks it typed, `ProjectMembership.Allows(task.ProjectId)`;
  `[AccessFunctionContract<ProjectId>("projects.is_member")]` in a module's contracts publishes the same
  to other modules, and the Supabase build refuses a rule that asks a function no module defines. See
  [Access functions](docs/row-level-security.md#access-functions).
- The Supabase build writes the row access rules of every module a host references into
  `supabase/migrations`, a file per module, `{version}_access.{module}.ddd.sql`, asking `auth.uid()`. The
  file says what the rules are now: it drops the policies the previous one made and makes them again, so
  a rule taken out disappears and a hand-written policy is left alone. A new one is written when a rule
  changes or a migration of the module comes after it, and `Check` fails in CI until it is there. Every
  migration of a module with rules starts by taking its generated policies off, so a policy never stands
  in the way of dropping a column. See [Row access rules in the build](docs/supabase.md#row-access-rules-in-the-build).
- `DDDToolkit.Auth.Supabase`: Supabase Auth's access tokens validated without a web framework, against
  the keys the project publishes (fetched from its discovery document, and again when a token names a new
  one) or a JWT secret for the CLI's local stack. `SupabaseTokenValidator` turns a token into the caller,
  with its claims exactly as signed; `services.AddSupabaseAuth(projectUrl)` registers it. It needs no
  Entity Framework.
- `DDDToolkit.Auth.Supabase.AspNetCore`: `AddSupabaseJwtBearer(projectUrl)`, a JWT bearer scheme for
  Supabase Auth, so `[Authorize]` and `HttpContext.User` work as usual, and each request's user becomes the
  caller. `UseSupabaseJwtSecret` for the local stack.
- `DDDToolkit.Auth.Supabase.AzureFunctions`: `builder.UseSupabaseAuth()`, a worker middleware for the
  isolated worker, which has no ASP.NET Core pipeline. It validates the token of each HTTP-triggered
  invocation and runs the function as its user; other triggers run as the system unless they begin a
  caller themselves. `context.GetSupabaseCaller()` says who it is.
- The Supabase monolith with signed-in customers. With `Supabase:Url` set, an order is its customer's: an
  order knows who placed it, and two row access rules in Ordering, `ACustomerHasTheirOrders` and
  `NobodyOrdersForSomebodyElse`, become the policies the build writes to `supabase/migrations`, so each
  caller sees their own orders while guests' orders work as before.
  The AppHost's container gets Supabase's roles and `auth` functions, the Supabase samples gain two
  scenarios with signed-in customers, and the Supabase Live workflow plays them with real users of the
  project's Auth.
- An agent skill, [`skills/dddtoolkit`](skills/dddtoolkit), that teaches an AI coding agent the
  declarations, the rules the generators enforce, the wiring for Entity Framework, event delivery and
  modules, and the fix for every DDD diagnostic. The repository is a Claude Code plugin marketplace
  for it (`/plugin marketplace add DylanSnel/DDDToolkit`), and `npx skills add DylanSnel/DDDToolkit`
  installs it for other agents. A test fails when a diagnostic has no section in the skill.
- The docs site writes the docs for language models: `llms.txt`, an index of every page with the
  description from the README's table, `llms-full.txt` with every page in one file, and each page as
  Markdown at its own address with `.md` added. Relative links in them are made absolute.
- Every diagnostic carries a help link to its heading in [Diagnostics](docs/diagnostics.md) on the docs
  site, so an IDE opens it from the error list and an agent reading the build output can follow it. A
  test holds every id to a heading of its own on that page.
- The pgmq sink and consumer check the database when the application starts. `AddPgmqSink` and
  `AddPgmqConsumer` register a lifecycle service that reads the installed pgmq version once per database
  in `StartingAsync`, before any consumer or the outbox processor starts. Without the extension the start
  fails with `PgmqNotInstalledException`. With `UseTopics` or `BindTopics` on a pgmq older than 1.11 it
  fails with the new `PgmqTopicsNotSupportedException`, which names the installed version, says that
  Supabase ships 1.5.1 and that `UseQueue` and `UseQueues` work there. Before, both failures came with the
  first message sent, or when the consumer bound its queue. `PgmqQueue.InstalledVersionAsync` and
  `PgmqQueue.EnsureTopicRoutingAsync` do the same for a check of your own, and
  `CheckExtensionOnStart = false` on the sink's or the consumer's options turns it off. The topic
  functions of `PgmqQueue` throw `PgmqTopicsNotSupportedException` as well, an
  `InvalidOperationException` as before.
  `Examples/Microservices.Pgmq` drops its hand-written check for this one. See
  [Queues, creation and the missing extension](docs/transports.md#queues-creation-and-the-extension-check).
- Long polling in `PgmqConsumer`. While the host runs, an empty read waits inside Postgres with
  `pgmq.read_with_poll` for up to `LongPollTimeout` (five seconds) instead of returning at once and
  sleeping `PollingInterval`, so a message is picked up within `LongPollInterval` (100 milliseconds) of its
  commit and a quiet queue costs one round trip per wait. It is on by default, and holds one connection per
  consumer while it waits; `LongPollTimeout = TimeSpan.Zero` goes back to polling every `PollingInterval`.
  `ConsumeOnceAsync` still reads once and does not wait. `PgmqQueue.ReadWithPollAsync` is the read on its
  own. `read_with_poll` is in pgmq 1.5.1, so this works on Supabase too, and is tested there. See
  [Reading the queue](docs/transports.md#reading-the-queue).
- The pgmq sink and consumer read their settings from configuration. `AddPgmqSink` and
  `AddPgmqConsumer` take an `IConfiguration` section, such as `Pgmq:Sink` or `Pgmq:Consumer`, before an
  optional lambda that runs after it; `ReadFrom(section)` on `PgmqSinkOptions` and `PgmqConsumerOptions`
  does the same by hand. Every consumer option is a key of the same name, and the sink reads `Queue`,
  `Queues`, `Topics`, `CreateQueueIfMissing`, `SendHeaders` and `CheckExtensionOnStart`. A key the options
  do not know, a value that does not parse, or a sink section that routes more than one way fails at
  registration, naming the key, instead of being ignored. So that code can override a section, the last of
  `UseTopics`, `UseQueues` and `UseQueue` called now decides how the sink routes; before, topics beat
  several queues and several queues beat one, whatever the order. The package now references
  `Microsoft.Extensions.Configuration.Abstractions`. See
  [Settings from configuration](docs/transports.md#settings-from-configuration).
- Events are named by convention. An event without `[DomainEventName]` is stored, and a contract without
  a name in `[IntegrationEvent]` is published, under its module and its class name in kebab case:
  `OrderPlaced` in `[assembly: Module("Ordering")]` is `ordering.order-placed`. A class name that ends in
  `V` and a number carries the version, so `OrderPlacedV2` is `ordering.order-placed` version 2 and every
  version of an event shares one name. `[IntegrationEvent(Version = n)]` states a version explicitly and
  wins over the suffix. The rule is one source file compiled into both the runtime and the generators, so
  `DomainEventName.Of`, `IntegrationEventContract.NameOf` and `VersionOf` and the generated
  `Add{Module}IntegrationEvents()` cannot disagree. See [Stable names](docs/domain-events.md#stable-names).
- `{Module}EventNames`, a constant for every name a project's events are stored or published under,
  written by the core generator: `OrderingEventNames.OrderPlaced` is `"ordering.order-placed"`. A contracts
  assembly's class is `[ModuleContract]`, so other modules can bind to its names.
- Four diagnostics about event names, all reported where the module compiles.
  [DDD00034](docs/diagnostics.md#ddd00034) (warning): the class name's version and `Version` disagree, so
  the suffix is ignored, with code fixes that rename the class to the stated version or remove `Version`. [DDD00035](docs/diagnostics.md#ddd00035) (error):
  a class name that ends in `V0` or `V01`. [DDD00036](docs/diagnostics.md#ddd00036) (error): two domain events, or two
  contracts, of one module under one name and version, typically two classes of one name in different
  namespaces, with a code fix that pins another name on one of them, such as
  `[DomainEventName("ordering.returns-order-placed")]`. [DDD00037](docs/diagnostics.md#ddd00037)
  (error): two names that would share a constant, which code could then use for the wrong event.
- Broker exchanges named after the event rather than the CLR type. `rabbit.UseIntegrationEventNames()` for
  MassTransit and `conventions.UseIntegrationEventNames()` for Wolverine's conventional routing name a
  contract's exchange `ordering.order-placed.v1`, from the new `IntegrationEventContract.EntityNameOf`, so
  renaming or moving a contract class no longer moves its messages. Message types the toolkit does not
  name keep the transport's names. The MassTransit and Wolverine samples use it. See
  [Transports](docs/transports.md).

- A documentation site, [dylansnel.github.io/DDDToolkit](https://dylansnel.github.io/DDDToolkit/): the
  `docs/` folder rendered by Docusaurus from `website/`, with a sidebar, a landing page and links
  to the examples on GitHub. The Docs workflow builds it on every pull request that touches the docs,
  failing on a broken link, and publishes it to GitHub Pages from `main`.
- [What the generator writes](docs/generated-code.md): the generated code for one small aggregate,
  file by file, and why it is generated rather than written. The site's homepage shows the same
  output, compiled from `website/sample` rather than typed out.
- [FluentValidation](docs/fluent-validation.md), a page of its own instead of a section at the end of Value
  objects: a value object's rules as a validator, which types get one, the two shapes its failures come
  in, `MustBeValid()` in a request validator with the failures it reports, one list for a whole request,
  and what it does not do. Getting started and the sidebar point to it.
- Diagrams in the documentation, each with a "Show the code" section under it holding the registration
  or setup it shows: delivering domain events in process and through the outbox, one message from
  one module's save to another's inbox, the example shop's checkout across its modules, the roads a
  message can take between modules, the two stages of an invariant, a module's contracts project, an
  aggregate's boundary and what the generators write. And for how modules refer to each other: what a
  module keeps and what its contract publishes, with the two references the analyzer refuses drawn in
  red; the example shop's modules and the contracts between them; a domain event becoming a contract.
  Also the order's states, the always-valid twin, one set of modules under two kinds of host, three
  modules composing one GraphQL `Product`, and a migration's way from `dotnet ef` to Supabase. They are
  Mermaid, so GitHub draws the same diagrams in `docs/`.
- The Supabase monolith through Supabase Queues. With `Messaging=pgmq` the example host sends every
  module's messages to one pgmq queue and reads it back into the modules, with no module sink in between;
  a hand-written migration, `enable_queues`, turns the extension on. It runs on pgmq 1.5.1, the version
  Supabase ships, which has no topic routing (that came in 1.11), and the Supabase Live workflow plays the
  scenarios against a real project both in process and through its queue. The AppHost's container is now
  Postgres 17 with that same pgmq. [Transports](docs/transports.md#postgres-queues-pgmq)
  lists what each pgmq version supports.
- `DDDToolkit.HotChocolate.Fusion.InMemory`, one GraphQL schema over a modular monolith. Every module
  serves a source schema of its own and a HotChocolate Fusion gateway inside the application composes
  them and calls them in memory: `services.AddInMemoryFusionGateway()` and `app.MapInMemoryFusionGateway()`.
  It gives the gateway a service container of its own, because HotChocolate's `AddInMemorySchema` cannot
  serve a gateway over HTTP next to more than one source schema, and fails the application's start with
  the composer's error instead of hanging when the schemas cannot be composed. Needs HotChocolate Fusion
  16.6.6 or later, which the package declares. See
  [One schema over a modular monolith](docs/graphql.md#one-schema-over-a-modular-monolith).
- `DDDToolkit.Messaging.MassTransit`, MassTransit 8 as the transport between one process's outbox and
  another's inbox, used the way MassTransit is used. `outbox.SendToMassTransit()` publishes each contract
  as a message type of its own, with the outbox's message id as MassTransit's and the toolkit's headers
  alongside, so MassTransit gives it the exchange of its type;
  `bus.AddIntegrationEventConsumers(services.IntegrationEventSubscriptions())` registers an
  `IntegrationEventConsumer<TContract>` for every contract the modules handle and the process does not
  publish itself, and `endpoint.ConfigureConsumers(context)` binds the service's queue to exactly those.
  Built on MassTransit 8, the last version under the Apache 2.0 licence.
- `Examples/Microservices.MassTransit` runs the same three services over RabbitMQ with MassTransit, each on
  a SQL Server database of its own.
- Value objects are `@shareable` in a Fusion source schema. A value object has no owner, so every service
  that returns one answers for it alike, and composition refused a second service returning a `Money`
  until each field said so. `AddDDDToolkitTypes()` now marks every value object type `@shareable` when the
  schema declares itself a source schema with HotChocolate's `AddSourceSchemaDefaults()`, and leaves
  other schemas alone. See [Value objects in a Fusion source schema](docs/graphql.md#value-objects-in-a-fusion-source-schema).
- The microservices samples answer GraphQL through a Fusion gateway: every service serves its modules'
  source schema, Payments and Fulfilment add `payment` and `shipment` to Ordering's `Order` through a
  stub keyed on its node id, and the AppHost composes the gateway's schema with
  `HotChocolate.Fusion.Aspire` before the gateway starts. The query the monoliths answer,
  `order { lines { product { name } } payment { status } shipment { destination } }`, and `node(id:)` now
  pass against all three samples. Every sample has a gateway of its own.
- The monoliths compose their GraphQL with Fusion too, inside the process. Every module serves a source
  schema of its own and declares its own part of the types others own (Ordering's `Product` by SKU,
  Payments' and Shipping's `Order` by id), and a Fusion gateway in the monolith composes the five at
  start-up and calls them in memory, with no HTTP, through `DDDToolkit.HotChocolate.Fusion.InMemory`. The
  joins the examples used to make by hand are gone; a module's GraphQL is the same code as a service and in the monolith. A module
  registers its source schema in `Add{Module}Module` when the host serves GraphQL
  (`ModuleHost.WithGraphQL`), and the gateway composes whatever the modules registered. Inventory
  contributes a product's stock to `Product`, keyed on the SKU, in the monoliths and the services alike.
  `Tests/Spikes/DDDToolkit.Spikes.FusionInProcess` shows why the gateway has a service container of its
  own in the application, and two traps on the way.
- A Supabase Live workflow runs the Supabase monolith against a real Supabase project: the exported
  `supabase/migrations` go on with `supabase db push`, then the checkout scenarios run against the
  project. With `SUPABASE_BRANCHING=true` every run gets a preview branch of its own, which needs a Pro
  organisation; otherwise it resets the example's schemas on a project kept for these tests.
- `DDDToolkit.Messaging.Wolverine`, Wolverine as the transport between one process's outbox and another's
  inbox, used the way Wolverine is used. `outbox.SendToWolverine()` publishes each contract as a message
  type of its own, the toolkit's headers alongside, routed by Wolverine's rules: with RabbitMQ's
  conventional routing, an exchange per contract type and a queue per handling service.
  `wolverine.ReceiveIntegrationEvents(services.IntegrationEventSubscriptions())` adds an
  `IntegrationEventHandler<TContract>` to Wolverine's discovery for every contract the modules handle and
  the process does not publish itself, with retries and Wolverine's error queue. Wolverine's own outbox,
  inbox and sagas stay out of it.
- The receiving end of a transport. `IntegrationEventReceiver` hands a message that arrived from another
  process to the modules in this one, each handler inside its module's inbox, as the module sink does for
  a message from next door; `AddModuleIntegrationEvents` registers it. `IntegrationEventHeaders` is the
  envelope on the wire, the headers every transport writes and every consumer rebuilds the message from.
  In `DDDToolkit.Messaging.Postgres`, `PgmqConsumer` (`services.AddPgmqConsumer(dataSource, queue)`)
  reads a queue into the receiver, archives what was applied, lets a failure come back after the
  visibility timeout and archives a message as poison after `MaxDeliveries`. Between services it uses
  pgmq's own topic routing (pgmq 1.11 and later): `pgmq.UseTopics()` sends under the contract's published
  name with `pgmq.send_topic`, and `consumer.BindTopics = true` binds the service's queue at start-up to
  every contract its modules handle and another service publishes, so no sender names a receiver.
  `PgmqSinkOptions.UseQueues(...)` still enqueues on named queues for a pgmq without topics. The tests
  and the sample run on pgmq 1.13.
- Relay node ids for identifiers. HotChocolate's global object identification needs an
  `INodeIdValueSerializer` for a type it has never seen, so `ImplementsNode().IdField(order => order.Id)`
  over an `OrderId` failed with *No serializer registered*. Every identifier over a `Guid`, `string`,
  `int`, `long` or `short` now gets a nested `NodeIdValueSerializer`, derived from HotChocolate's
  `CompositeNodeIdValueSerializer<T>`, and `Add{Module}GraphQlRuntimeBindings()` registers it. The node
  id is the one HotChocolate writes for the bare value, so any HotChocolate server or Fusion gateway
  reads it, `node(id:)` finds the entity, and `[ID<Order>] OrderId id` arrives as the `OrderId`.
  DDD00032 warns against `AddNodeIdValueSerializerFrom<OrderId>()`, whose HotChocolate-generated
  serializer cannot see the toolkit-generated `Value` and stores nothing. See
  [Relay node ids](docs/graphql.md#relay-node-ids).
- `DDDToolkit.EntityFramework.Supabase`, a new package that depends on nothing but Entity
  Framework's relational layer. Its `SupabaseMigrations` exports Entity Framework migrations as
  files in `supabase/migrations`, one per migration and named after it. `supabase db push`,
  `db reset` and branching then apply the same changes `dotnet ef database update` would. The files
  have no transaction statements of their own, keep the `__EFMigrationsHistory` insert and turn on
  row level security for new tables in `public`. `Export` writes only missing files and never
  rewrites one. `EnsureInSync` fails a test when a migration was not exported, when an exported file
  was changed, or when a file's migration was removed. Several contexts can export into one
  directory, and `FindDirectory()` finds `supabase/migrations` the way the CLI finds its project.
  The export is part of the build: mark a module's design-time factory `[SupabaseMigrations]`, set
  `<SupabaseMigrationsExport>` to `Write` or `Check` in the host, and its build writes, or only checks,
  the files of every marked factory it references. A source generator finds the factories at compile
  time and a module initializer runs the export before `Main`, so neither a command nor the
  application's own start-up is involved, and nothing is found by reflection. Files are named
  `{migration}.{module}.ddd.sql` after the assembly's `[assembly: Module]`. DDD00031 reports a marked
  factory the build cannot create. `services.AddSupabaseMigrations<TContext, TFactory>()` plus
  `app.Services.EnsureSupabaseMigrationsAppliedAsync()` refuse to start the application while any
  module has a migration missing. See [Entity Framework → Supabase](docs/supabase.md).
- Registration a module can own. `AddDDDToolkitEntityFramework` may be called any number of times and
  every call configures the same options, so each module registers its own part next to its own
  context. `options.UseOutbox<TContext>(...)` gives one context an outbox of its own, next to the
  shared `UseOutbox(...)`, and `options.OutboxFor(type)` says which one a context gets. See
  [An outbox per context](docs/event-delivery.md#an-outbox-per-context).
- `Examples/ModularMonolith` is registered the way a modular monolith should be: `AddOrderingModule`
  and `AddShippingModule` register each module's context, outbox, consumers and migrations, and the
  host only switches them on. It also runs on a local Supabase as well as on SQLite, each module in a
  schema of its own with its own migration history, written into one `supabase/` project by the
  host's build and checked by CI.
- The examples' modules moved to `Examples/Modules`, apart from any host, and the modular monolith's
  host and its `supabase/` project to `Examples/ModularMonolith.Supabase`. More hosts over the same
  modules follow.
- The example is now a shop in five modules: Catalog, Ordering, Inventory, Payments and Shipping.
  An order is confirmed once Inventory has reserved the stock and Payments has taken the money, and
  cancelled, with the other modules undoing their part, when either says no. It shows domain services
  (`OrderPricer`, `StockAllocator`), an anti-corruption layer in front of a payment provider, a read
  model of another module's prices, a shared kernel (`Money`), policies that tolerate messages arriving
  out of order, and every module with an outbox and an inbox in its own schema of one Supabase
  database. Each module is laid out as `Domain/Aggregates/<Aggregate>/{Entities,Events,Invariants}`,
  `Domain/ValueObjects`, `Domain/Services`, `Application`, `Infrastructure` and `Api`, and maps its
  own endpoints. `Order.AddLine` is gone: an order being paid for cannot change its lines; it can be
  cancelled instead.
- The example shop runs under Aspire, on Supabase's Postgres and on SQL Server. A host hands each module
  a `ModuleHost`: the database (`ModuleDatabase.Sqlite`, `.Supabase`, `.Postgres`, `.SqlServer`) and
  where its messages go. `Examples/ModularMonolith.SqlServer` runs the same modules on SQL Server, with
  the SQL Server migrations in an assembly of their own. The Supabase AppHost seeds a Postgres container
  from `supabase/migrations`, or points at a live project. `Tests/DDDToolkit.Examples.AppHost.Tests`
  plays the same checkout scenarios against every sample, containers included, in a new Sample Tests
  workflow; Build and Test and the release leave them out with `Category!=Samples`.
- The example shop serves one GraphQL schema over its five modules, next to REST:
  `order { lines { product { name } } payment { status } shipment { destination } }` in one query.
  Each module publishes its part and a lookup in `Api/GraphQL`; the fields that cross modules are
  composed in `Shared/DDDToolkit.Examples.GraphQL`, so no module references another. Every entity is a
  Relay node with the toolkit's identifier as its id, rules come back as errors with their codes, and
  `orderConfirmed`/`orderCancelled` subscriptions are fed by the outbox.
- `Examples/Microservices.Wolverine` runs the same three services over RabbitMQ with Wolverine, each on a
  database of its own: Storefront on SQL Server, Payments and Fulfilment on Postgres.
- `Examples/Microservices.Pgmq` runs the shop as three services (storefront, payments, fulfilment) behind
  a YARP gateway, talking through pgmq queues in the one Postgres they share. The same checkout scenarios
  pass against it as against the monoliths. Every microservices sample has a project per service, each
  referencing only the modules it runs and saying itself what it sends and consumes; the gateway's routes
  are in its `appsettings.json`. Each module's SQL Server migrations are a project next to the module, so a
  service on SQL Server loads only its own.
- `[KeyPart]` on a property of an `[AggregateRoot<T>]` or `[Entity<T>]` puts it into the primary key
  ahead of `Id`, and the new `KeyPartConvention`, added by `AddDDDToolkitConventions()`, carries it
  into the foreign key of every owned type below: a root keyed `(RegionId, Id)` owns rows keyed
  `(RegionId, RootId, Id)` whose foreign key is `(RegionId, RootId)`. Several key parts follow
  declaration order. The property stays an ordinary domain property that the toolkit never assigns or
  interprets, and it plays no part in equality. Explicit configuration in `OnModelCreating` wins. See
  [Composite keys](docs/composite-keys.md).
- `DDDToolkit.Interfaces.IHasKeyParts`, generated on every type with key parts to hand their
  declaration order to the convention. You do not implement it yourself.
- DDD00028 (error): `[KeyPart]` on a type that is neither an entity nor an aggregate root.
- DDD00029 (warning): a key part with a public setter.
- DDD00030 (error): key parts of one type spread over several files of a partial class, where there is
  no declaration order to follow.
- Building the model now fails, with an exception naming the owner, the child and the property, when
  an owned type has no property for one of its owner's key parts.

A model without `[KeyPart]` is mapped exactly as before; the tests compare it with and without the
convention.

- `DDDToolkit.Localization`, a new package that phrases failures in the reader's language. An
  `IFailureLocalizer`, registered with `AddDDDToolkitLocalization()`, looks a failure up by its code in
  your resx (or any `IStringLocalizer`) for the current UI culture and fills named placeholders such as
  `{MaxLength}` from its arguments; an invariant violation is looked up as `{EntityType}.{Code}` before
  the bare code. A failure nobody translated keeps its own message. `Localized(localizer)` and
  `ToErrorDictionary(localizer)` do a whole list. The toolkit's own two messages ship in English and
  Dutch. Calls to `AddDDDToolkitLocalization()` add up, so each module can register its own resx.
  `IFailureLocalizer` and the list extensions live in the core, so integrations need not reference the
  package. See [Localization](docs/localization.md).
- `ValidationError.Arguments` and `InvariantViolation.Arguments`: the values a message was built from,
  by name, so it can be phrased again. `With(name, value)` adds one; `ValidationErrorBuilder.Add` takes
  them too. Both records compare arguments by content.
- FluentValidation's placeholder values (`MaxLength`, `ComparisonValue`, ...) arrive in `Arguments`,
  from the generated validators and from `ToValidationError()` alike. `MustBeValid()` and the
  `Unspecified` failure name the value object in a `ValueObject` argument.
- `FailureTranslations` in `DDDToolkit.Localization`: checks that every failure is translated in every
  language you support, and throws a report listing what is missing, what falls back to another
  language, and where a neutral override hides the toolkit's own translation. It finds every
  `IInvariant` in the assemblies you name; other codes are named explicitly. See
  [Localization](docs/localization.md#checking-that-everything-is-translated).
- `AddDDDToolkitErrors()` in `DDDToolkit.HotChocolate`: an error filter that turns
  `InvalidValueObjectException` and `InvariantViolationException` into one GraphQL error per failure,
  with `code`, `field` or `entity`/`entityId`, and `arguments` in the extensions, phrased by the
  `IFailureLocalizer` when one is registered. The rejected value is never sent back. See
  [GraphQL](docs/graphql.md#failures-as-graphql-errors).
- `InvariantViolationException.InvariantViolations`: the violations whole, with code, entity and
  arguments, one for one with `Violations`, so the throwing path can be translated as well as the
  asking one. A new constructor takes them.
- `[ValueObject]` works on a positional record: `public partial record Money(decimal Amount,
  string Currency);`. The compiler would make each parameter a `public init` property, so the
  generator declares the properties itself as `protected init`; the constructor, `Deconstruct` and
  equality stay, and `with` from outside the type no longer compiles. `[property: ...]` attributes on
  a parameter are carried over to the generated property, and the CS0657 warning that they would be
  ignored is suppressed. Before, every parameter reported DDD00010 and the generated constructor did
  not compile. See [Positional records](docs/value-objects.md#positional-records).
- A generated `With(...)` on every `[ValueObject]`, the toolkit's own `with`: `money.With(amount: 5)`
  replaces what is passed and keeps the rest, `null` included. On the always-valid twin it validates
  the copy and throws `InvalidValueObjectException` right there, and because it is virtual that holds
  even when the twin is held as its base type, which a `with` expression cannot guarantee. The
  parameters are the new `DDDToolkit.BaseTypes.Optional<T>`, which a value converts to implicitly.
  `With` is `[Internal]`, and `[GraphQLIgnore]` when HotChocolate is referenced. A value object that
  declares its own `With` gets none. See [Changing a value](docs/value-objects.md#changing-a-value-with).
- A code fix for DDD00010 and DDD00011 that makes the setter `protected init` (`private protected
  init` on an `internal` property). It ships in the DDDToolkit.Analyzers package as
  `DDDToolkit.Analyzers.CodeFixes.dll`, next to the generators.
- `IOutboundIntegrationEvent<TDomainEvent, TContract>`, the translation from a domain event to its
  published contract as a class, the outbound counterpart of `IIntegrationEventHandler<TContract>`, so the
  translations can live next to the aggregates they publish for rather than as lambdas in the module's
  registration. It is async and is built from the outbox processor's scope, so it can read the module's
  own context; it runs at delivery, so the docs say what it may and may not read. `IntegrationEventMap`
  gains `PublishWith<TDomainEvent, TContract>(name, version, create)`, `ConvertAsync`, `IsMapped` and
  `TryDescribeContract`. See [A class per published event](docs/integration-events.md#a-class-per-published-event).
- A module's integration event registration, generated. `DDDToolkit.EntityFramework.Analyzers` writes
  `Add{Module}IntegrationEvents()` on the outbox (every domain event under its stored name and version,
  every outbound class with its contract's name and version), on the contract registry (every contract
  the module's handlers read) and on `ModuleIntegrationEvents<TContext>` (every handler, under its
  consumer name and its contract's name). Every name and version is read by the compiler and written out
  as a literal, and every class is built with `new`, so nothing is scanned, read or activated by
  reflection at run time; DDD00033 reports a class it cannot construct. The registries gain the explicit
  overloads it calls: `DomainEventTypeRegistry.Register<TEvent>(name, version)` and `TryDescribe`,
  `OutboxOptions.RegisterEvent<TEvent>(name, version)`, `IntegrationEventContractRegistry.Register<TContract>(name, version)`
  and `ModuleIntegrationEvents.Handle<TContract, THandler>(contract, consumer, create)`, and the outbox and
  the processor now look names and versions up in the registries before asking a type's attributes. See
  [Registered when the module compiles](docs/integration-events.md#the-generated-registration).
- `IntegrationEventSubscriptions` (`services.IntegrationEventSubscriptions()`): the contracts a process
  handles, the ones it publishes, and `FromElsewhere`, the ones other services have to send it, with
  `VisitFromElsewhere` handing each contract type over as a generic argument. The transports read it to
  subscribe in their own terms, and `IntegrationEventReceiver.ReceiveAsync<TContract>(contract, headers)`
  takes a message a broker has already deserialized.
- `outbox.SendTo<TSink>(services => ...)`, a sink built by a factory from the processor's scope rather than
  constructed by reflection; `SendToMassTransit()` and `SendToWolverine()` use it. `GraphQlSubscriptionSink`
  now pushes through a typed call the map captured when the contract was registered, and finds the entry
  by the type of the contract the message carries, instead of making a generic method by reflection per
  message; `Published` reads the contracts' attributes only when it is asked for.
- The example shop registers its integration events through the generated methods, keeps its handlers in
  `Application/<slice>/{DomainEvents,IntegrationEvents/{Inbound,Outbound}}`, and its microservices route
  natively: pgmq topics, Wolverine's conventional routing, MassTransit's topology. No service names a
  contract or another service.
- Retention for the outbox and the inbox, which never shrank by themselves.
  `services.AddDomainEventRetention<TContext>(retention => { retention.KeepOutboxFor = ...; retention.KeepInboxFor = ...; })`
  registers `DomainEventRetention<TContext>` and a background service that deletes rows older than their
  table's window every `Interval`, with `ExecuteDelete` in batches of `BatchSize`. Only delivered outbox
  rows are deleted; a row still waiting, or out of attempts, stays. An inbox row is what makes a repeat a
  repeat, so a message that comes back after its row was deleted is applied again; keep inbox rows longer
  than any redelivery can take. The example modules keep a week of outbox and a month of inbox. See
  [Keeping the tables small](docs/integration-events.md#keeping-the-tables-small).

### Changed

- **The packages are published as `Temp.DDDToolkit.*` for now.** The nuget.org account that owns the
  `DDDToolkit.*` ids cannot publish at the moment, so every package ships under its old name with
  `Temp.` in front, from a second account, through trusted publishing instead of a stored API key.
  Assembly names and namespaces are unchanged; a consumer swaps the `PackageReference` and nothing else.
  The prefix is one property, `DDDPackageIdPrefix` in `Directory.Build.props`. See
  [Migrating to 3.0](docs/migrating-to-3.md#the-package-ids).

**Breaking**

- Target framework is `net10.0`, up from `net8.0`. The generators still target `netstandard2.0` and
  reference nothing at run time.
- Domain events moved from `Entity<TId>` to `AggregateRoot<TId>`. A `[Entity<T>]` class no longer has
  an event list, because a child entity is not a consistency boundary.
- `AddDomainEvent(evt)` is replaced by `protected RaiseDomainEvent(evt)`. Nothing outside an
  aggregate can put an event into it.
- The public `ClearDomainEvents()` is gone. `IHasDomainEvents` now declares `DomainEvents`,
  `DequeueDomainEvents()` and `ClearDomainEvents()`, and `AggregateRoot<TId>` implements it
  explicitly, so draining takes a cast and application code cannot discard events by accident.
- `IDomainEvent` gained two members, so an event type that implemented the empty 2.x interface no
  longer compiles. Derive from `DomainEvent` or supply `EventId` and `OccurredAt`.
- `PublishDomainEventsInterceptor` dispatches before the database write on both save paths. In 2.x
  the synchronous path dispatched before the save and the asynchronous path after it, so handlers saw
  different data depending on which overload the caller used. Handlers that relied on the row already
  being committed must move to the outbox.
- `UseDomainEvents(Func<IServiceProvider, List<IDomainEvent>, Task>)` is `[Obsolete]`. It still works
  and now dispatches before the save like everything else.
- `Entity<TId>` implements `IEntity<TId>`, and `TId` is constrained to `IEntityId, IEquatable<TId>`.
  A hand-written identifier that implements `IEntityId` alone has to add `IEquatable<TId>`.
- `[ValueObject]`, `[SingleValueObject<T>]`, `[Entity<T>]`, `[AggregateRoot<T>]` and `[EntityId<T>]`
  now target `Class | Struct` with `Inherited = false`. Applying one to the wrong declaration kind
  used to be a `CS0592` from the compiler; it is now a DDDToolkit diagnostic naming the type and the
  requirement.
- HotChocolate moves from 14.0.0-rc.1 to 16. `HotChocolate.Execution` has no stable 16 release,
  so the execution engine now comes from the `HotChocolate` package, and
  `GraphQLTypeAttribute<TSchemaType>` is constrained on `ITypeDefinition` instead of `INamedType`.
- Entity Framework Core moves from 8.0.8 to 10, FluentValidation from 11.9.2 to 12. The minimum version
  of each dependency is under *Later in this release* below.

**Not breaking**

- The generators are self-contained. They no longer reference `SourceGeneratorsToolkit` or
  `DDDToolkit.Abstractions` at run time; shared infrastructure is compiled into each analyzer and
  attributes are matched by metadata name.
- Generator pipelines carry equatable records instead of syntax nodes and symbols, so incremental
  caching works and an unrelated edit does not rerun them.
- Struct identifiers serialize as the value they wrap, in both System.Text.Json and Newtonsoft, and
  can be used as dictionary keys.
- The examples publish through Mediator instead of MediatR, which is commercially licensed from
  version 13. MediatR still works with the toolkit; the Entity Framework page shows the delegate.
- Entity equality is null-safe in every operator and `GetHashCode` no longer throws on a null id.
- The GraphQL `DomainEvent` interface exposes `eventId` and `occurredAt` beside `eventType`, and
  `[Internal]` members are removed during type discovery rather than flagged at completion, so the
  types they referenced stop leaking into the schema.

**Later in this release**

- `AddPgmqSink` needs the database when the application starts, for the pgmq check above; before, it did
  not touch the database until the first send. Set `CheckExtensionOnStart = false` on the sink's options
  to start without it.
- **Breaking for events without `[DomainEventName]`:** such an event used to be stored and published under
  its bare class name, `OrderPlaced`, and is now named by convention, `ordering.order-placed`, or
  `order-placed` in an assembly without `[assembly: Module]`. Rows an earlier build wrote under the class
  name are still read: the outbox registry finds a type by its class name as well, and the processor
  publishes such a row under the type's current name. What changes is the name on messages published from
  now on, so a consumer in another process that routes on the old name has to be deployed with the
  producer, or the producer's events pinned to their old names with `[DomainEventName("OrderPlaced")]`. A
  contract whose class name ends in `V` and a number, and that states no `Version`, is now that version
  instead of version 1.
- `[IntegrationEvent]` takes its name as an optional argument, and `IntegrationEventAttribute.Name` is
  `string?`. `[IntegrationEvent]` alone marks a contract named by convention.
- The example shop's events and contracts carry no names any more; the convention gives them the names
  they had, which `EventNameTests` in the examples' tests pins down.

- The documentation builds up. Each page starts with the problem it solves and the simplest use, and
  leaves storage, GraphQL, modules and design rationale for later, so a first example no longer carries
  `ColumnLength`, `[ModuleContract]` or `DDD_Module` before they mean anything. Every building block
  shows the code the generator writes for it, copied from a real build. Getting started now builds one
  module step by step, from an identifier to a second module that reacts to it. New pages split out of
  the long ones: [Module contracts](docs/module-contracts.md) (why a module publishes anything),
  [Designing aggregates](docs/aggregate-design.md), [Delivering domain events](docs/event-delivery.md),
  [Supabase](docs/supabase.md) and [Transports](docs/transports.md). [DDD00033](docs/diagnostics.md#ddd00033)
  is documented. Several statements were corrected on the way: `UseDDDToolkit` adds three interceptors,
  not two, the save calls `EnsureOwnInvariants()`, and an MVC controller binds an identifier through its
  generated `TryParse` with nothing extra.
- **Breaking for schemas that relied on it:** an entity, an aggregate or a value object bound by
  convention no longer publishes its methods as GraphQL fields, only its properties.
  `DomainBehaviourFieldsInterceptor`, registered by `AddDDDToolkitTypes()`, removes them. Before, a
  `Money.Times(int)` was published as `times(quantity: Int!)`, and a method on an aggregate that changed
  state and returned a result became a field that ran inside a query. A type declared with
  `BindFieldsExplicitly()` still publishes every method it names, and type extensions are untouched. See
  [Domain types publish their data, not their behaviour](docs/graphql.md#methods-of-domain-types-are-removed).

- **Breaking:** `IInvariant<T>.Check` returns `InvariantFailure?` instead of `string?`, so a rule can
  hand on the values its message names. A string converts to `InvariantFailure` and `null` still means
  the rule holds, so only the signature changes: replace `string? Check(` with
  `InvariantFailure? Check(`. The happy path still allocates nothing.
- The packages ask for the oldest dependency versions they work with instead of the newest.
  Earlier 3.0 builds declared the patch this repository was built with, so installing one moved a
  consumer's Entity Framework Core to at least 10.0.12, HotChocolate to 16.6.6 and FluentValidation to
  12.1.1. The minimums 3.0.0 declares are:

  | Dependency | Earlier 3.0 builds required | 3.0.0 requires |
  |---|---|---|
  | Microsoft.EntityFrameworkCore, .Relational | 10.0.12 | 10.0.0 |
  | Microsoft.Extensions.*.Abstractions | 10.0.12 | 10.0.0 |
  | Npgsql | 10.0.3 | 10.0.0 |
  | HotChocolate.AspNetCore, HotChocolate.Types.Analyzers | 16.6.6 | 16.0.0 |
  | FluentValidation | 12.1.1 | 12.0.0 |
  | Newtonsoft.Json | 13.0.4 | 13.0.1 |
  | Mediator.Abstractions | 3.0.2 | 3.0.1 |

  These are minimums, not pins: any newer version still resolves, exactly as before. Only the lower
  bound moved, so no consumer has to change anything.
- The Build and Test workflow gained a job that builds and tests the whole solution against those
  minimums, next to the existing job on the newest versions. `Directory.Packages.props` explains the
  two sets; `-p:DDDDependencyVersions=Floor` reproduces the job locally.

### Deprecated

- `IntegrationEventMap.TryConvert`. It cannot run an `IOutboundIntegrationEvent`, which needs services
  and may complete later, and throws for one. Use `ConvertAsync`. `PublishAs` and `DoNotPublish` entries
  keep working through it.

### Fixed

- The generators did not load under current SDKs. Analyzer dependencies were not being resolved,
  which surfaced as `CS8784`. Making the generators self-contained fixes it.
- `record with` on a value object copied the cached validity verdict, so a copy reported its source's
  verdict even when the changed property was the one that had been validated. `ValueObject` now has a
  copy constructor that resets the cache.
- A generic type carrying a DDDToolkit attribute produced a second, unrelated, non-generic type that
  compiled on its own while the real type got nothing. It now reports DDD00006.
- A nested type and a top-level type of the same name in the same namespace produced the same
  generator hint name; the second `AddSource` threw inside the generator, which then contributed
  nothing for either type, with no code and no error. Hint names are built from the fully qualified
  name.
- A class carrying both `[Entity]` and `[AggregateRoot]` crashed the generator with `CS8785` and said
  nothing about the two attributes. It now reports DDD00009.
- The System.Text.Json converter factory claimed every `ISingleValueObject` and then threw from
  `CreateConverter` for anything whose direct base was not `SingleValueObject<T>`, which is every
  reference-type identifier. Struct identifiers it did not claim at all.
- `BlockAlwaysValidSerialization` wrote `{}` for every always-valid twin, because the declared type
  it is handed is an empty marker interface.
- The Newtonsoft converter looked up a `Value` property by name, and quietly produced the default
  identifier when handed `null` for a non-nullable struct id.
- The Newtonsoft contract resolver promoted non-public setters on structs, which writes to a copy.
- `[GraphQLType<T>]` was ignored on a generated identifier. The generated part cannot carry the
  attribute, so the author's part is now read.
- `AggregateVersionInterceptor.SaveChangesFailed` rethrows `ConcurrencyConflictException` instead of
  leaving it wrapped in a `DbUpdateException`, so callers can catch the type the documentation names.
- `OutboxProcessor` orders messages by `CreatedAt`, then `OccurredAt`, then `Id`.
- The prefix documentation comment on a generated id no longer promises `Parse` for an underlying
  type that has no `TryParse`.
- All four analyzer packages failed `dotnet pack` with `NU5017`, and the release workflow would have
  stopped at the first one. The analyzer projects opt out of symbol packages, and the pull request
  workflow now packs every package so a build is not the last thing that checks.
- Equality on a reference-type identifier and on a single value object walked
  `GetEqualityComponents()` through `Enumerable.SequenceEqual`, which allocated two iterators and
  boxed the value on every comparison. A dictionary keyed by a record identifier was 17 times slower
  than one keyed by a struct identifier, and hashing allocated 128 bytes per probe. The generators
  now emit a direct comparison of `Value`, which is the same answer for a type with exactly one
  component; the gap is 1.4 to 2.5 times with nothing allocated. Multi-property `[ValueObject]`
  records still compare components, which is correct for them.
- A struct identifier's generated `ToString()` formatted through
  `Convert.ToString(object, IFormatProvider)`, which boxed the value, and then concatenated, for 232
  bytes and three allocations against the record form's 104 and one. It now uses an interpolated
  string pinned to the invariant culture. Both forms allocate 104 bytes.
- Both defects existed only because nobody had measured. They were found by writing the benchmarks.

**Later in this release**

- [Getting started](docs/getting-started.md) mapped the outbox with `modelBuilder.AddDomainEventOutbox()`,
  which does not compile: the method takes the context's `Database`. It now shows the call the example
  makes, `AddDomainEventOutbox(Database, schema: Schema)`.
- A consumer that failed inside the inbox could still have its changes saved, without its inbox row, by
  the next save on the same context. The transaction was rolled back but the change tracker was not, and
  the module sink and the receiver run every handler of a module on one context. So the next consumer's
  save wrote the failed consumer's changes, and the retry applied them a second time. A failed attempt
  now detaches everything it started tracking.
- When two copies of one message ran at the same moment, the inbox made the losing copy throw a
  `DbUpdateException` on the inbox's primary key (or on an aggregate the winner had changed), so the
  transport counted a message that had been applied as a failure and retried it. When the inbox owns the
  transaction it now looks again after the rollback and returns `false` if the other copy applied the
  message, as for any repeat. Inside a caller's transaction it still throws, because only the caller can
  roll that back.
- A positional `[ValueObject]` record, such as `record Money(decimal Amount, string Currency)`, came
  back from System.Text.Json with every property at its default. The generated properties are
  `protected init`, which the serializer cannot reach by itself, so a value object inside a domain
  event was published from the outbox empty. The generated properties are now `[JsonInclude]`.
- `ToValid()` could hand back a twin holding a different value from the one it had just validated.
  The twin started from an empty object and copied the settable properties one by one, so a get-only
  property or a private field stayed at its default without any warning, and a `protected` property
  failed to compile with CS1540. The twin is now built from the record's copy constructor, which
  copies every field. This applies to `[ValueObject]`, `[SingleValueObject<T>]` and record
  identifiers alike. An `[Internal]` property now travels with the twin as well; it still takes no
  part in equality.
- A value and its always-valid twin were equal one way only: `money == money.ToValid()` was `true`
  while `money.ToValid() == money` was `false`, and `Equals` behaved the same, which breaks the
  contract a dictionary or a `HashSet` relies on. The twin is a derived record, and the compiler
  writes the `Equals(Money?)` that answers for it, casting to `ValidMoney`; it does not allow that
  member to be replaced, so the twin cannot be made to accept a plain value. The generated `Equals`
  now also compares the runtime type, as the compiler's own record equality does, so a value and its
  twin are unequal from either side. Two plain values, or two twins, with the same components are
  still equal, and hash codes are unchanged. This applies to `[ValueObject]`,
  `[SingleValueObject<T>]` and record identifiers. Code that compared a plain value to a twin and
  relied on `true` should compare twin to twin, or compare the components.
- A project a few folders deep could fail to load in Visual Studio with "exceeds the OS max path
  limit". Visual Studio places every generated file at
  `{project}\Generated\{generator assembly}\{generator type}\{hint name}`, and the toolkit spelled
  the namespace out in both of the last two: `DDDToolkit.EntityFramework.Analyzers.Generators.EntityGenerator\`
  and `Company.Module.Domain.Aggregates.Feature.Type.EntityFramework.g.cs`. A generated file is now
  named after the type alone plus a short hash of its full name, such as
  `Type.EntityFramework.1f3a9c2e.g.cs`, and the generators moved out of the `.Generators`
  namespace. The path from the report went from 293 to 239 characters. Only file names changed; if
  you check `EmitCompilerGeneratedFiles` output into source control, expect it to be renamed.
- [Entities and aggregates](docs/entities-and-aggregates.md) said a base class of your own between an
  aggregate and `AggregateRoot<TId>` works. It does not: the generator writes the base class itself,
  and a class that also names one fails with CS0263. The page now says so and suggests an interface
  instead, and a test pins the behaviour down.
- `GetInvariantViolations()` and `GetOwnInvariantViolations()` were published as GraphQL fields on
  every entity whose schema type bound its fields by convention, so any client could run an entity's
  invariant checks and the schema carried an `InvariantViolation` type nobody meant to publish. Both are
  `[Internal]` now, like the rest of the toolkit's bookkeeping.
- With `DDDToolkit.FluentValidation` referenced, a value object that wrote its own `Validate()` or
  `Validate(ValidationErrorBuilder)` failed to compile with CS0111: the generator added both overrides
  to every value object, so a project could not mix hand-validated value objects with ones validated by
  rules. The generator now leaves such a type alone, whichever part declares the method: no `Validator`,
  no `Errors`, no generated overrides. This applies to `[ValueObject]`, `[SingleValueObject<T>]` and
  record identifiers.
- A failing outbox message held back every message written after it. The processor loads pending
  messages oldest first, and a failure only incremented `Attempts`, so a failed message was loaded
  again on the next poll. When the oldest batch all failed, every poll loaded the same messages and the
  newer ones were not reached until those had used up `MaxAttempts`: about 50 seconds when failures
  were quick, hours when each attempt waited out a timeout. A busy drain also retried a failing message
  in every batch, so a sink outage of a few seconds could use up all ten attempts. A failed message now
  waits before it is tried again: the outbox row records when in a new `NextAttemptAt`, the processor
  loads only messages that are due, and the wait grows with every failure, from 5 seconds to 10
  minutes. `OutboxOptions.RetryDelay` sets the schedule. See
  [Failures, retries and poison messages](docs/event-delivery.md#failures-retries-and-poison-messages);
  a database from an earlier 3.0 build needs
  [the column](docs/migrating-to-3.md#the-outbox-nextattemptat-column).
- With `DeliverInTransaction`, a failed delivery could lose its attempt. A sink that saved through the
  outbox's own context, such as a module consumer in the same database, saved the incremented
  `Attempts` inside the transaction, and the rollback that followed the failure took it back. `Attempts`
  stayed at 0, so the retry wait never grew and `MaxAttempts` never stopped the message. The count is
  now written again after the rollback.

### Removed

- `IRaw`, `IAllowInvalid` and `IValueObject<T>` from `DDDToolkit.Abstractions.Interfaces`. None of
  them had an implementer, a reference or a mention anywhere in the repository, in 3.0 or in 2.0.22.
- `Raw<TValueObject>`, the old `IValidatable` and `NodeIdSerializer`. All three files were entirely
  commented out. The name `IValidatable` came back later in this release as
  `IValidatable<TValid>`, which is a different interface with a real job: it is what `TryToValid`
  hangs off. Nothing that compiled against the 2.x name compiles against the new one, because the
  old one was commented out and therefore never existed to compile against.
- `ModuleAttribute` as it stood, which was marked `[Obsolete("Currently unused")]` and hidden from
  IntelliSense. The name also came back later in this release, as the assembly attribute that
  declares a [module](docs/modules.md) boundary. It targets an assembly rather than a type, so a 2.x
  usage would not have compiled against it anyway.
- `AddFluentValidation()`. It was an empty method with no call sites; the FluentValidation
  integration is compile-time and needs no registration. `ValueObjectRules.MustBeValid()` covers
  what was actually missing.
- The `MediatR` and `SourceGeneratorsToolkit` dependencies.
