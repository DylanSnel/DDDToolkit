# Backend for frontend (BFF)

`DTS.DDD.AspNetCore.Bff` makes the API the backend for frontend (BFF) of a web app on the same site. The API signs the
person in at the identity provider and keeps the access token and the refresh token. The browser gets one cookie with
`HttpOnly`, `Secure` and `SameSite=Strict`. A script on the page cannot read a token, so an XSS bug cannot copy a
token to another machine.

`DTS.DDD.Auth.Supabase.AspNetCore` adds Supabase Auth to the BFF: the token provider, and the sign-in endpoints for a
password, a sign-up, passkeys and the links in the mails of Auth.

This page builds the sign-in of the Harbor Works web app at `https://harbor.has.example.com`:

- Ada signs in with her password at `POST /bff/sign-in/password`. The answer sets the cookie `bff-session` and holds
  no token.
- The web app sends `POST /graphql` with the cookie and the header `X-CSRF: 1`. The API sees Ada as the caller, as it
  would for a request with `Authorization: Bearer`. `ICurrentUser`, the access attributes and row level security
  (RLS) work as before.
- When Ada's access token expires within 60 seconds, the next request refreshes it once.
- Rhea signs in with Microsoft through `GET /bff/sign-in?connection=azure`.
- Leo opens the link in a password reset mail. `GET /bff/confirm` signs him in.
- Ada signs out at `POST /bff/sign-out`. The API revokes her refresh token at Supabase Auth.
- A mobile app keeps sending `Authorization: Bearer`. The BFF skips the cookie for such a request.

The diagram shows one request of the web app. Purple: the BFF in the API. Green: the browser, which holds no token.
Grey dashed: parts that the BFF does not change.

```mermaid
flowchart LR
    web["<b>Web app</b><br/><small>cookie only</small>"]
    app["<b>Mobile app</b><br/><small>Bearer token</small>"]
    bff["<b>UseBff</b><br/><small>CSRF, session, refresh</small>"]
    store["<b>Session store</b><br/><small>or encrypted cookie</small>"]
    bearer["<b>JWT bearer scheme</b><br/><small>one principal</small>"]
    graphql["<b>GraphQL and RLS</b>"]
    auth["<b>Supabase Auth</b><br/><small>sign-in, refresh, revoke</small>"]
    web -->|cookie + X-CSRF| bff
    app -->|Authorization| bearer
    bff --> store
    bff -->|refresh| auth
    bff -->|access token| bearer
    bearer --> graphql
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class bff,store strong
    class web good
    class app,bearer,graphql,auth muted
```

## Install

```bash
dotnet add package DylansTechStack.DDD.Auth.Supabase.AspNetCore --prerelease
```

The package brings `DylansTechStack.DDD.AspNetCore.Bff`. A host with another identity provider references
`DylansTechStack.DDD.AspNetCore.Bff` alone and registers its own `IBffTokenProvider`.

## Quick start

**Program.cs**

```csharp
var project = new SupabaseAuthOptions { ProjectUrl = builder.Configuration["Supabase:Url"]! };

builder.Services.AddAuthentication().AddSupabaseJwtBearer(project);
builder.Services.AddSupabaseBff(project, supabase =>
{
    supabase.PublishableKey = builder.Configuration["Supabase:PublishableKey"];
    supabase.ClientIpHeader = "X-Client-IP";
});
builder.Services.AddBff(bff => bff.CookieDomain = ".has.example.com");    // optional
builder.Services.AddBffEntityFrameworkStore<AuthContext>();               // optional

var app = builder.Build();

app.UseBff();
app.UseAuthentication();
app.UseAuthorization();

app.MapSupabaseBff();
app.MapGraphQL();
```

- `AddSupabaseJwtBearer` registers the bearer scheme `Bearer`. The BFF hands the access token of the session to this
  scheme, so the scheme validates every request, with a cookie or with a header.
- `AddSupabaseBff` registers the BFF with `AddBff()`, the `IBffTokenProvider` for Supabase Auth and the client that
  calls Auth. `PublishableKey` goes into the `apikey` header that the gateway of a hosted project needs. A secret key
  (`sb_secret_…`) is refused at start-up.
- `AddBff(bff => ...)` changes `BffOptions`. Call it before or after `AddSupabaseBff`. A host that keeps every default
  leaves the call out.
- `UseBff()` goes before `UseAuthentication()`. The middleware reads the cookie, finds the session, refreshes its
  access token when needed, and gives the token to the bearer scheme in `JwtBearerEvents.OnMessageReceived`. A
  request with an `Authorization` header skips the cookie.
- `MapSupabaseBff()` maps the endpoints of `MapBff()` and the Supabase endpoints below `BffOptions.BasePath`. Do not
  call `MapBff()` as well. `MapBff()` throws when it runs a second time on the same route builder.

A sign-in throws an `InvalidOperationException` when the request did not pass `UseBff()`. Without the middleware, the
sign-in endpoints would have no CSRF check.

### The options

