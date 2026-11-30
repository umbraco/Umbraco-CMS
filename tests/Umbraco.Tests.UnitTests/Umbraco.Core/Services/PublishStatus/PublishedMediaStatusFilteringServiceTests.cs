using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services.PublishStatus;

[TestFixture]
public class PublishedMediaStatusFilteringServiceTests
{
    // Matches IMediaCacheService.TryGetCached so Moq can bind the out parameter.
    private delegate bool TryGetCachedCallback(Guid key, out IPublishedContent? content);

    [TestCase("en-US", true)]
    [TestCase("da-DK", false)]
    public void FilterAvailable_Culture_Variant_Media_Is_Available_In_Cultures_With_A_Name(string requestCulture, bool expectAvailable)
    {
        IPublishedContent media = Media(ContentVariation.Culture, "en-US");
        PublishedMediaStatusFilteringService sut = CreateService(media, requestCulture);

        IPublishedContent[] result = sut.FilterAvailable([media.Key], null).ToArray();

        Assert.AreEqual(expectAvailable ? 1 : 0, result.Length);
    }

    [Test]
    public void FilterAvailable_Requested_Culture_Overrides_The_Variation_Context()
    {
        IPublishedContent media = Media(ContentVariation.Culture, "en-US");
        PublishedMediaStatusFilteringService sut = CreateService(media, "en-US");

        Assert.IsEmpty(sut.FilterAvailable([media.Key], "da-DK"));
    }

    [Test]
    public void FilterAvailable_Invariant_Culture_Includes_All_Culture_Variant_Media()
    {
        IPublishedContent media = Media(ContentVariation.Culture, "en-US");
        PublishedMediaStatusFilteringService sut = CreateService(media, "da-DK");

        Assert.AreEqual(1, sut.FilterAvailable([media.Key], Constants.System.InvariantCulture).Count());
    }

    [Test]
    public void FilterAvailable_Invariant_Media_Is_Available_In_Any_Culture()
    {
        IPublishedContent media = Media(ContentVariation.Nothing);
        PublishedMediaStatusFilteringService sut = CreateService(media, "da-DK");

        Assert.AreEqual(1, sut.FilterAvailable([media.Key], null).Count());
    }

    [Test]
    public void FilterAvailable_IsLazy_WarmCache_ShortCircuitsWithoutBatching()
    {
        var (sut, items, batchedKeys, serviceMock) = SetupCounting(warm: true);

        IPublishedContent? first = sut.FilterAvailable(items.Keys, null).FirstOrDefault();

        Assert.IsNotNull(first);

        // An all-L0-hit chunk must be served synchronously — the batched read is never engaged.
        Assert.IsEmpty(batchedKeys);
        serviceMock.Verify(s => s.GetByKeys(It.IsAny<IReadOnlyCollection<Guid>>()), Times.Never);
    }

    [Test]
    public void FilterAvailable_IsLazy_FirstOrDefaultMaterialisesOnlyOneItem()
    {
        var (sut, items, batchedKeys, _) = SetupCounting(warm: false);

        IPublishedContent? first = sut.FilterAvailable(items.Keys, null).FirstOrDefault();

        Assert.IsNotNull(first);

        // Slow-start's first chunk is a single key, so exactly one item is materialised.
        Assert.AreEqual(1, batchedKeys.Count);
    }

    [Test]
    public void FilterAvailable_IsLazy_TakeMaterialisesOnlyRequestedItems()
    {
        var (sut, items, batchedKeys, _) = SetupCounting(warm: false);

        IPublishedContent[] taken = sut.FilterAvailable(items.Keys, null).Take(3).ToArray();

        Assert.AreEqual(3, taken.Length);

        // Chunks of 1 then 2 cover the three requested items; the remaining seven are never materialised.
        Assert.AreEqual(3, batchedKeys.Count);
    }

