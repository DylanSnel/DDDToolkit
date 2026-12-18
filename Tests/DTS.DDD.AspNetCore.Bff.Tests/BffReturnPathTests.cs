namespace DTS.DDD.AspNetCore.Bff.Tests;

public sealed class BffReturnPathTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/projects?tab=open")]
    [InlineData("/account#passkeys")]
    public void A_path_on_the_same_host_is_local(string path)
    {
        BffReturnPath.IsLocal(path).Should().BeTrue();
        BffReturnPath.Clean(path).Should().Be(path);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("home")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("https://evil.example")]
    [InlineData("/ok\\..\\evil")]
    [InlineData("/line\nbreak")]
    public void Another_value_is_not_local_and_becomes_the_root(string? path)
    {
        BffReturnPath.IsLocal(path).Should().BeFalse();
        BffReturnPath.Clean(path).Should().Be("/");
    }
}
