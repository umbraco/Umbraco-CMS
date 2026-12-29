using NPoco;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

internal abstract class ContentVersionRepositoryBase<TContentDto, TContentVersionDto> : RepositoryBase
    where TContentDto : INodeDto
    where TContentVersionDto : IContentVersionDto
{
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
    /// <param name="appCaches">The application caches.</param>
    protected ContentVersionRepositoryBase(IScopeAccessor scopeAccessor, AppCaches appCaches)
        : base(scopeAccessor, appCaches)
    {
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionMeta> GetContentVersionsEligibleForCleanup(DateTime olderThan, int? maxCount)
    {
        return FetchEligibleForCleanup(GetEligibleForCleanupQuery(), olderThan, maxCount);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionMeta> GetContentVersionsEligibleForCleanup(DateTime asAtDate, int defaultKeepAllVersionsNewerThanDays, int? maxCount)
    {
        ISqlSyntaxProvider syntax = SqlSyntax;
        var policyContentTypeId = syntax.GetFieldName<ContentVersionCleanupPolicyDto>(x => x.ContentTypeId);
        var policyPreventCleanup = syntax.GetFieldName<ContentVersionCleanupPolicyDto>(x => x.PreventCleanup);
        var policyKeepAll = syntax.GetFieldName<ContentVersionCleanupPolicyDto>(x => x.KeepAllVersionsNewerThanDays);

        // Content types without a policy, or whose policy doesn't prevent cleanup and whose keep-all period is unset or equal to the default.
        Sql<ISqlContext> defaultRetentionQuery = GetEligibleForCleanupQuery()
            .LeftJoin<ContentVersionCleanupPolicyDto>()
            .On<ContentDto, ContentVersionCleanupPolicyDto>(left => left.ContentTypeId, right => right.ContentTypeId)
            .Where(
                $"({policyContentTypeId} IS NULL OR ({policyPreventCleanup} = @0 AND ({policyKeepAll} IS NULL OR {policyKeepAll} = @1)))",
                false,
                defaultKeepAllVersionsNewerThanDays);

        var results = new List<ContentVersionMeta>(
            FetchEligibleForCleanup(defaultRetentionQuery, asAtDate.AddDays(-defaultKeepAllVersionsNewerThanDays), maxCount));

        IEnumerable<int> ownKeepAllPeriods = GetCleanupPolicies()
            .Where(x => !x.PreventCleanup && x.KeepAllVersionsNewerThanDays.HasValue && x.KeepAllVersionsNewerThanDays != defaultKeepAllVersionsNewerThanDays)
            .Select(x => x.KeepAllVersionsNewerThanDays!.Value)
            .Distinct();

        foreach (var keepAllVersionsNewerThanDays in ownKeepAllPeriods)
        {
            Sql<ISqlContext> ownRetentionQuery = GetEligibleForCleanupQuery()
                .InnerJoin<ContentVersionCleanupPolicyDto>()
                .On<ContentDto, ContentVersionCleanupPolicyDto>(left => left.ContentTypeId, right => right.ContentTypeId)
                .Where<ContentVersionCleanupPolicyDto>(x => !x.PreventCleanup && x.KeepAllVersionsNewerThanDays == keepAllVersionsNewerThanDays);

            results.AddRange(FetchEligibleForCleanup(ownRetentionQuery, asAtDate.AddDays(-keepAllVersionsNewerThanDays), maxCount));
        }

        IEnumerable<ContentVersionMeta> oldestFirst = results
            .OrderBy(x => x.VersionDate)
            .ThenBy(x => x.VersionId);

        return (maxCount.HasValue ? oldestFirst.Take(maxCount.Value) : oldestFirst).ToList();
    }

    private List<ContentVersionMeta> FetchEligibleForCleanup(Sql<ISqlContext> query, DateTime olderThan, int? maxCount)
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

        List<ContentVersionMeta> results = Database.Fetch<ContentVersionMeta>(query);
        EnsureUtcDates(results);
        return results;
    }

    private Sql<ISqlContext> GetEligibleForCleanupQuery() =>
        Sql()
            .Select(GetQuotedSelectColumns(SqlSyntax))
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
        $@"
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "id", "versionId")},
{syntax.ColumnWithAlias(ContentDtoTableName, "nodeId", "contentId")},
{syntax.ColumnWithAlias(ContentDto.TableName, "contentTypeId", "contentTypeId")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "userId", "userId")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "versionDate", "versionDate")},
{syntax.ColumnWithAlias(ContentVersionDtoTableName,"published", "currentPublishedVersion")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "current", "currentDraftVersion")},
{syntax.ColumnWithAlias(ContentVersionDto.TableName, "preventCleanup", "preventCleanup")},
{syntax.ColumnWithAlias(UserDto.TableName, "userName", "username")}
";

    /// <inheritdoc />
    public IReadOnlyCollection<ContentVersionCleanupPolicySettings> GetCleanupPolicies()
    {
        Sql<ISqlContext> query = Sql();

        query.Select<ContentVersionCleanupPolicyDto>()
            .From<ContentVersionCleanupPolicyDto>();

        return Database.Fetch<ContentVersionCleanupPolicySettings>(query);
    }

    /// <inheritdoc />
    public IEnumerable<ContentVersionMeta> GetPagedItemsByContentId(int contentId, long pageIndex, int pageSize, out long totalRecords, int? languageId = null)
    {
        Sql<ISqlContext> query = Sql()
            .Select(GetQuotedSelectColumns(SqlSyntax))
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
            Database.Page<ContentVersionMeta>(pageIndex + 1, pageSize, query);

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
        var allIds = versionIds.ToList();
        if (allIds.Count == 0)
        {
            return;
        }

        IDatabase db = Database;
        ISqlSyntaxProvider syntax = SqlSyntax;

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
        Sql<ISqlContext> query = Sql()
            .Update<ContentVersionDto>(x => x.Set(y => y.PreventCleanup, preventCleanup))
            .Where<ContentVersionDto>(x => x.Id == versionId);

        Database.Execute(query);
    }

    /// <inheritdoc />
    public ContentVersionMeta? Get(int versionId)
    {
        Sql<ISqlContext> query = Sql()
            .Select(GetQuotedSelectColumns(SqlSyntax))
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

        ContentVersionMeta result = Database.Single<ContentVersionMeta>(query);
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
}
