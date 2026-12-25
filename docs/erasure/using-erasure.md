---
title: Requesting and carrying out an erasure
sidebar_label: Requesting and carrying out
---

# Requesting and carrying out an erasure

This page adds Erasure to an application with two modules. `Backoffice` keeps the requests, and `Tenants` erases the seat of a
person. The Tenancy sample of DTS Pro has the same modules. [The overview](overview.md) describes the scope of Erasure.

## The classes

The application declares its request, its step and their ids. The templates add the members.

**Backoffice.Domain/ErasureRequests.cs**

```csharp
[EntityId<Guid>("ERAS")]
public readonly partial record struct ErasureRequestId;

[EntityId<Guid>("ERST")]
public readonly partial record struct ErasureStepId;

[ErasureRequestAggregate<ErasureRequestId>]
public sealed partial class ErasureRequest;

[ErasureStep<ErasureStepId>]
public sealed partial class ErasureStep;
```

## The modules of a scope

The names of the scopes and the modules are constants in the contracts of `Backoffice`, because both modules use them.

**Backoffice.Contracts/ErasureNames.cs**

```csharp
public static class ErasureScopes
{
    public const string Seat = "seat";
}

public static class ErasureModules
{
    public const string Tenants = "tenants";
}
```

`AddModule` declares that a module has personal data of a scope. A request gets one step for each module of its scope.

**Backoffice.Application/BackofficeApplication.cs**

```csharp
services.AddErasure(options => options.AddModule(ErasureModules.Tenants, ErasureScopes.Seat));
```

**Backoffice.Infrastructure/BackofficeInfrastructure.cs**

```csharp
services.AddErasureEntityFramework<BackofficeContext>();   // IErasureService
outbox.AddErasureDomainEvents();
```

**Backoffice.Infrastructure/BackofficeContext.cs**

```csharp
modelBuilder.AddErasure();
modelBuilder.AddDomainEventInbox(Database, schema: "backoffice");   // receives the reports
```

## The request

The legal basis has 10 to 500 characters and says why the data of the person is erased. Write no name in the legal basis, because the request
stays after the erasure. `ManageErasure` is a new constant of `OperatorPermissionNames` with the value `platform.erasure.manage`.

**Backoffice.Application/Erasure/RequestErasure/RequestErasure.cs**

```csharp
[RequiresOperatorPermission(OperatorPermissionNames.ManageErasure)]
public sealed record RequestErasureCommand(ErasureScope Scope, Guid Subject, TenantId Tenant, ErasureLegalBasis LegalBasis)
    : IResultCommand<ErasureRequest>, IBackofficeRequest;

public sealed class RequestErasureCommandHandler(IErasureService erasure, ICurrentUser user)
    : IResultCommandHandler<RequestErasureCommand, ErasureRequest>
{
    public async ValueTask<Result<ErasureRequest>> Handle(RequestErasureCommand command, CancellationToken cancellationToken)
        => await erasure.RequestAsync(command.Scope, command.Subject, command.Tenant.Value, command.LegalBasis, user.Id, cancellationToken);
}
```

`IErasureService` checks no permission. `[RequiresOperatorPermission]` comes from [Operators](../operators/overview.md). An
application without Operators puts another access attribute on the request, such as `[RequiresPermission]`.

## The two integration events

`Backoffice` maps the domain event `ErasureRequested` to an integration event of its contracts. `Tenants` maps the domain event
`ErasureReported` of its receipt to the second integration event.

**Backoffice.Contracts/ErasureEvents.cs**

```csharp
[IntegrationEvent]
public sealed record ErasureRequestedV1(ErasureRequestId Request, ErasureScope Scope, Guid Subject, TenantId Tenant);

[IntegrationEvent]
public sealed record ErasureReportedV1(ErasureRequestId Request, ErasureModule Module, int Rows, ErasureRejection? Rejection);
```

[Integration events](../integration-events.md) describes the mapping classes, the outbox and the inbox.

## The handler of a module

A module that erases rows maps the table of the receipts and registers the event of the receipt.

**Tenants.Infrastructure/TenantsContext.cs**

```csharp
modelBuilder.AddErasureReceipts();
modelBuilder.AddDomainEventInbox(Database, schema: "tenancy");   // receives the requests
```

**Tenants.Infrastructure/TenantsInfrastructure.cs**

```csharp
outbox.AddErasureReceiptEvents();
```

The handler erases the rows and adds the receipt in one save. An erased row and its receipt are therefore both stored or both
absent. The table has a unique index on the request, and the handler skips a request that has a receipt.

**Tenants.Infrastructure/IntegrationEvents/EraseSeat.cs**

