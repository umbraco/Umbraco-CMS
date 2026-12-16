using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_1_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Persistence.EFCore;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
/// Tests that <see cref="AddOpenIddictTokenCreationDateIndex" /> adds the creation date index to an existing
/// OpenIddict tokens table, matching a clean install.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddOpenIddictTokenCreationDateIndexTests : UmbracoDbContextIntegrationTest
{
    private const string TokensTableName = "umbracoOpenIddictTokens";
    private const string IndexName = "IX_umbracoOpenIddictTokens_CreationDate";

    [Test]
    public void Clean_Install_Has_The_Index()
        => Assert.That(CreationDateIndexExists(), Is.True);

    [Test]
    public async Task Adds_The_Index_When_It_Is_Missing()
    {
        await RollBackToPreviousEFCoreMigrationAsync();
        Assert.That(CreationDateIndexExists(), Is.False);

        await ExecuteMigrationAsync();

        Assert.That(CreationDateIndexExists(), Is.True);
    }

    [Test]
    public async Task Succeeds_When_The_Index_Already_Exists()
    {
        await ExecuteMigrationAsync();

        Assert.That(CreationDateIndexExists(), Is.True);
    }

    private async Task RollBackToPreviousEFCoreMigrationAsync()
    {
        await using UmbracoDbContext context = await DbContextFactory.CreateDbContextAsync();

        // The migration IDs differ per database provider, so find the migration before this one by name.
        var migrations = context.Database.GetMigrations().ToList();
        var index = migrations.FindIndex(x => x.EndsWith($"_{nameof(AddOpenIddictTokenCreationDateIndex)}"));
        Assert.That(index, Is.GreaterThan(0), "The EF Core migration was not found.");

        await context.MigrateDatabaseAsync(migrations[index - 1]);
    }

    private bool CreationDateIndexExists()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;

        return database.SqlContext.SqlSyntax.GetDefinedIndexes(database)
            .Any(x => x.Item1.InvariantEquals(TokensTableName) && x.Item2.InvariantEquals(IndexName));
    }

    private async Task ExecuteMigrationAsync()
    {
        MigrationPlan plan = new MigrationPlan(nameof(AddOpenIddictTokenCreationDateIndexTests))
            .From(string.Empty)
            .To<AddOpenIddictTokenCreationDateIndex>("done");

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
