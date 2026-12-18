namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Marks the id of an application that holds the user id of the identity provider, the <c>sub</c> claim of the token.
/// Put it beside <c>[EntityId&lt;Guid&gt;]</c> for a provider whose <c>sub</c> is a uuid, such as Supabase Auth, and
/// beside <c>[EntityId&lt;string&gt;]</c> for a provider whose <c>sub</c> is text, such as <c>auth0|64f1c2</c>.
/// </summary>
/// <remarks>
/// For a <c>readonly partial record struct</c> id the generator writes:
/// <list type="bullet">
///   <item><description><c>IUserId&lt;TSelf&gt;</c> with <c>FromSubject</c>, so <c>[Own]</c>, <c>[OrOwn]</c> and
///   <c>[Owner]</c> compare the id with the caller's without a registration.</description></item>
///   <item><description>The extension methods <c>Find{Name}()</c> and <c>Require{Name}()</c> on <c>ICurrentUser</c>,
///   such as <c>user.RequireUserId()</c>.</description></item>
/// </list>
/// </remarks>
/// <example>
/// <code>
/// [EntityId&lt;Guid&gt;("USR"), UserId]
/// public readonly partial record struct UserId;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Struct)]
public sealed class UserIdAttribute : Attribute;
