using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

/// <summary>
/// A row of the external login token table, which holds a named token an external provider issued for a login.
/// </summary>
[EntityTypeConfiguration(typeof(ExternalLoginTokenDtoConfiguration))]
public class ExternalLoginTokenDto
{
    /// <summary>
    /// The name of the external login token table.
    /// </summary>
    public const string TableName = Constants.DatabaseSchema.Tables.ExternalLoginToken;

    /// <summary>
    /// The name of the primary key column.
    /// </summary>
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNameId;

    /// <summary>
    /// The name of the column holding the identifier of the external login the token belongs to.
    /// </summary>
    public const string ExternalLoginIdColumnName = "externalLoginId";

    /// <summary>
    /// The name of the column holding the token's name.
    /// </summary>
    public const string NameColumnName = "name";

    /// <summary>
    /// The name of the column holding the token's value.
    /// </summary>
    public const string ValueColumnName = "value";

    /// <summary>
    /// The name of the column holding the date the token was created.
    /// </summary>
    public const string CreateDateColumnName = "createDate";

    /// <summary>
    /// Gets or sets the identifier of the token.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the external login the token belongs to.
    /// </summary>
    public int ExternalLoginId { get; set; }

    /// <summary>
    /// Gets or sets the name of the token.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the value of the token.
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the token was created.
    /// </summary>
    public DateTime CreateDate { get; set; }
}
