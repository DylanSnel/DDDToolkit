---
title: Declaring and changing operators
sidebar_label: Declaring and changing
---

# Declaring and changing operators

This page adds Operators to a module `Backoffice` with its own context. The Tenancy sample of DTS Pro has the same module.
[The overview](overview.md) describes the scope of Operators.

## The classes

The application declares its operator, its grant and their ids. The templates add the members.

**Backoffice.Domain/Operators.cs**

```csharp
[EntityId<Guid>("OPER")]
public readonly partial record struct OperatorId;

[EntityId<Guid>("OPGR")]
public readonly partial record struct OperatorRoleGrantId;

[OperatorAggregate<OperatorId>]
public sealed partial class Operator;

[OperatorRoleGrant<OperatorRoleGrantId>]
public sealed partial class OperatorRoleGrant;
```

A class can have more members, such as a phone number.

## The registration

The keys of the roles and the names of the permissions are constants of the application, because the registration, the
requests and the row access rules use them.

**Backoffice.Domain/OperatorNames.cs**

```csharp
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
```

`AddOperators` declares the roles. Each role has a key and its permissions. `AddOperatorAccess` adds the checks of
`[RequiresOperatorPermission]` and `[NoOperatorAccount]` to the requests of one module.

**Backoffice.Application/BackofficeApplication.cs**

```csharp
services.AddOperators(options => options
    .AddRole(OperatorRoles.Admin, OperatorPermissionNames.View, OperatorPermissionNames.Manage)
    .AddRole(OperatorRoles.Support, OperatorPermissionNames.View));
services.AddOperatorAccess<IBackofficeRequest>();
```

**Backoffice.Infrastructure/BackofficeInfrastructure.cs**

```csharp
services.AddOperatorsEntityFramework<BackofficeContext>();   // IOperatorService
services.AddOperatorsDataLoaders();                          // optional, IOperatorByIdDataLoader
outbox.AddOperatorsDomainEvents();
```

**Backoffice.Infrastructure/BackofficeContext.cs**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasDefaultSchema("backoffice");
    modelBuilder.AddOperators();
}
```

## A request that requires an operator permission

The attribute names the permission. The handler calls the service. `IOperatorService` checks no permission.

**Backoffice.Application/Staff/AddOperator/AddOperator.cs**

```csharp
[RequiresOperatorPermission(OperatorPermissionNames.Manage)]
public sealed record AddOperatorCommand(OperatorAddress Address, OperatorName Name) : IResultCommand<Operator>, IBackofficeRequest;

public sealed class AddOperatorCommandHandler(IOperatorService operators) : IResultCommandHandler<AddOperatorCommand, Operator>
{
    public async ValueTask<Result<Operator>> Handle(AddOperatorCommand command, CancellationToken cancellationToken)
        => await operators.AddAsync(command.Address, command.Name, cancellationToken);
}
```

### A request about the operator of the caller

`[OrOwn]` on the operator id lets an operator read their own row without the permission `platform.operators.view`. The access check lets the caller through when the id is the operator of the caller, or when a role of the caller
has the permission.

**Backoffice.Application/Staff/GetOperator/GetOperator.cs**

```csharp
[RequiresOperatorPermission(OperatorPermissionNames.View)]
public sealed record GetOperatorQuery([OrOwn] OperatorId Operator) : IResultQuery<Operator>, IBackofficeRequest;
```

The diagram shows the access check of `GetOperatorQuery`. Purple marks the request, green marks the two ways through, and red marks
the refusal.

```mermaid
flowchart LR
    request["<b>GetOperatorQuery</b><br/><small>[OrOwn] OperatorId</small>"]
    own["<b>Own row</b><br/><small>the id is Orla's operator</small>"]
    permission["<b>Permission</b><br/><small>platform.operators.view</small>"]
    refused["<b>Access.Refused</b><br/><small>neither of the two</small>"]
    request --> own
    request --> permission
    request --> refused
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class request strong
    class own,permission good
    class refused bad
