using System.Security.Cryptography;
using DTS.DDD.BaseTypes;
using DTS.DDD.EntityFramework.Integration;
using DTS.DDD.EntityFramework.Options;
using DTS.DDD.EntityFramework.Outbox;
using DTS.DDD.EntityFramework.Tests.Domain;
using DTS.DDD.EntityFramework.Tests.Domain.Events;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.EntityFramework.Tests.IntegrationEvents;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// <see cref="IOutboundIntegrationEvent{TDomainEvent, TContract}"/>: the translation as a class, built
/// at delivery from the processor's scope.
/// </summary>
public sealed class OutboundIntegrationEventTests : IDisposable
{
    private readonly SqliteDatabase _db = new();
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 9, 13, 12, 0, 0, TimeSpan.Zero));

    public void Dispose() => _db.Dispose();

    private TestHost CreateHost(Action<OutboxOptions> outbox, OutboundSwitch? outboundSwitch = null)
        => new(
            _db,
            options =>
            {
                options.TimeProvider = _clock;
                options.UseOutbox(o =>
                {
                    o.RegisterEvent<ShelfCreated>().RegisterEvent<ShelfRenamed>().RegisterEvent<BookAdded>();
                    outbox(o);
                });
            },
            dispatchThroughRecorder: false,
            collection =>
            {
                collection.AddOutboxProcessor<LibraryContext>();
                collection.AddSingleton(outboundSwitch ?? new OutboundSwitch());
            });

    private static async Task<Shelf> SaveShelfAsync(TestHost host, string name = "Fiction", Action<Shelf>? change = null)
    {
        var shelf = new Shelf(ShelfId.CreateUnique(), name, UserId.CreateUnique(), CatId.CreateUnique(), null);
        change?.Invoke(shelf);

        await host.InScopeAsync(async context =>
        {
            context.Shelves.Add(shelf);
            await context.SaveChangesAsync();
        });

        return shelf;
    }

    private static Task<int> ProcessAsync(TestHost host)
        => host.InScopeAsync((_, services) => services.GetRequiredService<OutboxProcessor<LibraryContext>>().ProcessPendingAsync());

    private static OutboxOptions PublishOpened(OutboxOptions outbox)
        => outbox.PublishWith<ShelfCreated, ShelfOpenedV3>(
            "library.shelf-opened",
            3,
            static services => new PublishShelfOpened(services.GetRequiredService<LibraryContext>(), services.GetRequiredService<OutboundSwitch>()));

    private static OutboxOptions PublishChanges(OutboxOptions outbox)
        => outbox
            .PublishWith<ShelfRenamed, ShelfRenamedV1>("ShelfRenamedV1", 1, static _ => new PublishShelfChanges())
            .PublishWith<BookAdded, BookShelved>("BookShelved", 1, static _ => new PublishShelfChanges());

    [Fact]
    public async Task An_outbound_class_is_built_from_the_processors_scope_and_can_read_the_module()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => PublishOpened(outbox).SendTo(sink));
        await SaveShelfAsync(host, "Fiction");
        var shelf = await SaveShelfAsync(host, "Poetry");

        await ProcessAsync(host);

        var published = sink.Messages.Where(m => m.Body is ShelfOpenedV3 opened && opened.ShelfId == shelf.Id.ToString()).Should().ContainSingle().Subject;
        published.Name.Should().Be("library.shelf-opened", "the contract still supplies the published name");
        published.Version.Should().Be(3);
        ((ShelfOpenedV3)published.Body!).DisplayName.Should().Be("Poetry (2 shelves)", "the class read the module's own context, which a lambda could not");
    }

    [Fact]
    public async Task Returning_null_drops_that_one_occurrence()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => PublishOpened(outbox).SendTo(sink));
        await SaveShelfAsync(host, "Private");
        await SaveShelfAsync(host, "Public");

        var processed = await ProcessAsync(host);

        processed.Should().Be(2, "a dropped occurrence still counts as delivered");
        sink.Messages.Should().ContainSingle().Which.Payload.Should().Contain("Public");
    }

    [Fact]
    public async Task A_throwing_outbound_class_fails_the_delivery_and_the_retry_runs_it_again()
    {
        var sink = new RecordingSink();
        var outboundSwitch = new OutboundSwitch { Fail = true };
        using var host = CreateHost(outbox => PublishOpened(outbox).SendTo(sink), outboundSwitch);
        await SaveShelfAsync(host);

        var processed = await ProcessAsync(host);

        processed.Should().Be(0);
        sink.Messages.Should().BeEmpty("nothing reaches a sink when the contract could not be made");
        using (var check = _db.CreateLibraryContext())
        {
            var row = await check.Outbox.SingleAsync(TestContext.Current.CancellationToken);
            row.ProcessedAt.Should().BeNull();
            row.Attempts.Should().Be(1);
            row.LastError.Should().Contain("lookup is down");
        }

        outboundSwitch.Fail = false;
        _clock.Advance(TimeSpan.FromSeconds(5));
        (await ProcessAsync(host)).Should().Be(1);
        sink.Messages.Should().ContainSingle();
    }

    [Fact]
    public async Task One_class_can_publish_several_events()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => PublishChanges(outbox).SendTo(sink));
        await SaveShelfAsync(host, change: shelf =>
        {
            shelf.Rename("Poetry");
            shelf.AddBook("Dune");
        });

        await ProcessAsync(host);

        sink.Messages.Select(m => m.Body).Should().Contain(body => body is ShelfRenamedV1).And.Contain(body => body is BookShelved);
        sink.Messages.Should().Contain(m => m.Name == "shelf.created", "an event the class does not publish is published as it stands");
    }

    [Fact]
    public async Task The_generated_registration_publishes_through_every_outbound_class_in_the_assembly()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => outbox.AddEfTestsIntegrationEvents().SendTo(sink));
        await SaveShelfAsync(host, "Fiction", shelf => shelf.AddBook("Dune"));

        await ProcessAsync(host);

        sink.Messages.Select(m => m.Body).Should().Contain(body => body is ShelfOpenedV3).And.Contain(body => body is BookShelved);
        sink.Messages.Should().Contain(m => m.Name == "library.shelf-opened" && m.Version == 3, "the name and version were written into the registration when this assembly compiled");
        host.Options.OutboxFor(typeof(LibraryContext))!.IntegrationEvents.MappedEventTypes
            .Should().Contain([typeof(ShelfCreated), typeof(ShelfRenamed), typeof(BookAdded)]);
    }

    [Fact]
    public async Task One_method_creates_the_contract_for_events_that_share_an_interface()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => outbox
            .PublishWith<ShelfCreated, ShelfNamedV1>(nameof(ShelfNamedV1), 1, static _ => new PublishShelfName())
            .PublishWith<ShelfRenamed, ShelfNamedV1>(nameof(ShelfNamedV1), 1, static _ => new PublishShelfName())
            .SendTo(sink));
        var shelf = await SaveShelfAsync(host, "Fiction", created => created.Rename("Poetry"));

        await ProcessAsync(host);

        sink.Messages.Select(m => m.Body).Should().BeEquivalentTo([new ShelfNamedV1(shelf.Id.ToString(), "Fiction"), new ShelfNamedV1(shelf.Id.ToString(), "Poetry")]);
    }

    [Fact]
    public void A_class_and_a_lambda_cannot_both_publish_the_same_contract()
    {
        var map = new IntegrationEventMap().PublishAs<ShelfCreated, ShelfOpenedV3>(e => new ShelfOpenedV3(e.ShelfId.ToString(), e.Name));

        var twice = () => map.PublishWith<ShelfCreated, ShelfOpenedV3>("library.shelf-opened", 3, static services => new PublishShelfOpened(services.GetRequiredService<LibraryContext>(), services.GetRequiredService<OutboundSwitch>()));

        twice.Should().Throw<ArgumentException>().WithMessage("*ShelfCreated*already mapped*");
    }

    private static OutboxOptions PublishTwice(OutboxOptions outbox)
        => PublishOpened(outbox).PublishAs<ShelfCreated, ShelfNamedV1>(created => new ShelfNamedV1(created.ShelfId.ToString(), created.Name));

    [Fact]
    public async Task One_event_goes_out_as_each_of_its_contracts_with_a_message_id_per_contract()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => PublishTwice(outbox).SendTo(sink));
        await SaveShelfAsync(host, "Fiction");

        (await ProcessAsync(host)).Should().Be(1, "both contracts come from one outbox row");

        sink.Messages.Select(m => m.Body!.GetType()).Should().Equal(typeof(ShelfOpenedV3), typeof(ShelfNamedV1));
        sink.Messages.Select(m => (m.Name, m.Version)).Should().Equal(("library.shelf-opened", 3), (IntegrationEventContract.NameOf<ShelfNamedV1>(), 1));
        using var check = _db.CreateLibraryContext();
        var row = await check.Outbox.SingleAsync(TestContext.Current.CancellationToken);
        row.ProcessedAt.Should().NotBeNull();
        sink.Messages.Select(m => m.MessageId).Append(row.Id).Should().OnlyHaveUniqueItems("the inbox and a broker skip a second message with the same id");
        sink.Messages.Should().OnlyContain(m => m.OccurredAt == row.OccurredAt && m.AggregateId == row.AggregateId);
    }

    [Fact]
    public async Task A_contract_that_cannot_be_created_does_not_stop_the_other_and_a_retry_keeps_the_message_ids()
    {
        var sink = new RecordingSink();
        var outboundSwitch = new OutboundSwitch { Fail = true };
        using var host = CreateHost(outbox => PublishTwice(outbox).SendTo(sink), outboundSwitch);
        await SaveShelfAsync(host);

        (await ProcessAsync(host)).Should().Be(0);
        var first = sink.Messages.Should().ContainSingle().Subject;
        first.Body.Should().BeOfType<ShelfNamedV1>();
        using (var check = _db.CreateLibraryContext())
        {
            var row = await check.Outbox.SingleAsync(TestContext.Current.CancellationToken);
            row.ProcessedAt.Should().BeNull();
            row.LastError.Should().Contain("lookup is down");
        }

        outboundSwitch.Fail = false;
        _clock.Advance(TimeSpan.FromSeconds(5));
        (await ProcessAsync(host)).Should().Be(1);

        sink.Messages.Should().HaveCount(3);
        sink.Messages.Last(m => m.Body is ShelfNamedV1).MessageId.Should().Be(first.MessageId, "a consumer skips the repeat by its id");
    }

    [Fact]
    public async Task The_failures_of_every_contract_are_recorded_on_the_row()
    {
        var sink = new RecordingSink { Refuse = true };
        using var host = CreateHost(outbox => PublishTwice(outbox).SendTo(sink));
        await SaveShelfAsync(host);

        (await ProcessAsync(host)).Should().Be(0);

        sink.Attempts.Should().Be(2, "each contract is offered to the sink");
        using var check = _db.CreateLibraryContext();
        (await check.Outbox.SingleAsync(TestContext.Current.CancellationToken)).LastError
            .Should().Contain("library.shelf-opened").And.Contain(IntegrationEventContract.NameOf<ShelfNamedV1>());
    }

    [Fact]
    public async Task A_contract_that_returns_null_leaves_the_other_contract()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => PublishTwice(outbox).SendTo(sink));
        await SaveShelfAsync(host, "Private");

        (await ProcessAsync(host)).Should().Be(1);

        sink.Messages.Should().ContainSingle().Which.Body.Should().BeOfType<ShelfNamedV1>();
    }

    [Fact]
    public async Task The_message_id_of_a_contract_comes_from_the_event_id_and_the_contract_name()
    {
        var sink = new RecordingSink();
        using var host = CreateHost(outbox => PublishTwice(outbox).SendTo(sink));
        await SaveShelfAsync(host);
        await ProcessAsync(host);
        using var check = _db.CreateLibraryContext();
        var row = await check.Outbox.SingleAsync(TestContext.Current.CancellationToken);

        // Consumers store this id in their inbox, so the calculation is written out here a second time.
        var hash = SHA256.HashData([.. row.Id.ToByteArray(bigEndian: true), .. "library.shelf-opened"u8]);
        hash[6] = (byte)((hash[6] & 0x0F) | 0x80);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);

        sink.Messages.Single(m => m.Name == "library.shelf-opened").MessageId.Should().Be(new Guid(hash.AsSpan(0, 16), bigEndian: true));
    }

    [Fact]
    public async Task The_map_returns_every_contract_and_refuses_a_call_that_can_return_only_one()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var created = new ShelfCreated(ShelfId.CreateUnique(), "Fiction");
        var map = new IntegrationEventMap()
            .PublishAs<ShelfCreated, ShelfNamedV1>(e => new ShelfNamedV1(e.ShelfId.ToString(), e.Name))
            .PublishAs<ShelfCreated, ShelfOpenedV3>(e => new ShelfOpenedV3(e.ShelfId.ToString(), e.Name));

        (await map.ConvertAllAsync(created, provider, TestContext.Current.CancellationToken)).Select(contract => contract.GetType())
            .Should().Equal(typeof(ShelfNamedV1), typeof(ShelfOpenedV3));
        (await new IntegrationEventMap().ConvertAllAsync(created, provider, TestContext.Current.CancellationToken)).Should().Equal(created);

        var one = async () => await map.ConvertAsync(created, provider, TestContext.Current.CancellationToken);
        await one.Should().ThrowAsync<InvalidOperationException>().WithMessage("*2 contracts*ConvertAllAsync*");
        var describe = () => map.TryDescribeContract(typeof(ShelfCreated), out _, out _);
        describe.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void DoNotPublish_cannot_be_combined_with_a_contract()
    {
        var before = () => new IntegrationEventMap().DoNotPublish<ShelfCreated>().PublishAs<ShelfCreated, ShelfNamedV1>(_ => null);
        var after = () => new IntegrationEventMap().PublishAs<ShelfCreated, ShelfNamedV1>(_ => null).DoNotPublish<ShelfCreated>();

        before.Should().Throw<ArgumentException>().WithMessage("*already mapped*DoNotPublish*");
        after.Should().Throw<ArgumentException>().WithMessage("*already mapped*DoNotPublish*");
    }

    [Fact]
    public async Task The_map_converts_unmapped_mapped_and_class_based_entries()
    {
        using var provider = new ServiceCollection().AddSingleton(new OutboundSwitch()).BuildServiceProvider();
        var created = new ShelfCreated(ShelfId.CreateUnique(), "Fiction");
        var renamed = new ShelfRenamed(created.ShelfId, "Poetry");
        var map = new IntegrationEventMap().PublishWith<ShelfRenamed, ShelfRenamedV1>("ShelfRenamedV1", 1, static _ => new PublishShelfChanges()).PublishWith<BookAdded, BookShelved>("BookShelved", 1, static _ => new PublishShelfChanges());

        map.IsMapped(typeof(ShelfCreated)).Should().BeFalse();
        (await map.ConvertAsync(created, provider, TestContext.Current.CancellationToken)).Should().BeSameAs(created, "no entry means the domain event itself is published");

        map.IsMapped(typeof(ShelfRenamed)).Should().BeTrue();
        (await map.ConvertAsync(renamed, provider, TestContext.Current.CancellationToken)).Should().Be(new ShelfRenamedV1(created.ShelfId.ToString(), "Poetry"));
    }

