using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Delivery.Caching;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Caching;

[TestFixture]
public class DeliveryApiPublicAccessOutputCacheEvictionHandlerTests
{
    [TestCase(MessageType.RefreshAll)]
    [TestCase(MessageType.RefreshByPayload)]
    public async Task Public_Access_Change_Evicts_All_Content_Responses(MessageType messageType)
    {
        var cacheManagerMock = new Mock<IDeliveryApiOutputCacheManager>();
        cacheManagerMock
            .Setup(m => m.EvictAllContentAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var handler = new DeliveryApiPublicAccessOutputCacheEvictionHandler(
            cacheManagerMock.Object,
            NullLogger<DeliveryApiPublicAccessOutputCacheEvictionHandler>.Instance);

        await handler.HandleAsync(new PublicAccessCacheRefresherNotification(new object(), messageType), CancellationToken.None);

        cacheManagerMock.Verify(s => s.EvictAllContentAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
