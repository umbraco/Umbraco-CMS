using Microsoft.Extensions.DependencyInjection;
using Moq;
using NPoco;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V17_10_0;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddEnvironmentIdentifierTests : UmbracoIntegrationTest
{
    private IMigrationBuilder MigrationBuilder => GetRequiredService<IMigrationBuilder>();

    private IUmbracoDatabaseFactory UmbracoDatabaseFactory => GetRequiredService<IUmbracoDatabaseFactory>();

    private IServiceScopeFactory ServiceScopeFactory => GetRequiredService<IServiceScopeFactory>();

    private DistributedCache DistributedCache => GetRequiredService<DistributedCache>();

    private IDatabaseCacheRebuilder DatabaseCacheRebuilder => GetRequiredService<IDatabaseCacheRebuilder>();

    private IPublishedContentTypeFactory PublishedContentTypeFactory => GetRequiredService<IPublishedContentTypeFactory>();

    private IMigrationPlanExecutor MigrationPlanExecutor => new MigrationPlanExecutor(
        ScopeProvider,
        ScopeAccessor,
        LoggerFactory,
        MigrationBuilder,
        UmbracoDatabaseFactory,
        DatabaseCacheRebuilder,
        DistributedCache,
        Mock.Of<IKeyValueService>(),
        ServiceScopeFactory,
        AppCaches.NoCache,
        PublishedContentTypeFactory);

    [Test]
    public void New_Installs_Include_An_Environment_Identifier()
        => Assert.That(GetEnvironmentIdentifiers(), Has.Count.EqualTo(1).And.All.Matches<string?>(IsNonEmptyGuid));

    [Test]
    public async Task Can_Add_The_Environment_Identifier_When_Missing()
    {
        using (IUmbracoDatabase db = UmbracoDatabaseFactory.CreateDatabase())
        {
            db.Execute(db.SqlContext.Sql()
                .Delete<KeyValueDto>()
                .Where<KeyValueDto>(x => x.Key == Constants.Telemetry.EnvironmentIdentifierKey));
        }

        Assert.That(GetEnvironmentIdentifiers(), Is.Empty, "Arrange failed: the environment identifier should have been removed.");

        ExecutedMigrationPlan result = await ExecuteMigration();

        Assert.Multiple(() =>
        {
            Assert.That(result.Successful, Is.True);
            Assert.That(GetEnvironmentIdentifiers(), Has.Count.EqualTo(1).And.All.Matches<string?>(IsNonEmptyGuid));
        });
    }

    [Test]
    public async Task Keeps_An_Existing_Environment_Identifier()
    {
        string? existingIdentifier = GetEnvironmentIdentifiers().Single();

        ExecutedMigrationPlan result = await ExecuteMigration();

        Assert.Multiple(() =>
        {
            Assert.That(result.Successful, Is.True);
            Assert.That(GetEnvironmentIdentifiers(), Is.EqualTo(new[] { existingIdentifier }));
        });
    }

    private static bool IsNonEmptyGuid(string? value)
        => Guid.TryParse(value, out Guid guid) && guid != Guid.Empty;

    private async Task<ExecutedMigrationPlan> ExecuteMigration()
    {
        var upgrader = new Upgrader(
            new MigrationPlan("AddEnvironmentIdentifierTest")
                .From(string.Empty)
                .To<AddEnvironmentIdentifier>("done"));

        return await upgrader.ExecuteAsync(MigrationPlanExecutor, ScopeProvider, Mock.Of<IKeyValueService>());
    }

    private List<string?> GetEnvironmentIdentifiers()
    {
        using IUmbracoDatabase db = UmbracoDatabaseFactory.CreateDatabase();
        Sql<ISqlContext> sql = db.SqlContext.Sql()
            .Select<KeyValueDto>()
            .From<KeyValueDto>()
            .Where<KeyValueDto>(x => x.Key == Constants.Telemetry.EnvironmentIdentifierKey);
        return db.Fetch<KeyValueDto>(sql).Select(x => x.Value).ToList();
    }
}
