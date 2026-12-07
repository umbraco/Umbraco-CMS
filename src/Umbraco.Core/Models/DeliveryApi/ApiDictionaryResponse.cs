namespace Umbraco.Cms.Core.Models.DeliveryApi;

/// <summary>
///     Represents the translations of dictionary items for a culture in the Delivery API.
/// </summary>
public sealed class ApiDictionaryResponse
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ApiDictionaryResponse"/> class.
    /// </summary>
    /// <param name="culture">The culture of the translations.</param>
    /// <param name="translations">The translations by dictionary item key.</param>
    public ApiDictionaryResponse(string culture, IReadOnlyDictionary<string, string> translations)
    {
        Culture = culture;
        Translations = translations;
    }

    /// <summary>
    ///     Gets the culture of the translations.
    /// </summary>
    public string Culture { get; }

    /// <summary>
    ///     Gets the translations by dictionary item key.
    /// </summary>
    public IReadOnlyDictionary<string, string> Translations { get; }
}
