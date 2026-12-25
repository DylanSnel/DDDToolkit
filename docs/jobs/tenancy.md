---
title: Jobs with Tenancy
sidebar_label: Jobs with Tenancy
slug: /jobs/tenancy
---

# Jobs with Tenancy

The worker reads the due jobs of every tenant, and runs each job in the tenant of the job. The application implements
`IJobScope<Job>` for the read of the due jobs and for the run of a job in its tenant. The code comes from the module
Inspections of the Tenancy sample.

**Inspections.Infrastructure/Jobs/InspectionJobs.cs**

```csharp
internal sealed class InspectionJobs(TenancyAccessManager access) : IJobScope<Job>
{
    public void Fill(Job job) => job.SetTenant(access.CurrentTenant.Id);

    public IDisposable BeginSweep() => access.BeginSystemBypassingRowAccess();

    public IDisposable BeginFor(Job job) => access.BeginSystemIn(job.TenantId, scope: "inspections-jobs");
}
```

## Row access rules for a Supabase database

On a Supabase database, a query fails when its role has no privilege on the table. The export writes the privileges and the
policies from the `[RowAccess]` rules and from Tenancy. Three roles use the table `Jobs`:

| Role | Operations | Who uses the role | Source of the policy |
|---|---|---|---|
| `RowAccessRoles.User` | `Read`, `Create` and `Change` | A caller adds a job and reads its progress. `Change` is for a second request that updates the waiting job. | A rule of the application |
| `RowAccessRoles.System` | `Read` and `Remove` | `BeginSweep` begins this role. The worker reads the due jobs of every tenant and deletes old jobs. | A rule of the application |
| `RowAccessRoles.SystemIn` | All | `BeginFor` begins this role. The worker claims a job and saves its progress and its outcome. | Tenancy, for a class with `[OfTenant]` |

**Inspections.Infrastructure/Access/JobWorkerFindsDueJobsAndDeletesOldJobs.cs**

```csharp
[RowAccess<Job>(RowOperations.Read | RowOperations.Remove, To = [RowAccessRoles.System])]
public static partial class JobWorkerFindsDueJobsAndDeletesOldJobs
{
    public static bool Allows(Job job, IRowUser user) => true;
}
```

- Without the rule for `RowAccessRoles.System`, the query for the due jobs fails on a missing privilege, and no job runs.
- The policy "System work in its tenant" of Tenancy gives the run of a job the rows of its tenant, in every table with
  `[OfTenant]`. A handler that reads a table without `[OfTenant]` needs a rule for `RowAccessRoles.SystemIn` on that table.

See [row level security](../row-level-security.md#the-scoped-system-role) for the roles.
