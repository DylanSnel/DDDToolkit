namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Keeps the sessions on the server. Optional: without a registered store the BFF keeps the tokens in an
/// encrypted cookie. <c>AddBffSessionStore&lt;TStore&gt;()</c> registers an implementation, for example the
/// Entity Framework store of <c>DTS.DDD.AspNetCore.Bff.EntityFramework</c> or one on Redis.
/// </summary>
public interface IBffSessionStore
{
    /// <summary>Adds a new session.</summary>
    Task CreateAsync(BffSession session, CancellationToken cancellationToken);

    /// <summary>Returns the session with this key, or <c>null</c> when it does not exist.</summary>
    Task<BffSession?> FindAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Refreshes the tokens of a session under a lock that every instance of the application respects, for
    /// example <c>SELECT … FOR UPDATE</c> or a Redis lock. Inside the lock the store reads the session again.
    /// When its access token still expires before <paramref name="refreshBefore"/>, the store calls
    /// <paramref name="refresh"/> with the session and writes the tokens it returns. Otherwise the store
    /// returns the session that another request refreshed. Returns <c>null</c> when the session no longer
    /// exists.
    /// </summary>
    Task<BffSession?> RefreshAsync(string key, DateTimeOffset refreshBefore, Func<BffSession, CancellationToken, Task<BffTokens>> refresh, CancellationToken cancellationToken);

    /// <summary>Writes <see cref="BffSession.LastSeenAt"/>. A store may skip writes that are close together.</summary>
    Task TouchAsync(string key, DateTimeOffset lastSeenAt, CancellationToken cancellationToken);

    /// <summary>Deletes one session. Deleting a session that does not exist does nothing.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken);

    /// <summary>Deletes every session of a user, for a sign-out on every device.</summary>
    Task DeleteForUserAsync(string userId, CancellationToken cancellationToken);
}
