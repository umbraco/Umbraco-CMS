using Umbraco.Cms.Api.Management.ViewModels.Media;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
/// Represents a factory responsible for generating URLs that resize images.
/// </summary>
public interface IResizeImageUrlFactory
{
    /// <summary>
    /// Creates URL sets for the given media items with the specified resize options.
    /// </summary>
    /// <param name="mediaItems">The media items to create URLs for.</param>
    /// <param name="options">The resize options including optional format conversion.</param>
    /// <returns>A collection of media URL info response models.</returns>
    [Obsolete("Please use CreateUrlSetsAsync. Scheduled for removal in Umbraco 22.")]
    IEnumerable<MediaUrlInfoResponseModel> CreateUrlSets(IEnumerable<IMedia> mediaItems, ImageResizeOptions options);

    /// <summary>
    /// Creates URL sets for the given media items with the specified resize options.
    /// </summary>
    /// <param name="mediaItems">The media items to create URLs for.</param>
    /// <param name="options">The resize options including optional format conversion.</param>
    /// <returns>A collection of media URL info response models.</returns>
    // TODO (V22): Remove the default implementation when the obsolete CreateUrlSets is removed.
#pragma warning disable CS0618 // Type or member is obsolete
    Task<IEnumerable<MediaUrlInfoResponseModel>> CreateUrlSetsAsync(IEnumerable<IMedia> mediaItems, ImageResizeOptions options)
        => Task.FromResult(CreateUrlSets(mediaItems, options));
#pragma warning restore CS0618 // Type or member is obsolete
}
