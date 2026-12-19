namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// The identity provider or the bearer scheme refused a token. An <see cref="IBffTokenProvider"/> throws it when
/// the provider refuses a refresh token or a code, for example with <c>invalid_grant</c>. The BFF then ends the
/// session. When the provider throws any other exception, for example on a network error, the BFF keeps the session.
/// </summary>
public sealed class BffTokenRefusedException : Exception
{
    /// <summary>Makes the exception with a message that holds no token.</summary>
    public BffTokenRefusedException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception with a message that holds no token, and the exception of the provider.</summary>
    public BffTokenRefusedException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
