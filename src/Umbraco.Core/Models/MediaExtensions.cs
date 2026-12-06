using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;

namespace Umbraco.Extensions;

/// <summary>
///     Provides extension methods for <see cref="IMedia" />.
/// </summary>
public static class MediaExtensions
{
    /// <summary>
    ///     Gets the URL of a media item.
    /// </summary>
    public static string? GetUrl(this IMedia media, string propertyAlias, MediaUrlGeneratorCollection mediaUrlGenerators)
    {
        if (media.TryGetMediaPath(propertyAlias, mediaUrlGenerators, out var mediaPath))
        {
            return mediaPath;
        }

        return string.Empty;
    }

    /// <summary>
    ///     Gets the URLs of a media item.
    /// </summary>
    public static string?[] GetUrls(this IMedia media, ContentSettings contentSettings, MediaUrlGeneratorCollection mediaUrlGenerators)
        => contentSettings.Imaging.AutoFillImageProperties
            .Select(field => media.GetUrl(field.Alias, mediaUrlGenerators))
            .Where(link => string.IsNullOrWhiteSpace(link) == false)
            .ToArray();

    /// <summary>
    ///     Gets the URLs of a media item, with the culture each URL is for.
    /// </summary>
    /// <param name="media">The media item.</param>
    /// <param name="contentSettings">The content settings, which define the media file properties.</param>
    /// <param name="mediaUrlGenerators">The media URL generators.</param>
    /// <param name="defaultCulture">The default culture, whose URL comes first for a property that varies by culture.</param>
    /// <returns>
    ///     The URLs. A file property that varies by culture has a URL for each culture with a file, with the default culture
    ///     first and the others in ISO code order; otherwise the culture is <c>null</c>.
    /// </returns>
    public static IEnumerable<(string? Culture, string Url)> GetCultureUrls(
        this IMedia media,
        ContentSettings contentSettings,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        string? defaultCulture)
    {
        foreach (ImagingAutoFillUploadField field in contentSettings.Imaging.AutoFillImageProperties)
        {
            if (media.Properties.TryGetValue(field.Alias, out IProperty? property) is false)
            {
                continue;
            }

            foreach (var culture in GetFileCultures(media, property.PropertyType, defaultCulture))
            {
                if (media.TryGetMediaPath(field.Alias, mediaUrlGenerators, out var mediaPath, culture)
                    && string.IsNullOrWhiteSpace(mediaPath) is false)
                {
                    yield return (culture, mediaPath);
                }
            }
        }
    }

    /// <summary>
    ///     Gets the path of the file that represents an item, from a file property that may vary by culture.
    /// </summary>
    /// <param name="content">The item.</param>
    /// <param name="propertyAlias">The alias of the file property.</param>
    /// <param name="mediaUrlGenerators">The media URL generators.</param>
    /// <param name="defaultCulture">The default culture.</param>
    /// <param name="mediaPath">The path of the representative file, if there is one.</param>
    /// <param name="culture">The culture of the representative file; <c>null</c> for a property that doesn't vary by culture.</param>
    /// <returns><c>true</c> if the item has a file; otherwise, <c>false</c>.</returns>
    /// <remarks>
    ///     An item has one file to represent it wherever the culture doesn't matter, such as its stored media path, its
    ///     file extension and the metadata of properties that don't vary by culture. For a file property that varies by
    ///     culture, that's the default culture's file or, when the default culture has none, the file of the first other
    ///     culture in ISO code order.
    /// </remarks>
    public static bool TryGetRepresentativeMediaPath(
        this IContentBase content,
        string propertyAlias,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        string? defaultCulture,
        out string? mediaPath,
        out string? culture)
    {
        if (content.Properties.TryGetValue(propertyAlias, out IProperty? property))
        {
            foreach (var fileCulture in GetFileCultures(content, property.PropertyType, defaultCulture))
            {
                if (content.TryGetMediaPath(propertyAlias, mediaUrlGenerators, out var path, fileCulture)
                    && string.IsNullOrWhiteSpace(path) is false)
                {
                    mediaPath = path;
                    culture = fileCulture;
                    return true;
                }
            }
        }

        mediaPath = null;
        culture = null;
        return false;
    }

    private static IEnumerable<string?> GetFileCultures(IContentBase content, IPropertyType propertyType, string? defaultCulture)
        => propertyType.VariesByCulture()
            ? content.AvailableCultures
                .OrderBy(culture => culture.InvariantEquals(defaultCulture) ? 0 : 1)
                .ThenBy(culture => culture, StringComparer.OrdinalIgnoreCase)
            : [null];
}
