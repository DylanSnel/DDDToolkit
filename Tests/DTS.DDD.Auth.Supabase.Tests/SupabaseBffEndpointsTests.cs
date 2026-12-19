using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.Tests.Infrastructure;
using FluentAssertions;

namespace DTS.DDD.Auth.Supabase.Tests;

/// <summary>
/// The endpoints of <c>MapSupabaseBff</c> against <see cref="StubAuthServer"/>, with <see cref="FakeBffSignIn"/>
/// in place of the session part of the BFF.
/// </summary>
public sealed class SupabaseBffEndpointsTests
{
    private static readonly Guid Passkey = Guid.Parse("4b1c9f0e-7f5e-4c41-9d2a-2f7f3b1f8a10");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static Task<BffApplication> StartAsync(StubAuthServer auth, Action<DTS.DDD.Auth.Supabase.AspNetCore.SupabaseBffOptions>? configure = null, Action<BffOptions>? bff = null)
        => BffApplication.StartAsync(StubAuthServer.Project, auth, Cancellation, configure, bff);

    [Fact]
    public async Task A_password_sign_in_starts_a_session_and_returns_no_token()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session("access-of-ada", "refresh-of-ada"));
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = "ada@harbor.example", password = "Ada-password-1" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().BeEmpty();
        app.SignIn.SignedIn.Should().ContainSingle().Which.Should().Match<BffTokens>(tokens => tokens.AccessToken == "access-of-ada" && tokens.RefreshToken == "refresh-of-ada");

        auth.Request.Uri.PathAndQuery.Should().Be("/auth/v1/token?grant_type=password");
        auth.Request.Members.Should().BeEquivalentTo("email", "password");
        auth.Request.Json.GetProperty("password").GetString().Should().Be("Ada-password-1");
    }

    [Fact]
    public async Task A_refused_sign_in_returns_the_code_and_status_of_auth_without_the_message()
    {
        var auth = new StubAuthServer().Answers(400, AuthAnswers.NewerRefusal("invalid_credentials", "Invalid login credentials"));
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = "ada@harbor.example", password = "wrong" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"invalid_credentials"}""");
        app.SignIn.SignedIn.Should().BeEmpty();
    }

    [Fact]
    public async Task A_refusal_in_the_initial_shape_of_auth_returns_its_error_code()
    {
        var auth = new StubAuthServer().Answers(429, AuthAnswers.Refusal(429, "over_request_rate_limit", "Request rate limit reached"));
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-in/password", new { email = "ada@harbor.example", password = "x" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"over_request_rate_limit"}""");
    }

    [Fact]
    public async Task A_sign_up_with_a_weak_password_returns_weak_password_with_the_reasons()
    {
        var auth = new StubAuthServer().Answers(422, """{"code":"weak_password","message":"Password should be at least 12 characters.","weak_password":{"reasons":["length"]}}""");
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-up", new { email = "leo@harbor.example", password = "short" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"weak_password","reasons":["length"]}""");
    }

    [Fact]
    public async Task A_sign_up_that_waits_for_the_confirmation_mail_returns_202_and_starts_no_session()
    {
        var auth = new StubAuthServer().Answers(200, AuthAnswers.User(Guid.NewGuid(), "leo@harbor.example"));
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-up", new { email = "leo@harbor.example", password = "Leo-password-12", data = new { name = "Leo" } }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.Accepted);
        app.SignIn.SignedIn.Should().BeEmpty();
        auth.Request.Uri.PathAndQuery.Should().Be("/auth/v1/signup");
        auth.Request.Json.GetProperty("data").GetProperty("name").GetString().Should().Be("Leo");
    }

    [Fact]
    public async Task A_sign_up_with_auto_confirm_starts_a_session()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/sign-up", new { email = "leo@harbor.example", password = "Leo-password-12" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        app.SignIn.SignedIn.Should().ContainSingle();
    }

    [Fact]
    public async Task A_passkey_sign_in_passes_the_options_of_auth_and_signs_in_with_the_assertion()
    {
        const string Options = """{"challenge_id":"c-1","options":{"challenge":"abc","rpId":"harbor.example"},"expires_at":1800000000}""";
        var auth = new StubAuthServer().Answers(200, Options).Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth);

        using var options = await app.Client.PostAsync("/bff/passkey/options", null, Cancellation);
        options.StatusCode.Should().Be(HttpStatusCode.OK);
        (await options.Content.ReadAsStringAsync(Cancellation)).Should().Be(Options);

        using var verify = await app.Client.PostAsJsonAsync("/bff/passkey/verify", new { challenge_id = "c-1", credential = new { id = "cred", type = "public-key" }, extra = "dropped" }, Cancellation);

        verify.StatusCode.Should().Be(HttpStatusCode.NoContent);
        app.SignIn.SignedIn.Should().ContainSingle();
        auth.Requests.Select(request => request.Uri.PathAndQuery).Should().Equal("/auth/v1/passkeys/authentication/options", "/auth/v1/passkeys/authentication/verify");
        auth.Requests[1].Members.Should().BeEquivalentTo("challenge_id", "credential");
        auth.Requests[1].Json.GetProperty("credential").GetProperty("id").GetString().Should().Be("cred");
    }

    [Fact]
    public async Task A_confirm_link_verifies_the_token_hash_signs_in_and_redirects_to_next()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.GetAsync("/bff/confirm?token_hash=hash-1&type=recovery&next=%2Faccount%2Fpassword", Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.Redirect);
        answer.Headers.Location!.OriginalString.Should().Be("/account/password");
        app.SignIn.SignedIn.Should().ContainSingle();
        auth.Request.Uri.PathAndQuery.Should().Be("/auth/v1/verify");
        auth.Request.Json.GetProperty("token_hash").GetString().Should().Be("hash-1");
        auth.Request.Json.GetProperty("type").GetString().Should().Be("recovery");
    }

    [Theory]
    [InlineData("//evil.example")]
    [InlineData("https://evil.example")]
    [InlineData("/\\evil.example")]
    public async Task A_confirm_link_with_a_foreign_next_redirects_to_the_return_path(string next)
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth, options => options.ReturnPath = "/welcome");

        using var answer = await app.Client.GetAsync("/bff/confirm?token_hash=hash-1&type=signup&next=" + Uri.EscapeDataString(next), Cancellation);

        answer.Headers.Location!.OriginalString.Should().Be("/welcome");
    }

    [Fact]
    public async Task A_refused_confirm_link_redirects_with_the_error_code_and_starts_no_session()
    {
        var auth = new StubAuthServer().Answers(403, AuthAnswers.NewerRefusal("otp_expired", "Email link is invalid or has expired"));
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.GetAsync("/bff/confirm?token_hash=old&type=signup&next=%2Fsign-in%3Fstep%3D2", Cancellation);

        answer.Headers.Location!.OriginalString.Should().Be("/sign-in?step=2&error=otp_expired");
        app.SignIn.SignedIn.Should().BeEmpty();
    }

    [Fact]
    public async Task A_confirm_link_with_an_unknown_type_calls_no_auth()
    {
        var auth = new StubAuthServer();
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.GetAsync("/bff/confirm?token_hash=x&type=sms", Cancellation);

        answer.Headers.Location!.OriginalString.Should().Be("/?error=validation_failed");
        auth.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task The_first_link_of_an_email_change_redirects_without_a_session()
    {
        var auth = new StubAuthServer().Answers(200, """{"msg":"Confirmation link accepted. Please proceed to confirm link sent to the other email","code":"200"}""");
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.GetAsync("/bff/confirm?token_hash=x&type=email_change", Cancellation);

        answer.Headers.Location!.OriginalString.Should().Be("/");
        app.SignIn.SignedIn.Should().BeEmpty();
    }

    [Fact]
    public async Task A_password_change_sends_the_current_password_with_the_access_token()
    {
        var auth = new StubAuthServer().Answers(200, AuthAnswers.User(Guid.NewGuid(), "ada@harbor.example"));
        await using var app = await StartAsync(auth);
        app.SignIn.AccessToken = "access-of-ada";

        using var answer = await app.Client.PostAsJsonAsync("/bff/password", new { password = "New-password-12", current_password = "Old-password-12" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        auth.Request.Method.Should().Be(HttpMethod.Put);
        auth.Request.Uri.PathAndQuery.Should().Be("/auth/v1/user");
        auth.Request.Headers["Authorization"].Should().Be("Bearer access-of-ada");
        auth.Request.Json.GetProperty("current_password").GetString().Should().Be("Old-password-12");
        auth.Request.Members.Should().BeEquivalentTo("password", "current_password");
    }

    [Fact]
    public async Task A_password_change_without_the_current_password_returns_the_refusal_of_auth()
    {
        var auth = new StubAuthServer().Answers(400, AuthAnswers.NewerRefusal("current_password_required", "Current password required when setting new password."));
        await using var app = await StartAsync(auth);
        app.SignIn.AccessToken = "access-of-ada";

        using var answer = await app.Client.PostAsJsonAsync("/bff/password", new { password = "New-password-12" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"current_password_required"}""");
        auth.Request.Members.Should().BeEquivalentTo("password");
    }

    [Theory]
    [InlineData("GET", "/bff/passkeys")]
    [InlineData("POST", "/bff/passkeys/options")]
    [InlineData("POST", "/bff/password")]
    [InlineData("DELETE", "/bff/passkeys/4b1c9f0e-7f5e-4c41-9d2a-2f7f3b1f8a10")]
    public async Task Without_a_session_the_endpoints_for_the_signed_in_person_return_401(string method, string path)
    {
        var auth = new StubAuthServer();
        await using var app = await StartAsync(auth);

        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { password = "x" }) };
        using var answer = await app.Client.SendAsync(request, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"session_not_found"}""");
        auth.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task The_passkeys_of_the_signed_in_person_are_listed_registered_renamed_and_deleted()
    {
        const string List = """[{"id":"4b1c9f0e-7f5e-4c41-9d2a-2f7f3b1f8a10","friendly_name":"Ada's laptop","created_at":"2026-12-01T10:00:00Z"}]""";
        const string Options = """{"challenge_id":"c-2","options":{"challenge":"def"},"expires_at":1800000000}""";
        const string Registered = """{"id":"4b1c9f0e-7f5e-4c41-9d2a-2f7f3b1f8a10","created_at":"2026-12-18T09:00:00Z"}""";
        var auth = new StubAuthServer()
            .Answers(200, List)
            .Answers(200, Options)
            .Answers(200, Registered)
            .Answers(200, """{"id":"4b1c9f0e-7f5e-4c41-9d2a-2f7f3b1f8a10","friendly_name":"Work laptop","created_at":"2026-12-18T09:00:00Z"}""")
            .Answers(204, "", "application/json");
        await using var app = await StartAsync(auth);
        app.SignIn.AccessToken = "access-of-ada";

        (await app.Client.GetStringAsync("/bff/passkeys", Cancellation)).Should().Be(List);

        using (var options = await app.Client.PostAsync("/bff/passkeys/options", null, Cancellation))
        {
            (await options.Content.ReadAsStringAsync(Cancellation)).Should().Be(Options);
        }

        using (var verify = await app.Client.PostAsJsonAsync("/bff/passkeys/verify", new { challenge_id = "c-2", credential = new { id = "cred" } }, Cancellation))
        {
            verify.StatusCode.Should().Be(HttpStatusCode.OK);
            (await verify.Content.ReadAsStringAsync(Cancellation)).Should().Be(Registered);
        }

        using (var rename = await app.Client.PatchAsJsonAsync($"/bff/passkeys/{Passkey}", new { friendly_name = "Work laptop" }, Cancellation))
        {
            rename.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using (var delete = await app.Client.DeleteAsync($"/bff/passkeys/{Passkey}", Cancellation))
        {
            delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        auth.Requests.Select(request => $"{request.Method} {request.Uri.PathAndQuery}").Should().Equal(
            "GET /auth/v1/passkeys",
            "POST /auth/v1/passkeys/registration/options",
            "POST /auth/v1/passkeys/registration/verify",
            $"PATCH /auth/v1/passkeys/{Passkey}",
            $"DELETE /auth/v1/passkeys/{Passkey}");
        auth.Requests.Should().AllSatisfy(request => request.Headers["Authorization"].Should().Be("Bearer access-of-ada"));
        auth.Requests[3].Json.GetProperty("friendly_name").GetString().Should().Be("Work laptop");
    }

    [Fact]
    public async Task A_passkey_id_that_is_no_guid_reaches_no_auth()
    {
        var auth = new StubAuthServer();
        await using var app = await StartAsync(auth);
        app.SignIn.AccessToken = "access-of-ada";

        using var answer = await app.Client.DeleteAsync("/bff/passkeys/..%2Fuser", Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.NotFound);
        auth.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task An_answer_of_auth_with_a_token_never_reaches_the_browser()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session("leaked-access", "leaked-refresh"));
        await using var app = await StartAsync(auth);
        app.SignIn.AccessToken = "access-of-ada";

        using var answer = await app.Client.GetAsync("/bff/passkeys", Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().NotContain("leaked");
    }

    [Fact]
    public async Task The_endpoints_follow_the_base_path_and_send_the_ip_of_the_browser()
    {
        var auth = new StubAuthServer().Answers(200, SupabaseBffTokenProviderTests.Session());
        await using var app = await StartAsync(auth, options => options.ClientIpHeader = "X-Client-IP", bff => bff.BasePath = "/auth-bff");

        using var answer = await app.Client.PostAsJsonAsync("/auth-bff/sign-in/password", new { email = "ada@harbor.example", password = "x" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        auth.Request.Headers["X-Client-IP"].Should().Be("127.0.0.1");
    }

    [Fact]
    public async Task A_recover_call_sends_the_address_with_a_redirect_to_confirm_and_the_ip_of_the_browser()
    {
        var auth = new StubAuthServer().Answers(200, "{}");
        await using var app = await StartAsync(auth, options => options.ClientIpHeader = "X-Client-IP");

        using var answer = await app.Client.PostAsJsonAsync("/bff/recover", new { email = " leo@harbor.example " }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().BeEmpty();
        auth.Request.Uri.AbsolutePath.Should().Be("/auth/v1/recover");
        System.Web.HttpUtility.ParseQueryString(auth.Request.Uri.Query)["redirect_to"].Should().Be(app.Client.BaseAddress!.GetLeftPart(UriPartial.Authority) + "/bff/confirm");
        auth.Request.Members.Should().BeEquivalentTo("email");
        auth.Request.Json.GetProperty("email").GetString().Should().Be("leo@harbor.example");
        auth.Request.Headers["X-Client-IP"].Should().Be("127.0.0.1");
        app.SignIn.SignedIn.Should().BeEmpty();
    }

    [Theory]
    [InlineData(200, "{}")]
    [InlineData(400, """{"code":"validation_failed","message":"Unable to validate email address"}""")]
    [InlineData(404, """{"code":"user_not_found","message":"User not found"}""")]
    [InlineData(429, """{"code":"over_email_send_rate_limit","message":"For security purposes, you can only request this after 60 seconds."}""")]
    [InlineData(500, """{"code":"unexpected_failure","message":"Error sending recovery email"}""")]
    public async Task A_recover_call_returns_202_whatever_auth_answers(int status, string body)
    {
        var auth = new StubAuthServer().Answers(status, body);
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/recover", new { email = "rhea@harbor.example" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_recover_call_returns_202_when_auth_cannot_be_reached()
    {
        var auth = new StubAuthServer().Fails(new HttpRequestException("Connection refused"));
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/recover", new { email = "rhea@harbor.example" }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task A_recover_call_without_an_address_returns_400_and_calls_no_auth()
    {
        var auth = new StubAuthServer();
        await using var app = await StartAsync(auth);

        using var answer = await app.Client.PostAsJsonAsync("/bff/recover", new { email = " " }, Cancellation);

        answer.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await answer.Content.ReadAsStringAsync(Cancellation)).Should().Be("""{"code":"validation_failed"}""");
        auth.Requests.Should().BeEmpty();
    }
}
