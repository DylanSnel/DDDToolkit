---
title: "Membership: resources and members"
sidebar_label: Resources and members
---

# Membership: resources and members

Read this page when you add a resource with members. It covers the member class, the owner, the member list, the
services, the names, and several kinds of resource in one module. The [tutorial](tutorial.md) builds a resource
beside Tenancy.

## The packages

> [!NOTE]
> The packages are `DylansTechStack.Pro.Membership`, `.Abstractions`, `.EntityFramework` and `.Postgres`, and their
> namespaces are `DTS.Membership*`. They are part of DTS Pro and are not published on nuget.org. They are 0.x, so their
> names can still change.

| Package | What it holds |
|---|---|
| `DylansTechStack.Pro.Membership` | The templates, the member list, the services' base classes and the generator that writes the list and the services, the rules, the access manager (`MembershipAccessManager<TResource>`) and the requirements. It has no database code. |
| `DylansTechStack.Pro.Membership.Abstractions` | Membership's markers for domain classes: `[At]`, on each property that says where a resource hangs, one per kind of place, nullable where a place may be empty, in the namespace `DTS.Membership`. No Entity Framework. `DTS.Membership` references it. |
| `DylansTechStack.Pro.Membership.EntityFramework` | The mapping by convention, with `HasMembers()` and `IsCustomRole()` for names of your own, the registrations, the stores the services load and save through, and `WhereIHold` for your own queries, on any provider. Its generator writes the [join with Tenancy](beside-an-organization.md#with-tenancy). |
| `DylansTechStack.Pro.Membership.DataLoaders` | The GreenDonut DataLoader that reads the members of several resources in one query ([Members in GraphQL](#members-in-graphql)). |
| `DylansTechStack.Pro.Membership.Tenancy` | For an application with Tenancy: `AddStarterRoleOwner` and `AddTenancyMemberRoles` ([Roles that a member can hold](beside-an-organization.md#roles-that-a-member-can-hold)). It references `DylansTechStack.Pro.Tenancy`. |
| `DylansTechStack.Pro.Membership.Postgres` | The functions your row access rules call, the lock on the member rows, and a start-up check ([On Postgres](postgres.md)). |

- **Membership needs no dispatcher and no Tenancy.** Members are your users unless the rules say
  [otherwise](beside-an-organization.md#three-settings-of-the-rules).
- **An aggregate with one owner and no other members needs none of this.** Mark the owner `[Owner]` on the aggregate,
  and put `[Own]` or `[OrOwn]` on the request ([The owner of an aggregate](../access-requirements.md#the-owner-of-an-aggregate)).

## A document and the people it is shared with

This example is all you write for a resource whose members are your users. A document is shared with users, and a
command shares it. The code compiles as it stands. Only the `using` lines are left out.

**The domain.** You write the aggregate, a member class of one line, and the owner property, marked `[Owner]`.

```csharp
[EntityId<Guid>] public readonly partial record struct UserId;
[EntityId<Guid>] public readonly partial record struct DocumentId;
[EntityId<Guid>] public readonly partial record struct DocumentShareId;

// The member class: the row id, the member id, the role type, and the resource
[Member<DocumentShareId, UserId, NamedRole, Document>]
public sealed partial class DocumentShare;

[AggregateRoot<DocumentId>]
public sealed partial class Document
{
    public Document(DocumentId id, UserId owner, DateTimeOffset now) : base(id)
    {
        OwnerId = owner;
        Members.Open(now);                           // puts the owner on the list, with no end and no role
    }

    [Owner]
    public UserId OwnerId { get; private set; }      // the owner holds the permissions marked for the owner

    public bool Archived { get; private set; }

    public partial IReadOnlyList<DocumentShare> Shares { get; }

    // Runs before every change the member service makes to the shares
    partial void OnChangingMembers()
    {
        if (Archived)
        {
            throw new ConflictError("Filing.Document.Archived", "The document is archived.").ToException();
        }
    }
}
```

- `Members` is the **member list**. The generator writes it over `Shares`
  ([The generated member list](#the-generated-member-list)), with the name `documents` ([Names](#names)) and the
  system-work scope `filing`. Its errors carry the name in the argument `Resource`, such as
  `Membership.Member.Duplicate` with `Resource` = `documents`.
- The generator also writes `DocumentShareService`, the **member service**, named after the member class
  ([The services](#the-services)). Every change to the shares goes through it. The document has no method for them.
- `OnChangingMembers` is a **hook**. The generator declares it on the document, and the member service calls it
  before each change. This one refuses every change to the shares of an archived document.

**The permissions.** Each permission is asked on one document (`[On<Document>]`). The attribute also says how the
permission is held there ([The settings of a permission](permissions-and-roles.md#the-settings-of-a-permission)).

```csharp
[Permissions]
public static class DocumentPermissions
{
    [On<Document>(EveryMember = true, Description = "See a document")]
    public const string View = "documents.view";

    [On<Document>(Description = "Change a document")]
    public const string Edit = "documents.edit";

    [On<Document>(ManagesMembers = true, NamesOwner = true, Description = "Say who a document is shared with, and hand it on")]
    public const string Share = "documents.share";
}
```

- The owner holds all three permissions by owning the document. A role can give each of them. Every member holds
  `View`.
- `ManagesMembers` marks `Share` as the permission that changes the members. `NamesOwner` marks it as the permission
  that hands the document on. The member service requires them. Without the marks, it makes these changes only for
  system work.
- On Postgres, the database also refuses a direct write to the member rows or the owner column from a caller without
  `Share` ([Who writes the member rows](postgres.md#who-writes-the-member-rows)).

**The rules.** The check in C# and the functions in the database read the same rules. `For<Document>` reads the name
and the permissions from the type, so the rules only say where the roles come from.

```csharp
public static class DocumentMembership
{
    public static MembershipRules Rules { get; } = MembershipRules.For<Document>(
        Roles.Fixed([new("contributor", [DocumentPermissions.View, DocumentPermissions.Edit]), new("onlooker", [DocumentPermissions.View])]));
}
```

- `Roles.Fixed` declares the roles in code, the same for every document. The other choices are
  [`Roles.Custom`](permissions-and-roles.md#roles-a-customer-makes) and
  [`Roles.External`](beside-an-organization.md#three-settings-of-the-rules).
- Who a member is follows from the member id. A `UserId` over a `Guid` is compared with the caller's user id.

**The wiring.**

```csharp
public sealed class FilingContext(DbContextOptions<FilingContext> options) : DbContext(options)
{
    public DbSet<Document> Documents => Set<Document>();

    // The conventions map the document and both member tables. The owner is the property marked [Owner].
    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.AddDDDToolkitConventions();
        configuration.AddFilingConverters();         // stores your ids with the converters generated for your module
    }
}

public static class FilingModule
{
    public static IServiceCollection AddFiling(this IServiceCollection services, Action<DbContextOptionsBuilder> database)
    {
        services.AddDbContext<FilingContext>(database);                             // your context, on your provider
        services.AddDocumentMembership<FilingContext>(DocumentMembership.Rules);    // the access manager, the queries and the member service for documents
        services.AddDocumentMemberAccess<IFilingRequest>();                         // the check for documents, on your requests
        services.RequireExplicitCurrentUser();                                      // work that begins no user fails
        return services.AddScoped<DocumentHandlers>();
    }
}
```

- The generator writes `AddDocumentMembership` and `AddDocumentMemberAccess`, and names them after the resource.
- `AddDDDToolkitConventions()` maps `Shares` as two tables, `DocumentShares` and `DocumentShareRoles`, owned by the
  document. `OnModelCreating` needs no line for them. Add a migration for the tables.
- `AddDocumentMembership` registers `MembershipAccessManager<Document>` and `DocumentShareService` per scope, and the
  queries on `db.Documents` ([Access in your own queries](checks-and-saves.md#access-in-your-own-queries)). The
  service loads and saves documents on `FilingContext`.
- Without `RequireExplicitCurrentUser()`, work that begins no user runs as system work, which holds every
  permission. With it, that work [fails](../row-level-security.md#requiring-an-explicit-current-user).

**A request and its handler.** `[OnResource(DocumentPermissions.Share)]` marks the document, and its argument is the
permission that the caller holds on the document. `[ExpectedVersion]` marks the version the caller read. The generator
writes `MemberAccess.On("documents.share", request.Document, request.ExpectedVersion)` into the partial interface.

```csharp
[AccessRequests]
public partial interface IFilingRequest : IRequireAccess;           // what every request of your module implements

public sealed record ShareDocument([OnResource(DocumentPermissions.Share)] DocumentId Document, UserId With, string Role, DateTimeOffset? Until, [ExpectedVersion] long? ExpectedVersion = null) : IFilingRequest;

public sealed class DocumentHandlers(DocumentShareService shares, ICurrentUser user, TimeProvider clock)
{
    // The user who writes a document owns it: the service adds the new document and saves it
    public Task<Result<Document>> WriteAsync(CancellationToken cancellationToken)
        => shares.OpenAsync(new Document(DocumentId.Create(), new UserId(user.Id), clock.GetUtcNow()), cancellationToken);

    // Runs after the check let the request through: the service loads the document at the version named,
    // checks the role, calls the hook, adds the share from now and saves
    public Task<Result<Document>> HandleAsync(ShareDocument command, CancellationToken cancellationToken)
        => shares.AddAsync(command.Document, command.With, new NamedRole(command.Role), command.Until, cancellationToken, command.ExpectedVersion);
}
```

- **The checks must run before the handler.** The behavior generated for an `[AccessRequests]` interface runs them,
  or your dispatcher calls `AccessChecks<IFilingRequest>.RequireAsync(request)` ([Access requirements](../access-requirements.md)).
  With the behavior, `AddDocumentMemberAccess` also adds a start-up check. A host without the behavior in its
  pipeline does not start ([When nothing asks the checks](../access-requirements.md#handlers-reached-without-the-access-check)).
- **`[OnResource(permission)]` goes on the id of a resource with members.** On any other id it is
  [DDD00081](../diagnostics.md#ddd00081). Its permission must be declared `[On<TResource>]` for that resource, or it
  is [DDD00093](../diagnostics.md#ddd00093). A request with a marker on each of two resources requires both
  permissions ([Requirements that combine](checks-and-saves.md#requirements-that-combine)). For a requirement computed
  from the request's values, implement `RequiredAccess` instead.
- **The service uses the request's check.** `ShareDocument` was checked for `documents.share` on this document, so
  `AddAsync` asks nothing again. Without such a request in hand, the service asks the access manager itself
  ([The services](#the-services)).
- **The service checks what the member list cannot know.** The role must exist for the resource. With fixed roles,
  that means a role the rules declare. Where you registered an `IMemberDirectory`, the new member must be known and
  active. Where you registered an `IMemberRolePolicy`, a member must be allowed to hold the role
  ([Who may be a member](reference/services.md#who-may-be-a-member)).
- **Pass the version the caller read.** The service compares it with the document it loads. A change between the
  check and the load is then a 409 ([From the check to the save](checks-and-saves.md#from-the-check-to-the-save)).
- **Each handler returns the document** as the service saved it.

### The generated member list

The generator writes `Members` as a private property on the resource. Your constructor opens the list with it. The
member service makes every other change through it.

<details>
<summary>Show the code the generator writes for the document</summary>

```csharp title="Document.Members.g.cs"
partial class Document
{
    private global::DTS.Membership.MemberList<global::Filing.DocumentShare, global::Filing.DocumentShareId, global::Filing.UserId, global::DTS.Membership.NamedRole> Members
        => new(_shares, OwnerId, "documents");
}
```

**Document.Membership.g.cs, shortened**

```csharp
partial class Document : global::DTS.Membership.IMembershipResource
{
    static string IMembershipResource.MembershipName => "documents";
    static string? IMembershipResource.MembershipScope => "filing";
}
```

**Document.MemberManagement.g.cs, shortened**

```csharp
partial class Document : global::DTS.Membership.IMembershipResource<global::Filing.DocumentShare, global::Filing.UserId, global::DTS.Membership.NamedRole>
{
    partial void OnChangingMembers();
    partial void OnMemberAdded(global::Filing.DocumentShare member);
    partial void OnMemberRemoved(global::Filing.UserId member);
    partial void OnRoleGiven(global::Filing.UserId member, global::DTS.Membership.MemberRole<global::Filing.UserId, global::DTS.Membership.NamedRole> role);
    partial void OnRoleTaken(global::Filing.UserId member, global::DTS.Membership.MemberRole<global::Filing.UserId, global::DTS.Membership.NamedRole> role);
    partial void OnMemberPeriodChanged(global::Filing.DocumentShare member);
    partial void OnRolePeriodChanged(global::Filing.UserId member, global::DTS.Membership.MemberRole<global::Filing.UserId, global::DTS.Membership.NamedRole> role);
    partial void OnOwnerNamed(global::DTS.Membership.OwnerNamed<global::Filing.UserId, global::DTS.Membership.NamedRole> named);

    // The member service's way to the list, written as explicit members of the interface: AddMember, GiveRole,
    // TakeRole, ChangeMemberPeriod, ChangeRolePeriod, RemoveMember and NameOwner. Each calls OnChangingMembers, then Members, then the hook of the change.
}
```

</details>

- **The generator writes the list from two things on the resource.** Each must be the only one of its kind, so the
  generator guesses nothing:
  - the get-only `partial` collection of the member class, typed `IReadOnlyList<T>`, `IReadOnlyCollection<T>` or
    `IEnumerable<T>`;
  - the `[Owner]` property, of the member id's type. A class marked `[OwnersByRole]` has none
    ([Several owners](#several-owners)).
- **The list passes the resource's name to every error it returns**, as the argument `Resource`.
- **A new member row gets its id in code**, from `DocumentShareId.Create()`. The generator writes `Create()` for an
  `[EntityId<Guid>]`. An id over any other type declares its own `Create()`.
- **When the generator cannot write the list**, [DDD00059](../diagnostics.md#ddd00059) says what stands in the way.
- **For another shape, declare the list yourself.** An example is a collection called `Members`. The generator then
  writes no list and no services. It still writes the name and the scope. `_shares` is the field behind `Shares`:

```csharp
private MemberList<DocumentShare, DocumentShareId, UserId, NamedRole> Sharing
    => new(_shares, OwnerId, MembershipRules.NameOf<Document>());
```

### Names

- **A resource is named after its class, in the plural.** `Document` becomes `documents`, `CraneBoard` becomes
  `crane-boards`, and `Category` becomes `categories`. Only the last word is made plural, by the plain English
  rules. A word that ends in `s`, `x`, `z`, `ch` or `sh` takes `es`. A consonant and `y` become `ies`. Any other word
  takes `s`.
- **The name is written two ways.** The argument `Resource` of the errors uses dashes (`crane-boards`). Functions use
  underscores (`crane_boards_i_see`).
- **`[Members("People")]` sets another name.** It gives `Resource` = `people` and `people_i_see`. This name is not
  made plural. Write it as a class name (`People`, `CraneBoards`) or in its final form (`crane-boards`). It may hold
  letters and digits, with `-` or `_` between words. A space, any other symbol, or a digit at the start is
  [DDD00091](../diagnostics.md#ddd00091).
- **Renaming the class renames the argument `Resource` and the functions.** Clients then read another `Resource`, and
  the next access file makes new functions. The export reports once which names went and which came
  ([DDD00090](../diagnostics.md#ddd00090)). To keep the old name, write `[Members("Documents")]`.
- **The system-work scope is named after the module**, for example `filing` for `Filing`
  ([System work](checks-and-saves.md#system-work)).

## The services

The generator writes two services for a resource, into the project of the member class, in the global namespace:

| Manager | Named after | Written when |
|---|---|---|
| The member service, `DocumentShareService` | the member class, with `Manager` after it | the generator writes the resource's member list |
| The role service, `BoardRoleService` | the role class, `[CustomRole<BoardRoleId, Board>]`, with `Manager` after it | the role class is declared in the project of its resource |

- **A handler takes them like any service.** The resource's registration, `AddDocumentMembership` or
  `AddBoardMembershipWithTenancy`, adds both per scope.
- **Each method loads, checks, changes and saves**, and returns a `Result<T>` with what it saved, or the error that
  refused the change. A change takes the resource or its id.
  After the cancellation token comes the version the caller read, for a command that names one.
- **Your code keeps the resource, its constructor and its hooks.** The services keep the rest. The base classes are
  `MemberService<...>` and `CustomRoleService<...>` in `DTS.Membership.Managers`
  ([Managers and access](reference/services.md)).
- **A type of the same name in your project** keeps the service out. One in a namespace is
  [DDD00106](../diagnostics.md#ddd00106), because the generated service would hide it. One in the global namespace
  is your own service, and the generator writes none.

### The member service

| Method | What it does | The caller needs |
|---|---|---|
| `OpenAsync(resource)` | checks that the owner may be a member, then adds the new resource and saves it | nothing more than the request's check |
| `AddAsync(resource, member, role, until)` | adds a member from now, with a role for the same period where one is given | the permission marked `ManagesMembers` |
| `GiveRoleAsync(resource, member, role, until)` | gives a member a role from now | the permission marked `ManagesMembers` |
| `AddAsync(resource, member, role, period)`, `GiveRoleAsync(resource, member, role, period)` | the same for a `MemberPeriod`, which can start later | the permission marked `ManagesMembers` |
| `AddMissingAsync(resource, people, until)` | adds the people who are not members yet, with their roles, in one save | the permission marked `ManagesMembers` |
| `ChangePeriodAsync(resource, member, from, until)` | changes when a membership counts. `from: null` keeps the start, and `until: null` removes the end | the permission marked `ManagesMembers` |
| `ChangeRolePeriodAsync(resource, member, role, from, until)` | changes when a role of a member counts, with the same meaning of `null` | the permission marked `ManagesMembers` |
| `TakeRoleAsync(resource, member, role)` | takes a role from a member | the permission marked `ManagesMembers` |
| `RemoveAsync(resource, member)` | takes a member off, with its roles | the permission marked `ManagesMembers` |
| `RemoveLeaverAsync(resource, member)` | takes a person who left the organization off. On a resource with several owners, the method also removes the last owner ([Several owners](#several-owners)) | the permission marked `ManagesMembers`. Your handler of the event that ends a seat calls the method as system work. The access check lets system work pass |
| `LeaveAsync(resource)` | takes the caller off, with its roles | to see the resource, and to be a member that is not the owner |
| `NameOwnerAsync(resource, owner, formerOwner)` | names another owner ([Rules of the member list](#rules-of-the-member-list)) | the permission marked `NamesOwner` |
| `OpenAsync(resource, owners)` | adds a new resource with its first owners ([Several owners](#several-owners)) | nothing more than the request's check |
| `ChangeOwnersAsync(resource, add, remove)` | adds and removes owners in one change ([Several owners](#several-owners)) | the permission marked `NamesOwner` or the one marked `ManagesMembers` |
| `HoldersAsync(resource, permission)` | who holds a permission on the resource ([Holders of a permission on a resource](permissions-and-roles.md#holders-of-a-permission-on-a-resource)) | to see the resource |
| `ListAsync(resource)` | the members of a resource the caller sees, the owner first, then by start | to see the resource |
| `ListAsync(resources)` | the same for at most 200 resources, in one statement | nothing: a resource the caller does not see is left out |

What a change checks, in this order:

1. **The caller's right.** The refusals come as the access manager's do: the caller's own refusal when the caller is
   nobody, `Membership.Resource.NotFound`, then `Membership.NotPermitted` naming the permission. When the request in hand was checked for that
   permission on that resource, the service uses the check's answer and sends no statement. A resource whose rules
   mark no such permission lets only system work make the change.
2. **Who may go on the list.** An active member, where you registered an `IMemberDirectory`. A role that exists for
   the resource and that a member may hold. With Tenancy, the join answers both ([With Tenancy](beside-an-organization.md#with-tenancy)).
   The member's kind comes from `IMemberKinds`, which the join registers too, and decides the member's role set
   ([The member's kind](#the-members-kind)).
3. **The load**, at the version named. A resource at another version is a 409.
4. **The place of a member from outside the organization.** When the resource marks a place with
   `[At(MembersComeFromHere = true)]`, the member must be a member of that place
   ([Members from the crew of a project](beside-an-organization.md#members-from-the-crew-of-a-project)).
5. **The change.** Your guard, `OnChangingMembers()`, runs first. Then the member list applies its
   [rules](#rules-of-the-member-list), and the hook of the change runs.
6. **The save**, as the caller ([The caller's own place](#the-callers-own-place) has the exception). The method
   returns the resource as saved, with the events your hooks raised.

A refusal of steps 1, 2, 4 and 5 is a failed `Result`. Your guard and the access check of the request throw an
`ErrorException`, as before.

The hooks are `partial` methods that the generator declares on the resource. Implement the ones you need:

| Hook | Runs |
|---|---|
| `OnChangingMembers()` | before every change, for a guard of yours |
| `OnMemberAdded(member)` | after a member was added, before the save, with your member row |
| `OnMemberRemoved(memberId)` | after a member was taken off |
| `OnRoleGiven(memberId, role)`, `OnRoleTaken(memberId, role)` | after a role was given or taken |
| `OnMemberPeriodChanged(member)` | after the period of a membership changed, with your member row |
| `OnRolePeriodChanged(memberId, role)` | after the period of a role changed, with the new period |
| `OnOwnerNamed(named)` | after another owner was named, with every change it made |
| `OnOwnersChanged(changed)` | after owners were added or removed, on a resource marked `[OwnersByRole]`, instead of `OnOwnerNamed` |

Raise your own domain events from the hooks. The package raises none.

### Several people in one save

`AddMissingAsync` puts several people with their roles on a member list, and saves once. An example is a team that
joins every new board:

```csharp
var board = await members.AddMissingAsync(
    command.Board,
    [new(rhea, [editor]), new(leo, [editor, reviewer]), new(tove, [])],
    until: null,
    cancellationToken);
```

The diagram shows the call on a board where Rhea is a member already (purple: the call; green: added; grey: not changed).

```mermaid
flowchart LR
    call["<b>AddMissingAsync</b><br/><small>Rhea, Leo, Tove</small>"]
    rhea["<b>Rhea</b><br/><small>the roles and the period stay</small>"]
    leo["<b>Leo</b><br/><small>editor, reviewer</small>"]
    tove["<b>Tove</b><br/><small>no role</small>"]
    call --> leo
    call --> tove
    call -.-> rhea
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class call strong
    class leo,tove good
    class rhea muted
```

- Each item is a `NewMember<TMemberId, TRoleId>`, with the person and the roles. Each person is in the list once.
- The service checks each person who is not a member yet as `AddAsync` does. For a member of the resource the service checks
  nothing and changes nothing.
- A person whose membership has ended is added again.
- When the service refuses a person or a role, `AddMissingAsync` returns that refusal and saves nothing.
- The service refuses a person whose seat is not active. To add the other people, leave this person out of the list.

### The member's kind

Every member row stores the kind of the member's seat, in `Kind`, and whether that kind is inside the organization, in
`InOrganization`. The member service copies both from `IMemberKinds` when it adds the member, and the row never
changes them. A seat keeps its kind, so the copy stays right.

- **Without Tenancy**, nothing answers the kind. Every member is `member`, inside the organization.
- **With Tenancy**, the join reads the seat's kind ([With Tenancy](beside-an-organization.md#with-tenancy)). Mira, a
  client's site manager, is stored as a `guest`, outside the organization.
- **`AddAsync` chooses the role set from the kind.** With one set, the caller's permission is checked first, as before.
  With several sets, the service reads the member's kind first, finds the set the kind is in, and then requires that
  set's permission ([Kinds of seat and role sets](permissions-and-roles.md#kinds-of-seat-and-role-sets)).
- **`GiveRoleAsync`** requires the permission of the role's set. The role must be in the member's set.
- **`TakeRoleAsync` and `RemoveAsync`**, with several sets, first require that the caller sees the resource, and then
  require the permission of the member's set.
- **`OpenAsync` and `NameOwnerAsync`** take only an owner inside the organization.
- **`OnMemberAdded(member)`** receives the member row with its kind, so an event of yours can carry it.
- **A member type in GraphQL** shows `kind` and `inOrganization`. A role's `Set` is `[Bookkeeping]` and stays out of the
  schema.

| Code | When |
|---|---|
| `Membership.Member.Kind-InNoSet` | No role set of the rules takes the member's kind. The `Kind` argument names the kind. |
| `Membership.Role.NotInSet` | The role given is in another set than the member's kind is in. The `Field` argument is `role`. |
| `Membership.Owner.OutsideOrganization` | The owner named, or the one that opens the resource, is a seat outside the organization. |
| `Membership.Role.Set-Unknown` | A role draft names a set the rules do not declare. The `Field` argument is `set`. |
| `Membership.Role.Permission-NotForSet` | A role lists permissions that a kind of its set may not hold. The `Field` argument is `permissions`. |
| `Membership.Member.Kind-Missing` | A member row has no kind. A resource saved without `OpenAsync`, or a list changed another way, reports it from the invariant `KindIsGiven`. |

### Changing a period

Leo is a member of the board of North Coast until 1 March, and holds the role Editor for the same period. Rhea manages
the board and extends the membership of Leo to 1 June:

```csharp
var board = await members.ChangePeriodAsync(command.Board, command.Seat, from: null, until: command.Until, cancellationToken);
```

The diagram shows Leo's row on the member list before and after the call. Purple is the call, green are the periods that
count, and grey is the period that `ChangePeriodAsync` leaves as it is.

```mermaid
flowchart LR
    subgraph before["Before"]
        member1["<b>Membership</b><br/><small>until 1 March</small>"]
        role1["<b>Editor</b><br/><small>until 1 March</small>"]
    end
    subgraph after["After"]
        member2["<b>Membership</b><br/><small>until 1 June</small>"]
        role2["<b>Editor</b><br/><small>until 1 March</small>"]
    end
    before --> change["<b>ChangePeriodAsync</b><br/><small>until 1 June</small>"] --> after
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class change strong
    class member1,role1,member2 good
    class role2 muted
```

After 1 March Leo is still a member, without the role Editor. `ChangeRolePeriodAsync` extends the role as well:

```csharp
var board = await members.ChangeRolePeriodAsync(command.Board, command.Seat, command.Role, from: null, until: command.Until, cancellationToken);
```

### The caller's own place

A member can make these changes to its place on a resource:

- take a role from itself;
- change the period of its membership or of one of its roles;
- take itself off with `RemoveAsync`, or leave with `LeaveAsync`;
- hand on a resource that the member owns.

After such a change the member can lack the permission that the save needs. Row level security (RLS) checks that
permission on every row that the save writes, so RLS would refuse the save. The member service therefore saves such a
change as system work in the scope of the resource, for the caller, when both of these conditions hold:

- the access check of the current request read this resource;
- the unit of work holds no change besides the resource and its members.

In every other case the member service saves as the caller, and RLS checks every row. When the members are seats, DTS Pro
begins the system work for the caller's seat, so the rows record that seat in `Created` and `Changed`
([System work](checks-and-saves.md#system-work)).

### The role service

The role service changes the roles a customer makes, `Roles.Custom(...)`
([Roles a customer makes](permissions-and-roles.md#roles-a-customer-makes)):

| Method | What it does |
|---|---|
| `CreateAsync(role)` | adds a role your constructor made, and saves it |
| `CreateStarterRolesAsync(make)` | makes the starter roles the customer does not have yet, each with your function, and saves them |
| `FollowStarterRolesAsync(make)` | makes what is missing and makes the rest follow their starter roles, in one save. System work alone. |
| `RenameAsync(role, name)` | renames a role |
| `SetDescriptionAsync(role, description)` | sets the description of a role. `null` clears the description. |
| `SetPermissionsAsync(role, permissions)` | sets what a role gives |
| `ArchiveAsync(role)` | archives a role: it gives nothing from then on |
| `ListAsync()`, `ByIdAsync(roles)` | the roles there are for the caller, archived ones included |

- **Every change requires the permission the rules name in `managedWith`.** System work needs none. Rules without
  `managedWith` let only system work change the roles. `FollowStarterRolesAsync` is system work's alone
  ([Starter roles with Tenancy](permissions-and-roles.md#starter-roles-with-tenancy)).
- **Who holds that permission** is answered by `ICustomRoleAccess<TResource>`. With Tenancy, the join registers it,
  and the caller must hold the permission for the whole tenant. Without Tenancy, register your own, or keep the role
  changes to system work.
- **The role class gets hooks too**: `OnRenamed()`, `OnDescriptionSet()`, `OnPermissionsSet(set)` and `OnArchived()`.
  Each runs only when the role changed.

## Rules of the member list

The member list refuses each of the following before it changes anything. Each method of the list returns a
`Result`, and a refusal is a failed result. The member service calls the list, so these refusals reach your handler
in the result of the service.
[`MemberList`](reference/resource-and-members.md#memberlisttmember-tid-tmemberid-troleid) lists every method and
refusal.

- **A member is on the list once, for a period.** A membership that has ended is over. The member comes back with a
  new membership, without the old roles. While a membership runs or is still to start, adding the member again is
  refused (`Membership.Member.Duplicate`), whatever start the new membership has. The member service passes the
  current time to decide this.
- **A period ends after it starts.** A period that ends at or before its start is refused
  (`Membership.Period-Invalid`).
- **A member holds each role once, for a period of its own.** A role counts only while the membership counts.
- **A period can change until it has ended.** `ChangePeriodAsync` changes the membership and leaves the periods of the
  roles as they are. `ChangeRolePeriodAsync` changes one role. Both methods refuse a membership
  that has ended, with `Membership.Member.NotFound`. `ChangeRolePeriodAsync` refuses a role that has ended, with
  `Membership.Role.NotHeld`. `ChangePeriodAsync` refuses the membership of the `[Owner]`, with
  `Membership.Owner.Protected`. See [Changing a period](#changing-a-period).
- **Every member row has a kind.** `Add` and `NameOwner` take the member's kind. `Members.Open(now)` puts the owner on
  the list without a kind, and the member service gives it one with `GiveOwnerKind(kind)` before the save. The invariant
  `KindIsGiven` reports a row without a kind (`Membership.Member.Kind-Missing`).
- **A resource with an `[Owner]` property has one owner.** `Members.Open(now)` puts the owner on the list, with no end and no role. The owner
  cannot be removed and cannot get a role (`Membership.Owner.Protected`) until somebody else is named owner.
- **`NameOwnerAsync(resource, owner, formerOwner)` names a new owner.** The new owner is a member from now on, with no
  end and no role. The call adds the member if needed, drops the member's roles, lifts its end and moves its start to
  now. Handing the resource on again restores none of this. Naming the current owner is refused
  (`Membership.Owner.Same`).
- **You choose what happens to the former owner.** `FormerOwner.StaysAs(role)` keeps the former owner as a member in
  that role. `FormerOwner.Leaves` takes the former owner off the list. There is no default.
- **[`OwnerNamed`](reference/resource-and-members.md#ownernamedtmemberid-troleid) lists every change**, and the
  `OnOwnerNamed` hook receives it. One of the changes is `EndLifted`, for a new owner who should still leave when the
  old membership would have ended.
- **The members live inside your aggregate**, under its single version, so `If-Match` covers them. The package
  raises no events. Raise your own events from the [hooks](#the-member-service).
- **Every resource refuses with the same codes.** The codes start with `Membership`, such as
  `Membership.Member.Duplicate`. Each refusal carries the resource's name in the argument `Resource`, so a client reads
  which resource refused. Each code has an error record in `MembershipErrors`. A handler that refuses on its own
  returns the record: `new MembershipErrors.NotFound(MembershipRules.NameOf<Document>())`
  ([Refusals](reference/refusals.md)).
- **The registration brings the texts**, in English and Dutch, for your
  [failure localizer](../localization.md#texts-a-packages-registration-offers). A text of your own for the same code
  is used first.
- **Invariants catch code that changed the collection another way.** Write invariants that call
  [`OneMembershipPerMember()`](reference/resource-and-members.md#onemembershippermember) and `OwnerStays()`.
- **For a screen of members**, the member service's `ListAsync` returns the owner first, then the other members by
  start ([tutorial step 6](tutorial.md#step-6-open-a-board-get-it-list-them)).

## Several owners

A resource with a property marked `[Owner]` has one owner. Mark the class `[OwnersByRole]` when a resource can have several
owners. The owners are then the members that hold one role, the owner role. In Harbor Works, Leo and Juno both lead
the workshop Crane shed at North Coast, so both hold the role Workshop lead on it.

The aggregate has no owner property, and its constructor puts nobody on the list:

```csharp
[Member<WorkshopMemberId, SeatId, RoleId, Workshop>]
public sealed partial class WorkshopMember;

[OwnersByRole]
[AggregateRoot<WorkshopId>]
public sealed partial class Workshop
{
    public partial IReadOnlyList<WorkshopMember> Staff { get; }

    // Runs after ChangeOwnersAsync changed the owners
    partial void OnOwnersChanged(OwnersChanged<SeatId, RoleId> changed)
        => RaiseDomainEvent(new WorkshopLeadsChanged(Id, changed.Added, changed.Removed));
}
```

The application registers an `IOwnerRole<Workshop, RoleId>`, which returns the owner role. In this example the owner
role is the copy that the tenant has of the starter role with the key `WorkshopMembership.LeadRole`. The package
`DylansTechStack.Pro.Membership.Tenancy` has a registration for that case:

```csharp
services.AddStarterRoleOwner<Workshop, RoleId>(WorkshopMembership.LeadRole);
```

A tenant can rename its copy, and the copy keeps the key. A tenant without an active copy has no owner role. For another owner
role, write a class that implements `IOwnerRole<Workshop, RoleId>` and register it per scope.

One handler opens the workshop with its first owners. Another handler changes the owners later. `OpenAsync` and
`ChangeOwnersAsync` return a `Result<Workshop>`. Each handler returns the result of its call:

```csharp
var opened = await members.OpenAsync(
    new Workshop(WorkshopId.Create(), tenant, command.Name, command.Unit), command.Leads, cancellationToken);
var changed = await members.ChangeOwnersAsync(command.Workshop, add: [vic], remove: [leo], cancellationToken);
```

The diagram shows the staff of Crane shed before and after the call above. Purple is the call, green are the
owners, and grey are the members without the owner role.

```mermaid
flowchart LR
    subgraph before["Before"]
        leo1["<b>Leo</b><br/><small>owner</small>"]
        juno1["<b>Juno</b><br/><small>owner</small>"]
        vic1["<b>Vic</b><br/><small>member</small>"]
    end
    subgraph after["After"]
        leo2["<b>Leo</b><br/><small>member</small>"]
        juno2["<b>Juno</b><br/><small>owner</small>"]
        vic2["<b>Vic</b><br/><small>owner</small>"]
    end
    before --> change["<b>ChangeOwnersAsync</b><br/><small>add Vic, remove Leo</small>"] --> after
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class change strong
    class leo1,juno1,juno2,vic2 good
    class vic1,leo2 muted
```

- **An owner holds what the owner role gives.** Nobody holds a permission by owning the resource, so the setting `Owner`
  of a permission has no effect there.
- **At least one owner stays.** `ChangeOwnersAsync`, `TakeRoleAsync`, `RemoveAsync` and `LeaveAsync` refuse to take the
  last owner, with `Membership.Owner.Last`. `ChangePeriodAsync` and `ChangeRolePeriodAsync` refuse an end or a later start
  of the last owner with the same code. Another owner counts only when its membership and its owner role have no end.
- **`RemoveLeaverAsync` takes a person who left the organization off the resource.** Your handler of the event that ends a
  seat calls the method as system work. The method also removes the last owner. The resource then has no owner until
  `ChangeOwnersAsync` adds one.

  In the diagram, Rhea is the last owner of a board and leaves Harbor Works. Purple is the call. Green is a member of
  the board. Grey is Rhea after the call, off the board.

  ```mermaid
  flowchart LR
      subgraph before["Before"]
          rhea1["<b>Rhea</b><br/><small>last owner</small>"]
          leo1["<b>Leo</b><br/><small>member</small>"]
      end
      subgraph after["After"]
          rhea2["<b>Rhea</b><br/><small>off the board</small>"]
          leo2["<b>Leo</b><br/><small>member</small>"]
      end
      before --> remove["<b>RemoveLeaverAsync</b><br/><small>Rhea</small>"] --> after
      classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
      classDef good fill:#1f8a5b26,stroke:#1f8a5b
      classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
      class remove strong
      class rhea1,leo1,leo2 good
      class rhea2 muted
  ```

- **A new owner is a member from now on, with no end.** A member that becomes an owner keeps its other roles.
- **A removed owner stays a member** with its other roles. Call `RemoveAsync` to take the member off the list.
- **`GiveRoleAsync` and `AddAsync` with the owner role** make an owner as well. These two methods call the hooks `OnRoleGiven` and
  `OnMemberAdded`.
- **An owner is inside the organization.** Another kind of seat is refused with `Membership.Owner.OutsideOrganization`.
- **The owner role can be missing.** `FindAsync` returns `null` for a tenant without the role. `OpenAsync` then adds the
  first owners as members without a role, and `ChangeOwnersAsync` refuses with `Membership.Owner.Role-Missing`.
- **One change cannot add and remove the same member** (`Membership.Owner.AddedAndRemoved`).
- **`NameOwnerAsync` and `OpenAsync(resource)`** are for a resource with an `[Owner]` property.
- A class with both `[Owner]` and `[OwnersByRole]` gets the diagnostic [DDD00059](../diagnostics.md#ddd00059).

## Members in GraphQL

A GraphQL field that shows the members of a resource reads them through a DataLoader. A list of 20 boards with their
members then sends one query for the members. Reference `DylansTechStack.Pro.Membership.DataLoaders` in the application
project of the module. The generator writes one registration for each member class.

The diagram shows a list of three boards. Purple is the DataLoader, and green is the one query that it sends. Grey are
the GraphQL fields that load members.

```mermaid
flowchart LR
    crane["<b>Crane schedule</b><br/><small>members</small>"] --> loader["<b>IMembersDataLoader</b><br/><small>collects three board ids</small>"]
    quay["<b>Quay plan</b><br/><small>members</small>"] --> loader
    tide["<b>Tide table</b><br/><small>members</small>"] --> loader
    loader --> query["<b>ListAsync(resources)</b><br/><small>one query</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class loader strong
    class query good
    class crane,quay,tide muted
```

The module registers the DataLoader in its application project:

```csharp
services.AddBoardMembersDataLoader();
```

The query handler takes the interface, with the resource's id and the member class:

```csharp
[InTenant]
public sealed record ListBoardMembersQuery(BoardId Board) : IResultQuery<IReadOnlyList<BoardMember>>, IBoardsRequest;

public sealed class ListBoardMembersHandler(IMembersDataLoader<BoardId, BoardMember> members)
    : IResultQueryHandler<ListBoardMembersQuery, IReadOnlyList<BoardMember>>
{
    public async ValueTask<Result<IReadOnlyList<BoardMember>>> Handle(ListBoardMembersQuery query, CancellationToken cancellationToken)
        => await members.LoadRequiredAsync(query.Board, cancellationToken);
}
```

- The DataLoader reads through `ListAsync(resources)` of the member service, in one query for every 200 resources. Each
  batch runs in a service scope of its own.
- A board that the caller does not see gets `Membership.Resource.NotFound`.
- The members come in the order of `ListAsync`. For a resource with an `[Owner]` property, the owner is first.

## Several kinds of resource

Each resource has its own member class, rules, registrations, tables, functions, access manager
(`MembershipAccessManager<Folder>` beside `MembershipAccessManager<Document>`) and member service (`FolderMemberService`
beside `DocumentShareService`). Two resources share none of these. The
module keeps one request interface, which gets one check per resource. Adding a second resource changes none of the
existing calls:

```csharp
[Member<FolderMemberId, StaffCode, NamedRole, Folder>]
public sealed partial class FolderMember;

services.AddDocumentMembership<FilingContext>(DocumentMembership.Rules);
services.AddDocumentMemberAccess<IFilingRequest>();
services.AddFolderMembership<FilingContext>(FolderMembership.Rules);
services.AddFolderMemberAccess<IFilingRequest>();
```

- **Each resource has one member class.** A second member class for the same resource is
  [DDD00045](../diagnostics.md#ddd00045). A member class that names something other than one of your aggregate
  roots, such as a child entity, is [DDD00050](../diagnostics.md#ddd00050). Both are reported on the member class. In
  a domain project without the registrations, both mistakes are [DDD00060](../diagnostics.md#ddd00060).
- **For table and column names of your own, call `HasMembers` in `OnModelCreating`.** A hand-written call wins over
  the convention, for that resource:

  ```csharp
  modelBuilder.Entity<Folder>().HasMembers(folder => folder.Staff,
      new MemberTableNames("FolderStaff", "FolderStaffRoles", MemberColumn: "StaffCode"));
  ```

- **`IsCustomRole()` does the same for a role class** that a context maps in a table layout of its own
  ([Roles a customer makes](permissions-and-roles.md#roles-a-customer-makes)). A members collection that the context
  ignores stays unmapped.
- **A composite key works.** Both tables use the resource's full key, with its [`[KeyPart]`](../composite-keys.md)
  parts under their own names. With `HasMembers`, call `HasKey` before `HasMembers`. A key set after `HasMembers` is
  refused where the mapping is read.
- **In GraphQL, name each resource's `MemberRole` yourself.** `MemberRole<TMemberId, TRoleId>` has no
  `[DisplayName]`, because two resources close it twice. HotChocolate names it after its type arguments, such as
  `MemberRoleOfStaffCodeAndNamedRole`. A type class with `descriptor.Name("FolderMemberRole")` gives it a name of yours
  ([Display names of the packages' classes](../graphql.md#display-names-of-the-packages-classes)). Its method
  `AppliesAt(moment)` is no field, because `MemberRole` is an entity.
