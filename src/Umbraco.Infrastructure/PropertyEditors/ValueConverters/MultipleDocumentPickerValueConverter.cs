// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors.ValueConverters;

/// <summary>
///     Provides property value conversion for multiple document picker properties.
/// </summary>
[DefaultPropertyValueConverter(typeof(JsonValueConverter))]
public class MultipleDocumentPickerValueConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
{
    private readonly IJsonSerializer _jsonSerializer;
    private readonly IPublishedContentCache _publishedContentCache;
    private readonly IApiContentBuilder _apiContentBuilder;
    private readonly IVariationContextAccessor _variationContextAccessor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MultipleDocumentPickerValueConverter" /> class.
    /// </summary>
    /// <param name="jsonSerializer">The JSON serializer.</param>
    /// <param name="publishedContentCache">The published content cache.</param>
    /// <param name="apiContentBuilder">The API content builder.</param>
    /// <param name="variationContextAccessor">The variation context accessor.</param>
    public MultipleDocumentPickerValueConverter(
        IJsonSerializer jsonSerializer,
        IPublishedContentCache publishedContentCache,
        IApiContentBuilder apiContentBuilder,
        IVariationContextAccessor variationContextAccessor)
    {
        _jsonSerializer = jsonSerializer;
        _publishedContentCache = publishedContentCache;
        _apiContentBuilder = apiContentBuilder;
        _variationContextAccessor = variationContextAccessor;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="MultipleDocumentPickerValueConverter" /> class.
    /// </summary>
    /// <param name="jsonSerializer">The JSON serializer.</param>
    /// <param name="publishedContentCache">The published content cache.</param>
    /// <param name="apiContentBuilder">The API content builder.</param>
    [Obsolete("Use the non-obsolete constructor instead. Scheduled for removal in Umbraco 21.")]
    public MultipleDocumentPickerValueConverter(
        IJsonSerializer jsonSerializer,
        IPublishedContentCache publishedContentCache,
        IApiContentBuilder apiContentBuilder)
        : this(
            jsonSerializer,
            publishedContentCache,
            apiContentBuilder,
            StaticServiceProvider.Instance.GetRequiredService<IVariationContextAccessor>())
    {
    }

    /// <inheritdoc />
    public override bool IsConverter(IPublishedPropertyType propertyType)
        => propertyType.EditorAlias.Equals(Constants.PropertyEditors.Aliases.MultipleDocumentPicker);

    /// <inheritdoc />
    public override Type GetPropertyValueType(IPublishedPropertyType propertyType)
        => typeof(IEnumerable<IPublishedContent>);

    /// <inheritdoc />
    public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType)
        => PropertyCacheLevel.Elements;

    /// <inheritdoc />
    public override bool? IsValue(object? value, PropertyValueLevel level)
        => value is not null && value.ToString() != "[]";

    /// <inheritdoc />
    public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
        => source?.ToString();

    /// <inheritdoc />
    public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        => GetDocuments(inter, preview);

    /// <inheritdoc />
    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevel(IPublishedPropertyType propertyType)
        => GetPropertyCacheLevel(propertyType);

    /// <inheritdoc />
    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevelForExpansion(IPublishedPropertyType propertyType)
        => PropertyCacheLevel.Snapshot;

    /// <inheritdoc />
    public Type GetDeliveryApiPropertyValueType(IPublishedPropertyType propertyType)
        => typeof(IEnumerable<IApiContent>);

    /// <inheritdoc />
    public object? ConvertIntermediateToDeliveryApiObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview, bool expanding)
        => GetDocuments(inter, preview)
            // The culture is only checked in preview. Outside preview, documents that aren't published in the
            // requested culture have no route, so the API content builder already omits them.
            .Where(document => preview is false || IsAvailableInRequestedCulture(document))
            .Select(_apiContentBuilder.Build)
            .WhereNotNull()
            .ToArray();

    private IPublishedContent[] GetDocuments(object? inter, bool preview)
    {
        var value = inter as string;
        if (value.IsNullOrWhiteSpace())
        {
            return [];
        }

        Guid[]? keys = _jsonSerializer.Deserialize<Guid[]>(value);
        if (keys is null || keys.Length == 0)
        {
            return [];
        }

        // The documents are read in one batch rather than once per key.
        var documentsByKey = new Dictionary<Guid, IPublishedContent>();
        foreach (IPublishedContent document in _publishedContentCache.GetByIds(preview, keys.Distinct().ToArray()))
        {
            documentsByKey[document.Key] = document;
        }

        return keys
            .Select(key => documentsByKey.GetValueOrDefault(key))
            .WhereNotNull()
            .ToArray();
    }

    private bool IsAvailableInRequestedCulture(IPublishedContent document)
        => _variationContextAccessor.VariationContext?.Culture is not { } culture
           || document.IsInvariantOrHasCulture(culture);
}
