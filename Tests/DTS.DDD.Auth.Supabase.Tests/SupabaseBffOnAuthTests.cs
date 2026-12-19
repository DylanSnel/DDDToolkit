using System.Net;
using System.Net.Http.Json;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.Auth.Supabase.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DTS.DDD.Auth.Supabase.Tests;

/// <summary>
/// The Supabase part of the BFF against the Auth server of <see cref="SupabaseAuthStack"/>. The tests skip
/// without Docker, as the other tests of the stack do.
/// </summary>
public sealed class SupabaseBffOnAuthTests(SupabaseAuthStack stack)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ada_signs_in_with_a_password_refreshes_and_her_sign_out_revokes_the_refresh_token()
    {
        var auth = await stack.AuthAsync(Cancellation);
        using var admin = auth.Admin();
        var address = $"ada-{Guid.NewGuid():N}@harbor.example";
        var password = "Ada-" + Guid.NewGuid().ToString("N");
        var ada = await admin.CreateUserAsync(new SupabaseNewUser(address, Password: password, EmailConfirmed: true), Cancellation);
        await using var app = await BffApplication.StartAsync(auth.Project, auth: null, Cancellation, options => options.ClientIpHeader = "X-Client-IP");

        using (var wrong = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = address, password = "wrong" }, Cancellation))
        {
            wrong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await wrong.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"invalid_credentials"}""");
        }

        using (var signIn = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = address, password }, Cancellation))
        {
            signIn.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var first = app.SignIn.SignedIn.Should().ContainSingle().Subject;
        new JsonWebToken(first.AccessToken).Subject.Should().Be(ada.Id.ToString());
        first.ExpiresAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddHours(1), TimeSpan.FromMinutes(1));

        var provider = app.Services.GetRequiredService<IBffTokenProvider>();
        var refreshed = await provider.RefreshAsync(first.RefreshToken, Cancellation);
        refreshed.RefreshToken.Should().NotBe(first.RefreshToken);
        new JsonWebToken(refreshed.AccessToken).Subject.Should().Be(ada.Id.ToString());

        await provider.RevokeAsync(refreshed, BffSignOutScope.ThisSession, Cancellation);

        var afterSignOut = () => provider.RefreshAsync(refreshed.RefreshToken, Cancellation);
        (await afterSignOut.Should().ThrowAsync<BffTokenRefusedException>()).Which.InnerException.Should().BeOfType<SupabaseAuthException>().Which.Status.Should().Be(400);
    }

    [Fact]
    public async Task Rhea_signs_in_through_a_host_the_bearer_scheme_sees_her_and_her_sign_out_ends_the_refresh_token()
    {
        var auth = await stack.AuthAsync(Cancellation);
        using var admin = auth.Admin();
        var address = $"rhea-{Guid.NewGuid():N}@harbor.example";
        var password = "Rhea-" + Guid.NewGuid().ToString("N");
        var rhea = await admin.CreateUserAsync(new SupabaseNewUser(address, Password: password, EmailConfirmed: true), Cancellation);

        // RefreshBefore is longer than the lifetime of a token of Auth (one hour), so every request refreshes.
        await using var host = await BffHost.StartAsync(auth.Project, auth: null, Cancellation, bff => bff.RefreshBefore = TimeSpan.FromHours(2));

        using (var signIn = await host.SendAsync(HttpMethod.Post, "/bff/sign-in/password", JsonContent.Create(new { email = address, password })))
        {
            signIn.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var signedIn = host.Store.Sessions.Should().ContainSingle().Subject.Tokens.RefreshToken;

        using (var graphql = await host.SendAsync(HttpMethod.Post, "/graphql"))
        {
            graphql.StatusCode.Should().Be(HttpStatusCode.OK);
            (await graphql.Content.ReadAsStringAsync(Cancellation)).Should().Be(rhea.Id.ToString());
        }

        var refreshed = host.Store.Sessions.Should().ContainSingle().Subject.Tokens.RefreshToken;
        refreshed.Should().NotBe(signedIn);

        using (var signOut = await host.SendAsync(HttpMethod.Post, "/bff/sign-out"))
        {
            signOut.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        host.Store.Sessions.Should().BeEmpty();
        var provider = host.Services.GetRequiredService<IBffTokenProvider>();
        var afterSignOut = () => provider.RefreshAsync(refreshed, Cancellation);
        await afterSignOut.Should().ThrowAsync<BffTokenRefusedException>();
    }

    [Fact]
    public async Task Leo_opens_a_recovery_link_is_signed_in_and_sets_a_new_password()
    {
        var auth = await stack.AuthAsync(Cancellation);
        using var admin = auth.Admin();
        var address = $"leo-{Guid.NewGuid():N}@harbor.example";
        var leo = await admin.CreateUserAsync(new SupabaseNewUser(address, Password: "Leo-" + Guid.NewGuid().ToString("N"), EmailConfirmed: true), Cancellation);
        await using var app = await BffApplication.StartAsync(auth.Project, auth: null, Cancellation);

        var hash = await auth.TokenHashAsync("recovery", address, Cancellation);
        using (var link = await app.Client.GetAsync($"/bff/confirm?token_hash={Uri.EscapeDataString(hash)}&type=recovery&next=%2Faccount%2Fpassword", Cancellation))
        {
            link.StatusCode.Should().Be(HttpStatusCode.Redirect);
            link.Headers.Location!.OriginalString.Should().Be("/account/password");
        }

        var session = app.SignIn.SignedIn.Should().ContainSingle().Subject;
        new JsonWebToken(session.AccessToken).Subject.Should().Be(leo.Id.ToString());

        // A recovery session sets a password without the current one.
        app.SignIn.AccessToken = session.AccessToken;
        var newPassword = "Leo-new-" + Guid.NewGuid().ToString("N");
        using (var change = await app.Client.PostAsJsonAsync("/bff/password", new { password = newPassword }, Cancellation))
        {
            change.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        (await auth.SignInAsync(address, newPassword, Cancellation)).Should().Be(leo.Id);

        // The link works once.
        using var again = await app.Client.GetAsync($"/bff/confirm?token_hash={Uri.EscapeDataString(hash)}&type=recovery&next=%2Faccount%2Fpassword", Cancellation);
        again.Headers.Location!.OriginalString.Should().StartWith("/account/password?error=");
        app.SignIn.SignedIn.Should().ContainSingle();
    }

    [Fact]
    public async Task Tove_asks_for_a_reset_link_and_an_unknown_address_gets_the_same_answer()
    {
        var auth = await stack.AuthAsync(Cancellation);
        using var admin = auth.Admin();
        var address = $"tove-{Guid.NewGuid():N}@harbor.example";
        var unknown = $"nobody-{Guid.NewGuid():N}@harbor.example";
        await admin.CreateUserAsync(new SupabaseNewUser(address, Password: "Tove-" + Guid.NewGuid().ToString("N"), EmailConfirmed: true), Cancellation);
        await using var app = await BffApplication.StartAsync(auth.Project, auth: null, Cancellation, options => options.ClientIpHeader = "X-Client-IP");

        using var known = await app.Client.PostAsJsonAsync("/bff/recover", new { email = address }, Cancellation);
        using var other = await app.Client.PostAsJsonAsync("/bff/recover", new { email = unknown }, Cancellation);

        known.StatusCode.Should().Be(HttpStatusCode.Accepted);
        other.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await known.Content.ReadAsStringAsync(Cancellation)).Should().Be(await other.Content.ReadAsStringAsync(Cancellation));

        // The default template of Auth links to its /verify, which redirects to redirect_to: the confirm endpoint.
        var mail = (await auth.Mail.SentToAsync(address, atLeast: 1, Cancellation)).Should().ContainSingle().Subject;
        Uri.UnescapeDataString(mail.Text).Should().Contain(app.Client.BaseAddress!.GetLeftPart(UriPartial.Authority) + "/bff/confirm");
        (await auth.Mail.SentToAsync(unknown, atLeast: 0, Cancellation)).Should().BeEmpty();
    }

    [Fact]
    public async Task The_session_endpoint_returns_the_email_and_the_sign_in_methods_of_the_access_token()
    {
        var auth = await stack.AuthAsync(Cancellation);
        using var admin = auth.Admin();
        var address = $"ada-{Guid.NewGuid():N}@harbor.example";
        var password = "Ada-" + Guid.NewGuid().ToString("N");
        var ada = await admin.CreateUserAsync(new SupabaseNewUser(address, Password: password, EmailConfirmed: true), Cancellation);
        await using var host = await BffHost.StartAsync(auth.Project, auth: null, Cancellation);

        using (var signIn = await host.SendAsync(HttpMethod.Post, "/bff/sign-in/password", JsonContent.Create(new { email = address, password })))
        {
            signIn.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        using var session = await host.SendAsync(HttpMethod.Get, "/bff/session", csrf: false);
        var state = await session.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Cancellation);

        state.GetProperty("signedIn").GetBoolean().Should().BeTrue();
        state.GetProperty("userId").GetString().Should().Be(ada.Id.ToString());
        state.GetProperty("email").GetString().Should().Be(address);
        state.GetProperty("signInMethods").EnumerateArray().Select(method => method.GetString()).Should().Equal("password");
    }

    [Fact]
    public async Task With_ip_forwarding_auth_records_the_ip_of_the_browser_for_the_sign_in_of_leo()
    {
        var auth = await stack.AuthAsync(Cancellation);
        using var admin = auth.Admin();
        var address = $"leo-{Guid.NewGuid():N}@harbor.example";
        var password = "Leo-" + Guid.NewGuid().ToString("N");
        var leo = await admin.CreateUserAsync(new SupabaseNewUser(address, Password: password, EmailConfirmed: true), Cancellation);

        // Auth in a container sees the calls of the BFF come from the Docker network, never from 127.0.0.1.
        await using (var plain = await BffApplication.StartAsync(auth.Project, auth: null, Cancellation, options => options.PublishableKey = "sb_publishable_harbor"))
        {
            using var signIn = await plain.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = address, password }, Cancellation);
            signIn.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        (await auth.SessionIpAddressesAsync(leo.Id, Cancellation)).Should().ContainSingle().Which.Should().NotBe("127.0.0.1");

        // Auth without a gateway reads no apikey. The stack covers what Auth does with Sb-Forwarded-For, and the
        // check of the secret key by the gateway of a hosted project stays outside it.
        await using (var forwarding = await BffApplication.StartAsync(auth.Project, auth: null, Cancellation, options =>
        {
            options.PublishableKey = "sb_publishable_harbor";
            options.IpForwardingSecretKey = "sb_secret_harbor";
        }))
        {
            using var signIn = await forwarding.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = address, password }, Cancellation);
            signIn.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        (await auth.SessionIpAddressesAsync(leo.Id, Cancellation)).Should().HaveCount(2).And.HaveElementAt(1, "127.0.0.1");
    }
}
