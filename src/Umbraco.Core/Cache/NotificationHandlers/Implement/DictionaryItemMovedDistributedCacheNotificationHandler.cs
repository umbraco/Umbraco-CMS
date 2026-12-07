using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Cache;

/// <inheritdoc />
public sealed class DictionaryItemMovedDistributedCacheNotificationHandler
    : MovedDistributedCacheNotificationHandlerBase<IDictionaryItem, DictionaryItemMovedNotification>
{
    private readonly DistributedCache _distributedCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="DictionaryItemMovedDistributedCacheNotificationHandler" /> class.
    /// </summary>
    /// <param name="distributedCache">The distributed cache.</param>
    public DictionaryItemMovedDistributedCacheNotificationHandler(DistributedCache distributedCache)
        => _distributedCache = distributedCache;

    /// <inheritdoc />
    protected override void Handle(IEnumerable<MoveEventInfo<IDictionaryItem>> entities, IDictionary<string, object?> state)
        => _distributedCache.RefreshDictionaryCache(entities.Select(x => x.Entity));
}
