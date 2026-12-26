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
| `SeatLookupFailed = "Tenancy.Seat.Lookup-Failed"` | The lookup of the caller's seat threw, for example because the database refused the connection. The Tenancy user is nobody for the rest of the request. A new request looks the seat up again. |
| `SupportEnded = "Tenancy.Support.Ended"` | An operator names a support session that has ended, or that is not a session of this operator in this tenant. |
| `SupportReadOnly = "Tenancy.Support.ReadOnly"` | An operator sends a command in a support session, or a query in a support session saves a change. |
| `SupportRequired = "Tenancy.Support.Required"` | The code reads the support session of a caller who has none. |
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
| `JoinClosed = "Tenancy.Domain.Join-Closed"` | The tenant gives no seat to a person with the caller's address. No active tenant has the id, the tenant has no verified domain of the address, the policy of the domain is closed, or `JoinAsync` finds the unit or the role of the policy archived. `ApproveAsync` refuses when the tenant closed the policy or removed the domain after the person asked. The code is the same in each case, so the caller cannot tell from the refusal whether the tenant exists. |
| `JoinAddressUnverified = "Tenancy.JoinRequest.Address-Unverified"` | The caller asks to join a tenant without a verified address. |
| `UnitNotFound = "Tenancy.Unit.NotFound"` | The unit is not one of the tenant's. |
| `SeatNotFound = "Tenancy.Seat.NotFound"` | The seat is not one of the tenant's, or belongs to another tenant. |
| `RoleNotFound = "Tenancy.Role.NotFound"` | The role is not one of the tenant's, or belongs to another tenant. |
| `PlacementNotFound = "Tenancy.Placement.NotFound"` | The seat has no placement at the unit. |
| `GrantNotFound = "Tenancy.Grant.NotFound"` | The seat was never granted the role at the unit, or it was revoked. |
| `InvitationNotFound = "Tenancy.Invitation.NotFound"` | No invitation has the token, or what was sent is not written as a token is. It is the one answer for both, and for an invitation of another tenant, so it says nothing about which tokens exist. |
| `DomainNotFound = "Tenancy.Domain.NotFound"` | No tenant domain has the id, or the caller may not manage the domains of its tenant. It is the one answer for both, so it says nothing about the domains of other tenants. |
| `JoinRequestNotFound = "Tenancy.JoinRequest.NotFound"` | No join request has the id, the caller does not hold `tenancy.seats.invite` at the unit of the request, or the caller withdraws the request of another person. The code is the same in each case, so the caller cannot tell whether the request exists. |
| `LastAdmin = "Tenancy.Seat.LastAdmin"` | After the change the tenant, which has an administrator now, would have none. |
| `SlugTaken = "Tenancy.Tenant.Slug-Taken"` | Another tenant has the slug. Argument: `Slug`. |
| `DomainTaken = "Tenancy.Domain.Taken"` | The tenant claims the domain already. Argument: `Domain`. |
| `DomainNotVerified = "Tenancy.Domain.NotVerified"` | The sign-in through an identity provider is switched on for a domain that no check verified. Argument: `Domain`. |
| `DomainCheckTooSoon = "Tenancy.Domain.Check-TooSoon"` | A domain is checked again before the interval since its last check has passed. Argument: `RetryAfterSeconds`, the whole seconds until a check may run. |
| `DomainVerifiedElsewhere = "Tenancy.Domain.VerifiedElsewhere"` | Two tenants verify the same domain at the same moment, and the unique index on verified domains refuses the second save. A new check of the second tenant's domain gives `VerifiedElsewhere`. |
| `JoinRequestAlreadyPending = "Tenancy.JoinRequest.AlreadyPending"` | The caller has a pending request to join the tenant already. |
| `JoinRequestState = "Tenancy.JoinRequest.State"` | The call approves, declines or withdraws a join request that is not pending. Arguments: `State` and `Action`. |
| `IdentityHasSeat = "Tenancy.Seat.Identity-HasSeat"` | The person already has a seat in the tenant. |
| `RoleNameTaken = "Tenancy.Role.Name-Taken"` | Another role of the tenant has the name, ignoring case. Argument: `Name`. |
| `RoleKeyTaken = "Tenancy.Role.Key-Taken"` | Another role of the tenant has the key. Argument: `Key`. |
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
| `RoleKeyInvalid = "Tenancy.Role.Key-Invalid"` | A role key that is not 1 to 64 lowercase letters, digits and single hyphens, such as `site-lead`. |
| `InvalidPeriod = "Tenancy.Grant.Period-Invalid"` | A grant would end at or before its start. Argument: `Field`, which is `until`. |
| `UnknownPermission = "Tenancy.Role.Permission-Unknown"` | Permissions that are new to a role are unknown to the catalogue, or retired. Arguments: `Permissions`, the permissions refused, and `Field`, which is `permissions`. |
| `PermissionNotForResource = "Tenancy.Role.Permission-NotForResource"` | A role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) would hold permissions that act on the tenant or its units. Arguments: `Permissions`, the permissions refused, and `Field`, which is `permissions`. |
| `PermissionNotForKind = "Tenancy.Role.Permission-NotForKind"` | A role for seats outside the organization would get permissions that those seats may not hold. Arguments: `Permissions`, the permissions refused, `Kinds`, the kinds of seat that the role is for, and `Field`, which is `permissions`. |
| `RoleKindsInvalid = "Tenancy.Role.Kinds-Invalid"` | A role would name no kind of seat, a kind inside the organization, or kinds with another audience than [`RoleAudience.Outside`](aggregates.md#roleaudience). Arguments: `Kinds`, the kinds refused, and `Field`, which is `kinds`. |
| `RoleNotForUnit = "Tenancy.Role.NotForUnit"` | A person who joins through a domain would get a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience). A role that a person gets at a unit has the audience [`RoleAudience.Organization`](aggregates.md#roleaudience). Argument: `Field`, which is `role`. |
| `RoleForOneResource = "Tenancy.Role.ForOneResource"` | A seat would get, at a unit, a role that is for one resource (`Role.ResourceId`). A member of that resource can hold the role. Argument: `Field`, which is `role`. |
| `IdentityRequired = "Tenancy.Seat.Identity-Required"` | A seat would have no verified identity. Argument: `Field`, which is `identity`. |
| `PermissionsNotNormalized = "Tenancy.Role.Permissions-NotNormalized"` | A role's permissions are not expanded, or hold duplicates, or are out of order. Argument: `Field`, which is `permissions`. |
| `TooManyIds = "Tenancy.Ids-TooMany"` | A question by id asks about more ids than one question takes. Arguments: `Max`, and `Field`, which is `ids`. |
| `PageSizeInvalid = "Tenancy.PageSize-Invalid"` | A page of the tenants an operator lists would hold no tenant, or more than a page holds. Arguments: `Max`, and `Field`, which is `size`. |
| `CursorInvalid = "Tenancy.Cursor-Invalid"` | The marker a page of the tenants an operator lists continues from is not one `TenantService.ListAsync` gave. Argument: `Field`, which is `after`. |
| `AddressInvalid = "Tenancy.Invitation.Address-Invalid"` | An invitation is not for one address a message can be sent to. Arguments: `Max`, the most characters an address has, and `Field`, which is `address`. |
| `InvitationLifetime = "Tenancy.Invitation.Lifetime-Invalid"` | An invitation would stay open for less or for longer than an invitation may. Arguments: `Min` and `Max`, in minutes, and `Field`, which is `lifetime`. |
| `InvitationGrantEndsFirst = "Tenancy.Invitation.Grant-EndsFirst"` | The grant an invitation offers would end before the invitation does, so it could be accepted for a role that is already over. Argument: `Field`, which is `grantUntil`. |
| `DomainInvalid = "Tenancy.Domain.Invalid"` | A tenant domain is not a well-formed domain of at most 253 characters, such as `example.com`. Argument: `Field`, which is `domain`. |
| `JoinTargetRequired = "Tenancy.Domain.JoinTarget-Required"` | A join policy other than closed names no unit or no role for a person who joins. |
| `SeatKindUnknown = "Tenancy.Seat.Kind-Unknown"` | A seat or an invitation names a kind of seat the catalogue does not declare. Arguments: `Kind`, the kind named, and `Field`, which is `kind`. |
| `LicenceUnknown = "Tenancy.Seat.Licence-Unknown"` | A change of a licence names one that the catalogue does not have for the kind of the seat. Arguments: `Licence`, the licence named, `Kind`, the kind of the seat, and `Field`, which is `licence`. |
| `LicenceRequired = "Tenancy.Seat.Licence-Required"` | The licence of the caller's seat does not allow a permission that the caller would hold with another licence. Arguments: `Permission`, and `Licence`, the name of the licence the seat has. |
| `InvitationKind = "Tenancy.Invitation.Kind-Mismatch"` | An invitation's role does not fit its kind of seat: an invitation for a kind inside the organization names a role, and one for a kind outside it names none. `IssueAsync` takes a kind inside the organization, and `IssueOutsideAsync` a kind outside it. Argument: `Field`, which is `kind`. |
| `InvitationSeatKind = "Tenancy.Invitation.SeatKind-Mismatch"` | The person who accepts has a deactivated seat of another kind than the invitation offers. |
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

### `TenancyErrors.AddressInvalid`

```csharp
public sealed record AddressInvalid : InvalidError
```

An invitation is not for one address a message can be sent to. Arguments: `Max`, the most characters an address has, and `Field`, which is `address`.

| Member | Summary |
|---|---|
| [`AddressInvalid(int)`](#addressinvalidint) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int Max { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Address-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `AddressInvalid(int)`

```csharp
public AddressInvalid(int Max)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.AddressMismatch`

```csharp
public sealed record AddressMismatch : NotPermittedError
```

The invitation is for another address than the one the application says the accepting identity has. It names neither address.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Address-Mismatch`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.CursorInvalid`

```csharp
public sealed record CursorInvalid : InvalidError
```

The marker a page of the tenants an operator lists continues from is not one `TenantService.ListAsync` gave. Argument: `Field`, which is `after`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Cursor-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.Cycle`

```csharp
public sealed record Cycle : ConflictError
```

A move would hang a unit below itself.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.Cycle`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.DepthExceeded`

```csharp
public sealed record DepthExceeded : ConflictError
```

The tree would have more levels than it may. Argument: `Max`.

| Member | Summary |
|---|---|
| [`DepthExceeded(int)`](#depthexceededint) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int Max { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.Depth-Exceeded`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `DepthExceeded(int)`

```csharp
public DepthExceeded(int Max)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.DomainCheckTooSoon`

```csharp
public sealed record DomainCheckTooSoon : ConflictError
```

A domain is checked again before the interval since its last check has passed. Argument: `RetryAfterSeconds`, the whole seconds until a check may run.

| Member | Summary |
|---|---|
| [`DomainCheckTooSoon(int)`](#domainchecktoosoonint) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int RetryAfterSeconds { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.Check-TooSoon`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `DomainCheckTooSoon(int)`

```csharp
public DomainCheckTooSoon(int RetryAfterSeconds)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.DomainInvalid`

```csharp
public sealed record DomainInvalid : InvalidError
```

A tenant domain is not a well-formed domain of at most 253 characters, such as `example.com`. Argument: `Field`, which is `domain`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.DomainNotVerified`

```csharp
public sealed record DomainNotVerified : ConflictError
```

The sign-in through an identity provider is switched on for a domain that no check verified. Argument: `Domain`.

| Member | Summary |
|---|---|
| [`DomainNotVerified(object?)`](#domainnotverifiedobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Domain { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.NotVerified`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `DomainNotVerified(object?)`

```csharp
public DomainNotVerified(object? Domain)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.DomainTaken`

```csharp
public sealed record DomainTaken : ConflictError
```

The tenant claims the domain already. Argument: `Domain`.

| Member | Summary |
|---|---|
| [`DomainTaken(object?)`](#domaintakenobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Domain { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.Taken`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `DomainTaken(object?)`

```csharp
public DomainTaken(object? Domain)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.DomainVerifiedElsewhere`

```csharp
public sealed record DomainVerifiedElsewhere : ConflictError
```

Two tenants verify the same domain at the same moment, and the unique index on verified domains refuses the second save. A new check of the second tenant's domain gives `VerifiedElsewhere`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.VerifiedElsewhere`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.FlatTenant`

```csharp
public sealed record FlatTenant : ConflictError
```

A unit would be added to a flat tenant, which has its root alone.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Flat`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.GrantExceedsOwn`

```csharp
public sealed record GrantExceedsOwn : NotPermittedError
```

A seat would give or take away, at a unit, a role that manages access without holding there each of its permissions that do, for at least as long as the grant runs, or suspend, deactivate or reactivate a seat that holds one; would give itself a role for longer than it holds `tenancy.grants.manage` there; would add or take out a permission that manages access, or archive a role that holds one, without being an administrator; or would, by moving a unit, gain permissions or hold one for longer, or give or take away from anyone a permission that manages access it lacks at the unit for that long. Arguments: `Missing`, the permissions it lacks there or lacks for long enough, and `Role`, the role refused, for all but a move.

| Member | Summary |
|---|---|
| [`GrantExceedsOwn(object?, object?)`](#grantexceedsownobject-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Missing { get; init; }` | *No documentation.* |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Grant.ExceedsOwn`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `GrantExceedsOwn(object?, object?)`

```csharp
public GrantExceedsOwn(object? Missing, object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.IdentityHasSeat`

```csharp
public sealed record IdentityHasSeat : ConflictError
```

The person already has a seat in the tenant.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Identity-HasSeat`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.IdentityRequired`

```csharp
public sealed record IdentityRequired : InvalidError
```

A seat would have no verified identity. Argument: `Field`, which is `identity`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Identity-Required`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvalidPeriod`

```csharp
public sealed record InvalidPeriod : InvalidError
```

A grant would end at or before its start. Argument: `Field`, which is `until`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Grant.Period-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvalidSlug`

```csharp
public sealed record InvalidSlug : InvalidError
```

A slug does not follow the pattern. Argument: `Field`, which is `slug`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Slug-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationCancelled`

```csharp
public sealed record InvitationCancelled : ConflictError
```

The invitation was cancelled before it was accepted.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Cancelled`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationDeclined`

```csharp
public sealed record InvitationDeclined : ConflictError
```

The person the invitation was sent to declined it before anybody accepted it.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Declined`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationGrantEndsFirst`

```csharp
public sealed record InvitationGrantEndsFirst : InvalidError
```

The grant an invitation offers would end before the invitation does, so it could be accepted for a role that is already over. Argument: `Field`, which is `grantUntil`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Grant-EndsFirst`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationKind`

```csharp
public sealed record InvitationKind : InvalidError
```

An invitation's role does not fit its kind of seat: an invitation for a kind inside the organization names a role, and one for a kind outside it names none. `IssueAsync` takes a kind inside the organization, and `IssueOutsideAsync` a kind outside it. Argument: `Field`, which is `kind`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Kind-Mismatch`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationLapsed`

```csharp
public sealed record InvitationLapsed : ConflictError
```

The invitation's time ran out before it was accepted.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Lapsed`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationLifetime`

```csharp
public sealed record InvitationLifetime : InvalidError
```

An invitation would stay open for less or for longer than an invitation may. Arguments: `Min` and `Max`, in minutes, and `Field`, which is `lifetime`.

| Member | Summary |
|---|---|
| [`InvitationLifetime(long, long)`](#invitationlifetimelong-long) | The primary constructor. The summary of the type describes what the constructor makes. |
| `long Max { get; init; }` | *No documentation.* |
| `long Min { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Lifetime-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `InvitationLifetime(long, long)`

```csharp
public InvitationLifetime(long Max, long Min)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.InvitationSeatKind`

```csharp
public sealed record InvitationSeatKind : ConflictError
```

The person who accepts has a deactivated seat of another kind than the invitation offers. A seat keeps its kind. Reactivate the seat, or invite the person for the kind of that seat.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.SeatKind-Mismatch`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationUnbacked`

```csharp
public sealed record InvitationUnbacked : ConflictError
```

The seat that issued the invitation may no longer give what it offers: it is not active, or it lacks a permission it needed to issue it, or holds one for too short a time. It names neither the seat nor the permissions: the person it is told to is no member of the tenant.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Unbacked`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.InvitationUsed`

```csharp
public sealed record InvitationUsed : ConflictError
```

The invitation was accepted already, by somebody else.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Invitation.Used`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.JoinAddressUnverified`

```csharp
public sealed record JoinAddressUnverified : NotPermittedError
```

The caller asks to join a tenant without a verified address.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.JoinRequest.Address-Unverified`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.JoinClosed`

```csharp
public sealed record JoinClosed : NotPermittedError
```

The tenant gives no seat to a person with the caller's address. No active tenant has the id, the tenant has no verified domain of the address, the policy of the domain is closed, or `JoinAsync` finds the unit or the role of the policy archived. `ApproveAsync` refuses when the tenant closed the policy or removed the domain after the person asked.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.Join-Closed`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.JoinRequestAlreadyPending`

```csharp
public sealed record JoinRequestAlreadyPending : ConflictError
```

The caller has a pending request to join the tenant already.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.JoinRequest.AlreadyPending`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.JoinTargetRequired`

```csharp
public sealed record JoinTargetRequired : InvalidError
```

A join policy other than closed names no unit or no role for a person who joins.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Domain.JoinTarget-Required`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.LastAdmin`

```csharp
public sealed record LastAdmin : ConflictError
```

After the change the tenant, which has an administrator now, would have none.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.LastAdmin`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.LicenceRequired`

```csharp
public sealed record LicenceRequired : NotPermittedError
```

The licence of the caller's seat does not allow a permission that the caller would hold with another licence. Arguments: `Permission`, and `Licence`, the name of the licence the seat has.

| Member | Summary |
|---|---|
| [`LicenceRequired(string, string)`](#licencerequiredstring-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; init; }` | *No documentation.* |
| `string Licence { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Licence-Required`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `LicenceRequired(string, string)`

```csharp
public LicenceRequired(string Permission, string Licence)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.LicenceUnknown`

```csharp
public sealed record LicenceUnknown : InvalidError
```

A change of a licence names one that the catalogue does not have for the kind of the seat. Arguments: `Licence`, the licence named, `Kind`, the kind of the seat, and `Field`, which is `licence`.

| Member | Summary |
|---|---|
| [`LicenceUnknown(object?, object?)`](#licenceunknownobject-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Kind { get; init; }` | *No documentation.* |
| `object? Licence { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Licence-Unknown`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `LicenceUnknown(object?, object?)`

```csharp
public LicenceUnknown(object? Kind, object? Licence)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.NameInvalid`

```csharp
public sealed record NameInvalid : InvalidError
```

A name is blank, or a name or text is too long. Arguments: `What`, one of `tenant-name`, `unit-name`, `role-name`, `role-description` and `reason`; `Min` and `Max`, the lengths allowed; and `Field`, the input it is about: `name` for the name of a tenant, a unit or a role, `description` or `reason`. A seat has no name in Tenancy, so none is refused here.

| Member | Summary |
|---|---|
| [`NameInvalid(string, int, int, string)`](#nameinvalidstring-int-int-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string What { get; init; }` | *No documentation.* |
| `int Min { get; init; }` | *No documentation.* |
| `int Max { get; init; }` | *No documentation.* |
| `string Field { get; }` | The input the name is in, such as `name` or `description`. |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Name-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `NameInvalid(string, int, int, string)`

```csharp
public NameInvalid(string What, int Min, int Max, string Field)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.NotPermitted`

```csharp
public sealed record NotPermitted : NotPermittedError
```

The caller does not hold the permission the command needs where it needs it. Arguments: `Permission` and `Unit` (the unit asked about, or `null` for the whole tenant). The message names only the permission: a client that shows the unit finds it among the arguments.

| Member | Summary |
|---|---|
| [`NotPermitted(string, object?)`](#notpermittedstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; init; }` | *No documentation.* |
| `object? Unit { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.NotPermitted`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `NotPermitted(string, object?)`

```csharp
public NotPermitted(string Permission, object? Unit)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.NotSeated`

```csharp
public sealed record NotSeated : NotPermittedError
```

The caller has no seat in the tenant it named.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.NotSeated`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.OneRoot`

```csharp
public sealed record OneRoot : ConflictError
```

The organization has no root, or more than one.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.OneRoot`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.OperatorsOnly`

```csharp
public sealed record OperatorsOnly : NotPermittedError
```

Only an operator of the application lists the tenants (`TenantService.ListAsync`), or sends a request that requires one (`[Operator]`, `TenancyAccess.Operator()`).

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.OperatorsOnly`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.OtherTenant`

```csharp
public sealed record OtherTenant : NotPermittedError
```

A change would write a row of another tenant.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Other`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.PageSizeInvalid`

```csharp
public sealed record PageSizeInvalid : InvalidError
```

A page of the tenants an operator lists would hold no tenant, or more than a page holds. Arguments: `Max`, and `Field`, which is `size`.

| Member | Summary |
|---|---|
| [`PageSizeInvalid(int)`](#pagesizeinvalidint) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int Max { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.PageSize-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `PageSizeInvalid(int)`

```csharp
public PageSizeInvalid(int Max)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.PermissionNotForKind`

```csharp
public sealed record PermissionNotForKind : InvalidError
```

A role for seats outside the organization would get permissions that those seats may not hold ([`Permission.Kinds`](catalogue.md#permission)). Arguments: `Permissions`, the permissions refused, `Kinds`, the kinds of seat that the role is for, and `Field`, which is `permissions`.

| Member | Summary |
|---|---|
| [`PermissionNotForKind(object?, object?)`](#permissionnotforkindobject-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Permissions { get; init; }` | *No documentation.* |
| `object? Kinds { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Permission-NotForKind`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `PermissionNotForKind(object?, object?)`

```csharp
public PermissionNotForKind(object? Permissions, object? Kinds)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.PermissionNotForResource`

```csharp
public sealed record PermissionNotForResource : InvalidError
```

A role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience) would hold permissions that act on the tenant or its units. Arguments: `Permissions`, the permissions refused, and `Field`, which is `permissions`.

| Member | Summary |
|---|---|
| [`PermissionNotForResource(object?)`](#permissionnotforresourceobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Permissions { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Permission-NotForResource`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `PermissionNotForResource(object?)`

```csharp
public PermissionNotForResource(object? Permissions)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.PermissionsNotNormalized`

```csharp
public sealed record PermissionsNotNormalized : InvalidError
```

A role's permissions are not expanded, or hold duplicates, or are out of order. Argument: `Field`, which is `permissions`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Permissions-NotNormalized`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.RoleForOneResource`

```csharp
public sealed record RoleForOneResource : InvalidError
```

A seat would get, at a unit, a role that is for one resource (`Role.ResourceId`). A member of that resource can hold the role. Argument: `Field`, which is `role`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.ForOneResource`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.RoleKeyInvalid`

```csharp
public sealed record RoleKeyInvalid : InvalidError
```

A role key that is not 1 to 64 lowercase letters, digits and single hyphens, such as `site-lead`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Key-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.RoleKeyTaken`

```csharp
public sealed record RoleKeyTaken : ConflictError
```

Another role of the tenant has the key. Argument: `Key`.

| Member | Summary |
|---|---|
| [`RoleKeyTaken(object?)`](#rolekeytakenobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Key { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Key-Taken`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleKeyTaken(object?)`

```csharp
public RoleKeyTaken(object? Key)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.RoleKindsInvalid`

```csharp
public sealed record RoleKindsInvalid : InvalidError
```

A role would name kinds of seat that a role cannot name. A role names at least one kind, and each kind is outside the organization. Only a role with the audience [`RoleAudience.Outside`](aggregates.md#roleaudience) names kinds. Arguments: `Kinds`, the kinds refused, and `Field`, which is `kinds`.

| Member | Summary |
|---|---|
| [`RoleKindsInvalid(object?)`](#rolekindsinvalidobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Kinds { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Kinds-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleKindsInvalid(object?)`

```csharp
public RoleKindsInvalid(object? Kinds)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.RoleNameTaken`

```csharp
public sealed record RoleNameTaken : ConflictError
```

Another role of the tenant has the name, ignoring case. Argument: `Name`.

| Member | Summary |
|---|---|
| [`RoleNameTaken(object?)`](#rolenametakenobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Name { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Name-Taken`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleNameTaken(object?)`

```csharp
public RoleNameTaken(object? Name)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.RoleNotForUnit`

```csharp
public sealed record RoleNotForUnit : InvalidError
```

A person who joins through a domain would get a role with the audience [`RoleAudience.Resource`](aggregates.md#roleaudience). A role that a person gets at a unit has the audience [`RoleAudience.Organization`](aggregates.md#roleaudience). Argument: `Field`, which is `role`.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.NotForUnit`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.RootImmovable`

```csharp
public sealed record RootImmovable : ConflictError
```

A move names the root.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.Root-Immovable`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.RootNotArchivable`

```csharp
public sealed record RootNotArchivable : ConflictError
```

An archive names the root.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.Root-NotArchivable`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SameParent`

```csharp
public sealed record SameParent : ConflictError
```

A move names the parent the unit has now.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.SameParent`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SeatKindUnknown`

```csharp
public sealed record SeatKindUnknown : InvalidError
```

A seat or an invitation names a kind of seat the catalogue does not declare. Arguments: `Kind`, the kind named, and `Field`, which is `kind`.

| Member | Summary |
|---|---|
| [`SeatKindUnknown(object?)`](#seatkindunknownobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Kind { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Kind-Unknown`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `SeatKindUnknown(object?)`

```csharp
public SeatKindUnknown(object? Kind)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.SeatLookupFailed`

```csharp
public sealed record SeatLookupFailed : UnexpectedError
```

The lookup of the caller's seat threw, for example because the database refused the connection. The Tenancy user is nobody for the rest of the request. A new request looks the seat up again.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Lookup-Failed`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SeatOutsideOrganization`

```csharp
public sealed record SeatOutsideOrganization : ConflictError
```

A seat of a kind outside the organization would be placed in a unit. Such a seat has no placement, and so no organization role either.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.OutsideOrganization`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SeatSuspended`

```csharp
public sealed record SeatSuspended : NotPermittedError
```

The caller's seat in the tenant is suspended.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Seat.Suspended`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SecondPrimary`

```csharp
public sealed record SecondPrimary : ConflictError
```

A second primary placement of one seat.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Placement.SecondPrimary`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SelfAppointment`

```csharp
public sealed record SelfAppointment : NotPermittedError
```

A seat would give itself a role that manages access. Argument: `Role`.

| Member | Summary |
|---|---|
| [`SelfAppointment(object?)`](#selfappointmentobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Grant.SelfAppointment`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `SelfAppointment(object?)`

```csharp
public SelfAppointment(object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.SelfAssignment`

```csharp
public sealed record SelfAssignment : NotPermittedError
```

A seat would be placed by itself.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Placement.SelfAssignment`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.ShapeChange`

```csharp
public sealed record ShapeChange : ConflictError
```

A shape change other than flat to hierarchical.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Shape-Change`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SlugTaken`

```csharp
public sealed record SlugTaken : ConflictError
```

Another tenant has the slug. Argument: `Slug`.

| Member | Summary |
|---|---|
| [`SlugTaken(object?)`](#slugtakenobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Slug { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Slug-Taken`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `SlugTaken(object?)`

```csharp
public SlugTaken(object? Slug)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.StartSystemOnly`

```csharp
public sealed record StartSystemOnly : NotPermittedError
```

Only system work chooses when a grant starts.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Grant.Start-SystemOnly`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SupportEnded`

```csharp
public sealed record SupportEnded : NotPermittedError
```

An operator names a support session that has ended, or that is not a session of this operator in this tenant.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Support.Ended`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SupportReadOnly`

```csharp
public sealed record SupportReadOnly : NotPermittedError
```

An operator sends a command in a support session, or a query in a support session saves a change.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Support.ReadOnly`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.SupportRequired`

```csharp
public sealed record SupportRequired : NotPermittedError
```

The code reads the support session of a caller who has none.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Support.Required`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.TenantInactive`

```csharp
public sealed record TenantInactive : NotPermittedError
```

The tenant the caller named is not active.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Inactive`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.TenantMismatch`

```csharp
public sealed record TenantMismatch : InvalidError
```

An operator's request names one tenant with its `[ForTenant]` member and another beside it, as tenant selection reads it. It carries no field, since the tenant beside the request is no input of the command.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Mismatch`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.TenantRequired`

```csharp
public sealed record TenantRequired : InvalidError
```

The caller named no tenant. It carries no field: the tenant is named beside the command, not in it.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Tenant.Required`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.TooManyIds`

```csharp
public sealed record TooManyIds : InvalidError
```

A question by id asks about more ids than one question takes. Arguments: `Max`, and `Field`, which is `ids`.

| Member | Summary |
|---|---|
| [`TooManyIds(int)`](#toomanyidsint) | The primary constructor. The summary of the type describes what the constructor makes. |
| `int Max { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Ids-TooMany`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `TooManyIds(int)`

```csharp
public TooManyIds(int Max)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `TenancyErrors.UnitHasActiveChildren`

```csharp
public sealed record UnitHasActiveChildren : ConflictError
```

An archive names a unit that still has active children.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Unit.ActiveChildren`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `TenancyErrors.UnknownPermission`

```csharp
public sealed record UnknownPermission : InvalidError
```

Permissions that are new to a role are unknown to the catalogue, or retired. Arguments: `Permissions`, the permissions refused, and `Field`, which is `permissions`.

| Member | Summary |
|---|---|
| [`UnknownPermission(object?)`](#unknownpermissionobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Permissions { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Tenancy.Role.Permission-Unknown`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `UnknownPermission(object?)`

```csharp
public UnknownPermission(object? Permissions)
```

The primary constructor. The summary of the type describes what the constructor makes.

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

## Other

Namespace `DTS.Tenancy`.

### `TenancyErrors`

```csharp
public static class TenancyErrors
```

One error record per refusal code of Tenancy. The generator writes `Code`, `Message` and `Arguments` from `[ErrorCode]`. A service returns a record as a failed `Result<T>`, for example `return new TenancyErrors.UnitNotFound();`. `TenancyFailures.resx` translates each code.
