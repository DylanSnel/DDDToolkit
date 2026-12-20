namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// One row of the key table: one element of the ASP.NET Core Data Protection key ring, such as a key or a revocation.
/// <see cref="EntityFrameworkBffKeyRepository{TContext}"/> writes and reads it, and <c>modelBuilder.AddBffKeys()</c>
/// maps it.
/// </summary>
public sealed class BffKeyRow
{
    /// <summary>The longest <see cref="FriendlyName"/> the column holds.</summary>
    public const int MaxFriendlyNameLength = 200;

    /// <summary>The primary key, which the repository makes when it writes the row.</summary>
    public Guid Id { get; set; }

    /// <summary>The name that Data Protection gives the element, for example <c>key-6a0e8a7c-…</c>.</summary>
    public string? FriendlyName { get; set; }

    /// <summary>
    /// The element as XML. Data Protection encrypts the secret part of a key before the repository stores it, when the
    /// application configures a key encryptor such as <c>ProtectKeysWithAzureKeyVault</c>.
    /// </summary>
    public string Xml { get; set; } = "";

    /// <summary>When the repository wrote the row.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
