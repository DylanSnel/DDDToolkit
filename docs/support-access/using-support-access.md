---
title: Asking for access and giving consent
sidebar_label: Asking and consenting
---

# Asking for access and giving consent

This page adds Support access to the module `Tenants`, the module with the classes of Tenancy. The Tenancy sample of DTS Pro has the
same code. [The overview](overview.md) describes the scope of Support access.

## The classes

The application declares its request, its consent, its session and their ids. The templates add the members.

**Tenants.Domain/SupportAccess.cs**

```csharp
[EntityId<Guid>("SPR")]
public readonly partial record struct SupportRequestId;

[EntityId<Guid>("SPC")]
public readonly partial record struct SupportConsentId;

[EntityId<Guid>("SPS")]
public readonly partial record struct SupportSessionId;

[SupportRequestAggregate<SupportRequestId>]
public sealed partial class SupportRequest;

[SupportConsentAggregate<SupportConsentId>]
public sealed partial class SupportConsent;

[SupportSession<SupportSessionId>]
public sealed partial class SupportSession;
```

## The registration

Put the three tables in the context that has the tables of Tenancy. The database function `current_seat()` reads the session, the
consent and the seat in one query.

**Tenants.Infrastructure/TenantsInfrastructure.cs**

```csharp
services.AddSupportAccess();                                 // the settings and SupportReadOnlyBehavior
services.AddSupportAccessEntityFramework<TenantsContext>();  // ISupportAccessService
outbox.AddSupportAccessDomainEvents();
```

**Tenants.Infrastructure/TenantsContext.cs**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.AddTenancy();
    modelBuilder.AddSupportAccess();
}
```

Add a migration for the three tables. The next build also writes a new access migration, with the version of `current_seat()` that reads the
session.

`AddSupportAccess(options => options.ConsentLifetime = TimeSpan.FromHours(2))` makes a consent shorter.

The browser checks the cross-origin resource sharing (CORS) policy of the host when the web app and the API have different origins. For
example, the web app runs on `https://app.harborworks.example` and the API on `https://api.harborworks.example`. The CORS policy then allows
the header `Support-Session`:

**Host/Requests/BrowserCors.cs**

```csharp
policy.WithHeaders("Authorization", "Content-Type", TenantHeader.Name, TenantHeader.SupportSession);
```

## The requests of an operator

`[Operator]` requires an operator. The access check runs the handler of such a command as operator work in the tenant
that the command names. Operator work is system work that is recorded as the operator. `ICurrentUser` has no id in operator work,
so the handler calls `CurrentOperator.ForSupport`.

`[RequiresOperatorPermission]` requires a role with the permission. In the sample, the permission is `platform.tenants.support`
and the role `admin` has it. An application without [Operators](../operators/overview.md) leaves this attribute out.

**Tenants.Application/SupportAccess/RequestSupportAccess/RequestSupportAccess.cs**

```csharp
[Operator]
[RequiresOperatorPermission(TenantOperatorPermissions.Support)]
public sealed partial record RequestSupportAccessCommand([ForTenant] TenantId Tenant, SupportReason Reason)
    : IResultCommand<SupportRequest>, ITenantsRequest;

public sealed class RequestSupportAccessCommandHandler(ISupportAccessService support, ICurrentUserSource requests)
    : IResultCommandHandler<RequestSupportAccessCommand, SupportRequest>
{
    public async ValueTask<Result<SupportRequest>> Handle(RequestSupportAccessCommand command, CancellationToken cancellationToken)
        => await support.RequestAsync(command.Tenant, CurrentOperator.ForSupport(requests), command.Reason, cancellationToken);
}
```

`CurrentOperator.ForSupport` is a method of the application. The method returns a `SupportOperator` with the user id and the name of
the operator. The method reads the user id from `TenancyUsers.Ambient`, and the name from the token through `ICurrentUserSource`. The
tenant sees the name. Take the name from a source that the operator cannot change, such as the table of
[Operators](../operators/overview.md).

## The requests of a seat

