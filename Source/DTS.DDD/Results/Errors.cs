using DTS.DDD.Exceptions;
using DTS.DDD.Validation;

namespace DTS.DDD.Results;

/// <summary>The errors the toolkit makes from its exceptions, so code that throws and code that returns a result meet.</summary>
public static class Errors
{
    /// <summary>The code of the error made from an <see cref="InvalidValueObjectException"/>.</summary>
    public const string ValueInvalidCode = ValidationError.UnspecifiedCode;

    /// <summary>
    /// The error <paramref name="exception"/> stands for, or null for an exception that is no error of a caller: the
    /// error of an <see cref="ErrorException"/>, and an <see cref="InvalidValueObjectException"/> as an
    /// <see cref="InvalidError"/> with its failures.
    /// </summary>
    public static Error? FromException(Exception exception) => exception switch
    {
        ErrorException wrapped => wrapped.Error,
        InvalidValueObjectException invalid => FromInvalidValueObject(invalid),
        _ => null,
    };

    /// <summary>
    /// A new error of <paramref name="kind"/>, for code that reads the kind from data, such as the kind an index declares
    /// with <c>RefusesAs</c>. Code that knows the kind writes the error type, or an <c>[ErrorCode]</c> record.
    /// </summary>
    /// <param name="kind">The kind, which decides the error type.</param>
    /// <param name="code">The stable code.</param>
    /// <param name="message">The English message.</param>
    /// <param name="arguments">The values the message was built from, by name.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not one of the five kinds.</exception>
    public static Error Create(ErrorKind kind, string code, string message, IEnumerable<KeyValuePair<string, object?>>? arguments = null) => kind switch
    {
        ErrorKind.Invalid => new InvalidError(code, message, arguments: arguments),
        ErrorKind.NotPermitted => new NotPermittedError(code, message, arguments),
        ErrorKind.NotFound => new NotFoundError(code, message, arguments),
        ErrorKind.Conflict => new ConflictError(code, message, arguments),
        ErrorKind.Unexpected => new UnexpectedError(code, message, arguments),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "An error is Invalid, NotPermitted, NotFound, Conflict or Unexpected."),
    };

    /// <summary>The kind of <paramref name="error"/>, read from the error type. An error of no other kind is <see cref="ErrorKind.Unexpected"/>.</summary>
    /// <param name="error">The error.</param>
    public static ErrorKind KindOf(Error error) => error switch
    {
        null => throw new ArgumentNullException(nameof(error)),
        InvalidError => ErrorKind.Invalid,
        NotPermittedError => ErrorKind.NotPermitted,
        NotFoundError => ErrorKind.NotFound,
        ConflictError => ErrorKind.Conflict,
        _ => ErrorKind.Unexpected,
    };

    /// <summary>
    /// The error of an invalid value object: <see cref="ValueInvalidCode"/>, with the name of the value object as the
    /// argument <see cref="ValidationError.ValueObjectArgument"/> and its failures.
    /// </summary>
    public static InvalidError FromInvalidValueObject(InvalidValueObjectException invalid)
    {
        ArgumentNullException.ThrowIfNull(invalid);
        return InvalidValueObject(invalid.ObjectType, invalid.Errors);
    }

    /// <summary>
    /// The error of an invalid value object of <paramref name="objectType"/> with <paramref name="failures"/>, the same
    /// error that <see cref="FromInvalidValueObject"/> makes from the exception.
    /// </summary>
    /// <param name="objectType">The value object type, such as <c>EmailAddress</c>.</param>
    /// <param name="failures">The failures of the validation run.</param>
    public static InvalidError InvalidValueObject(Type objectType, IReadOnlyList<ValidationError> failures)
    {
        ArgumentNullException.ThrowIfNull(objectType);
        return new InvalidError(
            ValueInvalidCode,
            InvalidValueObjectException.Describe(objectType, failures),
            failures ?? [],
            [new(ValidationError.ValueObjectArgument, objectType.Name)]);
    }
}