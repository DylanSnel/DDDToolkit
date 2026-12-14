namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// A signed upload URL from <see cref="SupabaseStorage.CreateUploadUrlAsync"/>. A client sends the file with
/// <c>PUT</c> to <see cref="Url"/>, with the file's content type, and needs no key.
/// </summary>
/// <param name="Object">The object that the URL writes.</param>
/// <param name="Url">The absolute URL, with the token in its query.</param>
/// <param name="ExpiresAt">When Storage stops taking the URL. Storage sets the lifetime; the platform default is two hours.</param>
public sealed record SignedUpload(StorageObject Object, Uri Url, DateTimeOffset ExpiresAt);
