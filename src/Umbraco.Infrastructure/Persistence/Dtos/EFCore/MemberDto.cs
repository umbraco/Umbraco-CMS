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
    /// <summary>
    /// The name of the member table.
    /// </summary>
    public const string TableName = Constants.DatabaseSchema.Tables.Member;

    /// <summary>
    /// The name of the primary key column.
    /// </summary>
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.NodeIdName;

    /// <summary>
    /// The name of the column holding the member's email address.
    /// </summary>
    public const string EmailColumnName = "Email";

    /// <summary>
    /// The name of the column holding the member's login name.
    /// </summary>
    public const string LoginNameColumnName = "LoginName";

    /// <summary>
    /// The name of the column holding the member's hashed password.
    /// </summary>
    public const string PasswordColumnName = "Password";

    /// <summary>
    /// The name of the column holding the configuration of the algorithm that hashed the password.
    /// </summary>
    public const string PasswordConfigColumnName = "passwordConfig";

    /// <summary>
    /// The name of the column holding the member's security stamp.
    /// </summary>
    public const string SecurityStampTokenColumnName = "securityStampToken";

    /// <summary>
    /// The name of the column holding the date the member confirmed their email address.
    /// </summary>
    public const string EmailConfirmedDateColumnName = "emailConfirmedDate";

    /// <summary>
    /// The name of the column holding the number of failed password attempts.
    /// </summary>
    public const string FailedPasswordAttemptsColumnName = "failedPasswordAttempts";

    /// <summary>
    /// The name of the column holding whether the member is locked out.
    /// </summary>
    public const string IsLockedOutColumnName = "isLockedOut";

    /// <summary>
    /// The name of the column holding whether the member is approved.
    /// </summary>
    public const string IsApprovedColumnName = "isApproved";

    /// <summary>
    /// The name of the column holding the date of the member's last login.
    /// </summary>
    public const string LastLoginDateColumnName = "lastLoginDate";

    /// <summary>
    /// The name of the column holding the date of the member's last lockout.
    /// </summary>
    public const string LastLockoutDateColumnName = "lastLockoutDate";

    /// <summary>
    /// The name of the column holding the date the member last changed their password.
    /// </summary>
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
