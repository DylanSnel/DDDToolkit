using DTS.DDD.Abstractions.Interfaces;
using DTS.DDD.BaseTypes;
using DTS.DDD.Exceptions;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.Tests.Domain;
using FluentAssertions;

namespace DTS.DDD.Tests.ValueObjects;

/// <summary>
/// <c>[SingleValueObject&lt;T&gt;]</c>: one wrapped value, structural equality over it, and an
/// always-valid twin whose constructor is the validating gate.
/// </summary>
public class SingleValueObjectTests
{
    // ---------------------------------------------------------------- equality and the wrapped value

    [Fact]
    public void EqualityIsByTheWrappedValue()
    {
        var email = EmailAddress.Create("test@example.com");
        var same = EmailAddress.Create("test@example.com");

        same.Should().NotBeSameAs(email);
        (email == same).Should().BeTrue();
        email.GetHashCode().Should().Be(same.GetHashCode());
        (email == EmailAddress.Create("other@example.com")).Should().BeFalse();
    }

    [Fact]
    public void TheValueIsReadableBothTypedAndUntyped()
    {
        var email = EmailAddress.Create("test@example.com");

        email.Value.Should().Be("test@example.com");
        ((ISingleValueObject)email).GetValue().Should().Be("test@example.com");
        email.Should().BeAssignableTo<SingleValueObject<string>>();
        email.Should().BeAssignableTo<IValueObject>();
    }

    [Fact]
    public void SingleValueObjectsWorkAsDictionaryKeys()
    {
        var byEmail = new Dictionary<EmailAddress, string>
        {
            [EmailAddress.Create("test@example.com")] = "ada",
        };

        byEmail[EmailAddress.Create("test@example.com")].Should().Be("ada");
        byEmail.ContainsKey(EmailAddress.Create("other@example.com")).Should().BeFalse();
    }

    // ---------------------------------------------------------------- validation

    [Fact]
    public void ValidationFollowsTheGeneratedValidator()
    {
        EmailAddress.Create("test@example.com").IsValid.Should().BeTrue();
        EmailAddress.Create("testexample.com").IsValid.Should().BeFalse();
        EmailAddress.Create("").IsValid.Should().BeFalse();
    }

    [Fact]
    public void AValueObjectWithoutRulesIsAlwaysValid()
    {
        // DateOfBirth declares no rules, so the generated Validator has none and every value passes.
        var dateOfBirth = new ValidDateOfBirth(new DateOnly(1990, 1, 1));

        dateOfBirth.IsValid.Should().BeTrue();
        dateOfBirth.Value.Should().Be(new DateOnly(1990, 1, 1));
    }

    [Fact]
    public void EnsureValidatedThrowsOnAnInvalidValue()
    {
        var invalid = EmailAddress.Create("testexample.com");

        var act = () => invalid.EnsureValidated();

        act.Should().Throw<InvalidValueObjectException>().WithMessage("*EmailAddress*");
    }

    [Fact]
    public void EnsureValidatedIsSilentOnAValidValue()
    {
        var valid = EmailAddress.Create("test@example.com");

        var act = () => valid.EnsureValidated();

        act.Should().NotThrow();
    }

    // ---------------------------------------------------------------- the always-valid twin

    [Fact]
    public void ToValidReturnsTheTwinForAValidValue()
    {
        var email = EmailAddress.Create("test@example.com");

        var valid = email.ToValid();

        valid.Should().BeOfType<ValidEmailAddress>();
        valid.Should().BeAssignableTo<IAlwaysValid>();
        valid.Should().BeAssignableTo<EmailAddress>();
        valid.Value.Should().Be("test@example.com");
        valid.IsValidated.Should().BeTrue();
    }

    [Fact]
    public void ToValidThrowsForAnInvalidValue()
    {
        var email = EmailAddress.Create("testexample.com");

        var act = () => email.ToValid();

        act.Should().Throw<InvalidValueObjectException>().WithMessage("*EmailAddress*");
    }

    [Fact]
    public void TheTwinCanBeBuiltStraightFromTheRawValue()
    {
        var valid = new ValidEmailAddress("test@example.com");

        valid.Value.Should().Be("test@example.com");
        valid.Should().Be(new ValidEmailAddress("test@example.com"));
    }

    [Fact]
    public void TheTwinRefusesToBeBuiltFromAnInvalidRawValue()
    {
        var act = () => new ValidEmailAddress("testexample.com");

        act.Should().Throw<InvalidValueObjectException>();
    }

    [Fact]
    public void TheTwinIsTheTypeThatProvesValidityToACaller()
    {
        // A method that takes a ValidEmailAddress cannot be handed an unvalidated one, which is the
        // point: the check moves from the call site into the type system.
        static string Send(ValidEmailAddress to) => $"sent to {to.Value}";

        Send(EmailAddress.Create("test@example.com").ToValid()).Should().Be("sent to test@example.com");
    }

    [Fact]
    public void TwinEqualityIsSymmetricAgainstItsSource()
    {
        // DECISION (pinned): a twin and a plain value are never equal, whichever side is asked. The twin
        // is a derived record, and the compiler owns the Equals(EmailAddress?) that answers for the twin,
        // so it cannot be taught to accept a plain value. The plain side refuses the twin to match.
        // Compare Values, or compare twins to twins.
        var email = EmailAddress.Create("test@example.com");
        var valid = email.ToValid();

        valid.Value.Should().Be(email.Value);
#pragma warning disable DDD00131 // The comparison of a plain value with its twin is what the test is about.
        (email == valid).Should().BeFalse("a plain value and a twin are different runtime types");
        (valid == email).Should().BeFalse("equality has to agree in both directions");
        email.Equals(valid).Should().Be(valid.Equals(email));
#pragma warning restore DDD00131
        valid.Should().Be(EmailAddress.Create("test@example.com").ToValid());
    }

    // ---------------------------------------------------------------- locally declared single value objects

    [Fact]
    public void LocallyDeclaredSingleValueObjectsBehaveTheSame()
    {
        Slug.Create("hello-world").IsValid.Should().BeTrue();
        Slug.Create("Hello World").IsValid.Should().BeFalse("the rule allows lower case, digits and hyphens only");

        Slug.Create("hello-world").ToValid().Value.Should().Be("hello-world");
        var act = () => Slug.Create("Hello World").ToValid();
        act.Should().Throw<InvalidValueObjectException>();
    }
}
