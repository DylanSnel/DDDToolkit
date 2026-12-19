---
title: "Tenancy API: Refusals"
sidebar_label: Refusals
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Tenancy API: Refusals

Every refusal code of Tenancy, in the members of `TenancyRefusals`, and the resources that hold their texts.

## Refusal codes

Namespace `DTS.Tenancy`.

### `TenancyRefusals`

```csharp
public static class TenancyRefusals
```

Every way Tenancy refuses a command, as codes a caller branches on, and the one place their kind and English text are written down.

An argument a message shows is a value, such as a permission or an id, never a word: the English and the Dutch texts are whole sentences of their own. Where a client wants to say more, it reads the stable tokens the arguments carry. A refusal of kind `ErrorKind.Invalid` that is about one input names it in the argument `Error.FieldArgument`, in the word the services call that input by, such as `name` or `until`, so a form puts the text under the input; an edge whose input is called otherwise maps the word. `Tenancy.Tenant.Required` carries none, because the tenant is no input of the command: a request names it beside the command, in a header or in its address.

The Dutch texts have no word for the reader. Dutch makes a writer choose between a familiar and a formal word for "you", and that choice is the application's, so a Dutch sentence says what is the case or what is needed and leaves the word out. An application that wants another tone, or other words, registers a resx of its own in front of this one.

Each code is also the code of the nested invariant that states the same rule after the fact, where a rule has both: the method refuses before anything changes, and the invariant is the net under code that got round the method. `TenancyFailures.resx` holds the same English text, and its Dutch sibling a translation, for `DTS.DDD.Localization` to phrase a refusal in the reader's language:

```csharp
services.AddLocalization();
services.AddDDDToolkitLocalization(options => options.AddResource<TenancyFailures>());
```

