using DTS.DDD.Exceptions;
using DTS.DDD.Invariants;
using DTS.DDD.Localization;
using DTS.DDD.Results;
using ResultError = DTS.DDD.Results.Error;
using DTS.DDD.Validation;
using HotChocolate;
using HotChocolate.Execution;

namespace DTS.DDD.HotChocolate.Errors;

/// <summary>
/// Turns the toolkit's failure exceptions into GraphQL errors a client can read: one error per exception,
/// with the code of the first failure, in the reader's language.
/// <list type="bullet">
/// <item>
/// <see cref="InvalidValueObjectException"/> becomes one error with the code, message, arguments and <c>field</c> of
/// its first <see cref="ValidationError"/>, and every failure in the <c>failures</c> extension.
/// </item>
/// <item>
/// <see cref="InvariantViolationException"/> becomes one error with the code, message, arguments, <c>entity</c> and
/// <c>entityId</c> of its first <see cref="InvariantViolation"/>, and every violation in the <c>violations</c>
/// extension.
/// </item>
/// <item>
/// <see cref="RefusalException"/> becomes one error with its code, and <c>kind</c> set to its
/// <see cref="RefusalKind"/>, so a client can tell "not allowed" from "not found" without a status code. A
/// refusal that names the input it is about, with <see cref="RefusalException.FieldArgument"/>, has
/// <c>field</c> set to it as well, so a form puts the message where it puts a validation failure's.
/// </item>
/// </list>
/// <para>
/// The Fusion gateway keeps one error per path. Two errors for one field would reach the client as one, so the
/// filter puts every failure of an exception into one error.
/// </para>
/// <para>
/// Every error carries <c>code</c> and <c>arguments</c> in its extensions, so a client branches on the
/// code rather than on the message. The value that was rejected is never repeated back: it may be a
/// password.
/// </para>
/// <para>
/// The message comes from the <see cref="IFailureLocalizer"/> when the application registered one, and is
/// the domain's own sentence otherwise. The language is the current UI culture, which ASP.NET Core's
/// request localization middleware sets per request.
/// </para>
/// <para>Any other error passes through untouched.</para>
/// </summary>
public sealed class FailureErrorFilter : IErrorFilter
{
    private readonly IFailureLocalizer? _localizer;
    private readonly EnumValueSpelling _kindSpelling;

    /// <summary>
    /// Creates the filter for a schema that spells its enum values as HotChocolate does: a refusal's <c>kind</c>
    /// is <c>NOT_PERMITTED</c>. <see cref="DependencyInjection.AddDDDToolkitErrors"/> builds it with the schema's
    /// own spelling instead, where the schema has one.
    /// </summary>
    /// <param name="localizer">Phrases the failures, or <see langword="null"/> to keep the domain's own messages.</param>
    public FailureErrorFilter(IFailureLocalizer? localizer = null)
        : this(localizer, EnumValueSpelling.UpperSnakeCase)
    {
    }

    /// <summary>
    /// Creates the filter for a schema whose enum values are spelled <paramref name="kindSpelling"/>: a refusal's
    /// <c>kind</c> is spelled the same way, <c>not_permitted</c> or <c>NOT_PERMITTED</c>, so a client reads one
    /// spelling of <see cref="RefusalKind"/> whether it arrives in an error's extensions or in a mutation's
    /// payload. For a schema with naming conventions of its own, which registers the filter itself.
    /// </summary>
    /// <param name="localizer">Phrases the failures, or <see langword="null"/> to keep the domain's own messages.</param>
    /// <param name="kindSpelling">How a refusal's <c>kind</c> is spelled.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kindSpelling"/> is not one of the two spellings.</exception>
    public FailureErrorFilter(IFailureLocalizer? localizer, EnumValueSpelling kindSpelling)
    {
        _localizer = localizer;
        _kindSpelling = EnumValueSpellings.Checked(kindSpelling, nameof(kindSpelling));
    }

    /// <summary>
    /// The extension naming the property a validation failure belongs to, and the input a refusal is about when
    /// it names one (<see cref="RefusalException.FieldArgument"/>).
    /// </summary>
    public const string FieldExtension = "field";

    /// <summary>The extension naming the entity type that reported a violation.</summary>
    public const string EntityExtension = "entity";

    /// <summary>The extension holding the id of the entity that reported a violation.</summary>
    public const string EntityIdExtension = "entityId";

    /// <summary>
    /// The extension listing every failure of an invalid value, each with <c>code</c>, <c>message</c>,
    /// <c>field</c> and <c>arguments</c>.
    /// </summary>
    public const string FailuresExtension = "failures";

    /// <summary>
    /// The extension listing every violation of a broken rule, each with <c>code</c>, <c>message</c>,
    /// <c>entity</c>, <c>entityId</c> and <c>arguments</c>.
    /// </summary>
    public const string ViolationsExtension = "violations";

    /// <summary>The extension holding the values the message was built from.</summary>
    public const string ArgumentsExtension = "arguments";

    /// <summary>The extension naming a refusal's <see cref="RefusalKind"/>.</summary>
    public const string KindExtension = "kind";