`ISupportAccessService` checks no permission. The attribute on the request names the permission. In the sample, a seat with
`tenancy.settings.manage` answers a request and gives consent.

**Tenants.Application/SupportAccess/AllowSupportAccess/AllowSupportAccess.cs**

```csharp
[RequiresPermission(TenancyPermissions.SettingsManage)]
public sealed record AllowSupportAccessCommand(SupportNote? Note, SupportRequestId? Request)
    : IResultCommand<SupportConsent>, ITenantsRequest;

public sealed class AllowSupportAccessCommandHandler(ISupportAccessService support, TenancyAccessManager tenancy)
    : IResultCommandHandler<AllowSupportAccessCommand, SupportConsent>
{
    public async ValueTask<Result<SupportConsent>> Handle(AllowSupportAccessCommand command, CancellationToken cancellationToken)
        => await support.AllowAsync(tenancy.CurrentTenant.Id, tenancy.CurrentTenant.Seat, command.Note, command.Request, cancellationToken);
}
```

The command takes no seat, so a seat gives consent for itself only.

## The steps of a session

The diagram shows the messages from the request to the refusal after the revocation. Purple: the request and the consent; green: the
session.

```mermaid
sequenceDiagram
    participant Orla
    participant App as Application
    participant Ada
    rect rgba(91, 46, 201, 0.10)
        Orla->>App: RequestSupportAccessCommand
        Ada->>App: AllowSupportAccessCommand
    end
    rect rgba(31, 138, 91, 0.10)
        Orla->>App: StartSupportSessionCommand
        App-->>Orla: id of the session
        Orla->>App: a query with Support-Session
        App-->>Orla: the rows that Ada reads
    end
    Ada->>App: RevokeSupportAccessCommand
    Orla->>App: a query with Support-Session
    App-->>Orla: Tenancy.Support.Ended
```

The client leaves out the header `Support-Session` when the client ends the session. The access check refuses
every command with the header, also the command that ends the session.

## The methods of `ISupportAccessService`

| Method | What it does |
|---|---|
| `ListOpenRequestsAsync(tenants, ct)` | Reads the open requests, newest first. When `tenants` is `null`, the method reads the requests of every tenant. |
| `ListLiveConsentsAsync(tenants, ct)` | Reads the live consents, newest first. When `tenants` is `null`, the method reads the consents of every tenant. |
| `RequestAsync(tenant, by, reason, ct)` | Asks a tenant for access. The method returns the open request of the operator when there is one, with the first reason. |
| `WithdrawAsync(tenant, request, operatorIdentity, ct)` | Withdraws a request of the operator. |
| `AllowAsync(tenant, seat, note, request, ct)` | Gives consent, and approves the request when the call names one. The method returns the live consent of the seat when there is one, with the same end. |
| `DeclineAsync(tenant, seat, request, ct)` | Declines a request. |
| `StartSessionAsync(consent, by, ct)` | Starts a session. The method returns the live session of the operator on the consent when there is one. |
| `EndSessionAsync(session, operatorIdentity, ct)` | Ends a session of the operator. A session that has ended does not change. |
| `RevokeAsync(tenant, by, ct)` | Revokes every live consent of the tenant and ends the sessions. The method returns the revoked consents. |
| `ListTenantsWithSessionOfAsync(operatorIdentity, ct)` | Reads the tenants in which the operator has a live session. |
| `EndSessionsOfAsync(tenant, operatorIdentity, ct)` | Ends the live sessions of the operator in one tenant. The method succeeds when the operator has no live session. |

When an operator leaves, call `ListTenantsWithSessionOfAsync` outside every tenant, and then `EndSessionsOfAsync` in each of these
tenants. One save writes rows of one tenant.

## Row access rules

The application writes the rules of `SupportRequest` and `SupportConsent`, because the application chooses the permission. The rules of the
sample are:

