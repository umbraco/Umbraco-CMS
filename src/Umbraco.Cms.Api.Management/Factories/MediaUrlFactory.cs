using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Api.Management.ViewModels.Media;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
/// Provides methods for generating URLs for media items within the Umbraco CMS.
/// </summary>
public class MediaUrlFactory : IMediaUrlFactory
{
    private readonly ContentSettings _contentSettings;
    private readonly MediaUrlGeneratorCollection _mediaUrlGenerators;
    private readonly IAbsoluteUrlBuilder _absoluteUrlBuilder;
    private readonly ILanguageService _languageService;

    /// <summary>
    /// Initializes a new instance of the <see cref="MediaUrlFactory"/> class.
    /// </summary>
    /// <param name="contentSettings">The options containing content settings used for media URL generation.</param>
    /// <param name="mediaUrlGenerators">A collection of <see cref="IMediaUrlGenerator"/> instances used to generate media URLs.</param>
    /// <param name="absoluteUrlBuilder">The service used to build absolute URLs for media items.</param>
    /// <param name="languageService">The language service, used to put the default culture's URL first.</param>
    [ActivatorUtilitiesConstructor]
    public MediaUrlFactory(
        IOptions<ContentSettings> contentSettings,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IAbsoluteUrlBuilder absoluteUrlBuilder,
        ILanguageService languageService)
    {
        _contentSettings = contentSettings.Value;
        _mediaUrlGenerators = mediaUrlGenerators;
        _absoluteUrlBuilder = absoluteUrlBuilder;
        _languageService = languageService;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MediaUrlFactory"/> class with the specified content settings, media URL generators, and absolute URL builder.
    /// </summary>
    /// <param name="contentSettings">The options containing content settings used for media URL generation.</param>
    /// <param name="mediaUrlGenerators">A collection of <see cref="IMediaUrlGenerator"/> instances used to generate media URLs.</param>
    /// <param name="absoluteUrlBuilder">The service used to build absolute URLs for media items.</param>
    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public MediaUrlFactory(
        IOptions<ContentSettings> contentSettings,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IAbsoluteUrlBuilder absoluteUrlBuilder)
        : this(
            contentSettings,
            mediaUrlGenerators,
            absoluteUrlBuilder,
            StaticServiceProvider.Instance.GetRequiredService<ILanguageService>())
    {
    }

    /// <summary>
    /// Generates a collection of <see cref="MediaUrlInfo"/> objects containing URLs for the specified media item.
    /// </summary>
    /// <param name="media">The <see cref="IMedia"/> item for which to generate URLs.</param>
    /// <returns>
    /// An <see cref="IEnumerable{MediaUrlInfo}"/> containing the URLs associated with the media item. A file property that varies
    /// by culture has a URL for each culture with a file, with the <c>Culture</c> set and the default culture first; otherwise the
    /// <c>Culture</c> is <c>null</c>. If the media is trashed, the URLs are generated accordingly.
    /// </returns>
    [Obsolete("Please use CreateUrlsAsync. Scheduled for removal in Umbraco 22.")]
    public IEnumerable<MediaUrlInfo> CreateUrls(IMedia media)
        => CreateUrlsAsync(media).GetAwaiter().GetResult();

    /// <inheritdoc />
    public async Task<IEnumerable<MediaUrlInfo>> CreateUrlsAsync(IMedia media)
        => CreateUrls(media, await _languageService.GetDefaultIsoCodeAsync());

    private IEnumerable<MediaUrlInfo> CreateUrls(IMedia media, string? defaultCulture)
        => media
            .GetCultureUrls(_contentSettings, _mediaUrlGenerators, defaultCulture)
            .Select(url => new MediaUrlInfo { Culture = url.Culture, Url = CreateMediaUrl(url.Url, media.Trashed) })
            .ToArray();

    private string CreateMediaUrl(string mediaUrl, bool isTrashed)
    {
        var url = _absoluteUrlBuilder.ToAbsoluteUrl(mediaUrl).ToString();

        return isTrashed && _contentSettings.EnableMediaRecycleBinProtection
            ? AddProtectedSuffixToMediaUrl(url)
            : url;
    }

    private static string AddProtectedSuffixToMediaUrl(string url) => Path.ChangeExtension(url, Constants.Conventions.Media.TrashedMediaSuffix + Path.GetExtension(url));

    /// <summary>
    /// Generates a collection of <see cref="MediaUrlInfoResponseModel"/> instances containing URL sets for the specified media items.
    /// </summary>
    /// <param name="mediaItems">The media items for which to generate URL sets.</param>
    /// <returns>An <see cref="IEnumerable{MediaUrlInfoResponseModel}"/> with URL information for each media item.</returns>
    [Obsolete("Please use CreateUrlSetsAsync. Scheduled for removal in Umbraco 22.")]
    public IEnumerable<MediaUrlInfoResponseModel> CreateUrlSets(IEnumerable<IMedia> mediaItems)
        => CreateUrlSetsAsync(mediaItems).GetAwaiter().GetResult();

    /// <inheritdoc />
    public async Task<IEnumerable<MediaUrlInfoResponseModel>> CreateUrlSetsAsync(IEnumerable<IMedia> mediaItems)
    {
        var defaultCulture = await _languageService.GetDefaultIsoCodeAsync();
        return mediaItems.Select(media => new MediaUrlInfoResponseModel(media.Key, CreateUrls(media, defaultCulture))).ToArray();
    }
}
