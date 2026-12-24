---
title: Declaring and changing features
sidebar_label: Declaring and changing
---

# Declaring and changing features

A module declares its features in code. One module of the application, called Features here, has the tables and the requests
that change them.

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
| `Rollout` | `Everyone` (the default) or `Selected`: a feature with `Selected` is released only by a rule or an override. |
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
`AddFeatures`, `AddFeaturesEntityFramework` and `AddFeaturesTenancy` for the five classes. A project gets these methods when
it declares the classes or references the project that declares them.

| Table | One row per |
|---|---|
| `FeatureControls` | tenant and feature: the override, the lock and the grant, each with a reason |
| `FeatureSwitches` | tenant and feature: the position of the switch |
| `FeatureRules` | rule |
| `FeatureLabels` | label, such as `beta` |
| `LabelAssignments` | tenant and label |

Only an operator may read the reasons in `FeatureControls`. Give seats no row access rule on that table. `IFeatures` reads the
rows as system work in the scope `features` and returns the decision without the reasons.

## Refuse a command

**Projects.Application/SetUpPhasing.cs**

```csharp
[RequiresFeature(ProjectFeatures.Phasing), OnResource(ProjectPermissions.ManagePhases)]
public sealed record SetUpPhasingCommand(ProjectId Project) : IResultCommand<Project>, IProjectsRequest;
```

- The access check refuses the command with `Features.Feature.NotActive` while the feature is not active. The refusal
  also holds for system work.
- `[RequiresFeature]` checks no permission. Put an access attribute such as `[OnResource]` on the same command.
- Put the attribute on commands. A query without it keeps the data readable after the tenant switched the feature off.
- `services.AddFeatureAccess<IProjectsRequest>()` registers the check. The start of the host fails when a request names a
  feature that no module declared.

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
