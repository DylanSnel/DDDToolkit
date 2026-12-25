---
title: Jobs
sidebar_label: Overview
slug: /jobs
---

# Jobs

Jobs is a supporting domain of DTS Pro for work that takes too long for a request, such as the PDF of an inspection. A handler
adds a job in the transaction of its change. A worker runs the job later, on the same host or on another host. The table
`Jobs` has a column for the status, the progress and the result. A query reads these columns for a screen.

## Scope of Jobs

- **One transaction.** The job and the change are saved together. A change that is rolled back leaves no job.
- **Claims.** A worker claims a job for a fixed time, 5 minutes by default. When the worker stops, another worker claims the
  job after that time.
- **Progress.** The handler reports a percentage and the name of a step.
- **Attempts.** A job gets 5 attempts by default. The wait before the next attempt is 2 minutes, then 4, 8 and 16 minutes.
- **One waiting job per key.** A second request for the same work changes the job that waits.
- **Clean-up.** The worker deletes a finished job after 30 days by default.

A job starts as soon as a worker is free. Jobs has no schedule for work at a fixed time.

## The packages

| Package | Contents |
|---|---|
| `DylansTechStack.Pro.Jobs` | The template `[JobAggregate<TJobId>]`, `JobQueue`, `JobRunner`, `IJobHandler<TInput>` and `IJobScope<TJob>`. |
| `DylansTechStack.Pro.Jobs.EntityFramework` | The table `Jobs` on PostgreSQL, SQL Server and SQLite, and the registration of the queue, the runner and the worker. |

## How the pieces connect

The diagram shows the classes of Jobs. Purple: the job; green: the parts of the application.

```mermaid
classDiagram
    direction LR
    class Job {
        <<aggregate>>
        Kind, Key
        Status, Progress, Step
        Result, ErrorCode
    }
    class JobQueue
    class JobRunner
    class IJobHandler
    class IJobScope
    JobQueue --> Job : adds
    JobQueue --> IJobScope : fills the tenant with
    JobRunner --> Job : claims and finishes
    JobRunner --> IJobHandler : runs
    JobRunner --> IJobScope : begins the tenant with
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    cssClass "Job" strong
    cssClass "IJobHandler,IJobScope" good
```

- **The job** is the application's class, declared with the template. The report of Leo's inspection is one row with the kind
  `make-report`.
- **`JobQueue`** adds a job to the unit of work of the caller.
- **`JobRunner`** claims a due job and calls its handler. The background worker calls `RunNextAsync` in a loop.
- **`IJobHandler<TInput>`** does the work of one kind.
- **`IJobScope<TJob>`** connects Jobs to the access model of the application, for example to Tenancy.

## Declare the class and a kind

The input of a job is a record. The table stores the input as JSON, so put ids in the record and no token or password.

**Domain/Job.cs**

```csharp
[EntityId<Guid>]
public readonly partial record struct JobId;

[JobAggregate<JobId>]
public sealed partial class Job
{
    [OfTenant] public TenantId TenantId { get; internal set; }
}

public sealed record MakeReport(Guid Inspection);
```

The context maps the table. `scope` names the tenant, so two tenants can each have a waiting job with the same key.

```csharp
modelBuilder.AddJobs(Database, scope: job => job.TenantId);
```

## Register Jobs

The host that adds jobs and the host that runs them register the same kinds. Only the host that runs jobs sets `RunWorker` and
registers the handlers. The worker skips a kind without a handler.

**Program.cs of the worker**

```csharp
services.AddJobs<Job>(options =>
{
    options.AddKind<MakeReport>("make-report", kind => kind.ClaimFor = TimeSpan.FromMinutes(10));
    options.RunWorker = true;
});
services.AddJobsEntityFramework<InspectionsContext>();
services.AddJobHandler<MakeReport, MakeReportHandler>();
services.AddScoped<IJobScope<Job>, TenantJobs>();
```

| Option | Default | What it does |
|---|---|---|
| `RunWorker` | off | Runs jobs in this host. |
| `Concurrency` | 2 | How many jobs the worker runs at the same time. |
| `PollInterval` | 2 seconds | How long the worker waits after it found no due job. |
| `KeepFinishedFor` | 30 days | How long a finished job stays in the table. |
| `MaxAttempts` of a kind | 5 | How many attempts a job gets. |
| `ClaimFor` of a kind | 5 minutes | How long a claim lasts. Each progress report starts the time again. |

Each module with jobs has its job class, its table and its call to `AddJobs`. A host with two of these modules has two classes
with the name `JobQueue`. One module renames its classes with `[assembly: TemplateFacadeName("JobQueue", "InspectionJobs")]`.

## Add a job

Leo completes an inspection. The handler adds the job and saves once.

**Inspections/CompleteInspection/CompleteInspection.cs**

```csharp
inspection.Complete();
await jobs.EnqueueAsync(new MakeReport(inspection.Id.Value), key: inspection.Id.ToString(), cancellationToken: cancellationToken);
await context.SaveChangesAsync(cancellationToken);
```

