using System.Collections.Concurrent;
using System.Data.Common;
using DTS.DDD.BaseTypes;
using DTS.DDD.EntityFramework.Outbox;
using DTS.DDD.EntityFramework.Tests.Domain;
using DTS.DDD.EntityFramework.Tests.Domain.Events;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// A commit wakes the <see cref="OutboxBackgroundService{TContext}"/> of its host. The polling interval is one hour, unless a
/// test passes another interval, so the signal is the only cause of a delivery. Each host opens
/// separate connections to one database file. Two replicas of an application do the same.
/// </summary>
public sealed class OutboxSignalTests : IDisposable
{
    private static readonly TimeSpan Never = TimeSpan.FromHours(1);

    /// <summary>How long a test waits before it checks that no drain ran.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(500);

    private readonly string _file = Path.Combine(Path.GetTempPath(), $"outbox-signal-{Guid.NewGuid():N}.db");
    private readonly ConcurrentQueue<string> _delivered = new();

    /// <summary>How many claims the services sent to the database. Every drain sends at least one.</summary>
    private volatile int _claims;

    /// <summary>Runs after a claim that took no row, which ends a drain.</summary>
    private Func<Task>? _onClaimed;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_file);
    }

    [Fact]
    public async Task A_commit_wakes_the_service_before_the_next_poll()
    {
        await using var host = await StartAsync(Never);

        await SaveAsync(host, "first");
        await DeliveredAsync(1);
        await SaveAsync(host, "second");
        await DeliveredAsync(2);

        _delivered.Should().Equal("first", "second");
    }

    [Fact]
    public async Task A_synchronous_save_wakes_the_service_too()
    {
        await using var host = await StartAsync(Never);

        using (var scope = host.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();
            context.Shelves.Add(NewShelf("sync"));
            context.SaveChanges();
        }

        await DeliveredAsync(1);
    }

    [Fact]
    public async Task A_save_in_a_transaction_wakes_the_service_after_the_commit()
    {
        await using var host = await StartAsync(Never);
        var claims = _claims;
        await using var scope = host.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();

        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        context.Shelves.Add(NewShelf("in a transaction"));
        await context.SaveChangesAsync(Cancellation);
        await Task.Delay(Quiet, Cancellation);
        _claims.Should().Be(claims, "nothing is committed yet");

        await transaction.CommitAsync(Cancellation);

        await DeliveredAsync(1);
    }

    [Fact]
    public async Task A_rolled_back_transaction_gives_no_signal_and_delivers_nothing()
    {
        await using var host = await StartAsync(Never);
        var claims = _claims;
        await using var scope = host.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();

        await using (var transaction = await context.Database.BeginTransactionAsync(Cancellation))
        {
            context.Shelves.Add(NewShelf("rolled back"));
            await context.SaveChangesAsync(Cancellation);
            await transaction.RollbackAsync(Cancellation);
        }

        // The next commit of the same context writes no outbox row.
        await using (var empty = await context.Database.BeginTransactionAsync(Cancellation))
        {
            await empty.CommitAsync(Cancellation);
        }

        await Task.Delay(Quiet, Cancellation);
        _claims.Should().Be(claims);
    }

    [Fact]
    public async Task A_save_without_events_gives_no_signal()
    {
        await using var host = await StartAsync(Never);
        var claims = _claims;
        await using var scope = host.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();

        await context.Shelves.Where(shelf => shelf.Name == "nobody").ExecuteDeleteAsync(Cancellation);
        await context.SaveChangesAsync(Cancellation);
        await Task.Delay(Quiet, Cancellation);
        _claims.Should().Be(claims);

        context.Shelves.Add(NewShelf("with an event"));
        await context.SaveChangesAsync(Cancellation);
        await DeliveredAsync(1);
    }

    [Fact]
    public async Task A_commit_during_a_drain_starts_one_more_drain()
    {
        await using var host = await StartAsync(Never);
        _onClaimed = async () =>
        {
            // The last batch of the drain found nothing. This commit comes before the service waits again.
            _onClaimed = null;
            await SaveAsync(host, "during the drain");
        };

        await SaveAsync(host, "first");

        await DeliveredAsync(2);
        _delivered.Should().Equal("first", "during the drain");
    }

    [Fact]
    public async Task The_poll_delivers_the_rows_of_a_process_that_gave_no_signal_here()
    {
        await using var other = Build(Never);
        await CreateDatabaseAsync(other);
        await using var host = await StartAsync(TimeSpan.FromMilliseconds(100));

        // The host "other" does not start its service, so its row waits for the poll of "host".
        await SaveAsync(other, "from another process");

        await DeliveredAsync(1);
    }

    [Fact]
    public async Task Two_replicas_that_wake_at_once_deliver_every_message_once()
    {
        await using var first = await StartAsync(TimeSpan.FromMilliseconds(20));
        await using var second = await StartAsync(TimeSpan.FromMilliseconds(20));
        var names = Enumerable.Range(0, 100).Select(number => $"shelf {number}").ToArray();

        await Task.WhenAll(
            Task.Run(async () => { foreach (var name in names[..50]) { await SaveAsync(first, name); } }, Cancellation),
            Task.Run(async () => { foreach (var name in names[50..]) { await SaveAsync(second, name); } }, Cancellation));
        await DeliveredAsync(names.Length);
        await Task.Delay(Quiet, Cancellation);

        _delivered.Should().BeEquivalentTo(names);
    }

    private static Shelf NewShelf(string name) => new(ShelfId.CreateUnique(), name, UserId.CreateUnique(), CatId.CreateUnique(), null);

    private static async Task SaveAsync(ServiceProvider host, string name)
    {
        await using var scope = host.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();
        context.Shelves.Add(NewShelf(name));
        await context.SaveChangesAsync(Cancellation);
    }

    private Task DeliveredAsync(int count) => WaitUntilAsync(() => _delivered.Count >= count);

    private static async Task WaitUntilAsync(Func<bool> done)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        while (!done())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private ServiceProvider Build(TimeSpan pollingInterval)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDDDToolkitEntityFramework(options => options
            .UseOutbox(outbox => outbox.RegisterEvent<ShelfCreated>().RegisterEvent<ShelfRenamed>())
            .DispatchInProcess((_, events, _) =>
            {
                foreach (var created in events.OfType<ShelfCreated>())
                {
                    _delivered.Enqueue(created.Name);
                }

                return Task.CompletedTask;
            }));
        services.AddDbContext<LibraryContext>((provider, options) => options.UseSqlite($"DataSource={_file}").UseDDDToolkit(provider).AddInterceptors(new Claims(this)));
        services.AddOutboxBackgroundService<LibraryContext>(pollingInterval);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private static async Task CreateDatabaseAsync(ServiceProvider host)
    {
        await using var scope = host.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LibraryContext>().Database.EnsureCreatedAsync(Cancellation);
    }

    /// <summary>Starts the service and waits for the claim of its drain at start-up, which finds an empty outbox and ends that drain.</summary>
    private async Task<ServiceProvider> StartAsync(TimeSpan pollingInterval)
    {
        var host = Build(pollingInterval);
        await CreateDatabaseAsync(host);
        var claims = _claims;
        await host.GetServices<IHostedService>().OfType<OutboxBackgroundService<LibraryContext>>().Single().StartAsync(Cancellation);
        await WaitUntilAsync(() => _claims > claims);
        return host;
    }

    /// <summary>Counts the updates that claim outbox rows. The mark of a delivered row is an update of <c>SaveChanges</c>.</summary>
    private sealed class Claims(OutboxSignalTests test) : DbCommandInterceptor
    {
        public override async ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.StartsWith("UPDATE \"OutboxMessages\"", StringComparison.Ordinal) && eventData.CommandSource != CommandSource.SaveChanges)
            {
                Interlocked.Increment(ref test._claims);
                if (result == 0 && test._onClaimed is { } claimed)
                {
                    await claimed();
                }
            }

            return result;
        }
    }
}
