---
title: "Tenancy: licences for outside seats"
sidebar_label: Licences for outside seats
---

# Tenancy: licences for outside seats

An application can sell seats to people from outside the organization. A **licence** on the seat limits what the roles of the
person give. Each permission has a class of action. A licence allows a set of classes. System work of the application changes the
licence of a seat. The access check applies the licence in C# and on Postgres.

[Kinds of seat](your-module.md#kinds-of-seat) explains the kinds inside and outside the organization.

## An example with a free and a paid seat

Mira works for a client of Harbor Works and has a guest's seat. Mira is on the project HQ refit with the role Client contact.
The role gives `projects.view`. Ada adds `projects.close` to the role. The permission `projects.close` has the class `Approve`,
because Mira accepts the work by closing the project. The licence `free` allows only the class `View`. The licence `paid` also allows
the class `Approve`.

The diagram shows what Mira holds on HQ refit with each licence. The role gives both permissions. Purple is the licence, green is a
permission that Mira holds, and red is a permission that the licence refuses.

```mermaid
flowchart LR
    free["<b>free</b><br/><small>View</small>"] --> view["<b>projects.view</b><br/><small>View</small>"]
    free -. refused .-> close["<b>projects.close</b><br/><small>Approve</small>"]
    paid["<b>paid</b><br/><small>View, Approve</small>"] --> view2["<b>projects.view</b><br/><small>View</small>"]
    paid --> close2["<b>projects.close</b><br/><small>Approve</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class free,paid strong
    class view,view2,close2 good
    class close bad
```

A licence gives no permission. Mira needs the role and the licence to close HQ refit.

## The class of action of a permission

The module sets `Action` in the `[On<T>]` attribute of a permission. `PermissionAction` has four classes:

| Class | For a permission that |
|---|---|
| `View` | reads |
| `Approve` | approves or signs the work of others |
| `Work` | makes or changes the work |
| `Manage` | manages the resource, its members or its settings |

```csharp
[On<Project>(EveryMember = true, Action = PermissionAction.View, Kinds = [SeatKinds.InOrganization, HarborSeatKinds.Guest])]
public const string View = "projects.view";

[On<Project>(Action = PermissionAction.Approve, Kinds = [SeatKinds.InOrganization, HarborSeatKinds.Guest])]
public const string Close = "projects.close";
```

- Only a permission that lists a kind with licences in `Kinds` needs a class. The other permissions can leave `Action` out.
- The generator copies `Action` into the catalogue. A `Permission` record that you write by hand takes `Action:` too.

## The licences of a kind

The application lists the licences in its catalogue:

```csharp
public static ApplicationCatalogue Application { get; } = new(
    SeatKinds: HarborSeatKinds.All,
    SeatLicences:
    [
        new(HarborSeatKinds.Guest, "free", [], IsDefault: true),
        new(HarborSeatKinds.Guest, "paid", [PermissionAction.Approve]),
    ]);
```

- Every licence allows the class `View`.
- A seat without a stored licence has the default licence of its kind. A seat whose stored licence is no longer in the catalogue
  has the default licence too.
- A kind without licences has no limit. `SeatLicences` is empty by default.
- Only a kind outside the organization can have licences.

The host refuses to start when:

- a kind with licences has no default licence, or has more than one;
- a licence names a kind that the application does not declare, or a kind inside the organization;
- two licences of a kind have the same name;
- a permission lists a kind with licences in `Kinds` and has no class;
- a permission with `EveryMember` lists a kind with licences and has another class than `View`.

## Changing a licence

The application changes the licence as system work, for example after it receives a payment:

```csharp
using var scope = access.BeginSystemIn(tenant);
(await seats.ChangeLicenceAsync(mira, "paid", cancellationToken)).ThrowIfFailure();
```

- `ChangeLicenceAsync` writes the column `Licence` of one row of `Seats`. It writes no row of a role, a grant or a member.
- Mira's next request uses the new licence.
- The seat raises `SeatLicenceChanged` with the old and the new name. An invoice module can handle the event.
- A seat that calls `ChangeLicenceAsync` gets the refusal `Access.SystemOnly`, also with every permission of the tenant.
- A licence that the catalogue does not have for the kind of the seat gives `Tenancy.Seat.Licence-Unknown`.
- A licence has no end date. The application writes `free` when a paid period ends.

An operator can also change a licence, with a command marked `[Operator]`. The sample has `ChangeSeatLicenceCommand`. The command
also needs the operator permission `platform.tenants.manage`.

## Refusal when the licence does not allow a permission

The access manager of Membership returns `Tenancy.Seat.Licence-Required` when the caller would hold the permission with another
licence. The arguments are `Permission` and `Licence`. A screen can use the arguments to offer a paid seat. A caller whose role does not give the
permission gets `Membership.NotPermitted`.

## Reading the licence of a seat

- `Seat.Licence` holds the stored name, or `null` for the default licence. `catalogue.LicenceOf(kind, licence)` returns the
  licence that applies.
- `CurrentTenant.SeatLicenceIn(catalogue)` returns the licence that applies to the seat of the caller. The method returns `null` for a
  seat of a kind without licences and for system work.
- `HoldersAsync` of Membership returns only the people whose licence allows the permission.
- An operator in a [support session](../support-access/using-support-access.md) has the licence of the seat that gave the consent.

## The licence on Postgres

The export writes the licences into the function `tenancy.licence_allows(permission)` in the access file. The functions that
a policy on a resource calls, such as `projects_where_i_hold('projects.close')`, call `licence_allows` at most twice per statement.
`projects_where_i_hold` calls `licence_allows` once for the units and the roles above the project. `projects_as_member_with` calls
`licence_allows` once for the member rows. The number of calls to `licence_allows` stays the same for any number of projects.

- On a database with 5,000 resources of 20 members each, the query for the resources where the caller holds a permission took
  7.3 ms with licences and 6.5 ms without. With 16 callers at the same time, the query took 31.3 ms and 27.5 ms.
- A trigger on `Seats` refuses a statement of a signed-in caller that writes the column `Licence`.
- The host compares `licence_allows` with the catalogue at start-up. Export the access file after a change of `SeatLicences` or
  of a class.

## Adding licences to an existing application

1. Add an EF Core migration for the column `Seats.Licence`. The migration leaves the column empty, so every stored seat has the
   default licence.
2. Set `Action` on each permission that lists the kind.
3. Add `SeatLicences` to the catalogue.
4. Export the access files of Tenancy and of each module with members.
