---
title: "Tenancy: invitations"
sidebar_label: Invitations
---

# Tenancy: invitations

An invitation brings a person who has no account yet into a tenant. Invitations are off until you turn them on. The
words are defined in the [overview](overview.md).

## What an invitation is

An active seat belongs to a verified identity. A person without an account has no identity yet. Issuing an invitation
therefore creates the seat with the status `Invited` and no identity. The invitation holds:

- the e-mail address it is for;
- the kind of the seat ([Kinds of seat](your-module.md#kinds-of-seat));
- the unit the seat is placed at;
- the invited seat, in `SeatId`.

The roles are grants of the invited seat. `IssueAsync` places the seat at the unit and grants it one or more roles
there, optionally until an end. The seat, its placement, its grants and the invitation are written in one save. An
invited seat gets no rights, so it reaches nothing until the person accepts.

Accepting sets the identity of the invited seat and makes it `Active`. Cancelling or declining the invitation
deactivates the seat.
An invitation for a kind outside the organization makes an invited seat with no placement and no role
([Invitations from outside the organization](#invitations-from-outside-the-organization)).

The diagram shows the states of the invited seat (purple: the invited seat; green: active; red: deactivated).

```mermaid
flowchart LR
    issue["<b>IssueAsync</b><br/><small>seat, placement, grants</small>"] --> invited["<b>Invited</b><br/><small>no identity, no rights</small>"]
    invited -->|AcceptAsync| active["<b>Active</b><br/><small>identity set, rights apply</small>"]
    invited -->|CancelAsync or DeclineAsync| deactivated["<b>Deactivated</b><br/><small>no identity</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class invited strong
    class active good
    class deactivated bad
```

- The seat aggregate holds the rule: an `Invited` seat has no identity, an `Active` or `Suspended` seat has one, and a
  `Deactivated` seat may have either. On Postgres a trigger on `Seats` checks the same rule.
- `SeatService.ReactivateAsync` refuses a deactivated seat without an identity with `Tenancy.Seat.Identity-Required`.
- An invited seat stays invited when its invitation runs out. Cancel the invitation to deactivate the seat.

## Turning invitations on

You need one class of yours and three calls:

```csharp
// Shop.Tenants.Contracts
[EntityId<Guid>] public readonly partial record struct InvitationId;

// Shop.Tenants
[InvitationAggregate<InvitationId>] public sealed partial class ShopInvitation;

// In the context, after AddTenancy. Adds two tables: the invitations and the digests of their tokens.
modelBuilder.AddTenancyInvitations<ShopInvitation, InvitationId>();

// In the registration, after AddTenancy. The generator writes this call for your classes.
services.AddTenancyInvitations<ShopTenancyContext>();

// In the outbox, next to AddTenancyDomainEvents.
outbox.AddTenancyInvitationEvents<InvitationId>();
```

- A context that names its tables passes the same `TenancyTableNames` as it passes to `AddTenancy`.
- `services.AddTenancyInvitations<TContext>()` registers `InvitationService`, which the generator writes for your
  classes beside the other services. The generator writes both only in a project that declares an invitation class.
- A database in use needs a migration. On Postgres it also needs a new export of the access files.

## Issuing and accepting

`InvitationService.IssueAsync` returns the new invitation and its token. It returns the token this once. Your code
sends the token to the person. Accepting needs no tenant, because the token identifies the invitation and so its
tenant.

```csharp
public sealed class InviteColleague(InvitationService invitations, IShopMail mail)
{
    public async Task HandleAsync(string address, OrganizationUnitId unit, IReadOnlyList<RoleId> roles, CancellationToken cancellationToken)
    {
        var issued = (await invitations.IssueAsync(
            address, unit, roles, grantUntil: null, lifetime: null, cancellationToken)).Value;

        // The token goes in the link's fragment (after #). Browsers do not send the fragment, so no server log holds the token.
        await mail.SendAsync(address, $"https://shop.example/join#{issued.Token}", cancellationToken);
    }
}

// The page calls this route after the person signs in.
app.MapPost("/invitations/accept", async (
    AcceptInvitation request,
    InvitationService invitations,
    CancellationToken cancellationToken) =>
{
    var accepted = (await invitations.AcceptAsync(request.Token, verifiedAddress: null, cancellationToken,
        configure: seat => seat.Rename(request.DisplayName))).Value;
    return Results.Ok(new { tenant = accepted.Tenant.Slug.Value });
});
```

- The services return a `Result<T>`. A refusal, such as `Tenancy.Invitation.Lapsed`, is the result's error. `.Value`
  returns the value, or throws the refusal as an `ErrorException` for the host to turn into a status code.
- `IssueAsync` takes the unit and a list of role ids, at least one. It checks each role as `SeatService.GrantAsync`
  checks a role, in the order given, and grants a role named twice once. An overload takes one role, as an id or as
  your object. It returns an `IssuedInvitation` with your `Invitation` and its `Token`. An empty list is refused with
  `Tenancy.Invitation.Kind-Mismatch`. The seat is of the default kind, or of the kind inside the organization that
  `kind` names.
- `AcceptAsync` returns an `AcceptedInvitation` with your `Tenant` and the seat, now active. The seat's id is the
  invitation's `SeatId`. The next request names the tenant by `Tenant.Slug`.
- `ListOpenAsync` returns the open invitations as your invitation class, the soonest to end first.
- `CancelAsync` cancels one invitation, deactivates its invited seat and returns the invitation.

The reference lists every member of `InvitationService` ([Invitations](reference/services.md#invitations)).

## Previewing, declining and sending again

A person opens the link with the token before they sign in, and often before they have an account. Ada invites
wren@example.test into North. Wren opens the link, reads "Harbor Works invites you", and either accepts or declines.

- `PreviewAsync(token)` returns an `InvitationPreview`: the `State`, the `TenantName` (the organization's name), the
  invitation and the `Issuer` seat. It writes nothing. Any caller may call it, signed in or not, because the token is
  the proof.
- `DeclineAsync(token)` declines an open invitation whose time has not run out. In one save it sets the state to
  `Declined`, sets `ClosedAt`, forgets the address and deactivates the invited seat. It returns the same
  `InvitationPreview` with `Declined` set to `true`. Any caller may call it, signed in or not.
- `DeclineAsync` on an invitation in any other state writes nothing and returns its state with `Declined` set to
  `false`. A second decline is such a call. Your code tells the issuer only when `Declined` is `true`.
- `PreviewAsync` and `DeclineAsync` return `State` `Unknown` for a text that is no token, or the token of no
  invitation. They never refuse a token.
- `ReissueAsync(invitation, lifetime)` sends an invitation again. In one save it cancels the old invitation, which
  deactivates the old invited seat, and issues a new one with a new token. The new invitation has the same address,
  unit and kind, and the roles that the old invited seat holds at the unit, with the same end. The caller needs what
  `CancelAsync` and `IssueAsync` need. A refusal of the new invitation leaves the old one open.
- `ListAsync(includeClosed: true)` returns the invitations that `ListOpenAsync` would choose, and also the ones that
  lapsed or were accepted, cancelled or declined. The open ones come first, the soonest to end first. The closed ones
  follow, the last to close first. `ListAsync(includeClosed: false)` returns what `ListOpenAsync` returns.

`PreviewAsync` and `DeclineAsync` run as system work in the invitation's tenant, for the seat that issued it, as
`AcceptAsync` does. `InvitationPreview` holds the invitation and the issuer seat. Show a caller who is not signed in
only what the link already told them, such as the state and the tenant's name. `Invitation` and `Issuer` have
`[Bookkeeping]`, so the GraphQL type has only the fields `state`, `tenantName` and `declined`. An application that shows more,
such as the name of the issuer, adds a resolver to its type class.

`DeclineAsync` and `ReissueAsync` take a `configure` callback, as `IssueAsync` does. It runs before the save, so the
fields your invitation class adds change in the same save. `ReissueAsync` passes the old and the new invitation, to
copy such a field.

**Program.cs**

```csharp
app.MapPost("/invitations/decline", async (DeclineRequest request, InvitationService invitations, CancellationToken cancellationToken) =>
{
    var declined = await invitations.DeclineAsync(request.Token, cancellationToken);
    return Results.Ok(new { state = declined.State, tenant = declined.TenantName, declined = declined.Declined });
}).AllowAnonymous();
```

## Who may issue an invitation

Issuing adds the seat and grants each role, so it requires what those steps require:

- The issuer needs `tenancy.seats.invite` for the whole tenant, and `tenancy.grants.manage` at the unit.
  `tenancy.seats.manage` implies `tenancy.seats.invite`, so a seat that manages seats also invites. A role with
  `tenancy.seats.invite` and without `tenancy.seats.manage` invites people and suspends nobody.
- For each role that manages access, while containment is on, the issuer needs each of the role's access-managing
  permissions at the unit, until at least the end of the grant
  ([Who may give a role](roles-and-permissions.md#who-may-give-a-role)).
- A role that manages no access needs nothing more. Its grant may last longer than the issuer's grants.
- System work in the tenant may issue any invitation, because no seat's rights limit system work.

A seat with `tenancy.seats.invite` at the invitation's unit lists and cancels the invitation, whoever issued it. An
invitation from outside the organization has more readers ([below](#invitations-from-outside-the-organization)).
Every other seat gets `Tenancy.Invitation.NotFound`.

## What acceptance checks

The grants are checked once, when `IssueAsync` writes them. Accepting does not check the issuer again.

- An issuer that is suspended, or that can no longer give one of the roles, leaves the invitation as it is. To take
  the offer back, cancel the invitation, or revoke the grant of the invited seat with `SeatService.RevokeAsync`.
- The tenant and the unit must still be active. An inactive unit stops the acceptance with `Tenancy.Unit.NotActive`.
- An archived role does not stop the acceptance. A grant of an archived role gives no rights, as for any seat.
- The kind must still be declared, on the same side of the organization.

## Invitations from outside the organization

An invitation can bring in a person of a kind outside the organization. Harbor Works invites Mira, the site manager
of a client, as a `guest`. Rhea holds `tenancy.externals.invite` at North, so she invites Mira at North:

```csharp
Result<InvitationService.IssuedInvitation> issued = await invitations.IssueOutsideAsync(
    "mira@client.example", HarborSeatKinds.Guest, north, lifetime: null, cancellationToken,
    configure: invitation => invitation.ForSite(command.Site));
```

- `IssueOutsideAsync` requires `tenancy.externals.invite` at the unit. The permission manages no access, so a grants
  manager gives a role that holds it like any other role.
- The kind must be outside the organization. `IssueOutsideAsync` with a kind inside it, and `IssueAsync` with a kind
  outside it, are refused with `Tenancy.Invitation.Kind-Mismatch`. A kind the catalogue does not declare is refused with
  `Tenancy.Seat.Kind-Unknown`.
- The invitation keeps the unit it was issued at. Its invited seat is of the invitation's kind, with no placement and
  no grant.
- Accepting sets the identity of that seat and makes it active. The acceptance raises `tenancy.seat-added` and
  `tenancy.invitation-accepted`.
- Accepting does not check the issuer again. An invitation stays valid when its issuer loses
  `tenancy.externals.invite` at the unit. Cancel it to take it back.

**Your own fields.** What the invitation is for, such as a site or a project, is a field of your invitation class.
`configure` sets it before the save. A [column rule](../row-level-security.md#column-rules) on your invitation class
keeps the field fixed on Postgres. Your handler of `InvitationAccepted` reads the field and gives the new seat its
access in your module, for example a place on the project's crew through [Membership](../membership/overview.md).

**Who reads and cancels it.** A seat that holds `tenancy.externals.invite` at the invitation's unit lists every open
invitation from outside the organization at that unit, and cancels each of them. The issuer also lists its own
invitations from outside the organization. A seat with `tenancy.seats.invite` at the unit lists and cancels them, as
it does every invitation there. Every other seat gets `Tenancy.Invitation.NotFound`. On Postgres, the read policy and
a second update policy hold the same rule. The update policy changes an invitation from outside the organization from
open to cancelled, and to nothing else.

## An invitation your own code issues

A seat outside the organization issues no invitation itself. `IssueOutsideAsync` requires `tenancy.externals.invite` at
a unit, and such a seat holds nothing at a unit. A guest who manages the guests of a board brings in another guest
through a handler of yours:

1. **Your permission first.** The request requires your permission on the resource, here `boards.guests.manage` on
   the board, with `[OnResource]`.
2. **Then Tenancy's own work.** The handler issues the invitation as system work in the caller's tenant, done for the
   caller's seat (`access.BeginSystemIn(tenant, actingSeat)`), at the board's unit.

**`Harbor.Boards.Application/Boards/InviteGuest/InviteGuest.cs`**

```csharp
public sealed record InviteGuestCommand([OnResource(BoardPermissions.ManageGuests)] BoardId Board, string Address)
    : IResultCommand<InvitationService.IssuedInvitation>, IBoardsRequest;

public sealed class InviteGuestHandler(IBoardRepository boards, TenancyAccessManager access, IInvitationService invitations)
    : IResultCommandHandler<InviteGuestCommand, InvitationService.IssuedInvitation>
{
    public async ValueTask<Result<InvitationService.IssuedInvitation>> Handle(InviteGuestCommand command, CancellationToken cancellationToken)
    {
        // The request's check let the caller through, so the caller manages the board's guests.
        var board = await boards.FindAsync(command.Board, cancellationToken);
        if (board is null)
        {
            return Board.Codes.Refuse(MembershipRefusals.NotFound);
        }

        var caller = access.CurrentTenant;

        // Tenancy's own work in the caller's tenant, done for the caller's seat.
        using (access.BeginSystemIn(caller.Id, actingSeat: caller.Seat))
        {
            return await invitations.IssueOutsideAsync(command.Address, HarborSeatKinds.Guest, board.UnitId, lifetime: null, cancellationToken);
        }
    }
}
```

- **The check is your code.** Tenancy does not ask the caller's rights inside system work. A caller without your
  permission is refused before the system work begins.
- **The invitation records who it was for.** `IssuedAsSystem` is true, and `IssuedBy` is the caller's seat. The
  `tenancy.invitation-issued` event names the system acting for that seat.
- **Acceptance does not ask the issuer again** ([What acceptance checks](#what-acceptance-checks)). A guest who
  loses `boards.guests.manage` keeps the invitations it sent open. Your code cancels them, as system work, with
  `invitations.CancelAsync(invitation, cancellationToken)`. A cancelled invitation is refused with
  `Tenancy.Invitation.Cancelled`.
- **On Postgres the caller's own statement is refused.** An invitation row the guest writes past the handler fails
  with `42501`, because no policy lets a seat without `tenancy.externals.invite` add it. The same row written as system
  work goes through.
- **The guest then adds the new seat.** Once the person accepts, the guest adds the seat to the board through the
  member service ([A kind outside the organization that manages members](../membership/permissions-and-roles.md#a-kind-outside-the-organization-that-manages-members)).

## Who accepts

- The person must be signed in, with a verified identity and a token role that
  [holds seats](postgres.md#passing-the-tenant-to-postgres). An anonymous sign-in does not count. Otherwise the
  call fails with `Tenancy.Seat.Identity-Required`.
- An identity with an active or suspended seat in the tenant gets `Tenancy.Seat.Identity-HasSeat`. So nobody can
  invite themself into a role.
- An identity with a deactivated seat can get that seat back
  ([A person with a deactivated seat](#a-person-with-a-deactivated-seat)).
- The rest of the acceptance runs as system work in the invitation's tenant, for the issuing seat. The grants were
  written at issue, and record the issuer as their giver.
- `configure` sets the fields of your seat class. Tenancy stores no name for a seat, so this is where you set one.
  `configure` runs on the invited seat, before the seat gets its identity and before anything is saved. If it throws,
  nothing is accepted, and the invitation and the seat stay as they were.

### A person with a deactivated seat

Leo left Harbor Works, and an administrator deactivated Leo's seat. Later Rhea invites Leo again, for North with the
role Crew lead. Leo accepts the invitation with the same identity. `AcceptAsync` then gives Leo the old seat back.

The diagram shows what `AcceptAsync` does with both seats (purple: Leo's old seat; green: active; grey: the seat of the
invitation, which ends as a deactivated seat without an identity).

```mermaid
flowchart LR
    old["<b>Leo's old seat</b><br/><small>deactivated, old roles</small>"] -->|AcceptAsync| back["<b>Leo's old seat</b><br/><small>active, Crew lead at North</small>"]
    invited["<b>Seat of the invitation</b><br/><small>invited, Crew lead at North</small>"] -->|AcceptAsync| unused["<b>Seat of the invitation</b><br/><small>deactivated, no identity</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class old strong
    class back good
    class invited,unused muted
```

- The seat keeps its id and identity, so data that refers to the seat still refers to Leo.
- The seat loses its old placements and grants. The seat gets the placement and the grants of the invitation.
- The seat that the invitation made is deactivated, and `SeatId` of the invitation changes to Leo's seat.
- `configure` runs on Leo's old seat, before the seat becomes active.

`AcceptAsync` refuses a person with a deactivated seat in these cases:

| Case | Code |
|---|---|
| The invitation was issued before the seat was deactivated. | `Tenancy.Seat.Identity-HasSeat` |
| The person issued the invitation. | `Tenancy.Seat.Identity-HasSeat` |
| The seat has no value in `DeactivatedAt`, because the seat was deactivated before the application had that column. | `Tenancy.Seat.Identity-HasSeat` |
| The invitation is for another [kind of seat](your-module.md#kinds-of-seat). A seat keeps its kind. | `Tenancy.Invitation.SeatKind-Mismatch` |

In each of these cases, an administrator can call
[`ReactivateAsync`](roles-and-permissions.md#suspending-deactivating-and-reactivating-a-seat).

## The e-mail address

- The package sends nothing to the address, and finds no person by it.
- The package forgets the address once the invitation is accepted, cancelled or declined.
- Pass the address that your identity provider verified as `verifiedAddress`. Then an invitation for another
  address fails with `Tenancy.Invitation.Address-Mismatch`. The comparison ignores case.
- With `verifiedAddress: null`, anyone who holds the token and is signed in can accept.

## Lifetime and single use

| Option, in the `configure` of `AddTenancyInvitations` | Default |
|---|---|
| `DefaultLifetime`, when `IssueAsync` gets no `lifetime` | 7 days |
| `MinLifetime` | 10 minutes |
| `MaxLifetime` | 30 days |

- Registration refuses lifetimes out of order. `MinLifetime` must be more than zero and at most `DefaultLifetime`,
  and `DefaultLifetime` at most `MaxLifetime`.
- The grant an invitation offers must end later than the invitation.
- Each use compares the invitation's end with the clock. No job marks invitations as lapsed, so the seat of a lapsed
  invitation stays `Invited` until somebody cancels the invitation.
- When the same person sends the token again, the call returns the seat that the first acceptance made.
  `configure` does not run again.
- When two acceptances run at the same moment, one of them saves. The other fails with
  `ConcurrencyConflictException`, also when the database reports a duplicate key on `SeatRights` first. Sent again, it gets the result of the first acceptance: the seat, for the same
  person, or `Tenancy.Invitation.Used`, for another person.

| Code | Kind | When |
|---|---|---|
| `Tenancy.Invitation.NotFound` | Not found | No invitation has the token, or the text is not a token. |
| `Tenancy.Invitation.Lapsed` | Conflict | The invitation's time ran out. |
| `Tenancy.Invitation.Used` | Conflict | Somebody else accepted the invitation. |
| `Tenancy.Invitation.Cancelled` | Conflict | The invitation was cancelled. |
| `Tenancy.Invitation.Declined` | Conflict | The invitation was declined. |
| `Tenancy.Invitation.State` | Conflict | `CancelAsync` or `ReissueAsync` was called on an invitation that is no longer open. |
| `Tenancy.Invitation.Address-Invalid` | Invalid | `IssueAsync` got an address that is not one e-mail address of at most 254 characters. The `Field` argument is `address`. |
| `Tenancy.Invitation.Lifetime-Invalid` | Invalid | `IssueAsync` got a lifetime outside `MinLifetime` to `MaxLifetime`. The `Field` argument is `lifetime`. |
| `Tenancy.Invitation.Grant-EndsFirst` | Invalid | `IssueAsync` got a grant that would end before the invitation. The `Field` argument is `grantUntil`. |
| `Tenancy.Invitation.Kind-Mismatch` | Invalid | `IssueAsync` got a kind outside the organization, or `IssueOutsideAsync` a kind inside it. The `Field` argument is `kind`. |
| `Tenancy.Invitation.SeatKind-Mismatch` | Conflict | The person has a deactivated seat of another kind than the invitation. |
| `Tenancy.Seat.Kind-Unknown` | Invalid | The kind is not one of the catalogue's kinds. The `Field` argument is `kind`. |

A form shows an invalid code's text under the input that the [`Field`](names-and-languages.md#refusals-in-english-and-dutch)
argument names. [TenancyRefusals](reference/refusals.md#tenancyrefusals) in the reference lists all codes.

## The token

- `BearerTokens.New()` in the toolkit's core makes the token: 32 random bytes, written as 43 URL-safe characters
  (base64url without padding). You can use `BearerTokens` for links of your own too.
- The repositories keep only the token's SHA-256 digest. Nobody can guess 256 random bits, so the token needs no rate
  limit of its own. Nobody can reverse the digest, so the digest needs no salt.
- No event, refusal or log of the package holds the token as plain text. Keep it out of query strings, because servers
  log them.

### The token in the issued event

A handler of `tenancy.invitation-issued` sometimes needs the token, for example to mail the link after the commit. The
repositories keep only the digest, so nothing can read the token after `IssueAsync` returns. Register an
`IInvitationTokenProtector`, and `InvitationService` writes the encrypted token into `InvitationIssued.ProtectedToken`.
The outbox row then holds only the ciphertext.

The diagram shows the path of the token from `IssueAsync` to the mail (purple: the encrypted token; green: the plain
token in the link of the mail; grey: the steps that store no token).

```mermaid
flowchart LR
    issue["<b>IssueAsync</b><br/><small>makes the token</small>"] -->|Protect| outbox["<b>Outbox row</b><br/><small>InvitationIssued.ProtectedToken</small>"]
    outbox --> handler["<b>Your handler</b><br/><small>PublishAsync with ToAddress</small>"]
    handler --> text["<b>InvitationMailText</b><br/><small>calls Unprotect</small>"]
    text --> mail["<b>Mail</b><br/><small>link with the token</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class outbox,handler strong
    class mail good
    class issue,text muted
```

[A mail to an address](../communication/notifications.md#a-mail-to-an-address) has the code of the handler and of
`InvitationMailText`.

**Program.cs**

```csharp
builder.Services.AddInvitationTokenProtection();
```

- `AddInvitationTokenProtection()` of `DTS.Tenancy.AspNetCore` registers a protector on ASP.NET Core Data Protection
  with the purpose `DTS.Tenancy.InvitationToken`.
- The handler passes `issued.ProtectedToken` on unchanged. `InvitationMailText` reads the token back with
  `IInvitationTokenProtector.Unprotect(model.ProtectedToken)` when it composes the mail.
- `Protect` and `Unprotect` use the keys of ASP.NET Core Data Protection, called the key ring. Every host that reads
  the event needs the same key ring. Keep the key ring in a store that every host reads, such as the table in
  [The key ring in the table](../bff-session-store.md#the-key-ring-in-the-table), Azure Blob Storage or Key Vault.
- Without a registered protector, `ProtectedToken` is `null`.
- `ProtectedToken` carries `[Secret]`, so the event's `ToString()` prints `***` for it.

## Events

`tenancy.invitation-issued`, `tenancy.invitation-cancelled`, `tenancy.invitation-declined` and
`tenancy.invitation-accepted` record
[who acted](operators-and-history.md#access-history) and carry ids. They never carry the address.
`tenancy.invitation-issued` carries the kind, `SeatId`, `RoleIds` and `GrantUntil`. The list is empty for an invitation
from outside the organization. `tenancy.invitation-issued` also carries the encrypted token in `ProtectedToken` (see
[The token in the issued event](#the-token-in-the-issued-event)). The access history does not keep the invitation events. Issuing also raises
`tenancy.seat-invited` and the events of the placement and the grants. Accepting raises `tenancy.seat-added`, and
cancelling and declining raise `tenancy.seat-deactivated`. When a person gets a deactivated seat back, accepting raises
`tenancy.seat-reactivated` and the events of the placements and grants of that seat. Accepting also raises
`tenancy.seat-deactivated` for the seat that the invitation made. The access history keeps the seat's events.

## Row level security on Postgres

On Postgres, [row level security](postgres.md) (RLS) applies the same rules in the database:

- A seat that manages seats at the invitation's unit reads the invitation. A read rule of yours on your invitation
  class can add readers within the tenant.
- An invitation from outside the organization is also read by a seat with `tenancy.externals.invite` at its unit,
  and by its issuer.
- A seat that invites adds the invited seat, places it and deactivates it, through the policies "Inviters add invited
  seats", "Inviters place invited seats" and "Inviters stop invited seats". These policies apply only to a seat with
  the status `Invited`. The grants of the invited seat follow the policies for giving a role.
- A seat adds an invitation only when `SeatId` names an invited seat of the same tenant and kind. For an invitation
  inside the organization it needs `tenancy.seats.invite` and `tenancy.grants.manage` at the unit. A seat with
  `tenancy.externals.invite` at the unit adds an invitation from outside the organization.
- A seat that manages seats at the invitation's unit can change an open invitation, and only to cancel it. A seat
  with `tenancy.externals.invite` at the unit does the same for an invitation from outside the organization.
  Accepting and declining run as system work.
- The kind of each invitation is one the catalogue declares, on the side of the organization that the row says.
- A trigger keeps the invitation fixed (tenant, kind, unit, seat, end and issuer), for every database role. Only system
  work in the tenant can change the seat, in the update that accepts the invitation.
- No caller's role reads the token digests, an operator's role included. The database function
  `invitation_of_digest` returns the invitation for one digest, and only to Tenancy's system work.
- The start-up checks cover both tables and the function.
