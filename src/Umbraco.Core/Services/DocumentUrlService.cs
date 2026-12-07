using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Implements <see href="IDocumentUrlService" /> operations for handling document URLs.
/// </summary>
public class DocumentUrlService : IDocumentUrlService, IMemoryCacheSizeReporter
{
    /// <summary>
    /// Represents the key used to identify the URL generation rebuild operation.
    /// </summary>
    public const string RebuildKey = "UmbracoUrlGeneration";

    /// <summary>
    /// The key of the flag that requests a one-off repair of documents with missing URL segment rows at the next
    /// start-up.
    /// </summary>
    /// <remarks>
    /// The value is <see cref="bool.TrueString"/> while the repair is pending and <see cref="bool.FalseString"/> once it
    /// has run; the key is absent when a repair has never been requested.
    /// </remarks>
    public const string RepairMissingUrlSegmentsKey = "UmbracoUrlGenerationRepairMissing";

    private readonly ILogger<DocumentUrlService> _logger;
    private readonly IDocumentUrlRepository _documentUrlRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly ICoreScopeProvider _coreScopeProvider;
    private readonly GlobalSettings _globalSettings;
    private readonly WebRoutingSettings _webRoutingSettings;
    private readonly UrlSegmentProviderCollection _urlSegmentProviderCollection;
    private readonly IContentService _contentService;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly ILanguageService _languageService;
    private readonly IKeyValueService _keyValueService;
    private readonly IIdKeyMap _idKeyMap;
    private readonly IDocumentNavigationQueryService _documentNavigationQueryService;
    private readonly IPublishStatusQueryService _publishStatusQueryService;
    private readonly IDomainCacheService _domainCacheService;
    private readonly IDefaultCultureAccessor _defaultCultureAccessor;
    private readonly IServerRoleAccessor _serverRoleAccessor;

    private readonly ConcurrentDictionary<UrlCacheKey, UrlSegmentCache> _documentUrlCache = new();
    private readonly ConcurrentDictionary<string, int> _cultureToLanguageIdMap = new();

    /// <inheritdoc/>
    public bool IsInitialized { get; private set; }

    /// <inheritdoc />
    public string CacheName => "Document URL segments";

    /// <inheritdoc />
    public long GetApproximateCount() => _documentUrlCache.Count;

    /// <inheritdoc />
    // The dictionary is enumerated directly (not via .Values, which snapshot-copies the whole collection).
    public long? GetApproximateBytes()
        => SampledSizeEstimator.Estimate(_documentUrlCache.Count, _documentUrlCache, static kvp => EstimateUrlSegmentCacheBytes(kvp.Value));

    private static long EstimateUrlSegmentCacheBytes(UrlSegmentCache entry)
    {
        // UrlCacheKey (struct: Guid + nullable int + bool) + dictionary bucket + the cache object header.
        long bytes = 64 + (entry.PrimarySegment.Length * 2L);
        if (entry.AlternateSegments is not null)
        {
            bytes += 24; // array header
            foreach (var segment in entry.AlternateSegments)
            {
                bytes += 16 + ((segment?.Length ?? 0) * 2L);
            }
        }

        return bytes;
    }

