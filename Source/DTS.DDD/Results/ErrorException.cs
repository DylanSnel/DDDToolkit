using DTS.DDD.Exceptions;

namespace DTS.DDD.Results;

/// <summary>
/// An <see cref="Error"/> as an exception, for code that has no result to return it in: <see cref="Result{T}.Value"/> of
/// a failure, an access check in the pipeline, or a save that the database refused. The mediator and the GraphQL edge
/// turn it back into the error.
/// </summary>
public sealed class ErrorException : DDDToolkitException
{
    /// <summary>The exception of <paramref name="error"/>.</summary>
    /// <param name="error">The error.</param>
    /// <param name="innerException">The exception the error was made of, such as the database's own error, for a log to show.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is null.</exception>
    public ErrorException(Error error, Exception? innerException = null)
        : base((error ?? throw new ArgumentNullException(nameof(error))).Message, innerException)
        => Error = error;

    /// <summary>The error.</summary>
    public Error Error { get; }
}
