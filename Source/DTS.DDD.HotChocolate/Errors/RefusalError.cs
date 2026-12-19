using DTS.DDD.Results;
using HotChocolate.Resolvers;
using Error = DTS.DDD.Results.Error;

namespace DTS.DDD.HotChocolate.Errors;

/// <summary>
/// A refused command, as an error in the mutation's payload: the error's code, its kind, its message and the
/// values the message was built from.
/// <code>
/// type RefusalError implements CodedError {
///   code: String!
///   message: String!
///   arguments: [FailureArgument!]!
///   kind: ErrorKind!
///   field: String
/// }
/// </code>
/// <para>
/// HotChocolate makes it of an <see cref="ErrorException"/> that a mutation's resolver throws, such as the refusal of
/// an access check. A resolver that returns a failed <see cref="Result{T}"/> gives a top-level coded error instead,
/// through <c>AddDDDToolkitErrors()</c>.
/// </para>
/// </summary>
[GraphQLDescription("A command that was refused before anything changed: the error's code, its kind, its message and the values the message was built from.")]
public sealed class RefusalError : ICodedError
{
    private readonly Error _error;

    private RefusalError(Error error)
    {
        _error = error;
        Arguments = FailureValues.AsList(error.Arguments);
    }

    /// <summary>The factory HotChocolate's mutation conventions look for: the error a thrown <see cref="ErrorException"/> becomes.</summary>
    /// <param name="exception">The exception a mutation's resolver threw.</param>
    public static RefusalError CreateErrorFrom(ErrorException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return new RefusalError(exception.Error);
    }

    /// <summary>The error's <see cref="Results.Error.Code"/>.</summary>
    [GraphQLDescription("The rule that refused, stable across releases and languages: what a client branches on.")]
    public string Code => _error.Code;

    /// <summary>The kind of the error, so a client tells "not allowed" from "not found" without a status code.</summary>
    [GraphQLDescription("The kind of the error, so a client tells \"not allowed\" from \"not found\" without a status code.")]
    public ErrorKind Kind => Results.Errors.KindOf(_error);

    /// <summary>
    /// The input the error is about, when it names one with <see cref="Results.Error.FieldArgument"/>:
    /// where a form puts the message. <see langword="null"/> for an error about the command as a whole.
    /// </summary>
    [GraphQLDescription("The input the refusal is about, where a form puts the message. Null for a refusal about the command as a whole.")]
    public string? Field => FailureValues.TextOf(_error.Arguments, Error.FieldArgument);

    /// <inheritdoc />
    [GraphQLDescription(ErrorDescriptions.Arguments)]
    public IReadOnlyList<FailureArgument> Arguments { get; }

    /// <inheritdoc />
    [GraphQLDescription(ErrorDescriptions.Message)]
    public string GetMessage(IResolverContext context)
        => FailureValues.Localizer(context)?.Localize(_error) ?? _error.Message;
}
