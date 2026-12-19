using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

namespace DTS.DDD.Auth.Supabase.Tests.Infrastructure;

/// <summary>
/// A host on Kestrel that wires the BFF as the docs say: <c>AddSupabaseJwtBearer</c>, <c>AddSupabaseBff</c>, the
/// <see cref="InMemoryBffSessionStore"/>, <c>UseBff</c> before <c>UseAuthentication</c>, and <c>MapSupabaseBff</c>.
/// <c>POST /graphql</c> stands in for the GraphQL endpoint and returns the <c>sub</c> claim of the caller.
/// </summary>
internal sealed class BffHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly HttpClient _client;

    private BffHost(WebApplication app, HttpClient client)
    {
        _app = app;
        _client = client;
    }

    /// <summary>The origin of the host, such as <c>http://127.0.0.1:5123</c>.</summary>
    public string Origin => _client.BaseAddress!.GetLeftPart(UriPartial.Authority);

    public IServiceProvider Services => _app.Services;

    public InMemoryBffSessionStore Store => (InMemoryBffSessionStore)_app.Services.GetRequiredService<IBffSessionStore>();

    /// <summary>The session cookie that the browser holds, or <c>null</c>.</summary>
    public string? Cookie { get; private set; }

    /// <summary>The last <c>Set-Cookie</c> header for the session cookie.</summary>
    public SetCookieHeaderValue? SetCookie { get; private set; }

    /// <param name="project">The project. With a JWT secret the bearer scheme checks HS256 tokens without a fetch.</param>
    /// <param name="auth">A <see cref="StubAuthServer"/>, or <c>null</c> to call the Auth server of <paramref name="project"/>.</param>
    /// <param name="signInLimit">
    /// A limit of <see cref="BffRateLimits"/> for <c>MapSupabaseBff(signInLimit:)</c>, added with <c>AddCatalogueLimit</c>
    /// next to the global limiter of <c>UseCatalogueLimiter</c>. The host then calls <c>UseRateLimiter()</c> after
    /// <c>UseAuthentication()</c>.
    /// </param>
    public static async Task<BffHost> StartAsync(SupabaseAuthOptions project, HttpMessageHandler? auth, CancellationToken cancellation, Action<BffOptions>? bff = null, string? signInLimit = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        builder.Services.AddAuthentication().AddSupabaseJwtBearer(project);
        builder.Services.AddAuthorization();
        builder.Services.AddSupabaseBff(project);
        builder.Services.AddBff(options => bff?.Invoke(options));
        builder.Services.AddBffSessionStore<InMemoryBffSessionStore>(ServiceLifetime.Singleton);

        if (signInLimit is not null)
        {
            builder.Services.AddRequestRateLimits(typeof(BffRateLimits));
            builder.Services.AddRateLimiter(options => options
                .UseCatalogueLimiter(anonymous: BffRateLimits.AnonymousHttp, signedIn: BffRateLimits.SignedInHttp)
                .AddCatalogueLimit(signInLimit));
        }

        if (auth is not null)
        {
            builder.Services.AddHttpClient(SupabaseBffOptions.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => auth)
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
        }

        var app = builder.Build();
        app.UseBff();
        app.UseAuthentication();
        if (signInLimit is not null)
        {
            app.UseRateLimiter();
        }

        app.UseAuthorization();
        app.MapPost("/graphql", (HttpContext context) => Microsoft.AspNetCore.Http.Results.Text(context.User.FindFirst("sub")?.Value)).RequireAuthorization();
        app.MapSupabaseBff(signInLimit);

        await app.StartAsync(cancellation);
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = new Uri(address) };
        return new BffHost(app, client);
    }

    /// <summary>
    /// Sends a request as the web app does: with the session cookie, <c>X-CSRF: 1</c> and the Origin of the host,
    /// unless the arguments leave them out. Keeps the session cookie of the answer.
    /// </summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, HttpContent? content = null, bool csrf = true, bool origin = true)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (Cookie is not null)
        {
            request.Headers.Add(HeaderNames.Cookie, $"bff-session={Cookie}");
        }

        if (csrf)
        {
            request.Headers.Add("X-CSRF", "1");
        }

        if (origin)
        {
            request.Headers.Add(HeaderNames.Origin, Origin);
        }

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        if (response.Headers.TryGetValues(HeaderNames.SetCookie, out var values)
            && SetCookieHeaderValue.ParseList([.. values]).LastOrDefault(cookie => cookie.Name == "bff-session") is { } session)
        {
            SetCookie = session;
            Cookie = session.Expires < DateTimeOffset.UtcNow || session.Value.Length == 0 ? null : session.Value.ToString();
        }

        return response;
    }

    /// <summary>Sets the session cookie of the browser, for a test that keeps a copy of an old cookie.</summary>
    public void UseCookie(string? value) => Cookie = value;

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }
}

/// <summary>
/// The limits of <see cref="BffHost"/>. One sign-in per minute makes the second call get 429. The global limits are
/// high, so a test reaches no global limit.
/// </summary>
[RateLimits]
internal static class BffRateLimits
{
    [FixedWindow(Permits = 1000, WindowSeconds = 60)]
    public const string AnonymousHttp = "anonymous-http";

    [FixedWindow(Permits = 1000, WindowSeconds = 60)]
    public const string SignedInHttp = "signed-in-http";

    [FixedWindow(Permits = 1, WindowSeconds = 60)]
    public const string SignIn = "sign-in";
}
