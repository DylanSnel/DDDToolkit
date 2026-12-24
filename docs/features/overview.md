---
title: Features
sidebar_label: Overview
slug: /features
---

# Features

Features is a supporting domain of DTS Pro for the parts of an application that a tenant can have or miss. For example,
Harbor Works has the feature `assets` and another tenant does not. The access check refuses a command with
`[RequiresFeature]` while the feature is not active for the tenant.

An operator is a person of the company that runs the application. An operator releases a feature, grants the feature to
a tenant or locks the feature. The tenant switches some features on and off.

## Scope of Features

- **Catalogue.** Each module declares its features in code, with a key, a name and who has the feature.
- **Rollout.** A rule releases a feature for every tenant or for the tenants with a label, such as `beta`. A rule can
  have a period and a priority. An enforced rule also counts for a tenant with an override.
- **Override.** An operator releases a feature for one tenant, or holds the feature back for that tenant.
- **Grant.** An operator grants a feature to one tenant, with a source such as `Trial` and an end.
- **Switch.** A tenant switches a feature that it has, when the catalogue allows the switch.
- **Lock.** An operator locks a feature on or off for one tenant.
- **Copy.** Every module other than Features can keep the facts in a copy in its schema. `IFeatures` reads that copy, or
  the tables of Features when the module has no copy.

Features has no permissions. The application puts an access attribute on its request, such as
`[RequiresPermission("tenancy.settings.manage")]` on the command that switches a feature. Features references no other
supporting domain. `DTS.Features.Tenancy` connects Features to [Tenancy](../tenancy/overview.md).

## How the pieces connect

The diagram shows the classes of an application with Features. Purple: the decision; green: the services that the
application calls; grey: the project, which belongs to another module of the application.

```mermaid
classDiagram
    direction LR
    class FeatureDecision {
        IsReleased, IsAvailable
        IsActive
    }
    class Feature {
        Key, Name
        Availability, Switch
    }
    class FeatureControl {
        <<aggregate>>
        Override, Grant, Lock
    }
    class FeatureSwitch {
        <<aggregate>>
        IsOn
    }
    class FeatureRule {
        <<aggregate>>
        Label, Priority
    }
    class FeatureLabel {
        <<aggregate>>
        Key, Name
    }
    class LabelAssignment {
        <<aggregate>>
        Label, Reason
    }
    class FeatureCopies
    class FeatureService
    class IFeatures
    class Project
    FeatureService --> FeatureControl : changes
    FeatureService --> FeatureSwitch : changes
    FeatureService --> FeatureRule : changes
    FeatureRule --> FeatureLabel : one label or none
    LabelAssignment --> FeatureLabel : one label
    IFeatures --> FeatureCopies : reads
    IFeatures --> FeatureDecision : one per feature
    FeatureDecision --> Feature : one feature
    Project ..> Feature : keys in a FeatureSet
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    cssClass "FeatureDecision" strong
    cssClass "FeatureService,IFeatures" good
    cssClass "Project" muted
```

- **`Feature`** is an entry of the catalogue, such as `assets`.
- **`FeatureControl`** holds what an operator set for one tenant, such as the grant of `assets` to Harbor Works.
- **`FeatureSwitch`** holds the position of the switch of a tenant. Ada switches `assets` on for Harbor Works.
- **`FeatureRule`** releases a feature or holds it back, for every tenant or for the tenants with a label.
- **`FeatureLabel`** is a label, such as `beta`.
- **`LabelAssignment`** gives a label to one tenant, with a reason.
- **`FeatureCopies`** is the table with the facts in the schema of another module, such as Projects.
- **`FeatureService`** changes the rows. **`IFeatures`** returns a `FeatureDecision` for a feature of the current
  tenant.
- **`FeatureDecision`** holds whether a feature is released, available and active for the tenant.
- **`FeatureSet`** holds the features of one resource, such as a project of Harbor Works.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Features` | The catalogue, `FeatureDecision`, the templates of the five classes, `FeatureService`, `IFeatures`, `[RequiresFeature]` and the errors. The package contains no database code. |
| `DylansTechStack.Pro.Features.EntityFramework` | The tables with their indexes, the store of the service, and the table `FeatureCopies` for a module with a copy. |
| `DylansTechStack.Pro.Features.Tenancy` | The current tenant in every new row, and the reads as system work in that tenant. |

## Pages

- [Declaring and changing features](./using-features.md) has the catalogue, the classes, the registration, the attribute
  on a command and the methods of `FeatureService`.
- [Copy of the facts per module](./copies.md) has the events, the table `FeatureCopies` and the handlers.
- [When a feature is active](./rules.md) has the order of the rules.
