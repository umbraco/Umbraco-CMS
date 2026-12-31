using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_0_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_19_0_0;

/// <summary>
/// Tests that <see cref="AddIndexDocumentKeyPublishedIndex" /> adds the key/published lookup index to an existing
/// index document table, matching a clean install.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddIndexDocumentKeyPublishedIndexTests : UmbracoIntegrationTest
{
    [Test]
    public void Clean_Install_Has_The_Index()
        => Assert.That(KeyPublishedIndexExists(), Is.True);

    [Test]
    public async Task Adds_The_Index_When_It_Is_Missing()
    {
        DropKeyPublishedIndex();
        Assert.That(KeyPublishedIndexExists(), Is.False);

        await ExecuteMigrationAsync();

        Assert.That(KeyPublishedIndexExists(), Is.True);
    }

    [Test]
    public async Task Succeeds_When_The_Index_Already_Exists()
    {
        await ExecuteMigrationAsync();

        Assert.That(KeyPublishedIndexExists(), Is.True);
    }

    private void DropKeyPublishedIndex()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;

        database.Execute(string.Format(
            sqlSyntax.DropIndex,
            sqlSyntax.GetQuotedName(IndexDocumentDto.KeyPublishedIndexName),
            sqlSyntax.GetQuotedTableName(IndexDocumentDto.TableName)));

        scope.Complete();
    }

    private bool KeyPublishedIndexExists()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;

        return database.SqlContext.SqlSyntax.GetDefinedIndexes(database)
            .Any(x => x.Item2.InvariantEquals(IndexDocumentDto.KeyPublishedIndexName));
    }

    private async Task ExecuteMigrationAsync()
    {
        MigrationPlan plan = new MigrationPlan(nameof(AddIndexDocumentKeyPublishedIndexTests))
            .From(string.Empty)
            .To<AddIndexDocumentKeyPublishedIndex>("done");

        var executor = new MigrationPlanExecutor(
            GetRequiredService<ICoreScopeProvider>(),
            ScopeAccessor,
            LoggerFactory,
            GetRequiredService<IMigrationBuilder>(),
            GetRequiredService<IUmbracoDatabaseFactory>(),
            GetRequiredService<IDatabaseCacheRebuilder>(),
            GetRequiredService<DistributedCache>(),
            Mock.Of<IKeyValueService>(),
            GetRequiredService<IServiceScopeFactory>(),
            AppCaches.NoCache,
            GetRequiredService<IPublishedContentTypeFactory>());

        ExecutedMigrationPlan result = await executor.ExecutePlanAsync(plan, string.Empty);

        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
    }
}
