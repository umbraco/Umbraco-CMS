using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
/// Provides cache refresh functionality for content items, ensuring that content-related caches are updated or
/// invalidated in response to content changes.
/// </summary>
/// <remarks>
/// The ContentCacheRefresher coordinates cache invalidation for content, including memory caches, URL
/// caches, navigation structures, and domain assignments. It responds to content change notifications and ensures that
/// all relevant caches reflect the current state of published and unpublished content. This refresher is used
/// internally to maintain cache consistency after content operations such as publish, unpublish, move,
/// or delete.
/// </remarks>
public sealed class ContentCacheRefresher : PayloadCacheRefresherBase<ContentCacheRefresherNotification,
    ContentCacheRefresher.JsonPayload>
{
    private readonly IDomainService _domainService;
    private readonly IDomainCacheService _domainCacheService;
    private readonly IDocumentUrlService _documentUrlService;
    private readonly IDocumentUrlAliasService _documentUrlAliasService;
    private readonly IDocumentNavigationQueryService _documentNavigationQueryService;
    private readonly IDocumentNavigationManagementService _documentNavigationManagementService;
    private readonly IContentService _contentService;
    private readonly IDocumentCacheService _documentCacheService;
    private readonly ICacheManager _cacheManager;
    private readonly IDocumentPublishStatusManagementService _publishStatusManagementService;
    private readonly IIdKeyMap _idKeyMap;
    private readonly IPublishedContentTypeCache _publishedContentTypeCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IDocumentPublishStatusManagementService publishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager,
        IPublishedContentTypeCache publishedContentTypeCache)
        : base(appCaches, serializer, eventAggregator, factory)
    {
        _idKeyMap = idKeyMap;
        _domainService = domainService;
        _domainCacheService = domainCacheService;
        _documentUrlService = documentUrlService;
        _documentUrlAliasService = documentUrlAliasService;
        _documentNavigationQueryService = documentNavigationQueryService;
        _documentNavigationManagementService = documentNavigationManagementService;
        _contentService = contentService;
        _documentCacheService = documentCacheService;
        _publishStatusManagementService = publishStatusManagementService;
        _publishedContentTypeCache = publishedContentTypeCache;

        // TODO: Ideally we should inject IElementsCache
        // this interface is in infrastructure, and changing this is very breaking
        // so as long as we have the cache manager, which casts the IElementsCache to a simple AppCache we might as well use that.
        // see also ElementCacheRefresher.
        _cacheManager = cacheManager;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    [Obsolete("Please use the non-obsolete constructor. Scheduled for removal in Umbraco 19.")]
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IDocumentPublishStatusManagementService publishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager)
        : this(
            appCaches,
            serializer,
            idKeyMap,
            domainService,
            eventAggregator,
            factory,
            documentUrlService,
            documentUrlAliasService,
            domainCacheService,
            documentNavigationQueryService,
            documentNavigationManagementService,
            contentService,
            publishStatusManagementService,
            documentCacheService,
            cacheManager,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedContentTypeCache>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    [Obsolete("Please use the non-obsolete constructor. Scheduled for removal in Umbraco 19.")]
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IPublishStatusManagementService publishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager)
        : this(
            appCaches,
            serializer,
            idKeyMap,
            domainService,
            eventAggregator,
            factory,
            documentUrlService,
            StaticServiceProvider.Instance.GetRequiredService<IDocumentUrlAliasService>(),
            domainCacheService,
            documentNavigationQueryService,
            documentNavigationManagementService,
            contentService,
            StaticServiceProvider.Instance.GetRequiredService<IDocumentPublishStatusManagementService>(),
            documentCacheService,
            cacheManager,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedContentTypeCache>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    [Obsolete("Please use the non-obsolete constructor. Scheduled for removal in Umbraco 19.")]
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IPublishStatusManagementService publishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager)
        : this(
            appCaches,
            serializer,
            idKeyMap,
            domainService,
            eventAggregator,
            factory,
            documentUrlService,
            documentUrlAliasService,
            domainCacheService,
            documentNavigationQueryService,
            documentNavigationManagementService,
            contentService,
            StaticServiceProvider.Instance.GetRequiredService<IDocumentPublishStatusManagementService>(),
            documentCacheService,
            cacheManager,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedContentTypeCache>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    [Obsolete("Please use the non-obsolete constructor. Scheduled for removal in Umbraco 19.")]
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IPublishStatusManagementService publishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager,
        IPublishedContentTypeCache publishedContentTypeCache)
        : this(
            appCaches,
            serializer,
            idKeyMap,
            domainService,
            eventAggregator,
            factory,
            documentUrlService,
            documentUrlAliasService,
            domainCacheService,
            documentNavigationQueryService,
            documentNavigationManagementService,
            contentService,
            StaticServiceProvider.Instance.GetRequiredService<IDocumentPublishStatusManagementService>(),
            documentCacheService,
            cacheManager,
            publishedContentTypeCache)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    [Obsolete("Please use the non-obsolete constructor. Scheduled for removal in Umbraco 19.")]
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IPublishStatusManagementService publishStatusManagementService,
        IDocumentPublishStatusManagementService documentPublishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager)
        : this(
            appCaches,
            serializer,
            idKeyMap,
            domainService,
            eventAggregator,
            factory,
            documentUrlService,
            documentUrlAliasService,
            domainCacheService,
            documentNavigationQueryService,
            documentNavigationManagementService,
            contentService,
            documentPublishStatusManagementService,
            documentCacheService,
            cacheManager,
            StaticServiceProvider.Instance.GetRequiredService<IPublishedContentTypeCache>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentCacheRefresher"/> class.
    /// </summary>
    /// <remarks>
    /// This constructor exists solely to disambiguate DI container constructor resolution between the new
    /// and the existing obsolete constructors; all parameters except those forwarded to the non-obsolete
    /// constructor are ignored.
    /// </remarks>
    [Obsolete("Please use the non-obsolete constructor. Scheduled for removal in Umbraco 19.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public ContentCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IIdKeyMap idKeyMap,
        IDomainService domainService,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService,
        IDomainCacheService domainCacheService,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentNavigationManagementService documentNavigationManagementService,
        IContentService contentService,
        IPublishStatusManagementService publishStatusManagementService,
        IDocumentPublishStatusManagementService documentPublishStatusManagementService,
        IDocumentCacheService documentCacheService,
        ICacheManager cacheManager,
        IPublishedContentTypeCache publishedContentTypeCache)
        : this(
            appCaches,
            serializer,
            idKeyMap,
            domainService,
            eventAggregator,
            factory,
            documentUrlService,
            documentUrlAliasService,
            domainCacheService,
            documentNavigationQueryService,
            documentNavigationManagementService,
            contentService,
            documentPublishStatusManagementService,
            documentCacheService,
            cacheManager,
            publishedContentTypeCache)
    {
    }

    #region Indirect

    /// <summary>
    /// Clears cached content and public access data from the provided application caches.
    /// </summary>
    /// <param name="appCaches">The application caches instance from which to clear content and public access entries.</param>
    public static void RefreshContentTypes(AppCaches appCaches)
    {
        // We could try to have a mechanism to notify the PublishedCachesService
        // and figure out whether published items were modified or not... keep it
        // simple for now, just clear the whole thing.
        appCaches.ClearPartialViewCache();

        appCaches.IsolatedCaches.ClearCache<PublicAccessEntry>();
        appCaches.IsolatedCaches.ClearCache<IContent>();
    }

    #endregion

    #region Define

    /// <summary>
    /// Represents a unique identifier for the cache refresher.
    /// </summary>
    public static readonly Guid UniqueId = Guid.Parse("900A4FBE-DF3C-41E6-BB77-BE896CD158EA");

    /// <inheritdoc/>
    public override Guid RefresherUniqueId => UniqueId;

    /// <inheritdoc/>
    public override string Name => "ContentCacheRefresher";

    #endregion

    #region Refresher

    /// <inheritdoc/>
    public override void RefreshInternal(JsonPayload[] payloads)
    {
        AppCaches.RuntimeCache.ClearOfType<PublicAccessEntry>();
        AppCaches.RuntimeCache.ClearByKey(CacheKeys.ContentRecycleBinCacheKey);

        // Ideally, we'd like to not have to clear the entire cache here. However, this was the existing behavior in NuCache.
        // The reason for this is that we have no way to know which elements are affected by the changes or what their keys are.
        // This is because currently published elements live exclusively in a JSON blob in the umbracoPropertyData table.
        // This means that the only way to resolve these keys is to actually parse this data with a specific value converter, and for all cultures, which is not possible.
        // If published elements become their own entities with relations, instead of just property data, we can revisit this.
        _cacheManager.ElementsCache.Clear();

        IAppPolicyCache isolatedCache = AppCaches.IsolatedCaches.GetOrCreate<IContent>();

        foreach (JsonPayload payload in payloads)
        {
            if (payload.Id != default)
            {
                // By INT Id
                isolatedCache.Clear(RepositoryCacheKeys.GetKey<IContent, int>(payload.Id));

                // By GUID Key (GUID-keyed read repository uses a separate "uRepoGuid_" prefix)
                isolatedCache.Clear(RepositoryCacheKeys.GetGuidKey<IContent>(payload.Key.GetValueOrDefault()));
            }

            // remove those that are in the branch
            if (payload.ChangeTypes.HasTypesAny(TreeChangeTypes.RefreshBranch | TreeChangeTypes.Remove))
            {
                var pathid = "," + payload.Id + ",";
                isolatedCache.ClearOfType<IContent>((k, v) => v.Path?.Contains(pathid) ?? false);
            }

            HandleIdKeyMap(payload);
        }

        base.RefreshInternal(payloads);
    }

    /// <inheritdoc/>
    public override void Refresh(JsonPayload[] payloads)
    {
        // A "refresh all" is the signal that the in-memory published caches are being rebuilt from the database
        // cache. Published content types are cached independently of the content they describe, so they have to
        // be dropped here too - otherwise the rebuilt content is projected through the same definitions as
        // before and the reload has no effect on anything the content type governs.
        if (payloads.Any(x => x.ChangeTypes.HasType(TreeChangeTypes.RefreshAll)))
        {
            _publishedContentTypeCache.ClearAll();
        }

        var idsRemoved = new HashSet<int>();

        foreach (JsonPayload payload in payloads)
        {
            // If the item is not a blueprint and is being completely removed, we need to refresh the domains cache if any domain was assigned to the content.
            // So track the IDs that have been removed.
            if (payload.Blueprint is false && payload.ChangeTypes.HasTypesAny(TreeChangeTypes.Remove))
            {
                idsRemoved.Add(payload.Id);
            }

            // For Remove payloads, clean up routing caches before navigation removes the node from the tree (HandleRouting needs
            // the navigation structure to find descendants).
            if (payload.ChangeTypes.HasType(TreeChangeTypes.Remove))
            {
                HandleRouting(payload);
            }

            // Update publish status before navigation: once navigation places a node under new ancestors, the
            // published-ancestor check reads their status, so it must already be current. Publish status is read
            // from the database, so it doesn't depend on navigation having run.
            HandlePublishStatus(payload);
            HandleNavigation(payload);

            HandleMemoryCache(payload);

            // For non-Remove payloads, run routing after publish status and memory cache are populated.
            if (payload.ChangeTypes.HasType(TreeChangeTypes.Remove) is false)
            {
                HandleRouting(payload);
            }
        }

        // Clear partial view cache when published content changes.
        if (ShouldClearPartialViewCache(payloads))
        {
            AppCaches.ClearPartialViewCache();
        }

        // Clear the domain cache if any domain is assigned to removed content.
        HandleDomainCache(idsRemoved);

        base.Refresh(payloads);
    }

    internal static bool ShouldClearPartialViewCache(IEnumerable<(TreeChangeTypes ChangeTypes, string[]? PublishedCultures, string[]? UnpublishedCultures)> changes)
        => changes.Any(change =>
        {
            // Check for relevant change type
            var isRelevantChangeType = change.ChangeTypes.HasType(TreeChangeTypes.RefreshAll) ||
                                       change.ChangeTypes.HasType(TreeChangeTypes.Remove) ||
                                       change.ChangeTypes.HasType(TreeChangeTypes.RefreshNode) ||
                                       change.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch);

            // Check for published/unpublished changes
            var hasChanges = change.PublishedCultures?.Length > 0 ||
                             change.UnpublishedCultures?.Length > 0;

            // There's no other way to detect trashed state as the change type is only Remove when deleted permanently
            var isTrashed = change.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch) && change.PublishedCultures is null && change.UnpublishedCultures is null;

            // Only clear the partial cache for removals, restores or refreshes with changes
            return isTrashed
                || IsRestoreOfUnpublishedRoot(change.ChangeTypes, change.PublishedCultures, change.UnpublishedCultures)
                || (isRelevantChangeType && hasChanges);
        });

    private static bool ShouldClearPartialViewCache(JsonPayload[] payloads)
        => ShouldClearPartialViewCache(payloads
            .Where(payload => payload.Blueprint is false)
            .Select(payload => (payload.ChangeTypes, payload.PublishedCultures, payload.UnpublishedCultures)));

    private void HandleMemoryCache(JsonPayload payload)
    {
        Guid key = payload.Key ?? _idKeyMap.GetKeyForId(payload.Id, UmbracoObjectTypes.Document).Result;

        if (payload.Blueprint)
        {
            return;
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshNode))
        {
            _documentCacheService.RefreshMemoryCache(key);
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch))
        {
            var inMainTree = _documentNavigationQueryService.TryGetDescendantsKeys(key, out IEnumerable<Guid> descendantsKeys);
            var inBin = inMainTree is false && _documentNavigationQueryService.TryGetDescendantsKeysInBin(key, out descendantsKeys);

            if (inMainTree || inBin)
            {
                var branchKeys = descendantsKeys.ToList();
                branchKeys.Add(key);

                // Remove from cache if the branch is in the bin or being unpublished; otherwise refresh.
                var removeFromCache = inBin || IsBranchUnpublished(payload);

                foreach (Guid branchKey in branchKeys)
                {
                    if (removeFromCache)
                    {
                        _documentCacheService.RemoveFromMemoryCacheAsync(branchKey).GetAwaiter().GetResult();
                        continue;
                    }

                    _documentCacheService.RefreshMemoryCache(branchKey);
                }
            }
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshAll))
        {
            _documentCacheService.ClearMemoryCacheAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.Remove))
        {
            _documentCacheService.RemoveFromMemoryCacheAsync(key).GetAwaiter().GetResult();
        }
    }

    private static bool IsBranchUnpublished(JsonPayload payload) =>

        // If unpublished cultures has one or more values, but published cultures does not, this means that the branch is unpublished entirely
        // And therefore should no longer be resolve-able from the cache, so we need to remove it instead.
        // Otherwise, some culture is still published, so it should be resolve-able from cache, and published cultures should instead be used.
        payload.UnpublishedCultures is not null && payload.UnpublishedCultures.Length != 0 &&
               (payload.PublishedCultures is null || payload.PublishedCultures.Length == 0);

    private void HandleRouting(JsonPayload payload)
    {
        if (payload.ChangeTypes.HasType(TreeChangeTypes.Remove))
        {
            Guid key = payload.Key ?? _idKeyMap.GetKeyForId(payload.Id, UmbracoObjectTypes.Document).Result;

            // Remove routing must run before HandleNavigation removes the node from the navigation tree,
            // since we need the tree structure to resolve descendant keys.
            if (_documentNavigationQueryService.TryGetDescendantsKeysOrSelfKeys(key, out IEnumerable<Guid>? descendantsOrSelfKeys))
            {
                _documentUrlService.DeleteUrlsFromCacheAsync(descendantsOrSelfKeys).GetAwaiter().GetResult();
                _documentUrlAliasService.DeleteAliasesFromCacheAsync(descendantsOrSelfKeys).GetAwaiter().GetResult();
            }
            else if (_documentNavigationQueryService.TryGetDescendantsKeysOrSelfKeysInBin(key, out IEnumerable<Guid>? descendantsOrSelfKeysInBin))
            {
                _documentUrlService.DeleteUrlsFromCacheAsync(descendantsOrSelfKeysInBin).GetAwaiter().GetResult();
                _documentUrlAliasService.DeleteAliasesFromCacheAsync(descendantsOrSelfKeysInBin).GetAwaiter().GetResult();
            }
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshAll))
        {
            _documentUrlService.InitAsync(false, CancellationToken.None).GetAwaiter().GetResult(); // TODO: make async
            _documentUrlAliasService.InitAsync(false, CancellationToken.None).GetAwaiter().GetResult();
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshNode))
        {
            Guid key = payload.Key ?? _idKeyMap.GetKeyForId(payload.Id, UmbracoObjectTypes.Document).Result;
            _documentUrlService.UpdateUrlSegmentCacheAsync(key).GetAwaiter().GetResult();
            _documentUrlAliasService.UpdateAliasCacheAsync(key).GetAwaiter().GetResult();
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch))
        {
            Guid key = payload.Key ?? _idKeyMap.GetKeyForId(payload.Id, UmbracoObjectTypes.Document).Result;
            _documentUrlService.UpdateUrlSegmentCacheWithDescendantsAsync(key).GetAwaiter().GetResult();
            _documentUrlAliasService.UpdateAliasCacheWithDescendantsAsync(key).GetAwaiter().GetResult();
        }
    }

    private void HandleNavigation(JsonPayload payload)
    {
        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshAll))
        {
            _documentNavigationManagementService.RebuildAsync().GetAwaiter().GetResult();
            _documentNavigationManagementService.RebuildBinAsync().GetAwaiter().GetResult();
        }

        if (payload.Key is null)
        {
            return;
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.Remove))
        {
            _documentNavigationManagementService.MoveToBin(payload.Key.Value);
            _documentNavigationManagementService.RemoveFromBin(payload.Key.Value);
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshNode))
        {
            IContent? content = _contentService.GetById(payload.Key.Value);

            if (content is null)
            {
                return;
            }

            HandleNavigationForSingleContent(content);
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch))
        {
            IContent? content = _contentService.GetById(payload.Key.Value);

            if (content is null)
            {
                return;
            }

            IEnumerable<IContent> descendants = _contentService.GetPagedDescendants(content.Id, 0, int.MaxValue, out _, propertyAliases: null, filter: null, ordering: null);
            foreach (IContent descendant in content.Yield().Concat(descendants))
            {
                HandleNavigationForSingleContent(descendant);
            }
        }
    }

    private void HandleNavigationForSingleContent(IContent content)
    {
        // First creation
        if (ExistsInNavigation(content.Key) is false && ExistsInNavigationBin(content.Key) is false)
        {
            _documentNavigationManagementService.Add(content.Key, content.ContentType.Key, GetParentKey(content), content.SortOrder);
            if (content.Trashed)
            {
                // If created as trashed, move to bin
                _documentNavigationManagementService.MoveToBin(content.Key);
            }
        }
        else if (ExistsInNavigation(content.Key) && ExistsInNavigationBin(content.Key) is false)
        {
            if (content.Trashed)
            {
                // It must have been trashed
                _documentNavigationManagementService.MoveToBin(content.Key);
            }
            else
            {
                if (_documentNavigationQueryService.TryGetParentKey(content.Key, out Guid? oldParentKey) is false)
                {
                    return;
                }

                // It must have been saved. Check if parent is different
                Guid? newParentKey = GetParentKey(content);
                if (oldParentKey != newParentKey)
                {
                    _documentNavigationManagementService.Move(content.Key, newParentKey);
                }
                else
                {
                    _documentNavigationManagementService.UpdateSortOrder(content.Key, content.SortOrder);
                }
            }
        }
        else if (ExistsInNavigation(content.Key) is false && ExistsInNavigationBin(content.Key))
        {
            if (content.Trashed is false)
            {
                // It must have been restored
                _documentNavigationManagementService.RestoreFromBin(content.Key, GetParentKey(content));
            }
        }
    }

    private Guid? GetParentKey(IContent content) => (content.ParentId == -1) ? null : _idKeyMap.GetKeyForId(content.ParentId, UmbracoObjectTypes.Document).Result;

    private bool ExistsInNavigation(Guid contentKey) => _documentNavigationQueryService.TryGetParentKey(contentKey, out _);

    private bool ExistsInNavigationBin(Guid contentKey) => _documentNavigationQueryService.TryGetParentKeyInBin(contentKey, out _);

    // Runs on the saving thread after the commit. The per-document reads are synchronous so they do not need a
    // second thread-pool thread; the full reload and the removal stay as they are (rare, and in-memory respectively).
    // TODO (V20): await the async members once locks and notification publishing are asynchronous.
    private void HandlePublishStatus(JsonPayload payload)
    {
        if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshAll))
        {
            _publishStatusManagementService.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        if (payload.Key.HasValue is false)
        {
            return;
        }

        if (payload.ChangeTypes.HasType(TreeChangeTypes.Remove))
        {
            _publishStatusManagementService.RemoveAsync(payload.Key.Value, CancellationToken.None).GetAwaiter().GetResult();
        }
        else if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshNode) && HasPublishStatusUpdates(payload))
        {
            _publishStatusManagementService.AddOrUpdateStatus(payload.Key.Value);
        }
        else if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch) && (HasPublishStatusUpdates(payload) || IsRestoreOfUnpublishedRoot(payload)))
        {
            _publishStatusManagementService.AddOrUpdateStatusWithDescendants(payload.Key.Value);
        }
    }

    private static bool HasPublishStatusUpdates(JsonPayload payload) =>
        (payload.PublishedCultures is not null && payload.PublishedCultures.Length > 0) ||
        (payload.UnpublishedCultures is not null && payload.UnpublishedCultures.Length > 0);

    // An empty, rather than null, set of unpublished cultures on a branch refresh marks the restore of a root that
    // was already unpublished: no culture changed, but the publish status held for the branch can be stale.
    private static bool IsRestoreOfUnpublishedRoot(JsonPayload payload) =>
        IsRestoreOfUnpublishedRoot(payload.ChangeTypes, payload.PublishedCultures, payload.UnpublishedCultures);

    private static bool IsRestoreOfUnpublishedRoot(TreeChangeTypes changeTypes, string[]? publishedCultures, string[]? unpublishedCultures) =>
        changeTypes.HasType(TreeChangeTypes.RefreshBranch) &&
        publishedCultures is null &&
        unpublishedCultures is { Length: 0 };

    private void HandleIdKeyMap(JsonPayload payload)
    {
        // We only need to flush the ID/Key map when content is deleted.
        if (payload.ChangeTypes.HasTypesAny(TreeChangeTypes.Remove) is false)
        {
            return;
        }

        if (payload.Id != default)
        {
            _idKeyMap.ClearCache(payload.Id);
        }

        if (payload.Key.HasValue)
        {
            _idKeyMap.ClearCache(payload.Key.Value);
        }
    }

    private void HandleDomainCache(HashSet<int> idsRemoved)
    {
        if (idsRemoved.Count == 0)
        {
            return;
        }

        var assignedDomains = _domainService.GetAllAsync(true).GetAwaiter().GetResult()
            .Where(x => x.RootContentId.HasValue && idsRemoved.Contains(x.RootContentId.Value))
            .ToList();
        if (assignedDomains.Count <= 0)
        {
            return;
        }

        // TODO: this is duplicating the logic in DomainCacheRefresher BUT we cannot inject that into this because it it not registered explicitly in the container,
        // and we cannot inject the CacheRefresherCollection since that would be a circular reference, so what is the best way to call directly in to the
        // DomainCacheRefresher?
        ClearAllIsolatedCacheByEntityType<IDomain>();

        // note: must do what's above FIRST else the repositories still have the old cached
        // content and when the PublishedCachesService is notified of changes it does not see
        // the new content...
        // notify
        _domainCacheService.Refresh(assignedDomains
            .Select(x => new DomainCacheRefresher.JsonPayload(x.Id, DomainChangeTypes.Remove)).ToArray());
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

    #region Json

    // TODO (V14): Change into a record
    /// <summary>
    /// Represents a JSON-serializable payload containing information about a content or tree change event, including
    /// identifiers, change types, and culture-specific publishing details.
    /// </summary>
    public class JsonPayload
    {
        /// <summary>
        /// Gets the unique integer identifier for the entity.
        /// </summary>
        public int Id { get; init; }

        /// <summary>
        /// Gets the unique GUID key associated with the entity, or null if no key is assigned.
        /// </summary>
        /// <remarks>
        /// Required when <see cref="ChangeTypes"/> includes <see cref="TreeChangeTypes.Remove"/>: the refresher clears the
        /// id/key map for a removed entity before the published-cache refresh runs, and the removed entity can no longer be
        /// looked up in the database, so the key cannot be resolved from <see cref="Id"/> alone.
        /// </remarks>
        public Guid? Key { get; init; }

        /// <summary>
        /// Gets the types of changes that have occurred in the tree.
        /// </summary>
        public TreeChangeTypes ChangeTypes { get; init; }

        /// <summary>
        /// Gets a value indicating whether the content represents a document blueprint.
        /// </summary>
        public bool Blueprint { get; init; }

        /// <summary>
        /// Gets the collection of culture codes in which the content is published.
        /// </summary>
        public string[]? PublishedCultures { get; init; }

        /// <summary>
        /// Gets the collection of culture codes for which the content has been unpublished.
        /// </summary>
        public string[]? UnpublishedCultures { get; init; }
    }

    #endregion
}
