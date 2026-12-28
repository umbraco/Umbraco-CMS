// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Core.Events;

/// <summary>
/// Implemented by an <see cref="INotificationHandler{TNotification}" /> that can be awaited when the notification is
/// published asynchronously.
/// </summary>
/// <typeparam name="TNotification">The type of the notification.</typeparam>
/// <remarks>
/// The handler is still registered as a synchronous handler and keeps its place among them. Only one of the two methods is
/// called for each published notification. This differs from <see cref="INotificationAsyncHandler{TNotification}" />, whose
/// handlers are registered separately and run after all synchronous handlers.
/// </remarks>
internal interface IAwaitableNotificationHandler<in TNotification>
    where TNotification : INotification
{
    /// <summary>
    /// Handles the notifications asynchronously, instead of <see cref="INotificationHandler{TNotification}.Handle(IEnumerable{TNotification})" />.
    /// </summary>
    /// <param name="notifications">The notifications.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task HandleAsync(IEnumerable<TNotification> notifications);
}