```

The template marks the account of the operator with `[Owner]`, so the application registers nothing for `[OrOwn]`. The refusal
is `Access.Refused`, with the reasons of both requirements.

### Requests that an operator account may not send

An application can decide that an account is for an operator or for a customer, and never for both. `[NoOperatorAccount]`
refuses the account of an operator with `Operators.Caller.IsOperator`. Put the attribute on every request that gives the
caller a seat.

**Tenants.Application/Invitations/AcceptInvitation/AcceptInvitation.cs**

```csharp
[NoOperatorAccount]
public sealed partial record AcceptInvitationCommand([Secret] string Token) : IResultCommand<Seat>, ITenantsRequest;
```

The access check reads a claim of the token and reads no table, so the module of the request needs no access to the table
`Operators`. `RecognizeAccountsBy` names the claim. The attribute also requires a signed-in caller. The module of the request
calls `AddOperatorAccess`.

**Host/Program.cs**

```csharp
services.AddOperators(options => options
    .AddRole(OperatorRoles.Admin, OperatorPermissionNames.View, OperatorPermissionNames.Manage)
    .RecognizeAccountsBy("operator_account"));   // the claim has the value true
services.AddOperatorAccess<ITenantsRequest>();
```

The application writes the claim where the identity provider makes the token, for example in the custom access token hook of
Supabase Auth. A person who becomes an operator passes the access check until the next token. A request with the attribute
throws an `InvalidOperationException` when the application did not call `RecognizeAccountsBy`.

## The methods of `IOperatorService`

| Method | What it does |
|---|---|
| `ListAsync(ct)` | Reads every operator, sorted by name. The list includes the operators who left. |
| `ListAsync(ids, ct)` | Reads the operators with the ids. |
| `GetAsync(id, ct)` | Reads one operator. |
| `GetCallerAsync(ct)` | Reads the operator that the signed-in caller is. |
| `AddAsync(address, name, ct)` | Adds an operator without a role. The person needs no account yet. When an operator with the address exists, the method changes the name of that operator and adds no new operator. |
| `AddFirstAsync(address, name, role, ct)` | Adds the first operator with a role. The method changes nothing when the table has an operator. |
| `GrantRoleAsync(id, role, note, ct)` | Gives a role. The method changes nothing when the operator has the role. |
| `RevokeRoleAsync(id, role, reason, ct)` | Revokes a role. The method refuses an operator who revokes a role of themself. |
| `OffboardAsync(id, reason, ct)` | Records that an operator left, and revokes every role. The method refuses an operator who offboards themself. |
| `SignInAsync(identity, address, ct)` | Links the account to the operator at the first sign-in, and keeps the moment of every sign-in. |

`RevokeRoleAsync` and `OffboardAsync` refuse a change by an operator to their own row. An operator therefore cannot remove
their own permission to manage the operators.

An operator grants and revokes only roles whose permissions the operator has. `GrantRoleAsync` refuses a role with another
permission with `Operators.Role.ExceedsOwn`. `RevokeRoleAsync` and `OffboardAsync` do the same for a role that the other
operator has. System work without a person passes this rule.

## Roles that an operator adds and changes

An application can store the roles in a table, so that Orla adds the role `Customer care` in a screen. The application then
declares a role class and its id:

**Backoffice.Domain/OperatorRole.cs**

```csharp
[EntityId<Guid>("OPRO")]
public readonly partial record struct OperatorRoleId;

[OperatorRoleAggregate<OperatorRoleId>]
public sealed partial class OperatorRole;
```

`OperatorRoleDefinition` gives a role in code a name and a description. The role `admin` is fixed, so `IOperatorRoleService` refuses
a change of the role with `Operators.Role.Fixed`. The role `support` is a starter role, so Orla can change the role `support` later. The role `admin` also gets the permission `ManageRoles`, a new constant of `OperatorPermissionNames` with the
value `platform.roles.manage`:

**Backoffice.Application/BackofficeApplication.cs**

```csharp
services.AddOperators(options => options
    .AddRole(new OperatorRoleDefinition(OperatorRoles.Admin, OperatorPermissionNames.View, OperatorPermissionNames.Manage, OperatorPermissionNames.ManageRoles)
    {
        Name = OperatorRoleName.Create("Administrator"),
    })
    .AddRole(new OperatorRoleDefinition(OperatorRoles.Support, OperatorPermissionNames.View)
    {
        Name = OperatorRoleName.Create("Support"),
        IsStarter = true,
    }));
