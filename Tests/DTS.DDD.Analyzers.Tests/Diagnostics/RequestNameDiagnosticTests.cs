namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>DDD00124, off by default: a command ends in <c>Command</c>, and a query ends in <c>Query</c>.</summary>
public class RequestNameDiagnosticTests
{
    private const string Requests =
        """
        using DTS.DDD.Mediator;
        using DTS.DDD.Results;

        namespace Harbor.Boards;

        public sealed record RenameBoard(string Name) : ICommand;

        public sealed record EditBoardCommand(string Name) : IResultCommand<string>;

        public sealed record ListBoards : IQuery<int>;

        public sealed record ListBoardQuery : IResultQuery<int>;

        public abstract record BoardRequest : ICommand;
        """;

    [Fact]
    public void The_diagnostic_is_off_by_default()
        => GeneratorTestHost.Create(Requests)
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .RunCore()
            .AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00124");

    [Fact]
    public void Turned_on_it_reports_each_request_whose_name_lacks_its_kind()
    {
        var outcome = GeneratorTestHost.Create(Requests)
            .WithEnabled("DDD00124")
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .RunCore();

        outcome.AnalyzerDiagnostics.Where(diagnostic => diagnostic.Id == "DDD00124")
            .Select(diagnostic => diagnostic.GetMessage())
            .Should().BeEquivalentTo(
                "'RenameBoard' is a command. Name it 'RenameBoardCommand'.",
                "'ListBoards' is a query. Name it 'ListBoardsQuery'.");
    }
}
