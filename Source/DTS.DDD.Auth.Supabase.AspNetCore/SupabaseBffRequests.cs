using System.Text.Json;
using System.Text.Json.Serialization;
using DTS.DDD.Abstractions.Attributes;

namespace DTS.DDD.Auth.Supabase.AspNetCore;

// The bodies of the Supabase endpoints of the BFF. The JSON names are the names that Supabase Auth uses, so the
// web app sends the same fields as to Auth.

/// <summary>The body of <c>POST {BasePath}/sign-in/password</c>.</summary>
/// <param name="Email">The e-mail address of the person.</param>
/// <param name="Password">The password of the person.</param>
public sealed record SupabasePasswordSignIn(
    [property: JsonPropertyName("email"), MaskEmail] string Email,
    [property: JsonPropertyName("password"), Secret] string Password);

/// <summary>The body of <c>POST {BasePath}/sign-up</c>.</summary>
/// <param name="Email">The e-mail address of the new person.</param>
/// <param name="Password">The password that the person chose. Auth checks its length and strength.</param>
/// <param name="Data">The user metadata that Auth stores in <c>raw_user_meta_data</c>, such as a display name, or <c>null</c>.</param>
public sealed record SupabaseSignUp(
    [property: JsonPropertyName("email"), MaskEmail] string Email,
    [property: JsonPropertyName("password"), Secret] string Password,
    [property: JsonPropertyName("data")] JsonElement? Data = null);

/// <summary>The body of <c>POST {BasePath}/recover</c>.</summary>
/// <param name="Email">The e-mail address that gets the link to reset the password.</param>
public sealed record SupabaseRecover(
    [property: JsonPropertyName("email"), MaskEmail] string Email);

/// <summary>The body of <c>POST {BasePath}/password</c>.</summary>
/// <param name="Password">The new password.</param>
/// <param name="CurrentPassword">
/// The current password. Auth requires it when <c>GOTRUE_SECURITY_UPDATE_PASSWORD_REQUIRE_CURRENT_PASSWORD</c> is on,
/// except in a session that a recovery link started.
/// </param>
public sealed record SupabasePasswordChange(
    [property: JsonPropertyName("password"), Secret] string Password,
    [property: JsonPropertyName("current_password"), Secret] string? CurrentPassword = null);

/// <summary>
/// The body of <c>POST {BasePath}/passkey/verify</c> and <c>POST {BasePath}/passkeys/verify</c>: the challenge of
/// the options call and the answer of <c>navigator.credentials.get</c> or <c>navigator.credentials.create</c>.
/// </summary>
/// <param name="ChallengeId">The <c>challenge_id</c> of the options call.</param>
/// <param name="Credential">The public key credential of the browser, as JSON.</param>
public sealed record SupabasePasskeyCredential(
    [property: JsonPropertyName("challenge_id")] string ChallengeId,
    [property: JsonPropertyName("credential")] JsonElement Credential);

/// <summary>The body of <c>PATCH {BasePath}/passkeys/{id}</c>.</summary>
/// <param name="FriendlyName">The new name of the passkey, such as <c>Ada's laptop</c>.</param>
public sealed record SupabasePasskeyRename(
    [property: JsonPropertyName("friendly_name")] string FriendlyName);
