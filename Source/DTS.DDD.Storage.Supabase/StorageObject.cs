namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// An object in Supabase Storage: the bucket and the path inside the bucket, such as bucket <c>profile-media</c> and
/// path <c>3f2a.../9b1c.../avatar.png</c>.
/// </summary>
/// <remarks>
/// <para>A bucket name has 1 to 100 characters: lower-case letters, digits, <c>-</c>, <c>_</c> and <c>.</c>.</para>
/// <para>
/// A path has 1 to 1024 characters. It has no leading or trailing <c>/</c>, no empty segment, no segment <c>.</c> or
/// <c>..</c>, no backslash and no control character.
/// </para>
/// <para><see cref="ToString"/> gives <c>bucket/path</c>, and <see cref="Parse"/> reads that form back.</para>
/// </remarks>
public readonly record struct StorageObject
{
    /// <summary>The longest path that Supabase Storage stores.</summary>
    public const int MaxPathLength = 1024;

    /// <summary>The longest bucket name.</summary>
    public const int MaxBucketLength = 100;

    /// <summary>An object of <paramref name="bucket"/> at <paramref name="path"/>.</summary>
    /// <exception cref="ArgumentException">The bucket name or the path breaks a rule of <see cref="StorageObject"/>.</exception>
    public StorageObject(string bucket, string path)
    {
        Bucket = IsBucketName(bucket)
            ? bucket
            : throw new ArgumentException("A bucket name has 1 to 100 lower-case letters, digits, '-', '_' and '.'.", nameof(bucket));
        Path = IsPath(path)
            ? path
            : throw new ArgumentException("A path has 1 to 1024 characters, no leading or trailing '/', no empty, '.' or '..' segment, no backslash and no control character.", nameof(path));
    }

    /// <summary>The bucket, such as <c>profile-media</c>.</summary>
    public string Bucket { get; }

    /// <summary>The path inside the bucket, such as <c>tenant/seat/avatar.png</c>.</summary>
    public string Path { get; }

    /// <summary>Reads <c>bucket/path</c>, the form that <see cref="ToString"/> writes.</summary>
    /// <exception cref="FormatException"><paramref name="value"/> has no <c>/</c>, or a part breaks a rule.</exception>
    public static StorageObject Parse(string value)
        => TryParse(value, out var result)
            ? result
            : throw new FormatException("A storage object is written as bucket/path, such as profile-media/tenant/seat/avatar.png.");

    /// <summary>Reads <c>bucket/path</c>. False when <paramref name="value"/> is no valid storage object.</summary>
    public static bool TryParse(string? value, out StorageObject result)
    {
        result = default;
        var slash = value?.IndexOf('/') ?? -1;
        if (slash <= 0)
        {
            return false;
        }

        var bucket = value![..slash];
        var path = value[(slash + 1)..];
        if (!IsBucketName(bucket) || !IsPath(path))
        {
            return false;
        }

        result = new StorageObject(bucket, path);
        return true;
    }

    /// <summary>Whether <paramref name="bucket"/> is a valid bucket name.</summary>
    public static bool IsBucketName(string? bucket)
        => bucket is { Length: > 0 and <= MaxBucketLength }
           && bucket.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-' or '_' or '.');

    /// <summary>Whether <paramref name="path"/> is a valid path inside a bucket.</summary>
    public static bool IsPath(string? path)
        => path is { Length: > 0 and <= MaxPathLength }
           && !path.Any(c => char.IsControl(c) || c == '\\')
           && path.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");

    /// <summary><c>bucket/path</c>.</summary>
    public override string ToString() => Bucket is null ? "" : Bucket + "/" + Path;

    /// <summary>The path with each segment escaped for a URL, for the routes of Storage.</summary>
    internal string EscapedPath => string.Join('/', Path.Split('/').Select(Uri.EscapeDataString));
}