| Rule | Who | What |
|---|---|---|
| `SettingsManagersSeeTheSupportRequests` | a seat with `tenancy.settings.manage` | reads the requests to its tenant |
| `SettingsManagersAnswerTheSupportRequests` | a seat with `tenancy.settings.manage` | approves and declines the requests |
| `SettingsManagersSeeTheSupportConsents` | a seat with `tenancy.settings.manage` | reads the consents of its tenant |
| `SettingsManagersGiveTheirOwnSupportConsent` | a seat with `tenancy.settings.manage` | adds a consent for itself |
| `SettingsManagersRevokeEverySupportConsent` | a seat with `tenancy.settings.manage` | revokes the consents of its tenant |
| `OperatorsSeeEverySupportConsent` | an operator | reads the consents of every tenant |
| `SystemWorkGivesNoSupportConsent` | system work in a tenant | adds no consent |

The commands of an operator run as operator work. On Postgres, operator work uses the database role of system work in a tenant. The
policies of Tenancy let that role write every row of the tenant. The last rule is restrictive, so an operator cannot add a consent
for a seat:

**Tenants.Infrastructure/Access/SystemWorkGivesNoSupportConsent.cs**

```csharp
[RowAccess<SupportConsent>(RowOperations.Create, Restrictive = true, To = [RowAccessRoles.SystemIn])]
public static partial class SystemWorkGivesNoSupportConsent
{
    public static bool Allows(SupportConsent row, IRowUser user) => false;
}
```

[Row level security](../row-level-security.md) explains the rules.

### Limits that the package adds

A rule for an update covers every column of a row. A seat with `tenancy.settings.manage` can also write to the tables without the
application, for example through the Data API of Supabase. The package therefore adds two limits to every application.

After the insert, `AddSupportAccess` fixes every column that the table below does not list, such as the seat, the operator and the
end time. The access file grants no role an `UPDATE` of a fixed column:

| Table | Columns that an update can change |
|---|---|
| `SupportRequests` | `Status`, `AnsweredAt`, `AnsweredBy` and `Version` |
| `SupportConsents` | `RevokedAt`, `RevokedBy` and `Version` |
| `SupportSessions` | `EndedAt` and `EndReason` |

The access file also has four restrictive policies for a signed-in user:

| Policy | What the policy refuses |
|---|---|
| `A revoked consent stays revoked` | a change of a revoked consent |
| `An ended session stays ended` | a change of an ended session |
| `Seats add no support session` | a new session |
| `Seats delete no support session` | the deletion of a session |

For example, Ada can revoke a consent. Ada cannot move the consent to the seat of Juno or extend the consent.

## Domain events

The events hold ids. The events of a request and of a session also hold the user id of the operator. The outbox stores each event and
sends none of them. Write an [`IOutboundIntegrationEvent`](../integration-events.md) class to send an event to another module, for
example to notify the seats of a new request.

| Event | When |
|---|---|
| `SupportRequested` | An operator asks a tenant for access. |
| `SupportRequestAnswered` | A seat approves or declines a request. |
| `SupportRequestWithdrawn` | The operator withdraws a request. |
| `SupportConsentGiven` | A seat gives consent. |
| `SupportConsentRevoked` | A seat revokes a consent. |
| `SupportSessionStarted` | An operator starts a session. |
| `SupportSessionEnded` | The operator ends the session, a seat revokes the consent, or the operator left. A session that expires raises no event. |

## Refusals

| Code | When |
|---|---|
| `Tenancy.Support.Ended` | The header `Support-Session` names no live session of the caller in the tenant. |
| `Tenancy.Support.ReadOnly` | A request in a session is a command, or a query saves a change. |
| `SupportAccess.Request.NotFound` | The tenant has no request with the id, or the request is of another operator. |
| `SupportAccess.Request.Closed` | A seat answered the request, the operator withdrew the request, or the request expired. |
| `SupportAccess.Request.Open` | Another request of the same operator for the tenant was saved while this request ran. |
| `SupportAccess.Consent.NotFound` | No consent has the id. |
| `SupportAccess.Consent.Ended` | The consent expired, or a seat revoked the consent. |
| `SupportAccess.Session.NotFound` | The operator has no session with the id. |
| `SupportAccess.Session.Live` | Another session of the same operator on the consent was saved while this request ran. |
