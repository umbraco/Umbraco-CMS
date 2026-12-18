using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

#pragma warning disable CS0618 // Type or member is obsolete
[TestFixture]
public class DocumentUrlContentRefreshNotificationHandlerTests
{
    private static (DocumentUrlContentRefreshNotificationHandler Handler, Mock<IDocumentUrlService> UrlService) CreateHandler(bool isInitialized)
    {
        var urlServiceMock = new Mock<IDocumentUrlService>();
        urlServiceMock.Setup(x => x.IsInitialized).Returns(isInitialized);
        urlServiceMock.Setup(x => x.PersistUrlSegmentsAsync(It.IsAny<IContent>(), It.IsAny<bool>())).Returns(Task.CompletedTask);

        return (new DocumentUrlContentRefreshNotificationHandler(urlServiceMock.Object), urlServiceMock);
    }

    [Test]
    public async Task HandleAsync_WhenInitialized_PersistsTheUrlSegmentsOfTheRefreshedDocument()
    {
        var (handler, urlService) = CreateHandler(isInitialized: true);
        IContent content = Mock.Of<IContent>();

        await handler.HandleAsync(new ContentRefreshNotification(content, new EventMessages()), CancellationToken.None);

        // The repository publishes the notification under the content tree write lock, which the service is told.
        urlService.Verify(x => x.PersistUrlSegmentsAsync(content, true), Times.Once);
        urlService.Verify(x => x.PersistUrlSegmentsAsync(It.IsAny<IContent>(), false), Times.Never);
        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsAsync(It.IsAny<IEnumerable<IContent>>()), Times.Never);
        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_WhenNotInitialized_DoesNotTouchTheUrlService()
    {
        var (handler, urlService) = CreateHandler(isInitialized: false);

        await handler.HandleAsync(new ContentRefreshNotification(Mock.Of<IContent>(), new EventMessages()), CancellationToken.None);

        urlService.Verify(x => x.PersistUrlSegmentsAsync(It.IsAny<IContent>(), It.IsAny<bool>()), Times.Never);
        urlService.Verify(x => x.CreateOrUpdateUrlSegmentsAsync(It.IsAny<IEnumerable<IContent>>()), Times.Never);
    }
}
#pragma warning restore CS0618 // Type or member is obsolete
