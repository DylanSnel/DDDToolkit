using System.Collections.Concurrent;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// A session store in the memory of one process, for tests and local development. The refresh lock is a
/// <see cref="SemaphoreSlim"/> per session, so it covers one instance of the application only. Register it as a
/// singleton: <c>services.AddBffSessionStore&lt;InMemoryBffSessionStore&gt;(ServiceLifetime.Singleton)</c>.
/// </summary>
public sealed class InMemoryBffSessionStore : IBffSessionStore
{
    private readonly ConcurrentDictionary<string, BffSession> _sessions = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);

    /// <summary>The sessions in the store.</summary>
    public IReadOnlyCollection<BffSession> Sessions => [.. _sessions.Values];

    /// <inheritdoc />
    public Task CreateAsync(BffSession session, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!_sessions.TryAdd(session.Key, session))
        {
            throw new InvalidOperationException("A session with this key already exists.");
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<BffSession?> FindAsync(string key, CancellationToken cancellationToken)
        => Task.FromResult(_sessions.TryGetValue(key, out var session) ? session : null);

    /// <inheritdoc />
    public async Task<BffSession?> RefreshAsync(string key, DateTimeOffset refreshBefore, Func<BffSession, CancellationToken, Task<BffTokens>> refresh, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(refresh);

        var gate = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_sessions.TryGetValue(key, out var session))
            {
                return null;
            }

            if (session.Tokens.ExpiresAt > refreshBefore)
            {
                return session;
            }

            var tokens = await refresh(session, cancellationToken).ConfigureAwait(false);

            // TouchAsync can write the session during the refresh, so the loop reads it again. A sign-out during
            // the refresh deleted the session, and the loop then writes nothing.
            while (_sessions.TryGetValue(key, out var current))
            {
                var refreshed = current with { Tokens = tokens };
                if (_sessions.TryUpdate(key, refreshed, current))
                {
                    return refreshed;
                }
            }

            return null;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public Task TouchAsync(string key, DateTimeOffset lastSeenAt, CancellationToken cancellationToken)
    {
        if (_sessions.TryGetValue(key, out var session))
        {
            _sessions.TryUpdate(key, session with { LastSeenAt = lastSeenAt }, session);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        _sessions.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteForUserAsync(string userId, CancellationToken cancellationToken)
    {
        foreach (var session in _sessions.Values.Where(session => session.UserId == userId))
        {
            _sessions.TryRemove(session.Key, out _);
        }

        return Task.CompletedTask;
    }
}