```

A stored role can have only permissions that a role in code has. Another permission gets `Operators.Permission.Unknown`. Give the fixed role every permission of the application.

**Backoffice.Infrastructure/BackofficeInfrastructure.cs**

```csharp
services.AddOperatorsEntityFramework<BackofficeContext>();
services.AddOperatorRolesEntityFramework<BackofficeContext>();   // IOperatorRoleService
```

**Backoffice.Infrastructure/BackofficeContext.cs**

```csharp
modelBuilder.AddOperators();
modelBuilder.AddOperatorRoles();   // the table OperatorRoles
```

The start-up task calls `SyncAsync` before `AddFirstAsync`, as system work:

| Role in code | What `SyncAsync` does |
|---|---|
| a fixed role | Writes the name, the description and the permissions of the code to the table at every start. |
| a starter role | Adds the role once. The method leaves a starter role in the table unchanged, also when an operator removed the role. |
| a fixed role that the code no longer declares | Removes the role. |

### The methods of `IOperatorRoleService`

| Method | What it does |
|---|---|
| `ListAsync(ct)` | Reads every role, sorted by name. The list includes the removed roles, because a revoked grant can name one. |
| `SyncAsync(ct)` | Writes the roles of the code to the table. |
| `AddAsync(name, description, permissions, ct)` | Adds a role. The key comes from the name, for example `customer-care`. |
| `RenameAsync(id, name, description, ct)` | Changes the name and the description. The key stays the same. |
| `ChangePermissionsAsync(id, permissions, ct)` | Replaces the permissions. The change takes effect at the next request of each operator with the role. |
| `RemoveAsync(id, ct)` | Removes a role that no operator has. The row stays in the table. |

`IOperatorRoleService` checks no permission, so the request has `[RequiresOperatorPermission]`. The service checks two
rules about the operator. An operator adds and removes only the permissions that the operator has. The service refuses another
permission with `Operators.Role.ExceedsOwn`. An operator does not change a role of themself.

## The first operator and the sign-in

A new environment has no operator, so nobody can send `AddOperatorCommand`. A start-up task adds the first operator as
system work, with the address from the configuration. `OperatorWork.Scope` is a constant of the application with the value
`operators`:

**Backoffice.Infrastructure/FirstOperatorSeeder.cs**

```csharp
using (access.BeginSystem(OperatorWork.Scope))
{
    await operators.AddFirstAsync(address, name, OperatorRoleKey.Create(OperatorRoles.Admin), cancellationToken);
}
```

The access check finds an operator by the id of the account. `SignInAsync` stores that id. Call the method after the
sign-in, as system work, and only with an address that the identity provider verified. An operator keeps the first account.
A later sign-in with another account and the same address gets `Operators.Caller.NotAnOperator`.

## Row access rules

The application writes the rules of the table `Operators`, because the application names its roles and its database role. The
rules of the Tenancy sample are:

| Rule | Who | What |
|---|---|---|
| `ActiveOperatorsSeeEveryOperator` | an active operator | reads every operator |
| `OperatorManagersChangeTheOperators` | an operator with the permission `platform.operators.manage` | adds and changes operators |
| `OperatorWorkManagesTheOperators` | system work with the scope `OperatorWork.Scope` | reads, adds and changes every operator. The seeder adds the first operator through this rule. |
| `ActiveOperatorsSeeEveryRole` | an active operator | reads every role |
| `RoleManagersChangeTheRoles` | an operator with the permission `platform.roles.manage` | adds and changes roles |
| `OperatorWorkManagesTheRoles` | system work with the scope `OperatorWork.Scope` | reads, adds and changes every role. `SyncAsync` writes through this rule. |

The access check reads the grants and the roles of the caller through these rules, so every operator needs a rule that lets
the operator read their row and the roles.

### Rules with stored roles

The package `DylansTechStack.Pro.Operators.Postgres` writes the access function `holds_operator_permission`. The function
reads the grants and the stored roles of the caller. A rule calls the function with `user.HoldsOperatorPermission`. The
marked list names the token roles whose database role may run the function:

**Backoffice.Infrastructure/OperatorRowAccess.cs**

```csharp
public static class BackofficeTokenRoles
{
    public const string Operator = "operator";

