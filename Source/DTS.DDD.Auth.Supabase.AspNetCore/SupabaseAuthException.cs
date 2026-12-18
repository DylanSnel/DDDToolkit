using System.Globalization;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

/// <summary>
/// Supabase Auth refused a call of the BFF, or answered with a body that the BFF cannot read.
/// <see cref="SupabaseBffTokenProvider"/> throws it when a code exchange or a refresh fails. The message holds
/// the status, the error code of Auth and the operation. The message holds no token and no password.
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
