using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Cache;

/// <inheritdoc />
public sealed class MemberDeletedDistributedCacheNotificationHandler : DeletedDistributedCacheNotificationHandlerBase<IMember, MemberDeletedNotification>
{
    private readonly DistributedCache _distributedCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemberDeletedDistributedCacheNotificationHandler" /> class.
    /// </summary>
    /// <param name="distributedCache">The distributed cache.</param>
    public MemberDeletedDistributedCacheNotificationHandler(DistributedCache distributedCache)
        => _distributedCache = distributedCache;

    /// <inheritdoc />
    [Obsolete("Scheduled for removal in Umbraco 18.")]
    protected override void Handle(IEnumerable<IMember> entities)
        => Handle(entities, new Dictionary<string, object?>());

    /// <inheritdoc />
    [Obsolete("Scheduled for removal in Umbraco 21.")]
    protected override void Handle(IEnumerable<IMember> entities, IDictionary<string, object?> state)
        => _distributedCache.RemoveMemberCache(entities, state);

    /// <inheritdoc />
    protected override Task HandleAsync(IEnumerable<IMember> entities, IDictionary<string, object?> state)
        => _distributedCache.RemoveMemberCacheAsync(entities, state);
}
