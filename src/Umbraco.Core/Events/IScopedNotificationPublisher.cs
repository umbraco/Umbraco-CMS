// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Core.Events;

/// <summary>
///     Provides scoped notification publishing functionality within a transaction scope.
/// </summary>
public interface IScopedNotificationPublisher
{
    /// <summary>
    ///     Suppresses all notifications from being added/created until the result object is disposed.
    /// </summary>
    /// <returns></returns>
    IDisposable Suppress();

    /// <summary>
    ///     Publishes a cancelable notification to the notification subscribers
    /// </summary>
    /// <param name="notification"></param>
    /// <returns>True if the notification was cancelled by a subscriber, false otherwise</returns>
    [Obsolete("Use PublishCancelableAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on PublishCancelableAsync. Scheduled for removal in Umbraco 21.")]
    bool PublishCancelable(ICancelableNotification notification);

    /// <summary>
    ///     Publishes a cancelable notification to the notification subscribers
    /// </summary>
    /// <param name="notification"></param>
    /// <returns>True if the notification was cancelled by a subscriber, false otherwise</returns>
    Task<bool> PublishCancelableAsync(ICancelableNotification notification);

    /// <summary>
    ///     Publishes a notification to the notification subscribers
    /// </summary>
    /// <param name="notification"></param>
    /// <remarks>
    ///     The notification is published upon successful completion of the current scope, i.e. when things have been
    ///     saved/published/deleted etc.
    /// </remarks>
    void Publish(INotification notification);

    /// <summary>
    ///     Invokes publishing of all pending notifications within the current scope
    /// </summary>
    /// <param name="completed"></param>
    [Obsolete("Use ScopeExitAsync instead. Synchronous code that can't await it can keep calling this method instead of blocking on ScopeExitAsync. Scheduled for removal in Umbraco 21.")]
    void ScopeExit(bool completed);

    /// <summary>
    ///     Invokes publishing of all pending notifications within the current scope asynchronously.
    /// </summary>
    /// <param name="completed">Whether the scope completed; pending notifications are only published when it did.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    // TODO (V20): Remove the default implementation.
    Task ScopeExitAsync(bool completed, CancellationToken cancellationToken = default)
    {
#pragma warning disable CS0618 // Type or member is obsolete
        ScopeExit(completed);
#pragma warning restore CS0618 // Type or member is obsolete
        return Task.CompletedTask;
    }
}
