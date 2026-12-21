# Traces and metrics

The mediator of DTS writes one activity for each command, query and request, and records the time each one takes. An
activity is the .NET type for a span of a trace. The core writes with `ActivitySource` and `Meter` of
`System.Diagnostics` and has no dependency on the OpenTelemetry SDK. Nothing is recorded until a listener, such as
OpenTelemetry, subscribes.

The diagram shows one trace of Harbor Works: Rhea edits the profile of Leo's seat. Purple: the activity of the
mediator. Grey: activities of ASP.NET Core and the database, which DTS does not write.

```mermaid
flowchart LR
    http["<b>POST /graphql</b><br/><small>ASP.NET Core</small>"]:::muted
    request["<b>EditSeatProfileCommand</b><br/><small>DTS.DDD</small>"]:::strong
    sql["<b>UPDATE Seats</b><br/><small>Npgsql</small>"]:::muted
    http --> request --> sql
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

## Names to listen to

`DtsTelemetry` in `DTS.DDD.Telemetry` holds the names.

| Constant | Value | What it names |
|---|---|---|
| `DtsTelemetry.SourceName` | `DTS.DDD` | The activity source of the mediator |
| `DtsTelemetry.MeterName` | `DTS.DDD` | The meter with the histogram below |
| `DtsTelemetry.RequestDuration` | `dts.request.duration` | A histogram of the time of each request, in seconds |

A host with OpenTelemetry adds the source and the meter:

**Program.cs**

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(DtsTelemetry.SourceName))
    .WithMetrics(metrics => metrics.AddMeter(DtsTelemetry.MeterName));
```

The package `DylansTechStack.Pro.OpenTelemetry` of DTS Pro adds every source and meter whose name starts with `DTS.`,
so a host with that package writes neither line.

## The activity of a request

- The activity has the type name of the request, such as `EditSeatProfileCommand`. It starts before the first pipeline
  behavior, so the access check and the handler run inside it.
- The activity is a child of the current activity. In a host that is the activity of the HTTP request.
- `dts.request.kind` is `command`, `query` or `request`.
- A request that returns a failed `Result` gets `dts.error.code` with the code of the error, such as
  `Tenancy.Seat.NotFound`. The status of the activity stays unset, because a failed result is an answer to the caller.
- An exception that is an answer to the caller gets `dts.error.code` and leaves the status unset too:

  | Exception | `dts.error.code` |
  |---|---|
  | `ErrorException`, such as a refusal of the access check | the code of its error |
  | `InvalidValueObjectException` | `Errors.ValueInvalidCode` |
  | `InvariantViolationException` | the code of the first broken invariant |
  | `ConcurrencyConflictException` | `concurrency-conflict` (`DtsTelemetry.ConcurrencyConflictCode`) |

- Any other exception sets the status to Error and writes the full type name of the exception to `error.type`.
- A cancelled request gets neither tag.
- A stream request gets no activity.

## The duration of a request

`dts.request.duration` records the seconds from the first pipeline behavior to the answer of the handler. The buckets
are the buckets of `http.server.request.duration` in ASP.NET Core. Each measurement has these attributes:

| Attribute | Example |
|---|---|
| `dts.request.name` | `EditSeatProfileCommand` |
| `dts.request.kind` | `command` |
| `dts.request.outcome` | `ok`, `failed`, `canceled` or `fault` |
| `dts.error.code` | `Tenancy.Seat.NotFound`, only with outcome `failed` |

The histogram has no tenant, seat or user. Each value of such an attribute would add a time series.

## The delivery of an outbox message

The save writes the W3C `traceparent` of the current activity to the column `TraceParent` of each outbox row, such as
`00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01`. In a host the current activity is the activity of the
request, so the row holds the trace id of the request that raised the event.

The diagram shows one trace of Harbor Works: Rhea sets the photo of Leo's seat. The command asks object storage for an
upload URL and saves the seat, and the outbox delivers the domain event of the seat later. Purple: the activities that
this section adds. Green: the activity of the mediator. Grey: activities of ASP.NET Core and Npgsql.

```mermaid
flowchart LR
    http["<b>POST /graphql</b><br/><small>ASP.NET Core</small>"]:::muted
    request["<b>The command</b><br/><small>DTS.DDD</small>"]:::good
    storage["<b>storage upload-url</b><br/><small>DTS.DDD.Storage</small>"]:::strong
    save["<b>INSERT outbox row</b><br/><small>Npgsql, with TraceParent</small>"]:::muted
    process["<b>event name + process</b><br/><small>DTS.DDD, Consumer</small>"]:::strong
    http --> request --> storage
    request --> save
    request -.-> process
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
```

The dashed line is the delivery. `OutboxProcessor` runs the delivery later in its background service, with the
activity of the request as the parent.

`OutboxProcessor` starts one activity on the source `DTS.DDD` for each row that it delivers:

- The activity is named after the event name of the row, such as `shelf.created process`. Its kind is `Consumer`.
- The parent of the activity is the `traceparent` of the row. The handlers and sinks of the event run inside the
  activity, so they show in the trace of the request.
- A row without a `traceparent` gets the activity that runs the processor as its parent. The background service runs
  without one, so the delivery starts a new trace.
- A failed delivery sets the status to Error and writes the full type name of the exception to `error.type`.

| Attribute | Example |
|---|---|
| `messaging.system` | `dts.outbox` |
| `messaging.operation.type` | `process` |
| `messaging.destination.name` | `shelf.created` |
| `messaging.message.id` | the `EventId` of the event |
| `dts.outbox.attempt` | `1` for the first attempt |

An outbox table of an earlier version has no column `TraceParent`. A scaffolded migration adds the column after the
update. A hand-written migration adds it with one line:

