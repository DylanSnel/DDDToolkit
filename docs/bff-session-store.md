# BFF sessions in Entity Framework

`DTS.DDD.AspNetCore.Bff.EntityFramework` keeps the sessions of the backend for frontend (BFF) of
`DTS.DDD.AspNetCore.Bff` in a Postgres table. [Backend for frontend (BFF)](bff.md) sets up the BFF itself. It implements `IBffSessionStore` with Entity Framework. Without a
registered store, the BFF keeps the tokens in an encrypted cookie. With this store, the cookie holds only a random
value, and the table holds the tokens. A row in the table makes three things possible:

- a sign-out on every device, with `DeleteForUserAsync`;
- a list of a person's devices, read from the table;
- a refresh under a row lock, when several instances of the API run.

The store runs on Postgres only. It refreshes under `SELECT … FOR UPDATE`, and no other package of the toolkit takes
a row lock on SQL Server.

## Install

```bash
dotnet add package DylansTechStack.DDD.AspNetCore.Bff.EntityFramework --prerelease
```

The package brings `DylansTechStack.DDD.AspNetCore.Bff`, `DylansTechStack.DDD.EntityFramework` and
`DylansTechStack.DDD.EntityFramework.Postgres`. The application brings its Npgsql provider.

## Map the table

The table goes into a context of the application, as the outbox does. Call `AddBffSessions()` in `OnModelCreating`
of that context:

**AuthContext.cs**

```csharp
public sealed class AuthContext(DbContextOptions<AuthContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddBffSessions();                                          // "Bff"."Sessions"
        // modelBuilder.AddBffSessions(tableName: "WebSessions", schema: "Auth"); // "Auth"."WebSessions"
    }
}
```

The default schema is `Bff` and the default table is `Sessions`. Both are arguments of `AddBffSessions`. The next
migration of the context creates the table. On Supabase, the build writes that migration as a `.ddd.sql` file, as for
every other table ([Supabase](supabase.md)).

| Column | Type on Postgres | What it holds |
|---|---|---|
| `Key` | `character(64)`, primary key | The SHA-256 hash of the cookie value as lowercase hex. A copy of the table holds no usable cookie. |
| `UserId` | `character varying(255)`, with an index | The `sub` claim of the access token. `DeleteForUserAsync` finds the rows through the index. |
| `Tokens` | `text` | The access token and the refresh token, encrypted with ASP.NET Core Data Protection. |
| `ExpiresAt` | `timestamp with time zone` | When the access token expires. |
| `CreatedAt` | `timestamp with time zone` | When the person signed in. |
| `LastSeenAt` | `timestamp with time zone` | When the API last read the session for a request. |

`Key`, `UserId` and `CreatedAt` are fixed after the insert (`IsFixedAfterInsert`). So the written privileges give no
role `UPDATE` on them.

## Register the store

**Program.cs**

```csharp
builder.Services.AddDbContext<AuthContext>((services, options) => options
    .UseNpgsql(connectionString)
    .UseDDDToolkit(services));

builder.Services.AddBffEntityFrameworkStore<AuthContext>();
builder.Services.AddDataProtection()
    .SetApplicationName("harbor-works")
    .PersistKeysToBffTable<AuthContext>();
```

- `AddBffEntityFrameworkStore<TContext>()` registers `EntityFrameworkBffSessionStore<TContext>` as the scoped
  `IBffSessionStore` with `AddBffSessionStore`. It replaces a store that was registered before.
- The store uses the `TContext` of the request's scope. It sends its own SQL and uses no change tracker. A
  `SaveChanges` of the application never writes a session.
