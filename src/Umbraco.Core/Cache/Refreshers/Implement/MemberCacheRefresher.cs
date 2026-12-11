using Umbraco.Cms.Core.Cache.PartialViewCacheInvalidators;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     Cache refresher for member caches.
/// </summary>
public sealed class MemberCacheRefresher : PayloadCacheRefresherBase<MemberCacheRefresherNotification, MemberCacheRefresher.JsonPayload>
{
    /// <summary>
    ///     The unique identifier for this cache refresher.
    /// </summary>
    public static readonly Guid UniqueId = Guid.Parse("E285DF34-ACDC-4226-AE32-C0CB5CF388DA");

    private readonly IIdKeyMap _idKeyMap;
    private readonly IMemberPartialViewCacheInvalidator _memberPartialViewCacheInvalidator;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberCacheRefresher" /> class.
    /// </summary>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="serializer">The JSON serializer.</param>
    /// <param name="idKeyMap">The ID-key mapping service.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="factory">The cache refresher notification factory.</param>
    /// <param name="memberPartialViewCacheInvalidator">The member partial view cache invalidator.</param>
    public MemberCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IMemberPartialViewCacheInvalidator memberPartialViewCacheInvalidator)
        : base(appCaches, serializer, eventAggregator, factory)
    {
        _idKeyMap = idKeyMap;
        _memberPartialViewCacheInvalidator = memberPartialViewCacheInvalidator;
    }

    #region Indirect

    /// <summary>
    ///     Refreshes member type caches by clearing all cached members.
    /// </summary>
    /// <param name="appCaches">The application caches.</param>
    public static void RefreshMemberTypes(AppCaches appCaches) => appCaches.IsolatedCaches.ClearCache<IMember>();

    #endregion

    /// <summary>
    ///     Represents the JSON payload for member cache refresh operations.
    /// </summary>
    public class JsonPayload
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="JsonPayload" /> class.
        /// </summary>
        /// <param name="id">The identifier of the member.</param>
        /// <param name="username">The username of the member.</param>
        /// <param name="removed">Whether the member was removed.</param>
        public JsonPayload(int id, string? username, bool removed)
            : this(id, username, removed, indexableFieldsChanged: true)
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="JsonPayload" /> class.
        /// </summary>
        /// <param name="id">The identifier of the member.</param>
        /// <param name="username">The username of the member.</param>
        /// <param name="removed">Whether the member was removed.</param>
        /// <param name="indexableFieldsChanged">
        ///     Whether any field that is part of the search index value set has changed as part of this
        ///     operation. Mirrors <see cref="Constants.Conventions.Member.IndexableFieldsChangedStateKey"/>
        ///     from the originating save.
        /// </param>
        [System.Text.Json.Serialization.JsonConstructor]
        public JsonPayload(int id, string? username, bool removed, bool indexableFieldsChanged)
        {
            Id = id;
            Username = username;
            Removed = removed;
            IndexableFieldsChanged = indexableFieldsChanged;
        }

        /// <summary>
        ///     Gets the identifier of the member.
        /// </summary>
        public int Id { get; }

        /// <summary>
        ///     Gets the username of the member.
        /// </summary>
        public string? Username { get; }

        /// <summary>
        ///     Gets or sets the previous username of the member, if changed.
        /// </summary>
        public string? PreviousUsername { get; set; }

        /// <summary>
        ///     Gets or sets the unique key of the member, if known.
        /// </summary>
        /// <remarks>
        ///     A payload whose key could not be resolved from the integer identifier, or one received from a server
        ///     that does not send the key, carries none. A payload without the key or the username clears every
        ///     cached member, since the member's own entries cannot be found.
        /// </remarks>
        public Guid? Key { get; set; }

        /// <summary>
        ///     Gets a value indicating whether the member was removed.
        /// </summary>
        public bool Removed { get; }

        /// <summary>
        ///     Gets a value indicating whether any indexable field changed as part of the originating save.
        /// </summary>
        /// <remarks>
        ///     Defaults to <c>true</c> for backward compatibility. Explicitly set to <c>false</c>
        ///     on login-only updates (which do not bump <c>UpdateDate</c>), mirroring
        ///     <see cref="Constants.Conventions.Member.IndexableFieldsChangedStateKey"/> from the
        ///     originating save.
        /// </remarks>
        public bool IndexableFieldsChanged { get; } = true;
    }

    /// <inheritdoc />
    public override Guid RefresherUniqueId => UniqueId;

    /// <inheritdoc />
    public override string Name => "Member Cache Refresher";

    /// <inheritdoc />
    public override void RefreshInternal(JsonPayload[] payloads)
    {
        ClearCache(payloads);
        base.RefreshInternal(payloads);
    }

    /// <inheritdoc />
    public override void Refresh(int id)
    {
        ClearCache(CreatePayload(id));
        base.Refresh(id);
    }

    /// <inheritdoc />
    public override void Remove(int id)
    {
        ClearCache(CreatePayload(id));
        base.Remove(id);
    }

    // Members are cached under their key, which an integer identifier has to be resolved to before the
    // identifier's entry in the map is cleared.
    private JsonPayload CreatePayload(int id)
    {
        Attempt<Guid> keyAttempt = _idKeyMap.GetKeyForIdAsync(id, UmbracoObjectTypes.Member).GetAwaiter().GetResult();
        return new JsonPayload(id, null, false) { Key = keyAttempt.Success ? keyAttempt.Result : null };
    }

    private void ClearCache(params JsonPayload[] payloads)
    {
        _memberPartialViewCacheInvalidator.ClearPartialViewCacheItems(payloads.Select(p => p.Id));

        Attempt<IAppPolicyCache?> memberCache = AppCaches.IsolatedCaches.Get<IMember>();

        foreach (JsonPayload p in payloads)
        {
            _idKeyMap.ClearCache(p.Id);
            if (memberCache.Success is false)
            {
                continue;
            }

            if (p.Key is not Guid key || p.Username is null)
            {
                // Without the key and the username the member's entries cannot be found, so every member is
                // cleared instead.
                memberCache.Result?.Clear();
                continue;
            }

            memberCache.Result?.Clear(RepositoryCacheKeys.GetGuidKey<IMember>(key));

            // The repository files a member by username under this prefix, so a username can never collide with
            // another cache key of the same entity type.
            memberCache.Result?.Clear(RepositoryCacheKeys.GetKey<IMember, string>(CacheKeys.MemberUserNameCachePrefix + p.Username));

            if (string.IsNullOrEmpty(p.PreviousUsername) is false)
            {
                memberCache.Result?.Clear(RepositoryCacheKeys.GetKey<IMember, string>(CacheKeys.MemberUserNameCachePrefix + p.PreviousUsername));
            }
        }
    }
}
