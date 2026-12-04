using System.Drawing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Media;

/// <summary>
/// Provides methods to manage auto-fill properties for upload fields.
/// </summary>
/// <remarks>
/// An auto-fill property is filled from the file value whose culture and segment it can hold. A property that varies
/// less than the file describes the file of the default segment and, when it doesn't vary by culture, the file that
/// represents the item: the default language's file or, when that has none, another language's file (see
/// <see cref="MediaExtensions.TryGetRepresentativeMediaPath" />).
/// </remarks>
public class UploadAutoFillProperties
{
    private readonly IImageDimensionExtractor _imageDimensionExtractor;
    private readonly ILogger<UploadAutoFillProperties> _logger;
    private readonly MediaFileManager _mediaFileManager;
    private readonly IDefaultCultureAccessor _defaultCultureAccessor;
    private readonly Lazy<MediaUrlGeneratorCollection> _mediaUrlGenerators;

    /// <summary>
    ///     Initializes a new instance of the <see cref="UploadAutoFillProperties"/> class.
    /// </summary>
    /// <param name="mediaFileManager">The media file manager.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="imageDimensionExtractor">The image dimension extractor.</param>
    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public UploadAutoFillProperties(
        MediaFileManager mediaFileManager,
        ILogger<UploadAutoFillProperties> logger,
        IImageDimensionExtractor imageDimensionExtractor)
        : this(
            mediaFileManager,
            logger,
            imageDimensionExtractor,
            StaticServiceProvider.Instance.GetRequiredService<IDefaultCultureAccessor>(),
            new Lazy<MediaUrlGeneratorCollection>(() => StaticServiceProvider.Instance.GetRequiredService<MediaUrlGeneratorCollection>()))
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="UploadAutoFillProperties"/> class.
    /// </summary>
    /// <param name="mediaFileManager">The media file manager.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="imageDimensionExtractor">The image dimension extractor.</param>
    /// <param name="defaultCultureAccessor">The accessor for the default language.</param>
    /// <param name="mediaUrlGenerators">
    ///     The media URL generators, used to find the file that represents an item. Lazy, as property editors that generate
    ///     media URLs depend on this class.
    /// </param>
    public UploadAutoFillProperties(
        MediaFileManager mediaFileManager,
        ILogger<UploadAutoFillProperties> logger,
        IImageDimensionExtractor imageDimensionExtractor,
        IDefaultCultureAccessor defaultCultureAccessor,
        Lazy<MediaUrlGeneratorCollection> mediaUrlGenerators)
    {
        _mediaFileManager = mediaFileManager ?? throw new ArgumentNullException(nameof(mediaFileManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _imageDimensionExtractor = imageDimensionExtractor ?? throw new ArgumentNullException(nameof(imageDimensionExtractor));
        _defaultCultureAccessor = defaultCultureAccessor ?? throw new ArgumentNullException(nameof(defaultCultureAccessor));
        _mediaUrlGenerators = mediaUrlGenerators ?? throw new ArgumentNullException(nameof(mediaUrlGenerators));
    }

    /// <summary>
    /// Resets the auto-fill properties of a content item, for a specified auto-fill configuration.
    /// </summary>
    /// <param name="content">The content item.</param>
    /// <param name="autoFillConfig">The auto-fill configuration.</param>
    /// <param name="culture">Variation language.</param>
    /// <param name="segment">Variation segment.</param>
    public void Reset(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string? culture, string? segment)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(autoFillConfig);

        ResetProperties(content, autoFillConfig, culture, segment);
    }

    /// <summary>
    /// Populates the auto-fill properties of a content item, for a specified auto-fill configuration.
    /// </summary>
    /// <param name="content">The content item.</param>
    /// <param name="autoFillConfig">The auto-fill configuration.</param>
    /// <param name="filepath">The filesystem path to the uploaded file.</param>
    /// <param name="culture">Variation language.</param>
    /// <param name="segment">Variation segment.</param>
    /// <remarks>
    /// The <paramref name="filepath" /> parameter is the path relative to the filesystem.
    /// </remarks>
    public void Populate(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string filepath, string? culture, string? segment)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(autoFillConfig);

        // no file = reset, file = auto-fill
        if (filepath.IsNullOrWhiteSpace())
        {
            ResetProperties(content, autoFillConfig, culture, segment);
        }
        else
        {
            // it might not exist if the media item has been created programatically but doesn't have a file persisted yet.
            if (_mediaFileManager.FileSystem.FileExists(filepath))
            {
                // if anything goes wrong, just reset the properties
                try
                {
                    using (Stream filestream = _mediaFileManager.FileSystem.OpenFile(filepath))
                    {
                        SetProperties(content, autoFillConfig, filepath, filestream, culture, segment);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not populate upload auto-fill properties for file '{File}'.", filepath);
                    ResetProperties(content, autoFillConfig, culture, segment);
                }
            }
        }
    }

    /// <summary>
    /// Populates the auto-fill properties of a content item.
    /// </summary>
    /// <param name="content">The content item.</param>
    /// <param name="autoFillConfig">The automatic fill configuration.</param>
    /// <param name="filepath">The filesystem-relative filepath, or null to clear properties.</param>
    /// <param name="filestream">The stream containing the file data.</param>
    /// <param name="culture">Variation language.</param>
    /// <param name="segment">Variation segment.</param>
    public void Populate(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string filepath, Stream filestream, string culture, string segment)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(autoFillConfig);

        // no file = reset, file = auto-fill
        if (filepath.IsNullOrWhiteSpace() || filestream == null)
        {
            ResetProperties(content, autoFillConfig, culture, segment);
        }
        else
        {
            SetProperties(content, autoFillConfig, filepath, filestream, culture, segment);
        }
    }

