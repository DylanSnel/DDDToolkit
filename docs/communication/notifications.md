---
title: Notifications
sidebar_label: Notifications
slug: /communication/notifications
---

# Notifications

Notifications are the second part of Communication. A notification is a message to one person in the application,
such as "Rhea accepted your invitation". The person sees it in the notification list. The package can also send it as
a mail, a push message or a message on a channel of your own, such as Slack, at once or in a daily, weekly or Own week
overview mail.

The classes are in `DylansTechStack.Pro.Communication`. The Entity Framework mapping, the repositories and the
registration are in `DylansTechStack.Pro.Communication.EntityFramework`.

## The pieces

The diagram shows the classes of one person (purple: the classes your application declares; green: the package's own
classes; grey: what your application implements).

```mermaid
classDiagram
    direction LR
    class Notification
    class Delivery
    class DeliveryAttempt
    class NotificationSettings
    class NotificationPreference
    class DigestSlot
    class Digest
    class PushSubscription
    class UnsubscribeToken
    class MailOptOut
    Notification --> Delivery : one per channel
    Delivery --> DeliveryAttempt : many attempts
    Delivery --> Digest : waits for at most one
    NotificationSettings --> NotificationPreference : one per type and channel
    NotificationSettings --> DigestSlot : many places
    class Notification:::strong
    class Delivery:::strong
    class NotificationSettings:::strong
    class Digest:::strong
    class DeliveryAttempt:::good
    class NotificationPreference:::good
    class DigestSlot:::good
    class PushSubscription:::good
    class UnsubscribeToken:::good
    class MailOptOut:::good
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
```

- The **catalogue** lists the notification types and their groups in code. A type has a key (`invitations.accepted`),
  a group, a class (`Decision`, `Action` or `Information`) and the channels it goes out on.
- A **notification** belongs to one recipient and one type. Its state is `Published` (unread), `Read`, `Dismissed`,
  `Superseded` or `Suppressed`.
- A **delivery** sends one notification on one channel. A failed attempt waits 2 to the power of the attempt number in
  minutes, at most 60. After 5 attempts the delivery is `Failed`.
- The **settings** of a person hold a preference for each type and channel the person changed, the times of the
  overview mails and the places of Own week.
- A **digest** is one overview mail. It collects the mail of a person that waits for the same moment.
- A **push subscription** belongs to one install of the app. An **unsubscribe token** is behind the link in the footer
  of a mail. A **mail opt-out** stops the mail of one type, or of every type, to one address.

## Declare the classes

Your application declares four classes with the package's attributes. The generator derives each from the package's
base class and writes `NotificationService`, `DeliverySender`, `AddNotifications()` for the model and
`AddNotifications<TContext>()` for the services into the project. Harbor Works sends notifications to its seats.

**Notifications/Notices.cs**

```csharp
[NotificationAggregate<NoticeId, SeatId>]
public sealed partial class Notice
{
    [OfTenant] public TenantId TenantId { get; private set; }
}

[DeliveryAggregate<NoticeDeliveryId>]
public sealed partial class NoticeDelivery
{
    [OfTenant] public TenantId TenantId { get; private set; }
}

[NotificationSettingsAggregate<NoticeSettingsId, SeatId>]
public sealed partial class NoticeSettings
{
    [OfTenant] public TenantId TenantId { get; private set; }
}

[DigestAggregate<NoticeDigestId, SeatId>]
public sealed partial class NoticeDigest
{
    [OfTenant] public TenantId TenantId { get; private set; }
}
```

Your `ICommunicationFields` implementation fills `TenantId` on each new row. The package does not know Tenancy.

## Write the catalogue

**Notifications/HarborNotifications.cs**

```csharp
public static class HarborNotifications
{
    public static NotificationCatalogue Catalogue { get; } = new(
        groups:
        [
            new NotificationGroup("people", 10),
            new NotificationGroup("reports", 20) { DefaultMail = DeliveryChoice.Daily },
        ],
        types:
        [
            new NotificationType("invitations.accepted", "people", NotificationClass.Information),
            new NotificationType("reports.approval", "reports", NotificationClass.Decision),
            new NotificationType("reports.ready", "reports", NotificationClass.Information)
            {
                Channels = [OutboundChannel.Mail, OutboundChannel.Push],
            },
            new NotificationType("account.password-changed", "people", NotificationClass.Information)
            {
                Transactional = true,
            },
        ]);
}
```

- `Channels` lists the channels besides the notification list. The default is mail.
- `DefaultChannels` lists the channels a person without a preference gets. The default is every channel of `Channels`.
- `DefaultMail` of a group sends the mail of its types in an overview for a person without a preference. Tove gets
  `reports.ready` in her daily overview until she changes it.
- A `Decision` always goes out on mail at once. A person cannot switch it off or move it to an overview.
- A `Transactional` type, such as a changed password, always goes out at once, has no unsubscribe link and ignores
  opt-outs.

## Register the services

**Program.cs**

```csharp
builder.Services.AddCommunication(mail => mail.From = "noreply@harbor.example");
builder.Services.AddNotifications<HarborContext>(options => options.Catalogue = HarborNotifications.Catalogue);
builder.Services.AddScoped<IMailTransport, SmtpMailTransport>();
builder.Services.AddScoped<INotificationRecipients<SeatId>, SeatRecipients>();
builder.Services.AddScoped<INotificationComposer<Notice>, NoticeTexts>();
```

Your context calls `modelBuilder.AddNotifications()` in `OnModelCreating`. The mapping writes these tables:
`Notifications`, `Deliveries`, `DeliveryAttempts`, `NotificationSettings`, `NotificationPreferences`, `DigestSlots`,
`Digests`, `MailOptOuts`, `UnsubscribeTokens` and `PushSubscriptions`.

