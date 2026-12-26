---
title: "Tenancy: tenant domains"
sidebar_label: Tenant domains
---

# Tenancy: tenant domains

A tenant domain is a mail domain, such as `harborworks.example`, that a tenant claims and proves it owns with a DNS TXT
record. A verified domain tells the sign-in screen which tenant an address belongs to, and whether that tenant
requires sign-in through its identity provider (single sign-on, SSO). Tenant domains are off until you turn them on.
The words are defined in the [overview](overview.md).

## What a tenant domain is

Harbor Works claims `harborworks.example`. Ada administers Harbor Works, so she holds `tenancy.settings.manage` for the
whole tenant. She adds the domain, places its token as a TXT record at the domain, and checks it.

A tenant domain holds:

- the domain, as a `DomainName`, trimmed and lowercase;
- the verification token, such as `dts-verify=3f9c0e7a5b1d4e8f9a2c6b0d7e1f3a5c`;
- when the domain was verified, in `VerifiedAt`, or nothing;
- when it was last checked, and what that check found, in `LastCheckedAt` and `LastCheckResult`;
- whether SSO is enforced, in `IsSsoEnforced`;
- who may join the tenant through the domain, in `JoinPolicy`, `JoinUnitId` and `JoinRole`
  ([Joining through a verified domain](joining.md)).

The diagram shows the states of a domain (purple: the domain; green: verified; red: refused).

```mermaid
flowchart LR
    add["<b>AddAsync</b><br/><small>new token</small>"] --> unverified["<b>Unverified</b><br/><small>no VerifiedAt</small>"]
    unverified -->|"CheckAsync, record found"| verified["<b>Verified</b><br/><small>VerifiedAt set</small>"]
    unverified -->|"CheckAsync, other tenant first"| elsewhere["<b>VerifiedElsewhere</b><br/><small>stays unverified</small>"]
    verified -->|ChangeSsoAsync| sso["<b>SSO enforced</b><br/><small>IsSsoEnforced</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class unverified strong
    class verified,sso good
    class elsewhere bad
```

- Two tenants may hold the same unverified domain, for example a production tenant and its test tenant. One tenant
  holds a domain once.
- One tenant at most has a domain verified. A unique index on the domain, filtered to verified rows, enforces this
  rule in the database as well.
- A verified domain stays verified. A later check of a verified domain changes nothing.
- SSO can only be enforced on a verified domain. The aggregate holds this rule, and a check constraint holds it in
  the database.

## Turning tenant domains on

You need one class of yours and three calls:

```csharp
// Harbor.Tenants.Contracts
[EntityId<Guid>] public readonly partial record struct TenantDomainId;

// Harbor.Tenants
[TenantDomainAggregate<TenantDomainId>] public sealed partial class TenantDomain;

// In the context, after AddTenancy. Adds one table, TenantDomains.
modelBuilder.AddTenancyDomains<TenantDomain, TenantDomainId>(database: Database);

// In the registration, after AddTenancy. The generator writes this call for your classes.
services.AddTenancyDomains<HarborTenancyContext>(options => options.TokenPrefix = "harbor-verify");

// In the outbox, next to AddTenancyDomainEvents.
outbox.AddTenancyTenantDomainEvents<TenantDomainId>();
```

- A context that names its tables passes the same `TenancyTableNames` as it passes to `AddTenancy`. The table name is
  `TenancyTableNames.TenantDomains`.
- `database: Database` names the provider. On Postgres, SQLite and SQL Server the mapping then adds the filtered unique
  index and the three check constraints. Without `database:`, or on another provider, the model has the unique index on the
  tenant and the domain only.
- `services.AddTenancyDomains<TContext>()` registers `TenantDomainService`, which the generator writes for your
  classes beside the other services, and the DNS lookup. The generator writes both only in a project that declares a
  tenant domain class.
- A database in use needs a migration. On Postgres it also needs a new export of the access files.

The options of `TenancyDomainOptions` and their defaults:

| Option | Default | What it sets |
|---|---|---|
| `TokenPrefix` | `dts-verify` | The text before the `=` of every new token. An application that moves domains from an older system keeps that system's prefix, so existing TXT records stay valid. |
| `CheckInterval` | 30 seconds | The time between two checks of one domain. |
| `Resolvers` | Cloudflare and Google | The DNS-over-HTTPS resolvers the lookup asks, each the address of its JSON API. |
| `ResolverTimeout` | 5 seconds | The time one resolver gets to answer. |

## Adding and checking a domain

`TenantDomainService.AddAsync` adds an unverified domain with a new token. The token is the prefix, `=` and 32
hexadecimal characters. Your screen shows the token, and the person who manages the domain places it as a TXT record
at the domain.

`CheckAsync` looks up the TXT records of the domain and stores what it found in `LastCheckResult`:

| Result | Meaning |
|---|---|
| `Verified` | A TXT record holds the token, and no other tenant verified the domain. `VerifiedAt` is set. |
| `RecordNotFound` | The resolvers answered, and no TXT record holds the token. |
| `LookupFailed` | No resolver answered. The check found out nothing. |
| `VerifiedElsewhere` | A TXT record holds the token, and another tenant verified the domain first. |

