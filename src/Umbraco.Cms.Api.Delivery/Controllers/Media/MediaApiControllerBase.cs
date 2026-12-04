using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Api.Common.Builders;
using Umbraco.Cms.Api.Delivery.Caching;
using Umbraco.Cms.Api.Delivery.Filters;
using Umbraco.Cms.Api.Delivery.Routing;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.DeliveryApi;

namespace Umbraco.Cms.Api.Delivery.Controllers.Media;

[DeliveryApiMediaAccess]
[ContextualizeFromAcceptHeaders]
[VersionedDeliveryApiRoute("media")]
[ApiExplorerSettings(GroupName = "Media")]
[OutputCache(PolicyName = Constants.DeliveryApi.OutputCache.MediaCachePolicy)]
public abstract class MediaApiControllerBase : DeliveryApiControllerBase
{
    private readonly IApiMediaWithCropsResponseBuilder _apiMediaWithCropsResponseBuilder;
    private readonly IPublishedMediaStatusFilteringService _publishedMediaStatusFilteringService;
    private IPublishedMediaCache _publishedMediaCache;

    protected MediaApiControllerBase(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder,
        IPublishedMediaStatusFilteringService publishedMediaStatusFilteringService)
    {
        _publishedMediaCache = publishedMediaCache;
        _apiMediaWithCropsResponseBuilder = apiMediaWithCropsResponseBuilder;
        _publishedMediaStatusFilteringService = publishedMediaStatusFilteringService;
    }

    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 22.")]
    protected MediaApiControllerBase(
        IPublishedMediaCache publishedMediaCache,
        IApiMediaWithCropsResponseBuilder apiMediaWithCropsResponseBuilder)
        : this(
            publishedMediaCache,
            apiMediaWithCropsResponseBuilder,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedMediaStatusFilteringService>())
    {
    }

    protected IPublishedMediaCache PublishedMediaCache => _publishedMediaCache;

    /// <summary>
    ///     Gets the media items that are available in the requested culture.
    /// </summary>
    /// <param name="ids">The keys of the media items.</param>
    /// <returns>The available media items; culture variant media without a name in the requested culture is left out.</returns>
    protected IEnumerable<IPublishedContent> GetAvailableMedia(IEnumerable<Guid> ids)
        => _publishedMediaStatusFilteringService.FilterAvailable(ids, culture: null);

    protected IApiMediaWithCropsResponse BuildApiMediaWithCrops(IPublishedContent media)
        => _apiMediaWithCropsResponseBuilder.Build(media);

    /// <summary>
    ///     Stores the resolved media items in the HTTP context for use by the output cache policy.
    /// </summary>
    /// <param name="items">The resolved published media items.</param>
    protected void SetOutputCacheMedia(params IPublishedContent[] items)
        => HttpContext.Items[DeliveryApiOutputCacheKeys.ResolvedMediaItemsKey] = items;

    protected IActionResult ApiMediaQueryOperationStatusResult(ApiMediaQueryOperationStatus status) =>
        status switch
        {
            ApiMediaQueryOperationStatus.FilterOptionNotFound => BadRequest(new ProblemDetailsBuilder()
                .WithTitle("Filter option not found")
                .WithDetail("One of the attempted 'filter' options does not exist")
                .Build()),
            ApiMediaQueryOperationStatus.SelectorOptionNotFound => BadRequest(new ProblemDetailsBuilder()
                .WithTitle("Selector option not found")
                .WithDetail("The attempted 'fetch' option does not exist")
                .Build()),
            ApiMediaQueryOperationStatus.SortOptionNotFound => BadRequest(new ProblemDetailsBuilder()
                .WithTitle("Sort option not found")
                .WithDetail("One of the attempted 'sort' options does not exist")
                .Build()),
            _ => BadRequest(new ProblemDetailsBuilder()
                .WithTitle("Unknown media query status")
                .WithDetail($"Media query status \"{status}\" was not expected here")
                .Build()),
        };
}
