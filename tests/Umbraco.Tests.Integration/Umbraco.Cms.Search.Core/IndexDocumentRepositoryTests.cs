using NUnit.Framework;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Search.Core.Persistence;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class IndexDocumentRepositoryTests : UmbracoIntegrationTest
{
    // Exceeds the parameter ceiling of every supported database (SQL Server: 2100, SQLite: 250000).
    private const int IdCount = 260_000;

    [Test]
    public async Task DeleteAsync_Supports_More_Ids_Than_The_Database_Parameter_Limit()
    {
        var repository = new IndexDocumentRepository((IScopeAccessor)ScopeProvider);

        Guid deletedKey = Guid.NewGuid();
        Guid retainedKey = Guid.NewGuid();

        using (ScopeProvider.CreateScope(autoComplete: true))
        {
            await repository.AddAsync(CreateDocument(deletedKey, published: true));
            await repository.AddAsync(CreateDocument(retainedKey, published: true));
            await repository.AddAsync(CreateDocument(deletedKey, published: false));

            Guid[] ids = Enumerable.Range(0, IdCount)
                .Select(_ => Guid.NewGuid())
                .Append(deletedKey)
                .ToArray();

            await repository.DeleteAsync(ids, published: true);

            Assert.Multiple(async () =>
            {
                Assert.That(await repository.GetAsync(deletedKey, published: true), Is.Null);
                Assert.That(await repository.GetAsync(retainedKey, published: true), Is.Not.Null);
                Assert.That(await repository.GetAsync(deletedKey, published: false), Is.Not.Null);
            });
        }
    }

    [Test]
    public async Task GetAsync_Returns_The_Newest_Document_When_More_Than_One_Is_Stored_For_The_Same_Content()
    {
        var repository = new IndexDocumentRepository((IScopeAccessor)ScopeProvider);
        Guid key = Guid.NewGuid();
        var older = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
        var newer = older.AddMinutes(5);

        using (ScopeProvider.CreateScope(autoComplete: true))
        {
            await repository.AddAsync(CreateDocument(key, published: true, older));
            await repository.AddAsync(CreateDocument(key, published: true, newer));

            IndexDocument? document = await repository.GetAsync(key, published: true);

            Assert.That(document!.ContentUpdateDate, Is.EqualTo(newer));
        }
    }

    [Test]
    public async Task Can_Round_Trip_The_Content_Update_Date()
    {
        var repository = new IndexDocumentRepository((IScopeAccessor)ScopeProvider);
        Guid key = Guid.NewGuid();
        var updateDate = new DateTime(2026, 12, 7, 10, 30, 15, DateTimeKind.Utc);

        using (ScopeProvider.CreateScope(autoComplete: true))
        {
            await repository.AddAsync(CreateDocument(key, published: true, updateDate));

            IndexDocument? document = await repository.GetAsync(key, published: true);

            Assert.That(document!.ContentUpdateDate, Is.EqualTo(updateDate));
        }
    }

    private static IndexDocument CreateDocument(Guid key, bool published, DateTime? contentUpdateDate = null) =>
        new() { Key = key, Published = published, Fields = [], ContentUpdateDate = contentUpdateDate ?? DateTime.UnixEpoch };
}
