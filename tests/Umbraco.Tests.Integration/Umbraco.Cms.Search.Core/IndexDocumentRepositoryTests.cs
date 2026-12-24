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

        await using (ScopeProvider.CreateScope(autoComplete: true))
        {
            await repository.AddAsync(CreateDocument(deletedKey, published: true), CancellationToken.None);
            await repository.AddAsync(CreateDocument(retainedKey, published: true), CancellationToken.None);
            await repository.AddAsync(CreateDocument(deletedKey, published: false), CancellationToken.None);

            Guid[] ids = Enumerable.Range(0, IdCount)
                .Select(_ => Guid.NewGuid())
                .Append(deletedKey)
                .ToArray();

            await repository.DeleteAsync(ids, published: true, CancellationToken.None);

            await Assert.MultipleAsync(async () =>
            {
                Assert.That(await repository.GetAsync(deletedKey, published: true, CancellationToken.None), Is.Null);
                Assert.That(await repository.GetAsync(retainedKey, published: true, CancellationToken.None), Is.Not.Null);
                Assert.That(await repository.GetAsync(deletedKey, published: false, CancellationToken.None), Is.Not.Null);
            });
        }
    }

    private static IndexDocument CreateDocument(Guid key, bool published) =>
        new() { Key = key, Published = published, Fields = [] };
}
