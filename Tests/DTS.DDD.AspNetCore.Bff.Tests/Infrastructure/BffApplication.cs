using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;

/// <summary>
/// An application on Kestrel with a JWT bearer scheme, the BFF and the routes <c>/me</c>, <c>/who</c> and <c>/ws</c>.
/// <c>/me</c> (GET and POST) needs a signed-in caller and returns the <c>sub</c> claim. <c>/who</c> answers anybody. <c>/ws</c> accepts a websocket
/// and sends the user id of <see cref="IBffSessionFeature"/>.
/// </summary>
internal sealed class BffApplication : IAsyncDisposable
{
    public const string WebOrigin = "https://harbor.has.example.test";
    public const string CookieDomain = ".has.example.test";

    private readonly WebApplication _app;

    private BffApplication(WebApplication app, Uri address, FakeTokenProvider provider, InMemoryBffSessionStore? store)
    {
        _app = app;
        Address = address;
        Provider = provider;
        Store = store;
    }

    public Uri Address { get; }

    public FakeTokenProvider Provider { get; }

    /// <summary>The store in store mode, or <c>null</c> in cookie mode.</summary>
    public InMemoryBffSessionStore? Store { get; }

    public static async Task<BffApplication> StartAsync(bool withStore, CancellationToken cancellation, Action<BffOptions>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(jwt =>
        {
            jwt.MapInboundClaims = false;
            jwt.TokenValidationParameters.ValidIssuer = TestTokens.Issuer;
            jwt.TokenValidationParameters.ValidAudience = TestTokens.Audience;
            jwt.TokenValidationParameters.IssuerSigningKey = TestTokens.Key;
            jwt.TokenValidationParameters.NameClaimType = "sub";
        });
        builder.Services.AddAuthorization();

        var provider = new FakeTokenProvider();
        builder.Services.AddSingleton<IBffTokenProvider>(provider);
        builder.Services.AddBff(bff =>
        {
            bff.Origins.Add(WebOrigin);
            bff.CookieDomain = CookieDomain;
            configure?.Invoke(bff);
        });

        if (withStore)
        {
            builder.Services.AddBffSessionStore<InMemoryBffSessionStore>(ServiceLifetime.Singleton);
        }

        var app = builder.Build();
        app.UseWebSockets();
        app.UseBff();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapBff();
        app.MapGet("/me", (HttpContext context) => context.User.Identity!.Name).RequireAuthorization();
        app.MapPost("/me", (HttpContext context) => context.User.Identity!.Name).RequireAuthorization();
        app.MapGet("/who", (HttpContext context) => context.User.Identity?.Name ?? "anonymous");
        app.Map("/ws", async (HttpContext context) =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var user = context.Features.Get<IBffSessionFeature>()?.UserId ?? "anonymous";
            await socket.SendAsync(Encoding.UTF8.GetBytes(user), WebSocketMessageType.Text, true, context.RequestAborted);
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, context.RequestAborted);
        });

        await app.StartAsync(cancellation);
        var address = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
        var store = withStore ? (InMemoryBffSessionStore)app.Services.GetRequiredService<IBffSessionStore>() : null;
        return new BffApplication(app, address, provider, store);
    }

    /// <summary>A browser without cookies that talks to this application.</summary>
    public Browser NewBrowser() => new(this);

    /// <summary>The services of the application, for a request that a test builds by hand.</summary>
    public IServiceProvider RequestServices => _app.Services;

    /// <summary>A service of the application.</summary>
    public T Service<T>() where T : notnull => _app.Services.GetRequiredService<T>();

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();
}
