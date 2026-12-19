using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DTS.DDD.AspNetCore.Bff;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// The Supabase part of the BFF: the <see cref="IBffTokenProvider"/> for Supabase Auth and the sign-in endpoints
/// that only Supabase Auth has.
/// <code>
/// builder.Services.AddAuthentication().AddSupabaseJwtBearer(project);
/// builder.Services.AddSupabaseBff(project, options => options.PublishableKey = publishableKey);
/// builder.Services.AddBff(bff => bff.CookieDomain = ".has.example.com");   // optional, changes BffOptions
///
/// app.UseBff();
/// app.UseAuthentication();
/// app.MapSupabaseBff();
/// </code>
/// </summary>
public static partial class SupabaseBff
{
    private const string NoSession = "session_not_found";
    private const string Unexpected = "unexpected_failure";
    private const string ValidationFailed = "validation_failed";

    /// <summary>The <c>type</c> values that <c>GET {BasePath}/confirm</c> accepts, as the mail templates of Auth send them.</summary>
    private static readonly string[] ConfirmTypes = ["signup", "invite", "recovery", "email_change", "magiclink", "email"];

    /// <summary>
    /// Registers the BFF with <c>AddBff()</c> of <c>DTS.DDD.AspNetCore.Bff</c>, <see cref="IBffTokenProvider"/> for
    /// Supabase Auth, and the client that the endpoints of <see cref="MapSupabaseBff"/> call Auth with. To change
    /// <see cref="BffOptions"/>, such as the origins or the cookie domain, the host also calls
    /// <c>AddBff(bff => ...)</c>, before or after this method.
    /// </summary>
    /// <param name="services">The services of the host.</param>
    /// <param name="supabase">The project. The BFF calls Auth at <see cref="SupabaseAuthOptions.AuthUrl"/>, or at <c>{ProjectUrl}/auth/v1</c>.</param>
    /// <param name="configure">Sets the publishable key, the client IP header, the secret key for IP forwarding and the return path.</param>
    /// <exception cref="ArgumentException">
    /// The Auth address is no absolute http or https URL, or plain http to another machine without
    /// <see cref="SupabaseAuthOptions.AllowPlainHttp"/>. Or the publishable key is a secret key, the key for IP
    /// forwarding is no secret key or has no publishable key next to it, the header name is no valid header name, or
    /// the return path is no local path.
    /// </exception>
    public static IServiceCollection AddSupabaseBff(this IServiceCollection services, SupabaseAuthOptions supabase, Action<SupabaseBffOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(supabase);

        var options = new SupabaseBffOptions();
        configure?.Invoke(options);
        var settings = SettingsOf(supabase, options.Copy());

        services.AddBff();
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.Replace(ServiceDescriptor.Singleton(settings));

        // No redirects: the apikey header and a refresh token in the body must reach Auth and nothing else.
        services.AddHttpClient(SupabaseBffOptions.HttpClientName, client => client.Timeout = options.Timeout)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            });

        services.TryAddSingleton<SupabaseAuthClient>();
        services.Replace(ServiceDescriptor.Singleton<IBffTokenProvider, SupabaseBffTokenProvider>());
        return services;
    }

    /// <summary>
    /// Maps the endpoints of <c>MapBff()</c> and the endpoints that only Supabase Auth has, below
    /// <see cref="BffOptions.BasePath"/> (default <c>/bff</c>). The host does not call <c>MapBff()</c> as well.
    /// <list type="table">
    /// <listheader><term>Endpoint</term><description>Call to Auth</description></listheader>
    /// <item><term><c>POST /sign-in/password</c></term><description><c>POST /token?grant_type=password</c>, then <see cref="IBffSignIn.SignInAsync"/>.</description></item>
    /// <item><term><c>POST /sign-up</c></term><description><c>POST /signup</c>. Signs in when Auth returns a session (auto-confirm), otherwise returns 202.</description></item>
    /// <item><term><c>POST /passkey/options</c></term><description><c>POST /passkeys/authentication/options</c>. Returns the answer of Auth.</description></item>
    /// <item><term><c>POST /passkey/verify</c></term><description><c>POST /passkeys/authentication/verify</c>, then <see cref="IBffSignIn.SignInAsync"/>.</description></item>
    /// <item><term><c>POST /recover</c></term><description><c>POST /recover?redirect_to={BasePath}/confirm</c>. Returns 202 whatever Auth answers.</description></item>
    /// <item><term><c>GET /confirm?token_hash=&amp;type=&amp;next=</c></term><description><c>POST /verify</c>, then <see cref="IBffSignIn.SignInAsync"/> and a redirect to <c>next</c>.</description></item>
    /// <item><term><c>POST /password</c></term><description><c>PUT /user</c> with <c>password</c> and <c>current_password</c>.</description></item>
    /// <item><term><c>GET /passkeys</c></term><description><c>GET /passkeys</c>.</description></item>
    /// <item><term><c>POST /passkeys/options</c></term><description><c>POST /passkeys/registration/options</c>.</description></item>
    /// <item><term><c>POST /passkeys/verify</c></term><description><c>POST /passkeys/registration/verify</c>.</description></item>
    /// <item><term><c>PATCH /passkeys/{id}</c></term><description><c>PATCH /passkeys/{id}</c> with <c>friendly_name</c>.</description></item>
    /// <item><term><c>DELETE /passkeys/{id}</c></term><description><c>DELETE /passkeys/{id}</c>.</description></item>
    /// </list>
    /// <para>
    /// A sign-in endpoint returns 204 and sets the session cookie through <see cref="IBffSignIn.SignInAsync"/>.
    /// No endpoint returns a token. When Auth refuses a call, the endpoint returns the status of Auth and
    /// <c>{ "code": "&lt;error code of Auth&gt;" }</c>, such as <c>invalid_credentials</c> or <c>weak_password</c>.
    /// A <c>weak_password</c> refusal also lists its <c>reasons</c>. The passkey management endpoints and
    /// <c>/password</c> call Auth with the access token of <see cref="IBffSignIn.AccessTokenAsync"/>, and return
    /// 401 with <c>session_not_found</c> without a session.
    /// </para>
    /// <para>
    /// The CSRF check and the Origin check of <c>UseBff()</c> cover these endpoints, because they lie below the
    /// base path. A sign-in throws <see cref="InvalidOperationException"/> when the request did not pass
    /// <c>UseBff()</c>.
    /// </para>
    /// <para>
    /// <paramref name="signInLimit"/> adds a rate limiter policy to the endpoints that call Auth without an access
    /// token of the caller: <c>POST /sign-in/password</c>, <c>POST /sign-up</c>, <c>POST /passkey/options</c>,
    /// <c>POST /passkey/verify</c>, <c>POST /recover</c>, <c>GET /confirm</c> and <c>GET /callback</c>. With
    /// <see cref="SupabaseBffOptions.IpForwardingSecretKey"/> these calls reach hosted Auth as <c>service_role</c>,
    /// and Auth checks no CAPTCHA. <c>GET /session</c>, <c>POST /sign-out</c>, <c>GET /sign-in</c>, <c>POST /password</c>
    /// and the passkey management endpoints get no policy. <c>GET /sign-in</c> calls no Auth, because the browser
    /// follows the redirect to Auth itself.
    /// </para>
    /// </summary>
    /// <param name="endpoints">The endpoints of the host.</param>
    /// <param name="signInLimit">
    /// The name of a rate limiter policy, such as a limit of the catalogue that <c>AddCatalogueLimit</c> adds.
    /// <c>null</c> (the default) adds no policy. The host registers the policy with <c>AddRateLimiter</c> and calls
    /// <c>UseRateLimiter()</c> after <c>UseAuthentication()</c>.
    /// </param>
    /// <exception cref="ArgumentException"><paramref name="signInLimit"/> is empty.</exception>
    public static RouteGroupBuilder MapSupabaseBff(this IEndpointRouteBuilder endpoints, string? signInLimit = null)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapBff(signInLimit);

        RouteHandlerBuilder[] signIn =
        [
            group.MapPost("/sign-in/password", SignInWithPasswordAsync),
            group.MapPost("/sign-up", SignUpAsync),
            group.MapPost("/passkey/options", PasskeySignInOptionsAsync),
            group.MapPost("/passkey/verify", PasskeySignInAsync),
            group.MapPost("/recover", RecoverAsync),
            group.MapGet("/confirm", ConfirmAsync),
        ];

        if (signInLimit is not null)
        {
            foreach (var endpoint in signIn)
            {
                endpoint.RequireRateLimiting(signInLimit);
            }
        }

        group.MapPost("/password", ChangePasswordAsync);
        group.MapGet("/passkeys", ListPasskeysAsync);
        group.MapPost("/passkeys/options", PasskeyRegistrationOptionsAsync);
        group.MapPost("/passkeys/verify", RegisterPasskeyAsync);
        group.MapPatch("/passkeys/{id:guid}", RenamePasskeyAsync);
        group.MapDelete("/passkeys/{id:guid}", DeletePasskeyAsync);

        return group;
    }

    private static async Task<IResult> SignInWithPasswordAsync(SupabasePasswordSignIn body, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn, TimeProvider time)
    {
        var answer = await auth.SendAsync(
            HttpMethod.Post,
            "token?grant_type=password",
            new JsonObject { ["email"] = body.Email ?? "", ["password"] = body.Password ?? "" },
            accessToken: null,
            context,
            context.RequestAborted).ConfigureAwait(false);

        return await SignInAsync(answer, context, signIn, time, StatusCodes.Status204NoContent).ConfigureAwait(false);
    }

    private static async Task<IResult> SignUpAsync(SupabaseSignUp body, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn, TimeProvider time)
    {
        var request = new JsonObject { ["email"] = body.Email ?? "", ["password"] = body.Password ?? "" };
        if (body.Data is { ValueKind: JsonValueKind.Object } data)
        {
            request["data"] = JsonNode.Parse(data.GetRawText());
        }

        var answer = await auth.SendAsync(HttpMethod.Post, "signup", request, accessToken: null, context, context.RequestAborted).ConfigureAwait(false);
        if (!answer.Succeeded)
        {
            return Refusal(answer);
        }

        // Without auto-confirm Auth returns the user and no session. The person confirms the address by mail first.
        return answer.Tokens(time.GetUtcNow()) is null
            ? HttpResults.StatusCode(StatusCodes.Status202Accepted)
            : await SignInAsync(answer, context, signIn, time, StatusCodes.Status204NoContent).ConfigureAwait(false);
    }

    private static async Task<IResult> PasskeySignInOptionsAsync(HttpContext context, SupabaseAuthClient auth)
    {
        var answer = await auth.SendAsync(HttpMethod.Post, "passkeys/authentication/options", new JsonObject(), accessToken: null, context, context.RequestAborted).ConfigureAwait(false);
        return Passed(answer);
    }

    private static async Task<IResult> PasskeySignInAsync(SupabasePasskeyCredential body, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn, TimeProvider time)
    {
        var answer = await auth.SendAsync(HttpMethod.Post, "passkeys/authentication/verify", CredentialOf(body), accessToken: null, context, context.RequestAborted).ConfigureAwait(false);
        return await SignInAsync(answer, context, signIn, time, StatusCodes.Status204NoContent).ConfigureAwait(false);
    }

    /// <summary>
    /// Asks Auth to send the mail with the link that resets the password. The link goes to <c>{BasePath}/confirm</c>
    /// through <c>redirect_to</c>. The endpoint returns 202 for a known and an unknown address, and also when Auth
    /// refuses the call or fails, so the answer does not tell whether an account exists. Only an empty address
    /// returns 400. The log holds the status and the error code of Auth, and no address.
    /// </summary>
    private static async Task<IResult> RecoverAsync(SupabaseRecover body, HttpContext context, SupabaseAuthClient auth, IOptions<BffOptions> bff, ILoggerFactory loggers)
    {
        if (string.IsNullOrWhiteSpace(body.Email))
        {
            return HttpResults.Json(new { code = ValidationFailed }, statusCode: StatusCodes.Status400BadRequest);
        }

        var request = context.Request;
        var confirm = $"{request.Scheme}://{request.Host.Value}{request.PathBase.Add(bff.Value.BasePath).Add("/confirm")}";
        var logger = loggers.CreateLogger(typeof(SupabaseBff));

        try
        {
            var answer = await auth.SendAsync(
                HttpMethod.Post,
                "recover?redirect_to=" + Uri.EscapeDataString(confirm),
                new JsonObject { ["email"] = body.Email.Trim() },
                accessToken: null,
                context,
                context.RequestAborted).ConfigureAwait(false);

            if (!answer.Succeeded)
            {
                LogRecoverRefused(logger, answer.Status, answer.ErrorCode() ?? Unexpected);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRecoverFailed(logger, exception.GetType().Name);
        }

        return HttpResults.StatusCode(StatusCodes.Status202Accepted);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Supabase Auth answered a recover call with {Status} {Code}. The BFF answered 202.")]
    private static partial void LogRecoverRefused(ILogger logger, int status, string code);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The recover call to Supabase Auth threw {ExceptionType}. The BFF answered 202.")]
    private static partial void LogRecoverFailed(ILogger logger, string exceptionType);

    /// <summary>
    /// The target of the links in the mails of Auth: <c>{host}{BasePath}/confirm?token_hash={{ .TokenHash }}&amp;type=recovery&amp;next=/account/password</c>.
    /// Redirects to <c>next</c> when it is a local path, otherwise to <see cref="SupabaseBffOptions.ReturnPath"/>.
    /// A refused link redirects there with <c>error={code}</c> in the query.
    /// </summary>
    private static async Task<IResult> ConfirmAsync(HttpContext context, SupabaseAuthClient auth, SupabaseBffSettings settings, IBffSignIn signIn, TimeProvider time)
    {
        var query = context.Request.Query;
        var next = query["next"].ToString();
        var returnPath = BffReturnPath.IsLocal(next) ? next : settings.ReturnPath;

        var tokenHash = query["token_hash"].ToString();
        var type = query["type"].ToString();
        if (string.IsNullOrEmpty(tokenHash) || !ConfirmTypes.Contains(type, StringComparer.Ordinal))
        {
            return HttpResults.Redirect(QueryHelpers.AddQueryString(returnPath, "error", ValidationFailed));
        }

        var answer = await auth.SendAsync(
            HttpMethod.Post,
            "verify",
            new JsonObject { ["type"] = type, ["token_hash"] = tokenHash },
            accessToken: null,
            context,
            context.RequestAborted).ConfigureAwait(false);

        if (!answer.Succeeded)
        {
            return HttpResults.Redirect(QueryHelpers.AddQueryString(returnPath, "error", answer.ErrorCode() ?? Unexpected));
        }

        // The first link of a secure e-mail change returns no session. Auth waits for the link to the other address.
        if (answer.Tokens(time.GetUtcNow()) is { } tokens)
        {
            await signIn.SignInAsync(context, tokens, context.RequestAborted).ConfigureAwait(false);
        }

        return HttpResults.Redirect(returnPath);
    }

    private static async Task<IResult> ChangePasswordAsync(SupabasePasswordChange body, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn)
    {
        var request = new JsonObject { ["password"] = body.Password ?? "" };
        if (!string.IsNullOrEmpty(body.CurrentPassword))
        {
            request["current_password"] = body.CurrentPassword;
        }

        return await AsPersonAsync(context, signIn, async token =>
        {
            var answer = await auth.SendAsync(HttpMethod.Put, "user", request, token, context, context.RequestAborted).ConfigureAwait(false);
            return answer.Succeeded ? HttpResults.NoContent() : Refusal(answer);
        }).ConfigureAwait(false);
    }

    private static Task<IResult> ListPasskeysAsync(HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn)
        => AsPersonAsync(context, signIn, async token =>
            Passed(await auth.SendAsync(HttpMethod.Get, "passkeys", body: null, token, context, context.RequestAborted).ConfigureAwait(false)));

    private static Task<IResult> PasskeyRegistrationOptionsAsync(HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn)
        => AsPersonAsync(context, signIn, async token =>
            Passed(await auth.SendAsync(HttpMethod.Post, "passkeys/registration/options", new JsonObject(), token, context, context.RequestAborted).ConfigureAwait(false)));

    private static Task<IResult> RegisterPasskeyAsync(SupabasePasskeyCredential body, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn)
        => AsPersonAsync(context, signIn, async token =>
            Passed(await auth.SendAsync(HttpMethod.Post, "passkeys/registration/verify", CredentialOf(body), token, context, context.RequestAborted).ConfigureAwait(false)));

    private static Task<IResult> RenamePasskeyAsync(Guid id, SupabasePasskeyRename body, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn)
        => AsPersonAsync(context, signIn, async token =>
            Passed(await auth.SendAsync(
                HttpMethod.Patch,
                "passkeys/" + id.ToString("D"),
                new JsonObject { ["friendly_name"] = body.FriendlyName ?? "" },
                token,
                context,
                context.RequestAborted).ConfigureAwait(false)));

    private static Task<IResult> DeletePasskeyAsync(Guid id, HttpContext context, SupabaseAuthClient auth, IBffSignIn signIn)
        => AsPersonAsync(context, signIn, async token =>
        {
            var answer = await auth.SendAsync(HttpMethod.Delete, "passkeys/" + id.ToString("D"), body: null, token, context, context.RequestAborted).ConfigureAwait(false);
            return answer.Succeeded ? HttpResults.NoContent() : Refusal(answer);
        });

    private static async Task<IResult> AsPersonAsync(HttpContext context, IBffSignIn signIn, Func<string, Task<IResult>> call)
        => await signIn.AccessTokenAsync(context, context.RequestAborted).ConfigureAwait(false) is { } token
            ? await call(token).ConfigureAwait(false)
            : HttpResults.Json(new { code = NoSession }, statusCode: StatusCodes.Status401Unauthorized);

    private static async Task<IResult> SignInAsync(AuthAnswer answer, HttpContext context, IBffSignIn signIn, TimeProvider time, int status)
    {
        if (!answer.Succeeded)
        {
            return Refusal(answer);
        }

        if (answer.Tokens(time.GetUtcNow()) is not { } tokens)
        {
            return HttpResults.Json(new { code = Unexpected }, statusCode: StatusCodes.Status502BadGateway);
        }

        await signIn.SignInAsync(context, tokens, context.RequestAborted).ConfigureAwait(false);
        return HttpResults.StatusCode(status);
    }

    /// <summary>The answer of Auth for a call that yields no session, with the status of Auth. A body with a token never reaches the browser.</summary>
    private static IResult Passed(AuthAnswer answer)
    {
        if (!answer.Succeeded)
        {
            return Refusal(answer);
        }

        if (answer.Body.Length == 0 || answer.Status == StatusCodes.Status204NoContent)
        {
            return HttpResults.StatusCode(answer.Status);
        }

        var json = answer.Json();
        if (json.ValueKind == JsonValueKind.Object && (json.TryGetProperty("access_token", out _) || json.TryGetProperty("refresh_token", out _)))
        {
            return HttpResults.Json(new { code = Unexpected }, statusCode: StatusCodes.Status502BadGateway);
        }

        return json.ValueKind == JsonValueKind.Undefined
            ? HttpResults.Json(new { code = Unexpected }, statusCode: StatusCodes.Status502BadGateway)
            : HttpResults.Text(Encoding.UTF8.GetString(answer.Body), "application/json", Encoding.UTF8, answer.Status);
    }

    /// <summary><c>{ "code": … }</c> with the status of Auth, and <c>reasons</c> for <c>weak_password</c>. The message of Auth stays on the server.</summary>
    private static IResult Refusal(AuthAnswer answer)
    {
        var code = answer.ErrorCode() ?? Unexpected;
        var status = answer.Status is >= 400 and <= 599 ? answer.Status : StatusCodes.Status502BadGateway;
        return code == "weak_password" && answer.WeakPasswordReasons() is { } reasons
            ? HttpResults.Json(new { code, reasons }, statusCode: status)
            : HttpResults.Json(new { code }, statusCode: status);
    }

    private static JsonObject CredentialOf(SupabasePasskeyCredential body) => new()
    {
        ["challenge_id"] = body.ChallengeId ?? "",
        ["credential"] = body.Credential.ValueKind == JsonValueKind.Undefined ? null : JsonNode.Parse(body.Credential.GetRawText()),
    };

    private static SupabaseBffSettings SettingsOf(SupabaseAuthOptions supabase, SupabaseBffOptions options)
    {
        var given = string.IsNullOrWhiteSpace(supabase.AuthUrl) ? SupabaseTokens.IssuerOf(supabase.ProjectUrl) : supabase.AuthUrl.Trim();
        if (!Uri.TryCreate(given, UriKind.Absolute, out var auth)
            || (auth.Scheme != Uri.UriSchemeHttps && auth.Scheme != Uri.UriSchemeHttp)
            || auth.Query.Length > 0
            || auth.UserInfo.Length > 0)
        {
            throw new ArgumentException("The Auth address is no absolute http or https URL without a query. Pass https://<ref>.supabase.co as ProjectUrl, or the address of an Auth server as AuthUrl.", nameof(supabase));
        }

        // Every call carries a password or a refresh token. Plain http to another machine shows them to the network.
        if (auth.Scheme == Uri.UriSchemeHttp && !auth.IsLoopback && !supabase.AllowPlainHttp)
        {
            throw new ArgumentException(
                "The BFF would call Supabase Auth in plain http on another machine, so passwords and refresh tokens would travel unencrypted. Use https, " +
                "or set SupabaseAuthOptions.AllowPlainHttp for an Auth server on a private network.",
                nameof(supabase));
        }

        var key = string.IsNullOrWhiteSpace(options.PublishableKey) ? null : options.PublishableKey.Trim();
        if (key is not null && key.StartsWith("sb_secret_", StringComparison.Ordinal))
        {
            throw new ArgumentException("SupabaseBffOptions.PublishableKey holds a secret key. The gateway would run every call of the BFF with the service role. Use the publishable key, and put a secret key for IP forwarding in IpForwardingSecretKey.", nameof(options));
        }

        if (key is not null && key.Any(character => character is <= ' ' or >= (char)0x7F))
        {
            throw new ArgumentException("SupabaseBffOptions.PublishableKey has a space, a line break or another character that a header cannot carry.", nameof(options));
        }

        var header = string.IsNullOrWhiteSpace(options.ClientIpHeader) ? null : options.ClientIpHeader.Trim();
        if (header is not null
            && (!header.All(character => char.IsAsciiLetterOrDigit(character) || "!#$%&'*+-.^_`|~".Contains(character))
                || header.Equals("apikey", StringComparison.OrdinalIgnoreCase)
                || header.Equals("Authorization", StringComparison.OrdinalIgnoreCase)
                || header.Equals(SupabaseAuthClient.ApiVersionHeader, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"SupabaseBffOptions.ClientIpHeader '{header}' is no header name that the BFF can use, such as X-Client-IP.", nameof(options));
        }

        var secret = string.IsNullOrWhiteSpace(options.IpForwardingSecretKey) ? null : options.IpForwardingSecretKey.Trim();
        if (secret is not null)
        {
            if (!secret.StartsWith("sb_secret_", StringComparison.Ordinal))
            {
                throw new ArgumentException("SupabaseBffOptions.IpForwardingSecretKey is no secret key. Hosted Supabase accepts Sb-Forwarded-For only with a key that starts with sb_secret_.", nameof(options));
            }

            if (secret.Any(character => character is <= ' ' or >= (char)0x7F))
            {
                throw new ArgumentException("SupabaseBffOptions.IpForwardingSecretKey has a space, a line break or another character that a header cannot carry.", nameof(options));
            }

            if (key is null)
            {
                throw new ArgumentException("SupabaseBffOptions.IpForwardingSecretKey needs PublishableKey. A call without the IP address of a browser sends the publishable key.", nameof(options));
            }

            if (header is not null && header.Equals(SupabaseAuthClient.ForwardedForHeader, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("SupabaseBffOptions.ClientIpHeader is Sb-Forwarded-For, which IpForwardingSecretKey already sends. Leave ClientIpHeader empty.", nameof(options));
            }
        }

        if (!BffReturnPath.IsLocal(options.ReturnPath))
        {
            throw new ArgumentException("SupabaseBffOptions.ReturnPath is no local path. Use a path such as / or /account.", nameof(options));
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            throw new ArgumentException("SupabaseBffOptions.Timeout must be longer than zero.", nameof(options));
        }

        return new SupabaseBffSettings(new Uri(auth.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/"), key, header, secret, options.ReturnPath);
    }
}
