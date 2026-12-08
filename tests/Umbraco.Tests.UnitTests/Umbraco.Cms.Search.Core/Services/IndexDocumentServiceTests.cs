using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Search.Core.Services.ContentIndexing;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Search.Core.Services;

[TestFixture]
public class IndexDocumentServiceTests
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task AddAsync_Replaces_Existing_Snapshot_For_Same_Key_And_Published_State(bool published)
    {
        var calls = new List<string>();
        Mock<IIndexDocumentRepository> repositoryMock = CreateRepositoryMock(calls);
        IndexDocumentService service = CreateService(repositoryMock.Object, out _, out _);
        var document = new IndexDocument { Key = Guid.NewGuid(), Published = published, Fields = [] };

        await service.AddAsync(document);

        Assert.That(calls, Is.EqualTo(new[] { "delete", "add" }), "The existing snapshot must be deleted before the new one is added.");
        repositoryMock.Verify(
            r => r.DeleteAsync(It.Is<Guid[]>(keys => keys.SequenceEqual(new[] { document.Key })), published),
            Times.Once);
        repositoryMock.Verify(r => r.AddAsync(document), Times.Once);
    }

    [Test]
    public async Task AddAsync_Deletes_And_Adds_Within_A_Single_Completed_Scope()
    {
        Mock<IIndexDocumentRepository> repositoryMock = CreateRepositoryMock([]);
        IndexDocumentService service = CreateService(repositoryMock.Object, out Mock<ICoreScope> scopeMock, out Mock<ICoreScopeProvider> scopeProviderMock);

        await service.AddAsync(new IndexDocument { Key = Guid.NewGuid(), Published = true, Fields = [] });

        Assert.Multiple(() =>
        {
            Assert.That(
                scopeProviderMock.Invocations.Count(i => i.Method.Name == nameof(ICoreScopeProvider.CreateCoreScope)),
                Is.EqualTo(1),
                "Delete and add must share one scope.");
            scopeMock.Verify(s => s.Complete(), Times.Once);
        });
    }

    [Test]
    public async Task AddAsync_Does_Not_Delete_Snapshots_For_Other_Content()
    {
        Mock<IIndexDocumentRepository> repositoryMock = CreateRepositoryMock([]);
        IndexDocumentService service = CreateService(repositoryMock.Object, out _, out _);
        var document = new IndexDocument { Key = Guid.NewGuid(), Published = true, Fields = [] };

        await service.AddAsync(document);

        repositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Guid[]>(), It.IsAny<bool>()), Times.Once);
        repositoryMock.Verify(r => r.DeleteAllAsync(), Times.Never);
    }

    [Test]
    public async Task DeleteCulturesAsync_Keeps_The_Content_Update_Date_Of_The_Documents_It_Prunes()
    {
        var stamp = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
        var document = new IndexDocument
        {
            Key = Guid.NewGuid(),
            Published = true,
            ContentUpdateDate = stamp,
            Fields =
            [
                new IndexField("name", new IndexValue { Texts = ["Invariant"] }, null, null),
                new IndexField("name", new IndexValue { Texts = ["Dansk"] }, "da-DK", null),
            ],
        };

        Mock<IIndexDocumentRepository> repositoryMock = CreateRepositoryMock([]);
        repositoryMock
            .Setup(r => r.GetPagedAsync(It.IsAny<long>(), It.IsAny<int>()))
            .ReturnsAsync(new PagedModel<IndexDocument> { Total = 1, Items = [document] });
        IndexDocumentService service = CreateService(repositoryMock.Object, out _, out _);

        await service.DeleteCulturesAsync(["da-DK"]);

        repositoryMock.Verify(
            r => r.AddAsync(It.Is<IndexDocument>(d =>
                d.Key == document.Key
                && d.Published
                && d.ContentUpdateDate == stamp
                && d.Fields.Select(f => f.Culture).SequenceEqual(new string?[] { null }))),
            Times.Once);
    }

    private static Mock<IIndexDocumentRepository> CreateRepositoryMock(List<string> calls)
    {
        var repositoryMock = new Mock<IIndexDocumentRepository>();
        repositoryMock
            .Setup(r => r.DeleteAsync(It.IsAny<Guid[]>(), It.IsAny<bool>()))
            .Callback(() => calls.Add("delete"))
            .Returns(Task.CompletedTask);
        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<IndexDocument>()))
            .Callback(() => calls.Add("add"))
            .Returns(Task.CompletedTask);
        return repositoryMock;
    }

    private static IndexDocumentService CreateService(
        IIndexDocumentRepository repository,
        out Mock<ICoreScope> scopeMock,
        out Mock<ICoreScopeProvider> scopeProviderMock)
    {
        scopeProviderMock = new Mock<ICoreScopeProvider>();
        scopeMock = new Mock<ICoreScope>();
        scopeProviderMock
            .Setup(p => p.CreateCoreScope(
                It.IsAny<System.Data.IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(scopeMock.Object);
        return new IndexDocumentService(scopeProviderMock.Object, repository);
    }
}
