using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Delivery.Controllers.Dictionary;

/// <summary>
///     Serves the dictionary translations for a culture.
/// </summary>
[ApiVersion("2.0")]
public class AllDictionaryApiController : DictionaryApiControllerBase
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="AllDictionaryApiController"/> class.
    /// </summary>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    /// <param name="languageService">The language service.</param>
    /// <param name="requestCultureService">The service resolving the culture requested by the Accept-Language header.</param>
    public AllDictionaryApiController(
        IDictionaryItemService dictionaryItemService,
        ILanguageService languageService,
        IRequestCultureService requestCultureService)
        : base(dictionaryItemService, languageService, requestCultureService)
    {
    }

    /// <summary>
    ///     Gets the dictionary translations for the culture requested by the Accept-Language header.
    /// </summary>
    /// <param name="keyPrefix">An optional prefix that the dictionary item keys must start with.</param>
    /// <returns>The translations by dictionary item key.</returns>
    [HttpGet]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(ApiDictionaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Gets dictionary translations.")]
    [EndpointDescription("Gets the dictionary translations for the culture requested by the Accept-Language header, or the default language, optionally limited to the keys starting with the provided prefix.")]
    public async Task<IActionResult> GetAll(string? keyPrefix = null)
    {
        var isoCode = await GetRequestedIsoCodeAsync();
        if (isoCode is null)
        {
            return NotFound();
        }

        IReadOnlyDictionary<string, string> translations = await DictionaryItemService.GetTranslationsAsync(isoCode);
        if (string.IsNullOrEmpty(keyPrefix) is false)
        {
            translations = translations
                .Where(translation => translation.Key.StartsWith(keyPrefix, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(StringComparer.OrdinalIgnoreCase);
        }

        return Ok(new ApiDictionaryResponse(isoCode, translations));
    }
}
