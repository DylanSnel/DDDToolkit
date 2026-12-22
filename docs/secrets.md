# Secrets in logs

`[Secret]` marks a member whose value must not appear in a log, such as a bearer token or a link that carries one.
The attribute works in two places:

- In `ToString()` of a record. The generator writes `PrintMembers` and prints `***` for the value.
- In a source-generated `[LoggerMessage]` with `[LogProperties]`. The logging generator of Microsoft leaves the value
  out.

`[Mask]` and `[MaskEmail]` mark a member whose value a log shows in part, such as the domain of an e-mail address.
`[Secret]`, `[Mask]` and `[MaskEmail]` are in `DTS.DDD.Abstractions.Attributes`, in the package `DylansTechStack.DDD.Abstractions`.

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

## Masking a member

`[Mask]` shows the first characters, 3 by default. `[MaskEmail]` shows the first character and the domain of an e-mail
address:

| Attribute | Value | `ToString()` prints |
|---|---|---|
| `[Mask(4)]` | `Rhea Harbor` | `Rhea***` |
| `[Mask]` | `Harbor Works` | `Har***` |
| `[MaskEmail]` | `ada@harborworks.test` | `a***@harborworks.test` |

```csharp
public sealed partial record InviteSeatCommand(
    [MaskEmail] string Email,
    [Mask(4)] string Name,
    string Role) : IResultCommand<Invitation>;
```

```text
InviteSeatCommand { Email = r***@harborworks.test, Name = Rhea***, Role = admin }
```

The static class `Masking` holds the two forms, `Masking.Start(value, keep)` and `Masking.Email(value)`:

- `Start` shows at most one character less than the value has. `[Mask(3)]` prints `Le***` for `Leo`, and `***` for a
  value of one character.
- `Email` shows the first character, `***` and everything from the last `@`. A value without an `@` after its first
  character gets `Start(value, 1)`.
- A value that is no string is masked by its `ToString()`. `[Mask(2)]` on an `int` with the value `4321` prints `43***`.
- A [single value object](value-objects.md) is masked by its `Value`. `[MaskEmail]` on an `EmailAddress` with the
  value `ada@harborworks.test` prints `a***@harborworks.test`. The value object needs no `ToString()` of its own.
- `null` prints nothing, as the compiler prints it.

A member with `[Secret]` and a mask prints `***`. A member with `[MaskEmail]` and `[Mask]` prints the e-mail form.

## Marking a type

`[Secret]`, `[Mask]` and `[MaskEmail]` can also mark a class or a struct, such as a value object. A record then masks
every member of that type, also a member without an attribute:

```csharp
[MaskEmail]
[SingleValueObject<string>]
public partial record EmailAddress;

public sealed partial record Me(EmailAddress? Email);
```

```text
Me { Email = r***@harborworks.test }
```

The generator picks one attribute per member. The diagram shows the order (purple: the member; green: the attribute
that applies first; grey: no attribute applies, and the member prints its `ToString()`):

```mermaid
flowchart LR
    member["<b>Member</b><br/><small>EmailAddress Backup</small>"]
    own["<b>Attribute on the member</b><br/><small>[Mask(2)]</small>"]
    parameter["<b>Attribute on the parameter</b><br/><small>positional record</small>"]
    type["<b>Attribute on the type</b><br/><small>[MaskEmail] on EmailAddress</small>"]
    plain["<b>No attribute</b><br/><small>prints ToString()</small>"]
    member --> own -->|none| parameter -->|none| type -->|none| plain
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class member strong
    class own good
    class plain muted
```

- An attribute on the member wins over the attribute on its type. `[Mask(2)] EmailAddress Backup` prints `ad***`.
- The sample `DTS.DDD.ExampleLibrary` marks its `EmailAddress` with `[MaskEmail]`. The event `UserCreated` of
  `DTS.DDD.ExampleApi` holds an `EmailAddress?` without an attribute and prints `Email = j***@gmail.com`.
