using System.Diagnostics.CodeAnalysis;

namespace DTS.DDD.AspNetCore.Bff;

/// <summary>
/// The rule for the return path of a sign-in: a path on the same host. <c>GET {BasePath}/sign-in?return=</c> uses it,
/// and so does a provider package for its own redirects, such as <c>GET {BasePath}/confirm?next=</c> of Supabase Auth.
/// </summary>
public static class BffReturnPath
{
    /// <summary>
    /// <c>true</c> for a path that starts with one <c>/</c>, such as <c>/projects?tab=open</c>. <c>false</c> for
    /// <c>null</c>, an empty value, <c>//evil.example</c>, <c>/\evil.example</c>, <c>https://evil.example</c>, and a
    /// value with a <c>\</c> or a control character.
    /// </summary>
    public static bool IsLocal([NotNullWhen(true)] string? value)
        => value is ['/', ..]
            && (value.Length == 1 || value[1] is not ('/' or '\\'))
            && !value.Contains('\\')
            && !value.Any(char.IsControl);

    /// <summary><paramref name="value"/> when <see cref="IsLocal"/> accepts it, otherwise <c>/</c>.</summary>
    public static string Clean(string? value) => IsLocal(value) ? value : "/";
}