    /// <inheritdoc />
    public IError OnError(IError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return error.Exception switch
        {
            InvalidValueObjectException invalid => FromValidation(error, FailureValues.Failures(invalid)),
            InvariantViolationException broken => FromViolations(error, FailureValues.Violations(broken)),
            RefusalException refusal => FromRefusal(error, refusal),
            ErrorException failed => FromError(error, failed.Error),
            _ => error,
        };
    }

    private IError FromValidation(IError error, IReadOnlyList<ValidationError> failures)
    {
        var first = failures[0];
        var builder = ErrorBuilder.FromError(error)
            .SetMessage(_localizer?.Localize(first) ?? first.Message)
            .SetCode(first.Code ?? ValidationError.UnspecifiedCode)
            .SetExtension(ArgumentsExtension, FailureValues.AsExtension(first.Arguments))
            .SetExtension(FailuresExtension, failures.Select(ValidationExtension).ToList());

        if (!string.IsNullOrEmpty(first.PropertyName))
        {
            builder.SetExtension(FieldExtension, first.PropertyName);
        }

        return builder.Build();
    }

    private Dictionary<string, object?> ValidationExtension(ValidationError failure)
        => new(StringComparer.Ordinal)
        {
            ["code"] = failure.Code ?? ValidationError.UnspecifiedCode,
            ["message"] = _localizer?.Localize(failure) ?? failure.Message,
            [FieldExtension] = string.IsNullOrEmpty(failure.PropertyName) ? null : failure.PropertyName,
            [ArgumentsExtension] = FailureValues.AsExtension(failure.Arguments),
        };

    private IError FromViolations(IError error, IReadOnlyList<InvariantViolation> violations)
    {
        var first = violations[0];
        var builder = ErrorBuilder.FromError(error)
            .SetMessage(_localizer?.Localize(first) ?? first.Message)
            .SetCode(first.Code)
            .SetExtension(ArgumentsExtension, FailureValues.AsExtension(first.Arguments))
            .SetExtension(ViolationsExtension, violations.Select(ViolationExtension).ToList());

        if (first.EntityType is not null)
        {
            builder.SetExtension(EntityExtension, first.EntityType.Name);
        }

        if (first.EntityId is not null)
        {
            builder.SetExtension(EntityIdExtension, first.EntityId.ToString());
        }

        return builder.Build();
    }

    private Dictionary<string, object?> ViolationExtension(InvariantViolation violation)
        => new(StringComparer.Ordinal)
        {
            ["code"] = violation.Code,
            ["message"] = _localizer?.Localize(violation) ?? violation.Message,
            [EntityExtension] = violation.EntityType?.Name,
            [EntityIdExtension] = violation.EntityId?.ToString(),
            [ArgumentsExtension] = FailureValues.AsExtension(violation.Arguments),
        };

    private IError FromRefusal(IError error, RefusalException refusal)
    {
        var builder = ErrorBuilder.FromError(error)
            .SetMessage(_localizer?.Localize(refusal) ?? refusal.Message)
            .SetCode(refusal.Code)
            .SetExtension(KindExtension, Kind(refusal.Kind))
            .SetExtension(ArgumentsExtension, FailureValues.AsExtension(refusal.Arguments));

        // The input the refusal is about, where it names one: what RefusalError.field answers in a mutation's
        // payload, and where a validation failure names its property, so a client reads one place either way.
        if (FailureValues.TextOf(refusal.Arguments, RefusalException.FieldArgument) is { Length: > 0 } field)
        {
            builder.SetExtension(FieldExtension, field);
        }

        return builder.Build();
    }

    // The error of a failed result, read with Result<T>.Value or ThrowIfFailure: the same extensions as a refusal, and
    // for an InvalidError with failures the same error as an invalid value object gives.
    private IError FromError(IError error, ResultError failed)
    {
        if (failed is InvalidError { Failures.Count: > 0 } invalid)
        {
            return FromValidation(error, invalid.Failures);
        }

        var builder = ErrorBuilder.FromError(error)
            .SetMessage(_localizer?.Localize(failed) ?? failed.Message)
            .SetCode(failed.Code)
            .SetExtension(KindExtension, EnumValueSpellings.Spell(KindOf(failed), _kindSpelling))
            .SetExtension(ArgumentsExtension, FailureValues.AsExtension(failed.Arguments));
        if (failed.Field is { Length: > 0 } field)
        {
            builder.SetExtension(FieldExtension, field);
        }

        return builder.Build();
    }

    // The kind of an error by its type: the four kinds of a refusal, and Unexpected.
    private static string KindOf(ResultError error) => error switch
    {
        InvalidError => nameof(RefusalKind.Invalid),
        NotPermittedError => nameof(RefusalKind.NotPermitted),
        NotFoundError => nameof(RefusalKind.NotFound),
        ConflictError => nameof(RefusalKind.Conflict),
        _ => "Unexpected",
    };

    /// <summary>The kind as the schema spells its enum values.</summary>
    private string Kind(RefusalKind kind) => EnumValueSpellings.Spell(kind.ToString(), _kindSpelling);
}
