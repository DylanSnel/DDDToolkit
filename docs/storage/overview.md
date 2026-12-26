---
title: Storage
sidebar_label: Overview
slug: /storage
---

# Storage

Storage is a supporting domain of DTS Pro for the files of an application: photos, signatures, logos, reports and
other documents. It keeps one row per file in the table `StoredFiles`, with the kind, the category, the size and the
object that the file belongs to. The bytes stay in object storage behind `IObjectStorage` of the core, such as
[Supabase Storage](../supabase-storage.md).

## What it covers

- **Uploads through signed URLs.** The client sends the bytes to object storage. The API never handles the bytes.
- **Checks on every upload.** The kind sets the content types, the largest size and, for an image, the largest width
  and height. The service reads the real size and the image header after the upload.
- **Slots.** A kind can hold one file per target, such as the photo of a seat. A new upload replaces the file in the
  slot.
- **Usage.** The usage of the caller's scope per category, per kind, per age and per context, with a cap.
- **Orphans and clean-up.** The sweep deletes the objects of removed files and of uploads that never completed. It
  marks a file as an orphan when the object that the file belongs to no longer exists.

Storage has no permissions of its own. The request of the application says who may upload or remove a file, with the
access attributes of DTS. Storage references no other supporting domain. `DTS.Storage.Tenancy` connects it to
[Tenancy](../tenancy/overview.md).

## The packages

| Package | What it holds |
|---|---|
| `DylansTechStack.Pro.Storage` | The template `[StoredFileAggregate<TStoredFileId>]`, `FileKind`, `StorageService`, `StorageSweep` and the `storage.*` errors. |
| `DylansTechStack.Pro.Storage.EntityFramework` | The table `StoredFiles` with its indexes, the repository and the registration of the service and the sweep. |
| `DylansTechStack.Pro.Storage.Tenancy` | The tenant in every new row and as the first segment of every object path. |
| `DylansTechStack.Pro.Storage.DataLoaders` | GreenDonut DataLoaders over `StorageService`: files by id, the file in a slot and signed read URLs. |

## How the pieces connect

The diagram shows the classes of Storage and the two interfaces that the application implements. Purple: the stored
file; green: the parts of the application; grey: object storage of the core.

```mermaid
classDiagram
    direction LR
    class StoredFile {
        <<aggregate>>
        Kind
        TargetType, TargetId
        Status
        ByteSize, Category
    }
    class FileKind {
        Name, TargetType, Bucket
        MaxBytes, ContentTypes
        IsSlot, Image
    }
    class StorageService
    class StorageSweep
    class IFileTargets
    class IFileContexts
    class IObjectStorage
    StorageService --> StoredFile : writes and reads
    StorageService --> FileKind : checks uploads against
    StorageService --> IObjectStorage : signs URLs
    StorageService --> IFileContexts : names the contexts
    StorageSweep --> StoredFile : deletes and marks orphans
    StorageSweep --> IFileTargets : asks which targets exist
    StorageSweep --> IObjectStorage : deletes objects
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    cssClass "StoredFile" strong
    cssClass "IFileTargets,IFileContexts" good
    cssClass "IObjectStorage" muted
```

- **The stored file** is the application's class, declared with the template. Ada's photo is one row with the kind
  `seat-photo`, the target type `seat` and the id of Ada's seat.
- **A file kind** is declared in code. `seat-photo` takes one PNG or JPEG of at most 5 MB per seat.
- **`StorageService`** starts and completes uploads, removes files, signs read URLs and counts the usage. A handler
  takes its interface `IStorageService`, which `AddStorageEntityFramework` registers to the same instance.
- **`StorageSweep`** deletes objects and marks orphans. It runs in the background or from a job of the application.
- **`IFileTargets`** tells the sweep which seats still exist. The application registers one per target type.
- **`IFileContexts`** gives a context, such as a project, its name and state for the storage screen.

## Declare the class and the kinds

The application declares its stored file class with the template, and its kinds in a static class. With Tenancy, the
class has a tenant marked `[OfTenant]`.

**Domain/StoredFile.cs**

```csharp
[EntityId<Guid>]
public readonly partial record struct StoredFileId;

[StoredFileAggregate<StoredFileId>]
public sealed partial class StoredFile
{
    [OfTenant] public TenantId TenantId { get; private set; }
}

public static class HarborFileKinds
{
    public static readonly FileKind SeatPhoto = FileKind.ImageSlot("seat-photo", "seat", "profile", 5 * 1024 * 1024, 2048, 2048);
    public static readonly FileKind TenantLogo = FileKind.ImageSlot("tenant-logo", "tenant", "branding", 2 * 1024 * 1024, 2048, 2048);
    public static readonly FileKind Report = FileKind.Files("report", "inspection", "documents", 50 * 1024 * 1024, "application/pdf");
}
```

