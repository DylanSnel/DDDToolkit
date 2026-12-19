using System.Buffers.Binary;

namespace DTS.DDD.Storage;

/// <summary>
/// The width and height of a JPEG, read from the start of the file. The size is in the first start-of-frame segment
/// (<c>SOF0</c> to <c>SOF15</c>, without <c>DHT</c>, <c>JPG</c> and <c>DAC</c>). A camera puts the EXIF segment before
/// it, with a thumbnail, so the header can be tens of kilobytes from the start. <see cref="ReadLength"/> covers that.
/// </summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct JpegHeader(int Width, int Height)
{
    /// <summary>The bytes to read before <see cref="TryRead"/>: 128 KiB, which holds the largest EXIF segment (64 KiB) twice.</summary>
    public const int ReadLength = 128 * 1024;

    /// <summary>
    /// Reads the header. False when <paramref name="bytes"/> does not start with the JPEG marker <c>FF D8</c>, when a
    /// segment is broken, when the start-of-frame segment is not within <paramref name="bytes"/>, or when the width or
    /// height is 0.
    /// </summary>
    public static bool TryRead(ReadOnlySpan<byte> bytes, out JpegHeader header)
    {
        header = default;
        if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8)
        {
            return false;
        }

        var at = 2;
        while (at + 4 <= bytes.Length)
        {
            if (bytes[at] != 0xFF)
            {
                return false;
            }

            var marker = bytes[at + 1];
            if (marker == 0xFF)
            {
                // A marker may be padded with extra 0xFF bytes.
                at++;
                continue;
            }

            if (marker is 0xD8 or 0x01 or (>= 0xD0 and <= 0xD7))
            {
                // Markers without a length.
                at += 2;
                continue;
            }

            if (marker is 0xD9 or 0xDA)
            {
                // End of image, or the start of the scan before any frame header.
                return false;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(bytes[(at + 2)..]);
            if (length < 2)
            {
                return false;
            }

            if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
            {
                // The frame header: length (2), precision (1), height (2), width (2).
                if (at + 9 > bytes.Length)
                {
                    return false;
                }

                var height = BinaryPrimitives.ReadUInt16BigEndian(bytes[(at + 5)..]);
                var width = BinaryPrimitives.ReadUInt16BigEndian(bytes[(at + 7)..]);
                if (width == 0 || height == 0)
                {
                    return false;
                }

                header = new JpegHeader(width, height);
                return true;
            }

            at += 2 + length;
        }

        return false;
    }
}
