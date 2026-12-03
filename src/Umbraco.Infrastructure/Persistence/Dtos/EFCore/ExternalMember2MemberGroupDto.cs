using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

/// <summary>
/// A row of the external-member-to-member-group link table.
/// </summary>
[EntityTypeConfiguration(typeof(ExternalMember2MemberGroupDtoConfiguration))]
public class ExternalMember2MemberGroupDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.ExternalMember2MemberGroup;
    public const string ExternalMemberIdColumnName = "externalMemberId";
    public const string MemberGroupIdColumnName = "memberGroupId";

    /// <summary>
    /// Gets or sets the identifier of the external member.
    /// </summary>
    public int ExternalMemberId { get; set; }

    /// <summary>
    /// Gets or sets the node identifier of the member group.
    /// </summary>
    public int MemberGroupId { get; set; }
}
