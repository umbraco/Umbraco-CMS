// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Cache;

/// <inheritdoc />
public sealed class ExternalMemberSavedDistributedCacheNotificationHandler : SavedDistributedCacheNotificationHandlerBase<ExternalMemberIdentity, ExternalMemberSavedNotification>
{
    private readonly DistributedCache _distributedCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExternalMemberSavedDistributedCacheNotificationHandler" /> class.
    /// </summary>
    /// <param name="distributedCache">The distributed cache.</param>
    public ExternalMemberSavedDistributedCacheNotificationHandler(DistributedCache distributedCache)
        => _distributedCache = distributedCache;

    /// <inheritdoc />
    [Obsolete("Scheduled for removal in Umbraco 19.")]
    protected override void Handle(IEnumerable<ExternalMemberIdentity> entities)
        => Handle(entities, new Dictionary<string, object?>());

    /// <inheritdoc />
    [Obsolete("Scheduled for removal in Umbraco 21.")]
    protected override void Handle(IEnumerable<ExternalMemberIdentity> entities, IDictionary<string, object?> state)
        => _distributedCache.RefreshExternalMemberCache(entities, state);

    /// <inheritdoc />
    protected override Task HandleAsync(IEnumerable<ExternalMemberIdentity> entities, IDictionary<string, object?> state)
        => _distributedCache.RefreshExternalMemberCacheAsync(entities, state);
}
