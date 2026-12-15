# Secrets in logs

`[Secret]` marks a member whose value must not appear in a log, such as a bearer token or a link that carries one.
The attribute works in two places:

- In `ToString()` of a record. The generator writes `PrintMembers` and prints `***` for the value.
- In a source-generated `[LoggerMessage]` with `[LogProperties]`. The logging generator of Microsoft leaves the value
  out.

`[Secret]` is in `DTS.DDD.Abstractions.Attributes`, in the package `DylansTechStack.DDD.Abstractions`.

## Marking a member

Mark a positional parameter, a property or a public field. The record is `partial`, so the generator can add
`PrintMembers`:

```csharp
public sealed partial record AcceptInvitationCommand([Secret] string Token, string Source)
    : IResultCommand<Seat>;
```

`ToString()` prints the record name, every printed member, and `***` for the marked one:

```text
AcceptInvitationCommand { Token = ***, Source = mail }
```

The generator prints the other members as the compiler prints them: the public fields and the public properties with a
getter, in the order of declaration. A record that derives from another record prints the members of the base first.
A marked member of a base record prints `***` in every derived record.

## When the generator writes nothing

- The type is a class or a struct. Their `ToString()` prints no members. `[Secret]` still works for `[LogProperties]`.
- The record declares `ToString()` or `PrintMembers` itself. The compiler then uses the declared method, and the
  generator leaves it alone.
- No marked member is printed, for example a private property with `[Secret]`.

A record with a marked member that is not `partial` gets the diagnostic [DDD00005](diagnostics.md#ddd00005), and the
generator writes nothing for it.

## Logging with Microsoft.Extensions.Logging

A message template with `{Command}` or `{@Command}` formats the object with `ToString()`. Microsoft.Extensions.Logging
has no `@` operator. The `@` becomes part of the name of the value, and the value is the `ToString()` of the record. The
console formatters and the OpenTelemetry exporter write that same text. So the generated `PrintMembers` covers these
log lines:

```csharp
logger.LogInformation("Ada accepts {Command}", command);
// Ada accepts AcceptInvitationCommand { Token = ***, Source = mail }
```

A source-generated `[LoggerMessage]` with `[LogProperties]` writes each property of the object as a value of its own.
`SecretAttribute` derives from `DataClassificationAttribute` of `Microsoft.Extensions.Compliance.Abstractions`, with
the classification `DTS:Secret`. The logging generator writes `<omitted>` for a property with a classification:

```csharp
[LoggerMessage(LogLevel.Information, "Invitation accepted")]
public static partial void InvitationAccepted(ILogger logger, [LogProperties] AcceptInvitationCommand command);
// command.Token=<omitted> ([DTS:Secret]), command.Source=mail
```

The value is left out without further set-up. With `AddRedaction` from `Microsoft.Extensions.Compliance.Redaction`
and `EnableRedaction` on the logging builder, the redactor that you configure for
`SecretAttribute.SecretClassification` writes the value. The default redactor of `AddRedaction` writes an empty
string.

## Serilog

Serilog reads the properties of an object with reflection for `{@Command}`. Serilog does not read
`DataClassificationAttribute`. An application that logs with Serilog adds a destructuring policy that leaves out the
properties with `[Secret]`.
