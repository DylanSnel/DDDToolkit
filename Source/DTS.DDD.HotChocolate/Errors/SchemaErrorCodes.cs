using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Results;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Errors;

/// <summary>
/// One error code that a schema can return, as <see cref="SchemaErrorCodes.ToJson"/> writes it to
/// <c>error-codes.json</c>.
/// </summary>
/// <param name="Code">The code with its prefix, such as <c>Harbor.Berth.Taken</c>. The error filter writes it to <c>extensions.code</c>.</param>
/// <param name="Kind">
/// The kind of the error base, spelled as the error filter writes it to <c>extensions.kind</c>, such as
/// <c>CONFLICT</c> for a <see cref="ConflictError"/>.
/// </param>
/// <param name="Message">The English message, with its placeholders, such as <c>Berth {Berth} is taken.</c>.</param>
/// <param name="Field">The input that the error names, such as the <c>Field</c> of <c>[ErrorCode]</c>, or <see langword="null"/>.</param>
public sealed record SchemaErrorCode(string Code, string Kind, string Message, string? Field);

/// <summary>
/// The error codes that the assemblies that build a schema can return, for a frontend build that turns the codes
/// into a TypeScript union:
/// <code>
/// var executor = await services.GetRequiredService&lt;IRequestExecutorProvider&gt;().GetExecutorAsync();
/// File.WriteAllText("error-codes.json", SchemaErrorCodes.ToJson(SchemaErrorCodes.For(executor.Schema)));
/// </code>
/// </summary>
/// <remarks>
/// <para>
/// <see cref="For(ISchemaDefinition)"/> starts at the assemblies of the schema's types and resolvers. For example, the assembly of a
/// <c>[Query]</c> method and the assembly of the record a field returns. From there it follows every assembly
/// reference, so the application and domain projects that the API project references are read as well. Assemblies
/// whose name starts with <c>System</c>, <c>Microsoft</c>, <c>netstandard</c> or <c>mscorlib</c> are not followed.
/// </para>
/// <para>
/// The list holds five sources of codes from these assemblies:
/// </para>
/// <list type="bullet">
/// <item><description>
/// Every record with <c>[ErrorCode]</c>, with the prefix of its assembly in front of the code, such as
/// <c>Harbor.Berth.Taken</c>.
/// </description></item>
/// <item><description>
/// Every error of an <see cref="IErrorCatalog"/> that <c>[assembly: ErrorCatalog]</c> names, with the code as the
/// catalog writes it. The core lists <c>Access.Refused</c> and the other <c>Access.*</c> refusals, the
/// <c>Validation.*</c> codes, <c>Validation.Value-Invalid</c> and <c>Result.NotSet</c> this way. This package lists
/// the code of <see cref="ConcurrencyConflictError"/>.
/// </description></item>
/// <item><description>
/// Every closed generic error that <c>[assembly: UsesError]</c> names, such as <c>NotFound&lt;Vessel&gt;</c> with the
/// code <c>Harbor.Vessel.NotFound</c>. The prefix comes from the assembly of <c>Vessel</c>, as <see cref="ErrorNames"/>
/// reads it. The generator writes the attribute for each <c>new NotFound&lt;Vessel&gt;(...)</c> in the source. The
/// message has a placeholder for each string argument, such as <c>The vessel is {State}, so it cannot {Action}.</c>.
/// </description></item>
/// <item><description>
/// Every generic error that <c>[assembly: TemplateUsesError]</c> of a package names, for each class of the application that
/// derives from the package's generic class. A class that derives from <c>ClientService&lt;Client, ClientId, ClientContact, ...&gt;</c>
/// adds the code of <c>NotFound&lt;ClientContact&gt;</c>. The generator writes the attribute into the package.
/// </description></item>
/// <item><description>
/// Every code that <c>[assembly: UsesValidationCode]</c> names. The generator writes the attribute for each code that the
/// <c>Validate</c> of a value object adds, such as <c>Clients.Website-Invalid</c>. A code that one of the other
/// sources has is in the list once, with the message and the field of that source.
/// </description></item>
/// </list>
/// <para>
/// An error that code creates with its constructor, such as <c>new NotFoundError("Gallery.Room.Closed", "...")</c>,
/// and that no catalog lists, is not in the list.
/// </para>
/// </remarks>
public static class SchemaErrorCodes
{
    private static readonly string[] FrameworkPrefixes = ["System", "Microsoft", "netstandard", "mscorlib"];

