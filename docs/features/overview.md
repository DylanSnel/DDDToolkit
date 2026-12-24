---
title: Features
sidebar_label: Overview
slug: /features
---

# Features

Features is a supporting domain of DTS Pro for the parts of an application that a tenant can have or miss. An operator
rolls out a feature, grants the feature to a tenant or locks the feature. The tenant switches some features on and off.
The attribute `[RequiresFeature]` refuses a command of a feature that is not active.

## What it covers

- **A catalogue in code.** Each module declares its features with a key, a name and who has them.
- **Rollout.** A rule releases a feature for every tenant or for the tenants with a label. A rule can have a period, a
  priority and the setting enforced.
- **Grants.** An operator grants a feature to one tenant, with a source such as `Trial` and an end.
- **Switches.** A tenant switches a feature that it has, when the catalogue allows the switch.
- **Locks.** An operator locks a feature on or off for one tenant.
- **A copy per module.** A module keeps the facts in its own schema and decides without a call to another module.

Features has no permissions of its own. The request of the application says who may switch or grant a feature, with the
access attributes of DTS. Features references no other supporting domain. `DTS.Features.Tenancy` connects it to
[Tenancy](../tenancy/overview.md).

## The packages

| Package | What it holds |
|---|---|
| `DylansTechStack.Pro.Features` | The catalogue, the decision, the templates of the five classes, `FeatureService`, `IFeatures`, `[RequiresFeature]` and the `Features.*` errors. |
| `DylansTechStack.Pro.Features.EntityFramework` | The tables with their indexes, the store of the service, and the table `FeatureCopies` for a module with a copy. |
| `DylansTechStack.Pro.Features.Tenancy` | The current tenant in every new row, and the reads as system work in that tenant. |

## How a module knows that a feature is active

The packages are a library. One module of the application, called Features here, owns the tables, the requests and the
screens. Every other module holds a copy of the facts in its own schema. The diagram shows the path of a change (purple:
the decision in the module Projects; green: the code of the application; grey: the tables).

```mermaid
flowchart LR
    request["<b>SwitchFeatureCommand</b><br/><small>module Features</small>"]
    tables["<b>Features tables</b><br/><small>rules, grants, switches</small>"]
    event["<b>TenantFeaturesChangedV1</b><br/><small>integration event</small>"]
    copy["<b>FeatureCopies</b><br/><small>schema Projects</small>"]
    check["<b>[RequiresFeature]</b><br/><small>module Projects</small>"]
    request --> tables --> event --> copy --> check
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class check strong
    class request,event good
    class tables,copy muted
```

The copy holds the facts, such as the end of a grant. The library decides in Projects from the copy and the clock, so a
grant ends in every module at its end without an event. After a switch, Projects uses the old position until its inbox
handled the event.

An application with one module needs no copy. `[RequiresFeature]` then reads the tables.

## Declare the features

**Projects.Application/ProjectFeatures.cs**

```csharp
public static class ProjectFeatures
{
    public const string Phasing = "phasing";
    public const string Assets = "assets";

    [Features]
    public static IReadOnlyList<Feature> All { get; } =
    [
        new(Phasing, "Phasing", Availability.Included) { PerResource = true },
        new(Assets, "Assets", Availability.Granted) { Switch = SwitchMode.OffByDefault },
    ];
}
```

