namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Keeps an enum as its number in the database. <c>AddDDDToolkitConventions()</c> stores every other enum as its name,
/// such as <c>Finished</c>. Use the attribute for an enum in a large table or a hot index, where an <c>int</c> column
/// is smaller than a text column.
/// </summary>
/// <example>
/// <code>
/// [StoredAsNumber]
/// public enum Priority { Low, Normal, High }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Enum)]
public sealed class StoredAsNumberAttribute : Attribute;
