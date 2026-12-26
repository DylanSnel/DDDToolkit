using System.Collections.Concurrent;
using System.Diagnostics;

namespace DTS.DDD.Storage.Supabase.Tests;

/// <summary><see cref="TracedObjectStorage"/> starts one activity per call, with the bucket and without the path.</summary>
public sealed class TracedObjectStorageTests : IDisposable
{
    private static readonly StorageObject Photo = new("files", "tenancy/harbor-works/ada/photo.jpg");

    private readonly ConcurrentBag<Activity> _stopped = [];
    private readonly ActivityListener _listener;
    private const string TestSourceName = "DTS.DDD.Storage.Supabase.Tests.Traced";

    private readonly ActivitySource _test = new(TestSourceName);

    public TracedObjectStorageTests()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == StorageTelemetry.SourceName || source.Name == TestSourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.Source.Name == StorageTelemetry.SourceName)
                {
                    _stopped.Add(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose()
    {
        _listener.Dispose();
        _test.Dispose();
    }

    private Activity Only(ActivityTraceId trace) => _stopped.Single(activity => activity.TraceId == trace);

    [Fact]
    public async Task A_call_gets_an_activity_with_the_operation_and_the_bucket_and_no_path()
    {
        var storage = new TracedObjectStorage(new FakeStorage());

        using var test = _test.StartActivity("test");
        await storage.GetInfoAsync(Photo, TestContext.Current.CancellationToken);

        var activity = Only(test!.TraceId);
        activity.DisplayName.Should().Be("storage info");
        activity.Kind.Should().Be(ActivityKind.Client);
        activity.GetTagItem(StorageTelemetry.Attributes.Operation).Should().Be("info");
        activity.GetTagItem(StorageTelemetry.Attributes.Bucket).Should().Be("files");
        activity.Status.Should().Be(ActivityStatusCode.Unset);
        activity.TagObjects.Select(tag => tag.Value?.ToString()).Should().NotContain(value => value != null && value.Contains("photo.jpg"));
    }

    [Fact]
    public async Task Signing_counts_the_objects()
    {
        var storage = new TracedObjectStorage(new FakeStorage());

        using var test = _test.StartActivity("test");
        await storage.SignUrlsAsync([Photo, new StorageObject("files", "tenancy/harbor-works/rhea/photo.jpg")], TimeSpan.FromMinutes(5), TestContext.Current.CancellationToken);

        var activity = Only(test!.TraceId);
        activity.DisplayName.Should().Be("storage sign-urls");
        activity.GetTagItem(StorageTelemetry.Attributes.ObjectCount).Should().Be(2);
    }

    [Fact]
    public async Task A_write_gets_an_activity_with_the_name_write()
    {
        var storage = new TracedObjectStorage(new FakeStorage());

        using var test = _test.StartActivity("test");
        await storage.WriteAsync(Photo, new byte[] { 1 }, "image/jpeg", overwrite: false, TestContext.Current.CancellationToken);

        Only(test!.TraceId).DisplayName.Should().Be("storage write");
    }

    [Fact]
    public async Task A_read_of_a_range_gets_an_activity_with_the_name_read_range()
    {
        var storage = new TracedObjectStorage(new FakeStorage());

        using var test = _test.StartActivity("test");
        await storage.ReadRangeAsync(Photo, 5, 3, TestContext.Current.CancellationToken);

        Only(test!.TraceId).DisplayName.Should().Be("storage read-range");
    }

    [Fact]
    public async Task A_failed_call_sets_the_status_to_Error()
    {
        var storage = new TracedObjectStorage(new FakeStorage { Fail = true });

        using var test = _test.StartActivity("test");
        await FluentActions.Awaiting(() => storage.DeleteAsync(Photo, TestContext.Current.CancellationToken))
            .Should().ThrowAsync<InvalidOperationException>();

        var activity = Only(test!.TraceId);
        activity.Status.Should().Be(ActivityStatusCode.Error);
        activity.GetTagItem("error.type").Should().Be(typeof(InvalidOperationException).FullName);
    }

    private sealed class FakeStorage : IObjectStorage
    {
        public bool Fail { get; init; }

        public Task<SignedUpload> CreateUploadUrlAsync(StorageObject storageObject, bool overwrite, CancellationToken cancellationToken)
            => Task.FromResult(new SignedUpload(storageObject, new Uri("https://storage.example/upload?token=fake-token"), DateTimeOffset.UnixEpoch));

        public Task<IReadOnlyDictionary<StorageObject, Uri>> SignUrlsAsync(IEnumerable<StorageObject> objects, TimeSpan lifetime, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<StorageObject, Uri>>(objects.Distinct().ToDictionary(o => o, _ => new Uri("https://storage.example/read?token=fake-token")));

        public Task<StorageObjectInfo?> GetInfoAsync(StorageObject storageObject, CancellationToken cancellationToken)
            => Task.FromResult<StorageObjectInfo?>(new StorageObjectInfo(10, "image/jpeg"));

        public Task<byte[]?> ReadStartAsync(StorageObject storageObject, int length, CancellationToken cancellationToken)
            => Task.FromResult<byte[]?>([]);

        public Task<byte[]?> ReadRangeAsync(StorageObject storageObject, long offset, int length, CancellationToken cancellationToken)
            => Task.FromResult<byte[]?>([]);

        public Task WriteAsync(StorageObject storageObject, ReadOnlyMemory<byte> content, string contentType, bool overwrite, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task<bool> CopyAsync(StorageObject source, StorageObject destination, bool overwrite, CancellationToken cancellationToken)
            => Task.FromResult(true);

        public Task DeleteAsync(StorageObject storageObject, CancellationToken cancellationToken)
            => Fail ? throw new InvalidOperationException("failed") : Task.CompletedTask;
    }
}