```csharp
public sealed class CheckDomainHandler(ITenantDomainService domains) : IResultCommandHandler<CheckDomain, TenantDomain>
{
    public async ValueTask<Result<TenantDomain>> Handle(CheckDomain command, CancellationToken cancellationToken)
        => await domains.CheckAsync(command.Domain, cancellationToken);
}
```

- `CheckAsync` refuses a second check of one domain within `CheckInterval` with `Tenancy.Domain.Check-TooSoon`. The
  refusal carries `RetryAfterSeconds`.
- The lookup is `IDomainTxtLookup`. The default, `DnsOverHttpsTxtLookup`, asks every resolver at once, and a record
  that one of them returns counts. Register your own `IDomainTxtLookup` before `AddTenancyDomains` to replace it, for
  example with fixed records in development.
- `FindAsync` of the lookup takes the domain as a `DomainName` and the value of the token as text.
- Two checks at two tenants can find the record at the same moment. The filtered unique index then refuses the
  second save with `Tenancy.Domain.VerifiedElsewhere`.

## SSO and the login policy

`ChangeSsoAsync` turns SSO on or off for a verified domain. It refuses an unverified domain with
`Tenancy.Domain.NotVerified`. Tenancy stores the setting. Your application enforces it where your identity provider
issues tokens. On Supabase Auth, for example, an access token hook calls the database function `login_policy` and
refuses a password session for an address on an enforced domain.

`LoginPolicyAsync` returns the login policy of an address: the tenant that verified its domain, the tenant's slug and
`IsSsoEnforced`. It returns `null` for an address whose domain no active tenant verified. The sign-in screen asks it
after Ada types `ada@harborworks.example` and before she signs in.

```csharp
[AllowAnonymous]
public sealed record GetLoginPolicy(string Address) : IQuery<LoginPolicy<TenantId>?>;

public sealed class GetLoginPolicyHandler(ITenantDomainService domains) : IQueryHandler<GetLoginPolicy, LoginPolicy<TenantId>?>
{
    public async ValueTask<LoginPolicy<TenantId>?> Handle(GetLoginPolicy query, CancellationToken cancellationToken)
        => await domains.LoginPolicyAsync(query.Address, cancellationToken);
}
```

- `LoginPolicyAsync` needs no caller. It reads across tenants as system work, so a request without a token can send
  it.
- The answer holds the tenant's id and slug, and no name. Your application reads the name where it needs one.
- `TenantId` has `[Bookkeeping]`, so the GraphQL type `LoginPolicy` has the fields `tenantSlug` and `isSsoEnforced`.
- An address without an `@`, or with a domain that is not well formed, gets `null`.

## Who may manage domains

Every command requires `tenancy.settings.manage` for the whole tenant. Ada holds it as an administrator. Rhea manages
grants at North and does not hold it, so `AddAsync` refuses her with `Tenancy.NotPermitted`.

- `ListAsync` returns the domains of the current tenant to a seat that holds `tenancy.settings.manage`. It returns an
  empty list to every other seat.
- `RemoveAsync` deletes the domain and returns it as it was. A removed domain gives no login policy.
- An operator reads the domains of every tenant on Postgres and changes none. An application that lets its operators
  change a domain does so as system work in that tenant (`BeginSystemIn`).

The reference lists every member of `TenantDomainService` ([Tenant domains](reference/services.md#tenant-domains)).

## Refusals

| Refusal code | When |
|---|---|
| `Tenancy.Domain.Invalid` | The domain is not well formed, such as `harbor` or `harbor works.example`. |
| `Tenancy.Domain.Taken` | The tenant has the domain already. |
| `Tenancy.Domain.NotFound` | The domain is not one of the current tenant's. |
| `Tenancy.Domain.NotVerified` | SSO is turned on, or the join policy is opened, for an unverified domain. |
| `Tenancy.Domain.JoinTarget-Required` | A join policy other than `Closed` has no unit or no role. |
| `Tenancy.Role.NotForUnit` | The role of the join policy has the audience `RoleAudience.Resource`. |
| `Tenancy.Domain.Check-TooSoon` | The domain was checked less than `CheckInterval` ago. |
| `Tenancy.Domain.VerifiedElsewhere` | The save of a verification found the domain verified at another tenant. |

## Events

`tenancy.tenant-domain-added`, `tenancy.tenant-domain-verified`, `tenancy.tenant-domain-sso-changed`,
`tenancy.tenant-domain-join-policy-changed` and `tenancy.tenant-domain-removed` record [who acted](operators-and-history.md#access-history) and carry the domain's id
and name. They never carry the token. A domain changes no seat's permissions, so the access history does not keep
these events.

## Row level security on Postgres

On Postgres, [row level security](postgres.md) (RLS) applies the same rules in the database:

- The policy "Settings managers read their domains" lets a seat with `tenancy.settings.manage` at the tenant read the
  tenant's domains. "Settings managers write their domains" lets the same seat add, change and delete them.
- System work in the tenant reads and writes its domains. An operator's role reads every tenant's domains and writes
  none. An anonymous caller reads none.
- The function `login_policy(domain)` returns the tenant, its slug and `IsSsoEnforced` for a verified domain of an
  active tenant. The function `domain_verified_elsewhere(domain, tenant)` returns whether another tenant verified the
  domain. Both run with the rights of their owner, and only system work may execute them.
- The start-up checks cover the table and both functions.
