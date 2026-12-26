using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>
/// One drain of the outbox of <typeparamref name="TContext"/> with
/// <see cref="Options.OutboxOptions.DeliverInParallel"/>. The drain keeps a queue per key and delivers from at most
/// <c>maxDeliveries</c> queues at the same time.
/// <para>
/// The keys take turns. One turn delivers one message, and a key with more messages then goes to the back of the line. The
/// drain claims ahead until it holds <see cref="BatchesHeld"/> batches. So it also finds the messages of a second key
/// behind a long row of messages of the first key. The messages behind the batches that it holds wait.
/// </para>
/// </summary>
internal sealed class OutboxParallelDrain<TContext>(
    IServiceScopeFactory scopeFactory,
    OutboxSignal signal,
    OutboxBackgroundServiceOptions<TContext> options,
    int maxDeliveries) where TContext : DbContext
{
    private const int BatchesHeld = 10;

    /// <summary>The claimed messages per key. A key stays in the dictionary while its messages are held or delivered.</summary>
    private readonly Dictionary<object, Queue<ClaimedMessage>> _queues = [];

    /// <summary>The keys that have messages and no running turn.</summary>
    private readonly Queue<object> _line = new();

    /// <summary>How many messages the queues hold together.</summary>
    private int _held;

    /// <summary>The running turns, each with its key.</summary>
    private readonly Dictionary<Task<DeliveryCount>, object> _turns = [];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        // The finally block cancels this source, so WaitAsync of the signal stops when the drain ends.
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<bool>? commit = null;
        var mayHaveMore = true;
        var failedInARow = 0;

        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // A sink that is down fails every message. After a batch size of failures the drain starts no more turns
                // and releases what it holds.
                if (failedInARow < options.BatchSize)
                {
                    StartTurns(cancellationToken);
                    while (mayHaveMore && _held < options.BatchSize * BatchesHeld)
                    {
                        mayHaveMore = await ClaimAsync(cancellationToken).ConfigureAwait(false);
                        StartTurns(cancellationToken);
                    }
                }

                if (_turns.Count == 0)
                {
                    return;
                }

                commit ??= signal.WaitAsync(options.PollingInterval, ending.Token);
                var done = await Task.WhenAny(_turns.Keys.Append<Task>(commit)).ConfigureAwait(false);

                if (done == commit)
                {
                    await commit.ConfigureAwait(false);
                    commit = null;
                    mayHaveMore = true;
                    continue;
                }

                var turn = (Task<DeliveryCount>)done;
                _turns.Remove(turn, out var key);
                BackInLine(key!);

                var count = await turn.ConfigureAwait(false);
                failedInARow = count.Delivered > 0 ? 0 : failedInARow + count.Failed;
                mayHaveMore |= count.Delivered > 0;
            }
        }
        finally
        {
            await ending.CancelAsync().ConfigureAwait(false);
            await EndAsync(commit).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Claims a batch and adds each message to the queue of its key. Returns <see langword="false"/> when no message was due.
    /// </summary>
    private async Task<bool> ClaimAsync(CancellationToken cancellationToken)
    {
        using var work = Begin();
        var batch = await work.Processor.ClaimBatchAsync(options.BatchSize, cancellationToken).ConfigureAwait(false);

        foreach (var message in batch)
        {
            var key = work.Processor.OrderKeyOf(message.Row);
            if (!_queues.TryGetValue(key, out var queue))
            {
                _queues.Add(key, queue = new Queue<ClaimedMessage>());
                _line.Enqueue(key);
            }

            queue.Enqueue(message);
            _held++;
        }

        return batch.Count > 0;
    }

    private void StartTurns(CancellationToken cancellationToken)
    {
        while (_turns.Count < maxDeliveries && _line.TryDequeue(out var key))
        {
            var message = _queues[key].Dequeue();
            _held--;
            _turns.Add(Task.Run(() => DeliverAsync(message, cancellationToken), CancellationToken.None), key);
        }
    }

    private void BackInLine(object key)
    {
        if (_queues[key].Count > 0)
        {
            _line.Enqueue(key);
        }
        else
        {
            _queues.Remove(key);
        }
    }

    private async Task<DeliveryCount> DeliverAsync(ClaimedMessage message, CancellationToken cancellationToken)
    {
        using var work = Begin();
        return await work.Processor.DeliverClaimedAsync([message], cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Waits for the turns that still run and releases the messages that no turn took. For a commit that arrived while the
    /// drain ended, the method sets the signal again, so the service starts the next drain at once.
    /// </summary>
    private async Task EndAsync(Task<bool>? commit)
    {
        await ((Task)Task.WhenAll(_turns.Keys)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        if (commit is not null)
        {
            await ((Task)commit).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (commit.IsCompletedSuccessfully && commit.Result)
            {
                signal.Set();
            }
        }

        ClaimedMessage[] held = [.. _queues.Values.SelectMany(queue => queue)];
        if (held.Length > 0)
        {
            using var work = Begin();
            await work.Processor.ReleaseAsync(held).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Starts system work before the scope creates the processor and its context, as
    /// <see cref="OutboxBackgroundService{TContext}"/> does.
    /// </summary>
    private Work Begin()
    {
        var scope = scopeFactory.CreateScope();
        var bookkeeping = ToolkitWork.BeginBookkeeping(ToolkitWork.Required(scope.ServiceProvider));
        return new Work(scope, bookkeeping, scope.ServiceProvider.GetRequiredService<OutboxProcessor<TContext>>());
    }

    private sealed record Work(IServiceScope Scope, IDisposable? Bookkeeping, OutboxProcessor<TContext> Processor) : IDisposable
    {
        public void Dispose()
        {
            Bookkeeping?.Dispose();
            Scope.Dispose();
        }
    }
}
