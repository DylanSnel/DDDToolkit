using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;

/// <summary>
/// An identity provider in memory. It issues a code per sign-in, checks the PKCE verifier, rotates the refresh token
/// on every refresh and refuses a used or revoked refresh token.
/// </summary>
internal sealed class FakeTokenProvider : IBffTokenProvider
{
    private readonly ConcurrentDictionary<string, BffAuthorization> _authorizations = new();
    private readonly ConcurrentDictionary<string, (string UserId, BffAuthorization Authorization)> _codes = new();
    private readonly ConcurrentDictionary<string, string> _refreshTokens = new();
    private readonly ConcurrentQueue<BffTokens> _issued = new();
    private int _refreshes;

    /// <summary>The lifetime of the next access token.</summary>
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How long a refresh takes, so parallel requests overlap.</summary>
    public TimeSpan RefreshDelay { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>The claims that every next access token carries besides <c>sub</c>, such as <c>email</c>.</summary>
    public Dictionary<string, object> Claims { get; } = new(StringComparer.Ordinal);

    /// <summary>How many refreshes the provider answered.</summary>
    public int Refreshes => Volatile.Read(ref _refreshes);

    /// <summary>Every token pair the provider issued.</summary>
    public IReadOnlyCollection<BffTokens> Issued => _issued;

    /// <summary>The revokes, with their scope.</summary>
    public ConcurrentQueue<(BffTokens Tokens, BffSignOutScope Scope)> Revoked { get; } = new();

    /// <summary>The authorization requests of the code flow.</summary>
    public IReadOnlyCollection<BffAuthorization> Authorizations => [.. _authorizations.Values];

    public Uri CreateAuthorizationUri(BffAuthorization authorization)
    {
        _authorizations[authorization.State] = authorization;
        return new Uri(QueryHelpers.AddQueryString($"{TestTokens.Issuer}/authorize", new Dictionary<string, string?>
        {
            ["state"] = authorization.State,
            ["code_challenge"] = authorization.CodeChallenge,
            ["redirect_uri"] = authorization.RedirectUri.AbsoluteUri,
            ["provider"] = authorization.Connection,
            ["login_hint"] = authorization.LoginHint,
            ["prompt"] = authorization.Prompt,
        }));
    }

    /// <summary>The code that the provider sends to the callback after <paramref name="userId"/> signs in for <paramref name="state"/>.</summary>
    public string CodeFor(string state, string userId)
    {
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        _codes[code] = (userId, _authorizations[state]);
        return code;
    }

    public Task<BffTokens> ExchangeCodeAsync(string code, string codeVerifier, Uri redirectUri, CancellationToken cancellationToken)
    {
        if (!_codes.TryRemove(code, out var signIn))
        {
            throw new BffTokenRefusedException("Unknown code.");
        }

        var challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));
        if (challenge != signIn.Authorization.CodeChallenge || redirectUri != signIn.Authorization.RedirectUri)
        {
            throw new BffTokenRefusedException("The verifier or the redirect address does not match.");
        }

        return Task.FromResult(Issue(signIn.UserId));
    }

    /// <summary>A token pair for <paramref name="userId"/>, as after a sign-in without the code flow.</summary>
    public BffTokens Issue(string userId)
    {
        var expiresAt = DateTimeOffset.UtcNow + AccessTokenLifetime;
        var refreshToken = "refresh-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        _refreshTokens[refreshToken] = userId;
        var tokens = new BffTokens(TestTokens.For(userId, expiresAt, claims: Claims), refreshToken, expiresAt);
        _issued.Enqueue(tokens);
        return tokens;
    }

    public async Task<BffTokens> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _refreshes);
        await Task.Delay(RefreshDelay, cancellationToken);

        return _refreshTokens.TryRemove(refreshToken, out var userId)
            ? Issue(userId)
            : throw new BffTokenRefusedException("The refresh token is used or revoked.");
    }

    public Task RevokeAsync(BffTokens tokens, BffSignOutScope scope, CancellationToken cancellationToken)
    {
        Revoked.Enqueue((tokens, scope));
        if (scope == BffSignOutScope.Everywhere && _refreshTokens.TryGetValue(tokens.RefreshToken, out var userId))
        {
            foreach (var (token, owner) in _refreshTokens)
            {
                if (owner == userId)
                {
                    _refreshTokens.TryRemove(token, out _);
                }
            }
        }

        _refreshTokens.TryRemove(tokens.RefreshToken, out _);
        return Task.CompletedTask;
    }
}
