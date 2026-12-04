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
    /// <summary>
    /// The name of the external login table.
    /// </summary>
    public const string TableName = Constants.DatabaseSchema.Tables.ExternalLogin;

    /// <summary>
    /// The name of the primary key column.
    /// </summary>
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNameId;

    /// <summary>
    /// The name of the column holding the key of the user or member the login belongs to.
    /// </summary>
    public const string UserOrMemberKeyColumnName = "userOrMemberKey";

    /// <summary>
    /// The name of the column holding the name of the login provider.
    /// </summary>
    public const string LoginProviderColumnName = "loginProvider";

    /// <summary>
    /// The name of the column holding the key the provider assigned to the login.
    /// </summary>
    public const string ProviderKeyColumnName = "providerKey";

    /// <summary>
    /// The name of the column holding the date the login was created.
    /// </summary>
    public const string CreateDateColumnName = "createDate";

    /// <summary>
    /// The name of the column holding the provider's data about the login.
    /// </summary>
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
