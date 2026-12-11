// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Collections.Concurrent;
using System.Reflection;
using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Core.Events;

/// <summary>
///     Default implementation of <see cref="IScopedNotificationPublisher" /> that publishes notifications within a scope.
/// </summary>
public class ScopedNotificationPublisher : ScopedNotificationPublisher<INotificationHandler>
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ScopedNotificationPublisher" /> class.
    /// </summary>
    /// <param name="eventAggregator">The event aggregator.</param>
    public ScopedNotificationPublisher(IEventAggregator eventAggregator)
        : base(eventAggregator)
    { }
}

/// <summary>
///     Implementation of <see cref="IScopedNotificationPublisher" /> that publishes notifications within a scope for a specific handler type.
/// </summary>
/// <typeparam name="TNotificationHandler">The type of notification handler.</typeparam>
public class ScopedNotificationPublisher<TNotificationHandler> : IScopedNotificationPublisher
    where TNotificationHandler : INotificationHandler
{
    private static readonly ConcurrentDictionary<Type, bool> _publishScopedNotificationsIsOverriddenByType = new();
    private static readonly ConcurrentDictionary<Type, bool> _publishCancelableNotificationIsOverriddenByType = new();

    private readonly IEventAggregator _eventAggregator;
    private readonly List<INotification> _notificationOnScopeCompleted = new List<INotification>();
    private readonly bool _publishCancelableNotificationOnScopeExit;
    private readonly Lock _locker = new();
    private readonly bool _publishScopedNotificationsIsOverridden;
    private readonly bool _publishCancelableNotificationIsOverridden;
    private bool _isSuppressed;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScopedNotificationPublisher{TNotificationHandler}" /> class.
    /// </summary>
    /// <param name="eventAggregator">The event aggregator.</param>
    public ScopedNotificationPublisher(IEventAggregator eventAggregator)
    {
        _eventAggregator = eventAggregator;

        // A subclass that customizes the synchronous publishing keeps getting called when the scope exits asynchronously.
        _publishScopedNotificationsIsOverridden = _publishScopedNotificationsIsOverriddenByType.GetOrAdd(GetType(), static type => type
            .GetMethod(nameof(PublishScopedNotifications), BindingFlags.Instance | BindingFlags.NonPublic, [typeof(IList<INotification>)])?
            .DeclaringType != typeof(ScopedNotificationPublisher<TNotificationHandler>));
        _publishCancelableNotificationIsOverridden = _publishCancelableNotificationIsOverriddenByType.GetOrAdd(GetType(), static type => type
            .GetMethod(nameof(PublishCancelableNotification), BindingFlags.Instance | BindingFlags.NonPublic, [typeof(ICancelableNotification)])?
            .DeclaringType != typeof(ScopedNotificationPublisher<TNotificationHandler>));
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScopedNotificationPublisher{TNotificationHandler}" /> class.
    /// </summary>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="publishCancelableNotificationOnScopeExit">A value indicating whether cancelable notifications should be published on scope exit.</param>
    /// <remarks>
    ///     Cancelable notifications published on scope exit can't cancel the operation, and their handlers run after the change.
    /// </remarks>
    [Obsolete("Cancelable notifications are published to the publisher's handler type only, so they no longer need to be deferred to scope exit. Use the constructor without publishCancelableNotificationOnScopeExit. Scheduled for removal in Umbraco 21.")]
    public ScopedNotificationPublisher(IEventAggregator eventAggregator, bool publishCancelableNotificationOnScopeExit)
        : this(eventAggregator)
        => _publishCancelableNotificationOnScopeExit = publishCancelableNotificationOnScopeExit;

    /// <inheritdoc />
    [Obsolete("Use PublishCancelableAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on PublishCancelableAsync. Scheduled for removal in Umbraco 21.")]
    public bool PublishCancelable(ICancelableNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        if (_isSuppressed)
        {
            return false;
        }

        if (_publishCancelableNotificationOnScopeExit)
        {
            _notificationOnScopeCompleted.Add(notification);
        }
        else
        {
            PublishCancelableNotification(notification);
        }

        return notification.Cancel;
    }

    /// <inheritdoc />
    public async Task<bool> PublishCancelableAsync(ICancelableNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        if (_isSuppressed)
        {
            return false;
        }

        if (_publishCancelableNotificationOnScopeExit)
        {
            _notificationOnScopeCompleted.Add(notification);
        }
        else
        {
            await PublishCancelableNotificationAsync(notification);
        }

        return notification.Cancel;
    }

    /// <inheritdoc />
    public void Publish(INotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        if (_isSuppressed)
        {
            return;
        }

        _notificationOnScopeCompleted.Add(notification);
    }

    /// <inheritdoc />
    [Obsolete("Use ScopeExitAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on ScopeExitAsync. Scheduled for removal in Umbraco 21.")]
    public void ScopeExit(bool completed)
    {
        try
        {
            if (completed)
            {
                PublishScopedNotifications(_notificationOnScopeCompleted);
            }
        }
        finally
        {
            _notificationOnScopeCompleted.Clear();
        }
    }

    /// <inheritdoc />
    public async Task ScopeExitAsync(bool completed, CancellationToken cancellationToken = default)
    {
        try
        {
            if (completed)
            {
                await PublishScopedNotificationsAsync(_notificationOnScopeCompleted, cancellationToken);
            }
        }
        finally
        {
            _notificationOnScopeCompleted.Clear();
        }
    }

    /// <inheritdoc />
    public IDisposable Suppress()
    {
        lock (_locker)
        {
            if (_isSuppressed)
            {
                throw new InvalidOperationException("Notifications are already suppressed.");
            }

            return new Suppressor(this);
        }
    }

    /// <summary>
    ///     Publishes all pending scoped notifications.
    /// </summary>
    /// <param name="notifications">The notifications to publish.</param>
    /// <remarks>
    ///     Called when the scope exits synchronously. A subclass that customizes publishing should also override
    ///     <see cref="PublishScopedNotificationsAsync" />; while only this method is overridden, it is also used when the
    ///     scope exits asynchronously, so the notifications are published synchronously.
    /// </remarks>
    [Obsolete("Override PublishScopedNotificationsAsync as well, and keep this override for scopes that are still disposed synchronously. Scheduled for removal in Umbraco 21.")]
    protected virtual void PublishScopedNotifications(IList<INotification> notifications)
        => _eventAggregator.Publish<INotification, TNotificationHandler>(notifications);

    /// <summary>
    ///     Publishes all pending scoped notifications asynchronously.
    /// </summary>
    /// <param name="notifications">The notifications to publish.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     Called when the scope exits asynchronously. When a subclass overrides <see cref="PublishScopedNotifications" />
    ///     but not this method, the default implementation calls that override instead of publishing asynchronously, so
    ///     the customization is kept. Override both methods to customize publishing and keep it asynchronous.
    /// </remarks>
    protected virtual Task PublishScopedNotificationsAsync(IList<INotification> notifications, CancellationToken cancellationToken)
#pragma warning disable CS0618 // Type or member is obsolete
        => _publishScopedNotificationsIsOverridden
            ? PublishSynchronously(() => PublishScopedNotifications(notifications))
            : _eventAggregator.PublishAsync<INotification, TNotificationHandler>(notifications, cancellationToken);
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    ///     Publishes a cancelable notification immediately.
    /// </summary>
    /// <param name="notification">The cancelable notification to publish.</param>
    /// <remarks>
    ///     Called when a cancelable notification is published synchronously and cancelable notifications aren't published
    ///     on scope exit. A subclass that customizes publishing should also override <see cref="PublishCancelableNotificationAsync" />;
    ///     while only this method is overridden, it is also used when the notification is published asynchronously.
    /// </remarks>
    [Obsolete("Override PublishCancelableNotificationAsync as well, and keep this override for cancelable notifications that are still published synchronously. Scheduled for removal in Umbraco 21.")]
    protected virtual void PublishCancelableNotification(ICancelableNotification notification)
        => _eventAggregator.Publish<INotification, TNotificationHandler>(notification);

    /// <summary>
    ///     Publishes a cancelable notification immediately and asynchronously.
    /// </summary>
    /// <param name="notification">The cancelable notification to publish.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     Called when a cancelable notification is published asynchronously and cancelable notifications aren't published
    ///     on scope exit. When a subclass overrides <see cref="PublishCancelableNotification" /> but not this method, the
    ///     default implementation calls that override instead of publishing asynchronously, so the customization is kept.
    ///     Override both methods to customize publishing and keep it asynchronous.
    /// </remarks>
    protected virtual Task PublishCancelableNotificationAsync(ICancelableNotification notification)
#pragma warning disable CS0618 // Type or member is obsolete
        => _publishCancelableNotificationIsOverridden
            ? PublishSynchronously(() => PublishCancelableNotification(notification))
            : _eventAggregator.PublishAsync<INotification, TNotificationHandler>(notification);
#pragma warning restore CS0618 // Type or member is obsolete

    private static Task PublishSynchronously(Action publish)
    {
        publish();
        return Task.CompletedTask;
    }

    /// <summary>
    ///     A disposable class that suppresses notifications until disposed.
    /// </summary>
    private sealed class Suppressor : IDisposable
    {
        private readonly ScopedNotificationPublisher<TNotificationHandler> _scopedNotificationPublisher;
        private bool _disposedValue;

        /// <summary>
        ///     Initializes a new instance of the <see cref="Suppressor" /> class.
        /// </summary>
        /// <param name="scopedNotificationPublisher">The scoped notification publisher to suppress.</param>
        public Suppressor(ScopedNotificationPublisher<TNotificationHandler> scopedNotificationPublisher)
        {
            _scopedNotificationPublisher = scopedNotificationPublisher;
            _scopedNotificationPublisher._isSuppressed = true;
        }

        /// <inheritdoc />
        public void Dispose() => Dispose(true);

        /// <summary>
        ///     Releases unmanaged and optionally managed resources.
        /// </summary>
        /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
        private void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    lock (_scopedNotificationPublisher._locker)
                    {
                        _scopedNotificationPublisher._isSuppressed = false;
                    }
                }

                _disposedValue = true;
            }
        }
    }
}