| Member | Summary |
|---|---|
| `NotSeated = "Tenancy.NotSeated"` | The caller has no seat in the tenant it named. |
| `TenantRequired = "Tenancy.Tenant.Required"` | The caller named no tenant. It carries no field: the tenant is named beside the command, not in it. |
| `SeatSuspended = "Tenancy.Seat.Suspended"` | The caller's seat in the tenant is suspended. |
| `TenantInactive = "Tenancy.Tenant.Inactive"` | The tenant the caller named is not active. |
| `NotPermitted = "Tenancy.NotPermitted"` | The caller does not hold the permission the command needs where it needs it. Arguments: `Permission` and `Unit` (the unit asked about, or `null` for the whole tenant). The message names only the permission: a client that shows the unit finds it among the arguments. |
| `GrantExceedsOwn = "Tenancy.Grant.ExceedsOwn"` | A seat would give or take away, at a unit, a role that manages access without holding there each of its permissions that do, for at least as long as the grant runs, or suspend, deactivate or reactivate a seat that holds one; would give itself a role for longer than it holds `tenancy.grants.manage` there; would add or take out a permission that manages access, or archive a role that holds one, without being an administrator; or would, by moving a unit, gain permissions or hold one for longer, or give or take away from anyone a permission that manages access it lacks at the unit for that long. Arguments: `Missing`, the permissions it lacks there or lacks for long enough, and `Role`, the role refused, for all but a move. |
| `SelfAssignment = "Tenancy.Placement.SelfAssignment"` | A seat would be placed by itself. |
| `SelfAppointment = "Tenancy.Grant.SelfAppointment"` | A seat would give itself a role that manages access. Argument: `Role`. |
| `OtherTenant = "Tenancy.Tenant.Other"` | A change would write a row of another tenant. |
| `StartSystemOnly = "Tenancy.Grant.Start-SystemOnly"` | Only system work chooses when a grant starts. |
| `OperatorsOnly = "Tenancy.OperatorsOnly"` | Only an operator of the application lists the tenants (`TenantService.ListAsync`), or sends a request that requires one (`[Operator]`, `TenancyAccess.Operator()`). |
| `TenantMismatch = "Tenancy.Tenant.Mismatch"` | A request names one tenant with its `[ForTenant]` member and another beside it, as tenant selection reads it. An operator's request and a request marked `[InTenant]` are both refused with it. It carries no field, since the tenant beside the request is no input of the request. |
| `AddressMismatch = "Tenancy.Invitation.Address-Mismatch"` | The invitation is for another address than the one the application says the accepting identity has. It names neither address. |
| `UnitNotFound = "Tenancy.Unit.NotFound"` | The unit is not one of the tenant's. |
| `SeatNotFound = "Tenancy.Seat.NotFound"` | The seat is not one of the tenant's, or belongs to another tenant. |
| `RoleNotFound = "Tenancy.Role.NotFound"` | The role is not one of the tenant's, or belongs to another tenant. |
| `PlacementNotFound = "Tenancy.Placement.NotFound"` | The seat has no placement at the unit. |
| `GrantNotFound = "Tenancy.Grant.NotFound"` | The seat was never granted the role at the unit, or it was revoked. |
| `InvitationNotFound = "Tenancy.Invitation.NotFound"` | No invitation has the token, or what was sent is not written as a token is. It is the one answer for both, and for an invitation of another tenant, so it says nothing about which tokens exist. |
| `DomainNotFound = "Tenancy.Domain.NotFound"` | No tenant domain has the id, or the caller may not manage the domains of its tenant. It is the one answer for both, so it says nothing about the domains of other tenants. |
| `LastAdmin = "Tenancy.Seat.LastAdmin"` | After the change the tenant, which has an administrator now, would have none. |
| `SlugTaken = "Tenancy.Tenant.Slug-Taken"` | Another tenant has the slug. Argument: `Slug`. |
| `DomainTaken = "Tenancy.Domain.Taken"` | The tenant claims the domain already. Argument: `Domain`. |
| `DomainNotVerified = "Tenancy.Domain.NotVerified"` | The sign-in through an identity provider is switched on for a domain that no check verified. Argument: `Domain`. |
| `DomainCheckTooSoon = "Tenancy.Domain.Check-TooSoon"` | A domain is checked again before the interval since its last check has passed. Argument: `RetryAfterSeconds`, the whole seconds until a check may run. |
| `DomainVerifiedElsewhere = "Tenancy.Domain.VerifiedElsewhere"` | Two tenants verify the same domain at the same moment, and the unique index on verified domains refuses the second save. A new check of the second tenant's domain gives `VerifiedElsewhere`. |
| `IdentityHasSeat = "Tenancy.Seat.Identity-HasSeat"` | The person already has a seat in the tenant. |
| `RoleNameTaken = "Tenancy.Role.Name-Taken"` | Another role of the tenant has the name, ignoring case. Argument: `Name`. |
| `TenantState = "Tenancy.Tenant.State"` | The tenant's status does not allow the change. Arguments: `Status`, the status in lowercase, and `Action`, one of `activate`, `suspend`, `reactivate`, `close` and `change-shape`. |
| `SeatState = "Tenancy.Seat.State"` | The seat's status does not allow the change. Arguments: `Status`, the status in lowercase, and `Action`, one of `suspend`, `reactivate`, `deactivate`, `place` and `grant`. |
| `UnitNotActive = "Tenancy.Unit.NotActive"` | Something new would go to an archived unit. Argument: `Unit`. |
| `RootImmovable = "Tenancy.Unit.Root-Immovable"` | A move names the root. |
| `RootNotArchivable = "Tenancy.Unit.Root-NotArchivable"` | An archive names the root. |
| `OneRoot = "Tenancy.Unit.OneRoot"` | The organization has no root, or more than one. |
| `Cycle = "Tenancy.Unit.Cycle"` | A move would hang a unit below itself. |
| `SameParent = "Tenancy.Unit.SameParent"` | A move names the parent the unit has now. |
| `DepthExceeded = "Tenancy.Unit.Depth-Exceeded"` | The tree would have more levels than it may. Argument: `Max`. |
| `UnitHasActiveChildren = "Tenancy.Unit.ActiveChildren"` | An archive names a unit that still has active children. |
| `UnitArchived = "Tenancy.Unit.Archived"` | A rename, move or archive names an archived unit. |
| `UnitNotArchived = "Tenancy.Unit.NotArchived"` | A reactivation names a unit that is not archived. |
| `FlatTenant = "Tenancy.Tenant.Flat"` | A unit would be added to a flat tenant, which has its root alone. |
| `ShapeChange = "Tenancy.Tenant.Shape-Change"` | A shape change other than flat to hierarchical. |
| `DuplicatePlacement = "Tenancy.Placement.Duplicate"` | A second placement of one seat at one unit. |
| `SecondPrimary = "Tenancy.Placement.SecondPrimary"` | A second primary placement of one seat. |
| `DuplicateGrant = "Tenancy.Grant.Duplicate"` | A second grant of one role at one placement. |
| `RoleNotActive = "Tenancy.Role.NotActive"` | A grant names an archived role. |
| `RoleArchived = "Tenancy.Role.Archived"` | A change names an archived role. |
| `RoleNotArchived = "Tenancy.Role.NotArchived"` | A reactivation names a role that is not archived. |
| `InvitationLapsed = "Tenancy.Invitation.Lapsed"` | The invitation's time ran out before it was accepted. |
| `InvitationUsed = "Tenancy.Invitation.Used"` | The invitation was accepted already, by somebody else. |
| `InvitationCancelled = "Tenancy.Invitation.Cancelled"` | The invitation was cancelled before it was accepted. |
| `InvitationDeclined = "Tenancy.Invitation.Declined"` | The person the invitation was sent to declined it before anybody accepted it. |
| `InvitationState = "Tenancy.Invitation.State"` | The invitation's state does not allow the change. Arguments: `State`, the state in lowercase, and `Action`, one of `cancel`, `decline`, `accept` and `reissue`. |
| `InvitationUnbacked = "Tenancy.Invitation.Unbacked"` | The seat that issued the invitation may no longer give what it offers: it is not active, or it lacks a permission it needed to issue it, or holds one for too short a time. It names neither the seat nor the permissions: the person it is told to is no member of the tenant. |
| `SeatOutsideOrganization = "Tenancy.Seat.OutsideOrganization"` | A seat of a kind outside the organization would be placed in a unit. Such a seat has no placement, and so no organization role either. |
| `NameInvalid = "Tenancy.Name-Invalid"` | A name is blank, or a name or text is too long. Arguments: `What`, one of `tenant-name`, `unit-name`, `role-name`, `role-description` and `reason`; `Min` and `Max`, the lengths allowed; and `Field`, the input it is about: `name` for the name of a tenant, a unit or a role, `description` or `reason`. A seat has no name in Tenancy, so none is refused here. |
| `InvalidSlug = "Tenancy.Tenant.Slug-Invalid"` | A slug does not follow the pattern. Argument: `Field`, which is `slug`. |
| `InvalidPeriod = "Tenancy.Grant.Period-Invalid"` | A grant would end at or before its start. Argument: `Field`, which is `until`. |
| `ReasonRequired = "Tenancy.Tenant.Reason-Required"` | A tenant would be suspended or closed without a reason. Argument: `Field`, which is `reason`. |
| `UnknownPermission = "Tenancy.Role.Permission-Unknown"` | Permissions that are new to a role are unknown to the catalogue, or retired. Arguments: `Permissions`, the permissions refused, and `Field`, which is `permissions`. |
| `IdentityRequired = "Tenancy.Seat.Identity-Required"` | A seat would have no verified identity. Argument: `Field`, which is `identity`. |
| `PermissionsNotNormalized = "Tenancy.Role.Permissions-NotNormalized"` | A role's permissions are not expanded, or hold duplicates, or are out of order. Argument: `Field`, which is `permissions`. |
| `TooManyIds = "Tenancy.Ids-TooMany"` | A question by id asks about more ids than one question takes. Arguments: `Max`, and `Field`, which is `ids`. |
| `PageSizeInvalid = "Tenancy.PageSize-Invalid"` | A page of the tenants an operator lists would hold no tenant, or more than a page holds. Arguments: `Max`, and `Field`, which is `size`. |
| `CursorInvalid = "Tenancy.Cursor-Invalid"` | The marker a page of the tenants an operator lists continues from is not one `TenantService.ListAsync` gave. Argument: `Field`, which is `after`. |
| `AddressInvalid = "Tenancy.Invitation.Address-Invalid"` | An invitation is not for one address a message can be sent to. Arguments: `Max`, the most characters an address has, and `Field`, which is `address`. |
| `InvitationLifetime = "Tenancy.Invitation.Lifetime-Invalid"` | An invitation would stay open for less or for longer than an invitation may. Arguments: `Min` and `Max`, in minutes, and `Field`, which is `lifetime`. |
| `InvitationGrantEndsFirst = "Tenancy.Invitation.Grant-EndsFirst"` | The grant an invitation offers would end before the invitation does, so it could be accepted for a role that is already over. Argument: `Field`, which is `grantUntil`. |
| `DomainInvalid = "Tenancy.Domain.Invalid"` | A tenant domain is not a well-formed domain of at most 253 characters, such as `example.com`. Argument: `Field`, which is `domain`. |
| `SeatKindUnknown = "Tenancy.Seat.Kind-Unknown"` | A seat or an invitation names a kind of seat the catalogue does not declare. Arguments: `Kind`, the kind named, and `Field`, which is `kind`. |
| `InvitationKind = "Tenancy.Invitation.Kind-Mismatch"` | An invitation's role does not fit its kind of seat: an invitation for a kind inside the organization names a role, and one for a kind outside it names none. `IssueAsync` takes a kind inside the organization, and `IssueOutsideAsync` a kind outside it. Argument: `Field`, which is `kind`. |
| `static IReadOnlyCollection<string> Codes { get; }` | Every code, in the order the table lists them. |
| [`KindOf(string)`](#kindofstring) | The kind of refusal a code is. |
| [`TemplateOf(string)`](#templateofstring) | The English text of a code, as a template: a placeholder such as `{Max}` is filled from the argument of that name. |
| [`Refuse(string, params (string Name, object? Value)[])`](#refusestring-params-string-name-object-value) | The refusal for `code`, with its kind, its English message filled from `arguments`, and the arguments themselves for a translation to use. |

#### `KindOf(string)`

```csharp
public static ErrorKind KindOf(string code)
```

The kind of refusal a code is.

**Parameters**

- `code`: One of the codes above.

**Exceptions**

- `ArgumentException`: The code is not one of Tenancy's.

#### `TemplateOf(string)`

```csharp
public static string TemplateOf(string code)
```

The English text of a code, as a template: a placeholder such as `{Max}` is filled from the argument of that name.

**Parameters**

- `code`: One of the codes above.

**Exceptions**

- `ArgumentException`: The code is not one of Tenancy's.

#### `Refuse(string, params (string Name, object? Value)[])`

```csharp
public static Error Refuse(string code, params (string Name, object? Value)[] arguments)
```

The refusal for `code`, with its kind, its English message filled from `arguments`, and the arguments themselves for a translation to use. A code that is always about the same input also carries that input's name, as the argument `Error.FieldArgument`, unless `arguments` name one themselves.

**Parameters**

- `code`: One of the codes above.
- `arguments`: The values the message names, by name.

**Exceptions**

- `ArgumentException`: The code is not one of Tenancy's: a refusal nobody can look up is a bug.

## Texts

Namespace `DTS.Tenancy`.

### `TenancyFailures`

```csharp
public sealed class TenancyFailures
```

The marker type `TenancyFailures.resx` and `TenancyFailures.nl.resx` are named after: the English and Dutch text of every `tenancy.*` code in [`TenancyRefusals`](#tenancyrefusals). Add it to the localizer so refusals reach the reader in their language:

```csharp
services.AddLocalization();
services.AddDDDToolkitLocalization(options => options.AddResource<TenancyFailures>());
```

A language the package does not ship is a resx of your own with the same keys, added before this one.

The Dutch texts never use a word for the reader, neither the familiar one nor the formal one: which of the two fits is the application's to say. Another tone, or another word for a tenant or a seat, is a resx of your own as well, with the permissions you want to say differently, in every language you support, added before this one.