    private static readonly string AbstractionsName = typeof(ErrorCodeAttribute).Assembly.GetName().Name!;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        // A message holds quotes and apostrophes as they are, so the file reads like the attribute.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// The error codes of the assemblies that build <paramref name="schema"/>, ordered by code. The kind is spelled
    /// as <c>AddDDDToolkitEnumValues</c> spells the schema's enum values, <c>NOT_FOUND</c> by default.
    /// </summary>
    /// <param name="schema">The schema, such as <c>executor.Schema</c>.</param>
    public static IReadOnlyList<SchemaErrorCode> For(ISchemaDefinition schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        return For(RootAssemblies(schema), Spelling(schema));
    }

    /// <summary>
    /// The error codes of the schemas named <paramref name="schemaNames"/>, each code once, ordered by code. For the
    /// source schemas that a gateway composes:
    /// <code>
    /// var names = app.Services.GetRequiredService&lt;InMemoryFusionSchemas&gt;().SourceSchemaNamesOf("user");
    /// var codes = await SchemaErrorCodes.ForAsync(app.Services.GetRequiredService&lt;IRequestExecutorProvider&gt;(), names);
    /// </code>
    /// </summary>
    /// <param name="executors">The application's <see cref="IRequestExecutorProvider"/>.</param>
    /// <param name="schemaNames">The names the schemas were registered under with <c>AddGraphQL(name)</c>.</param>
    /// <param name="cancellationToken">Stops waiting for a schema to be built.</param>
    public static async ValueTask<IReadOnlyList<SchemaErrorCode>> ForAsync(
        IRequestExecutorProvider executors,
        IEnumerable<string> schemaNames,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(executors);
        ArgumentNullException.ThrowIfNull(schemaNames);

        var schemas = new List<ISchemaDefinition>();
        foreach (var name in schemaNames)
        {
            var executor = await executors.GetExecutorAsync(name, cancellationToken).ConfigureAwait(false);
            schemas.Add(executor.Schema);
        }

        // One schema can have a value object, and another schema the record with the same code. For reads the assemblies of
        // both schemas together and lists the record.
        var codes = schemas.GroupBy(Spelling).SelectMany(group => For(group.SelectMany(RootAssemblies), group.Key));
        return [.. codes.Distinct().OrderBy(code => code.Code, StringComparer.Ordinal).ThenBy(code => code.Kind, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The error codes of <paramref name="assemblies"/> and of every assembly they reference, ordered by code. For a
    /// host that has no schema to start from.
    /// </summary>
    /// <param name="assemblies">The assemblies to start at.</param>
    /// <param name="kindSpelling">How the kind is spelled. The default is the spelling of HotChocolate, <c>NOT_FOUND</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kindSpelling"/> is not one of the two spellings.</exception>
    public static IReadOnlyList<SchemaErrorCode> For(IEnumerable<Assembly> assemblies, EnumValueSpelling kindSpelling = EnumValueSpelling.UpperSnakeCase)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        EnumValueSpellings.Checked(kindSpelling, nameof(kindSpelling));

        var referenced = Referenced(assemblies);
        var records = referenced
            .Where(ReferencesAbstractions)
            .SelectMany(LoadableTypes)
            .Select(type => (Type: type, Attribute: type.GetCustomAttribute<ErrorCodeAttribute>(inherit: false)))
            .Where(error => error.Attribute is not null && typeof(DTS.DDD.Results.Error).IsAssignableFrom(error.Type))
            .Select(error => new SchemaErrorCode(ErrorNames.CodeOf(error.Type.Assembly, error.Attribute!.Code), Kind(error.Type, kindSpelling), error.Attribute.Message, error.Attribute.Field));

        var declared = referenced
            .SelectMany(CatalogErrors)
            .Concat(referenced.SelectMany(UsedErrors).Concat(TemplateErrors(referenced)).Distinct().Select(Example).OfType<DTS.DDD.Results.Error>())
            .Select(error => new SchemaErrorCode(error.Code, Kind(error.GetType(), kindSpelling), error.Message, error.Field));

        var listed = records.Concat(declared).ToList();
        var known = listed.Select(error => error.Code).ToHashSet(StringComparer.Ordinal);
        var validation = referenced
            .SelectMany(SafeAttributes<UsesValidationCodeAttribute>)
            .Where(used => !known.Contains(used.Code))
            .GroupBy(used => used.Code, StringComparer.Ordinal)
            .Select(uses => new SchemaErrorCode(
                uses.Key,
                Kind(typeof(InvalidError), kindSpelling),
                uses.Select(used => used.Message).OfType<string>().Order(StringComparer.Ordinal).FirstOrDefault() ?? "The value is not valid.",
                null));

        return
        [
            .. listed
                .Concat(validation)
                .Distinct()
                .OrderBy(error => error.Code, StringComparer.Ordinal)
                .ThenBy(error => error.Kind, StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// <paramref name="codes"/> as the JSON array of <c>error-codes.json</c>, with two spaces of indentation and a
    /// line feed at each line end:
    /// <code>
    /// [
    ///   {
    ///     "code": "Harbor.Berth.Taken",
    ///     "kind": "CONFLICT",
    ///     "message": "Berth {Berth} is taken.",
    ///     "field": null
    ///   }
    /// ]
    /// </code>
    /// </summary>
    /// <param name="codes">The codes, such as the result of <see cref="For(ISchemaDefinition)"/>.</param>
    public static string ToJson(IEnumerable<SchemaErrorCode> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);

        return JsonSerializer.Serialize(codes.ToList(), Json).ReplaceLineEndings("\n") + "\n";
    }

    private static EnumValueSpelling Spelling(ISchemaDefinition schema)
        => schema.Services.GetService<SchemaEnumValueSpelling>()?.Spelling ?? EnumValueSpelling.UpperSnakeCase;

    // The assemblies of the classes that declare the schema's types, the runtime types they bind, and the members
    // that resolve their fields. HotChocolate's own types add their assemblies too, which hold no error records.
    private static IEnumerable<Assembly> RootAssemblies(ISchemaDefinition schema)
    {
        foreach (var type in schema.Types)
        {
            yield return type.GetType().Assembly;

            if (type is IRuntimeTypeProvider { RuntimeType: { } runtime } && runtime != typeof(object))
            {
                yield return runtime.Assembly;
            }

            if (type is ObjectType objectType)
            {
                foreach (var field in objectType.Fields)
                {
                    if (field.Member?.DeclaringType is { } declaring)
                    {
                        yield return declaring.Assembly;
                    }

                    if (field.ResolverMember?.DeclaringType is { } resolver)
                    {
                        yield return resolver.Assembly;
                    }
                }
            }
        }
    }

    private static List<Assembly> Referenced(IEnumerable<Assembly> roots)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var found = new List<Assembly>();
        var pending = new Stack<Assembly>(roots.Where(root => root is not null && !root.IsDynamic));

        while (pending.TryPop(out var assembly))
        {
            if (!seen.Add(assembly.FullName ?? assembly.GetName().Name!))
            {
                continue;
            }

            found.Add(assembly);
            foreach (var reference in assembly.GetReferencedAssemblies())
            {
                if (IsFramework(reference) || seen.Contains(reference.FullName))
                {
                    continue;
                }

                if (Load(reference) is { IsDynamic: false } loaded)
                {
                    pending.Push(loaded);
                }
            }
        }

        return found;
    }

    private static bool IsFramework(AssemblyName name)
        => name.Name is null || FrameworkPrefixes.Any(prefix => name.Name.StartsWith(prefix, StringComparison.Ordinal));

    // A reference the application does not ship, such as an analyzer's, is left out.
    private static Assembly? Load(AssemblyName name)
    {
        try
        {
            return Assembly.Load(name);
        }
        catch (Exception missing) when (missing is FileNotFoundException or FileLoadException or BadImageFormatException)
        {
            return null;
        }
    }

    // [ErrorCode] is in DTS.DDD.Abstractions, so an assembly with an error record references it.
    private static bool ReferencesAbstractions(Assembly assembly)
        => assembly.GetName().Name == AbstractionsName
           || assembly.GetReferencedAssemblies().Any(reference => reference.Name == AbstractionsName);

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException partly)
        {
            return partly.Types.OfType<Type>();
        }
    }

    // The errors of each IErrorCatalog that [assembly: ErrorCatalog] names.
    private static IEnumerable<DTS.DDD.Results.Error> CatalogErrors(Assembly assembly)
    {
        foreach (var attribute in SafeAttributes<ErrorCatalogAttribute>(assembly))
        {
            if (!typeof(IErrorCatalog).IsAssignableFrom(attribute.Catalog) || attribute.Catalog.ContainsGenericParameters)
            {
                continue;
            }

            var getter = attribute.Catalog.GetInterfaceMap(typeof(IErrorCatalog)).TargetMethods.Single(method => method.Name.EndsWith("get_Errors", StringComparison.Ordinal));
            if (getter.Invoke(null, null) is IEnumerable<DTS.DDD.Results.Error> errors)
            {
                foreach (var error in errors)
                {
                    yield return error;
                }
            }
        }
    }

    // Each closed generic error that [assembly: UsesError] names.
    private static IEnumerable<Type> UsedErrors(Assembly assembly)
        => SafeAttributes<UsesErrorAttribute>(assembly).Select(attribute => attribute.Error);

    // Each generic error that [assembly: TemplateUsesError] names, closed over the type arguments of each class that derives
    // from the template, such as NotFound<ClientContact> for a class that derives from ClientService<..., ClientContact, ...>.
    private static IEnumerable<Type> TemplateErrors(IReadOnlyCollection<Assembly> assemblies)
    {
        var uses = assemblies.SelectMany(SafeAttributes<TemplateUsesErrorAttribute>).ToLookup(attribute => attribute.Template);
        if (uses.Count == 0)
        {
            yield break;
        }

        foreach (var type in assemblies.Where(ReferencesAbstractions).SelectMany(LoadableTypes))
        {
            for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
            {
                if (!parent.IsGenericType || parent.ContainsGenericParameters)
                {
                    continue;
                }

                var template = parent.GetGenericTypeDefinition();
                foreach (var use in uses[template])
                {
                    var names = template.GetGenericArguments();
                    var arguments = use.TypeParameters
                        .Select(name => parent.GetGenericArguments()[Array.FindIndex(names, parameter => parameter.Name == name)])
                        .ToArray();

                    yield return use.Error.MakeGenericType(use.Subject?.MakeGenericType(arguments) ?? arguments[0]);
                }
            }
        }
    }

    // An instance of a closed generic error. A string argument gets the placeholder of its name, such as {State}, and every
    // other argument its default.
    private static DTS.DDD.Results.Error? Example(Type error)
    {
        if (!typeof(DTS.DDD.Results.Error).IsAssignableFrom(error) || error.ContainsGenericParameters)
        {
            return null;
        }

        var constructor = error.GetConstructors().OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();
        var arguments = constructor?.GetParameters()
            .Select(parameter => parameter.ParameterType == typeof(string)
                ? "{" + char.ToUpperInvariant(parameter.Name![0]) + parameter.Name[1..] + "}"
                : parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null)
            .ToArray();

        return (DTS.DDD.Results.Error?)constructor?.Invoke(arguments);
    }

    private static IEnumerable<TAttribute> SafeAttributes<TAttribute>(Assembly assembly)
        where TAttribute : Attribute
    {
        try
        {
            return [.. assembly.GetCustomAttributes<TAttribute>()];
        }
        catch (Exception missing) when (missing is FileNotFoundException or FileLoadException or TypeLoadException)
        {
            return [];
        }
    }

    private static string Kind(Type error, EnumValueSpelling spelling)
    {
        var kind = error switch
        {
            _ when typeof(InvalidError).IsAssignableFrom(error) => ErrorKind.Invalid,
            _ when typeof(NotPermittedError).IsAssignableFrom(error) => ErrorKind.NotPermitted,
            _ when typeof(NotFoundError).IsAssignableFrom(error) => ErrorKind.NotFound,
            _ when typeof(ConflictError).IsAssignableFrom(error) => ErrorKind.Conflict,
            _ => ErrorKind.Unexpected,
        };

        return EnumValueSpellings.Spell(kind.ToString(), spelling);
    }
}
