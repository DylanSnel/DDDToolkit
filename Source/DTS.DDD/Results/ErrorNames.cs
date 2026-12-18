using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using DTS.DDD.Abstractions.Attributes;

namespace DTS.DDD.Results;

/// <summary>
/// The prefix and the name that the generic errors, such as <see cref="NotFound{T}"/>, put in their code for a type.
/// </summary>
public static class ErrorNames
{
    private const string ModuleMetadata = "DDD_Module";

    private const string PrefixMetadata = "DDD_ErrorPrefix";

    private static readonly ConcurrentDictionary<Type, (string? Prefix, string Name)> Cache = new();

    /// <summary>
    /// The prefix of the codes for <paramref name="type"/>: <see cref="ErrorNameAttribute.Prefix"/> on the type, then
    /// <see cref="ModuleAttribute.ErrorPrefix"/> of its assembly, then the MSBuild property <c>DDD_ErrorPrefix</c> of its
    /// project, then the module's name in kebab case. Null when none of these is set.
    /// </summary>
    public static string? PrefixOf(Type type) => Of(type).Prefix;

    /// <summary>
    /// The name of <paramref name="type"/> in a code: <see cref="ErrorNameAttribute.Name"/>, or the type's name in
    /// kebab case without the suffix <c>Aggregate</c> (<c>SeatAggregate</c> gives <c>seat</c>).
    /// </summary>
    public static string NameOf(Type type) => Of(type).Name;

    /// <summary>
    /// The code for <paramref name="type"/> from <paramref name="shape"/>, in which <c>{0}</c> stands for the name:
    /// <c>CodeOf(typeof(SeatAggregate), "{0}-not-found")</c> gives <c>tenancy.seat-not-found</c>. The code has no
    /// prefix when the type has none.
    /// </summary>
    public static string CodeOf(Type type, string shape)
    {
        var (prefix, name) = Of(type);
        var code = string.Format(System.Globalization.CultureInfo.InvariantCulture, shape, name);
        return prefix is null ? code : prefix + "." + code;
    }

    /// <summary>The kebab case of a name: <c>SiteDiary</c> gives <c>site-diary</c>, <c>order management</c> gives <c>order-management</c>.</summary>
    public static string Kebab(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        var previous = '\0';
        var pendingBreak = false;
        foreach (var character in name.Trim())
        {
            if (!char.IsLetterOrDigit(character))
            {
                pendingBreak = builder.Length > 0;
                previous = character;
                continue;
            }

            if (pendingBreak || (char.IsUpper(character) && (char.IsLower(previous) || char.IsDigit(previous))))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(character));
            pendingBreak = false;
            previous = character;
        }

        return builder.ToString();
    }

    private static (string? Prefix, string Name) Of(Type type)
        => Cache.GetOrAdd(type, static type =>
        {
            var named = type.GetCustomAttribute<ErrorNameAttribute>(inherit: true);
            var name = named?.Name ?? DefaultName(type);
            var prefix = named?.Prefix ?? ModulePrefixOf(type.Assembly);
            return (string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim(), name);
        });

    private static string DefaultName(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        if (tick >= 0)
        {
            name = name[..tick];
        }

        if (name.Length > "Aggregate".Length && name.EndsWith("Aggregate", StringComparison.Ordinal))
        {
            name = name[..^"Aggregate".Length];
        }

        return Kebab(name);
    }

    private static string? ModulePrefixOf(Assembly assembly)
    {
        var module = assembly.GetCustomAttribute<ModuleAttribute>();
        if (module?.ErrorPrefix is { } explicitPrefix)
        {
            return explicitPrefix;
        }

        if (Metadata(assembly, PrefixMetadata) is { } buildPrefix)
        {
            return buildPrefix;
        }

        return module is not null ? Kebab(module.Name)
            : Metadata(assembly, ModuleMetadata) is { } built ? Kebab(built)
            : null;
    }

    private static string? Metadata(Assembly assembly, string key)
        => assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(metadata => metadata.Key == key && !string.IsNullOrWhiteSpace(metadata.Value))?.Value;
}
