using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Install;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_20_0_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_20_0_0;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ContentTypeVersionCleanupPolicyMigrationTests : UmbracoIntegrationTest
{
    private const string ColumnName = "versionCleanupPolicy";

    private const string PremigrationStateBeforeColumn = "{95FF082D-6555-45C5-8B0D-112CB150060B}";

    private const string MainStateBeforeMove = "{D7F535B6-B079-4196-ABED-A8E4998AE143}";

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    [Test]
    public async Task Premigrations_Add_The_Column_When_Upgrading_From_Before_It_Existed()
    {
        DropColumn();

        await ExecutePlanAsync(new UmbracoPremigrationPlan(), PremigrationStateBeforeColumn);

        await using IScope scope = ScopeProvider.CreateScope(autoComplete: true);
        var table = scope.SqlContext.SqlSyntax.GetQuotedTableName(Constants.DatabaseSchema.Tables.ContentType);
        var column = scope.SqlContext.SqlSyntax.GetQuotedColumnName(ColumnName);
        Assert.DoesNotThrow(() => scope.Database.ExecuteScalar<int>($"SELECT COUNT({column}) FROM {table}"));
    }

    [Test]
    public async Task Main_Plan_Moves_The_Legacy_Policies_And_Drops_The_Table_Without_The_Premigration()
    {
        IContentType contentType = ContentTypeBuilder.CreateBasicContentType();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        DropColumn();
        CreateLegacyPolicy(contentType.Id);

        await ExecutePlanAsync(new UmbracoPlan(GetRequiredService<IUmbracoVersion>()), MainStateBeforeMove);

        await using IScope scope = ScopeProvider.CreateScope(autoComplete: true);
        var syntax = scope.SqlContext.SqlSyntax;
        var json = scope.Database.ExecuteScalar<string>(
            $"SELECT {syntax.GetQuotedColumnName(ColumnName)} FROM {syntax.GetQuotedTableName(Constants.DatabaseSchema.Tables.ContentType)} WHERE {syntax.GetQuotedColumnName("nodeId")} = @0",
            contentType.Id);

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo("{\"preventCleanup\":true,\"keepWithin\":\"P3D\"}"));
            Assert.That(syntax.DoesTableExist(scope.Database, LegacyContentVersionCleanupPolicyDto.TableName), Is.False);
        });
    }

    private void CreateLegacyPolicy(int contentTypeId)
    {
        using IScope scope = ScopeProvider.CreateScope();
        new DatabaseSchemaCreator(
                scope.Database,
                LoggerFactory.CreateLogger<DatabaseSchemaCreator>(),
                LoggerFactory,
                GetRequiredService<IUmbracoVersion>(),
                GetRequiredService<IEventAggregator>(),
                Mock.Of<IOptionsMonitor<InstallDefaultDataSettings>>(x => x.CurrentValue == new InstallDefaultDataSettings()))
            .CreateTable<LegacyContentVersionCleanupPolicyDto>();
        scope.Database.Insert(new LegacyContentVersionCleanupPolicyDto
        {
            ContentTypeId = contentTypeId,
            PreventCleanup = true,
            KeepAllVersionsNewerThanDays = 3,
            KeepLatestVersionPerDayForDays = -1,
            Updated = DateTime.UtcNow,
        });
        scope.Complete();
    }

    private async Task ExecutePlanAsync(MigrationPlan plan, string fromState)
    {
        var executor = new MigrationPlanExecutor(
            GetRequiredService<ICoreScopeProvider>(),
            ScopeAccessor,
            LoggerFactory,
            GetRequiredService<IMigrationBuilder>(),
            GetRequiredService<IUmbracoDatabaseFactory>(),
            Mock.Of<IDatabaseCacheRebuilder>(),
            GetRequiredService<DistributedCache>(),
            Mock.Of<IKeyValueService>(),
            GetRequiredService<IServiceScopeFactory>(),
            GetRequiredService<AppCaches>(),
            GetRequiredService<IPublishedContentTypeFactory>());

        ExecutedMigrationPlan result = await executor.ExecutePlanAsync(plan, fromState);

        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
    }

    private void DropColumn()
    {
        using IScope scope = ScopeProvider.CreateScope();
        var table = scope.SqlContext.SqlSyntax.GetQuotedTableName(Constants.DatabaseSchema.Tables.ContentType);
        var column = scope.SqlContext.SqlSyntax.GetQuotedColumnName(ColumnName);
        scope.Database.Execute($"ALTER TABLE {table} DROP COLUMN {column}");
        scope.Complete();
    }
}
