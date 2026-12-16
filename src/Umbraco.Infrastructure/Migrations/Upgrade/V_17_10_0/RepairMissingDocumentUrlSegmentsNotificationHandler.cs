using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;

/// <summary>
/// Recomputes the URL segments of the documents that are missing URL segment rows, once, when
/// <see cref="RepairDocumentUrlSegmentsAndAliases"/> has requested it.
/// </summary>
/// <remarks>
/// Only documents with a missing row are recomputed, rather than every document as a full URL rebuild does. A row that
/// holds an outdated segment cannot be found this way, because only the segment providers can tell what the segment
/// should be; a full rebuild remains the way to correct those.
/// </remarks>
// TODO (V22): Remove, together with RepairDocumentUrlSegmentsAndAliases and its re-applications in later migration
// plans, once no supported upgrade path includes them.
internal sealed class RepairMissingDocumentUrlSegmentsNotificationHandler : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    /// <summary>
    /// The key of the flag that requests the repair: <see cref="bool.TrueString"/> while it is pending,
    /// <see cref="bool.FalseString"/> once it has run, and absent when it has never been requested.
    /// </summary>
    internal const string RepairRequestKey = "UmbracoUrlGenerationRepairMissing";

    private readonly IRuntimeState _runtimeState;
    private readonly IServerRoleAccessor _serverRoleAccessor;
    private readonly IKeyValueService _keyValueService;
    private readonly IScopeProvider _scopeProvider;
    private readonly IContentService _contentService;
    private readonly IDocumentUrlService _documentUrlService;
    private readonly DistributedCache _distributedCache;
    private readonly ILogger<RepairMissingDocumentUrlSegmentsNotificationHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RepairMissingDocumentUrlSegmentsNotificationHandler"/> class.
    /// </summary>
    /// <param name="runtimeState">The runtime state.</param>
    /// <param name="serverRoleAccessor">The server role accessor.</param>
    /// <param name="keyValueService">The key value service.</param>
    /// <param name="scopeProvider">The scope provider.</param>
    /// <param name="contentService">The content service.</param>
    /// <param name="documentUrlService">The document URL service.</param>
    /// <param name="distributedCache">The distributed cache.</param>
    /// <param name="logger">The logger.</param>
    public RepairMissingDocumentUrlSegmentsNotificationHandler(
        IRuntimeState runtimeState,
        IServerRoleAccessor serverRoleAccessor,
        IKeyValueService keyValueService,
        IScopeProvider scopeProvider,
        IContentService contentService,
        IDocumentUrlService documentUrlService,
        DistributedCache distributedCache,
        ILogger<RepairMissingDocumentUrlSegmentsNotificationHandler> logger)
    {
        _runtimeState = runtimeState;
        _serverRoleAccessor = serverRoleAccessor;
        _keyValueService = keyValueService;
        _scopeProvider = scopeProvider;
        _contentService = contentService;
        _documentUrlService = documentUrlService;
        _distributedCache = distributedCache;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        // A subscriber leaves the persisted URL segments to the publisher, as it does for the URL rebuild.
        if (_runtimeState.Level != RuntimeLevel.Run
            || _serverRoleAccessor.CurrentServerRole is ServerRole.Subscriber
            || await _keyValueService.GetValueAsync(RepairRequestKey) != bool.TrueString)
        {
            return;
        }

        // The repair is best effort, so a failure must not stop the application from starting.
        Guid[] documentKeys;
        try
        {
            using IScope scope = _scopeProvider.CreateScope(autoComplete: true);
            scope.ReadLock(Constants.Locks.ContentTree);
            documentKeys = scope.Database.Fetch<Guid>(BuildMissingUrlSegmentsQuery(scope.SqlContext)).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not find the documents with missing URL segment rows. The repair will be retried at the next start.");
            return;
        }

        // Each document is repaired in its own scope, so one that fails is not rolled back together with the others.
        var repaired = new List<IContent>();
        var failedCount = 0;
        foreach (Guid documentKey in documentKeys)
        {
            try
            {
                IContent? document = await RepairAsync(documentKey);
                if (document is not null)
                {
                    repaired.Add(document);
                }
            }
            catch (Exception ex)
            {
                failedCount++;
                _logger.LogError(
                    ex,
                    "Could not recompute the URL segments of document {DocumentKey}. Publish the document or rebuild the URLs to restore them.",
                    documentKey);
            }
        }

        await _keyValueService.SetValueAsync(RepairRequestKey, bool.FalseString);

        if (failedCount > 0)
        {
            _logger.LogWarning(
                "Recomputed the URL segments of {DocumentCount} documents with missing rows; {FailedCount} could not be recomputed.",
                repaired.Count,
                failedCount);
        }
        else if (repaired.Count > 0)
        {
            _logger.LogWarning("Recomputed the URL segments of {DocumentCount} documents with missing rows.", repaired.Count);
        }

        if (repaired.Count == 0)
        {
            return;
        }

        // Other servers may already have loaded their URL segment cache from the rows as they were before the repair.
        _distributedCache.RefreshContentCache(repaired.Select(x => new TreeChange<IContent>(x, TreeChangeTypes.RefreshNode)));
    }

    private async Task<IContent?> RepairAsync(Guid documentKey)
    {
        await using IScope scope = _scopeProvider.CreateScope();
        scope.ReadLock(Constants.Locks.ContentTree);

        IContent? document = await _contentService.GetByIdAsync(documentKey, CancellationToken.None);
        if (document is not null)
        {
            await _documentUrlService.CreateOrUpdateUrlSegmentsAsync([document]);
        }

        scope.Complete();
        return document;
    }

    /// <summary>
    /// Builds the query for the keys of the documents that are missing URL segment rows they should have.
    /// </summary>
    /// <remarks>
    /// Selects documents that are not trashed and have no draft row, invariant documents that are published without a
    /// published row, and culture variant documents with a culture that has no draft row for its language although it
    /// has a name, or no published row for its language although it is published. A culture variant document's rows are per language, so one with a row without a language is selected
    /// too. The result may include documents whose segments turn out to be complete once computed, but must not leave
    /// out a document with a missing row.
    /// </remarks>
    internal static Sql<ISqlContext> BuildMissingUrlSegmentsQuery(ISqlContext sqlContext)
    {
        ISqlSyntaxProvider syntax = sqlContext.SqlSyntax;
        string Table(string name) => syntax.GetQuotedTableName(name);
        string Column(string name) => syntax.GetQuotedColumnName(name);
        var falseValue = syntax.ConvertIntegerToBoolean(0);
        var trueValue = syntax.ConvertIntegerToBoolean(1);

        var nodeKey = $"n.{Column(NodeDto.KeyColumnName)}";
        var urlRows = $"SELECT 1 FROM {Table(DocumentUrlDto.TableName)} u WHERE u.{Column(DocumentUrlDto.UniqueIdColumnName)} = {nodeKey}";
        var publishedUrlRows = $"{urlRows} AND u.{Column(DocumentUrlDto.IsDraftColumnName)} = {falseValue}";
        var draftUrlRows = $"{urlRows} AND u.{Column(DocumentUrlDto.IsDraftColumnName)} = {trueValue}";
        var cultureLanguage = $"u.{Column(DocumentUrlDto.LanguageIdColumnName)} = v.{Column("languageId")}";

        return sqlContext.Sql(
            $"""
             SELECT {nodeKey}
             FROM {Table(NodeDto.TableName)} n
             INNER JOIN {Table(DocumentDto.TableName)} d ON d.{Column(IPublishableContentDto<DocumentVersionDto>.Columns.NodeId)} = n.{Column(NodeDto.IdColumnName)}
             INNER JOIN {Table(ContentDto.TableName)} c ON c.{Column(ContentDto.PrimaryKeyColumnName)} = n.{Column(NodeDto.IdColumnName)}
             INNER JOIN {Table(ContentTypeDto.TableName)} ct ON ct.{Column(ContentTypeDto.NodeIdColumnName)} = c.{Column(ContentDto.ContentTypeIdColumnName)}
             WHERE n.{Column(NodeDto.NodeObjectTypeColumnName)} = @0
             AND n.{Column(NodeDto.TrashedColumnName)} = {falseValue}
             AND (
                 NOT EXISTS ({draftUrlRows})
                 OR ((ct.{Column(ContentTypeDto.VariationsColumnName)} & @1) = 0
                     AND d.{Column(IPublishableContentDto<DocumentVersionDto>.Columns.Published)} = {trueValue}
                     AND NOT EXISTS ({publishedUrlRows}))
                 OR ((ct.{Column(ContentTypeDto.VariationsColumnName)} & @1) <> 0
                     AND (EXISTS ({urlRows} AND u.{Column(DocumentUrlDto.LanguageIdColumnName)} IS NULL)
                          OR EXISTS (
                             SELECT 1 FROM {Table(DocumentCultureVariationDto.TableName)} v
                             WHERE v.{Column(Constants.DatabaseSchema.Columns.NodeIdName)} = n.{Column(NodeDto.IdColumnName)}
                             AND ((v.{Column("available")} = {trueValue} AND NOT EXISTS ({draftUrlRows} AND {cultureLanguage}))
                                  OR (v.{Column(ICultureVariationDto.Columns.Published)} = {trueValue}
                                      AND NOT EXISTS ({publishedUrlRows} AND {cultureLanguage})))))))
             """,
            Constants.ObjectTypes.Document,
            (int)ContentVariation.Culture);
    }
}
