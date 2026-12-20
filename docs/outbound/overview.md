---
title: Outbound check
sidebar_label: Overview
slug: /outbound
---

# Outbound check

The outbound check decides for each message that leaves the product where it goes. A message is a mail, a Slack
post, a webhook call or any other call to a recipient outside the host. The check reads the environment of the host from `IHostEnvironment`,
so a sandbox or a developer's machine never reaches a real customer.

The package is `DylansTechStack.Pro.Outbound`. Its namespace is `DTS.Outbound`. It depends on no supporting domain.
Communication uses it for every mail, and any other module that sends outside the product calls the same check.

## What the check does

- `IOutboundPolicy.DecideAsync(channel, recipient, tenant)` returns an `OutboundDecision` with one of four actions:
  `Send`, `Redirect`, `Capture` or `Drop`.
- `OutboundPolicy` is the default policy. An application with other rules registers its own `IOutboundPolicy`.
- `IOutboundAllowlist` says which recipients get their own message outside `Production`. The default reads the settings.
  An application can keep the allowlist in its own tables.
- `IOutboundSandbox` puts one tenant in sandbox mode, also in a production host.
- `IOutboundCapture` keeps a message that did not leave the host, such as in a virtual inbox that a sandbox shows.
  The application implements it. DTS Pro has no table for captured messages.

The diagram shows the path of one message (purple: the package; green: your application's code; grey: outside your
application).

```mermaid
flowchart LR
    sender["<b>Your module</b><br/><small>a mail, a Slack post</small>"]
    policy["<b>IOutboundPolicy</b><br/><small>Send, Redirect, Capture, Drop</small>"]
    allowlist["<b>IOutboundAllowlist</b><br/><small>settings or your tables</small>"]
    transport["<b>Your transport</b><br/><small>SMTP, Slack API</small>"]
    capture["<b>Your IOutboundCapture</b><br/><small>virtual inbox</small>"]
    recipient["<b>Recipient</b><br/><small>or catch-all</small>"]
    sender --> policy
    policy --> allowlist
    policy --> transport --> recipient
    policy --> capture
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class policy,allowlist strong
    class sender,transport,capture good
    class recipient muted
```

## Register the check

**Program.cs**

```csharp
builder.Services.AddOutbound(outbound => builder.Configuration.GetSection("Outbound").Bind(outbound));
```

`AddOutbound` registers `OutboundOptions` as a singleton, and the default `IOutboundPolicy` and `IOutboundAllowlist`
as scoped services. The defaults use `TryAdd`, so your own registration wins in any order. A second call configures
the same `OutboundOptions`. `AddCommunication` calls `AddOutbound()` too.

**appsettings.Development.json**

```json
{
  "Outbound": {
    "Allowlist": [ "@harborworks.test", "C0HARBORDEV" ],
    "CatchAll": { "Mail": "test@harborworks.test", "Slack": "C0TESTCHANNEL" }
  }
}
```

## Environments

The policy reads `IHostEnvironment.EnvironmentName`, which every .NET host registers. The host sets the name with
`ASPNETCORE_ENVIRONMENT` or `DOTNET_ENVIRONMENT`.

| Environment name | A message to a recipient on the allowlist | Any other message |
|---|---|---|
| `Production` | `Send` | `Send` |
| `Sandbox` (`SandboxEnvironment.Name`) | `Send` | `Capture`, or `Drop` when no `IOutboundCapture` is registered |
| Any other name, such as `Development` or `Staging` | `Send` | `Redirect` to the catch-all recipient of its channel, or `Drop` when the channel has none |

- A sandbox is a host where customers try the product with sample data. `IHostEnvironment.IsSandbox()` tells a
  module that it runs there.
- An on-premise installation runs as `Production`.
- The environment name also selects `appsettings.{name}.json`. A sandbox host reads `appsettings.Sandbox.json`.
- The default allowlist reads `OutboundOptions.Allowlist` in a development environment only. In `Production` and
  `Sandbox` it allows nobody, so the developers' addresses in the settings never reach a sandbox.
- `CatchAll` holds in a development environment only. A sandbox captures instead.

## Channels

