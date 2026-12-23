# The packages support .NET 10 and .NET 11

- Date: 2026-12-19
- Status: Accepted
- Decided by: the owner
- Design: None

## Context

.NET 11 is available, and .NET 10 is the version with long-term support (LTS). Entity Framework Core 11 and Npgsql 11
have breaking changes that the packages have to handle.

## Decision

- The packages target `net10.0` and `net11.0`. The analyzers target `netstandard2.0`.
- CI builds and tests both versions.
- `Directory.Build.targets` holds the package versions for `net11.0`.

## Alternatives

- .NET 11 only. This was the plan of 2026-11-22. An application on .NET 10 LTS could then not take a new release.

## Consequences

- The packages cannot depend on a feature that only .NET 11 has.
- CI runs the tests on two versions.
