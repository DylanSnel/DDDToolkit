using System.Collections.Concurrent;
using System.Diagnostics;
using DTS.DDD.BaseTypes;
using DTS.DDD.EntityFramework.Outbox;
using DTS.DDD.EntityFramework.Tests.Domain;
using DTS.DDD.EntityFramework.Tests.Domain.Events;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.Interfaces;
using DTS.DDD.Telemetry;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// The save writes the <c>traceparent</c> of the current activity into <see cref="OutboxMessage.TraceParent"/>, and the
/// processor delivers the row in an activity with that parent.
/// </summary>
public sealed class OutboxTraceTests : IDisposable
{
    private const string RequestSourceName = "DTS.DDD.EntityFramework.Tests.OutboxTrace";

    private static readonly ActivitySource Request = new(RequestSourceName);

    private readonly SqliteDatabase _db = new();
    private readonly TraceSink _sink = new();
    private readonly ConcurrentBag<Activity> _deliveries = [];
    private readonly ActivityListener _listener;

    public OutboxTraceTests()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == DtsTelemetry.SourceName || source.Name == RequestSourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.Source.Name == DtsTelemetry.SourceName && activity.Kind == ActivityKind.Consumer)
                {
                    _deliveries.Add(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose()
    {
        _listener.Dispose();
        _db.Dispose();
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private TestHost CreateHost()
        => new(
            _db,
            options => options.UseOutbox(o =>
            {
                o.RegisterEvent<ShelfCreated>();
                o.SendTo(_sink);
            }),
            dispatchThroughRecorder: false,
            services => services.AddOutboxProcessor<LibraryContext>());

    private static Task SaveShelfAsync(TestHost host, string name)
        => host.InScopeAsync(async context =>
        {
            context.Shelves.Add(new Shelf(ShelfId.CreateUnique(), name, UserId.CreateUnique(), CatId.CreateUnique(), null));
            await context.SaveChangesAsync();
        });

    private static Task<int> ProcessAsync(TestHost host)
        => host.InScopeAsync((_, services) => services.GetRequiredService<OutboxProcessor<LibraryContext>>().ProcessPendingAsync(10, Cancellation));

    private OutboxMessage Row(string shelf)
    {
        using var check = _db.CreateLibraryContext();
        return check.Outbox.AsEnumerable().Single(m => m.Payload.Contains($"\"Name\":\"{shelf}\"", StringComparison.Ordinal));
    }

    private Activity DeliveryOf(OutboxMessage row)
        => _deliveries.Single(a => (string?)a.GetTagItem(DtsTelemetry.Attributes.MessagingMessageId) == row.Id.ToString());

    [Fact]
    public async Task The_save_writes_the_traceparent_of_the_current_activity()
    {
        using var host = CreateHost();

        string requestId;
        using (var request = Request.StartActivity("EditShelfCommand"))
        {
            requestId = request!.Id!;
            await SaveShelfAsync(host, "North");
        }

        Row("North").TraceParent.Should().Be(requestId);
        requestId.Should().MatchRegex("^00-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}$");
    }

    [Fact]
    public async Task A_save_without_a_current_activity_writes_no_traceparent()
    {
        using var host = CreateHost();

        await SaveShelfAsync(host, "South Bay");

        Row("South Bay").TraceParent.Should().BeNull();
    }

    [Fact]
    public async Task The_delivery_runs_in_the_trace_of_the_request_that_raised_the_event()
    {
        using var host = CreateHost();

        ActivityTraceId traceId;
        ActivitySpanId requestSpan;
        using (var request = Request.StartActivity("EditShelfCommand"))
        {
            traceId = request!.TraceId;
            requestSpan = request.SpanId;
            await SaveShelfAsync(host, "North Coast");
        }

        (await ProcessAsync(host)).Should().Be(1);

        var delivery = DeliveryOf(Row("North Coast"));
        delivery.DisplayName.Should().Be("shelf.created process", "the activity takes the event name of the row");
        delivery.TraceId.Should().Be(traceId);
        delivery.ParentSpanId.Should().Be(requestSpan);
        delivery.HasRemoteParent.Should().BeTrue();
        delivery.GetTagItem(DtsTelemetry.Attributes.MessagingSystem).Should().Be(DtsTelemetry.OutboxMessagingSystem);
        delivery.GetTagItem(DtsTelemetry.Attributes.MessagingOperationType).Should().Be("process");
        delivery.GetTagItem(DtsTelemetry.Attributes.MessagingDestinationName).Should().Be("shelf.created");
        delivery.GetTagItem(DtsTelemetry.Attributes.OutboxAttempt).Should().Be(1);
        delivery.Status.Should().Be(ActivityStatusCode.Unset);
        _sink.TraceIds["North Coast"].Should().Be(traceId, "the sink runs inside the activity of the delivery");
    }

    [Fact]
    public async Task A_failed_delivery_sets_the_status_to_Error_with_the_exception_type()
    {
        using var host = CreateHost();
        _sink.Down = true;

        using (Request.StartActivity("EditShelfCommand"))
        {
            await SaveShelfAsync(host, "Harbor");
        }

        (await ProcessAsync(host)).Should().Be(0);

        var delivery = DeliveryOf(Row("Harbor"));
        delivery.Status.Should().Be(ActivityStatusCode.Error);
        delivery.GetTagItem(DtsTelemetry.Attributes.ErrorType).Should().Be(typeof(DTS.DDD.EntityFramework.Integration.IntegrationEventDeliveryException).FullName, "the processor wraps the exception of the sink");
    }

    private sealed class TraceSink : IIntegrationEventSink
    {
        public bool Down { get; set; }

        public ConcurrentDictionary<string, ActivityTraceId?> TraceIds { get; } = new();

        public Task SendAsync(IntegrationEventMessage message, CancellationToken cancellationToken = default)
        {
            var shelf = ((ShelfCreated)message.Body!).Name;
            if (Down)
            {
                throw new InvalidOperationException($"'{shelf}' cannot be delivered");
            }

            TraceIds[shelf] = Activity.Current?.TraceId;
            return Task.CompletedTask;
        }
    }
}
