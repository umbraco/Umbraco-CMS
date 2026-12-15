using System.Text.Json;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Search.PropertyValueHandlers;

/// <summary>
/// Indexes exact-match string property values (dropdowns, radio buttons, checkbox lists) as keywords.
/// </summary>
internal sealed class KeywordStringPropertyValueHandler : IPropertyValueHandler, ICorePropertyValueHandler
{
    private readonly IJsonSerializer _jsonSerializer;
    private readonly ILogger<KeywordStringPropertyValueHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="KeywordStringPropertyValueHandler"/> class.
    /// </summary>
    /// <param name="jsonSerializer">The JSON serializer used to deserialize JSON-stored multi-value selections.</param>
    /// <param name="logger">The logger used to report stored values that cannot be deserialized.</param>
    public KeywordStringPropertyValueHandler(IJsonSerializer jsonSerializer, ILogger<KeywordStringPropertyValueHandler> logger)
    {
        _jsonSerializer = jsonSerializer;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool CanHandle(IPropertyType propertyType)
        => propertyType.PropertyEditorAlias is Cms.Core.Constants.PropertyEditors.Aliases.MultipleDropDown
            or Cms.Core.Constants.PropertyEditors.Aliases.SingleDropDown
            or Cms.Core.Constants.PropertyEditors.Aliases.RadioButtonList
            or Cms.Core.Constants.PropertyEditors.Aliases.CheckBoxList;

    /// <inheritdoc />
    public IEnumerable<IndexField> GetIndexFields(IProperty property, string? culture, string? segment, bool published, IContentBase contentContext)
    {
        var value = property.GetValue(culture, segment, published) as string;
        if (value.IsNullOrWhiteSpace())
        {
            return [];
        }

        var keywords = value.DetectIsJson()
            ? ParseJsonValue(value, property, culture, segment, contentContext)
            : [value];
        return keywords?.Length > 0
            ? [new IndexField(property.Alias, new IndexValue { Keywords = keywords }, culture, segment)]
            : [];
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
                "Failed to deserialize keyword value for property {PropertyAlias} of content {ContentKey} (Culture: {Culture}, Segment: {Segment}) - skipped indexing of property value.",
                property.Alias,
                contentContext.Key,
                culture,
                segment);
            return null;
        }
    }
}
