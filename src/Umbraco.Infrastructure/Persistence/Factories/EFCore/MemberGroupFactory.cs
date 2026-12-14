using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Factories.EFCore;

/// <summary>
///     EF Core factory for <see cref="IMemberGroup" />.
/// </summary>
internal static class MemberGroupFactory
{
    /// <summary>
    ///     Builds a member group from its node row.
    /// </summary>
    /// <param name="dto">The node row of the group.</param>
    /// <returns>The group, with no dirty properties.</returns>
    public static IMemberGroup BuildEntity(NodeDto dto)
    {
        var group = new MemberGroup();

        try
        {
            group.DisableChangeTracking();

            group.CreateDate = dto.CreateDate.EnsureUtc();
            group.Id = dto.NodeId;
            group.Key = dto.UniqueId;
            group.Name = dto.Text;
            group.CreatorId = dto.UserId ?? 0;

            group.ResetDirtyProperties(false);
            return group;
        }
        finally
        {
            group.EnableChangeTracking();
        }
    }

    /// <summary>
    ///     Builds the node row of a member group: a root-level node of the member group object type. The path of a
    ///     new group is completed once its node id is known.
    /// </summary>
    /// <param name="entity">The group.</param>
    /// <returns>The node row, not yet written.</returns>
    public static NodeDto BuildNodeDto(IMemberGroup entity) =>
        new()
        {
            NodeId = entity.Id,
            UniqueId = entity.Key,
            ParentId = Constants.System.Root,
            Level = 0,
            Path = entity.HasIdentity ? string.Concat(Constants.System.RootString, ",", entity.Id) : Constants.System.RootString,
            SortOrder = 0,
            Trashed = false,
            NodeObjectType = Constants.ObjectTypes.MemberGroup,
            Text = entity.Name,
            CreateDate = entity.CreateDate,
            // No user has id 0, so a group without a creator stores none. The row's getter maps 0 to null, but
            // an insert reads the backing field.
            UserId = entity.CreatorId == 0 ? null : entity.CreatorId,
        };
}
