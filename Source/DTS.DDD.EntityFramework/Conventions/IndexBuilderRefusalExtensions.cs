using DTS.DDD.EntityFramework.Interceptors;
using DTS.DDD.Results;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DTS.DDD.EntityFramework.Conventions;

/// <summary>Says, where a unique index is configured, what a save that breaks it is refused with.</summary>
public static class IndexBuilderRefusalExtensions
{
    /// <summary>
    /// A save that breaks this unique index is refused with <paramref name="code"/> instead of failing: the same
    /// answer as a check in C# that lost a race, so a command checks first and refuses by code, and the index
    /// gives that very refusal when two of them pass the check at the same moment.
    /// <code>
    /// project.HasIndex(row => new { row.TenantId, row.Number })
    ///     .IsUnique()
    ///     .RefusesAs("Projects.Project.Number-Taken", "Another project already has the number {Number}.");
    /// </code>
    /// <para>
    /// <paramref name="message"/> may name properties of the row in braces, <c>{Number}</c>: the index's own, or
    /// any other the entity type maps. Each is filled from the row that broke the index, and is an argument of
    /// the refusal under that name, for a translation to place. A property with a value converter gives the
    /// converted value, so an id or a value object shows as the plain value underneath. When the database does
    /// not say which row of a save broke the index and the rows differ in what the message names, the
    /// placeholders stay as written and the refusal has no arguments.
    /// </para>
    /// <para>
    /// <see cref="DatabaseRefusalInterceptor"/>, which <c>UseDDDToolkit</c> adds, throws the refusal as an
    /// <see cref="ErrorException"/> of the kind's error type. The failure that the database gave is its inner exception. This is configuration of the mapping and changes nothing in
    /// the database: it needs no migration. With <c>AddDDDToolkitConventions</c>, a message that names a
    /// property the entity type does not have, or an index that is not unique, fails when the model is built.
    /// </para>
    /// </summary>
    /// <param name="index">The unique index.</param>
    /// <param name="code">The refusal's code, such as <c>projects.number-taken</c>.</param>
    /// <param name="message">The refusal's text, which may name properties of the row in braces.</param>
    /// <param name="kind">The refusal's kind: a conflict, unless said otherwise.</param>
    /// <exception cref="ArgumentNullException"><paramref name="index"/> or <paramref name="message"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is null or blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is <see cref="ErrorKind.Unexpected"/>, or no kind.</exception>
    public static IndexBuilder RefusesAs(this IndexBuilder index, string code, string message, ErrorKind kind = ErrorKind.Conflict)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(message);
        if (!Enum.IsDefined(kind) || kind == ErrorKind.Unexpected)
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "An index refuses as Invalid, NotPermitted, NotFound or Conflict.");
        }

        new IndexRefusal(code, message, kind, Field: null).WriteTo(index.Metadata);
        return index;
    }

    /// <inheritdoc cref="RefusesAs(IndexBuilder, string, string, ErrorKind)"/>
    public static IndexBuilder<TEntity> RefusesAs<TEntity>(this IndexBuilder<TEntity> index, string code, string message, ErrorKind kind = ErrorKind.Conflict)
    {
        RefusesAs((IndexBuilder)index, code, message, kind);
        return index;
    }

    /// <summary>
    /// A save that breaks this unique index is refused with the code, the message, the kind and <see cref="Error.Field"/>
    /// of <paramref name="error"/>, so the refusal of the index equals the refusal of a check in C#:
    /// <code>
    /// project.HasIndex(row =&gt; new { row.TenantId, row.Code }).IsUnique().RefusesAs(new CodeTaken());
    /// </code>
    /// A property of a domain class gets the same index with <see cref="UniqueAttribute{TError}"/>. The refusal is a
    /// <see cref="ConflictError"/>, or the error type of another kind, with the code of <paramref name="error"/>.
    /// </summary>
    /// <param name="index">The unique index.</param>
    /// <param name="error">The error, such as <c>new CodeTaken()</c> or <c>new Duplicate&lt;Project&gt;()</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="index"/> or <paramref name="error"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="error"/> is an <see cref="UnexpectedError"/>.</exception>
    public static IndexBuilder RefusesAs(this IndexBuilder index, Error error)
    {
        ArgumentNullException.ThrowIfNull(index);
        IndexRefusal.From(error).WriteTo(index.Metadata);
        return index;
    }

    /// <inheritdoc cref="RefusesAs(IndexBuilder, Error)"/>
    public static IndexBuilder<TEntity> RefusesAs<TEntity>(this IndexBuilder<TEntity> index, Error error)
    {
        RefusesAs((IndexBuilder)index, error);
        return index;
    }
}

