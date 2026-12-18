namespace DTS.DDD.Results;

/// <summary>Reads the kind of an <see cref="Error"/>.</summary>
public static class ErrorExtensions
{
    /// <summary>The kind of <paramref name="error"/>, read from its type, such as <see cref="ErrorKind.NotFound"/> for a <see cref="NotFoundError"/>.</summary>
    /// <param name="error">The error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is null.</exception>
    public static ErrorKind Kind(this Error error) => Errors.KindOf(error);
}
