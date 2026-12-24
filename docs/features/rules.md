---
title: When a feature is active
sidebar_label: When a feature is active
---

# When a feature is active

A feature is active when it is released and one of these statements is true:

- An operator locked the feature on.
- No lock is set, the tenant has the feature, and its switch is on.

A tenant has a feature with `Availability.Included`, or a feature with a grant. A feature with `SwitchMode.None` counts
as switched on.

## Order of the release rules

The first entry of this list that exists sets whether a feature is released:

1. An enforced rule. A rule for a label of the tenant comes before a rule for every tenant.
2. The override for the tenant.
3. A rule for a label of the tenant.
4. A rule for every tenant.
5. `Rollout` of the catalogue.

- Among rules of one kind, the rule with the highest priority counts.
- When two rules have the same priority, the rule that holds the feature back counts.
- A rule, an override or a grant outside its period does not count. The start belongs to the period and the end does
  not.

## Example with a label and an enforced rule

The feature `messages` has `Rollout.Selected`.

1. A rule releases `messages` for the label `beta`. Harbor Works has that label, so the feature is active.
2. An operator adds an enforced rule that holds `messages` back for every tenant.
3. The enforced rule comes first in the order, so the feature is not active for Harbor Works.
