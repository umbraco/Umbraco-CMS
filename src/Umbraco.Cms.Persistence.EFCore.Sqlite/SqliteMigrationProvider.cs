using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Extensions;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Migrations;
using Umbraco.Cms.Persistence.EFCore.Migrations;

namespace Umbraco.Cms.Persistence.EFCore.Sqlite;

/// <summary>
/// Provides SQLite-specific migration functionality for Umbraco's EF Core database context.
/// </summary>
public class SqliteMigrationProvider : IMigrationProvider
{
    private readonly IDbContextFactory<UmbracoDbContext> _dbContextFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteMigrationProvider"/> class.
    /// </summary>
    /// <param name="dbContextFactory">The factory for creating database context instances.</param>
    public SqliteMigrationProvider(IDbContextFactory<UmbracoDbContext> dbContextFactory)
        => _dbContextFactory = dbContextFactory;

    /// <inheritdoc />
    public string ProviderName => Constants.ProviderNames.SQLite;

    /// <inheritdoc />
    public async Task MigrateAsync(EFCoreMigration migration)
    {
        UmbracoDbContext context = await _dbContextFactory.CreateDbContextAsync();
        await context.MigrateDatabaseAsync(GetMigrationType(migration));
    }

    /// <inheritdoc />
    public async Task MigrateAllAsync()
    {
        UmbracoDbContext context = await _dbContextFactory.CreateDbContextAsync();

        if (context.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("Cannot migrate all when a transaction is active.");
        }

        await context.Database.MigrateAsync();
    }

    private static Type GetMigrationType(EFCoreMigration migration) =>
        migration switch
        {
            EFCoreMigration.InitialCreate => typeof(Migrations.InitialCreate),
            EFCoreMigration.AddOpenIddict => typeof(Migrations.AddOpenIddict),
            EFCoreMigration.UpdateOpenIddictToV5 => typeof(Migrations.UpdateOpenIddictToV5),
            EFCoreMigration.UpdateOpenIddictToV7 => typeof(Migrations.UpdateOpenIddictToV7),
            EFCoreMigration.AddWebhookDto => typeof(Migrations.AddWebhookDto),
            EFCoreMigration.AddLastSyncedDto => typeof(Migrations.AddLastSyncedDto),
            EFCoreMigration.AddKeyValueDto => typeof(Migrations.AddKeyValueDto),
            EFCoreMigration.SqliteCollation => typeof(Migrations.SqliteCollation),
            EFCoreMigration.AddLanguageDto => typeof(Migrations.AddLanguageDto),
            EFCoreMigration.AddAuditDtos => typeof(Migrations.AddAuditDtos),
            EFCoreMigration.AddLongRunningOperationDto => typeof(Migrations.AddLongRunningOperationDto),
            EFCoreMigration.AddRelationDtos => typeof(Migrations.AddRelationDtos),
            EFCoreMigration.AddContentVersionCleanupPolicyDto => typeof(Migrations.AddContentVersionCleanupPolicyDto),
            EFCoreMigration.AddPublicAccessDto => typeof(Migrations.AddPublicAccessDto),
            EFCoreMigration.AddDistributedJobDto => typeof(Migrations.AddDistributedJobDto),
            EFCoreMigration.AddDomainDto => typeof(Migrations.AddDomainDto),
            EFCoreMigration.AddConsentDto => typeof(Migrations.AddConsentDto),
            EFCoreMigration.AddDictionaryDto => typeof(Migrations.AddDictionaryDtos),
            EFCoreMigration.AddContentTypeDtos => typeof(Migrations.AddContentTypeDtos),
            EFCoreMigration.MemberPropertyTypeToEFCore => typeof(Migrations.MemberPropertyTypeToEFCore),
            EFCoreMigration.AddRedirectUrlDto => typeof(Migrations.AddRedirectUrlDto),
            EFCoreMigration.ReconcileDocumentRepositoryModel => typeof(Migrations.ReconcileDocumentRepositoryModel),
            EFCoreMigration.AddTemplateDto => typeof(Migrations.AddTemplateDto),
            EFCoreMigration.RemoveUserGroupDefaultPermissionsFromModel => typeof(Migrations.RemoveUserGroupDefaultPermissionsFromModel),
            EFCoreMigration.AddHasAccessToInvariantForVariantToModel => typeof(Migrations.AddHasAccessToInvariantForVariantToModel),
            EFCoreMigration.AddElementDtos => typeof(Migrations.AddElementDtos),
            EFCoreMigration.AddIncludeInvariantForVariantToContentScheduleModel => typeof(Migrations.AddIncludeInvariantForVariantToContentScheduleModel),
            EFCoreMigration.AddMediaVersionDto => typeof(Migrations.AddMediaVersionDto),
            EFCoreMigration.RemoveUniqueIndexFilters => typeof(Migrations.RemoveUniqueIndexFilters),
            EFCoreMigration.AddMemberDtos => typeof(Migrations.AddMemberDtos),
            _ => throw new ArgumentOutOfRangeException(nameof(migration), $@"Not expected migration value: {migration}")
        };
}
