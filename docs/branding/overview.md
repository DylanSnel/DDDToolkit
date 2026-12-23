---
title: Branding
sidebar_label: Overview
slug: /branding
---

# Branding

Branding is a supporting domain of DTS Pro for the house style of a tenant or another owner. Branding keeps one row per owner
in the table `Branding`, with the colours that the owner set for the light and the dark theme. A colour that is missing keeps
the default colour of the application. For example, Harbor Works sets the primary colour of the light theme to `#7a1f3d`, and
every other colour stays the default.

## Scope of Branding

- **Theme colours.** The application declares an enum with the colours that an owner can change. The service checks and
  stores the colours of an owner.
- **Contrast.** `HexColor` calculates the contrast ratio of the Web Content Accessibility Guidelines 2 (WCAG 2) between
  two colours. The guidelines ask for 4.5 to 1 for normal text. A screen can show a warning with this ratio. The service
  accepts a colour with any contrast.
- **Mail colours.** `MailPalette` calculates the seven colours of a mail from three colours of the owner.
- **Logo slots.** `BrandImageSlots` holds which logo replaces a missing logo.

Branding stores no files. The application stores its logos, for example with one image slot of
[Storage](../storage/overview.md) per logo. Branding has no permissions. The application puts an access attribute
on its request, such as `[RequiresPermission(TenancyPermissions.SettingsManage)]`. The access check refuses a caller without
the permission. Branding references no other supporting domain.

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
- **`IBrandingService`** reads the branding of Harbor Works and sets its primary colour to `#7a1f3d`.
- **`MailPalette`** gives the band at the top of a mail of Harbor Works the colour `#7a1f3d`.
- **`BrandImageSlots`** gives the light logo of Harbor Works to a screen that asks for the empty slot of the dark logo.

## Detailed pages

- [Theme colours of an owner](colours.md) shows how to declare the class, register Branding and change the colours, and
  lists the errors.
- [Mail colours and logo slots](mail-colours-and-logos.md) shows `MailPalette` and `BrandImageSlots`.