| `BffOptions` | Default | What it sets |
|---|---|---|
| `BasePath` | `/bff` | The path of the BFF endpoints. |
| `CookieName` | `bff-session` | The name of the session cookie. |
| `CookieDomain` | `null` | The `Domain` of the cookie. `.has.example.com` gives one sign-in for every host below that domain. `null` keeps the cookie on the host that set it. |
| `Origins` | empty | The origins of the web app besides the origin of the request itself, such as `https://harbor.has.example.com`. |
| `IsAllowedOrigin` | `null` | A function that accepts more origins, for example every host that ends in `.has.example.com`. |
| `CsrfHeader` | `X-CSRF` | The header that a cookie request must send with the value `1`. |
| `RefreshBefore` | 60 seconds | The BFF refreshes an access token that expires within this time. |
| `SignInLifetime` | 10 minutes | How long a sign-in with the code flow may take. |
| `SessionLifetime` | 30 days | The longest life of a session. Supabase Auth can end a session earlier. |
| `BearerScheme` | `Bearer` | The bearer scheme that validates the access token. |

| `SupabaseBffOptions` | Default | What it sets |
|---|---|---|
| `PublishableKey` | `null` | The `apikey` header of every call to Auth. |
| `ClientIpHeader` | `null` | The header that carries the IP address of the browser to Auth. |
| `ReturnPath` | `/` | Where `GET /confirm` redirects without a valid `next`. |
| `Timeout` | 30 seconds | How long one call to Auth may take. |

## Where the sessions live

The BFF keeps a session in one of two places. The host chooses with the registration of an `IBffSessionStore`.

| Registration | The cookie holds | Sign-out |
|---|---|---|
| None (the default) | The tokens, encrypted with ASP.NET Core Data Protection and split over more cookies above 4050 characters. | Revokes the refresh token at Auth and expires the cookie. |
| `AddBffEntityFrameworkStore<TContext>()` | 32 random bytes. The table `"Bff"."Sessions"` holds the tokens ([BFF sessions in Entity Framework](bff-session-store.md)). | Deletes the row, so a copy of the cookie opens nothing. `?scope=everywhere` deletes every row of the person. |
| `AddBffSessionStore<TStore>()` | 32 random bytes. Your store holds the tokens. | As with the table. |

`InMemoryBffSessionStore` keeps sessions in the memory of one process, for tests and local development. Register it
with `AddBffSessionStore<InMemoryBffSessionStore>(ServiceLifetime.Singleton)`.

Both places need one Data Protection key ring for every instance of the API. The key ring of one environment never
serves another environment.

### Limits of the encrypted cookie

Without a store the server keeps no list of sessions. This has three effects:

- A copy of the cookie works until its access token expires, also after the sign-out. The access token of Supabase
  Auth lives one hour by default. After that the refresh fails, because the sign-out revoked the refresh token.
- `POST /bff/sign-out?scope=everywhere` revokes every refresh token of the person at Auth. The cookies of the other
  browsers work until their access tokens expire.
- The refresh lock covers one process. Two instances of the API can refresh the same session at the same time. Supabase
  Auth accepts a used refresh token for 10 seconds (`refresh_token_reuse_interval`), which covers that case.

Use a store when the API runs on more than one instance, or when a sign-out must end the session at once.

## The endpoints

`MapSupabaseBff()` maps these endpoints below `/bff`. No endpoint returns a token.

| Endpoint | What it does |
|---|---|
| `GET /session` | Returns `{ "signedIn": true, "userId": "…", "expiresAt": "…" }`. `expiresAt` is the end of the session. |
| `POST /sign-out` | Revokes the session at Auth, deletes it and expires the cookie. `?scope=everywhere` ends every session of the person. |
| `GET /sign-in?connection=azure&login_hint=&prompt=&return=/projects` | Starts the code flow with PKCE at Auth and redirects to the provider. |
| `GET /callback` | Trades the code for tokens, sets the cookie and redirects to the return path. A failure adds `?sign_in_error=` with a code of `BffSignInErrors`. |
| `POST /sign-in/password` | Signs in with `{ "email", "password" }`. Returns 204. |
| `POST /sign-up` | Calls `/signup` of Auth. Returns 204 with a session (auto-confirm), otherwise 202. |
| `POST /passkey/options`, `POST /passkey/verify` | Signs in with a passkey. |
| `GET /confirm?token_hash=&type=&next=` | The target of the mail links. Signs in and redirects to `next`. |
| `POST /password` | Changes the password of the signed-in person with `{ "password", "current_password" }`. |
| `GET /passkeys`, `POST /passkeys/options`, `POST /passkeys/verify`, `PATCH /passkeys/{id}`, `DELETE /passkeys/{id}` | Lists, registers, renames and deletes the passkeys of the signed-in person. |

When Auth refuses a call, the endpoint returns the status of Auth and `{ "code": "invalid_credentials" }`. A
`weak_password` refusal also lists `reasons`.

A return path (`return` and `next`) must be a path on the same host, such as `/projects?tab=open`.
`BffReturnPath.IsLocal` holds the rule. The BFF replaces `//evil.example` and `https://evil.example` with `/`.

`MapSupabaseBff()` returns the route group, so the host can add a rate limiter with
`app.MapSupabaseBff().RequireRateLimiting("sign-in")`. The policy then covers every endpoint below `/bff`.

