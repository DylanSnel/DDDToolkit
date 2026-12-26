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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// <see cref="IOutboxObserver"/> receives the domain events of the messages that a batch delivered, once per
/// batch, and an exception in an observer does not fail a message.
/// </summary>
public sealed class OutboxObserverTests : IDisposable
{
    private readonly SqliteDatabase _db = new();
    private readonly RecordingObserver _observer = new();
    private readonly ShelfSink _sink = new();

    public void Dispose() => _db.Dispose();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private TestHost CreateHost(Action<OutboxOptions> outbox, bool dispatchInProcess = false)
        => new(
            _db,
            options => options.UseOutbox(o =>
            {
                o.RegisterEvent<ShelfCreated>();
                outbox(o);
            }),
            dispatchThroughRecorder: dispatchInProcess,
            services => services.AddOutboxProcessor<LibraryContext>());

    private static async Task SaveShelvesAsync(TestHost host, params string[] names)
    {
        foreach (var name in names)
        {
            await host.InScopeAsync(async context =>
            {
                context.Shelves.Add(new Shelf(ShelfId.CreateUnique(), name, UserId.CreateUnique(), CatId.CreateUnique(), null));
                await context.SaveChangesAsync();
            });
        }
    }

    private static Task<int> ProcessAsync(TestHost host, int batchSize = 100)
        => host.InScopeAsync((_, services) => services.GetRequiredService<OutboxProcessor<LibraryContext>>().ProcessPendingAsync(batchSize, Cancellation));

    private List<OutboxMessage> Rows()
    {
        using var check = _db.CreateLibraryContext();
        return check.Outbox.AsNoTracking().ToList();
    }

    [Fact]
    public async Task An_observer_gets_the_delivered_events_of_a_batch_in_one_call()
    {
        using var host = CreateHost(o => o.SendTo(_sink).Observe(_observer));
        await SaveShelvesAsync(host, "North", "South Bay");

        (await ProcessAsync(host)).Should().Be(2);

        _observer.Calls.Should().ContainSingle();
        var batch = _observer.Calls[0];
        batch.Select(e => ((ShelfCreated)e.Event).Name).Should().Equal("North", "South Bay");
        batch.Should().AllSatisfy(e =>
        {
            e.AggregateType.Should().Contain(nameof(Shelf));
            e.AggregateId.Should().NotBeNullOrEmpty();
        });
        batch.Select(e => e.MessageId).Should().BeEquivalentTo(Rows().Select(r => r.Id));
    }

    [Fact]
    public async Task A_message_that_failed_is_not_observed()
    {
        using var host = CreateHost(o => o.SendTo(_sink).Observe(_observer));
        _sink.Refuse("Broken");
        await SaveShelvesAsync(host, "Broken", "North");

        (await ProcessAsync(host)).Should().Be(1);

        _observer.Calls.Should().ContainSingle()
            .Which.Select(e => ((ShelfCreated)e.Event).Name).Should().Equal("North");
    }

    [Fact]
    public async Task An_observer_is_not_called_when_the_batch_delivered_nothing()
    {
        using var host = CreateHost(o => o.SendTo(_sink).Observe(_observer));
        _sink.Refuse("Broken");
        await SaveShelvesAsync(host, "Broken");

        await ProcessAsync(host);
        await ProcessAsync(host);

        _observer.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task An_exception_in_an_observer_leaves_the_messages_delivered_and_reaches_the_next_observer()
    {
        var failing = new RecordingObserver { Fail = true };
        using var host = CreateHost(o => o.SendTo(_sink).Observe(failing).Observe(_observer));
        await SaveShelvesAsync(host, "North");

        (await ProcessAsync(host)).Should().Be(1);

        failing.Calls.Should().ContainSingle();
        _observer.Calls.Should().ContainSingle();
        var row = Rows().Single();
        row.ProcessedAt.Should().NotBeNull();
        row.Attempts.Should().Be(1);
        row.LastError.Should().BeNull();

        (await ProcessAsync(host)).Should().Be(0, "the message is not delivered again");
        _sink.Delivered.Should().Equal("North");
    }

    [Fact]
    public async Task An_outbox_with_only_an_observer_needs_no_sink_and_no_dispatch()
    {
        using var host = CreateHost(o => o.Observe(_observer));
        await SaveShelvesAsync(host, "North");

        (await ProcessAsync(host)).Should().Be(1);

        _observer.Calls.Should().ContainSingle();
        Rows().Single().ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task An_observer_next_to_the_in_process_dispatch_leaves_the_dispatch_in_place()
    {
        using var host = CreateHost(o => o.Observe(_observer), dispatchInProcess: true);
        await SaveShelvesAsync(host, "North");

        (await ProcessAsync(host)).Should().Be(1);

        host.Recorder.Events.OfType<ShelfCreated>().Select(e => e.Name).Should().Equal("North");
        _observer.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task An_observer_registered_by_type_is_built_from_the_scope()
    {
        using var host = new TestHost(
            _db,
            options => options.UseOutbox(o =>
            {
                o.RegisterEvent<ShelfCreated>();
                o.Observe<ScopedObserver>();
            }),
            dispatchThroughRecorder: false,
            services => services.AddOutboxProcessor<LibraryContext>().AddSingleton(_observer).AddScoped<ScopedObserver>());
        await SaveShelvesAsync(host, "North");

        await ProcessAsync(host);

        _observer.Calls.Should().ContainSingle();
    }

    private sealed class RecordingObserver : IOutboxObserver
    {
        public bool Fail { get; init; }

        public List<IReadOnlyList<ObservedEvent>> Calls { get; } = [];

        public Task ObserveAsync(IReadOnlyList<ObservedEvent> events, CancellationToken cancellationToken = default)
        {
            Calls.Add(events.ToList());
            return Fail ? throw new InvalidOperationException("Redis is down") : Task.CompletedTask;
        }
    }

    private sealed class ScopedObserver(RecordingObserver inner) : IOutboxObserver
    {
        public Task ObserveAsync(IReadOnlyList<ObservedEvent> events, CancellationToken cancellationToken = default)
            => inner.ObserveAsync(events, cancellationToken);
    }

    private sealed class ShelfSink : IIntegrationEventSink
    {
        private readonly HashSet<string> _refused = [];

        public List<string> Delivered { get; } = [];

        public void Refuse(string shelf) => _refused.Add(shelf);

        public Task SendAsync(IntegrationEventMessage message, CancellationToken cancellationToken = default)
        {
            var shelf = ((ShelfCreated)message.Body!).Name;
            if (_refused.Contains(shelf))
            {
                throw new InvalidOperationException($"'{shelf}' cannot be delivered");
            }

            Delivered.Add(shelf);
            return Task.CompletedTask;
        }
    }
}
