using System.Globalization;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// Supabase Auth refused a call of the BFF, or answered with a body that the BFF cannot read. The message holds
/// the status, the error code of Auth and the operation. The message holds no token and no password.
/// <see cref="SupabaseBffTokenProvider"/> throws it for a 5xx, 408 or 429 status, for an answer without a
/// session and for a failed revoke. For a refused code or refresh token (another 4xx status) it throws
/// <c>BffTokenRefusedException</c> with this exception as its inner exception.
/// </summary>
public sealed class SupabaseAuthException : Exception
{
    /// <summary>Makes the exception for one refused call.</summary>
    /// <param name="status">The HTTP status of the answer of Auth.</param>
    /// <param name="authErrorCode">The error code of Auth, such as <c>refresh_token_not_found</c>, or <c>null</c>.</param>
    /// <param name="operation">What the BFF asked, such as <c>refreshing a session</c>.</param>
    public SupabaseAuthException(int status, string? authErrorCode, string operation)
        : base(string.Create(
            CultureInfo.InvariantCulture,
            $"Supabase Auth answered {status}{(authErrorCode is null ? "" : $" ({authErrorCode})")} while {operation}."))
    {
        Status = status;
        AuthErrorCode = authErrorCode;
    }

    /// <summary>The HTTP status of the answer of Auth.</summary>
    public int Status { get; }

    /// <summary>The error code of Auth, such as <c>refresh_token_not_found</c>, or <c>null</c> when the answer had none.</summary>
    public string? AuthErrorCode { get; }
}
