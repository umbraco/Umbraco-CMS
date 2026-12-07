using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseModelDefinitions;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
///     Places dictionary items in the node tree, so they can be organised in dictionary item containers (folders).
/// </summary>
/// <remarks>
///     Adds the <c>nodeId</c> column to the dictionary table and creates a node for each dictionary item that
///     mirrors the existing parent hierarchy. The <c>parent</c> column is kept, so the migration is additive only.
///     The migration is idempotent: items that already have a node are reused.
/// </remarks>
public class AddDictionaryItemNodes : AsyncMigrationBase
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="AddDictionaryItemNodes"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddDictionaryItemNodes(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    protected override Task MigrateAsync()
    {
        EnsureLongCommandTimeout(Database);

        AddNodeIdColumn();
        CreateNodes();

        if (IndexExists(DictionaryDto.NodeIdIndexName) is false)
        {
            CreateIndex<DictionaryDto>(DictionaryDto.NodeIdIndexName);
        }

        return Task.CompletedTask;
    }

    private void AddNodeIdColumn()
    {
        if (ColumnExists(DictionaryDto.TableName, DictionaryDto.NodeIdColumnName))
        {
            return;
        }

        if (DatabaseType == DatabaseType.SQLite)
        {
            // SQLite can't add a foreign key to an existing column, so it has to be declared when the column is added.
            TableDefinition table = DefinitionFactory.GetTableDefinition(typeof(DictionaryDto), SqlSyntax);
            ColumnDefinition column = table.Columns.First(x => x.Name.InvariantEquals(DictionaryDto.NodeIdColumnName));

            var columnSql = $"{SqlSyntax.Format(column)} CONSTRAINT {DictionaryDto.NodeIdForeignKeyName} REFERENCES "
                + $"{SqlSyntax.GetQuotedTableName(NodeDto.TableName)} ({SqlSyntax.GetQuotedColumnName(NodeDto.PrimaryKeyColumnName)})";

            Execute.Sql(string.Format(SqlSyntax.AddColumn, SqlSyntax.GetQuotedTableName(DictionaryDto.TableName), columnSql)).Do();
            return;
        }

        AddColumn<DictionaryDto>(DictionaryDto.TableName, DictionaryDto.NodeIdColumnName);

        Create.ForeignKey(DictionaryDto.NodeIdForeignKeyName)
            .FromTable(DictionaryDto.TableName)
            .ForeignColumn(DictionaryDto.NodeIdColumnName)
            .ToTable(NodeDto.TableName)
            .PrimaryColumn(NodeDto.PrimaryKeyColumnName)
            .Do();
    }

    private void CreateNodes()
    {
        List<DictionaryDto> items = Database.Fetch<DictionaryDto>(Sql()
            .Select<DictionaryDto>()
            .From<DictionaryDto>());
        if (items.Count == 0)
        {
            return;
        }

        Dictionary<Guid, NodeDto> existingNodes = Database
            .Fetch<NodeDto>(Sql()
                .SelectAll()
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeObjectType == Constants.ObjectTypes.DictionaryItem))
            .ToDictionary(x => x.UniqueId);

        var itemKeys = items.Select(x => x.UniqueId).ToHashSet();

        // Items whose parent doesn't exist are placed at the root, represented by Guid.Empty.
        ILookup<Guid, DictionaryDto> childrenByParent = items.ToLookup(x =>
            x.Parent is { } parent && itemKeys.Contains(parent) ? parent : Guid.Empty);

        var placed = new HashSet<Guid>();
        CreateChildNodes(Guid.Empty, parentNode: null, childrenByParent, existingNodes, placed);

        // Items in a parent cycle are not reachable from the root; place them at the root to keep them.
        foreach (DictionaryDto item in items.Where(x => placed.Contains(x.UniqueId) is false).OrderBy(x => x.Key, StringComparer.InvariantCultureIgnoreCase))
        {
            if (placed.Contains(item.UniqueId))
            {
                continue;
            }

            NodeDto node = EnsureNode(item, parentNode: null, GetNextRootSortOrder(), existingNodes);
            placed.Add(item.UniqueId);
            CreateChildNodes(item.UniqueId, node, childrenByParent, existingNodes, placed);
        }
    }

    private void CreateChildNodes(
        Guid parentKey,
        NodeDto? parentNode,
        ILookup<Guid, DictionaryDto> childrenByParent,
        Dictionary<Guid, NodeDto> existingNodes,
        HashSet<Guid> placed)
    {
        var sortOrder = 0;
        foreach (DictionaryDto item in childrenByParent[parentKey].OrderBy(x => x.Key, StringComparer.InvariantCultureIgnoreCase))
        {
            if (placed.Add(item.UniqueId) is false)
            {
                continue;
            }

            NodeDto node = EnsureNode(item, parentNode, sortOrder++, existingNodes);
            CreateChildNodes(item.UniqueId, node, childrenByParent, existingNodes, placed);
        }
    }

    private NodeDto EnsureNode(DictionaryDto item, NodeDto? parentNode, int sortOrder, Dictionary<Guid, NodeDto> existingNodes)
    {
        if (existingNodes.TryGetValue(item.UniqueId, out NodeDto? node) is false)
        {
            node = new NodeDto
            {
                CreateDate = DateTime.UtcNow,
                Level = Convert.ToInt16((parentNode?.Level ?? 0) + 1),
                NodeObjectType = Constants.ObjectTypes.DictionaryItem,
                ParentId = parentNode?.NodeId ?? Constants.System.Root,
                Path = parentNode?.Path ?? Constants.System.RootString,
                SortOrder = sortOrder,
                Text = DictionaryItemFactory.GetNodeText(item.Key),
                UniqueId = item.UniqueId,
            };

            Database.Insert(node);
            node.Path = $"{node.Path},{node.NodeId}";
            Database.Update(node);

            existingNodes[item.UniqueId] = node;
        }

        if (item.NodeId != node.NodeId)
        {
            Database.Execute(
                $"UPDATE {SqlSyntax.GetQuotedTableName(DictionaryDto.TableName)} SET {SqlSyntax.GetQuotedColumnName(DictionaryDto.NodeIdColumnName)} = @0 WHERE {SqlSyntax.GetQuotedColumnName(DictionaryDto.PrimaryKeyColumnName)} = @1",
                node.NodeId,
                item.PrimaryKey);
        }

        return node;
    }

    private int GetNextRootSortOrder()
        => Database.ExecuteScalar<int>(Sql()
            .SelectCount()
            .From<NodeDto>()
            .Where<NodeDto>(x => x.ParentId == Constants.System.Root && x.NodeObjectType == Constants.ObjectTypes.DictionaryItem));
}
