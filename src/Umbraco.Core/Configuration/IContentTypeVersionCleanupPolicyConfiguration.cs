using Umbraco.Cms.Core.Configuration.Models;

namespace Umbraco.Cms.Core.Configuration;

/// <summary>
///     Resolves the version cleanup settings that configuration and code set for a content type, without the value saved in
///     the backoffice.
/// </summary>
public interface IContentTypeVersionCleanupPolicyConfiguration
{
    /// <summary>
    ///     Gets the settings that configuration and code set for a content type. They win over the value saved in the
    ///     backoffice, so every property that is not <c>null</c> is enforced.
    /// </summary>
    /// <param name="contentTypeAlias">The alias of the content type.</param>
    /// <returns>The settings, with every property that is not enforced left <c>null</c>.</returns>
    ContentTypeVersionCleanupPolicySettings GetConfigured(string contentTypeAlias);
}
