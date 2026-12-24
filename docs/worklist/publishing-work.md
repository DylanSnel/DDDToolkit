---
title: Publishing work
sidebar_label: Publishing work
---

# Publishing work

Each module puts its open work on the list with the integration event `WorkItemChangedV1`. The module that stores the list
knows no module that publishes. [Worklist](overview.md) has the overview of the classes.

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

- `Claim` returns `Worklist.Assignment.Already-Claimed` when another person claimed the work.
- `Release` returns `Worklist.Assignment.Not-Claimed` when nobody claimed the work.
- Both methods return `Worklist.Assignment.Not-Shared` for work of one person.
- The value does not know who holds a role. The command checks that the caller holds the role before it calls `Claim`.

## Publish the state of the work

The module publishes the event after each change of the work: a new title, another person, another deadline or the end of the
work. The mapping class is an [`IOutboundIntegrationEvent`](../integration-events.md) class. The sample of DTS Pro puts an
open project without planned days on the list of its owner:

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
        var project = await context.Projects.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == changed.ProjectId, cancellationToken);

        var work = new WorkItemKey("projects.planning", changed.ProjectId.Value);
        if (project is not { State: ProjectState.Open, Planned: null })
        {
            return WorkItemChangedV1.Removed(work, asOf) with { TenantId = changed.TenantId.Value };
        }

        var owner = project.Crew.Single(member => member.MemberId == project.OwnerSeatId);
        var content = new WorkItemContent(project.Name, "open", owner.StartsAt)
        {
            Subtitle = project.Number,
            Scope = new WorkItemKey("Project", project.Id.Value),
        };
        return new WorkItemChangedV1(work, asOf, [project.OwnerSeatId.Value], content)
        {
            TenantId = changed.TenantId.Value,
        };
    }
}
```

- `IPlanningEvent` is an interface of the module with the id of the project and the tenant. One method handles every event
  with this interface.
- `WorkItemKey` has the type and the id of the work. The module chooses the type. The rows hold the type, so it does not
  change after the first release.
- `Persons` has every person who has the work on the list. For work of a role, the module fills in every holder of the
  role until one person claims the work. After the claim it is the choice of the module whether the other holders keep the
  row. `Holder` shows who does the work.
- `WorkItemChangedV1.Removed` makes the event without persons.
- `asOf` is the moment before the read. The store ignores an event with an earlier `AsOf` than the last stored event of the
  same work, so a late delivery does not bring back an old state.

A module with work for a role also publishes the event when a person gets or loses the role. The module handles the events
about its roles or its members for that.

## Set the deadline

- `DueOn` is the last day, which a screen shows.
- `OverdueAt` is the moment from which the work is overdue. For work with a last day, the module sets the end of that day in
  the time zone of the work, such as the time zone of the project.
- The reader sorts on `OverdueAt`. Set `OverdueAt` for every piece of work with a last day.
- `IsOverdue(now)` on a row compares `OverdueAt` with a moment, so no background service marks rows as overdue.
