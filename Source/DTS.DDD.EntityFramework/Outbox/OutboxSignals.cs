using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>
/// Wakes the <see cref="OutboxBackgroundService{TContext}"/> of this process after a commit that wrote rows to its
/// outbox. One singleton per host, with one signal per context type.
/// <para>
/// A signal carries no message. The service claims its rows in the same way as on a poll. An extra signal causes one
/// claim that finds no row. After a missed signal the next poll delivers the rows.
/// </para>
/// </summary>
internal sealed class OutboxSignals
{
    private readonly ConcurrentDictionary<Type, OutboxSignal> _signals = new();

    /// <summary>The signal of the service that drains the outbox of <paramref name="contextType"/>. Created on the first call.</summary>
    public OutboxSignal For(Type contextType) => _signals.GetOrAdd(contextType, static _ => new OutboxSignal());

    /// <summary>
    /// Sets the signal of <paramref name="contextType"/> and of each class it derives from, because a service can be
    /// registered for a base class. Does nothing when this process drains none of them.
    /// </summary>
    public void Set(Type contextType)
    {
        for (var type = contextType; type is not null && type != typeof(DbContext); type = type.BaseType)
        {
            if (_signals.TryGetValue(type, out var signal))
            {
                signal.Set();
            }
        }
    }
}

/// <summary>
/// The signal stays set until a call of <see cref="WaitAsync"/> returns <see langword="true"/> for it. A call of
/// <see cref="Set"/> on a set signal changes nothing.
/// </summary>
internal sealed class OutboxSignal
{
    private readonly SemaphoreSlim _semaphore = new(0, 1);
    private readonly Lock _gate = new();

    public void Set()
    {
        lock (_gate)
        {
            if (_semaphore.CurrentCount == 0)
            {
                _semaphore.Release();
            }
        }
    }

    /// <summary>Waits until the signal is set or <paramref name="timeout"/> has passed, and clears the signal.</summary>
    /// <returns><see langword="true"/> when the signal was set, <see langword="false"/> after the timeout.</returns>
    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => _semaphore.WaitAsync(timeout, cancellationToken);
}
