using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Infrastructure.HybridCache;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

[TestFixture]
public class ContentPickerValueConverterTests : PropertyValueConverterTests
{
    private ContentPickerValueConverter CreateValueConverter(
        IApiContentNameProvider? nameProvider = null,
        IApiContentBuilder? apiContentBuilder = null,
        IVariationContextAccessor? variationContextAccessor = null)
        => new ContentPickerValueConverter(
            PublishedContentCacheMock.Object,
            apiContentBuilder ?? new ApiContentBuilder(
                nameProvider ?? new ApiContentNameProvider(),
                CreateContentRouteBuilder(ApiContentPathProvider, CreateGlobalSettings()),
                CreateOutputExpansionStrategyAccessor(),
                CreateVariationContextAccessor()),
            variationContextAccessor ?? CreateVariationContextAccessor());

    [Test]
    public void ContentPickerValueConverter_ReadsTheFirstDocumentOfAValueHoldingSeveral()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");
        var first = Guid.NewGuid();

        var result = CreateValueConverter().ConvertSourceToIntermediate(
            Mock.Of<IPublishedElement>(),
            publishedPropertyType.Object,
            $"{new GuidUdi(Constants.UdiEntityType.Media, Guid.NewGuid())},{new GuidUdi(Constants.UdiEntityType.Document, first)},{new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid())}",
            false);

