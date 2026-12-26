---
title: "Membership API: Refusals"
sidebar_label: Refusals
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Membership API: Refusals

Every code Membership refuses with, in the members of `MembershipRefusals`, the error record of each code in `MembershipErrors`, and the resource that holds their texts.

## Refusal codes

Namespace `DTS.Membership`.

### `MembershipRefusals`

```csharp
public static class MembershipRefusals
```

Every refusal code of Membership, with its kind and its English text. Every resource with members refuses with these codes, and the argument `Resource` names the resource, such as `documents`. Each code has an error record in [`MembershipErrors`](#membershiperrors). `MembershipFailures.resx` and its Dutch sibling hold a text under each code.

An argument a message shows is a value, such as a permission or an id. A refusal of kind `ErrorKind.Invalid` names the input it is about in the argument `Error.FieldArgument`: `role` or `until` for the member list, `name`, `description`, `permissions` or `set` for a role. A form puts the text under that input.

The texts say "member" and "role" and never what the resource is. An application that wants other words, such as "staff" for the members of one resource, registers a resx of its own in front of the package's and reads `Resource`. The Dutch texts use no word for the reader, because the choice between the familiar and the formal word is the application's.

| Member | Summary |
|---|---|
| `NotFound = "Membership.Resource.NotFound"` | The resource is not one the caller may see: it does not exist, or is out of the caller's reach. One answer for both, so a refusal never tells anyone a resource exists. |
| `NotPermitted = "Membership.NotPermitted"` | The caller may see the resource but does not hold the permission the request needs on it. Argument: `Permission`. |
| `MemberNotActive = "Membership.Member.NotActive"` | The one to be made a member, or owner, is not active, or is not known where members come from. Argument: `Member`. |
| `MemberNotFromPlace = "Membership.Member.NotFromPlace"` | The one to be made a member is from outside the organization and is not now a member of the place that the members of this resource come from (`[At(MembersComeFromHere = true)]`). Argument: `Member`. |
| `RoleNotForMembers = "Membership.Role.NotForMembers"` | The role is not one that goes to a member of this resource: its rules do not know it, or what decides which roles go on a member list rules it out. Arguments: `Role`, and `Field`, which is `role`. |
| `AlreadyMember = "Membership.Member.Duplicate"` | The member has a membership already, now or from a later start: a member is on the list once, and holds its roles there. A membership that has ended is not in the way. Argument: `Member`. |
| `MemberNotFound = "Membership.Member.NotFound"` | The one named is not a member, or its membership has ended, which a role would not bring back. Argument: `Member`. |
| `RoleHeld = "Membership.Role.Held"` | The member holds the role already, now or from a later start. Arguments: `Member`, `Role`. |
| `RoleNotHeld = "Membership.Role.NotHeld"` | The member does not hold the role. Arguments: `Member`, `Role`. |
| `OwnerProtected = "Membership.Owner.Protected"` | The change would take the owner off the member list, or give the owner a role: the owner stays a member, with no end, and holds what it holds by owning the resource, not through a role. |
| `LastOwner = "Membership.Owner.Last"` | The change would leave a resource whose owners hold the owner role without an owner. The last owner keeps the role and its membership until somebody else is an owner with no end. |
| `OwnerAddedAndRemoved = "Membership.Owner.AddedAndRemoved"` | One change adds a member as an owner and removes it as an owner. Argument: `Member`. |
| `OwnerRoleMissing = "Membership.Owner.Role-Missing"` | The resource has no owner role, so nobody can be made an owner of it. |
| `AlreadyOwner = "Membership.Owner.Same"` | The member named owner is the owner already. |
| `InvalidPeriod = "Membership.Period-Invalid"` | A membership, or a role, would end at or before its start. Argument: `Field`, which is `until`. |
| `RoleNotFound = "Membership.Role.NotFound"` | The role is not one the caller may see among the roles kept for the resource: it does not exist, or is another customer's. Argument: `Role`. |
| `RoleIsArchived = "Membership.Role.Archived"` | The role is archived: it gives nothing, and it is not renamed, given permissions or archived again. |
| `RoleNameInvalid = "Membership.Role.Name-Invalid"` | A role's name is blank or too long, or its description is too long. Arguments: `Min`, `Max`, and `Field`, which is `name` or `description`. |
| `PermissionNotForMembers = "Membership.Role.Permission-NotForMembers"` | A role would give a permission the resource's rules do not let a member's role give. Arguments: `Permissions`, the permissions refused, and `Field`, which is `permissions`. |
| `RolePermissionsNotNormalized = "Membership.Role.Permissions-NotNormalized"` | A role's permissions are not distinct, not blank and in ordinal order: what a role checks of itself after the fact. |
| `KindInNoSet = "Membership.Member.Kind-InNoSet"` | No role set of the resource holds the member's kind of seat, so it is not added. Arguments: `Member`, `Kind`. |
| `RoleNotInSet = "Membership.Role.NotInSet"` | The role is in another role set than the member's kind. Arguments: `Member`, `Role`, and `Field`, which is `role`. |
| `OwnerOutsideOrganization = "Membership.Owner.OutsideOrganization"` | The one to be named owner, or to open a resource as its owner, is a seat outside the organization. Argument: `Member`. |
| `PermissionNotForSet = "Membership.Role.Permission-NotForSet"` | A role would give permissions some kind of its role set may not hold. Arguments: `Permissions`, the permissions refused, `Set`, and `Field`, which is `permissions`. |
| `SetUnknown = "Membership.Role.Set-Unknown"` | A role names a role set the resource's rules do not declare. Arguments: `Set`, and `Field`, which is `set`. |
| `MemberKindMissing = "Membership.Member.Kind-Missing"` | A member row has no kind of seat: what a member checks of itself after the fact. Argument: `Member`. |
| `static IReadOnlyCollection<string> Codes { get; }` | Every name, in the order the table lists them. |
| [`KindOf(string)`](#kindofstring) | The kind of refusal a rule is. |
| [`TemplateOf(string)`](#templateofstring) | The English text of a rule, as a template: a placeholder such as `{Permission}` is filled from the argument of that name. |

#### `KindOf(string)`

```csharp
public static ErrorKind KindOf(string code)
```

The kind of refusal a rule is.

**Parameters**

- `code`: One of the names above.

**Exceptions**

- `ArgumentException`: The name is not one of Membership's.

#### `TemplateOf(string)`

```csharp
public static string TemplateOf(string code)
```

The English text of a rule, as a template: a placeholder such as `{Permission}` is filled from the argument of that name.

**Parameters**

- `code`: One of the names above.

**Exceptions**

- `ArgumentException`: The name is not one of Membership's.

### `MembershipErrors.AlreadyMember`

```csharp
public sealed record AlreadyMember : ConflictError
```

The member has a membership already, now or from a later start. A membership that has ended does not count. Arguments: `Resource` and `Member`.

| Member | Summary |
|---|---|
| [`AlreadyMember(string, object?)`](#alreadymemberstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Member.Duplicate`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `AlreadyMember(string, object?)`

```csharp
public AlreadyMember(string Resource, object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.AlreadyOwner`

```csharp
public sealed record AlreadyOwner : ConflictError
```

The member named owner is the owner already. Argument: `Resource`.

| Member | Summary |
|---|---|
| [`AlreadyOwner(string)`](#alreadyownerstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Owner.Same`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `AlreadyOwner(string)`

```csharp
public AlreadyOwner(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.InvalidPeriod`

```csharp
public sealed record InvalidPeriod : InvalidError
```

A membership, or a role, would end at or before its start. Arguments: `Resource`, and `Field`, which is `until`.

| Member | Summary |
|---|---|
| [`InvalidPeriod(string)`](#invalidperiodstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Period-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `InvalidPeriod(string)`

```csharp
public InvalidPeriod(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.KindInNoSet`

```csharp
public sealed record KindInNoSet : ConflictError
```

No role set of the resource holds the member's kind of seat. Arguments: `Resource`, `Member` and `Kind`.

| Member | Summary |
|---|---|
| [`KindInNoSet(string, object?, string)`](#kindinnosetstring-object-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `string Kind { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Member.Kind-InNoSet`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `KindInNoSet(string, object?, string)`

```csharp
public KindInNoSet(string Resource, object? Member, string Kind)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.LastOwner`

```csharp
public sealed record LastOwner : ConflictError
```

The change would leave the resource without an owner. Argument: `Resource`.

| Member | Summary |
|---|---|
| [`LastOwner(string)`](#lastownerstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Owner.Last`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `LastOwner(string)`

```csharp
public LastOwner(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.MemberKindMissing`

```csharp
public sealed record MemberKindMissing : ConflictError
```

A member row has no kind of seat. A member checks this of itself after the fact. Argument: `Member`.

| Member | Summary |
|---|---|
| [`MemberKindMissing(object?)`](#memberkindmissingobject) | The primary constructor. The summary of the type describes what the constructor makes. |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Member.Kind-Missing`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `MemberKindMissing(object?)`

```csharp
public MemberKindMissing(object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.MemberNotActive`

```csharp
public sealed record MemberNotActive : ConflictError
```

The one to be made a member, or owner, is not active, or is not known where members come from. Arguments: `Resource` and `Member`.

| Member | Summary |
|---|---|
| [`MemberNotActive(string, object?)`](#membernotactivestring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Member.NotActive`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `MemberNotActive(string, object?)`

```csharp
public MemberNotActive(string Resource, object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.MemberNotFound`

```csharp
public sealed record MemberNotFound : NotFoundError
```

The one named is not a member, or its membership has ended. Arguments: `Resource` and `Member`.

| Member | Summary |
|---|---|
| [`MemberNotFound(string, object?)`](#membernotfoundstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Member.NotFound`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `MemberNotFound(string, object?)`

```csharp
public MemberNotFound(string Resource, object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.MemberNotFromPlace`

```csharp
public sealed record MemberNotFromPlace : ConflictError
```

The one to be made a member, or to be given a role, is from outside the organization and is not now a member of the place that the members of this resource come from (`[At(MembersComeFromHere = true)]`). Arguments: `Resource` and `Member`.

| Member | Summary |
|---|---|
| [`MemberNotFromPlace(string, object?)`](#membernotfromplacestring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Member.NotFromPlace`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `MemberNotFromPlace(string, object?)`

```csharp
public MemberNotFromPlace(string Resource, object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.NotFound`

```csharp
public sealed record NotFound : NotFoundError
```

The resource does not exist, or the caller may not see it. Both cases give this one error, so the error never tells anyone that a resource exists. Argument: `Resource`.

| Member | Summary |
|---|---|
| [`NotFound(string)`](#notfoundstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Resource.NotFound`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `NotFound(string)`

```csharp
public NotFound(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.NotPermitted`

```csharp
public sealed record NotPermitted : NotPermittedError
```

The caller may see the resource but does not hold the permission the request needs on it. Arguments: `Resource` and `Permission`. `Permission` is `null` when only system work may do it.

| Member | Summary |
|---|---|
| [`NotPermitted(string, string?)`](#notpermittedstring-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `string? Permission { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.NotPermitted`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `NotPermitted(string, string?)`

```csharp
public NotPermitted(string Resource, string? Permission)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.OwnerAddedAndRemoved`

```csharp
public sealed record OwnerAddedAndRemoved : InvalidError
```

One change adds a member as an owner and removes it as an owner. Arguments: `Resource` and `Member`.

| Member | Summary |
|---|---|
| [`OwnerAddedAndRemoved(string, object?)`](#owneraddedandremovedstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Owner.AddedAndRemoved`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `OwnerAddedAndRemoved(string, object?)`

```csharp
public OwnerAddedAndRemoved(string Resource, object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.OwnerOutsideOrganization`

```csharp
public sealed record OwnerOutsideOrganization : ConflictError
```

The one to be named owner, or to open a resource as its owner, is a seat outside the organization. Arguments: `Resource` and `Member`.

| Member | Summary |
|---|---|
| [`OwnerOutsideOrganization(string, object?)`](#owneroutsideorganizationstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Owner.OutsideOrganization`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `OwnerOutsideOrganization(string, object?)`

```csharp
public OwnerOutsideOrganization(string Resource, object? Member)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.OwnerProtected`

```csharp
public sealed record OwnerProtected : ConflictError
```

The change would take the owner off the member list, or give the owner a role. The owner stays a member with no end, and holds its permissions by owning the resource. Argument: `Resource`.

| Member | Summary |
|---|---|
| [`OwnerProtected(string)`](#ownerprotectedstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Owner.Protected`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `OwnerProtected(string)`

```csharp
public OwnerProtected(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.OwnerRoleMissing`

```csharp
public sealed record OwnerRoleMissing : ConflictError
```

The resource has no owner role, so nobody can be made an owner of it. Argument: `Resource`.

| Member | Summary |
|---|---|
| [`OwnerRoleMissing(string)`](#ownerrolemissingstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Owner.Role-Missing`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `OwnerRoleMissing(string)`

```csharp
public OwnerRoleMissing(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.PermissionNotForMembers`

```csharp
public sealed record PermissionNotForMembers : InvalidError
```

A role would give a permission that the resource's rules keep out of a member's role. Arguments: `Resource`, `Permissions`, the permissions refused, and `Field`, which is `permissions`.

| Member | Summary |
|---|---|
| [`PermissionNotForMembers(string, string)`](#permissionnotformembersstring-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `string Permissions { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Permission-NotForMembers`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `PermissionNotForMembers(string, string)`

```csharp
public PermissionNotForMembers(string Resource, string Permissions)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.PermissionNotForSet`

```csharp
public sealed record PermissionNotForSet : InvalidError
```

A role would give permissions that some kind of its role set may not hold. Arguments: `Resource`, `Permissions`, the permissions refused, `Set`, and `Field`, which is `permissions`.

| Member | Summary |
|---|---|
| [`PermissionNotForSet(string, string, string?)`](#permissionnotforsetstring-string-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `string Permissions { get; init; }` | *No documentation.* |
| `string? Set { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Permission-NotForSet`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `PermissionNotForSet(string, string, string?)`

```csharp
public PermissionNotForSet(string Resource, string Permissions, string? Set)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleArchived`

```csharp
public sealed record RoleArchived : ConflictError
```

The role is archived. An archived role gives nothing, and it is not renamed, given permissions or archived again. Argument: `Resource`.

| Member | Summary |
|---|---|
| [`RoleArchived(string)`](#rolearchivedstring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Archived`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleArchived(string)`

```csharp
public RoleArchived(string Resource)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleHeld`

```csharp
public sealed record RoleHeld : ConflictError
```

The member holds the role already, now or from a later start. Arguments: `Resource`, `Member` and `Role`.

| Member | Summary |
|---|---|
| [`RoleHeld(string?, object?, object?)`](#roleheldstring-object-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string? Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Held`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleHeld(string?, object?, object?)`

```csharp
public RoleHeld(string? Resource, object? Member, object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleNameInvalid`

```csharp
public sealed record RoleNameInvalid : InvalidError
```

A role's name is blank or too long, or its description is too long. Arguments: `Resource`, `Min`, `Max`, and `Field`, which is `name` or `description`.

| Member | Summary |
|---|---|
| [`RoleNameInvalid(string?, int, int, string)`](#rolenameinvalidstring-int-int-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string? Resource { get; init; }` | *No documentation.* |
| `int Min { get; init; }` | *No documentation.* |
| `int Max { get; init; }` | *No documentation.* |
| `string Field { get; }` | The input the text is in: `name` or `description`. |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Name-Invalid`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleNameInvalid(string?, int, int, string)`

```csharp
public RoleNameInvalid(string? Resource, int Min, int Max, string Field)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleNotForMembers`

```csharp
public sealed record RoleNotForMembers : InvalidError
```

The role does not go to a member of this resource. The rules do not know the role, or they leave it off a member list. Arguments: `Resource`, `Role`, and `Field`, which is `role`.

| Member | Summary |
|---|---|
| [`RoleNotForMembers(string, object?)`](#rolenotformembersstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.NotForMembers`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleNotForMembers(string, object?)`

```csharp
public RoleNotForMembers(string Resource, object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleNotFound`

```csharp
public sealed record RoleNotFound : NotFoundError
```

The role does not exist among the roles kept for the resource, or it is another customer's. Arguments: `Resource` and `Role`.

| Member | Summary |
|---|---|
| [`RoleNotFound(string, object?)`](#rolenotfoundstring-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.NotFound`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleNotFound(string, object?)`

```csharp
public RoleNotFound(string Resource, object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleNotHeld`

```csharp
public sealed record RoleNotHeld : NotFoundError
```

The member does not hold the role. Arguments: `Resource`, `Member` and `Role`.

| Member | Summary |
|---|---|
| [`RoleNotHeld(string, object?, object?)`](#rolenotheldstring-object-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.NotHeld`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleNotHeld(string, object?, object?)`

```csharp
public RoleNotHeld(string Resource, object? Member, object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RoleNotInSet`

```csharp
public sealed record RoleNotInSet : InvalidError
```

The role is in another role set than the one of the member's kind. Arguments: `Resource`, `Member`, `Role`, and `Field`, which is `role`.

| Member | Summary |
|---|---|
| [`RoleNotInSet(string, object?, object?)`](#rolenotinsetstring-object-object) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `object? Member { get; init; }` | *No documentation.* |
| `object? Role { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.NotInSet`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `RoleNotInSet(string, object?, object?)`

```csharp
public RoleNotInSet(string Resource, object? Member, object? Role)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors.RolePermissionsNotNormalized`

```csharp
public sealed record RolePermissionsNotNormalized : ConflictError
```

A role's permissions are not distinct, not blank and in ordinal order. A role checks this of itself after the fact.

| Member | Summary |
|---|---|
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Permissions-NotNormalized`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

### `MembershipErrors.SetUnknown`

```csharp
public sealed record SetUnknown : InvalidError
```

A role names a role set that the resource's rules do not declare. Arguments: `Resource`, `Set`, and `Field`, which is `set`.

| Member | Summary |
|---|---|
| [`SetUnknown(string, string?)`](#setunknownstring-string) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Resource { get; init; }` | *No documentation.* |
| `string? Set { get; init; }` | *No documentation.* |
| `override string Code { get; }` | The code from \[ErrorCode\]: `Membership.Role.Set-Unknown`. |
| `override string Message { get; }` | The English message from \[ErrorCode\], filled in with the invariant culture. |
| `override IReadOnlyDictionary<string, object?> Arguments { get; }` | The properties of the record, by name. |

#### `SetUnknown(string, string?)`

```csharp
public SetUnknown(string Resource, string? Set)
```

The primary constructor. The summary of the type describes what the constructor makes.

### `MembershipErrors`

```csharp
public static class MembershipErrors
```

One error record per refusal code of Membership. The generator writes `Code`, `Message` and `Arguments` from `[ErrorCode]`. Every resource with members refuses with the same codes. The argument `Resource` carries the name of the resource that refused, such as `documents` ([`IMembershipResource.MembershipName`](resource-and-members.md#imembershipresource)). A member list, the member service and the access questions return a record as a failed `Result<T>`, for example `return new MembershipErrors.MemberNotFound("documents", member);`. `MembershipFailures.resx` translates each code.

**Remarks**

An argument a message shows is a value, such as a permission or an id. The texts say "member" and "role" and never what the resource is. An application with its own words for a resource registers a resx of its own in front of the package's and reads `Resource` to pick a text.

## Texts

Namespace `DTS.Membership`.

### `MembershipFailures`

```csharp
public sealed class MembershipFailures
```

The marker type `MembershipFailures.resx` and `MembershipFailures.nl.resx` are named after: the English and Dutch text of every rule [`MembershipRefusals`](#membershiprefusals) names, each under that name.

Every resource refuses with the same codes, so the texts are read under the codes as they stand. Whatever registers a resource offers these texts to the localizer of an application that phrases its failures in the reader's language (`AddDDDToolkitLocalization`).

The texts say "member" and "role", never what the resource or its members are called. A resource with words of its own, or a language the package does not ship, is a resx of the application's with the same codes: the application's own texts are asked before the package's.

The Dutch texts never use a word for the reader, neither the familiar one nor the formal one: which of the two fits is the application's to say.
