namespace DTS.DDD.Telemetry;

/// <summary>
/// The names of the activity source, the meter and the attributes that DTS writes with
/// <see cref="System.Diagnostics.ActivitySource"/> and <see cref="System.Diagnostics.Metrics.Meter"/>. A host listens to
/// them with OpenTelemetry, for example <c>tracing.AddSource(DtsTelemetry.SourceName)</c>. The package
/// <c>DylansTechStack.Pro.OpenTelemetry</c> of DTS Pro adds every source and meter whose name starts with <c>DTS.</c>.
/// </summary>
public static class DtsTelemetry
{
    /// <summary>The activity source of the core. The mediator starts one activity per request on it.</summary>
    public const string SourceName = "DTS.DDD";

    /// <summary>The meter of the core. It holds the histogram <see cref="RequestDuration"/>.</summary>
    public const string MeterName = "DTS.DDD";

    /// <summary>The histogram of the time a request takes in the mediator, in seconds.</summary>
    public const string RequestDuration = "dts.request.duration";

    /// <summary>
    /// The <see cref="Attributes.ErrorCode"/> of a request that threw <see cref="Exceptions.ConcurrencyConflictException"/>.
    /// The GraphQL error of <c>DTS.DDD.HotChocolate</c> has the same code.
    /// </summary>
    public const string ConcurrencyConflictCode = "concurrency-conflict";

    /// <summary>
    /// The value of <see cref="Attributes.MessagingSystem"/> on the activity of the delivery of an outbox message. The
    /// outbox processor of <c>DTS.DDD.EntityFramework</c> starts that activity with the parent in the <c>TraceParent</c>
    /// column of the row.
    /// </summary>
    public const string OutboxMessagingSystem = "dts.outbox";

    /// <summary>The names of the attributes on the activities and the metrics of DTS.</summary>
    public static class Attributes
    {
        /// <summary>The type name of the request, such as <c>EditSeatProfileCommand</c>. On the metrics only, because the activity has the name already.</summary>
        public const string RequestName = "dts.request.name";

        /// <summary><c>command</c>, <c>query</c> or <c>request</c>.</summary>
        public const string RequestKind = "dts.request.kind";

        /// <summary>One of the values in <see cref="Outcomes"/>. On the metrics only.</summary>
        public const string RequestOutcome = "dts.request.outcome";

        /// <summary>The code of the error of a failed request, such as <c>Tenancy.Seat.NotFound</c>.</summary>
        public const string ErrorCode = "dts.error.code";

        /// <summary>The full type name of the exception of a fault. The name follows the semantic conventions of OpenTelemetry.</summary>
        public const string ErrorType = "error.type";

        /// <summary>The messaging system, <see cref="OutboxMessagingSystem"/> for the outbox. The name follows the semantic conventions of OpenTelemetry.</summary>
        public const string MessagingSystem = "messaging.system";

        /// <summary><c>process</c> on the delivery of an outbox message. The name follows the semantic conventions of OpenTelemetry.</summary>
        public const string MessagingOperationType = "messaging.operation.type";

        /// <summary>The event name of the outbox message, such as <c>InvitationIssuedV1</c>. The name follows the semantic conventions of OpenTelemetry.</summary>
        public const string MessagingDestinationName = "messaging.destination.name";

        /// <summary>The id of the outbox message, which equals the <c>EventId</c> of the event. The name follows the semantic conventions of OpenTelemetry.</summary>
        public const string MessagingMessageId = "messaging.message.id";

        /// <summary>The number of the attempt to deliver the outbox message, starting at 1.</summary>
        public const string OutboxAttempt = "dts.outbox.attempt";

        /// <summary>The id of the tenant of the request. Tenancy of DTS Pro writes it on the activity of the request, never on a metric.</summary>
        public const string TenantId = "dts.tenant.id";
    }

    /// <summary>The values of <see cref="Attributes.RequestOutcome"/>.</summary>
    public static class Outcomes
    {
        /// <summary>The handler returned a value.</summary>
        public const string Ok = "ok";

        /// <summary>
        /// The request returned a failed result, or a behavior or the handler threw an error of a caller: a refusal of
        /// the access check, an invalid value object, a broken invariant or a concurrency conflict.
        /// </summary>
        public const string Failed = "failed";

        /// <summary>The token of the request was cancelled.</summary>
        public const string Canceled = "canceled";

        /// <summary>The pipeline threw another exception. Only a fault sets the status of the activity to Error.</summary>
        public const string Fault = "fault";
    }
}
