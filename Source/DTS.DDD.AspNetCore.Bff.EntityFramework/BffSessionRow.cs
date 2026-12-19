namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// One row of the session table. <see cref="EntityFrameworkBffSessionStore{TContext}"/> writes and reads it, and
/// <c>modelBuilder.AddBffSessions()</c> maps it. Application code reads sessions through <see cref="IBffSessionStore"/>.
/// </summary>
public sealed class BffSessionRow
{
    /// <summary>The length of <see cref="Key"/>: a SHA-256 hash as hex.</summary>
    public const int KeyLength = 64;

    /// <summary>The longest <see cref="UserId"/> the column holds.</summary>
    public const int MaxUserIdLength = 255;

    /// <summary>The SHA-256 hash of the cookie value, as lowercase hex. The primary key.</summary>
    public string Key { get; set; } = "";

    /// <summary>The <c>sub</c> claim of the access token. <c>DeleteForUserAsync</c> finds the rows through its index.</summary>
    public string UserId { get; set; } = "";

    /// <summary>
    /// The access token and the refresh token, protected with ASP.NET Core Data Protection under
    /// <see cref="EntityFrameworkBffSessionStore{TContext}.ProtectionPurpose"/> and the row's key.
    /// </summary>
    public string Tokens { get; set; } = "";

    /// <summary>When the access token expires.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>When the person signed in.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When the API last read the session for a request, at most <see cref="BffSessionStoreOptions.TouchInterval"/> ago.</summary>
    public DateTimeOffset LastSeenAt { get; set; }
}
