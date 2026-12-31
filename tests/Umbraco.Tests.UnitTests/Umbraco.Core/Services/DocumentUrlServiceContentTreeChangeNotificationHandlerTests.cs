using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Strings;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class DocumentUrlServiceContentTreeChangeNotificationHandlerTests
{
    private static (DocumentUrlServiceContentTreeChangeNotificationHandler Handler, Mock<IDocumentUrlService> UrlService)
        CreateHandler(bool isInitialized = true, bool mayAffectDescendantSegments = true)
    {
        var urlServiceMock = new Mock<IDocumentUrlService>();
        urlServiceMock.Setup(x => x.IsInitialized).Returns(isInitialized);
        urlServiceMock.Setup(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(It.IsAny<Guid>()))
            .Returns(Task.CompletedTask);

        var defaultProvider = new Mock<IUrlSegmentProvider>();
        defaultProvider.Setup(x => x.MayAffectDescendantSegments(It.IsAny<IContentBase>())).Returns(false);
        var descendantProvider = new Mock<IUrlSegmentProvider>();
        descendantProvider.Setup(x => x.MayAffectDescendantSegments(It.IsAny<IContentBase>())).Returns(mayAffectDescendantSegments);

        var handler = new DocumentUrlServiceContentTreeChangeNotificationHandler(
            urlServiceMock.Object,
            Mock.Of<IDocumentUrlAliasService>(),
            new UrlSegmentProviderCollection(() => [defaultProvider.Object, descendantProvider.Object]),
            NullLogger<DocumentUrlServiceContentTreeChangeNotificationHandler>.Instance);

        return (handler, urlServiceMock);
    }

    private static IContent MakeContent()
    {
        var mock = new Mock<IContent>();
        mock.Setup(x => x.Key).Returns(Guid.NewGuid());
        return mock.Object;
    }

    private static ContentTreeChangeNotification SingleChange(IContent content, TreeChangeTypes changeType)
        => new([new TreeChange<IContent>(content, changeType)], new EventMessages());

    [Test]
    public async Task HandleAsync_WithRefreshBranch_WhenAProviderMayAffectDescendantSegments_RecomputesTheDescendants()
    {
        var (handler, urlService) = CreateHandler();
        IContent content = MakeContent();

        await handler.HandleAsync(SingleChange(content, TreeChangeTypes.RefreshBranch), CancellationToken.None);

        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(content.Key), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WithRefreshBranch_WhenNoProviderMayAffectDescendantSegments_DoesNothing()
    {
        var (handler, urlService) = CreateHandler(mayAffectDescendantSegments: false);

        await handler.HandleAsync(SingleChange(MakeContent(), TreeChangeTypes.RefreshBranch), CancellationToken.None);

        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(It.IsAny<Guid>()), Times.Never);
    }

    [TestCase(TreeChangeTypes.RefreshNode)]
    [TestCase(TreeChangeTypes.Remove)]
    [TestCase(TreeChangeTypes.RefreshAll)]
    public async Task HandleAsync_WithoutRefreshBranch_DoesNothing(TreeChangeTypes changeType)
    {
        var (handler, urlService) = CreateHandler();

        await handler.HandleAsync(SingleChange(MakeContent(), changeType), CancellationToken.None);

        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(It.IsAny<Guid>()), Times.Never);
        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsAsync(It.IsAny<IEnumerable<IContent>>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_WhenNotInitialized_DoesNothing()
    {
        var (handler, urlService) = CreateHandler(isInitialized: false);

        await handler.HandleAsync(SingleChange(MakeContent(), TreeChangeTypes.RefreshBranch), CancellationToken.None);

        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_WhenRecomputingABranchFails_ContinuesWithTheOtherBranches()
    {
        var (handler, urlService) = CreateHandler();
        IContent failing = MakeContent();
        IContent other = MakeContent();
        urlService.Setup(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(failing.Key))
            .ThrowsAsync(new InvalidOperationException("Simulated failure."));
        var notification = new ContentTreeChangeNotification(
            [
                new TreeChange<IContent>(failing, TreeChangeTypes.RefreshBranch),
                new TreeChange<IContent>(other, TreeChangeTypes.RefreshBranch),
            ],
            new EventMessages());

        Assert.DoesNotThrowAsync(() => handler.HandleAsync(notification, CancellationToken.None));
        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsWithDescendantsAsync(other.Key), Times.Once);
    }
}
