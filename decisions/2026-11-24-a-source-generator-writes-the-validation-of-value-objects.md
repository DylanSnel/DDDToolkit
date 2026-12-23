# A source generator writes the validation of value objects

- Date: 2026-11-24
- Status: Accepted
- Decided by: the owner
- Design: [Validation rules](../docs/validation-rules.md)

## Context

A value object declared its rules with FluentValidation, through the package `DTS.DDD.FluentValidation`. Validating one
valid value took 230 ns and allocated 736 bytes. The failures had to be mapped to `ValidationError`.

## Decision

- A value object declares its rules in a nested `Validator` with `RuleFor`, in the style of FluentValidation.
- The generator turns each rule into an `if` statement during the build. No validator object exists at run time.
- Each failure is a `ValidationError` with a standard code or the code of your own error record.
- Conditions (`When`, `Unless`) and `Must` are part of the rules.

## Alternatives

- Keep FluentValidation. A valid value costs 230 ns and 736 bytes.
- Rules as attributes. An attribute cannot hold a condition such as "a postal code is required when the country is the
  Netherlands".
- Other validation generators. None of the packages that were compared gives a code with arguments.

## Consequences

- Validating a valid value takes 16 ns, and the validation allocates nothing. See [Performance](../docs/performance.md).
- The rule set is fixed. A diagnostic reports a call that the generator does not know.
- Open: the removal of `DTS.DDD.FluentValidation`. The package is still in the repository.
