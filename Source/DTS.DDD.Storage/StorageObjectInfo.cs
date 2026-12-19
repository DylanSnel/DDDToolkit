namespace DTS.DDD.Storage;

/// <summary>The size and the content type of an object, from <see cref="IObjectStorage.GetInfoAsync"/>.</summary>
/// <param name="ByteSize">The size of the object in bytes, as the storage measured it.</param>
/// <param name="ContentType">
/// The content type that the storage keeps for the object, such as <c>image/png</c>, or <see langword="null"/> when the
/// storage keeps none. The client that uploaded the object chose it, so check the bytes for a format that matters.
/// </param>
public sealed record StorageObjectInfo(long ByteSize, string? ContentType);
