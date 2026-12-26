using DTS.DDD.Access;
using DTS.DDD.Validation;

namespace DTS.DDD.Results;

/// <summary>
/// A class that lists the errors that the code of its assembly makes without an <c>[ErrorCode]</c> record, such as
/// <c>Errors.Create(kind, code, message)</c> or <c>ToolkitRefusals.Refuse(code)</c>. <see cref="ErrorCatalogAttribute"/>
/// names the class, and <c>SchemaErrorCodes</c> of DTS.DDD.HotChocolate lists the errors.
/// <code>
/// [assembly: ErrorCatalog(typeof(HarborErrorCatalog))]
///
/// internal sealed class HarborErrorCatalog : IErrorCatalog
/// {
///     public static IEnumerable&lt;Error&gt; Errors =>
///     [
///         new ConflictError("Harbor.Tide.TooLow", "The tide is too low for {Vessel}."),
///     ];
/// }
/// </code>
/// </summary>
public interface IErrorCatalog
{
    /// <summary>
    /// One error per code. The message is the English text with its placeholders, such as <c>{Vessel}</c>, as a
    /// translation of the code has them.
    /// </summary>
    static abstract IEnumerable<Error> Errors { get; }
}

/// <summary>
/// Names an <see cref="IErrorCatalog"/> of the assembly. A package of DTS puts the attribute on its assembly for the
/// codes that it returns without an <c>[ErrorCode]</c> record. The core lists the <c>Access.*</c> refusals of
/// <see cref="ToolkitRefusals"/>, the <c>Validation.*</c> codes, <c>Validation.Value-Invalid</c> and <c>Result.NotSet</c>
/// this way. The code of a catalog error is the full code: <c>SchemaErrorCodes</c> puts no prefix in front of it.
/// </summary>
/// <param name="catalog">A class that implements <see cref="IErrorCatalog"/>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ErrorCatalogAttribute(Type catalog) : Attribute
{
    /// <summary>The class that implements <see cref="IErrorCatalog"/>.</summary>
    public Type Catalog { get; } = catalog;
}

/// <summary>
/// A closed generic error that the code of the assembly creates, such as <c>NotFound&lt;Vessel&gt;</c>. The generator
/// of DTS.DDD writes one attribute for each <c>new NotFound&lt;Vessel&gt;(...)</c>, <c>new StateConflict&lt;T&gt;(...)</c>,
/// <c>new NotActive&lt;T&gt;(...)</c>, <c>new Archived&lt;T&gt;(...)</c>, <c>new NotArchived&lt;T&gt;(...)</c> and
/// <c>new Duplicate&lt;T&gt;(...)</c> in the source, where <c>T</c> is a type that the assembly can name. A
/// target-typed <c>new(...)</c> gets no attribute. A class with a property marked <see cref="UniqueAttribute"/> gets the
/// attribute for <c>Duplicate&lt;T&gt;</c>. <c>SchemaErrorCodes</c> of DTS.DDD.HotChocolate lists the code
/// of each such error.
/// </summary>
/// <param name="error">The closed generic error type, such as <c>typeof(NotFound&lt;Vessel&gt;)</c>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class UsesErrorAttribute(Type error) : Attribute
{
    /// <summary>The closed generic error type.</summary>
    public Type Error { get; } = error;
}

/// <summary>
/// A generic error that a generic class of the assembly creates about a type parameter. The generator of DTS.DDD writes the
/// attribute into a package for each <c>new NotFound&lt;TContact&gt;(...)</c> and the other generic errors, where
/// <c>TContact</c> is a type parameter of the class around it:
/// <code>
/// [assembly: TemplateUsesError(typeof(ClientService&lt;,,,,,&gt;), typeof(NotFound&lt;&gt;), "TContact")]
/// </code>
/// An application has a class that derives from <c>ClientService&lt;Client, ClientId, ClientContact, ...&gt;</c>, by hand
/// or through <c>[TemplateFacade]</c>. <c>SchemaErrorCodes</c> of DTS.DDD.HotChocolate then lists the code of
/// <c>NotFound&lt;ClientContact&gt;</c>, so the application lists no error of the package itself.
/// </summary>
/// <param name="template">The open generic class that creates the error, such as <c>typeof(ClientService&lt;,,,,,&gt;)</c>.</param>
/// <param name="error">The open generic error, such as <c>typeof(NotFound&lt;&gt;)</c>.</param>
/// <param name="typeParameters">
/// The name of the type parameter of <paramref name="template"/> that the error is about. With <see cref="Subject"/> set,
/// the names of the type parameters that close <see cref="Subject"/>, in order.
/// </param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class TemplateUsesErrorAttribute(Type template, Type error, params string[] typeParameters) : Attribute
{
    /// <summary>The open generic class that creates the error.</summary>
    public Type Template { get; } = template;

    /// <summary>The open generic error.</summary>
    public Type Error { get; } = error;

    /// <summary>The names of the type parameters of <see cref="Template"/>.</summary>
    public IReadOnlyList<string> TypeParameters { get; } = typeParameters;

    /// <summary>
    /// The open generic type that the error is about, such as <c>typeof(RoleGrant&lt;,&gt;)</c> for
    /// <c>new NotFound&lt;RoleGrant&lt;TSeatId, TRoleId&gt;&gt;()</c>. Null when the error is about a type parameter.
    /// </summary>
    public Type? Subject { get; set; }
}