    [Test]
    public void FilterAvailable_IsLazy_FullEnumerationMaterialisesAllItemsInFewBatches()
    {
        var (sut, items, batchedKeys, serviceMock) = SetupCounting(warm: false);

        IPublishedContent[] all = sut.FilterAvailable(items.Keys, null).ToArray();

        Assert.AreEqual(items.Count, all.Length);

        // Every item is materialised exactly once...
        Assert.AreEqual(items.Count, batchedKeys.Count);
        Assert.AreEqual(items.Count, batchedKeys.Distinct().Count());

        // ...but collapsed into a handful of batched reads rather than one per item.
        serviceMock.Verify(s => s.GetByKeys(It.IsAny<IReadOnlyCollection<Guid>>()), Times.AtMost(5));
    }

    private static IPublishedContentType ContentType(ContentVariation variation)
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(c => c.Variations).Returns(variation);
        return contentType.Object;
    }

    private static IPublishedContent Media(ContentVariation variation, params string[] cultures)
    {
        var media = new Mock<IPublishedContent>();
        media.SetupGet(c => c.Key).Returns(Guid.NewGuid());
        media.SetupGet(c => c.ContentType).Returns(ContentType(variation));
        media.SetupGet(c => c.Cultures).Returns(cultures.ToDictionary(
            culture => culture,
            culture => new PublishedCultureInfo(culture, culture, null, DateTime.UtcNow),
            StringComparer.InvariantCultureIgnoreCase));
        return media.Object;
    }

    private static IVariationContextAccessor VariationContextAccessor(string culture)
    {
        var variationContextAccessor = new Mock<IVariationContextAccessor>();
        variationContextAccessor.SetupGet(v => v.VariationContext).Returns(new VariationContext(culture));
        return variationContextAccessor.Object;
    }

    private static PublishedMediaStatusFilteringService CreateService(IPublishedContent media, string requestCulture)
    {
        var serviceMock = new Mock<IMediaCacheService>();
        serviceMock
            .Setup(s => s.GetByKeys(It.IsAny<IReadOnlyCollection<Guid>>()))
            .Returns((IReadOnlyCollection<Guid> keys) => keys.Contains(media.Key) ? [media] : []);
        return new PublishedMediaStatusFilteringService(Mock.Of<IPublishedMediaCache>(), serviceMock.Object, VariationContextAccessor(requestCulture));
    }

    // When warm, TryGetCached serves every key from L0; otherwise every key misses L0 and is routed
    // through the batched GetByKeys, whose requested keys are recorded in the returned list.
    private static (
        PublishedMediaStatusFilteringService Service,
        Dictionary<Guid, IPublishedContent> Items,
        List<Guid> BatchedKeys,
        Mock<IMediaCacheService> ServiceMock)
        SetupCounting(bool warm)
    {
        var items = new Dictionary<Guid, IPublishedContent>();
        for (var i = 0; i < 10; i++)
        {
            var content = new Mock<IPublishedContent>();
            var key = Guid.NewGuid();
            content.SetupGet(c => c.Key).Returns(key);
            content.SetupGet(c => c.Id).Returns(i);
            content.SetupGet(c => c.ContentType).Returns(ContentType(ContentVariation.Nothing));
            items[key] = content.Object;
        }

        var batchedKeys = new List<Guid>();
        var serviceMock = new Mock<IMediaCacheService>();
        serviceMock
            .Setup(s => s.TryGetCached(It.IsAny<Guid>(), out It.Ref<IPublishedContent?>.IsAny))
            .Returns(new TryGetCachedCallback((Guid key, out IPublishedContent? content) =>
            {
                if (warm && items.TryGetValue(key, out IPublishedContent? item))
                {
                    content = item;
                    return true;
                }

                content = null;
                return false;
            }));
        serviceMock
            .Setup(s => s.GetByKeys(It.IsAny<IReadOnlyCollection<Guid>>()))
            .Returns((IReadOnlyCollection<Guid> keys) =>
            {
                batchedKeys.AddRange(keys);
                return (IReadOnlyList<IPublishedContent>)keys
                    .Select(k => items.TryGetValue(k, out IPublishedContent? item) ? item : null)
                    .WhereNotNull()
                    .ToArray();
            });

        var service = new PublishedMediaStatusFilteringService(Mock.Of<IPublishedMediaCache>(), serviceMock.Object, VariationContextAccessor("en-US"));
        return (service, items, batchedKeys, serviceMock);
    }
}
