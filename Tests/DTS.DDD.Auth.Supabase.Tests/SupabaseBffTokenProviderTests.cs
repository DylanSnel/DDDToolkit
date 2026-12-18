using System.Text.Json;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.Auth.Supabase.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Auth.Supabase.Tests;

/// <summary><see cref="IBffTokenProvider"/> for Supabase Auth against <see cref="StubAuthServer"/>.</summary>
public sealed class SupabaseBffTokenProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    internal static string Session(string access = "access-1", string refresh = "refresh-1", long? expiresAt = null)
        => JsonSerializer.Serialize(new
        {
            access_token = access,
            token_type = "bearer",
            expires_in = 3600,
            expires_at = expiresAt ?? Now.AddHours(1).ToUnixTimeSeconds(),
            refresh_token = refresh,
            user = new { id = Guid.NewGuid() },
        });

    private static IBffTokenProvider Provider(StubAuthServer auth, Action<SupabaseBffOptions>? configure = null, HttpContext? browser = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FixedTime(Now));
        services.AddSupabaseBff(StubAuthServer.Project, configure);
        services.AddHttpClient(SupabaseBffOptions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => auth);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = browser });
        return services.BuildServiceProvider().GetRequiredService<IBffTokenProvider>();
    }

    [Fact]
    public void The_authorization_address_names_the_provider_the_challenge_and_keeps_the_state_in_redirect_to()
    {
        var provider = Provider(new StubAuthServer());

        var address = provider.CreateAuthorizationUri(new BffAuthorization(
            new Uri("https://harbor.example.com/bff/callback"),
            "challenge-of-ada",
            "state-1",
            Connection: "azure",
            LoginHint: "ada@harbor.example",
            Prompt: "select_account"));

        address.GetLeftPart(UriPartial.Path).Should().Be(StubAuthServer.Url + "/authorize");
        var query = QueryOf(address);
        query.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["provider"] = "azure",
            ["redirect_to"] = "https://harbor.example.com/bff/callback?state=state-1",
            ["code_challenge"] = "challenge-of-ada",
            ["code_challenge_method"] = "s256",
            ["login_hint"] = "ada@harbor.example",
            ["prompt"] = "select_account",
        });
    }

    [Fact]
    public void The_authorization_address_needs_a_connection()
    {
        var provider = Provider(new StubAuthServer());

        var act = () => provider.CreateAuthorizationUri(new BffAuthorization(new Uri("https://harbor.example.com/bff/callback"), "c", "s"));

        act.Should().Throw<ArgumentException>().WithMessage("*Connection*");
    }

    [Fact]
    public async Task A_code_exchange_sends_the_pkce_grant_and_returns_the_tokens()
    {
        var auth = new StubAuthServer().Answers(200, Session());

        var tokens = await Provider(auth).ExchangeCodeAsync("code-1", "verifier-1", new Uri("https://harbor.example.com/bff/callback"), Cancellation);

        tokens.Should().Be(new BffTokens("access-1", "refresh-1", Now.AddHours(1)));
        auth.Request.Method.Should().Be(HttpMethod.Post);
        auth.Request.Uri.ToString().Should().Be(StubAuthServer.Url + "/token?grant_type=pkce");
        auth.Request.Json.GetProperty("auth_code").GetString().Should().Be("code-1");
        auth.Request.Json.GetProperty("code_verifier").GetString().Should().Be("verifier-1");
        auth.Request.Members.Should().BeEquivalentTo("auth_code", "code_verifier");
        auth.Request.Headers.Should().ContainKey("X-Supabase-Api-Version").WhoseValue.Should().Be("2024-01-01");
        auth.Request.Headers.Should().NotContainKey("Authorization");
    }

    [Fact]
    public async Task A_refresh_sends_the_refresh_grant_with_the_publishable_key()
    {
        var auth = new StubAuthServer().Answers(200, Session("access-2", "refresh-2"));

        var tokens = await Provider(auth, options => options.PublishableKey = "sb_publishable_harbor").RefreshAsync("refresh-1", Cancellation);

        tokens.Should().Be(new BffTokens("access-2", "refresh-2", Now.AddHours(1)));
        auth.Request.Uri.ToString().Should().Be(StubAuthServer.Url + "/token?grant_type=refresh_token");
        auth.Request.Members.Should().BeEquivalentTo("refresh_token");
        auth.Request.Headers["apikey"].Should().Be("sb_publishable_harbor");
    }

    [Fact]
    public async Task Without_expires_at_the_tokens_expire_after_expires_in()
    {
        var auth = new StubAuthServer().Answers(200, """{"access_token":"a","refresh_token":"r","expires_in":600}""");

        var tokens = await Provider(auth).RefreshAsync("refresh-1", Cancellation);

        tokens.ExpiresAt.Should().Be(Now.AddMinutes(10));
    }

    [Fact]
    public async Task A_refused_refresh_throws_with_the_code_of_auth_and_without_the_token()
    {
        var auth = new StubAuthServer().Answers(400, AuthAnswers.NewerRefusal("refresh_token_not_found", "Invalid Refresh Token: Refresh Token Not Found"));

        var act = () => Provider(auth).RefreshAsync("refresh-of-ada", Cancellation);

        var thrown = (await act.Should().ThrowAsync<BffTokenRefusedException>()).Which;
        thrown.Message.Should().NotContain("refresh-of-ada");
        var inner = thrown.InnerException.Should().BeOfType<SupabaseAuthException>().Subject;
        inner.Status.Should().Be(400);
        inner.AuthErrorCode.Should().Be("refresh_token_not_found");
    }

    [Theory]
    [InlineData(400, "refresh_token_already_used")]
    [InlineData(400, "invalid_grant")]
    [InlineData(403, "session_not_found")]
    [InlineData(404, "flow_state_not_found")]
    public async Task A_refusal_of_auth_ends_the_session(int status, string code)
    {
        var auth = new StubAuthServer().Answers(status, AuthAnswers.NewerRefusal(code, "refused"));

        var act = () => Provider(auth).RefreshAsync("refresh-1", Cancellation);

        var thrown = (await act.Should().ThrowAsync<BffTokenRefusedException>()).Which;
        thrown.InnerException.Should().BeOfType<SupabaseAuthException>().Which.AuthErrorCode.Should().Be(code);
    }

    [Fact]
    public async Task A_refused_code_exchange_throws_BffTokenRefusedException()
    {
        var auth = new StubAuthServer().Answers(400, AuthAnswers.NewerRefusal("bad_code_verifier", "refused"));

        var act = () => Provider(auth).ExchangeCodeAsync("code-1", "verifier-1", new Uri("https://harbor.example/bff/callback"), Cancellation);

        (await act.Should().ThrowAsync<BffTokenRefusedException>()).Which.InnerException.Should().BeOfType<SupabaseAuthException>();
    }

    [Theory]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(429)]
    [InlineData(408)]
    public async Task A_failure_of_auth_keeps_the_session(int status)
    {
        var auth = new StubAuthServer().Answers(status, AuthAnswers.NewerRefusal("unexpected_failure", "try later"));

        var act = () => Provider(auth).RefreshAsync("refresh-1", Cancellation);

        (await act.Should().ThrowAsync<SupabaseAuthException>()).Which.Status.Should().Be(status);
    }

    [Fact]
    public async Task An_answer_without_a_session_throws()
    {
        var auth = new StubAuthServer().Answers(200, "{}");

        var act = () => Provider(auth).RefreshAsync("refresh-1", Cancellation);

        await act.Should().ThrowAsync<SupabaseAuthException>();
    }

    [Theory]
    [InlineData(BffSignOutScope.ThisSession, "local")]
    [InlineData(BffSignOutScope.Everywhere, "global")]
    public async Task A_revoke_logs_out_with_the_access_token_and_the_scope(BffSignOutScope scope, string expected)
    {
        var auth = new StubAuthServer().Answers(204, "", "application/json");

        await Provider(auth).RevokeAsync(new BffTokens("access-1", "refresh-1", Now.AddMinutes(30)), scope, Cancellation);

        auth.Request.Uri.ToString().Should().Be(StubAuthServer.Url + "/logout?scope=" + expected);
        auth.Request.Headers["Authorization"].Should().Be("Bearer access-1");
    }

    [Fact]
    public async Task A_revoke_with_an_expired_access_token_refreshes_first()
    {
        var auth = new StubAuthServer().Answers(200, Session("access-2", "refresh-2")).Answers(204, "", "application/json");

        await Provider(auth).RevokeAsync(new BffTokens("access-1", "refresh-1", Now.AddSeconds(-5)), BffSignOutScope.ThisSession, Cancellation);

        auth.Requests.Select(request => request.Uri.PathAndQuery).Should().Equal("/auth/v1/token?grant_type=refresh_token", "/auth/v1/logout?scope=local");
        auth.Requests[1].Headers["Authorization"].Should().Be("Bearer access-2");
    }

    [Fact]
    public async Task A_revoke_of_a_session_that_auth_no_longer_knows_succeeds()
    {
        var expired = new StubAuthServer().Answers(400, AuthAnswers.NewerRefusal("refresh_token_not_found", "gone"));
        await Provider(expired).RevokeAsync(new BffTokens("access-1", "refresh-1", Now.AddSeconds(-5)), BffSignOutScope.ThisSession, Cancellation);
        expired.Requests.Should().ContainSingle();

        var gone = new StubAuthServer().Answers(403, AuthAnswers.NewerRefusal("session_not_found", "gone"));
        await Provider(gone).RevokeAsync(new BffTokens("access-1", "refresh-1", Now.AddMinutes(30)), BffSignOutScope.ThisSession, Cancellation);
    }

    [Fact]
    public async Task A_revoke_that_auth_fails_throws()
    {
        var auth = new StubAuthServer().Answers(500, AuthAnswers.NewerRefusal("unexpected_failure", "boom"));

        var act = () => Provider(auth).RevokeAsync(new BffTokens("access-1", "refresh-1", Now.AddMinutes(30)), BffSignOutScope.ThisSession, Cancellation);

        (await act.Should().ThrowAsync<SupabaseAuthException>()).Which.Status.Should().Be(500);
    }

    [Fact]
    public async Task With_a_client_ip_header_every_call_carries_the_address_of_the_browser()
    {
        var browser = new DefaultHttpContext();
        browser.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("::ffff:203.0.113.7");
        var auth = new StubAuthServer().Answers(200, Session());

        await Provider(auth, options => options.ClientIpHeader = "X-Client-IP", browser).RefreshAsync("refresh-1", Cancellation);

        auth.Request.Headers["X-Client-IP"].Should().Be("203.0.113.7");
    }

    [Fact]
    public async Task Without_a_client_ip_header_no_address_is_sent()
    {
        var browser = new DefaultHttpContext();
        browser.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.7");
        var auth = new StubAuthServer().Answers(200, Session());

        await Provider(auth, browser: browser).RefreshAsync("refresh-1", Cancellation);

        auth.Request.Headers.Values.Should().NotContain("203.0.113.7");
    }

    [Theory]
    [InlineData("sb_secret_abc", null, null)]
    [InlineData(null, "X Client", null)]
    [InlineData(null, "apikey", null)]
    [InlineData(null, null, "//evil.example")]
    [InlineData(null, null, "https://evil.example")]
    public void Unsafe_settings_fail_at_start_up(string? key, string? header, string? returnPath)
    {
        var act = () => new ServiceCollection().AddSupabaseBff(StubAuthServer.Project, options =>
        {
            options.PublishableKey = key;
            options.ClientIpHeader = header;
            options.ReturnPath = returnPath ?? "/";
        });

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Plain_http_to_another_machine_fails_at_start_up()
    {
        var act = () => new ServiceCollection().AddSupabaseBff(new SupabaseAuthOptions { ProjectUrl = "http://auth.internal:9999" });

        act.Should().Throw<ArgumentException>().WithMessage("*plain http*");

        new ServiceCollection().AddSupabaseBff(new SupabaseAuthOptions { ProjectUrl = "http://auth.internal:9999", AllowPlainHttp = true });
    }

    private static Dictionary<string, string> QueryOf(Uri address)
        => address.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => Uri.UnescapeDataString(pair[0]), pair => Uri.UnescapeDataString(pair[1]));

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