    private void SetProperties(IContentBase content, ImagingAutoFillUploadField autoFillConfig, Size? size, long? length, string extension, string? culture, string? segment)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(autoFillConfig);

        void SetProperty(string alias, object? value) => this.SetProperty(content, autoFillConfig, alias, value, culture, segment, reset: false);

        SetProperty(autoFillConfig.WidthFieldAlias, size.HasValue ? size.Value.Width.ToInvariantString() : null);
        SetProperty(autoFillConfig.HeightFieldAlias, size.HasValue ? size.Value.Height.ToInvariantString() : null);
        SetProperty(autoFillConfig.LengthFieldAlias, length);
        SetProperty(autoFillConfig.ExtensionFieldAlias, extension);
    }

    private void SetProperties(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string filepath, Stream filestream, string? culture, string? segment)
    {
        var extension = (Path.GetExtension(filepath) ?? string.Empty).TrimStart('.');

        Size? size = _imageDimensionExtractor.IsSupportedImageFormat(extension)
            ? _imageDimensionExtractor.GetDimensions(filestream) ?? new Size(Constants.Conventions.Media.DefaultSize, Constants.Conventions.Media.DefaultSize)
            : null;

        SetProperties(content, autoFillConfig, size, filestream?.Length, extension, culture, segment);
    }

    private void ResetProperties(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string? culture, string? segment)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(autoFillConfig);

        void ResetProperty(string alias) => SetProperty(content, autoFillConfig, alias, null, culture, segment, reset: true);

        ResetProperty(autoFillConfig.WidthFieldAlias);
        ResetProperty(autoFillConfig.HeightFieldAlias);
        ResetProperty(autoFillConfig.LengthFieldAlias);
        ResetProperty(autoFillConfig.ExtensionFieldAlias);
    }

    private void SetProperty(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string alias, object? value, string? culture, string? segment, bool reset)
    {
        if (string.IsNullOrEmpty(alias) || content.Properties.TryGetValue(alias, out IProperty? property) is false)
        {
            return;
        }

        IPropertyType propertyType = property.PropertyType;
        if (segment is not null && propertyType.VariesBySegment() is false)
        {
            return;
        }

        if (culture is not null && propertyType.VariesByCulture() is false && DescribesRepresentativeFile(content, autoFillConfig, culture, reset) is false)
        {
            return;
        }

        var propertyCulture = propertyType.VariesByCulture() ? culture : null;
        var propertySegment = propertyType.VariesBySegment() ? segment : null;
        if (propertyType.SupportsVariation(propertyCulture, propertySegment))
        {
            property.SetValue(value, propertyCulture, propertySegment);
        }
    }

    // A property that doesn't vary by culture describes the file that represents the item, so it's filled from that
    // culture's file, and reset only when no culture has a file.
    private bool DescribesRepresentativeFile(IContentBase content, ImagingAutoFillUploadField autoFillConfig, string culture, bool reset)
    {
        var hasFile = content.TryGetRepresentativeMediaPath(
            autoFillConfig.Alias,
            _mediaUrlGenerators.Value,
            _defaultCultureAccessor.DefaultCulture,
            out _,
            out var representativeCulture);

        return reset
            ? hasFile is false
            : culture.InvariantEquals(representativeCulture);
    }
}
