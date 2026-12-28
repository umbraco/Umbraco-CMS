using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     A base class for "payload" class refreshers.
/// </summary>
/// <typeparam name="TPayload">The payload type.</typeparam>
/// <typeparam name="TNotification">The notification type</typeparam>
/// <remarks>The actual cache refresher type is used for strongly typed events.</remarks>
public abstract class
    PayloadCacheRefresherBase<TNotification, TPayload> : JsonCacheRefresherBase<TNotification, TPayload>,
        IPayloadCacheRefresher<TPayload>
    where TNotification : CacheRefresherNotification
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="PayloadCacheRefresherBase{TInstanceType, TPayload}" />.
    /// </summary>
    /// <param name="appCaches">A cache helper.</param>
    /// <param name="serializer"></param>
    /// <param name="eventAggregator"></param>
    /// <param name="factory"></param>
    protected PayloadCacheRefresherBase(AppCaches appCaches, IJsonSerializer serializer, IEventAggregator eventAggregator, ICacheRefresherNotificationFactory factory)
        : base(appCaches, serializer, eventAggregator, factory)
    {
    }

    #region Refresher

    /// <inheritdoc />
    public override void Refresh(string json)
    {
        TPayload[]? payload = Deserialize(json);
        if (payload is not null)
        {
            Refresh(payload);
        }
    }

    /// <inheritdoc />
    public override Task RefreshAsync(string json)
    {
        if (OverridesOnlySynchronous<string>(typeof(PayloadCacheRefresherBase<TNotification, TPayload>), Refresh, RefreshAsync))
        {
            Refresh(json);
            return Task.CompletedTask;
        }

        TPayload[]? payload = Deserialize(json);
        return payload is null ? Task.CompletedTask : RefreshAsync(payload);
    }

    /// <inheritdoc />
    public override void RefreshInternal(string json)
    {
        TPayload[]? payload = Deserialize(json);
        if (payload is not null)
        {
            RefreshInternal(payload);
        }
    }

    /// <summary>
    ///     Refreshes as specified by a payload.
    /// </summary>
    /// <param name="payloads">The payload.</param>
    public virtual void Refresh(TPayload[] payloads) =>
        OnCacheUpdated(NotificationFactory.Create<TNotification>(payloads, MessageType.RefreshByPayload));

    /// <summary>
    ///     Refreshes asynchronously as specified by a payload.
    /// </summary>
    /// <param name="payloads">The payload.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     When a subclass overrides the synchronous method but not this one, the default implementation calls that
    ///     override, so the customization is kept. Override both methods to customize the refresh and keep it asynchronous.
    /// </remarks>
    public virtual Task RefreshAsync(TPayload[] payloads)
    {
        if (OverridesOnlySynchronous<TPayload[]>(typeof(PayloadCacheRefresherBase<TNotification, TPayload>), Refresh, RefreshAsync))
        {
            Refresh(payloads);
            return Task.CompletedTask;
        }

        return OnCacheUpdatedAsync(NotificationFactory.Create<TNotification>(payloads, MessageType.RefreshByPayload));
    }

    /// <summary>
    ///     Performs internal cache refresh operations for the specified payloads.
    /// </summary>
    /// <param name="payloads">The payloads to process.</param>
    public virtual void RefreshInternal(TPayload[] payloads)
    {
    }

    #endregion
}
