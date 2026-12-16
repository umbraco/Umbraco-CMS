using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Delivery.Caching;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Caching;

[TestFixture]
public class DeliveryApiElementOutputCacheEvictionHandlerTests
{
    private const string ElementAlias = Constants.Conventions.RelationTypes.RelatedElementAlias;
    private const string ExternalBlockElementAlias = Constants.Conventions.RelationTypes.RelatedExternalBlockElementAlias;

    private Mock<IOutputCacheStore> _storeMock = null!;
    private Mock<IRelationService> _relationServiceMock = null!;
    private List<(int ChildId, string RelationTypeAlias, IUmbracoEntity Parent, UmbracoObjectTypes ParentObjectType)> _relations = null!;
    private DeliveryApiElementOutputCacheEvictionHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _storeMock = new Mock<IOutputCacheStore>();
        _storeMock
            .Setup(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        _relations = [];
        _relationServiceMock = new Mock<IRelationService>();
        _relationServiceMock
            .Setup(r => r.GetParentEntitiesByChildIdsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<IEnumerable<string>>(), It.IsAny<UmbracoObjectTypes>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<int> childIds, IEnumerable<string> aliases, UmbracoObjectTypes objectType, CancellationToken _) =>
                _relations
                    .Where(r => childIds.Contains(r.ChildId) && aliases.Contains(r.RelationTypeAlias) && r.ParentObjectType == objectType)
                    .Select(r => r.Parent)
                    .DistinctBy(p => p.Id)
                    .ToArray());

        _handler = new DeliveryApiElementOutputCacheEvictionHandler(
            _storeMock.Object,
            _relationServiceMock.Object,
            Mock.Of<IIdKeyMap>(),
            NullLogger<DeliveryApiElementOutputCacheEvictionHandler>.Instance);
    }

    [Test]
    public async Task HandleAsync_RefreshAll_EvictsAllTag()
    {
        var notification = CreateNotification(new ElementCacheRefresher.JsonPayload(1, Guid.NewGuid(), TreeChangeTypes.RefreshAll));

        await _handler.HandleAsync(notification, CancellationToken.None);

        // RefreshAll evicts everything because content responses may reference elements.
        _storeMock.Verify(
            s => s.EvictByTagAsync("umb-dapi-all", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestCase(ElementAlias)]
    [TestCase(ExternalBlockElementAlias)]
    public async Task HandleAsync_EvictsDocumentsReferencingChangedElement(string relationTypeAlias)
    {
        IUmbracoEntity document = CreateEntity(20);
        Relate(document, UmbracoObjectTypes.Document, 10, relationTypeAlias);

        await _handler.HandleAsync(CreateRefreshNodeNotification(10), CancellationToken.None);

        VerifyEvicted(document, Times.Once());
    }

    [Test]
    public async Task HandleAsync_EvictsDocumentsReferencingChangedElementThroughNestedElements()
    {
        // document <- outer element <- inner element <- changed element
        IUmbracoEntity innerElement = CreateEntity(11);
        IUmbracoEntity outerElement = CreateEntity(12);
        IUmbracoEntity document = CreateEntity(20);
        Relate(innerElement, UmbracoObjectTypes.Element, 10, ExternalBlockElementAlias);
        Relate(outerElement, UmbracoObjectTypes.Element, innerElement.Id, ElementAlias);
        Relate(document, UmbracoObjectTypes.Document, outerElement.Id, ExternalBlockElementAlias);

        await _handler.HandleAsync(CreateRefreshNodeNotification(10), CancellationToken.None);

        VerifyEvicted(document, Times.Once());
    }

    [Test]
    public async Task HandleAsync_TerminatesOnCyclicElementReferences()
    {
        IUmbracoEntity changedElement = CreateEntity(10);
        IUmbracoEntity otherElement = CreateEntity(11);
        IUmbracoEntity document = CreateEntity(20);
        Relate(otherElement, UmbracoObjectTypes.Element, changedElement.Id, ExternalBlockElementAlias);
        Relate(changedElement, UmbracoObjectTypes.Element, otherElement.Id, ExternalBlockElementAlias);
        Relate(document, UmbracoObjectTypes.Document, otherElement.Id, ExternalBlockElementAlias);

        await _handler.HandleAsync(CreateRefreshNodeNotification(changedElement.Id), CancellationToken.None);

        VerifyEvicted(document, Times.Once());
    }

    [Test]
    public async Task HandleAsync_WhenNoRelations_DoesNotEvict()
    {
        await _handler.HandleAsync(CreateRefreshNodeNotification(10), CancellationToken.None);

        _storeMock.Verify(
            s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_DeduplicatesParentDocuments()
    {
        IUmbracoEntity document = CreateEntity(20);
        Relate(document, UmbracoObjectTypes.Document, 10, ElementAlias);
        Relate(document, UmbracoObjectTypes.Document, 11, ElementAlias);

        var notification = CreateNotification(
            new ElementCacheRefresher.JsonPayload(10, Guid.NewGuid(), TreeChangeTypes.RefreshNode),
            new ElementCacheRefresher.JsonPayload(11, Guid.NewGuid(), TreeChangeTypes.RefreshNode));

        await _handler.HandleAsync(notification, CancellationToken.None);

        VerifyEvicted(document, Times.Once());
    }

    [Test]
    public async Task HandleAsync_DeduplicatesParentDocumentsAcrossRelationTypesAndLevels()
    {
        IUmbracoEntity element = CreateEntity(11);
        IUmbracoEntity document = CreateEntity(20);
        Relate(document, UmbracoObjectTypes.Document, 10, ElementAlias);
        Relate(document, UmbracoObjectTypes.Document, 10, ExternalBlockElementAlias);
        Relate(element, UmbracoObjectTypes.Element, 10, ExternalBlockElementAlias);
        Relate(document, UmbracoObjectTypes.Document, element.Id, ExternalBlockElementAlias);

        await _handler.HandleAsync(CreateRefreshNodeNotification(10), CancellationToken.None);

        VerifyEvicted(document, Times.Once());
    }

    private static IUmbracoEntity CreateEntity(int id)
    {
        var entity = new Mock<IUmbracoEntity>();
        entity.Setup(e => e.Id).Returns(id);
        entity.Setup(e => e.Key).Returns(Guid.NewGuid());
        return entity.Object;
    }

    private void Relate(IUmbracoEntity parent, UmbracoObjectTypes parentObjectType, int childId, string relationTypeAlias)
        => _relations.Add((childId, relationTypeAlias, parent, parentObjectType));

    private void VerifyEvicted(IUmbracoEntity document, Times times)
        => _storeMock.Verify(
            s => s.EvictByTagAsync($"umb-dapi-content-{document.Key}", It.IsAny<CancellationToken>()),
            times);

    private static ElementCacheRefresherNotification CreateRefreshNodeNotification(int elementId)
        => CreateNotification(new ElementCacheRefresher.JsonPayload(elementId, Guid.NewGuid(), TreeChangeTypes.RefreshNode));

    private static ElementCacheRefresherNotification CreateNotification(params ElementCacheRefresher.JsonPayload[] payloads)
        => new(payloads, MessageType.RefreshByPayload);
}