#pragma warning disable CS0618 // TryConvert is obsolete; these pin down what it still does.
    [Fact]
    public void The_obsolete_TryConvert_still_runs_a_lambda_and_refuses_a_class()
    {
        var map = new IntegrationEventMap()
            .PublishAs<ShelfCreated, ShelfOpenedV3>(e => new ShelfOpenedV3(e.ShelfId.ToString(), e.Name))
            .PublishWith<ShelfRenamed, ShelfRenamedV1>("ShelfRenamedV1", 1, static _ => new PublishShelfChanges()).PublishWith<BookAdded, BookShelved>("BookShelved", 1, static _ => new PublishShelfChanges());
        var shelf = ShelfId.CreateUnique();

        map.TryConvert(new ShelfCreated(shelf, "Fiction"), out var contract).Should().BeTrue();
        contract.Should().BeOfType<ShelfOpenedV3>();

        var withServices = () => map.TryConvert(new ShelfRenamed(shelf, "Poetry"), out _);
        withServices.Should().Throw<InvalidOperationException>().WithMessage("*ConvertAsync*");
    }
#pragma warning restore CS0618

    private sealed record ShelfNamedV1(string ShelfId, string Name);

    /// <summary>One CreateAsync creates a <see cref="ShelfNamedV1"/> from both shelf events. The class is private, so the generated registration of this assembly does not register it.</summary>
    private sealed class PublishShelfName
        : IOutboundIntegrationEvent<ShelfCreated, IShelfNameEvent, ShelfNamedV1>,
          IOutboundIntegrationEvent<ShelfRenamed, IShelfNameEvent, ShelfNamedV1>
    {
        public ValueTask<ShelfNamedV1?> CreateAsync(IShelfNameEvent named, CancellationToken cancellationToken)
            => new(new ShelfNamedV1(named.ShelfId.ToString(), named.Name));
    }
}

