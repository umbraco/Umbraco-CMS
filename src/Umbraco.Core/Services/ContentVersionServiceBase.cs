using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Core.Services.Pagination;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

internal abstract class ContentVersionServiceBase<TContent>
    where TContent : class, IPublishableContentBase
{
    private const int CandidatesPerBatch = 500;
    private const int ItemsPerBatch = 50;

    private readonly IAuditService _auditService;
    private readonly IContentVersionCleanupPolicy _contentVersionCleanupPolicy;
    private readonly IContentVersionRepository _contentVersionRepository;
    private readonly IEventMessagesFactory _eventMessagesFactory;
    private readonly ILanguageRepository _languageRepository;
    private readonly IEntityService _entityService;
    private readonly IPublishableContentService<TContent> _contentService;
    private readonly IUserIdKeyResolver _userIdKeyResolver;
    private readonly ILogger<ContentVersionServiceBase<TContent>> _logger;
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;
    private readonly ICoreScopeProvider _scopeProvider;
    private readonly IKeyValueService _keyValueService;

    protected abstract UmbracoObjectTypes ItemObjectType { get; }

    private string CleanupCursorKey => $"Umbraco.Core.ContentVersionCleanup.{ItemObjectType}.LastContentId";

    public ContentVersionServiceBase(
        ILogger<ContentVersionServiceBase<TContent>> logger,
        IContentVersionRepository contentVersionRepository,
        IContentVersionCleanupPolicy contentVersionCleanupPolicy,
        ICoreScopeProvider scopeProvider,
        IEventMessagesFactory eventMessagesFactory,
        IAuditService auditService,
        ILanguageRepository languageRepository,
        IEntityService entityService,
        IPublishableContentService<TContent> contentService,
        IUserIdKeyResolver userIdKeyResolver,
        IOptionsMonitor<ContentSettings> contentSettings,
        IKeyValueService keyValueService)
    {
        _logger = logger;
        _contentVersionRepository = contentVersionRepository;
        _contentVersionCleanupPolicy = contentVersionCleanupPolicy;
        _scopeProvider = scopeProvider;
        _eventMessagesFactory = eventMessagesFactory;
        _auditService = auditService;
        _languageRepository = languageRepository;
        _entityService = entityService;
        _contentService = contentService;
        _userIdKeyResolver = userIdKeyResolver;
        _contentSettings = contentSettings;
        _keyValueService = keyValueService;
    }

    protected abstract DeletingVersionsNotification<TContent> DeletingVersionsNotification(int id, EventMessages messages, int specificVersion);

    protected abstract DeletedVersionsNotification<TContent> DeletedVersionsNotification(int id, EventMessages messages, int specificVersion);

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionMeta> PerformContentVersionCleanup(DateTime asAtDate) =>

        // Media - ignored
        // Members - ignored
        CleanupItemVersions(asAtDate);

    /// <inheritdoc cref="IContentVersionService.PerformIncrementalContentVersionCleanup" />
    public IReadOnlyCollection<ContentVersionMeta> PerformIncrementalContentVersionCleanup(DateTime sinceDate, DateTime asAtDate)
        => _contentVersionCleanupPolicy.GetIncrementalCleanupFilters(sinceDate, asAtDate) is IReadOnlyCollection<ContentVersionCleanupFilter> filters
            ? CleanupItemVersions(asAtDate, filters)
            : CleanupItemVersions(asAtDate);

    public ContentVersionMeta? Get(int versionId)
    {
        using (ICoreScope scope = _scopeProvider.CreateCoreScope(autoComplete: true))
        {
            scope.ReadLock(Constants.Locks.ContentTree);
            return _contentVersionRepository.Get(versionId);
        }
    }

    public Task<Attempt<PagedModel<ContentVersionMeta>?, ContentVersionOperationStatus>> GetPagedContentVersionsAsync(Guid contentId, string? culture, int skip, int take)
    {
        IEntitySlim? entity = _entityService.Get(contentId, ItemObjectType);
        if (entity is null)
        {
            return Task.FromResult(Attempt<PagedModel<ContentVersionMeta>?, ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.ContentNotFound));
        }

        if (PaginationConverter.ConvertSkipTakeToPaging(skip, take, out var pageNumber, out var pageSize) == false)
        {
            return Task.FromResult(Attempt<PagedModel<ContentVersionMeta>?, ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.InvalidSkipTake));
        }

        IEnumerable<ContentVersionMeta> versions =
            HandleGetPagedContentVersions(
                entity.Id,
                pageNumber,
                pageSize,
                out var total,
                culture);

        return Task.FromResult(Attempt<PagedModel<ContentVersionMeta>?, ContentVersionOperationStatus>.Succeed(
            ContentVersionOperationStatus.Success, new PagedModel<ContentVersionMeta>(total, versions)));
    }

    public Task<Attempt<TContent?, ContentVersionOperationStatus>> GetAsync(Guid versionId)
    {
        TContent? version = _contentService.GetVersion(versionId.ToInt());
        if (version is null)
        {
            return Task.FromResult(Attempt<TContent?, ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.NotFound));
        }

        return Task.FromResult(Attempt<TContent?, ContentVersionOperationStatus>.Succeed(ContentVersionOperationStatus.Success, version));
    }

    public async Task<Attempt<ContentVersionOperationStatus>> SetPreventCleanupAsync(Guid versionId, bool preventCleanup, Guid userKey)
    {
        ContentVersionMeta? version = Get(versionId.ToInt());
        if (version is null)
        {
            return Attempt<ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.NotFound);
        }

        HandleSetPreventCleanup(version.VersionId, preventCleanup, await _userIdKeyResolver.GetAsync(userKey));

        return Attempt<ContentVersionOperationStatus>.Succeed(ContentVersionOperationStatus.Success);
    }

    public async Task<Attempt<ContentVersionOperationStatus>> RollBackAsync(Guid versionId, string? culture, Guid userKey)
    {
        ContentVersionMeta? version = Get(versionId.ToInt());
        if (version is null)
        {
            return Attempt<ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.NotFound);
        }

        TContent? content = _contentService.GetVersion(version.VersionId);
        if (content is null)
        {
            return Attempt<ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.ContentNotFound);
        }

        // A culture can only be rolled back for content that varies by culture.
        if (culture is not null && content.ContentType.VariesByCulture() is false)
        {
            return Attempt<ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.InvalidCulture);
        }

        OperationResult rollBackResult = _contentService.Rollback(
            version.ContentId,
            version.VersionId,
            culture ?? "*",
            await _userIdKeyResolver.GetAsync(userKey));

        if (rollBackResult.Success)
        {
            return Attempt<ContentVersionOperationStatus>.Succeed(ContentVersionOperationStatus.Success);
        }

        switch (rollBackResult.Result)
        {
            case OperationResultType.Failed:
            case OperationResultType.FailedCannot:
            case OperationResultType.FailedExceptionThrown:
            case OperationResultType.NoOperation:
            default:
                return Attempt<ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.RollBackFailed);
            case OperationResultType.FailedCancelledByEvent:
                return Attempt<ContentVersionOperationStatus>.Fail(ContentVersionOperationStatus.RollBackCanceled);
        }
    }

    private IEnumerable<ContentVersionMeta> HandleGetPagedContentVersions(
        int contentId,
        long pageIndex,
        int pageSize,
        out long totalRecords,
        string? culture = null)
    {
        using (ICoreScope scope = _scopeProvider.CreateCoreScope(autoComplete: true))
        {
            var languageId = _languageRepository.GetIdByIsoCode(culture, true);
            scope.ReadLock(Constants.Locks.ContentTree);
            return _contentVersionRepository.GetPagedItemsByContentId(contentId, pageIndex, pageSize, out totalRecords, languageId);
        }
    }

    private void HandleSetPreventCleanup(int versionId, bool preventCleanup, int userId)
    {
        using (ICoreScope scope = _scopeProvider.CreateCoreScope())
        {
            scope.WriteLock(Constants.Locks.ContentTree);
            _contentVersionRepository.SetPreventCleanup(versionId, preventCleanup);

            ContentVersionMeta? version = _contentVersionRepository.Get(versionId);

            if (version is null)
            {
                scope.Complete();
                return;
            }

            AuditType auditType = preventCleanup
                ? AuditType.ContentVersionPreventCleanup
                : AuditType.ContentVersionEnableCleanup;

            var message = $"set preventCleanup = '{preventCleanup}' for version '{versionId}'";

            Audit(auditType, userId, version.ContentId, message, $"{version.VersionDate}");
            scope.Complete();
        }
    }

    private IReadOnlyCollection<ContentVersionMeta> CleanupItemVersions(DateTime asAtDate)
    {
        int? maxToDelete = GetMaxVersionsToDelete();
        DateTime cutoff = _contentVersionCleanupPolicy.GetCandidateCutoff(asAtDate);
        var afterContentId = int.TryParse(_keyValueService.GetValue(CleanupCursorKey), NumberStyles.None, CultureInfo.InvariantCulture, out var cursor) ? cursor : 0;
        var canWrapAround = afterContentId > 0;
        var lastItemId = int.MaxValue;
        var startedAfterContentId = afterContentId;
        var deleted = new List<ContentVersionMeta>();

        while (maxToDelete is null || deleted.Count < maxToDelete)
        {
            IReadOnlyCollection<ContentVersionCleanupCandidate> candidates =
                GetCandidates(() => _contentVersionRepository.GetCleanupCandidates(afterContentId, cutoff, CandidatesPerBatch));

            if (candidates.Count == 0)
            {
                afterContentId = 0;
                if (canWrapAround)
                {
                    canWrapAround = false;
                    lastItemId = startedAfterContentId;
                    continue;
                }

                break;
            }

            ContentVersionCleanupCandidate[] remaining = candidates.Where(x => x.ContentId <= lastItemId).ToArray();
            afterContentId = CleanupCandidates(asAtDate, remaining, maxToDelete, deleted) ?? afterContentId;

            if (remaining.Length < candidates.Count && (remaining.Length == 0 || afterContentId == remaining.Max(x => x.ContentId)))
            {
                afterContentId = 0;
                break;
            }
        }

        _keyValueService.SetValue(CleanupCursorKey, afterContentId.ToString(CultureInfo.InvariantCulture));

        ReportCleanup(deleted, maxToDelete);
        return deleted;
    }

    private IReadOnlyCollection<ContentVersionMeta> CleanupItemVersions(DateTime asAtDate, IReadOnlyCollection<ContentVersionCleanupFilter> filters)
    {
        int? maxToDelete = GetMaxVersionsToDelete();
        var deleted = new List<ContentVersionMeta>();

        foreach (ContentVersionCleanupFilter filter in filters)
        {
            var afterContentId = 0;
            while (maxToDelete is null || deleted.Count < maxToDelete)
            {
                IReadOnlyCollection<ContentVersionCleanupCandidate> candidates =
                    GetCandidates(() => _contentVersionRepository.GetCleanupCandidates(afterContentId, filter, CandidatesPerBatch));

                if (CleanupCandidates(asAtDate, candidates, maxToDelete, deleted) is not int lastContentId)
                {
                    break;
                }

                afterContentId = lastContentId;
            }
        }

        ReportCleanup(deleted, maxToDelete);
        return deleted;
    }

    private int? GetMaxVersionsToDelete()
        => _contentSettings.CurrentValue.ContentVersionCleanupPolicy.MaxVersionsToDeletePerRun is > 0 and var max ? max : null;

    private IReadOnlyCollection<ContentVersionCleanupCandidate> GetCandidates(Func<IReadOnlyCollection<ContentVersionCleanupCandidate>> getCandidates)
    {
        using ICoreScope scope = _scopeProvider.CreateCoreScope(autoComplete: true);
        return getCandidates();
    }

    private IReadOnlyCollection<ContentVersionMeta> GetVersions(IReadOnlyCollection<ContentVersionCleanupCandidate> candidates)
    {
        using ICoreScope scope = _scopeProvider.CreateCoreScope(autoComplete: true);
        return _contentVersionRepository.GetVersionsForCleanup(candidates.Select(x => x.ContentId).ToArray());
    }

    /// <summary>
    ///     Deletes the versions of the candidates that the policy selects and adds them to <paramref name="deleted" />, stopping
    ///     after the item that reaches the maximum. Versions are loaded for a limited number of items at a time.
    /// </summary>
    /// <returns>The id of the last processed item, or <c>null</c> when there are no candidates.</returns>
    private int? CleanupCandidates(
        DateTime asAtDate,
        IReadOnlyCollection<ContentVersionCleanupCandidate> candidates,
        int? maxToDelete,
        List<ContentVersionMeta> deleted)
    {
        if (candidates.Count == 0)
        {
            return null;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Discovered {Count} candidate(s) for ContentVersion cleanup", candidates.Count);
        }

        int? lastContentId = null;
        var toDelete = new List<ContentVersionMeta>();
        bool ReachedMaximum() => maxToDelete.HasValue && toDelete.Count > 0 && deleted.Count + toDelete.Count >= maxToDelete;

        foreach (ContentVersionCleanupCandidate[] items in candidates.OrderBy(x => x.ContentId).Chunk(ItemsPerBatch).TakeWhile(_ => !ReachedMaximum()))
        {
            ILookup<int, ContentVersionMeta> toDeleteByItem = _contentVersionCleanupPolicy.SelectVersionsToDelete(asAtDate, GetVersions(items))
                .Where(x => x is { CurrentDraftVersion: false, CurrentPublishedVersion: false, PreventCleanup: false })
                .ToLookup(x => x.ContentId);

            foreach (ContentVersionCleanupCandidate item in items.TakeWhile(_ => !ReachedMaximum()))
            {
                toDelete.AddRange(toDeleteByItem[item.ContentId]);
                lastContentId = item.ContentId;
            }
        }

        // Deleted together, because deleting in small batches is slower.
        deleted.AddRange(DeleteWithNotifications(toDelete));
        return lastContentId;
    }

    private void ReportCleanup(List<ContentVersionMeta> deleted, int? maxToDelete)
    {
        if (deleted.Count == 0)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("No remaining ContentVersions for cleanup");
            }

            return;
        }

        if (maxToDelete.HasValue && deleted.Count >= maxToDelete)
        {
            _logger.LogInformation(
                "Reached per-run cap of {MaxVersionsToDeletePerRun}. Remaining versions will be cleaned up in subsequent runs.",
                maxToDelete);
        }

        using (ICoreScope scope = _scopeProvider.CreateCoreScope())
        {
#pragma warning disable CS0618 // Type or member is obsolete
            Audit(AuditType.Delete, Constants.Security.SuperUserId, -1, $"Removed {deleted.Count} ContentVersion(s) according to cleanup policy");
#pragma warning restore CS0618 // Type or member is obsolete

            scope.Complete();
        }
    }

    private List<ContentVersionMeta> DeleteWithNotifications(IReadOnlyCollection<ContentVersionMeta> versions)
    {
        if (versions.Count == 0)
        {
            return [];
        }

        var versionsToDelete = new List<ContentVersionMeta>(versions.Count);

        // Multiple scopes are used intentionally so that locks are not held for the entire duration.
        // This allows other database connections to acquire locks between batches, keeping the backoffice responsive during
        // large cleanup operations.
        using (ICoreScope scope = _scopeProvider.CreateCoreScope())
        {
            foreach (ContentVersionMeta version in versions)
            {
                EventMessages messages = _eventMessagesFactory.Get();

#pragma warning disable CS0618 // Type or member is obsolete
                if (scope.Notifications.PublishCancelable(DeletingVersionsNotification(version.ContentId, messages, version.VersionId)))
#pragma warning restore CS0618 // Type or member is obsolete
                {
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug("Delete cancelled for ContentVersion [{VersionId}]", version.VersionId);
                    }

                    continue;
                }

                versionsToDelete.Add(version);
            }

            scope.Complete();
        }

        if (versionsToDelete.Count == 0)
        {
            return versionsToDelete;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Removing {Count} ContentVersion(s)", versionsToDelete.Count);
        }

        // Deleting in ID order keeps the rows of each group close together in storage, which makes the deletes faster.
        foreach (IEnumerable<ContentVersionMeta> group in versionsToDelete.OrderBy(x => x.VersionId).InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            using (ICoreScope scope = _scopeProvider.CreateCoreScope())
            {
                scope.WriteLock(Constants.Locks.ContentTree);
                var groupEnumerated = group.ToList();
                _contentVersionRepository.DeleteVersions(groupEnumerated.Select(x => x.VersionId));

                foreach (ContentVersionMeta version in groupEnumerated)
                {
                    EventMessages messages = _eventMessagesFactory.Get();

                    scope.Notifications.Publish(DeletedVersionsNotification(version.ContentId, messages, version.VersionId));
                }

                scope.Complete();
            }
        }

        return versionsToDelete;
    }

    private void Audit(AuditType type, int userId, int objectId, string? message = null, string? parameters = null) =>
        AuditAsync(type, userId, objectId, message, parameters).GetAwaiter().GetResult();

    private async Task AuditAsync(AuditType type, int userId, int objectId, string? message = null, string? parameters = null)
    {
        Guid userKey = await _userIdKeyResolver.GetAsync(userId);

        await _auditService.AddAsync(
            type,
            userKey,
            objectId,
            ItemObjectType.GetName(),
            message,
            parameters);
    }
}