        Assert.AreEqual(new GuidUdi(Constants.UdiEntityType.Document, first), result);
    }

    [Test]
    public void ContentPickerValueConverter_ReadsTheFirstDocumentOfAJsonArrayOfKeys()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");
        var first = Guid.NewGuid();

        var result = CreateValueConverter().ConvertSourceToIntermediate(
            Mock.Of<IPublishedElement>(),
            publishedPropertyType.Object,
            $"[\"{first}\",\"{Guid.NewGuid()}\"]",
            false);

        Assert.AreEqual(new GuidUdi(Constants.UdiEntityType.Document, first), result);
    }

    [Test]
    public void ContentPickerValueConverter_ReadsTheUdiItStores()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");
        var udi = new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid());

        var result = CreateValueConverter().ConvertSourceToIntermediate(
            Mock.Of<IPublishedElement>(),
            publishedPropertyType.Object,
            udi.ToString(),
            false);

        Assert.AreEqual(udi, result);
    }

    [Test]
    public void ContentPickerValueConverter_BuildsDeliveryApiOutput()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var valueConverter = CreateValueConverter();
        Assert.AreEqual(typeof(IApiContent), valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType.Object));
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key),
            false,
            false) as IApiContent;

        Assert.NotNull(result);
        Assert.AreEqual("The page", result.Name);
        Assert.AreEqual(PublishedContent.Key, result.Id);
        Assert.AreEqual("/the-page-url/", result.Route.Path);
        Assert.AreEqual("TheContentType", result.ContentType);
        Assert.IsEmpty(result.Properties);
    }

    [Test]
    public void ContentPickerValueConverter_CanCustomizeContentNameInDeliveryApiOutput()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var customNameProvider = new Mock<IApiContentNameProvider>();
        customNameProvider.Setup(n => n.GetName(PublishedContent)).Returns($"Custom name for: {PublishedContent.Name}");

        var valueConverter = CreateValueConverter(customNameProvider.Object);
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key),
            false,
            false) as IApiContent;

        Assert.NotNull(result);
        Assert.AreEqual("Custom name for: The page", result.Name);
    }

    [Test]
    public void ContentPickerValueConverter_RendersContentProperties()
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(c => c.Alias).Returns("thePageType");
        contentType.SetupGet(c => c.ItemType).Returns(PublishedItemType.Content);

        var content = new Mock<IPublishedContent>();
        content.SetupGet(c => c.ContentType).Returns(contentType.Object);

        var propertyData = new PropertyData { Value = "n/a", Culture = "abc", Segment = string.Empty };

        var prop1 = new PublishedProperty(DeliveryApiPropertyType, content.Object, CreateVariationContextAccessor(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
        var prop2 = new PublishedProperty(DefaultPropertyType, content.Object, CreateVariationContextAccessor(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);

        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var key = Guid.NewGuid();
        var urlSegment = "page-url-segment";
        var name = "The page";
        ConfigurePublishedContentMock(content, key, name, PublishedContentType, new[] { prop1, prop2 });

        PublishedUrlProviderMock
            .Setup(p => p.GetUrl(content.Object, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<Uri?>()))
            .Returns(urlSegment);
        PublishedContentCacheMock
            .Setup(pcc => pcc.GetById(false, key))
            .Returns(content.Object);

        var valueConverter = CreateValueConverter();
        Assert.AreEqual(typeof(IApiContent), valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType.Object));
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, key),
            false,
            false) as IApiContent;

        Assert.NotNull(result);
        Assert.AreEqual("The page", result.Name);
        Assert.AreEqual(content.Object.Key, result.Id);
        Assert.AreEqual("/page-url-segment/", result.Route.Path);
        Assert.AreEqual("TheContentType", result.ContentType);
        Assert.AreEqual(2, result.Properties.Count);
        Assert.AreEqual("Delivery API value", result.Properties[DeliveryApiPropertyType.Alias]);
        Assert.AreEqual("Default value", result.Properties[DefaultPropertyType.Alias]);
    }

    [Test]
    public void ContentPickerValueConverter_WithPreview_BuildsDeliveryApiOutputForDraftContent()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var valueConverter = CreateValueConverter();
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, DraftContent.Key),
            true,
            false) as IApiContent;

        Assert.NotNull(result);
        Assert.AreEqual("The page (draft)", result.Name);
        Assert.AreEqual(DraftContent.Key, result.Id);
    }

    [Test]
    public void ContentPickerValueConverter_WithoutPreview_ReturnsNullForDraftOnlyContent()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var valueConverter = CreateValueConverter();
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, DraftContent.Key),
            false,
            false);

        Assert.Null(result);
    }

    [Test]
    public void ContentPickerValueConverter_WithPreview_ConvertIntermediateToObject_ReturnsDraftContent()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var valueConverter = CreateValueConverter();
        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, DraftContent.Key),
            true);

        Assert.NotNull(result);
        Assert.IsInstanceOf<IPublishedContent>(result);
        Assert.AreEqual(DraftContent.Key, ((IPublishedContent)result).Key);
    }

    [Test]
    public void ContentPickerValueConverter_WithoutPreview_ConvertIntermediateToObject_ReturnsNullForDraftOnlyContent()
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns("test");

        var valueConverter = CreateValueConverter();
        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, DraftContent.Key),
            false);

        Assert.Null(result);
    }

    [TestCase(Constants.Conventions.Content.InternalRedirectId)]
    [TestCase(Constants.Conventions.Content.Redirect)]
    public void ContentPickerValueConverter_ExcludedRoutingProperty_ReturnsRawIntermediateValue(string alias)
    {
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.Alias).Returns(alias);

        var inter = new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid());

        var valueConverter = CreateValueConverter();
        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedContent>(),
            publishedPropertyType.Object,
            PropertyCacheLevel.Element,
            inter,
            false);

        Assert.AreEqual(inter, result);
    }

    [TestCase("nl-NL", true)]
    [TestCase("NL-nl", true)]
    [TestCase("da-DK", false)]
    [TestCase("", false)]
    [TestCase(null, true)]
    public void ContentPickerValueConverter_WithPreview_OmitsContentWithoutTheRequestedCultureFromDeliveryApiOutput(string? requestedCulture, bool expectContent)
    {
        IPublishedContent content = CreateCultureVariantContent("nl-NL");

        var result = CreateValueConverter(apiContentBuilder: CreateKeyOnlyApiContentBuilder(), variationContextAccessor: CreateVariationContextAccessor(requestedCulture)).ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            Mock.Of<IPublishedPropertyType>(),
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, content.Key),
            true,
            false) as IApiContent;

        Assert.AreEqual(expectContent ? content.Key : null, result?.Id);
    }

    [Test]
    public void ContentPickerValueConverter_WithPreview_KeepsInvariantContentInDeliveryApiOutputForAnyRequestedCulture()
    {
        var result = CreateValueConverter(apiContentBuilder: CreateKeyOnlyApiContentBuilder(), variationContextAccessor: CreateVariationContextAccessor("da-DK")).ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedContent>(),
            Mock.Of<IPublishedPropertyType>(),
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, DraftContent.Key),
            true,
            false) as IApiContent;

        Assert.AreEqual(DraftContent.Key, result?.Id);
    }

    // Only the Delivery API output omits documents without the requested culture for now. The Razor output will do the same
    // in a new major; until then it keeps its existing behaviour.
    [Test]
    public void ContentPickerValueConverter_WithPreview_ConvertIntermediateToObject_ReturnsContentWithoutTheRequestedCulture()
    {
        IPublishedContent content = CreateCultureVariantContent("nl-NL");

        var result = CreateValueConverter(variationContextAccessor: CreateVariationContextAccessor("da-DK")).ConvertIntermediateToObject(
            Mock.Of<IPublishedContent>(),
            Mock.Of<IPublishedPropertyType>(),
            PropertyCacheLevel.Element,
            new GuidUdi(Constants.UdiEntityType.Document, content.Key),
            true) as IPublishedContent;

        Assert.AreEqual(content.Key, result?.Key);
    }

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

    private IPublishedContent CreateCultureVariantContent(string isoCode)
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

        PublishedContentCacheMock
            .Setup(cache => cache.GetById(true, content.Object.Key))
            .Returns(content.Object);
        return content.Object;
    }
}
