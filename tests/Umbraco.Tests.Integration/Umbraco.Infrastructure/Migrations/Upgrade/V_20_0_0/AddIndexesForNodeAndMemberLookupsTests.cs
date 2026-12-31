using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_20_0_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_20_0_0;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddIndexesForNodeAndMemberLookupsTests : UmbracoIntegrationTest
{
    private const string PreviousNodeIndexName = "IX_" + NodeDto.TableName + "_parentId_nodeObjectType";

    private static readonly (string Table, string Index)[] _indexes =
    [
        (NodeDto.TableName, NodeDto.ParentIdNodeObjectTypeSortOrderIndexName),
        (MemberDto.TableName, MemberDto.EmailIndexName),
        (RelationDto.TableName, RelationDto.ChildIdIndexName),
        (ContentScheduleDto.TableName, ContentScheduleDto.NodeIdIndexName),
        (ContentScheduleDto.TableName, ContentScheduleDto.ActionDateIndexName),
        (RedirectUrlDto.TableName, RedirectUrlDto.ContentKeyIndexName),
        (User2NodeNotifyDto.TableName, User2NodeNotifyDto.NodeIdIndexName),
        (UserStartNodeDto.TableName, UserStartNodeDto.StartNodeIndexName),
    ];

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
    public void Fresh_Install_Has_The_Indexes()
    {
        string[] indexNames = GetDefinedIndexNames();

        Assert.That(indexNames, Is.SupersetOf(_indexes.Select(x => x.Index)));
        Assert.That(indexNames, Has.No.Member(PreviousNodeIndexName));
    }

    [Test]
    public async Task Can_Create_The_Indexes_And_Remove_The_Previous_Node_Index_On_Upgrade()
    {
        RestorePreviousSchema();
        string[] arrangedIndexNames = GetDefinedIndexNames();
        Assert.That(
            arrangedIndexNames,
            Has.None.AnyOf(_indexes.Select(x => x.Index).ToArray()),
            "Arrange failed: the indexes should have been dropped.");
        Assert.That(arrangedIndexNames, Has.Member(PreviousNodeIndexName), "Arrange failed: the previous node index should exist.");

        ExecutedMigrationPlan result = await ExecuteMigration();

        // The upgrader captures rather than throws migration exceptions, so a plan that failed would otherwise
        // go unnoticed here.
        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
        string[] indexNames = GetDefinedIndexNames();
        Assert.That(indexNames, Is.SupersetOf(_indexes.Select(x => x.Index)));
        Assert.That(indexNames, Has.No.Member(PreviousNodeIndexName));
    }

    [Test]
    public async Task Can_Run_When_The_Indexes_Already_Exist()
    {
        ExecutedMigrationPlan result = await ExecuteMigration();

        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
        Assert.That(GetDefinedIndexNames(), Is.SupersetOf(_indexes.Select(x => x.Index)));
    }

    private async Task<ExecutedMigrationPlan> ExecuteMigration()
    {
        var upgrader = new Upgrader(
            new MigrationPlan("AddIndexesForNodeAndMemberLookupsTest")
                .From(string.Empty)
                .To<AddIndexesForNodeAndMemberLookups>("done"));

        return await upgrader.ExecuteAsync(MigrationPlanExecutor, ScopeProvider, Mock.Of<IKeyValueService>());
    }

    private string[] GetDefinedIndexNames()
    {
        using IUmbracoDatabase db = UmbracoDatabaseFactory.CreateDatabase();
        return db.SqlContext.SqlSyntax.GetDefinedIndexes(db).Select(x => x.Item2).Distinct().ToArray();
    }

    private void RestorePreviousSchema()
    {
        using IUmbracoDatabase db = UmbracoDatabaseFactory.CreateDatabase();
        ISqlSyntaxProvider syntax = db.SqlContext.SqlSyntax;
        foreach ((string table, string index) in _indexes)
        {
            db.Execute(string.Format(syntax.DropIndex, syntax.GetQuotedName(index), syntax.GetQuotedTableName(table)));
        }

        db.Execute(
            $"CREATE INDEX {syntax.GetQuotedName(PreviousNodeIndexName)} ON {syntax.GetQuotedTableName(NodeDto.TableName)} " +
            $"({syntax.GetQuotedColumnName(NodeDto.ParentIdColumnName)}, {syntax.GetQuotedColumnName(NodeDto.NodeObjectTypeColumnName)})");
    }
}
