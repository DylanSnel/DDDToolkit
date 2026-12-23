---
title: Mail colours and logo slots
sidebar_label: Mail colours and logos
slug: /branding/mail-colours-and-logos
---

# Mail colours and logo slots

Two classes of [Branding](overview.md) help a mail and a screen show the house style of an owner. `MailPalette`
calculates the colours of a mail. `BrandImageSlots` picks the logo when a slot is empty.

## The colours of a mail

A mail client computes no CSS variable and no `color-mix`, so every colour of a mail is a `#rrggbb`. A
`MailPalette` has seven colours:

- `Band` is the band at the top of the mail. `BandInk` is the text on the band, such as the name Harbor Works.
- `Accent` is the button. `OnAccent` is the text on the button. `AccentSoft` is the button in a mail client with a dark
  theme.
- `Text` is the text of the mail. `TextSoft` is the text with less weight, such as a footnote.

The application declares a palette with its default colours, `HarborMail.Default` in this example:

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
the light logo. The method returns `null` when the slot and all its replacements are empty. `filled`
holds the slots with a stored file. The replacements of a replacement do not count, so name every slot in the list.
