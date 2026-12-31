using System.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Factories;
using Umbraco.Cms.Api.Management.Mapping.TrackedReferences;
using Umbraco.Cms.Api.Management.ViewModels.TrackedReferences;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;
using IScopeProvider = Umbraco.Cms.Infrastructure.Scoping.IScopeProvider;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Management.Factories;

[TestFixture]
public class RelationTypePresentationFactoryTests
{
    [Test]
    public async Task CreateReferenceResponseModelsAsync_Maps_Document_Blueprint_To_Document_Blueprint_Reference()
    {
        var relationItem = new RelationItemModel
        {
            NodeKey = Guid.NewGuid(),
            NodeName = "My Blueprint",
            NodeType = Constants.ReferenceType.DocumentBlueprint,
            ContentTypeKey = Guid.NewGuid(),
            ContentTypeAlias = "page",
            ContentTypeIcon = "icon-document",
            ContentTypeName = "Page",
        };

        IReferenceResponseModel[] result = (await CreateFactory().CreateReferenceResponseModelsAsync([relationItem])).ToArray();

        Assert.That(result, Has.Length.EqualTo(1));
        var reference = result[0] as DocumentBlueprintReferenceResponseModel;
        Assert.IsNotNull(reference);
        Assert.AreEqual(relationItem.NodeKey, reference!.Id);
        Assert.AreEqual(relationItem.NodeName, reference.Name);
        Assert.AreEqual(relationItem.ContentTypeKey, reference.DocumentType.Id);
        Assert.AreEqual(relationItem.ContentTypeAlias, reference.DocumentType.Alias);
        Assert.AreEqual(relationItem.ContentTypeIcon, reference.DocumentType.Icon);
        Assert.AreEqual(relationItem.ContentTypeName, reference.DocumentType.Name);
    }

    private static RelationTypePresentationFactory CreateFactory()
    {
        var scopeProvider = new Mock<IScopeProvider>();
        scopeProvider
            .Setup(x => x.CreateScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher>(),
                It.IsAny<IScopedNotificationPublisher>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(Mock.Of<IScope>());

        var mapper = new UmbracoMapper(
            new MapDefinitionCollection(() => [new TrackedReferenceViewModelsMapDefinition()]),
            scopeProvider.Object,
            NullLogger<UmbracoMapper>.Instance);

        return new RelationTypePresentationFactory(
            mapper,
            Mock.Of<IEntityRepository>(),
            Mock.Of<IDocumentPresentationFactory>(),
            scopeProvider.Object);
    }
}
