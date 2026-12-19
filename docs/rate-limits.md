# Rate limits

A rate limit caps how many requests one caller may send in a period. The toolkit counts in two places:

- Each request that the mediator sends, with `[RateLimited]` on the request. One GraphQL document with five aliases
  of one field sends five requests and takes five permits.
- Each HTTP request, with the rate limiter of ASP.NET Core and `UseCatalogueLimiter`. A caller over the limit gets
  status 429 before GraphQL parses the document.

Both read their numbers from one catalogue of limits. The examples use Harbor Works: a caller without a sign-in asks
which tenant verified the domain of an address, as a sign-in screen does before the password.

The diagram shows the path of one request. Purple: the parts on this page. Green: the request reaches the handler.
Red: the caller gets a refusal.

```mermaid
flowchart LR
    http["<b>HTTP request</b><br/><small>UseCatalogueLimiter</small>"]:::strong
    doc["<b>GraphQL document</b><br/><small>one request per field</small>"]
    request["<b>Request</b><br/><small>[RateLimited]</small>"]:::strong
    handler["<b>Handler</b>"]:::good
    status["<b>429</b><br/><small>Retry-After</small>"]:::bad
    refusal["<b>Access.RateLimited</b><br/><small>RetryAfter</small>"]:::bad
    http --> doc --> request --> handler
    http -.-> status
    request -.-> refusal
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef bad fill:#c93c3c24,stroke:#c93c3c
```

## The catalogue of limits

A static class marked `[RateLimits]` lists the limits. Each `public const string` is one limit. One attribute on the
constant gives the limiter and its numbers.

**HarborWorks.SharedKernel/HarborRateLimits.cs**

```csharp
using DTS.DDD.RateLimiting;

[RateLimits]
public static class HarborRateLimits
{
    /// <summary>Every HTTP request of a caller without a sign-in.</summary>
    [TokenBucket(Permits = 120, TrustedPermits = 4000, PerSeconds = 60, Burst = 30)]
    public const string AnonymousHttp = "anonymous-http";

    /// <summary>Every HTTP request of a signed-in caller.</summary>
    [TokenBucket(Permits = 600, PerSeconds = 60, Burst = 100)]
    public const string SignedInHttp = "signed-in-http";

    /// <summary>The requests that a caller without a sign-in may send.</summary>
    [FixedWindow(Permits = 30, TrustedPermits = 1000, WindowSeconds = 300)]
    public const string PublicLookup = "public-lookup";

    /// <summary>The sign-in endpoints of the BFF.</summary>
    [FixedWindow(Permits = 10, TrustedPermits = 300, WindowSeconds = 300)]
    public const string SignIn = "sign-in";
}
```

The limiter attributes map to the limiters of `System.Threading.RateLimiting`:

| Attribute | Limiter | Numbers |
|---|---|---|
| `[FixedWindow]` | `FixedWindowRateLimiter` | `Permits` per window of `WindowSeconds`. The count starts at zero in each window. |
| `[SlidingWindow]` | `SlidingWindowRateLimiter` | `Permits` in any window of `WindowSeconds`, which moves in `Segments` steps (default 6). |
| `[TokenBucket]` | `TokenBucketRateLimiter` | `Permits` per `PerSeconds` on average, at most `Burst` at once. The bucket gets one token back every `PerSeconds / Permits` seconds. |

`[RateLimit]` is the abstract base of the three. `TrustedPermits` is the number for a caller from a trusted network.
The default is 0, and the caller then gets `Permits`.

## A request under a limit

**HarborWorks.Tenancy.Application/Domains/GetLoginPolicy/GetLoginPolicy.cs**

```csharp
[AllowAnonymous]
[RateLimited(HarborRateLimits.PublicLookup)]
public sealed record GetLoginPolicyQuery(string Email) : IResultQuery<LoginPolicy?>;
```

`RateLimitBehavior` takes one permit of `public-lookup` before the handler runs:

