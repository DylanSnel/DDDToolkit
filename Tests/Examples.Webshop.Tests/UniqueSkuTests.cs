using DTS.DDD.Exceptions;
using DTS.DDD.Results;
using DTS.DDD.Validation;
using Examples.Hosting;
using Examples.Webshop.Catalog;
using Examples.Webshop.Catalog.Domain.Products;
using Examples.Webshop.SharedKernel;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Examples.Webshop.Tests;

/// <summary><c>[Unique]</c> on <c>Product.Sku</c> makes a unique index. The database refuses a second product with the same SKU.</summary>
public sealed class UniqueSkuTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("examples-webshop-").FullName;

    [Fact]
    public async Task A_second_product_with_the_sku_is_refused_with_the_duplicate_of_product()
    {
        await using var provider = CatalogOn(ModuleDatabase.Sqlite(_directory));
        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<CatalogContext>().Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        }

        await ListAsync(provider, "ROPE-10");
        var second = () => ListAsync(provider, "ROPE-10");

        var refused = (await second.Should().ThrowAsync<ErrorException>()).Which.Error;
        refused.Should().BeAssignableTo<ConflictError>();
        refused.Code.Should().Be("Catalog.Product.Duplicate");
    }

    private static async Task ListAsync(ServiceProvider provider, string sku)
    {
        await using var scope = provider.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogContext>();
        new Money(12.50m, Money.Euro).TryToValid(out var price, out _).Should().BeTrue();

        catalog.Products.Add(new Product(ProductId.Create(), sku, "Rope", price!));
        await catalog.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static ServiceProvider CatalogOn(ModuleDatabase database)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCatalogModule(ModuleHost.InProcess(database));
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
