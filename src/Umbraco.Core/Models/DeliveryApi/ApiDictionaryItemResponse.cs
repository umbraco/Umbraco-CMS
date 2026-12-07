namespace Umbraco.Cms.Core.Models.DeliveryApi;

/// <summary>
///     Represents the translation of a single dictionary item for a culture in the Delivery API.
/// </summary>
public sealed class ApiDictionaryItemResponse
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ApiDictionaryItemResponse"/> class.
    /// </summary>
    /// <param name="key">The key of the dictionary item.</param>
    /// <param name="culture">The culture of the translation.</param>
    /// <param name="value">The translation.</param>
    public ApiDictionaryItemResponse(string key, string culture, string value)
    {
        Key = key;
        Culture = culture;
        Value = value;
    }

    /// <summary>
    ///     Gets the key of the dictionary item.
    /// </summary>
    public string Key { get; }

    /// <summary>
    ///     Gets the culture of the translation.
    /// </summary>
    public string Culture { get; }

    /// <summary>
    ///     Gets the translation.
    /// </summary>
    public string Value { get; }
}
