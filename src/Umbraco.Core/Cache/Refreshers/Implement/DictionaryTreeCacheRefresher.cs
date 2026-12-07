using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
/// Provides cache refresh functionality for the nodes of the dictionary tree: dictionary items and dictionary folders.
/// </summary>
/// <remarks>
/// A deleted node's id is never reused, so its key→id mapping in <see cref="IIdKeyMap"/> must be evicted on every
/// server. Otherwise an item or folder recreated under the same key, for example by an import, resolves to the stale
/// id and the dictionary tree's children query returns nothing until the next app restart. This refresher only evicts
/// the id/key map - the dictionary item caches are cleared by <see cref="DictionaryCacheRefresher"/>.
/// </remarks>
public sealed class DictionaryTreeCacheRefresher : PayloadCacheRefresherBase<DictionaryTreeCacheRefresherNotification, DictionaryTreeCacheRefresher.JsonPayload>
{
    private readonly IIdKeyMap _idKeyMap;

    /// <summary>
    /// Initializes a new instance of the <see cref="DictionaryTreeCacheRefresher"/> class.
    /// </summary>
    public DictionaryTreeCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory)
        : base(appCaches, serializer, eventAggregator, factory)
        => _idKeyMap = idKeyMap;

    #region Json

    /// <summary>
    /// Represents a JSON-serializable payload identifying a dictionary tree node that was removed.
    /// </summary>
    public class JsonPayload
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="JsonPayload"/> class.
        /// </summary>
        /// <param name="key">The unique key of the dictionary item or dictionary folder.</param>
        public JsonPayload(Guid key) => Key = key;

        /// <summary>
        /// Gets the unique key of the dictionary item or dictionary folder.
        /// </summary>
        public Guid Key { get; }
    }

    #endregion

    #region Define

    /// <summary>
    /// Represents a unique identifier for the cache refresher.
    /// </summary>
    public static readonly Guid UniqueId = Guid.Parse("6E0B5F3A-8C47-4D2B-9A1E-3F7C2D8B4E91");

    /// <inheritdoc/>
    public override Guid RefresherUniqueId => UniqueId;

    /// <inheritdoc/>
    public override string Name => "Dictionary Tree Cache Refresher";

    #endregion

    #region Refresher

    /// <inheritdoc/>
    public override void Refresh(JsonPayload[] payloads)
    {
        foreach (JsonPayload payload in payloads)
        {
            // Clearing by key also evicts the id→key direction, as the id/key map keeps both in sync.
            _idKeyMap.ClearCache(payload.Key);
        }

        base.Refresh(payloads);
    }

    // These events should never trigger. Everything should be PAYLOAD/JSON.

    /// <inheritdoc/>
    public override void RefreshAll() => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Refresh(int id) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Refresh(Guid id) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Remove(int id) => throw new NotSupportedException();

    #endregion
}
