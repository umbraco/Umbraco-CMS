using System.Data.Common;
using System.Runtime.Serialization;
using Umbraco.Cms.Core.Install.Models;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Infrastructure.Persistence;

/// <summary>
/// Defines metadata details for a specific database provider implementation.
/// </summary>
public interface IDatabaseProviderMetadata
{
    /// <summary>
    ///     Gets a unique identifier for this set of metadata used for filtering.
    /// </summary>
    [DataMember(Name = "id")]
    Guid Id { get; }

    /// <summary>
    ///     Gets a value to determine display order and quick install priority.
    /// </summary>
    [DataMember(Name = "sortOrder")]
    int SortOrder { get; }

    /// <summary>
    ///     Gets a friendly name to describe the provider.
    /// </summary>
    [DataMember(Name = "displayName")]
    string DisplayName { get; }

    /// <summary>
    ///     Gets the default database name for the provider.
    /// </summary>
    [DataMember(Name = "defaultDatabaseName")]
    string DefaultDatabaseName { get; }

    /// <summary>
    ///     Gets the database factory provider name.
    /// </summary>
    [DataMember(Name = "providerName")]
    string? ProviderName { get; }

    /// <summary>
    ///     Gets a value indicating whether can be used for one click install.
    /// </summary>
    [DataMember(Name = "supportsQuickInstall")]
    bool SupportsQuickInstall { get; }

    /// <summary>
    ///     Gets a value indicating whether should be available for selection.
    /// </summary>
    [DataMember(Name = "isAvailable")]
    bool IsAvailable { get; }

    /// <summary>
    ///     Gets a value indicating whether the server/hostname field must be populated.
    /// </summary>
    [DataMember(Name = "requiresServer")]
    bool RequiresServer { get; }

    /// <summary>
    ///     Gets a value used as input placeholder for server/hostnmae field.
    /// </summary>
    [DataMember(Name = "serverPlaceholder")]
    string? ServerPlaceholder { get; }

    /// <summary>
    ///     Gets a value indicating whether a username and password are required (in general) to connect to the database
    /// </summary>
    [DataMember(Name = "requiresCredentials")]
    bool RequiresCredentials { get; }

    /// <summary>
    ///     Gets a value indicating whether integrated authentication is supported (e.g. SQL Server &amp; Oracle).
    /// </summary>
    [DataMember(Name = "supportsIntegratedAuthentication")]
    bool SupportsIntegratedAuthentication { get; }

    /// <summary>
    ///     Gets a value indicating whether "Trust the database certificate" is supported (e.g. SQL Server &amp; Oracle).
    /// </summary>
    [DataMember(Name = "supportsTrustServerCertificate")]
    bool SupportsTrustServerCertificate => false;

    /// <summary>
    ///     Gets a value indicating whether the connection should be tested before continuing install process.
    /// </summary>
    [DataMember(Name = "requiresConnectionTest")]
    bool RequiresConnectionTest { get; }

    /// <summary>
    ///     Gets a value indicating to ignore the value of GlobalSettings.InstallMissingDatabase
    /// </summary>
    public bool ForceCreateDatabase { get; }


    /// <summary>
    /// Determines whether the specified connection string could have been built using <see cref="GenerateConnectionString"/>.
    /// </summary>
    /// <param name="connectionString">The connection string to evaluate.</param>
    /// <returns><c>true</c> if the connection string could have been built using <see cref="GenerateConnectionString"/>; otherwise, <c>false</c>.</returns>
    public bool CanRecognizeConnectionString(string? connectionString) => false;

    /// <summary>
    ///     Determines why a connection to the database failed, based on the specified exception.
    /// </summary>
    /// <param name="exception">The exception thrown while connecting to the database.</param>
    /// <returns>The status describing the failure, or <see cref="InstallOperationStatus.DatabaseConnectionFailed" /> if the provider can't tell the reason.</returns>
    public InstallOperationStatus GetConnectionFailureStatus(DbException exception) => InstallOperationStatus.DatabaseConnectionFailed;

    /// <summary>
    ///     Generates a connection string for the specified database model using this provider's format.
    /// </summary>
    /// <param name="databaseModel">The database model for which to generate the connection string.</param>
    /// <returns>The generated connection string, or <c>null</c> if it cannot be generated.</returns>
    string? GenerateConnectionString(DatabaseModel databaseModel);
}
