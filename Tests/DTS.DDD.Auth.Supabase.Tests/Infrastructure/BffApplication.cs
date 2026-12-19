using System.Collections.Concurrent;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DTS.DDD.Auth.Supabase.Tests.Infrastructure;

/// <summary>
/// A host on Kestrel with <c>AddSupabaseBff</c> and <c>MapSupabaseBff</c>, and <see cref="FakeBffSignIn"/> in
/// place of the session part of <c>DTS.DDD.AspNetCore.Bff</c>. Auth is a <see cref="StubAuthServer"/> or the
/// Auth server of <see cref="SupabaseAuthStack"/>.
/// </summary>
internal sealed class BffApplication : IAsyncDisposable
{
    private readonly WebApplication _app;

    private BffApplication(WebApplication app, HttpClient client, FakeBffSignIn signIn)
    {
        _app = app;
        Client = client;
        SignIn = signIn;
    }

    /// <summary>A browser without cookies and without redirects.</summary>
    public HttpClient Client { get; }

    public FakeBffSignIn SignIn { get; }

    public IServiceProvider Services => _app.Services;

    public static async Task<BffApplication> StartAsync(
        SupabaseAuthOptions project,
        HttpMessageHandler? auth,
        CancellationToken cancellation,
        Action<SupabaseBffOptions>? configure = null,
        Action<BffOptions>? bff = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        var signIn = new FakeBffSignIn();
        builder.Services.AddSingleton<IBffSignIn>(signIn);
        builder.Services.Configure<BffOptions>(options => bff?.Invoke(options));
        builder.Services.AddSupabaseBff(project, configure);
        if (auth is not null)
        {
            builder.Services.AddHttpClient(SupabaseBffOptions.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => auth)
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
        }

        var app = builder.Build();
        app.MapSupabaseBff();

        await app.StartAsync(cancellation);
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = new Uri(address) };
        return new BffApplication(app, client, signIn);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}

/// <summary>Records the sessions that the endpoints start, and gives the access token of <see cref="AccessToken"/>.</summary>
internal sealed class FakeBffSignIn : IBffSignIn
{
    public ConcurrentQueue<BffTokens> SignedIn { get; } = new();

    /// <summary>The access token of the session of every request, or <c>null</c> for no session.</summary>
    public string? AccessToken { get; set; }

    public Task SignInAsync(HttpContext context, BffTokens tokens, CancellationToken cancellationToken)
    {
        SignedIn.Enqueue(tokens);
        context.Response.Headers.Append("Set-Cookie", "bff-session=fake; path=/; httponly");
        return Task.CompletedTask;
    }

    public Task SignOutAsync(HttpContext context, BffSignOutScope scope, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<string?> AccessTokenAsync(HttpContext context, CancellationToken cancellationToken) => Task.FromResult(AccessToken);
}
