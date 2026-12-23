---
title: Theme colours of an owner
sidebar_label: Theme colours
slug: /branding/colours
---

# Theme colours of an owner

An application declares its branding class with the template, registers [Branding](overview.md), and changes the colours
through `IBrandingService`. A change raises an event. A refused change returns one of four errors. The examples use Harbor
Works.

## Declare the class and the colours

The template `[BrandingAggregate<TOwnerId, TColorSlot>]` declares the branding class. `TOwnerId` is the id of the owner, such
as `TenantId`. `TColorSlot` is an enum of the colours that an owner can change, such as `HarborColor.Primary`. The generator
writes the rest of the class.

**Domain/TenantBranding.cs**

```csharp
public enum HarborColor
{
    Primary,
    Accent,
    Text,
}

[BrandingAggregate<TenantId, HarborColor>]
public sealed partial class TenantBranding;
```

The owner is a tenant in this example. An application without tenants uses the id of another class.

The default colours stay in the user interface, for example as CSS variables. The page sets a variable for each colour
that the owner has. A new slot in the enum needs no migration, because the columns `Light` and `Dark` hold JSON. After
you remove a value from the enum, a read skips the stored colour of that value.

## Register Branding

`AddBranding` maps the table `Branding` in your context. With Tenancy, `ScopeToTenant` adds a query filter, so a query of
Harbor Works reads the branding of Harbor Works only. `AddBrandingEntityFramework` registers `IBrandingService` and the
repository. `AddBrandingDataLoaders` registers the DataLoader that reads the branding of several owners in one query.

**Infrastructure/HarborContext.cs**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.AddBranding(Database);
    modelBuilder.Entity<TenantBranding>().ScopeToTenant(branding => branding.Id);   // with Tenancy
}
```

**Program.cs**

```csharp
services.AddBrandingEntityFramework<HarborContext>();
services.AddBrandingDataLoaders();   // with the DataLoaders package
```

The generator writes `AddBranding` and `AddBrandingEntityFramework` for your class. On Postgres the columns `Light` and
`Dark` are `jsonb`. On another provider the columns are text. Add a migration to your context after this step, because the
package has no migrations.

In a module with one project per layer, reference `DylansTechStack.Pro.Branding.EntityFramework` from the infrastructure
project with `PrivateAssets="compile"`. The API project then compiles without Entity Framework.

## Read and change the colours

A `BrandColor<HarborColor>` is one slot with its `HexColor`, for example `HarborColor.Primary` with `#7a1f3d`. The command in
this example holds one list of these colours for the light theme and one list for the dark theme. The attribute
`[RequiresPermission]` lets the access check refuse a caller without the permission to manage the settings.

**Application/ChangeBrandColors.cs**

```csharp
[RequiresPermission(TenancyPermissions.SettingsManage)]
public sealed record ChangeBrandColorsCommand(IReadOnlyList<BrandColor<HarborColor>> Light, IReadOnlyList<BrandColor<HarborColor>> Dark)
    : IResultCommand<TenantBranding>;

public sealed class ChangeBrandColorsHandler(TenancyAccessManager tenancy, IBrandingService brandings)
    : IResultCommandHandler<ChangeBrandColorsCommand, TenantBranding>
{
    public async ValueTask<Result<TenantBranding>> Handle(ChangeBrandColorsCommand command, CancellationToken cancellationToken)
        => await brandings.ChangeColorsAsync(tenancy.CurrentTenant.Id, command.Light, command.Dark, cancellationToken);
}
```

- `ChangeColorsAsync(owner, light, dark)` replaces the colours of both themes. A slot that is missing in the list goes back
  to the default. Two empty lists reset both themes.
- The service stores a colour in lower case, so `#7A1F3D` becomes `#7a1f3d`.
- The service saves nothing and raises no event when the new colours equal the stored colours.
- `GetAsync(owner)` returns the branding of an owner. An owner without a row gets a branding without colours.
- `GetAsync(owners)` returns the branding per owner, in one query.
- `branding.LightColorOrNull(HarborColor.Primary)` returns the colour of one slot, or `null` for the default.
  `DarkColorOrNull` does the same for the dark theme.
- `IBrandingByOwnerDataLoader` reads the branding of each tenant in a list in one query.

With Tenancy and row level security (RLS), add two `[RowAccess]` rules. The first rule lets every seat read the branding
of its tenant. The second rule lets a seat with `TenancyPermissions.SettingsManage` create and change
the row. The Tenancy sample of the DTS Pro
repository (`Examples/Tenancy`) has both rules, `SeatsReadTheBrandingOfTheirTenant` and
`SettingsManagersChangeTheBranding`.

## The event

A change raises `BrandColorsChanged<TOwnerId, TColorSlot>` with the name `branding.colors-changed`. The event holds the
owner and the colours of both themes after the change. A module that sends mail can keep a copy of the colours from an
integration event that maps this event.

## The errors

| Code | When |
|---|---|
| `Branding.Color.Invalid` | The text is not `#` with six hexadecimal digits. |
| `Branding.Color.Slot-Unknown` | The slot is no value of the enum. |
| `Branding.Color.Slot-Duplicate` | One theme has two colours for the same slot. |
| `Branding.Colors.Changed` | Another request created the branding of the owner at the same moment. Read the colours again and repeat the change. |
