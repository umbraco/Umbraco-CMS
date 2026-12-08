using System.Text.Json;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Extensions;
using IndexValue = Umbraco.Cms.Core.Search.Indexing.IndexValue;

namespace Umbraco.Cms.Infrastructure.Search.PropertyValueHandlers;

/// <summary>
/// Indexes tags property values as keywords, parsing either JSON or delimiter-separated storage.
/// </summary>
internal sealed class TagsPropertyValueHandler : IPropertyValueHandler, ICorePropertyValueHandler
{
    private readonly IJsonSerializer _jsonSerializer;
    private readonly IDataTypeConfigurationCache _dataTypeConfigurationCache;
    private readonly ILogger<TagsPropertyValueHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TagsPropertyValueHandler"/> class.
    /// </summary>
    /// <param name="jsonSerializer">The JSON serializer used to deserialize JSON-stored tag values.</param>
    /// <param name="dataTypeConfigurationCache">The cache used to resolve the property's tag configuration (storage type and delimiter).</param>
    /// <param name="logger">The logger used to report stored values that cannot be deserialized.</param>
    public TagsPropertyValueHandler(IJsonSerializer jsonSerializer, IDataTypeConfigurationCache dataTypeConfigurationCache, ILogger<TagsPropertyValueHandler> logger)
    {
        _jsonSerializer = jsonSerializer;
        _dataTypeConfigurationCache = dataTypeConfigurationCache;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool CanHandle(IPropertyType propertyType)
        => propertyType.PropertyEditorAlias is Umbraco.Cms.Core.Constants.PropertyEditors.Aliases.Tags;

    /// <inheritdoc />
    public IEnumerable<IndexField> GetIndexFields(IProperty property, string? culture, string? segment, bool published, IContentBase contentContext)
    {
        var values = ParsePropertyValue(property, culture, segment, published, contentContext);
        return values?.Length > 0
            ? [new IndexField(property.Alias, new IndexValue { Keywords = values }, culture, segment)]
            : [];
    }

    private string[]? ParsePropertyValue(IProperty property, string? culture, string? segment, bool published, IContentBase contentContext)
    {
        var value = property.GetValue(culture, segment, published) as string;
        if (value.IsNullOrWhiteSpace())
        {
            return null;
        }

        TagConfiguration tagConfiguration = _dataTypeConfigurationCache.GetConfigurationAs<TagConfiguration>(property.PropertyType.DataTypeKey)
                                            ?? new TagConfiguration();
        tagConfiguration.Delimiter = tagConfiguration.Delimiter == default ? ',' : tagConfiguration.Delimiter;

        return tagConfiguration.StorageType switch
        {
            TagsStorageType.Json when value.DetectIsJson() => ParseJsonValue(value, property, culture, segment, contentContext),
            TagsStorageType.Csv => value.Split(tagConfiguration.Delimiter, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            _ => null
        };
    }

    private string[]? ParseJsonValue(string value, IProperty property, string? culture, string? segment, IContentBase contentContext)
    {
        try
        {
            return _jsonSerializer.Deserialize<string[]>(value);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to deserialize tags value for property {PropertyAlias} of content {ContentKey} (Culture: {Culture}, Segment: {Segment}) - skipped indexing of property value.",
                property.Alias,
                contentContext.Key,
                culture,
                segment);
            return null;
        }
    }
}
