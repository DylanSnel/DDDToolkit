using System.Collections.Concurrent;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Runs one refresh per session at a time in this process, for the sessions in an encrypted cookie. Parallel
/// requests with the same cookie wait for the same refresh. A request that arrives after the refresh with the old
/// cookie, before the browser stored the new one, gets the result of that refresh. It does not send the used
/// refresh token to the provider again.
/// </summary>
internal sealed class BffCookieRefreshes(TimeProvider time)
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, Refresh> _refreshes = new(StringComparer.Ordinal);
    private DateTimeOffset _lastSweep = DateTimeOffset.MinValue;

    /// <summary>
    /// The tokens that replace <paramref name="current"/>. Starts <paramref name="refresh"/> unless a refresh of
    /// these tokens, or of newer ones, already runs or ran.
    /// </summary>
    public async Task<BffTokens> RefreshAsync(string key, BffTokens current, Func<Task<BffTokens>> refresh)
    {
        Sweep();

        while (true)
        {
            if (_refreshes.TryGetValue(key, out var running) && current.ExpiresAt <= running.Replaces)
            {
                return await AwaitAsync(key, running).ConfigureAwait(false);
            }

            var started = new Refresh(current.ExpiresAt, new TaskCompletionSource<BffTokens>(TaskCreationOptions.RunContinuationsAsynchronously));
            var added = running is null ? _refreshes.TryAdd(key, started) : _refreshes.TryUpdate(key, started, running);
            if (!added)
            {
                continue;
            }

            try
            {
                started.Result.SetResult(await refresh().ConfigureAwait(false));
            }
            catch (Exception exception)
            {
                started.Result.SetException(exception);
            }

            return await AwaitAsync(key, started).ConfigureAwait(false);
        }
    }

    /// <summary>Forgets the refreshes of a session after a sign-out.</summary>
    public void Forget(string key) => _refreshes.TryRemove(key, out _);

    private async Task<BffTokens> AwaitAsync(string key, Refresh refresh)
    {
        try
        {
            return await refresh.Result.Task.ConfigureAwait(false);
        }
        catch
        {
            // A failed refresh is not kept. The next request with the same cookie tries again.
            _refreshes.TryRemove(new KeyValuePair<string, Refresh>(key, refresh));
            throw;
        }
    }

    private void Sweep()
    {
        var now = time.GetUtcNow();
        if (now - _lastSweep < SweepInterval)
        {
            return;
        }

        _lastSweep = now;
        foreach (var (key, refresh) in _refreshes)
        {
            if (refresh.Result.Task is { IsCompletedSuccessfully: true, Result.ExpiresAt: var expiresAt } && expiresAt < now)
            {
                _refreshes.TryRemove(new KeyValuePair<string, Refresh>(key, refresh));
            }
        }
    }

    private sealed record Refresh(DateTimeOffset Replaces, TaskCompletionSource<BffTokens> Result);
}
