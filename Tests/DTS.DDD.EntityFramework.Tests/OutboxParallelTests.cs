using System.Collections.Concurrent;
using DTS.DDD.BaseTypes;
using DTS.DDD.EntityFramework.Options;
using DTS.DDD.EntityFramework.Outbox;
using DTS.DDD.EntityFramework.Tests.Domain;
using DTS.DDD.EntityFramework.Tests.Domain.Events;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.Interfaces;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// <see cref="OutboxOptions.DeliverInParallel"/>. The name of a shelf is <c>key:number</c>, and the part before the colon is
/// the key. The polling interval is one hour, so only a commit starts a drain.
/// </summary>
public sealed class OutboxParallelTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"outbox-parallel-{Guid.NewGuid():N}.db");
    private readonly ConcurrentQueue<string> _delivered = new();
    private readonly ConcurrentQueue<string> _started = new();
    private Func<string, Task> _handle = _ => Task.CompletedTask;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_file);
    }

    [Fact]
    public void A_limit_below_one_is_refused()
        => FluentActions.Invoking(() => new OutboxOptions().DeliverInParallel(0)).Should().Throw<ArgumentOutOfRangeException>();

    [Fact]
    public async Task A_slow_message_holds_up_its_own_key_only()
    {
        var slow = new TaskCompletionSource();
        _handle = name => name == "north:0" ? slow.Task : Task.CompletedTask;
        await using var host = await StartAsync(outbox => outbox.DeliverInParallel(2, Key));

        await SaveAsync(host, "north:0", "north:1");
        await WaitUntilAsync(() => _started.Contains("north:0"));

        // The commit arrives while the drain waits for north:0.
        await SaveAsync(host, "south:0");
        await WaitUntilAsync(() => _delivered.Contains("south:0"));
        _delivered.Should().Equal("south:0");

        slow.SetResult();
        await DeliveredAsync(3);
        _delivered.Should().Equal("south:0", "north:0", "north:1");
    }

    [Fact]
    public async Task Messages_with_one_key_keep_their_order_and_the_limit_holds()
    {
        var running = new ConcurrentDictionary<string, int>();
        var highest = 0;
        var overlap = false;
        _handle = async name =>
        {
            var key = name.Split(':')[0];
            overlap |= !running.TryAdd(key, 0);
            InterlockedMax(ref highest, running.Count);
            await Task.Delay(2, Cancellation);
            running.TryRemove(key, out _);
        };
        await using var host = await StartAsync(outbox => outbox.DeliverInParallel(3, Key), batchSize: 20);
        string[] keys = ["north", "south", "east", "west", "center"];

        await SaveAsync(host, [.. Enumerable.Range(0, 25).SelectMany(number => keys.Select(key => $"{key}:{number}"))]);
        await DeliveredAsync(125);

        overlap.Should().BeFalse("two messages with one key are never delivered at the same time");
        highest.Should().BeInRange(2, 3);
        foreach (var key in keys)
        {
            _delivered.Where(name => name.StartsWith(key, StringComparison.Ordinal)).Should().Equal(Enumerable.Range(0, 25).Select(number => $"{key}:{number}"));
        }
    }

    [Fact]
    public async Task A_key_is_found_behind_several_batches_of_another_key()
    {
        var slow = new TaskCompletionSource();
        _handle = name => name == "north:0" ? slow.Task : Task.CompletedTask;
        await using var host = await StartAsync(outbox => outbox.DeliverInParallel(2, Key), batchSize: 10);

        await SaveAsync(host, [.. Enumerable.Range(0, 45).Select(number => $"north:{number}"), "south:0"]);
        await WaitUntilAsync(() => _delivered.Contains("south:0"));
        _delivered.Should().Equal("south:0");

        slow.SetResult();
        await DeliveredAsync(46);
    }

    [Fact]
    public async Task Without_a_key_the_messages_of_one_aggregate_keep_their_order()
    {
        var slow = new TaskCompletionSource();
        _handle = name => name == "first" ? slow.Task : Task.CompletedTask;
        await using var host = await StartAsync(outbox => outbox.DeliverInParallel(3, _ => null));

        await using (var scope = host.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();
            var shelf = NewShelf("first");
            shelf.Rename("renamed");
            context.Shelves.Add(shelf);
            context.Shelves.Add(NewShelf("second"));
            await context.SaveChangesAsync(Cancellation);
        }

        await WaitUntilAsync(() => _delivered.Contains("second"));
        _delivered.Should().Equal("second");

        slow.SetResult();
        await DeliveredAsync(3);
        _delivered.Should().Equal("second", "first", "renamed");
    }

    [Fact]
    public async Task A_stop_releases_the_messages_that_were_not_delivered()
    {
        var slow = new TaskCompletionSource();
        _handle = name => name.EndsWith(":0", StringComparison.Ordinal) ? slow.Task : Task.CompletedTask;
        await using var host = await StartAsync(outbox => outbox.DeliverInParallel(2, Key));
        await SaveAsync(host, "north:0", "north:1", "south:0", "south:1", "east:0", "east:1");
        await WaitUntilAsync(() => _started.Count == 2);

        var stop = Service(host).StopAsync(Cancellation);
        slow.SetResult();
        await stop;

        await using var scope = host.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<LibraryContext>().Outbox.AsNoTracking().ToListAsync(Cancellation);
        rows.Should().OnlyContain(row => row.LockedBy == null && row.LockedUntil == null);
        rows.Count(row => row.ProcessedAt != null).Should().Be(2, "a delivery that has started is still marked");
        rows.Where(row => row.ProcessedAt == null).Should().OnlyContain(row => row.Attempts == 0);
    }

    [Fact]
    public async Task A_drain_in_which_every_delivery_fails_ends_before_the_end_of_the_table()
    {
        _handle = _ => throw new InvalidOperationException("the handler is down");
        await using var host = await StartAsync(outbox => outbox.DeliverInParallel(2, Key), batchSize: 5);

        await SaveAsync(host, [.. Enumerable.Range(0, 60).Select(number => $"key {number}:0")]);
        await WaitUntilAsync(() => _started.Count >= 5);
        await Task.Delay(500, Cancellation);

        // The commit can arrive during the drain, and then starts one more drain.
        _started.Count.Should().BeLessThan(30);
    }

    private static object? Key(IDomainEvent domainEvent) => domainEvent is IShelfNameEvent shelf ? shelf.Name.Split(':')[0] : null;

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref target)) && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }

    private static Shelf NewShelf(string name) => new(ShelfId.CreateUnique(), name, UserId.CreateUnique(), CatId.CreateUnique(), null);

    /// <summary>Saves a shelf per name, each in its own save, inside one transaction.</summary>
    private static async Task SaveAsync(ServiceProvider host, params string[] names)
    {
        await using var scope = host.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        foreach (var name in names)
        {
            context.Shelves.Add(NewShelf(name));
            await context.SaveChangesAsync(Cancellation);
        }

        await transaction.CommitAsync(Cancellation);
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

    private static OutboxBackgroundService<LibraryContext> Service(ServiceProvider host)
        => host.GetServices<IHostedService>().OfType<OutboxBackgroundService<LibraryContext>>().Single();

    private async Task<ServiceProvider> StartAsync(Action<OutboxOptions> configure, int batchSize = 100)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDDDToolkitEntityFramework(options => options
            .UseOutbox(outbox => configure(outbox.RegisterEvent<ShelfCreated>().RegisterEvent<ShelfRenamed>()))
            .DispatchInProcess(async (_, events, _) =>
            {
                foreach (var shelf in events.OfType<IShelfNameEvent>())
                {
                    _started.Enqueue(shelf.Name);
                    await _handle(shelf.Name);
                    _delivered.Enqueue(shelf.Name);
                }
            }));
        services.AddDbContext<LibraryContext>((provider, options) => options.UseSqlite($"DataSource={_file}").UseDDDToolkit(provider));
        services.AddOutboxBackgroundService<LibraryContext>(TimeSpan.FromHours(1), batchSize);
        var host = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        await using (var scope = host.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<LibraryContext>().Database.EnsureCreatedAsync(Cancellation);
        }

        await Service(host).StartAsync(Cancellation);
        return host;
    }
}