Your application implements these interfaces:

| Interface | What it does | Required |
|---|---|---|
| `INotificationRecipients<TRecipientId>` | Returns the language, the time zone, the tenant and the destination of each channel of a recipient. | Yes |
| `INotificationComposer<TNotification>` | Renders the title and the text of a notification, and of an overview mail in `ComposeDigestAsync`. | Yes |
| `IMailTransport` | Sends a mail. | For mail |
| `IPushTransport` | Sends a push message, for example with Web Push and VAPID keys. | For push |
| `INotificationTransport` | Sends on a channel of your own, such as Slack. | For that channel |
| `INotificationGate<TRecipientId>` | Refuses a type for a recipient, such as a module the tenant did not buy. | No |
| `ICommunicationFields<...>` | Fills your own fields, such as `TenantId`, on new rows. | No |
| `IDeliveryWorkScope<TDelivery, TDigest>` | Begins the worker's work in your access model. | With row level security |

## Publish a notification

Your handler publishes after the work it reports. `PublishAsync` writes the notifications and their deliveries in one
save.

**Invitations/AcceptInvitation.cs**

```csharp
await notifications.PublishAsync(
    new NotificationToPublish<SeatId>("invitations.accepted", [invitation.InvitedBy])
    {
        Actor = rhea,
        Subject = new NotificationSubject("invitation", invitation.Id.Value),
        Facts = new Dictionary<string, string> { ["name"] = "Rhea" },
    },
    cancellationToken);
```

- The type decides the channels. A preference of the recipient can switch a channel on or off, or move the mail to an
  overview.
- The actor gets no notification, unless the type sets `NotifiesActor`.
- A `DedupeKey` supersedes the listed notification of the recipient with the same key.
- `RetractAsync(subject, typeKeys, reasonKey, keep, by)` supersedes the notifications about a subject when the work is
  done, such as an approval that Leo already gave. Their deliveries that have not gone out are cancelled.

## The notification list

`ListAsync(recipient, page)` returns a page of the listed notifications, newest first. `CountUnreadAsync` returns the
number of unread ones. `MarkReadAsync`, `MarkReadBeforeAsync` and `DismissAsync` change them. Each method takes the
recipient and finds only the recipient's own notifications.

## The delivery worker

The delivery worker is a hosted service. Every `PollInterval` (10 seconds by default) it reads at most `BatchSize`
(50) due deliveries and due overviews, and sends each in a scope of its own.

- A claim saves the delivery with its version, so two hosts never send the same attempt.
- The worker asks the [outbound check](../outbound/overview.md) for every message. A sandbox captures the message.
- A notification that left the list before its delivery went out cancels the delivery.
- The error that a delivery keeps never holds the address of the recipient.

An application with row level security registers `IDeliveryWorkScope`. It begins `BeginSystemBypassingRowAccess()`
for the read of the due rows and `BeginSystemIn(tenant, scope: "communication")` for each send.

## Preferences

`SetPreferenceAsync(recipient, typeKey, channel, choice)` stores a `DeliveryChoice`:

| Choice | What happens |
|---|---|
| `DeliveryChoice.Immediate` | The notification goes out on the channel when it is published. |
| `DeliveryChoice.Daily` | The mail waits for the daily overview. |
| `DeliveryChoice.Weekly` | The mail waits for the weekly overview. |
| `DeliveryChoice.Off` | The notification stays in the notification list only. |

An overview is mail only. A change also moves the mail that waits for an overview. Off cancels it, another window takes
it along, and at once leaves it in its overview.

## Overview mails

A mail that waits for an overview is a delivery with the status `Batched`. One open overview exists for each person and
window. At its moment the worker counts its notifications again. A notification that is read or no longer listed drops
out, and an overview with nothing left is cancelled. The worker renders one mail with `ComposeDigestAsync`.

- The settings hold `DailyAt` (07:00 by default) and `WeeklyDay` (Monday by default). `SetDigestScheduleAsync`
  changes them and moves the open overviews.
- The times are whole quarter hours, such as 07:00 or 07:15. `SetDigestScheduleAsync` refuses 07:10 with
  `communication.not-a-quarter-hour`.
- The moments are wall-clock times in `NotificationRecipient.TimeZone`. Rhea in Amsterdam keeps 07:00 after the switch
  to summer time.
- The unsubscribe link of an overview switches the mail of each type in it off, as preferences of the person.

## Own week

Own week is a grid of 7 days by 3 dayparts: morning (07:00), midday (12:30) and end of the day (17:00). Leo switches it
on with `SetOwnWeekAsync` and places `reports.ready` on Monday and Wednesday morning with `SetWeekPlacesAsync`.

- A mail of a type in the daily or weekly overview then waits for the next place of its type.
- Two types with the same moment share one overview mail.
- A type without places takes every morning when its preference is daily, and the morning of `WeeklyDay` when it is
  weekly.
- `SetDaypartTimesAsync` changes the three times. The morning comes before midday, and midday before the end of the day.
- Switching Own week off keeps the places. The waiting mail moves to the daily or weekly overview.

## Unsubscribe and push

- The worker makes an unsubscribe token for each mail of a type that the person may switch off, and passes it to the
  composer as `UnsubscribeToken`. Your page calls `UnsubscribeAsync(token, everyType)`. The token table stores only a
  SHA-256 hash of the token.
- `RegisterPushSubscriptionAsync(owner, endpoint, p256dh, auth)` registers an install each time the app opens. A
  subscription is live for 21 days after its last registration. A push service that answers 404 or 410 deletes it.