public sealed record ShelfRenamedV1(string ShelfId, string Name);

/// <summary>Lets a test make <see cref="PublishShelfOpened"/> fail.</summary>
public sealed class OutboundSwitch
{
    public bool Fail { get; set; }
}

/// <summary>Enriches from the module's own context, drops private shelves, and fails on request.</summary>
public sealed class PublishShelfOpened(LibraryContext context, OutboundSwitch outboundSwitch) : IOutboundIntegrationEvent<ShelfCreated, ShelfOpenedV3>
{
    public async ValueTask<ShelfOpenedV3?> CreateAsync(ShelfCreated created, CancellationToken cancellationToken)
    {
        if (outboundSwitch.Fail)
        {
            throw new InvalidOperationException("The lookup is down.");
        }

        if (created.Name == "Private")
        {
            return null;
        }

        var shelves = await context.Shelves.CountAsync(cancellationToken);
        return new ShelfOpenedV3(created.ShelfId.ToString(), $"{created.Name} ({shelves} shelves)");
    }
}

/// <summary>Two events from one class, no services.</summary>
public sealed class PublishShelfChanges : IOutboundIntegrationEvent<ShelfRenamed, ShelfRenamedV1>, IOutboundIntegrationEvent<BookAdded, BookShelved>
{
    public ValueTask<ShelfRenamedV1?> CreateAsync(ShelfRenamed renamed, CancellationToken cancellationToken)
        => new(new ShelfRenamedV1(renamed.ShelfId.ToString(), renamed.Name));

    public ValueTask<BookShelved?> CreateAsync(BookAdded added, CancellationToken cancellationToken)
        => new(new BookShelved(added.BookId.ToString()));
}
