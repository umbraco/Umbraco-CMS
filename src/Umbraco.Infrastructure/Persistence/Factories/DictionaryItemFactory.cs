using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Persistence.Factories;

internal static class DictionaryItemFactory
{
    // The default string length of umbracoNode.text, which is shorter than the maximum dictionary key length.
    private const int NodeTextMaxLength = 255;

    #region Implementation of IEntityFactory<DictionaryItem,DictionaryDto>

    /// <summary>
    /// Creates an <see cref="IDictionaryItem"/> entity from the specified <see cref="DictionaryDto"/> and its node.
    /// </summary>
    /// <param name="dto">The <see cref="DictionaryDto"/> containing the data to populate the dictionary item entity.</param>
    /// <param name="nodeDto">The node of the dictionary item, or <c>null</c> if the item has no node.</param>
    /// <param name="parentNodeDto">The node of the tree parent, or <c>null</c> if the item is located at the root.</param>
    /// <returns>An <see cref="IDictionaryItem"/> instance populated with data from the provided DTOs.</returns>
    public static IDictionaryItem BuildEntity(DictionaryDto dto, NodeDto? nodeDto, NodeDto? parentNodeDto)
    {
        var item = new DictionaryItem(dto.Key);

        try
        {
            item.DisableChangeTracking();

            item.Id = dto.PrimaryKey;
            item.Key = dto.UniqueId;

            if (nodeDto is null)
            {
#pragma warning disable CS0618 // Type or member is obsolete
                item.ParentId = dto.Parent;
#pragma warning restore CS0618 // Type or member is obsolete
            }
            else
            {
                ApplyNode(item, nodeDto, parentNodeDto);
                item.CreateDate = nodeDto.CreateDate;
            }

            // reset dirty initial properties (U4-1946)
            item.ResetDirtyProperties(false);
            return item;
        }
        finally
        {
            item.EnableChangeTracking();
        }
    }

    /// <summary>
    /// Applies the tree position held by a node to a dictionary item, including the key of its parent dictionary item or container.
    /// </summary>
    /// <param name="item">The dictionary item.</param>
    /// <param name="nodeDto">The node of the dictionary item.</param>
    /// <param name="parentNodeDto">The node of the tree parent, or <c>null</c> if the item is located at the root.</param>
    public static void ApplyNode(IDictionaryItem item, NodeDto nodeDto, NodeDto? parentNodeDto)
    {
        ITreeEntity treeEntity = item;
        treeEntity.ParentId = nodeDto.ParentId;
        treeEntity.Path = nodeDto.Path;
        treeEntity.Level = nodeDto.Level;
        treeEntity.SortOrder = nodeDto.SortOrder;
        treeEntity.CreatorId = nodeDto.UserId ?? 0;

#pragma warning disable CS0618 // Type or member is obsolete
        if (parentNodeDto?.NodeObjectType == Constants.ObjectTypes.DictionaryItemContainer)
        {
            item.ContainerKey = parentNodeDto.UniqueId;
        }
        else if (parentNodeDto?.NodeObjectType == Constants.ObjectTypes.DictionaryItem)
        {
            item.ParentId = parentNodeDto.UniqueId;
        }
        else
        {
            item.ParentId = null;
            item.ContainerKey = null;
        }
#pragma warning restore CS0618 // Type or member is obsolete
    }

    /// <summary>
    /// Builds a <see cref="Umbraco.Cms.Infrastructure.Persistence.Dtos.DictionaryDto"/> from the given <see cref="Umbraco.Cms.Core.Models.IDictionaryItem"/> entity.
    /// </summary>
    /// <param name="entity">The dictionary item entity to convert.</param>
    /// <param name="nodeId">The identifier of the node of the dictionary item.</param>
    /// <returns>A <see cref="Umbraco.Cms.Infrastructure.Persistence.Dtos.DictionaryDto"/> representing the entity.</returns>
    public static DictionaryDto BuildDto(IDictionaryItem entity, int nodeId) =>
        new DictionaryDto
        {
            UniqueId = entity.Key,
            Key = entity.ItemKey,
#pragma warning disable CS0618 // Type or member is obsolete
            Parent = entity.ParentId,
#pragma warning restore CS0618 // Type or member is obsolete
            PrimaryKey = entity.Id,
            NodeId = nodeId,
        };

    /// <summary>
    /// Gets the text stored on the node of a dictionary item.
    /// </summary>
    /// <param name="itemKey">The key of the dictionary item.</param>
    /// <returns>The key, truncated to the length of the node text.</returns>
    public static string GetNodeText(string itemKey)
        => itemKey.Length > NodeTextMaxLength ? itemKey[..NodeTextMaxLength] : itemKey;

    #endregion
}