- A signed-in caller counts per user id (`user:<id>`).
- A caller without a sign-in counts per IP address (`ip:203.0.113.7`). An IPv6 address counts per /64 block, because
  one device often gets a whole /64 block.
- System work (`BeginSystem`) takes no permit.

A caller without a permit gets the refusal `Access.RateLimited` (`ToolkitRefusals.RateLimited`). The refusal is a
`ConflictError` with the argument `RetryAfter`, the number of whole seconds until the next permit. In GraphQL the
code is in `extensions.code`. [DDD00129](diagnostics.md#ddd00129) reports an argument that is a string or a constant
of a class without `[RateLimits]`.

## Registration

**HarborWorks.Api/Program.cs**

```csharp
builder.Services.AddAuthentication().AddSupabaseJwtBearer(supabase);
builder.Services.AddRequestRateLimits(typeof(HarborRateLimits));
builder.Services.AddTenancyModule(...);
```

`AddRequestRateLimits` registers:

- `RateLimitCatalogue` with the limits of the classes.
- `RequestRateLimiter`, the counters, as a singleton.
- `ConfiguredTrustedNetworks` as `ITrustedNetworks`, unless the host registered another.
- `RateLimitBehavior` in the pipeline of the mediator.

The behavior registered first runs outermost. Call `AddRequestRateLimits` before the modules, so the behavior runs
before the access check.

## A catalogue per module

A module keeps the limits of its own requests in a class of its own, and registers the class in its registration
with `AddRateLimitCatalogue`. The host keeps the limits of the HTTP layer, such as `AnonymousHttp` and `SignIn`.

**HarborWorks.Berths.Application/BerthsRateLimits.cs**

```csharp
using DTS.DDD.RateLimiting;

[RateLimits]
public static class BerthsRateLimits
{
    /// <summary>Booking a berth, which locks the berth plan of the harbor.</summary>
    [FixedWindow(Permits = 20, WindowSeconds = 60)]
    public const string Booking = "Berths.Booking";
}
```

**HarborWorks.Berths.Infrastructure/BerthsModule.cs**

```csharp
public static IServiceCollection AddBerthsModule(this IServiceCollection services)
{
    services.AddRateLimitCatalogue(typeof(BerthsRateLimits));
    // ... the handlers, the context and the access checks of the module
    return services;
}
```

- `RateLimitCatalogue` holds the limits of every class that `AddRequestRateLimits` or `AddRateLimitCatalogue` named.
- A module may call `AddRateLimitCatalogue` before or after the host calls `AddRequestRateLimits`. The catalogue reads
  the classes when the container first resolves it.
- A second call of `AddRequestRateLimits` adds only its classes. The behavior stays registered once, so a request
  takes one permit.
- Two limits with the same name stop the host at start-up. Start the name of a module's limit with the module, such as
  `Berths.Booking`, so two modules do not collide.
- A service of its own, in a split into microservices, calls `AddRequestRateLimits` in its host and registers only the
  catalogues of its modules.

`IClientAddress` gives the IP address of the caller. `AddSupabaseJwtBearer` registers the implementation that reads
`HttpContext.Connection.RemoteIpAddress`. Behind a proxy, such as the ingress of Azure Container Apps, run
`UseForwardedHeaders` first. Without it every caller has the address of the proxy and shares one counter.

## Every HTTP request

The rate limiter of ASP.NET Core counts each HTTP request. `UseCatalogueLimiter` sets its global limiter from two
limits of the catalogue:

**HarborWorks.Api/Program.cs**

```csharp
builder.Services.AddRateLimiter(options => options.UseCatalogueLimiter(
    anonymous: HarborRateLimits.AnonymousHttp,
    signedIn: HarborRateLimits.SignedInHttp));

var app = builder.Build();
app.UseForwardedHeaders();
app.UseAuthentication();
app.UseRateLimiter();
```

- A caller without a token counts under `anonymous` per IP address. A caller from a trusted network gets its
  `TrustedPermits`.
- A signed-in caller counts under `signedIn` per `sub` claim.
- A caller over the limit gets status 429 with `Retry-After`. The limiter writes a warning with the partition kind,
  IP address or user, and without the address.
- An endpoint with `DisableRateLimiting()`, such as a health check, takes no permit.

`app.UseRateLimiter()` runs after `UseAuthentication()`, so the limiter sees the `sub` claim.

## A limit of its own for an endpoint

`AddCatalogueLimit` adds one limit of the catalogue as a named policy of the rate limiter. The policy has the name of
the limit. An endpoint takes it with `RequireRateLimiting`, on top of the global limiter. The sign-in endpoints of the
[BFF](bff.md) need such a limit, because a project that forwards the IP address of the caller to Supabase Auth skips
the CAPTCHA of Auth:

**HarborWorks.Api/Program.cs**

```csharp
builder.Services.AddRateLimiter(options => options
    .UseCatalogueLimiter(anonymous: HarborRateLimits.AnonymousHttp, signedIn: HarborRateLimits.SignedInHttp)
    .AddCatalogueLimit(HarborRateLimits.SignIn));

app.MapSupabaseBff(signInLimit: HarborRateLimits.SignIn);
```

The policy counts a signed-in caller per `sub` claim and a caller without a token per IP address, under a counter of
its own. `MapSupabaseBff` puts the policy on the seven endpoints that call Auth without an access token, such as
`POST /bff/sign-in/password` and `POST /bff/sign-up`. [Rate limits on the sign-in endpoints](bff.md#rate-limits-on-the-sign-in-endpoints)
lists them. A request to one of these endpoints takes a permit of `sign-in` and a permit of the global limiter.
`GET /bff/session` and the passkey management endpoints take only a permit of the global limiter.

`RequireRateLimiting` on the route group that `MapSupabaseBff()` returns would also count `GET /bff/session`, which
the web app calls on each page load, under `sign-in`.

The rate limiter of ASP.NET Core answers a refused request with status 503 by default. `UseCatalogueLimiter` sets
status 429. A host that calls `AddCatalogueLimit` without `UseCatalogueLimiter` sets
`options.RejectionStatusCode = StatusCodes.Status429TooManyRequests` itself.

## Numbers from configuration

Configuration changes the numbers of one limit under `RateLimits:<name>`. The keys are `Permits`, `TrustedPermits`,
`WindowSeconds`, `PerSeconds`, `Segments` and `Burst`. The number in the attribute is the default.

**appsettings.json**

```json
{
  "RateLimits": {
    "public-lookup": { "Permits": 3 },
    "TrustedNetworks": [ "203.0.113.0/24", "2001:db8:42::/48" ]
  }
}
```

An integration test sets low numbers this way. The host stops at start-up with an `InvalidOperationException` when a
number is not a whole number, when `Permits` or the period is 0, or when `TrustedPermits` is below `Permits`.

## Trusted networks

A company with 500 people behind one IP address sends about 170 sign-in lookups per 5 minutes on a Monday morning.
`ITrustedNetworks` says which addresses get `TrustedPermits`. `ConfiguredTrustedNetworks` reads the CIDR blocks of
`RateLimits:TrustedNetworks`. An application registers its own `ITrustedNetworks` to read the blocks from another
place, such as a table of its tenants:

```csharp
builder.Services.AddSingleton<ITrustedNetworks, TenantNetworks>();
builder.Services.AddRequestRateLimits(typeof(HarborRateLimits));
```

## Limits of the counters

- The counters live in the memory of one process. Each replica of a host counts on its own, so a caller gets the
  limit once per replica.
- A limit holds no queue. A request without a permit gets the refusal at once.
- `PartitionedRateLimiter` of .NET removes the limiter of a caller that sent nothing for a while.
