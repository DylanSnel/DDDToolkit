---
title: Declare, add and run jobs
sidebar_label: Using jobs
slug: /jobs/using-jobs
---

# Declare, add and run jobs

The steps are: declare a job class and a kind, register Jobs, add a job and run it. The code comes from the module Inspections of
the Tenancy sample. The [overview](./overview.md) shows how the classes connect.

## Declare the class and a kind

The input of a job is a record. The table stores the input as JSON, so put ids in the record and no token or password.

**Inspections.Domain/Aggregates/Jobs/Job.cs**

```csharp
[JobAggregate<JobId>]
public sealed partial class Job
{
    [OfTenant]
    public TenantId TenantId { get; private set; }

    public ProjectId ProjectId { get; private set; }

    public void SetTenant(TenantId tenant) => TenantId = tenant;

    public void SetProject(ProjectId project) => ProjectId = project;
}
```

`TenantId` and `ProjectId` are properties of the sample. The template adds the kind, the input, the status, the progress and the
result.

**Inspections.Application/Summaries/CountInspections.cs**

```csharp
public sealed record CountInspections(Guid Project)
{
    public const string Kind = "count-inspections";
}
```

The context maps the table. `scope` names the tenant, so two tenants can each have a waiting job with the same key.

**Inspections.Infrastructure/Persistence/InspectionsContext.cs**

```csharp
modelBuilder.AddJobs(Database, scope: job => job.TenantId);
```

## Register Jobs

The host that adds jobs and the host that runs them register the same kinds. Only the host that runs jobs sets `RunWorker` and
registers the handlers. The worker skips a kind without a handler.

**Inspections.Infrastructure/InspectionsInfrastructure.cs**

```csharp
services.AddJobs<Job>(options =>
{
    options.AddKind<CountInspections>(CountInspections.Kind);
    options.RunWorker = true;
});
services.AddJobsEntityFramework<InspectionsContext>();
services.AddJobHandler<CountInspections, CountInspectionsHandler>();
services.AddScoped<IJobScope<Job>, InspectionJobs>();
```

The sample has one host, so the host adds the jobs and runs them. `AddKind` takes a second argument for the options of a kind,
for example `kind => kind.ClaimFor = TimeSpan.FromMinutes(10)`.

| Option | Default | What it does |
|---|---|---|
| `RunWorker` | off | Runs jobs in this host. |
| `Concurrency` | 2 | How many jobs the worker runs at the same time. |
| `PollInterval` | 2 seconds | How long the worker waits after it found no due job. |
| `KeepFinishedFor` | 30 days | How long a finished job stays in the table. |
| `MaxAttempts` of a kind | 5 | How many attempts a job gets. |
| `ClaimFor` of a kind | 5 minutes | How long a claim lasts. Each progress report starts the time again. |

Each module with jobs has its job class, its table and its call to `AddJobs`. A host with two of these modules has two classes
with the name `JobQueue`. One module renames its classes with `[assembly: TemplateFacadeName("JobQueue", "InspectionJobQueue")]`.

## Add a job

The command adds the job and saves once. The key is the project, so a second request changes the job that waits.

**Inspections.Application/Summaries/Commands/SummarizeInspections.cs**

```csharp
await jobs.EnqueueAsync(
    new CountInspections(command.Project.Value),
    key: command.Project.ToString(),
    configure: job => job.SetProject(command.Project),
    startAt: command.StartAt,
    cancellationToken: cancellationToken);
await inspections.SaveAsync(cancellationToken);
```

- `configure` sets the properties that the application added to the job.
- The key names the work. When a job of the kind waits with this key, `EnqueueAsync` gives that job the new input and returns
  the job.
- A job that runs does not count for the key, because it can have read the inspections before this change. The queue then adds a
  new job.
- The save fails with a concurrency conflict when a worker claimed the waiting job in the meantime. The save fails with
  `Jobs.Job.AlreadyWaiting` when another request added a job with the key in the meantime. The caller runs the request again.

## Start a job later

`startAt` is the first moment that a worker may claim the job. The route `POST /projects/{id}/inspections/summary` of the sample
takes the moment from the caller, for example `?startAt=2026-12-26T18:00:00Z`. Without `startAt` the job is due at once.

An application can also compute the moment. For example, Rhea changes four inspections of Pier 7 in ten minutes, and the
summary needs one run after the last change. Each change then adds the job with `startAt: clock.GetUtcNow().AddMinutes(5)` and the
project as the key:

- A second request with the same key moves the start of the job that waits, so each change of Rhea starts the five minutes again.
- A second request without `startAt` makes the job that waits due now.
- The worker claims the job in its first poll after `startAt`. The start is later when every worker is busy.

## Run a job

**Inspections.Application/Summaries/CountInspectionsHandler.cs**

```csharp
public sealed class CountInspectionsHandler(IInspectionSummaryReads summaries) : IJobHandler<CountInspections>
{
    public async Task<Result> RunAsync(CountInspections input, JobRun run, CancellationToken cancellationToken)
    {
        await run.ReportAsync(50, "count");
        run.Result = JsonSerializer.Serialize(await summaries.CountAsync(new ProjectId(input.Project), cancellationToken));
        return Result.Success();
    }
}
```

- `ReportAsync` saves the progress and the name of the step, and starts the claim again.
- `run.Result` is a text. The table stores it when the job succeeds.
- Each attempt gets a service scope, so the handler gets a new context.
- An `UnexpectedError` and an exception get another attempt. Every other error fails the job at once, because a second attempt
  gives the same error.
- The token is cancelled when the claim runs out and when the host stops. The attempt of a host that stops does not count.
- `ErrorCode` is the code of the error. An exception gives `Jobs.Job.Crashed`, and a claim that ran out gives
  `Jobs.Job.TimedOut`. The worker writes the exception to the log.
- `ClaimedBy` is the machine name and the process id of the worker of the last attempt, such as `worker-7f9c:1`. A finished job
  keeps the value, so you can find the logs of that worker. GraphQL does not show the column.
- A job can run more than once, for example when the host stops after the handler stored the file. Use `run.JobId` in the path
  of a file, so a second run writes the same file.

The diagram shows the states of a job. Purple: a claimed job; green: finished work; red: no further attempt; grey: replaced by a
newer job.

```mermaid
flowchart LR
    waiting["Waiting"] -->|claim| running["Running"]
    running -->|success| succeeded["Succeeded"]
    running -->|next attempt| waiting
    running -->|last attempt| failed["Failed"]
    running -->|newer job waits| superseded["Superseded"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    classDef bad fill:#c93c3c24,stroke:#c93c3c
    class running strong
    class succeeded good
    class superseded muted
    class failed bad
```

## Test a handler

`new JobRun(jobId, attempt: 1)` makes a run without a table. A test of the queue calls `JobRunner.RunNextAsync`, which runs the
job that is due the longest and returns whether a job was claimed.
