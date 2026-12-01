using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Navigation;
using static Umbraco.Cms.Core.Cache.LanguageCacheRefresher.JsonPayload;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     Cache refresher for language caches.
/// </summary>
public sealed class LanguageCacheRefresher : PayloadCacheRefresherBase<LanguageCacheRefresherNotification,
    LanguageCacheRefresher.JsonPayload>
{
    private readonly IDomainCacheService _domainCacheService;
    private readonly IDocumentPublishStatusManagementService _documentPublishStatusManagementService;
    private readonly IElementPublishStatusManagementService _elementPublishStatusManagementService;
    private readonly IDefaultCultureAccessor _defaultCultureAccessor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LanguageCacheRefresher" /> class.
    /// </summary>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="serializer">The JSON serializer.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="domainCache">The domain cache service.</param>
    /// <param name="factory">The cache refresher notification factory.</param>
    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 21.")]
    public LanguageCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IEventAggregator eventAggregator,
        IDomainCacheService domainCache,
        ICacheRefresherNotificationFactory factory)
        : this(
            appCaches,
            serializer,
            eventAggregator,
            domainCache,
            factory,
            StaticServiceProvider.Instance.GetRequiredService<IDocumentPublishStatusManagementService>(),
            StaticServiceProvider.Instance.GetRequiredService<IElementPublishStatusManagementService>())
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LanguageCacheRefresher" /> class.
    /// </summary>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="serializer">The JSON serializer.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="domainCache">The domain cache service.</param>
    /// <param name="factory">The cache refresher notification factory.</param>
    /// <param name="documentPublishStatusManagementService">The document publish status management service.</param>
    /// <param name="elementPublishStatusManagementService">The element publish status management service.</param>
    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 20.")]
    public LanguageCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IEventAggregator eventAggregator,
        IDomainCacheService domainCache,
        ICacheRefresherNotificationFactory factory,
        IDocumentPublishStatusManagementService documentPublishStatusManagementService,
        IElementPublishStatusManagementService elementPublishStatusManagementService)
        : this(
            appCaches,
            serializer,
            eventAggregator,
            domainCache,
            factory,
            documentPublishStatusManagementService,
            elementPublishStatusManagementService,
            StaticServiceProvider.Instance.GetRequiredService<IDefaultCultureAccessor>())
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LanguageCacheRefresher" /> class.
    /// </summary>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="serializer">The JSON serializer.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="domainCache">The domain cache service.</param>
    /// <param name="factory">The cache refresher notification factory.</param>
    /// <param name="documentPublishStatusManagementService">The document publish status management service.</param>
    /// <param name="elementPublishStatusManagementService">The element publish status management service.</param>
    /// <param name="defaultCultureAccessor">The default culture accessor.</param>
    public LanguageCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IEventAggregator eventAggregator,
        IDomainCacheService domainCache,
        ICacheRefresherNotificationFactory factory,
        IDocumentPublishStatusManagementService documentPublishStatusManagementService,
        IElementPublishStatusManagementService elementPublishStatusManagementService,
        IDefaultCultureAccessor defaultCultureAccessor)
        : base(appCaches, serializer, eventAggregator, factory)
    {
        _domainCacheService = domainCache;
        _documentPublishStatusManagementService = documentPublishStatusManagementService;
        _elementPublishStatusManagementService = elementPublishStatusManagementService;
        _defaultCultureAccessor = defaultCultureAccessor;
    }

    private static bool AffectsContent(JsonPayload[] payloads)
        => payloads.Any(x => x.ChangeType is JsonPayload.LanguageChangeType.Remove or JsonPayload.LanguageChangeType.ChangeCulture);

    #region Json

    /// <summary>
    ///     Represents the JSON payload for language cache refresh operations.
    /// </summary>
    public class JsonPayload
    {
        /// <summary>
        ///     Defines the types of changes that can occur to a language.
        /// </summary>
        public enum LanguageChangeType
        {
            /// <summary>
            ///     A new languages has been added
            /// </summary>
            Add = 0,

            /// <summary>
            ///     A language has been deleted
            /// </summary>
            Remove = 1,

            /// <summary>
            ///     A language has been updated - but it's culture remains the same
            /// </summary>
            Update = 2,

            /// <summary>
            ///     A language has been updated - it's culture has changed
            /// </summary>
            ChangeCulture = 3,
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="JsonPayload" /> class.
        /// </summary>
        /// <param name="id">The identifier of the language.</param>
        /// <param name="isoCode">The ISO code of the language.</param>
        /// <param name="changeType">The type of change that occurred.</param>
        public JsonPayload(int id, string isoCode, LanguageChangeType changeType)
        {
            Id = id;
            IsoCode = isoCode;
            ChangeType = changeType;
        }

        /// <summary>
        ///     Gets the identifier of the language.
        /// </summary>
        public int Id { get; }

        /// <summary>
        ///     Gets the ISO code of the language.
        /// </summary>
        public string IsoCode { get; }

        /// <summary>
        ///     Gets the type of change that occurred.
        /// </summary>
        public LanguageChangeType ChangeType { get; }
    }

    #endregion

    #region Define

    /// <summary>
    ///     The unique identifier for this cache refresher.
    /// </summary>
    public static readonly Guid UniqueId = Guid.Parse("3E0F95D8-0BE5-44B8-8394-2B8750B62654");

    /// <inheritdoc />
    public override Guid RefresherUniqueId => UniqueId;

    /// <inheritdoc />
    public override string Name => "Language Cache Refresher";

    #endregion

    #region Refresher

    /// <inheritdoc />
    public override void RefreshInternal(JsonPayload[] payloads)
    {
        // Languages has no concept of "published" languages, so all caches are "internal"
        if (payloads.Length == 0)
        {
            return;
        }

        var clearDictionary = false;
        var clearContent = false;

        // clear all no matter what type of payload
        ClearAllIsolatedCacheByEntityType<ILanguage>();
        _defaultCultureAccessor.ClearCache();

        foreach (JsonPayload payload in payloads)
        {
            switch (payload.ChangeType)
            {
                case LanguageChangeType.Add:
                case LanguageChangeType.Update:
                    clearDictionary = true;
                    break;
                case LanguageChangeType.Remove:
                case LanguageChangeType.ChangeCulture:
                    clearDictionary = true;
                    clearContent = true;
                    break;
            }
        }

        if (clearDictionary)
        {
            ClearAllIsolatedCacheByEntityType<IDictionaryItem>();
        }

        // if this flag is set, we will tell the published snapshot service to refresh ALL content and evict ALL IContent items
        if (clearContent)
        {
            ClearAllIsolatedCacheByEntityType<IDomain>();
            ContentCacheRefresher.RefreshContentTypes(AppCaches); // we need to evict all IContent items
            MediaCacheRefresher.RefreshMediaTypes(AppCaches); // and all IMedia items, which can vary by culture
        }
    }

    /// <inheritdoc />
    public override void Refresh(JsonPayload[] payloads)
    {
        if (AffectsContent(payloads))
        {
            _domainCacheService.Refresh([new DomainCacheRefresher.JsonPayload(0, DomainChangeTypes.RefreshAll)]);
        }

        base.Refresh(payloads);

        RefreshPublishStatus(payloads);
    }

    // Invariant documents and elements are cached as published in each language individually, so the cached status of any
    // language that is added, removed or renamed must be brought up to date. Runs after base.Refresh so the default
    // language is read from a cleared language cache.
    private void RefreshPublishStatus(JsonPayload[] payloads)
    {
        if (payloads.Length == 0)
        {
            return;
        }

        foreach (JsonPayload payload in payloads.Where(x => x.ChangeType is LanguageChangeType.Add or LanguageChangeType.Remove or LanguageChangeType.ChangeCulture))
        {
            _documentPublishStatusManagementService.RefreshCultureAsync(payload.IsoCode, CancellationToken.None).GetAwaiter().GetResult();
            _elementPublishStatusManagementService.RefreshCultureAsync(payload.IsoCode, CancellationToken.None).GetAwaiter().GetResult();
        }

        _documentPublishStatusManagementService.RefreshDefaultCultureAsync(CancellationToken.None).GetAwaiter().GetResult();
        _elementPublishStatusManagementService.RefreshDefaultCultureAsync(CancellationToken.None).GetAwaiter().GetResult();
    }


    // these events should never trigger
    // everything should be PAYLOAD/JSON

    /// <inheritdoc />
    public override void RefreshAll() => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Refresh(int id) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Refresh(Guid id) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Remove(int id) => throw new NotSupportedException();

    #endregion
}
