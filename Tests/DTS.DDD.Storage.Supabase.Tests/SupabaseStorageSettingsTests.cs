using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Storage.Supabase.Tests;

public sealed class SupabaseStorageSettingsTests
{
    private const string Key = "a-service-role-token";

    [Fact]
    public void A_project_url_gives_the_storage_path_of_the_gateway()
    {
        using var storage = new SupabaseStorage(new SupabaseStorageOptions { ProjectUrl = "https://ref.supabase.co" }, Key);

        storage.Address.Should().Be(new Uri("https://ref.supabase.co/storage/v1/"));
    }

    [Fact]
    public void A_storage_url_is_taken_as_it_is()
    {
        using var storage = new SupabaseStorage(new SupabaseStorageOptions { ProjectUrl = "https://ref.supabase.co", StorageUrl = "http://localhost:5184" }, Key);

        storage.Address.Should().Be(new Uri("http://localhost:5184/"));
    }

    [Fact]
    public void Plain_http_to_another_machine_needs_the_setting()
    {
        var options = new SupabaseStorageOptions { StorageUrl = "http://storage.internal:5000" };

        FluentActions.Invoking(() => new SupabaseStorage(options, Key)).Should().Throw<ArgumentException>();

        options.AllowPlainHttp = true;
        using var storage = new SupabaseStorage(options, Key);
        storage.Address.Should().Be(new Uri("http://storage.internal:5000/"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("sb_publishable_abc")]
    [InlineData("key with space")]
    public void A_key_that_cannot_be_the_secret_key_is_refused(string key)
        => FluentActions.Invoking(() => new SupabaseStorage(new SupabaseStorageOptions { ProjectUrl = "https://ref.supabase.co" }, key))
            .Should().Throw<ArgumentException>().Which.Message.Should().NotContain(key.Length > 0 ? key : "\u0001");

    [Fact]
    public void A_handler_that_follows_redirects_is_refused()
        => FluentActions.Invoking(() => new SupabaseStorage(new SupabaseStorageOptions { ProjectUrl = "https://ref.supabase.co" }, Key, new SocketsHttpHandler()))
            .Should().Throw<ArgumentException>();

    [Fact]
    public void The_registration_checks_the_settings_at_start_up_and_registers_the_IObjectStorage()
    {
        var services = new ServiceCollection();

        FluentActions.Invoking(() => services.AddSupabaseStorage(new SupabaseStorageOptions { ProjectUrl = "not a url" }, Key))
            .Should().Throw<ArgumentException>();

        services.AddSupabaseStorage(new SupabaseStorageOptions { ProjectUrl = "https://ref.supabase.co" }, Key);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<SupabaseStorage>().Address.Should().Be(new Uri("https://ref.supabase.co/storage/v1/"));
        provider.GetRequiredService<IObjectStorage>().Should().BeOfType<TracedObjectStorage>("each call of the storage gets an activity");
    }
}
