namespace DTS.DDD.Storage.Supabase;

/// <summary>Where Supabase Storage answers for a project.</summary>
public sealed class SupabaseStorageOptions
{
    /// <summary>
    /// The project's URL, <c>https://&lt;ref&gt;.supabase.co</c>. Storage answers at <c>{ProjectUrl}/storage/v1</c>
    /// unless <see cref="StorageUrl"/> says otherwise.
    /// </summary>
    public string? ProjectUrl { get; set; }

    /// <summary>
    /// Where Storage answers when no gateway serves it under the project's URL, such as <c>http://localhost:5184</c> for a
    /// storage container of a local stack. The signed URLs start with this address too, so a browser must reach it.
    /// </summary>
    public string? StorageUrl { get; set; }

    /// <summary>
    /// Allows plain http to another machine. The default is false: plain http goes only to <c>localhost</c> or a
    /// loopback address, because every call carries the secret key.
    /// </summary>
    public bool AllowPlainHttp { get; set; }

    /// <summary>The address that the calls go to, ending in a slash.</summary>
    /// <exception cref="ArgumentException">Neither URL is an absolute http or https URL without a query, or the address is plain http to another machine without <see cref="AllowPlainHttp"/>.</exception>
    internal Uri Address()
    {
        var bare = !string.IsNullOrWhiteSpace(StorageUrl);
        var given = bare ? StorageUrl! : ProjectUrl;
        if (string.IsNullOrWhiteSpace(given)
            || !Uri.TryCreate(given.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || uri.Query.Length > 0
            || uri.Fragment.Length > 0
            || uri.UserInfo.Length > 0)
        {
            throw new ArgumentException(bare
                ? "SupabaseStorageOptions.StorageUrl is no absolute http or https URL without a query, such as http://localhost:5184."
                : "SupabaseStorageOptions.ProjectUrl is no absolute http or https URL without a query, such as https://<ref>.supabase.co.");
        }

        if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback && !AllowPlainHttp)
        {
            throw new ArgumentException("Storage's address is plain http to another machine, and every call carries the secret key. Use https, or set SupabaseStorageOptions.AllowPlainHttp for a private network of your own.");
        }

        var root = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        return new Uri((bare ? root : root + "/storage/v1") + "/");
    }
}
