using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

/// <summary>
/// A row of the member table, which extends a content node with the member's credentials and account state.
/// </summary>
[EntityTypeConfiguration(typeof(MemberDtoConfiguration))]
public class MemberDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.Member;
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.NodeIdName;
    public const string EmailColumnName = "Email";
    public const string LoginNameColumnName = "LoginName";
    public const string PasswordColumnName = "Password";
    public const string PasswordConfigColumnName = "passwordConfig";
    public const string SecurityStampTokenColumnName = "securityStampToken";
    public const string EmailConfirmedDateColumnName = "emailConfirmedDate";
    public const string FailedPasswordAttemptsColumnName = "failedPasswordAttempts";
    public const string IsLockedOutColumnName = "isLockedOut";
    public const string IsApprovedColumnName = "isApproved";
    public const string LastLoginDateColumnName = "lastLoginDate";
    public const string LastLockoutDateColumnName = "lastLockoutDate";
    public const string LastPasswordChangeDateColumnName = "lastPasswordChangeDate";

    /// <summary>
    /// Gets or sets the node identifier, shared with the content row.
    /// </summary>
    public int NodeId { get; set; }

    /// <summary>
    /// Gets or sets the email address of the member.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the login name of the member account.
    /// </summary>
    public string LoginName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the hashed password of the member.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the serialized description of how the password was hashed.
    /// </summary>
    public string? PasswordConfig { get; set; }

    /// <summary>
    /// Gets or sets the security stamp, which changes whenever the credentials change.
    /// </summary>
    public string? SecurityStampToken { get; set; }

    /// <summary>
    /// Gets or sets when the email address was confirmed.
    /// </summary>
    public DateTime? EmailConfirmedDate { get; set; }

    /// <summary>
    /// Gets or sets the number of failed password attempts.
    /// </summary>
    public int? FailedPasswordAttempts { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the member is locked out; <c>null</c> means not locked out.
    /// </summary>
    public bool? IsLockedOut { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the member is approved.
    /// </summary>
    public bool IsApproved { get; set; }

    /// <summary>
    /// Gets or sets when the member last logged in.
    /// </summary>
    public DateTime? LastLoginDate { get; set; }

    /// <summary>
    /// Gets or sets when the member was last locked out.
    /// </summary>
    public DateTime? LastLockoutDate { get; set; }

    /// <summary>
    /// Gets or sets when the member last changed their password.
    /// </summary>
    public DateTime? LastPasswordChangeDate { get; set; }
}
