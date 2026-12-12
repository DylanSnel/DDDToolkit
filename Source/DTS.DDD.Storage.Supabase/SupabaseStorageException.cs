namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// Supabase Storage refused a call of <see cref="SupabaseStorage"/>. The message has the operation, the HTTP status and
/// the error code of Storage. It has no key, no token and no path.
/// </summary>
public sealed class SupabaseStorageException : Exception
{
    internal SupabaseStorageException(string operation, int status, string? code)
        : base($"Supabase Storage refused {operation} with status {status}{(code is null ? "" : $" and code '{code}'")}.")
    {
        Status = status;
        Code = code;
    }

    /// <summary>The HTTP status of the answer.</summary>
    public int Status { get; }

    /// <summary>The <c>error</c> of Storage's answer, such as <c>Bucket not found</c> or <c>InvalidJWT</c>, when it gave one.</summary>
    public string? Code { get; }
}
