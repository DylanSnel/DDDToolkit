namespace DTS.DDD.Storage.Supabase.Tests;

public sealed class StorageObjectTests
{
    [Theory]
    [InlineData("profile-media", "t/s/avatar.png")]
    [InlineData("a", "x")]
    [InlineData("tenant_branding.v2", "folder with space/logo.png")]
    public void A_valid_object_parses_back_from_its_text(string bucket, string path)
    {
        var storageObject = new StorageObject(bucket, path);

        StorageObject.Parse(storageObject.ToString()).Should().Be(storageObject);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Profile")]
    [InlineData("profile media")]
    [InlineData("profile/media")]
    public void A_bucket_name_outside_the_rules_is_refused(string bucket)
        => FluentActions.Invoking(() => new StorageObject(bucket, "a.png")).Should().Throw<ArgumentException>();

    [Theory]
    [InlineData("")]
    [InlineData("/a.png")]
    [InlineData("a/")]
    [InlineData("a//b.png")]
    [InlineData("a/../b.png")]
    [InlineData("./b.png")]
    [InlineData("a\\b.png")]
    [InlineData("a\nb.png")]
    public void A_path_outside_the_rules_is_refused(string path)
        => FluentActions.Invoking(() => new StorageObject("bucket", path)).Should().Throw<ArgumentException>();

    [Fact]
    public void A_path_longer_than_1024_characters_is_refused()
        => StorageObject.IsPath(new string('a', 1025)).Should().BeFalse();

    [Theory]
    [InlineData("no-slash")]
    [InlineData("/path")]
    [InlineData("bucket/")]
    [InlineData(null)]
    public void Text_without_a_bucket_and_a_path_does_not_parse(string? text)
        => StorageObject.TryParse(text, out _).Should().BeFalse();
}
