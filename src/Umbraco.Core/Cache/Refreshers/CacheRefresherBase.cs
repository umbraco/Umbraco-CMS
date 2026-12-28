using System.Runtime.CompilerServices;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     A base class for cache refreshers that handles events.
/// </summary>
/// <remarks>The actual cache refresher type is used for strongly typed events.</remarks>
public abstract class CacheRefresherBase<TNotification> : ICacheRefresher
    where TNotification : CacheRefresherNotification
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="CacheRefresherBase{TInstanceType}" />.
    /// </summary>
    protected CacheRefresherBase(AppCaches appCaches, IEventAggregator eventAggregator, ICacheRefresherNotificationFactory factory)
    {
        AppCaches = appCaches;
        EventAggregator = eventAggregator;
        NotificationFactory = factory;
    }

    #region Define

    /// <summary>
    ///     Gets the unique identifier of the refresher.
    /// </summary>
    public abstract Guid RefresherUniqueId { get; }

    /// <summary>
    ///     Gets the name of the refresher.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    ///     Gets the <see cref="ICacheRefresherNotificationFactory" /> for <typeparamref name="TNotification"/>.
    /// </summary>
    protected ICacheRefresherNotificationFactory NotificationFactory { get; }

    #endregion

    #region Refresher

    /// <summary>
    ///     Refreshes all entities.
    /// </summary>
    public virtual void RefreshAll() =>

        // NOTE: We pass in string.Empty here because if we pass in NULL this causes problems with
        // the underlying ActivatorUtilities.CreateInstance which doesn't seem to support passing in
        // null to an 'object' parameter and we end up with "A suitable constructor for type 'ZYZ' could not be located."
        // In this case, all cache refreshers should be checking for the type first before checking for a msg value
        // so this shouldn't cause any issues.
        OnCacheUpdated(NotificationFactory.Create<TNotification>(string.Empty, MessageType.RefreshAll));

    /// <summary>
    ///     Refreshes an entity.
    /// </summary>
    /// <param name="id">The entity's identifier.</param>
    public virtual void Refresh(int id) =>
        OnCacheUpdated(NotificationFactory.Create<TNotification>(id, MessageType.RefreshById));

    /// <summary>
    ///     Refreshes an entity.
    /// </summary>
    /// <param name="id">The entity's identifier.</param>
    public virtual void Refresh(Guid id) =>
        OnCacheUpdated(NotificationFactory.Create<TNotification>(id, MessageType.RefreshById));

    /// <summary>
    ///     Removes an entity.
    /// </summary>
    /// <param name="id">The entity's identifier.</param>
    public virtual void Remove(int id) =>
        OnCacheUpdated(NotificationFactory.Create<TNotification>(id, MessageType.RemoveById));

    /// <summary>
    ///     Refreshes all entities asynchronously.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     When a subclass overrides the synchronous method but not this one, the default implementation calls that
    ///     override, so the customization is kept. Override both methods to customize the refresh and keep it asynchronous.
    /// </remarks>
    public virtual Task RefreshAllAsync()
    {
        if (OverridesOnlySynchronous(typeof(CacheRefresherBase<TNotification>), RefreshAll, RefreshAllAsync))
        {
            RefreshAll();
            return Task.CompletedTask;
        }

        return OnCacheUpdatedAsync(NotificationFactory.Create<TNotification>(string.Empty, MessageType.RefreshAll));
    }

    /// <summary>
    ///     Refreshes an entity asynchronously.
    /// </summary>
    /// <param name="id">The entity's identifier.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     When a subclass overrides the synchronous method but not this one, the default implementation calls that
    ///     override, so the customization is kept. Override both methods to customize the refresh and keep it asynchronous.
    /// </remarks>
    public virtual Task RefreshAsync(int id)
    {
        if (OverridesOnlySynchronous<int>(typeof(CacheRefresherBase<TNotification>), Refresh, RefreshAsync))
        {
            Refresh(id);
            return Task.CompletedTask;
        }

        return OnCacheUpdatedAsync(NotificationFactory.Create<TNotification>(id, MessageType.RefreshById));
    }

    /// <summary>
    ///     Refreshes an entity asynchronously.
    /// </summary>
    /// <param name="id">The entity's identifier.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     When a subclass overrides the synchronous method but not this one, the default implementation calls that
    ///     override, so the customization is kept. Override both methods to customize the refresh and keep it asynchronous.
    /// </remarks>
    public virtual Task RefreshAsync(Guid id)
    {
        if (OverridesOnlySynchronous<Guid>(typeof(CacheRefresherBase<TNotification>), Refresh, RefreshAsync))
        {
            Refresh(id);
            return Task.CompletedTask;
        }

        return OnCacheUpdatedAsync(NotificationFactory.Create<TNotification>(id, MessageType.RefreshById));
    }

    /// <summary>
    ///     Removes an entity asynchronously.
    /// </summary>
    /// <param name="id">The entity's identifier.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     When a subclass overrides the synchronous method but not this one, the default implementation calls that
    ///     override, so the customization is kept. Override both methods to customize the refresh and keep it asynchronous.
    /// </remarks>
    public virtual Task RemoveAsync(int id)
    {
        if (OverridesOnlySynchronous<int>(typeof(CacheRefresherBase<TNotification>), Remove, RemoveAsync))
        {
            Remove(id);
            return Task.CompletedTask;
        }

        return OnCacheUpdatedAsync(NotificationFactory.Create<TNotification>(id, MessageType.RemoveById));
    }

    #endregion

    #region Protected

    /// <summary>
    ///     Gets the cache helper.
    /// </summary>
    protected AppCaches AppCaches { get; }

    /// <summary>
    ///     Gets the event aggregator for publishing notifications.
    /// </summary>
    protected IEventAggregator EventAggregator { get; }

    /// <summary>
    ///     Clears the cache for all repository entities of a specified type.
    /// </summary>
    /// <typeparam name="TEntity">The type of the entities.</typeparam>
    protected void ClearAllIsolatedCacheByEntityType<TEntity>()
        where TEntity : class, IEntity =>
        AppCaches.IsolatedCaches.ClearCache<TEntity>();

    /// <summary>
    ///     Raises the CacheUpdated event.
    /// </summary>
