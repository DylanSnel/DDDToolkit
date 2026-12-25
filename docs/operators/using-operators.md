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

`AddOperators` declares the roles. Each role has a key and its permissions. `AddOperatorAccess` adds the check of
`[RequiresOperatorPermission]` to the requests of one module.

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

## A request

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
| `AdminsManageTheOperators` | an operator with the role `admin` | adds and changes operators |
| `OperatorWorkManagesTheOperators` | system work with the scope `OperatorWork.Scope` | reads, adds and changes every operator. The seeder adds the first operator through this rule. |

The access check reads the grants of the caller through these rules, so every operator needs a rule that lets the operator read
their row. A rule that reads the row of the caller in the table `Operators` calls an access function, because a policy cannot read its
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

[RowAccess<Operator>(RowOperations.Create | RowOperations.Change, To = [RowAccessRoles.TokenPrefix + "operator"])]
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

## Refusals

| Code | When |
|---|---|
| `Operators.Caller.NotAnOperator` | The caller is no active operator. |
| `Operators.Caller.NotPermitted` | No role of the operator has the permission. |
| `Operators.Operator.NotFound` | No operator has the id. |
| `Operators.Operator.NotActive` | The operator left, so the operator gets no role and cannot leave again. |
| `Operators.Operator.Offboard-Self` | An operator would offboard themself. |
| `Operators.Role.Revoke-Self` | An operator would revoke a role of themself. |
| `Operators.Role.Unknown` | `AddOperators` declares no role with the key. |
| `Operators.Role.Granted` | Another request gave the operator the role while this request ran. |
| `Operators.Address.Taken` | Another request gave the address to another operator while this request ran. |
