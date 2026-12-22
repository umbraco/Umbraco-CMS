using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Delivery.Services;

internal sealed partial class RequestCultureService : RequestHeaderHandler, IRequestCultureService
{
    private readonly ILanguageService _languageService;

    public RequestCultureService(IHttpContextAccessor httpContextAccessor, ILanguageService languageService)
        : base(httpContextAccessor)
    {
        _languageService = languageService;
    }

    /// <inheritdoc />
    public string? GetRequestedCulture()
    {
        var acceptLanguage = GetHeaderValue(HeaderNames.AcceptLanguage) ?? string.Empty;
        if (ValidLanguageHeaderRegex().IsMatch(acceptLanguage) is false)
        {
            return null;
        }

        // A well-formed culture that is not a configured language cannot be served: invariant content
        // matches any culture in search, but has no route in an unconfigured culture, so items are
        // dropped after the paging total has been calculated (see #25015). Treat such a culture like
        // an unusable header value, so the request falls back to the default culture.
        return _languageService.GetAsync(acceptLanguage).GetAwaiter().GetResult() is not null
            ? acceptLanguage
            : null;
    }

    // at the time of writing we're introducing this to get rid of accept-language header values like "en-GB,en-US;q=0.9,en;q=0.8",
    // so we don't want to be too restrictive in this regex - keep it simple for now.
    [GeneratedRegex(@"^[\w-]*$")]
    private static partial Regex ValidLanguageHeaderRegex();
}
