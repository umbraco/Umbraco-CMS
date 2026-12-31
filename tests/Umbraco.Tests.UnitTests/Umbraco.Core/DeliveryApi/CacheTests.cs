using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Tests.Common;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

[TestFixture]
public class CacheTests : DeliveryApiTests
{
    [TestCase(PropertyCacheLevel.Elements, false, 1)]
    [TestCase(PropertyCacheLevel.Elements, true, 1)]
    [TestCase(PropertyCacheLevel.Element, false, 1)]
    [TestCase(PropertyCacheLevel.Element, true, 1)]
    [TestCase(PropertyCacheLevel.None, false, 4)]
    [TestCase(PropertyCacheLevel.None, true, 4)]
    public void PublishedElementProperty_CachesDeliveryApiValueConversion(PropertyCacheLevel cacheLevel, bool expanding, int expectedConverterHits)
    {
        var propertyValueConverter = new Mock<IDeliveryApiPropertyValueConverter>();
        var invocationCount = 0;
        propertyValueConverter.Setup(p => p.ConvertIntermediateToDeliveryApiObject(
            It.IsAny<IPublishedElement>(),
            It.IsAny<IPublishedPropertyType>(),
            It.IsAny<PropertyCacheLevel>(),
            It.IsAny<object?>(),
            It.IsAny<bool>(),
            It.IsAny<bool>())).Returns(() => $"Delivery API value: {++invocationCount}");
        propertyValueConverter.Setup(p => p.IsConverter(It.IsAny<IPublishedPropertyType>())).Returns(true);
        propertyValueConverter.Setup(p => p.GetPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(cacheLevel);
        propertyValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(cacheLevel);
        propertyValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevelForExpansion(It.IsAny<IPublishedPropertyType>())).Returns(cacheLevel);

        var propertyType = SetupPublishedPropertyType(propertyValueConverter.Object, "something", "Some.Thing");

        var elementType = new Mock<IPublishedContentType>();
        elementType.SetupGet(e => e.ItemType).Returns(PublishedItemType.Element);
        var element = new Mock<IPublishedElement>();
        element.SetupGet(e => e.ContentType).Returns(elementType.Object);

        var propertyData = new PropertyData { Culture = "abc", Segment = string.Empty, Value = "n/a" };

        var prop1 = new PublishedProperty(propertyType, element.Object, CreateVariationContextAccessor(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), cacheLevel);

        var results = new List<string>
        {
            prop1.GetDeliveryApiValue(expanding)!.ToString(),
            prop1.GetDeliveryApiValue(expanding)!.ToString(),
            prop1.GetDeliveryApiValue(expanding)!.ToString(),
            prop1.GetDeliveryApiValue(expanding)!.ToString()
        };

        Assert.AreEqual("Delivery API value: 1", results.First());
        Assert.AreEqual(expectedConverterHits, results.Distinct().Count());

        propertyValueConverter.Verify(
            converter => converter.ConvertIntermediateToDeliveryApiObject(
                It.IsAny<IPublishedElement>(),
                It.IsAny<IPublishedPropertyType>(),
                It.IsAny<PropertyCacheLevel>(),
                It.IsAny<object?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()),
            Times.Exactly(expectedConverterHits));
    }

    [TestCase(PropertyCacheLevel.Elements, false)]
    [TestCase(PropertyCacheLevel.Elements, true)]
    [TestCase(PropertyCacheLevel.Element, false)]
    [TestCase(PropertyCacheLevel.Element, true)]
    public void PublishedElementProperty_CachesDeliveryApiValuePerRequestedCultureAndSegment_WhenNotVaryingByThem(PropertyCacheLevel cacheLevel, bool expanding)
    {
        var variationContextAccessor = new TestVariationContextAccessor();
        var propertyValueConverter = new Mock<IDeliveryApiPropertyValueConverter>();
        var invocationCount = 0;
        propertyValueConverter.Setup(p => p.ConvertIntermediateToDeliveryApiObject(
            It.IsAny<IPublishedElement>(),
            It.IsAny<IPublishedPropertyType>(),
            It.IsAny<PropertyCacheLevel>(),
            It.IsAny<object?>(),
            It.IsAny<bool>(),
            It.IsAny<bool>()))
            .Returns(() => $"{variationContextAccessor.VariationContext!.Culture}/{variationContextAccessor.VariationContext.Segment}: {++invocationCount}");
        propertyValueConverter.Setup(p => p.IsConverter(It.IsAny<IPublishedPropertyType>())).Returns(true);
        propertyValueConverter.Setup(p => p.GetPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(cacheLevel);
        propertyValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(cacheLevel);
        propertyValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevelForExpansion(It.IsAny<IPublishedPropertyType>())).Returns(cacheLevel);

        var propertyType = SetupPublishedPropertyType(propertyValueConverter.Object, "something", "Some.Thing");

        var elementType = new Mock<IPublishedContentType>();
        elementType.SetupGet(e => e.ItemType).Returns(PublishedItemType.Element);
        elementType.SetupGet(e => e.Variations).Returns(ContentVariation.Nothing);
        var element = new Mock<IPublishedElement>();
        element.SetupGet(e => e.ContentType).Returns(elementType.Object);

        var propertyData = new PropertyData { Culture = string.Empty, Segment = string.Empty, Value = "n/a" };
        var property = new PublishedProperty(propertyType, element.Object, variationContextAccessor, CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), cacheLevel);

        string? GetValue(string culture, string segment)
        {
            variationContextAccessor.VariationContext = new VariationContext(culture, segment);
            return property.GetDeliveryApiValue(expanding)?.ToString();
        }

        Assert.Multiple(() =>
        {
            Assert.AreEqual("en-US/: 1", GetValue("en-US", string.Empty));
            Assert.AreEqual("da-DK/: 2", GetValue("da-DK", string.Empty));
            Assert.AreEqual("da-DK/vip: 3", GetValue("da-DK", "vip"));
            Assert.AreEqual("en-US/: 1", GetValue("en-US", string.Empty));
            Assert.AreEqual("da-DK/: 2", GetValue("da-DK", string.Empty));
            Assert.AreEqual("da-DK/vip: 3", GetValue("da-DK", "vip"));
        });
    }
}
