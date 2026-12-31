using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Api.Management.ViewModels.Media;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
/// Provides methods for generating URLs for resized images.
/// </summary>
public class ResizeImageUrlFactory : IResizeImageUrlFactory
{
    private readonly IImageUrlGenerator _imageUrlGenerator;
    private readonly ContentSettings _contentSettings;
    private readonly MediaUrlGeneratorCollection _mediaUrlGenerators;
    private readonly IAbsoluteUrlBuilder _absoluteUrlBuilder;
    private readonly ILanguageService _languageService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResizeImageUrlFactory"/> class.
    /// </summary>
    /// <param name="imageUrlGenerator">The service used to generate image URLs.</param>
    /// <param name="contentSettings">The options for content settings.</param>
    /// <param name="mediaUrlGenerators">A collection of media URL generators.</param>
    /// <param name="absoluteUrlBuilder">The service used to build absolute URLs.</param>
    /// <param name="languageService">The language service, used to put the default culture's URL first.</param>
    [ActivatorUtilitiesConstructor]
    public ResizeImageUrlFactory(
        IImageUrlGenerator imageUrlGenerator,
        IOptions<ContentSettings> contentSettings,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IAbsoluteUrlBuilder absoluteUrlBuilder,
        ILanguageService languageService)
    {
        _imageUrlGenerator = imageUrlGenerator;
        _contentSettings = contentSettings.Value;
        _mediaUrlGenerators = mediaUrlGenerators;
        _absoluteUrlBuilder = absoluteUrlBuilder;
        _languageService = languageService;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResizeImageUrlFactory"/> class.
    /// </summary>
    /// <param name="imageUrlGenerator">The service used to generate image URLs.</param>
    /// <param name="contentSettings">The options for content settings.</param>
    /// <param name="mediaUrlGenerators">A collection of media URL generators.</param>
    /// <param name="absoluteUrlBuilder">The service used to build absolute URLs.</param>
    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public ResizeImageUrlFactory(
        IImageUrlGenerator imageUrlGenerator,
        IOptions<ContentSettings> contentSettings,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IAbsoluteUrlBuilder absoluteUrlBuilder)
        : this(
            imageUrlGenerator,
            contentSettings,
            mediaUrlGenerators,
            absoluteUrlBuilder,
            StaticServiceProvider.Instance.GetRequiredService<ILanguageService>())
    {
    }

    /// <inheritdoc />
    [Obsolete("Please use CreateUrlSetsAsync. Scheduled for removal in Umbraco 22.")]
    public IEnumerable<MediaUrlInfoResponseModel> CreateUrlSets(IEnumerable<IMedia> mediaItems, ImageResizeOptions options)
        => CreateUrlSetsAsync(mediaItems, options).GetAwaiter().GetResult();

    /// <inheritdoc />
    public async Task<IEnumerable<MediaUrlInfoResponseModel>> CreateUrlSetsAsync(IEnumerable<IMedia> mediaItems, ImageResizeOptions options)
    {
        var defaultCulture = await _languageService.GetDefaultIsoCodeAsync();
        return mediaItems.Select(media => new MediaUrlInfoResponseModel(media.Key, CreateUrls(media, options, defaultCulture))).ToArray();
    }

    private IEnumerable<MediaUrlInfo> CreateUrls(IMedia media, ImageResizeOptions options, string? defaultCulture)
        => CreateThumbnailUrls(media.GetCultureUrls(_contentSettings, _mediaUrlGenerators, defaultCulture), options);

    private IEnumerable<MediaUrlInfo> CreateThumbnailUrls(IEnumerable<(string? Culture, string Url)> cultureUrls, ImageResizeOptions options)
    {
        foreach ((string? culture, string url) in cultureUrls)
        {
            var extension = new Uri(url, UriKind.RelativeOrAbsolute).GetFileExtension();
            if (_imageUrlGenerator.SupportedImageFileTypes.InvariantContains(extension) is false)
            {
                // It's okay to return just the image URL for SVGs, as they are always scalable.
                if (extension == "svg")
                {
                    yield return new MediaUrlInfo
                    {
                        Culture = culture,
                        Url = _absoluteUrlBuilder.ToAbsoluteUrl(url).ToString(),
                    };
                }

                continue;
            }

            var imageOptions = new ImageUrlGenerationOptions(url)
            {
                Height = options.Height,
                Width = options.Width,
                ImageCropMode = options.Mode,
                Format = DetermineOutputFormat(extension, options.Format),
            };

            var relativeUrl = _imageUrlGenerator.GetImageUrl(imageOptions);
            if (relativeUrl is null)
            {
                continue;
            }

            yield return new MediaUrlInfo
            {
                Culture = culture,
                Url = _absoluteUrlBuilder.ToAbsoluteUrl(relativeUrl).ToString(),
            };
        }
    }

    /// <summary>
    /// Determines the appropriate output format for an image based on the file extension and requested format.
    /// </summary>
    /// <param name="extension">The source file extension (without leading dot, lowercase).</param>
    /// <param name="requestedFormat">The explicitly requested format (from API request), or null to use automatic determination.</param>
    /// <returns>The format to use for the output image, or null to keep the original format.</returns>
    /// <remarks>
    /// Format determination logic:
    /// 1. If a format is explicitly requested, use it
    /// 2. If the source file is not a native image format (e.g., PDF), convert to WebP
    /// 3. For native image formats (JPG, PNG, etc.), keep original format (null = no conversion)
    /// </remarks>
    private string? DetermineOutputFormat(string extension, string? requestedFormat)
    {
        // If user explicitly requested a format, honor it
        if (!string.IsNullOrWhiteSpace(requestedFormat))
        {
            return requestedFormat;
        }

        if (string.IsNullOrEmpty(extension))
        {
            return null;
        }

        var isNativeImageFormat = _contentSettings.Imaging.ImageFileTypes
            .Any(format => format.Equals(extension, StringComparison.OrdinalIgnoreCase));

        return isNativeImageFormat ? null : "webp";
    }
}
