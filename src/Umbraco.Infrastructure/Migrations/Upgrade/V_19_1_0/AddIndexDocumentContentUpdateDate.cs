// Copyright (c) Umbraco.
// See LICENSE for more details.

using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
/// Migration to add the content update date stamp to the search index document table, and stamp the existing
/// documents with the current update date of their content.
/// </summary>
/// <remarks>
/// Existing documents are treated as valid: they are stamped with the update date the content has now, so they are
/// reused until the content changes. Documents whose content no longer exists stay unstamped.
/// </remarks>
public class AddIndexDocumentContentUpdateDate : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddIndexDocumentContentUpdateDate"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddIndexDocumentContentUpdateDate(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc/>
    protected override Task MigrateAsync()
    {
        AddColumn<IndexDocumentDto>(IndexDocumentDto.ContentUpdateDateColumnName);

        var document = Constants.DatabaseSchema.Tables.IndexDocument;
        var stamp = SqlSyntax.GetQuotedColumnName(IndexDocumentDto.ContentUpdateDateColumnName);
        var documentKey = SqlSyntax.GetQuotedColumnName("key");
        var versionDate = SqlSyntax.GetQuotedColumnName(ContentVersionDto.VersionDateColumnName);
        var current = SqlSyntax.GetQuotedColumnName("current");
        var nodeId = SqlSyntax.GetQuotedColumnName(Constants.DatabaseSchema.Columns.NodeIdName);
        var nodeKey = SqlSyntax.GetQuotedColumnName(Constants.DatabaseSchema.Columns.UniqueIdName);
        var id = SqlSyntax.GetQuotedColumnName(Constants.DatabaseSchema.Columns.PrimaryKeyNameId);

        // Content (documents, media, members, elements) keeps its update date on its current content version. Documents
        // whose content no longer exists keep the default, which marks them as unstamped and so stale.
        Database.Execute(
            new Sql(
                $"UPDATE {document} SET {stamp} = COALESCE((" +
                $"SELECT cv.{versionDate} FROM {Constants.DatabaseSchema.Tables.ContentVersion} cv " +
                $"INNER JOIN {Constants.DatabaseSchema.Tables.Node} n ON n.{id} = cv.{nodeId} " +
                $"WHERE n.{nodeKey} = {document}.{documentKey} AND cv.{current} = 1), {stamp}) " +
                $"WHERE {stamp} = '{IndexDocumentDto.UnstampedContentUpdateDate}'"));

        return Task.CompletedTask;
    }
}
