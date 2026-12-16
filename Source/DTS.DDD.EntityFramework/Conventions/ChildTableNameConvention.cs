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
public sealed class ChildTableNameConvention : IModelFinalizingConvention
{
    /// <inheritdoc />
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (entityType.FindOwnership() is not { IsUnique: false, PrincipalToDependent: { } navigation } ownership
                || entityType.GetTableNameConfigurationSource() is ConfigurationSource.Explicit or ConfigurationSource.DataAnnotation
                || entityType.GetTableName() is null)
            {
                continue;
            }

            entityType.Builder.ToTable(ownership.PrincipalEntityType.ClrType.Name + navigation.Name);
        }
    }
}
