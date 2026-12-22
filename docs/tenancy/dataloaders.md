---
title: "DataLoaders for GraphQL"
sidebar_label: DataLoaders
---

# DataLoaders for GraphQL

`DTS.Tenancy.DataLoaders` (package `DylansTechStack.Pro.Tenancy.DataLoaders`) holds GreenDonut DataLoaders over
Tenancy's services. A GraphQL resolver that reads a seat, a role or a unit reads it through a DataLoader. One request
that asks for the same seat in ten places then reads the seat once. The package is separate from `DTS.Tenancy`, so an
application with plain HTTP routes takes no GreenDonut dependency.

## The DataLoaders

Each DataLoader reads through a Tenancy service, so the service's checks hold. Each batch runs in a service scope of
its own and rents its own database context.

| DataLoader | Key | Value | Reads through |
|---|---|---|---|
| `SeatByIdDataLoader` | seat id | `Result<Seat>` | `SeatService.ByIdAsync`, one query per 200 ids |
| `SeatOverviewByIdDataLoader` | seat id | `Result<SeatService.SeatOverview>` | `SeatService.OverviewAsync`, one call per id |
| `SeatsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<Seat>>` | `SeatService.ListAsync` |
| `RoleByIdDataLoader` | role id | `Result<Role>` | `RoleService.ByIdAsync`, one query per 200 ids |
| `RolesByTenantDataLoader` | tenant id | `Result<IReadOnlyList<Role>>` | `RoleService.ListAsync` |
| `RoleHolderCountByIdDataLoader` | role id | `int` | `RoleService.HolderCountsAsync`, one `GROUP BY` per 200 ids |
| `UnitByIdDataLoader` | unit id | `Result<NamedUnit<UnitId>>` | `OrganizationService.UnitsByIdAsync`, one query per 200 ids |
| `UnitsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<OrganizationService.UnitInTree>>` | `OrganizationService.ListUnitsAsync` |
| `AllUnitsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<OrganizationService.UnitInTree>>` | `OrganizationService.ListAllUnitsAsync` |
| `OpenInvitationsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<Invitation>>` | `InvitationService.ListOpenAsync` |
| `AllInvitationsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<Invitation>>` | `InvitationService.ListAsync(includeClosed: true)` |
| `TenantDomainsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<TenantDomain>>` | `TenantDomainService.ListAsync` |
| `PendingJoinRequestsByTenantDataLoader` | tenant id | `Result<IReadOnlyList<JoinRequest>>` | `JoinService.ListPendingAsync` |

The invitation DataLoaders exist only in a module that declares an invitation class. The domain DataLoader exists only
in a module that declares a domain class. The join request DataLoader exists only in a module that declares a join
request class.

## What each key gets

- A DataLoader by id fills every key. A seat that the caller does not read gets the refusal `Tenancy.Seat.NotFound`,
  a role `Tenancy.Role.NotFound` and a unit `Tenancy.Unit.NotFound`. `SeatOverviewByIdDataLoader` stores the
  refusal of `OverviewAsync` for that id.
- A DataLoader by tenant reads the list of the current tenant once per batch. The key of the current tenant gets the
  list. Another tenant's id gets `Tenancy.Tenant.Mismatch`. Work outside a tenant gets `Tenancy.Tenant.Required`. Put
  `[ForTenant]` on the tenant member of the query, so the access check refuses another tenant before the handler runs.
- `RoleHolderCountByIdDataLoader` counts 0 for a role without holders and for a role that the caller does not read.

Read a DataLoader of `Result` values with `LoadRequiredAsync`. `LoadAsync` returns `default(Result<T>)` for a key that
a loader did not fill, and [DDD00122](../diagnostics.md#ddd00122) reports it.

**Application/Seats/GetSeat/GetSeat.cs**

```csharp
[InTenant]
public sealed record GetSeatQuery(SeatId Seat) : IResultQuery<Seat>, ITenancyRequest;

public sealed class GetSeatHandler(ISeatByIdDataLoader seats) : IResultQueryHandler<GetSeatQuery, Seat>
{
    public async ValueTask<Result<Seat>> Handle(GetSeatQuery query, CancellationToken cancellationToken)
        => await seats.LoadRequiredAsync(query.Seat, cancellationToken);
}
```

## Where the classes come from

The application references the package in the module's application project. The domain project that declares the
classes does not reference it. The generator writes each DataLoader into the application project, closed over the
classes of the domain project, and named as the package's class is without its type parameters. The projects above
the application project see the classes there.

The generator also writes the registrations into that project. Call the registrations after `AddTenancy`, `AddTenancyInvitations`,
`AddTenancyDomains` and `AddTenancyJoinRequests`, which register the services that the DataLoaders read through:

**Application/TenancyApplication.cs**

```csharp
services.AddTenancyDataLoaders();
services.AddTenancyInvitationDataLoaders();
services.AddTenancyDomainDataLoaders();
services.AddTenancyJoinRequestDataLoaders();
```

Each registration adds its DataLoaders per request scope, with GreenDonut's `AddDataLoader`.

## The interface of each DataLoader

Each DataLoader has an interface over the same classes, such as `ISeatByIdDataLoader<...>` beside
`SeatByIdDataLoader<...>`. The generator writes a `global using` alias of the interface into the same project:
`ISeatByIdDataLoader`. The alias keeps the `I`, because the class has the name without it. A handler takes the
interface, as a handler takes the interface that HotChocolate's generator writes for a `[DataLoader]` method. A test
can then hand the handler a fake loader.

The registrations register each interface to the DataLoader of the same scope, so `ISeatByIdDataLoader` and
`SeatByIdDataLoader` give one instance per request.
