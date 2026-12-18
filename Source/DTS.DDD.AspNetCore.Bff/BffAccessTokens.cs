using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Validates an access token at sign-in with the settings of the bearer scheme <see cref="BffOptions.BearerScheme"/>:
/// its token handlers, its <see cref="TokenValidationParameters"/> and the keys of its configuration manager, as
/// <see cref="JwtBearerHandler"/> does. The events of the scheme do not run.
/// </summary>
internal sealed class BffAccessTokens(IOptionsMonitor<JwtBearerOptions> bearer, IOptions<BffOptions> options)
{
    /// <summary>The <c>sub</c> claim of <paramref name="accessToken"/>.</summary>
    /// <exception cref="BffTokenRefusedException">The bearer scheme refuses the token, or the token has no <c>sub</c>.</exception>
    public async Task<string> UserIdOfAsync(string accessToken, CancellationToken cancellationToken)
    {
        var scheme = bearer.Get(options.Value.BearerScheme);
        var parameters = scheme.TokenValidationParameters.Clone();

        if (scheme.ConfigurationManager is { } manager)
        {
            var configuration = await manager.GetConfigurationAsync(cancellationToken).ConfigureAwait(false);
            if (configuration.Issuer is { } issuer)
            {
                parameters.ValidIssuers = parameters.ValidIssuers is null ? [issuer] : [.. parameters.ValidIssuers, issuer];
            }

            parameters.IssuerSigningKeys = parameters.IssuerSigningKeys is null ? configuration.SigningKeys : [.. parameters.IssuerSigningKeys, .. configuration.SigningKeys];
        }

        Exception? refusal = null;
        foreach (var handler in scheme.TokenHandlers)
        {
            var result = await handler.ValidateTokenAsync(accessToken, parameters).ConfigureAwait(false);
            if (!result.IsValid)
            {
                refusal ??= result.Exception;
                continue;
            }

            return result.Claims.TryGetValue("sub", out var sub) && sub is string { Length: > 0 } userId
                ? userId
                : throw new BffTokenRefusedException("The access token has no sub claim.");
        }

        throw new BffTokenRefusedException($"The bearer scheme '{options.Value.BearerScheme}' refuses the access token.", refusal);
    }
}

/// <summary>
/// Gives the access token of the request's session to the bearer scheme. Chains the <c>OnMessageReceived</c>
/// handler that the scheme already has, and sets the token only when that handler set none.
/// </summary>
internal sealed class BffBearerHandoff(IOptions<BffOptions> options) : IPostConfigureOptions<JwtBearerOptions>
{
    public void PostConfigure(string? name, JwtBearerOptions jwt)
    {
        if (name != options.Value.BearerScheme)
        {
            return;
        }

        if (jwt.EventsType is not null)
        {
            throw new InvalidOperationException(
                $"The BFF gives the access token to the bearer scheme '{name}' in JwtBearerEvents.OnMessageReceived. " +
                $"JwtBearerOptions.EventsType ({jwt.EventsType.Name}) replaces JwtBearerOptions.Events. Set JwtBearerOptions.Events instead.");
        }

        jwt.Events ??= new JwtBearerEvents();
        var received = jwt.Events.OnMessageReceived;

        jwt.Events.OnMessageReceived = async context =>
        {
            await received(context).ConfigureAwait(false);

            if (context.Token is null
                && context.Result is null
                && context.Request.Headers.Authorization.Count == 0
                && context.HttpContext.Features.Get<IBffSessionFeature>() is BffRequestSession session)
            {
                context.Token = session.AccessToken;
            }
        };
    }
}
