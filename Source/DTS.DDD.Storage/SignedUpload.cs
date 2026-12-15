namespace DTS.DDD.Storage;

/// <summary>
/// A signed upload URL from <see cref="IObjectStorage.CreateUploadUrlAsync"/>. A client sends the file with
/// <c>PUT</c> to <see cref="Url"/>, with the file's content type, and needs no key.
/// </summary>
/// <param name="Object">The object that the URL writes.</param>
/// <param name="Url">The absolute URL, with the token in its query.</param>
/// <param name="ExpiresAt">When the storage stops taking the URL. The storage sets the lifetime. Supabase's platform default is two hours.</param>
public sealed record SignedUpload(StorageObject Object, Uri Url, DateTimeOffset ExpiresAt);