#pragma warning disable CS0618 // Type or member is obsolete
    protected void OnCacheUpdated(CacheRefresherNotification notification) => EventAggregator.Publish(notification);
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    ///     Raises the CacheUpdated event asynchronously.
    /// </summary>
    /// <param name="notification">The notification to publish.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected Task OnCacheUpdatedAsync(CacheRefresherNotification notification) => EventAggregator.PublishAsync(notification);

    /// <summary>
    ///     Awaits a step of a refresh that shares one implementation between the synchronous and asynchronous methods, or
    ///     blocks until it has completed when the caller can't await it.
    /// </summary>
    /// <param name="step">The task of the step.</param>
    /// <param name="useAsync">Whether the caller can await the step.</param>
    /// <returns>An awaitable for the step, which has already completed when <paramref name="useAsync" /> is <c>false</c>.</returns>
    /// <remarks>
    ///     An implementation that applies this to everything it awaits has always completed when it returns to a
    ///     synchronous caller, so it needs no other thread to continue on.
    /// </remarks>
    private protected static ConfiguredTaskAwaitable AwaitOrBlock(Task step, bool useAsync)
    {
        if (useAsync)
        {
            return step.ConfigureAwait(false);
        }

        step.GetAwaiter().GetResult();
        return Task.CompletedTask.ConfigureAwait(false);
    }

    private protected static bool OverridesOnlySynchronous(Type baseType, Action synchronous, Func<Task> asynchronous)
        => OverridesOnlySynchronous(baseType, (Delegate)synchronous, asynchronous);

    private protected static bool OverridesOnlySynchronous<T>(Type baseType, Action<T> synchronous, Func<T, Task> asynchronous)
        => OverridesOnlySynchronous(baseType, (Delegate)synchronous, asynchronous);

    // The method of a delegate created from a virtual method is the most derived override. When the asynchronous method
    // is overridden too, that override is what called the base implementation, so calling the synchronous one would
    // refresh twice.
    private static bool OverridesOnlySynchronous(Type baseType, Delegate synchronous, Delegate asynchronous)
        => synchronous.Method.DeclaringType != baseType && asynchronous.Method.DeclaringType == baseType;

    #endregion
}
