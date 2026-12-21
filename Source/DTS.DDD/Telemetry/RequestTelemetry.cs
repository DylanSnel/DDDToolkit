using System.Diagnostics;
using System.Diagnostics.Metrics;
using DTS.DDD.Exceptions;
using DTS.DDD.Invariants;
using DTS.DDD.Results;

namespace DTS.DDD.Telemetry;

/// <summary>The activity and the duration of each request that the mediator sends to a handler.</summary>
internal static class RequestTelemetry
{
    private static readonly string? Version = typeof(RequestTelemetry).Assembly.GetName().Version?.ToString();

    private static readonly ActivitySource Source = new(DtsTelemetry.SourceName, Version);

    private static readonly Meter Meter = new(DtsTelemetry.MeterName, Version);

    // The bucket boundaries of http.server.request.duration in ASP.NET Core, so both histograms line up.
    private static readonly Histogram<double> Duration = Meter.CreateHistogram(
        DtsTelemetry.RequestDuration,
        unit: "s",
        description: "The time a request takes in the mediator, from the first pipeline behavior to the answer of the handler.",
        advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10] });

    public const string Command = "command";
    public const string Query = "query";
    public const string Request = "request";

    /// <summary>Whether a listener reads the activities or the histogram. Without one, the mediator skips this class and allocates nothing for it.</summary>
    public static bool IsListenedTo => Source.HasListeners() || Duration.Enabled;

    public static async ValueTask<TResponse> RunAsync<TMessage, TResponse>(string kind, Func<ValueTask<TResponse>> send)
    {
        var started = Stopwatch.GetTimestamp();
        using var activity = Source.StartActivity(typeof(TMessage).Name);
        activity?.SetTag(DtsTelemetry.Attributes.RequestKind, kind);

        var outcome = DtsTelemetry.Outcomes.Fault;
        string? errorCode = null;
        try
        {
            var response = await send().ConfigureAwait(false);
            if (ResultResponse<TResponse>.ErrorOf(response) is { } error)
            {
                outcome = DtsTelemetry.Outcomes.Failed;
                errorCode = error.Code;
            }
            else
            {
                outcome = DtsTelemetry.Outcomes.Ok;
            }

            return response;
        }
        catch (Exception exception) when (AnswerCodeOf(exception) is { } code)
        {
            // A request without a Result response lets the refusal through as an exception. It is an answer to the caller.
            outcome = DtsTelemetry.Outcomes.Failed;
            errorCode = code;
            throw;
        }
        catch (OperationCanceledException)
        {
            outcome = DtsTelemetry.Outcomes.Canceled;
            throw;
        }
        catch (Exception exception)
        {
            outcome = DtsTelemetry.Outcomes.Fault;
            activity?.SetStatus(ActivityStatusCode.Error);
            activity?.SetTag(DtsTelemetry.Attributes.ErrorType, exception.GetType().FullName);
            throw;
        }
        finally
        {
            if (errorCode is not null)
            {
                activity?.SetTag(DtsTelemetry.Attributes.ErrorCode, errorCode);
            }

            Record(typeof(TMessage).Name, kind, outcome, errorCode, Stopwatch.GetElapsedTime(started).TotalSeconds);
        }
    }

    private static string? AnswerCodeOf(Exception exception) => exception switch
    {
        ConcurrencyConflictException => DtsTelemetry.ConcurrencyConflictCode,
        InvariantViolationException broken => broken.InvariantViolations is [var first, ..] ? first.Code : InvariantViolation.SeamCode,
        _ => Errors.FromException(exception)?.Code,
    };

    private static void Record(string name, string kind, string outcome, string? errorCode, double seconds)
    {
        if (!Duration.Enabled)
        {
            return;
        }

        var tags = new TagList
        {
            { DtsTelemetry.Attributes.RequestName, name },
            { DtsTelemetry.Attributes.RequestKind, kind },
            { DtsTelemetry.Attributes.RequestOutcome, outcome },
        };
        if (errorCode is not null)
        {
            tags.Add(DtsTelemetry.Attributes.ErrorCode, errorCode);
        }

        Duration.Record(seconds, tags);
    }
}
