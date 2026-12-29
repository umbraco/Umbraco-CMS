using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Configuration;

/// <summary>
///     Resolves the version cleanup policy of a content type from the global settings, the settings for the content type in
///     configuration and code, and the value saved in the backoffice.
/// </summary>
public interface IContentTypeVersionCleanupPolicyResolver
{
    /// <summary>
    ///     Gets the policy that applies to a content type.
    /// </summary>
    /// <param name="contentType">The content type, or <c>null</c> to get the global policy.</param>
    /// <returns>
    ///     The policy. When a setting of the content type is invalid, the policy prevents cleanup and has
    ///     <see cref="ContentTypeVersionCleanupPolicy.ValidationErrors" />.
    /// </returns>
    /// <remarks>
    ///     A rule that is not locked uses the first value that is set: saved in the backoffice, from configuration or code, or
    ///     global. A locked rule skips the one saved in the backoffice.
    /// </remarks>
    ContentTypeVersionCleanupPolicy Resolve(IContentType? contentType);
}
