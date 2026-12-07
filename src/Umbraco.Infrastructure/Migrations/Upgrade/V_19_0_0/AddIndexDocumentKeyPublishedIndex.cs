// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Infrastructure.Persistence.Dtos;

namespace Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_0_0;

/// <summary>
/// Adds the index that search index documents are looked up by to <see cref="IndexDocumentDto"/> tables created before it
/// was part of the table definition.
/// </summary>
public class AddIndexDocumentKeyPublishedIndex : AsyncMigrationBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddIndexDocumentKeyPublishedIndex"/> class.
    /// </summary>
    /// <param name="context">The migration context.</param>
    public AddIndexDocumentKeyPublishedIndex(IMigrationContext context)
        : base(context)
    {
    }

    /// <inheritdoc/>
    protected override Task MigrateAsync()
    {
        if (IndexExists(IndexDocumentDto.KeyPublishedIndexName) is false)
        {
            CreateIndex<IndexDocumentDto>(IndexDocumentDto.KeyPublishedIndexName);
        }

        return Task.CompletedTask;
    }
}
