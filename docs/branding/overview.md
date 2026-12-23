---
title: Branding
sidebar_label: Overview
slug: /branding
---

# Branding

Branding is a supporting domain of DTS Pro for the house style of a tenant or another owner. It keeps one row per owner in
the table `Branding`, with the colours that the owner set for the light and the dark theme. A colour that is missing keeps
the default colour of the application. For example, Harbor Works sets the primary colour of the light theme to `#7a1f3d`, and
every other colour stays the default.

## Scope of Branding

- **Theme colours.** The application declares an enum with the colours that an owner can change. The service checks and
  stores them.
- **Contrast.** `HexColor` calculates the contrast ratio of the Web Content Accessibility Guidelines 2 (WCAG 2) between
  two colours. The guidelines ask for 4.5 to 1 for normal text. A screen can show a warning with this ratio. The service refuses no colour for its contrast.
- **Mail colours.** `MailPalette` calculates the seven colours of a mail from three colours of the owner.
- **Logo slots.** `BrandImageSlots` holds which logo replaces a missing logo.

Branding stores no files. The application stores its logos, for example with one image slot of
[Storage](../storage/overview.md) per logo. Branding also has no permissions of its own. The application puts
an access attribute on its request, such as `[RequiresPermission(TenancyPermissions.SettingsManage)]`, and the access check
refuses a caller without the permission. Branding references no other supporting domain.

## The packages

| Package | What it holds |
|---|---|
| `DylansTechStack.Pro.Branding.Abstractions` | `HexColor`, `BrandColor<TColorSlot>`, `MailPalette` and `BrandImageSlots<TImageSlot>`. A contracts project can reference this package. |
| `DylansTechStack.Pro.Branding` | The template `[BrandingAggregate<TOwnerId, TColorSlot>]`, `IBrandingService`, the event and the errors. |
| `DylansTechStack.Pro.Branding.EntityFramework` | The table `Branding`, the repository and the registration of the service. |
| `DylansTechStack.Pro.Branding.DataLoaders` | A GreenDonut DataLoader that reads the branding of several owners in one query. |

## How the pieces connect

The diagram shows the classes of Branding with the example of Harbor Works. Purple: the branding of an owner; grey: the
files, which Branding does not store.

```mermaid
classDiagram
    direction LR
    class TenantBranding {
        <<aggregate>>
        Id
        Light, Dark
    }
    class HarborColor {
        <<enumeration>>
        Primary, Accent, Text
    }
    class IBrandingService
    class MailPalette
    class BrandImageSlots
    class StoredFile
    IBrandingService --> TenantBranding : reads and changes
    TenantBranding --> HarborColor : one colour per slot
    MailPalette ..> TenantBranding : takes three colours
    BrandImageSlots ..> StoredFile : picks the logo
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    cssClass "TenantBranding" strong
    cssClass "StoredFile" muted
```

- **The branding** is the application's class, declared with the template. Its id is the id of the owner, so Harbor Works
  has one row or none.
- **A colour slot** is a value of an enum of the application, such as `HarborColor.Primary`. Both themes have every slot.
- **`IBrandingService`** reads the branding of an owner and changes the colours.
- **`MailPalette`** holds the colours of a mail as `#rrggbb`.
- **`BrandImageSlots`** picks the logo that a screen shows when a slot is empty.

## Declare the class and the colours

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

The first type argument is the id of the owner. The owner is a tenant in this example. An application without tenants uses
the id of another class.

The default colours stay in the user interface, for example as CSS variables. The page sets a variable for each colour
that the owner has. A new slot in the enum needs no migration, because the columns `Light` and `Dark` hold JSON. After
you remove a value from the enum, a read skips the stored colour of that value.

## Register Branding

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
- `GetAsync(owners)` returns the branding per owner, in one statement.
- `branding.LightColorOrNull(HarborColor.Primary)` returns the colour of one slot, or `null` for the default.
  `DarkColorOrNull` does the same for the dark theme.
- `IBrandingByOwnerDataLoader` reads the branding of each tenant in a list with one statement.

With Tenancy and row level security (RLS), add two `[RowAccess]` rules. The first rule lets every seat read the branding
of its tenant. The second rule lets a seat with `TenancyPermissions.SettingsManage` create and change
the row. The Tenancy sample has both
rules in `SeatsReadTheBrandingOfTheirTenant` and `SettingsManagersChangeTheBranding`.

## The event

A change raises `BrandColorsChanged<TOwnerId, TColorSlot>` with the name `branding.colors-changed`. The event holds the
owner and the colours of both themes after the change. A module that sends mail can keep a copy of the colours from an
integration event that maps this event.

## The colours of a mail

A mail client computes no CSS variable and no `color-mix`, so every colour of a mail is a `#rrggbb`. The application
declares a palette with its default colours, `HarborMail.Default` in this example:

**Application/HarborMail.cs**

```csharp
public static class HarborMail
{
    public static readonly MailPalette Default = new(
        Band: HexColor.Create("#1b1b2f"),
        BandInk: HexColor.White,
        Accent: HexColor.Create("#1f6feb"),
        OnAccent: HexColor.White,
        AccentSoft: HexColor.Create("#4c8bf0"),
        Text: HexColor.Create("#1b1b2f"),
        TextSoft: HexColor.Create("#5a5a6e"));
}
```

`With` returns this palette with the colours of the owner. The code that makes the mail calls `With` with the branding of
the tenant:

**Application/InvitationMail.cs**

```csharp
var palette = HarborMail.Default.With(
    primary: branding.LightColorOrNull(HarborColor.Primary),
    accent: branding.LightColorOrNull(HarborColor.Accent),
    text: branding.LightColorOrNull(HarborColor.Text));
```

| Colour of the owner | What `With` sets |
|---|---|
| `primary` | `Band`. `BandInk` is white or the text colour, the one with more contrast on the band. |
| `accent` | `Accent`, the button. `OnAccent` is white or the default text colour, the one with more contrast. `AccentSoft` is 88% of the accent mixed with white. |
| `text` | `Text`. `TextSoft` is 76% of the text colour mixed with white. |

A colour that is `null` keeps the default of the palette.

## Logos that replace a missing logo

The application declares its logo slots as an enum. A mark is the small square version of the logo.
`FallBack(slot, replacements)` lists the slots that replace an empty slot, in order. Harbor Works has a light and a dark
version of its logo and its mark:

**Domain/HarborImages.cs**

```csharp
public enum HarborImage
{
    Logo,
    LogoDark,
    Mark,
    MarkDark,
}

public static class HarborImages
{
    public static readonly BrandImageSlots<HarborImage> Slots = BrandImageSlots<HarborImage>.None
        .FallBack(HarborImage.LogoDark, HarborImage.Logo)
        .FallBack(HarborImage.MarkDark, HarborImage.Mark, HarborImage.LogoDark, HarborImage.Logo);
}
```

`HarborImages.Slots.ResolveOrNull(HarborImage.LogoDark, filled)` returns `Logo` when Harbor Works uploaded only
the light logo. The method returns `null` when the slot and all its replacements are empty. `filled` holds the slots with a stored file. The
replacements of a replacement do not count, so name every slot in the list.

## The errors

| Code | When |
|---|---|
| `Branding.Color.Invalid` | The text is not `#` with six hexadecimal digits. |
| `Branding.Color.Slot-Unknown` | The slot is no value of the enum. |
| `Branding.Color.Slot-Duplicate` | One theme has two colours for the same slot. |
| `Branding.Colors.Changed` | Another request created the branding of the owner at the same moment. Read the colours again and repeat the change. |