A kind's name and target type have 1 to 64 lowercase letters, digits and dashes. `FileKind.ImageSlot` accepts
`image/png` and `image/jpeg`. `FileKind.FileSlot` and `FileKind.Files` accept the content types given, or every
content type when none are given.

`AsPrivate()` marks a kind that only its target reads, such as the signature of a seat:
`FileKind.ImageSlot("seat-signature", "seat", "profile", 2 * 1024 * 1024, 1800, 600).AsPrivate()`. `StartUploadAsync`
copies the setting to the column `Private`. The read rule of the application compares `TargetId` with the caller for
a private file:

```csharp
[RowAccess<HarborFile>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class MembersReadTheFilesOfTheirTenant
{
    public static bool Allows(HarborFile file, IRowUser user)
        => file.TenantId == user.CurrentTenant<TenantId>()
            && (!file.Private || file.TargetId == user.CurrentSeatId<SeatId>().Value);
}
```

## Register Storage

**Program.cs**

```csharp
services.AddSupabaseStorage(...);   // an IObjectStorage of the core
services.AddStorage(options =>
{
    options.AddKindsFrom(typeof(HarborFileKinds));
    options.RunSweep = true;
});
services.AddStorageEntityFramework<HarborContext>();
services.AddStorageTenancy<StoredFile, StoredFileId, TenantId, SeatId>();
services.AddScoped<IFileTargets, SeatTargets>();
```

The context maps the table with `modelBuilder.AddStoredFiles(Database, scope: file => file.TenantId)`. The generator
writes `AddStoredFiles` and `AddStorageEntityFramework` into the project that declares the class.
`AddStorageTenancy()` without type arguments is generated where that project also sees Tenancy's classes.

| Option | Default | What it does |
|---|---|---|
| `PathPrefix` | none | The first segment of every new object path, such as `tenancy`. Each module that shares the bucket writes under its prefix. |
| `ReadUrlLifetime` | 1 hour | How long a signed read URL works. |
| `PendingLifetime` | 3 hours | How long a pending file waits for its upload before the sweep deletes it. |
| `RunSweep` | off | Runs the sweep in the background every `SweepInterval` (15 minutes). |
| `RemoveOrphansAfter` | none | Removes an orphan after this time. Without it, orphans stay until somebody removes them. |
| `RefuseOverCap` | off | Refuses an upload over the cap of `IStorageQuota` with `Storage.Quota.Exceeded`. |
| `WarnFraction` | 0.8 | The part of the cap at which `StorageUsage.NearCap` is true. |
| `AgeBands` | 1 and 2 years | The ages that split the usage per age. |

## Two modules that store files

A host can run two modules that each have a stored file class. For example, Harbor Works has a module for its seats with
the class `StoredFile`, and a module for its inspections with the class `InspectionFile`. Each module calls
`AddStorage` with its class as the type argument:

**Inspections/InspectionsModule.cs**

```csharp
services.AddStorage<InspectionFile>(options =>
{
    options.AddKindsFrom(typeof(InspectionFileKinds));
    options.PathPrefix = "inspections";
});
```

