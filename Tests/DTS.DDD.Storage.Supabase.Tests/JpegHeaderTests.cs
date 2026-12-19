namespace DTS.DDD.Storage.Supabase.Tests;

public sealed class JpegHeaderTests
{
    [Fact]
    public void The_header_gives_the_width_and_the_height()
    {
        JpegHeader.TryRead(Jpeg(width: 1600, height: 1200), out var header).Should().BeTrue();

        header.Should().Be(new JpegHeader(1600, 1200));
    }

    [Fact]
    public void A_frame_header_after_an_exif_segment_is_found()
    {
        JpegHeader.TryRead(Jpeg(width: 4032, height: 3024, exifBytes: 60_000), out var header).Should().BeTrue();

        header.Should().Be(new JpegHeader(4032, 3024));
    }

    [Fact]
    public void A_progressive_frame_header_counts()
    {
        JpegHeader.TryRead(Jpeg(width: 800, height: 600, frameMarker: 0xC2), out var header).Should().BeTrue();

        header.Should().Be(new JpegHeader(800, 600));
    }

    [Fact]
    public void A_huffman_table_is_no_frame_header()
    {
        var jpeg = Jpeg(width: 800, height: 600, tableBeforeFrame: true);

        JpegHeader.TryRead(jpeg, out var header).Should().BeTrue();
        header.Should().Be(new JpegHeader(800, 600));
    }

    [Fact]
    public void A_png_is_no_jpeg()
        => JpegHeader.TryRead(Infrastructure.Png.Of(10, 10), out _).Should().BeFalse();

    [Fact]
    public void A_cut_off_start_is_no_header()
        => JpegHeader.TryRead(Jpeg(width: 4032, height: 3024, exifBytes: 60_000).AsSpan(0, 1000), out _).Should().BeFalse();

    [Fact]
    public void A_zero_width_is_no_header()
        => JpegHeader.TryRead(Jpeg(width: 0, height: 10), out _).Should().BeFalse();

    // SOI, an optional APP1 (EXIF) segment, an optional DHT segment, the frame header and EOI.
    private static byte[] Jpeg(int width, int height, int exifBytes = 0, byte frameMarker = 0xC0, bool tableBeforeFrame = false)
    {
        var bytes = new List<byte> { 0xFF, 0xD8 };
        if (exifBytes > 0)
        {
            var length = exifBytes + 2;
            bytes.AddRange([0xFF, 0xE1, (byte)(length >> 8), (byte)length]);
            bytes.AddRange(new byte[exifBytes]);
        }

        if (tableBeforeFrame)
        {
            bytes.AddRange([0xFF, 0xC4, 0x00, 0x05, 0x00, 0x00, 0x00]);
        }

        bytes.AddRange([0xFF, frameMarker, 0x00, 0x11, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 0x03]);
        bytes.AddRange(new byte[9]);
        bytes.AddRange([0xFF, 0xD9]);
        return [.. bytes];
    }
}
