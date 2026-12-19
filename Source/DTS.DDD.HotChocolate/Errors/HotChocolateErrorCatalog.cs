using DTS.DDD.Results;

// ConcurrencyConflictError.ConcurrencyConflict has no [ErrorCode] record. SchemaErrorCodes reads it here.
[assembly: ErrorCatalog(typeof(DTS.DDD.HotChocolate.Errors.HotChocolateErrorCatalog))]

namespace DTS.DDD.HotChocolate.Errors;

/// <summary>The errors that this package returns without an <c>[ErrorCode]</c> record.</summary>
internal sealed class HotChocolateErrorCatalog : IErrorCatalog
{
    public static IEnumerable<DTS.DDD.Results.Error> Errors =>
    [
        new ConflictError(
            ConcurrencyConflictError.ConcurrencyConflict,
            "Somebody else changed this after you read it, or the version you expected is not the one that is stored."),
    ];
}