    /// <summary>
    /// Struct-based cache key for memory-efficient URL segment caching.
    /// Uses LanguageId instead of culture string to reduce memory footprint.
    /// </summary>
    /// <remarks>Internal for the purpose of unit and benchmark testing.</remarks>
    internal readonly struct UrlCacheKey : IEquatable<UrlCacheKey>
    {
        /// <summary>
        /// Gets the document key.
        /// </summary>
        public Guid DocumentKey { get; }

        /// <summary>
        /// Gets the language Id. NULL indicates invariant content (not language-specific).
        /// </summary>
        public int? LanguageId { get; }

        /// <summary>
        /// Gets a value indicating whether the URL is for a draft or published version.
        /// </summary>
        public bool IsDraft { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="UrlCacheKey"/> struct.
        /// </summary>
        /// <param name="documentKey">The document key.</param>
        /// <param name="languageId">The language Id. NULL for invariant content.</param>
        /// <param name="isDraft">A value indicating the draft or published value.</param>
        public UrlCacheKey(Guid documentKey, int? languageId, bool isDraft)
        {
            DocumentKey = documentKey;
            LanguageId = languageId;
            IsDraft = isDraft;
        }

        /// <inheritdoc/>
        public bool Equals(UrlCacheKey other) =>
            DocumentKey == other.DocumentKey &&
            LanguageId == other.LanguageId &&
            IsDraft == other.IsDraft;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is UrlCacheKey other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(DocumentKey, LanguageId ?? 0, IsDraft);
    }

    /// <summary>
    /// Optimized cache entry for URL segments. Primary segment stored directly,
    /// alternate segments only allocated when needed (as the common case is a single segment).
    /// </summary>
    /// <remarks>Internal for the purpose of unit and benchmark testing.</remarks>
    internal sealed class UrlSegmentCache
    {
        /// <summary>
        /// Gets the primary URL segment (always present).
        /// </summary>
        public required string PrimarySegment { get; init; }

        /// <summary>
        /// Gets additional URL segments, or null when only primary exists (common case).
        /// </summary>
        public string[]? AlternateSegments { get; init; }

        /// <summary>
        /// Gets all URL segments, primary first.
        /// </summary>
        public IEnumerable<string> GetAllSegments()
        {
            yield return PrimarySegment;
            if (AlternateSegments is not null)
            {
                foreach (var segment in AlternateSegments)
                {
                    yield return segment;
                }
            }
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlService"/> class.
    /// </summary>
    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 19.")]
    public DocumentUrlService(
        ILogger<DocumentUrlService> logger,
        IDocumentUrlRepository documentUrlRepository,
        IDocumentRepository documentRepository,
        ICoreScopeProvider coreScopeProvider,
        IOptions<GlobalSettings> globalSettings,
        UrlSegmentProviderCollection urlSegmentProviderCollection,
        IContentService contentService,
        IShortStringHelper shortStringHelper,
        ILanguageService languageService,
        IKeyValueService keyValueService,
        IIdKeyMap idKeyMap,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IPublishStatusQueryService publishStatusQueryService,
        IDomainCacheService domainCacheService)
#pragma warning disable CS0618 // Type or member is obsolete
        : this(
            logger,
            documentUrlRepository,
            documentRepository,
            coreScopeProvider,
            globalSettings,
            StaticServiceProvider.Instance.GetRequiredService<IOptions<WebRoutingSettings>>(),
            urlSegmentProviderCollection,
            contentService,
            shortStringHelper,
            languageService,
            keyValueService,
            idKeyMap,
            documentNavigationQueryService,
            publishStatusQueryService,
            domainCacheService,
            StaticServiceProvider.Instance.GetRequiredService<IDefaultCultureAccessor>())
#pragma warning restore CS0618 // Type or member is obsolete
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlService"/> class.
    /// </summary>
    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 19.")]
    public DocumentUrlService(
        ILogger<DocumentUrlService> logger,
        IDocumentUrlRepository documentUrlRepository,
        IDocumentRepository documentRepository,
        ICoreScopeProvider coreScopeProvider,
        IOptions<GlobalSettings> globalSettings,
        IOptions<WebRoutingSettings> webRoutingSettings,
        UrlSegmentProviderCollection urlSegmentProviderCollection,
        IContentService contentService,
        IShortStringHelper shortStringHelper,
        ILanguageService languageService,
        IKeyValueService keyValueService,
        IIdKeyMap idKeyMap,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IPublishStatusQueryService publishStatusQueryService,
        IDomainCacheService domainCacheService,
        IDefaultCultureAccessor defaultCultureAccessor)
        : this(
            logger,
            documentUrlRepository,
            documentRepository,
            coreScopeProvider,
            globalSettings,
            webRoutingSettings,
            urlSegmentProviderCollection,
            contentService,
            shortStringHelper,
            languageService,
            keyValueService,
            idKeyMap,
            documentNavigationQueryService,
            publishStatusQueryService,
            domainCacheService,
            defaultCultureAccessor,
            StaticServiceProvider.Instance.GetRequiredService<IServerRoleAccessor>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlService"/> class.
    /// </summary>
    public DocumentUrlService(
        ILogger<DocumentUrlService> logger,
        IDocumentUrlRepository documentUrlRepository,
        IDocumentRepository documentRepository,
        ICoreScopeProvider coreScopeProvider,
        IOptions<GlobalSettings> globalSettings,
        IOptions<WebRoutingSettings> webRoutingSettings,
        UrlSegmentProviderCollection urlSegmentProviderCollection,
        IContentService contentService,
        IShortStringHelper shortStringHelper,
        ILanguageService languageService,
        IKeyValueService keyValueService,
        IIdKeyMap idKeyMap,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IPublishStatusQueryService publishStatusQueryService,
        IDomainCacheService domainCacheService,
        IDefaultCultureAccessor defaultCultureAccessor,
        IServerRoleAccessor serverRoleAccessor)
    {
        _logger = logger;
        _documentUrlRepository = documentUrlRepository;
        _documentRepository = documentRepository;
        _coreScopeProvider = coreScopeProvider;
        _globalSettings = globalSettings.Value;
        _webRoutingSettings = webRoutingSettings.Value;
        _urlSegmentProviderCollection = urlSegmentProviderCollection;
        _contentService = contentService;
        _shortStringHelper = shortStringHelper;
        _languageService = languageService;
        _keyValueService = keyValueService;
        _idKeyMap = idKeyMap;
        _documentNavigationQueryService = documentNavigationQueryService;
        _publishStatusQueryService = publishStatusQueryService;
        _domainCacheService = domainCacheService;
        _defaultCultureAccessor = defaultCultureAccessor;
        _serverRoleAccessor = serverRoleAccessor;
    }

    /// <inheritdoc/>
    public async Task InitAsync(bool forceEmpty, CancellationToken cancellationToken)
    {
        if (forceEmpty)
        {
            // We have this use case when umbraco is installing, we know there is no routes. And we can execute the normal logic because the connection string is missing.
            IsInitialized = true;
            return;
        }

        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
        if (SkipDatabaseWrites() is false)
        {
            if (ShouldRebuildUrls())
            {
                _logger.LogInformation("Rebuilding all document URLs.");
                await RebuildAllUrlsAsync();
                ClearRepairMissingUrlSegmentsRequest();
            }
            else if (IsRepairOfMissingUrlSegmentsRequested())
            {
                await RepairMissingUrlSegmentsAsync();
            }
        }

        _logger.LogInformation("Caching document URLs.");

        IEnumerable<PublishedDocumentUrlSegment> publishedDocumentUrlSegments = _documentUrlRepository.GetAll();

        IEnumerable<ILanguage> languages = await _languageService.GetAllAsync();

        // Populate culture-to-languageId lookup for efficient cache key creation.
        PopulateCultureToLanguageIdMap(languages);

        int numberOfCachedUrls = 0;
        foreach ((UrlCacheKey cacheKey, UrlSegmentCache cache) in ConvertToCacheModel(publishedDocumentUrlSegments))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            UpdateCache(_coreScopeProvider.Context!, cacheKey, cache);
            numberOfCachedUrls++;
        }

        _logger.LogInformation("Cached {NumberOfUrls} document URLs.", numberOfCachedUrls);

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            var estimatedMemoryBytes = CalculateCacheMemoryUsage();
            _logger.LogDebug(
                "Document URL cache estimated memory usage: {MemoryUsageMB:F2} MB ({MemoryUsageBytes:N0} bytes).",
                estimatedMemoryBytes / (1024.0 * 1024.0),
                estimatedMemoryBytes);
        }

        IsInitialized = true;
        scope.Complete();
    }

    private bool ShouldRebuildUrls()
    {
        var persistedValue = GetPersistedRebuildValue();
        var currentValue = GetCurrentRebuildValue();

        return string.Equals(persistedValue, currentValue) is false;
    }

    private string? GetPersistedRebuildValue() => _keyValueService.GetValue(RebuildKey);

    private string GetCurrentRebuildValue() => string.Join("|", _urlSegmentProviderCollection.Select(x => x.GetType().Name));

    private bool IsRepairOfMissingUrlSegmentsRequested()
        => _keyValueService.GetValue(RepairMissingUrlSegmentsKey) == bool.TrueString;

    private void ClearRepairMissingUrlSegmentsRequest()
    {
        if (IsRepairOfMissingUrlSegmentsRequested())
        {
            _keyValueService.SetValue(RepairMissingUrlSegmentsKey, bool.FalseString);
        }
    }

    /// <summary>
    /// Recomputes and persists the URL segments of the documents that are missing rows, rather than of every document
    /// as <see cref="RebuildAllUrlsAsync"/> does.
    /// </summary>
    /// <remarks>
    /// Runs once at start-up when requested through <see cref="RepairMissingUrlSegmentsKey"/>. A row that holds an
    /// outdated segment cannot be found this way, because only the segment providers can tell what the segment should
    /// be; a full rebuild remains the way to correct those.
    /// </remarks>
    private async Task RepairMissingUrlSegmentsAsync()
    {
        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.ContentTree);

        Guid[] documentKeys = _documentUrlRepository.GetDocumentKeysWithMissingUrlSegments().ToArray();
        if (documentKeys.Length > 0)
        {
            Dictionary<string, ILanguage> languageDictionary = await GetLanguageDictionaryAsync();
            scope.WriteLock(Constants.Locks.DocumentUrls);

            foreach (IEnumerable<Guid> group in documentKeys.InGroupsOf(Constants.Sql.MaxParameterCount))
            {
                IContent[] documents = _documentRepository.GetMany(group.ToArray()).ToArray();
                var toSave = new List<PublishedDocumentUrlSegment>();
                foreach (IContent document in documents)
                {
                    CollectUrlSegments(document, languageDictionary, toSave, scopeContext: null);
                }

                PersistUrlSegments(documents.Select(x => x.Key), toSave);
            }

            _logger.LogWarning("Repaired the URL segments of {DocumentCount} documents that were missing them.", documentKeys.Length);
        }

        _keyValueService.SetValue(RepairMissingUrlSegmentsKey, bool.FalseString);
        scope.Complete();
    }

    /// <inheritdoc/>
    public async Task RebuildAllUrlsAsync()
    {
        if (SkipDatabaseWrites())
        {
            _logger.LogDebug("Skipping document URL rebuild — the current server role does not persist URL segments.");
            return;
        }

        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.ContentTree);

        IEnumerable<IContent> documents = _documentRepository.GetMany(Array.Empty<int>());

        await CreateOrUpdateUrlSegmentsAsync(documents);

        _keyValueService.SetValue(RebuildKey, GetCurrentRebuildValue());

        scope.Complete();
    }

