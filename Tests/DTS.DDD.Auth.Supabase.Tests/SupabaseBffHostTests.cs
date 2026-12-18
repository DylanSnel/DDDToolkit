using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.Auth.Supabase.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;

namespace DTS.DDD.Auth.Supabase.Tests;

/// <summary>
/// A host with <c>AddSupabaseJwtBearer</c>, <c>AddSupabaseBff</c>, <c>AddBff</c>, the in-memory session store,
/// <c>UseBff</c> and <c>MapSupabaseBff</c>, against <see cref="StubAuthServer"/>. The bearer scheme checks the
/// HS256 tokens of the stub with the JWT secret of the project.
/// </summary>
public sealed class SupabaseBffHostTests
{
    private static readonly SupabaseAuthOptions Project = new() { ProjectUrl = StubAuthServer.ProjectUrl, JwtSecret = AccessTokens.Secret };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ada_signs_in_with_a_password_her_session_refreshes_once_and_her_sign_out_revokes_it()
    {
        var first = TokenFor("session-1");
        var second = TokenFor("session-2");
        var auth = new StubAuthServer()
            .Answers(200, Session(first, "refresh-1", DateTimeOffset.UtcNow.AddSeconds(30)))
            .Answers(200, Session(second, "refresh-2", DateTimeOffset.UtcNow.AddHours(1)))
            .Answers(204, "", "application/json");
        await using var host = await BffHost.StartAsync(Project, auth, Cancellation);

        // The password sign-in sets the cookie and returns no token.
        using (var signIn = await host.SendAsync(HttpMethod.Post, "/bff/sign-in/password", JsonContent.Create(new { email = "ada@harbor.example", password = "Ada-password-1" })))
        {
            signIn.StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await signIn.Content.ReadAsStringAsync(Cancellation)).Should().BeEmpty();
        }

        host.SetCookie.Should().BeEquivalentTo(new { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict });
        host.SetCookie!.Value.ToString().Should().NotContain(first);
        var cookie = host.Cookie;

        // The access token expires within RefreshBefore (60 seconds), so the first request refreshes it once.
        for (var request = 0; request < 3; request++)
        {
            using var graphql = await host.SendAsync(HttpMethod.Post, "/graphql");
            graphql.StatusCode.Should().Be(HttpStatusCode.OK);
            (await graphql.Content.ReadAsStringAsync(Cancellation)).Should().Be(AccessTokens.Ada.ToString());
        }

        auth.Requests.Select(sent => sent.Uri.PathAndQuery).Should().Equal("/auth/v1/token?grant_type=password", "/auth/v1/token?grant_type=refresh_token");
        auth.Requests[1].Json.GetProperty("refresh_token").GetString().Should().Be("refresh-1");
        host.Store.Sessions.Should().ContainSingle().Which.Tokens.RefreshToken.Should().Be("refresh-2");

        // The sign-out revokes the session at Auth with the new access token.
        using (var signOut = await host.SendAsync(HttpMethod.Post, "/bff/sign-out"))
        {
            signOut.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        auth.Requests[2].Uri.PathAndQuery.Should().Be("/auth/v1/logout?scope=local");
        auth.Requests[2].Headers["Authorization"].Should().Be("Bearer " + second);
        host.Store.Sessions.Should().BeEmpty();
        host.Cookie.Should().BeNull();

        // A copy of the old cookie opens nothing.
        host.UseCookie(cookie);
        using var after = await host.SendAsync(HttpMethod.Post, "/graphql");
        after.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_bearer_request_needs_no_csrf_header()
    {
        await using var host = await BffHost.StartAsync(Project, new StubAuthServer(), Cancellation);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TokenFor("field-app"));
        using var client = new HttpClient { BaseAddress = new Uri(host.Origin) };

        using var answer = await client.SendAsync(request, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.OK);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be(AccessTokens.Ada.ToString());
    }

    [Fact]
    public async Task A_password_sign_in_without_an_origin_returns_403_and_calls_no_auth()
    {
        var auth = new StubAuthServer();
        await using var host = await BffHost.StartAsync(Project, auth, Cancellation);

        using var signIn = await host.SendAsync(HttpMethod.Post, "/bff/sign-in/password", JsonContent.Create(new { email = "ada@harbor.example", password = "x" }), origin: false);

        signIn.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        auth.Requests.Should().BeEmpty();
    }

    [Fact]
    public void MapBff_next_to_MapSupabaseBff_throws()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddAuthentication().AddSupabaseJwtBearer(Project);
        builder.Services.AddSupabaseBff(Project);
        var app = builder.Build();
        app.MapSupabaseBff();

        var act = () => app.MapBff();

        act.Should().Throw<InvalidOperationException>().WithMessage("*MapSupabaseBff()*");
    }

    [Fact]
    public void AddSupabaseBff_registers_the_session_part_of_the_bff()
    {
        var services = new ServiceCollection();
        services.AddSupabaseBff(Project);

        services.Should().Contain(service => service.ServiceType == typeof(IBffSignIn));
        services.Should().Contain(service => service.ServiceType == typeof(IBffTokenProvider));
    }

    /// <summary>An HS256 token for Ada, made unique by its <c>session_id</c> claim.</summary>
    private static string TokenFor(string sessionId)
        => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = AccessTokens.Issuer,
            Audience = SupabaseTokens.Audience,
            Expires = DateTime.UtcNow.AddHours(1),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = AccessTokens.Ada.ToString(),
                ["role"] = "authenticated",
                ["session_id"] = sessionId,
            },
            SigningCredentials = new SigningCredentials(AccessTokens.SecretKey(), SecurityAlgorithms.HmacSha256),
        });

    private static string Session(string access, string refresh, DateTimeOffset expiresAt)
        => JsonSerializer.Serialize(new
        {
            access_token = access,
            token_type = "bearer",
            expires_in = 3600,
            expires_at = expiresAt.ToUnixTimeSeconds(),
            refresh_token = refresh,
            user = new { id = AccessTokens.Ada },
        });
}
