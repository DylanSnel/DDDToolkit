using System.Net;
using System.Net.Http.Headers;
using DTS.DDD.Storage.Supabase.Tests.Infrastructure;

namespace DTS.DDD.Storage.Supabase.Tests;

/// <summary>The client against Supabase's Storage server, with a private bucket that takes PNG files only.</summary>
public sealed class SupabaseStorageOnStorageTests(SupabaseStorageStack stack)
{
    private static readonly HttpClient Browser = new();

    private static StorageObject NewObject(string name = "avatar.png")
        => new(SupabaseStorageStack.PngBucket, $"{Guid.NewGuid()}/{Guid.NewGuid()}/{name}");

    [Fact]
    public async Task A_browser_uploads_to_the_signed_url_and_the_client_reads_the_png_header()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();

        var upload = await storage.CreateUploadUrlAsync(avatar, overwrite: true, cancellation);
        (await PutAsync(upload.Url, Png.Of(40, 30), "image/png")).Should().Be(HttpStatusCode.OK);

        upload.Url.ToString().Should().StartWith(storage.Address.ToString());
        upload.ExpiresAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddHours(2), TimeSpan.FromMinutes(1));

        var start = await storage.ReadStartAsync(avatar, PngHeader.Length, cancellation);
        PngHeader.TryRead(start, out var header).Should().BeTrue();
        header.Should().Be(new PngHeader(40, 30));
    }

    [Fact]
    public async Task The_bucket_refuses_another_content_type()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();

        var upload = await storage.CreateUploadUrlAsync(avatar, overwrite: true, cancellation);
        (await PutAsync(upload.Url, Png.Of(4, 4), "image/jpeg")).Should().NotBe(HttpStatusCode.OK);

        (await storage.ReadStartAsync(avatar, PngHeader.Length, cancellation)).Should().BeNull();
    }

    [Fact]
    public async Task An_upload_with_overwrite_replaces_the_object()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();

        await PutAsync((await storage.CreateUploadUrlAsync(avatar, overwrite: true, cancellation)).Url, Png.Of(10, 10), "image/png");
        await PutAsync((await storage.CreateUploadUrlAsync(avatar, overwrite: true, cancellation)).Url, Png.Of(20, 5), "image/png");

        PngHeader.TryRead(await storage.ReadStartAsync(avatar, PngHeader.Length, cancellation), out var header).Should().BeTrue();
        header.Should().Be(new PngHeader(20, 5));
    }

    [Fact]
    public async Task Signed_read_urls_cover_the_objects_that_exist_in_one_call_per_bucket()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var first = NewObject();
        var second = NewObject("signature.png");
        var missing = NewObject("missing.png");
        var png = Png.Of(3, 3);
        await PutAsync((await storage.CreateUploadUrlAsync(first, true, cancellation)).Url, png, "image/png");
        await PutAsync((await storage.CreateUploadUrlAsync(second, true, cancellation)).Url, png, "image/png");

        var urls = await storage.SignUrlsAsync([first, second, missing, first], TimeSpan.FromHours(1), cancellation);

        urls.Keys.Should().BeEquivalentTo([first, second]);
        (await Browser.GetByteArrayAsync(urls[first], cancellation)).Should().Equal(png);
    }

    [Fact]
    public async Task Reading_a_missing_object_gives_null()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);

        (await storage.ReadStartAsync(NewObject(), PngHeader.Length, cancellation)).Should().BeNull();
    }

    [Fact]
    public async Task A_range_gives_the_bytes_from_the_offset()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();
        var png = Png.Of(4, 3);
        await storage.WriteAsync(avatar, png, "image/png", overwrite: false, cancellation);

        (await storage.ReadRangeAsync(avatar, 8, 16, cancellation)).Should().Equal(png[8..24]);
        (await storage.ReadRangeAsync(avatar, png.Length - 4, 100, cancellation)).Should().Equal(png[^4..]);
        (await storage.ReadRangeAsync(avatar, png.Length, 10, cancellation)).Should().BeEmpty();
        (await storage.ReadRangeAsync(NewObject(), 8, 16, cancellation)).Should().BeNull();
    }

    [Fact]
    public async Task Delete_removes_the_object_and_a_second_delete_is_no_error()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();
        await PutAsync((await storage.CreateUploadUrlAsync(avatar, true, cancellation)).Url, Png.Of(2, 2), "image/png");

        await storage.DeleteAsync(avatar, cancellation);
        await storage.DeleteAsync(avatar, cancellation);

        (await storage.ReadStartAsync(avatar, PngHeader.Length, cancellation)).Should().BeNull();
    }

    [Fact]
    public async Task A_write_of_the_server_stores_the_bytes_with_their_content_type()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();
        var png = Png.Of(4, 3);

        await storage.WriteAsync(avatar, png, "image/png", overwrite: false, cancellation);

        (await storage.ReadStartAsync(avatar, png.Length, cancellation)).Should().Equal(png);
        (await storage.GetInfoAsync(avatar, cancellation)).Should().Be(new StorageObjectInfo(png.Length, "image/png"));
    }

    [Fact]
    public async Task A_write_replaces_an_object_only_with_overwrite()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();
        var second = Png.Of(5, 5);
        await storage.WriteAsync(avatar, Png.Of(4, 3), "image/png", overwrite: false, cancellation);

        var refused = () => storage.WriteAsync(avatar, second, "image/png", overwrite: false, cancellation);

        await refused.Should().ThrowAsync<SupabaseStorageException>();
        await storage.WriteAsync(avatar, second, "image/png", overwrite: true, cancellation);
        PngHeader.TryRead(await storage.ReadStartAsync(avatar, PngHeader.Length, cancellation), out var png).Should().BeTrue();
        png.Should().Be(new PngHeader(5, 5));
    }

    [Fact]
    public async Task Copy_with_overwrite_replaces_the_destination_and_keeps_the_source()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();
        var upload = new StorageObject(avatar.Bucket, avatar.Path.Replace("avatar.png", "avatar.upload.png"));
        await PutAsync((await storage.CreateUploadUrlAsync(avatar, true, cancellation)).Url, Png.Of(10, 10), "image/png");
        await PutAsync((await storage.CreateUploadUrlAsync(upload, true, cancellation)).Url, Png.Of(30, 20), "image/png");

        (await storage.CopyAsync(upload, avatar, overwrite: true, cancellation)).Should().BeTrue();

        PngHeader.TryRead(await storage.ReadStartAsync(avatar, PngHeader.Length, cancellation), out var copied).Should().BeTrue();
        copied.Should().Be(new PngHeader(30, 20));
        (await storage.ReadStartAsync(upload, PngHeader.Length, cancellation)).Should().NotBeNull();
    }

    [Fact]
    public async Task Copy_without_overwrite_onto_an_object_is_a_refusal()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var first = NewObject();
        var second = NewObject();
        await PutAsync((await storage.CreateUploadUrlAsync(first, true, cancellation)).Url, Png.Of(2, 2), "image/png");
        await PutAsync((await storage.CreateUploadUrlAsync(second, true, cancellation)).Url, Png.Of(3, 3), "image/png");

        var act = () => storage.CopyAsync(first, second, overwrite: false, cancellation);

        await act.Should().ThrowAsync<SupabaseStorageException>();
        PngHeader.TryRead(await storage.ReadStartAsync(second, PngHeader.Length, cancellation), out var kept).Should().BeTrue();
        kept.Should().Be(new PngHeader(3, 3));
    }

    [Fact]
    public async Task Copying_a_missing_object_gives_false()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);

        (await storage.CopyAsync(NewObject("missing.png"), NewObject(), overwrite: true, cancellation)).Should().BeFalse();
    }

    [Fact]
    public async Task The_info_gives_the_size_and_the_content_type_of_an_upload()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);
        var avatar = NewObject();
        var png = Png.Of(64, 48);

        await PutAsync((await storage.CreateUploadUrlAsync(avatar, overwrite: false, cancellation)).Url, png, "image/png");

        (await storage.GetInfoAsync(avatar, cancellation)).Should().Be(new StorageObjectInfo(png.Length, "image/png"));
    }

    [Fact]
    public async Task The_info_of_a_missing_object_is_null()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);

        (await storage.GetInfoAsync(NewObject("missing.png"), cancellation)).Should().BeNull();
    }

    [Fact]
    public async Task The_info_in_a_bucket_that_does_not_exist_is_a_refusal()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);

        var act = () => storage.GetInfoAsync(new StorageObject("no-such-bucket", "a.png"), cancellation);

        await act.Should().ThrowAsync<SupabaseStorageException>();
    }

    [Fact]
    public async Task A_bucket_that_does_not_exist_is_a_refusal()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var storage = await stack.ClientAsync(cancellation);

        var act = () => storage.CreateUploadUrlAsync(new StorageObject("no-such-bucket", "a.png"), true, cancellation);

        (await act.Should().ThrowAsync<SupabaseStorageException>()).Which.Status.Should().Be(400);
    }

    private static async Task<HttpStatusCode> PutAsync(Uri url, byte[] body, string contentType)
    {
        using var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        using var answer = await Browser.PutAsync(url, content, TestContext.Current.CancellationToken);
        return answer.StatusCode;
    }
}
