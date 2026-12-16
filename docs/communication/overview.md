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
- `OutboundPolicy` decides for each message whether it goes to its recipient, to the catch-all recipient of its
  channel or nowhere. The
  policy reads the kind of the environment: `Live`, `Sandbox` or `Development`. `MailService` calls the policy for
  every mail. A transport of the application for another channel, such as Slack or Microsoft Teams, calls the same
  policy.
- The application sends the mail with its own transport. The package has the interface `IMailTransport` and no
  implementation, so it adds no SMTP library or mail provider to your application.

The diagram shows the path of one mail (purple: the package; green: your application's code; grey: the provider outside your application).

```mermaid
flowchart LR
    handler["<b>Your handler</b><br/><small>OutgoingMail</small>"]
    service["<b>MailService</b><br/><small>asks OutboundPolicy</small>"]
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
builder.Services.AddCommunication(
    outbound =>
    {
        outbound.Kind = builder.Configuration.GetValue("Environment:Kind", EnvironmentKind.Development);
        builder.Configuration.GetSection("Communication:Outbound").Bind(outbound);
    },
    mail => builder.Configuration.GetSection("Communication:Mail").Bind(mail));
builder.Services.AddSingleton<IMailTransport, SmtpMailTransport>();
```

`AddCommunication` registers `OutboundPolicy` and the options as singletons, and `MailService` as a scoped service.
The order of the two calls does not matter. Without the callbacks the kind is `Development` with an empty allowlist,
and no mail leaves the host.

**appsettings.Development.json**

```json
{
  "Environment": { "Kind": "Development" },
  "Communication": {
    "Outbound": {
      "Allowlist": [ "@harborworks.test" ],
      "CatchAll": { "Mail": "test@harborworks.test" }
    },
    "Mail": { "From": "app@harborworks.test" }
  }
}
```

## Kinds of environment

The setting `Environment:Kind` names the kind of the environment. `OutboundPolicy.Decide(channel, recipient, tenant)`
returns an `OutboundDecision` with the action `Send`, `Redirect` or `Drop` and the address that gets the message.

| Kind | Where a mail to `leo@example.test` goes | Needs |
|---|---|---|
| `Development` (default) | To `leo@example.test` when the address is on `Allowlist`. Otherwise to `CatchAll:Mail`, with the subject `[leo@example.test] Welcome`. Without `CatchAll:Mail` nowhere. | `From` and a transport, when a mail can leave the host |
| `Sandbox` | To `CatchAll:Mail`, also for an address on `Allowlist`. Without `CatchAll:Mail` nowhere. | `From` and a transport, when `CatchAll:Mail` is set |
| `Live` | To `leo@example.test`. | `From`, a transport |

- An entry on `Allowlist` that starts with `@` allows every recipient that ends with it. `@harborworks.test` allows
  `ada@harborworks.test` and `rhea@harborworks.test`. Any other entry allows one recipient. The comparison ignores
  case. The allowlist holds for every channel.
- A sandbox is an environment where customers try the product with sample data. No message from a sandbox reaches a
  real recipient.
- An on-premise installation is of the kind `Live`.
- The `tenant` argument carries the id of the sending tenant as text. The policy does not read it yet. A later
  version can read the kind of the tenant from it. `OutgoingMail.Tenant` passes it for a mail.

Use `Development` without an allowlist in tests, `Development` with an allowlist and a catch-all address on a test
environment, `Sandbox` for a customer sandbox, and `Live` in production.

## Other channels

`OutboundChannel` is a name. `OutboundChannel.Mail` is the channel of `MailService`. An application that sends
through another channel makes its own value, such as `new OutboundChannel("Slack")`. Two channels with the same name,
in any case, are equal.

The application's Slack transport asks the policy before it posts a message to a Slack channel.

**SlackNotifier.cs**

```csharp
var slack = new OutboundChannel("Slack");
var decision = policy.Decide(slack, "C0NORTHCOAST", tenant: tenantId.ToString());
if (decision.To is { } channelId)
{
    await client.PostMessageAsync(channelId, text, cancellationToken);
}
```

`OutboundOptions.CatchAll` holds one catch-all recipient per channel name. A channel without an entry drops a message
that may not reach its recipient. Only the entry for `Mail` must be a mail address.

**appsettings.Development.json**

```json
{
  "Communication": {
    "Outbound": {
      "Allowlist": [ "@harborworks.test", "C0HARBORDEV" ],
      "CatchAll": { "Mail": "test@harborworks.test", "Slack": "C0TESTCHANNEL" }
    }
  }
}
```

In this example a post to `C0NORTHCOAST` goes to `C0TESTCHANNEL`, and a post to `C0HARBORDEV` goes to `C0HARBORDEV`.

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
- `OutboundPolicy` decides the address before the transport gets the mail. When the policy redirects, the mail of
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
- `Action` is the decision of `OutboundPolicy`: `Send`, `Redirect` or `Drop`.
- `RedirectedTo` is `CatchAll:Mail` when the policy redirected the mail, and `null` otherwise.

`SendAsync` catches the exception of a failing transport. It writes a warning with the subject to the log and
returns `Delivered: false`. The log names no address. A cancelled `cancellationToken` throws
`OperationCanceledException`.

## Start-up checks

- `AddCommunication` throws `InvalidOperationException` when `CatchAll:Mail` is set and is no valid address.
- `AddCommunication` throws `InvalidOperationException` when a mail can leave the host and `From` is no valid
  address. A mail can leave the host when the kind is `Live`, when `CatchAll:Mail` is set, or when the kind is
  `Development` and `Allowlist` has an entry.
- At start-up, a hosted service stops the host when a mail can leave the host and no `IMailTransport` is registered.
  Without this check, every mail would return `Delivered: false`.
