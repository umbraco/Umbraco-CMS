// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_20_0_0;

/// <summary>
/// Adds indexes for lookups that otherwise scan their tables, and makes the sort order a key column of the
/// umbracoNode parent/object type index.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>The highest sort order under a parent is queried every time an item is created. With sortOrder as a key
/// column of the parent/object type index rather than an included one, that is an index seek instead of a scan of
/// every sibling.</item>
/// <item>Members are looked up by email when created, updated or linked to an external login.</item>
/// <item>Deleting a node removes rows from umbracoRelation (by childId), umbracoContentSchedule (by nodeId),
/// umbracoRedirectUrl (by contentKey), umbracoUser2NodeNotify (by nodeId) and umbracoUserStartNode (by startNode),
/// and the foreign key checks on the final delete from umbracoNode filter on the same columns.</item>
/// <item>umbracoContentSchedule is read by nodeId when content is loaded, and polled by action and date by
/// scheduled publishing.</item>
/// </list>
/// Each index is created from its DTO definition, so upgraded and fresh installs match, and only when missing, so
/// the step can be re-run safely.
/// </remarks>
public class AddIndexesForNodeAndMemberLookups : AsyncMigrationBase
{
    private const string PreviousParentIdNodeObjectTypeIndexName = "IX_" + NodeDto.TableName + "_parentId_nodeObjectType";

    /// <summary>
    /// Initializes a new instance of the <see cref="AddIndexesForNodeAndMemberLookups"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddIndexesForNodeAndMemberLookups(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc/>
    protected override Task MigrateAsync()
    {
        // Give scope for the migration to complete within the command timeout, which may be necessary on large datasets.
        EnsureLongCommandTimeout(Database);

        ReplaceParentIdNodeObjectTypeIndex();

        CreateIndexIfNotExists<MemberDto>(MemberDto.EmailIndexName);
        CreateIndexIfNotExists<RelationDto>(RelationDto.ChildIdIndexName);
        CreateIndexIfNotExists<ContentScheduleDto>(ContentScheduleDto.NodeIdIndexName);
        CreateIndexIfNotExists<ContentScheduleDto>(ContentScheduleDto.ActionDateIndexName);
        CreateIndexIfNotExists<RedirectUrlDto>(RedirectUrlDto.ContentKeyIndexName);
        CreateIndexIfNotExists<User2NodeNotifyDto>(User2NodeNotifyDto.NodeIdIndexName);
        CreateIndexIfNotExists<UserStartNodeDto>(UserStartNodeDto.StartNodeIndexName);

        return Task.CompletedTask;
    }

    private void ReplaceParentIdNodeObjectTypeIndex()
    {
        CreateIndexIfNotExists<NodeDto>(NodeDto.ParentIdNodeObjectTypeSortOrderIndexName);

        // The new index leads on the same columns, so the previous one is redundant once it exists.
        if (IndexExists(PreviousParentIdNodeObjectTypeIndexName))
        {
            Delete.Index(PreviousParentIdNodeObjectTypeIndexName).OnTable(NodeDto.TableName).Do();
        }
    }

    private void CreateIndexIfNotExists<TDto>(string indexName)
    {
        if (IndexExists(indexName))
        {
            return;
        }

        CreateIndex<TDto>(indexName);
    }
}
