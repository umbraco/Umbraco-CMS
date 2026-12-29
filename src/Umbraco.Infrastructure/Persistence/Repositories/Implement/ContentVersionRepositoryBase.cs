using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

internal abstract class ContentVersionRepositoryBase<TContentDto, TContentVersionDto>
    where TContentDto : INodeDto
    where TContentVersionDto : IContentVersionDto
{
    private static readonly DateTime _earliestSupportedDate = new(1753, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly IScopeAccessor _scopeAccessor;

    /// <summary>
    /// Gets the database table name for the content DTO type.
    /// </summary>
    protected abstract string ContentDtoTableName { get; }

    /// <summary>
    /// Gets the database table name for the content version DTO type.
    /// </summary>
    protected abstract string ContentVersionDtoTableName { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentVersionRepositoryBase{TContentDto, TContentVersionDto}"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    public ContentVersionRepositoryBase(IScopeAccessor scopeAccessor) =>
        _scopeAccessor = scopeAccessor ?? throw new ArgumentNullException(nameof(scopeAccessor));

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionMeta> GetContentVersionsEligibleForCleanup(DateTime olderThan, int? maxCount)
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null)
        {
            return [];
        }

        return FetchEligibleForCleanup(ambientScope, GetVersionMetaQuery(ambientScope.SqlContext), ToSupportedDate(olderThan), maxCount);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionCleanupCandidate> GetCleanupCandidates(int afterContentId, DateTime cutoff, int maxCount)
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null || maxCount <= 0)
        {
            return [];
        }

        cutoff = ToSupportedDate(cutoff);
        Sql<ISqlContext> query = GetCleanupCandidatesQuery(ambientScope.SqlContext)
            .InnerJoin<TContentVersionDto>()
            .On<ContentVersionDto, TContentVersionDto>(left => left.Id, right => right.Id)
            .Where<ContentVersionDto>(x => !x.Current && !x.PreventCleanup && x.VersionDate <= cutoff && x.NodeId > afterContentId)
            .Where<TContentVersionDto>(x => !x.Published);

        return FetchCleanupCandidates(ambientScope, query, maxCount);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionCleanupCandidate> GetCleanupCandidates(int afterContentId, ContentVersionCleanupFilter filter, int maxCount)
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null || maxCount <= 0 || filter.ContentTypeIds.Count == 0 || filter.VersionDates.Count == 0)
        {
            return [];
        }

        var versionDate = ambientScope.SqlContext.SqlSyntax.GetFieldName<ContentVersionDto>(x => x.VersionDate);
        var dateClause = string.Join(" OR ", filter.VersionDates.Select((_, index) => $"({versionDate} > @{index * 2} AND {versionDate} <= @{(index * 2) + 1})"));
        object[] dates = filter.VersionDates.SelectMany(x => new object[] { ToSupportedDate(x.After), ToSupportedDate(x.UpTo) }).ToArray();

        var results = new List<ContentVersionCleanupCandidate>();
        foreach (IEnumerable<int> group in filter.ContentTypeIds.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            Sql<ISqlContext> query = GetCleanupCandidatesQuery(ambientScope.SqlContext)
                .Where<ContentVersionDto>(x => x.NodeId > afterContentId)
                .Where($"({dateClause})", dates)
                .WhereIn<ContentDto>(x => x.ContentTypeId, group.ToArray());
            results.AddRange(FetchCleanupCandidates(ambientScope, query, maxCount));
        }

        return results.OrderBy(x => x.ContentId).Take(maxCount).ToArray();
    }

    /// <summary>
    ///     Limits a date to the earliest one every supported database can compare with, which is that of SQL Server's datetime.
    /// </summary>
    private static DateTime ToSupportedDate(DateTime date) => date < _earliestSupportedDate ? _earliestSupportedDate : date;

    private static Sql<ISqlContext> GetCleanupCandidatesQuery(ISqlContext sqlContext)
    {
        ISqlSyntaxProvider syntax = sqlContext.SqlSyntax;
        return sqlContext.Sql()
            .Select($"{syntax.GetFieldName<ContentDto>(x => x.NodeId)} AS {syntax.GetQuotedColumnName("contentId")}, {syntax.GetFieldName<ContentDto>(x => x.ContentTypeId)} AS {syntax.GetQuotedColumnName("contentTypeId")}")
            .From<TContentDto>()
            .InnerJoin<ContentDto>()
            .On<TContentDto, ContentDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<ContentVersionDto>()
            .On<ContentDto, ContentVersionDto>(left => left.NodeId, right => right.NodeId);
    }

    private static ContentVersionCleanupCandidate[] FetchCleanupCandidates(IScope ambientScope, Sql<ISqlContext> query, int maxCount)
        => ambientScope.Database.Fetch<CleanupCandidateDto>(query
                .GroupBy<ContentDto>(x => x.NodeId, x => x.ContentTypeId)
                .OrderBy<ContentDto>(x => x.NodeId)
                .SelectTop(maxCount))
            .Select(x => new ContentVersionCleanupCandidate(x.ContentId, x.ContentTypeId))
            .ToArray();

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionMeta> GetVersionsForCleanup(IReadOnlyCollection<int> contentIds)
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null || contentIds.Count == 0)
        {
            return [];
        }

        ISqlSyntaxProvider syntax = ambientScope.SqlContext.SqlSyntax;
        var publishedVersionId = syntax.GetFieldName<TContentVersionDto>(x => x.Id);
        var isPublished = $"CASE WHEN {publishedVersionId} IS NULL THEN 0 ELSE 1 END AS {syntax.GetQuotedColumnName("currentPublishedVersion")}";

        var results = new List<ContentVersionMeta>();
        foreach (IEnumerable<int> group in contentIds.InGroupsOf(Constants.Sql.MaxParameterCount / 3))
        {
            // Joining only the published versions, and repeating the ids for each table, prevents a scan of those tables per group.
            var ids = group.ToArray();
            Sql<ISqlContext> query = ambientScope.SqlContext.Sql()
                .Select(GetQuotedSelectColumns(syntax, isPublished))
                .From<TContentDto>()
                .InnerJoin<ContentDto>()
                .On<TContentDto, ContentDto>(left => left.NodeId, right => right.NodeId)
                .InnerJoin<ContentVersionDto>()
                .On<ContentDto, ContentVersionDto>(left => left.NodeId, right => right.NodeId)
                .LeftJoin<TContentVersionDto>()
                .On($"{syntax.GetFieldName<ContentVersionDto>(x => x.Id)} = {publishedVersionId} AND {syntax.GetFieldName<TContentVersionDto>(x => x.Published)} = @0", true)
                .LeftJoin<UserDto>()
                .On<UserDto, ContentVersionDto>(left => left.Id, right => right.UserId)
                .WhereIn<ContentVersionDto>(x => x.NodeId, ids)
                .WhereIn<ContentDto>(x => x.NodeId, ids)
                .WhereIn<TContentDto>(x => x.NodeId, ids);
            results.AddRange(ambientScope.Database.Fetch<ContentVersionMeta>(query));
        }

        EnsureUtcDates(results);
        return results;
    }

    private static List<ContentVersionMeta> FetchEligibleForCleanup(IScope ambientScope, Sql<ISqlContext> query, DateTime olderThan, int? maxCount)
    {
        query = query
            .Where<ContentVersionDto>(x => !x.Current) // Never delete current draft version
            .Where<ContentVersionDto>(x => !x.PreventCleanup) // Never delete "pinned" versions
            .Where<TContentVersionDto>(x => !x.Published) // Never delete published version
            .Where<ContentVersionDto>(x => x.VersionDate < olderThan)
            .OrderBy<ContentVersionDto>(x => x.VersionDate)
            .OrderBy<ContentVersionDto>(x => x.Id);

        if (maxCount.HasValue)
        {
            query = query.SelectTop(maxCount.Value);
        }

        List<ContentVersionMeta> results = ambientScope.Database.Fetch<ContentVersionMeta>(query);
        EnsureUtcDates(results);
        return results;
    }

    private Sql<ISqlContext> GetVersionMetaQuery(ISqlContext sqlContext) =>
        sqlContext.Sql()
            .Select(GetQuotedSelectColumns(sqlContext.SqlSyntax))
            .From<TContentDto>()
            .InnerJoin<ContentDto>()
            .On<TContentDto, ContentDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<ContentVersionDto>()
            .On<ContentDto, ContentVersionDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<TContentVersionDto>()
            .On<ContentVersionDto, TContentVersionDto>(left => left.Id, right => right.Id)
            .LeftJoin<UserDto>()
            .On<UserDto, ContentVersionDto>(left => left.Id, right => right.UserId);

    private string GetQuotedSelectColumns(ISqlSyntaxProvider syntax) =>
        GetQuotedSelectColumns(syntax, syntax.ColumnWithAlias(ContentVersionDtoTableName, "published", "currentPublishedVersion"));

    private string GetQuotedSelectColumns(ISqlSyntaxProvider syntax, string isPublished) =>
        $@"
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "id", "versionId")},
{syntax.ColumnWithAlias(ContentDtoTableName, "nodeId", "contentId")},
{syntax.ColumnWithAlias(ContentDto.TableName, "contentTypeId", "contentTypeId")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "userId", "userId")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "versionDate", "versionDate")},
{isPublished},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "current", "currentDraftVersion")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "preventCleanup", "preventCleanup")},
{syntax.ColumnWithAlias(UserDto.TableName, "userName", "username")}
";

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionCleanupPolicySettings> GetCleanupPolicies()
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null)
        {
            return [];
        }

        Sql<ISqlContext> query = ambientScope.SqlContext.Sql()
            .Select<ContentTypeDto>(x => x.NodeId, x => x.VersionCleanupPolicy)
            .From<ContentTypeDto>()
            .WhereNotNull<ContentTypeDto>(x => x.VersionCleanupPolicy);

        return ambientScope.Database.Fetch<ContentTypeDto>(query)
            .Select(dto =>
            {
                ContentVersionRetentionRules rules = ContentVersionCleanupPolicySerializer.Deserialize(dto.VersionCleanupPolicy, dto.NodeId, out var preventCleanup);
                return new ContentVersionCleanupPolicySettings { ContentTypeId = dto.NodeId, PreventCleanup = preventCleanup, Rules = rules };
            })
            .ToArray();
    }

    /// <inheritdoc />
    public IEnumerable<ContentVersionMeta> GetPagedItemsByContentId(int contentId, long pageIndex, int pageSize, out long totalRecords, int? languageId = null)
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null)
        {
            totalRecords = 0;
            return [];
        }

        ISqlSyntaxProvider syntax = ambientScope.SqlContext.SqlSyntax;
        Sql<ISqlContext> query = ambientScope.SqlContext.Sql()
            .Select(GetQuotedSelectColumns(syntax))
            .From<TContentDto>()
            .InnerJoin<ContentDto>()
            .On<TContentDto, ContentDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<ContentVersionDto>()
            .On<ContentDto, ContentVersionDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<TContentVersionDto>()
            .On<ContentVersionDto, TContentVersionDto>(left => left.Id, right => right.Id)
            .LeftJoin<UserDto>()
            .On<UserDto, ContentVersionDto>(left => left.Id, right => right.UserId)
            .LeftJoin<ContentVersionCultureVariationDto>()
            .On<ContentVersionCultureVariationDto, ContentVersionDto>(left => left.VersionId, right => right.Id)
            .Where<ContentVersionDto>(x => x.NodeId == contentId);

        // TODO: If there's not a better way to write this then we need a better way to write this.
        query = languageId.HasValue
            ? query.Where<ContentVersionCultureVariationDto>(x => x.LanguageId == languageId.Value)
            : query.WhereNull<ContentVersionCultureVariationDto>(x => x.LanguageId);

        query = query.OrderByDescending<ContentVersionDto>(x => x.Id);

        Page<ContentVersionMeta> page =
            ambientScope.Database.Page<ContentVersionMeta>(pageIndex + 1, pageSize, query);

        totalRecords = page.TotalItems;

        List<ContentVersionMeta> results = page.Items;
        EnsureUtcDates(results);
        return results;
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Inserts version IDs into a temp table, then deletes from all related tables
    ///     using a subquery join against the temp table. This is significantly faster than
    ///     batched <c>WHERE IN (...)</c> for large sets, as the database engine can use
    ///     indexed joins against the temp table's primary key.
    /// </remarks>
    public void DeleteVersions(IEnumerable<int> versionIds)
    {
        if (_scopeAccessor.AmbientScope is null)
        {
            return;
        }

        var allIds = versionIds.ToList();
        if (allIds.Count == 0)
        {
            return;
        }

        IDatabase db = _scopeAccessor.AmbientScope.Database;
        ISqlSyntaxProvider syntax = _scopeAccessor.AmbientScope.SqlContext.SqlSyntax;

        var tempTableName = "umbVersionsToDelete";
        var quotedTempTableName = syntax.TempTableName(tempTableName);
        try
        {
            db.Execute(syntax.CreateTempTable(tempTableName, $"{syntax.GetQuotedColumnName("Id")} INT NOT NULL PRIMARY KEY"));

            // Batch insert IDs into the temp table.
            foreach (IEnumerable<int> group in allIds.InGroupsOf(1000))
            {
                var batch = group.ToList();
                var placeholders = string.Join(",", batch.Select((_, i) => $"(@{i})"));
                db.Execute(
                    $"INSERT INTO {quotedTempTableName} ({syntax.GetQuotedColumnName("Id")}) VALUES {placeholders}",
                    batch.Cast<object>().ToArray());
            }

            // Delete from all related tables using a subquery against the temp table.
            db.Execute($"DELETE FROM {syntax.GetQuotedTableName(PropertyDataDto.TableName)} WHERE {syntax.GetQuotedColumnName("versionId")} IN (SELECT {syntax.GetQuotedColumnName("Id")} FROM {quotedTempTableName})");
            db.Execute($"DELETE FROM {syntax.GetQuotedTableName(ContentVersionCultureVariationDto.TableName)} WHERE {syntax.GetQuotedColumnName("versionId")} IN (SELECT {syntax.GetQuotedColumnName("Id")} FROM {quotedTempTableName})");
            db.Execute($"DELETE FROM {syntax.GetQuotedTableName(ContentVersionDtoTableName)} WHERE {syntax.GetQuotedColumnName("id")} IN (SELECT {syntax.GetQuotedColumnName("Id")} FROM {quotedTempTableName})");
            db.Execute($"DELETE FROM {syntax.GetQuotedTableName(ContentVersionDto.TableName)} WHERE {syntax.GetQuotedColumnName("id")} IN (SELECT {syntax.GetQuotedColumnName("Id")} FROM {quotedTempTableName})");
        }
        finally
        {
            db.Execute(syntax.DropTempTable(tempTableName));
        }
    }

    /// <inheritdoc />
    public void SetPreventCleanup(int versionId, bool preventCleanup)
    {
        if (_scopeAccessor.AmbientScope is null)
        {
            return;
        }

        Sql<ISqlContext>? query = _scopeAccessor.AmbientScope.SqlContext.Sql()
            .Update<ContentVersionDto>(x => x.Set(y => y.PreventCleanup, preventCleanup))
            .Where<ContentVersionDto>(x => x.Id == versionId);

        _scopeAccessor.AmbientScope?.Database.Execute(query);
    }

    /// <inheritdoc />
    public ContentVersionMeta? Get(int versionId)
    {
        IScope? ambientScope = _scopeAccessor.AmbientScope;
        if (ambientScope is null)
        {
            return null;
        }

        ISqlSyntaxProvider syntax = ambientScope.SqlContext.SqlSyntax;
        Sql<ISqlContext> query = ambientScope.SqlContext.Sql()
            .Select(GetQuotedSelectColumns(syntax))
            .From<TContentDto>()
            .InnerJoin<ContentDto>()
            .On<TContentDto, ContentDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<ContentVersionDto>()
            .On<ContentDto, ContentVersionDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<TContentVersionDto>()
            .On<ContentVersionDto, TContentVersionDto>(left => left.Id, right => right.Id)
            .LeftJoin<UserDto>()
            .On<UserDto, ContentVersionDto>(left => left.Id, right => right.UserId)
            .Where<ContentVersionDto>(x => x.Id == versionId);

        ContentVersionMeta result = ambientScope.Database.Single<ContentVersionMeta>(query);
        result.EnsureUtc();
        return result;
    }

    private static void EnsureUtcDates(IEnumerable<ContentVersionMeta> versions)
    {
        foreach (ContentVersionMeta version in versions)
        {
            version.EnsureUtc();
        }
    }

    private sealed class CleanupCandidateDto
    {
        [Column("contentId")]
        public int ContentId { get; set; }

        [Column("contentTypeId")]
        public int ContentTypeId { get; set; }
    }
}
