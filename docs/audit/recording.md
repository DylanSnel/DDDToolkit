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

`[Audited]` on a property tells the save to record the old and the new value, for example the name of a project. The
aggregate root needs `[Audited]` too. These attributes add to it:

- `[Audited(NamesItem = true)]` marks the property that names a child entity, such as the seat of a project member.
- `[Mask]` on a property leaves the value out of the entry, for example a phone number.
- `[OfTenant]` marks the tenant of the record.

The project below has all of them:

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
- `[AuditScope]` marks the id of the record above, such as the project of a visit. One query then reads the entries of all
  visits of the project.

## Values for a screen

A screen shows a date in another way than an amount. `AuditValue` has the value as text and a `Kind`. The screen formats the value for the language of the reader.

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
