---
title: Communication
sidebar_label: Overview
slug: /communication
---

# Communication

Communication is a package for the messages that an application sends to people. The first part of the package
sends one mail. Notifications in the application, preferences per person, push messages and digests follow in later
versions.

The package is `DylansTechStack.Pro.Communication`. Its namespace is `DTS.Communication`. It depends on no other
supporting domain, so an application without Tenancy can use it.

## What the mail part does

- `MailService` sends one mail and returns a `MailOutcome`. The service writes no row, so a mail with a secret, such
  as an invitation link, is not stored.
- `MailOptions.Mode` says where a mail goes. The three modes are `Drop`, `CatchAll` and `Live`.
- The application sends the mail with its own transport. The package has the interface `IMailTransport` and no
  implementation, so it adds no SMTP library or mail provider to your application.

The diagram shows the path of one mail (purple: the package; green: your application's code; grey: the provider outside your application).

```mermaid
flowchart LR
    handler["<b>Your handler</b><br/><small>OutgoingMail</small>"]
    service["<b>MailService</b><br/><small>routes the address</small>"]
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
builder.Services.AddCommunication(mail => builder.Configuration.GetSection("Communication:Mail").Bind(mail));
builder.Services.AddSingleton<IMailTransport, SmtpMailTransport>();
```

`AddCommunication` registers `MailService` as a scoped service and the options as a singleton. The order of the two
calls does not matter. Without the callback the mode is `Drop`.

**appsettings.Development.json**

```json
{
  "Communication": {
    "Mail": {
      "Mode": "CatchAll",
      "From": "app@harborworks.test",
      "Allowlist": [ "@harborworks.test" ],
      "CatchAllAddress": "test@harborworks.test"
    }
  }
}
```

## Modes

| Mode | Where a mail to `leo@example.test` goes | Needs |
|---|---|---|
| `Drop` (default) | Nowhere. `SendAsync` returns `Delivered: false` and calls no transport. | Nothing |
| `CatchAll` | To `CatchAllAddress`, with the subject `[leo@example.test] Welcome`. A mail to an address on `Allowlist` goes to that address. | `From`, `CatchAllAddress`, a transport |
| `Live` | To `leo@example.test`. | `From`, a transport |

An entry on `Allowlist` that starts with `@` allows a domain. `@harborworks.test` allows `ada@harborworks.test` and
`rhea@harborworks.test`. The comparison ignores case.

Use `Drop` in tests, `CatchAll` on a test environment with real addresses, and `Live` in production.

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
- `MailOptions.Mode` applies to the whole host. In `CatchAll` the mail of North also goes to the catch-all address.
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
- `Mode` is the mode of the send.
- `RedirectedTo` is the catch-all address when `CatchAll` redirected the mail, and `null` otherwise.

`SendAsync` catches the exception of a failing transport. It writes a warning with the subject to the log and
returns `Delivered: false`. The log names no address. A cancelled `cancellationToken` throws
`OperationCanceledException`.

## Start-up checks

- `AddCommunication` throws `InvalidOperationException` when `From` is no valid address, or when the mode is
  `CatchAll` and `CatchAllAddress` is no valid address. `Drop` needs neither.
- At start-up, a hosted service stops the host when the mode is not `Drop` and no `IMailTransport` is registered.
  Without this check, every mail would return `Delivered: false`.
