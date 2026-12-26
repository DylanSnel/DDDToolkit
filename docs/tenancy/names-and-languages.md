---
title: "Tenancy: names and languages"
sidebar_label: Names and languages
---

# Tenancy: names and languages

This page covers how a screen turns a module's ids into names, how a seat is shown, and how refusals and role names
reach a reader in the reader's language. Read it when you build screens over Tenancy, or offer more than one
language. The words are defined in the [overview](overview.md).

## Names

Tenancy stores the name of each unit and each role. It stores no name for a seat. You choose how a seat is shown
([How a seat is shown](#how-a-seat-is-shown)). A screen reads names through the **reads of the services**. Each
service reads its own aggregate and returns your classes. The reference lists them under
[Seats](reference/services.md#seats), [Roles](reference/services.md#roles) and
[Organization](reference/services.md#organization).

| Method | Returns |
|---|---|
| `SeatService.WhoAmIAsync()` | The calling seat's `SeatOverview`. It holds your seat object with its placements and grants, your tenant object and its name, the path of each placement's unit, your role objects that the grants name, and every permission the seat holds now with the units it reaches. |
| `SeatService.OverviewAsync(seat)` | The same overview for any seat of the tenant ([Another seat's overview](#another-seats-overview)). It takes your seat object or its id. |
| `SeatService.ListAsync()` | The seats the caller can read, as objects of your seat class with every field, in id order. |
| `RoleService.ListAsync()` | The tenant's roles, as objects of your role class, active roles first and then by name. `RoleService.ManagesAccess(role)` returns whether a role manages access. |
| `OrganizationService.ListUnitsAsync()` | The units the caller is placed at and every unit below them, as objects of your unit class with path and depth (`UnitInTree`). System work gets every unit. |
| `SeatService.ByIdAsync(ids)`, `RoleService.ByIdAsync(ids)` | The seats or roles among the ids, in the same form as the lists. |
| `OrganizationService.UnitsByIdAsync(ids)` | Each unit among the ids, with its name, path and depth (`NamedUnit`) and no other field. |

A path runs from the root down, joined with ` / `, for example `Harbor Works / North / North Coast`.

- **Who may call.** Every caller that works in the tenant may call these reads: a seat of the tenant, or system
  work in the tenant. The reads check no permission. A caller that is nobody is refused with the code that says
  why, such as `Tenancy.NotSeated`. System work outside any tenant gets an `InvalidOperationException`.
- **Which seats.** The seat methods return the seats the caller can read. By default that is every seat of the
  tenant. On Postgres a [read rule of yours](postgres.md#default-read-policies-for-seats-and-invitations) can narrow
  this.
- **The by-id methods return more units than `ListUnitsAsync`.** They return any role or unit of the caller's tenant.
  `ListUnitsAsync` returns only the units the caller is placed under. In the sample, Vic is placed at North Inland
  and is on the crew of Pier 7 at North Coast. `ListUnitsAsync` leaves North Coast out for Vic, and
  `UnitsByIdAsync` still returns its name and path. A seat that a
  [restrictive rule](postgres.md#restrictive-rules) keeps out of the organization also reads unit
  names this way.
- **Unknown ids.** The by-id methods leave out an id of another tenant and an id that belongs to nothing. The result
  does not say which of the two an id was.
- **Limit.** One call takes at most `MostIds` (200) different ids, the same constant on each service. More ids give
  `Tenancy.Ids-TooMany`, a 400 with the argument `Max`. The service checks the caller first, so nobody learns the
  limit before their own refusal.
- **Cost.** Each call runs a fixed number of statements, whatever the number of ids. Seats take one statement,
  roles one, and units two. On Postgres, `UnitsByIdAsync` for a seat is one function call.
- **Untracked seats.** The seats come with their placements and grants, and no context tracks them. A change you
  make to one of them is never saved, by that call or by a later save in the same unit of work.
- **Another seat's grants.** Only the Postgres policies narrow which grants of another seat come back
  ([Who reads which grants](postgres.md#who-reads-which-grants)). On another database, or without row level security
  (RLS), a listed seat comes with all its grants. Select a list's seats into a shape that every member may see.

A page turns a module's ids into names. The page asks each owner only for the ids that the page has no name for
yet. The purple band is the sample's call for Tenancy's names:

```mermaid
sequenceDiagram
    participant Page as Page
    participant Projects as Projects API
    participant Names as Names on the page
    participant Tenancy as Tenancy's services

    Page->>Projects: GET /projects
    Projects-->>Page: projects with unitId,<br/>seatId and roleId
    Page->>Names: names for these ids
    rect rgba(91, 46, 201, 0.14)
        Names->>Tenancy: POST /tenancy/directory<br/>unknown seat and unit ids
        Tenancy-->>Names: seats as you select them,<br/>unit paths
    end
    Names->>Projects: GET /project-roles
    Projects-->>Names: crew role names
    Names-->>Page: one name per id
```

A screen keeps names only while it shows them. The sample's UI requests the names again at every page load. So a
renamed seat shows its new name at the next load, and no name of one tenant shows in another tenant.

The sample's directory routes are a `POST`, because 200 ids do not fit in a request line. The code behind a route
calls the service like this:

```csharp
public sealed class ProjectScreen(SeatService seats)
{
    public async Task<Result<IReadOnlyDictionary<SeatId, string>>> NamesOfAsync(IReadOnlyCollection<SeatId> ids, CancellationToken cancellationToken)
        => (await seats.ByIdAsync(ids, cancellationToken))
            .Map<IReadOnlyDictionary<SeatId, string>>(found => found.ToDictionary(seat => seat.Id, seat => seat.DisplayName));
}
```

### How a seat is shown

No access rule reads a seat's name. Tenancy identifies a person only by the verified identity in the person's
token. So you decide how a person is shown. There are three ways, and you can mix them:

| Way | Where the name is stored | When to choose it |
|---|---|---|
| A field on your seat class (the default) | Your seat class, one value per tenant. | The same person may have a different name in each tenant, like a job title. |
| The user's name | The identity provider, such as Supabase Auth's `user_metadata`. The caller's name is a claim in the caller's token. Another person's name comes from the provider, looked up by the seat's identity. | One name in every tenant, kept by the person. Use it for display only, because a user can edit their own `user_metadata`. |
| A profile table | A table of yours with one row per person, found by the seat's identity. | One name in every tenant, kept by your application. Read it once for the identities a page shows. |

The default way, shortened from the sample:

```csharp
[SeatAggregate<SeatId>]
public sealed partial class Seat
{
    public string DisplayName { get; private set; } = string.Empty;

    public void Rename(string? displayName)
    {
        var name = displayName?.Trim() ?? string.Empty;
        DisplayName = name.Length is > 0 and <= 200 ? name : throw new InvalidError("shop.seat.name", "A seat's name is 1 to 200 characters.").ToException();
    }
}

// Set the name where the seat is made: at provisioning, when a seat is added, and when an invitation is accepted.
new TenantToProvision(slug, name, shape, name, identity, ConfigureFirstSeat: seat => seat.Rename("Ada"));
var leo = await seats.AddAsync(identity, cancellationToken, configure: seat => seat.Rename("Leo"));
var accepted = await invitations.AcceptAsync(command.Token, verifiedAddress, cancellationToken, configure: seat => seat.Rename(command.DisplayName));

// SeatService returns your seat class, so the name is on every seat it returns.
Result<IReadOnlyList<Seat>> listed = await seats.ListAsync(cancellationToken);
```

- Each callback runs before anything is saved. When your rule refuses the name, nothing is saved, and an invitation
  stays open.
- Renaming is a command of yours, under your rule. In the sample's `RenameSeat`, a seat renames itself, and a seat
  with `tenancy.seats.manage` for the whole tenant renames any seat.
- Tenancy returns objects of your seat class with every field. `SeatService` does this, and so does
  `TenantSelection.SeatsOfAsync<TSeat>(user)`, which returns the person's seats in every tenant for a tenant
  picker. A screen shows the name with no extra query.
- The identity is the subject of the token, such as the Supabase user id. It is marked `[PersonalData]`, so a GraphQL
  type leaves it out unless your type lists it. No response of the sample includes the identity.
- `SeatAdded` carries the identity, so a module of yours can act for the person when a seat is added. For example, an
  accounts module opens the person's account once, on the first seat in any tenant. The other seat events carry only
  ids.

The next diagram shows what each seat method checks before it reads, so you know when a screen gets a refusal and
when it gets an empty list. Purple: the methods. Green: the seats are read. Red: a refusal. Grey: an empty list.

```mermaid
flowchart LR
    lists["<b>ListAsync</b><br/><b>ByIdAsync</b><br/><b>OverviewAsync</b>"]
    me["<b>WhoAmIAsync</b>"]
    picker["<b>SeatsOfAsync</b><br/><small>tenant picker</small>"]
    inTenant{"Works in<br/>the tenant?"}
    isSeat{"Is a seat?"}
    seated{"Seated<br/>token role?"}
    refused["<b>Refused</b><br/><small>the caller's code</small>"]
    none["<b>No seats</b><br/><small>empty list</small>"]
    read["<b>Seats read</b><br/><small>your seat class, untracked</small>"]
    notFound["<b>Tenancy.Seat.NotFound</b><br/><small>a seat the caller cannot read</small>"]
    select["<b>Your Select</b><br/><small>the fields you show</small>"]
    lists --> inTenant
    me --> isSeat
    picker --> seated
    inTenant -- no --> refused
    isSeat -- no --> refused
    seated -- no --> none
    inTenant -- yes --> read
    isSeat -- yes --> read
    seated -- yes --> read
    read -- "OverviewAsync" --> notFound
    read --> select
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class lists,me,picker strong
    class read good
    class refused,notFound bad
    class none muted
```

- The picker reads across tenants, before the person picks one. It returns the fields of your seat class.
  Placements and grants belong to their tenant, and a database that keeps tenants apart leaves them out of the
  picker's answer.
- In an overview, `UnitOf(id)` returns the path of a placement's unit, and `RoleOf(id)` returns the role a grant
  names. `RoleOf` returns `null` for a role that your filter on the role class hides. The grant still belongs to the
  seat.

**Who reads and changes your fields on the seat**

- On Postgres every seat of the tenant reads every seat row, your columns included. The person a row is for reads
  that row too. Put a field that fewer members may see in a table of yours, under a read rule of yours.
- A seat may change its own row. A seat that manages seats or grants anywhere in the tenant may change any seat's
  row. The database guards Tenancy's columns on a seat. Your columns need a column rule of yours, for example for
  who may change a name ([What the database guards on a seat](postgres.md#who-may-change-a-seats-columns)).
  The sample's rule is `NameChangesByTheSeatOrWithTheSeatsPermission`.

### Another seat's overview

`SeatService.OverviewAsync(seat)` returns, for any seat of the tenant, what `WhoAmIAsync` returns for the caller. The
overview is as of the moment `AsOf`. Use it for a page about one person, such as the page an administrator opens
before changing someone's roles.

- **Your request decides who may call.** `OverviewAsync` itself requires only a seat of the tenant or system work in
  it. The sample's `SeatGrants` requires `tenancy.seats.manage` for the whole tenant. With a unit, it requires
  `tenancy.seats.manage` at that unit, and returns the roles held there. To let unit managers see the people of
  their units, require `[InTenant]` and let the read rules decide the rest.
- **The read rules decide what comes back.** On Postgres every member reads a seat and its placements, unless your
  seat read rule says otherwise. A member reads the seat's grants only where the member
  [may read them](postgres.md#who-reads-which-grants). That is at and below the units where the member manages
  grants, seats or units, or everywhere for a member that manages roles for the whole tenant.
- **Without policies, your request is the only rule.** On another database, or without RLS, every caller who may
  call sees every grant. There, `[InTenant]` shows every member the access of every other member.
- A seat the caller does not read gives `Tenancy.Seat.NotFound` (404). The seat may belong to another tenant, may
  not exist, or may be left out by your read rule. The refusal does not say which.
- The overview works out the permissions from the grants it read. A permission counts when the seat is active, the
  role is active, the permission is live, and the grant applies at `AsOf`. A suspended seat holds no permission. A
  role that your role-class filter hides still gives its permissions.
- The overview costs what `WhoAmIAsync` costs, and tracks nothing.

<details>
<summary>The sample's request and handler, shortened</summary>

```csharp
// Seat managers for the whole tenant read a person's roles at every unit. Seat managers at a unit read the roles held there.
public sealed record SeatGrants(SeatId Seat, OrganizationUnitId? At = null) : IQuery<IReadOnlyList<SeatGrant>>, ITenantsRequest
{
    AccessRequirement IRequireAccess.RequiredAccess => At is { } unit
        ? TenancyAccess.AtUnit(TenancyPermissions.SeatsManage, unit)
        : TenancyAccess.AtTenant(TenancyPermissions.SeatsManage);
}

public sealed class SeatGrantsHandler(ITenancyReads reads) : IQueryHandler<SeatGrants, IReadOnlyList<SeatGrant>>
{
    public async ValueTask<IReadOnlyList<SeatGrant>> Handle(SeatGrants query, CancellationToken cancellationToken)
    {
        // Calls the service in a separate scope. The service refuses a seat the caller does not read.
        var overview = await reads.AskAsync((SeatService seats) => seats.OverviewAsync(query.Seat, cancellationToken));

        // One row per grant, at the unit asked about or at every unit. Row uses overview.UnitOf(unit).Path,
        // overview.RoleOf(role)?.Name and grant.AppliesAt(overview.AsOf).
        return [.. overview.Seat.Placements
            .Where(placement => query.At is not { } unit || placement.UnitId == unit)
            .SelectMany(placement => placement.Grants.Select(grant => Row(overview, placement, grant)))];
    }
}
```

The sample's routes are `GET /tenancy/seats/{seatId}/grants`, with `?unit=` for one unit, and the GraphQL field
`seatGrants(seatId:)`.

</details>

## Languages

- **Tenancy stores no language.** A tenant's working language and a person's reading language are fields on your
  tenant and seat classes.
- **The package ships English and Dutch texts** for its refusals and for the name of its default administrators'
  role.

### Refusals in English and Dutch

Every code in `TenancyRefusals` has an English text and a Dutch text. Add the package's resource, `TenancyFailures`,
to the localizer. Each refusal then reaches its reader in the reader's language ([Localization](../localization.md)):

```csharp
services.AddLocalization();
services.AddDDDToolkitLocalization(options => options.AddResource<TenancyFailures>());
```

- **The Dutch texts never address the reader.** Dutch has a familiar and a formal "you", and the application makes
  that choice. So each text states what is the case or what is needed: "Hiervoor is het recht tenancy.seats.manage
  nodig."
- **For another tone**, or to call a tenant an organization, add a resx of yours with the keys you phrase
  differently. Add it before `TenancyFailures`, in every language you support. Each source falls back to its own
  neutral file first. So a key that is only in your neutral resx gives Dutch readers your English text.
- **For a third language**, do the same with every `tenancy.*` key.
- **Form fields.** A refusal of the kind "invalid" about one input names that input in its `Field` argument, in the
  services' word (`name`, `until`, `ids` …). A form shows the text under that input. An API that uses another
  name for the input maps the word. [TenancyRefusals](reference/refusals.md#tenancyrefusals) in the reference lists
  each code's field. `Tenancy.Tenant.Required` names no field, because the tenant is named next to the command, in
  a header or the address.

### Roles in the tenant's language

The catalogue declares each starter role once, with one name and one description. A tenant's roles are
copies of the starter roles. To give a Dutch tenant Dutch role names, implement `IStarterRoleTexts` over your resources and
register it:

```csharp
public sealed class ShopStarterRoleTexts(IStringLocalizer<ShopStarterRoles> texts) : IStarterRoleTexts
{
    public (string Name, string Description)? For(StarterRole starterRole, CultureInfo culture)
    {
        using (CultureScope.Use(culture))
        {
            var name = texts[starterRole.Key + ".name"];
            return name.ResourceNotFound ? null : (name.Value, texts[starterRole.Key + ".description"].Value);
        }
    }
}

services.AddSingleton<IStarterRoleTexts, ShopStarterRoleTexts>();
```

- The services call `For` each time they make a role from a starter role, with the language you pass:
  - `TenantToProvision.Language` at provisioning. Keep the same language on your tenant class in `ConfigureTenant`
    ([How your classes add behaviour](your-module.md#how-your-classes-add-behaviour)).
  - The `language` argument of `TenantService.ChangeShapeAsync`, when a change of shape copies the starter roles
    the tenant lacks.
- The role gets the catalogue's texts when no language is passed, when no `IStarterRoleTexts` is registered, or when
  `For` returns `null`.
- The texts are chosen once. After that the role belongs to the tenant and can be renamed like any role. A tenant
  that changes language keeps its role names. A role that
  [follows its starter role](roles-and-permissions.md#starter-roles-after-provisioning) follows only the starter role's
  permissions.
- A translated name is checked like any role name. A blank or too long name gives `Tenancy.Name-Invalid`. A name
  that another role of the tenant has, ignoring case, gives `Tenancy.Role.Name-Taken`. A flat tenant that turns
  hierarchical gets the hierarchical starter roles next to the roles it has. So give every starter role a distinct
  name in every language.

**The default administrators' role** ([The administrators' starter role](roles-and-permissions.md#the-administrators-starter-role))
uses the package's texts. Tenancy adds this role when you declare no administrators' starter role.

- The role is named Administrator in English and Beheerder in Dutch. A language the package does not ship gets the
  English name. A tenant without a language gets Administrator.
- Your `IStarterRoleTexts` is asked first, with the starter role key `administrator`.
- While `TenancyCatalogue.Build` adds the default role, it refuses a starter role of yours named Administrator or
  Beheerder. `Build` does not see the names your `IStarterRoleTexts` returns. So Beheerder from your texts collides at
  provisioning, like any two starter roles with the same name.
