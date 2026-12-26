---
title: "Tenancy: joining through a verified domain"
sidebar_label: Joining through a domain
---

# Tenancy: joining through a verified domain

A person with an address on a verified domain of a tenant can ask for a seat there without an invitation. The tenant
sets per domain whether a person can join through the domain, and which unit and role the person gets. Joining is off by default.
Joining needs [tenant domains](domains.md). The words are defined in the [overview](overview.md).

## The join policy of a domain

Harbor Works verified `harborworks.example`. Wren signs in as `wren@harborworks.example` and has no seat. The join policy
of the domain sets what happens when Wren joins:

| `JoinPolicy` | What happens when Wren joins |
|---|---|
| `Closed` | `JoinAsync` refuses with `Tenancy.Domain.Join-Closed`. A new domain has the policy `Closed`. |
| `OnApproval` | `JoinAsync` makes a pending join request. A seat that invites people at the join unit approves or declines the request. |
| `Open` | `JoinAsync` gives Wren a seat at once. |

Ada sets the policy with `TenantDomainService.ChangeJoinPolicyAsync`. For a policy other than `Closed`, pass a verified domain,
a unit and a role. A handler of the application passes the domain, the policy, the unit and the role:

**Harbor.Tenants.Application/Domains/ChangeDomainJoinPolicy/ChangeDomainJoinPolicy.cs, the call**

```csharp
var changed = await domains.ChangeJoinPolicyAsync(
    domain,
    JoinPolicy.OnApproval,
    unit: north,
    role: RoleKey.Create("observer"),
    cancellationToken);
```

- The domain stores the role by its `RoleKey`, in `JoinRole`. The key is the same in every environment, so you can
  copy a policy from a test environment to production. The unit is stored by its id, in `JoinUnitId`.
- The caller needs `tenancy.settings.manage` for the whole tenant. For a policy other than `Closed`, the caller also needs
  `tenancy.grants.manage` at the unit, and the caller must be able to give the role there by the rules of
  `SeatService.GrantAsync`.
- Under the policy `Closed`, `ChangeJoinPolicyAsync` clears the unit and the role.
- `ChangeJoinPolicyAsync` refuses an unverified domain with `Tenancy.Domain.NotVerified`, and a policy without a unit or a
  role with `Tenancy.Domain.JoinTarget-Required`.
