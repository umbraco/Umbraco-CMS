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

namespace Umbraco.Cms.Api.Delivery.Controllers.Media;

[ApiVersion("2.0")]
public class ByIdMediaApiController : MediaApiControllerBase
{
    [ActivatorUtilitiesConstructor]
    public ByIdMediaApiController(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder,
        IPublishedMediaStatusFilteringService publishedMediaStatusFilteringService)
        : base(publishedMediaCache, apiMediaWithCropsResponseBuilder, publishedMediaStatusFilteringService)
    {
    }

    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    public ByIdMediaApiController(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder)
        : this(
            publishedMediaCache,
            apiMediaWithCropsResponseBuilder,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedMediaStatusFilteringService>())
    {
    }

    /// <summary>
    ///     Gets a media item by id.
    /// </summary>
    /// <param name="id">The unique identifier of the media item.</param>
    /// <returns>The media item or not found result.</returns>
    [HttpGet("item/{id:guid}")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(IApiMediaWithCropsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ByIdV20(Guid id)
        => Task.FromResult(HandleRequest(id));

    private IActionResult HandleRequest(Guid id)
    {
        IPublishedContent? media = GetAvailableMedia([id]).FirstOrDefault();

        if (media is null)
        {
            return NotFound();
        }

        SetOutputCacheMedia(media);
        return Ok(BuildApiMediaWithCrops(media));
    }
}
