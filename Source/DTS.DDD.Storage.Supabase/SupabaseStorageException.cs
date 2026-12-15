namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// Supabase Storage refused a call of <see cref="SupabaseStorage"/>. The message has the operation, the HTTP status and
/// the error code of Storage. It has no key, no token and no path.
/// </summary>
public sealed class SupabaseStorageException : ObjectStorageException
{
    internal SupabaseStorageException(string operation, int status, string? code)
        : base($"Supabase Storage refused {operation} with status {status}{(code is null ? "" : $" and code '{code}'")}.", status, code)
    {
    }
}
