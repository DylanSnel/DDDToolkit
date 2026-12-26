# Supabase Storage

`DTS.DDD.Storage.Supabase` calls Supabase Storage from server code with the project's secret key. The client signs
upload URLs, signs read URLs for many objects in one call, reads the size and the content type of an object, reads
the first bytes of an object, copies objects and deletes objects.
`PngHeader` reads the width and height of a PNG from its first 24 bytes. `JpegHeader` reads them from the start of a
JPEG.

`SupabaseStorage` implements `IObjectStorage` of the package `DTS.DDD.Storage`. That package holds the interface,
`StorageObject`, `StorageObjectInfo`, `SignedUpload`, `PngHeader`, `JpegHeader` and `ObjectStorageException`, and has
no dependencies. Application code
takes `IObjectStorage`, so only the host's registration names Supabase. Another backend, such as S3, implements the same
interface.

The application checks access in its own code before it calls the client. The bucket has no policy on
`storage.objects` for the role `authenticated`, so a browser reaches an object only through a URL that the server
signed.

## Install

```bash
dotnet add package DylansTechStack.DDD.Storage.Supabase --prerelease
```

The package brings `DylansTechStack.DDD.Storage` along. A project that only calls the storage, such as an
application layer, references `DylansTechStack.DDD.Storage` alone. The package needs only the framework and the
dependency injection abstractions.

## Register the client

The host reads the project URL and the secret key from its configuration and registers one `SupabaseStorage`. The
registration also registers the same instance as `IObjectStorage`:

**Program.cs**

```csharp
builder.Services.AddSupabaseStorage(
    new SupabaseStorageOptions { ProjectUrl = builder.Configuration["Supabase:Url"] },
    builder.Configuration["Supabase:SecretKey"]!);
```

The client calls `{ProjectUrl}/storage/v1`. A storage container without a gateway in front of it answers at another
address. `StorageUrl` names that address, such as `http://localhost:5184` for a local stack. The signed URLs start
with the same address, so a browser must reach it too.

The registration checks the settings at start-up:

- The address is an absolute http or https URL without a query.
- Plain http goes to `localhost` or a loopback address only. `AllowPlainHttp` allows plain http on a private network
  of your own.
- The key is not empty, is not a publishable key (`sb_publishable_...`) and has no character that a header cannot
  carry.

The client follows no redirect, retries nothing and logs nothing. The key travels in the headers `apikey` and
`Authorization`.

## Objects

A `StorageObject` names a bucket and a path inside the bucket. Ada's photo in Harbor Works is the object
`profile-media/3f2a.../9b1c.../avatar.png`:

```csharp
var avatar = new StorageObject("profile-media", $"{tenantId}/{seatId}/avatar.png");
```

- A bucket name has 1 to 100 lower-case letters, digits, `-`, `_` and `.`.
- A path has 1 to 1024 characters. It has no leading or trailing `/`, no empty segment, no segment `.` or `..`, no
  backslash and no control character.
- `ToString()` writes `bucket/path`, and `StorageObject.Parse` reads that form back. A column that stores the object
  can hold the text.

## Upload through a signed URL

The bytes go from the browser to Storage. The server signs the upload to a path of its own, such as
`avatar.upload.png` next to `avatar.png`. After the upload the server checks the file and copies it to the path that
the aggregate keeps. A refused upload leaves Ada's old photo at `avatar.png` as it was. The diagram shows Ada's upload
of her photo. Purple: the calls of the server. Green: the upload of the browser.

```mermaid
flowchart LR
    start["<b>1. Sign</b><br/><small>CreateUploadUrlAsync</small>"]
    put["<b>2. PUT</b><br/><small>the browser sends the PNG</small>"]
    check["<b>3. Check</b><br/><small>ReadStartAsync and PngHeader</small>"]
    copy["<b>4. Copy</b><br/><small>CopyAsync and DeleteAsync</small>"]
    save["<b>5. Save</b><br/><small>the aggregate keeps the object</small>"]
    start --> put --> check --> copy --> save
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    class start,check,copy strong
    class put good
```

