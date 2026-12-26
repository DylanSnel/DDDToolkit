---
title: Declaring and changing features
sidebar_label: Declaring and changing
---

# Declaring and changing features

A module declares its features in code. One module of the application, called Features here, has the tables and the
requests that change them.

## Declare the features

A module lists its features in a static property of type `IReadOnlyList<Feature>`. The attribute `[Features]` marks the
property. `services.AddFeatures(options => options.AddFrom(typeof(ProjectFeatures)))` adds the list to the catalogue.

The example declares two features:

- `phasing` has `Availability.Included`, so every tenant has the feature. With `PerResource`, a project of Harbor Works
  can leave out `phasing`.
- `assets` has `Availability.Granted`, so a tenant has the feature after a grant. With `SwitchMode.OffByDefault`, a
  tenant with the grant has a switch that starts in the off position.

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
| `Availability` | With `Included`, every tenant has the feature. With `Granted`, a tenant has the feature after a grant. |
| `Switch` | `None` is the default and gives the tenant no switch. `OffByDefault` and `OnByDefault` give the tenant a switch with that first position. |
| `Rollout` | `Everyone` is the default. A rule or an override releases a feature with `Selected`. |
| `PerResource` | One resource, such as a project, can leave the feature out. See [Features per resource](#features-per-resource). |

A key has 1 to 64 lowercase letters, digits and underscores, and starts with a letter. Rows refer to a feature by its
key. The [start-up check](../startup-checks.md) `features.required-features-declared` stops the start of the host when two
features have the same key.

## Declare the classes and register them

The module that owns the tables declares five partial classes. Each class has the attribute of its template, such as
`[FeatureControlAggregate<FeatureControlId>]` on `FeatureControl`, and the generator adds the base class. With Tenancy,
the control, the switch and the label assignment have the id of the tenant, marked `[OfTenant]`.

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

`AddFeaturesEntityFramework` registers `FeatureService`, which changes the rows, and `IFeatures`, which returns the
decisions. `AddFeaturesTenancy` sets the current tenant in each new row.

**Features.Infrastructure/FeaturesInfrastructure.cs**

```csharp
services.AddFeaturesEntityFramework<FeaturesContext>();
services.AddFeaturesTenancy();
```

The context maps the tables with `modelBuilder.AddFeatures(scope: nameof(FeatureSwitch.TenantId))`. The argument `scope`
is the name of the property with the id of the tenant. The unique indexes start with that column, so Harbor Works and
another tenant can each have a switch for `assets`.

The generator writes `modelBuilder.AddFeatures`, `services.AddFeaturesEntityFramework` and `services.AddFeaturesTenancy`
for the five classes. A project gets these methods when it declares the classes or references the project that declares
them.

| Table | One row per |
|---|---|
| `FeatureControls` | tenant and feature, with the override, the lock and the grant and their reasons |
| `FeatureSwitches` | tenant and feature, with the position of the switch |
| `FeatureRules` | rule |
| `FeatureLabels` | label, such as `beta` |
| `LabelAssignments` | tenant and label |

Only an operator may read the reasons in `FeatureControls`. Give seats no [row access rule](../row-level-security.md) on
that table. `IFeatures` reads the rows as system work, which is work of the application without a signed-in caller, and
returns the decision without the reasons. The scope of system work is a name that a row access rule can allow. The scope
of this read is `features`, and the constant `IFeatureScope.SystemScope` has that name.

## Refuse a command

`[RequiresFeature]` names the feature that a command belongs to. In the example, the command sets up the phases of a
project, and `[OnResource]` on the member `Project` requires a permission on that project.

**Projects.Application/SetUpPhasing.cs**

```csharp
[RequiresFeature(ProjectFeatures.Phasing)]
public sealed record SetUpPhasingCommand([OnResource(ProjectPermissions.ManagePhases)] ProjectId Project)
    : IResultCommand<Project>, IProjectsRequest;
```

- The access check refuses the command with `Features.Feature.NotActive` while the feature is not active. The access
  check also refuses the command in system work.
- `[RequiresFeature]` checks no permission. Put an access attribute such as `[SignedIn]` on the command, or a permission
  marker such as `[OnResource(permission)]` on its member.
- Put the attribute on commands. A query without it keeps the data readable after the tenant switched the feature off.
- `services.AddFeatureAccess<IProjectsRequest>()` registers this access check. The start-up check
  `features.required-features-declared` stops the start of the host when a request names a feature that no module declared.
  `services.RunStartupChecks()` in the host runs the start-up checks.

## Change the features

| Method of `FeatureService` | Who usually calls it | What it does |
|---|---|---|
| `SwitchAsync` | a seat with a permission | Sets the switch of the current tenant. |
| `GrantAsync`, `RevokeAsync` | an operator | Grants a feature with `Availability.Granted`, or removes the grant. |
| `LockAsync`, `UnlockAsync` | an operator | Locks the feature on or off, or removes the lock. |
| `OverrideReleaseAsync`, `ClearReleaseOverrideAsync` | an operator | Releases the feature for one tenant or holds it back, or removes the override. |
| `AddRuleAsync`, `ChangeRuleAsync`, `RemoveRuleAsync` | an operator | Adds, changes or removes a rule. |
| `CreateLabelAsync`, `DescribeLabelAsync`, `RemoveLabelAsync` | an operator | Creates a label, changes its name and description, or removes the label. |
| `AssignLabelAsync`, `UnassignLabelAsync` | an operator | Gives a label to the current tenant, or removes the label from the tenant. |

- A manual grant and an enforced rule need a reason of at least 10 characters.
- A grant with the source `Purchased` has no end.
- `RevokeAsync` keeps the switch. A new grant makes the feature active again.
- `SwitchAsync` returns `Features.Feature.NotFound` for a feature that is not released, so a tenant does not learn that
  the feature exists.
- `RemoveLabelAsync` refuses a label that a rule uses, with `Features.Label.InUse`. After the removal no tenant has the
  label.
- `CreateLabelAsync` refuses the key of a removed label with `Features.Label.Removed`, because the copy of another
  module can still have the key for a tenant.

`IFeatures.ListAsync` returns a `FeatureDecision` for every feature. Leave out the features with `IsReleased` false
before you show the list to a tenant.

## Show the features of several tenants to an operator

`IFeatures.ListAsync` decides for the current tenant. A page for operators can list every tenant with its features. Read the
controls, the switches and the assigned labels of those tenants in one query per table, and group the rows by tenant. Read the
rules once with `IFeatureFactsReader.ReadRulesAsync`, because the rules count for every tenant. Then decide per tenant:

```csharp
var facts = new FeatureFacts(TenantFeatureFacts.Of(now, controls[tenant], switches[tenant], labels[tenant]), rules);
var decisions = catalogue.Select(feature => FeatureDecision.Of(feature, facts, now)).ToList();
```

- The request carries `[Operator]` or `[RequiresOperatorPermission]`. The query reads the rows of several tenants with
  `IgnoreTenantFilter()` of `DTS.Tenancy.EntityFramework`. A `[RowAccess]` rule on each table lets the token role of the operators
  read the rows.
- `FeatureService.ListRulesAsync` returns the rules in the [order of the release rules](./rules.md#order-of-the-release-rules).

## Features per resource

A project of Harbor Works can leave out `phasing`. The module Projects stores the choice in a `FeatureSet` on the
project. `FeatureSet` is a [value object](../value-objects.md) that holds the keys in one text. The context of Projects
registers the converter of the column.

**Projects.Infrastructure/ProjectsContext.cs**

```csharp
configurationBuilder.Properties<FeatureSet>().HaveConversion<SingleValueConverter<FeatureSet, string>>();
```

`FeatureSet.Create(catalogue, keys)` accepts only features with `PerResource`. A handler checks that the feature is
active for the tenant and that the set of the project contains the key.
