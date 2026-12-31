using System.Runtime.Serialization;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Telemetry.Models;

/// <summary>
///     Serializable class containing telemetry information.
/// </summary>
[DataContract]
public class TelemetryReportData
{
    /// <summary>
    ///     The current version of the telemetry payload shape.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Increase this when the shape of this payload changes, so the receiving end can tell old and new payloads apart.
    ///         That means a top-level field (<c>id</c>, <c>environmentId</c>, <c>version</c>, <c>packages</c>, <c>detailed</c>)
    ///         is renamed, removed, or changes type, or the item shape of <c>packages</c> or <c>detailed</c> changes.
    ///     </para>
    ///     <para>
    ///         Do not increase it for a new optional top-level field, which the receiving end can treat as missing in older
    ///         payloads.
    ///     </para>
    ///     <para>
    ///         Do not increase it for keys added to or changed inside <c>detailed</c>. Each key belongs to the provider that
    ///         sends it. A provider should not change the type or meaning of a key it already sends; it should send a new key
    ///         instead (for example <c>MyPackageStoresV2</c>).
    ///     </para>
    ///     <para>
    ///         Payloads from versions of Umbraco that do not send a schema version have the same shape as version 1.
    ///     </para>
    /// </remarks>
    public static readonly int CurrentSchemaVersion = 1;

    /// <summary>
    ///     Gets or sets the version of the payload shape.
    /// </summary>
    [DataMember(Name = "schemaVersion")]
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>
    ///     Gets or sets the identifier of the project the site belongs to.
    /// </summary>
    /// <remarks>
    ///     This is the random site identifier from configuration. It is set once per project, so all environments and
    ///     load-balanced instances of a project report the same value.
    /// </remarks>
    [DataMember(Name = "id")]
    public Guid Id { get; set; }

    /// <summary>
    ///     Gets or sets the identifier of the environment the site runs in.
    /// </summary>
    /// <remarks>
    ///     This is a random identifier stored in the database, so each environment of a project reports its own value, and
    ///     the load-balanced instances of an environment report the same value. It is <c>null</c> when there is no
    ///     environment identifier and the current server can't create one.
    /// </remarks>
    [DataMember(Name = "environmentId")]
    public Guid? EnvironmentId { get; set; }

    /// <summary>
    ///     Gets or sets the Umbraco CMS version.
    /// </summary>
    [DataMember(Name = "version")]
    public string? Version { get; set; }

    /// <summary>
    ///     Gets or sets an enumerable containing information about packages.
    /// </summary>
    /// <remarks>
    ///     Contains only the name and version of the packages, unless no version is specified.
    /// </remarks>
    [DataMember(Name = "packages")]
    public IEnumerable<PackageTelemetry>? Packages { get; set; }

    /// <summary>
    ///     Gets or sets detailed telemetry usage information.
    /// </summary>
    [DataMember(Name = "detailed")]
    public IEnumerable<UsageInformation>? Detailed { get; set; }
}
