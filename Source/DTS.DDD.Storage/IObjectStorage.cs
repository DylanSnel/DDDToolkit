namespace DTS.DDD.Storage;

/// <summary>
/// Object storage for server code, with signed URLs for browsers. The application checks access before it calls. A
/// browser or an app reaches an object only through a URL that the server signed.
/// </summary>
/// <remarks>
/// <c>DTS.DDD.Storage.Supabase</c> implements the interface for Supabase Storage. Every refusal of the storage is an
/// <see cref="ObjectStorageException"/>.
/// </remarks>
public interface IObjectStorage
{
    /// <summary>
    /// A signed URL that writes <paramref name="storageObject"/> with one <c>PUT</c>. With <paramref name="overwrite"/>
    /// the upload replaces an object that is there.
    /// </summary>
    Task<SignedUpload> CreateUploadUrlAsync(StorageObject storageObject, bool overwrite, CancellationToken cancellationToken);

    /// <summary>
    /// Signed read URLs for <paramref name="objects"/>, valid for <paramref name="lifetime"/>. An object that the storage
    /// does not have is missing from the result.
    /// </summary>
    Task<IReadOnlyDictionary<StorageObject, Uri>> SignUrlsAsync(IEnumerable<StorageObject> objects, TimeSpan lifetime, CancellationToken cancellationToken);

    /// <summary>
    /// The size and the content type of <paramref name="storageObject"/>, or <see langword="null"/> when the storage has
    /// no such object. A signed upload URL of S3 or Azure Blob does not limit the size, so check the size here after an
    /// upload.
    /// </summary>
    Task<StorageObjectInfo?> GetInfoAsync(StorageObject storageObject, CancellationToken cancellationToken);

    /// <summary>
    /// The first <paramref name="length"/> bytes of <paramref name="storageObject"/>. Fewer bytes when the object is
    /// shorter. <see langword="null"/> when the storage has no such object.
    /// </summary>
    Task<byte[]?> ReadStartAsync(StorageObject storageObject, int length, CancellationToken cancellationToken);

    /// <summary>
    /// The <paramref name="length"/> bytes of <paramref name="storageObject"/> from <paramref name="offset"/>, for a file of
    /// which the server needs a part, such as one tile of a map archive. Fewer bytes when the object ends inside the range,
    /// and no bytes when the object ends before the range. <see langword="null"/> when the storage has no such object.
    /// </summary>
    Task<byte[]?> ReadRangeAsync(StorageObject storageObject, long offset, int length, CancellationToken cancellationToken);

    /// <summary>
    /// Writes <paramref name="content"/> to <paramref name="storageObject"/>, for a file that the server made, such as a
    /// PDF. With <paramref name="overwrite"/> the write replaces an object that is there. Without it, the storage refuses
    /// the write when an object is there. A browser uploads its file through <see cref="CreateUploadUrlAsync"/>.
    /// </summary>
    Task WriteAsync(StorageObject storageObject, ReadOnlyMemory<byte> content, string contentType, bool overwrite, CancellationToken cancellationToken);

    /// <summary>
    /// Copies <paramref name="source"/> to <paramref name="destination"/>, also into another bucket. With
    /// <paramref name="overwrite"/> the copy replaces an object at the destination. Returns <see langword="false"/> when
    /// the storage has no object at <paramref name="source"/>.
    /// </summary>
    Task<bool> CopyAsync(StorageObject source, StorageObject destination, bool overwrite, CancellationToken cancellationToken);

    /// <summary>Deletes <paramref name="storageObject"/>. Deleting an object that is not there is no error.</summary>
    Task DeleteAsync(StorageObject storageObject, CancellationToken cancellationToken);
}
