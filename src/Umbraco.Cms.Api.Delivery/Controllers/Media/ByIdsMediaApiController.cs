using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.DeliveryApi;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Delivery.Controllers.Media;

[ApiVersion("2.0")]
public class ByIdsMediaApiController : MediaApiControllerBase
{
    [ActivatorUtilitiesConstructor]
    public ByIdsMediaApiController(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder,
        IPublishedMediaStatusFilteringService publishedMediaStatusFilteringService)
        : base(publishedMediaCache, apiMediaWithCropsResponseBuilder, publishedMediaStatusFilteringService)
    {
    }

    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public ByIdsMediaApiController(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder)
        : this(
            publishedMediaCache,
            apiMediaWithCropsResponseBuilder,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedMediaStatusFilteringService>())
    {
    }

    /// <summary>
    ///     Gets media items by ids.
    /// </summary>
    /// <param name="ids">The unique identifiers of the media items to retrieve.</param>
    /// <returns>The media items.</returns>
    [HttpGet("items")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(IEnumerable<IApiMediaWithCropsResponse>), StatusCodes.Status200OK)]
    public Task<IActionResult> ItemsV20([FromQuery(Name = "id")] HashSet<Guid> ids)
        => Task.FromResult(HandleRequest(ids));

    private IActionResult HandleRequest(HashSet<Guid> ids)
    {
        IPublishedContent[] mediaItems = GetAvailableMedia(ids).ToArray();

        IApiMediaWithCropsResponse[] apiMediaItems = mediaItems
            .Select(BuildApiMediaWithCrops)
            .ToArray();

        SetOutputCacheMedia(mediaItems);
        return Ok(apiMediaItems);
    }
}
