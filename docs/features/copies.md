---
title: Copy of the facts per module
sidebar_label: Copy per module
---

# Copy of the facts per module

The packages contain no requests and no screens. One module of the application, called Features here, owns the tables,
the requests and the screens. Every other module of the application can hold a copy of the facts in its schema. A fact
is a row that counts for the decision, such as a grant with its end.

## Path of a change

The diagram shows what happens after Ada switches a feature. Purple: the check in the module Projects; green: the tables
of the packages, which the change reaches; grey: the code of the application.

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
    class tables,copy good
    class request,event muted
```

The copy holds the facts, such as the end of a grant. `IFeatures<IProjectsRequest>` computes the decision in Projects
from the copy and the clock, so a grant ends in every module at its end without an event. After a switch, Projects uses
the old position until its handler of the event wrote the new position to `FeatureCopies`.

An application with one module needs no copy. The access check of `[RequiresFeature]` then reads the tables
through `IFeatures`.

## Keep a copy in a module

The module Projects registers three things:

- `AddFeatures` adds the features of the module to the catalogue.
- `AddFeatureCopy` stores the copy in the context of the module, and registers the two handlers that write the copy.
- `AddFeatureAccess` registers the check of `[RequiresFeature]`.

**Projects.Infrastructure/ProjectsInfrastructure.cs**

```csharp
services.AddFeatures(options => options.AddFrom(typeof(ProjectFeatures)));
services.AddFeatureCopy<IProjectsRequest, ProjectsContext, TenantFeaturesChangedV1, FeatureRulesChangedV1>("projects");
services.AddFeatureAccess<IProjectsRequest>();
```

`TenantFeaturesChangedV1` and `FeatureRulesChangedV1` are the [integration events](../integration-events.md) of the module
Features. [Publish the facts](#publish-the-facts) has the code of both events.

The context of the module maps the table with `modelBuilder.AddFeatureCopy()`, and the inbox with
`modelBuilder.AddDomainEventInbox(Database)`. The export writes row level security
(RLS) for `FeatureCopies` that lets only system work read and write the rows.

## Publish the facts

The contracts project of the module Features declares two integration events. `ITenantFeaturesChanged` marks the event with
the facts of one tenant, and `IFeatureRulesChanged` marks the event with the rules. `AddFeatureCopy` of another module reads
the property `Features` of these interfaces.

**Features.Contracts/TenantFeaturesChangedV1.cs**

```csharp
[IntegrationEvent]
public sealed record TenantFeaturesChangedV1(TenantId Tenant, TenantFeatureFacts Features) : ITenantFeaturesChanged;
```

**Features.Contracts/FeatureRulesChangedV1.cs**

```csharp
[IntegrationEvent]
public sealed record FeatureRulesChangedV1(FeatureRuleFacts Features) : IFeatureRulesChanged;
```

The module Features publishes `TenantFeaturesChangedV1` after a change. `IFeatureFactsReader` reads the facts from the tables of Features.
`ReadTenantAsync` reads the facts of one tenant, and `ReadRulesAsync` reads the rules. The package raises the [domain
events](../domain-events.md) `FeatureSwitched`, `FeatureControlChanged` and `LabelAssignmentChanged` for a tenant. These
events share the interface `ITenantFeatureEvent`, which has the tenant as text.

`PublishTenantFeatures` maps the three domain events to `TenantFeaturesChangedV1`. The outbox is the table with the
events that the module still has to send. A background service sends these events without a caller, so the class begins
system work in the tenant of the event. The system work has the scope `features`, the name that the row access rules of
the module Features allow. The constant `IFeatureScope.SystemScope` has that name.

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

`AddFeaturesDomainEvents` registers the events of the package with the outbox. The generator writes
`AddFeaturesIntegrationEvents` for the mappings of the module, such as `PublishTenantFeatures`.

**Features.Infrastructure/FeaturesInfrastructure.cs**

```csharp
services.AddDDDToolkitEntityFramework(options => options.UseOutbox<FeaturesContext>(outbox =>
    outbox.AddFeaturesDomainEvents().AddFeaturesIntegrationEvents()));
```

The outbox sends an event only when a mapping exists for it.

A second mapping turns `FeatureRuleChanged` into `FeatureRulesChangedV1` with the result of `ReadRulesAsync`.

## Write the copy

`AddFeatureCopy` registers a handler of each event with the inbox of Projects. The handlers write the facts and the rules to
`FeatureCopies`. The argument `"projects"` gives the handlers the consumer names `projects.tenant-features` and
`projects.feature-rules` in the inbox. Keep the argument the same. A new name makes the inbox handle old messages again.

The handlers need system work in the tenant of the event. The module begins that work with `Around`. See [Who the handlers
run as](../integration-events.md#who-the-handlers-run-as).

**Projects.Infrastructure/ProjectsInfrastructure.cs**

```csharp
services.AddModuleIntegrationEvents<ProjectsContext>(module => module
    .Around((provider, message, contract) => contract is TenantFeaturesChangedV1 changed
        ? provider.GetRequiredService<TenancyAccessManager>().BeginSystemIn(changed.Tenant, scope: IFeatureScope.SystemScope)
        : provider.GetRequiredService<TenancyAccessManager>().BeginSystem(IFeatureScope.SystemScope)));
```

- A module that does more after a change writes a handler of `TenantFeaturesChangedV1` with a consumer name that no other
  handler of the module has. For example, Projects creates the project fields of a tenant after the grant of a feature. The
  handler of the package still writes the copy.
- A module with one event for the facts and the rules calls `AddFeatureCopy<IProjectsRequest, ProjectsContext>()`, which
  registers no handler. The handler of that module calls `SetTenantAsync` and `SetRulesAsync` of
  `IFeatureCopy<IProjectsRequest>`.
- The contract has the time at which the read of the facts began. The copy skips facts that were read earlier than the
  facts it holds, so two events can arrive in any order. The hosts that publish the events need clocks that are in sync.
- Code of the module takes `IFeatures<IProjectsRequest>`. That interface reads the copy, and it reads the tables when
  the module has no copy.
- A module that is added later has an empty copy. `IFeatures` then uses only the `Availability`, the `Switch` and the
  `Rollout` of the catalogue. Publish the facts of every tenant and the rules once to fill the copy.
