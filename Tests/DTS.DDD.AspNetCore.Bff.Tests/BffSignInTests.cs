using System.Net;
using DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;
using Microsoft.Net.Http.Headers;

namespace DTS.DDD.AspNetCore.Bff.Tests;

/// <summary>The code flow endpoints and the sign-out endpoint.</summary>
public sealed class BffSignInTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sign_in_redirects_to_the_provider_with_pkce_and_keeps_the_verifier_in_a_cookie_for_the_callback()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();

        var response = await browser.SendAsync(HttpMethod.Get, "/bff/sign-in?connection=azure&login_hint=rhea%40example.test&prompt=select_account&return=/home");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var authorization = app.Provider.Authorizations.Should().ContainSingle().Subject;
        authorization.Should().BeEquivalentTo(new { Connection = "azure", LoginHint = "rhea@example.test", Prompt = "select_account" });
        authorization.RedirectUri.Should().Be(new Uri(app.Address, "/bff/callback"));
        authorization.CodeChallenge.Should().HaveLength(43);
        response.Headers.Location!.GetLeftPart(UriPartial.Path).Should().Be(TestTokens.Issuer + "/authorize");

        var cookie = browser.SetCookies.Should().ContainSingle().Subject;
        cookie.Name.ToString().Should().Be("bff-session-sign-in");
        cookie.Path.ToString().Should().Be("/bff/callback");
        cookie.HttpOnly.Should().BeTrue();
        cookie.Secure.Should().BeTrue();
        cookie.SameSite.Should().Be(SameSiteMode.Lax);
        cookie.MaxAge.Should().Be(TimeSpan.FromMinutes(10));
        cookie.Value.ToString().Should().NotContain(authorization.State);
    }

    [Fact]
    public async Task A_callback_with_a_wrong_state_fails_and_starts_no_session()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        var state = await browser.StartSignInAsync("/home");
        var code = app.Provider.CodeFor(state, "ada");

        var response = await browser.SendAsync(HttpMethod.Get, $"/bff/callback?code={code}&state=another-state");

        response.Headers.Location!.OriginalString.Should().Be("/home?sign_in_error=invalid_state");
        browser.Cookies.Should().NotContainKey("bff-session");
        app.Store!.Sessions.Should().BeEmpty();
    }

    [Fact]
    public async Task A_callback_without_the_sign_in_cookie_fails()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        var state = await browser.StartSignInAsync("/home");
        var code = app.Provider.CodeFor(state, "ada");
        browser.Cookies.Clear();

        var response = await browser.SendAsync(HttpMethod.Get, $"/bff/callback?code={code}&state={Uri.EscapeDataString(state)}");

        response.Headers.Location!.OriginalString.Should().Be("/?sign_in_error=invalid_state");
        app.Store!.Sessions.Should().BeEmpty();
    }

    [Fact]
    public async Task A_callback_with_a_changed_code_fails_with_code_refused()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        var state = await browser.StartSignInAsync("/home");

        var response = await browser.SendAsync(HttpMethod.Get, $"/bff/callback?code=changed&state={Uri.EscapeDataString(state)}");

        response.Headers.Location!.OriginalString.Should().Be("/home?sign_in_error=code_refused");
        app.Store!.Sessions.Should().BeEmpty();
    }

    [Fact]
    public async Task A_token_that_the_bearer_scheme_refuses_starts_no_session()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        var signIn = app.Service<IBffSignIn>();

        var foreignKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("another-signing-key-that-the-bearer-scheme-does-not-know"));
        var tokens = new BffTokens(TestTokens.For("ada", DateTimeOffset.UtcNow.AddHours(1), foreignKey), "refresh", DateTimeOffset.UtcNow.AddHours(1));
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = app.RequestServices };

        var act = () => signIn.SignInAsync(context, tokens, Cancellation);

        await act.Should().ThrowAsync<BffTokenRefusedException>();
        app.Store!.Sessions.Should().BeEmpty();
    }

    [Theory]
    [InlineData("//evil.example/home")]
    [InlineData("https://evil.example/home")]
    [InlineData("/\\evil.example")]
    [InlineData("home")]
    [InlineData("/ok\\..\\evil")]
    public async Task A_return_path_that_is_not_a_local_path_becomes_the_root(string returnPath)
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();

        var landing = await browser.SignInAsync("ada", returnPath);

        landing.OriginalString.Should().Be("/");
        browser.Cookies.Should().ContainKey("bff-session");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sign_out_revokes_the_tokens_and_the_old_cookie_no_longer_works(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");
        var oldCookie = browser.Cookies["bff-session"];

        var signOut = await browser.SendAsync(HttpMethod.Post, "/bff/sign-out", csrf: true, origin: BffApplication.WebOrigin);

        signOut.StatusCode.Should().Be(HttpStatusCode.NoContent);
        browser.Cookies.Should().NotContainKey("bff-session");
        app.Provider.Revoked.Should().ContainSingle().Which.Should().Be((app.Provider.Issued.Single(), BffSignOutScope.ThisSession));

        if (withStore)
        {
            // Store mode: the session is gone on the server, so a copy of the cookie opens nothing.
            app.Store!.Sessions.Should().BeEmpty();
            browser.Cookies["bff-session"] = oldCookie;
            (await browser.SendAsync(HttpMethod.Get, "/me", csrf: true)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task Sign_out_everywhere_deletes_every_session_of_the_user()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var laptop = app.NewBrowser();
        using var phone = app.NewBrowser();
        using var leo = app.NewBrowser();
        await laptop.SignInAsync("ada");
        await phone.SignInAsync("ada");
        await leo.SignInAsync("leo");

        var signOut = await laptop.SendAsync(HttpMethod.Post, "/bff/sign-out?scope=everywhere", csrf: true);

        signOut.StatusCode.Should().Be(HttpStatusCode.NoContent);
        app.Provider.Revoked.Should().ContainSingle().Which.Scope.Should().Be(BffSignOutScope.Everywhere);
        app.Store!.Sessions.Should().ContainSingle().Which.UserId.Should().Be("leo");
        (await phone.SendAsync(HttpMethod.Get, "/me", csrf: true)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await leo.SendAsync(HttpMethod.Get, "/me", csrf: true)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sign_out_reads_the_scope_from_a_json_body()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        var signOut = await browser.SendAsync(HttpMethod.Post, "/bff/sign-out", csrf: true, content: System.Net.Http.Json.JsonContent.Create(new { scope = "everywhere" }));

        signOut.StatusCode.Should().Be(HttpStatusCode.NoContent);
        app.Provider.Revoked.Should().ContainSingle().Which.Scope.Should().Be(BffSignOutScope.Everywhere);
    }

    [Fact]
    public async Task A_second_sign_in_in_the_same_browser_ends_the_first_session()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");
        var first = app.Store!.Sessions.Single();

        await browser.SignInAsync("ada");

        app.Store.Sessions.Should().ContainSingle().Which.Key.Should().NotBe(first.Key);
    }
}
