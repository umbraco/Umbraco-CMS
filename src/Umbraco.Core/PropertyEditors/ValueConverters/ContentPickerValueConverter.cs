using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors.ValueConverters;

/// <summary>
///     Provides property value conversion for content picker properties.
/// </summary>
public class ContentPickerValueConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
{
    private static readonly List<string> PropertiesToExclude = new()
    {
        Constants.Conventions.Content.InternalRedirectId.ToLower(CultureInfo.InvariantCulture),
        Constants.Conventions.Content.Redirect.ToLower(CultureInfo.InvariantCulture),
    };

    private readonly IPublishedContentCache _publishedContentCache;
    private readonly IApiContentBuilder _apiContentBuilder;
    private readonly IVariationContextAccessor _variationContextAccessor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ContentPickerValueConverter" /> class.
    /// </summary>
    /// <param name="publishedContentCache">The published content cache.</param>
    /// <param name="apiContentBuilder">The API content builder.</param>
    /// <param name="variationContextAccessor">The variation context accessor.</param>
    public ContentPickerValueConverter(
        IPublishedContentCache publishedContentCache,
        IApiContentBuilder apiContentBuilder,
        IVariationContextAccessor variationContextAccessor)
    {
        _publishedContentCache = publishedContentCache;
        _apiContentBuilder = apiContentBuilder;
        _variationContextAccessor = variationContextAccessor;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ContentPickerValueConverter" /> class.
    /// </summary>
    /// <param name="publishedContentCache">The published content cache.</param>
    /// <param name="apiContentBuilder">The API content builder.</param>
    [Obsolete("Use the non-obsolete constructor instead. Scheduled for removal in Umbraco 20.")]
    public ContentPickerValueConverter(
        IPublishedContentCache publishedContentCache,
        IApiContentBuilder apiContentBuilder)
        : this(
            publishedContentCache,
            apiContentBuilder,
            StaticServiceProvider.Instance.GetRequiredService<IVariationContextAccessor>())
    {
    }

    /// <inheritdoc />
    public override bool IsConverter(IPublishedPropertyType propertyType)
        => propertyType.EditorAlias.Equals(Constants.PropertyEditors.Aliases.ContentPicker);

    /// <inheritdoc />
    public override Type GetPropertyValueType(IPublishedPropertyType propertyType)
        => typeof(IPublishedContent);

    /// <inheritdoc />
    public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType)
        => PropertyCacheLevel.Elements;

    /// <inheritdoc />
    public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
    {
        if (source == null)
        {
            return null;
        }

        if (source is not string)
        {
            Attempt<int> attemptConvertInt = source.TryConvertTo<int>();
            if (attemptConvertInt.Success)
            {
                return attemptConvertInt.Result;
            }
        }

        // Don't attempt to convert to int for UDI
        if (source is string strSource
            && !string.IsNullOrWhiteSpace(strSource)
            && !strSource.StartsWith("umb")
            && int.TryParse(strSource, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intValue))
        {
            return intValue;
        }

        Attempt<Udi> attemptConvertUdi = source.TryConvertTo<Udi>();
        if (attemptConvertUdi.Success)
        {
            return attemptConvertUdi.Result;
        }

        // Read any format a picker stores. A value holding several documents converts to the first, as this editor holds one.
        if (EntityPickerValueParser.ParseKeys(source, Constants.UdiEntityType.Document) is [var firstKey, ..])
        {
            return new GuidUdi(Constants.UdiEntityType.Document, firstKey);
        }

        return null;
    }

    /// <inheritdoc />
    public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
    {
        // Built-in routing properties (umbracoInternalRedirectId, umbracoRedirect) are excluded
        // from content resolution; return the raw intermediate value so PublishedRouter can use it.
        if (IsExcludedProperty(propertyType))
        {
            return inter;
        }

        return GetContent(propertyType, inter, preview);
    }

    /// <inheritdoc />
    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevel(IPublishedPropertyType propertyType) => GetPropertyCacheLevel(propertyType);

    /// <inheritdoc />
    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevelForExpansion(IPublishedPropertyType propertyType) => PropertyCacheLevel.Snapshot;

    /// <inheritdoc />
    public Type GetDeliveryApiPropertyValueType(IPublishedPropertyType propertyType) => typeof(IApiContent);

    /// <inheritdoc />
    public object? ConvertIntermediateToDeliveryApiObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview, bool expanding)
    {
        IPublishedContent? content = GetContent(propertyType, inter, preview);

        // The culture is only checked in preview. Outside preview, content that isn't published in the requested
        // culture has no route, so the API content builder already omits it.
        if (content == null || (preview && IsAvailableInRequestedCulture(content) is false))
        {
            return null;
        }

        return _apiContentBuilder.Build(content);
    }

    private bool IsAvailableInRequestedCulture(IPublishedContent content)
        => _variationContextAccessor.VariationContext?.Culture is not { } culture
           || content.IsInvariantOrHasCulture(culture);

    private static bool IsExcludedProperty(IPublishedPropertyType propertyType)
        => propertyType.Alias is not null
           && PropertiesToExclude.Contains(propertyType.Alias.ToLower(CultureInfo.InvariantCulture));

    private IPublishedContent? GetContent(IPublishedPropertyType propertyType, object? inter, bool preview)
    {
        if (inter is null || IsExcludedProperty(propertyType))
        {
            return null;
        }

        if (inter is int id)
        {
            return _publishedContentCache.GetById(preview, id);
        }

        if (inter is not GuidUdi udi)
        {
            return null;
        }

        IPublishedContent? content = _publishedContentCache.GetById(preview, udi.Guid);
        return content?.ContentType.ItemType == PublishedItemType.Content ? content : null;
    }
}
