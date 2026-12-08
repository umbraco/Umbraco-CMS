// Copyright (c) Umbraco.
// See LICENSE for more details.

using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos;

/// <summary>
/// Represents a persisted search index document, used by Umbraco Search for change detection.
/// </summary>
[TableName(TableName)]
[PrimaryKey(PrimaryKeyColumnName)]
[ExplicitColumns]
public sealed class IndexDocumentDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.IndexDocument;
    public const string PrimaryKeyColumnName = "id";
    public const string ContentUpdateDateColumnName = "contentUpdateDate";

    /// <summary>
    /// The column default, and the value migrations match on, for a document that is not stamped (the Unix epoch).
    /// </summary>
    /// <remarks>
    /// SQL Server reads a <c>yyyy-MM-dd</c> literal for <c>datetime</c> according to the session's date format, so the
    /// day and month must stay equal for it to be read the same way everywhere.
    /// </remarks>
    public const string UnstampedContentUpdateDate = "1970-01-01 00:00:00";

    /// <summary>
    /// Gets or sets the unique identifier for the index document.
    /// </summary>
    [Column(PrimaryKeyColumnName)]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the key of the content item the document was indexed for.
    /// </summary>
    [Column("key")]
    public required Guid Key { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the document represents the published state of the content item.
    /// </summary>
    [Column("published")]
    public required bool Published { get; set; }

    /// <summary>
    /// Gets or sets the serialized index field data.
    /// </summary>
    [Column("fields")]
    public required byte[] Fields { get; set; }

    /// <summary>
    /// Gets or sets the update date of the content item the document was collected from. Defaults to the Unix epoch,
    /// which marks a document that is not stamped.
    /// </summary>
    [Column(ContentUpdateDateColumnName)]
    [Constraint(Default = UnstampedContentUpdateDate)]
    public DateTime ContentUpdateDate { get; set; }
}
