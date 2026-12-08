using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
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
/// Tests that <see cref="AddIndexDocumentContentUpdateDate" /> adds the content update date to a table that doesn't have
/// it, and stamps the existing index documents with the current update date of their content, so they are valid by
/// default.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AddIndexDocumentContentUpdateDateTests : UmbracoIntegrationTestWithContent
{
    [SetUp]
    public void RemoveTheColumn()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;
        var table = sqlSyntax.GetQuotedTableName(IndexDocumentDto.TableName);

        if (sqlSyntax.ProviderName == Constants.ProviderNames.SQLServer)
        {
            database.Execute($"ALTER TABLE {table} DROP CONSTRAINT {sqlSyntax.GetQuotedName($"DF_{IndexDocumentDto.TableName}_{IndexDocumentDto.ContentUpdateDateColumnName}")}");
        }

        database.Execute($"ALTER TABLE {table} DROP COLUMN {sqlSyntax.GetQuotedColumnName(IndexDocumentDto.ContentUpdateDateColumnName)}");

        scope.Complete();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Stamp_Existing_Document_With_The_Current_Update_Date_Of_Its_Content(bool published)
    {
        DateTime updateDate = ContentService.GetById(Textpage.Key)!.UpdateDate;
        InsertDocumentWithoutStamp(Textpage.Key, published);

        await ExecuteMigrationAsync();

        Assert.That(GetStamp(Textpage.Key, published), Is.EqualTo(updateDate));
    }

    [Test]
    public async Task Stamps_The_Update_Date_Of_The_Current_Content_Version_After_Content_Has_Changed()
    {
        IContent content = ContentService.GetById(Textpage.Key)!;
        content.Name = "Changed";
        ContentService.Save(content);
        DateTime updateDate = ContentService.GetById(Textpage.Key)!.UpdateDate;
        InsertDocumentWithoutStamp(Textpage.Key, false);

        await ExecuteMigrationAsync();

        Assert.That(GetStamp(Textpage.Key, false), Is.EqualTo(updateDate));
    }

    [Test]
    public async Task Leaves_Document_Unstamped_When_Its_Content_Does_Not_Exist()
    {
        var missingKey = Guid.NewGuid();
        InsertDocumentWithoutStamp(missingKey, true);

        await ExecuteMigrationAsync();

        Assert.That(GetStamp(missingKey, true), Is.EqualTo(DateTime.UnixEpoch));
    }

    [Test]
    public async Task Can_Insert_Document_Without_A_Stamp_After_Migration()
    {
        await ExecuteMigrationAsync();

        InsertDocumentWithoutStamp(Textpage.Key, true);

        Assert.That(GetStamp(Textpage.Key, true), Is.EqualTo(DateTime.UnixEpoch));
    }

    [Test]
    public async Task Does_Not_Restamp_A_Stamped_Document_When_Run_Again()
    {
        InsertDocumentWithoutStamp(Textpage.Key, true);
        await ExecuteMigrationAsync();
        var customStamp = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        SetStamp(Textpage.Key, true, customStamp);

        await ExecuteMigrationAsync();

        Assert.That(GetStamp(Textpage.Key, true), Is.EqualTo(customStamp));
    }

    private void InsertDocumentWithoutStamp(Guid key, bool published)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;

        database.Execute(
            $"INSERT INTO {sqlSyntax.GetQuotedTableName(IndexDocumentDto.TableName)} ({sqlSyntax.GetQuotedColumnName("key")}, {sqlSyntax.GetQuotedColumnName("published")}, {sqlSyntax.GetQuotedColumnName("fields")}) VALUES (@0, @1, @2)",
            key,
            published,
            Array.Empty<byte>());

        scope.Complete();
    }

    private DateTime GetStamp(Guid key, bool published)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IndexDocumentDto dto = ScopeAccessor.AmbientScope!.Database.Fetch<IndexDocumentDto>()
            .Single(x => x.Key == key && x.Published == published);
        scope.Complete();
        return dto.ContentUpdateDate;
    }

    private void SetStamp(Guid key, bool published, DateTime stamp)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database;
        ISqlSyntaxProvider sqlSyntax = database.SqlContext.SqlSyntax;

        database.Execute(
            $"UPDATE {sqlSyntax.GetQuotedTableName(IndexDocumentDto.TableName)} SET {sqlSyntax.GetQuotedColumnName(IndexDocumentDto.ContentUpdateDateColumnName)} = @0 WHERE {sqlSyntax.GetQuotedColumnName("key")} = @1 AND {sqlSyntax.GetQuotedColumnName("published")} = @2",
            stamp,
            key,
            published);

        scope.Complete();
    }

    private async Task ExecuteMigrationAsync()
    {
        MigrationPlan plan = new MigrationPlan(nameof(AddIndexDocumentContentUpdateDateTests))
            .From(string.Empty)
            .To<AddIndexDocumentContentUpdateDate>("done");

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
