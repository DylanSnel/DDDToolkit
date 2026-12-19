using System.Net;
using DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;

namespace DTS.DDD.AspNetCore.Bff.Tests;

/// <summary>The refresh of an access token that expires within <see cref="BffOptions.RefreshBefore"/>.</summary>
public sealed class BffRefreshTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ten_parallel_requests_with_an_expiring_token_refresh_it_once(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();

        // The token expires in 30 seconds, within the default RefreshBefore of 60 seconds.
        app.Provider.AccessTokenLifetime = TimeSpan.FromSeconds(30);
        await browser.SignInAsync("ada");
        app.Provider.AccessTokenLifetime = TimeSpan.FromHours(1);

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => browser.SendAsync(HttpMethod.Get, "/me", csrf: true)));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        app.Provider.Refreshes.Should().Be(1);

        // The next request uses the new token and does not refresh again.
        (await browser.SendAsync(HttpMethod.Get, "/me", csrf: true)).StatusCode.Should().Be(HttpStatusCode.OK);
        app.Provider.Refreshes.Should().Be(1);
        if (withStore)
        {
            app.Store!.Sessions.Should().ContainSingle().Which.Tokens.ExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(30));
        }
    }

    [Fact]
    public async Task In_cookie_mode_a_request_with_the_old_cookie_after_the_refresh_gets_the_new_tokens()
    {
        await using var app = await BffApplication.StartAsync(withStore: false, Cancellation);
        using var browser = app.NewBrowser();
        app.Provider.AccessTokenLifetime = TimeSpan.FromSeconds(30);
        await browser.SignInAsync("ada");
        app.Provider.AccessTokenLifetime = TimeSpan.FromHours(1);
        var oldCookie = browser.Cookies["bff-session"];

        (await browser.SendAsync(HttpMethod.Get, "/me", csrf: true)).StatusCode.Should().Be(HttpStatusCode.OK);
        browser.Cookies["bff-session"].Should().NotBe(oldCookie);

        // A request that left before the browser stored the new cookie. The provider would refuse the used refresh token.
        browser.Cookies["bff-session"] = oldCookie;
        (await browser.SendAsync(HttpMethod.Get, "/me", csrf: true)).StatusCode.Should().Be(HttpStatusCode.OK);
        app.Provider.Refreshes.Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_refused_refresh_expires_the_cookie_and_the_request_gets_401(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        app.Provider.AccessTokenLifetime = TimeSpan.FromSeconds(30);
        await browser.SignInAsync("ada");

        // The provider revokes the refresh token, for example after a password change elsewhere.
        await app.Provider.RevokeAsync(app.Provider.Issued.Last(), BffSignOutScope.ThisSession, Cancellation);

        var response = await browser.SendAsync(HttpMethod.Get, "/me", csrf: true);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"session_not_found"}""");
        browser.Cookies.Should().NotContainKey("bff-session");
        app.Store?.Sessions.Should().BeEmpty();
    }
}