    /// <summary>
    /// Indicates whether this instance should skip the database writes that are not tied to a local content change,
    /// i.e. the start-up rebuild of URL segments.
    /// </summary>
    /// <remarks>
    /// The server role says which instance runs the scheduled jobs; it says nothing about which instance serves the
    /// backoffice. Under the default election the publisher flag goes to whichever instance touches the server
    /// registration first and moves whenever the holder is away for the stale timeout, so a front-end instance can be
    /// the publisher while the only backoffice instance is a <see cref="ServerRole.Subscriber"/> for as long as that
    /// front-end keeps running. The two only line up when roles are configured explicitly.
    /// An explicitly configured subscriber is a dedicated front-end server that may run on a read-only database
    /// connection; it never makes content changes, and the publisher maintains the persisted URL segments on its
    /// behalf, so the rebuild is gated on the role. <see cref="CreateOrUpdateUrlSegmentsAsync(IEnumerable{IContent})"/>
    /// and friends are not gated when they run for a change made on this server: reaching them means a content
    /// write has already committed on this connection, so the connection is writable whatever the role reads, and no
    /// other server persists the segments for that change (other servers receive a cache instruction and only
    /// refresh their in-memory cache). Skipping the write there would leave the document unroutable on every server
    /// after its next restart.
    /// <see cref="ServerRole.Unknown"/> is deliberately not grouped with Subscriber, so a server whose role is not
    /// yet resolved still rebuilds.
    /// The in-memory cache is updated via deferred scope-context enlistments regardless of this flag.
    /// </remarks>
    private bool SkipDatabaseWrites() => _serverRoleAccessor.CurrentServerRole is ServerRole.Subscriber;

    /// <summary>
    /// Converts a collection of <see cref="PublishedDocumentUrlSegment"/> to cache key-value pairs for caching purposes.
    /// </summary>
    /// <param name="publishedDocumentUrlSegments">The collection of <see cref="PublishedDocumentUrlSegment"/> retrieved from the database on startup.</param>
    /// <returns>The collection of cache key-value pairs.</returns>
    /// <remarks>Internal for the purpose of unit and benchmark testing.</remarks>
    internal static IEnumerable<(UrlCacheKey Key, UrlSegmentCache Cache)> ConvertToCacheModel(IEnumerable<PublishedDocumentUrlSegment> publishedDocumentUrlSegments)
    {
        // Group segments by document/language/draft and collect primary + alternates.
        var grouped = new Dictionary<(Guid DocumentKey, int? LanguageId, bool IsDraft), (string? Primary, List<string> Alternates)>();

        foreach (PublishedDocumentUrlSegment model in publishedDocumentUrlSegments)
        {
            // Group using composite key of document/language/draft.
            (Guid DocumentKey, int? LanguageId, bool IsDraft) key = (model.DocumentKey, model.NullableLanguageId, model.IsDraft);

            if (grouped.TryGetValue(key, out (string? Primary, List<string> Alternates) segments) is false)
            {
                segments = (model.IsPrimary ? model.UrlSegment : null, new List<string>());
                grouped[key] = segments;
            }

            // Each segment is either added as the primrary setment or de-duplicated and added as an alternate.
            if (model.IsPrimary && segments.Primary is null)
            {
                grouped[key] = (model.UrlSegment, segments.Alternates);
            }
            else if (model.IsPrimary is false && segments.Alternates.Contains(model.UrlSegment) is false)
            {
                segments.Alternates.Add(model.UrlSegment);
            }
        }

        // Prepare output as a collection of key value pairs of the cache key (UrlCacheKey struct) and cache entry (UrlSegmentCache object).
        foreach (KeyValuePair<(Guid DocumentKey, int? LanguageId, bool IsDraft), (string? Primary, List<string> Alternates)> kvp in grouped)
        {
            (Guid documentKey, int? languageId, bool isDraft) = kvp.Key;
            (string? primary, List<string>? alternates) = kvp.Value;

            // Use first alternate as primary if no primary was marked.
            var primarySegment = primary ?? alternates.FirstOrDefault();
            if (primarySegment is null)
            {
                continue; // Skip entries with no segments
            }

            // Remove primary from alternates if it was there.
            if (primary is null && alternates.Count > 0)
            {
                alternates.RemoveAt(0);
            }

            var cacheKey = new UrlCacheKey(documentKey, languageId, isDraft);
            var cache = new UrlSegmentCache
            {
                PrimarySegment = primarySegment,
                AlternateSegments = alternates.Count > 0 ? alternates.ToArray() : null,
            };

            yield return (cacheKey, cache);
        }
    }

    private void RemoveFromCache(IScopeContext scopeContext, Guid documentKey, int? languageId, bool isDraft)
    {
        UrlCacheKey cacheKey = CreateCacheKey(documentKey, languageId, isDraft);

        scopeContext.Enlist($"RemoveFromCache_{documentKey}_{languageId}_{isDraft}", () =>
        {
            if (_documentUrlCache.TryRemove(cacheKey, out _) is false)
            {
                _logger.LogDebug("Could not remove the document url cache. But the important thing is that it is not there.");
                return false;
            }

            return true;
        });
    }

