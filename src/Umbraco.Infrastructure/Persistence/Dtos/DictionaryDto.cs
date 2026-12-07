using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos;

/// <summary>
/// Data transfer object representing a dictionary item in the Umbraco CMS database.
/// Used for persisting and retrieving dictionary entries, typically for localization or multilingual support.
/// </summary>
/// <remarks>public as required to be accessible from Deploy for the RepairDictionaryIdsWorkItem.</remarks>
[TableName(TableName)]
[PrimaryKey(PrimaryKeyColumnName)]
[ExplicitColumns]
public class DictionaryDto
{
    public const string TableName = Constants.DatabaseSchema.Tables.DictionaryEntry;
    public const string PrimaryKeyColumnName = Constants.DatabaseSchema.Columns.PrimaryKeyNamePk;
    public const string UniqueIdColumnName = "id"; // More commonly we use `uniqueId` for `uniqueidentifer` database fields, but it's correct for this table to use "id", as that's the name the field was given for this table when it was added.
    public const string NodeIdColumnName = Constants.DatabaseSchema.Columns.NodeIdName;

    /// <summary>
    /// The name of the foreign key from <see cref="NodeId"/> to the node table.
    /// </summary>
    public const string NodeIdForeignKeyName = "FK_" + TableName + "_" + NodeDto.TableName + "_" + NodeDto.PrimaryKeyColumnName;

    /// <summary>
    /// The name of the unique index on <see cref="NodeId"/>.
    /// </summary>
    public const string NodeIdIndexName = "IX_" + TableName + "_" + NodeIdColumnName;

    /// <summary>
    /// Gets or sets the primary key of the dictionary entry.
    /// </summary>
    [Column(PrimaryKeyColumnName)]
    [PrimaryKeyColumn]
    public int PrimaryKey { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the node that places the dictionary item in the tree.
    /// </summary>
    /// <remarks>
    /// Nullable because SQLite cannot make a column added to an existing table non-nullable; every dictionary item has a node.
    /// </remarks>
    [Column(NodeIdColumnName)]
    [NullSetting(NullSetting = NullSettings.Null)]
    [ForeignKey(typeof(NodeDto), Name = NodeIdForeignKeyName)]
    [Index(IndexTypes.UniqueNonClustered, Name = NodeIdIndexName)]
    public int? NodeId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier for the dictionary item.
    /// </summary>
    [Column(UniqueIdColumnName)]
    [Index(IndexTypes.UniqueNonClustered)]
    public Guid UniqueId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the parent dictionary item, or <c>null</c> if this item has no parent.
    /// </summary>
    /// <remarks>
    /// The tree structure is held by the node; this column mirrors the parent when it is a dictionary item.
    /// </remarks>
    // TODO (V21): Remove the column; the tree parent is held by the node.
    [Column("parent")]
    [NullSetting(NullSetting = NullSettings.Null)]
    [ForeignKey(typeof(DictionaryDto), Column = UniqueIdColumnName)]
    [Index(IndexTypes.NonClustered, Name = "IX_" + TableName + "_Parent")]
    public Guid? Parent { get; set; }

    /// <summary>
    /// Gets or sets the unique key for the dictionary item.
    /// </summary>
    [Column("key")]
    [Length(450)]
    [Index(IndexTypes.UniqueNonClustered, Name = "IX_" + TableName + "_key")]
    public string Key { get; set; } = null!;

    /// <summary>
    /// Gets or sets the collection of language-specific text DTOs associated with this dictionary entry.
    /// </summary>
    [ResultColumn]
    [Reference(ReferenceType.Many, ColumnName = nameof(UniqueId), ReferenceMemberName = nameof(LanguageTextDto.UniqueId))]
    public List<LanguageTextDto> LanguageTextDtos { get; set; } = [];
}
