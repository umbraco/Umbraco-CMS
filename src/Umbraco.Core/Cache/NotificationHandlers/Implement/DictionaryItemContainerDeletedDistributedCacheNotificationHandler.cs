using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
/// Evicts the id/key mapping of deleted dictionary folders on every server.
/// </summary>
public sealed class DictionaryItemContainerDeletedDistributedCacheNotificationHandler
    : DeletedDistributedCacheNotificationHandlerBase<EntityContainer, EntityContainerDeletedNotification>
{
    private readonly DistributedCache _distributedCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="DictionaryItemContainerDeletedDistributedCacheNotificationHandler"/> class.
    /// </summary>
    /// <param name="distributedCache">The distributed cache.</param>
    public DictionaryItemContainerDeletedDistributedCacheNotificationHandler(DistributedCache distributedCache)
        => _distributedCache = distributedCache;

    /// <inheritdoc />
    protected override void Handle(IEnumerable<EntityContainer> entities, IDictionary<string, object?> state)
    {
        Guid[] folderKeys = entities
            .Where(container => container.ContainerObjectType == Constants.ObjectTypes.DictionaryItemContainer)
            .Select(container => container.Key)
            .ToArray();

        if (folderKeys.Length == 0)
        {
            return;
        }

        _distributedCache.RemoveDictionaryTreeCache(folderKeys);
    }
}
