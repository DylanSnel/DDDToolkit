using System.Text.Json;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.Serialization;
using FluentAssertions;

namespace DTS.DDD.Tests.Serialization.SystemTextJson;

/// <summary>The members with <c>[Internal]</c>, such as <c>IsValidated</c>, are no part of the JSON.</summary>
public class InternalMemberTests
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions().AddDDDToolkitConverters();

    [Fact]
    public void A_value_object_with_two_members_gives_the_same_JSON_before_and_after_the_validation()
    {
        var name = new PersonName("Ada", "Harbor");
        var before = JsonSerializer.Serialize(name, Options);

        name.IsValid.Should().BeTrue();

        JsonSerializer.Serialize(name, Options).Should().Be(before);
        before.Should().Contain("Ada").And.Contain("Harbor").And.NotContain("IsValid").And.NotContain("Errors");
        JsonSerializer.Deserialize<PersonName>(before, Options).Should().Be(name);
    }

    [Fact]
    public void A_class_outside_the_domain_keeps_its_members()
        => JsonSerializer.Serialize(new { IsValidated = true }, Options).Should().Be("""{"IsValidated":true}""");

    [Fact]
    public void A_second_registration_keeps_the_resolver()
    {
        var options = new JsonSerializerOptions().AddDDDToolkitConverters();
        var resolver = options.TypeInfoResolver;

        options.AddDDDToolkitConverters().TypeInfoResolver.Should().BeSameAs(resolver);
    }
}
