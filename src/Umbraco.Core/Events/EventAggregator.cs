// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Events;

/// <inheritdoc />
public partial class EventAggregator : IEventAggregator
{
    /// <inheritdoc />
    [Obsolete("Use PublishAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on PublishAsync. Scheduled for removal in Umbraco 21.")]
    public void Publish<TNotification>(TNotification notification)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(notification);

        Publish<TNotification, INotificationHandler>(notification.Yield());
    }

    /// <inheritdoc />
    [Obsolete("Use PublishAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on PublishAsync. Scheduled for removal in Umbraco 21.")]
    public void Publish<TNotification, TNotificationHandler>(IEnumerable<TNotification> notifications)
        where TNotification : INotification
        where TNotificationHandler : INotificationHandler
    {
        // Block per notification type instead of on PublishAsync, so synchronous handlers stay on the calling thread.
        foreach (IGrouping<Type, TNotification> notificationsByType in ChunkByType(notifications))
        {
            PublishToHandlers<TNotification, TNotificationHandler>(notificationsByType);

            Task.WaitAll(PublishToAsyncHandlersAsync<TNotification, TNotificationHandler>(notificationsByType));
        }
    }

    /// <inheritdoc />
    public async Task PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(notification);

        await PublishAsync<TNotification, INotificationHandler>(notification.Yield(), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task PublishAsync<TNotification, TNotificationHandler>(IEnumerable<TNotification> notifications, CancellationToken cancellationToken = default)
        where TNotification : INotification
        where TNotificationHandler : INotificationHandler
    {
        foreach (IGrouping<Type, TNotification> notificationsByType in ChunkByType(notifications))
        {
            PublishToHandlers<TNotification, TNotificationHandler>(notificationsByType);

            await PublishToAsyncHandlersAsync<TNotification, TNotificationHandler>(notificationsByType, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    [Obsolete("Use PublishCancelableAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on PublishCancelableAsync. Scheduled for removal in Umbraco 21.")]
    public bool PublishCancelable<TCancelableNotification>(TCancelableNotification notification)
        where TCancelableNotification : ICancelableNotification
    {
        ArgumentNullException.ThrowIfNull(notification);

        Publish(notification);

        return notification.Cancel;
    }

    /// <inheritdoc />
    public async Task<bool> PublishCancelableAsync<TCancelableNotification>(TCancelableNotification notification)
        where TCancelableNotification : ICancelableNotification
    {
        ArgumentNullException.ThrowIfNull(notification);

        Task? task = PublishAsync(notification);
        if (task is not null)
        {
            await task;
        }

        return notification.Cancel;
    }
}
