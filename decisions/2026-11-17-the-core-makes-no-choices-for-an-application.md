# The core makes no choices for an application

- Date: 2026-11-17
- Status: Accepted
- Decided by: the owner
- Design: [Design principles](../docs/design-principles.md)

## Context

Supporting domains, such as Tenancy, and fixed choices about the application and API layer need a place. An application
that wants only aggregates and value objects should not get those choices.

## Decision

- DTS.DDD, this repository, holds the building blocks and their infrastructure. It is open source under the MIT licence.
- DTS Pro is a separate product with a commercial licence. It holds the supporting domains and the fixed choices.
- DTS Pro references the core. The core references no supporting domain.
- A mechanism that a supporting domain needs goes into the core, for every module.

## Alternatives

None recorded.

## Consequences

- A feature of DTS Pro can need a change in the core first.
- Both products release with the same version number, the core first.
- The docs of both products are in this repository.
