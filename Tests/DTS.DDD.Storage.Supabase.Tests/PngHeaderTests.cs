using DTS.DDD.Storage.Supabase.Tests.Infrastructure;

namespace DTS.DDD.Storage.Supabase.Tests;

public sealed class PngHeaderTests
{
    [Fact]
    public void The_header_gives_the_width_and_the_height()
    {
        PngHeader.TryRead(Png.Of(900, 300), out var header).Should().BeTrue();

        header.Should().Be(new PngHeader(900, 300));
    }

    [Fact]
    public void Bytes_of_another_format_are_no_png()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[40]];

        PngHeader.TryRead(jpeg, out _).Should().BeFalse();
    }

    [Fact]
    public void Fewer_than_24_bytes_are_no_header()
        => PngHeader.TryRead(Png.Of(10, 10).AsSpan(0, PngHeader.Length - 1), out _).Should().BeFalse();

    [Fact]
    public void A_zero_width_is_no_header()
    {
        var png = Png.Of(10, 10);
        png[16] = png[17] = png[18] = png[19] = 0;

        PngHeader.TryRead(png, out _).Should().BeFalse();
    }
}
