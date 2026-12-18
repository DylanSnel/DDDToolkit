using System.Net;
using DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;
using Microsoft.Net.Http.Headers;

namespace DTS.DDD.AspNetCore.Bff.Tests;

/// <summary>
/// The session cookie after a code flow sign-in, and a request with that cookie. Each test runs with the in-memory
/// store (store mode) and without a store (cookie mode).
/// </summary>
public sealed class BffSessionCookieTests
{
    private const string Ada = "ada";
    private const string Leo = "leo";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sign_in_sets_an_HttpOnly_Secure_SameSite_Strict_cookie_for_the_cookie_domain(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();

        var landing = await browser.SignInAsync(Ada, "/projects?tab=open");

        landing.OriginalString.Should().Be("/projects?tab=open");
        var cookie = browser.SetCookies.Should().ContainSingle(set => set.Name == "bff-session").Subject;
        cookie.HttpOnly.Should().BeTrue();
        cookie.Secure.Should().BeTrue();
        cookie.SameSite.Should().Be(SameSiteMode.Strict);
        cookie.Path.ToString().Should().Be("/");
        cookie.Domain.ToString().Should().Be(BffApplication.CookieDomain);
        cookie.MaxAge.Should().BeCloseTo(TimeSpan.FromDays(30), TimeSpan.FromMinutes(1));

        if (withStore)
        {
            var value = cookie.Value.ToString();
            System.Buffers.Text.Base64Url.DecodeFromChars(value).Should().HaveCount(32);
            app.Store!.Sessions.Should().ContainSingle().Which.Key.Should().Be(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value))));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task No_response_holds_a_token(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();

        await browser.SignInAsync(Ada);
        var session = await browser.SendAsync(HttpMethod.Get, "/bff/session");
        await browser.SendAsync(HttpMethod.Get, "/me", csrf: true);

        (await session.Content.ReadAsStringAsync(Cancellation)).Should().Contain("\"signedIn\":true").And.Contain("\"userId\":\"ada\"");
        var transcript = browser.Transcript.ToString() + string.Join("\n", browser.Cookies.Values);
        app.Provider.Issued.Should().NotBeEmpty();
        foreach (var tokens in app.Provider.Issued)
        {
            transcript.Should().NotContain(tokens.AccessToken).And.NotContain(tokens.RefreshToken);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cookie_request_reaches_the_bearer_scheme_as_the_signed_in_user(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync(Ada);

        var get = await browser.SendAsync(HttpMethod.Get, "/me", csrf: true);
        var post = await browser.SendAsync(HttpMethod.Post, "/me", csrf: true, origin: BffApplication.WebOrigin);

        get.StatusCode.Should().Be(HttpStatusCode.OK);
        (await get.Content.ReadAsStringAsync(Cancellation)).Should().Be(Ada);
        post.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Without_a_cookie_the_session_endpoint_says_signed_out_and_a_protected_route_returns_401()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();

        var session = await browser.SendAsync(HttpMethod.Get, "/bff/session");
        var me = await browser.SendAsync(HttpMethod.Get, "/me");

        (await session.Content.ReadAsStringAsync(Cancellation)).Should().Be("{\"signedIn\":false,\"userId\":null,\"expiresAt\":null}");
        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_bearer_request_ignores_the_cookie_and_needs_no_csrf_header(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync(Ada);

        var leo = app.Provider.Issue(Leo);
        var response = await browser.SendAsync(HttpMethod.Post, "/me", bearer: leo.AccessToken, origin: "https://evil.example");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Cancellation)).Should().Be(Leo);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cookie_that_names_no_session_is_expired_and_the_request_runs_anonymous(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        browser.Cookies["bff-session"] = System.Buffers.Text.Base64Url.EncodeToString(new byte[32]);

        var response = await browser.SendAsync(HttpMethod.Get, "/who", csrf: true);

        (await response.Content.ReadAsStringAsync(Cancellation)).Should().Be("anonymous");
        browser.Cookies.Should().NotContainKey("bff-session");
    }

    [Fact]
    public async Task A_cookie_mode_session_larger_than_one_cookie_is_split_into_chunks()
    {
        await using var app = await BffApplication.StartAsync(withStore: false, Cancellation);
        using var browser = app.NewBrowser();

        // A long user id makes the access token, and so the encrypted cookie, larger than 4 KB.
        var userId = new string('a', 3000);
        await browser.SignInAsync(userId);

        browser.Cookies.Keys.Should().Contain(["bff-session", "bff-sessionC1", "bff-sessionC2"]);
        var me = await browser.SendAsync(HttpMethod.Get, "/me", csrf: true);
        (await me.Content.ReadAsStringAsync(Cancellation)).Should().Be(userId);
    }
}