```csharp
[IntegrationEventConsumer("tenants.erasure")]
public sealed class EraseSeat(IServiceScopeFactory scopes, TenancyAccessManager tenancy, TimeProvider clock)
    : IIntegrationEventHandler<ErasureRequestedV1>
{
    public async Task HandleAsync(ErasureRequestedV1 contract, IntegrationEventMessage message, CancellationToken cancellationToken)
    {
        using var work = tenancy.BeginSystemIn(contract.Tenant);
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TenantsContext>();
        if (await context.Set<ErasureReceipt>().AnyAsync(receipt => receipt.Request == contract.Request.Value, cancellationToken))
        {
            return;
        }

        var seat = await context.Seats.SingleOrDefaultAsync(row => row.Id == new SeatId(contract.Subject), cancellationToken);
        seat?.Erase();   // the name becomes "Erased person"
        var rejection = seat is null ? ErasureRejection.Create("The person has no seat in the tenant.") : null;
        context.Add(new ErasureReceipt(
            contract.Request.Value, ErasureModule.Create(ErasureModules.Tenants), contract.Scope, contract.Subject,
            rows: seat is null ? 0 : 1, rejection, clock.GetUtcNow()));
        await context.SaveChangesAsync(cancellationToken);
    }
}
```

The inbox begins its transaction before the handler begins the system work in the tenant of the request. The handler therefore
opens a service scope of its own, and the context of that scope works in the tenant. The erased rows and the receipt are one
save. When the process stops after that save and before the save of the inbox, the inbox delivers the event again. The handler then finds the receipt and
skips the request.

The handler in the sample also deactivates the seat with `ISeatService`. The seat service begins a transaction and commits the
transaction only after a change that the service accepts. Call the seat service in a service scope of its own. A receipt in the same
scope is lost when the service refuses the change, for example because Leo is the last administrator of the tenant.

`seat.ForgetIdentity()` then removes the user id of the person from the deactivated seat. Leo can get a new invitation to Harbor
Works later. Leo then gets a new seat, and the erased seat keeps the name "Erased person". Without `ForgetIdentity()`, the
invitation reactivates the erased seat.

`Backoffice` records the report:

**Backoffice.Infrastructure/IntegrationEvents/RecordErasureReport.cs**

```csharp
var recorded = contract.Rejection is { } reason
    ? await erasure.RejectAsync(contract.Request, reason, cancellationToken)
    : await erasure.CompleteStepAsync(contract.Request, contract.Module, contract.Rows, cancellationToken);
```

## Copies of a person

A handler that copies a person from an integration event reads the receipts first:

**Notifications.Infrastructure/IntegrationEvents/CopyRecipient.cs**

```csharp
if (await context.IsErasedAsync(ErasureScope.Create(ErasureScopes.Seat), contract.Seat.Value, cancellationToken))
{
    return;
}
```

`IsErasedAsync` returns `false` for a receipt with a rejection.

## The methods of `IErasureService`

| Method | What it does |
|---|---|
| `ListAsync(ct)` | Reads every request with its steps, the newest first. |
| `ListAsync(ids, ct)` | Reads the requests with the ids. |
| `RequestAsync(scope, subject, tenant, legalBasis, requestedBy, ct)` | Adds a request with one step per module. The tenant is `null` for a scope without a tenant. |
| `CompleteStepAsync(id, module, rows, ct)` | Records the report of a module. A second report of the same module changes nothing. |
| `RejectAsync(id, reason, ct)` | Closes a running request as rejected. The method changes nothing on a closed request. |

## Row level security

The generator writes the row level security (RLS) policies of the table `ErasureReceipts`. System work with a scope reads and
adds receipts. Every other database role gets no privilege on the table. The project that exports the Supabase migrations needs a
reference to `DylansTechStack.Pro.Erasure.EntityFramework`. Without the reference, the generator writes no policy, and
the database refuses every receipt.

The application writes the `[RowAccess]` rules of the table `ErasureRequests`. The sample has one rule for an operator with the
permission `platform.erasure.manage` and one rule for the system work that records the reports.

## Domain events

| Event | When |
|---|---|
| `ErasureRequested` | A request was added. |
| `ErasureStepCompleted` | A module reported its rows. |
| `ErasureCompleted` | The last module reported. |
| `ErasureRejected` | A request was rejected. |
| `ErasureReported` | A module stored a receipt. The outbox of that module stores this event. |

The outbox sends an event only when the application maps the event to an integration event.

## Refusals

| Refusal code | When |
|---|---|
| `Erasure.Scope.Unknown` | No module is declared for the scope. |
| `Erasure.Request.Running` | A request for the same person and scope is running. |
| `Erasure.Request.NotFound` | No request has the id. |
| `Erasure.Module.Unknown` | The request has no step for the module. |
