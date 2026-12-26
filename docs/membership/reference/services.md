---
title: "Membership API: Services and access"
sidebar_label: Services and access
---

<!-- Generated from the packages' code and XML documentation by build/ApiReference; do not edit by hand. Regenerate with build/generate-api-reference.sh. -->

# Membership API: Services and access

The services the generator writes for a resource's member class and for its role class, `BoardMemberService` and `BoardRoleService`, and what they take; what the application answers about who may be a member and which roles go to one; the access manager of one kind of resource, the requirements a request states, and the contracts that publish a resource's access to row access rules. A generated service is named after your class and closed over your types: each section shows the package's class it derives from, with the methods it inherits. The access manager is asked for by the resource's class, `MembershipAccessManager<Board>`, and the requirements by the resource's id, so those of documents never answer for folders. Their registration is with Entity Framework, under [Registration](entity-framework.md#registration).

## Member service

Namespace `DTS.Membership.Services`.

### `MemberService<TResource, TResourceId, TMember, TId, TMemberId, TRoleId>`

```csharp
public class MemberService<TResource, TResourceId, TMember, TId, TMemberId, TRoleId> : IMemberLists<TResourceId, TMember>
    where TResource : AggregateRoot<TResourceId>, IMembershipResource, IMembershipResource<TMember, TMemberId, TRoleId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TMember : MemberEntity<TId, TMemberId, TRoleId>
    where TId : struct, IEntityId, IEquatable<TId>
    where TMemberId : struct, IEntityId, IEquatable<TMemberId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

The members of one kind of resource: adding them, giving and taking their roles, removing them, leaving, naming another owner, opening a new resource, and listing who is on one. Your code takes it as `BoardMemberService`, a class the package's generator writes for your member class, closed over your resource and its ids, and the container makes per scope.

```csharp
public sealed class AddMemberHandler(BoardMemberService members) : ICommandHandler<AddMember, Board>
{
    public async ValueTask<Board> Handle(AddMember command, CancellationToken cancellationToken)
        => await members.AddAsync(command.Board, command.Seat, command.Role, until: null, cancellationToken);
}
```

Each change takes the resource, or its id. Both do the same: the service loads the resource itself, tracked, and answers it as it changed and saved it. A member and a role are ids, since a member is somebody of another module and a role is a row of your role class or a name the rules declare. After the cancellation token comes the version the caller last read, for a command that names one: a resource at another version is a lost race.

**What the service checks before a change, in order.** The service checks the permission of the caller first. Rules with [`MemberSource.Resolved`](rules.md#resolveddatabasefunction) refuse a caller whom `ICurrentMember.Require` of the application refuses. The application chooses the refusal code. A resource the caller may not see gives `Membership.Resource.NotFound`. A missing permission gives `Membership.NotPermitted`, which names the permission. A change of the members needs the permission the rules mark `ManagesMembers`. Naming an owner needs the permission marked `NamesOwner`. Only system work makes the change on a resource whose rules mark no permission with `ManagesMembers` or `NamesOwner`. When the access check already checked the current request for that permission on that resource, the service uses the result of that check and runs no second check. Then the service checks that the role is in use and may go to a member. Where the application registered an [`IMemberDirectory<TResourceId, TMemberId>`](#imemberdirectorytresourceid-tmemberid), the service also checks that the member is active. Then the guard `OnChangingMembers()` of the resource and the rules of the member list run. The save is last.

**The caller's own place.** A caller can take a role from itself. A caller can change the period of its membership or of one of its roles. A caller can take itself off the resource, leave the resource, or hand on a resource that the caller owns. After such a change the caller can lack the permission that the save needs. Row level security (RLS) checks that permission on every row that the save writes. So the service saves such a change as system work in the scope of the resource, for the caller ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)). The service does so when the access check of the current request read the resource, and the unit of work holds no other change than the resource. In every other case the save runs as the caller.

**What stays yours.** The resource, its fields and its constructor, which opens its member list. The hooks the generator declares on it: the guard, `OnChangingMembers()`, and the events, `OnMemberAdded`, `OnMemberRemoved`, `OnMemberPeriodChanged`, `OnRoleGiven`, `OnRoleTaken`, `OnRolePeriodChanged` and `OnOwnerNamed`. A rule of your own, such as that nobody gives a role for longer than they hold the permission, asked with the access manager before the call.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.
- `TMember`: The application's member class.
- `TId`: The member class's own id.
- `TMemberId`: What a member is known by.
- `TRoleId`: What a role is known by.

| Member | Summary |
|---|---|
| `MostResources = 200` | The most resources one list of several is asked about. |
| [`MemberService(MembershipAccessManager<TResource>, IMemberRepository<TResource, TResourceId, TMemberId, TRoleId>, ICurrentUser, TimeProvider, IMemberRoles<TResourceId, TRoleId>?, IMemberDirectory<TResourceId, TMemberId>?, IMemberRolePolicy<TResourceId, TRoleId>?, IOwnPlaceWork<TResourceId, TMemberId>?, IMemberKinds<TResourceId, TMemberId>?, IOwnerRole<TResource, TRoleId>?)`](#memberservicemembershipaccessmanagertresource-imemberrepositorytresource-tresourceid-tmemberid-troleid-icurrentuser-timeprovider-imemberrolestresourceid-troleid-imemberdirectorytresourceid-tmemberid-imemberrolepolicytresourceid-troleid-iownplaceworktresourceid-tmemberid-imemberkindstresourceid-tmemberid-iownerroletresource-troleid) | The member service of one kind of resource. |
| `MembershipRules Rules { get; }` | The rules of the resource, with the codes it refuses under. |
| [`OpenAsync(TResource, CancellationToken)`](#openasynctresource-cancellationtoken) | Opens a new resource. |
| [`OpenAsync(TResource, IReadOnlyCollection<TMemberId>, CancellationToken)`](#openasynctresource-ireadonlycollectiontmemberid-cancellationtoken) | Opens a new resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute) with its first owners. |
| [`AddAsync(TResourceId, TMemberId, TRoleId?, DateTimeOffset?, CancellationToken, long?)`](#addasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) | Adds a member, from now until `until` or for good, with `role` for the same period where one is given. |
| [`AddAsync(TResourceId, TMemberId, TRoleId?, MemberPeriod, CancellationToken, long?)`](#addasynctresourceid-tmemberid-troleid-memberperiod-cancellationtoken-long) | Adds a member for `period`. |
| [`AddAsync(TResource, TMemberId, TRoleId?, DateTimeOffset?, CancellationToken, long?)`](#addasynctresource-tmemberid-troleid-datetimeoffset-cancellationtoken-long) | Adds a member, as [`AddAsync`](#addasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) does with the resource's id. |
| [`AddAsync(TResource, TMemberId, TRoleId?, MemberPeriod, CancellationToken, long?)`](#addasynctresource-tmemberid-troleid-memberperiod-cancellationtoken-long) | Adds a member for a period, as [`AddAsync`](#addasynctresourceid-tmemberid-troleid-memberperiod-cancellationtoken-long) does with the resource's id. |
| [`AddMissingAsync(TResourceId, IReadOnlyCollection<NewMember<TMemberId, TRoleId>>, DateTimeOffset?, CancellationToken, long?)`](#addmissingasynctresourceid-ireadonlycollectionnewmembertmemberid-troleid-datetimeoffset-cancellationtoken-long) | Adds the people of `people` who are not members yet, with their roles, in one save. |
| [`AddMissingAsync(TResource, IReadOnlyCollection<NewMember<TMemberId, TRoleId>>, DateTimeOffset?, CancellationToken, long?)`](#addmissingasynctresource-ireadonlycollectionnewmembertmemberid-troleid-datetimeoffset-cancellationtoken-long) | Adds the people who are not members yet, as [`AddMissingAsync`](#addmissingasynctresourceid-ireadonlycollectionnewmembertmemberid-troleid-datetimeoffset-cancellationtoken-long) does with the resource's id. |
| [`GiveRoleAsync(TResourceId, TMemberId, TRoleId, DateTimeOffset?, CancellationToken, long?)`](#giveroleasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) | Gives a member a role, from now until `until` or for good, next to whatever roles it holds. |
| [`GiveRoleAsync(TResourceId, TMemberId, TRoleId, MemberPeriod, CancellationToken, long?)`](#giveroleasynctresourceid-tmemberid-troleid-memberperiod-cancellationtoken-long) | Gives a member a role for `period`. |
| [`GiveRoleAsync(TResource, TMemberId, TRoleId, DateTimeOffset?, CancellationToken, long?)`](#giveroleasynctresource-tmemberid-troleid-datetimeoffset-cancellationtoken-long) | Gives a member a role, as [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) does with the resource's id. |
| [`GiveRoleAsync(TResource, TMemberId, TRoleId, MemberPeriod, CancellationToken, long?)`](#giveroleasynctresource-tmemberid-troleid-memberperiod-cancellationtoken-long) | Gives a member a role for a period, as [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-memberperiod-cancellationtoken-long) does with the resource's id. |
| [`ChangePeriodAsync(TResourceId, TMemberId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`](#changeperiodasynctresourceid-tmemberid-datetimeoffset-datetimeoffset-cancellationtoken-long) | Changes when a membership counts. |
| [`ChangePeriodAsync(TResource, TMemberId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`](#changeperiodasynctresource-tmemberid-datetimeoffset-datetimeoffset-cancellationtoken-long) | Changes when a membership counts, as [`ChangePeriodAsync`](#changeperiodasynctresourceid-tmemberid-datetimeoffset-datetimeoffset-cancellationtoken-long) does with the resource's id. |
| [`ChangeRolePeriodAsync(TResourceId, TMemberId, TRoleId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`](#changeroleperiodasynctresourceid-tmemberid-troleid-datetimeoffset-datetimeoffset-cancellationtoken-long) | Changes when a role that a member holds counts. |
| [`ChangeRolePeriodAsync(TResource, TMemberId, TRoleId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`](#changeroleperiodasynctresource-tmemberid-troleid-datetimeoffset-datetimeoffset-cancellationtoken-long) | Changes when a role counts, as [`ChangeRolePeriodAsync`](#changeroleperiodasynctresourceid-tmemberid-troleid-datetimeoffset-datetimeoffset-cancellationtoken-long) does with the resource's id. |
| [`TakeRoleAsync(TResourceId, TMemberId, TRoleId, CancellationToken, long?)`](#takeroleasynctresourceid-tmemberid-troleid-cancellationtoken-long) | Takes a role from a member, who stays a member with whatever else it holds. |
| [`TakeRoleAsync(TResource, TMemberId, TRoleId, CancellationToken, long?)`](#takeroleasynctresource-tmemberid-troleid-cancellationtoken-long) | Takes a role from a member, as [`TakeRoleAsync`](#takeroleasynctresourceid-tmemberid-troleid-cancellationtoken-long) does with the resource's id. |
| [`RemoveAsync(TResourceId, TMemberId, CancellationToken, long?)`](#removeasynctresourceid-tmemberid-cancellationtoken-long) | Takes a member off the resource, with every role it holds. |
| [`RemoveAsync(TResource, TMemberId, CancellationToken, long?)`](#removeasynctresource-tmemberid-cancellationtoken-long) | Takes a member off the resource, as [`RemoveAsync`](#removeasynctresourceid-tmemberid-cancellationtoken-long) does with the resource's id. |
| [`RemoveLeaverAsync(TResourceId, TMemberId, CancellationToken, long?)`](#removeleaverasynctresourceid-tmemberid-cancellationtoken-long) | Takes a person who left the organization off the resource, with every role the person holds. |
| [`LeaveAsync(TResourceId, CancellationToken, long?)`](#leaveasynctresourceid-cancellationtoken-long) | Takes the caller off the resource, with every role it holds there. |
| [`LeaveAsync(TResource, CancellationToken, long?)`](#leaveasynctresource-cancellationtoken-long) | Takes the caller off the resource, as [`LeaveAsync`](#leaveasynctresourceid-cancellationtoken-long) does with the resource's id. |
| [`NameOwnerAsync(TResourceId, TMemberId, FormerOwner<TRoleId>, CancellationToken, long?)`](#nameownerasynctresourceid-tmemberid-formerownertroleid-cancellationtoken-long) | Names another owner. |
| [`NameOwnerAsync(TResource, TMemberId, FormerOwner<TRoleId>, CancellationToken, long?)`](#nameownerasynctresource-tmemberid-formerownertroleid-cancellationtoken-long) | Names another owner, as [`NameOwnerAsync`](#nameownerasynctresourceid-tmemberid-formerownertroleid-cancellationtoken-long) does with the resource's id. |
| [`ChangeOwnersAsync(TResourceId, IReadOnlyCollection<TMemberId>, IReadOnlyCollection<TMemberId>, CancellationToken, long?)`](#changeownersasynctresourceid-ireadonlycollectiontmemberid-ireadonlycollectiontmemberid-cancellationtoken-long) | Adds and removes owners of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute), in one change. |
| [`ChangeOwnersAsync(TResource, IReadOnlyCollection<TMemberId>, IReadOnlyCollection<TMemberId>, CancellationToken, long?)`](#changeownersasynctresource-ireadonlycollectiontmemberid-ireadonlycollectiontmemberid-cancellationtoken-long) | Changes the owners, as [`ChangeOwnersAsync`](#changeownersasynctresourceid-ireadonlycollectiontmemberid-ireadonlycollectiontmemberid-cancellationtoken-long) does with the resource's id. |
| [`ListAsync(TResourceId, CancellationToken)`](#listasynctresourceid-cancellationtoken) | The members of a resource the caller sees, read for showing: the owner first, then by when each membership starts, then by member, and each member's roles by when each starts, then by role. |
| [`ListAsync(TResource, CancellationToken)`](#listasynctresource-cancellationtoken) | The members of a resource, as [`ListAsync`](#listasynctresourceid-cancellationtoken) answers them with the resource's id. |
| [`ListAsync(IReadOnlyCollection<TResourceId>, CancellationToken)`](#listasyncireadonlycollectiontresourceid-cancellationtoken) | The members of each of `resources` the caller sees, in one statement whatever their number, each list in the order [`ListAsync`](#listasynctresourceid-cancellationtoken) answers in. |
| [`HoldersAsync(TResourceId, string, CancellationToken)`](#holdersasynctresourceid-string-cancellationtoken) | Who holds `permission` now on a resource that the caller sees. |
| [`HoldersAsync(TResource, string, CancellationToken)`](#holdersasynctresource-string-cancellationtoken) | Who holds a permission on a resource, as [`HoldersAsync`](#holdersasynctresourceid-string-cancellationtoken) returns it for the resource's id. |

#### `MemberService(MembershipAccessManager<TResource>, IMemberRepository<TResource, TResourceId, TMemberId, TRoleId>, ICurrentUser, TimeProvider, IMemberRoles<TResourceId, TRoleId>?, IMemberDirectory<TResourceId, TMemberId>?, IMemberRolePolicy<TResourceId, TRoleId>?, IOwnPlaceWork<TResourceId, TMemberId>?, IMemberKinds<TResourceId, TMemberId>?, IOwnerRole<TResource, TRoleId>?)`

```csharp
public MemberService(
    MembershipAccessManager<TResource> access,
    IMemberRepository<TResource, TResourceId, TMemberId, TRoleId> repository,
    ICurrentUser user,
    TimeProvider clock,
    IMemberRoles<TResourceId, TRoleId>? roles = null,
    IMemberDirectory<TResourceId, TMemberId>? directory = null,
    IMemberRolePolicy<TResourceId, TRoleId>? policy = null,
    IOwnPlaceWork<TResourceId, TMemberId>? ownPlace = null,
    IMemberKinds<TResourceId, TMemberId>? kinds = null,
    IOwnerRole<TResource, TRoleId>? ownerRole = null)
```

The member service of one kind of resource. The container makes it; the generated class has the same constructor.

**Parameters**

- `access`: The resource's access manager, which asks what the caller holds.
- `repository`: Where the resource is loaded and saved.
- `user`: Who is calling.
- `clock`: What "now" is.
- `roles`: Which roles there are; the rules answer it themselves where the roles are fixed.
- `directory`: Who may be made a member, or `null` when everybody may.
- `policy`: Which roles may go to a member, or `null` when every one may.
- `ownPlace`: How the save of a change to the caller's own place begins, or `null` for system work in the resource's scope.
- `kinds`: The kind of seat of a member, or `null` where every member is [`MemberKind.Member`](rules.md#memberkind).
- `ownerRole`: The role that makes a member an owner, for a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute). Other resources do not use it.

**Exceptions**

- `InvalidOperationException`: The resource is marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute) and `ownerRole` is missing.

#### `OpenAsync(TResource, CancellationToken)`

```csharp
public Task<Result<TResource>> OpenAsync(TResource resource, CancellationToken cancellationToken)
```

Opens a new resource. The member service checks the owner that the resource's constructor put on the member list, and saves the resource. The access check of the request refuses a caller who may not open a resource. No resource exists yet to hold a permission on. A resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute) opens with [`OpenAsync`](#openasynctresource-ireadonlycollectiontmemberid-cancellationtoken).

**Parameters**

- `resource`: The resource, just made, with its member list opened in its constructor.
- `cancellationToken`: Cancels the work.

**Returns**: The resource, saved.

**Remarks**

Fails with [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive) for an owner the application's directory does not admit, [`MembershipErrors.OwnerOutsideOrganization`](refusals.md#membershiperrorsowneroutsideorganization) for an owner whose kind is outside the organization, and [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset) for an owner whose kind no role set holds.

**Example**

```csharp
var board = await members.OpenAsync(new Board(BoardId.Create(), command.Name, owner, clock.GetUtcNow()), cancellationToken);
```

#### `OpenAsync(TResource, IReadOnlyCollection<TMemberId>, CancellationToken)`

```csharp
public Task<Result<TResource>> OpenAsync(
    TResource resource,
    IReadOnlyCollection<TMemberId> owners,
    CancellationToken cancellationToken)
```

Opens a new resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute) with its first owners. Each owner joins the member list with the owner role, from now on and with no end. Where the resource has no owner role ([`IOwnerRole<in TResource, TRoleId>`](#iownerrolein-tresource-troleid)), each owner joins without a role. The access check of the request, for example `[AtUnit]`, sets who may open a resource and who may name another person as its owner. No resource exists yet to hold a permission on.

**Parameters**

- `resource`: The resource, just made, with nobody on its member list.
- `owners`: The first owners, at least one. The caller does not have to be one of them.
- `cancellationToken`: Cancels the work.

**Returns**: The resource, saved.

**Exceptions**

- `ArgumentException`: `owners` is empty.
- `InvalidOperationException`: The resource is not marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute), or it has members already.

**Remarks**

The caller may hold no permission on the new resource, for example when it names somebody else as the owner. The save therefore runs as system work in the resource's scope, for the caller, when the unit of work holds nothing but the resource. With other changes in the unit of work the save runs as the caller.

Fails with [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive), [`MembershipErrors.OwnerOutsideOrganization`](refusals.md#membershiperrorsowneroutsideorganization) and [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset) for an owner, and with [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers) and [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for the owner role. The resource's guard throws what it refuses.

**Example**

```csharp
var opened = await members.OpenAsync(workshop, command.Leads, cancellationToken);
```

#### `AddAsync(TResourceId, TMemberId, TRoleId?, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> AddAsync(
    TResourceId resource,
    TMemberId member,
    TRoleId? role,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds a member, from now until `until` or for good, with `role` for the same period where one is given. Who adds it is the caller, as a member of the resource.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role it holds from the start, or `null` for none.
- `until`: When the membership ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the member on it.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive), [`MembershipErrors.MemberNotFromPlace`](refusals.md#membershiperrorsmembernotfromplace), [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset), [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers), [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset), [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod) and [`MembershipErrors.AlreadyMember`](refusals.md#membershiperrorsalreadymember). The resource's guard throws what it refuses.

**Example**

```csharp
var board = await members.AddAsync(command.Board, command.Seat, command.Role, until: null, cancellationToken);
```

#### `AddAsync(TResourceId, TMemberId, TRoleId?, MemberPeriod, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> AddAsync(
    TResourceId resource,
    TMemberId member,
    TRoleId? role,
    MemberPeriod period,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds a member for `period`. The period can start later. When `role` is given, the member holds the role for the same period. The refusals are those of [`AddAsync`](#addasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long).

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role that the member holds from the start, or `null` for none.
- `period`: When the membership and the role count.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the member on it.

#### `AddAsync(TResource, TMemberId, TRoleId?, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> AddAsync(
    TResource resource,
    TMemberId member,
    TRoleId? role,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds a member, as [`AddAsync`](#addasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role it holds from the start, or `null` for none.
- `until`: When the membership ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the member on it.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive), [`MembershipErrors.MemberNotFromPlace`](refusals.md#membershiperrorsmembernotfromplace), [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset), [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers), [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset), [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod) and [`MembershipErrors.AlreadyMember`](refusals.md#membershiperrorsalreadymember). The resource's guard throws what it refuses.

**Example**

```csharp
var board = await members.AddAsync(command.Board, command.Seat, command.Role, until: null, cancellationToken);
```

#### `AddAsync(TResource, TMemberId, TRoleId?, MemberPeriod, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> AddAsync(
    TResource resource,
    TMemberId member,
    TRoleId? role,
    MemberPeriod period,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds a member for a period, as [`AddAsync`](#addasynctresourceid-tmemberid-troleid-memberperiod-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role that the member holds from the start, or `null` for none.
- `period`: When the membership and the role count.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the member on it.

#### `AddMissingAsync(TResourceId, IReadOnlyCollection<NewMember<TMemberId, TRoleId>>, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> AddMissingAsync(
    TResourceId resource,
    IReadOnlyCollection<NewMember<TMemberId, TRoleId>> people,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds the people of `people` who are not members yet, with their roles, in one save. The memberships and the roles start now and end at `until`. A person who is a member keeps the same roles and period. The method checks nothing about that person and adds no role. A person whose membership has ended is added again.

**Parameters**

- `resource`: The resource.
- `people`: The people to add. Each person is in the list once.
- `until`: When the memberships and the roles end, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the new members on it. When everybody is a member already, the resource did not change.

**Exceptions**

- `ArgumentException`: `people` holds a person twice.
- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

When the service refuses a person or a role, `AddMissingAsync` returns that refusal and saves nothing. The refusals are those of [`AddAsync`](#addasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long), without [`MembershipErrors.AlreadyMember`](refusals.md#membershiperrorsalreadymember).

The caller needs the permission that manages the members of the role set of each new member. A caller who does not see the resource gets [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound).

**Example**

```csharp
var board = await members.AddMissingAsync(
    command.Board, [new(rhea, [editor]), new(leo, [])], until: null, cancellationToken);
```

#### `AddMissingAsync(TResource, IReadOnlyCollection<NewMember<TMemberId, TRoleId>>, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> AddMissingAsync(
    TResource resource,
    IReadOnlyCollection<NewMember<TMemberId, TRoleId>> people,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds the people who are not members yet, as [`AddMissingAsync`](#addmissingasynctresourceid-ireadonlycollectionnewmembertmemberid-troleid-datetimeoffset-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `people`: The people to add. Each person is in the list once.
- `until`: When the memberships and the roles end, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the new members on it. When everybody is a member already, the resource did not change.

**Exceptions**

- `ArgumentException`: `people` holds a person twice.
- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

When the service refuses a person or a role, `AddMissingAsync` returns that refusal and saves nothing. The refusals are those of [`AddAsync`](#addasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long), without [`MembershipErrors.AlreadyMember`](refusals.md#membershiperrorsalreadymember).

The caller needs the permission that manages the members of the role set of each new member. A caller who does not see the resource gets [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound).

**Example**

```csharp
var board = await members.AddMissingAsync(
    command.Board, [new(rhea, [editor]), new(leo, [])], until: null, cancellationToken);
```

#### `GiveRoleAsync(TResourceId, TMemberId, TRoleId, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> GiveRoleAsync(
    TResourceId resource,
    TMemberId member,
    TRoleId role,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Gives a member a role, from now until `until` or for good, next to whatever roles it holds. Who gives it is the caller, as a member of the resource.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `until`: When the role ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the role given.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the role's set, [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers), [`MembershipErrors.MemberNotFromPlace`](refusals.md#membershiperrorsmembernotfromplace), [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for a role of another set or for another kind of seat than the member's, [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod), [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.RoleHeld`](refusals.md#membershiperrorsroleheld), and [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the owner. For a role with [`FoundRole.Kinds`](rules.md#foundrole) the caller needs the permission that manages the member's set. The resource's guard throws what it refuses.

#### `GiveRoleAsync(TResourceId, TMemberId, TRoleId, MemberPeriod, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> GiveRoleAsync(
    TResourceId resource,
    TMemberId member,
    TRoleId role,
    MemberPeriod period,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Gives a member a role for `period`. The period can start later. The refusals are those of [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long).

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `period`: When the role counts. The role counts only while the membership does.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the role given.

#### `GiveRoleAsync(TResource, TMemberId, TRoleId, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> GiveRoleAsync(
    TResource resource,
    TMemberId member,
    TRoleId role,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Gives a member a role, as [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `until`: When the role ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the role given.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the role's set, [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers), [`MembershipErrors.MemberNotFromPlace`](refusals.md#membershiperrorsmembernotfromplace), [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for a role of another set or for another kind of seat than the member's, [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod), [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.RoleHeld`](refusals.md#membershiperrorsroleheld), and [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the owner. For a role with [`FoundRole.Kinds`](rules.md#foundrole) the caller needs the permission that manages the member's set. The resource's guard throws what it refuses.

#### `GiveRoleAsync(TResource, TMemberId, TRoleId, MemberPeriod, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> GiveRoleAsync(
    TResource resource,
    TMemberId member,
    TRoleId role,
    MemberPeriod period,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Gives a member a role for a period, as [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-memberperiod-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `period`: When the role counts. The role counts only while the membership does.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the role given.

#### `ChangePeriodAsync(TResourceId, TMemberId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> ChangePeriodAsync(
    TResourceId resource,
    TMemberId member,
    DateTimeOffset? from,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Changes when a membership counts. The roles of the member keep their periods. A role counts only while the membership does. When the caller changes its own membership, the member service saves the change as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)). The service does so when the access check of the current request read the resource, and the unit of work holds no other change than the resource.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `from`: When the membership starts, or `null` to keep its start.
- `until`: When the membership ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the period changed.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound) for a member whose membership has ended, [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod), [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the owner, and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner) for an end or a later start of the last owner of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute). The resource's guard throws what it refuses.

**Example**

```csharp
var board = await members.ChangePeriodAsync(command.Board, command.Seat, from: null, until: command.Until, cancellationToken);
```

#### `ChangePeriodAsync(TResource, TMemberId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> ChangePeriodAsync(
    TResource resource,
    TMemberId member,
    DateTimeOffset? from,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Changes when a membership counts, as [`ChangePeriodAsync`](#changeperiodasynctresourceid-tmemberid-datetimeoffset-datetimeoffset-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `from`: When the membership starts, or `null` to keep its start.
- `until`: When the membership ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the period changed.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound) for a member whose membership has ended, [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod), [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the owner, and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner) for an end or a later start of the last owner of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute). The resource's guard throws what it refuses.

**Example**

```csharp
var board = await members.ChangePeriodAsync(command.Board, command.Seat, from: null, until: command.Until, cancellationToken);
```

#### `ChangeRolePeriodAsync(TResourceId, TMemberId, TRoleId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> ChangeRolePeriodAsync(
    TResourceId resource,
    TMemberId member,
    TRoleId role,
    DateTimeOffset? from,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Changes when a role that a member holds counts. The role counts only while the membership does. When the caller changes its own role, the member service saves the change as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)). The service does so when the access check of the current request read the resource, and the unit of work holds no other change than the resource.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `from`: When the role starts, or `null` to keep its start.
- `until`: When the role ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the period changed.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.RoleNotHeld`](refusals.md#membershiperrorsrolenotheld) for a role that has ended, [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod), and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner) for an end or a later start of the owner role of the last owner. The resource's guard throws what it refuses.

#### `ChangeRolePeriodAsync(TResource, TMemberId, TRoleId, DateTimeOffset?, DateTimeOffset?, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> ChangeRolePeriodAsync(
    TResource resource,
    TMemberId member,
    TRoleId role,
    DateTimeOffset? from,
    DateTimeOffset? until,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Changes when a role counts, as [`ChangeRolePeriodAsync`](#changeroleperiodasynctresourceid-tmemberid-troleid-datetimeoffset-datetimeoffset-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `from`: When the role starts, or `null` to keep its start.
- `until`: When the role ends, or `null` for no end.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the period changed.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.RoleNotHeld`](refusals.md#membershiperrorsrolenotheld) for a role that has ended, [`MembershipErrors.InvalidPeriod`](refusals.md#membershiperrorsinvalidperiod), and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner) for an end or a later start of the owner role of the last owner. The resource's guard throws what it refuses.

#### `TakeRoleAsync(TResourceId, TMemberId, TRoleId, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> TakeRoleAsync(
    TResourceId resource,
    TMemberId member,
    TRoleId role,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes a role from a member, who stays a member with whatever else it holds. Any role can be taken, one that is no longer in use too. When the caller takes a role from itself, the member service saves the change as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)). The service does so when the access check of the current request read the resource, and the unit of work holds no other change than the resource.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the role taken.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.RoleNotHeld`](refusals.md#membershiperrorsrolenotheld) and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner). The resource's guard throws what it refuses.

#### `TakeRoleAsync(TResource, TMemberId, TRoleId, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> TakeRoleAsync(
    TResource resource,
    TMemberId member,
    TRoleId role,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes a role from a member, as [`TakeRoleAsync`](#takeroleasynctresourceid-tmemberid-troleid-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `role`: The role.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with the role taken.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.RoleNotHeld`](refusals.md#membershiperrorsrolenotheld) and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner). The resource's guard throws what it refuses.

#### `RemoveAsync(TResourceId, TMemberId, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> RemoveAsync(
    TResourceId resource,
    TMemberId member,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes a member off the resource, with every role it holds. The owner stays until somebody else is named owner. When the caller takes itself off, the member service saves the change as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)). The service does so when the access check of the current request read the resource, and the unit of work holds no other change than the resource.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, without the member.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner). The resource's guard throws what it refuses.

#### `RemoveAsync(TResource, TMemberId, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> RemoveAsync(
    TResource resource,
    TMemberId member,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes a member off the resource, as [`RemoveAsync`](#removeasynctresourceid-tmemberid-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `member`: The member.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, without the member.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner). The resource's guard throws what it refuses.

#### `RemoveLeaverAsync(TResourceId, TMemberId, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> RemoveLeaverAsync(
    TResourceId resource,
    TMemberId leaver,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes a person who left the organization off the resource, with every role the person holds. On a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute), the method also removes the last owner. The resource then has no owner until [`ChangeOwnersAsync`](#changeownersasynctresourceid-ireadonlycollectiontmemberid-ireadonlycollectiontmemberid-cancellationtoken-long) adds one. Call the method from the handler of the event that ends a seat, as system work.

**Parameters**

- `resource`: The resource.
- `leaver`: The member who left the organization.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, without the member.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that manages the members of the member's role set, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound), and [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the property marked `[Owner]`. The resource's guard throws what it refuses.

**Example**

```csharp
foreach (var project in await reading.CrewsToLeaveAsync(notification.SeatId, cancellationToken))
{
    _ = (await crew.RemoveLeaverAsync(project, notification.SeatId, cancellationToken)).Value;
}
```

#### `LeaveAsync(TResourceId, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> LeaveAsync(
    TResourceId resource,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes the caller off the resource, with every role it holds there. The caller needs no permission. The caller sees the resource, is a member of the resource and does not own the resource. The member service saves the change as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)). The service does so when the access check of the current request read the resource, and the unit of work holds no other change than the resource.

**Parameters**

- `resource`: The resource.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, without the caller.

**Exceptions**

- `ErrorException`: The application refuses the caller.
- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) for a resource the caller does not see, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound) for a caller that is no member, and [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the owner, or [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner) for the last owner of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute). The resource's guard throws what it refuses.

#### `LeaveAsync(TResource, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> LeaveAsync(
    TResource resource,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Takes the caller off the resource, as [`LeaveAsync`](#leaveasynctresourceid-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, without the caller.

**Exceptions**

- `ErrorException`: The application refuses the caller.
- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) for a resource the caller does not see, [`MembershipErrors.MemberNotFound`](refusals.md#membershiperrorsmembernotfound) for a caller that is no member, and [`MembershipErrors.OwnerProtected`](refusals.md#membershiperrorsownerprotected) for the owner, or [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner) for the last owner of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute). The resource's guard throws what it refuses.

#### `NameOwnerAsync(TResourceId, TMemberId, FormerOwner<TRoleId>, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> NameOwnerAsync(
    TResourceId resource,
    TMemberId owner,
    FormerOwner<TRoleId> formerOwner,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Names another owner. The new owner is a member from now on and with no end, and holds no role. The member service adds the new owner to the list when the new owner is no member yet. `formerOwner` sets whether the owner before stays on the list as a member with a role or leaves the list. The resource's `OnOwnerNamed` hook gets the change. An owner that hands on its own resource is saved as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)).

**Parameters**

- `resource`: The resource.
- `owner`: The member that is to own the resource.
- `formerOwner`: `FormerOwner.StaysAs(role)`, or `FormerOwner.Leaves`.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with its new owner.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that names the owner, [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive) for the new owner, [`MembershipErrors.OwnerOutsideOrganization`](refusals.md#membershiperrorsowneroutsideorganization) and [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset) for the new owner's kind, [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers) and [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for the role the owner before stays in, and [`MembershipErrors.AlreadyOwner`](refusals.md#membershiperrorsalreadyowner). The resource's guard throws what it refuses.

#### `NameOwnerAsync(TResource, TMemberId, FormerOwner<TRoleId>, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> NameOwnerAsync(
    TResource resource,
    TMemberId owner,
    FormerOwner<TRoleId> formerOwner,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Names another owner, as [`NameOwnerAsync`](#nameownerasynctresourceid-tmemberid-formerownertroleid-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `owner`: The member that is to own the resource.
- `formerOwner`: `FormerOwner.StaysAs(role)`, or `FormerOwner.Leaves`.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with its new owner.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that names the owner, [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive) for the new owner, [`MembershipErrors.OwnerOutsideOrganization`](refusals.md#membershiperrorsowneroutsideorganization) and [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset) for the new owner's kind, [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers) and [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for the role the owner before stays in, and [`MembershipErrors.AlreadyOwner`](refusals.md#membershiperrorsalreadyowner). The resource's guard throws what it refuses.

#### `ChangeOwnersAsync(TResourceId, IReadOnlyCollection<TMemberId>, IReadOnlyCollection<TMemberId>, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> ChangeOwnersAsync(
    TResourceId resource,
    IReadOnlyCollection<TMemberId> add,
    IReadOnlyCollection<TMemberId> remove,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Adds and removes owners of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute), in one change. A member in `add` gets the owner role from now on and with no end, and joins the resource when that member is not on the list yet. The membership of an added member loses its end date. A member in `remove` loses the owner role and stays a member with its other roles. An owner that is added again and a removed member that is no owner change nothing. The resource's `OnOwnersChanged` hook gets the change. An owner that removes itself is saved as system work in the scope of the resource ([`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid)).

**Parameters**

- `resource`: The resource.
- `add`: The members to make an owner.
- `remove`: The members to take the owner role from.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with its owners changed.

**Exceptions**

- `InvalidOperationException`: The resource is not marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute).
- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

The caller needs the permission marked `NamesOwner` or the permission that manages the members of the first role set, because [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) with the owner role makes an owner as well.

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted), [`MembershipErrors.OwnerRoleMissing`](refusals.md#membershiperrorsownerrolemissing) where the resource has no owner role, [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive), [`MembershipErrors.OwnerOutsideOrganization`](refusals.md#membershiperrorsowneroutsideorganization) and [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset) for a new owner, [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers) and [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for the owner role, [`MembershipErrors.OwnerAddedAndRemoved`](refusals.md#membershiperrorsowneraddedandremoved) and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner). The resource's guard throws what it refuses.

**Example**

```csharp
var workshop = await members.ChangeOwnersAsync(command.Workshop, add: [vic], remove: [leo], cancellationToken);
```

#### `ChangeOwnersAsync(TResource, IReadOnlyCollection<TMemberId>, IReadOnlyCollection<TMemberId>, CancellationToken, long?)`

```csharp
public Task<Result<TResource>> ChangeOwnersAsync(
    TResource resource,
    IReadOnlyCollection<TMemberId> add,
    IReadOnlyCollection<TMemberId> remove,
    CancellationToken cancellationToken,
    long? expectedVersion = null)
```

Changes the owners, as [`ChangeOwnersAsync`](#changeownersasynctresourceid-ireadonlycollectiontmemberid-ireadonlycollectiontmemberid-cancellationtoken-long) does with the resource's id.

**Parameters**

- `resource`: The resource.
- `add`: The members to make an owner.
- `remove`: The members to take the owner role from.
- `cancellationToken`: Cancels the work.
- `expectedVersion`: The version of the resource the caller last read, or `null`.

**Returns**: The resource, with its owners changed.

**Exceptions**

- `InvalidOperationException`: The resource is not marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute).
- `ConcurrencyConflictException`: The resource is not at `expectedVersion`, or the resource changed while the method saved the change.

**Remarks**

The caller needs the permission marked `NamesOwner` or the permission that manages the members of the first role set, because [`GiveRoleAsync`](#giveroleasynctresourceid-tmemberid-troleid-datetimeoffset-cancellationtoken-long) with the owner role makes an owner as well.

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound), [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted), [`MembershipErrors.OwnerRoleMissing`](refusals.md#membershiperrorsownerrolemissing) where the resource has no owner role, [`MembershipErrors.MemberNotActive`](refusals.md#membershiperrorsmembernotactive), [`MembershipErrors.OwnerOutsideOrganization`](refusals.md#membershiperrorsowneroutsideorganization) and [`MembershipErrors.KindInNoSet`](refusals.md#membershiperrorskindinnoset) for a new owner, [`MembershipErrors.RoleNotForMembers`](refusals.md#membershiperrorsrolenotformembers) and [`MembershipErrors.RoleNotInSet`](refusals.md#membershiperrorsrolenotinset) for the owner role, [`MembershipErrors.OwnerAddedAndRemoved`](refusals.md#membershiperrorsowneraddedandremoved) and [`MembershipErrors.LastOwner`](refusals.md#membershiperrorslastowner). The resource's guard throws what it refuses.

**Example**

```csharp
var workshop = await members.ChangeOwnersAsync(command.Workshop, add: [vic], remove: [leo], cancellationToken);
```

#### `ListAsync(TResourceId, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TMember>>> ListAsync(
    TResourceId resource,
    CancellationToken cancellationToken)
```

The members of a resource the caller sees, read for showing: the owner first, then by when each membership starts, then by member, and each member's roles by when each starts, then by role. Members whose membership has ended, or is still to start, are in it too; `member.AppliesAt(now)` and `member.HoldsAt(role, now)` say what counts at a moment.

**Parameters**

- `resource`: The resource.
- `cancellationToken`: Cancels the query.

**Returns**: Its members, your member class, as they were read.

**Exceptions**

- `ErrorException`: The application refuses the caller.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) for a resource the caller does not see.

#### `ListAsync(TResource, CancellationToken)`

```csharp
public Task<Result<IReadOnlyList<TMember>>> ListAsync(
    TResource resource,
    CancellationToken cancellationToken)
```

The members of a resource, as [`ListAsync`](#listasynctresourceid-cancellationtoken) answers them with the resource's id.

**Parameters**

- `resource`: The resource.
- `cancellationToken`: Cancels the query.

**Returns**: Its members, your member class, as they were read.

**Exceptions**

- `ErrorException`: The application refuses the caller.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) for a resource the caller does not see.

#### `ListAsync(IReadOnlyCollection<TResourceId>, CancellationToken)`

```csharp
public Task<IReadOnlyDictionary<TResourceId, IReadOnlyList<TMember>>> ListAsync(
    IReadOnlyCollection<TResourceId> resources,
    CancellationToken cancellationToken)
```

The members of each of `resources` the caller sees, in one statement whatever their number, each list in the order [`ListAsync`](#listasynctresourceid-cancellationtoken) answers in. A resource the caller does not see is not in the answer.

**Parameters**

- `resources`: The resources, at most [`MostResources`](#memberservicetresource-tresourceid-tmember-tid-tmemberid-troleid) different ones.
- `cancellationToken`: Cancels the query.

**Returns**: The members of each resource the caller sees, by its id.

**Exceptions**

- `ArgumentException`: More than [`MostResources`](#memberservicetresource-tresourceid-tmember-tid-tmemberid-troleid) different resources are asked about.
- `ErrorException`: The application refuses the caller.

#### `HoldersAsync(TResourceId, string, CancellationToken)`

```csharp
public Task<Result<PermissionHolders<TMemberId>>> HoldersAsync(
    TResourceId resource,
    string permission,
    CancellationToken cancellationToken)
```

Who holds `permission` now on a resource that the caller sees. The result has the members who hold the permission on the resource, and the people who hold the permission from above. The member service reads the holders on each call. Use [`PermissionHolders.ToNotify`](#permissionholderstmemberid) to choose whom to send a notification about work that needs the permission.

A member counts while its membership and its role apply, its kind may hold the permission, and [`IMemberDirectory<TResourceId, TMemberId>`](#imemberdirectorytresourceid-tmemberid) admits the member and lets the member use the permission. A caller that may not read who holds what above the resource gets fewer people in [`PermissionHolders.FromAbove`](#permissionholderstmemberid), or none. System work gets all of these people, so send notifications from system work.

**Parameters**

- `resource`: The resource.
- `permission`: A permission. A permission nobody can hold on the resource has no holders.
- `cancellationToken`: Cancels the queries.

**Exceptions**

- `ErrorException`: The application refuses the caller.
- `InvalidOperationException`: The resource is reached from above, and nothing registered returns the holders at one of its places.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) for a resource the caller does not see.

**Example**

```csharp
var holders = await members.HoldersAsync(change.BoardId, BoardPermissions.Approve, cancellationToken);
```

#### `HoldersAsync(TResource, string, CancellationToken)`

```csharp
public Task<Result<PermissionHolders<TMemberId>>> HoldersAsync(
    TResource resource,
    string permission,
    CancellationToken cancellationToken)
```

Who holds a permission on a resource, as [`HoldersAsync`](#holdersasynctresourceid-string-cancellationtoken) returns it for the resource's id.

**Parameters**

- `resource`: The resource.
- `permission`: A permission. A permission nobody can hold on the resource has no holders.
- `cancellationToken`: Cancels the queries.

**Exceptions**

- `ErrorException`: The application refuses the caller.
- `InvalidOperationException`: The resource is reached from above, and nothing registered returns the holders at one of its places.

**Remarks**

Fails with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) for a resource the caller does not see.

**Example**

```csharp
var holders = await members.HoldersAsync(change.BoardId, BoardPermissions.Approve, cancellationToken);
```

### `IMemberRepository<TResource, TResourceId, TMemberId, TRoleId>`

```csharp
public interface IMemberRepository<TResource, TResourceId, TMemberId, TRoleId>
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TMemberId : struct, IEntityId, IEquatable<TMemberId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Where the member service of one kind of resource loads, adds and saves the resource: the unit of work of the scope. A storage package implements it and registers it with the resource; an application never takes it.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.
- `TMemberId`: What a member is known by.
- `TRoleId`: What a role is known by.

| Member | Summary |
|---|---|
| `TMemberId? CurrentMember { get; }` | Who the current caller is as a member of the resource, as its rules say, or `null` for a caller that is nobody's member, system work among them: who a change is recorded as made by. |
| [`CurrentKind`](#currentkind) | The kind of seat of the current caller. |
| `MemberKind? CurrentKindOrNull { get; }` | The kind of seat of the current caller, or `null` for a caller that is nobody's member, system work among them. By default every member is [`MemberKind.Member`](rules.md#memberkind). |
| [`FindAsync(TResourceId, long?, CancellationToken)`](#findasynctresourceid-long-cancellationtoken) | The resource with its members, tracked by the unit of work for a change and its save; or `null` when it is not there for the caller. |
| [`ReadAsync(IReadOnlyCollection<TResourceId>, MemberReach<TResource>, CancellationToken)`](#readasyncireadonlycollectiontresourceid-memberreachtresource-cancellationtoken) | The resources of `resources` within `reach`, each with its members, read for showing: the unit of work does not track them. |
| [`RolesWithAsync(string, CancellationToken)`](#roleswithasyncstring-cancellationtoken) | The roles in use that give `permission` to a member of the resource: from the rules, from the rows of the resource's role class, or from the application for roles kept elsewhere. |
| [`HoldersFromAboveAsync(TResource, string, CancellationToken)`](#holdersfromaboveasynctresource-string-cancellationtoken) | The people who hold `permission` at a place of `resource`, or above that place, each once and in no order. |
| [`FromPlaceAsync(TResource, IReadOnlyCollection<TMemberId>, CancellationToken)`](#fromplaceasynctresource-ireadonlycollectiontmemberid-cancellationtoken) | Returns the members in `members` that are now members of the place that the members of `resource` come from (`[At(MembersComeFromHere = true)]`). |
| [`Add(TResource)`](#addtresource) | Adds a new resource to the unit of work. |
| [`ChangedBesides(IReadOnlySet<object>)`](#changedbesidesireadonlysetobject) | What the unit of work would write besides `parts`: the name of each kind of thing it holds a change to that is none of them, or none. |
| [`SaveAsync(CancellationToken)`](#saveasynccancellationtoken) | Saves everything the unit of work holds, with the domain events raised, in one transaction. |

#### `CurrentKind`

```csharp
MemberKind CurrentKind { get; }
```

The kind of seat of the current caller. A storage package implements [`CurrentKindOrNull`](#imemberrepositorytresource-tresourceid-tmemberid-troleid), and this property reads it.

**Exceptions**

- `ErrorException`: `Access.NotSignedIn` for a caller that is nobody's member, such as system work.

#### `FindAsync(TResourceId, long?, CancellationToken)`

```csharp
Task<TResource?> FindAsync(
    TResourceId resource,
    long? expectedVersion,
    CancellationToken cancellationToken)
```

The resource with its members, tracked by the unit of work for a change and its save; or `null` when it is not there for the caller.

**Parameters**

- `resource`: The resource.
- `expectedVersion`: The version the caller last read, or `null` to change the resource as it is now: a resource at another version is a lost race.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ConcurrencyConflictException`: The resource is not at `expectedVersion`.

#### `ReadAsync(IReadOnlyCollection<TResourceId>, MemberReach<TResource>, CancellationToken)`

```csharp
Task<IReadOnlyList<TResource>> ReadAsync(
    IReadOnlyCollection<TResourceId> resources,
    MemberReach<TResource> reach,
    CancellationToken cancellationToken)
```

The resources of `resources` within `reach`, each with its members, read for showing: the unit of work does not track them.

**Parameters**

- `resources`: The resources asked about.
- `reach`: The resources the caller sees, as the resource's access manager made it.
- `cancellationToken`: Cancels the query.

#### `RolesWithAsync(string, CancellationToken)`

```csharp
Task<IReadOnlyCollection<TRoleId>> RolesWithAsync(
    string permission,
    CancellationToken cancellationToken)
```

The roles in use that give `permission` to a member of the resource: from the rules, from the rows of the resource's role class, or from the application for roles kept elsewhere.

**Parameters**

- `permission`: A permission.
- `cancellationToken`: Cancels the query.

#### `HoldersFromAboveAsync(TResource, string, CancellationToken)`

```csharp
Task<IReadOnlyCollection<TMemberId>> HoldersFromAboveAsync(
    TResource resource,
    string permission,
    CancellationToken cancellationToken)
```

The people who hold `permission` at a place of `resource`, or above that place, each once and in no order. The list is empty for a resource whose rules are not reached from above.

**Parameters**

- `resource`: The resource, as it was read.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `InvalidOperationException`: Nothing registered returns the holders at a place of the resource.

#### `FromPlaceAsync(TResource, IReadOnlyCollection<TMemberId>, CancellationToken)`

```csharp
Task<IReadOnlyCollection<TMemberId>> FromPlaceAsync(
    TResource resource,
    IReadOnlyCollection<TMemberId> members,
    CancellationToken cancellationToken)
```

Returns the members in `members` that are now members of the place that the members of `resource` come from (`[At(MembersComeFromHere = true)]`). For a resource without that setting, the method returns all of them.

**Parameters**

- `resource`: The resource, as it was loaded.
- `members`: Members from outside the organization.
- `cancellationToken`: Cancels the query.

#### `Add(TResource)`

```csharp
void Add(TResource resource)
```

Adds a new resource to the unit of work.

**Parameters**

- `resource`: The resource, just made.

#### `ChangedBesides(IReadOnlySet<object>)`

```csharp
IReadOnlyList<string> ChangedBesides(IReadOnlySet<object> parts)
```

What the unit of work would write besides `parts`: the name of each kind of thing it holds a change to that is none of them, or none.

**Parameters**

- `parts`: The resource, its members and the roles they hold, each by reference.

#### `SaveAsync(CancellationToken)`

```csharp
Task SaveAsync(CancellationToken cancellationToken)
```

Saves everything the unit of work holds, with the domain events raised, in one transaction.

**Parameters**

- `cancellationToken`: Cancels the save.

**Exceptions**

- `ConcurrencyConflictException`: Somebody else saved the same resource first.

### `IOwnPlaceWork<TResourceId, TMemberId>`

```csharp
public interface IOwnPlaceWork<TResourceId, TMemberId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TMemberId : struct, IEntityId, IEquatable<TMemberId>
```

Begins system work in the scope of the resource for the save of a change to the caller's place on the resource. The caller can take a role from itself or leave the resource. The caller can change the period of its membership or of one of its roles. An owner can hand the resource to another owner. After such a change the caller can lack the permission that the save needs. The member service begins this work only after the access check passed, and only when the unit of work holds no other change.

The registration is optional. Without an [`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid) the member service calls `access.BeginSystem(scope)` of the core's `AccessManager`. For rules that name no scope the member service calls `access.BeginSystemBypassingRowAccess()`. When the members are seats, DTS Pro registers an [`IOwnPlaceWork<TResourceId, TMemberId>`](#iownplaceworktresourceid-tmemberid) that begins the system work in the caller's organization. The rows that the save writes record the caller's seat in `Created` and `Changed`.

**Type parameters**

- `TResourceId`: The id of the kind of resource the members are of.
- `TMemberId`: What a member is known by.

| Member | Summary |
|---|---|
| [`Begin(TMemberId, string?)`](#begintmemberid-string) | Begins the resource's own work in `scope`, for `member`, the caller. |

#### `Begin(TMemberId, string?)`

```csharp
IDisposable Begin(TMemberId member, string? scope)
```

Begins the resource's own work in `scope`, for `member`, the caller.

**Parameters**

- `member`: The caller, as a member of the resource.
- `scope`: The scope of the resource's own work, one its rules name; `null` for rules that name none, whose own work is the application's, past every row access rule.

**Returns**: What ends the work when disposed.

### `IMemberLists<TResourceId, TMember>`

```csharp
public interface IMemberLists<TResourceId, TMember>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TMember : class
```

The part of the member service that lists the members of several resources at once. The members' DataLoader reads through this interface. The generated member service implements the interface, and `Add{Resource}Membership` registers the member service as this interface.

**Type parameters**

- `TResourceId`: The resource's id.
- `TMember`: The application's member class.

| Member | Summary |
|---|---|
| `MembershipRules Rules { get; }` | The rules of the resource, with the name its refusals carry. |
| [`ListAsync(IReadOnlyCollection<TResourceId>, CancellationToken)`](#listasyncireadonlycollectiontresourceid-cancellationtoken-1) | The members of each of `resources` the caller sees, in one query. |

#### `ListAsync(IReadOnlyCollection<TResourceId>, CancellationToken)`

```csharp
Task<IReadOnlyDictionary<TResourceId, IReadOnlyList<TMember>>> ListAsync(
    IReadOnlyCollection<TResourceId> resources,
    CancellationToken cancellationToken)
```

The members of each of `resources` the caller sees, in one query. A resource the caller does not see is left out.

**Parameters**

- `resources`: The resources, at most [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different ones.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: More than [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different resources are asked about.
- `ErrorException`: The application refuses the caller.

### `PermissionHolders<TMemberId>`

```csharp
public sealed record PermissionHolders<TMemberId>
    where TMemberId : struct, IEntityId, IEquatable<TMemberId>
```

Who holds one permission on one resource at the moment of the question, as [`MemberService.HoldersAsync`](#holdersasynctresourceid-string-cancellationtoken) returns it: the members of the resource, and the people who hold the permission from above.

**Type parameters**

- `TMemberId`: What a member is known by.

| Member | Summary |
|---|---|
| [`PermissionHolders(IReadOnlyList<TMemberId>, IReadOnlyList<TMemberId>)`](#permissionholdersireadonlylisttmemberid-ireadonlylisttmemberid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<TMemberId> Members { get; init; }` | The members who hold the permission by owning the resource, by their membership or through a role on it, in the order of the member list. |
| `IReadOnlyList<TMemberId> FromAbove { get; init; }` | The people who hold the permission at a place of the resource, or above that place, each once. A member of the resource who also holds the permission from above is in both lists. |
| `IReadOnlyList<TMemberId> ToNotify { get; }` | Who to notify about work that needs the permission: [`Members`](#permissionholderstmemberid), or [`FromAbove`](#permissionholderstmemberid) when no member holds the permission. The list is empty when nobody holds the permission. |

#### `PermissionHolders(IReadOnlyList<TMemberId>, IReadOnlyList<TMemberId>)`

```csharp
public PermissionHolders(IReadOnlyList<TMemberId> Members, IReadOnlyList<TMemberId> FromAbove)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Members`: The members who hold the permission by owning the resource, by their membership or through a role on it, in the order of the member list.
- `FromAbove`: The people who hold the permission at a place of the resource, or above that place, each once. A member of the resource who also holds the permission from above is in both lists.

## Role service

Namespace `DTS.Membership.Services`.

### `CustomRoleService<TRole, TRoleId, TResource>`

```csharp
public class CustomRoleService<TRole, TRoleId, TResource>
    where TRole : CustomRoleAggregate<TRoleId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
    where TResource : class
```

The service makes, renames, archives and reads the roles that a customer makes for one kind of resource. The service also makes the starter roles, sets the descriptions and the permissions of roles, and updates roles from their starter roles. The generator of the package writes a class for your role class and the resource, for example `BoardRoleService`. The container makes one instance of the class per scope, and your code takes that class.

```csharp
public sealed class RenameBoardRoleHandler(BoardRoleService roles) : ICommandHandler<RenameBoardRole, BoardRole>
{
    public async ValueTask<BoardRole> Handle(RenameBoardRole command, CancellationToken cancellationToken)
        => await roles.RenameAsync(command.Role, command.Name, cancellationToken);
}
```

Each change takes the role, or its id; both load the role and answer it as it was changed and saved. The service hands the role the resource's rules, so no handler does. Each change needs the permission the rules name for it ([`Roles.ManagedWith`](rules.md#roles-1)), held for the whole of what the roles are kept for: the service asks it of what the application registered for that ([`ICustomRoleAccess<TResource>`](#icustomroleaccesstresource)), which the join with an organization's package answers for the whole organization. Where the rules name none, or nothing answers, only system work changes the roles.

**The role class and its hooks.** Your code declares the role class, its constructor and the fields it adds, such as the customer that owns the role. The generator declares the partial methods `OnRenamed()`, `OnDescriptionSet()`, `OnPermissionsSet(set)` and `OnArchived()` on the role class. The role calls the method after each change that changed a value. Raise your events in these methods. A role class can have a scope of its own. For example, a role class that is kept per garden passes the garden to the reads and to the starter roles with `scope: role => role.GardenId == garden`.

The reads answer the roles there are for the caller: what the context's own rules let through, the roles of the caller's organization for a class marked with the organization package's marker. They ask no permission.

**Type parameters**

- `TRole`: The application's role class.
- `TRoleId`: The role class's id.
- `TResource`: The resource the roles are of.

| Member | Summary |
|---|---|
| `MostIds = 200` | How many ids one question by id takes. |
| [`CustomRoleService(ICustomRoleRepository<TRole, TRoleId>, MembershipAccessManager<TResource>, ICurrentUser, ICustomRoleAccess<TResource>?)`](#customroleserviceicustomrolerepositorytrole-troleid-membershipaccessmanagertresource-icurrentuser-icustomroleaccesstresource) | The role service of one role class. |
| `MembershipRules Rules { get; }` | The rules of the resource the roles are of: what a role's constructor takes. |
| [`CreateAsync(TRole, CancellationToken)`](#createasynctrole-cancellationtoken) | Adds a role made with your class's constructor, and saves it. |
| [`CreateStarterRolesAsync(Func<CustomRoleDraft, TRole>, CancellationToken, Expression<Func<TRole, bool>>?)`](#createstarterrolesasyncfunccustomroledraft-trole-cancellationtoken-expressionfunctrole-bool) | Makes the starter roles the rules declare that the roles there are for the caller do not have yet, each through `make`, and saves them. |
| [`FollowStarterRolesAsync(Func<CustomRoleDraft, TRole>, CancellationToken, Expression<Func<TRole, bool>>?)`](#followstarterrolesasyncfunccustomroledraft-trole-cancellationtoken-expressionfunctrole-bool) | Makes the starter roles the rules declare that the roles there are for the caller do not have yet, each through `make`, and makes every other role made from a starter role follow it ([`CustomRoleAggregate.FollowStarterRole`](resource-and-members.md#followstarterrolemembershiprules)), in one save. |
| [`RenameAsync(TRoleId, string, CancellationToken)`](#renameasynctroleid-string-cancellationtoken) | Renames a role. |
| [`RenameAsync(TRole, string, CancellationToken)`](#renameasynctrole-string-cancellationtoken) | Renames a role, as [`RenameAsync`](#renameasynctroleid-string-cancellationtoken) does with its id. |
| [`SetDescriptionAsync(TRoleId, string?, CancellationToken)`](#setdescriptionasynctroleid-string-cancellationtoken) | Sets the description of a role. |
| [`SetDescriptionAsync(TRole, string?, CancellationToken)`](#setdescriptionasynctrole-string-cancellationtoken) | Sets the description of a role, as [`SetDescriptionAsync`](#setdescriptionasynctroleid-string-cancellationtoken) does with its id. |
| [`SetPermissionsAsync(TRoleId, IReadOnlyCollection<string>, CancellationToken)`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) | Sets the permissions a role gives, for every member that holds it. |
| [`SetPermissionsAsync(TRole, IReadOnlyCollection<string>, CancellationToken)`](#setpermissionsasynctrole-ireadonlycollectionstring-cancellationtoken) | Sets the permissions a role gives, as [`SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) does with its id. |
| [`ArchiveAsync(TRoleId, CancellationToken)`](#archiveasynctroleid-cancellationtoken) | Archives a role: it stays on every member that holds it, gives nothing from now on, and is not given again. |
| [`ArchiveAsync(TRole, CancellationToken)`](#archiveasynctrole-cancellationtoken) | Archives a role, as [`ArchiveAsync`](#archiveasynctroleid-cancellationtoken) does with its id. |
| [`ListAsync(CancellationToken, Expression<Func<TRole, bool>>?)`](#listasynccancellationtoken-expressionfunctrole-bool) | Every role there is for the caller, archived ones included, by name: your class, whole, read for showing. |
| [`ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#byidasyncireadonlycollectiontroleid-cancellationtoken) | The roles of `roles` there are for the caller, read for showing: for a list that names the roles its rows hold by id. |

#### `CustomRoleService(ICustomRoleRepository<TRole, TRoleId>, MembershipAccessManager<TResource>, ICurrentUser, ICustomRoleAccess<TResource>?)`

```csharp
public CustomRoleService(
    ICustomRoleRepository<TRole, TRoleId> repository,
    MembershipAccessManager<TResource> access,
    ICurrentUser user,
    ICustomRoleAccess<TResource>? roleAccess = null)
```

The role service of one role class. The container makes it; the generated class has the same constructor.

**Parameters**

- `repository`: Where the roles are loaded and saved.
- `access`: The access manager of the resource the roles are of, for its rules.
- `user`: Who is calling.
- `roleAccess`: Whether the caller may change the roles, or `null` where only system work may.

#### `CreateAsync(TRole, CancellationToken)`

```csharp
public Task<Result<TRole>> CreateAsync(TRole role, CancellationToken cancellationToken)
```

Adds a role made with your class's constructor, and saves it.

**Parameters**

- `role`: The role, just made.
- `cancellationToken`: Cancels the work.

**Returns**: The role, saved.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles. Your context throws what it refuses a second role of one name with.

**Example**

```csharp
var role = await roles.CreateAsync(new BoardRole(BoardRoleId.Create(), organization, new CustomRoleDraft(command.Name, command.Description, command.Permissions)), cancellationToken);
```

#### `CreateStarterRolesAsync(Func<CustomRoleDraft, TRole>, CancellationToken, Expression<Func<TRole, bool>>?)`

```csharp
public Task<Result<IReadOnlyList<TRole>>> CreateStarterRolesAsync(
    Func<CustomRoleDraft, TRole> make,
    CancellationToken cancellationToken,
    Expression<Func<TRole, bool>>? scope = null)
```

Makes the starter roles the rules declare that the roles there are for the caller do not have yet, each through `make`, and saves them. A starter role is told by what it was made from, so one a customer renamed or archived is not made again, and asking twice makes nothing the second time.

**Parameters**

- `make`: Makes a role of your class from a starter role's draft: its name, its permissions and the starter role it is made from.
- `cancellationToken`: Cancels the work.
- `scope`: The roles of one scope of your own, for a role class kept per that scope; left out, every role there is for the caller.

**Returns**: The roles it made, in the order the rules declare them; none when every one is there.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles.

**Example**

```csharp
var made = await roles.CreateStarterRolesAsync(draft => new BoardRole(BoardRoleId.Create(), organization, draft), cancellationToken);
```

#### `FollowStarterRolesAsync(Func<CustomRoleDraft, TRole>, CancellationToken, Expression<Func<TRole, bool>>?)`

```csharp
public Task<StarterRolesFollowed<TRole, TRoleId>> FollowStarterRolesAsync(
    Func<CustomRoleDraft, TRole> make,
    CancellationToken cancellationToken,
    Expression<Func<TRole, bool>>? scope = null)
```

Makes the starter roles the rules declare that the roles there are for the caller do not have yet, each through `make`, and makes every other role made from a starter role follow it ([`CustomRoleAggregate.FollowStarterRole`](resource-and-members.md#followstarterrolemembershiprules)), in one save. A permission the starter role gained is added, a permission it lost is taken out, and what the customer changed stays. An archived role follows nothing and is not made again. A renamed role follows.

System work alone runs it, in any scope, because what a starter role holds is the application's decision. In an application joined to an organization's package, that package runs it when it makes a customer and at every start of the host, through the class the generator writes for the role class. It saves only when something changed, so a second run in a row reads and writes nothing. A starter role whose name a customer already gave another role fails the save of a role class with a unique index on the name, and with it the rest of that customer's roles, until that role is renamed.

An application with no such package calls [`CreateStarterRolesAsync`](#createstarterrolesasyncfunccustomroledraft-trole-cancellationtoken-expressionfunctrole-bool), or this, itself. The toolkit cannot know when one of its scopes begins.

**Parameters**

- `make`: Makes a role of your class from a starter role's draft: its name, its permissions and the starter role it is made from.
- `cancellationToken`: Cancels the work.
- `scope`: The roles of one scope of your own, for a role class kept per that scope; left out, every role there is for the caller.

**Returns**: The roles it made, the roles whose permissions changed, and the roles whose starter role the rules no longer declare.

**Exceptions**

- `ErrorException`: `Access.SystemOnly` for anyone but begun system work.

**Example**

```csharp
using (access.BeginSystem("gardens"))
{
    var followed = await roles.FollowStarterRolesAsync(draft => new PlotRole(PlotRoleId.Create(), garden, draft), cancellationToken, scope: role => role.GardenId == garden);
}
```

#### `RenameAsync(TRoleId, string, CancellationToken)`

```csharp
public Task<Result<TRole>> RenameAsync(
    TRoleId role,
    string name,
    CancellationToken cancellationToken)
```

Renames a role. The description stays as it is. A call with the same name changes nothing.

**Parameters**

- `role`: The role.
- `name`: The new name of the role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, renamed.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound), [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived) and [`MembershipErrors.RoleNameInvalid`](refusals.md#membershiperrorsrolenameinvalid). Your context throws what it refuses a second role of one name with.

#### `RenameAsync(TRole, string, CancellationToken)`

```csharp
public Task<Result<TRole>> RenameAsync(TRole role, string name, CancellationToken cancellationToken)
```

Renames a role, as [`RenameAsync`](#renameasynctroleid-string-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `name`: The new name of the role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, renamed.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound), [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived) and [`MembershipErrors.RoleNameInvalid`](refusals.md#membershiperrorsrolenameinvalid). Your context throws what it refuses a second role of one name with.

#### `SetDescriptionAsync(TRoleId, string?, CancellationToken)`

```csharp
public Task<Result<TRole>> SetDescriptionAsync(
    TRoleId role,
    string? description,
    CancellationToken cancellationToken)
```

Sets the description of a role. The name stays as it is. A call with the same description changes nothing.

**Parameters**

- `role`: The role.
- `description`: What the role is for. `null` clears the description.
- `cancellationToken`: Cancels the work.

**Returns**: The role with its new description.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound), [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived), and [`MembershipErrors.RoleNameInvalid`](refusals.md#membershiperrorsrolenameinvalid) for a description that is too long.

#### `SetDescriptionAsync(TRole, string?, CancellationToken)`

```csharp
public Task<Result<TRole>> SetDescriptionAsync(
    TRole role,
    string? description,
    CancellationToken cancellationToken)
```

Sets the description of a role, as [`SetDescriptionAsync`](#setdescriptionasynctroleid-string-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `description`: What the role is for. `null` clears the description.
- `cancellationToken`: Cancels the work.

**Returns**: The role with its new description.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound), [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived), and [`MembershipErrors.RoleNameInvalid`](refusals.md#membershiperrorsrolenameinvalid) for a description that is too long.

#### `SetPermissionsAsync(TRoleId, IReadOnlyCollection<string>, CancellationToken)`

```csharp
public Task<Result<TRole>> SetPermissionsAsync(
    TRoleId role,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

Sets the permissions a role gives, for every member that holds it. The same permissions again change nothing.

**Parameters**

- `role`: The role.
- `permissions`: Every permission it gives from now on.
- `cancellationToken`: Cancels the work.

**Returns**: The role, with its new permissions.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound), [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived), [`MembershipErrors.PermissionNotForMembers`](refusals.md#membershiperrorspermissionnotformembers) and [`MembershipErrors.PermissionNotForSet`](refusals.md#membershiperrorspermissionnotforset).

#### `SetPermissionsAsync(TRole, IReadOnlyCollection<string>, CancellationToken)`

```csharp
public Task<Result<TRole>> SetPermissionsAsync(
    TRole role,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

Sets the permissions a role gives, as [`SetPermissionsAsync`](#setpermissionsasynctroleid-ireadonlycollectionstring-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `permissions`: Every permission it gives from now on.
- `cancellationToken`: Cancels the work.

**Returns**: The role, with its new permissions.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound), [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived), [`MembershipErrors.PermissionNotForMembers`](refusals.md#membershiperrorspermissionnotformembers) and [`MembershipErrors.PermissionNotForSet`](refusals.md#membershiperrorspermissionnotforset).

#### `ArchiveAsync(TRoleId, CancellationToken)`

```csharp
public Task<Result<TRole>> ArchiveAsync(TRoleId role, CancellationToken cancellationToken)
```

Archives a role: it stays on every member that holds it, gives nothing from now on, and is not given again.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, archived.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound) and [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived).

#### `ArchiveAsync(TRole, CancellationToken)`

```csharp
public Task<Result<TRole>> ArchiveAsync(TRole role, CancellationToken cancellationToken)
```

Archives a role, as [`ArchiveAsync`](#archiveasynctroleid-cancellationtoken) does with its id.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the work.

**Returns**: The role, archived.

**Remarks**

Fails with [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted) without the permission that changes the roles, [`MembershipErrors.RoleNotFound`](refusals.md#membershiperrorsrolenotfound) and [`MembershipErrors.RoleArchived`](refusals.md#membershiperrorsrolearchived).

#### `ListAsync(CancellationToken, Expression<Func<TRole, bool>>?)`

```csharp
public Task<IReadOnlyList<TRole>> ListAsync(
    CancellationToken cancellationToken,
    Expression<Func<TRole, bool>>? scope = null)
```

Every role there is for the caller, archived ones included, by name: your class, whole, read for showing.

**Parameters**

- `cancellationToken`: Cancels the query.
- `scope`: The roles of one scope of your own; left out, every role there is for the caller.

#### `ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
public Task<IReadOnlyList<TRole>> ByIdAsync(
    IReadOnlyCollection<TRoleId> roles,
    CancellationToken cancellationToken)
```

The roles of `roles` there are for the caller, read for showing: for a list that names the roles its rows hold by id. A role that is not there for the caller is not in the answer.

**Parameters**

- `roles`: The roles, at most [`MostIds`](#customroleservicetrole-troleid-tresource) different ones.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: More than [`MostIds`](#customroleservicetrole-troleid-tresource) different roles are asked about.

### `ICustomRoleRepository<TRole, TRoleId>`

```csharp
public interface ICustomRoleRepository<TRole, TRoleId>
    where TRole : CustomRoleAggregate<TRoleId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

The role service of one role class loads, adds and saves roles through this repository. The repository uses the unit of work of the scope. The rules that the context of the application applies to its rows, such as the customer that owns the role, also apply here. A storage package implements the repository and registers the repository with the resource of the roles. An application does not use the repository.

**Type parameters**

- `TRole`: The application's role class.
- `TRoleId`: The role class's id.

| Member | Summary |
|---|---|
| [`FindAsync(TRoleId, CancellationToken)`](#findasynctroleid-cancellationtoken) | The role, tracked for a change and its save; or `null` when it is not there for the caller. |
| [`ListAsync(Expression<Func<TRole, bool>>?, bool, CancellationToken)`](#listasyncexpressionfunctrole-bool-bool-cancellationtoken) | The roles there are for the caller, archived ones included, within `scope` where one is given: tracked, for the starter roles made beside them, or read for showing. |
| [`ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`](#byidasyncireadonlycollectiontroleid-cancellationtoken-1) | The roles of `roles` there are for the caller, read for showing. |
| [`Add(TRole)`](#addtrole) | Adds a new role to the unit of work. |
| [`SaveAsync(CancellationToken)`](#saveasynccancellationtoken-1) | Saves everything the unit of work holds, with the domain events raised, in one transaction. |

#### `FindAsync(TRoleId, CancellationToken)`

```csharp
Task<TRole?> FindAsync(TRoleId role, CancellationToken cancellationToken)
```

The role, tracked for a change and its save; or `null` when it is not there for the caller.

**Parameters**

- `role`: The role.
- `cancellationToken`: Cancels the query.

#### `ListAsync(Expression<Func<TRole, bool>>?, bool, CancellationToken)`

```csharp
Task<IReadOnlyList<TRole>> ListAsync(
    Expression<Func<TRole, bool>>? scope,
    bool tracked,
    CancellationToken cancellationToken)
```

The roles there are for the caller, archived ones included, within `scope` where one is given: tracked, for the starter roles made beside them, or read for showing.

**Parameters**

- `scope`: The roles of one scope of the application's own, or `null` for every role there is for the caller.
- `tracked`: Whether the unit of work tracks them.
- `cancellationToken`: Cancels the query.

#### `ByIdAsync(IReadOnlyCollection<TRoleId>, CancellationToken)`

```csharp
Task<IReadOnlyList<TRole>> ByIdAsync(
    IReadOnlyCollection<TRoleId> roles,
    CancellationToken cancellationToken)
```

The roles of `roles` there are for the caller, read for showing.

**Parameters**

- `roles`: The roles asked about.
- `cancellationToken`: Cancels the query.

#### `Add(TRole)`

```csharp
void Add(TRole role)
```

Adds a new role to the unit of work.

**Parameters**

- `role`: The role, just made.

#### `SaveAsync(CancellationToken)`

```csharp
Task SaveAsync(CancellationToken cancellationToken)
```

Saves everything the unit of work holds, with the domain events raised, in one transaction.

**Parameters**

- `cancellationToken`: Cancels the save.

### `ICustomRoleAccess<TResource>`

```csharp
public interface ICustomRoleAccess<TResource>
    where TResource : class
```

Whether the caller may change the roles a customer makes for one kind of resource: holds the permission the rules name for it ([`Roles.ManagedWith`](rules.md#roles-1)) for the whole of what the roles are kept for. The roles are a customer's as a whole, not one resource's, so Membership cannot answer it from a resource's members: the role service asks this.

Optional. Without one only system work changes the roles. The join with an organization's package registers one that asks the organization whether the caller holds the permission for the whole of it.

**Type parameters**

- `TResource`: The resource the roles are of.

| Member | Summary |
|---|---|
| [`RequireAsync(string, CancellationToken)`](#requireasyncstring-cancellationtoken) | Requires the caller to hold `permission` for the whole of what the roles are kept for. |

#### `RequireAsync(string, CancellationToken)`

```csharp
ValueTask<Result> RequireAsync(string permission, CancellationToken cancellationToken)
```

Requires the caller to hold `permission` for the whole of what the roles are kept for.

**Parameters**

- `permission`: The permission the rules name for changing the roles.
- `cancellationToken`: Cancels the question.

**Returns**: A success, or the error that says the caller does not hold it.

**Exceptions**

- `ErrorException`: The caller is nobody, as the caller's own check refuses it.

### `StarterRolesFollowed<TRole, TRoleId>`

```csharp
public sealed record StarterRolesFollowed<TRole, TRoleId>
    where TRole : CustomRoleAggregate<TRoleId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

What following the starter roles did ([`CustomRoleService.FollowStarterRolesAsync`](#followstarterrolesasyncfunccustomroledraft-trole-cancellationtoken-expressionfunctrole-bool)). A role that follows its starter role already, one a customer made and one that is archived are in none of the lists.

**Type parameters**

- `TRole`: The application's role class.
- `TRoleId`: The role class's id.

| Member | Summary |
|---|---|
| [`StarterRolesFollowed(IReadOnlyList<TRole>, IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>)`](#starterrolesfollowedireadonlylisttrole-ireadonlylisttroleid-ireadonlylisttroleid) | The primary constructor. The summary of the type describes what the constructor makes. |
| `IReadOnlyList<TRole> Made { get; init; }` | The roles made, in the order the rules declare their starter roles. |
| `IReadOnlyList<TRoleId> Changed { get; init; }` | The roles whose permissions changed, each with the class's `OnPermissionsSet(set)` called. |
| `IReadOnlyList<TRoleId> WithoutTheirStarterRole { get; init; }` | The roles made from a starter role the rules no longer declare. They keep their permissions, and follow the starter role again if the rules declare it again under the same name. |

#### `StarterRolesFollowed(IReadOnlyList<TRole>, IReadOnlyList<TRoleId>, IReadOnlyList<TRoleId>)`

```csharp
public StarterRolesFollowed(
    IReadOnlyList<TRole> Made,
    IReadOnlyList<TRoleId> Changed,
    IReadOnlyList<TRoleId> WithoutTheirStarterRole)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Made`: The roles made, in the order the rules declare their starter roles.
- `Changed`: The roles whose permissions changed, each with the class's `OnPermissionsSet(set)` called.
- `WithoutTheirStarterRole`: The roles made from a starter role the rules no longer declare. They keep their permissions, and follow the starter role again if the rules declare it again under the same name.

## Who may be a member

Namespace `DTS.Membership.Services`.

### `IMemberDirectory<TResourceId, TMemberId>`

```csharp
public interface IMemberDirectory<TResourceId, TMemberId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TMemberId : struct, IEntityId, IEquatable<TMemberId>
```

Says whether somebody can be made a member of one kind of resource: whether the id is one the application knows, and whoever it stands for is active. An application implements it where it keeps its users, and the member manager of that kind of resource asks it before a member is added, an owner named or a resource opened.

Optional. Without one every id is admitted: a resource whose members are users of an identity provider often has nowhere to ask. The join with an organization's package answers it for members that are seats.

It is asked for by the resource, so two kinds of resource whose members are known by the same id each have their own, or share one registered for both.

**Type parameters**

- `TResourceId`: The id of the kind of resource the members are of.
- `TMemberId`: What a member is known by.

| Member | Summary |
|---|---|
| [`IsActiveAsync(TMemberId, CancellationToken)`](#isactiveasynctmemberid-cancellationtoken) | Whether `member` is known and active, so that it may be made a member. |
| [`AllowedAsync(IReadOnlyCollection<TMemberId>, string, CancellationToken)`](#allowedasyncireadonlycollectiontmemberid-string-cancellationtoken) | The members among `members` that the application lets use `permission`. |

#### `IsActiveAsync(TMemberId, CancellationToken)`

```csharp
ValueTask<bool> IsActiveAsync(TMemberId member, CancellationToken cancellationToken)
```

Whether `member` is known and active, so that it may be made a member.

**Parameters**

- `member`: The one to be made a member.
- `cancellationToken`: Cancels the lookup.

#### `AllowedAsync(IReadOnlyCollection<TMemberId>, string, CancellationToken)`

```csharp
ValueTask<IReadOnlyCollection<TMemberId>> AllowedAsync(
    IReadOnlyCollection<TMemberId> members,
    string permission,
    CancellationToken cancellationToken)
```

The members among `members` that the application lets use `permission`. The member service calls `AllowedAsync` when it lists the holders of a permission. An application leaves out a member whose licence does not allow the permission, and reads the licences in one query. The default implementation returns every member.

**Parameters**

- `members`: The members who hold the permission by a role, by being a member, by owning or from above.
- `permission`: The permission.
- `cancellationToken`: Cancels the lookup.

### `IMemberRolePolicy<TResourceId, TRoleId>`

```csharp
public interface IMemberRolePolicy<TResourceId, TRoleId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Says whether a role that exists may go to a member of one kind of resource: a rule of the application's own on top of the roles there are, such as roles an organization keeps for itself and never gives on a resource. The member service of that kind of resource asks it when a role is given; what was given once can always be taken back, so it is not asked when a role is taken.

Without an implementation, a member can get every role. The member service checks the permission that manages the members before the caller gives a role.

Implement one of the two methods. A rule about the role alone goes in [`MayHoldAsync`](#mayholdasynctroleid-cancellationtoken). A rule that depends on the resource, or on who gives the role, goes in [`MayHoldAsync`](#mayholdasynctresourceid-troleid-memberkind-cancellationtoken), for example a list of roles that a guest may give in a workshop. The member service calls `MayHoldAsync(resource, role, giver, cancellationToken)`. By default, that overload calls `MayHoldAsync(role, cancellationToken)`.

**Type parameters**

- `TResourceId`: The id of the kind of resource the members are of.
- `TRoleId`: What a role is known by.

| Member | Summary |
|---|---|
| [`MayHoldAsync(TRoleId, CancellationToken)`](#mayholdasynctroleid-cancellationtoken) | Whether `role` may be given to a member of any resource of this kind. |
| [`MayHoldAsync(TResourceId, TRoleId, MemberKind?, CancellationToken)`](#mayholdasynctresourceid-troleid-memberkind-cancellationtoken) | Whether `giver` may give `role` to a member of `resource`. |

#### `MayHoldAsync(TRoleId, CancellationToken)`

```csharp
ValueTask<bool> MayHoldAsync(TRoleId role, CancellationToken cancellationToken)
```

Whether `role` may be given to a member of any resource of this kind. `true` by default.

**Parameters**

- `role`: A role that exists.
- `cancellationToken`: Cancels the lookup.

#### `MayHoldAsync(TResourceId, TRoleId, MemberKind?, CancellationToken)`

```csharp
ValueTask<bool> MayHoldAsync(
    TResourceId resource,
    TRoleId role,
    MemberKind? giver,
    CancellationToken cancellationToken)
```

Whether `giver` may give `role` to a member of `resource`. By default the method returns the result of [`MayHoldAsync`](#mayholdasynctroleid-cancellationtoken).

**Parameters**

- `resource`: The resource whose member gets the role.
- `role`: A role that exists.
- `giver`: The kind of seat of the caller, or `null` for system work and for a caller that is nobody's member.
- `cancellationToken`: Cancels the lookup.

### `IOwnerRole<in TResource, TRoleId>`

```csharp
public interface IOwnerRole<in TResource, TRoleId>
    where TResource : class
    where TRoleId : struct, IEntityId, IEquatable<TRoleId>
```

Returns the role that makes a member an owner of a resource marked [`OwnersByRoleAttribute`](resource-and-members.md#ownersbyroleattribute). The application registers one `IOwnerRole` per scope for each resource marked `[OwnersByRole]`. The container cannot make the member service without an `IOwnerRole`. The example returns the copy of a starter role, which the application's `IRoleService` reads.

```csharp
public sealed class WorkshopLead(IRoleService roles) : IOwnerRole<Workshop, RoleId>
{
    public async ValueTask<RoleId?> FindAsync(Workshop resource, CancellationToken cancellationToken)
        => (await roles.ListAsync(RoleAudience.Resource, cancellationToken)).Value
            .FirstOrDefault(role => role.FromStarterRole == WorkshopMembership.LeadRole)?.Id;
}
```

**Type parameters**

- `TResource`: The resource's aggregate.
- `TRoleId`: What a role is known by.

| Member | Summary |
|---|---|
| [`FindAsync(TResource, CancellationToken)`](#findasynctresource-cancellationtoken) | The owner role of `resource`, or `null` where the resource has no owner role, for example in an organization that has no role made from the starter role. |

#### `FindAsync(TResource, CancellationToken)`

```csharp
ValueTask<TRoleId?> FindAsync(TResource resource, CancellationToken cancellationToken)
```

The owner role of `resource`, or `null` where the resource has no owner role, for example in an organization that has no role made from the starter role. A resource without an owner role has no owners. The first members of a resource without an owner role join without a role, and the member service protects no last owner.

**Parameters**

- `resource`: The resource. A new resource is not saved yet.
- `cancellationToken`: Cancels the lookup.

## Access manager

Namespace `DTS.Membership.Access`.

### `MembershipAccessManager`

```csharp
public static class MembershipAccessManager
```

Makes the access manager of one kind of resource over what a storage answers. A storage package calls it where it registers the resource; an application takes the service it made, [`MembershipAccessManager<TResource>`](#membershipaccessmanagertresource).

| Member | Summary |
|---|---|
| `MostResources = 200` | The most resources one question about several is asked about. |
| [`Over(IMembershipStorage<TResource, TResourceId>)`](#overimembershipstoragetresource-tresourceid) | The access manager of `TResource`, over what `storage` answers. |

#### `Over(IMembershipStorage<TResource, TResourceId>)`

```csharp
public static MembershipAccessManager<TResource> Over<TResource, TResourceId>(IMembershipStorage<TResource, TResourceId> storage)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The access manager of `TResource`, over what `storage` answers.

**Parameters**

- `storage`: What the storage answers about the resource, for the current caller.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentNullException`: `storage` is null.

### `MembershipAccessManager<TResource>`

```csharp
public sealed class MembershipAccessManager<TResource>
    where TResource : class
```

What the current caller may do on the resources of one kind, such as `MembershipAccessManager<Board>`: whether it holds a permission on a board, how and until when, and which permissions it holds on several. Your code takes it from the container, as any service:

```csharp
public sealed class ArchiveBoardHandler(IBoardRepository boards, MembershipAccessManager<Board> boardAccess) : ICommandHandler<ArchiveBoard>
{
    public async ValueTask<Unit> Handle(ArchiveBoard command, CancellationToken cancellationToken)
    {
        var board = await boards.GetAsync(command.Board, cancellationToken);
        var hold = await boardAccess.HoldAsync(board, BoardPermissions.Edit, cancellationToken);
        // ...
    }
}
```

Each question takes the resource, and has an overload that takes its id, for a caller that has only the id, as a request does: `boardAccess.HoldAsync(command.Board, ...)` ([`MembershipAccessManagerExtensions`](#membershipaccessmanagerextensions)). An answer about a resource names it as it was asked about: the resource for the resource, the id for an id.

Which resources the caller holds a permission on is asked of the resource's own set, inside a statement of your own: `db.Boards.WhereIHold(BoardPermissions.View)`, which the storage package writes. [`Reach`](#reachstring) is the lower level under it, for a statement that reads more than which resources are held.

Every method of the access manager runs its checks in the same order and returns the first refusal. Rules with [`MemberSource.Resolved`](rules.md#resolveddatabasefunction) refuse a caller whom `ICurrentMember.Require` of the application refuses. The application chooses the refusal code. A resource the caller may not see gives `Membership.Resource.NotFound`, the same as a resource that does not exist, so the refusal does not tell the caller that the resource exists. A resource the caller sees without the permission gives `Membership.NotPermitted`, which names the permission. Each refusal of a resource carries the name of the resource as the argument `Resource`.

It answers what a caller holds and nothing more. Who may add a member, give a role or hand a resource on is the application's to decide, by requiring a permission of its choice on each of its commands, and by whatever further rule it writes over the answer. The storage package registers it for each kind of resource, per scope; every question is asked for the caller that is current when it is asked, so it follows every `Begin` made after it was handed out.

**Type parameters**

- `TResource`: The resource's aggregate: the application's class that holds the members.

| Member | Summary |
|---|---|
| `MembershipRules Rules { get; }` | The rules of the resource, with the codes it refuses under. |
| [`RequireCurrentUser()`](#requirecurrentuser) | Refuses a caller nothing can be answered for at all, with that caller's own refusal. |
| [`Reach(string)`](#reachstring) | The resources the caller reaches for `permission`, as a set a statement of your own takes: the lower level under `db.Boards.WhereIHold(permission)`, for a statement that reads how each resource is held, or one on another context than the request's. |
| [`ReachSeen()`](#reachseen) | The resources that the caller sees, as a set for a statement of your own. |
| [`HoldAsync(TResource, string, CancellationToken)`](#holdasynctresource-string-cancellationtoken) | What the caller holds on `resource`, in one statement: `null` when the caller does not see it, which is also the answer for a resource that no longer exists; otherwise the resource, the version it is at, and how the caller holds `permission` on it and until when, if it does. |
| [`HoldsOnAnyAsync(string, CancellationToken)`](#holdsonanyasyncstring-cancellationtoken) | Whether the caller holds `permission` on one resource of the kind or more, now, in one statement. |
| [`RequireOnAnyAsync(string, CancellationToken)`](#requireonanyasyncstring-cancellationtoken) | Requires the caller to hold `permission` on one resource of the kind or more, now. |
| [`RequireAsync(TResource, string, CancellationToken)`](#requireasynctresource-string-cancellationtoken) | Requires the caller to hold `permission` on `resource`: what a command about one resource passes before it changes it. |
| [`ViaAsync(TResource, string, CancellationToken)`](#viaasynctresource-string-cancellationtoken) | How the caller holds `permission` on a resource it may see, or `null` when it does not hold it: for a query that answers with what its caller may do, where not holding the permission is an answer and not a refusal. |
| [`PermissionsOnAsync(IReadOnlyCollection<TResource>, IReadOnlyCollection<string>, CancellationToken)`](#permissionsonasyncireadonlycollectiontresource-ireadonlycollectionstring-cancellationtoken) | The permissions of `permissions` the caller holds on each of `resources` it sees, in one statement whatever their number, keyed by the resources that were given. |

#### `RequireCurrentUser()`

```csharp
public void RequireCurrentUser()
```

Refuses a caller nothing can be answered for at all, with that caller's own refusal. Where the caller's member id is its own id or a claim there is no such caller: one that is nobody's member simply reaches nothing, so this returns for everybody. Where the application resolves who a caller is as a member ([`MemberSource.Resolved`](rules.md#resolveddatabasefunction)), a caller the application refuses outright, somebody who is nobody in the organization the resources belong to, is refused here, before anything is read.

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `Reach(string)`

```csharp
public MemberReach<TResource> Reach(string permission)
```

The resources the caller reaches for `permission`, as a set a statement of your own takes: the lower level under `db.Boards.WhereIHold(permission)`, for a statement that reads how each resource is held, or one on another context than the request's. Those it is a member of now with a role that gives the permission, for a permission that being a member gives those it is a member of at all, for a permission of the resource those it owns, and, where the rules let a resource be reached from above, those that sit where the caller holds the permission, or below. Every resource for the application's own work; none for a caller that is nobody.

The reach contains the resources where the caller holds one permission. A member holds a permission on a resource only when the member sees the resource. A caller above the resource sees the resource with [`MembershipRules.EveryMemberPermission`](rules.md#everymemberpermission). A caller above the resource that holds only another permission is within this reach and does not see the resource. [`HoldAsync`](#holdasynctresource-string-cancellationtoken) and [`PermissionsOnAsync`](#permissionsonasyncireadonlycollectiontresource-ireadonlycollectionstring-cancellationtoken) return only resources that the caller sees. For the same result in a statement of your own, filter with [`ReachSeen`](#reachseen) first and with this reach after that.

**Parameters**

- `permission`: A permission.

#### `ReachSeen()`

```csharp
public MemberReach<TResource> ReachSeen()
```

The resources that the caller sees, as a set for a statement of your own. The caller sees each resource where the caller is a member now, also without a role. The caller also sees each resource that the caller owns. When the rules let a resource be reached from above, the caller also sees each resource at or below a place where the caller holds [`MembershipRules.EveryMemberPermission`](rules.md#everymemberpermission). System work sees every resource. [`HoldAsync`](#holdasynctresource-string-cancellationtoken) and [`PermissionsOnAsync`](#permissionsonasyncireadonlycollectiontresource-ireadonlycollectionstring-cancellationtoken) answer for the same resources.

#### `HoldAsync(TResource, string, CancellationToken)`

```csharp
public Task<MemberHold<TResource>?> HoldAsync(
    TResource resource,
    string permission,
    CancellationToken cancellationToken)
```

What the caller holds on `resource`, in one statement: `null` when the caller does not see it, which is also the answer for a resource that no longer exists; otherwise the resource, the version it is at, and how the caller holds `permission` on it and until when, if it does. It refuses nobody: a module builds its own answers on it.

**Parameters**

- `resource`: The resource.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentNullException`: `resource` is null.

#### `HoldsOnAnyAsync(string, CancellationToken)`

```csharp
public Task<bool> HoldsOnAnyAsync(string permission, CancellationToken cancellationToken)
```

Whether the caller holds `permission` on one resource of the kind or more, now, in one statement. System work holds every permission, so the answer for system work is `true`, also when no resource exists. The method refuses nobody. A request that requires the permission uses `[OnAnyResource]`.

**Parameters**

- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: `permission` is blank.

#### `RequireOnAnyAsync(string, CancellationToken)`

```csharp
public Task<Result> RequireOnAnyAsync(string permission, CancellationToken cancellationToken)
```

Requires the caller to hold `permission` on one resource of the kind or more, now. Another caller gets `Membership.NotPermitted`, which names the permission. When the rules use [`MemberSource.Resolved`](rules.md#resolveddatabasefunction), the method first calls `ICurrentMember.Require` of the application. That method throws the refusal of the application.

**Parameters**

- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: `permission` is blank.
- `ErrorException`: The application refuses the caller.

#### `RequireAsync(TResource, string, CancellationToken)`

```csharp
public Task<Result<MemberHold<TResource>>> RequireAsync(
    TResource resource,
    string permission,
    CancellationToken cancellationToken)
```

Requires the caller to hold `permission` on `resource`: what a command about one resource passes before it changes it. One statement.

**Parameters**

- `resource`: The resource.
- `permission`: The permission needed on it.
- `cancellationToken`: Cancels the query.

**Returns**: The resource, with the version it was checked at and how the permission is held. A failure holds [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) when the caller may not see the resource, or [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted), with the `Permission`, when it sees the resource but does not hold the permission on it.

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `ViaAsync(TResource, string, CancellationToken)`

```csharp
public Task<Result<MemberVia?>> ViaAsync(
    TResource resource,
    string permission,
    CancellationToken cancellationToken)
```

How the caller holds `permission` on a resource it may see, or `null` when it does not hold it: for a query that answers with what its caller may do, where not holding the permission is an answer and not a refusal. One statement.

**Parameters**

- `resource`: The resource.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Returns**: The hold, or a failure with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) when the caller may not see the resource.

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `PermissionsOnAsync(IReadOnlyCollection<TResource>, IReadOnlyCollection<string>, CancellationToken)`

```csharp
public Task<IReadOnlyDictionary<TResource, IReadOnlySet<string>>> PermissionsOnAsync(
    IReadOnlyCollection<TResource> resources,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

The permissions of `permissions` the caller holds on each of `resources` it sees, in one statement whatever their number, keyed by the resources that were given. A resource the caller does not see, or holds none of the permissions on, is not in the answer. What is answered is for showing: whether a command may run is asked again when it runs.

**Parameters**

- `resources`: The resources asked about, at most [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different ones.
- `permissions`: Permissions.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: More than [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different resources are asked about.

### `MembershipAccessManagerExtensions`

```csharp
public static class MembershipAccessManagerExtensions
```

The questions of [`MembershipAccessManager<TResource>`](#membershipaccessmanagertresource) by the resource's id, for a caller that has only the id, as a request does. Each answers what the question by the resource answers, and names the resource by the id it was given:

```csharp
var hold = await boardAccess.HoldAsync(command.Board, BoardPermissions.Edit, cancellationToken);   // a MemberHold<BoardId>
```

The resource's id is inferred from the argument, and has to be the id the resource is known by.

| Member | Summary |
|---|---|
| [`HoldAsync(MembershipAccessManager<TResource>, TResourceId, string, CancellationToken)`](#holdasyncmembershipaccessmanagertresource-tresourceid-string-cancellationtoken) | What the caller holds on the resource `resource` names, in one statement: `null` when the caller does not see it, which is also the answer for a resource that does not exist; otherwise its id, the version it is at, and how the caller holds `permission` on it and until when, if it does. |
| [`RequireAsync(MembershipAccessManager<TResource>, TResourceId, string, CancellationToken)`](#requireasyncmembershipaccessmanagertresource-tresourceid-string-cancellationtoken) | Requires the caller to hold `permission` on the resource `resource` names: what a command or a query about one resource passes before its handler. |
| [`HoldEachAsync(MembershipAccessManager<TResource>, IReadOnlyCollection<TResourceId>, string, CancellationToken)`](#holdeachasyncmembershipaccessmanagertresource-ireadonlycollectiontresourceid-string-cancellationtoken) | What the caller holds on each of the resources `resources` names, in one statement, keyed by id. |
| [`RequireEachAsync(MembershipAccessManager<TResource>, IEnumerable<TResourceId>, string, CancellationToken)`](#requireeachasyncmembershipaccessmanagertresource-ienumerabletresourceid-string-cancellationtoken) | Requires the caller to hold `permission` on each of the resources in `resources`. |
| [`ViaAsync(MembershipAccessManager<TResource>, TResourceId, string, CancellationToken)`](#viaasyncmembershipaccessmanagertresource-tresourceid-string-cancellationtoken) | How the caller holds `permission` on the resource `resource` names, or `null` when it does not hold it. |
| [`PermissionsOnAsync(MembershipAccessManager<TResource>, IReadOnlyCollection<TResourceId>, IReadOnlyCollection<string>, CancellationToken)`](#permissionsonasyncmembershipaccessmanagertresource-ireadonlycollectiontresourceid-ireadonlycollectionstring-cancellationtoken) | The permissions of `permissions` the caller holds on each of the resources `resources` names that it sees, in one statement whatever their number, keyed by id. |

#### `HoldAsync(MembershipAccessManager<TResource>, TResourceId, string, CancellationToken)`

```csharp
public static Task<MemberHold<TResourceId>?> HoldAsync<TResource, TResourceId>(
    this MembershipAccessManager<TResource> access,
    TResourceId resource,
    string permission,
    CancellationToken cancellationToken)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

What the caller holds on the resource `resource` names, in one statement: `null` when the caller does not see it, which is also the answer for a resource that does not exist; otherwise its id, the version it is at, and how the caller holds `permission` on it and until when, if it does. It refuses nobody.

**Parameters**

- `access`: The access manager of the resource's kind.
- `resource`: The resource's id.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentNullException`: `access` is null.

#### `RequireAsync(MembershipAccessManager<TResource>, TResourceId, string, CancellationToken)`

```csharp
public static Task<Result<MemberHold<TResourceId>>> RequireAsync<TResource, TResourceId>(
    this MembershipAccessManager<TResource> access,
    TResourceId resource,
    string permission,
    CancellationToken cancellationToken)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

Requires the caller to hold `permission` on the resource `resource` names: what a command or a query about one resource passes before its handler. One statement.

**Parameters**

- `access`: The access manager of the resource's kind.
- `resource`: The resource's id.
- `permission`: The permission needed on it.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Returns**: The resource's id, with the version it was checked at and how the permission is held. A failure holds [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) when the caller may not see the resource, for a missing one too, or [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted), with the `Permission`, when it sees the resource but does not hold the permission.

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `HoldEachAsync(MembershipAccessManager<TResource>, IReadOnlyCollection<TResourceId>, string, CancellationToken)`

```csharp
public static Task<IReadOnlyDictionary<TResourceId, MemberHold<TResourceId>>> HoldEachAsync<TResource, TResourceId>(
    this MembershipAccessManager<TResource> access,
    IReadOnlyCollection<TResourceId> resources,
    string permission,
    CancellationToken cancellationToken)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

What the caller holds on each of the resources `resources` names, in one statement, keyed by id. A resource the caller sees has a hold, with [`MemberHold.Via`](#memberholdtresource) `null` where the caller does not hold `permission`. A resource the caller does not see, or that does not exist, is not in the answer. It refuses nobody.

**Parameters**

- `access`: The access manager of the resource's kind.
- `resources`: The resources' ids, at most [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different ones.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentException`: More than [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different resources are asked about.

#### `RequireEachAsync(MembershipAccessManager<TResource>, IEnumerable<TResourceId>, string, CancellationToken)`

```csharp
public static Task<Result<IReadOnlyList<MemberHold<TResourceId>>>> RequireEachAsync<TResource, TResourceId>(
    this MembershipAccessManager<TResource> access,
    IEnumerable<TResourceId> resources,
    string permission,
    CancellationToken cancellationToken)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

Requires the caller to hold `permission` on each of the resources in `resources`. A request about several resources runs this check before its handler. The check sends one statement for every [`MembershipAccessManager.MostResources`](#membershipaccessmanager) resources. A resource that occurs twice in the list is read once. Every `Membership.Resource.NotFound` comes before any `Membership.NotPermitted`, and neither refusal names the resource. For an empty set of resources, the check refuses only a caller whom `ICurrentMember.Require` of the application refuses.

**Parameters**

- `access`: The access manager of the resource's kind.
- `resources`: The resources' ids.
- `permission`: The permission needed on each.
- `cancellationToken`: Cancels the queries.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Returns**: A hold for each resource, in the order the resources are first named. A failure holds [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) when the caller may not see one of the resources, for a missing one too, or [`MembershipErrors.NotPermitted`](refusals.md#membershiperrorsnotpermitted), with the `Permission`, when it sees all of them but does not hold the permission on one.

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `ViaAsync(MembershipAccessManager<TResource>, TResourceId, string, CancellationToken)`

```csharp
public static Task<Result<MemberVia?>> ViaAsync<TResource, TResourceId>(
    this MembershipAccessManager<TResource> access,
    TResourceId resource,
    string permission,
    CancellationToken cancellationToken)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

How the caller holds `permission` on the resource `resource` names, or `null` when it does not hold it. One statement.

**Parameters**

- `access`: The access manager of the resource's kind.
- `resource`: The resource's id.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Returns**: The hold, or a failure with [`MembershipErrors.NotFound`](refusals.md#membershiperrorsnotfound) when the caller may not see the resource.

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `PermissionsOnAsync(MembershipAccessManager<TResource>, IReadOnlyCollection<TResourceId>, IReadOnlyCollection<string>, CancellationToken)`

```csharp
public static Task<IReadOnlyDictionary<TResourceId, IReadOnlySet<string>>> PermissionsOnAsync<TResource, TResourceId>(
    this MembershipAccessManager<TResource> access,
    IReadOnlyCollection<TResourceId> resources,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The permissions of `permissions` the caller holds on each of the resources `resources` names that it sees, in one statement whatever their number, keyed by id. A resource the caller does not see, or holds none of the permissions on, is not in the answer, so asking about an id tells nothing about it.

**Parameters**

- `access`: The access manager of the resource's kind.
- `resources`: The resources' ids, at most [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different ones.
- `permissions`: Permissions.
- `cancellationToken`: Cancels the query.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentException`: More than [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different resources are asked about. A use case that takes the ids from a request refuses its caller, under a code of its own, before it asks.

### `MemberHold<TResource>`

```csharp
public sealed record MemberHold<TResource>
    where TResource : notnull
```

What the access manager read of one resource the caller may see: how the caller holds the permission asked about and until when, and the version the resource was at. It names the resource as it was asked about: the resource itself where the question was given the resource (a `MemberHold<Board>`), its id where it was given an id (a `MemberHold<BoardId>`).

**Type parameters**

- `TResource`: The resource as it was asked about: the application's aggregate, or its id.

**Remarks**

[`MemberAccessCheck<TResource, TResourceId>`](#memberaccesschecktresource-tresourceid) keeps the one it read for a request, by the resource's id, in `Checked<T>`, for the expert hold: a context that asks for it holds every save of the resource to [`Version`](#memberholdtresource). A handler on the default path takes nothing from there. A rule of its own that reads [`Via`](#memberholdtresource) or [`Until`](#until) asks the access manager for a hold ([`MembershipAccessManager.HoldAsync`](#holdasynctresource-string-cancellationtoken)).

| Member | Summary |
|---|---|
| [`MemberHold(TResource, MemberVia?, long, DateTimeOffset?)`](#memberholdtresource-membervia-long-datetimeoffset) | The primary constructor. The summary of the type describes what the constructor makes. |
| `TResource Resource { get; init; }` | The resource that was read, as it was asked about: the resource, or its id. |
| `MemberVia? Via { get; init; }` | How the caller holds the permission on the resource, or `null` when the caller sees the resource without the permission. A hold of [`MemberAccess.On`](#memberaccesson) always has a value here. A hold of [`MemberAccess.Sees`](#memberaccesssees) has `null` when the caller does not hold the permission. |
| `long Version { get; init; }` | The resource's version when it was read. Under the expert hold a save of the resource at another version is a lost race, so what is changed is what was checked. |
| [`Until`](#until) | The first moment the caller no longer holds the permission on the resource, as its membership and its roles stand now, or `null` when the hold has no end: so for the application's own work, and for a permission the resource's owner holds by owning it, the permissions marked `Owner` ([`MembershipRules.OwnerPermissions`](rules.md#membershiprules)). |
| `Error? Refusal { get; init; }` | The refusal of the application ([`ICurrentMember.RefusalFor`](rules.md#refusalforcurrentusersnapshot-string)) when the caller would hold the permission without that refusal. An example is a licence that does not allow the permission. [`Via`](#memberholdtresource) is then `null`. [`Refusal`](#memberholdtresource) is `null` in every other case. |

#### `MemberHold(TResource, MemberVia?, long, DateTimeOffset?)`

```csharp
public MemberHold(TResource Resource, MemberVia? Via, long Version, DateTimeOffset? Until)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `Resource`: The resource that was read, as it was asked about: the resource, or its id.
- `Via`: How the caller holds the permission on the resource, or `null` when the caller sees the resource without the permission. A hold of [`MemberAccess.On`](#memberaccesson) always has a value here. A hold of [`MemberAccess.Sees`](#memberaccesssees) has `null` when the caller does not hold the permission.
- `Version`: The resource's version when it was read. Under the expert hold a save of the resource at another version is a lost race, so what is changed is what was checked.
- `Until`: The first moment the caller no longer holds the permission on the resource, as its membership and its roles stand now, or `null` when the hold has no end: so for the application's own work, and for a permission the resource's owner holds by owning it, the permissions marked `Owner` ([`MembershipRules.OwnerPermissions`](rules.md#membershiprules)). The owner holds no other permission by owning, and holds no role. A member holds a permission that being a member gives until its membership ends, and a permission a role gives until the last of its roles that give the permission now ends, or its membership if that ends sooner; a role that only starts later does not lengthen it. `null` as well when the permission is not held (`Via` is `null`).

  A permission held from above has no end the package knows: it is held where the application says, and the application knows until when. It is held on a resource for as long as the caller sees that resource. So it is `null` where the caller sees the resource from above as well, by holding the permission that sees there, whatever its membership and its roles say; and where the caller sees the resource as a member alone, it is the end of that membership, since the resource is not there for it after.

  The package refuses nothing by it. It is there for a rule of the application's own, such as that nobody gives a role for longer than they hold the permission they give it with.

**Remarks**

[`MemberAccessCheck<TResource, TResourceId>`](#memberaccesschecktresource-tresourceid) keeps the one it read for a request, by the resource's id, in `Checked<T>`, for the expert hold: a context that asks for it holds every save of the resource to [`Version`](#memberholdtresource). A handler on the default path takes nothing from there. A rule of its own that reads [`Via`](#memberholdtresource) or [`Until`](#until) asks the access manager for a hold ([`MembershipAccessManager.HoldAsync`](#holdasynctresource-string-cancellationtoken)).

#### `Until`

```csharp
public DateTimeOffset? Until { get; init; }
```

The first moment the caller no longer holds the permission on the resource, as its membership and its roles stand now, or `null` when the hold has no end: so for the application's own work, and for a permission the resource's owner holds by owning it, the permissions marked `Owner` ([`MembershipRules.OwnerPermissions`](rules.md#membershiprules)). The owner holds no other permission by owning, and holds no role. A member holds a permission that being a member gives until its membership ends, and a permission a role gives until the last of its roles that give the permission now ends, or its membership if that ends sooner; a role that only starts later does not lengthen it. `null` as well when the permission is not held (`Via` is `null`).

A permission held from above has no end the package knows: it is held where the application says, and the application knows until when. It is held on a resource for as long as the caller sees that resource. So it is `null` where the caller sees the resource from above as well, by holding the permission that sees there, whatever its membership and its roles say; and where the caller sees the resource as a member alone, it is the end of that membership, since the resource is not there for it after.

The package refuses nothing by it. It is there for a rule of the application's own, such as that nobody gives a role for longer than they hold the permission they give it with.

### `MemberVia`

```csharp
public enum MemberVia
```

How a caller holds a permission on a resource. An application that shows it has its own word for each, "staff" for its members say, and maps these at its edge.

| Member | Summary |
|---|---|
| `Members = 0` | Through the resource's members: the caller is a member now and holds a role there, now, that gives the permission; or the permission is one that being a member gives by itself; or the caller is the owner, who holds the permissions on the resource that its owner holds. |
| `Above = 1` | From above the resource: the caller holds the permission at one of the places the resource hangs at, or above it, and does not hold it as one of the resource's members, which comes first. Only a resource whose rules say it is reached from above ([`MembershipRules.ReachFromAbove`](rules.md#reachfromabove)) is reached this way. It does not say which place. |
| `System = 2` | The application's own work, which holds every permission. |

### `MemberReach<TResource>`

```csharp
public abstract class MemberReach<TResource>
    where TResource : class
```

Which resources of one kind the caller reaches for one permission, at one moment: the lower level under `db.Boards.WhereIHold(permission)`, for a statement that reads more than which resources are held, such as how each is held, or one made on another context than the one that asks.

It is made by the access manager of the resource ([`MembershipAccessManager.Reach`](#reachstring)), for the caller the request runs as, and the storage that service reads through is what puts it into a query (`Within` and `Reached` of the Entity Framework package). What a query is filtered by is therefore always what the rules decided, and never a set somebody put together elsewhere: a storage takes only the reaches its own manager made. What is public here is what a use case reads of it.

**Type parameters**

- `TResource`: The resource's aggregate.

| Member | Summary |
|---|---|
| [`MemberReach(string, DateTimeOffset, bool)`](#memberreachstring-datetimeoffset-bool) | For the access manager of a storage. |
| [`MemberReach(DateTimeOffset, bool)`](#memberreachdatetimeoffset-bool) | A storage package calls this constructor for the resources that the caller sees, when the rules have no [`MembershipRules.EveryMemberPermission`](rules.md#everymemberpermission). |
| `string? Permission { get; }` | The permission the reach is for. `null` only for the reach of what the caller sees under rules that name no permission for seeing. |
| `DateTimeOffset Now { get; }` | The moment a membership, and a role held in it, must apply at to count. One moment for the whole statement, and the one an answer made from it compares periods with. |
| `bool Everything { get; }` | Whether the caller is the application's own work, which reaches every resource: a statement then leaves the filter out. |
| [`Via(bool, bool)`](#viabool-bool) | How a resource read with this reach is reached, from what the statement found. |

#### `MemberReach(string, DateTimeOffset, bool)`

```csharp
protected MemberReach(string permission, DateTimeOffset now, bool everything)
```

For the access manager of a storage.

**Parameters**

- `permission`: The permission the reach is for.
- `now`: The moment a membership, and a role held in it, must apply at.
- `everything`: Whether the caller reaches every resource: the application's own work.

#### `MemberReach(DateTimeOffset, bool)`

```csharp
protected MemberReach(DateTimeOffset now, bool everything)
```

A storage package calls this constructor for the resources that the caller sees, when the rules have no [`MembershipRules.EveryMemberPermission`](rules.md#everymemberpermission). The members and the owner of a resource see the resource without that permission, so the reach has no permission.

**Parameters**

- `now`: The moment a membership must apply at.
- `everything`: Whether the caller reaches every resource: the application's own work.

#### `Via(bool, bool)`

```csharp
public MemberVia? Via(bool asMember, bool fromAbove = false)
```

How a resource read with this reach is reached, from what the statement found. The members come first: a member that also holds the permission from above reaches the resource as a member.

**Parameters**

- `asMember`: Whether the statement found the caller among the members, now, with what this reach asks of a membership.
- `fromAbove`: Whether the statement found the permission held where the resource sits, or above it.

**Returns**: How, or `null` when the resource is not within this reach.

### `IMembershipStorage<TResource, TResourceId>`

```csharp
public interface IMembershipStorage<TResource, TResourceId>
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

What a storage package answers about one kind of resource, for the current caller: the part of the access manager that reads where the resources are kept. An application never takes it: it takes the access manager of the resource, [`MembershipAccessManager<TResource>`](#membershipaccessmanagertresource), which a storage package registers over this ([`MembershipAccessManager.Over<TResource, TResourceId>`](#overimembershipstoragetresource-tresourceid)).

A member holds the permissions that its roles give, for as long as the membership and the role run. A role gives only the permissions in [`MembershipRules.RolePermissions`](rules.md#membershiprules). When the rules mark permissions with `EveryMember` ([`MembershipRules.EveryMemberPermissions`](rules.md#everymemberpermissions)), a member also holds the permission that lists the kind of the member's seat, without a role. The owner of a resource holds the permissions marked `Owner` ([`MembershipRules.OwnerPermissions`](rules.md#membershiprules)) by owning the resource, without a role. System work of the application holds every permission, and so does system work in a scope that the rules name ([`MembershipRules.IsOwnWork`](rules.md#isownworkcurrentusersnapshot)). When the rules set [`MembershipRules.ReachFromAbove`](rules.md#reachfromabove), a caller that is no member holds a permission on the resource when the caller holds the permission at the place of the resource or above that place. For any other caller, [`HoldAsync`](#holdasynctresourceid-string-cancellationtoken) returns `null`, as for a resource that does not exist.

The storage answers, because whether a membership and a role apply now is compared where the rows are, inside one statement. What is refused, and in which order, is not the storage's: the access manager decides that over [`HoldAsync`](#holdasynctresourceid-string-cancellationtoken), the same for every storage.

**Type parameters**

- `TResource`: The resource's aggregate.
- `TResourceId`: The resource's id.

| Member | Summary |
|---|---|
| `MembershipRules Rules { get; }` | The rules of the resource, with the codes it refuses under. |
| [`RequireCurrentUser()`](#requirecurrentuser-1) | Refuses a caller nothing can be answered for at all, with that caller's own refusal. |
| [`Reach(string)`](#reachstring-1) | The resources the caller reaches for `permission`, as a set the storage puts into a statement: what [`MembershipAccessManager.Reach`](#reachstring) answers. |
| [`ReachSeen()`](#reachseen-1) | The resources the caller sees, as a set the storage puts into a statement: what [`MembershipAccessManager.ReachSeen`](#reachseen) answers. |
| [`HoldAsync(TResourceId, string, CancellationToken)`](#holdasynctresourceid-string-cancellationtoken) | What the caller holds on one resource, in one statement: `null` when the caller does not see the resource, which is also the answer for a resource that does not exist; otherwise the resource, its version, and how the caller holds `permission` on it and until when, if it does. |
| [`HoldEachAsync(IReadOnlyCollection<TResourceId>, string, CancellationToken)`](#holdeachasyncireadonlycollectiontresourceid-string-cancellationtoken) | What the caller holds on each of `resources`, in one statement. |
| [`HoldsOnAnyAsync(string, CancellationToken)`](#holdsonanyasyncstring-cancellationtoken-1) | Whether the caller holds `permission` on one resource of the kind or more, now, in one statement. |
| [`RefusalOnAnyAsync(string, CancellationToken)`](#refusalonanyasyncstring-cancellationtoken) | The refusal of the application for `permission` ([`MemberHold.Refusal`](#memberholdtresource)) when the caller would hold the permission on a resource without that refusal. |
| [`PermissionsOnAsync(IReadOnlyCollection<TResourceId>, IReadOnlyCollection<string>, CancellationToken)`](#permissionsonasyncireadonlycollectiontresourceid-ireadonlycollectionstring-cancellationtoken) | The permissions of `permissions` the caller holds on each of `resources` it sees, in one statement whatever their number. |

#### `RequireCurrentUser()`

```csharp
void RequireCurrentUser()
```

Refuses a caller nothing can be answered for at all, with that caller's own refusal. Where the caller's member id is its own id or a claim there is no such caller: one that is nobody's member simply reaches nothing, so this returns for everybody. Where the application resolves who a caller is as a member ([`MemberSource.Resolved`](rules.md#resolveddatabasefunction)), a caller the application refuses outright is refused here, before anything is read ([`ICurrentMember.Require`](rules.md#requirecurrentusersnapshot)).

**Exceptions**

- `ErrorException`: The application refuses the caller.

#### `Reach(string)`

```csharp
MemberReach<TResource> Reach(string permission)
```

The resources the caller reaches for `permission`, as a set the storage puts into a statement: what [`MembershipAccessManager.Reach`](#reachstring) answers.

**Parameters**

- `permission`: A permission.

#### `ReachSeen()`

```csharp
MemberReach<TResource> ReachSeen()
```

The resources the caller sees, as a set the storage puts into a statement: what [`MembershipAccessManager.ReachSeen`](#reachseen) answers.

#### `HoldAsync(TResourceId, string, CancellationToken)`

```csharp
Task<MemberHold<TResourceId>?> HoldAsync(
    TResourceId resource,
    string permission,
    CancellationToken cancellationToken)
```

What the caller holds on one resource, in one statement: `null` when the caller does not see the resource, which is also the answer for a resource that does not exist; otherwise the resource, its version, and how the caller holds `permission` on it and until when, if it does. It refuses nobody.

**Parameters**

- `resource`: The resource.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

#### `HoldEachAsync(IReadOnlyCollection<TResourceId>, string, CancellationToken)`

```csharp
Task<IReadOnlyDictionary<TResourceId, MemberHold<TResourceId>>> HoldEachAsync(
    IReadOnlyCollection<TResourceId> resources,
    string permission,
    CancellationToken cancellationToken)
```

What the caller holds on each of `resources`, in one statement. The answer has a hold for each resource the caller sees, keyed by its id. The hold has the version, and how the caller holds `permission` there and until when. Its [`MemberHold.Via`](#memberholdtresource) is `null` where the caller does not hold the permission. A resource the caller does not see, or that does not exist, is not in the answer. It refuses nobody.

**Parameters**

- `resources`: The resources asked about, at most [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different ones.
- `permission`: A permission.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: More than [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different resources are asked about.

#### `HoldsOnAnyAsync(string, CancellationToken)`

```csharp
Task<bool> HoldsOnAnyAsync(string permission, CancellationToken cancellationToken)
```

Whether the caller holds `permission` on one resource of the kind or more, now, in one statement. The answer is `true` for system work, also when no resource exists. The method refuses nobody.

**Parameters**

- `permission`: A permission.
- `cancellationToken`: Cancels the query.

#### `RefusalOnAnyAsync(string, CancellationToken)`

```csharp
Task<Error?> RefusalOnAnyAsync(string permission, CancellationToken cancellationToken)
```

The refusal of the application for `permission` ([`MemberHold.Refusal`](#memberholdtresource)) when the caller would hold the permission on a resource without that refusal. The method returns `null` in every other case. The access manager calls the method after [`HoldsOnAnyAsync`](#holdsonanyasyncstring-cancellationtoken-1) returns `false`.

**Parameters**

- `permission`: The permission.
- `cancellationToken`: Cancels the query.

#### `PermissionsOnAsync(IReadOnlyCollection<TResourceId>, IReadOnlyCollection<string>, CancellationToken)`

```csharp
Task<IReadOnlyDictionary<TResourceId, IReadOnlySet<string>>> PermissionsOnAsync(
    IReadOnlyCollection<TResourceId> resources,
    IReadOnlyCollection<string> permissions,
    CancellationToken cancellationToken)
```

The permissions of `permissions` the caller holds on each of `resources` it sees, in one statement whatever their number. A resource the caller does not see, or holds none of the permissions on, is not in the answer.

**Parameters**

- `resources`: The resources asked about, at most [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different ones.
- `permissions`: Permissions.
- `cancellationToken`: Cancels the query.

**Exceptions**

- `ArgumentException`: More than [`MembershipAccessManager.MostResources`](#membershipaccessmanager) different resources are asked about.

### `IFellowMembers<TResourceId, TMemberId>`

```csharp
public interface IFellowMembers<TResourceId, TMemberId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
    where TMemberId : struct, IEntityId, IEquatable<TMemberId>
```

The members now of every resource of one kind that the caller is a member of now: the caller's fellow members, as the resource's `fellow_members()` function answers them in the database. A package that keeps seats reads them to let a seat outside the organization read the seats it works beside.

**Type parameters**

- `TResourceId`: The id of the kind of resource.
- `TMemberId`: What a member is known by.

| Member | Summary |
|---|---|
| [`OfCallerAsync(CancellationToken)`](#ofcallerasynccancellationtoken) | The caller's fellow members, each once, the caller among them where it is a member of one. |

#### `OfCallerAsync(CancellationToken)`

```csharp
Task<IReadOnlyList<TMemberId>> OfCallerAsync(CancellationToken cancellationToken)
```

The caller's fellow members, each once, the caller among them where it is a member of one.

**Parameters**

- `cancellationToken`: Cancels the query.

### `IHeldOnAny<TResourceId>`

```csharp
public interface IHeldOnAny<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

Requires a permission of the current caller on one resource of the kind or more. `AddMembership` of the Entity Framework package registers the service for each resource. The service names the id of the resource and no aggregate, so a module that does not own the resource can use it. [`MemberOnAnyCheck<TResourceId>`](#memberonanychecktresourceid) takes the service.

**Type parameters**

- `TResourceId`: The id of the kind of resource.

| Member | Summary |
|---|---|
| [`RequireAsync(string, CancellationToken)`](#requireasyncstring-cancellationtoken-1) | Succeeds for a caller who holds `permission` on one resource or more, now, and for system work. |

#### `RequireAsync(string, CancellationToken)`

```csharp
Task<Result> RequireAsync(string permission, CancellationToken cancellationToken)
```

Succeeds for a caller who holds `permission` on one resource or more, now, and for system work. Another caller gets `Membership.NotPermitted`, which names the permission.

**Parameters**

- `permission`: A permission.
- `cancellationToken`: Cancels the query.

## Requirements

Namespace `DTS.Membership.Access`.

### `MemberAccess`

```csharp
public static class MemberAccess
```

What a request about a resource with members requires of its caller, said where the request is declared:

```csharp
public sealed record ShareDocument(DocumentId Document, UserId With, NamedRole Role, long? ExpectedVersion = null) : IDocumentsRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => MemberAccess.On(DocumentPermissions.Share, Document, ExpectedVersion);
}
```

The cases are [`MemberAccess<TResourceId>`](#memberaccesstresourceid)'s, closed over the id of the resource the request is about, which is what tells the requirements of one kind of resource from those of another: [`MemberAccessCheck<TResource, TResourceId>`](#memberaccesschecktresource-tresourceid) decides the cases of its own resource and no other.

Where the requirement reads no value of the request but the permission, the resource and the version it carries, the request says it with attributes instead, and the toolkit's generator writes the same call:

```csharp
public sealed record ShareDocument(
    [OnResource(DocumentPermissions.Share)] DocumentId Document, UserId With, NamedRole Role, [ExpectedVersion] long? ExpectedVersion = null) : IDocumentsRequest;

[SeenWith<DocumentId>(DocumentPermissions.View)]
public sealed record ListDocuments : IDocumentsRequest;
```

([`OnResourceAttribute`](#onresourceattribute), [`ExpectedVersionAttribute`](#expectedversionattribute), [`SeenWithAttribute<TResourceId>`](#seenwithattributetresourceid), [`OnAnyResourceAttribute<TResourceId>`](#onanyresourceattributetresourceid)). These methods stay for a requirement computed from the request's values.

Which permission a request requires is the application's to say, for the commands that change the members as for any other: the package has no permission of its own for adding a member, giving a role or handing a resource on. A command an application wants only some callers to run requires a permission those callers hold.

| Member | Summary |
|---|---|
| [`On(string, TResourceId, long?)`](#onstring-tresourceid-long) | The caller holds `permission` on `resource`, through its members or however else the resource's rules let a permission be held. |
| [`OnEach(string, IEnumerable<TResourceId>)`](#oneachstring-ienumerabletresourceid) | The caller holds `permission` on each of `resources`. |
| [`OnAny(string)`](#onanystring) | The caller holds `permission` on one resource of the kind or more. |
| [`SeenWith(string)`](#seenwithstring) | The caller is shown only the resources it holds `permission` on. |
| [`Sees(string, TResourceId, long?)`](#seesstring-tresourceid-long) | The caller sees `resource`, whether or not it holds `permission` there: what a request about the caller's own on the resource requires of it, beside the caller's own, where the permission is the other way through. |

#### `On(string, TResourceId, long?)`

```csharp
public static On On<TResourceId>(
    string permission,
    TResourceId resource,
    long? expectedVersion = null)
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The caller holds `permission` on `resource`, through its members or however else the resource's rules let a permission be held.

**Parameters**

- `permission`: The permission the request needs on the resource.
- `resource`: The resource, from the request.
- `expectedVersion`: The version of the resource the caller last read, for a command that says so.

**Type parameters**

- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentException`: `permission` is blank.

#### `OnEach(string, IEnumerable<TResourceId>)`

```csharp
public static OnEach OnEach<TResourceId>(string permission, IEnumerable<TResourceId> resources)
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The caller holds `permission` on each of `resources`. The check reads them in one statement for every 200 resources, and refuses the request when one resource is refused. `[OnResource]` on a member that is a collection of ids says it:

```csharp
public sealed record ArchiveBoards([OnResource(BoardPermissions.Edit)] IReadOnlyCollection<BoardId> Boards) : IBoardsRequest;
```

is `MemberAccess.OnEach(BoardPermissions.Edit, request.Boards)`.

**Parameters**

- `permission`: The permission the request needs on each resource.
- `resources`: The resources, from the request. A resource named twice is asked about once.

**Type parameters**

- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentException`: `permission` is blank.
- `ArgumentNullException`: `resources` is null.

#### `OnAny(string)`

```csharp
public static OnAny OnAny<TResourceId>(string permission)
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The caller holds `permission` on one resource of the kind or more. For a request with `[OnAnyResource]`, the generator writes this requirement. For example, the generator writes `MemberAccess.OnAny<DocumentId>(DocumentPermissions.Edit)` for this query:

```csharp
[OnAnyResource<DocumentId>(DocumentPermissions.Edit)]
public sealed record ListTemplatesQuery : IQuery<IReadOnlyList<Template>>, IDocumentsRequest;
```

**Parameters**

- `permission`: The permission the request needs on a resource.

**Type parameters**

- `TResourceId`: The id of the kind of resource.

**Exceptions**

- `ArgumentException`: `permission` is blank.

#### `SeenWith(string)`

```csharp
public static SeenWith SeenWith<TResourceId>(string permission)
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The caller is shown only the resources it holds `permission` on. For queries only.

**Parameters**

- `permission`: The permission that decides what the query shows.

**Type parameters**

- `TResourceId`: The id of the kind of resource the query is about.

**Exceptions**

- `ArgumentException`: `permission` is blank.

#### `Sees(string, TResourceId, long?)`

```csharp
public static Sees Sees<TResourceId>(
    string permission,
    TResourceId resource,
    long? expectedVersion = null)
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The caller sees `resource`, whether or not it holds `permission` there: what a request about the caller's own on the resource requires of it, beside the caller's own, where the permission is the other way through. `[OrOwn]` beside `[OnResource]` says it:

```csharp
public sealed record LeaveDocument(                                                // take yourself off, or anybody with the permission
    [OnResource(DocumentPermissions.Share)] DocumentId Document, [OrOwn] UserId Member) : IDocumentsRequest;
```

is `AccessRequirement.Any(AccessRequirement.All(AccessRequirement.Own(request.Member), MemberAccess.Sees(DocumentPermissions.Share, request.Document)), MemberAccess.On(DocumentPermissions.Share, request.Document))`.

**Parameters**

- `permission`: The permission on the resource. `MemberHold.Via` is `null` when the caller does not hold this permission.
- `resource`: The resource, from the request.
- `expectedVersion`: The version of the resource the caller last read, for a command that says so.

**Type parameters**

- `TResourceId`: The resource's id.

**Exceptions**

- `ArgumentException`: `permission` is blank.

### `MemberAccess<TResourceId>`

```csharp
public abstract record MemberAccess<TResourceId> : AccessRequirement
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

The requirements about one kind of resource with members. A closed set: the constructor is private, so the cases below are all there are, and each is a record, so two requirements that say the same are equal and a test can hold every request to the one it is meant to declare.

What a requirement cannot say stays in the handler, in plain sight: whether the one to be made a member is active, which roles go to a member, a second permission a command's own rule asks for, a rule of the application's own about what its caller may give. A rule that needs how or until when the caller holds the permission asks for it ([`MembershipAccessManager.HoldAsync`](#holdasynctresource-string-cancellationtoken)).

**Type parameters**

- `TResourceId`: The resource's id.

| Member | Summary |
|---|---|
| `string Permission { get; }` | The permission the requirement is about. |

### `MemberAccess.On`

```csharp
public sealed record On : MemberAccess<TResourceId>
```

The caller holds the permission on [`Resource`](#memberaccesson). A resource the caller may not see gives `Membership.Resource.NotFound`, the same as a resource that does not exist. A resource the caller sees without the permission gives `Membership.NotPermitted`, which names the permission. Both refusals carry the name of the resource in the argument `Resource`.

| Member | Summary |
|---|---|
| `TResourceId Resource { get; }` | The resource, from the request. |
| `long? ExpectedVersion { get; }` | The version of the resource the caller last read, for a command that says so, or `null`. It is compared only once the caller is known to see the resource and to hold the permission, and any other version is a lost race (`ConcurrencyConflictException`). In that order, so a caller without access learns nothing from a version: whatever it sends, it is answered as if it had sent none. |

### `MemberAccess.SeenWith`

```csharp
public sealed record SeenWith : MemberAccess<TResourceId>
```

The query shows only the resources on which the caller holds the permission. The statement of the query leaves out the other resources (`db.Boards.WhereIHold(permission)`). A signed-in caller who holds the permission on no resource gets an empty answer. A caller who did not sign in gets `Membership.NotPermitted`, which names the permission. The check sends no statement for this caller. Use this requirement for queries only. A command with this requirement would change a resource without a check of the permission.

### `MemberAccess.Sees`

```csharp
public sealed record Sees : MemberAccess<TResourceId>
```

The caller sees [`Resource`](#memberaccesssees), with or without [`MemberAccess.Permission`](#memberaccesstresourceid) on the resource. A request about the caller's own place on a resource uses this requirement together with `AccessRequirement.Own`. A caller who holds the permission on the resource passes the check without `Own`. For example, a member who leaves a document sees the document, and needs no permission to remove members. A resource the caller may not see gives `Membership.Resource.NotFound`, the same as a resource that does not exist. A caller who sees the resource gets no refusal for a missing permission.

**Remarks**

The check reads the same data as for [`MemberAccess.On`](#memberaccesson), in one statement, and compares the version the request names. The check keeps a [`MemberHold<TResource>`](#memberholdtresource) for the current request. Under the expert hold, a save of the resource at another version than the check read is refused. The check also reads whether the caller holds the permission. [`MemberHold.Via`](#memberholdtresource) is `null` when the caller does not hold the permission. `[OnResource(permission)]` on the resource and `[OrOwn]` on the member become `Any(All(Own(member), Sees(permission, resource)), On(permission, resource))`.

| Member | Summary |
|---|---|
| `TResourceId Resource { get; }` | The resource, from the request. |
| `long? ExpectedVersion { get; }` | The version of the resource the caller last read, for a command that says so, or `null`. It is compared once the caller is known to see the resource, and any other version is a lost race (`ConcurrencyConflictException`), as for [`MemberAccess.On.ExpectedVersion`](#memberaccesson). |

### `OnResourceAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, Inherited = false)]
public sealed class OnResourceAttribute : Attribute
```

Marks the resource on which the caller of a request holds a permission. The caller holds it through the resource's members, or in another way that the resource's rules allow. The generator turns the marker into a call of [`MemberAccess.On<TResourceId>`](#onstring-tresourceid-long) on the marked member.

```csharp
public sealed record ShareDocument(
    [OnResource(DocumentPermissions.Share)] DocumentId Document, UserId With, [ExpectedVersion] long? ExpectedVersion = null) : IDocumentsRequest;
```

is `MemberAccess.On(DocumentPermissions.Share, request.Document, request.ExpectedVersion)`.

**Remarks**

It goes on a positional parameter of a record, or on a property. The generator also reads `[property: OnResource(permission)]`. The member is the id of a resource with members: an aggregate root that a class declared with `[Member<TId, TMemberId, TRoleId, TResource>]` names as its resource. On another id it is DDD00081, in a project that sees such a class. The permission is declared on that resource with `[On<TResource>]`. A permission declared only on another resource is DDD00093. [`ExpectedVersionAttribute`](#expectedversionattribute) beside it marks the version the caller read, for a command that names one.

A request can have several of these markers, each on its own resource. All of them are required. Attaching an asset to a board needs a permission on each:

```csharp
public sealed record AttachAsset(
    [OnResource(BoardPermissions.Edit)] BoardId Board,
    [OnResource(AssetPermissions.Use)] AssetId Asset,
    [ExpectedVersion<Board>] long? Version = null) : ICommand<Board>, IBoardsRequest;
```

becomes `AccessRequirement.All(MemberAccess.On(BoardPermissions.Edit, request.Board, request.Version), MemberAccess.On(AssetPermissions.Use, request.Asset))`. Each `MemberAccess.On` call checks its own resource, keeps a hold on that resource, and refuses with that resource's refusal codes.

The member can be a collection of ids of one resource, any type that implements `IEnumerable<TId>`, such as an array, a list or a set. The caller then holds the permission on each resource:

```csharp
public sealed record ArchiveBoards([OnResource(BoardPermissions.Edit)] IReadOnlyCollection<BoardId> Boards) : ICommand, IBoardsRequest;
```

becomes `MemberAccess.OnEach(BoardPermissions.Edit, request.Boards)`. The check reads the resources in one statement for every 200 ids. One refused resource refuses the request, and the refusal names no resource. Every `Membership.Resource.NotFound` comes before any `Membership.NotPermitted`. For an empty collection, the check refuses only a caller whom `ICurrentMember.Require` of the application refuses. [`ExpectedVersionAttribute`](#expectedversionattribute) and `OrOwnAttribute` do not pair with a marker on a collection (DDD00109).

The resource is what the request acts on, so `OrOwnAttribute` can pair with the marker. The caller is let through when the request is about the caller's own on that resource, or when the caller holds the permission on the resource.

```csharp
public sealed record LeaveCrew(                                                          // take yourself off, or manage the crew
    [OnResource(ProjectPermissionNames.ManageCrew)] ProjectId Project, [OrOwn] SeatId Seat) : IProjectsRequest;
```

becomes `AccessRequirement.Any(AccessRequirement.All(AccessRequirement.Own(request.Seat), MemberAccess.Sees(ProjectPermissionNames.ManageCrew, request.Project)), MemberAccess.On(ProjectPermissionNames.ManageCrew, request.Project))`. The check of the project reads the project for both alternatives. A caller who names the caller's own seat only needs to see the project. The check compares the version that [`ExpectedVersionAttribute`](#expectedversionattribute) marks, and keeps the hold that the expert hold checks the save against. The handler still looks up the seat on that resource, and refuses a seat that is not there.

Where a permission on the resource manages the members ([`MembershipRules.ManagesMembersPermission`](rules.md#managesmemberspermission)), a database that checks every row lets a member row change only for a caller that holds that permission, so a caller who takes itself off without it is refused there. The handler then saves the caller's own place as the application's own work, begun for that caller once its request is the one in hand (`RequestInHand`): the check decided it.

| Member | Summary |
|---|---|
| [`OnResourceAttribute(string)`](#onresourceattributestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; }` | The permission the caller holds on the resource. |

#### `OnResourceAttribute(string)`

```csharp
public OnResourceAttribute(string permission)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `permission`: The permission the caller holds on the resource: a constant declared `[On<TResource>]`.

**Remarks**

It goes on a positional parameter of a record, or on a property. The generator also reads `[property: OnResource(permission)]`. The member is the id of a resource with members: an aggregate root that a class declared with `[Member<TId, TMemberId, TRoleId, TResource>]` names as its resource. On another id it is DDD00081, in a project that sees such a class. The permission is declared on that resource with `[On<TResource>]`. A permission declared only on another resource is DDD00093. [`ExpectedVersionAttribute`](#expectedversionattribute) beside it marks the version the caller read, for a command that names one.

A request can have several of these markers, each on its own resource. All of them are required. Attaching an asset to a board needs a permission on each:

```csharp
public sealed record AttachAsset(
    [OnResource(BoardPermissions.Edit)] BoardId Board,
    [OnResource(AssetPermissions.Use)] AssetId Asset,
    [ExpectedVersion<Board>] long? Version = null) : ICommand<Board>, IBoardsRequest;
```

becomes `AccessRequirement.All(MemberAccess.On(BoardPermissions.Edit, request.Board, request.Version), MemberAccess.On(AssetPermissions.Use, request.Asset))`. Each `MemberAccess.On` call checks its own resource, keeps a hold on that resource, and refuses with that resource's refusal codes.

The member can be a collection of ids of one resource, any type that implements `IEnumerable<TId>`, such as an array, a list or a set. The caller then holds the permission on each resource:

```csharp
public sealed record ArchiveBoards([OnResource(BoardPermissions.Edit)] IReadOnlyCollection<BoardId> Boards) : ICommand, IBoardsRequest;
```

becomes `MemberAccess.OnEach(BoardPermissions.Edit, request.Boards)`. The check reads the resources in one statement for every 200 ids. One refused resource refuses the request, and the refusal names no resource. Every `Membership.Resource.NotFound` comes before any `Membership.NotPermitted`. For an empty collection, the check refuses only a caller whom `ICurrentMember.Require` of the application refuses. [`ExpectedVersionAttribute`](#expectedversionattribute) and `OrOwnAttribute` do not pair with a marker on a collection (DDD00109).

The resource is what the request acts on, so `OrOwnAttribute` can pair with the marker. The caller is let through when the request is about the caller's own on that resource, or when the caller holds the permission on the resource.

```csharp
public sealed record LeaveCrew(                                                          // take yourself off, or manage the crew
    [OnResource(ProjectPermissionNames.ManageCrew)] ProjectId Project, [OrOwn] SeatId Seat) : IProjectsRequest;
```

becomes `AccessRequirement.Any(AccessRequirement.All(AccessRequirement.Own(request.Seat), MemberAccess.Sees(ProjectPermissionNames.ManageCrew, request.Project)), MemberAccess.On(ProjectPermissionNames.ManageCrew, request.Project))`. The check of the project reads the project for both alternatives. A caller who names the caller's own seat only needs to see the project. The check compares the version that [`ExpectedVersionAttribute`](#expectedversionattribute) marks, and keeps the hold that the expert hold checks the save against. The handler still looks up the seat on that resource, and refuses a seat that is not there.

Where a permission on the resource manages the members ([`MembershipRules.ManagesMembersPermission`](rules.md#managesmemberspermission)), a database that checks every row lets a member row change only for a caller that holds that permission, so a caller who takes itself off without it is refused there. The handler then saves the caller's own place as the application's own work, begun for that caller once its request is the one in hand (`RequestInHand`): the check decided it.

### `ExpectedVersionAttribute`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, Inherited = false)]
public sealed class ExpectedVersionAttribute : Attribute
```

Marks the version of the resource that the caller last read, beside the request's only [`OnResourceAttribute`](#onresourceattribute). The member is the third argument of [`MemberAccess.On<TResourceId>`](#onstring-tresourceid-long).

```csharp
public sealed record ShareDocument(
    [OnResource(DocumentPermissions.Share)] DocumentId Document, UserId With, [ExpectedVersion] long? ExpectedVersion = null) : IDocumentsRequest;
```

is `MemberAccess.On(DocumentPermissions.Share, request.Document, request.ExpectedVersion)`, so the check compares it only once the caller may act, and a caller that may not is refused rather than told the resource moved on.

**Remarks**

It goes with one [`OnResourceAttribute`](#onresourceattribute). On a request without a resource marker it is DDD00080. A request with markers on two or more kinds of resource uses [`ExpectedVersionAttribute<TResource>`](#expectedversionattributetresource), which names the resource. A request with two markers on one kind of resource implements `RequiredAccess`. Otherwise each of these is DDD00080. The member is a `long?`, or a `long`, because the call's parameter takes either. Another type is DDD00081.

### `ExpectedVersionAttribute<TResource>`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, Inherited = false)]
public sealed class ExpectedVersionAttribute<TResource> : Attribute
    where TResource : class
```

The form of [`ExpectedVersionAttribute`](#expectedversionattribute) for a request with markers on several resources. Its type argument names the resource whose version the caller last read.

```csharp
public sealed record AttachAsset(
    [OnResource(BoardPermissions.Edit)] BoardId Board,
    [OnResource(AssetPermissions.Use)] AssetId Asset,
    [ExpectedVersion<Board>] long? Version = null) : ICommand<Board>, IBoardsRequest;
```

becomes `AccessRequirement.All(MemberAccess.On(BoardPermissions.Edit, request.Board, request.Version), MemberAccess.On(AssetPermissions.Use, request.Asset))`. The board's check compares the version. The asset's check only reads the asset.

**Type parameters**

- `TResource`: The resource whose version the member holds.

**Remarks**

`TResource` is the resource class, the aggregate root that a member class names, such as `Board`. The version belongs to the [`OnResourceAttribute`](#onresourceattribute) on that resource's id. The generic form is required beside markers on two or more kinds of resource, and allowed beside one. These are DDD00080: a resource that no [`OnResourceAttribute`](#onresourceattribute) of the request is on, and two markers on that resource.

### `SeenWithAttribute<TResourceId>`

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class SeenWithAttribute<TResourceId> : Attribute
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

Says on a query that it shows the caller only the resources it holds `permission` on: what [`MemberAccess.SeenWith<TResourceId>`](#seenwithstring) says, written where the query is declared.

```csharp
[SeenWith<DocumentId>(DocumentPermissions.View)]
public sealed record ListDocuments : IQuery<IReadOnlyList<DocumentListing>>, IDocumentsRequest;
```

is `MemberAccess.SeenWith<DocumentId>(DocumentPermissions.View)`.

**Type parameters**

- `TResourceId`: The id of the kind of resource the query is about.

**Remarks**

For queries only. It refuses nobody for want of the permission: it lets a signed-in caller through, one that holds nothing too, and says what the query's own statement filters by, which is the check. On a message of the Mediator library that is no query, a command or a plain request, it would let the handler run unchecked, so there it is DDD00082.

| Member | Summary |
|---|---|
| [`SeenWithAttribute(string)`](#seenwithattributestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; }` | The permission that decides what the query shows. |

#### `SeenWithAttribute(string)`

```csharp
public SeenWithAttribute(string permission)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `permission`: The permission that decides what the query shows: a constant, one of the resource's rules.

**Remarks**

For queries only. It refuses nobody for want of the permission: it lets a signed-in caller through, one that holds nothing too, and says what the query's own statement filters by, which is the check. On a message of the Mediator library that is no query, a command or a plain request, it would let the handler run unchecked, so there it is DDD00082.

### `MemberAccessCheck<TResource, TResourceId>`

```csharp
public sealed class MemberAccessCheck<TResource, TResourceId> : IAccessCheck
    where TResource : class, IEntity<TResourceId>
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

Decides the requirements about one kind of resource with members ([`MemberAccess<TResourceId>`](#memberaccesstresourceid)) before a handler runs. A module registers it for its request interface, once for each kind of resource its requests are about:

```csharp
services.AddAccessCheck<IDocumentsRequest, MemberAccessCheck<Document, DocumentId>>();
```

The access check runs its checks in the same order for every request and returns the first refusal. Rules with [`MemberSource.Resolved`](rules.md#resolveddatabasefunction) refuse a caller whom `ICurrentMember.Require` of the application refuses. The application chooses the refusal code. A resource the caller may not see gives `Membership.Resource.NotFound`. A missing permission gives `Membership.NotPermitted`. A command that names the version its caller read gets a `ConcurrencyConflictException` when the resource is at another version. The handler runs after these checks.

A query that shows what a permission is held on ([`MemberAccess.SeenWith`](#memberaccessseenwith)) refuses no signed-in caller for a missing permission. The statement of the query leaves out the resources on which the caller does not hold the permission. The refusal of `ICurrentMember.Require` comes first here too. A caller who did not sign in and passes that check gets `Membership.NotPermitted`, which names the permission. A caller who did not sign in is no member of any resource and holds no permission from above. The query does not run for a caller who did not sign in, because row level security (RLS) can refuse the statement with an error.

The handler needs nothing of it. It loads the resource its request names, which is the one that was checked, with the version the caller named, `context.ExpectVersion(document, command.ExpectedVersion)`, so a resource changed since the caller read it is a lost race at the load as well as here; the save compares the version it loaded, the aggregate keeps its own rules, and a database that checks every row checks the write again. A rule that needs how or until when the caller holds the permission asks the access manager for it ([`MembershipAccessManager.HoldAsync`](#holdasynctresource-string-cancellationtoken)).

What it read it keeps all the same, as a [`MemberHold<TResource>`](#memberholdtresource) in `Checked<T>`, with the request in hand: that costs nothing, and it is what the expert hold holds a save to, where a context asks for it (`UseMemberHolds` of the Entity Framework package). Then a save that changes the resource is refused when it is at another version than the check read, and one that changes a resource no check of the request in hand read is refused outright. A request whose requirement names several resources, two documents of `AccessRequirement.All` say, has a hold kept for each, and each save is held to its own.

A request about several resources of one kind uses [`MemberAccess.OnEach`](#memberaccessoneach), which `[OnResource]` on a collection of ids writes. The check sends one statement for every 200 resources. One refused resource refuses the request. Every `Membership.Resource.NotFound` comes before any `Membership.NotPermitted`. The check keeps a hold for each resource.

A request about the caller's own place on a resource uses [`MemberAccess.Sees`](#memberaccesssees), which `[OrOwn]` beside `[OnResource]` writes. The check runs the same steps without the permission. A resource the caller may not see gives `Membership.Resource.NotFound`. The check compares the version and keeps the hold.

A request about no single resource uses [`MemberAccess.OnAny`](#memberaccessonany). The generator writes this requirement for a request with `[OnAnyResource]`. The check sends one statement. A caller who holds the permission on no resource gets `Membership.NotPermitted`. The check keeps no hold.

It decides the cases of its own resource only. A module with two kinds of resource registers two, and a requirement about a kind nobody registered a check for stops the request rather than letting it through.

**Type parameters**

- `TResource`: The resource's aggregate, which a lost race names.
- `TResourceId`: The resource's id.

| Member | Summary |
|---|---|
| [`MemberAccessCheck(MembershipAccessManager<TResource>, Checked<MemberHold<TResourceId>>, ICurrentUser)`](#memberaccesscheckmembershipaccessmanagertresource-checkedmemberholdtresourceid-icurrentuser) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`Decides(AccessRequirement)`](#decidesaccessrequirement) | Whether this check decides `requirement`. |
| [`RequireAsync(AccessRequirement, IRequireAccess, CancellationToken)`](#requireasyncaccessrequirement-irequireaccess-cancellationtoken) | Checks the caller against `requirement`. |

#### `MemberAccessCheck(MembershipAccessManager<TResource>, Checked<MemberHold<TResourceId>>, ICurrentUser)`

```csharp
public MemberAccessCheck(
    MembershipAccessManager<TResource> access,
    Checked<MemberHold<TResourceId>> kept,
    ICurrentUser user)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `access`: The access manager of this kind of resource.
- `kept`: Where what was read of a request's resource is kept, for the expert hold.
- `user`: Who is calling: what tells a caller who did not sign in.

#### `Decides(AccessRequirement)`

```csharp
public bool Decides(AccessRequirement requirement)
```

Whether this check decides `requirement`. The method reads no data and refuses nobody. The access check calls the method for every requirement of the requests that the check is registered for. A test calls the method to find a requirement of a module that no check decides.

**Parameters**

- `requirement`: A requirement of a request.

#### `RequireAsync(AccessRequirement, IRequireAccess, CancellationToken)`

```csharp
public ValueTask RequireAsync(
    AccessRequirement requirement,
    IRequireAccess request,
    CancellationToken cancellationToken)
```

Checks the caller against `requirement`. The method returns when the caller meets the requirement, and throws when the caller does not. The access check calls the method only for a requirement for which `IAccessCheck.Decides` returned `true`.

**Parameters**

- `requirement`: The requirement of the request.
- `request`: The request that the handler gets. A check that keeps data for the handler keeps the data under this request.
- `cancellationToken`: Cancels the queries of the check.

**Exceptions**

- `ErrorException`: The caller is not who the request requires.
- `ConcurrencyConflictException`: The resource is not at the version the request expects.
- `InvalidOperationException`: The requirement is not one of this check's cases.

### `MemberOnAnyCheck<TResourceId>`

```csharp
public sealed class MemberOnAnyCheck<TResourceId> : IAccessCheck
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

Decides [`MemberAccess.OnAny`](#memberaccessonany) for a module that does not own the resource. The module registers the check for its request interface and names the id of the resource, from the contracts of the other module:

```csharp
services.AddAccessCheck<IClientsRequest, MemberOnAnyCheck<ProjectId>>();
```

**Type parameters**

- `TResourceId`: The id of the kind of resource.

**Remarks**

The module that owns the resource needs no second check, because [`MemberAccessCheck<TResource, TResourceId>`](#memberaccesschecktresource-tresourceid) decides this requirement too. The check takes [`IHeldOnAny<TResourceId>`](#iheldonanytresourceid), which `AddMembership` registers with the resource. The check needs the module that owns the resource in the same host. Without that module, the container has no [`IHeldOnAny<TResourceId>`](#iheldonanytresourceid) and throws an `InvalidOperationException`.

| Member | Summary |
|---|---|
| [`MemberOnAnyCheck(IHeldOnAny<TResourceId>)`](#memberonanycheckiheldonanytresourceid) | The primary constructor. The summary of the type describes what the constructor makes. |
| [`Decides(AccessRequirement)`](#decidesaccessrequirement-1) | Whether this check decides `requirement`. |
| [`RequireAsync(AccessRequirement, IRequireAccess, CancellationToken)`](#requireasyncaccessrequirement-irequireaccess-cancellationtoken-1) | Checks the caller against `requirement`. |

#### `MemberOnAnyCheck(IHeldOnAny<TResourceId>)`

```csharp
public MemberOnAnyCheck(IHeldOnAny<TResourceId> held)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `held`: Requires the permission of the caller.

**Remarks**

The module that owns the resource needs no second check, because [`MemberAccessCheck<TResource, TResourceId>`](#memberaccesschecktresource-tresourceid) decides this requirement too. The check takes [`IHeldOnAny<TResourceId>`](#iheldonanytresourceid), which `AddMembership` registers with the resource. The check needs the module that owns the resource in the same host. Without that module, the container has no [`IHeldOnAny<TResourceId>`](#iheldonanytresourceid) and throws an `InvalidOperationException`.

#### `Decides(AccessRequirement)`

```csharp
public bool Decides(AccessRequirement requirement)
```

Whether this check decides `requirement`. The method reads no data and refuses nobody. The access check calls the method for every requirement of the requests that the check is registered for. A test calls the method to find a requirement of a module that no check decides.

**Parameters**

- `requirement`: A requirement of a request.

#### `RequireAsync(AccessRequirement, IRequireAccess, CancellationToken)`

```csharp
public ValueTask RequireAsync(
    AccessRequirement requirement,
    IRequireAccess request,
    CancellationToken cancellationToken)
```

Checks the caller against `requirement`. The method returns when the caller meets the requirement, and throws when the caller does not. The access check calls the method only for a requirement for which `IAccessCheck.Decides` returned `true`.

**Parameters**

- `requirement`: The requirement of the request.
- `request`: The request that the handler gets. A check that keeps data for the handler keeps the data under this request.
- `cancellationToken`: Cancels the queries of the check.

**Exceptions**

- `ErrorException`: The caller does not meet the requirement.

### `OnAnyResourceAttribute<TResourceId>`

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class OnAnyResourceAttribute<TResourceId> : Attribute
    where TResourceId : struct, IEntityId, IEquatable<TResourceId>
```

A request with this attribute requires a caller who holds the permission on one resource of the kind or more. A request uses the attribute for something that belongs to no single resource and that a role on any resource gives access to. For example:

```csharp
[OnAnyResource<DocumentId>(DocumentPermissions.Edit)]
public sealed record ListTemplatesQuery : IQuery<IReadOnlyList<Template>>, IDocumentsRequest;
```

The generator writes a call of [`MemberAccess.OnAny<TResourceId>`](#onanystring): `MemberAccess.OnAny<DocumentId>(DocumentPermissions.Edit)`.

**Type parameters**

- `TResourceId`: The id of the kind of resource.

**Remarks**

A caller without the permission on any resource gets `Membership.NotPermitted` before the handler runs. This attribute compares no resource of the request. A request that names a resource uses `[OnResource(permission)]` on that member.

In the module that owns the resource, the access check of the resource decides the requirement. Another module registers [`MemberOnAnyCheck<TResourceId>`](#memberonanychecktresourceid) for its request interface, for example `services.AddAccessCheck<IClientsRequest, MemberOnAnyCheck<ProjectId>>()`.

A permission from above counts only when the [`MembershipRules`](rules.md#membershiprules) of the resource set `reachFromAbove` to `true`. A request with two attributes requires both. For a request that needs only one of two requirements, implement `IRequireAccess.RequiredAccess` with `AccessRequirement.Any(other, MemberAccess.OnAny<ProjectId>(permission))`.

| Member | Summary |
|---|---|
| [`OnAnyResourceAttribute(string)`](#onanyresourceattributestring) | The primary constructor. The summary of the type describes what the constructor makes. |
| `string Permission { get; }` | The permission that the caller holds on one resource or more. |

#### `OnAnyResourceAttribute(string)`

```csharp
public OnAnyResourceAttribute(string permission)
```

The primary constructor. The summary of the type describes what the constructor makes.

**Parameters**

- `permission`: The permission that the caller holds on a resource. The argument is a constant, one of the permissions in the rules of the resource.

**Remarks**

A caller without the permission on any resource gets `Membership.NotPermitted` before the handler runs. This attribute compares no resource of the request. A request that names a resource uses `[OnResource(permission)]` on that member.

In the module that owns the resource, the access check of the resource decides the requirement. Another module registers [`MemberOnAnyCheck<TResourceId>`](#memberonanychecktresourceid) for its request interface, for example `services.AddAccessCheck<IClientsRequest, MemberOnAnyCheck<ProjectId>>()`.

A permission from above counts only when the [`MembershipRules`](rules.md#membershiprules) of the resource set `reachFromAbove` to `true`. A request with two attributes requires both. For a request that needs only one of two requirements, implement `IRequireAccess.RequiredAccess` with `AccessRequirement.Any(other, MemberAccess.OnAny<ProjectId>(permission))`.

### `MemberAccess.OnAny`

```csharp
public sealed record OnAny : MemberAccess<TResourceId>
```

The caller holds the permission on one resource of the kind or more, now. The check refuses another caller with `Membership.NotPermitted`, which names the permission. A request uses this requirement for something that belongs to no single resource and that a role on any resource gives access to. For example, a person who edits a project may search the company register.

**Remarks**

The check sends one statement, which stops at the first resource. The check reads no version and keeps no [`MemberHold<TResource>`](#memberholdtresource). System work passes without a statement. A row access rule that calls `user.Holds<TResourceId>(permission).Any()` allows the same signed-in callers in the database.

### `MemberAccess.OnEach`

```csharp
public sealed record OnEach : MemberAccess<TResourceId>
```

The caller holds the permission on each of [`Resources`](#memberaccessoneach). The check reads the resources in one statement for every 200 resources. A resource the caller may not see gives `Membership.Resource.NotFound`, the same as a resource that does not exist. A resource the caller sees without the permission gives `Membership.NotPermitted`, which names the permission. One refused resource refuses the request, and the refusal names no resource. Every `Membership.Resource.NotFound` comes before any `Membership.NotPermitted`. For an empty set of resources, the check refuses only a caller whom `ICurrentMember.Require` of the application refuses.

| Member | Summary |
|---|---|
| `IReadOnlyList<TResourceId> Resources { get; }` | The resources, from the request. Each resource is in the list once, at the place the request first names it. |

## Asking about a resource by its id

From `DTS.DDD.Abstractions`: the questions a row access rule of any module asks about a resource with members, by the resource's id, and the sets its access answers.

### `ResourceQuestions`

```csharp
public static class ResourceQuestions
```

Namespace `DTS.DDD.Abstractions.Access`.

The questions a row access rule asks about a resource, by the resource's id. A module publishes the id in its contracts, and that is all a rule of any module needs:

```csharp
public static bool Allows(Checklist checklist, IRowUser user) => user.Sees<BoardId>().Contains(checklist.BoardId);
public static bool Allows(Board board, IRowUser user) => user.Holds<BoardId>(BoardPermissions.Edit).Contains(board.Id);
public static bool Allows(Seat seat, IRowUser user) => user.FellowMembers<BoardId, SeatId>().Contains(seat.Id);
```

**Remarks**

Each question names no function. The generator writes it as the resource's id and the set, `{fn:@Boards.Contracts.BoardId/seen}`, and the export resolves that to the function a contribution says answers the set for that resource, under whatever name the package that keeps the resource's access gives it. A rule that asks a set no contribution answers is refused when its access file is written, naming the rule.

Each question answers only for the caller of the connection, so anyone who sees the id may ask it. Only the database answers. Called in C#, each throws `DatabaseOnlyException`. They are extension methods on `IRowUser`, so they cannot be called where there is no rule.

| Member | Summary |
|---|---|
| [`Sees(IRowUser)`](#seesirowuser) | The ids of the resources the caller sees. |
| [`Holds(IRowUser, string)`](#holdsirowuser-string) | The ids of the resources on which the caller holds `permission`. |
| [`FellowMembers(IRowUser)`](#fellowmembersirowuser) | The ids of the members of every resource the caller is a member of now, the caller among them: the people on the projects a seat works on, which a read rule on the application's seat class asks to let a seat read who it works with. |

#### `Sees(IRowUser)`

```csharp
public static AccessSet<TKey> Sees<TKey>(this IRowUser user)
    where TKey : struct, IEntityId
```

The ids of the resources the caller sees. A resource with members is seen by its members, by its owner, and, where its rules let a permission held above reach it, by whoever holds the permission that sees it there.

**Parameters**

- `user`: The rule's user.

**Type parameters**

- `TKey`: The id of the resource's aggregate.

**Returns**: Nothing in C#. A rule asks the answer's `Contains`, in SQL.

**Exceptions**

- `DatabaseOnlyException`: Always, since the question is the database's.

#### `Holds(IRowUser, string)`

```csharp
public static AccessSet<TKey> Holds<TKey>(this IRowUser user, string permission)
    where TKey : struct, IEntityId
```

The ids of the resources on which the caller holds `permission`. On a resource with members a permission is held through a role, by being a member for the permission that being one gives, by owning the resource, or from above.

**Parameters**

- `user`: The rule's user.
- `permission`: A permission.

**Type parameters**

- `TKey`: The id of the resource's aggregate.

**Returns**: Nothing in C#. A rule asks the answer's `Contains`, in SQL.

**Exceptions**

- `DatabaseOnlyException`: Always, since the question is the database's.

#### `FellowMembers(IRowUser)`

```csharp
public static AccessSet<TMemberId> FellowMembers<TKey, TMemberId>(this IRowUser user)
    where TKey : struct, IEntityId
    where TMemberId : struct, IEntityId
```

The ids of the members of every resource the caller is a member of now, the caller among them: the people on the projects a seat works on, which a read rule on the application's seat class asks to let a seat read who it works with.

**Parameters**

- `user`: The rule's user.

**Type parameters**

- `TKey`: The id of the resource's aggregate.
- `TMemberId`: The id the members are known by, such as `SeatId`, which the resource's id does not say.

**Returns**: Nothing in C#. A rule asks the answer's `Contains`, in SQL.

**Exceptions**

- `DatabaseOnlyException`: Always, since the question is the database's.

### `ResourceAccessSet`

```csharp
public enum ResourceAccessSet
```

Namespace `DTS.DDD.Abstractions.Attributes`.

One of the questions the access to a resource answers for the caller of the connection, with the ids of the resources it answers yes for, or, for [`FellowMembers`](#resourceaccessset), with the ids of the members it finds. A row access rule asks each through [`ResourceQuestions`](#resourcequestions), by the resource's id.

**Remarks**

The package that keeps the resource's access writes the function that answers each, under whatever name it gives it, and says which set the function answers. The Membership package answers all three for a resource with members.

| Member | Summary |
|---|---|
| `Seen = 0` | The resources the caller sees, asked without arguments: `user.Sees<TKey>()`. A resource with members is seen by its members, by its owner, and, where its rules let a permission held above reach it, by whoever holds the permission that sees it there. |
| `HeldOn = 1` | The resources the caller holds a permission on, asked with the permission: `user.Holds<TKey>(permission)`. On a resource with members a permission is held through a role, by being a member for the permission that being one gives, by owning the resource, or from above. |
| `FellowMembers = 2` | The members of every resource the caller is a member of now, the caller among them, asked without arguments: `user.FellowMembers<TKey, TMemberId>()`. Its ids are the members', not the resources': the people on the projects a seat works on, say, which a read rule on the application's seat class asks to let a seat read who it works with. |
