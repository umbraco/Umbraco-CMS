using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

/// <summary>
/// A row of the member-to-member-group link table.
/// </summary>
[EntityTypeConfiguration(typeof(Member2MemberGroupDtoConfiguration))]
public class Member2MemberGroupDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.Member2MemberGroup;
    public const string MemberColumnName = "Member";
    public const string MemberGroupColumnName = "MemberGroup";

    /// <summary>
    /// Gets or sets the node identifier of the member.
    /// </summary>
    public int Member { get; set; }

    /// <summary>
    /// Gets or sets the node identifier of the member group.
    /// </summary>
    public int MemberGroup { get; set; }
}
