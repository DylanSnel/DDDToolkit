namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// DDD00122: <c>LoadAsync</c> on a GreenDonut DataLoader of <c>Result</c> values. The test declares the GreenDonut
/// interface itself, because the analyzer looks the interface up by name.
/// </summary>
public class ResultDataLoaderDiagnosticTests
{
    private const string GreenDonut =
        """
        using System.Threading;
        using System.Threading.Tasks;

        namespace GreenDonut;

        public interface IDataLoader<in TKey, TValue>
        {
            Task<TValue?> LoadAsync(TKey key, CancellationToken cancellationToken = default);
        }

        public static class DataLoaderExtensions
        {
            public static Task<TValue> LoadRequiredAsync<TKey, TValue>(this IDataLoader<TKey, TValue> loader, TKey key, CancellationToken cancellationToken = default)
                => loader.LoadAsync(key, cancellationToken)!;
        }
        """;

    private static GeneratorRunOutcome Run(string body)
        => GeneratorTestHost.Create(GreenDonut, "GreenDonut.cs")
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .WithSource(
                $$"""
                using System;
                using System.Threading.Tasks;
                using GreenDonut;
                using DTS.DDD.Results;

                namespace Harbor.Seats;

                public sealed record Seat(Guid Id);

                public interface ISeatByIdDataLoader : IDataLoader<Guid, Result<Seat>>;

                public interface ISeatNameDataLoader : IDataLoader<Guid, string>;

                public static class Reader
                {
                    public static async Task<object?> Run(ISeatByIdDataLoader seats, ISeatNameDataLoader names, Guid id)
                    {
                        {{body}}
                    }
                }
                """,
                "Reader.cs")
            .RunCore();

    [Fact]
    public void LoadAsync_on_a_loader_of_results_is_reported()
        => Run("return await seats.LoadAsync(id);").ShouldHaveDiagnostic("DDD00122", at: "seats.LoadAsync(id)");

    [Theory]
    [InlineData("return await seats.LoadRequiredAsync(id);")]
    [InlineData("return await names.LoadAsync(id);")]
    public void LoadRequiredAsync_and_a_loader_of_plain_values_report_nothing(string body)
        => Run(body).AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00122");
}