    [OperatorTokenRoles]
    public static IReadOnlyList<string> Operators { get; } = [Operator];
}

[RowAccess<Operator>(RowOperations.Create | RowOperations.Change, To = [RowAccessRoles.TokenPrefix + BackofficeTokenRoles.Operator])]
public static partial class OperatorManagersChangeTheOperators
{
    public static bool Allows(Operator @operator, IRowUser user) => user.HoldsOperatorPermission(OperatorPermissionNames.Manage);
}
```

The project that exports the migrations also references the package.

### Rules with roles in code only

The database has no copy of the permissions of a role in code. A rule therefore reads the key of the role in the grants. A
rule that reads the row of the caller in the table `Operators` calls an access function, because a policy cannot read its
table:

**Backoffice.Infrastructure/OperatorRowAccess.cs**

```csharp
[AccessFunction<Operator>("admins_i_am", Shape = AccessFunctionShape.Set)]
public static partial class AdminsIAm
{
    public static bool Allows(Operator @operator, IRowUser user)
        => @operator.IdentityId == user.Id
            && @operator.Status == OperatorStatus.Active
            && @operator.Grants.Any(grant => grant.RevokedAt == null && grant.Role == OperatorRoles.Admin);
}

[RowAccess<Operator>(RowOperations.Create | RowOperations.Change, To = [RowAccessRoles.TokenPrefix + BackofficeTokenRoles.Operator])]
public static partial class AdminsManageTheOperators
{
    public static bool Allows(Operator @operator, IRowUser user) => AdminsIAm.Ids(user).Any();
}
```

[Row level security](../row-level-security.md) explains the rules and the access functions.

## Domain events

The events hold ids and the key of the role. The outbox stores each event and sends none of them. Write an
[`IOutboundIntegrationEvent`](../integration-events.md) class to send an event to another module.

| Event | When |
|---|---|
| `OperatorAdded` | A new operator is added. |
| `OperatorRoleGranted` | An operator gets a role. |
| `OperatorRoleRevoked` | An operator loses a role, also by an offboarding. |
| `OperatorOffboarded` | An operator left. |
| `OperatorRoleAdded` | A role is added to the table. |
| `OperatorRoleRenamed` | A role gets another name or description. |
| `OperatorRolePermissionsChanged` | A role gets other permissions. The event holds the added and the removed permissions. |
| `OperatorRoleRemoved` | A role is removed. |

## Refusals

| Code | When |
|---|---|
| `Operators.Caller.NotAnOperator` | The caller is no active operator. |
| `Operators.Caller.NotPermitted` | No role of the operator has the permission. |
| `Operators.Caller.IsOperator` | The caller has the account of an operator, and the request has `[NoOperatorAccount]`. |
| `Operators.Operator.NotFound` | No operator has the id. |
| `Operators.Operator.NotActive` | The operator left, so the operator gets no role and cannot leave again. |
| `Operators.Operator.Offboard-Self` | An operator would offboard themself. |
| `Operators.Role.Revoke-Self` | An operator would revoke a role of themself. |
| `Operators.Role.Unknown` | The application has no role with the key. |
| `Operators.Role.ExceedsOwn` | A role has a permission that the operator who grants, revokes or changes the role does not have. |
| `Operators.Role.Change-Own` | An operator would rename a role of themself or change its permissions. |
| `Operators.Role.Fixed` | The role is fixed, so an operator cannot change or remove it. |
| `Operators.Role.InUse` | An operator has the role, so the role cannot be removed. |
| `Operators.Role.NotFound` | No stored role has the id, or the role is removed. |
| `Operators.Role.Name-Taken` | Another role has the name. |
| `Operators.Role.Key-Taken` | Another request added a role with the key while this request ran. |
| `Operators.Role.Name-Invalid` | The name is empty or has more than 100 characters. |
| `Operators.Role.Description-Invalid` | The description is empty or has more than 500 characters. |
| `Operators.Permission.Unknown` | No role in code has the permission. |
| `Operators.Role.Granted` | Another request gave the operator the role while this request ran. |
| `Operators.Operator.Address-Taken` | Another request gave the address to another operator while this request ran. |
