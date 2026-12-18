using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace DTS.DDD.EntityFramework.Conventions;

/// <summary>
/// Names the table of an owned collection after its owner and the navigation, such as <c>TenantOnboardingSteps</c> for
/// <c>TenantOnboarding.Steps</c>. Entity Framework names such a table after the class of the child, such as
/// <c>OnboardingStepEntry</c>. The convention skips a table that the context names with <c>ToTable</c>.
/// </summary>
/// <remarks>
/// A naming convention, such as <c>UseSnakeCaseNamingConvention()</c> of EFCore.NamingConventions, rewrites the table
/// name before this convention runs. The convention writes the new name in the same form: snake case, lower case, upper
/// case or camel case. It keeps the table name when no form fits the other table and column names of the model.
/// </remarks>
public sealed class ChildTableNameConvention : IModelFinalizingConvention
{
    private static readonly Func<string, string>[] Forms =
    [
        name => name,
        Snake,
        name => Snake(name).ToUpperInvariant(),
        name => name.ToLowerInvariant(),
        name => name.ToUpperInvariant(),
        name => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1),
    ];

    /// <inheritdoc />
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        Func<string, string>? form = null;
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (entityType.FindOwnership() is not { IsUnique: false, PrincipalToDependent: { } navigation } ownership
                || entityType.GetTableNameConfigurationSource() is ConfigurationSource.Explicit or ConfigurationSource.DataAnnotation
                || entityType.GetTableName() is not { } current
                || entityType.GetDefaultTableName() is not { } byClass)
            {
                continue;
            }

            form ??= FormOf(modelBuilder.Metadata);
            if (form is null)
            {
                return;
            }

            if (!string.Equals(form(byClass), current, StringComparison.Ordinal))
            {
                continue;
            }

            entityType.Builder.ToTable(form(ownership.PrincipalEntityType.ClrType.Name + navigation.Name));
        }
    }

    // The form that maps the default name of every column that no HasColumnName names to its name in the model.
    // "Status" becomes "status" in snake case and in lower case alike, so a form must fit every column. Table names
    // are no evidence, because a DbSet gives the table its name.
    private static Func<string, string>? FormOf(IConventionModel model)
    {
        var names = new List<(string ByDefault, string Current)>();
        foreach (var entityType in model.GetEntityTypes())
        {
            if (entityType.GetTableNameConfigurationSource() is ConfigurationSource.Explicit or ConfigurationSource.DataAnnotation
                || entityType.GetTableName() is not { } table)
            {
                continue;
            }

            var storeObject = StoreObjectIdentifier.Table(table, entityType.GetSchema());
            foreach (var property in entityType.GetDeclaredProperties())
            {
                if (property.GetColumnNameConfigurationSource() is ConfigurationSource.Explicit or ConfigurationSource.DataAnnotation
                    || property.GetColumnName(storeObject) is not { } column
                    || property.GetDefaultColumnName(storeObject) is not { } columnByDefault)
                {
                    continue;
                }

                names.Add((columnByDefault, column));
            }
        }

        return Forms.FirstOrDefault(form => names.TrueForAll(name => string.Equals(form(name.ByDefault), name.Current, StringComparison.Ordinal)));
    }

    // The rule of SnakeCaseNameRewriter in EFCore.NamingConventions: OrderLine becomes order_line.
    private static string Snake(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        UnicodeCategory? previous = null;
        for (var index = 0; index < name.Length; index++)
        {
            var current = name[index];
            if (current == '_')
            {
                builder.Append('_');
                previous = null;
                continue;
            }

            var category = char.GetUnicodeCategory(current);
            switch (category)
            {
                case UnicodeCategory.UppercaseLetter:
                case UnicodeCategory.TitlecaseLetter:
                    if (previous is UnicodeCategory.SpaceSeparator or UnicodeCategory.LowercaseLetter
                        || (previous is not null and not UnicodeCategory.DecimalDigitNumber
                            && index > 0 && index + 1 < name.Length && char.IsLower(name[index + 1])))
                    {
                        builder.Append('_');
                    }

                    current = char.ToLowerInvariant(current);
                    break;
                case UnicodeCategory.LowercaseLetter:
                case UnicodeCategory.DecimalDigitNumber:
                    if (previous == UnicodeCategory.SpaceSeparator)
                    {
                        builder.Append('_');
                    }

                    break;
                default:
                    if (previous is not null)
                    {
                        previous = UnicodeCategory.SpaceSeparator;
                    }

                    continue;
            }

            builder.Append(current);
            previous = category;
        }

        return builder.ToString();
    }
}
