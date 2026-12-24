using DTS.DDD.Exceptions;
using DTS.DDD.HotChocolate.Authorization;
using DTS.DDD.HotChocolate.Paging;
using DTS.DDD.Results;
using Gallery.Application;
using GreenDonut;
using GreenDonut.Data;
using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Resolvers;
using HotChocolate.Types;
using HotChocolate.Types.Composite;
using HotChocolate.Types.Pagination;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gallery.Api;

// The gallery's GraphQL types, declared over the application's records the way a module's API project declares
// them: no output record of its own, no mapping, and nothing said about nullability.

/// <summary>What the gallery registers besides its schema.</summary>
public static class GalleryModule
{
    /// <summary>The name of the gallery's source schema.</summary>
    public const string SchemaName = "gallery";

    /// <summary>
    /// The gallery's services: its queries, and who answers for a permission on an exhibit. A test that wants to say what
    /// the caller holds registers its own <see cref="GalleryDesk"/> first.
    /// </summary>
    public static IServiceCollection AddGalleryServices(this IServiceCollection services, bool answersForExhibits = true)
    {
        services.TryAddSingleton<GalleryDesk>();

        if (answersForExhibits)
        {
            services.AddScoped<IFieldPermissions<ExhibitOverview>, ExhibitFieldPermissions>();
        }

        return services;
    }
}

/// <summary>An exhibit: the application's record, with what a schema adds to it.</summary>
[ObjectType<ExhibitOverview>]
[EntityKey("id")]
public static partial class ExhibitType
{
    static partial void Configure(IObjectTypeDescriptor<ExhibitOverview> descriptor) => descriptor.Name("Exhibit");

    /// <summary>A resolver that answers a text which is never null.</summary>
    public static string GetCaption([Parent] ExhibitOverview exhibit) => $"{exhibit.Title} ({exhibit.Year})";

    /// <summary>Who looks after it: another module's entity, named by its key.</summary>
    [BindMember(nameof(ExhibitOverview.CuratorId))]
    public static ReferencedCurator GetCurator([Parent] ExhibitOverview exhibit) => new(exhibit.CuratorId);

    /// <summary>A resolver that answers a list which is never null, of items that never are.</summary>
    public static IReadOnlyList<LoanOverview> GetLoans([Parent] ExhibitOverview exhibit, [Service] GalleryDesk desk) => desk.LoansOf(exhibit.Id);

    /// <summary>What it is insured for: only for a caller that holds the permission on this exhibit.</summary>
    [Authorize(GalleryPermissions.ViewValuations)]
    public static int GetValuation([Parent] ExhibitOverview exhibit, [Service] GalleryDesk desk) => desk.ValuationOf(exhibit.Id);
}

/// <summary>A loan. No permission, so it is no entity, and its fields stay what the record says.</summary>
[ObjectType<LoanOverview>]
public static partial class LoanType
{
    static partial void Configure(IObjectTypeDescriptor<LoanOverview> descriptor) => descriptor.Name("Loan");

    /// <summary>A resolver of a type without a permission.</summary>
    public static int GetWeeks([Parent] LoanOverview loan) => loan.Days / 7;
}

/// <summary>A curator as the gallery knows one: by the permission alone.</summary>
public sealed record ReferencedCurator(int Id);

/// <summary>The type of that reference: an entity of which this schema has only the key.</summary>
[ObjectType<ReferencedCurator>]
[EntityKey("id")]
public static partial class ReferencedCuratorType
{
    static partial void Configure(IObjectTypeDescriptor<ReferencedCurator> descriptor) => descriptor.Name("Curator");
}

/// <summary>The gallery's root fields.</summary>
/// <summary>
/// The staff list's curator. Email is personal data, which the toolkit's conventions leave out. The type class shows it
/// with a resolver named like the property, which takes the place of the property's field.
/// </summary>
/// <remarks>
/// GetRoom is bound to Room with <c>[BindMember]</c>. HotChocolate's generator then ignores the field named room, and
/// that field is the resolver's own. The schema has no room.
/// </remarks>
[ObjectType<CuratorProfile>]
public static partial class CuratorProfileType
{
    public static string GetEmail([Parent] CuratorProfile curator) => curator.Email;

    [BindMember(nameof(CuratorProfile.Room))]
    public static string GetRoom([Parent] CuratorProfile curator) => curator.Room;
}

/// <summary>A room of the gallery.</summary>
public sealed record GalleryRoom(string Name);

/// <summary>The error of a room that is closed.</summary>
[DTS.DDD.Abstractions.Attributes.ErrorCode("Room.Closed", "The room is closed.")]
public sealed partial record RoomClosed : DTS.DDD.Results.NotFoundError;

public sealed record WallLabel(string Text);

public sealed record FloorPlan(string Text);

public sealed record OpeningHour(string Day);

/// <summary>A type class whose resolvers answer a result, as a handler of a module answers one.</summary>
[ObjectType<GalleryRoom>]
public static partial class GalleryRoomType
{
    /// <summary>A result of a value. A closed room has no capacity.</summary>
    public static DTS.DDD.Results.Result<int> GetCapacity([Parent] GalleryRoom room)
        => room.Name == "closed" ? new RoomClosed() : 40;

