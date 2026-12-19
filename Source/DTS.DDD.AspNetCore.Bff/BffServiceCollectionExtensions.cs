using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// Registers the BFF. The application also registers an <see cref="IBffTokenProvider"/> and a JWT bearer scheme
/// named <see cref="BffOptions.BearerScheme"/>:
/// <code>
/// builder.Services.AddAuthentication().AddJwtBearer(...);
/// builder.Services.AddBff(bff =>
/// {
///     bff.Origins.Add("https://harbor.has.example.com");
///     bff.CookieDomain = ".has.example.com";
/// });
/// builder.Services.AddSingleton&lt;IBffTokenProvider, MyTokenProvider&gt;();
/// builder.Services.AddBffSessionStore&lt;MySessionStore&gt;();   // optional, else the tokens stay in an encrypted cookie
///
/// app.UseBff();
/// app.UseAuthentication();
/// app.UseAuthorization();
/// app.MapBff();
/// </code>
/// </summary>
public static class BffServiceCollectionExtensions
{
    /// <summary>
    /// Adds the BFF services, ASP.NET Core Data Protection and the handoff of the session's access token to the
    /// bearer scheme. Without <see cref="AddBffSessionStore{TStore}"/> the BFF keeps the tokens in an encrypted
    /// cookie. Every instance of the application then needs the same Data Protection key ring.
    /// </summary>
    public static IServiceCollection AddBff(this IServiceCollection services, Action<BffOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = services.AddOptions<BffOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        options
            .Validate(bff => bff.BasePath.HasValue && !bff.BasePath.Value!.EndsWith('/'), "BffOptions.BasePath must start with '/' and must not end with '/'.")
            .Validate(bff => !string.IsNullOrWhiteSpace(bff.CookieName), "BffOptions.CookieName must not be empty.")
            .Validate(bff => !string.IsNullOrWhiteSpace(bff.CsrfHeader), "BffOptions.CsrfHeader must not be empty.")
            .Validate(bff => !string.IsNullOrWhiteSpace(bff.BearerScheme), "BffOptions.BearerScheme must not be empty.")
            .Validate(bff => bff.SessionLifetime > TimeSpan.Zero && bff.SignInLifetime > TimeSpan.Zero && bff.RefreshBefore >= TimeSpan.Zero, "The lifetimes of BffOptions must be positive.")
            .ValidateOnStart();

        services.AddDataProtection();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<BffCookies>();
        services.TryAddSingleton<BffOrigins>();
        services.TryAddSingleton<BffCookieRefreshes>();
        services.TryAddSingleton<BffAccessTokens>();
        services.TryAddSingleton<BffSessions>();
        services.TryAddSingleton<IBffSignIn>(provider => provider.GetRequiredService<BffSessions>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<JwtBearerOptions>, BffBearerHandoff>());

        return services;
    }

    /// <summary>
    /// Keeps the sessions in <typeparamref name="TStore"/> on the server. The cookie then holds only a random
    /// value, and a sign-out ends the session at once. The default lifetime is scoped, which suits a store on an
    /// Entity Framework context. A store that keeps sessions in its own memory, such as
    /// <see cref="InMemoryBffSessionStore"/>, needs <see cref="ServiceLifetime.Singleton"/>.
    /// </summary>
    public static IServiceCollection AddBffSessionStore<TStore>(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where TStore : class, IBffSessionStore
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Replace(new ServiceDescriptor(typeof(IBffSessionStore), typeof(TStore), lifetime));
        return services;
    }
}

/// <summary>Adds the BFF middleware and the BFF endpoints to an application.</summary>
public static class BffApplicationExtensions
{
    /// <summary>The route builders on which <see cref="MapBff"/> ran.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IEndpointRouteBuilder, object> Mapped = new();

    /// <summary>
    /// Adds the BFF middleware. Call it before <c>UseAuthentication()</c>. The middleware refuses a request that
    /// fails the CSRF check or the Origin check with 403. It finds the session of a request that has the session
    /// cookie and no <c>Authorization</c> header, refreshes its access token when needed, and gives the token to
    /// the bearer scheme.
    /// </summary>
    public static IApplicationBuilder UseBff(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.UseMiddleware<BffMiddleware>();
    }

    /// <summary>
    /// Maps the BFF endpoints below <see cref="BffOptions.BasePath"/>: <c>GET /session</c>, <c>POST /sign-out</c>,
    /// <c>GET /sign-in</c> and <c>GET /callback</c>. The endpoints allow anonymous callers. Returns the group, so a
    /// provider package can map its own sign-in endpoints next to them.
    /// </summary>
    /// <param name="endpoints">The endpoints of the host.</param>
    /// <param name="signInLimit">
    /// The name of a rate limiter policy for <c>GET /callback</c>, the endpoint that calls the identity provider
    /// without an access token of the caller. <c>null</c> (the default) adds no policy. The host registers the policy
    /// with <c>AddRateLimiter</c> and calls <c>UseRateLimiter()</c>.
    /// </param>
    /// <exception cref="ArgumentException"><paramref name="signInLimit"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">
    /// No <see cref="IBffTokenProvider"/> is registered, or <c>MapBff()</c> already ran on <paramref name="endpoints"/>,
    /// for example inside <c>MapSupabaseBff()</c>.
    /// </exception>
    public static RouteGroupBuilder MapBff(this IEndpointRouteBuilder endpoints, string? signInLimit = null)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (signInLimit is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(signInLimit);
        }

        if (endpoints.ServiceProvider.GetService<IBffTokenProvider>() is null)
        {
            throw new InvalidOperationException("MapBff() needs an IBffTokenProvider. Register the provider of your identity provider, for example with AddSupabaseBff().");
        }

        if (!Mapped.TryAdd(endpoints, Mapped))
        {
            throw new InvalidOperationException("MapBff() maps the BFF endpoints once. A provider package such as MapSupabaseBff() calls MapBff() itself, so call only the provider's method.");
        }

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<BffOptions>>().Value;
        var group = endpoints.MapGroup(options.BasePath);
        group.AllowAnonymous();

        group.MapGet("/session", (Delegate)BffEndpoints.SessionAsync);
        group.MapPost("/sign-out", (Delegate)BffEndpoints.SignOutAsync);
        group.MapGet("/sign-in", (Delegate)BffEndpoints.SignIn);
        group.MapGet("/callback", (Delegate)BffEndpoints.CallbackAsync).WithSignInLimit(signInLimit);

        return group;
    }

    private static RouteHandlerBuilder WithSignInLimit(this RouteHandlerBuilder endpoint, string? signInLimit) =>
        signInLimit is null ? endpoint : endpoint.RequireRateLimiting(signInLimit);
}
