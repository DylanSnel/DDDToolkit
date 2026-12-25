---
title: Publishing work
sidebar_label: Publishing work
---

# Publishing work

Each module puts its open work on the list with the integration event `WorkItemChangedV1`. The module that stores the list
references no module that publishes. [Worklist](overview.md) has the overview of the classes.

## Assign work to a person or a role

`WorkAssignment<TPersonId, TRoleId>` is a value for the aggregate that is the work. The package
`DylansTechStack.Pro.Worklist.Abstractions` has it, and a domain project references that package. Entity Framework maps the
value as a complex type:

```csharp
var assignment = WorkAssignment<SeatId, RoleId>.ToRole(inspectors);
Result<WorkAssignment<SeatId, RoleId>> claimed = assignment.Claim(rhea, clock.GetUtcNow());
```

| Member | What it does |
|---|---|
| `ToPerson(person)` | The work is for one person. |
| `ToRole(role)` | The work is for everybody with the role. |
| `Claim(person, at)` | The person does the work of the role. A second claim by the same person changes nothing. |
| `Release()` | The work is for everybody with the role again. |
| `MoveToRole(role)` | The work goes to another role. The person who claimed the work keeps it. |
| `Holder` | The person who does the work, or `null` while nobody claimed the work of a role. |

- `Claim` returns `Worklist.Assignment.AlreadyClaimed` when another person claimed the work.
- `Release` returns `Worklist.Assignment.NotClaimed` when nobody claimed the work.
- Both methods return `Worklist.Assignment.NotShared` for work of one person.
- `WorkAssignment` holds no list of the holders of a role. The command checks that the caller holds the role before it calls `Claim`.

## Publish the state of the work

The module publishes the event after each change of the work: a new title, another person, another deadline or the end of the
work. The mapping class is an [`IOutboundIntegrationEvent`](../integration-events.md) class. The sample of DTS Pro puts an
open project without planned days on the list of its owner. The class uses these types:

- `IPlanningEvent` is an interface of the module with the id of the project and the tenant. One method handles every event
  with this interface.
- `WorkItemKey` has the type and the id of the work, such as `projects.planning` and the id of Quay wall. The module chooses
  the type. Do not change the type after the first release, because the stored rows hold the type.
- `WorkItemContent` has what the list shows, such as the title and the last day.

**Projects.Infrastructure/IntegrationEvents/PublishPlanningWork.cs**

```csharp
internal sealed class PublishPlanningWork(ProjectsContext context, TenancyAccessManager tenancy, TimeProvider clock)
    : IOutboundIntegrationEvent<ProjectOpened, IPlanningEvent, WorkItemChangedV1>,
      IOutboundIntegrationEvent<ProjectPlanned, IPlanningEvent, WorkItemChangedV1>,
      IOutboundIntegrationEvent<ProjectRenamed, IPlanningEvent, WorkItemChangedV1>,
      IOutboundIntegrationEvent<OwnerChanged, IPlanningEvent, WorkItemChangedV1>,
      IOutboundIntegrationEvent<ProjectClosed, IPlanningEvent, WorkItemChangedV1>,
      IOutboundIntegrationEvent<ProjectReopened, IPlanningEvent, WorkItemChangedV1>
{
    public async ValueTask<WorkItemChangedV1?> CreateAsync(IPlanningEvent changed, CancellationToken cancellationToken)
    {
        var asOf = clock.GetUtcNow();
        using var scope = tenancy.BeginSystemIn(changed.TenantId, scope: ProjectMembership.Scope);
        var project = await context.Projects.AsNoTracking().AsSingleQuery()
            .SingleOrDefaultAsync(row => row.Id == changed.ProjectId, cancellationToken);

        var work = new WorkItemKey(ProjectWork.PlanningType, changed.ProjectId.Value);
        if (project is not { State: ProjectState.Open, Planned: null })
        {
            return WorkItemChangedV1.Removed(work, asOf) with { TenantId = changed.TenantId.Value };
        }

        var owner = project.Crew.Single(member => member.MemberId == project.OwnerSeatId);
        var content = new WorkItemContent(project.Name, "open", CreatedAt: owner.StartsAt)
        {
            Subtitle = project.Number,
            Scope = new WorkItemKey(ProjectWork.ScopeType, project.Id.Value),
        };
        return new WorkItemChangedV1(work, asOf, [project.OwnerSeatId.Value], content)
        {
            TenantId = changed.TenantId.Value,
        };
    }
}
```

- `Persons` has every person who has the work on the list. For work of a role, the module fills in every holder of the
  role until one person claims the work. After the claim, the module chooses whether the other holders keep the
  row. `Holder` shows who does the work.
- `CreatedAt` is the moment from which the person has the work. The example has no last day, so the class sets no `DueOn` and no
  `OverdueAt`.
- `ProjectWork` in the contracts project of Projects has the two constants. `PlanningType` is `projects.planning`, and
  `ScopeType` is `Project`. The module Worklist reads `ScopeType` to return the project of a row.
- `WorkItemChangedV1.Removed` makes the event without persons.
- `Instructions` on `WorkItemContent` holds the text with what the person must do, in at most 4000 characters.
- `asOf` is the moment before the read. The store ignores an event with an earlier `AsOf` than the last stored event of the
  same work, so a late delivery does not bring back an old state.

## Publish several pieces of work after one change

A module with work for a role also publishes the state when a person gets or loses the role. Every open piece of work for that
role then has other persons. The outbox turns one domain event into one message per contract, so the module puts all that work
in `WorkItemsChangedV1`. In the example, `ProjectRoleTaken` is the domain event of a person who loses a role on a project.
`WorkOfProjects` is a class of the module that makes a `WorkItemChangedV1` for each open piece of work of the project.

**Projects.Infrastructure/IntegrationEvents/PublishWorkOfRole.cs**

```csharp
internal sealed class PublishWorkOfRole(WorkOfProjects work)
    : IOutboundIntegrationEvent<ProjectRoleTaken, WorkItemsChangedV1>
{
    public async ValueTask<WorkItemsChangedV1?> CreateAsync(ProjectRoleTaken taken, CancellationToken cancellationToken)
        => new WorkItemsChangedV1(await work.OfOpenWorkAsync(taken.ProjectId, cancellationToken));
}
```

- The store handles each item as a `WorkItemChangedV1`, with the same check of `AsOf`.
- The same event fits a change of a value that every row shows, such as the name of the project in `Subtitle`.

## Set the deadline

- `DueOn` is the last day, which a screen shows.
- `OverdueAt` is the moment from which the work is overdue. For work with a last day, the module sets the end of that day in
  the time zone of the work, such as the time zone of the project.
- The reader sorts on `OverdueAt`. Set `OverdueAt` for every piece of work with a last day.
- `IsOverdue(now)` on a row compares `OverdueAt` with a moment, so no background service marks rows as overdue.
