---
title: "Tenancy API: Entity Framework"
sidebar_label: Entity Framework
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Tenancy API: Entity Framework

The public API of `DTS.Tenancy.EntityFramework`, by folder, with the markers `[OfTenant]` and `[RecordsWhoChanged<SeatId>]` from `DTS.Tenancy.Abstractions`. `db.Tenancy()` is with the queries, under [Queries](queries.md#queries). The services a host registers, `AddTenancy`, `AddTenancyInvitations`, `AddTenancyDomains`, `AddTenancyJoinRequests` and `AddTenancyAccess`, are with the services, under [Registration](services.md#registration).

## Mapping

How a context maps Tenancy. A class marks the property that holds its tenant with `[OfTenant]`. The marker names its convention with `[ModelConvention]`, and every context that calls `AddDDDToolkitConventions()` runs that convention. The convention gives the class the tenant filter and Tenancy's save check. A context that keeps the tenant in another property, or in a column of its own, calls `ScopeToTenant` on the class instead, and that call wins. `AddTenancy`, `AddTenancyReadModel` and `AddTenancyReadFunctions` on the model builder map Tenancy's own tables, its read model, or its read functions.

### `OfTenantAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class OfTenantAttribute : Attribute
```

Namespace `DTS.Tenancy`.

Marks the property of an aggregate root that says which tenant it belongs to. It is a fact about what the aggregate is, said in the domain beside its `[Owner]` and its `[At]`. It is no rule about who may do what with it:

```csharp
[AggregateRoot<ProjectId>]
public sealed partial class Project
{
    [OfTenant] public TenantId TenantId { get; private set; }
}
```

Tenancy's Entity Framework package maps it through `AddDDDToolkitConventions()`. Every context that maps the class keeps it to the current caller's tenant, with the tenant filter on its reads and Tenancy's save check on its writes, as `ScopeToTenant(row => row.TenantId)` does. The context writes no line for it.

**Remarks**

The property is of the application's tenant id, never nullable, since a row of no tenant is kept to none. A class has one, on the root of a hierarchy the context stores. On a type the context owns it marks nothing, since an owned row is kept to its tenant through its owner. A model that breaks one of these is refused while it is built.

A context that calls `ScopeToTenant` on the class keeps that mapping instead, for a tenant held in another property or a column of its own. Without Tenancy's Entity Framework package in the application, a model with the marker is refused while it is built.

The marker is in a package of its own, with no Entity Framework and nothing else of Tenancy's. A domain project that sees only Tenancy's ids references this package. Tenancy's own package references it, so a project with Tenancy has the marker as well.

### `OfTenantConvention`

```csharp
public sealed class OfTenantConvention : IModelFinalizingConvention, IConvention
```

Namespace `DTS.Tenancy.EntityFramework`.

Keeps every class whose tenant is marked [`OfTenantAttribute`](#oftenantattribute) to the current Tenancy user's tenant, as [`TenancyModelBuilderExtensions.ScopeToTenant<TEntity, TTenantId>`](#scopetotenantentitytypebuildertentity-expressionfunctentity-ttenantid) keeps a class it is called on: the tenant filter on its reads, and Tenancy's save check on its writes. A context needs no line for it:

```csharp
[AggregateRoot<ProjectId>]
public sealed partial class Project
{
    [OfTenant] public TenantId TenantId { get; private set; }
}

// In the context: nothing for the tenant.
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    => configurationBuilder.AddDDDToolkitConventions();
```

The marker names this convention, and `AddDDDToolkitConventions()` runs it in every model that maps a class with the marker, when the model is finalized. It gives the class what `ScopeToTenant(row => row.TenantId)` gives: the named filter [`TenancyQueryFilter.Name`](#tenancyqueryfilter) next to the class's other named filters, the property for the save check, which `UseDDDToolkit` adds, and the property fixed once the row is there. A class the context keeps to a tenant itself, with `ScopeToTenant`, keeps that mapping: the context's call wins.

The marked property is of the application's tenant id, never nullable, and a class has one. It sits on the root of a hierarchy the context stores, since a filter is the root's. A type the context owns is kept through its owner, so a marker on it maps nothing. A model that breaks one of these is refused while it is built, naming the class.

| Member | Summary |
|---|---|
| [`ProcessModelFinalizing(IConventionModelBuilder, IConventionContext<IConventionModelBuilder>)`](#processmodelfinalizingiconventionmodelbuilder-iconventioncontexticonventionmodelbuilder) | Called when a model is being finalized. |

#### `ProcessModelFinalizing(IConventionModelBuilder, IConventionContext<IConventionModelBuilder>)`

```csharp
public void ProcessModelFinalizing(
    IConventionModelBuilder modelBuilder,
    IConventionContext<IConventionModelBuilder> context)
```

Called when a model is being finalized.

**Parameters**

- `modelBuilder`: The builder for the model.
- `context`: Additional information associated with convention execution.

### `ModelConventionAttribute`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ModelConventionAttribute : Attribute
```

Namespace `DTS.DDD.Abstractions.Attributes`.

Names the Entity Framework convention that maps what the attribute it marks says. A package declares a marker for domain classes, which reference no Entity Framework, and the convention that maps it in its package for Entity Framework. This attribute joins the two, so a context maps the marked classes without a line per class:

```csharp
[AttributeUsage(AttributeTargets.Property)]
[ModelConvention("Billing.EntityFramework.BilledToConvention, Billing.EntityFramework")]
public sealed class BilledToAttribute : Attribute;
```

`AddDDDToolkitConventions()` runs the convention in every model that maps a class with the marker, on the class or on one of its properties. It runs once per model, when the model is finalized, and finds the marked classes itself. What a context configures by hand in `OnModelCreating` is there by then, so the convention can leave a class the context mapped itself as it is.

A marker may be generic, as a template attribute is: `[ModelConvention]` on its definition counts for every class declared with it. The conventions are found from the classes a model maps and from nothing registered, so `dotnet ef` builds the model the application runs with.

**Remarks**

The convention is named by its assembly-qualified name, because the marker's assembly does not reference the convention's. It has a public constructor that takes nothing, and it implements Entity Framework's `IModelFinalizingConvention`. The class itself may be internal to its package, since the toolkit makes it by its name. A model with a marked class is refused while it is built when the convention's assembly is not in the application, with a message that names the assembly to reference.

| Member | Summary |
|---|---|
| [`ModelConventionAttribute(string)`](#modelconventionattributestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Convention { get; }` | The convention's assembly-qualified name. |

#### `ModelConventionAttribute(string)`

```csharp
public ModelConventionAttribute(string convention)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `convention`: The convention's assembly-qualified name, as `"Namespace.Convention, Assembly"`.

**Remarks**

The convention is named by its assembly-qualified name, because the marker's assembly does not reference the convention's. It has a public constructor that takes nothing, and it implements Entity Framework's `IModelFinalizingConvention`. The class itself may be internal to its package, since the toolkit makes it by its name. A model with a marked class is refused while it is built when the convention's assembly is not in the application, with a message that names the assembly to reference.

### `TenancyModelBuilderExtensions`

```csharp
public static class TenancyModelBuilderExtensions
```

Namespace `DTS.Tenancy.EntityFramework`.

Maps Tenancy into an Entity Framework model: its tables into the context the application keeps Tenancy in, its read model into every other context that asks Tenancy inside its own queries, as views over those tables or as Tenancy's read functions, and the tenant filter onto any entity of any module that belongs to a tenant.

| Member | Summary |
|---|---|
| [`AddTenancy(ModelBuilder, TenancyTableNames?, DatabaseFacade?)`](#addtenancymodelbuilder-tenancytablenames-databasefacade) | Maps Tenancy's tables, closed over the application's classes and ids, into the context's default schema: the tenants, organizations with their units, seats with their placements and grants, roles, the stored rights, the closure of each organization's tree and the tenants' access revisions, plus the read model's views over them. |
| [`AddTenancyInvitations(ModelBuilder, TenancyTableNames?)`](#addtenancyinvitationsmodelbuilder-tenancytablenames) | Maps invitations into the context that maps Tenancy's tables, for an application that invites people into a tenant: the invitations, closed over the application's invitation class, and next to them the digests of their tokens, in a table of its own. |
| [`AddTenancyDomains(ModelBuilder, TenancyTableNames?, DatabaseFacade?)`](#addtenancydomainsmodelbuilder-tenancytablenames-databasefacade) | Maps the tenants' domains, for an application that declares a domain class with `[TenantDomainAggregate<TTenantDomainId>]`. |
| [`AddTenancyJoinRequests(ModelBuilder, TenancyTableNames?, DatabaseFacade?)`](#addtenancyjoinrequestsmodelbuilder-tenancytablenames-databasefacade) | Maps the requests to join a tenant through a verified domain, for an application that declares a join request class with `[JoinRequestAggregate<TJoinRequestId>]`. |
| [`AddTenancyReadModel(ModelBuilder, string?, TenancyTableNames?)`](#addtenancyreadmodelmodelbuilder-string-tenancytablenames) | Maps Tenancy's read model into a context that is not Tenancy's own, so its queries can ask Tenancy inside them: `db.Tenancy().UnitsWhereIHold(permission)` becomes a subquery of the module's own query, one statement and one round trip. |
| [`AddTenancyReadFunctions(ModelBuilder, string?)`](#addtenancyreadfunctionsmodelbuilder-string) | Maps Tenancy's read model into a context that is not Tenancy's own as Tenancy's read functions, which a package for one database writes into it (`DTS.Tenancy.Postgres` does): the six rows the access questions read, each from the function of its name ([`TenancyFunctionNames`](#tenancyfunctionnames)) in `schema`, under the column names that function answers. |
| [`ScopeToTenant(EntityTypeBuilder<TEntity>, Expression<Func<TEntity, TTenantId>>)`](#scopetotenantentitytypebuildertentity-expressionfunctentity-ttenantid) | Keeps an entity of any module to the current Tenancy user's tenant. |

#### `AddTenancy(ModelBuilder, TenancyTableNames?, DatabaseFacade?)`

```csharp
public static ModelBuilder AddTenancy<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>(
    this ModelBuilder modelBuilder,
    TenancyTableNames? tables = null,
    DatabaseFacade? database = null)
    where TTenant : TenantAggregate<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TOrganization : OrganizationAggregate<TTenantId, TUnit, TUnitId>
    where TUnit : OrganizationUnitEntity<TUnitId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeat : SeatAggregate<TSeatId, TTenantId, TUnitId, TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Maps Tenancy's tables, closed over the application's classes and ids, into the context's default schema: the tenants, organizations with their units, seats with their placements and grants, roles, the stored rights, the closure of each organization's tree and the tenants' access revisions, plus the read model's views over them. Call it from `OnModelCreating` of the context Tenancy lives in:

```csharp
modelBuilder.HasDefaultSchema("tenancy");
modelBuilder.AddTenancy();
```

The call without type arguments is generated into the project that declares the classes, closed over them (`TemplateRegistrationAttribute`), or into a project of the same `[assembly: Module]` that declares none, such as the module's infrastructure project, where the context is, next to a domain project without Entity Framework. This is the method it calls, and it can be called as well: `modelBuilder.AddTenancy<ShopTenant, TenantId, ShopOrganization, ShopUnit, OrganizationUnitId, ShopSeat, SeatId, ShopRole, RoleId>()` is the same model.

The fields, entities and rules the application adds to its classes are mapped by the toolkit's conventions, as on any aggregate; the ids by the application's generated converters. Register those and `AddDDDToolkitConventions()` in `ConfigureConventions`.

Every table that has a tenant gets the tenant filter ([`TenancyQueryFilter`](#tenancyqueryfilter)), and the save check, which `UseDDDToolkit` adds, reads the tenant of every row written to them.

The views of the read model carry access facts only, here as in a module's model: ids, permissions, periods, statuses, a unit's parent, and a role's starter role and permissions. What a seat, a unit or a role is called is read from the tables themselves, by the services' reads, which answer names by id.

Pass the context's `Database` as well, `modelBuilder.AddTenancy(database: Database)`, and two rules the aggregates keep are kept by the database too, with filtered unique indexes in the provider's SQL: a tenant's organization has a single root, and a seat a single primary placement. They catch a write that goes past the aggregates, such as SQL of your own. Postgres, SQLite and SQL Server get them; another provider gets neither. Adding them to an existing database is a migration of your own, like any change to the model. A host that keeps Tenancy on Postgres under row level security (`DTS.Tenancy.Postgres`) needs the first: its start-up check refuses a database without the unique index on a tenant's root.

Every column, key and other index is named as the context names everything else, by Entity Framework or by a naming convention on its options. The condition of each filtered index reads its column by the name the model has for it when this is called, which a convention has given by then; a column of Tenancy's that the application names by hand, it names before this call.

**Parameters**

- `modelBuilder`: The model being built.
- `tables`: The names of the tables, and of the two filtered indexes; [`TenancyTableNames.Default`](#tenancytablenames) when not given.
- `database`: The context's `Database`, read for its provider's name only; without it, no filtered indexes.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` is null.

#### `AddTenancyInvitations(ModelBuilder, TenancyTableNames?)`

```csharp
public static ModelBuilder AddTenancyInvitations<TInvitation, TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>(
    this ModelBuilder modelBuilder,
    TenancyTableNames? tables = null)
    where TInvitation : InvitationAggregate<TInvitationId, TTenantId, TUnitId, TRoleId, TSeatId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Maps invitations into the context that maps Tenancy's tables, for an application that invites people into a tenant: the invitations, closed over the application's invitation class, and next to them the digests of their tokens, in a table of its own. Call it after `AddTenancy`, with the application's invitation class and its id:

```csharp
modelBuilder.AddTenancy(database: Database);
modelBuilder.AddTenancyInvitations<ShopInvitation, InvitationId>();
```

That call is the one generated into the project that declares Tenancy's classes, closed over the tenant, unit, role and seat ids (`TemplateRegistrationAttribute`), or into a project of the same `[assembly: Module]` that declares none. The invitation class and its id are named in the call, since an application may have none: one that never calls it has no invitations and no tables for them.

The digest of an invitation's token is kept apart from the invitation, so that listing invitations never reads it. On Postgres, `DTS.Tenancy.Postgres` lets no caller read that table: a token is found through a function that answers which invitation a digest is for, and nothing else.

Both tables get the tenant filter and the save check, as Tenancy's others do. The fields the application adds to its invitation class are mapped by the toolkit's conventions, as on any aggregate. Adding the tables to an existing database is a migration of your own.

**Parameters**

- `modelBuilder`: The model being built.
- `tables`: The names of the tables. Pass the names that `AddTenancy` got. The default is [`TenancyTableNames.Default`](#tenancytablenames).

**Type parameters**

- `TInvitation`: The application's invitation class, declared with `[InvitationAggregate<TInvitationId>]`.
- `TInvitationId`: The application's invitation id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.
- `TSeatId`: The application's seat id.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` is null.

#### `AddTenancyDomains(ModelBuilder, TenancyTableNames?, DatabaseFacade?)`

```csharp
public static ModelBuilder AddTenancyDomains<TTenantDomain, TTenantDomainId, TTenantId, TUnitId>(
    this ModelBuilder modelBuilder,
    TenancyTableNames? tables = null,
    DatabaseFacade? database = null)
    where TTenantDomain : TenantDomainAggregate<TTenantDomainId, TTenantId, TUnitId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
```

Maps the tenants' domains, for an application that declares a domain class with `[TenantDomainAggregate<TTenantDomainId>]`. Call it after [`AddTenancy<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancymodelbuilder-tenancytablenames-databasefacade), in the same model, with the same table names, and add the migration that makes the table.

```csharp
modelBuilder.AddTenancyDomains<TenantDomain, TenantDomainId>(database: Database);
```

**Parameters**

- `modelBuilder`: The model being built.
- `tables`: The names of the tables. Pass the names that `AddTenancy` got. The default is [`TenancyTableNames.Default`](#tenancytablenames).
- `database`: The context's database. With `database`, the model gets the unique index on verified domains and the three check constraints in the SQL of the provider. Without `database`, only the aggregate checks those rules.

**Type parameters**

- `TTenantDomain`: The application's domain class.
- `TTenantDomainId`: The application's domain id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` is null.

#### `AddTenancyJoinRequests(ModelBuilder, TenancyTableNames?, DatabaseFacade?)`

```csharp
public static ModelBuilder AddTenancyJoinRequests<TJoinRequest, TJoinRequestId, TTenantId, TUnitId, TSeatId, TRoleId, TTenantDomainId>(
    this ModelBuilder modelBuilder,
    TenancyTableNames? tables = null,
    DatabaseFacade? database = null)
    where TJoinRequest : JoinRequestAggregate<TJoinRequestId, TTenantId, TUnitId, TSeatId, TTenantDomainId>
    where TJoinRequestId : struct, IEntityId, IEquatable<TJoinRequestId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TTenantDomainId : struct, IEntityId, IEquatable<TTenantDomainId>
```

Maps the requests to join a tenant through a verified domain, for an application that declares a join request class with `[JoinRequestAggregate<TJoinRequestId>]`. Call this method after [`AddTenancy<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancymodelbuilder-tenancytablenames-databasefacade) and `AddTenancyDomains`, in the same model, with the same table names, and add the migration that makes the table.

```csharp
modelBuilder.AddTenancyJoinRequests(database: Database);
```

The generator writes this call into the project that declares the Tenancy classes, closed over those classes.

**Parameters**

- `modelBuilder`: The model being built.
- `tables`: The names of the tables. Pass the names that `AddTenancy` got. The default is [`TenancyTableNames.Default`](#tenancytablenames).
- `database`: The context's database. With `database`, the model gets the unique index on pending requests in the SQL of the provider. Without `database`, only the service refuses a second pending request.

**Type parameters**

- `TJoinRequest`: The application's join request class.
- `TJoinRequestId`: The application's join request id.
- `TTenantId`: The application's tenant id.
- `TUnitId`: The application's unit id.
- `TSeatId`: The application's seat id.
- `TRoleId`: The application's role id.
- `TTenantDomainId`: The application's domain id.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` is null.
- `InvalidOperationException`: The model has no seat class yet, because [`AddTenancy<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancymodelbuilder-tenancytablenames-databasefacade) was not called before.

#### `AddTenancyReadModel(ModelBuilder, string?, TenancyTableNames?)`

```csharp
public static ModelBuilder AddTenancyReadModel<TTenantId, TSeatId, TUnitId, TRoleId>(
    this ModelBuilder modelBuilder,
    string? schema = "tenancy",
    TenancyTableNames? tables = null)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Maps Tenancy's read model into a context that is not Tenancy's own, so its queries can ask Tenancy inside them: `db.Tenancy().UnitsWhereIHold(permission)` becomes a subquery of the module's own query, one statement and one round trip. The six rows the access questions read are keyless views over Tenancy's tables, their columns mapped exactly as [`AddTenancy<TTenant, TTenantId, TOrganization, TUnit, TUnitId, TSeat, TSeatId, TRole, TRoleId>`](#addtenancymodelbuilder-tenancytablenames-databasefacade) maps them. Entity Framework creates no views, so this context's migrations never touch Tenancy's tables.

```csharp
modelBuilder.AddTenancyReadModel<TenantId, SeatId, OrganizationUnitId, RoleId>();
modelBuilder.Entity<Project>().ScopeToTenant(project => project.TenantId);
```

The rows are access facts: ids, permissions, periods, statuses, a unit's parent, and a role's starter role and permissions. None has a name, so a module that maps them cannot show what a seat, a unit or a role is called: it answers ids, and whoever shows them asks Tenancy's services for the names, by id. [`TenancyModel.ReadsBeyondAccessFacts`](#readsbeyondaccessfactsireadonlymodel-string-tenancytablenames) finds a module's model that maps more of Tenancy's than these rows.

It needs Tenancy's tables in the same database: one database with a schema per module, or one SQLite file. Where they are apart, ask Tenancy's own context first and pass the answer in as a list.

A module that sees only the application's ids, as above, writes them: nothing it sees says which of its ids are Tenancy's. Where the classes are visible, in the project that declares them or a project of the same module, `modelBuilder.AddTenancyReadModel()` is generated, closed over their four ids (`TemplateRegistrationAttribute`).

Where the database keeps the rights itself and shows a seat only its own ([`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions), as on Postgres with `DTS.Tenancy.Postgres`), a module reads no table of Tenancy's: map [`AddTenancyReadFunctions<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancyreadfunctionsmodelbuilder-string) there instead. The questions refuse a context of a module that maps these views on such a database.

**Parameters**

- `modelBuilder`: The consumer's model being built.
- `schema`: The schema Tenancy's tables are in, or `null` for this model's default schema.
- `tables`: The tables' names, the same as Tenancy's context was given; [`TenancyTableNames.Default`](#tenancytablenames) when not given.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` is null.

#### `AddTenancyReadFunctions(ModelBuilder, string?)`

```csharp
public static ModelBuilder AddTenancyReadFunctions<TTenantId, TSeatId, TUnitId, TRoleId>(
    this ModelBuilder modelBuilder,
    string? schema = "tenancy")
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Maps Tenancy's read model into a context that is not Tenancy's own as Tenancy's read functions, which a package for one database writes into it (`DTS.Tenancy.Postgres` does): the six rows the access questions read, each from the function of its name ([`TenancyFunctionNames`](#tenancyfunctionnames)) in `schema`, under the column names that function answers. The module's model then names no table of Tenancy's, only functions, which are what Tenancy offers other modules; and `db.Tenancy()` works exactly as over the views of [`AddTenancyReadModel<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancyreadmodelmodelbuilder-string-tenancytablenames): a question is a subquery of the module's own query, one statement and one round trip.

```csharp
if (Database.IsNpgsql())
{
    modelBuilder.AddTenancyReadFunctions<TenantId, SeatId, OrganizationUnitId, RoleId>("tenancy");
}
else
{
    modelBuilder.AddTenancyReadModel<TenantId, SeatId, OrganizationUnitId, RoleId>("tenancy");
}
```

The functions run as their caller, so the database decides their rows as it decides the tables': a seat is answered its own rights and the rest of its tenant, system work in a tenant all of that tenant. Every row keeps the tenant filter here as well. Entity Framework creates no functions, so this context's migrations never touch them, and Tenancy's own naming of its tables and columns, and how it stores a status, never reach this model: the functions answer under names and values of their own.

As with the views, the rows are access facts and none has a name: the functions answer no column a seat, a unit or a role is called by, and names are asked of Tenancy's services, by id.

Use it where the database keeps the rights ([`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions)); on a database without such functions, SQLite among them, map [`AddTenancyReadModel<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancyreadmodelmodelbuilder-string-tenancytablenames). A context's model is built once for the database it runs on, so choosing between the two in `OnModelCreating` by the provider, as above, is safe for a context taken from a pool as well.

As for the views, a module that sees only the ids writes them, and where the classes are visible `modelBuilder.AddTenancyReadFunctions()` is generated, closed over their four ids.

**Parameters**

- `modelBuilder`: The consumer's model being built.
- `schema`: The schema Tenancy's functions are in, that of the context that maps Tenancy's tables; `null` for this model's default schema.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` is null.

#### `ScopeToTenant(EntityTypeBuilder<TEntity>, Expression<Func<TEntity, TTenantId>>)`

```csharp
public static EntityTypeBuilder<TEntity> ScopeToTenant<TEntity, TTenantId>(
    this EntityTypeBuilder<TEntity> entity,
    Expression<Func<TEntity, TTenantId>> tenant)
    where TEntity : class
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

Keeps an entity of any module to the current Tenancy user's tenant. It adds the tenant filter, a named query filter that sits next to the entity's other named filters rather than replacing them, and marks the entity for Tenancy's save check, which `UseDDDToolkit` adds: a row of another tenant is refused before anything is written, whoever loaded or made it.

The tenant of a row is fixed once the row is there (`IsFixedAfterInsert`): a save that changed it is refused, by the save check first, and where privileges are written from the policies its column is left out of `UPDATE`.

Owned types are kept through their owner: scope the owner. The context must have the save check, which `UseDDDToolkit` adds (`UseTenancy` after `UseDDDToolkitCore`), and [`TenancyChecks.EnsureWired`](#ensurewireddbcontext) checks it.

A class whose tenant is marked `[OfTenant]` in the domain needs no call: [`OfTenantConvention`](#oftenantconvention), which `AddDDDToolkitConventions()` runs, gives it the same. Call this for a class without the marker, or for a tenant the context holds elsewhere than in the marked property: the call wins over the marker.

**Parameters**

- `entity`: The entity's builder.
- `tenant`: The property that holds the entity's tenant, as `entity => entity.TenantId`.

**Type parameters**

- `TEntity`: The entity.
- `TTenantId`: The application's tenant id.

**Returns**: The entity's builder, for further calls.

**Exceptions**

- `ArgumentNullException`: `entity` or `tenant` is null.
- `ArgumentException`: `tenant` is not a property of the entity.

**Example**

A table the module maps by hand, whose class has no `[OfTenant]` and keeps its tenant in `CompanyId`, a property of the application's tenant id:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<ImportedTimesheet>().ScopeToTenant(sheet => sheet.CompanyId);
}
```

### `TenancyTableNames`

```csharp
public sealed record TenancyTableNames
```

Namespace `DTS.Tenancy.EntityFramework`.

The names of Tenancy's tables. The tables live in the default schema of the context that maps them.

A module that reads them through `AddTenancyReadModel` maps views over the same names, so an application that renames a table passes the same names there too; a view over a name nobody created fails on its first query rather than reading something else.

The tables are named here, and the two indexes `AddTenancy` names itself ([`RootIndex`](#tenancytablenames) and [`PrimaryIndex`](#tenancytablenames)). Every column, key and other index is named as the context names everything else, by Entity Framework or by a naming convention the context uses, and every SQL statement Tenancy writes reads those names from the model.

| Member | Summary |
|---|---|
| [`TenancyTableNames(string, string, string, string, string, string, string, string, string, string, string, string, string, string, string)`](#tenancytablenamesstring-string-string-string-string-string-string-string-string-string-string-string-string-string-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Tenants { get; init; }` | The tenants. |
| `string Organizations { get; init; }` | Each tenant's organization. |
| `string Units { get; init; }` | The organizations' units. |
| `string UnitPaths { get; init; }` | The closure of each organization's tree. |
| `string Seats { get; init; }` | The seats. |
| `string Placements { get; init; }` | Where each seat is placed. |
| `string Grants { get; init; }` | The roles each placement grants. |
| `string Rights { get; init; }` | The view of the permissions each seat holds where: the grants joined with the role permissions. Only the Postgres contribution makes it. |
| `string Roles { get; init; }` | The roles. |
| `string AccessRevisions { get; init; }` | One row per tenant that every change of rights takes first. |
| `string Invitations { get; init; }` | The invitations, in a context that maps them with `AddTenancyInvitations`. |
| `string InvitationDigests { get; init; }` | The digests of the invitations' tokens, kept apart from the invitations. |
| `string TenantDomains { get; init; }` | The tenants' domains, in a context that maps them with `AddTenancyDomains`. |
| `string RolePermissions { get; init; }` | The live permissions of each role, one row per role and permission. |
| `string JoinRequests { get; init; }` | The requests to join a tenant, in a context that maps them with `AddTenancyJoinRequests`. |
| `static TenancyTableNames Default { get; }` | The names every call uses when it is given none. |
| `string? RootIndex { get; init; }` | The unique index that keeps a tenant's organization to a single root, which `AddTenancy` makes when it is given the context's database. Named after the units' table when not given: `IX_OrganizationUnits_TenantId_WhereRoot`. It is on the same column as the plain index on a unit's tenant, so it has a name of its own, which a naming convention leaves as it is. |
| `string? PrimaryIndex { get; init; }` | The unique index that keeps a seat to a single primary placement, made with [`RootIndex`](#tenancytablenames). Named after the placements' table when not given: `IX_SeatPlacements_SeatId_WherePrimary`. |
| `string? VerifiedDomainIndex { get; init; }` | The unique index that allows one verified row per domain, which `AddTenancyDomains` makes when it is given the context's database. Named after the domains' table when not given: `IX_TenantDomains_Domain_WhereVerified`. |
| `string? SsoNeedsVerificationCheck { get; init; }` | The check constraint that allows SSO only on a verified domain. Named after the domains' table when not given: `CK_TenantDomains_SsoNeedsVerification`. |
| `string? LastCheckCheck { get; init; }` | The check constraint that keeps the time and the result of a domain's last check both set or both empty. Named after the domains' table when not given: `CK_TenantDomains_LastCheck`. |
| `string? JoinTargetCheck { get; init; }` | The check constraint that keeps the unit and the role of a domain's join policy both empty, or both set on a verified domain. When not given, the name follows the domains' table, for example `CK_TenantDomains_JoinTarget`. |
| `string? PendingJoinRequestIndex { get; init; }` | The name of the unique index that allows a person one pending request per tenant. `AddTenancyJoinRequests` makes the index when the caller passes the context's database. Without a name, the index is named after the table of the requests, for example `IX_JoinRequests_TenantId_IdentityId_WherePending`. |
| [`SnakeCase`](#snakecase) | The names of the tables, the four indexes and the three check constraints in snake\_case, for a context whose columns get snake\_case names from a naming convention, such as `UseSnakeCaseNamingConvention()`. |

#### `TenancyTableNames(string, string, string, string, string, string, string, string, string, string, string, string, string, string, string)`

```csharp
public TenancyTableNames(
    string Tenants = "Tenants",
    string Organizations = "Organizations",
    string Units = "OrganizationUnits",
    string UnitPaths = "OrganizationUnitPaths",
    string Seats = "Seats",
    string Placements = "SeatPlacements",
    string Grants = "SeatRoleGrants",
    string Rights = "SeatRights",
    string Roles = "Roles",
    string AccessRevisions = "TenancyAccessRevisions",
    string Invitations = "Invitations",
    string InvitationDigests = "InvitationDigests",
    string TenantDomains = "TenantDomains",
    string RolePermissions = "RolePermissions",
    string JoinRequests = "JoinRequests")
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Tenants`: The tenants.
- `Organizations`: Each tenant's organization.
- `Units`: The organizations' units.
- `UnitPaths`: The closure of each organization's tree.
- `Seats`: The seats.
- `Placements`: Where each seat is placed.
- `Grants`: The roles each placement grants.
- `Rights`: The view of the permissions each seat holds where: the grants joined with the role permissions. Only the Postgres contribution makes it.
- `Roles`: The roles.
- `AccessRevisions`: One row per tenant that every change of rights takes first.
- `Invitations`: The invitations, in a context that maps them with `AddTenancyInvitations`.
- `InvitationDigests`: The digests of the invitations' tokens, kept apart from the invitations.
- `TenantDomains`: The tenants' domains, in a context that maps them with `AddTenancyDomains`.
- `RolePermissions`: The live permissions of each role, one row per role and permission.
- `JoinRequests`: The requests to join a tenant, in a context that maps them with `AddTenancyJoinRequests`.

#### `SnakeCase`

```csharp
public static TenancyTableNames SnakeCase { get; }
```

The names of the tables, the four indexes and the three check constraints in snake\_case, for a context whose columns get snake\_case names from a naming convention, such as `UseSnakeCaseNamingConvention()`. A naming convention renames only the names that the model leaves open. `AddTenancy` sets the names of these tables, indexes and check constraints, so `SnakeCase` lists them:

```csharp
modelBuilder.AddTenancy(TenancyTableNames.SnakeCase, Database);
```

### `SupportSessionColumns`

```csharp
public static class SupportSessionColumns
```

Namespace `DTS.Tenancy.EntityFramework`.

The names of the properties of a support session and its consent. The entity type with [`TenancyModel.SupportSessionAnnotation`](#tenancymodel) is the session. The owner of the session is the consent. `DTS.Tenancy.SupportAccess.EntityFramework` maps classes with these properties.

| Member | Summary |
|---|---|
| `OperatorIdentity = "OperatorIdentity"` | The session has this property. The value is the identity of the operator. |
| `EndedAt = "EndedAt"` | The session has this property. The value is the time when the session was ended, or `null`. |
| `ExpiresAt = "ExpiresAt"` | The session and the consent have this property. The value is the time when the row expires. |
| `TenantId = "TenantId"` | The consent has this property. The value is the id of the tenant. |
| `SeatId = "SeatId"` | The consent has this property. The value is the id of the seat that gave the consent. |
| `RevokedAt = "RevokedAt"` | The consent has this property. The value is the time when a seat revoked the consent, or `null`. |

### `TenancyAccessRevision<TTenantId>`

```csharp
public sealed class TenancyAccessRevision<TTenantId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

Namespace `DTS.Tenancy.EntityFramework`.

One row per tenant that every change of rights in it reads and bumps, before it checks anything. Its [`Revision`](#tenancyaccessrevisionttenantid) is a concurrency token, so of two changes that each decided on what the other was about to change, the second to save fails instead of both being written. The seats, roles and units such a change touches are different rows, and their own versions could not see the conflict.

**Type parameters**

- `TTenantId`: The application's tenant id.

| Member | Summary |
|---|---|
| `TTenantId TenantId { get; set; }` | The tenant. |
| `long Revision { get; set; }` | How many changes of rights the tenant has saved. |

### `TenancyModel`

```csharp
public static class TenancyModel
```

Namespace `DTS.Tenancy.EntityFramework`.

What a model built with `AddTenancy`, `AddTenancyReadModel`, `AddTenancyReadFunctions`, `ScopeToTenant` and `[OfTenant]` says about tenancy, for a package that works from the model, such as one that writes database policies: which entity types are Tenancy's own tables, which property holds the tenant of an entity type kept to one, whether the model reads Tenancy through its functions, whether a module's model reads more of Tenancy's than the access facts of its read model, which entity types keep who changed their rows, and where Tenancy's access history is.

| Member | Summary |
|---|---|
| `ReadFunctionsAnnotation = "DDDToolkit:Tenancy:ReadFunctions"` | The annotation `AddTenancyReadFunctions` puts on a model: its read model is read from Tenancy's functions, and names no table of Tenancy's. [`ReadsThroughFunctions`](#readsthroughfunctionsireadonlymodel) answers it. |
| `SupportSessionAnnotation = "DDDToolkit:Tenancy:SupportSession"` | The annotation on the entity type of the support sessions. The owner of the entity type is the consent. The SQL of `current_seat()` reads the properties of [`SupportSessionColumns`](#supportsessioncolumns) on both. |
| [`ReadsThroughFunctions(IReadOnlyModel)`](#readsthroughfunctionsireadonlymodel) | Whether `model` reads Tenancy through its functions: its read model was mapped with `AddTenancyReadFunctions`, so each row the access questions read comes from the function of [`TenancyFunctionNames`](#tenancyfunctionnames) that answers it, and the model maps no table or view of Tenancy's. |
| [`ReadsBeyondAccessFacts(IReadOnlyModel, string?, TenancyTableNames?)`](#readsbeyondaccessfactsireadonlymodel-string-tenancytablenames) | What a module's model reads of Tenancy's beyond the access facts, as one sentence per finding; empty when it reads nothing more. |
| [`TableOf(IEntityType)`](#tableofientitytype) | Which of Tenancy's tables `entityType` is: one of the package's classes, or the application's class declared with its template, mapped to a table. |
| [`RecordsWhoChanged(IReadOnlyEntityType)`](#recordswhochangedireadonlyentitytype) | Whether `entityType` keeps who wrote its row first and who changed it last, in the columns of [`TenancyAttribution`](#tenancyattribution). |
| [`EventLogOf(IModel)`](#eventlogofimodel) | Tenancy's access history in `model`, the log `AddTenancyEventLogTable` maps, with whether its table lets a row go once it is old enough; `null` for a model without one. |
| [`TenantPropertyOf(IEntityType)`](#tenantpropertyofientitytype) | The property that holds the tenant of `entityType`, as `ScopeToTenant`, `[OfTenant]` or `AddTenancy` marked it: the property the tenant filter reads and the save check checks. |

#### `ReadsThroughFunctions(IReadOnlyModel)`

```csharp
public static bool ReadsThroughFunctions(IReadOnlyModel model)
```

Whether `model` reads Tenancy through its functions: its read model was mapped with `AddTenancyReadFunctions`, so each row the access questions read comes from the function of [`TenancyFunctionNames`](#tenancyfunctionnames) that answers it, and the model maps no table or view of Tenancy's.

**Exceptions**

- `ArgumentNullException`: `model` is null.

#### `ReadsBeyondAccessFacts(IReadOnlyModel, string?, TenancyTableNames?)`

```csharp
public static IReadOnlyList<string> ReadsBeyondAccessFacts(
    IReadOnlyModel model,
    string? schema = "tenancy",
    TenancyTableNames? tables = null)
```

What a module's model reads of Tenancy's beyond the access facts, as one sentence per finding; empty when it reads nothing more. Two things are found: an entity type that is not one of this package's rows and is mapped onto a table or view of Tenancy's (`tables` in `schema`) or onto one of its functions ([`TenancyFunctionNames`](#tenancyfunctionnames)); and a property on one of this package's rows that the package did not give it, a shadow property included. A model that maps Tenancy's own aggregates is Tenancy's and is not judged. SQL written by hand is not a mapping and is not seen.

The rows of the read model carry what an access rule reads and no text that is shown to people, so a module whose model passes cannot show what a seat, a unit or a role is called from its own queries: it answers ids, and the names are for Tenancy's services to answer. Assert it in a test over every module's model, built for each database the application runs on:

```csharp
TenancyModel.ReadsBeyondAccessFacts(projectsContext.Model).Should().BeEmpty();
```

It judges the shape of a mapping, and is no lock on the database: what a caller may read there is the policies' to decide. Names are compared ignoring case, as some databases do. A database without schemas, SQLite among them, finds a table by its name alone, so a type mapped there under one of Tenancy's names reads Tenancy's table whichever schema its mapping names, and a check that is given Tenancy's schema does not find it. For the model built for such a database, ask once more for each schema the model names; `null` asks under the model's default schema, which is where a type mapped with no schema is.

**Parameters**

- `model`: The module's model.
- `schema`: The schema Tenancy's tables and functions are in, or `null` for this model's default schema.
- `tables`: The tables' names, the same as Tenancy's context was given; [`TenancyTableNames.Default`](#tenancytablenames) when not given.

**Exceptions**

- `ArgumentNullException`: `model` is null.

#### `TableOf(IEntityType)`

```csharp
public static TenancyTable? TableOf(IEntityType entityType)
```

Which of Tenancy's tables `entityType` is: one of the package's classes, or the application's class declared with its template, mapped to a table. `null` for any other entity type, an entity of the application's own on a Tenancy class included, and for the rows a consumer's read model maps as views over Tenancy's tables or reads from its functions.

**Exceptions**

- `ArgumentNullException`: `entityType` is null.

#### `RecordsWhoChanged(IReadOnlyEntityType)`

```csharp
public static bool RecordsWhoChanged(IReadOnlyEntityType entityType)
```

Whether `entityType` keeps who wrote its row first and who changed it last, in the columns of [`TenancyAttribution`](#tenancyattribution). The method returns `true` when the class of `entityType`, or the class of a type it derives from, is marked [`RecordsWhoChangedAttribute<TSeatId>`](#recordswhochangedattributetseatid).

**Exceptions**

- `ArgumentNullException`: `entityType` is null.

#### `EventLogOf(IModel)`

```csharp
public static (IEntityType Log, bool LetsRowsGo)? EventLogOf(IModel model)
```

Tenancy's access history in `model`, the log `AddTenancyEventLogTable` maps, with whether its table lets a row go once it is old enough; `null` for a model without one. The row's tenant is its property [`TenancyEventLogTable.TenantId`](#tenancyeventlogtable).

**Exceptions**

- `ArgumentNullException`: `model` is null.

#### `TenantPropertyOf(IEntityType)`

```csharp
public static IProperty? TenantPropertyOf(IEntityType entityType)
```

The property that holds the tenant of `entityType`, as `ScopeToTenant`, `[OfTenant]` or `AddTenancy` marked it: the property the tenant filter reads and the save check checks. For a type derived in a hierarchy, its root's. `null` for an entity type not kept to a tenant, such as an owned type, which is kept through its owner.

**Exceptions**

- `ArgumentNullException`: `entityType` is null.

### `TenancyQueryFilter`

```csharp
public static class TenancyQueryFilter
```

Namespace `DTS.Tenancy.EntityFramework`.

The query filter that keeps every read of a tenant's rows to the current Tenancy user's tenant. It matches the rows of the tenant a seat or system work in a tenant acts in, and nothing for nobody and for system work outside any tenant.

It is a named filter, so an application's own filter on the same entity, a soft delete say, is another named filter and both apply. A read that must look across tenants for the application, as finding a person's seats does, skips it with [`IgnoreTenantFilter<TEntity>`](#ignoretenantfilteriqueryabletentity), which leaves every other filter in place. Tenancy's own bookkeeping, the rows a save writes and the checks that stand in for a unique index, skips every filter: it must see each row the database holds.

| Member | Summary |
|---|---|
| `Name = "tenancy.current-tenant"` | The filter's name, for `IgnoreQueryFilters`. |
| [`IgnoreTenantFilter(IQueryable<TEntity>)`](#ignoretenantfilteriqueryabletentity) | `query` without the tenant filter, and with every other named filter, a soft delete say: for a read that must look across tenants for the application, as finding a person's seats does. |

#### `IgnoreTenantFilter(IQueryable<TEntity>)`

```csharp
public static IQueryable<TEntity> IgnoreTenantFilter<TEntity>(this IQueryable<TEntity> query)
    where TEntity : class
```

`query` without the tenant filter, and with every other named filter, a soft delete say: for a read that must look across tenants for the application, as finding a person's seats does.

It passes one array for every call. So Entity Framework finds the compiled query in its cache, from 10.0.0 on, and allocates no copy of the keys.

**Parameters**

- `query`: The query to read past the tenant filter.

**Type parameters**

- `TEntity`: The entity the query reads.

**Returns**: The query, without the tenant filter.

### `TenancyTable`

```csharp
public enum TenancyTable
```

Namespace `DTS.Tenancy.EntityFramework`.

Tenancy's own tables, as [TenancyModel.TableOf](#tableofientitytype) names them.

| Member | Summary |
|---|---|
| `Tenant = 0` | The tenants. |
| `Organization = 1` | Each tenant's organization. |
| `Unit = 2` | The organizations' units. |
| `UnitPath = 3` | The closure of each organization's tree. |
| `Seat = 4` | The seats. |
| `Placement = 5` | Where each seat is placed. |
| `Grant = 6` | The roles each placement grants. |
| `RolePermission = 7` | The live permissions of each role, one row per role and permission. |
| `Role = 8` | The roles. |
| `AccessRevision = 9` | One row per tenant that every change of rights takes first. |
| `Invitation = 10` | The invitations into a tenant, in a model that maps them with `AddTenancyInvitations`. |
| `InvitationDigest = 11` | The digests of the invitations' tokens, kept apart from the invitations. |
| `TenantDomain = 12` | The domains of a tenant, in a model that maps them with `AddTenancyDomains`. |
| `JoinRequest = 13` | The requests to join a tenant, in a model that maps them with `AddTenancyJoinRequests`. |

### `InOrganizationAttribute`

```csharp
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class InOrganizationAttribute : Attribute
```

Namespace `DTS.Tenancy`.

Marks a kind of seat, a constant of a [`SeatKindsAttribute`](#seatkindsattribute) class, as a kind inside the organization. A seat of this kind is placed in units, holds organization roles there and reads the tenant's structure.

| Member | Summary |
|---|---|
| `bool Default { get; init; }` | Whether a seat added without a kind gets this kind. An application with one kind inside the organization leaves it out, since that kind is the default. An application with several marks exactly one. |

### `OutsideOrganizationAttribute`

```csharp
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class OutsideOrganizationAttribute : Attribute
```

Namespace `DTS.Tenancy`.

Marks a kind of seat, a constant of a [`SeatKindsAttribute`](#seatkindsattribute) class, as a kind outside the organization. A seat of this kind has no placement and no organization role. While the catalogue's `NarrowOutsideSeats` is on, it reads its own seats and its tenant, and no unit, role or other seat of the tenant.

### `RecordsWhoChangedAttribute<TSeatId>`

```csharp
[AttributeUsage(AttributeTargets.Class)]
public sealed class RecordsWhoChangedAttribute<TSeatId> : Attribute
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
```

Namespace `DTS.Tenancy`.

Marks an aggregate root whose row keeps who wrote it first, who changed it last, and when. Tenancy's generator writes two properties into the class, and every save fills them:

```csharp
[AggregateRoot<ProjectId>]
[RecordsWhoChanged<SeatId>]
public sealed partial class Project
{
    [OfTenant] public TenantId TenantId { get; private set; }

    // Written by the generator:
    // public Recorded<SeatId> Created { get; private set; }
    // public Recorded<SeatId> Changed { get; private set; }
}
```

Tenancy's Entity Framework package maps both through `AddDDDToolkitConventions()`, into columns of the row: `CreatedAt`, `CreatedByKind`, `CreatedBySeat`, `CreatedByIdentity`, `CreatedByScope`, and the same five for `Changed`. The context needs no line for `Created` and `Changed`.

**Type parameters**

- `TSeatId`: The application's seat id. A module in another assembly references it through Tenancy's contracts.

**Remarks**

- The class is kept to a tenant, with [`OfTenantAttribute`](#oftenantattribute) or `ScopeToTenant`, because the save reads the actor from the Tenancy user. The first save throws an `InvalidOperationException` when a marked class is not kept to a tenant.
- In a hierarchy stored in one table, mark the class at the root.
- The save sets `Created` and `Changed`. Read `Created` and `Changed` after the save, because a new aggregate has no value in them before its first save.
- `Created` never changes after the first save. `Changed` stays as it is when a save changes only the `Version` of the aggregate, because a row of one of its entities in another table changed.
- When you mark a class that already has a table, add a migration for the new columns.

### `SeatKinds`

```csharp
public static class SeatKinds
```

Namespace `DTS.Tenancy`.

Tenancy's own names for kinds of seat.

| Member | Summary |
|---|---|
| `Member = "member"` | The one kind of an application that declares none: inside the organization, and the default. The catalogue gives every seat this kind when `ApplicationCatalogue.SeatKinds` is left out. |
| `InOrganization = "*in-organization"` | Every kind inside the organization, for a list of kinds such as the one a permission names. No seat has it as its kind: a kind's value starts with a letter. |
| `OutsideOrganization = "*outside-organization"` | Every kind outside the organization, for a list of kinds such as the one a permission names. No seat has it as its kind: a kind's value starts with a letter. |
| `MaxLength = 64` | The longest value a kind may have: what a storage keeps a seat's kind in. |

### `SeatKindsAttribute`

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SeatKindsAttribute : Attribute
```

Namespace `DTS.Tenancy`.

Marks the static partial class that declares the kinds of seat an application's tenants have. Each `public const string` of the class is one kind, marked [`InOrganizationAttribute`](#inorganizationattribute) or [`OutsideOrganizationAttribute`](#outsideorganizationattribute):

```csharp
[SeatKinds]
public static partial class HarborSeatKinds
{
    [InOrganization] public const string Employee = "employee";
    [OutsideOrganization] public const string Contractor = "contractor";
}
```

Tenancy's generator writes `All` into the class: every kind as a [`SeatKind`](#seatkind), in the order the constants are written. The application hands that list to its catalogue: `new ApplicationCatalogue(SeatKinds: HarborSeatKinds.All)`.

**Remarks**

A value is lowercase letters, digits and dashes, and starts with a letter. An application with one kind inside the organization has that kind as its default. An application with several marks one of them `[InOrganization(Default = true)]`. The generator refuses a class that breaks one of these rules (DDD10001 to DDD10003). An application that declares no kinds has one built-in kind, [`SeatKinds.Member`](#seatkinds), inside the organization.

### `DomainName`

```csharp
public record DomainName : SingleValueObject<string>, IValidatable<ValidDomainName>, IValueObject, ISingleValue<DomainName, string>
```

Namespace `DTS.Tenancy`.

The mail domain of a tenant domain, such as `harbor.example`. A domain has at most 253 characters, which are lowercase letters, digits, dots and hyphens. The domain ends in a dot and a top-level domain of two or more letters.

[`Create`](#createstring) trims the value and makes it lowercase, so `" Harbor.Example "` and `harbor.example` give the same domain. [`OfAddress`](#ofaddressstring) takes the part of an address after the last `@`. The generator writes `ValidDomainName`, the twin that is always valid.

| Member | Summary |
|---|---|
| `MaxLength = 253` | The most characters a domain can have. The limit of a DNS name is 253 characters. |
| `Pattern = "^[a-z0-9.-]+\\.[a-z]{2,}$"` | The regular expression that a domain matches. The top-level domain has two or more letters. |
| [`DomainName(string)`](#domainnamestring) | *No documentation.* |
| [`DomainName()`](#domainname-1) | *No documentation.* |
| `bool IsWellFormed { get; }` | Whether the domain follows [`Pattern`](#domainname) and is at most [`MaxLength`](#domainname) characters. |
| [`Create(string)`](#createstring) | Makes a domain from the text that a person typed. |
| [`OfAddress(string?)`](#ofaddressstring) | Returns the domain of an email address, which is the part after the last `@`, trimmed and in lowercase. |
| [`Validate(ValidationErrorBuilder)`](#validatevalidationerrorbuilder) | Adds a failure for each rule that the value breaks. |
| [`ToValid()`](#tovalid) | The always-valid twin. |
| [`implicit operator string(DomainName)`](#implicit-operator-stringdomainname) | The value. |
| [`implicit operator DomainName(string)`](#implicit-operator-domainnamestring) | A value object of the value. |

#### `DomainName(string)`

```csharp
protected DomainName(string value)
```

*No documentation.*

#### `DomainName()`

```csharp
protected DomainName()
```

*No documentation.*

#### `Create(string)`

```csharp
public static DomainName Create(string value)
```

Makes a domain from the text that a person typed. The method trims the text, makes it lowercase and does not validate it.

**Parameters**

- `value`: The domain as given.

#### `OfAddress(string?)`

```csharp
public static DomainName? OfAddress(string? address)
```

Returns the domain of an email address, which is the part after the last `@`, trimmed and in lowercase. The method returns `null` for an address without an `@`, or with nothing after the `@`.

**Parameters**

- `address`: An address, such as `ada@harbor.example`.

#### `Validate(ValidationErrorBuilder)`

```csharp
protected override void Validate(ValidationErrorBuilder errors)
```

Adds a failure for each rule that the value breaks. Override this method in place of `ValueObject.Validate` when a caller needs the reason of a refusal.

Both overloads run. The value is valid when `ValueObject.Validate` returns `true` and this method adds no failure. Most value objects override only one of the two. In a project that references `DTS.DDD.FluentValidation`, the generator writes this method. Then override neither overload and write rules instead.

**Parameters**

- `errors`: Collects this run's failures.

#### `ToValid()`

```csharp
public ValidDomainName ToValid()
```

The always-valid twin. Throws when the value is invalid. TryToValid() returns the failures instead.

#### `implicit operator string(DomainName)`

```csharp
public static implicit operator string(DomainName value)
```

The value. Set DDD\_ImplicitConversions to false for no conversions.

#### `implicit operator DomainName(string)`

```csharp
public static implicit operator DomainName(string value)
```

A value object of the value. The conversion does not validate the value. ToValid() validates it. Set DDD\_ImplicitConversions to false for no conversions.

### `TenantSlug`

```csharp
public record TenantSlug : SingleValueObject<string>, IValidatable<ValidTenantSlug>, IValueObject, ISingleValue<TenantSlug, string>
```

Namespace `DTS.Tenancy`.

The short name that a caller sends to select a tenant, such as `harbor`. A slug has 2 to 63 characters. Each character is a lowercase letter, a digit or a dash, and the first character is no dash. Provisioning the tenant sets the slug. The slug never changes, because callers keep it.

[`Create`](#createstring-1) trims and lowercases its argument, so `" Harbor "` and `harbor` are the same slug. The generator writes `ValidTenantSlug`, a type that holds only valid slugs.

| Member | Summary |
|---|---|
| `MaxLength = 63` | The longest slug has 63 characters, the limit of one DNS label. |
| `Pattern = "^[a-z0-9][a-z0-9-]{1,62}$"` | The regular expression of a slug. A slug can end in a dash, and a DNS label cannot. A host that puts slugs in host names checks for that dash. |
| [`TenantSlug(string)`](#tenantslugstring) | *No documentation.* |
| [`TenantSlug()`](#tenantslug-1) | *No documentation.* |
| [`Create(string)`](#createstring-1) | Makes a slug from text that a person typed. |
| [`Validate(ValidationErrorBuilder)`](#validatevalidationerrorbuilder-1) | Adds a failure for each rule that the value breaks. |
| [`ToValid()`](#tovalid-1) | The always-valid twin. |
| [`implicit operator string(TenantSlug)`](#implicit-operator-stringtenantslug) | The value. |
| [`implicit operator TenantSlug(string)`](#implicit-operator-tenantslugstring) | A value object of the value. |

#### `TenantSlug(string)`

```csharp
protected TenantSlug(string value)
```

*No documentation.*

#### `TenantSlug()`

```csharp
protected TenantSlug()
```

*No documentation.*

#### `Create(string)`

```csharp
public static TenantSlug Create(string value)
```

Makes a slug from text that a person typed. The method trims and lowercases the text and does not check the slug.

**Parameters**

- `value`: The slug as given.

#### `Validate(ValidationErrorBuilder)`

```csharp
protected override void Validate(ValidationErrorBuilder errors)
```

Adds a failure for each rule that the value breaks. Override this method in place of `ValueObject.Validate` when a caller needs the reason of a refusal.

Both overloads run. The value is valid when `ValueObject.Validate` returns `true` and this method adds no failure. Most value objects override only one of the two. In a project that references `DTS.DDD.FluentValidation`, the generator writes this method. Then override neither overload and write rules instead.

**Parameters**

- `errors`: Collects this run's failures.

#### `ToValid()`

```csharp
public ValidTenantSlug ToValid()
```

The always-valid twin. Throws when the value is invalid. TryToValid() returns the failures instead.

#### `implicit operator string(TenantSlug)`

```csharp
public static implicit operator string(TenantSlug value)
```

The value. Set DDD\_ImplicitConversions to false for no conversions.

#### `implicit operator TenantSlug(string)`

```csharp
public static implicit operator TenantSlug(string value)
```

A value object of the value. The conversion does not validate the value. ToValid() validates it. Set DDD\_ImplicitConversions to false for no conversions.

### `ValidDomainName`

```csharp
public record ValidDomainName : DomainName, IAlwaysValid, ISingleValue<ValidDomainName, string>
```

Namespace `DTS.Tenancy`.

*No documentation.*

| Member | Summary |
|---|---|
| [`ValidDomainName(DomainName)`](#validdomainnamedomainname) | *No documentation.* |
| [`ValidDomainName(string)`](#validdomainnamestring) | *No documentation.* |
| [`implicit operator ValidDomainName(string)`](#implicit-operator-validdomainnamestring) | Validates the value. |

#### `ValidDomainName(DomainName)`

```csharp
public ValidDomainName(DomainName value)
```

*No documentation.*

#### `ValidDomainName(string)`

```csharp
public ValidDomainName(string value)
```

*No documentation.*

#### `implicit operator ValidDomainName(string)`

```csharp
public static implicit operator ValidDomainName(string value)
```

Validates the value. Throws InvalidValueObjectException when the value is invalid. Set DDD\_ImplicitConversions to false for no conversions.

### `ValidTenantSlug`

```csharp
public record ValidTenantSlug : TenantSlug, IAlwaysValid, ISingleValue<ValidTenantSlug, string>
```

Namespace `DTS.Tenancy`.

*No documentation.*

| Member | Summary |
|---|---|
| [`ValidTenantSlug(TenantSlug)`](#validtenantslugtenantslug) | *No documentation.* |
| [`ValidTenantSlug(string)`](#validtenantslugstring) | *No documentation.* |
| [`implicit operator ValidTenantSlug(string)`](#implicit-operator-validtenantslugstring) | Validates the value. |

#### `ValidTenantSlug(TenantSlug)`

```csharp
public ValidTenantSlug(TenantSlug value)
```

*No documentation.*

#### `ValidTenantSlug(string)`

```csharp
public ValidTenantSlug(string value)
```

*No documentation.*

#### `implicit operator ValidTenantSlug(string)`

```csharp
public static implicit operator ValidTenantSlug(string value)
```

Validates the value. Throws InvalidValueObjectException when the value is invalid. Set DDD\_ImplicitConversions to false for no conversions.

### `SeatKind`

```csharp
public sealed record SeatKind
```

Namespace `DTS.Tenancy.Catalogue`.

One kind of seat the application's tenants have, as the catalogue lists it. The generator writes the list into a class marked [`SeatKindsAttribute`](#seatkindsattribute), and the application hands it to `ApplicationCatalogue.SeatKinds`.

**Remarks**

It is in Tenancy's abstractions, beside the markers, so the Contracts project that declares the kinds compiles the generated list without a reference to the rest of Tenancy.

| Member | Summary |
|---|---|
| [`SeatKind(string, bool, bool)`](#seatkindstring-bool-bool) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Name { get; init; }` | The kind as a seat stores it, such as `employee`: lowercase letters, digits and dashes, starting with a letter, at most [`SeatKinds.MaxLength`](#seatkinds) characters. |
| `bool InOrganization { get; init; }` | Whether a seat of this kind is inside the organization. Such a seat is placed in units and holds organization roles. A seat outside it has neither. |
| `bool IsDefault { get; init; }` | Whether a seat added without a kind gets this one. Exactly one kind inside the organization is the default. |
| `static SeatKind Member { get; }` | The one kind of an application that declares none: [`SeatKinds.Member`](#seatkinds), inside the organization, and the default. |

#### `SeatKind(string, bool, bool)`

```csharp
public SeatKind(string Name, bool InOrganization, bool IsDefault)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Name`: The kind as a seat stores it, such as `employee`: lowercase letters, digits and dashes, starting with a letter, at most [`SeatKinds.MaxLength`](#seatkinds) characters.
- `InOrganization`: Whether a seat of this kind is inside the organization. Such a seat is placed in units and holds organization roles. A seat outside it has neither.
- `IsDefault`: Whether a seat added without a kind gets this one. Exactly one kind inside the organization is the default.

**Remarks**

It is in Tenancy's abstractions, beside the markers, so the Contracts project that declares the kinds compiles the generated list without a reference to the rest of Tenancy.

## Repositories

Namespace `DTS.Tenancy.EntityFramework`.

### `ITenancySaveFailures`

```csharp
public interface ITenancySaveFailures
```

Turns a failed save of Tenancy's repositories into the refusal it stands for. Some rules are kept by the database where it sees more than the service does; when such a rule fails the save, the caller should get the same coded refusal the service gives, not the database's error.

The unique indexes need none: each says in the mapping which refusal a save that breaks it gets, and the toolkit's own interceptor makes it, on any database, before a translator is asked. A translator is for a rule no index states, such as one a trigger of one database checks when the transaction commits.

A package for one database registers one, as a singleton or scoped; the repositories ask every registered one in the order they were registered, and the first refusal wins. When none knows the failure, the exception is thrown on as it was. A save that was refused already is not offered.

| Member | Summary |
|---|---|
| [`Translate(Exception, DbContext)`](#translateexception-dbcontext) | A refusal for `failure`, the exception the save of `context` failed with (a constraint a trigger checks at commit), or `null` when it is not one this knows. |

#### `Translate(Exception, DbContext)`

```csharp
ErrorException? Translate(Exception failure, DbContext context)
```

A refusal for `failure`, the exception the save of `context` failed with (a constraint a trigger checks at commit), or `null` when it is not one this knows.

**Parameters**

- `failure`: What the save threw.
- `context`: The context that saved: Tenancy's.

### `TenancyDatabaseOptions`

```csharp
public sealed class TenancyDatabaseOptions
```

What Tenancy's repositories leave to the database. Nothing by default.

| Member | Summary |
|---|---|
| `bool DatabaseKeepsRights { get; set; }` | The database writes each seat's rights itself, from its grants, its seat and its roles, and lets a seat read only its own. The save then writes no rights rows, and Tenancy's repositories ask the database's functions for what reaches past the calling seat's own rows: the tenant's administrators, the rights a move of a unit changes, and who holds a permission at a unit. Tenancy's reads across tenants, the tenants a sweep visits and the invitation a token is for, ask functions too, as scoped system work in no tenant, and nothing of Tenancy's then runs as the application itself. The functions are named by [`TenancyFunctionNames`](#tenancyfunctionnames), and a package for one database writes them, together with what keeps the rights: `DTS.Tenancy.Postgres` does, and its `AddTenancyPostgres()` turns this on. Nothing else should: with it on and no such functions in the database, the rights are never written. |

## Saving

Namespace `DTS.Tenancy.EntityFramework`.

### `TenancySaveInterceptor`

```csharp
public abstract class TenancySaveInterceptor : SaveChangesInterceptor
```

Tenancy's part of every save, in Tenancy's own context and in every context with an entity kept to a tenant: the save check. Every row the save adds, changes or deletes that belongs to a tenant must belong to the current Tenancy user's, so a handler that loaded or made the wrong row cannot write it.

| Tenancy user | What the check does |
|---|---|
| A seat, or system work in a tenant | Refuses a row of another tenant with `Tenancy.Tenant.Other`. |
| Nobody | Refuses every such row with `Tenancy.NotSeated`. |
| System work outside any tenant | Refuses every such row with `Tenancy.Tenant.Other`: it acts in no tenant, and provisioning saves as system work in the tenant it makes. |

Rows of owned types (units, placements, grants) are checked through the aggregate that owns them, and rows of a derived type as rows of the type at the root of its hierarchy, which is the one kept to a tenant. The check also refuses, on the first save, a model in which an entity type kept to a tenant has lost the tenant filter.

After the check allows the save, the interceptor fills `Created` and `Changed` of each class with [`RecordsWhoChangedAttribute<TSeatId>`](#recordswhochangedattributetseatid). Each value holds the moment of the save and the actor of the Tenancy user. A new row gets both values. A changed row gets a new `Changed`. A save that changes only the version of an aggregate leaves both as they are.

In Tenancy's own context it then writes, in the same save, what the access questions read: the closure of every organization whose tree changed and the rights of every seat the save reaches, a role's holders included. The rights the services check are therefore never behind the aggregates they were saved with. Where the database keeps the rights itself ([`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions)), it writes them, in the same transaction, and the save writes the closure alone.

`AddTenancy` on the service collection registers the one instance; `UseDDDToolkit` adds it to every context it wires, and `UseTenancy` to a context configured with `UseDDDToolkitCore`. It must come after the toolkit's own interceptors, so it sees what the domain event handlers changed and only aggregates that passed their invariants; [`TenancyChecks.EnsureWired`](#ensurewireddbcontext) checks both.

| Member | Summary |
|---|---|
| `PartName = "tenancy.save-check"` | The name of the part Tenancy brings to a context's options (`ContextPart`): `AddTenancy` registers it, and `UseDDDToolkit` adds this interceptor to every context it wires. The information line of `UseDDDToolkit` names it, and so does the model of a context that keeps rows to a tenant, which cannot do without it. |
| `PartPosition = 2147483647` | Where the part goes among the parts of a context's options: last, the highest position there is. After the toolkit's own interceptors, which come before every part, so the save check sees what the domain event handlers changed and only aggregates that passed their invariants; and after every other part, whatever position a host gives one of its own, so a row such a part adds or changes is checked like any other. |
| [`SavingChanges(DbContextEventData, InterceptionResult<int>)`](#savingchangesdbcontexteventdata-interceptionresultint) | Called at the start of `DbContext.SaveChanges`. |
| [`SavingChangesAsync(DbContextEventData, InterceptionResult<int>, CancellationToken)`](#savingchangesasyncdbcontexteventdata-interceptionresultint-cancellationtoken) | Called at the start of `DbContext.SaveChangesAsync`. |

#### `SavingChanges(DbContextEventData, InterceptionResult<int>)`

```csharp
public override InterceptionResult<int> SavingChanges(
    DbContextEventData eventData,
    InterceptionResult<int> result)
```

Called at the start of `DbContext.SaveChanges`.

**Parameters**

- `eventData`: Contextual information about the `DbContext` being used.
- `result`: Represents the current result if one exists. This value will have `InterceptionResult.HasResult` set to `true` if some previous interceptor suppressed execution by calling `InterceptionResult.SuppressWithResult`. This value is typically used as the return value for the implementation of this method.

**Returns**: If `InterceptionResult.HasResult` is false, the EF will continue as normal. If `InterceptionResult.HasResult` is true, then EF will suppress the operation it was about to perform and use `InterceptionResult.Result` instead. An implementation of this method for any interceptor that is not attempting to change the result is to return the `result` value passed in.

#### `SavingChangesAsync(DbContextEventData, InterceptionResult<int>, CancellationToken)`

```csharp
public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
    DbContextEventData eventData,
    InterceptionResult<int> result,
    CancellationToken cancellationToken = default)
```

Called at the start of `DbContext.SaveChangesAsync`.

**Parameters**

- `eventData`: Contextual information about the `DbContext` being used.
- `result`: Represents the current result if one exists. This value will have `InterceptionResult.HasResult` set to `true` if some previous interceptor suppressed execution by calling `InterceptionResult.SuppressWithResult`. This value is typically used as the return value for the implementation of this method.
- `cancellationToken`: A `CancellationToken` to observe while waiting for the task to complete.

**Returns**: If `InterceptionResult.HasResult` is false, the EF will continue as normal. If `InterceptionResult.HasResult` is true, then EF will suppress the operation it was about to perform and use `InterceptionResult.Result` instead. An implementation of this method for any interceptor that is not attempting to change the result is to return the `result` value passed in.

**Exceptions**

- `OperationCanceledException`: If the `CancellationToken` is canceled.

## Read model

Namespace `DTS.Tenancy.EntityFramework`.

### `EfQueryExecutor`

```csharp
public sealed class EfQueryExecutor : IQueryExecutor
```

Runs the access questions' queries with Entity Framework's asynchronous operators, and a query that is not Entity Framework's, such as an answer that is a list in memory, with the synchronous ones.

| Member | Summary |
|---|---|
| `static EfQueryExecutor Instance { get; }` | The one executor; it keeps no state. |
| [`AnyAsync(IQueryable<T>, CancellationToken)`](#anyasynciqueryablet-cancellationtoken) | Whether the query has any row. |
| [`ListAsync(IQueryable<T>, CancellationToken)`](#listasynciqueryablet-cancellationtoken) | Every row of the query. |
| [`FirstOrDefaultAsync(IQueryable<T>, CancellationToken)`](#firstordefaultasynciqueryablet-cancellationtoken) | The first row of the query, or the default when it has none. |

#### `AnyAsync(IQueryable<T>, CancellationToken)`

```csharp
public Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken cancellationToken)
```

Whether the query has any row.

**Parameters**

- `query`: The query, of the read source's storage.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `T`: The type of the query's rows.

#### `ListAsync(IQueryable<T>, CancellationToken)`

```csharp
public Task<IReadOnlyList<T>> ListAsync<T>(IQueryable<T> query, CancellationToken cancellationToken)
```

Every row of the query.

**Parameters**

- `query`: The query, of the read source's storage.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `T`: The type of the query's rows.

#### `FirstOrDefaultAsync(IQueryable<T>, CancellationToken)`

```csharp
public Task<T?> FirstOrDefaultAsync<T>(IQueryable<T> query, CancellationToken cancellationToken)
```

The first row of the query, or the default when it has none.

**Parameters**

- `query`: The query, of the read source's storage.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `T`: The type of the query's rows.

### `EfTenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId>`

```csharp
public sealed class EfTenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId> : ITenancyReadSource<TTenantId, TSeatId, TUnitId, TRoleId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

The rows the access questions read, from one context: Tenancy's own, or a module's that maps the read model with `AddTenancyReadModel` or `AddTenancyReadFunctions`. The questions built over it are queries of that context, so a module that composes one into its own query gets one statement. Every set carries the tenant filter, and none is tracked.

Where the database keeps the rights and shows a seat only its own ([`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions)), who holds a permission at a unit is asked of the database's function of that name ([`TenancyFunctionNames.SeatsHoldingPermissionAt`](#tenancyfunctionnames)) rather than worked out over the rows, which would find nobody but the calling seat. That, too, is a query of the context.

| Member | Summary |
|---|---|
| [`EfTenancyReadSource(DbContext)`](#eftenancyreadsourcedbcontext) | The rows of `context`. |
| [`SeatRights`](#seatrights) | The permissions seats hold at units. |
| `IQueryable<OrganizationUnitPath<TTenantId, TUnitId>> UnitPaths { get; }` | The closure of every organization's tree. |
| `IQueryable<OrganizationUnitRow<TTenantId, TUnitId>> Units { get; }` | The units. |
| `IQueryable<RoleRow<TTenantId, TRoleId>> Roles { get; }` | The roles. |
| `IQueryable<PlacementRow<TSeatId, TUnitId>> Placements { get; }` | Where seats are placed. |
| `IQueryable<SeatRow<TTenantId, TSeatId>> Seats { get; }` | The seats. |
| [`SeatsHoldingPermissionAt(string, TUnitId)`](#seatsholdingpermissionatstring-tunitid) | The seats that hold `permission` at `unit` now, as the storage itself answers the calling seat, or `null` when it has no answer of its own and the question is worked out over the rows above. |
| [`GrantsWithPermissionAt(string, TUnitId)`](#grantswithpermissionatstring-tunitid) | The grants that give `permission` at `unit` now, as the storage reads them for the calling seat. |
| [`HoldsAtTenantAsync(TTenantId, TSeatId, string, DateTimeOffset, CancellationToken)`](#holdsattenantasyncttenantid-tseatid-string-datetimeoffset-cancellationtoken) | Whether `seat` holds `permission` at the root unit of `tenant` at `moment`, read by the storage with a query it keeps, or `null` when it has no such query and the question is worked out over the rows above. |
| [`HoldsAtAsync(TTenantId, TSeatId, string, TUnitId, DateTimeOffset, CancellationToken)`](#holdsatasyncttenantid-tseatid-string-tunitid-datetimeoffset-cancellationtoken) | Whether `seat` holds `permission` at `unit` or at a unit above it at `moment`, read by the storage with a query it keeps, or `null` when it has no such query and the question is worked out over the rows above. |
| [`HasUnitAsync(TTenantId, TUnitId, CancellationToken)`](#hasunitasyncttenantid-tunitid-cancellationtoken) | Whether `unit` is a unit of `tenant`, read by the storage with a query it keeps, or `null` when it has no such query and the question is worked out over [`ITenancyReadSource.Units`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). |
| [`SeatToAdmitAsync(TTenantId, TSeatId, CancellationToken)`](#seattoadmitasyncttenantid-tseatid-cancellationtoken) | The seat `seat` of `tenant` while it is active, read by the storage past what the caller may read of the seats, or `null` when the storage has no such read and the question is worked out over [`ITenancyReadSource.Seats`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). |
| [`SeatsLicensedFor(TTenantId, IReadOnlyCollection<TSeatId>, string)`](#seatslicensedforttenantid-ireadonlycollectiontseatid-string) | The seats in `seats` of `tenant` whose licence allows `permission`. |
| [`RoleToAdmitAsync(TTenantId, TRoleId, CancellationToken)`](#roletoadmitasyncttenantid-troleid-cancellationtoken) | The active role `role` of `tenant`, also when the caller may not read the roles. |
| [`RolesThatGive(TTenantId, string)`](#rolesthatgivettenantid-string) | The active roles of `tenant` that grant `permission`, also when the caller may not read the roles. |
| [`RolesThatGive(TTenantId, string[])`](#rolesthatgivettenantid-string-1) | [`ITenancyReadSource.RolesThatGive`](queries.md#rolesthatgivettenantid-string) for several permissions in one query, or `null` when the storage has no such query. |

#### `EfTenancyReadSource(DbContext)`

```csharp
public EfTenancyReadSource(DbContext context)
```

The rows of `context`.

**Parameters**

- `context`: The context to read from. Whether the database keeps the rights is read from the services the context was made by, the application's [`TenancyDatabaseOptions`](#tenancydatabaseoptions); a context made by hand has none, and is read as one whose database does not.

**Exceptions**

- `ArgumentNullException`: `context` is null.
- `InvalidOperationException`: The database keeps the rights, and `context` is a module's that maps the read model as views over Tenancy's tables: there a module asks Tenancy's functions, mapped with `AddTenancyReadFunctions`.

#### `SeatRights`

```csharp
public IQueryable<SeatRight<TTenantId, TSeatId, TUnitId, TRoleId>> SeatRights { get; }
```

The permissions seats hold at units.

**Remarks**

Read from the function `current_permissions` where the model reads Tenancy through its functions. Anywhere else the set is a join written in LINQ: each grant of an active seat with each role permission of its role ([`TenancyRights.Joined<TTenantId, TSeatId, TUnitId, TRoleId>`](#joineddbcontext)). The join reads the same rows as the Postgres view `SeatRights`, and it needs no view, so it runs on every database.

#### `SeatsHoldingPermissionAt(string, TUnitId)`

```csharp
public IQueryable<TSeatId>? SeatsHoldingPermissionAt(string permission, TUnitId unit)
```

The seats that hold `permission` at `unit` now, as the storage itself answers the calling seat, or `null` when it has no answer of its own and the question is worked out over the rows above. A storage that shows a seat only its own [`ITenancyReadSource.SeatRights`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid) has one: over those rows the question would find nobody but the seat itself, whoever asks. Its answer keeps to what [`ITenancyQueries.SeatsHoldingPermissionAt`](queries.md#seatsholdingpermissionatstring-tunitid) says a seat learns, and is a query of the same context, so it still composes into one statement.

**Parameters**

- `permission`: A live permission of the catalogue.
- `unit`: The unit.

**Remarks**

Answered by the database's function where it keeps the rights and the context's model maps the function's row, as `AddTenancy`, `AddTenancyReadModel` and `AddTenancyReadFunctions` do; `null` anywhere else.

#### `GrantsWithPermissionAt(string, TUnitId)`

```csharp
public IQueryable<PermissionGrant<TSeatId, TUnitId, TRoleId>>? GrantsWithPermissionAt(
    string permission,
    TUnitId unit)
```

The grants that give `permission` at `unit` now, as the storage reads them for the calling seat. The value is `null` when the storage has no such query. `TenancyQueries` then reads [`ITenancyReadSource.SeatRights`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid), [`ITenancyReadSource.UnitPaths`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid) and [`ITenancyReadSource.Seats`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). The storage returns the grants that [`ITenancyQueries.GrantsWithPermissionAt`](queries.md#grantswithpermissionatstring-tunitid) describes.

**Parameters**

- `permission`: A live permission of the catalogue.
- `unit`: The unit.

**Remarks**

Read with the function [`TenancyFunctionNames.GrantsWithPermissionAt`](#tenancyfunctionnames) under the same conditions as [`SeatsHoldingPermissionAt`](#seatsholdingpermissionatstring-tunitid). The value is `null` in every other case.

#### `HoldsAtTenantAsync(TTenantId, TSeatId, string, DateTimeOffset, CancellationToken)`

```csharp
public Task<bool>? HoldsAtTenantAsync(
    TTenantId tenant,
    TSeatId seat,
    string permission,
    DateTimeOffset moment,
    CancellationToken cancellationToken)
```

Whether `seat` holds `permission` at the root unit of `tenant` at `moment`, read by the storage with a query it keeps, or `null` when it has no such query and the question is worked out over the rows above. The answer is the one [`ITenancyQueries.HoldsAtTenantAsync`](queries.md#holdsattenantasyncstring-cancellationtoken) works out over [`ITenancyReadSource.SeatRights`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid) and [`ITenancyReadSource.Units`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). A storage that compiles its queries answers here, so a check of a permission for the whole tenant builds no query.

**Parameters**

- `tenant`: The seat's tenant.
- `seat`: The seat.
- `permission`: A live permission of the catalogue.
- `moment`: The moment a right must apply at.
- `cancellationToken`: Stops the reading.

**Remarks**

Read with a query compiled once for the context's model, over the same untracked sets as the properties above.

#### `HoldsAtAsync(TTenantId, TSeatId, string, TUnitId, DateTimeOffset, CancellationToken)`

```csharp
public Task<bool>? HoldsAtAsync(
    TTenantId tenant,
    TSeatId seat,
    string permission,
    TUnitId unit,
    DateTimeOffset moment,
    CancellationToken cancellationToken)
```

Whether `seat` holds `permission` at `unit` or at a unit above it at `moment`, read by the storage with a query it keeps, or `null` when it has no such query and the question is worked out over the rows above. The answer is the one [`ITenancyQueries.HoldsAtAsync`](queries.md#holdsatasyncstring-tunitid-cancellationtoken) works out over [`ITenancyReadSource.SeatRights`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid) and [`ITenancyReadSource.UnitPaths`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid).

**Parameters**

- `tenant`: The seat's tenant.
- `seat`: The seat.
- `permission`: A live permission of the catalogue.
- `unit`: The unit.
- `moment`: The moment a right must apply at.
- `cancellationToken`: Stops the reading.

**Remarks**

Read with a query compiled once for the context's model, over the same untracked sets as the properties above.

#### `HasUnitAsync(TTenantId, TUnitId, CancellationToken)`

```csharp
public Task<bool>? HasUnitAsync(TTenantId tenant, TUnitId unit, CancellationToken cancellationToken)
```

Whether `unit` is a unit of `tenant`, read by the storage with a query it keeps, or `null` when it has no such query and the question is worked out over [`ITenancyReadSource.Units`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). System work in a tenant holds every permission at every unit of that tenant, so this is its check of a permission at a unit.

**Parameters**

- `tenant`: The tenant.
- `unit`: The unit.
- `cancellationToken`: Stops the reading.

**Remarks**

Read with a query compiled once for the context's model, over the same untracked set as [`Units`](#eftenancyreadsourcettenantid-tseatid-tunitid-troleid).

#### `SeatToAdmitAsync(TTenantId, TSeatId, CancellationToken)`

```csharp
public Task<SeatToAdmit?>? SeatToAdmitAsync(
    TTenantId tenant,
    TSeatId seat,
    CancellationToken cancellationToken)
```

The seat `seat` of `tenant` while it is active, read by the storage past what the caller may read of the seats, or `null` when the storage has no such read and the question is worked out over [`ITenancyReadSource.Seats`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). A storage whose policies narrow [`ITenancyReadSource.Seats`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid) to the caller answers here, so a module admits a seat the caller cannot list. The task answers `null` for a seat of another tenant, one that is not active, and an id no seat has, alike.

**Parameters**

- `tenant`: The caller's tenant.
- `seat`: The seat asked about.
- `cancellationToken`: Stops the reading.

**Remarks**

Answered by the database's function, [`TenancyFunctionNames.SeatToAdmit`](#tenancyfunctionnames), where it keeps the rights and the context's model maps the read model, as `AddTenancyReadFunctions` does: there the seats the context reads are the ones the caller may read, and the function reads the one seat asked past them. `null` anywhere else, where the seats the context reads are every seat of the tenant.

#### `SeatsLicensedFor(TTenantId, IReadOnlyCollection<TSeatId>, string)`

```csharp
public IQueryable<TSeatId>? SeatsLicensedFor(
    TTenantId tenant,
    IReadOnlyCollection<TSeatId> seats,
    string permission)
```

The seats in `seats` of `tenant` whose licence allows `permission`. The storage also returns a seat that the caller cannot read. When the method returns `null`, `TenancyQueries` compares the licences of [`ITenancyReadSource.Seats`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid).

**Parameters**

- `tenant`: The caller's tenant.
- `seats`: The seats to check, at least one.
- `permission`: A permission of the catalogue.

**Remarks**

The method calls the function [`TenancyFunctionNames.SeatsLicensedFor`](#tenancyfunctionnames) when the option [`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions) is on. A context that `AddTenancyReadFunctions` maps also calls the function, because the rows of that context have no licence. The method returns `null` in every other case.

#### `RoleToAdmitAsync(TTenantId, TRoleId, CancellationToken)`

```csharp
public Task<RoleRow<TTenantId, TRoleId>?>? RoleToAdmitAsync(
    TTenantId tenant,
    TRoleId role,
    CancellationToken cancellationToken)
```

The active role `role` of `tenant`, also when the caller may not read the roles. `null` instead of a task makes `TenancyQueries` read [`ITenancyReadSource.Roles`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). A storage whose policies hide the roles from a seat outside the organization returns the role here. The result of the task is `null` for a role of another tenant, an archived role and an unknown id.

**Parameters**

- `tenant`: The caller's tenant.
- `role`: The id of the role.
- `cancellationToken`: Cancels the read.

**Remarks**

The function [`TenancyFunctionNames.RoleToAdmit`](#tenancyfunctionnames) returns the role under the same conditions as [`SeatToAdmitAsync`](#seattoadmitasyncttenantid-tseatid-cancellationtoken), and the method returns `null` otherwise.

#### `RolesThatGive(TTenantId, string)`

```csharp
public IQueryable<TRoleId>? RolesThatGive(TTenantId tenant, string permission)
```

The active roles of `tenant` that grant `permission`, also when the caller may not read the roles. `null` makes `TenancyQueries` filter [`ITenancyReadSource.Roles`](queries.md#itenancyreadsourcettenantid-tseatid-tunitid-troleid). A storage whose policies hide the roles from a seat outside the organization returns the roles here.

**Parameters**

- `tenant`: The caller's tenant.
- `permission`: A live permission of the catalogue.

**Remarks**

The function [`TenancyFunctionNames.RolesWithPermission`](#tenancyfunctionnames) returns the roles. This method returns the query when three conditions hold, and `null` otherwise. The option [`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions) is on. The model of the context maps the read model, as `AddTenancyReadFunctions` does. The context sends its commands as the caller, because the function reads the tenant of the calling seat.

#### `RolesThatGive(TTenantId, string[])`

```csharp
public IQueryable<RoleWithPermission<TRoleId>>? RolesThatGive(
    TTenantId tenant,
    string[] permissions)
```

[`ITenancyReadSource.RolesThatGive`](queries.md#rolesthatgivettenantid-string) for several permissions in one query, or `null` when the storage has no such query.

**Parameters**

- `tenant`: The caller's tenant.
- `permissions`: Live permissions of the catalogue, at least one.

**Remarks**

One call of [`TenancyFunctionNames.RolesWithPermission`](#tenancyfunctionnames) per permission, each in a row of the same query. The conditions are those of [`RolesThatGive`](#rolesthatgivettenantid-string).

### `TenancyRights`

```csharp
public static class TenancyRights
```

The rights as a LINQ join, for a database that has no `SeatRights` view. Only the Postgres contribution creates that view. The join takes every grant of an active seat and joins it with every row of [`RolePermission<TTenantId, TRoleId>`](queries.md#rolepermissionttenantid-troleid) of the grant's role in the seat's tenant. An archived role has no role permissions, so its grants give no rights. The join returns the same rows as the Postgres view.

**Example**

Count the rights of Rhea's seat on SQLite:

```csharp
var rights = await TenancyRights.Joined<TenantId, SeatId, OrganizationUnitId, RoleId>(context)
    .CountAsync(right => right.SeatId == rhea);
```

| Member | Summary |
|---|---|
| [`Joined(DbContext)`](#joineddbcontext) | The rights over the seats, grants and role permissions that `context` maps, untracked. |

#### `Joined(DbContext)`

```csharp
public static IQueryable<SeatRight<TTenantId, TSeatId, TUnitId, TRoleId>> Joined<TTenantId, TSeatId, TUnitId, TRoleId>(DbContext context)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

The rights over the seats, grants and role permissions that `context` maps, untracked.

**Parameters**

- `context`: A context that maps Tenancy's tables (`AddTenancy`) or Tenancy's read model (`AddTenancyReadModel`).

## Read functions

Namespace `DTS.Tenancy.EntityFramework`.

### `TenancyFunctionNames`

```csharp
public static class TenancyFunctionNames
```

The names of Tenancy's database functions: the contract between a package that writes them for one database, the mapping of a module that reads Tenancy through them (`AddTenancyReadFunctions`), and the repositories that asks them when [`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions) is on. Each lives in the schema of the context that maps Tenancy's tables, and answers under the column names given here, whatever the tables' own columns are called and however their values are stored.

The first six answer the rows of the read model, one each, with the properties' names as the columns' and no parameters. They run as their caller, so what a caller may read of Tenancy's tables decides their rows: a seat its own rights and the rest of its tenant, system work in a tenant all of that tenant. A status is answered as the name of its enum member. They answer access facts only, exactly the columns listed here: none answers what a seat, a unit or a role is called, which Tenancy's services answer by id.

The next three answer a seat what it may learn of other seats' rights, the one after them one seat of its tenant that a module admits as a member, the one after that what the units it asks about are called, the one after that what the tenants a person has a seat in are called, and the three after that read across tenants, for system work that began in no tenant. These run as their owner, and answer ids, permissions, dates, a seat's kind and status, and the names of the units and the tenants asked about only. So does the last, which a database has where the context maps invitations: it reads across tenants too, and answers which invitation a token's digest is for.

| Member | Summary |
|---|---|
| `CurrentPermissions = "current_permissions"` | The rights the caller may read, as rows of [`SeatRight<TTenantId, TSeatId, TUnitId, TRoleId>`](queries.md#seatrightttenantid-tseatid-tunitid-troleid): `"TenantId"`, `"SeatId"`, `"UnitId"`, `"RoleId"`, `"Permission"`, `"StartsAt"` and `"EndsAt"`. |
| `TenantUnitPaths = "tenant_unit_paths"` | The closure of the organization's tree, as rows of [`OrganizationUnitPath<TTenantId, TUnitId>`](queries.md#organizationunitpathttenantid-tunitid): `"TenantId"`, `"AncestorId"`, `"DescendantId"` and `"Distance"`. |
| `TenantUnits = "tenant_units"` | The units, as rows of [`OrganizationUnitRow<TTenantId, TUnitId>`](queries.md#organizationunitrowttenantid-tunitid): `"Id"`, `"TenantId"`, `"ParentId"` and `"Status"`; never the name, nor a column the application added. |
| `TenantRoles = "tenant_roles_with_kinds"` | The roles, as rows of [`RoleRow<TTenantId, TRoleId>`](queries.md#rolerowttenantid-troleid): `"Id"`, `"TenantId"`, `"Audience"`, `"ResourceId"`, `"FromStarterRole"`, `"Status"`, `"Permissions"` and `"Kinds"`. `"Permissions"` and `"Kinds"` are arrays of text, however the roles' table stores the two columns. The function never returns the name of a role. `CREATE OR REPLACE FUNCTION` cannot change the columns that a function returns, so the function has a new name. The next access file drops `tenant_roles_with_resource`. |
| `TenantPlacements = "tenant_placements"` | Where seats are placed, as rows of [`PlacementRow<TSeatId, TUnitId>`](queries.md#placementrowtseatid-tunitid): `"SeatId"`, `"UnitId"` and `"IsPrimary"`, with the seat's `"TenantId"`, which the row is kept to its tenant by. |
| `TenantSeats = "tenant_seats_with_kinds"` | The seats, as rows of [`SeatRow<TTenantId, TSeatId>`](queries.md#seatrowttenantid-tseatid): `"Id"`, `"TenantId"`, `"Status"`, `"Kind"` and `"InOrganization"`; never the identity, nor a field the application adds to its seat class. Named after what it answers, since Postgres replaces no function by one that answers other columns: the function of the name before, `tenant_seats`, goes with the next access file. |
| `TenantAdministrators = "tenant_administrators"` | The tenant's administrators, as rows of `"SeatId"` and `"RoleId"`: no parameters. Answered to a seat that may read the grants at the root: one that manages grants, seats or units there, or roles for the whole tenant. |
| `PermissionsAUnitMoveChanges = "permissions_a_unit_move_changes"` | The rights a move of a unit changes, as rows of `"UnitId"`, `"Permission"`, `"EndsAt"`, `"Parent"` and `"OfCurrentSeat"`: its parameters are the unit's parent and the parent it would get. Answered to a seat that manages units at both: its own rights, and another seat's only where it reaches one parent and not the other, which is where the move changes it. |
| `SeatsHoldingPermissionAt = "seats_holding_permission_at"` | The seats that hold a permission at a unit, as rows of `"SeatId"`: its parameters are the permission and the unit. A seat is answered each holder whose grant there it may read: itself, and any other seat at a unit where it manages grants, seats or units, or anywhere when it manages roles for the whole tenant. |
| `PermissionHolders = "permission_holders"` | The active seats that hold permissions at a unit, as rows of `"Permission"` and `"SeatId"`: its parameters are the array of permissions and the unit. It answers every seat of the caller's tenant, whatever grants the caller reads, but only for the permissions of `ApplicationCatalogue.HoldersShown`, which the export writes into it. A seat outside the organization gets no row while the catalogue narrows such seats. |
| `GrantsWithPermissionAt = "grants_with_permission_at"` | The grants that give a permission at a unit, as rows of `"SeatId"`, `"UnitId"` and `"RoleId"`. The parameters are the permission and the unit. For a permission of `ApplicationCatalogue.HoldersShown` the function returns every such grant of the caller's tenant, except to a seat outside the organization while the catalogue narrows such seats. For another permission the function returns the grants that the seat may read, as [`SeatsHoldingPermissionAt`](#tenancyfunctionnames) does. |
| `SeatToAdmit = "seat_to_admit"` | One seat of the caller's tenant, as a row of `"Kind"`, `"InOrganization"` and `"Active"`: its parameter is the seat's id. One row, or none for a seat of another tenant and an id no seat has. A calling seat is answered an active seat alone, and scoped system work a seat of its tenant whatever its status. It answers past what the caller reads of the seats, so a module admits a seat as a member that the caller cannot list, and it answers the one id asked, so nobody lists the seats through it. |
| `LicenceAllows = "licence_allows"` | Whether the licence of the calling seat allows the permission in its parameter. The function returns true for a caller without a seat, for a seat of a kind without licences, and in an application whose catalogue lists no licences. |
| `SeatsLicensedFor = "seats_licensed_for"` | The seats whose licence allows a permission, as a column `"SeatId"`. The parameters of the function are the permission and an array of seat ids. The function returns only seats of the caller's tenant. The function runs as its owner, so it also returns a seat that the policies hide from the caller. |
| `RoleToAdmit = "role_to_admit"` | One active role of the caller's tenant, as a row with the columns of [`TenantRoles`](#tenancyfunctionnames). The parameter is the id of the role. The function returns no row for a role of another tenant, an archived role and an unknown id. The function runs as its owner. While `ApplicationCatalogue.NarrowOutsideSeats` is on (the default), a seat outside the organization reads no roles, and a module still checks the one role that such a seat gives to a member. |
| `RolesWithPermission = "roles_with_permission"` | The ids of the active roles of the caller's tenant that grant a permission, one column of ids. The parameter of the function is the permission. The function runs as its owner. While `ApplicationCatalogue.NarrowOutsideSeats` is on (the default), a seat outside the organization reads no roles. The access check of a module still counts the roles of a seat outside the organization. |
| `SeatHoldsPermission = "seat_holds_permission"` | Whether a seat holds a permission at a unit at a moment, as a `boolean`: its parameters are the seat's id, the permission, the unit's id and the moment. A null unit asks for a grant at the root. A calling seat is answered about itself alone, and scoped system work about any seat of its tenant. The repositories and the questions ask it for the access check where the database keeps the rights. |
| `UnitsNamed = "units_named"` | What units of the caller's tenant are called, as rows of `"Id"`, `"Name"`, `"Path"` and `"Depth"`: its parameter is the array of the units asked about. The name and path of each of those that is the tenant's, and nothing more of it, whatever the seat reads of the organization: a seat on a project at a unit it is not placed under, or one an application's restrictive rule keeps out of the units, still reads what that unit is called. |
| `TenantNamesOfIdentity = "identity_tenant_names"` | What the tenants the caller's identity has a seat in are called, whatever the status of the seat or of the tenant, as rows of `"Id"`, `"Slug"` and `"Name"`: no parameters. The tenant picker reads the names through it, before a tenant is chosen, so it names every tenant by its organization's name whatever an application's restrictive rule on the organization lets the caller read of it; it answers nothing more of one. |
| `RolePermissionsInUse = "role_permissions_in_use"` | The permissions stored on the roles of every tenant, each once, as text: no parameters. One of the three reads across tenants: answered to Tenancy's own system work, begun in no tenant, and to nobody else. |
| `TenantsToSweep = "tenants_to_sweep"` | The ids of the tenants a round of system work visits, the active and the suspended ones: no parameters. Answered to system work of any module, begun in no tenant, which then works in each tenant under its own scope: an id names no person and no row. |
| `SeatsOfIdentity = "seats_of_identity"` | The seats a person has, in every tenant and whatever their status, as rows of `"TenantId"` and `"SeatId"`: its parameter is the person's verified identity. Answered to Tenancy's own system work, begun in no tenant, and to nobody else. |
| `InvitationOfDigest = "invitation_of_digest"` | The invitation a token's digest is for, in whatever tenant, as a row of `"TenantId"`, `"InvitationId"` and `"IssuedBy"`: its parameter is the digest. Written only where the context maps invitations. Answered to Tenancy's own system work, begun in no tenant, and to nobody else: it is the one way a digest is read at all, and it answers ids for a digest somebody already has, never a digest. |
| `LoginPolicy = "login_policy"` | The tenant that verified a domain, with its slug and whether it enforces SSO for the domain, or no row. It returns a row only for an active tenant. An access token hook of the application may call it too. |
| `DomainVerifiedElsewhere = "domain_verified_elsewhere"` | Whether a tenant other than the given one verified a domain. |
| `JoinableTenants = "joinable_tenants"` | The active tenants that verified a domain and let people join through it, as rows of `"TenantId"`, `"Name"`, `"Slug"`, `"Domain"` and `"IsOpen"`, which is true when nobody has to approve. The parameters of the function are the domain and the verified identity of a person. A tenant where the person has a seat gets no row. Only system work of Tenancy that was begun in no tenant may execute the function. |

## Attribution

Namespace `DTS.Tenancy.EntityFramework`.

### `RecordsWhoChangedConvention`

```csharp
public sealed class RecordsWhoChangedConvention : IModelFinalizingConvention, IConvention
```

Maps `Created` and `Changed` of every class marked [`RecordsWhoChangedAttribute<TSeatId>`](#recordswhochangedattributetseatid) into the columns of [`TenancyAttribution`](#tenancyattribution), and has Tenancy's save interceptor fill them. The marker names this convention, and `AddDDDToolkitConventions()` runs it when the model is finalized.

- `Created` and `Changed` are required complex properties. Their values are columns of the row, so a query filters on `project.Changed.By.Seat` without a join.
- The kind is stored as its word ([`TenancyActorKinds`](access.md#tenancyactorkinds)).
- The columns of `Created` do not change after the first save. Entity Framework refuses a save that changes one of them. The privileges that an export writes leave them out of `UPDATE`.
- A column that the context names, or renames with a naming convention, keeps that name.

| Member | Summary |
|---|---|
| [`ProcessModelFinalizing(IConventionModelBuilder, IConventionContext<IConventionModelBuilder>)`](#processmodelfinalizingiconventionmodelbuilder-iconventioncontexticonventionmodelbuilder-1) | Called when a model is being finalized. |

#### `ProcessModelFinalizing(IConventionModelBuilder, IConventionContext<IConventionModelBuilder>)`

```csharp
public void ProcessModelFinalizing(
    IConventionModelBuilder modelBuilder,
    IConventionContext<IConventionModelBuilder> context)
```

Called when a model is being finalized.

**Parameters**

- `modelBuilder`: The builder for the model.
- `context`: Additional information associated with convention execution.

### `TenancyActedByAccessor`

```csharp
public sealed class TenancyActedByAccessor : IActedByAccessor
```

Gives a record that keeps who acted, such as an event log, the actor of the Tenancy user ([`TenancyUser.Actor`](access.md#tenancyuserttenantid-tseatid)). A seat is recorded by its id, an operator by the verified identity, and an integration by the id of its connection. System work is recorded with its scope, and a link's token with the seat that the token stands for. When there is no Tenancy user, or the caller is nobody, the wrapped accessor returns the actor of the toolkit's current user.

`AddTenancy` puts it around the accessor that was registered before it, or around the toolkit's default. It is a singleton that reads the ambient Tenancy user each time it is asked, keeps nothing between two answers and takes no scoped service, so it serves a context taken from a pool as it serves any other.

| Member | Summary |
|---|---|
| [`TenancyActedByAccessor(IActedByAccessor)`](#tenancyactedbyaccessoriactedbyaccessor) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`Current`](#current) | Who is acting now. |

#### `TenancyActedByAccessor(IActedByAccessor)`

```csharp
public TenancyActedByAccessor(IActedByAccessor inner)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `inner`: The accessor that answers where Tenancy has no actor to name.

#### `Current`

```csharp
public ActedBy Current { get; }
```

Who is acting now.

**Exceptions**

- `NoCurrentUserException`: Nobody is calling, and the host requires every flow of work to say who it runs as.

### `TenancyAttribution`

```csharp
public static class TenancyAttribution
```

The columns with the first and the last write of a row, on the table of a class marked [`RecordsWhoChangedAttribute<TSeatId>`](#recordswhochangedattributetseatid). There are ten columns, and every save fills them.

A query reads them through the class, as `project.Changed.By.Seat`. The names here are for SQL that an application writes itself. A naming convention of the context, such as snake case, renames the columns as it renames every other.

| Member | Summary |
|---|---|
| `CreatedAt = "CreatedAt"` | When the row was written first. |
| `CreatedBySeat = "CreatedBySeat"` | The seat that wrote the row first, when a seat did. |
| `CreatedByKind = "CreatedByKind"` | What kind of actor wrote the row first: one of [`TenancyActorKinds`](access.md#tenancyactorkinds). |
| `CreatedByIdentity = "CreatedByIdentity"` | The verified identity of the operator, or the id of the connection, that the row was first written for. |
| `CreatedByScope = "CreatedByScope"` | The scope of the work that wrote the row first. Null for a seat. |
| `ChangedAt = "ChangedAt"` | When the row was changed last. |
| `ChangedBySeat = "ChangedBySeat"` | The seat that changed the row last, when a seat did. |
| `ChangedByKind = "ChangedByKind"` | What kind of actor changed the row last: one of [`TenancyActorKinds`](access.md#tenancyactorkinds). |
| `ChangedByIdentity = "ChangedByIdentity"` | The verified identity of the operator, or the id of the connection, that the row was last changed for. |
| `ChangedByScope = "ChangedByScope"` | The scope of the work that changed the row last. Null for a seat. |
| `KindLength = 32` | The longest kind a column holds. |
| `ScopeLength = 256` | The maximum length of the scope columns. |
| `static IReadOnlyList<string> Columns { get; }` | The ten columns, in one order for everything that reads them by position: who wrote the row first as seat, kind, identity, scope and time, then who changed it last as the same five. |
| [`PropertiesOf(IReadOnlyEntityType)`](#propertiesofireadonlyentitytype) | The properties behind [`Columns`](#tenancyattribution), in the same order, of an entity type whose rows keep who changed them ([`TenancyModel.RecordsWhoChanged`](#recordswhochangedireadonlyentitytype)). |

#### `PropertiesOf(IReadOnlyEntityType)`

```csharp
public static IReadOnlyList<IReadOnlyProperty> PropertiesOf(IReadOnlyEntityType entityType)
```

The properties behind [`Columns`](#tenancyattribution), in the same order, of an entity type whose rows keep who changed them ([`TenancyModel.RecordsWhoChanged`](#recordswhochangedireadonlyentitytype)). Each property has the name of its column in the application's database.

**Exceptions**

- `ArgumentNullException`: `entityType` is null.
- `InvalidOperationException`: `entityType` does not keep who changed its rows.

## History

Namespace `DTS.Tenancy.EntityFramework`.

### `TenancyAccessEvents`

```csharp
public static class TenancyAccessEvents
```

The domain events of Tenancy that change who may do what. `AddTenancyEventLog` stores these events in the event log. `KeepAccessEvents` of `DTS.Audit.Tenancy` stores these events in the audit.

| Member | Summary |
|---|---|
| [`Of()`](#of) | Lists the classes of the events, closed over the application's ids. |

#### `Of()`

```csharp
public static IReadOnlyList<Type> Of<TTenantId, TSeatId, TUnitId, TRoleId>()
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Lists the classes of the events, closed over the application's ids. The events that rename an organization, a unit or a role, and the event for a new description of a role, are not in the list. Those events change nobody's access.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

### `TenancyEventLogExtensions`

```csharp
public static class TenancyEventLogExtensions
```

Chooses which of Tenancy's domain events its access history keeps.

| Member | Summary |
|---|---|
| [`AddTenancyEventLog(EventLogOptions)`](#addtenancyeventlogeventlogoptions) | Keeps, in the event log of Tenancy's context, every event of Tenancy's that changes who may do what: the history a tenant's access is answered for afterwards. |

#### `AddTenancyEventLog(EventLogOptions)`

```csharp
public static EventLogOptions AddTenancyEventLog<TTenantId, TSeatId, TUnitId, TRoleId>(this EventLogOptions log)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
    where TSeatId : struct, IEntityId, IEquatable<TSeatId>
    where TUnitId : struct, IEntityId, IEquatable<TUnitId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Keeps, in the event log of Tenancy's context, every event of Tenancy's that changes who may do what: the history a tenant's access is answered for afterwards.

```csharp
options.UseOutbox<TenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .KeepEventLog(log => log.AddTenancyEventLog()));
```

Both calls without type arguments are generated into the project that declares the application's classes, closed over their four ids, or into a project of the same module that declares none, where the context is (`TemplateRegistrationAttribute`). This is the method `log.AddTenancyEventLog()` calls, which can be called as well, with the four ids written out.

- A tenant provisioned, activated, suspended, reactivated or closed, and its shape changed.
- A unit added, moved or archived.
- A seat added, suspended, reactivated or deactivated; placed in a unit, withdrawn from one, and its primary placement changed.
- A role granted to a seat or revoked from it.
- A role created, its permissions changed, with the permissions that came in and went out, or archived; and a role that followed its starter role once the application changed the starter role, with the same.

A rename changes nobody's access, so the three events that say a tenant's organization, a unit or a role is called something else are left out. They are still stored in the outbox like the rest. A seat has no name in Tenancy, so it is never renamed here; an application that renames its own seats keeps an event of its own for it, with a `Keep` next to this call when it belongs in the history.

Each row is the event as the outbox stores it, written by the save that raised it: the ids, the permissions, the dates and who made the change (`By`, which every event of Tenancy's carries), and never what a tenant, a unit, a seat or a role is called. The row's own columns say the same actor again and the tenant, so a history is read and kept apart per tenant without opening a payload. Map the table with `modelBuilder.AddTenancyEventLogTable(Database)`.

The choices of an event log add up: an event of the application's own that belongs in the history is kept with one more `Keep` next to this call, and calling `KeepEventLog()` with nothing chosen keeps every event of the context instead, renames included.

**Parameters**

- `log`: The event log of Tenancy's outbox, as `KeepEventLog` hands it over.

**Type parameters**

- `TTenantId`: The application's tenant id.
- `TSeatId`: The application's seat id.
- `TUnitId`: The application's unit id.
- `TRoleId`: The application's role id.

**Exceptions**

- `ArgumentNullException`: `log` is null.

### `TenancyEventLogTable`

```csharp
public static class TenancyEventLogTable
```

Tenancy's access history: the toolkit's event log with the tenant of each event on its row, so the history of one tenant is read without opening a payload, and a database can keep a tenant's history to that tenant.

| Member | Summary |
|---|---|
| `TenantId = "TenantId"` | The column that holds the tenant an event is about: a shadow property of the log's row. |
| [`AddTenancyEventLogTable(ModelBuilder, DatabaseFacade, string, string?, TimeSpan?, Action<EntityTypeBuilder<EventLogEntry>>?)`](#addtenancyeventlogtablemodelbuilder-databasefacade-string-string-timespan-actionentitytypebuildereventlogentry) | Maps the toolkit's event log into the context Tenancy lives in, with a [`TenantId`](#tenancyeventlogtable) column of the application's tenant id and an index on the tenant and the time a row was written, which is what a reader of one tenant's history pages by. |

#### `AddTenancyEventLogTable(ModelBuilder, DatabaseFacade, string, string?, TimeSpan?, Action<EntityTypeBuilder<EventLogEntry>>?)`

```csharp
public static ModelBuilder AddTenancyEventLogTable<TTenantId>(
    this ModelBuilder modelBuilder,
    DatabaseFacade database,
    string tableName = "EventLog",
    string? schema = "ddd",
    TimeSpan? keepFor = null,
    Action<EntityTypeBuilder<EventLogEntry>>? configure = null)
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

Maps the toolkit's event log into the context Tenancy lives in, with a [`TenantId`](#tenancyeventlogtable) column of the application's tenant id and an index on the tenant and the time a row was written, which is what a reader of one tenant's history pages by. Call it from `OnModelCreating` next to `AddTenancy`, and keep the events with the outbox's `KeepEventLog`:

```csharp
modelBuilder.AddTenancy(database: Database);
modelBuilder.AddDomainEventOutbox(Database);
modelBuilder.AddTenancyEventLogTable(Database);

options.UseOutbox<TenancyContext>(outbox => outbox
    .AddTenancyDomainEvents()
    .KeepEventLog(log => log.AddTenancyEventLog()));
```

Every row says which tenant its event is about, taken from the event itself, which every event of Tenancy's carries, and who acted, from the Tenancy user of the save: a seat, an operator, the system or a token ([`TenancyActedByAccessor`](#tenancyactedbyaccessor)). An event of the application's own that names no tenant gets the tenant the save runs in. The payload is the event as the outbox stores it: ids, permissions and dates, who made the change, and never what a tenant, a unit, a seat or a role is called. [`TenancyEventLogExtensions.AddTenancyEventLog<TTenantId, TSeatId, TUnitId, TRoleId>`](#addtenancyeventlogeventlogoptions) chooses the events that change access.

The rows are not kept to the caller's tenant by a query filter, since the toolkit's retention reads the table whole: code that reads the history names the tenant itself, and asks `tenancy.history.view` for the whole tenant first. On Postgres, `DTS.Tenancy.Postgres` writes the table's policies: a seat adds rows about itself in its tenant and reads its tenant's with that permission, and system work adds and reads its tenant's. It writes them with those of Tenancy's own tables, so the log belongs in the context that maps them: an export refuses it in any other, where it would be left without a policy.

The call without type arguments is generated into the project that declares the tenant class, and into the projects of its module (`TemplateRegistrationAttribute`). Everything else is `AddEventLog`'s: the table only grows, and its name, its schema and how long it keeps a row are that method's to explain.

**Parameters**

- `modelBuilder`: The model being built.
- `database`: The context's `Database`, read for its provider name only.
- `tableName`: The table to map to.
- `schema`: The schema to put it in, or `null` for the provider's default.
- `keepFor`: How long a row is kept before it may be deleted; `null`, the default, keeps every row.
- `configure`: Further configuration of the table, after the tenant's column is there.

**Type parameters**

- `TTenantId`: The application's tenant id.

**Exceptions**

- `ArgumentNullException`: `modelBuilder` or `database` is null.
- `ArgumentException`: `tableName` is empty or white space.
- `ArgumentOutOfRangeException`: `keepFor` is zero, negative or longer than a thousand years.

## Invitations

Namespace `DTS.Tenancy.EntityFramework`.

### `TenancyInvitationDigest<TInvitationId, TTenantId>`

```csharp
public sealed class TenancyInvitationDigest<TInvitationId, TTenantId>
    where TInvitationId : struct, IEntityId, IEquatable<TInvitationId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The digest of an invitation's token, in a table of its own next to the invitations: one row per invitation, written with it and never changed.

It is kept apart so that reading invitations never reads a digest. Whoever manages seats lists the invitations into their units; the digest is of no use to them, and a table nobody is let read gives it to nobody. On Postgres, `DTS.Tenancy.Postgres` writes this table no policy that lets a caller read it: whoever issues an invitation adds its row, and the one question asked of it, which invitation a digest is for, is answered by a function.

**Type parameters**

- `TInvitationId`: The application's invitation id.
- `TTenantId`: The application's tenant id.

| Member | Summary |
|---|---|
| `TInvitationId InvitationId { get; set; }` | The invitation the token is for. |
| `TTenantId TenantId { get; set; }` | The invitation's tenant, which the row is kept to its tenant by. |
| `byte[] Digest { get; set; }` | The SHA-256 digest of the token's bytes: 32 bytes, unique. |

## Start-up checks

Namespace `DTS.Tenancy.EntityFramework`.

### `TenancyChecks`

```csharp
public static class TenancyChecks
```

Checks an application can run against its Tenancy storage: that a context is wired so its saves are checked, and which permissions stored on roles the catalogue no longer knows.

`AddTenancy` registers them as start-up checks, by the names below, which a host runs with `services.RunStartupChecks()`: the catalogue builds, every registered context is wired as [`EnsureWired`](#ensurewireddbcontext) asks, and every permission a role holds that the catalogue does not know is logged as a warning. The methods stay for a host that runs them by hand.

| Member | Summary |
|---|---|
| `CatalogueBuildsCheck = "tenancy.catalogue-builds"` | The start-up check that the catalogue builds: asked for the first time at start-up, so a catalogue that does not hold together, two modules that declare one permission say, stops the start rather than the first request that needs it. Every module has added its permissions by then, whatever order they were registered in. |
| `ContextsWiredCheck = "tenancy.contexts-wired"` | The start-up check that every registered context that keeps rows to a tenant checks its saves ([`EnsureWired`](#ensurewireddbcontext)). Every context the container knows, so a module added later is checked without anyone remembering to add it; one without such rows passes as it is. |
| `UnknownStoredPermissionsCheck = "tenancy.unknown-stored-permissions"` | The start-up check that logs, as a warning, every permission a role holds that the catalogue does not know ([`UnknownStoredPermissionsAsync<TRole, TRoleId, TTenantId>`](#unknownstoredpermissionsasyncdbcontext-tenancycatalogue-cancellationtoken)): removed from the code rather than retired. Such a permission gives nothing and does no harm, so it refuses no start. It reads what is stored, so it runs with the checks of the database, and after those of Tenancy's own that prove it may read it. |
| [`EnsureWired(DbContext)`](#ensurewireddbcontext) | Throws when `context` has entity types kept to a tenant, Tenancy's own or those of `ScopeToTenant`, and its saves would not be checked: the context was configured with `UseDDDToolkitCore` and no `UseTenancy`, or without the toolkit, or `UseTenancy` was called before the toolkit's interceptors, or Tenancy is not registered at all, so `UseDDDToolkit` had no save check to add. |
| [`UnknownStoredPermissionsAsync(DbContext, TenancyCatalogue, CancellationToken)`](#unknownstoredpermissionsasyncdbcontext-tenancycatalogue-cancellationtoken) | The permissions stored on roles, in every tenant, that `catalogue` does not know: removed from the code rather than retired. |

#### `EnsureWired(DbContext)`

```csharp
public static void EnsureWired(DbContext context)
```

Throws when `context` has entity types kept to a tenant, Tenancy's own or those of `ScopeToTenant`, and its saves would not be checked: the context was configured with `UseDDDToolkitCore` and no `UseTenancy`, or without the toolkit, or `UseTenancy` was called before the toolkit's interceptors, or Tenancy is not registered at all, so `UseDDDToolkit` had no save check to add. `UseDDDToolkit` adds it in its place once `AddTenancy` is registered. The repositories call it before every save; call it at start-up, or before the save of a unit of work of your own, for every other context that keeps entities to a tenant.

A context without the save check at all lacks a part its model requires, since `ScopeToTenant` states it, and is told so in the words of `ContextPartRequirements`, which the toolkit refuses its first save with and the start-up check `entity-framework.toolkit-wired` as well: `AddTenancy` named where nothing registered Tenancy, `UseTenancy` where the context was given the base alone. What this adds is what only Tenancy knows: the order, and who acted.

Without it a context without the save check is silent: rows of another tenant are written and the stored rights are not. A save check added too early would check the rows before the domain event handlers changed them, and before the invariants had refused the save.

A context that keeps Tenancy's access history (`AddTenancyEventLogTable`) is refused as well when the accessor that says who acted is not Tenancy's: `AddTenancy` puts [`TenancyActedByAccessor`](#tenancyactedbyaccessor) around the accessor registered before it, and one registered after it takes its place. Every row of the history would then name the signed-in identity where it should name the seat, and on Postgres the history's policies would refuse a seat's save.

What the model holds is worked out once per model; the interceptors are read from the context's options each time, because two contexts of one type can be given different options.

**Parameters**

- `context`: The context to check.

**Exceptions**

- `ArgumentNullException`: `context` is null.
- `InvalidOperationException`: The context's saves would not be checked, or would be checked too early; or the context keeps the access history and another accessor than Tenancy's says who acted.

#### `UnknownStoredPermissionsAsync(DbContext, TenancyCatalogue, CancellationToken)`

```csharp
public static Task<IReadOnlyList<string>> UnknownStoredPermissionsAsync<TRole, TRoleId, TTenantId>(
    DbContext context,
    TenancyCatalogue catalogue,
    CancellationToken cancellationToken)
    where TRole : RoleAggregate<TRoleId, TTenantId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TTenantId : struct, IEntityId, IEquatable<TTenantId>
```

The permissions stored on roles, in every tenant, that `catalogue` does not know: removed from the code rather than retired. Such a permission gives no rights, and may stay on its role; this names them, so a start-up check can report them. The query reads the roles' permissions and nothing else, past every filter: a role an application's own filter hides still holds its permissions.

It is one of the few reads across tenants Tenancy makes: one query, on a context of its own made in a new scope of the application's services, as a user begun around it alone, so neither the caller of this method nor a transaction open on `context` decides who it runs as. Where the database keeps the rights ([`TenancyDatabaseOptions.DatabaseKeepsRights`](#tenancydatabaseoptions), as on Postgres with row level security), that caller is Tenancy's scoped system work in no tenant, a role the policies hold, and the query asks the database's function [`TenancyFunctionNames.RolePermissionsInUse`](#tenancyfunctionnames), which answers the permissions and nothing else of any role. Anywhere else it is the toolkit's `CurrentUserSnapshot.System`, the application itself, reading the roles' table.

**Parameters**

- `context`: A context of Tenancy's, resolved from the application's services: it names the context type and the services the read makes its own context from, and is not queried itself.
- `catalogue`: The catalogue the application runs with.
- `cancellationToken`: Cancels the query.

**Returns**: The unknown permissions, each once, in ordinal order.

**Exceptions**

- `ArgumentNullException`: `context` or `catalogue` is null.
- `InvalidOperationException`: `context` was not made by the application's services.
