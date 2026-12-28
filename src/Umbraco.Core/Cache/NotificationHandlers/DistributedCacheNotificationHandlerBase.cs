using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Core.Cache;

/// <inheritdoc cref="IDistributedCacheAsyncNotificationHandler{TNotification}" />
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TNotification">The type of the notification.</typeparam>
/// <remarks>
/// Register the handler as an asynchronous notification handler only. Registering it as a synchronous handler as well
/// refreshes the caches twice.
/// </remarks>
public abstract class DistributedCacheNotificationHandlerBase<TEntity, TNotification> : IDistributedCacheNotificationHandler<TNotification>, IDistributedCacheAsyncNotificationHandler<TNotification>
    where TNotification : INotification
{
    /// <inheritdoc />
    [Obsolete("Register the handler as an asynchronous notification handler and use HandleAsync instead. Scheduled for removal in Umbraco 21.")]
    public void Handle(TNotification notification)
        => Handle(GetEntities(notification), GetState(notification));

    /// <inheritdoc />
    [Obsolete("Register the handler as an asynchronous notification handler and use HandleAsync instead. Scheduled for removal in Umbraco 21.")]
    public void Handle(IEnumerable<TNotification> notifications)
    {
        foreach (TNotification notification in notifications)
        {
            Handle(notification);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// The cancellation token is ignored: the change has already been made, so stopping halfway would leave stale caches.
    /// </remarks>
    public Task HandleAsync(TNotification notification, CancellationToken cancellationToken)
        => HandleAsync(GetEntities(notification), GetState(notification));

    /// <summary>
    /// Gets the entities from the specified notification.
    /// </summary>
    /// <param name="notification">The notification.</param>
    /// <returns>
    /// The entities.
    /// </returns>
    protected abstract IEnumerable<TEntity> GetEntities(TNotification notification);

    /// <summary>
    /// Handles the specified entities.
    /// </summary>
    /// <param name="entities">The entities.</param>
    [Obsolete("Please use the overload taking all parameters. Scheduled for removal in Umbraco 18.")]
    protected abstract void Handle(IEnumerable<TEntity> entities);

    /// <summary>
    /// Handles the specified entities.
    /// </summary>
    /// <param name="entities">The entities.</param>
    /// <param name="state">The notification state.</param>
    [Obsolete("Override HandleAsync instead. Scheduled for removal in Umbraco 21.")]
    protected virtual void Handle(IEnumerable<TEntity> entities, IDictionary<string, object?> state)
        => Handle(entities);

    // TODO (V21): Make this method abstract when the obsolete Handle methods are removed.

    /// <summary>
    /// Handles the specified entities asynchronously.
    /// </summary>
    /// <param name="entities">The entities.</param>
    /// <param name="state">The notification state.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// The default implementation calls the synchronous method, so a handler that only overrides that one keeps working.
    /// </remarks>
    protected virtual Task HandleAsync(IEnumerable<TEntity> entities, IDictionary<string, object?> state)
    {
#pragma warning disable CS0618 // Type or member is obsolete
        Handle(entities, state);
#pragma warning restore CS0618 // Type or member is obsolete
        return Task.CompletedTask;
    }

    private static IDictionary<string, object?> GetState(TNotification notification)
        => notification is StatefulNotification statefulNotification
            ? statefulNotification.State
            : new Dictionary<string, object?>();
}
