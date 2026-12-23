# Services return errors as results

- Date: 2026-12-16
- Status: Accepted
- Decided by: the owner
- Design: None

## Context

The toolkit had two ways to refuse a request. Access checks and supporting domains threw a `RefusalException`, and
handlers returned a `Result<T>` with an `[ErrorCode]` record. Code that called a service had to catch the exception and
turn the exception into an error with `Errors.FromRefusal`.

## Decision

- Services, aggregates and handlers return `Result<T>` or `Result`.
- Every error is a record with a code. The code has the form `Context.Type.Error`, for example `Tenancy.Seat.NotFound`.
- `RefusalException` is removed. The access check and pipeline behaviors throw an `ErrorException` that holds the same
  error record.

## Alternatives

- Keep `RefusalException` next to `Result<T>`. Each caller then handles two kinds of failure.

## Consequences

- The breaking release 0.23.0 removes `RefusalException`.
- The breaking release 0.33.0 changes the form of the error codes to `Context.Type.Error`.
- The breaking releases 0.41.0 and 0.42.0 change the services of Tenancy and Membership to return `Result<T>`.
- A caller has to read the result. Diagnostic `DDD00111` reports a result that is dropped.
- Open: the errors of a mutation as a GraphQL union. See the
  [proposal](../proposals/union-results/README.md).
