using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

/// <summary>
/// A row of the external login table, which links a user or member to a login at an external provider.
/// </summary>
[EntityTypeConfiguration(typeof(ExternalLoginDtoConfiguration))]
public class ExternalLoginDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.ExternalLogin;
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNameId;
    public const string UserOrMemberKeyColumnName = "userOrMemberKey";
    public const string LoginProviderColumnName = "loginProvider";
    public const string ProviderKeyColumnName = "providerKey";
    public const string CreateDateColumnName = "createDate";
    public const string UserDataColumnName = "userData";

    /// <summary>
    /// Gets or sets the identifier of the external login.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the key of the user or member the login belongs to.
    /// </summary>
    public Guid UserOrMemberKey { get; set; }

    /// <summary>
    /// Gets or sets the name of the external provider.
    /// </summary>
    public string LoginProvider { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the key the provider uses to identify the login.
    /// </summary>
    public string ProviderKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the external login was created.
    /// </summary>
    public DateTime CreateDate { get; set; }

    /// <summary>
    /// Gets or sets arbitrary data the provider returned for the login.
    /// </summary>
    public string? UserData { get; set; }
}