- `ToString()` of the value object itself prints the full address. `Value` gives the address too.
- A record that holds a member of a marked type and is not `partial` gets [DDD00005](diagnostics.md#ddd00005).
- A log message with the value object as an argument, such as `logger.LogInformation("{Email}", email)`, writes the
  full address. The mask covers the `ToString()` of a record that holds the value object.
- A source-generated `[LoggerMessage]` with `[LogProperties]` reads the classification of the property. A property
  without `[MaskEmail]` writes the full address, also when its type carries the attribute.

## When the generator writes nothing

- The type is a class or a struct. Their `ToString()` prints no members. `[Secret]`, `[Mask]` and `[MaskEmail]` still
  work for `[LogProperties]`.
- The record declares `ToString()` or `PrintMembers` itself. The compiler then uses the declared method, and the
  generator leaves it alone.
- No marked member is printed, for example a private property with `[Secret]`.

A record with a member with `[Secret]`, `[Mask]` or `[MaskEmail]` that is not `partial` gets the diagnostic [DDD00005](diagnostics.md#ddd00005), and the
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
`SecretAttribute`, `MaskAttribute` and `MaskEmailAttribute` derive from `DataClassificationAttribute` of
`Microsoft.Extensions.Compliance.Abstractions`. Each attribute has a classification:

| Attribute | Classification | Static property |
|---|---|---|
| `[Secret]` | `DTS:Secret` | `SecretAttribute.SecretClassification` |
| `[Mask]`, `[Mask(n)]` | `DTS:Masked` | `MaskAttribute.MaskedClassification` |
| `[MaskEmail]` | `DTS:MaskedEmail` | `MaskEmailAttribute.MaskedEmailClassification` |

The logging generator reads the classification of an attribute type from `new SecretAttribute().Classification`. So
each attribute type has one classification and a constructor without arguments. The e-mail form is therefore an
attribute of its own.

The logging generator writes `<omitted>` for a property with a classification:

```csharp
[LoggerMessage(LogLevel.Information, "Invitation accepted")]
public static partial void InvitationAccepted(ILogger logger, [LogProperties] AcceptInvitationCommand command);
// command.Token=<omitted> ([DTS:Secret]), command.Source=mail
```

The value is left out without further set-up. A `[Mask]` property also gets `<omitted>`, with `[DTS:Masked]` or
`[DTS:MaskedEmail]`.

## Redaction in log properties

Redaction replaces `<omitted>` with the text of a redactor. `SetDDDToolkitRedactors` in `DTS.DDD.Security` registers a
redactor for each classification, so `[LogProperties]` writes the same text as `ToString()`:

```csharp
builder.Logging.EnableRedaction();
builder.Services.AddRedaction(redaction => redaction.SetDDDToolkitRedactors());
// command.Token=***, command.Email=r***@harborworks.test, command.Name=Rhe***
```

- `EnableRedaction` is in the package `Microsoft.Extensions.Telemetry`. The application references it.
- `AddRedaction` is in the package `Microsoft.Extensions.Compliance.Redaction`. `DylansTechStack.DDD` brings it.
- `SecretRedactor` writes `***`. `MaskRedactor` writes `Masking.Start` and `EmailMaskRedactor` writes `Masking.Email`.
- A redactor gets the value and the classification, and not the attribute. `MaskRedactor` therefore keeps the number of
  characters of `SetDDDToolkitRedactors(keep: 3)`, 3 by default, for every `[Mask(n)]`. In the example, `[Mask(4)]`
  prints `Rhea***` in `ToString()` and `Rhe***` in the log property.
- The logger appends `:` and the tag name to each value before it calls the redactor, for example
  `rhea@harborworks.test:command.Email`. `LoggerRedactionOptions.ApplyDiscriminator` turns this on, and it is on by
  default. `MaskRedactor` and `EmailMaskRedactor` read the part before the last `:`.
- A classification without a redactor gets the fallback redactor of `AddRedaction`, which writes an empty string.
  `SetFallbackRedactor<T>()` on the same builder changes it.

## Serilog

Serilog reads the properties of an object with reflection for `{@Command}`. Serilog does not read
`DataClassificationAttribute`. An application that logs with Serilog adds a destructuring policy that leaves out the
properties with `[Secret]` and uses `Masking` for the properties with `[Mask]` and `[MaskEmail]`.
