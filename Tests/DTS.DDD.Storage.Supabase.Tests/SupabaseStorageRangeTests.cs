using System.Net;

namespace DTS.DDD.Storage.Supabase.Tests;

/// <summary>A range request to a server that sends the complete object.</summary>
public sealed class SupabaseStorageRangeTests
{
    private static readonly StorageObject Archive = new("site-maps", "harbor-works.pmtiles");

    [Fact]
    public async Task A_complete_object_for_a_range_after_the_start_is_refused_and_not_read()
    {
        var body = new CountingStream();
        using var storage = StorageWith(body);

        var read = () => storage.ReadRangeAsync(Archive, 1_000_000, 100, TestContext.Current.CancellationToken);

        (await read.Should().ThrowAsync<SupabaseStorageException>()).Which.Status.Should().Be(200);
        body.BytesRead.Should().Be(0);
    }

    [Fact]
    public async Task A_complete_object_for_a_range_at_the_start_is_read_up_to_the_length()
    {
        var body = new CountingStream();
        using var storage = StorageWith(body);

        (await storage.ReadRangeAsync(Archive, 0, 100, TestContext.Current.CancellationToken)).Should().HaveCount(100);

        body.BytesRead.Should().Be(100);
    }

    private static SupabaseStorage StorageWith(Stream body)
        => new(new SupabaseStorageOptions { ProjectUrl = "https://ref.supabase.co" }, "sb_secret_fake", new CompleteObject(body));

    private sealed class CompleteObject(Stream body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(body) });
    }

    /// <summary>A stream without an end that counts the bytes it gave.</summary>
    private sealed class CountingStream : Stream
    {
        public long BytesRead { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => BytesRead; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            BytesRead += count;
            return count;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