/// <summary>
/// A code that a value object of the assembly adds in <c>Validate(ValidationErrorBuilder)</c>. The generator of DTS.DDD writes
/// one attribute for each <c>errors.Add(message, property, code, ...)</c> with a code of constants. The generator follows
/// a method of the same project that <c>Validate</c> passes the builder to. <c>SchemaErrorCodes</c> of
/// DTS.DDD.HotChocolate lists the code as an <see cref="InvalidError"/>.
/// </summary>
/// <param name="code">The full code, such as <c>Clients.Website-Invalid</c>.</param>
/// <param name="message">The English text with its placeholders, or null when the text is not built from constants.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class UsesValidationCodeAttribute(string code, string? message) : Attribute
{
    /// <summary>The full code.</summary>
    public string Code { get; } = code;

    /// <summary>The English text, or null.</summary>
    public string? Message { get; } = message;
}

/// <summary>
/// The errors that the core makes without an <c>[ErrorCode]</c> record: the <c>Access.*</c> refusals of
/// <see cref="ToolkitRefusals"/>, the <c>Validation.*</c> codes of <see cref="RuleFailures"/>, <c>Validation.Value-Invalid</c>
/// and <c>Result.NotSet</c>. The English texts are the neutral texts of <c>DTS.DDD.Localization</c>.
/// </summary>
internal sealed class ToolkitErrorCatalog : IErrorCatalog
{
    public static IEnumerable<Error> Errors =>
    [
        .. ToolkitRefusals.Codes.Select(ToolkitRefusals.Refuse),
        new InvalidError(Results.Errors.ValueInvalidCode, "{" + ValidationError.ValueObjectArgument + "} is not valid."),
        .. Rules.Select(static rule => new InvalidError(rule.Code, rule.Message)),
        new UnexpectedError(Result<object>.DefaultCode, "A result was never set."),
    ];

    // The FromValidation path of the GraphQL error filter writes the code of the first failure to extensions.code.
    private static readonly (string Code, string Message)[] Rules =
    [
        (RuleFailures.NotNullCode, "'{PropertyName}' must not be null."),
        (RuleFailures.NullCode, "'{PropertyName}' must be null."),
        (RuleFailures.NotEmptyCode, "'{PropertyName}' must not be empty."),
        (RuleFailures.EmptyCode, "'{PropertyName}' must be empty."),
        (RuleFailures.LengthCode, "'{PropertyName}' must be between {MinLength} and {MaxLength} characters. You entered {TotalLength} characters."),
        (RuleFailures.ExactLengthCode, "'{PropertyName}' must be {MaxLength} characters long. You entered {TotalLength} characters."),
        (RuleFailures.MinimumLengthCode, "'{PropertyName}' must be at least {MinLength} characters long. You entered {TotalLength} characters."),
        (RuleFailures.MaximumLengthCode, "'{PropertyName}' must be at most {MaxLength} characters long. You entered {TotalLength} characters."),
        (RuleFailures.MatchesCode, "'{PropertyName}' is not in the correct format."),
        (RuleFailures.EmailAddressCode, "'{PropertyName}' is not a valid email address."),
        (RuleFailures.EqualCode, "'{PropertyName}' must be equal to '{ComparisonValue}'."),
        (RuleFailures.NotEqualCode, "'{PropertyName}' must not be equal to '{ComparisonValue}'."),
        (RuleFailures.GreaterThanCode, "'{PropertyName}' must be greater than '{ComparisonValue}'."),
        (RuleFailures.GreaterThanOrEqualCode, "'{PropertyName}' must be greater than or equal to '{ComparisonValue}'."),
        (RuleFailures.LessThanCode, "'{PropertyName}' must be less than '{ComparisonValue}'."),
        (RuleFailures.LessThanOrEqualCode, "'{PropertyName}' must be less than or equal to '{ComparisonValue}'."),
        (RuleFailures.InclusiveBetweenCode, "'{PropertyName}' must be between {From} and {To}. You entered {AttemptedValue}."),
        (RuleFailures.ExclusiveBetweenCode, "'{PropertyName}' must be between {From} and {To} (exclusive). You entered {AttemptedValue}."),
        (RuleFailures.EnumCode, "'{PropertyName}' has a range of values which does not include '{AttemptedValue}'."),
        (RuleFailures.MustCode, "The specified condition was not met for '{PropertyName}'."),
    ];
}