The host references both modules, so the host sees two classes with the name `StorageService`. The build reports
[DDD00075](../diagnostics.md#ddd00075) for each name that both modules have. One module gives its classes other names:

**Inspections/Domain/Module.cs**

```csharp
[assembly: TemplateFacadeName("StorageService", "InspectionStorage")]
[assembly: TemplateFacadeName("IStorageService", "IInspectionStorage")]
[assembly: TemplateFacadeName("StorageSweep", "InspectionSweep")]
```

- `StorageService` and `StorageSweep` of a class use the kinds and the settings of that class.
- A class without its own call uses the settings of `AddStorage(options => ...)`. When two modules both call this overload,
  the last call sets the kinds and the settings for both modules.
- A second call for the same class throws an `InvalidOperationException`.
- The registrations of `IFileTargets` are shared by all classes. One `IFileTargets` for the target type `seat` serves every
  class with a kind for a seat.

## Upload a file

An upload has two requests. The first writes a pending row and returns a signed upload URL. The client sends the
bytes to that URL. The second request checks the object and stores the file.

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant S as Object storage
    C->>A: startSeatPhotoUpload(seat, name, type, size)
    A->>A: StartUploadAsync writes a Pending row
    A-->>C: file id, upload URL
    C->>S: PUT bytes
    C->>A: completeUpload(file id)
    A->>S: GetInfoAsync, ReadStartAsync
    A->>A: CompleteUploadAsync sets Stored
    A-->>C: stored file
```

**Seats/StartSeatPhotoUpload.cs**

```csharp
var upload = await storage.StartUploadAsync(
    HarborFileKinds.SeatPhoto.Name, new FileTarget("seat", seat.Value), name, contentType, byteSize, cancellationToken);
```

- The object path is `{tenant id}/{kind}/{file id}/{name}`, such as `0193…/seat-photo/0194…/ada.png`.
- With `PathPrefix = "tenancy"` the path is `tenancy/{tenant id}/{kind}/{file id}/{name}`. A row from before the prefix
  keeps its path. The service still finds the object under that path. An object store can give each module a credential that
  reaches only the paths under the prefix of the module.
- The service keeps `A-Z a-z 0-9 . _ -` in the file name and turns every other run of characters into `-`.
- The upload URL does not overwrite an object.

`CompleteUploadAsync(id)` reads the size of the object with `GetInfoAsync`. For an image kind it reads the first
128 KiB and checks the PNG or JPEG header with `PngHeader` and `JpegHeader`. A file in a slot replaces the stored file
of that slot in the same save. A unique index on the stored files of a slot refuses a second file that fills the slot
at the same moment with `Storage.Slot.Changed`. Only the user who started the upload, or system work, completes it.

`CompleteUploadAsync(id, kind, target)` completes a file of one kind and one target only. The command of the module
that owns the slot calls it, so a caller cannot complete a pending file of another slot with that command. A file of
another kind or target gets `Storage.File.NotFound` and stays pending.

```csharp
var stored = await storage.CompleteUploadAsync(file, "seat-photo", new FileTarget("seat", seat.Value), cancellationToken);
```

## Store a file that the server made

`StoreAsync` stores a file whose bytes the server has, such as the PDF of an inspection that a background job made. The
method writes the pending row, sends the bytes to object storage and sets the status `Stored`:

```csharp
var stored = await storage.StoreAsync(
    "inspection-report", new FileTarget("inspection", inspection.Value), "report.pdf", "application/pdf", pdf, cancellationToken);
```

- The checks are the checks of `StartUploadAsync` and `CompleteUploadAsync`: the kind, the target type, the content type, the
  size, the file name, the cap and the image.
- A file in a slot replaces the stored file of that slot.
- When object storage refuses the bytes, the row stays pending. The sweep deletes the row after `PendingLifetime`.

## Read files and usage

- `SlotsAsync(kind, targetIds)` returns the stored file in the slot per target, in one statement. A DataLoader of the
  application reads the photos of all seats of a request through it.
- `SignUrlsAsync(files)` signs read URLs for stored files in one call to object storage.
- `UsageAsync()` counts the stored files per category, per kind and per age band, with the orphans and the cap.
- `ListFilesAsync(filter)` returns one page of files, filtered by category, kind, target, context, orphan state, name
  or age, ordered by date, size or name.
- `ListContextsAsync()` returns the usage per context, largest first, with the names of `IFileContexts`.

### GraphQL type of an upload

`StartUploadAsync` returns a `FileUpload<TStoredFile>`. Its GraphQL type has the name of the file class with `Upload` after
it. For example, `FileUpload<ProjectFile>` is `ProjectFileUpload`. Two modules with their own file class get two type names, so
the types stay apart in a composed schema. `descriptor.Name("FileUpload")` in a type class sets another name.

### DataLoaders for files

`DylansTechStack.Pro.Storage.DataLoaders` holds three GreenDonut DataLoaders over `StorageService`. Each DataLoader and
its interface take the stored file class and its id as type arguments. `services.AddStorageDataLoaders()` registers them
per request scope for the stored file class of the module. Each batch reads in a service scope of its own.

| DataLoader | Key | Value |
|---|---|---|
| `IStoredFileByIdDataLoader<StoredFile, StoredFileId>` | `StoredFileId` | `Result<StoredFile>`, with `Storage.File.NotFound` for an id outside the caller's scope |
| `IStoredFileBySlotDataLoader<StoredFile, StoredFileId>` | `FileSlot(kind, targetId)` | The stored file in the slot, or `null` for an empty slot. One `SlotsAsync` call per kind. |
| `IStoredFileUrlDataLoader<StoredFile, StoredFileId>` | The stored file | `Result<Uri>`, with `Storage.File.NotFound` for a file that is not stored. One `SignUrlsAsync` call per batch. |

A list of 40 seats with their photos reads the 40 slots with one statement and signs the URLs with one call:

**Seats/GetSeatPhotoUrl.cs**

```csharp
using DTS.Storage.DataLoaders;
using GreenDonut;

namespace Harbor.Application.Seats;

// Inside the namespace, so Result<T> is the toolkit's and not GreenDonut.Result<T>.
using DTS.DDD.Results;

[SignedIn]
public sealed record GetSeatPhotoUrlQuery(SeatId Seat) : IResultQuery<Uri?>;

public sealed class GetSeatPhotoUrlHandler(
    IStoredFileBySlotDataLoader<StoredFile, StoredFileId> slots,
    IStoredFileUrlDataLoader<StoredFile, StoredFileId> urls) : IResultQueryHandler<GetSeatPhotoUrlQuery, Uri?>
{
    public async ValueTask<Result<Uri?>> Handle(GetSeatPhotoUrlQuery query, CancellationToken cancellationToken)
    {
        var photo = await slots.LoadAsync(new FileSlot("seat-photo", query.Seat.Value), cancellationToken);
        if (photo is null)
        {
            return (Uri?)null;
        }

        var url = await urls.LoadRequiredAsync(photo, cancellationToken);
        return url.Map<Uri?>(signed => signed);
    }
}
```

Several modules of one host can each store files. Each module takes the interfaces with its stored file class, for example
`IStoredFileBySlotDataLoader<InspectionFile, InspectionFileId>` in a module for inspections. The module needs no
`[assembly: TemplateFacadeName]` line for these DataLoaders. Only this package references GreenDonut, so an application
with plain HTTP routes uses Storage without it.

The category comes from the content type by a fixed map: `Image`, `Document`, `Spreadsheet`, `Presentation`, `Video`,
`Audio`, `Archive` or `Other`. `FileCategories.Of("application/pdf")` returns `Document`.

## Remove files and the sweep

`RemoveAsync(id)`, `ClearSlotAsync(kind, target)` and `RemoveTargetAsync(target)` set the status `Removed`. The sweep
deletes the object and then the row. A delete that fails stays on the row with its error, and a later run tries again
after 1, 2, 4 and up to 64 minutes.

The sweep calls `IFileTargets.ExistingAsync` of each target type with batches of `SweepBatchSize` (100) target ids. The call
returns the ids of the targets that still exist. A target type without an `IFileTargets` stops the sweep with an error.

With `AddStorageTenancy`, the sweep runs once in each active or suspended tenant, as system work in that tenant:

- The sweep reads and deletes only files of that tenant. The sweep calls `IFileTargets.ExistingAsync` with target ids of that
  tenant.
- The policies that Tenancy writes let system work read and write the rows of its tenant. So the module needs no `[RowAccess]`
  rule for the sweep, and none for the classes that an `IFileTargets` reads, when those classes belong to a tenant.
- The sweep skips an archived tenant. The sweep handles the files of that tenant again after the tenant becomes active.

Without Tenancy, the sweep runs once, as system work without row access rules. An application with another scope registers its own
`IStorageSweepScope<TStoredFile>`.

## The errors

| Code | When |
|---|---|
| `Storage.File.Kind-Unknown` | The kind is not in the catalogue. |
| `Storage.File.TargetType-Mismatch` | The target type is not the kind's. |
| `Storage.File.ContentType-NotAllowed` | The kind does not accept the content type. |
| `Storage.File.TooLarge` | The file is larger than the kind allows. |
| `Storage.File.Name-Invalid` | Nothing is left of the file name after cleaning. |
| `Storage.Image.NotReadable` | The object is no PNG or JPEG. |
| `Storage.Image.TooLarge` | The image is wider or higher than the kind allows. |
| `Storage.File.NotUploaded` | Object storage has no object for the file. |
| `Storage.File.NotPending` | The upload of the file is complete already. |
| `Storage.Slot.Changed` | Another file filled the slot at the same moment. |
| `Storage.File.NotFound` | No file with the id exists for the caller. |
| `Storage.Quota.Exceeded` | The upload would go over the cap. |

## Storage with Tenancy

`AddStorageTenancy` sets the tenant of the caller on the `[OfTenant]` property of every new file and puts the tenant
id first in the object path. The tenant filter and RLS of Tenancy keep the rows to the tenant, as for every
`[OfTenant]` class. The service also refuses a file whose path starts with another tenant, with
`Storage.File.NotFound`. A new file needs a tenant, so system work outside every tenant cannot start an upload.
