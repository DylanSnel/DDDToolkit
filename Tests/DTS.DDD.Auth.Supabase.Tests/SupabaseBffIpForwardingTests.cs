using System.Net;
using System.Net.Http.Json;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.Auth.Supabase.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Auth.Supabase.Tests;

/// <summary>
/// <see cref="SupabaseBffOptions.IpForwardingSecretKey"/> against <see cref="StubAuthServer"/>: which calls carry the
/// secret key in <c>apikey</c> and the IP address of the browser in <c>Sb-Forwarded-For</c>.
/// </summary>
public sealed class SupabaseBffIpForwardingTests
{
    private const string Publishable = "sb_publishable_harbor";

    private const string Secret = "sb_secret_harbor";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static void Forwarding(SupabaseBffOptions options)
    {
        options.PublishableKey = Publishable;
        options.IpForwardingSecretKey = Secret;
    }

    private static Task<BffApplication> StartAsync(StubAuthServer auth, Action<SupabaseBffOptions>? configure = null)
        => BffApplication.StartAsync(StubAuthServer.Project, auth, Cancellation, configure ?? Forwarding);

    private static IBffTokenProvider Provider(StubAuthServer auth, HttpContext? browser)
    {
        var services = new ServiceCollection();
        services.AddSupabaseBff(StubAuthServer.Project, Forwarding);
        services.AddHttpClient(SupabaseBffOptions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => auth);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = browser });
        return services.BuildServiceProvider().GetRequiredService<IBffTokenProvider>();
    }

    [Fact]
    public async Task A_password_sign_in_sends_the_secret_key_and_the_ip_of_the_browser_without_an_authorization_header()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = "ada@harbor.example", password = "x" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        auth.Request.Headers["apikey"].Should().Be(Secret);
        auth.Request.Headers["Sb-Forwarded-For"].Should().Be("127.0.0.1");
        auth.Request.Headers.Should().NotContainKey("Authorization");
    }

    [Theory]
    [InlineData("/bff/sign-up", "/auth/v1/signup")]
    [InlineData("/bff/recover", "/auth/v1/recover")]
    [InlineData("/bff/passkey/options", "/auth/v1/passkeys/authentication/options")]
    public async Task A_call_for_a_browser_without_a_session_sends_the_secret_key_and_the_ip(string endpoint, string path)
    {
        var auth = new StubAuthServer().Answers(200, "{}");
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync(endpoint, new { email = "leo@harbor.example", password = "Leo-password-1" }, Cancellation);

        auth.Request.Uri.AbsolutePath.Should().Be(path);
        auth.Request.Headers["apikey"].Should().Be(Secret);
        auth.Request.Headers["Sb-Forwarded-For"].Should().Be("127.0.0.1");
        auth.Request.Headers.Should().NotContainKey("Authorization");
    }

    [Fact]
    public async Task A_call_with_the_access_token_of_a_session_keeps_the_token_next_to_the_secret_key()
    {
        var auth = new StubAuthServer().Answers(200, "[]");
        await using var app = await StartAsync(auth);
        app.SignIn.AccessToken = "access-of-ada";

        using var answer = await app.Client.GetAsync("/bff/passkeys", Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.OK);
        auth.Request.Headers["Authorization"].Should().Be("Bearer access-of-ada");
        auth.Request.Headers["apikey"].Should().Be(Secret);
        auth.Request.Headers["Sb-Forwarded-For"].Should().Be("127.0.0.1");
    }

    [Fact]
    public async Task A_refresh_for_a_browser_sends_the_ip_in_its_ipv4_form()
    {
        var browser = new DefaultHttpContext();
        browser.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:203.0.113.7");
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());

        await Provider(auth, browser).RefreshAsync("refresh-1", Cancellation);

        auth.Request.Headers["apikey"].Should().Be(Secret);
        auth.Request.Headers["Sb-Forwarded-For"].Should().Be("203.0.113.7");
    }

    [Fact]
    public async Task A_refresh_outside_a_request_sends_the_publishable_key_and_no_ip()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());

        await Provider(auth, browser: null).RefreshAsync("refresh-1", Cancellation);

        auth.Request.Headers["apikey"].Should().Be(Publishable);
        auth.Request.Headers.Should().NotContainKey("Sb-Forwarded-For");
    }

    [Fact]
    public async Task A_request_without_a_remote_address_sends_the_publishable_key_and_no_ip()
    {
        var browser = new DefaultHttpContext();
        browser.Connection.RemoteIpAddress = null;
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());

        await Provider(auth, browser).RefreshAsync("refresh-1", Cancellation);

        auth.Request.Headers["apikey"].Should().Be(Publishable);
        auth.Request.Headers.Should().NotContainKey("Sb-Forwarded-For");
    }

    [Fact]
    public async Task Without_the_secret_key_no_call_sends_sb_forwarded_for()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth, options => options.PublishableKey = Publishable);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = "ada@harbor.example", password = "x" }, Cancellation);

        auth.Request.Headers["apikey"].Should().Be(Publishable);
        auth.Request.Headers.Should().NotContainKey("Sb-Forwarded-For");
    }

    [Fact]
    public async Task The_client_ip_header_and_ip_forwarding_both_carry_the_address()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth, options =>
        {
            Forwarding(options);
            options.ClientIpHeader = "X-Client-IP";
        });

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = "ada@harbor.example", password = "x" }, Cancellation);

        auth.Request.Headers["Sb-Forwarded-For"].Should().Be("127.0.0.1");
        auth.Request.Headers["X-Client-IP"].Should().Be("127.0.0.1");
    }

    [Theory]
    [InlineData(Publishable, "sb_publishable_other", null, "*no secret key*")]
    [InlineData(Publishable, "eyJhbGciOiJIUzI1NiJ9.e30.service-role", null, "*no secret key*")]
    [InlineData(Publishable, "sb_secret_with space", null, "*cannot carry*")]
    [InlineData(null, Secret, null, "*needs PublishableKey*")]
    [InlineData(Publishable, Secret, "sb-forwarded-for", "*Leave ClientIpHeader empty*")]
    public void Unsafe_ip_forwarding_settings_fail_at_start_up(string? publishable, string secret, string? header, string message)
    {
        var act = () => new ServiceCollection().AddSupabaseBff(StubAuthServer.Project, options =>
        {
            options.PublishableKey = publishable;
            options.IpForwardingSecretKey = secret;
            options.ClientIpHeader = header;
        });

        act.Should().Throw<ArgumentException>().WithMessage(message);
    }

    [Fact]
    public void A_secret_key_as_publishable_key_still_fails_at_start_up()
    {
        var act = () => new ServiceCollection().AddSupabaseBff(StubAuthServer.Project, options =>
        {
            options.PublishableKey = Secret;
            options.IpForwardingSecretKey = Secret;
        });

        act.Should().Throw<ArgumentException>().WithMessage("*PublishableKey holds a secret key*");
    }

    [Fact]
    public void The_option_is_marked_secret()
        => typeof(SupabaseBffOptions).GetProperty(nameof(SupabaseBffOptions.IpForwardingSecretKey))!
            .GetCustomAttributes(typeof(DTS.DDD.Abstractions.Attributes.SecretAttribute), inherit: false)
            .Should().ContainSingle();
}
