using System.Buffers.Binary;

namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// The width and height of a PNG, read from its first <see cref="Length"/> bytes: the 8-byte signature and the
/// <c>IHDR</c> chunk that the PNG standard puts first.
/// </summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct PngHeader(int Width, int Height)
{
    /// <summary>The bytes that <see cref="TryRead"/> needs: the signature, the chunk length and type, width and height.</summary>
    public const int Length = 24;

    private static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    private static ReadOnlySpan<byte> HeaderChunk => [(byte)'I', (byte)'H', (byte)'D', (byte)'R'];

    /// <summary>
    /// Reads the header. False when <paramref name="bytes"/> is shorter than <see cref="Length"/>, has no PNG signature,
    /// does not continue with an <c>IHDR</c> chunk of 13 bytes, or has a width or height of 0 or above 2^31 - 1.
    /// </summary>
    public static bool TryRead(ReadOnlySpan<byte> bytes, out PngHeader header)
    {
        header = default;
        if (bytes.Length < Length
            || !bytes[..8].SequenceEqual(Signature)
            || BinaryPrimitives.ReadUInt32BigEndian(bytes[8..12]) != 13
            || !bytes[12..16].SequenceEqual(HeaderChunk))
        {
            return false;
        }

        var width = BinaryPrimitives.ReadUInt32BigEndian(bytes[16..20]);
        var height = BinaryPrimitives.ReadUInt32BigEndian(bytes[20..24]);
        if (width is 0 or > int.MaxValue || height is 0 or > int.MaxValue)
        {
            return false;
        }

        header = new PngHeader((int)width, (int)height);
        return true;
    }
}