1. Your command checks that the caller may change the photo. Then it calls `CreateUploadUrlAsync` for the upload path:

   ```csharp
   var avatarUpload = new StorageObject("profile-media", $"{tenantId}/{seatId}/avatar.upload.png");
   var upload = await storage.CreateUploadUrlAsync(avatarUpload, overwrite: true, cancellationToken);
   // upload.Url: https://ref.supabase.co/storage/v1/object/upload/sign/profile-media/...?token=...
   // upload.ExpiresAt: two hours from now, the platform default
   ```

2. The browser sends the file with `PUT` to `upload.Url`, with the header `Content-Type: image/png`. The URL needs no
   key. Storage applies the bucket's `file_size_limit` and `allowed_mime_types` to the upload. With
   `overwrite: true` a second upload replaces an earlier upload at the same path.
3. A second command reads the start of the file and checks it:

   ```csharp
   var start = await storage.ReadStartAsync(avatarUpload, PngHeader.Length, cancellationToken);
   if (start is null)
   {
       return new ImageNotUploaded();
   }

   if (!PngHeader.TryRead(start, out var png))
   {
       return new ImageNotPng();
   }

   if (png.Width > 512 || png.Height > 512)
   {
       return new ImageTooLarge(512, 512);
   }
   ```

   `ReadStartAsync` sends a range request, so Storage sends 24 bytes. The method returns `null` when Storage has no
   object at the path.
4. The command copies the checked file to the path that the aggregate keeps, and deletes the upload:

   ```csharp
   if (!await storage.CopyAsync(avatarUpload, avatar, overwrite: true, cancellationToken))
   {
       return new ImageNotUploaded();
   }

   await storage.DeleteAsync(avatarUpload, cancellationToken);
   ```

   `CopyAsync` returns `false` when Storage has no object at the source. Without `overwrite` Storage refuses a copy
   onto an object that is there, and the call throws `SupabaseStorageException`. The destination can be in another
   bucket.
5. The command stores the object on the aggregate and saves.

The upload URL stays valid for two hours. A caller who sends a second file between the check and the copy gets that
file copied unchecked. The bucket still applies its size limit and content types to that file.

A bucket accepts the content type that the browser sends. `PngHeader` checks the bytes. A JPEG that the browser sends
as `image/png` fails `TryRead`.

## Write a file that the server made

`WriteAsync` stores bytes that the server has, such as the PDF of an inspection that a background job made:

```csharp
var report = new StorageObject("inspection-reports", $"{tenantId}/{inspectionId}/report.pdf");
await storage.WriteAsync(report, pdf, "application/pdf", overwrite: true, cancellationToken);
```

- The server sends the bytes to Storage in one `POST` with the secret key.
- Storage applies the bucket's `file_size_limit` and `allowed_mime_types` to the write.
- With `overwrite: false` Storage refuses the write when an object is there, and the call throws `SupabaseStorageException`.

## Read a part of a large file

`ReadRangeAsync` reads the bytes from an offset, such as one tile of a map archive of several gigabytes:

```csharp
var archive = new StorageObject("site-maps", "harbor-works.pmtiles");
var tile = await storage.ReadRangeAsync(archive, tileOffset, tileLength, cancellationToken);
```

- The method returns fewer bytes when the object ends inside the range, and an empty array when the object ends before the range.
- The method returns `null` when Storage has no object at the path.
- A server between the application and Storage can ignore the range and send the complete object with status 200. The method then
  throws `SupabaseStorageException` and reads no byte of the body. For a range at offset 0 the method reads the first bytes.

## Check the size and the format

`GetInfoAsync` returns a `StorageObjectInfo` with the size in bytes and the content type that Storage keeps for the
object. The method returns `null` when Storage has no object at the path. Supabase Storage enforces the bucket's size
limit during the upload. A signed upload URL of S3 or Azure Blob limits no size, so a command that must work on every
backend checks the size after the upload:

