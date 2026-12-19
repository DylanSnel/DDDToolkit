namespace DTS.DDD.Results;

/// <summary>
/// The kind of an <see cref="Error"/>, one per error type. An edge maps the kind to a response, such as an HTTP status
/// or the <c>kind</c> of a GraphQL error. <see cref="Errors.KindOf"/> reads it from an error.
/// </summary>
public enum ErrorKind
{
    /// <summary><see cref="InvalidError"/>: the request is not acceptable, such as a name that is too long. Usually a 400.</summary>
    Invalid,

    /// <summary><see cref="NotPermittedError"/>: the caller may not do this. Usually a 403.</summary>
    NotPermitted,

    /// <summary><see cref="NotFoundError"/>: something the request names does not exist, or the caller may not see it. Usually a 404.</summary>
    NotFound,

    /// <summary><see cref="ConflictError"/>: the state does not allow the change, such as an archived item. Usually a 409.</summary>
    Conflict,

    /// <summary><see cref="UnexpectedError"/>: another service or the database does not answer. Usually a 500.</summary>
    Unexpected,
}
