---
title: Recording changes
sidebar_label: Recording changes
---

# Recording changes

A module records the changes of its aggregates with `[Audited]` in the domain and `AddAudit` in the registration.
[Audit](overview.md) has the overview of the classes.

## Register a module

Each module that records its changes has an [outbox](../event-delivery.md) and calls `AddAudit` after `UseOutbox`.
`Keep<TEvent>()` also makes an entry of a domain event, here `ProjectReopened`:

**Projects.Infrastructure/ProjectsInfrastructure.cs**

```csharp
services.AddDDDToolkitEntityFramework(options => options.UseOutbox<ProjectsContext>(outbox => outbox.SendInProcess()));
services.AddAudit<ProjectsContext>(audit => audit.Keep<ProjectReopened>());
```

## Mark what the audit keeps

The save records the old and the new value of each property with `[Audited]`, for example the name of a project. The
aggregate root needs `[Audited]` too. These attributes add to `[Audited]`:

- `[Audited(NamesItem = true)]` marks the property that names a child entity, such as the seat of a project member.
- `[Mask]` on a property leaves the value out of the entry, for example a phone number.
- `[OfTenant]` marks the tenant of the record.

The class `Project` uses these attributes:

**Domain/Project.cs**

```csharp
[AggregateRoot<ProjectId>]
[Audited]
public sealed partial class Project
{
    [OfTenant] public TenantId TenantId { get; private set; }

    [Audited] public ProjectName Name { get; private set; }
    [Audited] public Period? Planning { get; private set; }
    [Audited] public CustomerId? Customer { get; private set; }
    [Audited, Mask] public string? ContactPhone { get; private set; }

    [Audited] public partial IReadOnlyList<ProjectMember> Members { get; }

    public string? Notes { get; private set; }   // gives no entry
}

[Entity<ProjectMemberId>]
public sealed partial class ProjectMember
{
    [Audited(NamesItem = true)] public SeatId Seat { get; private set; }
    [Audited] public ProjectRole Role { get; private set; }
}
```

- `[Audited]` on the class gives the actions `project.created`, `project.changed` and `project.deleted`. The class needs
  the attribute as soon as one of its properties has it. A save of a class without it throws an
  `InvalidOperationException`.
- `[Audited(Category = AuditCategory.Configuration)]` on the class sets the category. The categories are `Record`,
  `Access`, `Configuration` and `Security`.
- A value object gives one change per part that differs. A new end date of `Planning` gives a change of `Planning.To`.
- A list of values gives one change per element that was added or removed.
- A child entity is part of the entry of its root, with a path such as `Members.Role`. `ItemId` is the id of the
  child. `Item` is the value of the property with `NamesItem`, here the seat of the member.
- `[Mask]`, `[MaskEmail]`, `[Secret]` and `[PersonalData]` give a change with `Hidden = true` and no value.
- `[AuditScope]` marks the id of the record above, such as the project of an inspection. One query then reads the
  entries of all inspections of the project.

## Mark the properties of a base class

The template `[ClientAggregate<ClientId>]` of [Clients](../clients/overview.md) gives a client properties such as `Name`, `Code`
and `IsActive` from a base class of the package. The application cannot put an attribute on these properties. `Properties`
of `[Audited]` on the class names the properties of the base class:

**Domain/Client.cs**

```csharp
[ClientAggregate<ClientId>]
[Audited(Properties = [nameof(Client.Name), nameof(Client.Code), nameof(Client.IsActive), "Registration.LegalName"])]
public sealed partial class Client
{
    [OfTenant] public TenantId TenantId { get; private set; }

    [Audited] public int? PaymentDays { get; private set; }
}
```

- A dot names one part of a value object. `"Registration.LegalName"` keeps the legal name. A change of the VAT number
  gives no entry. The name `"Registration"` keeps every part.
- A property that the class declares keeps `[Audited]` on the property, such as `PaymentDays`.
- `[Mask]` and the other attributes for sensitive values on the base class still leave the value out of the entry.
- `Properties` takes the name of a property or a value object in the row of the aggregate root. For the name of another member,
  such as the list `Contacts`, the first save and `AuditedProperties.Of` throw an `InvalidOperationException`.

The diagram shows a client in this example. Purple: the class of the application; green: the properties that the audit keeps;
grey: the properties that give no entry.

```mermaid
flowchart LR
    client["<b>Client</b><br/><small>[Audited(Properties = ...)]</small>"]:::strong
    named["<b>Name, Code, IsActive</b><br/><small>of the template</small>"]:::good
    legal["<b>LegalName</b><br/><small>of Registration</small>"]:::good
    days["<b>PaymentDays</b><br/><small>of the application</small>"]:::good
    rest["<b>VatNumber, BillingAddress</b><br/><small>not named</small>"]:::muted
    client --> named
    client --> legal
    client --> days
    client -.-> rest
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

## Values for a screen

`AuditValue` has the value as text and a `Kind`, such as `Date`. The screen formats the value for the language of the
reader.

| `Kind` | Value | What the screen does |
|---|---|---|
| `Text` | `Quay wall` | Shows the text. |
| `Number` | `7.5` | Formats the number. |
| `Date` | `2027-02-01` | Formats the date. |
| `DateTime` | `2027-02-01T09:00:00.0000000Z` | Converts the moment to the time zone of the reader. |
| `Boolean` | `true` | Shows yes or no. |
| `Choice` | `InProgress` | Shows the label of the enum value. |
| `Reference` | the id, with `ReferenceType` `Seat` | Looks up the name. |

The application has a label for each path. `AuditedProperties.Of(context.Model)` lists the paths. In this test,
`labels` is the dictionary of the application with a label per path, and a property without a label fails the test:

```csharp
AuditedProperties.Of(context.Model).Should().OnlyContain(found => labels.ContainsKey(found.Subject + "." + found.Property));
```

## Record an action without a change

An export of a project changes no value, so the save has nothing to compare. `IAuditLog<TContext>.Record` adds an entry
for such an action. The `AuditSubject` names the type and the id of the record:

```csharp
audit.Record(new AuditSubject("Project", project.Id.Value), "project.exported", AuditCategory.Security);
await context.SaveChangesAsync(cancellationToken);
```

`audit` is an `IAuditLog<ProjectsContext>`. The next save of the context writes the entry.
