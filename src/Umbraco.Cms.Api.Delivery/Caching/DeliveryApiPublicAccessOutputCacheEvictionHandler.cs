using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Api.Delivery.Caching;

/// <summary>
///     Handles <see cref="PublicAccessCacheRefresherNotification"/> to evict all Delivery API content output cache
///     entries, so that responses cached before a Public Access change are not served after it.
/// </summary>
internal sealed class DeliveryApiPublicAccessOutputCacheEvictionHandler : INotificationAsyncHandler<PublicAccessCacheRefresherNotification>
{
    private readonly IDeliveryApiOutputCacheManager _deliveryApiOutputCacheManager;
    private readonly ILogger<DeliveryApiPublicAccessOutputCacheEvictionHandler> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DeliveryApiPublicAccessOutputCacheEvictionHandler"/> class.
    /// </summary>
    /// <param name="deliveryApiOutputCacheManager">The Delivery API output cache manager for evicting cached responses.</param>
    /// <param name="logger">The logger.</param>
    public DeliveryApiPublicAccessOutputCacheEvictionHandler(
        IDeliveryApiOutputCacheManager deliveryApiOutputCacheManager,
        ILogger<DeliveryApiPublicAccessOutputCacheEvictionHandler> logger)
    {
        _deliveryApiOutputCacheManager = deliveryApiOutputCacheManager;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task HandleAsync(PublicAccessCacheRefresherNotification notification, CancellationToken cancellationToken)
    {
        // Public Access notifications don't identify the affected content, so every content response is evicted.
        _logger.LogDebug("Public Access changed — evicting all Delivery API content output cache entries.");
        await _deliveryApiOutputCacheManager.EvictAllContentAsync(cancellationToken);
    }
}
