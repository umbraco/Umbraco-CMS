using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     A base class for "json" cache refreshers.
/// </summary>
/// <remarks>The actual cache refresher type is used for strongly typed events.</remarks>
public abstract class JsonCacheRefresherBase<TNotification, TJsonPayload> : CacheRefresherBase<TNotification>,
    IJsonCacheRefresher
    where TNotification : CacheRefresherNotification
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JsonCacheRefresherBase{TNotification, TJsonPayload}"/> class.
    /// </summary>
    protected JsonCacheRefresherBase(
        AppCaches appCaches,
        IJsonSerializer jsonSerializer,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory)
        : base(appCaches, eventAggregator, factory) =>
        JsonSerializer = jsonSerializer;

    /// <summary>
    ///     Gets the JSON serializer.
    /// </summary>
    protected IJsonSerializer JsonSerializer { get; }

    /// <summary>
    ///     Refreshes as specified by a json payload.
    /// </summary>
    /// <param name="json">The json payload.</param>
    public virtual void Refresh(string json) =>
        OnCacheUpdated(NotificationFactory.Create<TNotification>(json, MessageType.RefreshByJson));

    /// <summary>
    ///     Refreshes asynchronously as specified by a json payload.
    /// </summary>
    /// <param name="json">The json payload.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     When a subclass overrides the synchronous method but not this one, the default implementation calls that
    ///     override, so the customization is kept. Override both methods to customize the refresh and keep it asynchronous.
    /// </remarks>
    public virtual Task RefreshAsync(string json)
    {
        if (OverridesOnlySynchronous<string>(typeof(JsonCacheRefresherBase<TNotification, TJsonPayload>), Refresh, RefreshAsync))
        {
            Refresh(json);
            return Task.CompletedTask;
        }

        return OnCacheUpdatedAsync(NotificationFactory.Create<TNotification>(json, MessageType.RefreshByJson));
    }

    /// <inheritdoc />
    public virtual void RefreshInternal(string json)
    {
    }

    #region Json

    /// <summary>
    ///     Deserializes a json payload into an object payload.
    /// </summary>
    /// <param name="json">The json payload.</param>
    /// <returns>The deserialized object payload.</returns>
    public TJsonPayload[]? Deserialize(string json) => JsonSerializer.Deserialize<TJsonPayload[]>(json);

    /// <summary>
    ///     Serializes the specified payloads to a JSON string.
    /// </summary>
    /// <param name="jsonPayloads">The payloads to serialize.</param>
    /// <returns>The JSON string representation of the payloads.</returns>
    public string Serialize(params TJsonPayload[] jsonPayloads) => JsonSerializer.Serialize(jsonPayloads);

    #endregion
}
