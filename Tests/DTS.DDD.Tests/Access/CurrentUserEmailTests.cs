using DTS.DDD.Abstractions.Access;
using FluentAssertions;

namespace DTS.DDD.Tests.Access;

/// <summary><c>ICurrentUser.Email</c> reads the <c>email</c> claim of a signed-in user's token.</summary>
public sealed class CurrentUserEmailTests
{
    private static readonly Guid Ada = Guid.Parse("0b2f6a9e-3c1d-4e5f-8a7b-9c0d1e2f3a4b");

    [Fact]
    public void A_signed_in_user_has_the_email_of_their_token()
    {
        var user = Answering(CurrentUserSnapshot.FromClaims($$"""{"sub":"{{Ada}}","role":"authenticated","email":"ada@harbor.example"}"""));

        user.Email.Should().Be("ada@harbor.example");
    }

    [Fact]
    public void A_token_without_the_claim_has_no_email()
    {
        var user = Answering(CurrentUserSnapshot.FromClaims($$"""{"sub":"{{Ada}}","role":"authenticated"}"""));

        user.Email.Should().BeNull();
    }

    [Fact]
    public void System_work_and_anonymous_callers_have_no_email()
    {
        Answering(CurrentUserSnapshot.System).Email.Should().BeNull();
        Answering(CurrentUserSnapshot.Anonymous).Email.Should().BeNull();
    }
}