    /// <summary>A paged field over a query that returns a result of a page.</summary>
    [UseConnection(IncludeTotalCount = true)]
    public static async Task<PageConnection<LoanOverview>> GetLoanHistoryAsync([Parent] GalleryRoom room, PagingArguments paging, [Service] GalleryDesk desk)
        => await LoanPageAsync(room, desk).ToConnectionAsync();

    private static ValueTask<DTS.DDD.Results.Result<Page<LoanOverview>>> LoanPageAsync(GalleryRoom room, GalleryDesk desk)
        => new(room.Name == "closed"
            ? new RoomClosed()
            : DTS.DDD.Results.Result<Page<LoanOverview>>.Success(Page<LoanOverview>.Create([.. desk.LoansOf(1)], false, false, loan => loan.Lender, 2)));

    /// <summary>This field and <c>oldLabels</c> return the same connection type. Neither field counts.</summary>
    [UseConnection(IncludeTotalCount = false)]
    public static Task<PageConnection<WallLabel>> GetLabelsAsync([Parent] GalleryRoom room, PagingArguments paging)
        => Task.FromResult(PageOf(new WallLabel("north")));

    /// <inheritdoc cref="GetLabelsAsync"/>
    [UseConnection(IncludeTotalCount = false)]
    public static Task<PageConnection<WallLabel>> GetOldLabelsAsync([Parent] GalleryRoom room, PagingArguments paging)
        => Task.FromResult(PageOf(new WallLabel("south")));

    /// <summary>This field and <c>countedPlans</c> return the same connection type. Only <c>countedPlans</c> counts.</summary>
    [UseConnection(IncludeTotalCount = false)]
    public static Task<PageConnection<FloorPlan>> GetPlansAsync([Parent] GalleryRoom room, PagingArguments paging)
        => Task.FromResult(PageOf(new FloorPlan("ground floor")));

    /// <inheritdoc cref="GetPlansAsync"/>
    [UseConnection(IncludeTotalCount = true)]
    public static Task<PageConnection<FloorPlan>> GetCountedPlansAsync([Parent] GalleryRoom room, PagingArguments paging)
        => Task.FromResult(PageOf(new FloorPlan("first floor")));

    /// <summary>The paging options of the schema set whether this field counts.</summary>
    [UseConnection]
    public static Task<PageConnection<OpeningHour>> GetHoursAsync([Parent] GalleryRoom room, PagingArguments paging)
        => Task.FromResult(PageOf(new OpeningHour("Monday")));

    private static PageConnection<T> PageOf<T>(T item) => new(Page<T>.Create([item], false, false, _ => "1", 1));

    /// <summary>A result of a list, in a task.</summary>
    public static Task<DTS.DDD.Results.Result<IReadOnlyList<string>>> GetWallsAsync([Parent] GalleryRoom room)
        => Task.FromResult(DTS.DDD.Results.Result<IReadOnlyList<string>>.Success(["north", "south"]));
}

public static class GalleryQueries
{
    /// <summary>The curators of the staff list.</summary>
    [Query]
    public static IReadOnlyList<CuratorProfile> GetCurators([Service] GalleryDesk desk) => desk.Curators;

    /// <summary>Every exhibit: a list, so a rule on a field of an exhibit is asked for all of them at once.</summary>
    [Query]
    public static IReadOnlyList<ExhibitOverview> GetExhibits([Service] GalleryDesk desk) => desk.Exhibits;

    /// <summary>A room by its name.</summary>
    [Query]
    public static GalleryRoom GetRoom(string name) => new(name);

    /// <summary>The lookup a gateway resolves a reference to an exhibit by. It answers nothing for one that is not there.</summary>
    [Query]
    [Lookup]
    [Internal]
    public static ExhibitOverview? GetExhibitById(int id, [Service] GalleryDesk desk) => desk.Find(id);
}

/// <summary>The gallery's data loaders, written by HotChocolate's generator from these methods.</summary>
public static class GalleryDataLoaders
{
    /// <summary>The permissions the caller holds on each exhibit of a request: one question, however many exhibits ask.</summary>
    [DataLoader]
    public static Task<IReadOnlyDictionary<int, IReadOnlySet<string>>> GetHeldPermissionsByExhibitIdAsync(
        IReadOnlyList<int> exhibits,
        GalleryDesk desk,
        CancellationToken cancellationToken)
        => Task.FromResult(desk.HeldPermissionsOn(exhibits));
}

/// <summary>Who answers for a permission on an exhibit: the loader, so the exhibits of a list are asked together.</summary>
public sealed class ExhibitFieldPermissions : IFieldPermissions<ExhibitOverview>
{
    public async ValueTask<DTS.DDD.Results.Error?> RefusedAsync(ExhibitOverview parent, string permission, IResolverContext context, CancellationToken cancellationToken)
        => await context.Service<IHeldPermissionsByExhibitIdDataLoader>().LoadAsync(parent.Id, cancellationToken) is { } held && held.Contains(permission)
            ? null
            : GalleryRefusals.NotPermittedFor(permission, parent.Id);
}
