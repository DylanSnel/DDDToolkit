using DTS.DDD.Abstractions.Access;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Access;
using DTS.DDD.Exceptions;
using DTS.DDD.Results;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Tests.Access;

/// <summary>The user id of an identity provider whose <c>sub</c> is text, held by an id marked <c>[UserId]</c>.</summary>
[EntityId<string>("USR"), UserId]
public readonly partial record struct ProviderUserId;

/// <summary>
/// A <c>sub</c> that is no uuid, such as <c>auth0|64f1c2</c>, signs a user in. <see cref="ICurrentUser.Id"/> is the
/// name-based uuid of <see cref="SubjectIds.From"/>, and an id marked <c>[UserId]</c> holds the <c>sub</c> as text.
/// </summary>
public class UserIdTests
{
    public interface IProfileRequest : IRequireAccess;

    public sealed record EditProfile(AccessRequirement Requires) : IProfileRequest
    {
        AccessRequirement IRequireAccess.RequiredAccess => Requires;
    }

    private sealed class Answering(CurrentUserSnapshot caller) : ICurrentUserSource
    {
        public CurrentUserSnapshot? Current => caller;
    }

    private const string Ada = "auth0|64f1c2";

    private const string Rhea = "auth0|91be07";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void A_sub_that_is_a_uuid_is_the_id()
    {
        var id = Guid.Parse("3f9a1e2c-6b7d-4c8e-9a10-5d2e7f4b8c61");

        SubjectIds.From(id.ToString("D")).Should().Be(id);
    }

    [Fact]
    public void A_sub_that_is_text_gives_the_same_version_5_uuid_every_time()
    {
        var ada = SubjectIds.From(Ada);

        ada.Should().Be(SubjectIds.From(Ada));
        ada.Should().NotBe(SubjectIds.From(Rhea));
        ada.ToString("D")[14].Should().Be('5', "the version nibble of a name-based uuid with SHA-1 is 5");
        "89ab".Should().Contain(ada.ToString("D")[19].ToString(), "the variant bits are 10");
    }

    [Fact]
    public void A_token_with_a_text_sub_signs_the_user_in()
    {
        var user = CurrentUserSnapshot.FromClaims("""{"sub":"auth0|64f1c2","role":"authenticated"}""");

        user.IsAuthenticated.Should().BeTrue();
        user.Subject.Should().Be(Ada);
        user.Id.Should().Be(SubjectIds.From(Ada));
    }

    [Fact]
    public void The_generated_extensions_read_the_sub_into_the_id()
    {
        var ada = new CurrentUser(source: new Answering(CurrentUserSnapshot.FromClaims("""{"sub":"auth0|64f1c2"}""")));
        var anonymous = new CurrentUser(source: new Answering(CurrentUserSnapshot.Anonymous));
        var system = new CurrentUser(source: new Answering(CurrentUserSnapshot.System));

        ada.RequireProviderUserId().Should().Be(new ProviderUserId(Ada));
        ada.FindProviderUserId().Should().Be(new ProviderUserId(Ada));
        anonymous.FindProviderUserId().Should().BeNull();
        system.FindProviderUserId().Should().BeNull();
        FluentActions.Invoking(() => anonymous.RequireProviderUserId())
            .Should().Throw<ErrorException>().Which.Error.Code.Should().Be(ToolkitRefusals.NotSignedIn);
    }

    [Fact]
    public async Task Own_compares_an_id_marked_UserId_without_a_registration()
    {
        using var provider = Provider(CurrentUserSnapshot.FromClaims("""{"sub":"auth0|64f1c2"}"""));
        using var scope = provider.CreateScope();
        var checks = scope.ServiceProvider.GetRequiredService<AccessChecks<IProfileRequest>>();

        checks.Decides(AccessRequirement.Own(new ProviderUserId(Ada))).Should().BeTrue();
        await checks.RequireAsync(new EditProfile(AccessRequirement.Own(new ProviderUserId(Ada))), Cancellation);

        var refusal = (await FluentActions.Awaiting(() => checks.RequireAsync(new EditProfile(AccessRequirement.Own(new ProviderUserId(Rhea))), Cancellation).AsTask())
            .Should().ThrowAsync<ErrorException>()).Which;
        refusal.Error.Code.Should().Be(ToolkitRefusals.NotOwn, "Rhea's id is not the sub of Ada's token");
    }

    private static ServiceProvider Provider(CurrentUserSnapshot caller)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUser>(new CurrentUser(source: new Answering(caller)));
        services.AddAccessChecks<IProfileRequest>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
}
