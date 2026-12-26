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

A job starts as soon as a worker is free. `EnqueueAsync` with `startAt` makes a job that starts at a later moment. Jobs has no
schedule for work that repeats, such as a job for every night.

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

- **The job** is the application's class, declared with the template. A summary of the inspections of the project Pier 7 is one
  row with the kind `count-inspections`.
- **`JobQueue`** adds a job to the unit of work of the caller. The command that asks for a summary calls the queue.
- **`JobRunner`** claims a due job and calls its handler. The background worker calls `RunNextAsync` in a loop.
- **`IJobHandler<TInput>`** does the work of one kind. `CountInspectionsHandler` counts the inspections of a project.
- **`IJobScope<TJob>`** sets the tenant on a new job (`Fill`), and begins system work for the read of the due jobs (`BeginSweep`) and
  for the run of one job (`BeginFor`). The sample implements the interface in `InspectionJobs`.

## The sample

The Tenancy sample of DTS Pro has a job in the module Inspections. A member who sees a project asks for a summary of its
inspections with `POST /projects/{id}/inspections/summary` or the mutation `inspectionsSummarize`. The worker counts the
inspections. The field `inspectionSummary` of a project returns the status, the progress and the count.

- [Declare, add and run jobs](./using-jobs.md) has the code of this job.
- [Jobs with Tenancy](./tenancy.md) has its tenant and its row access rules.