```csharp
migrationBuilder.AddColumn<string>("TraceParent", "OutboxMessages", schema: "ddd", maxLength: 128, nullable: true);
```

Rows written before the column existed have no `traceparent`.

## Cost without a listener

The mediator reads `ActivitySource.HasListeners()` and `Histogram.Enabled` for each request. When both are false, the
mediator calls the pipeline as before and allocates nothing for telemetry. The outbox processor reads
`ActivitySource.HasListeners()` for each row in the same way. The save writes the `traceparent` whenever an activity
is current.

## OpenTelemetry with DTS Pro

The package `DylansTechStack.Pro.OpenTelemetry` (namespace `DTS.OpenTelemetry`) sets up OpenTelemetry for an ASP.NET
Core host with one call. Without DTS Pro, a host writes the lines of the section "Names to listen to" itself.

**Program.cs**

```csharp
builder.AddDtsOpenTelemetry(telemetry =>
{
    telemetry.ExcludePaths = ["/health", "/alive"];
});
```

`AddDtsOpenTelemetry` adds these parts:

| Part | What it adds | Default |
|---|---|---|
| Logs | The OpenTelemetry logger with scopes and the formatted message | On |
| Traces | Every source whose name starts with `DTS.`, the source named after `IHostEnvironment.ApplicationName`, `Sources`, Npgsql, ASP.NET Core and HttpClient | On |
| Metrics | Every meter whose name starts with `DTS.`, `Meters`, Npgsql, ASP.NET Core, HttpClient and the runtime | On |
| Request path | The route template in `url.path`, see below | On. `RecordRawPath = true` turns it off. |
| Resource | `service.name` and `service.version` unless `OTEL_SERVICE_NAME` is set, and `deployment.environment.name` from `IHostEnvironment.EnvironmentName` | On |
| Export | The OTLP exporter when `OTEL_EXPORTER_OTLP_ENDPOINT` is set | Off without the variable |

The call returns the `IOpenTelemetryBuilder`, so the host can add another exporter or instrumentation after it.

### Route template in url.path

The ASP.NET Core instrumentation writes the path as the client sent it to `url.path`. A token in the path would reach
the trace. `AddDtsOpenTelemetry` replaces the path with the template of the endpoint that ASP.NET Core matched:

| Request | `url.path` |
|---|---|
| `GET /unsubscribe/fake-token-123` | `/unsubscribe/{token}` |
| `GET /nowhere/fake-token-123`, no endpoint | no `url.path` |

The instrumentation already replaces the values in the query string with `Redacted`.

### The tenant on a trace

`UseTenantSelection` of DTS Pro Tenancy writes `dts.tenant.id` on the activity of the HTTP request when the request has a
tenant. A metric gets no tenant.

### Npgsql

`AddDtsOpenTelemetry` adds the activity source and the meter named `Npgsql` (`DtsOpenTelemetryExtensions.NpgsqlName`).
Npgsql writes one activity per command with the SQL text. The SQL text of DTS passes every value as a parameter, and
Npgsql writes no value of a parameter. The commands of row level security (RLS), such as
`SELECT set_config('request.jwt.claims', $2, true)`, therefore hold no claim.

### HotChocolate

The package `DylansTechStack.Pro.OpenTelemetry.HotChocolate` adds the spans of `HotChocolate.Diagnostics` to the GraphQL
server. A host without GraphQL does not need the package.

**Program.cs**

```csharp
builder.AddDtsOpenTelemetry();
builder.Services.AddGraphQLServer()
    .AddDtsInstrumentation();
```

`AddDtsInstrumentation` registers the activity source of HotChocolate with OpenTelemetry. `AddDtsInstrumentation` sets
these values:

| Setting | Value | Reason |
|---|---|---|
| `RequestDetails` | id, hash and operation name | A variable can hold a token, such as the token of an invitation. |
| `IncludeDocument` | off | A document can hold a token as a literal: `invitation(token: "...")`. |
| `IncludeDataLoaderKeys` | off | A key is the id of a row. |

The optional argument changes the settings after DTS Pro set them. A host that turns the variables or the document on
puts tokens in its traces.

### Communication and object storage

Communication of DTS Pro starts activities on the source `DTS.Communication` (`CommunicationTelemetry.SourceName`):

| Activity | Attributes |
|---|---|
| `notification publish` | `dts.notification.type`, `dts.notification.recipient_count`, and `dts.error.code` for a refused publish |
| `delivery send`, `digest send` | `dts.delivery.channel`, such as `mail`, and `dts.delivery.result`: `sent`, `skipped`, `failed` or `not-claimed` |
| `mail send` | `dts.outbound.action`: `send`, `redirect`, `capture` or `drop` |

An activity of Communication holds no address, subject or text.

`TracedObjectStorage` of `DTS.DDD.Storage` starts one activity per call of an `IObjectStorage` on the source
`DTS.DDD.Storage` (`StorageTelemetry.SourceName`). The activity is named `storage {operation}`, such as
`storage sign-urls`, and has `dts.storage.operation`, `dts.storage.bucket` and, for `sign-urls`,
`dts.storage.object_count`. The activity holds no path of an object. `AddSupabaseStorage` registers the storage behind a
`TracedObjectStorage`. Wrap another provider with `new TracedObjectStorage(storage)`.

The source names start with `DTS.`, so `AddDtsOpenTelemetry` exports these activities without more configuration.

### Where the data goes

`AddDtsOpenTelemetry` exports only over OTLP. The Aspire dashboard reads OTLP. In Azure Container Apps the managed
OpenTelemetry agent reads OTLP and sends it on to Application Insights. A host on a server of its own sets
`OTEL_EXPORTER_OTLP_ENDPOINT` to its collector.
