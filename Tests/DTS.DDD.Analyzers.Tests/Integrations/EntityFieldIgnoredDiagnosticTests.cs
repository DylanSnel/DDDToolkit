namespace DTS.DDD.Analyzers.Tests.Integrations;

/// <summary>DDD00130: Ignore() in the type of an entity, where [Bookkeeping] or [Internal] on the member is the convention.</summary>
public class EntityFieldIgnoredDiagnosticTests
{
    private const string Source =
        """
        using System;
        using DTS.DDD.Abstractions.Attributes;
        using HotChocolate.Types;

        namespace Harbor.Boards;

        [EntityId<Guid>("BRD")]
        public readonly partial record struct BoardId;

        [AggregateRoot<BoardId>]
        public partial class Board
        {
            public Board(BoardId id) : base(id) { }

            public string Name { get; private set; } = "";

            public int DeleteAttempts { get; private set; }

            public string Title() => Name;
        }

        public sealed class Listing
        {
            public string Secret { get; set; } = "";
        }

        public static class BoardTypeConfiguration
        {
            public static void Configure(IObjectTypeDescriptor<Board> descriptor)
            {
                descriptor.Field(board => board.DeleteAttempts).Ignore();
                descriptor.Field(board => board.Title()).Ignore();
                descriptor.Field(board => board.Name).Ignore(false);
            }
        }

        public sealed class ListingType : ObjectType<Listing>
        {
            protected override void Configure(IObjectTypeDescriptor<Listing> descriptor)
                => descriptor.Field(listing => listing.Secret).Ignore();
        }
        """;

    private static IReadOnlyList<string> Messages()
        => GeneratorTestHost.Create(Source)
            .WithHotChocolate()
            .WithAnalyzers(new DTS.DDD.HotChocolate.Analyzers.EntityFieldIgnoredAnalyzer())
            .RunCore()
            .AnalyzerDiagnostics.Where(diagnostic => diagnostic.Id == "DDD00130")
            .Select(diagnostic => diagnostic.GetMessage())
            .ToList();

    [Fact]
    public void It_reports_Field_Ignore_on_an_entity_only()
        => Messages().Should().Equal(
            "'BoardTypeConfiguration' hides 'DeleteAttempts' of the entity 'Board' with Ignore(). Put [Internal] or [Bookkeeping] on 'DeleteAttempts'. A member of a package's template gets the attribute in the package.",
            "'BoardTypeConfiguration' hides 'Title' of the entity 'Board' with Ignore(). Put [Internal] or [Bookkeeping] on 'Title'. A member of a package's template gets the attribute in the package.");
}
