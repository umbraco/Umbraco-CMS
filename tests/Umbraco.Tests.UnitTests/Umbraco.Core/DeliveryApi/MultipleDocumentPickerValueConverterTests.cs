using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

[TestFixture]
public class MultipleDocumentPickerValueConverterTests : PropertyValueConverterTests
{
    [Test]
    public void MultipleDocumentPickerValueConverter_YieldsACollectionOfDocuments()
    {
        var valueConverter = CreateValueConverter();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(typeof(IEnumerable<IPublishedContent>), valueConverter.GetPropertyValueType(PropertyType()));
            Assert.AreEqual(typeof(IEnumerable<IApiContent>), valueConverter.GetDeliveryApiPropertyValueType(PropertyType()));
        });
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_ConvertsTheKeysToTheirDocuments()
    {
        var valueConverter = CreateValueConverter();

        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(PublishedContent.Key),
            false) as IEnumerable<IPublishedContent>;

        Assert.NotNull(result);
        Assert.AreEqual(1, result.Count());
        Assert.AreEqual(PublishedContent.Key, result.First().Key);
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_SkipsKeysThatDoNotResolve()
    {
        var valueConverter = CreateValueConverter();

        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(PublishedContent.Key, Guid.NewGuid()),
            false) as IEnumerable<IPublishedContent>;

        Assert.NotNull(result);
        Assert.AreEqual(1, result.Count());
        Assert.AreEqual(PublishedContent.Key, result.First().Key);
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_ReadsTheDocumentsInOneBatch()
    {
        var valueConverter = CreateValueConverter();
        var missingKey = Guid.NewGuid();

        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(PublishedContent.Key, missingKey, PublishedContent.Key),
            false) as IEnumerable<IPublishedContent>;

        Assert.Multiple(() =>
        {
            Assert.That(result?.Select(x => x.Key), Is.EqualTo(new[] { PublishedContent.Key, PublishedContent.Key }));
            PublishedContentCacheMock.Verify(
                x => x.GetByIds(false, It.Is<IReadOnlyCollection<Guid>>(keys => keys.SequenceEqual(new[] { PublishedContent.Key, missingKey }))),
                Times.Once);
        });
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_DoesNotYieldPickedMedia()
    {
        var valueConverter = CreateValueConverter();

        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(PublishedMedia.Key),
            false) as IEnumerable<IPublishedContent>;

        Assert.NotNull(result);
        Assert.IsEmpty(result);
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_ReadsAValueStoredAsCommaSeparatedUdis()
    {
        var valueConverter = CreateValueConverter();
        var missingKey = Guid.NewGuid();

        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            $"{new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key)},{new GuidUdi(Constants.UdiEntityType.Document, missingKey)}",
            false) as IEnumerable<IPublishedContent>;

        Assert.That(result?.Select(x => x.Key), Is.EqualTo(new[] { PublishedContent.Key }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("[]")]
    public void MultipleDocumentPickerValueConverter_ConvertsAnEmptyValueToAnEmptyCollection(string? inter)
    {
        var valueConverter = CreateValueConverter();

        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            inter,
            false) as IEnumerable<IPublishedContent>;

        Assert.NotNull(result);
        Assert.IsEmpty(result);
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_BuildsDeliveryApiOutput()
    {
        var valueConverter = CreateValueConverter();

        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(PublishedContent.Key),
            false,
            false) as IEnumerable<IApiContent>;

        Assert.NotNull(result);
        var content = result.Single();
        Assert.AreEqual("The page", content.Name);
        Assert.AreEqual(PublishedContent.Key, content.Id);
        Assert.AreEqual("TheContentType", content.ContentType);
    }

    [Test]
    public void MultipleDocumentPickerValueConverter_YieldsNothingForUnroutableContent()
    {
        var routeBuilder = new Mock<IApiContentRouteBuilder>();
        routeBuilder
            .Setup(builder => builder.Build(PublishedContent, It.IsAny<string?>()))
            .Returns((IApiContentRoute?)null);
        var valueConverter = CreateValueConverter(routeBuilder.Object);

        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(PublishedContent.Key),
            false,
            false) as IEnumerable<IApiContent>;

        Assert.NotNull(result);
        Assert.IsEmpty(result);
    }

    [TestCase("nl-NL", new[] { "nl-NL", "invariant" })]
    [TestCase("NL-nl", new[] { "nl-NL", "invariant" })]
    [TestCase("da-DK", new[] { "invariant" })]
    [TestCase("", new[] { "invariant" })]
    [TestCase(null, new[] { "nl-NL", "en-US", "invariant" })]
    public void MultipleDocumentPickerValueConverter_WithPreview_OmitsDocumentsWithoutTheRequestedCultureFromDeliveryApiOutput(string? requestedCulture, string[] expectedDocuments)
    {
        var documentsByName = new Dictionary<string, IPublishedContent>
        {
            ["nl-NL"] = CreateCultureVariantContent("nl-NL"),
            ["en-US"] = CreateCultureVariantContent("en-US"),
            ["invariant"] = DraftContent,
        };
        PublishedContentCacheMock
            .Setup(cache => cache.GetByIds(true, It.IsAny<IReadOnlyCollection<Guid>>()))
            .Returns([.. documentsByName.Values]);

        var result = CreateValueConverter(apiContentBuilder: CreateKeyOnlyApiContentBuilder(), variationContextAccessor: CreateVariationContextAccessor(requestedCulture)).ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize([.. documentsByName.Values.Select(document => document.Key)]),
            true,
            false) as IEnumerable<IApiContent>;

        Assert.That(result?.Select(content => content.Id), Is.EqualTo(expectedDocuments.Select(name => documentsByName[name].Key)));
    }

    // Only the Delivery API output omits documents without the requested culture for now. The Razor output will do the same
    // in a new major; until then it keeps its existing behaviour.
    [Test]
    public void MultipleDocumentPickerValueConverter_WithPreview_ConvertIntermediateToObject_ReturnsDocumentsWithoutTheRequestedCulture()
    {
        IPublishedContent document = CreateCultureVariantContent("nl-NL");
        PublishedContentCacheMock
            .Setup(cache => cache.GetByIds(true, It.IsAny<IReadOnlyCollection<Guid>>()))
            .Returns([document]);

        var result = CreateValueConverter(variationContextAccessor: CreateVariationContextAccessor("da-DK")).ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            PropertyType(),
            PropertyCacheLevel.Element,
            Serialize(document.Key),
            true) as IEnumerable<IPublishedContent>;

        Assert.That(result?.Select(content => content.Key), Is.EqualTo(new[] { document.Key }));
    }

    private MultipleDocumentPickerValueConverter CreateValueConverter(
        IApiContentRouteBuilder? routeBuilder = null,
        IApiContentBuilder? apiContentBuilder = null,
        IVariationContextAccessor? variationContextAccessor = null)
        => new(
            Serializer(),
            PublishedContentCacheMock.Object,
            apiContentBuilder ?? new ApiContentBuilder(
                new ApiContentNameProvider(),
                routeBuilder ?? CreateContentRouteBuilder(ApiContentPathProvider, CreateGlobalSettings()),
                CreateOutputExpansionStrategyAccessor(),
                CreateVariationContextAccessor()),
            variationContextAccessor ?? CreateVariationContextAccessor());

    private static IApiContentBuilder CreateKeyOnlyApiContentBuilder()
    {
        var apiContentBuilder = new Mock<IApiContentBuilder>();
        apiContentBuilder
            .Setup(builder => builder.Build(It.IsAny<IPublishedContent>()))
            .Returns((IPublishedContent content) => Mock.Of<IApiContent>(apiContent => apiContent.Id == content.Key));
        return apiContentBuilder.Object;
    }

    private IVariationContextAccessor CreateVariationContextAccessor(string? culture)
    {
        IVariationContextAccessor variationContextAccessor = CreateVariationContextAccessor();
        variationContextAccessor.VariationContext = culture is null ? null : new VariationContext(culture);
        return variationContextAccessor;
    }

    private static IPublishedContent CreateCultureVariantContent(string isoCode)
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(type => type.ItemType).Returns(PublishedItemType.Content);
        contentType.SetupGet(type => type.Variations).Returns(ContentVariation.Culture);

        var content = new Mock<IPublishedContent>();
        content.SetupGet(item => item.Key).Returns(Guid.NewGuid());
        content.SetupGet(item => item.ContentType).Returns(contentType.Object);
        content.SetupGet(item => item.Cultures).Returns(new Dictionary<string, PublishedCultureInfo>(StringComparer.OrdinalIgnoreCase)
        {
            [isoCode] = new PublishedCultureInfo(isoCode, isoCode, null, DateTime.MinValue),
        });
        return content.Object;
    }

    private static IPublishedPropertyType PropertyType()
    {
        var propertyType = new Mock<IPublishedPropertyType>();
        propertyType.SetupGet(p => p.Alias).Returns("test");
        return propertyType.Object;
    }

    private static IJsonSerializer Serializer() => new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());

    private static string Serialize(params Guid[] keys) => Serializer().Serialize(keys);
}
