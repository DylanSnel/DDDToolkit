using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// Supabase Storage for server code. Every call sends the project's secret key, so Storage applies no policy of
/// <c>storage.objects</c>. The application checks access before it calls.
/// </summary>
/// <remarks>
/// <para>
/// A browser or an app reaches an object only through a signed URL: <see cref="CreateUploadUrlAsync"/> for a
/// <c>PUT</c> of the file, and <see cref="SignUrlsAsync"/> for a <c>GET</c>. A bucket without policies for
/// <c>authenticated</c> gives a client nothing else.
/// </para>
/// <para>
/// The client follows no redirect, so the key goes to Storage's address only. It retries nothing and logs nothing. The
/// key travels in the headers <c>apikey</c> and <c>Authorization</c>, and never in a URL.
/// </para>
/// </remarks>
public sealed class SupabaseStorage : IObjectStorage, IDisposable
{
    private readonly HttpClient _http;
    private readonly Uri _storage;

    /// <summary>A client for the project that <paramref name="options"/> names.</summary>
    /// <param name="options">Where Storage answers. Read now.</param>
    /// <param name="secretKey">
    /// The project's secret key (<c>sb_secret_...</c>, or the legacy <c>service_role</c> key), or on a bare storage
    /// container a token with the role <c>service_role</c>.
    /// </param>
    /// <param name="handler">
    /// What sends the requests, for a proxy or a test. It stays the caller's to dispose. A handler of the runtime that
    /// follows redirects is refused.
    /// </param>
    /// <exception cref="ArgumentException">The address, the key or the handler is refused. The message repeats neither the key nor the address.</exception>
    public SupabaseStorage(SupabaseStorageOptions options, string secretKey, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _storage = options.Address();
        var key = SecretKeyOf(secretKey);

        _http = handler is null
            ? new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) }, disposeHandler: true)
            : new HttpClient(FollowingNoRedirect(handler), disposeHandler: false);
        _http.DefaultRequestHeaders.TryAddWithoutValidation("apikey", key);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
    }

    /// <summary>The address that every call and every signed URL starts with, such as <c>https://ref.supabase.co/storage/v1/</c>.</summary>
    public Uri Address => _storage;

    /// <summary>
    /// A signed URL that writes <paramref name="storageObject"/> with one <c>PUT</c>. With <paramref name="overwrite"/>
    /// the upload replaces an object that is there. The bucket's size limit and allowed content types apply to the upload.
    /// </summary>
    /// <exception cref="SupabaseStorageException">Storage refused, for example because the bucket does not exist.</exception>
    public async Task<SignedUpload> CreateUploadUrlAsync(StorageObject storageObject, bool overwrite, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Route($"object/upload/sign/{storageObject.Bucket}/{Escaped(storageObject)}"));
        request.Headers.TryAddWithoutValidation("x-upsert", overwrite ? "true" : "false");
        var answer = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        answer.ThrowUnlessSucceeded("signing an upload URL");

        using var json = JsonDocument.Parse(answer.Body);
        var relative = json.RootElement.GetProperty("url").GetString()
            ?? throw new SupabaseStorageException("signing an upload URL", answer.Status, "no url");
        var url = Absolute(relative);
        return new SignedUpload(storageObject, url, ExpiryOf(url));
    }

    /// <summary>
    /// Signed read URLs for <paramref name="objects"/>, valid for <paramref name="lifetime"/>. Sends one request per
    /// bucket. An object that Storage does not have is missing from the result.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime"/> is shorter than one second.</exception>
    /// <exception cref="SupabaseStorageException">Storage refused a request.</exception>
    public async Task<IReadOnlyDictionary<StorageObject, Uri>> SignUrlsAsync(IEnumerable<StorageObject> objects, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentOutOfRangeException.ThrowIfLessThan(lifetime, TimeSpan.FromSeconds(1));

        var signed = new Dictionary<StorageObject, Uri>();
        foreach (var bucket in objects.Distinct().GroupBy(o => o.Bucket))
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(new { expiresIn = (int)lifetime.TotalSeconds, paths = bucket.Select(o => o.Path).ToArray() });
            using var request = new HttpRequestMessage(HttpMethod.Post, Route("object/sign/" + bucket.Key)) { Content = JsonContent(body) };
            var answer = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            answer.ThrowUnlessSucceeded("signing read URLs");

            using var json = JsonDocument.Parse(answer.Body);
            foreach (var item in json.RootElement.EnumerateArray())
            {
                if (item.TryGetProperty("signedURL", out var url) && url.GetString() is { Length: > 0 } relative
                    && item.TryGetProperty("path", out var path) && path.GetString() is { } objectPath
                    && (!item.TryGetProperty("error", out var error) || error.ValueKind == JsonValueKind.Null))
                {
                    signed[new StorageObject(bucket.Key, objectPath)] = Absolute(relative);
                }
            }
        }

        return signed;
    }

    /// <summary>
    /// The size and the content type of <paramref name="storageObject"/>, from the route <c>object/info</c> of
    /// Storage. <see langword="null"/> when Storage has no such object.
    /// </summary>
    /// <exception cref="SupabaseStorageException">Storage refused, for example because the bucket does not exist.</exception>
    public async Task<StorageObjectInfo?> GetInfoAsync(StorageObject storageObject, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Route($"object/info/authenticated/{storageObject.Bucket}/{Escaped(storageObject)}"));
        var answer = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (answer.IsNotFound)
        {
            return null;
        }

        answer.ThrowUnlessSucceeded("reading the info of an object");
        using var json = JsonDocument.Parse(answer.Body);
        var root = json.RootElement;

        // Storage gives size and content_type at the top. Older versions give them in metadata as size and mimetype.
        var metadata = root.TryGetProperty("metadata", out var inner) && inner.ValueKind == JsonValueKind.Object ? inner : default;
        var size = Number(root, "size") ?? Number(metadata, "size")
            ?? throw new SupabaseStorageException("reading the info of an object", answer.Status, "no size");
        var contentType = Text(root, "content_type") ?? Text(metadata, "mimetype") ?? Text(metadata, "contentType");
        return new StorageObjectInfo(size, contentType);

        static long? Number(JsonElement element, string name)
            => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)
                ? number
                : null;

        static string? Text(JsonElement element, string name)
            => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text
                ? text
                : null;
    }

    /// <summary>
    /// The first <paramref name="length"/> bytes of <paramref name="storageObject"/>, with a range request. Fewer bytes
    /// when the object is shorter. <see langword="null"/> when Storage has no such object.
    /// </summary>
    /// <exception cref="SupabaseStorageException">Storage refused.</exception>
    public Task<byte[]?> ReadStartAsync(StorageObject storageObject, int length, CancellationToken cancellationToken)
        => ReadRangeAsync(storageObject, 0, length, cancellationToken);

    /// <summary>
    /// The <paramref name="length"/> bytes of <paramref name="storageObject"/> from <paramref name="offset"/>, with a range
    /// request. Fewer bytes when the object ends inside the range, and no bytes when the object ends before the range.
    /// <see langword="null"/> when Storage has no such object.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="offset"/> is negative, or <paramref name="length"/> is less than one.</exception>
    /// <exception cref="SupabaseStorageException">
    /// Storage refused, or answered a range after the start with the complete object. The method then reads no byte of the body.
    /// </exception>
    public async Task<byte[]?> ReadRangeAsync(StorageObject storageObject, long offset, int length, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);

        using var request = new HttpRequestMessage(HttpMethod.Get, Route($"object/authenticated/{storageObject.Bucket}/{Escaped(storageObject)}"));
        request.Headers.Range = new RangeHeaderValue(offset, offset + length - 1);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.OK && offset > 0)
        {
            throw new SupabaseStorageException("reading a range of an object", (int)response.StatusCode, "range ignored");
        }

        if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.PartialContent)
        {
            var buffer = new byte[length];
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var read = await stream.ReadAtLeastAsync(buffer, length, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
            return read == length ? buffer : buffer[..read];
        }

        var answer = new Answer((int)response.StatusCode, await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false));
        if (answer.IsNotFound)
        {
            return null;
        }

        if (answer.IsAfterTheEnd)
        {
            return [];
        }

        answer.ThrowUnlessSucceeded("reading an object");
        return null;
    }

    /// <summary>
    /// Writes <paramref name="content"/> to <paramref name="storageObject"/> with one <c>POST</c>. With
    /// <paramref name="overwrite"/> the write replaces an object that is there. The bucket's size limit and allowed content
    /// types apply to the write.
    /// </summary>
    /// <exception cref="SupabaseStorageException">
    /// Storage refused, for example because an object is there and <paramref name="overwrite"/> is <see langword="false"/>.
    /// </exception>
    public async Task WriteAsync(StorageObject storageObject, ReadOnlyMemory<byte> content, string contentType, bool overwrite, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Route($"object/{storageObject.Bucket}/{Escaped(storageObject)}"))
        {
            Content = new ReadOnlyMemoryContent(content),
        };
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        request.Headers.TryAddWithoutValidation("x-upsert", overwrite ? "true" : "false");
        var answer = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        answer.ThrowUnlessSucceeded("writing an object");
    }

    /// <summary>
    /// Copies <paramref name="source"/> to <paramref name="destination"/>, also into another bucket. With
    /// <paramref name="overwrite"/> the copy replaces an object at the destination. Returns <see langword="false"/> when
    /// Storage has no object at <paramref name="source"/>.
    /// </summary>
    /// <remarks>
    /// Check an upload at a path of its own, and copy it to the path that the aggregate keeps after the check. A refused
    /// upload then leaves the object at the destination as it was. Delete the source after the copy.
    /// </remarks>
    /// <exception cref="SupabaseStorageException">Storage refused, for example because an object is at the destination and <paramref name="overwrite"/> is <see langword="false"/>.</exception>
    public async Task<bool> CopyAsync(StorageObject source, StorageObject destination, bool overwrite, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            bucketId = source.Bucket,
            sourceKey = source.Path,
            destinationBucket = destination.Bucket,
            destinationKey = destination.Path,
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, Route("object/copy")) { Content = JsonContent(body) };
        request.Headers.TryAddWithoutValidation("x-upsert", overwrite ? "true" : "false");
        var answer = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (answer.IsNotFound)
        {
            return false;
        }

        answer.ThrowUnlessSucceeded("copying an object");
        return true;
    }

    /// <summary>Deletes <paramref name="storageObject"/>. Deleting an object that is not there is no error.</summary>
    /// <exception cref="SupabaseStorageException">Storage refused.</exception>
    public async Task DeleteAsync(StorageObject storageObject, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new { prefixes = new[] { storageObject.Path } });
        using var request = new HttpRequestMessage(HttpMethod.Delete, Route("object/" + storageObject.Bucket)) { Content = JsonContent(body) };
        var answer = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        answer.ThrowUnlessSucceeded("deleting an object");
    }

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    private Uri Route(string relative) => new(_storage, relative);

    // The path with each segment escaped for a URL, for the routes of Storage.
    private static string Escaped(StorageObject storageObject) => string.Join('/', storageObject.Path.Split('/').Select(Uri.EscapeDataString));

    // Storage answers with a path below its own root, such as /object/sign/bucket/path?token=...
    private Uri Absolute(string relative) => new(_storage, relative.TrimStart('/'));

    // The token is a JWT. Its exp claim is the end of the upload URL's lifetime.
    private static DateTimeOffset ExpiryOf(Uri url)
    {
        var token = System.Web.HttpUtility.ParseQueryString(url.Query)["token"];
        var payload = token?.Split('.') is { Length: 3 } parts ? parts[1] : null;
        if (payload is not null)
        {
            try
            {
                var padded = payload.Replace('-', '+').Replace('_', '/');
                padded += new string('=', (4 - (padded.Length % 4)) % 4);
                using var json = JsonDocument.Parse(Convert.FromBase64String(padded));
                if (json.RootElement.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out var seconds))
                {
                    return DateTimeOffset.FromUnixTimeSeconds(seconds);
                }
            }
            catch (Exception exception) when (exception is FormatException or JsonException)
            {
                // A token in another form falls through to the platform default below.
            }
        }

        return DateTimeOffset.UtcNow.AddHours(2);
    }

    private static ByteArrayContent JsonContent(byte[] body)
    {
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        return content;
    }

    private async Task<Answer> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return new Answer((int)response.StatusCode, await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false));
    }

    internal static string SecretKeyOf(string secretKey)
    {
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new ArgumentException("The secret key is empty. Storage takes the project's secret key, or on a bare storage container a token with the role service_role.", nameof(secretKey));
        }

        var key = secretKey.Trim();
        if (key.StartsWith("sb_publishable_", StringComparison.Ordinal))
        {
            throw new ArgumentException("That is the project's publishable key, which is for browsers. Pass the secret key.", nameof(secretKey));
        }

        if (key.Any(c => c is <= ' ' or >= (char)0x7F))
        {
            throw new ArgumentException("The secret key has a space, a line break or another character that a header cannot carry.", nameof(secretKey));
        }

        return key;
    }

    internal static HttpMessageHandler FollowingNoRedirect(HttpMessageHandler handler)
    {
        for (var inner = handler; inner is not null; inner = (inner as DelegatingHandler)?.InnerHandler)
        {
            if (inner is HttpClientHandler { AllowAutoRedirect: true } or SocketsHttpHandler { AllowAutoRedirect: true })
            {
                throw new ArgumentException("The handler follows redirects, so the secret key could reach another address in the apikey header. Set AllowAutoRedirect = false.", nameof(handler));
            }
        }

        return handler;
    }

    private readonly record struct Answer(int Status, byte[] Body)
    {
        public bool Succeeded => Status is >= 200 and < 300;

        // Storage answers a missing object with 400 and {"statusCode":"404","error":"not_found","code":"NoSuchKey"}.
        // A missing bucket has the same statusCode with the error InvalidRequest, and stays a refusal.
        public bool IsNotFound => (Status == 404 || (Status == 400 && Property("statusCode") == "404")) && Property("code") == "NoSuchKey";

        // The range starts at or after the end of the object. Storage can put the status 416 in the body of a 400, as for a missing object.
        public bool IsAfterTheEnd => Status == 416 || (Status == 400 && Property("statusCode") == "416");

        public void ThrowUnlessSucceeded(string operation)
        {
            if (!Succeeded)
            {
                throw new SupabaseStorageException(operation, Status, Error());
            }
        }

        private string? Error() => Property("error");

        private string? Property(string name)
        {
            try
            {
                using var json = JsonDocument.Parse(Body);
                return json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty(name, out var value)
                    ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
