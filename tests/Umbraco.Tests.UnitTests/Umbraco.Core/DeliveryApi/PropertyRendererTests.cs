using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

[TestFixture]
public class PropertyRendererTests : DeliveryApiTests
{
    [TestCase(123)]
    [TestCase("hello, world")]
    [TestCase(null)]
    [TestCase("")]
    public void NoFallback_YieldsPropertyValueWhenValueIsSet(object value)
    {
        var property = SetupProperty(value, true);
        var renderer = new ApiPropertyRenderer(new NoopPublishedValueFallback());

        Assert.That(renderer.GetPropertyValue(property, false), Is.EqualTo(value));
    }

    [TestCase(123)]
    [TestCase("hello, world")]
    [TestCase(null)]
    [TestCase("")]
    public void NoFallback_YieldsNullWhenValueIsNotSet(object? value)
    {
        var property = SetupProperty(value, false);
        var renderer = new ApiPropertyRenderer(new NoopPublishedValueFallback());

        Assert.That(renderer.GetPropertyValue(property, false), Is.EqualTo(null));
    }

    [TestCase(123)]
    [TestCase("hello, world")]
    [TestCase(null)]
    [TestCase("")]
    public void CustomFallback_YieldsCustomFallbackValueWhenValueIsNotSet(object? value)
    {
        var property = SetupProperty(value, false);
        object? defaultValue = "Default value";
        var customPublishedValueFallback = new Mock<IPublishedValueFallback>();
        customPublishedValueFallback
            .Setup(p => p.TryGetValue(property, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<Fallback>(), It.IsAny<object?>(), out defaultValue))
            .Returns(true);
        var renderer = new ApiPropertyRenderer(customPublishedValueFallback.Object);

        Assert.That(renderer.GetPropertyValue(property, false), Is.EqualTo("Default value"));
    }

    // The property has no value for the segment it resolves, whether or not the variation context segment is set.
    [TestCase("")]
    [TestCase("s1")]
    public void DefaultSegmentFallback_YieldsDeliveryApiValueOfDefaultSegmentWhenValueIsNotSetForActiveSegment(string variationContextSegment)
    {
        var property = SetupPropertyWithDefaultSegmentValue();
        var publishedValueFallback = new PublishedValueFallback(
            ServiceContext.CreatePartial(),
            new TestVariationContextAccessor { VariationContext = new VariationContext(segment: variationContextSegment) },
            Mock.Of<IPropertyRenderingContextAccessor>());
        var renderer = new ApiPropertyRenderer(publishedValueFallback);

        Assert.That(renderer.GetPropertyValue(property, false), Is.EqualTo("Default segment Delivery API value"));
    }

    [Test]
    public void DefaultSegmentFallback_TakesPrecedenceOverCustomFallback()
    {
        var property = SetupPropertyWithDefaultSegmentValue();
        var customPublishedValueFallback = new Mock<IPublishedValueFallback>();
        var renderer = new ApiPropertyRenderer(customPublishedValueFallback.Object);

        Assert.That(renderer.GetPropertyValue(property, false), Is.EqualTo("Default segment Delivery API value"));
        object? value;
        customPublishedValueFallback.Verify(
            p => p.TryGetValue(It.IsAny<IPublishedProperty>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<Fallback>(), It.IsAny<object?>(), out value),
            Times.Never);
    }

    private IPublishedProperty SetupPropertyWithDefaultSegmentValue()
    {
        var propertyTypeMock = new Mock<IPublishedPropertyType>();
        propertyTypeMock.SetupGet(p => p.Variations).Returns(ContentVariation.Segment);

        var propertyMock = new Mock<IPublishedProperty>();
        propertyMock.Setup(p => p.PropertyType).Returns(propertyTypeMock.Object);
        propertyMock.SetupGet(p => p.Alias).Returns("test");
        propertyMock.Setup(p => p.HasValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(false);
        propertyMock.Setup(p => p.HasValue(It.IsAny<string?>(), string.Empty)).Returns(true);
        propertyMock.Setup(p => p.GetValue(It.IsAny<string?>(), string.Empty)).Returns("Default segment rendering value");
        propertyMock
            .Setup(p => p.GetDeliveryApiValue(It.IsAny<bool>(), It.IsAny<string?>(), string.Empty))
            .Returns("Default segment Delivery API value");

        return propertyMock.Object;
    }

    private IPublishedProperty SetupProperty(object? value, bool isValue)
    {
        var propertyTypeMock = new Mock<IPublishedPropertyType>();
        propertyTypeMock.SetupGet(p => p.CacheLevel).Returns(PropertyCacheLevel.None);
        propertyTypeMock.SetupGet(p => p.DeliveryApiCacheLevel).Returns(PropertyCacheLevel.None);

        var propertyMock = new Mock<IPublishedProperty>();
        propertyMock.Setup(p => p.PropertyType).Returns(propertyTypeMock.Object);
        propertyMock.Setup(p => p.HasValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(isValue);
        propertyMock
            .Setup(p => p.GetDeliveryApiValue(It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns(value);

        return propertyMock.Object;
    }
}
