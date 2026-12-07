using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_19_1_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
///     Tests that <see cref="AddDictionaryItemNodes" /> places existing dictionary items in the node tree,
///     mirroring their parent hierarchy.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddDictionaryItemNodesTests : UmbracoIntegrationTest
{
    private readonly Guid _rootKey = Guid.NewGuid();
    private readonly Guid _childKey = Guid.NewGuid();
    private readonly Guid _grandChildKey = Guid.NewGuid();
    private readonly Guid _secondRootKey = Guid.NewGuid();

    [SetUp]
    public void CreateDictionaryItemsWithoutNodes()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;

        // Before the migration there is no unique index on the node identifier, which every existing item has as null.
        database.Execute(string.Format(sqlSyntax.DropIndex, DictionaryDto.NodeIdIndexName, sqlSyntax.GetQuotedTableName(DictionaryDto.TableName)));

        InsertDictionaryItem(database, _rootKey, "Root", null);
        InsertDictionaryItem(database, _childKey, "Child", _rootKey);
        InsertDictionaryItem(database, _grandChildKey, "GrandChild", _childKey);
        InsertDictionaryItem(database, _secondRootKey, "AnotherRoot", null);

        scope.Complete();
    }

    [Test]
    public async Task Creates_A_Node_For_Each_Dictionary_Item()
    {
        await ExecuteMigrationAsync();

        Dictionary<Guid, NodeDto> nodes = GetDictionaryItemNodes();
        Dictionary<Guid, int?> nodeIds = GetDictionaryItemNodeIds();

        Assert.Multiple(() =>
        {
            Assert.That(nodes.Keys, Is.EquivalentTo(new[] { _rootKey, _childKey, _grandChildKey, _secondRootKey }));
            foreach (Guid key in nodes.Keys)
            {
                Assert.AreEqual(nodes[key].NodeId, nodeIds[key], $"The dictionary item {key} does not reference its node.");
            }
        });
    }

    [Test]
    public async Task Mirrors_The_Parent_Hierarchy()
    {
        await ExecuteMigrationAsync();

        Dictionary<Guid, NodeDto> nodes = GetDictionaryItemNodes();
        NodeDto root = nodes[_rootKey];
        NodeDto child = nodes[_childKey];
        NodeDto grandChild = nodes[_grandChildKey];

        Assert.Multiple(() =>
        {
            Assert.AreEqual(Constants.System.Root, root.ParentId);
            Assert.AreEqual($"{Constants.System.RootString},{root.NodeId}", root.Path);
            Assert.AreEqual(1, root.Level);
            Assert.AreEqual(root.NodeId, child.ParentId);
            Assert.AreEqual($"{root.Path},{child.NodeId}", child.Path);
            Assert.AreEqual(2, child.Level);
            Assert.AreEqual(child.NodeId, grandChild.ParentId);
            Assert.AreEqual($"{child.Path},{grandChild.NodeId}", grandChild.Path);
            Assert.AreEqual(3, grandChild.Level);
            Assert.AreEqual("GrandChild", grandChild.Text);
        });
    }

    [Test]
    public async Task Sorts_Siblings_By_Key()
    {
        await ExecuteMigrationAsync();

        Dictionary<Guid, NodeDto> nodes = GetDictionaryItemNodes();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(0, nodes[_secondRootKey].SortOrder, "AnotherRoot sorts before Root.");
            Assert.AreEqual(1, nodes[_rootKey].SortOrder);
        });
    }

    [Test]
    public async Task Places_Dictionary_Items_In_A_Parent_Cycle_At_The_Root()
    {
        Guid firstKey = Guid.NewGuid();
        Guid secondKey = Guid.NewGuid();
        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
            InsertDictionaryItem(database, firstKey, "First", null);
            InsertDictionaryItem(database, secondKey, "Second", firstKey);
            SetParent(database, firstKey, secondKey);
            scope.Complete();
        }

        await ExecuteMigrationAsync();

        Dictionary<Guid, NodeDto> nodes = GetDictionaryItemNodes();
        Assert.Multiple(() =>
        {
            Assert.AreEqual(Constants.System.Root, nodes[firstKey].ParentId);
            Assert.AreEqual(nodes[firstKey].NodeId, nodes[secondKey].ParentId);
        });
    }

    [Test]
    public async Task Can_Run_Again_Without_Creating_More_Nodes()
    {
        await ExecuteMigrationAsync();
        Dictionary<Guid, NodeDto> nodesAfterFirstRun = GetDictionaryItemNodes();

        await ExecuteMigrationAsync();
        Dictionary<Guid, NodeDto> nodesAfterSecondRun = GetDictionaryItemNodes();

        Assert.That(
            nodesAfterSecondRun.Values.Select(x => x.NodeId),
            Is.EquivalentTo(nodesAfterFirstRun.Values.Select(x => x.NodeId)));
    }

    [Test]
    public async Task Keeps_The_Parent_Column()
    {
        await ExecuteMigrationAsync();

        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        DictionaryDto grandChild = database.Single<DictionaryDto>(database.SqlContext.Sql()
            .Select<DictionaryDto>()
            .From<DictionaryDto>()
            .Where<DictionaryDto>(x => x.UniqueId == _grandChildKey));

        Assert.AreEqual(_childKey, grandChild.Parent);
    }

    private static void InsertDictionaryItem(IUmbracoDatabase database, Guid key, string itemKey, Guid? parentKey)
        => database.Insert(new DictionaryDto { UniqueId = key, Key = itemKey, Parent = parentKey });

    private static void SetParent(IUmbracoDatabase database, Guid key, Guid parentKey)
        => database.Execute(database.SqlContext.Sql()
            .Update<DictionaryDto>(u => u.Set(x => x.Parent, parentKey))
            .Where<DictionaryDto>(x => x.UniqueId == key));

    private Dictionary<Guid, NodeDto> GetDictionaryItemNodes()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        return database
            .Fetch<NodeDto>(database.SqlContext.Sql()
                .SelectAll()
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeObjectType == Constants.ObjectTypes.DictionaryItem))
            .ToDictionary(x => x.UniqueId);
    }

    private Dictionary<Guid, int?> GetDictionaryItemNodeIds()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        return database
            .Fetch<DictionaryDto>(database.SqlContext.Sql().Select<DictionaryDto>().From<DictionaryDto>())
            .ToDictionary(x => x.UniqueId, x => x.NodeId);
    }

    private async Task ExecuteMigrationAsync()
    {
        MigrationPlan plan = new MigrationPlan(nameof(AddDictionaryItemNodesTests))
            .From(string.Empty)
            .To<AddDictionaryItemNodes>("done");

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
