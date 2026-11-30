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
    ///     first; otherwise the culture is <c>null</c>.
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

            IEnumerable<string?> cultures = property.PropertyType.VariesByCulture()
                ? media.AvailableCultures.OrderBy(culture => culture.InvariantEquals(defaultCulture) ? 0 : 1)
                : [null];

            foreach (var culture in cultures)
            {
                if (media.TryGetMediaPath(field.Alias, mediaUrlGenerators, out var mediaPath, culture)
                    && string.IsNullOrWhiteSpace(mediaPath) is false)
                {
                    yield return (culture, mediaPath);
                }
            }
        }
    }
}
