using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.PropertyEditors;

namespace Umbraco.Extensions;

/// <summary>
/// Extension methods for reading the file extension of a media item. Both overloads read the stored file; a slim
/// entity already carries its path, a full media item resolves it.
/// </summary>
public static class MediaFileExtensions
{
    /// <summary>
    /// Gets the file extension of a media entity, without the leading dot and in lowercase.
    /// </summary>
    /// <param name="entity">The media entity.</param>
    /// <returns>The file extension, or <c>null</c> when there is no file.</returns>
    public static string? GetFileExtension(this IMediaEntitySlim entity)
        => Normalize(entity.MediaPath?.GetFileExtension());

    /// <summary>
    /// Gets the file extension of a media item, without the leading dot and in lowercase.
    /// </summary>
    /// <param name="media">The media item.</param>
    /// <param name="mediaUrlGenerators">Used to resolve the stored file's path.</param>
    /// <returns>The file extension, or <c>null</c> when there is no file.</returns>
    /// <remarks>
    /// For a file that varies by culture, this reads the file of the first culture with one in ISO code order. Use the
    /// overload taking the default culture to read the same file as the media's stored path.
    /// </remarks>
    public static string? GetFileExtension(this IMedia media, MediaUrlGeneratorCollection mediaUrlGenerators)
        => media.GetFileExtension(mediaUrlGenerators, defaultCulture: null);

    /// <summary>
    /// Gets the file extension of a media item, without the leading dot and in lowercase.
    /// </summary>
    /// <param name="media">The media item.</param>
    /// <param name="mediaUrlGenerators">Used to resolve the stored file's path.</param>
    /// <param name="defaultCulture">The default culture, whose file represents media whose file varies by culture.</param>
    /// <returns>The file extension of the file that represents the media, or <c>null</c> when there is no file.</returns>
    public static string? GetFileExtension(this IMedia media, MediaUrlGeneratorCollection mediaUrlGenerators, string? defaultCulture)
        => media.TryGetRepresentativeMediaPath(Constants.Conventions.Media.File, mediaUrlGenerators, defaultCulture, out var mediaPath, out _)
            ? Normalize(mediaPath?.GetFileExtension())
            : null;

    private static string? Normalize(string? extension)
    {
        extension = extension?.TrimStart(Constants.CharArrays.Period).ToLowerInvariant();

        return string.IsNullOrEmpty(extension) ? null : extension;
    }
}
