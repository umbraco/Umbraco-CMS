using Umbraco.Cms.Api.Management.ViewModels.Media;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
/// Defines a factory for generating URLs for media items.
/// </summary>
public interface IMediaUrlFactory
{
    /// <summary>
    /// Creates a collection of <see cref="MediaUrlInfo"/> instances for the given media item.
    /// </summary>
    /// <param name="media">The media item to create URLs for.</param>
    /// <returns>An enumerable of <see cref="MediaUrlInfo"/> representing the URLs of the media.</returns>
    [Obsolete("Please use CreateUrlsAsync. Scheduled for removal in Umbraco 22.")]
    IEnumerable<MediaUrlInfo> CreateUrls(IMedia media);

    /// <summary>
    /// Creates a collection of <see cref="MediaUrlInfo"/> instances for the given media item.
    /// </summary>
    /// <param name="media">The media item to create URLs for.</param>
    /// <returns>An enumerable of <see cref="MediaUrlInfo"/> representing the URLs of the media.</returns>
    // TODO (V22): Remove the default implementation when the obsolete CreateUrls is removed.
#pragma warning disable CS0618 // Type or member is obsolete
    Task<IEnumerable<MediaUrlInfo>> CreateUrlsAsync(IMedia media)
        => Task.FromResult(CreateUrls(media));
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    /// Generates URL sets for a collection of specified media items.
    /// </summary>
    /// <param name="mediaItems">The collection of <see cref="IMedia"/> items for which to generate URL sets.</param>
    /// <returns>An <see cref="IEnumerable{MediaUrlInfoResponseModel}"/> containing the URL sets for each media item.</returns>
    [Obsolete("Please use CreateUrlSetsAsync. Scheduled for removal in Umbraco 22.")]
    IEnumerable<MediaUrlInfoResponseModel> CreateUrlSets(IEnumerable<IMedia> mediaItems);

    /// <summary>
    /// Generates URL sets for a collection of specified media items.
    /// </summary>
    /// <param name="mediaItems">The collection of <see cref="IMedia"/> items for which to generate URL sets.</param>
    /// <returns>An <see cref="IEnumerable{MediaUrlInfoResponseModel}"/> containing the URL sets for each media item.</returns>
    // TODO (V22): Remove the default implementation when the obsolete CreateUrlSets is removed.
#pragma warning disable CS0618 // Type or member is obsolete
    Task<IEnumerable<MediaUrlInfoResponseModel>> CreateUrlSetsAsync(IEnumerable<IMedia> mediaItems)
        => Task.FromResult(CreateUrlSets(mediaItems));
#pragma warning restore CS0618 // Type or member is obsolete
}
