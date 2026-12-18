namespace Umbraco.Cms.Core.Telemetry;

/// <summary>
///     Used to get and create the site and environment identifiers.
/// </summary>
/// <remarks>
///     The site identifier is set once per project in configuration, so all environments and instances of a project
///     share it. The environment identifier is stored in the database, so it differs between environments that each have
///     their own database, and is shared by the load-balanced instances of an environment.
/// </remarks>
public interface ISiteIdentifierService
{
    /// <summary>
    ///     Tries to get the site identifier
    /// </summary>
    /// <returns>True if success.</returns>
    bool TryGetSiteIdentifier(out Guid siteIdentifier);

    /// <summary>
    ///     Creates the site identifier and writes it to config.
    /// </summary>
    /// <param name="createdGuid">asd.</param>
    /// <returns>True if success.</returns>
    bool TryCreateSiteIdentifier(out Guid createdGuid);

    /// <summary>
    ///     Tries to get the site identifier or otherwise create it if it doesn't exist.
    /// </summary>
    /// <param name="siteIdentifier">The out parameter for the existing or create site identifier.</param>
    /// <returns>True if success.</returns>
    bool TryGetOrCreateSiteIdentifier(out Guid siteIdentifier);

    /// <summary>
    ///     Tries to get the environment identifier or otherwise create it if it doesn't exist.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The environment identifier is a random value stored in the database. It isn't derived from the machine,
    ///         host name, domain or database.
    ///     </para>
    ///     <para>
    ///         Only a single server or the scheduling publisher creates a missing identifier. Other servers may use a
    ///         read-only database, so they return <c>false</c> instead.
    ///     </para>
    /// </remarks>
    /// <param name="environmentIdentifier">The existing or created environment identifier, or <see cref="Guid.Empty" /> if there is none.</param>
    /// <returns>True if success.</returns>
    // TODO (V20): Remove the default implementation.
    bool TryGetOrCreateEnvironmentIdentifier(out Guid environmentIdentifier)
    {
        environmentIdentifier = Guid.Empty;
        return false;
    }
}
