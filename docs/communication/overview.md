---
title: Communication
sidebar_label: Overview
slug: /communication
---

# Communication

Communication is a package for the messages that an application sends to people. This page covers the first part,
which sends one mail. [Notifications](notifications.md) covers the notification list, the preferences per person,
push messages and the overview mails.

The package is `DylansTechStack.Pro.Communication`. Its namespace is `DTS.Communication`. It depends on no other
supporting domain, so an application without Tenancy can use it. It uses the [outbound check](../outbound/overview.md)
(`DylansTechStack.Pro.Outbound`) for every mail.

## What the mail part does

- `MailService` sends one mail and returns a `MailOutcome`. The service writes no row.
- `MailService` asks `IOutboundPolicy` where each mail goes: to its address (`Send`), to `CatchAll:Mail`
  (`Redirect`), to the application's virtual inbox (`Capture`) or nowhere (`Drop`).
- A mail with `Secret = true`, such as an invitation link, reaches the virtual inbox without its text and HTML.
- The application sends the mail with its own transport. The package has the interface `IMailTransport` and no
  implementation, so it adds no SMTP library or mail provider to your application.

The diagram shows the path of one mail (purple: the package; green: your application's code; grey: the provider outside your application).

```mermaid
flowchart LR
    handler["<b>Your handler</b><br/><small>OutgoingMail</small>"]
    service["<b>MailService</b><br/><small>asks IOutboundPolicy</small>"]
    transport["<b>Your IMailTransport</b><br/><small>RoutedMail</small>"]
    provider["<b>Mail provider</b><br/><small>SMTP or HTTP API</small>"]
    handler --> service --> transport --> provider
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class service strong
    class handler,transport good
    class provider muted
```

## Register the module

**Program.cs**

```csharp
builder.Services.AddOutbound(outbound => builder.Configuration.GetSection("Outbound").Bind(outbound));
builder.Services.AddCommunication(mail => builder.Configuration.GetSection("Communication:Mail").Bind(mail));
builder.Services.AddSingleton<IMailTransport, SmtpMailTransport>();
```

`AddCommunication` registers `MailService` as a scoped service and `MailOptions` as a singleton. It calls
`AddOutbound()` too. The order of the calls does not matter. Without settings a development host has an empty
allowlist, and no mail leaves the host. The [outbound check](../outbound/overview.md) describes the environments, the
allowlist and the virtual inbox.

**appsettings.Development.json**

```json
{
  "Outbound": {
    "Allowlist": [ "@harborworks.test" ],
    "CatchAll": { "Mail": "test@harborworks.test" }
  },
  "Communication": {
    "Mail": { "From": "app@harborworks.test" }
  }
}
```

## Write a transport

`IMailTransport` has one method. `SendAsync` gets a `RoutedMail` with the sender, the routed address, the subject,
the text and the optional HTML. The transport throws when the provider does not accept the mail.

**SmtpMailTransport.cs**

```csharp
public sealed class SmtpMailTransport(SmtpSettings settings) : IMailTransport
{
    public async Task SendAsync(RoutedMail mail, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(settings.Host, settings.Port);
        using var message = new MailMessage(mail.From, mail.To, mail.Subject, mail.Html ?? mail.Text)
        {
            IsBodyHtml = mail.Html is not null,
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
```

The example uses `System.Net.Mail`. A transport for a provider's HTTP API, or one with MailKit, has the same shape.
When more than one `IMailTransport` is registered, `MailService` uses the last one.

## A mail provider per tenant

An application can let each tenant set up its own mail server or provider. DTS Pro needs no extra interface for
this. The application registers its transport as scoped, and the transport reads the tenant of the scope.

**TenantMailTransport.cs**

```csharp
public sealed class TenantMailTransport(
    CurrentTenant tenant, TenantMailSettings settings, SmtpMailTransport fallback) : IMailTransport
{
    public async Task SendAsync(RoutedMail mail, CancellationToken cancellationToken)
    {
        var own = await settings.FindAsync(tenant.IdOrNull, cancellationToken);
        if (own is null)
        {
            await fallback.SendAsync(mail, cancellationToken);
            return;
        }

        await own.Transport.SendAsync(mail with { From = own.From }, cancellationToken);
    }
}
```

- `services.AddScoped<IMailTransport, TenantMailTransport>()` registers the transport per scope.
- A tenant without settings, such as South Bay, sends through the application's server with `MailOptions.From`.
- A tenant with settings, such as North, sends through its own provider with its own sender in `From`.
- `IOutboundPolicy` decides the address before the transport gets the mail. When the policy redirects, the mail of
  North also goes to `CatchAll:Mail`.
- The application stores the provider settings and their secrets. DTS Pro has no table for them.

## Send a mail

Ada invites Leo to Harbor Works. The handler sends the mail and reads the outcome.

**InviteSeat.cs**

```csharp
var outcome = await mail.SendAsync(
    new OutgoingMail("leo@example.test", "Welcome to Harbor Works", "Open " + link + " to accept."),
    cancellationToken);

if (!outcome.Delivered)
{
    // Show the link to Ada. Ada can pass it on by another channel.
}
```

`MailOutcome` has three properties:

- `Delivered` is `true` when the transport accepted the mail.
- `Delivered` is also `true` when the virtual inbox kept the mail.
- `Action` is the decision of `IOutboundPolicy`: `Send`, `Redirect`, `Capture` or `Drop`.
- `RedirectedTo` is `CatchAll:Mail` when the policy redirected the mail, and `null` otherwise.

`SendAsync` catches the exception of a failing transport. It writes a warning with the subject to the log and
returns `Delivered: false`. The log names no address. A cancelled `cancellationToken` throws
`OperationCanceledException`.

## Subject tag and headers

`MailOptions` and `OutgoingMail` set what a mail carries besides its text:

- `MailOptions.SubjectTag` goes in front of every subject, such as `[STAGING]`. Line breaks become spaces, and the tag
  is cut at `MaxSubjectTagLength` (40).
- `MailOptions.RedirectPrefix` writes the original address in front of the subject of a redirected mail. The default
  writes `[leo@other.test] `.
- `OutgoingMail.SubjectMarker` goes in front of the tag, such as `[TEST]` for the mail of a test tenant.
- `OutgoingMail.Headers` passes headers to the transport, such as `List-Unsubscribe`. A redirected mail drops every
  `List-Unsubscribe` header, because the address in the header belongs to the original recipient.
- `OutgoingMail.Language` is the language of the mail. `RedirectPrefix` gets it, so the prefix can read
  `[voor leo@other.test] ` in Dutch.

A mail with all three markers has this subject:

```text
[TEST] [STAGING] [leo@other.test] You are invited
```

The delivery worker sets `List-Unsubscribe` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click` (RFC 8058) on
every notification mail with an unsubscribe token, when `CommunicationOptions.OneClickUnsubscribeUrl` returns the
address of the token.

## Start-up checks

- `AddCommunication` throws `InvalidOperationException` when `From` is set and is no valid address.
- At start-up, a hosted service asks `IOutboundPolicy.CanSend(OutboundChannel.Mail)` whether a mail can leave the
  host. When a mail can, the service stops the host if no `IMailTransport` is registered or `From` is no valid
  address. Without this check, every mail would return `Delivered: false`.