- The key names the work. When a job of the kind waits with this key, `EnqueueAsync` gives that job the new input and returns
  the job.
- A job that runs does not count for the key, because it can have read the inspection before this change. The queue then adds a
  new job.
- The save fails with a concurrency conflict when a worker claimed the waiting job in the meantime. The save fails with
  `Jobs.Job.AlreadyWaiting` when another request added a job with the key in the meantime. The caller runs the request again.

## Run a job

**Inspections/MakeReportHandler.cs**

```csharp
public sealed class MakeReportHandler(ReportFiles files, IDocumentConverter converter) : IJobHandler<MakeReport>
{
    public async Task<Result> RunAsync(MakeReport input, JobRun run, CancellationToken cancellationToken)
    {
        await run.ReportAsync(10, "fill-template");
        var docx = await files.FillAsync(input.Inspection, cancellationToken);

        await run.ReportAsync(60, "make-pdf");
        var pdf = await converter.ConvertToPdfAsync(new DocumentToConvert("report.docx", docx), cancellationToken);
        if (pdf.IsFailure)
        {
            return pdf.Error;
        }

        run.Result = await files.StoreAsync(run.JobId, pdf.Value.Content, cancellationToken);
        return Result.Success();
    }
}
```

- Each attempt gets a service scope, so the handler gets a new context.
- An `UnexpectedError` and an exception get another attempt. Every other error fails the job at once, because a second attempt
  gives the same error.
- The token is cancelled when the claim runs out and when the host stops. The attempt of a host that stops does not count.
- `ErrorCode` is the code of the error. An exception gives `Jobs.Job.Crashed`, and a claim that ran out gives
  `Jobs.Job.TimedOut`. The worker writes the exception to the log.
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

## Jobs with Tenancy

The worker reads the due jobs of every tenant, and runs each job in the tenant of the job. The application implements
`IJobScope<Job>` for the read of the due jobs and for the run of a job in its tenant.

**Inspections/TenantJobs.cs**

```csharp
public sealed class TenantJobs(TenancyAccessManager access) : IJobScope<Job>
{
    public const string Scope = "inspections-jobs";

    public void Fill(Job job) => job.TenantId = access.CurrentTenant.Id;

    public IDisposable BeginSweep() => access.BeginSystemBypassingRowAccess();

    public IDisposable BeginFor(Job job) => access.BeginSystemIn(job.TenantId, scope: Scope);
}
```

### Row access rules for a Supabase database

On a Supabase database, a query fails when its role has no privilege on the table. The export writes the privileges and the
policies from the `[RowAccess]` rules. The job class needs three rules, because three roles use the table `Jobs`:

| Role | Operations | Who uses the role |
|---|---|---|
| `RowAccessRoles.User` | `Read`, `Create` and `Change` | A caller adds a job and reads its progress. `Change` is for a second request that updates the waiting job. |
| `RowAccessRoles.System` | `Read` and `Remove` | `BeginSweep` begins this role. The worker reads the due jobs of every tenant and deletes old jobs. |
| `RowAccessRoles.SystemIn` | `Read` and `Change` | `BeginFor` begins this role. The worker claims a job and saves its progress and its outcome. |

**Inspections/JobWorkerFindsDueJobsAndDeletesOldJobs.cs**

```csharp
[RowAccess<Job>(RowOperations.Read | RowOperations.Remove, To = [RowAccessRoles.System])]
public static partial class JobWorkerFindsDueJobsAndDeletesOldJobs
{
    public static bool Allows(Job job, IRowUser user) => true;
}
```

**Inspections/JobWorkerRunsTheJobsOfATenant.cs**

```csharp
[RowAccess<Job>(RowOperations.Read | RowOperations.Change, To = [RowAccessRoles.SystemIn])]
public static partial class JobWorkerRunsTheJobsOfATenant
{
    public static bool Allows(Job job, IRowUser user) => user.FindClaim("scope") == TenantJobs.Scope;
}
```

- `FindClaim("scope")` reads the scope that `BeginSystemIn` got. System work with another scope gets no rows from this rule.
- Each table that a handler reads or changes also needs a rule for `RowAccessRoles.SystemIn` with the scope. For example, the
  handler of a summary counts inspections, so the class `Inspection` has a rule with `RowOperations.Read`.
- Without the rule for `RowAccessRoles.System`, the query for the due jobs fails on a missing privilege, and no job runs.

See [row level security](../row-level-security.md#the-scoped-system-role) for the roles.

## The sample

The Tenancy sample of DTS Pro has a job in the module Inspections. A member who sees a project asks for a summary of its
inspections with `POST /projects/{id}/inspections/summary` or the mutation `inspectionsSummarize`. The worker counts the
inspections. The field `inspectionSummary` of a project returns the status, the progress and the counts.

## Test a handler

`new JobRun(jobId, attempt: 1)` makes a run without a table. A test of the queue calls `JobRunner.RunNextAsync`, which runs the
job that is due the longest and returns whether a job was claimed.
