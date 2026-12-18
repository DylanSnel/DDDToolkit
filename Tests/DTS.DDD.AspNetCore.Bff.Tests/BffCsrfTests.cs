using System.Net;
using DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;

namespace DTS.DDD.AspNetCore.Bff.Tests;

/// <summary>The CSRF header check and the Origin check, on requests and on the websocket handshake.</summary>
public sealed class BffCsrfTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cookie_request_without_the_csrf_header_returns_403(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        (await browser.SendAsync(HttpMethod.Get, "/me")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await browser.SendAsync(HttpMethod.Post, "/me", origin: BffApplication.WebOrigin)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await browser.SendAsync(HttpMethod.Post, "/bff/sign-out")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("null")]
    [InlineData("https://harbor.has.example.test.evil.example")]
    public async Task A_cookie_request_from_a_foreign_origin_returns_403(string origin)
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        (await browser.SendAsync(HttpMethod.Post, "/me", csrf: true, origin: origin)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_origin_that_IsAllowedOrigin_accepts_passes()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation, bff => bff.IsAllowedOrigin = origin => origin.EndsWith(".has.example.test", StringComparison.Ordinal));
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        (await browser.SendAsync(HttpMethod.Post, "/me", csrf: true, origin: "https://south-bay.has.example.test")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_post_to_the_base_path_without_a_cookie_needs_the_header_and_an_allowed_origin()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();

        (await browser.SendAsync(HttpMethod.Post, "/bff/sign-out")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await browser.SendAsync(HttpMethod.Post, "/bff/sign-out", csrf: true)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "a request without the cookie must carry an Origin");
        (await browser.SendAsync(HttpMethod.Post, "/bff/sign-out", csrf: true, origin: "https://evil.example")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await browser.SendAsync(HttpMethod.Post, "/bff/sign-out", csrf: true, origin: BffApplication.WebOrigin)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task A_post_to_the_base_path_with_the_cookie_passes_without_an_origin()
    {
        await using var app = await BffApplication.StartAsync(withStore: true, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        (await browser.SendAsync(HttpMethod.Post, "/bff/sign-out", csrf: true)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_websocket_handshake_from_a_foreign_origin_returns_403(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        (await browser.OpenWebSocketAsync("https://evil.example")).Status.Should().Be(HttpStatusCode.Forbidden);
        (await browser.OpenWebSocketAsync(origin: null)).Status.Should().Be(HttpStatusCode.Forbidden, "a handshake with the cookie must carry an Origin");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_websocket_handshake_from_the_web_origin_keeps_the_session_on_the_connection(bool withStore)
    {
        await using var app = await BffApplication.StartAsync(withStore, Cancellation);
        using var browser = app.NewBrowser();
        await browser.SignInAsync("ada");

        var (status, message) = await browser.OpenWebSocketAsync(BffApplication.WebOrigin);

        status.Should().Be(HttpStatusCode.SwitchingProtocols);
        message.Should().Be("ada");
    }
}
