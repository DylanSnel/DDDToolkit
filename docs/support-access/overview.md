---
title: Support access
sidebar_label: Overview
slug: /support-access
---

# Support access

Support access is an optional part of [Tenancy](../tenancy/overview.md) of DTS Pro. The packages of Support access are separate from the packages of Tenancy. An operator reads what one seat of a
tenant reads, after that seat gave consent. For example, Ada of Harbor Works has a question about the project Pier 7. Orla works
for the company behind the application. Ada gives consent, and Orla opens the project with the permissions of Ada.

## Scope of Support access

- **Request.** An operator asks a tenant for access, with a reason. A request gives no access. A request stays open for 7 days.
- **Consent.** A seat gives consent for 8 hours. A seat can give consent with or without a request.
- **Session.** An operator starts a session on a live consent. The session ends with the consent, or earlier when the operator
  ends the session.
- **Read only.** The access check refuses every command in a session. A save in a session is refused as well.
- **Revocation.** A seat of the tenant revokes the consents of the tenant. The sessions on these consents end in the same save.

`SupportAccessOptions` changes the 7 days and the 8 hours. The application decides which seats may give consent and which operators
may ask, with the access attributes on its requests. The package has no screens and sends no mail.

## How the pieces connect

The diagram shows the classes of an application with Support access. Purple: the consent, which gives the access; grey: the seat,
which is a class of Tenancy.

```mermaid
classDiagram
    direction LR
    class SupportRequest {
        <<aggregate>>
        OperatorName, Reason
        Status
        ExpiresAt
    }
    class SupportConsent {
        <<aggregate>>
        SeatId, Note
        ExpiresAt
        RevokedAt, RevokedBy
    }
    class SupportSession {
        OperatorName
        StartedAt, ExpiresAt
        EndedAt, EndReason
    }
    class Seat
    SupportConsent ..> SupportRequest : approves one request, optional
    SupportConsent --> SupportSession : many sessions
    SupportConsent ..> Seat : reads as this seat
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    cssClass "SupportConsent" strong
    cssClass "Seat" muted
```

- **The request** holds the name of the operator and the reason. Orla asks Harbor Works for access because of a question about Pier 7.
- **The consent** names the seat that gave it. Ada gives consent, so the consent names the seat of Ada.
- **The session** holds the operator who works with the consent. Orla has one live session on the consent of Ada.
- **`ISupportAccessService`** changes the three classes and lists the open requests and the live consents. For example, `AllowAsync` gives the
  consent of Ada and approves the request of Orla.

## Access check of a session

The client of the operator sends two headers with each request: `Tenant` with the tenant, and `Support-Session` with the id of the
session. `UseTenantSelection()` of Tenancy reads both headers. The request then runs as the seat of the consent. The access check
reads the permissions of this seat. The operator reads no more than the seat reads.

The diagram shows the steps for a request with the header `Support-Session`. Purple: the check; green: the handler runs; red: the
refusal.

```mermaid
flowchart LR
    live{"<b>Live session?</b><br/><small>of this caller, in this tenant</small>"}:::strong
    query{"<b>Query?</b>"}:::strong
    seat{"<b>Permission?</b><br/><small>of the seat</small>"}:::strong
    runs["<b>The handler runs</b>"]:::good
    ended["<b>Refused</b><br/><small>Tenancy.Support.Ended</small>"]:::bad
    readonly["<b>Refused</b><br/><small>Tenancy.Support.ReadOnly</small>"]:::bad
    lacks["<b>Refused</b><br/><small>Tenancy.NotPermitted</small>"]:::bad
    live -- yes --> query
    query -- yes --> seat
    seat -- yes --> runs
    live -- no --> ended
    query -- no --> readonly
    seat -- no --> lacks
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
```

- The middleware reads the session from the database at every request. After Ada revokes the consent, the next request of Orla is
  refused.
- The session belongs to one operator. Another operator who sends the id of the session gets `Tenancy.Support.Ended`.
- `UseTenantSelection()` runs a request without the header `Support-Session` as the seat of the caller in the tenant of the header
  `Tenant`.

**On Postgres** the function `current_seat()` in the access files of Tenancy checks the session again for each statement. The function
returns the seat of the consent when the session is live and belongs to the caller. Every
[row level security (RLS)](../row-level-security.md) policy that calls `current_seat()` then gives the rows of that seat.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Tenancy.SupportAccess.Abstractions` | The value objects, such as `SupportReason` and `SupportOperatorName`. A contracts project can reference this package. |
| `DylansTechStack.Pro.Tenancy.SupportAccess` | The templates, `ISupportAccessService`, `SupportReadOnlyBehavior`, the domain events and the errors. The package contains no database code. |
| `DylansTechStack.Pro.Tenancy.SupportAccess.EntityFramework` | The tables `SupportRequests`, `SupportConsents` and `SupportSessions`, the repository and the registration of the service. |

The package does not need [Operators](../operators/overview.md). `SupportOperator` holds the user id and the name of an operator, and
the application fills in both.

## Detailed page

[Asking for access and giving consent](using-support-access.md) shows the classes, the registration, the requests, the row access
rules, the service, the events and the errors.
