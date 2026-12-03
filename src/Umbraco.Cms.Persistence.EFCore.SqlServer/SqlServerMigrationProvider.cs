using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Extensions;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Migrations;
using Umbraco.Cms.Persistence.EFCore.Migrations;

namespace Umbraco.Cms.Persistence.EFCore.SqlServer;

/// <summary>
/// Provides SQL Server-specific migration functionality for Umbraco's EF Core database context.
/// </summary>
public class SqlServerMigrationProvider : IMigrationProvider
{
    private readonly IDbContextFactory<UmbracoDbContext> _dbContextFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlServerMigrationProvider"/> class.
    /// </summary>
    /// <param name="dbContextFactory">The factory for creating database context instances.</param>
    public SqlServerMigrationProvider(IDbContextFactory<UmbracoDbContext> dbContextFactory) => _dbContextFactory = dbContextFactory;

    /// <inheritdoc />
    public string ProviderName => Constants.ProviderNames.SQLServer;

    /// <inheritdoc />
    public async Task MigrateAsync(EFCoreMigration migration)
    {
        Type? migrationType = GetMigrationType(migration);
        if (migrationType is null)
        {
            return;
        }

        UmbracoDbContext context = await _dbContextFactory.CreateDbContextAsync();
        await context.MigrateDatabaseAsync(migrationType);
    }

    /// <inheritdoc />
    public async Task MigrateAllAsync()
    {
        UmbracoDbContext context = await _dbContextFactory.CreateDbContextAsync();
        await context.Database.MigrateAsync();
    }

    private static Type? GetMigrationType(EFCoreMigration migration) =>
        migration switch
        {
            EFCoreMigration.InitialCreate => typeof(Migrations.InitialCreate),
            EFCoreMigration.AddOpenIddict => typeof(Migrations.AddOpenIddict),
            EFCoreMigration.UpdateOpenIddictToV5 => typeof(Migrations.UpdateOpenIddictToV5),
            EFCoreMigration.UpdateOpenIddictToV7 => typeof(Migrations.UpdateOpenIddictToV7),
            EFCoreMigration.AddWebhookDto => typeof(Migrations.AddWebhookDto),
            EFCoreMigration.AddLastSyncedDto => typeof(Migrations.AddLastSyncedDto),
            EFCoreMigration.AddKeyValueDto => typeof(Migrations.AddKeyValueDto),
            EFCoreMigration.SqliteCollation => null, // SQLite-only migration, no-op on SQL Server
            EFCoreMigration.AddLanguageDto => typeof(Migrations.AddLanguageDto),
            EFCoreMigration.AddDomainDto => typeof(Migrations.AddDomainDto),
            EFCoreMigration.AddAuditDtos => typeof(Migrations.AddAuditDtos),
            EFCoreMigration.AddLongRunningOperationDto => typeof(Migrations.AddLongRunningOperationDto),
            EFCoreMigration.AddRelationDtos => typeof(Migrations.AddRelationDtos),
            EFCoreMigration.AddContentVersionCleanupPolicyDto => typeof(Migrations.AddContentVersionCleanupPolicyDto),
            EFCoreMigration.AddPublicAccessDto => typeof(Migrations.AddPublicAccessDto),
            EFCoreMigration.AddDistributedJobDto => typeof(Migrations.AddDistributedJobDto),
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
