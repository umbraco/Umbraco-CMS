using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

[TestFixture]
public class ElementPickerValueConverterTests : PropertyValueConverterTests
{
    [Test]
    public void ElementPickerValueConverter_Does_Not_Share_Values_Across_Cultures()
    {
        // The output depends on the request's culture, so it mustn't be cached in the elements cache, which shares one
        // value across cultures for a property on an item that doesn't vary by culture.
        var valueConverter = CreateValueConverter();

        Assert.AreEqual(PropertyCacheLevel.Snapshot, valueConverter.GetDeliveryApiPropertyCacheLevel(Mock.Of<IPublishedPropertyType>()));
        Assert.AreEqual(PropertyCacheLevel.Snapshot, valueConverter.GetPropertyCacheLevel(Mock.Of<IPublishedPropertyType>()));
    }

    private ElementPickerValueConverter CreateValueConverter(IVariationContextAccessor? variationContextAccessor = null) =>
        new(
            new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
            PublishedElementCacheMock.Object,
            variationContextAccessor ?? CreateVariationContextAccessor(),
            new ApiElementBuilder(CreateOutputExpansionStrategyAccessor()));

    [Test]
    public void ElementPickerValueConverter_BuildsDeliveryApiOutput()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var valueConverter = CreateValueConverter();
        Assert.AreEqual(typeof(IEnumerable<IApiElement>), valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType.Object));
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            $"[\"{PublishedElement.Key}\"]",
            false,
            false) as IEnumerable<IApiElement>;

        Assert.NotNull(result);
        Assert.AreEqual(1, result!.Count());
        var element = result.First();
        Assert.AreEqual(PublishedElement.Key, element.Id);
        Assert.AreEqual(PublishedElement.Name, element.Name);
        Assert.AreEqual("TheElementType", element.ContentType);
        Assert.IsEmpty(element.Properties);
    }

    [Test]
    public void ElementPickerValueConverter_RendersContentProperties()
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(c => c.Alias).Returns("theElementType");
        contentType.SetupGet(c => c.ItemType).Returns(PublishedItemType.Content);

        var publishedElement = new Mock<IPublishedElement>();
        publishedElement.SetupGet(c => c.ContentType).Returns(contentType.Object);

        var propertyData = new PropertyData { Value = "n/a", Culture = "abc", Segment = string.Empty };

        var prop1 = new PublishedProperty(DeliveryApiPropertyType, publishedElement.Object, CreateVariationContextAccessor(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
        var prop2 = new PublishedProperty(DefaultPropertyType, publishedElement.Object, CreateVariationContextAccessor(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);

        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var key = Guid.NewGuid();
        ConfigurePublishedElementMock(publishedElement, key, "The element", contentType.Object, [prop1, prop2]);

        PublishedElementCacheMock
            .Setup(ecc => ecc.GetByIds(false, It.Is<IReadOnlyCollection<Guid>>(keys => keys.SequenceEqual(new[] { key }))))
            .Returns([publishedElement.Object]);

        var valueConverter = CreateValueConverter();
        Assert.AreEqual(typeof(IEnumerable<IApiElement>), valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType.Object));
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            $"[\"{key}\"]",
            false,
            false) as IEnumerable<IApiElement>;

        Assert.NotNull(result);
        Assert.AreEqual(1, result!.Count());
        var element = result.First();
        Assert.AreEqual(key, element.Id);
        Assert.AreEqual("The element", element.Name);
        Assert.AreEqual("theElementType", element.ContentType);
        Assert.AreEqual(2, element.Properties.Count);
        Assert.AreEqual("Delivery API value", element.Properties[DeliveryApiPropertyType.Alias]);
        Assert.AreEqual("Default value", element.Properties[DefaultPropertyType.Alias]);
    }

    [TestCase("nl-NL", new[] { "nl-NL" })]
    [TestCase("NL-nl", new[] { "nl-NL" })]
    [TestCase("da-DK", new string[0])]
    [TestCase("", new string[0])]
    [TestCase(null, new[] { "nl-NL", "en-US" })]
    public void Preview_Filters_By_Culture_Only_When_A_Variation_Context_Is_Set(string? requestedCulture, string[] expectedCultures)
    {
        var elementsByCulture = new Dictionary<string, IPublishedElement>
        {
            ["nl-NL"] = CreateVariant("nl-NL"),
            ["en-US"] = CreateVariant("en-US"),
        };
        Guid[] keys = elementsByCulture.Values.Select(element => element.Key).ToArray();
        PublishedElementCacheMock
            .Setup(cache => cache.GetByIds(true, It.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(keys))))
            .Returns([.. elementsByCulture.Values]);

        IVariationContextAccessor variationContextAccessor = CreateVariationContextAccessor();
        variationContextAccessor.VariationContext = requestedCulture is null ? null : new VariationContext(requestedCulture);
        var result = (IEnumerable<IPublishedElement>)CreateValueConverter(variationContextAccessor)
            .ConvertIntermediateToObject(
                Mock.Of<IPublishedElement>(),
                Mock.Of<IPublishedPropertyType>(),
                PropertyCacheLevel.Element,
                $"[{string.Join(",", keys.Select(key => $"\"{key}\""))}]",
                preview: true)!;

        Guid[] expectedKeys = expectedCultures.Select(culture => elementsByCulture[culture].Key).ToArray();
        Assert.That(result.Select(element => element.Key), Is.EqualTo(expectedKeys));
        PublishedElementCacheMock.Verify(
            cache => cache.GetByIds(false, It.IsAny<IReadOnlyCollection<Guid>>()),
            Times.Never());
    }

    [TestCase("nl-NL", new[] { "nl-NL" })]
    [TestCase("NL-nl", new[] { "nl-NL" })]
    [TestCase("da-DK", new string[0])]
    [TestCase("", new string[0])]
    [TestCase(null, new[] { "nl-NL", "en-US" })]
    public void Preview_Delivery_Api_Output_Filters_By_Culture_Only_When_A_Variation_Context_Is_Set(string? requestedCulture, string[] expectedCultures)
    {
        var elementsByCulture = new Dictionary<string, IPublishedElement>
        {
            ["nl-NL"] = CreateVariant("nl-NL"),
            ["en-US"] = CreateVariant("en-US"),
        };
        Guid[] keys = elementsByCulture.Values.Select(element => element.Key).ToArray();
        PublishedElementCacheMock
            .Setup(cache => cache.GetByIds(true, It.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(keys))))
            .Returns([.. elementsByCulture.Values]);

        IVariationContextAccessor variationContextAccessor = CreateVariationContextAccessor();
        variationContextAccessor.VariationContext = requestedCulture is null ? null : new VariationContext(requestedCulture);
        var result = (IEnumerable<IApiElement>)CreateValueConverter(variationContextAccessor)
            .ConvertIntermediateToDeliveryApiObject(
                Mock.Of<IPublishedElement>(),
                Mock.Of<IPublishedPropertyType>(),
                PropertyCacheLevel.Element,
                $"[{string.Join(",", keys.Select(key => $"\"{key}\""))}]",
                preview: true,
                expanding: false)!;

        Guid[] expectedKeys = expectedCultures.Select(culture => elementsByCulture[culture].Key).ToArray();
        Assert.That(result.Select(element => element.Id), Is.EqualTo(expectedKeys));
        PublishedElementCacheMock.Verify(
            cache => cache.GetByIds(false, It.IsAny<IReadOnlyCollection<Guid>>()),
            Times.Never());
    }

    private static IPublishedElement CreateVariant(string isoCode)
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(type => type.Variations).Returns(ContentVariation.Culture);
        var element = new Mock<IPublishedElement>();
        element.SetupGet(item => item.Key).Returns(Guid.NewGuid());
        element.SetupGet(item => item.ContentType).Returns(contentType.Object);
        element.SetupGet(item => item.Cultures).Returns(new Dictionary<string, PublishedCultureInfo>(StringComparer.OrdinalIgnoreCase)
        {
            [isoCode] = new PublishedCultureInfo(isoCode, isoCode, null, DateTime.MinValue),
        });
        return element.Object;
    }
}
