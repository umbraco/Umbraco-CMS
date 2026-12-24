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
        Assert.That(valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType.Object), Is.EqualTo(typeof(IEnumerable<IApiElement>)));
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            $"[\"{PublishedElement.Key}\"]",
            false,
            false) as IEnumerable<IApiElement>;

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Count(), Is.EqualTo(1));
        var element = result.First();
        Assert.That(element.Id, Is.EqualTo(PublishedElement.Key));
        Assert.That(element.Name, Is.EqualTo(PublishedElement.Name));
        Assert.That(element.ContentType, Is.EqualTo("TheElementType"));
        Assert.That(element.Properties, Is.Empty);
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
        Assert.That(valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType.Object), Is.EqualTo(typeof(IEnumerable<IApiElement>)));
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            $"[\"{key}\"]",
            false,
            false) as IEnumerable<IApiElement>;

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Count(), Is.EqualTo(1));
        var element = result.First();
        Assert.That(element.Id, Is.EqualTo(key));
        Assert.That(element.Name, Is.EqualTo("The element"));
        Assert.That(element.ContentType, Is.EqualTo("theElementType"));
        Assert.That(element.Properties, Has.Count.EqualTo(2));
        Assert.That(element.Properties[DeliveryApiPropertyType.Alias], Is.EqualTo("Delivery API value"));
        Assert.That(element.Properties[DefaultPropertyType.Alias], Is.EqualTo("Default value"));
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
