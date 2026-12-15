namespace DTS.DDD.Storage;

/// <summary>
/// A refusal of the object storage, such as a bucket that does not exist. The message has no key, no token and no path.
/// A failure to reach the storage is the <see cref="HttpRequestException"/> of the client.
/// </summary>
public abstract class ObjectStorageException : Exception
{
    /// <summary>A refusal with the HTTP status and the storage's error code.</summary>
    protected ObjectStorageException(string message, int status, string? code)
        : base(message)
    {
        Status = status;
        Code = code;
    }

    /// <summary>The HTTP status of the answer.</summary>
    public int Status { get; }

    /// <summary>The error code of the storage, such as <c>InvalidRequest</c> of Supabase Storage, or <see langword="null"/>.</summary>
    public string? Code { get; }
}
