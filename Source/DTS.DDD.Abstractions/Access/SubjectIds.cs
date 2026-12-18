using System.Security.Cryptography;
using System.Text;

namespace DTS.DDD.Abstractions.Access;

/// <summary>
/// Turns the <c>sub</c> claim of a token into the <see cref="Guid"/> that <see cref="ICurrentUser.Id"/> returns. A
/// <c>sub</c> that is a uuid is that uuid. Any other <c>sub</c>, such as <c>auth0|64f1c2</c>, becomes a name-based
/// uuid (version 5) of the text, so the same <c>sub</c> gives the same id on every request.
/// </summary>
public static class SubjectIds
{
    // The namespace uuid of the name-based ids. A new value would change every derived id.
    private static readonly byte[] Namespace = new Guid("4c3b7a5e-0d1f-5b2a-9c6e-8f3d2a1b7e40").ToByteArray();

    /// <summary>The id of <paramref name="subject"/>: the uuid itself, or a version 5 uuid of the text.</summary>
    /// <param name="subject">The <c>sub</c> claim of the token.</param>
    public static Guid From(string subject)
    {
        if (subject is null)
        {
            throw new ArgumentNullException(nameof(subject));
        }

        return Guid.TryParse(subject, out var id) ? id : Derived(subject);
    }

    private static Guid Derived(string subject)
    {
        var space = (byte[])Namespace.Clone();
        SwapToNetworkOrder(space);
        var name = Encoding.UTF8.GetBytes(subject);
        var input = new byte[space.Length + name.Length];
        Buffer.BlockCopy(space, 0, input, 0, space.Length);
        Buffer.BlockCopy(name, 0, input, space.Length, name.Length);

        byte[] hash;
        using (var sha1 = SHA1.Create())
        {
            hash = sha1.ComputeHash(input);
        }

        var bytes = new byte[16];
        Array.Copy(hash, bytes, 16);
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        SwapToNetworkOrder(bytes);
        return new Guid(bytes);
    }

    // Guid.ToByteArray() writes the first three fields little-endian. RFC 4122 hashes them big-endian.
    private static void SwapToNetworkOrder(byte[] guid)
    {
        (guid[0], guid[3]) = (guid[3], guid[0]);
        (guid[1], guid[2]) = (guid[2], guid[1]);
        (guid[4], guid[5]) = (guid[5], guid[4]);
        (guid[6], guid[7]) = (guid[7], guid[6]);
    }
}
