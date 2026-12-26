using System.Diagnostics;

namespace DTS.DDD.Storage;

/// <summary>
/// An <see cref="IObjectStorage"/> that starts an activity on <see cref="StorageTelemetry.SourceName"/> around each call
/// of <paramref name="inner"/>. The activity is named <c>storage {operation}</c>, such as <c>storage sign-urls</c>. An
/// exception sets the status to Error and writes its type to <c>error.type</c>. <c>AddSupabaseStorage</c> registers
/// the Supabase storage behind this class. Wrap another provider in the same way.
/// </summary>
/// <param name="inner">The storage that does the work.</param>
public sealed class TracedObjectStorage(IObjectStorage inner) : IObjectStorage
{
    /// <inheritdoc />
    public async Task<SignedUpload> CreateUploadUrlAsync(StorageObject storageObject, bool overwrite, CancellationToken cancellationToken)
    {
        using var activity = Start("upload-url", storageObject.Bucket);
        try
        {
            return await inner.CreateUploadUrlAsync(storageObject, overwrite, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<StorageObject, Uri>> SignUrlsAsync(IEnumerable<StorageObject> objects, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(objects);
        var list = objects as IReadOnlyCollection<StorageObject> ?? objects.ToList();
        var buckets = list.Select(o => o.Bucket).Distinct().ToList();

        using var activity = Start("sign-urls", buckets.Count == 1 ? buckets[0] : null);
        activity?.SetTag(StorageTelemetry.Attributes.ObjectCount, list.Count);
        try
        {
            return await inner.SignUrlsAsync(list, lifetime, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<StorageObjectInfo?> GetInfoAsync(StorageObject storageObject, CancellationToken cancellationToken)
    {
        using var activity = Start("info", storageObject.Bucket);
        try
        {
            return await inner.GetInfoAsync(storageObject, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadStartAsync(StorageObject storageObject, int length, CancellationToken cancellationToken)
    {
        using var activity = Start("read-start", storageObject.Bucket);
        try
        {
            return await inner.ReadStartAsync(storageObject, length, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadRangeAsync(StorageObject storageObject, long offset, int length, CancellationToken cancellationToken)
    {
        using var activity = Start("read-range", storageObject.Bucket);
        try
        {
            return await inner.ReadRangeAsync(storageObject, offset, length, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task WriteAsync(StorageObject storageObject, ReadOnlyMemory<byte> content, string contentType, bool overwrite, CancellationToken cancellationToken)
    {
        using var activity = Start("write", storageObject.Bucket);
        try
        {
            await inner.WriteAsync(storageObject, content, contentType, overwrite, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> CopyAsync(StorageObject source, StorageObject destination, bool overwrite, CancellationToken cancellationToken)
    {
        using var activity = Start("copy", source.Bucket);
        try
        {
            return await inner.CopyAsync(source, destination, overwrite, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(StorageObject storageObject, CancellationToken cancellationToken)
    {
        using var activity = Start("delete", storageObject.Bucket);
        try
        {
            await inner.DeleteAsync(storageObject, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Fault(activity, exception))
        {
            // Fault returns false, so this block never runs.
            throw;
        }
    }

    private static Activity? Start(string operation, string? bucket)
    {
        var activity = StorageTelemetry.Source.StartActivity("storage " + operation, ActivityKind.Client);
        activity?.SetTag(StorageTelemetry.Attributes.Operation, operation);
        activity?.SetTag(StorageTelemetry.Attributes.Bucket, bucket);
        return activity;
    }

    // An exception filter that returns false, so the exception keeps its stack and the catch never runs.
    private static bool Fault(Activity? activity, Exception exception)
    {
        if (exception is not OperationCanceledException)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            activity?.SetTag("error.type", exception.GetType().FullName);
        }

        return false;
    }
}
