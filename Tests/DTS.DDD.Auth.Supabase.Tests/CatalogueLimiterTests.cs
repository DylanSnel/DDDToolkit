using System.Net;
using System.Net.Http.Headers;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.Auth.Supabase.Tests.Infrastructure;
using DTS.DDD.RateLimiting;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DTS.DDD.Auth.Supabase.Tests;

/// <summary>
/// <c>UseCatalogueLimiter</c> on a Kestrel host: a caller without a token counts per IP address, a signed-in caller per
/// <c>sub</c>, a caller over the limit gets 429 with <c>Retry-After</c>, and a health check takes no permit.
/// </summary>
public sealed class CatalogueLimiterTests
{
    [RateLimits]
    public static class HarborRateLimits
    {
        [FixedWindow(Permits = 3, WindowSeconds = 60)]
        public const string AnonymousHttp = "anonymous-http";

        [FixedWindow(Permits = 5, WindowSeconds = 60)]
        public const string SignedInHttp = "signed-in-http";

        [FixedWindow(Permits = 2, WindowSeconds = 60)]
        public const string SignIn = "sign-in";
    }

    private static readonly SupabaseAuthOptions Project = new() { ProjectUrl = StubAuthServer.ProjectUrl, JwtSecret = AccessTokens.Secret };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static async Task<(WebApplication App, HttpClient Client)> StartAsync(Dictionary<string, string?>? settings = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(settings ?? []);

        builder.Services.AddAuthentication().AddSupabaseJwtBearer(Project);
        builder.Services.AddRequestRateLimits(typeof(HarborRateLimits));
        builder.Services.AddRateLimiter(options => options.UseCatalogueLimiter(
            anonymous: HarborRateLimits.AnonymousHttp,
            signedIn: HarborRateLimits.SignedInHttp)
            .AddCatalogueLimit(HarborRateLimits.SignIn));

        var app = builder.Build();
        app.UseAuthentication();
        app.UseRateLimiter();
        app.MapGet("/graphql", () => "ok");
        app.MapGet("/health", () => "healthy").DisableRateLimiting();
        app.MapGet("/bff/sign-in", () => "signed in").RequireRateLimiting(HarborRateLimits.SignIn);

        await app.StartAsync(Cancellation);
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        return (app, new HttpClient { BaseAddress = new Uri(address) });
    }

    private static async Task<HttpStatusCode> GetAsync(HttpClient client, string path, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    [Fact]
    public async Task A_caller_without_a_token_gets_429_with_Retry_After_after_the_permits_of_the_limit()
    {
        var (app, client) = await StartAsync();
        await using var _ = app;
        using var __ = client;

        for (var i = 0; i < 3; i++)
        {
            (await GetAsync(client, "/graphql")).Should().Be(HttpStatusCode.OK);
        }

        using var refused = await client.GetAsync("/graphql", Cancellation);
        refused.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter.Should().NotBeNull();

        (await GetAsync(client, "/health")).Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_signed_in_caller_counts_per_sub_under_the_signed_in_limit()
    {
        var (app, client) = await StartAsync();
        await using var _ = app;
        using var __ = client;

        for (var i = 0; i < 3; i++)
        {
            (await GetAsync(client, "/graphql")).Should().Be(HttpStatusCode.OK);
        }

        var ada = AccessTokens.SignedWithTheSecret();
        for (var i = 0; i < 5; i++)
        {
            (await GetAsync(client, "/graphql", ada)).Should().Be(HttpStatusCode.OK);
        }

        (await GetAsync(client, "/graphql", ada)).Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task A_caller_from_a_trusted_network_gets_the_trusted_permits()
    {
        var (app, client) = await StartAsync(new()
        {
            ["RateLimits:anonymous-http:TrustedPermits"] = "6",
            ["RateLimits:TrustedNetworks:0"] = "127.0.0.0/8",
        });
        await using var _ = app;
        using var __ = client;

        for (var i = 0; i < 6; i++)
        {
            (await GetAsync(client, "/graphql")).Should().Be(HttpStatusCode.OK);
        }

        (await GetAsync(client, "/graphql")).Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task An_endpoint_with_a_catalogue_limit_counts_under_that_limit_and_the_global_limit()
    {
        var (app, client) = await StartAsync();
        await using var _ = app;
        using var __ = client;

        (await GetAsync(client, "/bff/sign-in")).Should().Be(HttpStatusCode.OK);
        (await GetAsync(client, "/bff/sign-in")).Should().Be(HttpStatusCode.OK);
        (await GetAsync(client, "/bff/sign-in")).Should().Be(HttpStatusCode.TooManyRequests);

        // The two sign-ins took two of the three permits of anonymous-http, and the refused one took the third.
        (await GetAsync(client, "/graphql")).Should().Be(HttpStatusCode.TooManyRequests);
    }
}
