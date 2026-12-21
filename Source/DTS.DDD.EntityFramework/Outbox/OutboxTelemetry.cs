using System.Diagnostics;
using DTS.DDD.Telemetry;

namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>Starts the activity of the delivery of one outbox message on the activity source <c>DTS.DDD</c>.</summary>
internal static class OutboxTelemetry
{
    private static readonly ActivitySource Source = new(DtsTelemetry.SourceName);

    /// <summary>
    /// Starts a consumer activity named <c>{EventName} process</c>. The parent is <see cref="OutboxMessage.TraceParent"/>
    /// when the row has a valid one. Without it the parent is the activity that runs the processor, if any.
    /// Returns <see langword="null"/> when nothing listens to the source.
    /// </summary>
    public static Activity? StartDelivery(OutboxMessage message)
    {
        if (!Source.HasListeners())
        {
            return null;
        }

        var parent = ActivityContext.TryParse(message.TraceParent, traceState: null, isRemote: true, out var context)
            ? context
            : default;

        var activity = Source.StartActivity($"{message.EventName} process", ActivityKind.Consumer, parent);
        activity?.SetTag(DtsTelemetry.Attributes.MessagingSystem, DtsTelemetry.OutboxMessagingSystem);
        activity?.SetTag(DtsTelemetry.Attributes.MessagingOperationType, "process");
        activity?.SetTag(DtsTelemetry.Attributes.MessagingDestinationName, message.EventName);
        activity?.SetTag(DtsTelemetry.Attributes.MessagingMessageId, message.Id.ToString());
        activity?.SetTag(DtsTelemetry.Attributes.OutboxAttempt, message.Attempts + 1);
        return activity;
    }

    /// <summary>Marks <paramref name="activity"/> as failed with the type of <paramref name="exception"/>.</summary>
    public static void Failed(Activity? activity, Exception exception)
    {
        if (activity is null)
        {
            return;
        }

        activity.SetStatus(ActivityStatusCode.Error);
        activity.SetTag(DtsTelemetry.Attributes.ErrorType, exception.GetType().FullName);
    }
}
