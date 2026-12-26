using System.Diagnostics;

namespace DTS.DDD.Storage;

/// <summary>
/// The activity source of object storage and the names of its attributes. <see cref="TracedObjectStorage"/> starts one
/// activity per call on this source. The package <c>DylansTechStack.Pro.OpenTelemetry</c> of DTS Pro listens to every
/// source whose name starts with <c>DTS.</c>. An activity holds the bucket and no path of an object.
/// </summary>
public static class StorageTelemetry
{
    /// <summary>The activity source of object storage.</summary>
    public const string SourceName = "DTS.DDD.Storage";

    /// <summary>The names of the attributes on the activities of object storage.</summary>
    public static class Attributes
    {
        /// <summary>
        /// The call: <c>upload-url</c>, <c>sign-urls</c>, <c>info</c>, <c>read-start</c>, <c>copy</c> or <c>delete</c>.
        /// </summary>
        public const string Operation = "dts.storage.operation";

        /// <summary>The bucket of the object, such as <c>files</c>. A copy has the bucket of the source.</summary>
        public const string Bucket = "dts.storage.bucket";

        /// <summary>The number of objects of a <c>sign-urls</c> call.</summary>
        public const string ObjectCount = "dts.storage.object_count";
    }

    internal static readonly ActivitySource Source = new(SourceName);
}
