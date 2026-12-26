using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>Polling settings for <see cref="OutboxBackgroundService{TContext}"/>.</summary>
public sealed class OutboxBackgroundServiceOptions<TContext> where TContext : DbContext
{
    /// <summary>
    /// How long the service waits for a signal before it reads the outbox without a signal. The default is five seconds.
    /// A commit in this process wakes the service at once. The poll delivers the retries that are due, and
    /// the rows of a process that stopped or that runs no service.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>How many messages one <see cref="OutboxProcessor{TContext}.ProcessPendingAsync"/> call takes. Defaults to 100.</summary>
    public int BatchSize { get; set; } = 100;
}

/// <summary>
/// Hosted service that drains the outbox of <typeparamref name="TContext"/> batch by batch while messages keep being
/// delivered. It drains at start-up, after each commit in this process that wrote rows to the outbox, and when
/// <see cref="OutboxBackgroundServiceOptions{TContext}.PollingInterval"/> passes without such a commit. Each batch runs in its own service scope, so the processor
/// and the handlers get a fresh <typeparamref name="TContext"/>. Failures are logged and the next
/// drain tries again. Register with <c>services.AddOutboxBackgroundService&lt;TContext&gt;(interval)</c>.
/// <para>
/// The interceptors that <c>UseDDDToolkit</c> adds set the signal after the commit. Inside a
/// <c>TransactionScope</c> the save sets the signal before the commit. The commit of a <c>DbTransaction</c> by the host
/// sets no signal. The rows of both transactions wait for the poll.
/// </para>
/// <para>
/// Where the host requires an explicit current user, system work is the current user from before the scope hands out its
/// processor, and with it its <typeparamref name="TContext"/>, until the batch is done. So whatever makes
/// that context, a factory that chooses a data source by who is calling for example, sees the poller's
/// context being taken as the system, as it sees the retention service's and the receiver's. The system is
/// the caller of the poller's own bookkeeping only: an in-process handler of a row still runs with no
/// caller, as <see cref="OutboxProcessor{TContext}"/> describes.
/// </para>
/// </summary>
public sealed class OutboxBackgroundService<TContext> : BackgroundService where TContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OutboxBackgroundServiceOptions<TContext> _options;
    private readonly ILogger _logger;
    private OutboxSignal? _signal;

    /// <summary>Creates the service.</summary>
    public OutboxBackgroundService(IServiceScopeFactory scopeFactory, OutboxBackgroundServiceOptions<TContext> options, ILogger<OutboxBackgroundService<TContext>>? logger = null)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? NullLogger<OutboxBackgroundService<TContext>>.Instance;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var signal = _signal ??= Signal();

        do
        {
            try
            {
                await DrainAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Processing the outbox of {Context} failed; retrying after {Interval}.", typeof(TContext).Name, _options.PollingInterval);
            }
        }
        while (await WaitForNextDrainAsync(signal, stoppingToken).ConfigureAwait(false));
    }

    /// <summary>
    /// Processes batches until one delivers nothing. A message that fails waits for its
    /// <see cref="OutboxMessage.NextAttemptAt"/>, so the next batch reaches past it rather than trying it
    /// again, and a batch in which everything failed ends the drain: a sink that is down is asked about
    /// one batch a poll, not the whole table in a loop.
    /// <para>
    /// With <see cref="Options.OutboxOptions.DeliverInParallel"/> the drain delivers messages with different keys at the same
    /// time. It then claims the next batch as soon as a delivery slot is free, and ends when no message is left or when a
    /// batch size of attempts failed in a row.
    /// </para>
    /// </summary>
    public async Task DrainAsync(CancellationToken cancellationToken)
    {
        if (MaxDeliveries() is > 1 and var maxDeliveries)
        {
            await new OutboxParallelDrain<TContext>(_scopeFactory, _signal ??= Signal(), _options, maxDeliveries).RunAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        int delivered;
        do
        {
            using var scope = _scopeFactory.CreateScope();

            // Begun before the processor is resolved, not only inside it: resolving it takes the context,
            // and the context is taken as the system too.
            using var bookkeeping = ToolkitWork.BeginBookkeeping(ToolkitWork.Required(scope.ServiceProvider));
            var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor<TContext>>();
            delivered = await processor.ProcessPendingAsync(_options.BatchSize, cancellationToken).ConfigureAwait(false);
        }
        while (delivered > 0 && !cancellationToken.IsCancellationRequested);
    }

    private int MaxDeliveries()
    {
        using var scope = _scopeFactory.CreateScope();
        return scope.ServiceProvider.GetService<Options.DDDEntityFrameworkOptions>()?.OutboxFor(typeof(TContext))?.MaxDeliveries ?? 1;
    }

    /// <summary>
    /// Returns the signal that the interceptors of this host set. Without the registration of <see cref="OutboxSignals"/>
    /// nothing sets the signal, and the service only polls.
    /// </summary>
    private OutboxSignal Signal()
    {
        using var scope = _scopeFactory.CreateScope();
        return scope.ServiceProvider.GetService<OutboxSignals>()?.For(typeof(TContext)) ?? new OutboxSignal();
    }

    /// <summary>
    /// Waits for a commit or for the polling interval, whichever comes first. The wait clears the signal before the
    /// drain reads the table. A commit during the drain sets the signal again. The service then runs one more drain.
    /// </summary>
    private async Task<bool> WaitForNextDrainAsync(OutboxSignal signal, CancellationToken cancellationToken)
    {
        try
        {
            await signal.WaitAsync(_options.PollingInterval, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