| Member of `Feature` | What it sets |
|---|---|
| `Availability` | `Included`: every tenant has the feature. `Granted`: a tenant has the feature after a grant. |
| `Switch` | `None` (the default): the tenant has no switch. `OffByDefault` or `OnByDefault`: the tenant has a switch with that first position. |
| `Rollout` | `Everyone` (the default) or `Selected`: released only where a rule or an override says so. |
| `PerResource` | One resource, such as a project, can leave the feature out. See [Features per resource](#features-per-resource). |

A key has 1 to 64 lowercase letters, digits and underscores, and starts with a letter. Rows refer to a feature by its
key. The start of the host fails when two features have one key.

## Declare the classes and register them

The module that owns the tables declares five classes. With Tenancy, the control, the switch and the label assignment
have a tenant marked `[OfTenant]`.

**Features.Domain/Features.cs**

```csharp
[FeatureControlAggregate<FeatureControlId>]
public sealed partial class FeatureControl { [OfTenant] public TenantId TenantId { get; private set; } }

[FeatureSwitchAggregate<FeatureSwitchId>]
public sealed partial class FeatureSwitch { [OfTenant] public TenantId TenantId { get; private set; } }

[LabelAssignmentAggregate<LabelAssignmentId>]
public sealed partial class LabelAssignment { [OfTenant] public TenantId TenantId { get; private set; } }

[FeatureRuleAggregate<FeatureRuleId>]
public sealed partial class FeatureRule;

[FeatureLabelAggregate<FeatureLabelId>]
public sealed partial class FeatureLabel;
```

**Features.Infrastructure/FeaturesInfrastructure.cs**

```csharp
services.AddFeaturesEntityFramework<FeaturesContext>();   // FeatureService and IFeatures
services.AddFeaturesTenancy();                            // the current tenant
```

The context maps the tables with `modelBuilder.AddFeatures(scope: nameof(FeatureSwitch.TenantId))`. The generator writes
the three methods, closed over the classes, into the project that declares the classes or sees them.

| Table | One row per |
|---|---|
| `FeatureControls` | tenant and feature: the override, the lock and the grant, each with a reason |
| `FeatureSwitches` | tenant and feature: the position of the switch |
| `FeatureRules` | rule |
| `FeatureLabels` | label, such as `beta` |
| `LabelAssignments` | tenant and label |

The reasons in `FeatureControls` are for operators. Give seats no row access rule on that table. `IFeatures` reads the
rows as system work in the scope `features` and returns the decision without the reasons.

## Refuse a command

**Projects.Application/SetUpPhasing.cs**

```csharp
[RequiresFeature(ProjectFeatures.Phasing), OnResource(ProjectPermissions.ManagePhases)]
public sealed record SetUpPhasingCommand(ProjectId Project) : IResultCommand<Project>, IProjectsRequest;
```

- The access check refuses the command with `Features.Feature.NotActive` while the feature is not active. The refusal
  also holds for system work.
- The attribute says nothing about who may send the command, so it stands beside an attribute that does.
- Put the attribute on commands. A query without it keeps the data readable after the tenant switched the feature off.
- `services.AddFeatureAccess<IProjectsRequest>()` registers the check. The start of the host fails when a request names a
  feature that no module declared.

## Keep a copy in a module

**Projects.Infrastructure/ProjectsInfrastructure.cs**

```csharp
services.AddFeatures(options => options.AddFrom(typeof(ProjectFeatures)));
services.AddFeatureCopy<IProjectsRequest, ProjectsContext>();
services.AddFeatureAccess<IProjectsRequest>();
```

The context of the module maps the table with `modelBuilder.AddFeatureCopy()`. The export writes row level security
(RLS) for `FeatureCopies` that lets only system work read and write the rows.

The module Features publishes the facts after a change. The events of a tenant share `ITenantFeatureEvent`, which has the
tenant as text.

**Features.Infrastructure/PublishTenantFeatures.cs**

```csharp
public sealed class PublishTenantFeatures(IFeatureFactsReader reader, TenancyAccessManager tenancy)
    : IOutboundIntegrationEvent<FeatureSwitched<FeatureSwitchId>, ITenantFeatureEvent, TenantFeaturesChangedV1>,
      IOutboundIntegrationEvent<FeatureControlChanged<FeatureControlId>, ITenantFeatureEvent, TenantFeaturesChangedV1>,
      IOutboundIntegrationEvent<LabelAssignmentChanged<LabelAssignmentId>, ITenantFeatureEvent, TenantFeaturesChangedV1>
{
    public async ValueTask<TenantFeaturesChangedV1?> CreateAsync(ITenantFeatureEvent changed, CancellationToken cancellationToken)
    {
        var tenant = TenantId.Parse(changed.Tenant);
        using var work = tenancy.BeginSystemIn(tenant, scope: IFeatureScope.SystemScope);
        return new(tenant, await reader.ReadTenantAsync(cancellationToken));
    }
}
```

**Features.Infrastructure/FeaturesInfrastructure.cs**

```csharp
services.AddDDDToolkitEntityFramework(options => options.UseOutbox<FeaturesContext>(outbox =>
    outbox.AddFeaturesDomainEvents().AddFeaturesIntegrationEvents()));
```

`AddFeaturesDomainEvents` registers the events of the package with the outbox. The generator writes
`AddFeaturesIntegrationEvents` for the mappings of the module, such as `PublishTenantFeatures`. The outbox sends an event
only when a mapping exists for it.

**Projects.Infrastructure/SyncTenantFeatures.cs**

```csharp
[IntegrationEventConsumer("projects.tenant-features")]
public sealed class SyncTenantFeatures(IFeatureCopy<IProjectsRequest> copy) : IIntegrationEventHandler<TenantFeaturesChangedV1>
{
    public Task HandleAsync(TenantFeaturesChangedV1 contract, IntegrationEventMessage message, CancellationToken cancellationToken)
        => copy.SetTenantAsync(contract.Features, cancellationToken);
}
```

- The handler runs as system work in the tenant of the event, which the module begins in `Around` of its inbox.
- A second event carries the rules: `FeatureRuleChanged` maps to a contract with `ReadRulesAsync`, and its handler calls
  `SetRulesAsync`.
- The facts have the moment at which the read began. The copy skips facts that were read earlier than the facts it holds,
  so two events can arrive in any order. The hosts that publish the events need clocks that are in sync.
- Code of the module takes `IFeatures<IProjectsRequest>`. That interface reads the copy, and it reads the tables when the
  module has no copy.
- A module that is added later has an empty copy, and the catalogue decides. Publish the facts of every tenant and the
  rules once to fill the copy.

## What decides

A feature is active when it is released and one of these holds:

- An operator locked the feature on.
- No lock is set, the tenant has the feature, and its switch is on.

The first of these decides whether a feature is released:

1. An enforced rule.
2. The override for the tenant.
3. A rule for a label of the tenant.
4. A rule for every tenant.
5. `Rollout` of the catalogue.

Among rules of one kind the highest priority counts. With one priority, a rule that holds the feature back counts. A rule,
an override or a grant outside its period does not count. The start belongs to the period and the end does not.

Harbor Works shows the order. `messages` has `Rollout.Selected`. A rule releases `messages` for the label `beta`, and
Harbor Works has that label, so the feature is active. An operator then adds an enforced rule for every tenant that holds
`messages` back. The enforced rule comes first, so the feature is not active.

## Change the features

| Method of `FeatureService` | Who usually calls it | What it does |
|---|---|---|
| `SwitchAsync` | a seat with a permission | Sets the switch of the current tenant. |
| `GrantAsync`, `RevokeAsync` | an operator | Grants a feature with `Availability.Granted`, or removes the grant. |
| `LockAsync`, `UnlockAsync` | an operator | Locks the feature on or off, or removes the lock. |
| `OverrideReleaseAsync`, `ClearReleaseOverrideAsync` | an operator | Releases the feature for one tenant or holds it back. |
| `AddRuleAsync`, `ChangeRuleAsync`, `RemoveRuleAsync` | an operator | Changes the rules. |
| `CreateLabelAsync`, `DescribeLabelAsync`, `RemoveLabelAsync` | an operator | Changes the labels. |
| `AssignLabelAsync`, `UnassignLabelAsync` | an operator | Gives a label to the current tenant, or takes it back. |

- A manual grant and an enforced rule need a reason of at least 10 characters.
- A grant with the source `Purchased` has no end.
- `RevokeAsync` keeps the switch. A new grant makes the feature active again.
- `SwitchAsync` returns `Features.Feature.NotFound` for a feature that is not released, so a tenant does not learn that
  the feature exists.
- `RemoveLabelAsync` refuses a label that a rule uses, with `Features.Label.InUse`. After the removal no tenant has the
  label.
- `CreateLabelAsync` refuses the key of a removed label with `Features.Label.Removed`, because the copy of another module can
  still have the key for a tenant.

`IFeatures.ListAsync` returns a `FeatureDecision` for every feature. Leave out the features with `IsReleased` false before
you show the list to a tenant.

## Features per resource

A project of Harbor Works can leave out `phasing`. The module Projects stores the choice in a `FeatureSet` on the
project, with `FeatureSetConverter` for the column. `FeatureSet.Create(catalogue, keys)` accepts only features with
`PerResource`. A handler checks both: the feature is active for the tenant, and the set of the project contains the key.
