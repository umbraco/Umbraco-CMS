using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Delivery.Filters;
using Umbraco.Cms.Api.Delivery.Routing;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Delivery.Controllers.Dictionary;

/// <summary>
///     Base class for the Delivery API endpoints that serve dictionary translations.
/// </summary>
[DeliveryApiDictionaryAccess]
[VersionedDeliveryApiRoute("dictionary")]
[ApiExplorerSettings(GroupName = "Dictionary")]
public abstract class DictionaryApiControllerBase : DeliveryApiControllerBase
{
    private readonly ILanguageService _languageService;
    private readonly IRequestCultureService _requestCultureService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryApiControllerBase"/> class.
    /// </summary>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    /// <param name="languageService">The language service.</param>
    /// <param name="requestCultureService">The service resolving the culture requested by the Accept-Language header.</param>
    protected DictionaryApiControllerBase(
        IDictionaryItemService dictionaryItemService,
        ILanguageService languageService,
        IRequestCultureService requestCultureService)
    {
        DictionaryItemService = dictionaryItemService;
        _languageService = languageService;
        _requestCultureService = requestCultureService;
    }

    /// <summary>
    ///     Gets the dictionary item service.
    /// </summary>
    protected IDictionaryItemService DictionaryItemService { get; }

    /// <summary>
    ///     Gets the ISO code of the language requested by the Accept-Language header, or of the default language when
    ///     no culture is requested.
    /// </summary>
    /// <returns>The ISO code, or <c>null</c> when the requested culture is not a language of the site.</returns>
    protected async Task<string?> GetRequestedIsoCodeAsync()
    {
        var requestedCulture = _requestCultureService.GetRequestedCulture().NullOrWhiteSpaceAsNull();
        if (requestedCulture is null)
        {
            return await _languageService.GetDefaultIsoCodeAsync();
        }

        ILanguage? language = await _languageService.GetAsync(requestedCulture);
        return language?.IsoCode;
    }
}