- The registration adds Data Protection with its defaults. Every instance of the API must read the tokens that another
  instance wrote. So all instances of one environment share one key ring. The key ring of one environment never serves
  another environment. `PersistKeysToBffTable<TContext>()` keeps the key ring in a table of the same context, see
  [The key ring in the table](#the-key-ring-in-the-table).
- `AddBffEntityFrameworkStore<TContext>(store => store.TouchInterval = TimeSpan.FromMinutes(1))` changes the options.

## Tokens in the table

The store serializes the access token and the refresh token to JSON and protects the JSON with Data Protection. The
purpose is `EntityFrameworkBffSessionStore<TContext>.ProtectionPurpose`, followed by the row's key as a second
purpose. So the `Tokens` value of Ada's row does not decrypt under the key of Leo's row. A person with write access to
the table cannot copy Ada's tokens into a session of his own.

`FindAsync` throws a `CryptographicException` when a row does not decrypt, for example on an instance with another key
ring. The store does not delete such a row, because a key ring that is set up wrong on one instance would then delete
every session.

## Refresh under a row lock

`RefreshAsync` runs in one transaction:

1. `SELECT … FOR UPDATE` on the row. A second request for the same session waits here.
2. The store compares `ExpiresAt` with `refreshBefore`. When another request has refreshed the tokens, the store
   commits and returns the session without a call.
3. The store calls the refresh delegate of the BFF, which calls the identity provider.
4. The store writes the new tokens and `ExpiresAt`, and commits.

The diagram shows two instances that refresh Ada's session at the same time. Purple: the row lock. Green: the one call
to the provider.

```mermaid
sequenceDiagram
    participant A as Instance A
    participant B as Instance B
    participant Db as Postgres
    participant P as Provider
    A->>Db: SELECT … FOR UPDATE
    B->>Db: SELECT … FOR UPDATE
    rect rgba(91, 46, 201, 0.15)
    Note over Db: B waits for A's lock
    A->>P: refresh token
    P-->>A: new tokens
    A->>Db: UPDATE, COMMIT
    end
    Db-->>B: the row with the new tokens
    B->>Db: COMMIT, no call
```

When the delegate throws, for example because the provider refused the refresh token, the store rolls back. The row
keeps its tokens, and the store throws the exception again. The BFF decides whether to delete the session. The
delegate runs while the store holds the lock, so a slow provider holds the row for that time.

`RefreshAsync` begins its own transaction. It throws an `InvalidOperationException` when the context already has a
transaction.

## Last seen

`TouchAsync` sends one `UPDATE` with the condition `LastSeenAt < lastSeenAt - TouchInterval`. Within the interval the
statement matches no row and writes nothing. `TouchInterval` is 5 minutes by default. `TimeSpan.Zero` writes on
every call.

## The key ring in the table

Data Protection keeps its keys in a folder of the machine by default. A container loses that folder at a restart or a
new deploy. The tokens in the session table then no longer decrypt, and every person has to sign in again.
`PersistKeysToBffTable<TContext>()` keeps the key ring in a table of `TContext` instead. Map the table with
`AddBffKeys()` next to `AddBffSessions()`:

**AuthContext.cs**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.AddBffSessions();   // "Bff"."Sessions"
    modelBuilder.AddBffKeys();       // "Bff"."DataProtectionKeys"
}
```

| Column | Type on Postgres | What it holds |
|---|---|---|
| `Id` | `uuid`, primary key | A version 7 uuid that the repository makes. |
| `FriendlyName` | `character varying(200)` | The name that Data Protection gives the element, for example `key-6a0e8a7c-…`. |
| `Xml` | `text` | The key or the revocation as XML. |
| `CreatedAt` | `timestamp with time zone` | When the repository wrote the row. |

- Every column is fixed after the insert. Data Protection adds a new key every 90 days by default and never changes a
  row.
- `EntityFrameworkBffKeyRepository<TContext>` reads and writes the rows as scoped system work in the scope `bff`, from
  a service scope of its own. Data Protection calls it at start-up and when it adds a key, outside any request.
- Data Protection isolates key rings by the application name, and the default name is the content root path. Set
  `SetApplicationName` to one value for every instance of an environment.
- Without a key encryptor the table holds the keys as plain XML. Whoever reads the table and the session table can
  then decrypt the tokens. Add a key encryptor of Data Protection to close that gap, for example
  `ProtectKeysWithAzureKeyVault(keyUri, credential)` from `Azure.Extensions.AspNetCore.DataProtection.Keys`, or
  `ProtectKeysWithCertificate(certificate)`. The choice of encryptor belongs to the application, so an on-premise
  installation can use its own vault.

## Row level security

The BFF reads the session before `UseAuthentication`, so the request has no caller yet. The store therefore runs every
statement as scoped system work, `access.BeginSystem("bff")` ([Who the work runs as](row-level-security.md)). On
Postgres with row level security (RLS) its statements run as the scoped system role, `ddd_system_in` by default, with
the claim `"scope": "bff"`.

The package declares `BffSessionRowAccess` with `[assembly: RowAccessContribution]`. The Supabase export of every
application that references the package writes its SQL into the access file of the context that maps the table
([Policies a package ships](row-level-security.md#policies-a-package-ships)):

- The session table and the key table get RLS. Only this contribution writes policies for them.
- The policy `BFF system work keeps the sessions` lets the scoped system role read and write every row of the session
  table while the scope claim is `bff`. The policy `BFF system work keeps the keys` does the same for the key table.
  Scoped system work of another module sees no row.
- With the written privileges, the default on Supabase, the scoped system role gets `SELECT`, `INSERT`, `DELETE` and
  `UPDATE` on `Tokens`, `ExpiresAt` and `LastSeenAt` of the session table. On the key table it gets `SELECT`, `INSERT`
  and `DELETE`.
- `authenticated` and `anon` get no privilege on either table. A query through PostgREST, or with a token from a
  browser, fails with `permission denied`.

The role the application logs in as needs the scoped system role. The login role file of the Supabase build grants it
([The role the application logs in as](supabase.md#the-role-the-application-logs-in-as)). On Postgres without
Supabase, `PostgresRowAccess.SetupScript()` grants it, or you write `grant ddd_system_in to app;`. With
`SystemInRole = null`, scoped system work fails before it connects, so the store does not work.

A host without RLS runs the statements as the role it logs in as. The store needs no other setup there.

## Deleting old rows

The store deletes a row on sign-out. A session that nobody signs out of stays in the table. The BFF ends such a
session after `BffOptions.SessionLifetime`, and the provider can end it earlier. Delete old rows with a job of your
own, for example `DELETE FROM "Bff"."Sessions" WHERE "LastSeenAt" < now() - interval '30 days'`, as system work in
the scope `bff`.

## Where to look next

- [Backend for frontend (BFF)](bff.md) for the registration of the BFF, the cookie, the CSRF check and Supabase Auth.
- [Row level security](row-level-security.md) for scoped system work and the written privileges.
- [Supabase](supabase.md) for the export of the migrations and the access files.
- [Entity Framework](entity-framework.md) for `UseDDDToolkit` and the outbox, whose table goes into a context in the
  same way.
