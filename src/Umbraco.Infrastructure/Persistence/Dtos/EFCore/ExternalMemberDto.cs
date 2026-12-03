using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

/// <summary>
/// A row of the external member table, which holds a member that has no content node.
/// </summary>
[EntityTypeConfiguration(typeof(ExternalMemberDtoConfiguration))]
public class ExternalMemberDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.ExternalMember;
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNameId;
    public const string KeyColumnName = "key";
    public const string EmailColumnName = "email";
    public const string UserNameColumnName = "userName";
    public const string NameColumnName = "name";
    public const string IsApprovedColumnName = "isApproved";
    public const string IsLockedOutColumnName = "isLockedOut";
    public const string LastLoginDateColumnName = "lastLoginDate";
    public const string LastLockoutDateColumnName = "lastLockoutDate";
    public const string CreateDateColumnName = "createDate";
    public const string UpdateDateColumnName = "updateDate";
    public const string SecurityStampColumnName = "securityStamp";
    public const string ProfileDataColumnName = "profileData";

    /// <summary>
    /// Gets or sets the identifier of the external member.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the unique key of the external member.
    /// </summary>
    public Guid Key { get; set; }

    /// <summary>
    /// Gets or sets the email address of the external member.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username of the external member.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the display name of the external member.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the external member is approved.
    /// </summary>
    public bool IsApproved { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the external member is locked out.
    /// </summary>
    public bool IsLockedOut { get; set; }

    /// <summary>
    /// Gets or sets when the external member last logged in.
    /// </summary>
    public DateTime? LastLoginDate { get; set; }

    /// <summary>
    /// Gets or sets when the external member was last locked out.
    /// </summary>
    public DateTime? LastLockoutDate { get; set; }

    /// <summary>
    /// Gets or sets when the external member was created.
    /// </summary>
    public DateTime CreateDate { get; set; }

    /// <summary>
    /// Gets or sets when the external member was last updated.
    /// </summary>
    public DateTime UpdateDate { get; set; }

    /// <summary>
    /// Gets or sets the security stamp, which changes whenever the credentials change.
    /// </summary>
    public string? SecurityStamp { get; set; }

    /// <summary>
    /// Gets or sets the serialized profile data of the external member.
    /// </summary>
    public string? ProfileData { get; set; }
}