`OutboundChannel` is a name. `OutboundChannel.Mail` is the channel of Communication. An application that sends
through another channel makes its own value, such as `new OutboundChannel("Slack")`. Two channels with the same name,
in any case, are equal.

The application's Slack transport asks the policy before it posts a message to a Slack channel.

**SlackNotifier.cs**

```csharp
var slack = new OutboundChannel("Slack");
var decision = await policy.DecideAsync(slack, "C0NORTHCOAST", tenantId.ToString(), cancellationToken);
switch (decision.Action)
{
    case OutboundAction.Send or OutboundAction.Redirect:
        await client.PostMessageAsync(decision.To!, text, cancellationToken);
        break;
    case OutboundAction.Capture:
        await capture.CaptureAsync(
            new CapturedMessage(slack, "C0NORTHCOAST", tenantId.ToString(), null, text, null, Secret: false),
            cancellationToken);
        break;
}
```

With the settings above, in a development environment a post to `C0NORTHCOAST` goes to `C0TESTCHANNEL`, and a post to
`C0HARBORDEV` goes to `C0HARBORDEV`.

## An allowlist in your own tables

A customer in a sandbox may want real mail at its own test addresses. Harbor Works enters `rhea@harborworks.test`
in its sandbox, and the invitation for Rhea arrives in her inbox. The application keeps these addresses per tenant
and registers its own `IOutboundAllowlist`.

**TestAddressAllowlist.cs**

```csharp
public sealed class TestAddressAllowlist(TestAddresses addresses) : IOutboundAllowlist
{
    public bool CanAllow => true;

    public async ValueTask<bool> AllowsAsync(
        OutboundChannel channel, string recipient, string? tenant, CancellationToken cancellationToken)
        => tenant is not null && await addresses.ContainsAsync(tenant, channel.Name, recipient, cancellationToken);
}
```

- `services.AddScoped<IOutboundAllowlist, TestAddressAllowlist>()` replaces the default.
- `CanAllow` tells the start-up checks of a module that a message can leave the host. Return `true` when the
  allowlist can allow anybody.
- Your allowlist decides in every environment except `Production`. Check `IHostEnvironment` yourself when it must
  allow less in a development environment.

## A tenant in sandbox mode

A production host can hold a tenant that only tries the product. Harbor Works makes a tenant "Training" in its
production host. A mail from Training must not reach a real person. The application keeps a sandbox flag on its
tenant and registers its own `IOutboundSandbox`.

**SandboxTenants.cs**

```csharp
public sealed class SandboxTenants(TenantFlags flags) : IOutboundSandbox
{
    public ValueTask<bool> IsSandboxAsync(string tenant, CancellationToken cancellationToken)
        => flags.IsSandboxAsync(tenant, cancellationToken);
}
```

- `services.AddScoped<IOutboundSandbox, SandboxTenants>()` registers it.
- The default policy asks `IsSandboxAsync` for every message with a tenant. A message of a tenant in sandbox mode
  follows the rule of `Sandbox` in every environment, also in `Production`.
- A message of any other tenant, and a message without a tenant, follows the environment of the host.
- The application decides who may switch the flag. Let only an operator switch it, so a tenant cannot turn its own
  sandbox off.

## A virtual inbox

A sandbox captures every message to a recipient outside the allowlist. The customer sees in the sandbox what the
product would have sent. The application implements `IOutboundCapture`, for example with a table per tenant and a
page that lists it.

`CapturedMessage` holds the channel, the recipient, the tenant, the subject, the text, the HTML and the flag `Secret`.
A secret message, such as an invitation with a token, has no text and no HTML. The sending module leaves the body
out, so the virtual inbox never stores the token. Communication does this for an `OutgoingMail` with `Secret = true`.

Without a registered `IOutboundCapture`, the default policy drops the message.

## Your own policy

An application with other rules registers its own `IOutboundPolicy` as a scoped service. An example is a policy that
reads a sandbox flag per tenant from the tenant's row. `DecideAsync` gets the tenant id as text for that purpose.
`CanSend(channel)` must return `true` when any message on the channel can leave the host, because a module such as
Communication checks its transport at start-up with it.