```csharp
if (await storage.GetInfoAsync(upload, cancellationToken) is not { } info)
{
    return new FileNotUploaded();
}

if (info.ByteSize > 2 * 1024 * 1024)
{
    await storage.DeleteAsync(upload, cancellationToken);
    return new FileTooLarge(2 * 1024 * 1024);
}
```

The browser chose the content type, so check the bytes for a format that matters. A JPEG from a phone camera starts
with an EXIF segment of up to 64 KiB, so its frame header can be far from the start. `JpegHeader.ReadLength` is 128 KiB:

```csharp
var start = await storage.ReadStartAsync(photo, JpegHeader.ReadLength, cancellationToken);
if (start is null || !JpegHeader.TryRead(start, out var jpeg))
{
    return new ImageNotReadable();
}
// jpeg.Width: 4032, jpeg.Height: 3024
```

`JpegHeader.TryRead` reads the first start-of-frame segment, baseline or progressive. It returns `false` for bytes
that do not start with the JPEG marker `FF D8`, and for a start that ends before the frame header.

## Read through signed URLs

`SignUrlsAsync` signs read URLs for a list of objects. The client sends one request per bucket, so the photos of a
list of 40 people cost one call:

```csharp
var urls = await storage.SignUrlsAsync(photos, TimeSpan.FromHours(1), cancellationToken);
// urls[avatar]: https://ref.supabase.co/storage/v1/object/sign/profile-media/...?token=...
```

An object that Storage does not have is missing from the result. A GraphQL server batches the calls with a DataLoader
keyed by `StorageObject`.

## Delete

`DeleteAsync` deletes one object. Deleting an object that is not there is no error. Clear the column that points at
the object first and delete the object after the save. A failed delete then leaves an object without a column, and
the next upload to the same path overwrites it.

## Refusals

A refusal of Storage is a `SupabaseStorageException`, which derives from `ObjectStorageException`. Code that takes
`IObjectStorage` catches `ObjectStorageException`. The exception has the HTTP status and Storage's `error`, such as
`InvalidRequest` for a bucket that does not exist. The message has no key, no token and no path. A failure to reach
Storage is the `HttpRequestException` of the client.

## Buckets

A migration that you write creates the bucket. The bucket is private, and it limits the size and the content type:

**supabase/migrations/20261212120000_profile_media_buckets.sql**

```sql
INSERT INTO storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
VALUES ('profile-media', 'profile-media', false, 2097152, ARRAY['image/png'])
ON CONFLICT (id) DO NOTHING;
```

The migration adds no policy on `storage.objects`. The client works with the secret key, and Storage skips the
policies for that key.

## Storage on a local stack

The Supabase CLI starts Storage behind its gateway, and `ProjectUrl` is enough. A stack without the gateway runs
the image `supabase/storage-api` on its own. The tests of this package use the image and settings of the Supabase CLI
2.119.0:

| Setting | Value |
|---|---|
| `DATABASE_URL` | `postgres://supabase_storage_admin:<password>@db:5432/postgres` |
| `AUTH_JWT_SECRET` | The JWT secret of the stack |
| `SERVICE_KEY`, `ANON_KEY` | Tokens with the roles `service_role` and `anon`, signed with that secret |
| `STORAGE_BACKEND`, `FILE_STORAGE_BACKEND_PATH` | `file`, `/mnt` |
| `TENANT_ID`, `GLOBAL_S3_BUCKET`, `STORAGE_S3_REGION` | `stub`, `stub`, `local` |
| `SIGNED_UPLOAD_URL_EXPIRATION_TIME` | `7200` seconds |

The Postgres image creates the role `supabase_storage_admin` without a password. Give the role a password as
`supabase_admin` before Storage starts. Storage migrates the schema `storage` before `/status` answers, so a
migration that inserts a bucket runs after that. On such a stack the secret key is the token with the role
`service_role`, and `StorageUrl` is the address of the container.
