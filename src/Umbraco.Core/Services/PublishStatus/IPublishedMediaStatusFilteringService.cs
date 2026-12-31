using Umbraco.Cms.Core.Models.PublishedContent;

namespace Umbraco.Cms.Core.Services.Navigation;

/// <summary>
/// Provides filtering operations specifically for published media content.
/// </summary>
/// <remarks>
/// This interface extends <see cref="IPublishedStatusFilteringService"/> to provide
/// a media-specific filtering service that can be registered separately in the dependency injection container.
/// </remarks>
public interface IPublishedMediaStatusFilteringService : IPublishedStatusFilteringService
{
    /// <summary>
    /// Determines whether a published media item is available for display in a culture.
    /// </summary>
    /// <param name="media">The published media item.</param>
    /// <param name="culture">The culture, or <c>null</c> to use the current culture context.</param>
    /// <returns><c>true</c> if the media item is available; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// Use this to filter media already read from the cache, so a batched read isn't split up.
    /// </remarks>
    // TODO (V22): Remove the default implementation.
    bool IsAvailable(IPublishedContent media, string? culture) => true;
}
