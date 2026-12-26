using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using DTS.DDD.Exceptions;
using DTS.DDD.Results;
using DTS.DDD.Telemetry;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Mediator.Tests;

/// <summary>
/// The mediator starts an activity on <see cref="DtsTelemetry.SourceName"/> for each command, query and request, and
/// records <see cref="DtsTelemetry.RequestDuration"/>. A failed result and a refusal carry their code and leave the
/// status unset. Only a fault sets status Error.
/// </summary>
public sealed class RequestTelemetryTests : IDisposable
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // Every test runs under a root activity of its own, so activities of tests that run beside it stay out.
    private readonly Activity _root = new Activity("telemetry test").Start();
    private readonly ConcurrentQueue<Activity> _stopped = new();
    private readonly ConcurrentQueue<(double Seconds, Dictionary<string, object?> Tags)> _durations = new();
    private readonly ActivityListener _activities;
    private readonly MeterListener _meters = new();

    public RequestTelemetryTests()
    {
        var trace = _root.TraceId;
        _activities = new ActivityListener
        {
            ShouldListenTo = source => source.Name == DtsTelemetry.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.TraceId == trace)
                {
                    _stopped.Enqueue(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(_activities);

        _meters.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == DtsTelemetry.MeterName && instrument.Name == DtsTelemetry.RequestDuration)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _meters.SetMeasurementEventCallback<double>((_, seconds, tags, _) =>
        {
            var copy = new Dictionary<string, object?>();
            foreach (var tag in tags)
            {
                copy[tag.Key] = tag.Value;
            }

            // The request types are private to this class, so no other test records them.
            if (copy.TryGetValue(DtsTelemetry.Attributes.RequestName, out var name) && name is nameof(Shelve) or nameof(Lend) or nameof(CountShelves))
            {
                _durations.Enqueue((seconds, copy));
            }
        });
        _meters.Start();
    }

    [Fact]
    public async Task A_command_gets_an_activity_named_after_its_type_below_the_current_activity()
    {
        await using var provider = Provider(services => services.AddCommandHandler<Shelve, Result<int>, OnShelve>());

        _ = await Send(provider, new Shelve("Dune"));

        var activity = _stopped.Should().ContainSingle().Which;
        activity.OperationName.Should().Be(nameof(Shelve));
        activity.ParentSpanId.Should().Be(_root.SpanId);
        activity.GetTagItem(DtsTelemetry.Attributes.RequestKind).Should().Be("command");
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorCode).Should().BeNull();
        activity.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Fact]
    public async Task A_failed_result_carries_its_code_and_leaves_the_status_unset()
    {
        await using var provider = Provider(services => services.AddCommandHandler<Shelve, Result<int>, OnShelve>());

        _ = await Send(provider, new Shelve("missing"));

        var activity = _stopped.Should().ContainSingle().Which;
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorCode).Should().Be("Library.Book.NotFound");
        activity.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Fact]
    public async Task A_refusal_of_a_behavior_carries_its_code_on_the_activity_and_the_handler_does_not_run()
    {
        await using var provider = Provider(services => services
            .AddCommandHandler<Shelve, Result<int>, OnShelve>()
            .AddPipelineBehavior(typeof(RefuseEverything<,>)));

        var result = await Send(provider, new Shelve("Dune"));

        result.Error.Code.Should().Be("Library.Shelf.Closed");
        var activity = _stopped.Should().ContainSingle().Which;
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorCode).Should().Be("Library.Shelf.Closed");
        activity.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Fact]
    public async Task A_refusal_of_a_request_without_a_result_carries_its_code_and_still_throws()
    {
        await using var provider = Provider(services => services
            .AddQueryHandler<CountShelves, int, OnCountShelves>()
            .AddPipelineBehavior(typeof(RefuseEverything<,>)));

        var send = async () => await provider.CreateAsyncScope().ServiceProvider.GetRequiredService<ISender>().Send(new CountShelves(), Cancellation);

        await send.Should().ThrowAsync<ErrorException>();
        var activity = _stopped.Should().ContainSingle().Which;
        activity.GetTagItem(DtsTelemetry.Attributes.RequestKind).Should().Be("query");
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorCode).Should().Be("Library.Shelf.Closed");
        activity.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Fact]
    public async Task A_fault_sets_status_error_and_the_exception_type()
    {
        await using var provider = Provider(services => services.AddCommandHandler<Lend, Result, OnLend>());

        var send = async () => await provider.CreateAsyncScope().ServiceProvider.GetRequiredService<ISender>().Send(new Lend(), Cancellation);

        await send.Should().ThrowAsync<InvalidOperationException>();
        var activity = _stopped.Should().ContainSingle().Which;
        activity.Status.Should().Be(ActivityStatusCode.Error);
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorType).Should().Be(typeof(InvalidOperationException).FullName);
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorCode).Should().BeNull();
    }

    [Theory]
    [InlineData("conflict", DtsTelemetry.ConcurrencyConflictCode)]
    [InlineData("invariant", "CheckInvariants")]
    public async Task A_concurrency_conflict_and_a_broken_invariant_are_answers_with_a_code(string kind, string code)
    {
        await using var provider = Provider(services => services.AddCommandHandler<Return, Result, OnReturn>());

        var send = async () => await provider.CreateAsyncScope().ServiceProvider.GetRequiredService<ISender>().Send(new Return(kind), Cancellation);

        await send.Should().ThrowAsync<DDDToolkitException>();
        var activity = _stopped.Should().ContainSingle().Which;
        activity.GetTagItem(DtsTelemetry.Attributes.ErrorCode).Should().Be(code);
        activity.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Fact]
    public async Task The_duration_carries_the_name_the_kind_the_outcome_and_the_code()
    {
        await using var provider = Provider(services => services
            .AddCommandHandler<Shelve, Result<int>, OnShelve>()
            .AddCommandHandler<Lend, Result, OnLend>());

        _ = await Send(provider, new Shelve("Dune"));
        _ = await Send(provider, new Shelve("missing"));
        var fault = async () => await provider.CreateAsyncScope().ServiceProvider.GetRequiredService<ISender>().Send(new Lend(), Cancellation);
        await fault.Should().ThrowAsync<InvalidOperationException>();

        _durations.Should().HaveCount(3).And.OnlyContain(duration => duration.Seconds >= 0);
        _durations.Select(duration => Describe(duration.Tags)).Should().Equal(
            "Shelve command ok -",
            "Shelve command failed Library.Book.NotFound",
            "Lend command fault -");
    }

    public void Dispose()
    {
        _meters.Dispose();
        _activities.Dispose();
        _root.Dispose();
    }

    private static string Describe(Dictionary<string, object?> tags)
        => string.Join(' ',
            tags[DtsTelemetry.Attributes.RequestName],
            tags[DtsTelemetry.Attributes.RequestKind],
            tags[DtsTelemetry.Attributes.RequestOutcome],
            tags.GetValueOrDefault(DtsTelemetry.Attributes.ErrorCode) ?? "-");

    private static async Task<Result<int>> Send(ServiceProvider provider, Shelve command)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Cancellation);
    }

    private static ServiceProvider Provider(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDDDToolkitMediator();
        register(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private sealed record Shelve(string Title) : ICommand<Result<int>>;

    private sealed record Lend : ICommand<Result>;

    private sealed record Return(string Kind) : ICommand<Result>;

    private sealed record CountShelves : IQuery<int>;

    private sealed class OnShelve : ICommandHandler<Shelve, Result<int>>
    {
        public ValueTask<Result<int>> Handle(Shelve command, CancellationToken cancellationToken)
        {
            Result<int> result = command.Title == "missing" ? new NotFoundError("Library.Book.NotFound", "No such book.") : 1;
            return ValueTask.FromResult(result);
        }
    }

    private sealed class OnLend : ICommandHandler<Lend, Result>
    {
        public ValueTask<Result> Handle(Lend command, CancellationToken cancellationToken) => throw new InvalidOperationException("The test fails on purpose.");
    }

    private sealed class OnReturn : ICommandHandler<Return, Result>
    {
        public ValueTask<Result> Handle(Return command, CancellationToken cancellationToken)
            => command.Kind == "conflict"
                ? throw new ConcurrencyConflictException(typeof(Return), 1)
                : throw new InvariantViolationException(typeof(Return), 1, "A book is on one shelf.");
    }

    private sealed class OnCountShelves : IQueryHandler<CountShelves, int>
    {
        public ValueTask<int> Handle(CountShelves query, CancellationToken cancellationToken) => ValueTask.FromResult(1);
    }

    private sealed class RefuseEverything<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
        where TMessage : notnull, IMessage
    {
        public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
            => throw new NotPermittedError("Library.Shelf.Closed", "The shelf is closed.").ToException();
    }
}
