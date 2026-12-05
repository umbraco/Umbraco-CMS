// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;

/// <summary>
/// Recreates the parentId/nodeObjectType index on the umbracoNode table with sortOrder as a key column, rather than
/// an included one, so the highest sort order under a parent (queried every time an item is created) is found with
/// an index seek instead of a scan of every sibling.
/// </summary>
/// <remarks>
/// The index keeps its name, so it is always dropped and recreated: if the step is re-run (for example after a failed
/// upgrade) the index is rebuilt again, which is safe but takes as long as the first time on a large table.
/// </remarks>
public class AddSortOrderToNodeParentIdObjectTypeIndex : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddSortOrderToNodeParentIdObjectTypeIndex"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddSortOrderToNodeParentIdObjectTypeIndex(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc/>
    protected override Task MigrateAsync()
    {
        // Give scope for the migration to complete within the command timeout, which may be necessary on large datasets.
        EnsureLongCommandTimeout(Database);

        if (IndexExists(NodeDto.ParentIdNodeObjectTypeIndexName))
        {
            Delete.Index(NodeDto.ParentIdNodeObjectTypeIndexName).OnTable(NodeDto.TableName).Do();
        }

        // Create the index from the definition on NodeDto, so it matches a fresh install exactly.
        CreateIndex<NodeDto>(NodeDto.ParentIdNodeObjectTypeIndexName);

        return Task.CompletedTask;
    }
}
