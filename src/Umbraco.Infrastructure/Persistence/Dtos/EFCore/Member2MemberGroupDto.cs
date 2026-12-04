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
    /// <summary>
    /// The name of the member group link table.
    /// </summary>
    public const string TableName = Constants.DatabaseSchema.Tables.Member2MemberGroup;

    /// <summary>
    /// The name of the column holding the member's node identifier.
    /// </summary>
    public const string MemberColumnName = "Member";

    /// <summary>
    /// The name of the column holding the member group's node identifier.
    /// </summary>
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
