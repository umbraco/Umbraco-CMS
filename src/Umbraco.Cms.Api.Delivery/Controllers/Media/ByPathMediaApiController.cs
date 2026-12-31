using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.DeliveryApi;

namespace Umbraco.Cms.Api.Delivery.Controllers.Media;

[ApiVersion("2.0")]
public class ByPathMediaApiController : MediaApiControllerBase
{
    private readonly IApiMediaQueryService _apiMediaQueryService;

    [ActivatorUtilitiesConstructor]
    public ByPathMediaApiController(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder,
        IApiMediaQueryService apiMediaQueryService,
        IPublishedMediaStatusFilteringService publishedMediaStatusFilteringService)
        : base(publishedMediaCache, apiMediaWithCropsResponseBuilder, publishedMediaStatusFilteringService)
        => _apiMediaQueryService = apiMediaQueryService;

    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public ByPathMediaApiController(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder,
        IApiMediaQueryService apiMediaQueryService)
        : this(
            publishedMediaCache,
            apiMediaWithCropsResponseBuilder,
            apiMediaQueryService,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedMediaStatusFilteringService>())
    {
    }

    /// <summary>
    ///     Gets a media item by its path.
    /// </summary>
    /// <param name="path">The path of the media item.</param>
    /// <returns>The media item or not found result.</returns>
    [HttpGet("item/{*path}")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(IApiMediaWithCropsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ByPathV20(string path)
        => Task.FromResult(HandleRequest(path));

    private IActionResult HandleRequest(string path)
    {
        path = DecodePath(path);

        IPublishedContent? media = _apiMediaQueryService.GetByPath(path);
        if (media is null)
        {
            return NotFound();
        }

        SetOutputCacheMedia(media);
        return Ok(BuildApiMediaWithCrops(media));
    }
}