## CSRF and the Origin check

The middleware refuses a request with 403 in these cases:

- A request with the session cookie lacks `X-CSRF: 1`. A GET or HEAD below `/bff` needs no header.
- A request with the session cookie sends an `Origin` that is not allowed.
- A POST, PUT, PATCH or DELETE below `/bff` without the session cookie lacks `X-CSRF: 1` or an allowed `Origin`. A
  browser sends `Origin` on every POST, so this check stops a sign-in that another site starts (login CSRF).
- A websocket handshake with the session cookie lacks an allowed `Origin`.

An origin is allowed when it is the origin of the request, when `Origins` lists it, or when `IsAllowedOrigin`
returns `true`. The value `null` is never allowed. A request with `Authorization: Bearer` needs no `X-CSRF` header,
because a browser never adds a bearer token by itself.

The web app sends the header on every call:

**graphqlFetch.ts**

```ts
export async function graphqlFetch(query: string, variables: object, tenant: string) {
  const response = await fetch('/graphql', {
    method: 'POST',
    credentials: 'include',
    headers: { 'Content-Type': 'application/json', 'X-CSRF': '1', Tenant: tenant },
    body: JSON.stringify({ query, variables }),
  });
  return response.json();
}
```

## Websockets

A browser sends the cookie with the websocket handshake. The middleware checks the `Origin` of the handshake, because
a websocket has no CORS. The bearer scheme then validates the handshake once, and `connection_init` carries no token.

The middleware sets `IBffSessionFeature` on the handshake request. The feature stays on the connection. It holds
`Key`, `UserId`, `AccessTokenExpiresAt` and `EndsAt`. The BFF does not refresh the token of an open socket. To close a
socket after a sign-out, the application looks up `Key` in the `IBffSessionStore` and closes the socket when the
session is gone, for example with code 4401.

## Settings of Supabase Auth

### The redirect of the code flow

Auth keeps its own `state` parameter, so the BFF puts its state into the query of `redirect_to`. The allow list of
Auth must accept the callback with a query:

```bash
GOTRUE_URI_ALLOW_LIST=https://harbor.has.example.com/bff/callback**
```

In `supabase/config.toml` the setting is `additional_redirect_urls` under `[auth]`. A host per tenant uses a
wildcard, such as `https://*.has.example.com/bff/callback**`.

### The links in the mails

Every mail template links to `/bff/confirm` with the token hash. This link also works in another browser than the one
that asked for the mail. The recovery template of Harbor Works:

```html
<a href="{{ .SiteURL }}/bff/confirm?token_hash={{ .TokenHash }}&type=recovery&next=/account/password">Set a new password</a>
```

The `type` is `signup`, `invite`, `recovery`, `email_change`, `magiclink` or `email`. `/confirm` refuses another
value and redirects to `ReturnPath` with `?error=validation_failed`.

### Rate limits per browser

Auth limits requests per IP address. With a BFF every call comes from the API, so the browsers share one limit. Set
`SupabaseBffOptions.ClientIpHeader` to a header name, such as `X-Client-IP`, and set the same name in a self-hosted
Auth:

```bash
GOTRUE_RATE_LIMIT_HEADER=X-Client-IP
```

The BFF reads the address from `HttpContext.Connection.RemoteIpAddress`. Behind a proxy, call `UseForwardedHeaders()`
before `UseBff()`. For hosted Supabase, check how the project counts the IP address of a server call, and raise
`token_refresh` under `[auth.rate_limit]` where needed.

### Refused and failed refreshes

`SupabaseBffTokenProvider` throws `BffTokenRefusedException` when Auth answers a refresh or a code exchange with a 4xx
status other than 408 and 429, such as 400 `refresh_token_not_found` or 403 `session_not_found`. The inner exception
is a `SupabaseAuthException` with `Status` and `AuthErrorCode`. The BFF then deletes the session and expires the
cookie. A 5xx status, 408, 429 or a network error keeps the session. The request runs with the old access token while
that token is still valid.

## Another identity provider

`IBffTokenProvider` uses the terms of OpenID Connect: the code flow with PKCE, refresh and revoke. A host with another
provider, such as Entra or Keycloak, implements the interface and registers it with `AddBff()`:

```csharp
builder.Services.AddAuthentication().AddJwtBearer(...);
builder.Services.AddBff(bff => bff.Origins.Add("https://harbor.has.example.com"));
builder.Services.AddSingleton<IBffTokenProvider, KeycloakTokenProvider>();

app.UseBff();
app.UseAuthentication();
app.MapBff();
```

The provider throws `BffTokenRefusedException` when the provider refuses a token, and any other exception for a
failure that may pass. A provider package with its own sign-in endpoints calls `IBffSignIn.SignInAsync` with the
tokens, and maps its endpoints on the group that `MapBff()` returns.

## Where to look next

- [BFF sessions in Entity Framework](bff-session-store.md) for the Postgres store, its row lock and its RLS policy.
- [Supabase](supabase.md) for `AddSupabaseJwtBearer`, signing keys and the address of Auth.
- [Row level security](row-level-security.md) for the caller that each query runs as.
