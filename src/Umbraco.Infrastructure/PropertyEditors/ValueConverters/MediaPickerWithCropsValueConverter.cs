using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.DeliveryApi;

namespace Umbraco.Cms.Core.PropertyEditors.ValueConverters;

/// <summary>
/// Converts the value stored by the Media Picker with Crops property editor into a strongly-typed object
/// representing the selected media items and their associated crop data, making it accessible for use in code.
/// </summary>
[DefaultPropertyValueConverter(typeof(JsonValueConverter))]
public class MediaPickerWithCropsValueConverter : MediaPickerWithCropsValueConverterBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MediaPickerWithCropsValueConverter"/> class.
    /// </summary>
    /// <param name="publishedMediaCache">Provides access to the cache of published media items.</param>
    /// <param name="publishedUrlProvider">Resolves URLs for published content and media.</param>
    /// <param name="publishedValueFallback">Handles fallback logic for published property values.</param>
    /// <param name="jsonSerializer">Serializes and deserializes JSON data for property values.</param>
    /// <param name="apiMediaWithCropsBuilder">Builds API representations of media items with crop data.</param>
    /// <param name="publishedMediaStatusFilteringService">The service that filters out media that isn't available in the current culture.</param>
    public MediaPickerWithCropsValueConverter(
        IPublishedMediaCache publishedMediaCache,
        IPublishedUrlProvider publishedUrlProvider,
        IPublishedValueFallback publishedValueFallback,
        IJsonSerializer jsonSerializer,
        IApiMediaWithCropsBuilder apiMediaWithCropsBuilder,
        IPublishedMediaStatusFilteringService publishedMediaStatusFilteringService)
        : base(publishedMediaCache, publishedUrlProvider, publishedValueFallback, jsonSerializer, apiMediaWithCropsBuilder, publishedMediaStatusFilteringService)
    {
    }

    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public MediaPickerWithCropsValueConverter(
        IPublishedMediaCache publishedMediaCache,
        IPublishedUrlProvider publishedUrlProvider,
        IPublishedValueFallback publishedValueFallback,
        IJsonSerializer jsonSerializer,
        IApiMediaWithCropsBuilder apiMediaWithCropsBuilder)
        : this(
            publishedMediaCache,
            publishedUrlProvider,
            publishedValueFallback,
            jsonSerializer,
            apiMediaWithCropsBuilder,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedMediaStatusFilteringService>())
    {
    }

    /// <inheritdoc />
    protected override bool HoldsMultipleItems => true;

    /// <summary>
    /// Determines whether this converter applies to the specified property type.
    /// </summary>
    /// <param name="propertyType">The property type to check.</param>
    /// <returns><c>true</c> if this converter is applicable; otherwise, <c>false</c>.</returns>
    public override bool IsConverter(IPublishedPropertyType propertyType) =>
        propertyType.EditorAlias.Equals(Constants.PropertyEditors.Aliases.MediaPicker3);

    /// <summary>
    /// Determines the CLR type returned for the property value.
    /// </summary>
    /// <param name="propertyType">The published property type to inspect.</param>
    /// <returns><see cref="IEnumerable{MediaWithCrops}" />.</returns>
    public override Type GetPropertyValueType(IPublishedPropertyType propertyType)
        => typeof(IEnumerable<MediaWithCrops>);
}
