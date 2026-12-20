namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>DDD00129: <c>[RateLimited]</c> names a constant of a class marked <c>[RateLimits]</c>.</summary>
public class RateLimitedDiagnosticTests
{
    private const string Requests =
        """
        using DTS.DDD.Mediator;
        using DTS.DDD.RateLimiting;

        namespace Harbor.Boards;

        [RateLimits]
        public static class HarborRateLimits
        {
            [FixedWindow(Permits = 30, WindowSeconds = 300)]
            public const string PublicLookup = "public-lookup";
        }

        public static class Names
        {
            public const string Search = "search";
        }

        [RateLimited(HarborRateLimits.PublicLookup)]
        public sealed record GetBoardQuery(string Name) : IQuery<int>;

        [RateLimited("public-lookup")]
        public sealed record ListBoardsQuery : IQuery<int>;

        [RateLimited(Names.Search)]
        public sealed record SearchBoardsQuery(string Text) : IQuery<int>;
        """;

    [Fact]
    public void It_reports_a_string_and_a_constant_of_a_class_without_RateLimits()
    {
        var outcome = GeneratorTestHost.Create(Requests)
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .RunCore();

        outcome.AnalyzerDiagnostics.Where(diagnostic => diagnostic.Id == "DDD00129")
            .Select(diagnostic => diagnostic.GetMessage())
            .Should().BeEquivalentTo(
                "[RateLimited] on 'ListBoardsQuery' names '\"public-lookup\"', which is no constant of a [RateLimits] class. Name a constant of a static class marked [RateLimits], such as [RateLimited(MyRateLimits.PublicLookup)].",
                "[RateLimited] on 'SearchBoardsQuery' names 'Names.Search', which no [RateLimits] class declares. Name a constant of a static class marked [RateLimits], such as [RateLimited(MyRateLimits.PublicLookup)].");
    }
}