    private void UpdateCache(IScopeContext scopeContext, UrlCacheKey cacheKey, UrlSegmentCache cache)
    {
        scopeContext.Enlist($"UpdateCache_{cacheKey.DocumentKey}_{cacheKey.LanguageId}_{cacheKey.IsDraft}", () =>
        {
            _documentUrlCache.AddOrUpdate(cacheKey, cache, (_, _) => cache);
            return true;
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static UrlCacheKey CreateCacheKey(Guid documentKey, int? languageId, bool isDraft) => new(documentKey, languageId, isDraft);

    /// <summary>
    /// Calculates the estimated memory usage of the document URL cache.
    /// </summary>
    /// <returns>Estimated memory usage in bytes.</returns>
    private long CalculateCacheMemoryUsage()
    {
        // ConcurrentDictionary overhead (approximate).
        const int DictionaryBaseOverhead = 128;

        // Per-entry overhead in ConcurrentDictionary (node object + references).
        const int PerEntryDictionaryOverhead = 56;

        // UrlCacheKey struct size (Guid 16 + int 4 + bool 1 + padding 3 = 24 bytes).
        const int CacheKeySize = 24;

        // UrlSegmentCache object overhead (object header + references).
        const int CacheValueObjectOverhead = 24;

        // String object overhead (object header + length field + null terminator padding).
        const int StringObjectOverhead = 26;

        // Bytes per character in .NET strings.
        const int BytesPerChar = 2;

        // Array object overhead.
        const int ArrayObjectOverhead = 24;

        long totalBytes = DictionaryBaseOverhead;

        foreach (KeyValuePair<UrlCacheKey, UrlSegmentCache> kvp in _documentUrlCache)
        {
            // Key size (struct, stored inline in dictionary node)
            totalBytes += CacheKeySize;

            // Per-entry dictionary overhead
            totalBytes += PerEntryDictionaryOverhead;

            // Cache value object overhead
            totalBytes += CacheValueObjectOverhead;

            // Primary segment string
            totalBytes += StringObjectOverhead + (kvp.Value.PrimarySegment.Length * BytesPerChar);

            // Alternate segments array and strings
            if (kvp.Value.AlternateSegments is not null)
            {
                totalBytes += ArrayObjectOverhead + (kvp.Value.AlternateSegments.Length * IntPtr.Size);
                foreach (var segment in kvp.Value.AlternateSegments)
                {
                    totalBytes += StringObjectOverhead + (segment.Length * BytesPerChar);
                }
            }
        }

        return totalBytes;
    }

    /// <inheritdoc/>
    public string? GetUrlSegment(Guid documentKey, string culture, bool isDraft)
    {
        ThrowIfNotInitialized();
        if (TryGetLanguageIdFromCulture(culture, out int languageId))
        {
            // Try culture-specific lookup first.
            UrlCacheKey cacheKey = CreateCacheKey(documentKey, languageId, isDraft);
            if (_documentUrlCache.TryGetValue(cacheKey, out UrlSegmentCache? cache))
            {
                return cache.PrimarySegment;
            }
        }

        // Try invariant lookup (NULL languageId) - for invariant content that stores with NULL,
        // or when the culture couldn't be resolved to a language ID (e.g. empty string for invariant content).
        UrlCacheKey invariantKey = CreateCacheKey(documentKey, null, isDraft);
        return _documentUrlCache.TryGetValue(invariantKey, out UrlSegmentCache? invariantCache) ? invariantCache.PrimarySegment : null;
    }

    private bool TryGetLanguageIdFromCulture(string culture, out int languageId)
    {
        if (_cultureToLanguageIdMap.TryGetValue(culture, out languageId))
        {
            return true;
        }

        // Not found in map, try to retrieve from language service. Although we are already updating after initialization in CreateOrUpdateUrlSegmentsAsync,
        // this ensures there's no chance of missing existing languages if this method is called with a newly introduced culture.
        ILanguage? language = _languageService.GetAsync(culture).GetAwaiter().GetResult();
        if (language is not null)
        {
            _cultureToLanguageIdMap[culture] = language.Id;
            languageId = language.Id;
            return true;
        }

        return false;
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetUrlSegments(Guid documentKey, string culture, bool isDraft)
    {
        ThrowIfNotInitialized();
        if (TryGetLanguageIdFromCulture(culture, out int languageId))
        {
            // Try culture-specific lookup first.
            UrlCacheKey cacheKey = CreateCacheKey(documentKey, languageId, isDraft);
            if (_documentUrlCache.TryGetValue(cacheKey, out UrlSegmentCache? cache))
            {
                return cache.GetAllSegments();
            }
        }

        // Try invariant lookup (NULL languageId) - for invariant content that stores with NULL,
        // or when the culture couldn't be resolved to a language ID (e.g. empty string for invariant content).
        UrlCacheKey invariantKey = CreateCacheKey(documentKey, null, isDraft);
        return _documentUrlCache.TryGetValue(invariantKey, out UrlSegmentCache? invariantCache)
            ? invariantCache.GetAllSegments()
            : Enumerable.Empty<string>();
    }

    private void ThrowIfNotInitialized()
    {
        if (IsInitialized is false)
        {
            throw new InvalidOperationException("The service needs to be initialized before it can be used.");
        }
    }

    /// <inheritdoc/>
    public async Task CreateOrUpdateUrlSegmentsAsync(Guid key)
    {
        IContent? content = _contentService.GetById(key);

        if (content is not null)
        {
            await CreateOrUpdateUrlSegmentsAsync(content.Yield());
        }
    }

    /// <inheritdoc/>
    public async Task CreateOrUpdateUrlSegmentsWithDescendantsAsync(Guid key)
    {
        var id = _idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result;
        IContent? item = _contentService.GetById(id);
        if (item is null)
        {
            _logger.LogDebug("Skipping URL segment rebuild for document with key {DocumentKey} was not found.", key);
            return;
        }

        IEnumerable<IContent> descendants = _contentService.GetPagedDescendants(id, 0, int.MaxValue, out _, propertyAliases: null, filter: null, ordering: null);

        await CreateOrUpdateUrlSegmentsAsync(new List<IContent>(descendants)
        {
            item,
        });
    }

    /// <inheritdoc/>
    public async Task CreateOrUpdateUrlSegmentsAsync(IEnumerable<IContent> documents)
        => await CreateOrUpdateUrlSegmentsInternalAsync(documents, skipDatabaseWrite: false);

    /// <inheritdoc/>
    public async Task UpdateUrlSegmentCacheAsync(Guid key)
    {
        IContent? content = _contentService.GetById(key);
        if (content is not null)
        {
            await CreateOrUpdateUrlSegmentsInternalAsync(content.Yield(), skipDatabaseWrite: true);
        }
    }

    /// <inheritdoc/>
    public async Task UpdateUrlSegmentCacheWithDescendantsAsync(Guid key)
    {
        var id = _idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result;
        IContent? item = _contentService.GetById(id);
        if (item is null)
        {
            _logger.LogDebug("Skipping URL segment cache update for document with key {DocumentKey} — document not found.", key);
            return;
        }

        IEnumerable<IContent> descendants = _contentService.GetPagedDescendants(id, 0, int.MaxValue, out _, propertyAliases: null, filter: null, ordering: null);
        await CreateOrUpdateUrlSegmentsInternalAsync(new List<IContent>(descendants) { item }, skipDatabaseWrite: true);
    }

    private async Task CreateOrUpdateUrlSegmentsInternalAsync(IEnumerable<IContent> documentsEnumerable, bool skipDatabaseWrite)
    {
        IEnumerable<IContent> documents = documentsEnumerable as IContent[] ?? documentsEnumerable.ToArray();
        if (documents.Any() is false)
        {
            return;
        }

        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();

        // A save persists its own URL segment rows under the content tree write lock, so the read lock keeps this
        // write from overlapping one for the same document. Same lock order as RebuildAllUrlsAsync.
        if (skipDatabaseWrite is false)
        {
            scope.ReadLock(Constants.Locks.ContentTree);
        }

        var toSave = new List<PublishedDocumentUrlSegment>();
        Dictionary<string, ILanguage> languageDictionary = await GetLanguageDictionaryAsync();

        foreach (IContent document in documents)
        {
            CollectUrlSegments(document, languageDictionary, toSave, _coreScopeProvider.Context!);
        }

        if (skipDatabaseWrite is false)
        {
            scope.WriteLock(Constants.Locks.DocumentUrls);
            PersistUrlSegments(documents.Select(x => x.Key), toSave);
        }

        scope.Complete();
    }

    /// <inheritdoc/>
    public Task PersistUrlSegmentsAsync(IContent document)
        => PersistUrlSegmentsAsync(document, contentTreeWriteLockHeld: false);

    /// <inheritdoc/>
    public async Task PersistUrlSegmentsAsync(IContent document, bool contentTreeWriteLockHeld)
    {
        if (document.Blueprint)
        {
            return;
        }

        // Every writer of the URL segment table is ordered by the content tree lock. A caller that holds it
        // exclusively (the transaction persisting the document) cannot overlap any other writer, so its write needs no
        // lock of its own; taking the DocumentUrls lock there would add a global lock to every save and order it after
        // the content tree lock, the reverse of the order the rebuild uses. Every other caller takes the content tree
        // lock shared, which keeps the write from overlapping a save, and the DocumentUrls lock, which keeps it from
        // overlapping the rebuild, in the rebuild's order. An ambient scope says nothing about which locks are held,
        // so only the caller's word is trusted.
        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
        if (contentTreeWriteLockHeld is false)
        {
            scope.ReadLock(Constants.Locks.ContentTree);
            scope.WriteLock(Constants.Locks.DocumentUrls);
        }

        // Unlike the URL aliases, every save is written: the draft segments can change with any draft edit, as a
        // segment provider may read any property. Saving rows that have not changed only reads them.
        var toSave = new List<PublishedDocumentUrlSegment>();
        CollectUrlSegments(document, await GetLanguageDictionaryAsync(), toSave, scopeContext: null);
        PersistUrlSegments(document.Key.Yield(), toSave);

        scope.Complete();
    }

    private async Task<Dictionary<string, ILanguage>> GetLanguageDictionaryAsync()
    {
        IEnumerable<ILanguage> languages = (await _languageService.GetAllAsync()).ToArray();

        // Update culture-to-languageId map with any new languages created after InitAsync.
        PopulateCultureToLanguageIdMap(languages);

        return languages.ToDictionary(x => x.IsoCode);
    }

    /// <summary>
    /// Computes the URL segment rows of a document, adding them to <paramref name="toSave"/>, and, when a scope
    /// context is given, updates the in-memory cache to match when that scope completes.
    /// </summary>
    private void CollectUrlSegments(
        IContent document,
        IDictionary<string, ILanguage> languageDictionary,
        List<PublishedDocumentUrlSegment> toSave,
        IScopeContext? scopeContext)
    {
        if (_logger.IsEnabled(LogLevel.Trace))
        {
            _logger.LogTrace("Rebuilding urls for document with key {DocumentKey}", document.Key);
        }

        if (document.ContentType.VariesByCulture())
        {
            // Variant content: process per language.
            foreach ((string culture, ILanguage language) in languageDictionary)
            {
                HandleCaching(scopeContext, document, culture, language.Id, toSave);
            }

            return;
        }

        // Invariant content: check if segments are identical across all cultures.
        // In most case we expect them to be, but it's possible custom IUrlSegmentProvider implementations may return
        // different segments for different cultures.
        // If invariant segments are identical, we store once with NULL languageId.
        // If they differ, we store per-language (like variant content) to ensure we correctly reflect what the URL provider
        // has reported.
        if (ShouldStoreNullLanguageIdForInvariantDocument(document, languageDictionary))
        {
            // All segments identical (or single language): store once with NULL languageId.
            HandleCaching(scopeContext, document, null, null, toSave);
        }
        else
        {
            // Segments differ by culture: store per-language (like variant content).
            foreach ((string culture, ILanguage language) in languageDictionary)
            {
                HandleCaching(scopeContext, document, culture, language.Id, toSave);
            }
        }
    }

    /// <summary>
    /// Replaces the persisted URL segment rows of the given documents with <paramref name="toSave"/>, removing all rows
    /// of a document that has none left.
    /// </summary>
    private void PersistUrlSegments(IEnumerable<Guid> documentKeys, List<PublishedDocumentUrlSegment> toSave)
    {
        if (toSave.Count > 0)
        {
            _documentUrlRepository.Save(toSave);
        }

        var keysWithRows = toSave.Select(x => x.DocumentKey).ToHashSet();
        Guid[] keysWithoutRows = documentKeys.Where(x => keysWithRows.Contains(x) is false).Distinct().ToArray();
        if (keysWithoutRows.Length > 0)
        {
            _documentUrlRepository.DeleteByDocumentKey(keysWithoutRows);
        }
    }

    private void PopulateCultureToLanguageIdMap(IEnumerable<ILanguage> languages)
    {
        foreach (ILanguage language in languages)
        {
            _cultureToLanguageIdMap[language.IsoCode] = language.Id;
        }
    }

    /// <summary>
    /// Determines if invariant content should use NULL languageId storage.
    /// Returns true if URL segments are identical across all cultures.
    /// </summary>
    /// <remarks>
    /// Custom <see cref="IUrlSegmentProvider"/> implementations may return different segments for different cultures,
    /// even for invariant content. This method detects that case and returns false to ensure correct storage.
    /// </remarks>
    private bool ShouldStoreNullLanguageIdForInvariantDocument(IContent document, IDictionary<string, ILanguage> languageDictionary)
    {
        if (languageDictionary.Count <= 1)
        {
            return true; // 0 or 1 language = use NULL (no comparison needed).
        }

        // Check published segment consistency (if document is published).
        if (IsPublished(document) && document.Trashed is false)
        {
            if (AreSegmentsIdenticalForAllCultures(document, languageDictionary, published: true) is false)
            {
                return false;
            }
        }

        // Check draft segment consistency.
        if (document.Trashed is false)
        {
            if (AreSegmentsIdenticalForAllCultures(document, languageDictionary, published: false) is false)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if URL segments are identical across all cultures for the given document.
    /// </summary>
    private bool AreSegmentsIdenticalForAllCultures(
        IContent document,
        IDictionary<string, ILanguage> languageDictionary,
        bool published)
    {
        string[]? firstSegments = null;

        foreach ((string culture, _) in languageDictionary)
        {
            var segments = document.GetUrlSegments(_shortStringHelper, _urlSegmentProviderCollection, culture, published).ToArray();

            if (firstSegments is null)
            {
                firstSegments = segments;
            }
            else if (AreSegmentArraysEqual(firstSegments, segments) is false)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Compares two segment arrays for equality.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool AreSegmentArraysEqual(string[] first, string[] second)
    {
        if (first.Length != second.Length)
        {
            return false;
        }

        for (var i = 0; i < first.Length; i++)
        {
            if (string.Equals(first[i], second[i], StringComparison.Ordinal) is false)
            {
                return false;
            }
        }

        return true;
    }

    private void HandleCaching(IScopeContext? scopeContext, IContent document, string? culture, int? languageId, List<PublishedDocumentUrlSegment> toSave)
    {
        foreach ((UrlCacheKey cacheKey, UrlSegmentCache? cache, bool shouldCache) in GenerateCacheEntries(document, culture, languageId))
        {
            if (shouldCache is false || cache is null)
            {
                if (scopeContext is not null)
                {
                    RemoveFromCache(scopeContext, cacheKey.DocumentKey, cacheKey.LanguageId, cacheKey.IsDraft);
                }
            }
            else
            {
                toSave.AddRange(ConvertToPersistedModel(cacheKey, cache));
                if (scopeContext is not null)
                {
                    UpdateCache(scopeContext, cacheKey, cache);
                }
            }
        }
    }

    private IEnumerable<(UrlCacheKey CacheKey, UrlSegmentCache? Cache, bool ShouldCache)> GenerateCacheEntries(IContent document, string? culture, int? languageId)
    {
        // Published version
        if (document.Trashed is false
            && (IsInvariantAndPublished(document) || IsVariantAndPublishedForCulture(document, culture)))
        {
            string[] publishedUrlSegments = document.GetUrlSegments(_shortStringHelper, _urlSegmentProviderCollection, culture).ToArray();
            if (publishedUrlSegments.Length == 0)
            {
                _logger.LogWarning("No published URL segments found for document {DocumentKey} in culture {Culture}", document.Key, culture ?? "{null}");
            }
            else
            {
                var cacheKey = new UrlCacheKey(document.Key, languageId, isDraft: false);
                var cache = new UrlSegmentCache
                {
                    PrimarySegment = publishedUrlSegments[0],
                    AlternateSegments = publishedUrlSegments.Length > 1 ? publishedUrlSegments[1..] : null
                };
                yield return (cacheKey, cache, true);
            }
        }
        else
        {
            var cacheKey = new UrlCacheKey(document.Key, languageId, isDraft: false);
            yield return (cacheKey, null, false);
        }

        // Draft version
        string[] draftUrlSegments = document.GetUrlSegments(_shortStringHelper, _urlSegmentProviderCollection, culture, false).ToArray();

        if (draftUrlSegments.Length == 0)
        {
            // Log at debug level because this is expected when a document is not published in a given language.
            _logger.LogDebug("No draft URL segments found for document {DocumentKey} in culture {Culture}", document.Key, culture ?? "{null}");
        }
        else
        {
            var cacheKey = new UrlCacheKey(document.Key, languageId, isDraft: true);
            var cache = new UrlSegmentCache
            {
                PrimarySegment = draftUrlSegments[0],
                AlternateSegments = draftUrlSegments.Length > 1 ? draftUrlSegments[1..] : null
            };
            yield return (cacheKey, cache, document.Trashed is false);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsInvariantAndPublished(IContent document)
        => document.ContentType.VariesByCulture() is false  // Is Invariant
           && IsPublished(document);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsVariantAndPublishedForCulture(IContent document, string? culture) =>
        document.PublishedState != PublishedState.Unpublishing
        && (document.PublishCultureInfos?.Values.Any(x => x.Culture == culture) ?? false);

    /// <summary>
    /// Gets whether a document is published, including a publish or unpublish that is being persisted.
    /// </summary>
    /// <remarks>
    /// The segments are persisted inside the transaction that persists the document, before the document's
    /// <see cref="IContent.Published"/> flag is updated to reflect the publish or unpublish being persisted.
    /// </remarks>
    private static bool IsPublished(IContent document) => document.PublishedState switch
    {
        PublishedState.Publishing => true,
        PublishedState.Unpublishing => false,
        _ => document.Published,
    };

    private static IEnumerable<PublishedDocumentUrlSegment> ConvertToPersistedModel(UrlCacheKey cacheKey, UrlSegmentCache cache)
    {
        // Primary segment
        yield return new PublishedDocumentUrlSegment
        {
            DocumentKey = cacheKey.DocumentKey,
            NullableLanguageId = cacheKey.LanguageId,
            UrlSegment = cache.PrimarySegment,
            IsDraft = cacheKey.IsDraft,
            IsPrimary = true,
        };

        // Alternate segments
        if (cache.AlternateSegments is not null)
        {
            foreach (var segment in cache.AlternateSegments)
            {
                yield return new PublishedDocumentUrlSegment
                {
                    DocumentKey = cacheKey.DocumentKey,
                    NullableLanguageId = cacheKey.LanguageId,
                    UrlSegment = segment,
                    IsDraft = cacheKey.IsDraft,
                    IsPrimary = false,
                };
            }
        }
    }

    /// <inheritdoc/>
    public async Task DeleteUrlsFromCacheAsync(IEnumerable<Guid> documentKeysEnumerable)
    {
        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();

        IEnumerable<ILanguage> languages = await _languageService.GetAllAsync();

        IEnumerable<Guid> documentKeys = documentKeysEnumerable as Guid[] ?? documentKeysEnumerable.ToArray();

        foreach (Guid documentKey in documentKeys)
        {
            // Remove invariant entries (NULL languageId)
            RemoveFromCache(_coreScopeProvider.Context!, documentKey, null, true);
            RemoveFromCache(_coreScopeProvider.Context!, documentKey, null, false);

            // Remove language-specific entries
            foreach (ILanguage language in languages)
            {
                RemoveFromCache(_coreScopeProvider.Context!, documentKey, language.Id, true);
                RemoveFromCache(_coreScopeProvider.Context!, documentKey, language.Id, false);
            }
        }

        scope.Complete();
    }

    /// <inheritdoc/>
    public Guid? GetDocumentKeyByUri(Uri uri, bool isDraft)
    {
        IEnumerable<Domain> domains = _domainCacheService.GetAll(false);
        DomainAndUri? domain = DomainUtilities.SelectDomain(domains, uri, defaultCulture: _defaultCultureAccessor.DefaultCulture);

        string route;
        if (domain is not null)
        {
            route = domain.ContentId + DomainUtilities.PathRelativeToDomain(domain.Uri, uri.GetAbsolutePathDecoded());
        }
        else
        {
            // If we have configured strict domain matching, and a domain has not been found for the request configured on an ancestor node,
            // do not route the content by URL.
            if (_webRoutingSettings.UseStrictDomainMatching)
            {
                return null;
            }

            // Default behaviour if strict domain matching is not enabled will be to route under the to the first root node found.
            route = uri.GetAbsolutePathDecoded();
        }

        return GetDocumentKeyByRoute(
            domain is null ? route : route[domain.ContentId.ToString().Length..],
            domain?.Culture,
            domain?.ContentId,
            isDraft);
    }

    /// <inheritdoc/>
    public Guid? GetDocumentKeyByRoute(string route, string? culture, int? documentStartNodeId, bool isDraft)
    {
        var urlSegments = route.Split(Constants.CharArrays.ForwardSlash, StringSplitOptions.RemoveEmptyEntries);

        // We need to translate legacy int ids to guid keys.
        Guid? runnerKey = GetStartNodeKey(documentStartNodeId);
        var hideTopLevelNodeFromPath = _globalSettings.HideTopLevelNodeFromPath;

        culture ??= _defaultCultureAccessor.DefaultCulture;

        if (!_globalSettings.ForceCombineUrlPathLeftToRight
            && CultureInfo.GetCultureInfo(culture).TextInfo.IsRightToLeft)
        {
            urlSegments = urlSegments.Reverse().ToArray();
        }

        // If a domain is assigned to this route, we need to follow the url segments
        if (runnerKey.HasValue)
        {
            // if the domain node is unpublished, we need to return null.
            if (isDraft is false && IsContentPublished(runnerKey.Value, culture) is false)
            {
                return null;
            }

            // If there is no url segments it means the domain root has been requested
            if (urlSegments.Length == 0)
            {
                return runnerKey.Value;
            }

            // Otherwise we have to find the child with that segment anc follow that
            foreach (var urlSegment in urlSegments)
            {
                // Get the children of the runnerKey and find the child (if any) with the correct url segment
                IEnumerable<Guid> childKeys = GetChildKeys(runnerKey.Value);

                runnerKey = GetChildWithUrlSegment(childKeys, urlSegment, culture, isDraft);


                if (runnerKey is null)
                {
                    break;
                }

                // If part of the path is unpublished, we need to break
                if (isDraft is false && IsContentPublished(runnerKey.Value, culture) is false)
                {
                    return null;
                }
            }

            return runnerKey;
        }

        // If there is no parts, it means it is a root (and no assigned domain)
        if (urlSegments.Length == 0)
        {
            // // if we do not hide the top level and no domain was found, it mean there is no content.
            // // TODO we can remove this to keep consistency with the old routing, but it seems incorrect to allow that.
            // if (hideTopLevelNodeFromPath is false)
            // {
            //     return null;
            // }

            return GetTopMostRootKey(isDraft, culture);
        }

        // Special case for all top level nodes except the first (that will have /)
        if (runnerKey is null && urlSegments.Length == 1 && hideTopLevelNodeFromPath is true)
        {
            IEnumerable<Guid> rootKeys = GetKeysInRoot(false, isDraft, culture);
            Guid? rootKeyWithUrlSegment = GetChildWithUrlSegment(rootKeys, urlSegments.First(), culture, isDraft);

            if (rootKeyWithUrlSegment is not null)
            {
                return rootKeyWithUrlSegment;
            }
        }

        // Otherwise we have to find the root items (or child of the roots when hideTopLevelNodeFromPath is true) and follow the url segments in them to get to correct document key
        for (var index = 0; index < urlSegments.Length; index++)
        {
            var urlSegment = urlSegments[index];
            IEnumerable<Guid> runnerKeys;
            if (index == 0)
            {
                runnerKeys = GetKeysInRoot(hideTopLevelNodeFromPath, isDraft, culture);
            }
            else
            {
                if (runnerKey is null)
                {
                    break;
                }

                runnerKeys = GetChildKeys(runnerKey.Value);
            }

            runnerKey = GetChildWithUrlSegment(runnerKeys, urlSegment, culture, isDraft);
        }

        if (isDraft is false && runnerKey.HasValue && IsContentPublished(runnerKey.Value, culture) is false)
        {
            return null;
        }

        return runnerKey;
    }

    private Guid? GetStartNodeKey(int? documentStartNodeId)
    {
        if (documentStartNodeId is null)
        {
            return null;
        }

        Attempt<Guid> attempt = _idKeyMap.GetKeyForId(documentStartNodeId.Value, UmbracoObjectTypes.Document);
        return attempt.Success ? attempt.Result : null;
    }

    private bool IsContentPublished(Guid contentKey, string culture) => _publishStatusQueryService.IsDocumentPublished(contentKey, culture);

    /// <summary>
    /// Gets the children based on the latest published version of the content. (No aware of things in this scope).
    /// </summary>
    /// <param name="documentKey">The key of the document to get children from.</param>
    /// <returns>The keys of all the children of the document.</returns>
    private IEnumerable<Guid> GetChildKeys(Guid documentKey)
    {
        if (_documentNavigationQueryService.TryGetChildrenKeys(documentKey, out IEnumerable<Guid> childrenKeys))
        {
            return childrenKeys;
        }

        return [];
    }

    private Guid? GetChildWithUrlSegment(IEnumerable<Guid> childKeys, string urlSegment, string culture, bool isDraft)
    {
        foreach (Guid childKey in childKeys)
        {
            IEnumerable<string> childUrlSegments = GetUrlSegments(childKey, culture, isDraft);

            if (childUrlSegments.Contains(urlSegment))
            {
                return childKey;
            }
        }

        return null;
    }

    private Guid? GetTopMostRootKey(bool isDraft, string culture) => GetRootKeys(isDraft, culture).Cast<Guid?>().FirstOrDefault();

    private IEnumerable<Guid> GetRootKeys(bool isDraft, string culture)
    {
        if (_documentNavigationQueryService.TryGetRootKeys(out IEnumerable<Guid> rootKeys))
        {
            foreach (Guid rootKey in rootKeys)
            {
                if (isDraft || IsContentPublished(rootKey, culture))
                {
                    yield return rootKey;
                }
            }
        }
    }

    private IEnumerable<Guid> GetKeysInRoot(bool considerFirstLevelAsRoot, bool isDraft, string culture)
    {
        if (_documentNavigationQueryService.TryGetRootKeys(out IEnumerable<Guid> rootKeysEnumerable) is false)
        {
            yield break;
        }

        IEnumerable<Guid> rootKeys = rootKeysEnumerable as Guid[] ?? rootKeysEnumerable.ToArray();

        if (considerFirstLevelAsRoot)
        {
            foreach (Guid rootKey in rootKeys)
            {
                if (isDraft is false && IsContentPublished(rootKey, culture) is false)
                {
                    continue;
                }

                IEnumerable<Guid> childKeys = GetChildKeys(rootKey);

                foreach (Guid childKey in childKeys)
                {
                    yield return childKey;
                }
            }
        }
        else
        {
            foreach (Guid rootKey in rootKeys)
            {
                yield return rootKey;
            }
        }
    }

    /// <inheritdoc/>
    public string GetLegacyRouteFormat(Guid documentKey, string? culture, bool isDraft)
    {
        Attempt<int> documentIdAttempt = _idKeyMap.GetIdForKey(documentKey, UmbracoObjectTypes.Document);

        if (documentIdAttempt.Success is false)
        {
            return Constants.Routing.Unroutable;
        }

        if (_documentNavigationQueryService.TryGetAncestorsOrSelfKeys(documentKey, out IEnumerable<Guid> ancestorsOrSelfKeys) is false)
        {
            return Constants.Routing.Unroutable;
        }

        if (isDraft is false)
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                if (_publishStatusQueryService.IsDocumentPublishedInAnyCulture(documentKey) is false
                    || _publishStatusQueryService.HasPublishedAncestorPath(documentKey) is false)
                {
                    return Constants.Routing.Unroutable;
                }
            }
            else
            {
                if (_publishStatusQueryService.IsDocumentPublished(documentKey, culture) is false
                    || _publishStatusQueryService.HasPublishedAncestorPath(documentKey, culture) is false)
                {
                    return Constants.Routing.Unroutable;
                }
            }
        }

        string cultureOrDefault = GetCultureOrDefault(culture);

        Guid[] ancestorsOrSelfKeysArray = ancestorsOrSelfKeys as Guid[] ?? ancestorsOrSelfKeys.ToArray();

        var urlSegments = new List<string>();

        Domain? foundDomain = null;

        foreach (Guid ancestorOrSelfKey in ancestorsOrSelfKeysArray)
        {
            Domain? domain = GetDomain(ancestorOrSelfKey, culture);
            if (domain is not null)
            {
                foundDomain = domain;
                break;
            }

            if (TryGetPrimaryUrlSegment(ancestorOrSelfKey, cultureOrDefault, isDraft, out string? segment))
            {
                urlSegments.Add(segment);
            }
            else
            {
                // There is no URL segment for this content key in the requested context.
                // Exit early since the legacy route cannot be resolved.
                return Constants.Routing.Unroutable;
            }
        }

        bool leftToRight = ArePathsLeftToRight(cultureOrDefault);
        if (leftToRight)
        {
            urlSegments.Reverse();
        }

        if (foundDomain is not null)
        {
            // We found a domain, and not to construct the route in the funny legacy way
            return foundDomain.ContentId + "/" + string.Join("/", urlSegments);
        }

        // Whether the content is under the topmost root only matters for a single URL segment (see HideTopLevel), so
        // skip looking the roots up for everything deeper.
        var isRootFirstItem = _globalSettings.HideTopLevelNodeFromPath
                              && urlSegments.Count == 1
                              && GetTopMostRootKey(isDraft, cultureOrDefault) == ancestorsOrSelfKeysArray.Last();
        return GetFullUrl(isRootFirstItem, urlSegments, null, leftToRight);
    }

    private Domain? GetDomain(Guid documentKey, string? culture)
    {
        Attempt<int> idAttempt = _idKeyMap.GetIdForKey(documentKey, UmbracoObjectTypes.Document);
        if (idAttempt.Success is false)
        {
            return null;
        }

        IEnumerable<Domain> domains = _domainCacheService.GetAssigned(idAttempt.Result, false);

        // If no culture is specified, we assume invariant and return the first domain.
        // This is also only used to later to specify the node id in the route, so it does not matter what culture it is.
        return GetDomainForCultureOrInvariant(domains, culture);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string GetCultureOrDefault(string? culture)
        => string.IsNullOrWhiteSpace(culture) is false
            ? culture
            : _defaultCultureAccessor.DefaultCulture;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ArePathsLeftToRight(string cultureOrDefault)
        => _globalSettings.ForceCombineUrlPathLeftToRight ||
            CultureInfo.GetCultureInfo(cultureOrDefault).TextInfo.IsRightToLeft is false;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Domain? GetDomainForCultureOrInvariant(IEnumerable<Domain> domains, string? culture)
        => string.IsNullOrEmpty(culture)
            ? domains.FirstOrDefault()
            : domains.FirstOrDefault(x => x.Culture?.Equals(culture, StringComparison.InvariantCultureIgnoreCase) ?? false);

    private string GetFullUrl(bool isRootFirstItem, List<string> segments, Domain? foundDomain, bool leftToRight)
    {
        ReadOnlySpan<string> urlSegments = CollectionsMarshal.AsSpan(segments);

        if (foundDomain is not null)
        {
            return foundDomain.Name.EnsureEndsWith("/") + string.Join('/', urlSegments);
        }

        var hideTopLevel = HideTopLevel(_globalSettings.HideTopLevelNodeFromPath, isRootFirstItem, urlSegments.Length);
        if (leftToRight)
        {
            return '/' + string.Join('/', hideTopLevel ? urlSegments[1..] : urlSegments);
        }

        return '/' + string.Join('/', hideTopLevel ? urlSegments[..^1] : urlSegments);
    }

    private static bool HideTopLevel(bool hideTopLevelNodeFromPath, bool isRootFirstItem, int urlSegmentCount)
    {
        if (hideTopLevelNodeFromPath is false)
        {
            return false;
        }

        if (isRootFirstItem is false && urlSegmentCount == 1)
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc/>
    public bool HasAny()
    {
        ThrowIfNotInitialized();
        return _documentUrlCache.IsEmpty is false;
    }

    private bool TryGetPrimaryUrlSegment(Guid documentKey, string culture, bool isDraft, [NotNullWhen(true)] out string? segment)
    {
        if (TryGetLanguageIdFromCulture(culture, out int languageId))
        {
            // Try culture-specific lookup first.
            if (_documentUrlCache.TryGetValue(CreateCacheKey(documentKey, languageId, isDraft), out UrlSegmentCache? cache))
            {
                segment = cache.PrimarySegment;
                return true;
            }
        }

        // Try invariant lookup (NULL languageId) - for invariant content that stores with NULL,
        // or when the culture couldn't be resolved to a language ID (e.g. empty string for invariant content).
        if (_documentUrlCache.TryGetValue(CreateCacheKey(documentKey, null, isDraft), out UrlSegmentCache? invariantCache))
        {
            segment = invariantCache.PrimarySegment;
            return true;
        }

        segment = null;
        return false;
    }
}