/// <summary>The refusal a unique index declares with <c>RefusesAs</c>, as the model carries it.</summary>
/// <param name="Code">The refusal's code.</param>
/// <param name="Message">The refusal's text, with its placeholders as written.</param>
/// <param name="Kind">The refusal's kind.</param>
/// <param name="Field">The input the refusal is about, or <see langword="null"/>.</param>
internal sealed record IndexRefusal(string Code, string Message, ErrorKind Kind, string? Field)
{
    /// <summary>The annotation that holds the code. The annotations are plain strings, so a model snapshot writes them as they are.</summary>
    internal const string CodeAnnotation = "DDDToolkit:RefusesAs:Code";

    /// <summary>The annotation that holds the text.</summary>
    internal const string MessageAnnotation = "DDDToolkit:RefusesAs:Message";

    /// <summary>The annotation that holds the kind, by its name.</summary>
    internal const string KindAnnotation = "DDDToolkit:RefusesAs:Kind";

    /// <summary>The annotation that holds the input the refusal is about. An index whose refusal names no input has none.</summary>
    internal const string FieldAnnotation = "DDDToolkit:RefusesAs:Field";

    /// <summary>What an index declares that refuses with <paramref name="error"/>.</summary>
    internal static IndexRefusal From(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error.Kind() is var kind && kind != ErrorKind.Unexpected
            // The message of an error has its values filled in. The code doubles each brace, so RefusalTemplate.Fill
            // prints the brace and reads no placeholder.
            ? new IndexRefusal(error.Code, error.Message.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal), kind, error.Field)
            : throw new ArgumentOutOfRangeException(nameof(error), error, "An index refuses as Invalid, NotPermitted, NotFound or Conflict.");
    }

    /// <summary>The annotations of the refusal. The value is <see langword="null"/> for a refusal that names no input.</summary>
    private IEnumerable<KeyValuePair<string, string?>> Annotations =>
        [new(CodeAnnotation, Code), new(MessageAnnotation, Message), new(KindAnnotation, Kind.ToString()), new(FieldAnnotation, Field)];

    /// <summary>Writes the refusal to an index that the context configures.</summary>
    internal void WriteTo(IMutableIndex index)
    {
        foreach (var (name, value) in Annotations)
        {
            index.SetOrRemoveAnnotation(name, value);
        }
    }

    /// <summary>Writes the refusal to an index that a marker configures, so what the context configures wins.</summary>
    internal void WriteTo(IConventionIndex index)
    {
        foreach (var (name, value) in Annotations)
        {
            index.SetOrRemoveAnnotation(name, value, fromDataAnnotation: true);
        }
    }

    /// <summary>What <paramref name="index"/> declares, or <see langword="null"/> when it declares nothing.</summary>
    internal static IndexRefusal? Of(IReadOnlyIndex index)
    {
        if (index.FindAnnotation(CodeAnnotation)?.Value is not string code || string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var message = index.FindAnnotation(MessageAnnotation)?.Value as string ?? string.Empty;
        var kind = Enum.TryParse<ErrorKind>(index.FindAnnotation(KindAnnotation)?.Value as string, out var parsed) && Enum.IsDefined(parsed) && parsed != ErrorKind.Unexpected
            ? parsed
            : ErrorKind.Conflict;
        return new IndexRefusal(code, message, kind, index.FindAnnotation(FieldAnnotation)?.Value as string);
    }

    /// <summary>
    /// The property of <paramref name="entityType"/> a placeholder names, matched without regard to case when no
    /// property has exactly that name, as the arguments of a failure are; <see langword="null"/> when there is none.
    /// </summary>
    internal static IReadOnlyProperty? PropertyNamed(IReadOnlyEntityType entityType, string name)
        => entityType.FindProperty(name)
            ?? entityType.GetProperties().FirstOrDefault(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase));
}
