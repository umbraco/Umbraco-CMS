using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Delivery.Controllers.Dictionary;

/// <summary>
///     Serves the translation of a single dictionary item for a culture.
/// </summary>
[ApiVersion("1.0")]
public class ByKeyDictionaryApiController : DictionaryApiControllerBase
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ByKeyDictionaryApiController"/> class.
    /// </summary>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    /// <param name="languageService">The language service.</param>
    /// <param name="requestCultureService">The service resolving the culture requested by the Accept-Language header.</param>
    public ByKeyDictionaryApiController(
        IDictionaryItemService dictionaryItemService,
        ILanguageService languageService,
        IRequestCultureService requestCultureService)
        : base(dictionaryItemService, languageService, requestCultureService)
    {
    }

    /// <summary>
    ///     Gets the translation of a dictionary item for the culture requested by the Accept-Language header.
    /// </summary>
    /// <param name="key">The key of the dictionary item.</param>
    /// <returns>The translation, or not found when the dictionary item has no translation for the culture.</returns>
    [HttpGet("item/{key}")]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(typeof(ApiDictionaryItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Gets a dictionary translation.")]
    [EndpointDescription("Gets the translation of the dictionary item with the provided key, for the culture requested by the Accept-Language header or the default language.")]
    public async Task<IActionResult> ByKey(string key)
    {
        var isoCode = await GetRequestedIsoCodeAsync();
        if (isoCode is null)
        {
            return NotFound();
        }

        IReadOnlyDictionary<string, string> translations = await DictionaryItemService.GetTranslationsAsync(isoCode);
        return translations.TryGetValue(key, out var value)
            ? Ok(new ApiDictionaryItemResponse(key, isoCode, value))
            : NotFound();
    }
}
