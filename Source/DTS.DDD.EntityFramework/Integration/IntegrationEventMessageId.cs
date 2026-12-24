using System.Security.Cryptography;
using System.Text;

namespace DTS.DDD.EntityFramework.Integration;

/// <summary>The message ids of a domain event that is published as several contracts.</summary>
internal static class IntegrationEventMessageId
{
    /// <summary>
    /// An id for <paramref name="contractName"/> that is the same on every delivery of the event. The inbox and a broker
    /// that removes duplicates skip a second message with the same id. A consumer of two contracts with one id would
    /// therefore not get the second contract.
    /// </summary>
    /// <returns>
    /// A version 8 <see cref="Guid"/> from the SHA-256 hash of the event id and the contract name. A consumer stores
    /// this id in its inbox. After a change to this calculation, the consumer applies a retried message a second time.
    /// </returns>
    public static Guid For(Guid eventId, string contractName)
    {
        var name = Encoding.UTF8.GetBytes(contractName);
        var source = new byte[16 + name.Length];
        eventId.TryWriteBytes(source, bigEndian: true, out _);
        name.CopyTo(source, 16);

        var id = SHA256.HashData(source).AsSpan(0, 16);
        id[6] = (byte)((id[6] & 0x0F) | 0x80);
        id[8] = (byte)((id[8] & 0x3F) | 0x80);
        return new Guid(id, bigEndian: true);
    }
}