- The role must have the audience `RoleAudience.Organization`. `ChangeJoinPolicyAsync` refuses a role for a resource
  with `Tenancy.Role.NotForUnit` ([The audience of a role](roles-and-permissions.md#the-audience-of-a-role)).

## States of a join request

The diagram shows the states of a join request (purple: the call and the request that
waits; green: the person has a seat; red: declined; grey: withdrawn).

```mermaid
flowchart LR
    join["<b>JoinAsync</b><br/><small>Wren, no seat yet</small>"] -->|OnApproval| pending["<b>Pending</b><br/><small>no DecidedAt</small>"]
    join -->|Open| approved["<b>Approved</b><br/><small>seat at North, observer</small>"]
    pending -->|ApproveAsync| approved
    pending -->|DeclineAsync| declined["<b>Declined</b><br/><small>with a reason</small>"]
    pending -->|WithdrawAsync| withdrawn["<b>Withdrawn</b><br/><small>by Wren</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class join,pending strong
    class approved good
    class declined bad
    class withdrawn muted
```

- A request keeps the unit and the role of the policy at the moment that Wren asked. A later change of the policy does
  not change a pending request.
- A request keeps the name of the tenant, because Wren cannot read the tenant without a seat.
- `ApproveAsync`, `DeclineAsync` and `WithdrawAsync` set `Address` of the request to `null`.
- A person has one pending request per tenant at most. `JoinService` refuses a second pending
  request. When `AddTenancyJoinRequests` gets `database:`, a filtered unique index also enforces this rule in the
  database.
- After a declined or withdrawn request, Wren can ask again.

## Turning joining on

You need a join request id, a join request class and three calls. Put each call after the call for tenant domains.

**Harbor.Tenants.Contracts/JoinRequestId.cs**

```csharp
[EntityId<Guid>] public readonly partial record struct JoinRequestId;
```

**Harbor.Tenants.Domain/JoinRequests/JoinRequest.cs**

```csharp
[JoinRequestAggregate<JoinRequestId>]
public sealed partial class JoinRequest
{
    public string DisplayName { get; private set; } = string.Empty;

    public void SetDisplayName(string displayName) => DisplayName = displayName;
}
```

**Harbor.Tenants.Infrastructure/HarborTenancyContext.cs, in `OnModelCreating`**

```csharp
// After AddTenancyDomains. Adds one table, JoinRequests.
modelBuilder.AddTenancyJoinRequests(database: Database);
```

**Harbor.Tenants.Infrastructure/TenantsInfrastructure.cs, in the registration**

```csharp
// After AddTenancyDomains.
services.AddTenancyJoinRequests<HarborTenancyContext>();

// In the outbox, next to AddTenancyTenantDomainEvents.
outbox.AddTenancyJoinRequestEvents();
```

- The generator writes the three calls and `JoinService` for your classes, in a project that sees a join request class.
- `DisplayName` is a field of the application. Tenancy keeps no name of a person. `JoinAsync` and `ApproveAsync` have a
  callback that sets the fields of the application.
- A database in use needs a migration. On Postgres the database also needs a new export of the access files.
- The migration also adds `JoinPolicy`, `JoinUnitId` and `JoinRole` to `TenantDomains`, for every application with tenant
  domains. Every existing domain gets the policy `Closed`.

## Asking to join a tenant

Wren has no seat, so the commands and queries for joining declare `[SignedIn]` and need no tenant. `ListJoinableAsync` returns the
tenant that verified the domain of an address. The list is empty when the join policy of the domain is `Closed`, or when
Wren has a seat in the tenant. This handler calls `JoinAsync`:

**Harbor.Tenants.Application/JoinRequests/JoinTenant/JoinTenant.cs**

```csharp
[SignedIn]
public sealed partial record JoinTenantCommand(TenantId Tenant, [Mask(4)] string DisplayName) : IResultCommand<JoinRequest>;

public sealed class JoinTenantCommandHandler(IJoinService joining, ICurrentUser user) : IResultCommandHandler<JoinTenantCommand, JoinRequest>
{
    public async ValueTask<Result<JoinRequest>> Handle(JoinTenantCommand command, CancellationToken cancellationToken)
        => await joining.JoinAsync(
            command.Tenant,
            user.Email,
            cancellationToken,
            configure: request => request.SetDisplayName(command.DisplayName),
            configureSeat: (seat, request) => seat.Rename(request.DisplayName));
}
```

- **Pass a verified address only.** Tenancy cannot check whether the identity provider verified the address. Read the
  address from the token and never from the request. When your identity provider signs in an account with an unproven
  address, pass `null` as the address. `JoinAsync` then refuses with `Tenancy.JoinRequest.Address-Unverified`.
- On Supabase Auth, do not read `user_metadata.email_verified` to decide whether an address is verified. The person can
  change `user_metadata`. Require a confirmed address in the settings of Supabase Auth instead.
- `configure` sets your fields on the request. `configureSeat` sets your fields on the new seat, under the policy `Open`.
  Nothing is saved when a callback throws.
- `ListMineAsync` returns the requests of the caller in every tenant, newest first. Wren reads there whether a request was
  approved, and the reason of a declined one.
- `WithdrawAsync` takes back a pending request of the caller.

## Approving and declining

`ListPendingAsync` returns the pending requests at the units where the caller holds `tenancy.seats.invite`, oldest first.
Rhea, who invites people at North, reads the requests for North and North Coast. Rhea does not read a request for South Bay.

**Harbor.Tenants.Application/JoinRequests/ApproveJoinRequest/ApproveJoinRequest.cs, the call**

```csharp
var approved = await joining.ApproveAsync(request, cancellationToken, (seat, asked) => seat.Rename(asked.DisplayName));
```

**Harbor.Tenants.Application/JoinRequests/DeclineJoinRequest/DeclineJoinRequest.cs, the call**

```csharp
var declined = await joining.DeclineAsync(request, reason: "Ask Ada for a seat", cancellationToken);
```

- `ApproveAsync` makes the seat, places it at the unit and grants the role, in one save.
- `ApproveAsync` needs `tenancy.seats.invite` and `tenancy.grants.manage` at the unit, and the caller must be able to give the role there.
- `ApproveAsync` refuses with `Tenancy.Domain.Join-Closed` when the tenant closed the policy or removed the domain after Wren
  asked. `DeclineAsync` still declines such a request.
- `DeclineAsync` needs `tenancy.seats.invite` at the unit. The reason has 500 characters at most.
- `ApproveAsync` and `DeclineAsync` return `Tenancy.JoinRequest.NotFound` for a request that the caller may not decide.

In a GraphQL field, read the pending requests through `PendingJoinRequestsByTenantDataLoader`
([DataLoaders](dataloaders.md)).

## Events

| Event | When | Use it to |
|---|---|---|
| `tenancy.tenant-domain-join-policy-changed` | The policy, the unit or the role of a domain changed. | Keep a record of the setting. |
| `tenancy.join-requested` | A request waits for approval. | Tell the people who can approve the request. |
| `tenancy.join-request-approved` | Somebody approved the request, or the policy was `Open`. `ByPolicy` is `true` when `JoinAsync` approved the request under the policy `Open`. | Tell the person. |
| `tenancy.join-request-declined` | Somebody declined the request. | Tell the person. |
| `tenancy.join-request-withdrawn` | The person took the request back. | Remove a notification. |

- The events carry no address. `ApproveAsync` and `DeclineAsync` clear the address on the request. An application that mails the
  person raises an event of its own in `configureSeat` or in the `configure` callback of `DeclineAsync`, where the request
  still has the address.
- The new seat raises the same events as a seat from `AddSeatAsync`, so the
  [access history](operators-and-history.md#access-history) shows the seat and its grant. The grant has the reason `join`.

## Refusals

| Refusal code | When |
|---|---|
| `Tenancy.Seat.Identity-Required` | The caller is no signed-in person. |
| `Tenancy.JoinRequest.Address-Unverified` | `JoinAsync` got no address. |
| `Tenancy.Domain.Join-Closed` | No active tenant has the id, the tenant did not verify the domain of the address, or the join policy of the domain is `Closed`. `JoinAsync` also returns this refusal when the unit or the role of the policy is archived. |
| `Tenancy.Seat.Identity-HasSeat` | The person has a seat in the tenant, suspended or deactivated seats included. |
| `Tenancy.JoinRequest.AlreadyPending` | The person has a pending request in the tenant. |
| `Tenancy.JoinRequest.NotFound` | The request does not exist, or the caller may not read it. |
| `Tenancy.JoinRequest.State` | The request is not pending any more. |

## Row level security on Postgres

On Postgres, [row level security](postgres.md) (RLS) applies the same rules in the database:

- The policy "Joiners read their own requests" lets a signed-in person read the requests with the identity of that person, also without a
  seat. "Inviters read join requests at their units" lets a seat read the requests at the units where the seat holds
  `tenancy.seats.invite`.
- Only system work of Tenancy writes the table. `JoinService` starts the system work after the checks of the caller's identity, the address and the policy.
- The function `joinable_tenants(domain, identity)` returns the tenant, the name and the slug of the tenant, and whether the join policy is `Open`.
  The function runs as `SECURITY DEFINER`, with the privileges of its owner. Only system work may execute `joinable_tenants`.
- At start-up, `TenancyPostgresChecks` refuses a `JoinRequests` table without RLS, and a `joinable_tenants` function that does not
  run with the privileges of its owner.
