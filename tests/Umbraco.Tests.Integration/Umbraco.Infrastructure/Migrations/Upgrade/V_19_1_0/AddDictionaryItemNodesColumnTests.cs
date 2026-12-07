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
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_19_1_0;

/// <summary>
///     Tests that <see cref="AddDictionaryItemNodes" /> adds the node identifier column, its foreign key and its index
///     to a dictionary table that does not have them yet.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddDictionaryItemNodesColumnTests : UmbracoIntegrationTest
{
    private readonly Guid _itemKey = Guid.NewGuid();

    [SetUp]
    public void RemoveNodeIdColumn()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;
        var table = sqlSyntax.GetQuotedTableName(DictionaryDto.TableName);

        if (BaseTestDatabase.IsSqlite())
        {
            // SQLite can't drop a column that has a foreign key, so the table is rebuilt in its previous shape.
            database.Execute($"CREATE TABLE cmsDictionaryPrevious (pk INTEGER PRIMARY KEY AUTOINCREMENT, id TEXT NOT NULL UNIQUE, parent TEXT NULL, \"key\" TEXT NOT NULL)");
            database.Execute($"INSERT INTO cmsDictionaryPrevious (pk, id, parent, \"key\") SELECT pk, id, parent, \"key\" FROM {table}");
            database.Execute($"DROP TABLE {table}");
            database.Execute($"ALTER TABLE cmsDictionaryPrevious RENAME TO {table}");
        }
        else
        {
            database.Execute(string.Format(sqlSyntax.DropIndex, DictionaryDto.NodeIdIndexName, table));
            database.Execute($"ALTER TABLE {table} DROP CONSTRAINT {DictionaryDto.NodeIdForeignKeyName}");
            database.Execute($"ALTER TABLE {table} DROP COLUMN {sqlSyntax.GetQuotedColumnName(DictionaryDto.NodeIdColumnName)}");
        }

        database.Execute($"INSERT INTO {table} (id, \"key\") VALUES (@0, @1)", _itemKey, "Item");

        scope.Complete();
    }

    [Test]
    public async Task Adds_The_Node_Id_Column_With_Its_Foreign_Key_And_Index()
    {
        Assert.IsFalse(ColumnExists(), "The column should not exist before the migration.");

        await ExecuteMigrationAsync();

        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;

        Assert.Multiple(() =>
        {
            Assert.IsTrue(ColumnExists(), "The column was not added.");
            Assert.IsTrue(ForeignKeyExists(database), "The foreign key to the node table was not added.");
            Assert.IsTrue(
                sqlSyntax.GetDefinedIndexes(database).Any(x => x.Item2.Equals(DictionaryDto.NodeIdIndexName, StringComparison.OrdinalIgnoreCase)),
                "The index was not added.");

            int? nodeId = database.ExecuteScalar<int?>(
                $"SELECT {sqlSyntax.GetQuotedColumnName(DictionaryDto.NodeIdColumnName)} FROM {sqlSyntax.GetQuotedTableName(DictionaryDto.TableName)} WHERE id = @0",
                _itemKey);
            Assert.IsNotNull(nodeId, "The existing dictionary item does not reference a node.");
        });
    }

    private bool ColumnExists()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        return database.SqlContext.SqlSyntax.GetColumnsInSchema(database).Any(x =>
            x.TableName.Equals(DictionaryDto.TableName, StringComparison.OrdinalIgnoreCase)
            && x.ColumnName.Equals(DictionaryDto.NodeIdColumnName, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ForeignKeyExists(IUmbracoDatabase database)
        => BaseTestDatabase.IsSqlite()
            ? database.ExecuteScalar<int>(
                $"SELECT COUNT(*) FROM pragma_foreign_key_list('{DictionaryDto.TableName}') WHERE \"from\" = @0 AND \"table\" = @1",
                DictionaryDto.NodeIdColumnName,
                NodeDto.TableName) == 1
            : database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sys.foreign_keys WHERE name = @0",
                DictionaryDto.NodeIdForeignKeyName) == 1;

    private async Task ExecuteMigrationAsync()
    {
        MigrationPlan plan = new MigrationPlan(nameof(AddDictionaryItemNodesColumnTests))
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
