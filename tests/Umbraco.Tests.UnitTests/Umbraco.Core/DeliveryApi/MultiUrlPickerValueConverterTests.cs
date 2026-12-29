using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

[TestFixture]
public class MultiUrlPickerValueConverterTests : PropertyValueConverterTests
{
    [Test]
    public void SingleUrlPickerValueConverter_YieldsOneLink()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: false);

        var valueConverter = MultiUrlPickerValueConverter(false);

        Assert.That(valueConverter.GetPropertyValueType(publishedPropertyType), Is.EqualTo(typeof(Link)));
    }

    [Test]
    public void MultiUrlPickerValueConverter_YieldsACollectionOfLinks()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);

        Assert.That(valueConverter.GetPropertyValueType(publishedPropertyType), Is.EqualTo(typeof(IEnumerable<Link>)));
    }

    [Test]
    public void SingleUrlPickerValueConverter_ConvertsContentToLinksWithContentInfo()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: false);

        var valueConverter = MultiUrlPickerValueConverter(false);
        Assert.That(valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType), Is.EqualTo(typeof(IEnumerable<ApiLink>)));

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key)
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo(PublishedContent.Name));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.Content));
        Assert.That(link.DestinationId, Is.EqualTo(PublishedContent.Key));
        Assert.That(link.DestinationType, Is.EqualTo("TheContentType"));
        Assert.That(link.Url, Is.Null);
        Assert.That(link.Target, Is.Null);
        var route = link.Route;
        Assert.That(route, Is.Not.Null);
        Assert.That(route.Path, Is.EqualTo("/the-page-url/"));
    }

    [Test]
    public void SingleUrlPickerValueConverter_ConvertsMediaToLinksWithoutContentInfo()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: false);

        var valueConverter = MultiUrlPickerValueConverter(false);
        Assert.That(valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType), Is.EqualTo(typeof(IEnumerable<ApiLink>)));

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Media, PublishedMedia.Key)
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo(PublishedMedia.Name));
        Assert.That(link.DestinationId, Is.EqualTo(PublishedMedia.Key));
        Assert.That(link.DestinationType, Is.EqualTo("TheMediaType"));
        Assert.That(link.Url, Is.EqualTo("the-media-url"));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.Media));
        Assert.That(link.Target, Is.EqualTo(null));
        Assert.That(link.Route, Is.EqualTo(null));
    }

    [Test]
    public void MultiUrlPickerValueConverter_CanHandleMixedLinkTypes()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);
        Assert.That(valueConverter.GetDeliveryApiPropertyValueType(publishedPropertyType), Is.EqualTo(typeof(IEnumerable<ApiLink>)));

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key)
            },
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Media, PublishedMedia.Key)
            },
            new MultiUrlPickerValueEditor.LinkDto
            {
                Name = "The link",
                QueryString = "?something=true",
                Target = "_blank",
                Url = "https://umbraco.com/"
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(3));

        var first = result.First();
        var second = result.Skip(1).First();
        var last = result.Last();

        Assert.That(first.Title, Is.EqualTo(PublishedContent.Name));
        Assert.That(first.LinkType, Is.EqualTo(LinkType.Content));
        Assert.That(first.DestinationId, Is.EqualTo(PublishedContent.Key));
        Assert.That(first.Route, Is.Not.Null);

        Assert.That(second.Title, Is.EqualTo(PublishedMedia.Name));
        Assert.That(second.DestinationId, Is.EqualTo(PublishedMedia.Key));
        Assert.That(second.DestinationType, Is.EqualTo("TheMediaType"));
        Assert.That(second.Route, Is.Null);

        Assert.That(last.Title, Is.EqualTo("The link"));
        Assert.That(last.Url, Is.EqualTo("https://umbraco.com/?something=true"));
        Assert.That(last.LinkType, Is.EqualTo(LinkType.External));
        Assert.That(last.Target, Is.EqualTo("_blank"));
        Assert.That(last.Route, Is.Null);
    }

    [Test]
    public void MultiUrlPickerValueConverter_ConvertsExternalUrlToLinks()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Name = "The link",
                QueryString = "?something=true",
                Target = "_blank",
                Url = "https://umbraco.com/"
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo("The link"));
        Assert.That(link.Url, Is.EqualTo("https://umbraco.com/?something=true"));
        Assert.That(link.QueryString, Is.EqualTo("?something=true"));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.External));
        Assert.That(link.Target, Is.EqualTo("_blank"));
        Assert.That(link.Route, Is.Null);
    }

    [Test]
    public void MultiUrlPickerValueConverter_AppliesExplicitConfigurationToMediaLink()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Media, PublishedMedia.Key),
                Name = "Custom link name",
                QueryString = "?something=true",
                Target = "_blank"
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo("Custom link name"));
        Assert.That(link.DestinationId, Is.EqualTo(PublishedMedia.Key));
        Assert.That(link.DestinationType, Is.EqualTo("TheMediaType"));
        Assert.That(link.Url, Is.EqualTo("the-media-url?something=true"));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.Media));
        Assert.That(link.Target, Is.EqualTo("_blank"));
        Assert.That(link.QueryString, Is.EqualTo("?something=true"));
        Assert.That(link.Route, Is.EqualTo(null));
    }

    [Test]
    public void MultiUrlPickerValueConverter_AppliesExplicitConfigurationToContentLink()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key),
                Name = "Custom link name",
                QueryString = "?something=true",
                Target = "_blank"
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo("Custom link name"));
        Assert.That(link.DestinationId, Is.EqualTo(PublishedContent.Key));
        Assert.That(link.Route!.Path, Is.EqualTo("/the-page-url/"));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.Content));
        Assert.That(link.Target, Is.EqualTo("_blank"));
        Assert.That(link.QueryString, Is.EqualTo("?something=true"));
        Assert.That(link.Url, Is.Null);
    }

    [Test]
    public void MultiUrlPickerValueConverter_PrioritizesContentUrlOverConfiguredUrl()
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key),
                Url = "https://umbraco.com/",
                QueryString = "?something=true"
            }
        });
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo(PublishedContent.Name));
        Assert.That(link.DestinationId, Is.EqualTo(PublishedContent.Key));
        Assert.That(link.Route!.Path, Is.EqualTo("/the-page-url/"));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.Content));
        Assert.That(link.Target, Is.Null);
        Assert.That(link.Url, Is.Null);
    }

    [TestCase(123)]
    [TestCase("123")]
    [TestCase(null)]
    public void SingleUrlPickerValueConverter_ConvertsInvalidValueToEmptyArray(object? inter)
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: false);

        var valueConverter = MultiUrlPickerValueConverter(false);

        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    [TestCase(123)]
    [TestCase("123")]
    [TestCase(null)]
    public void MultiUrlPickerValueConverter_ConvertsInvalidValueToEmptyArray(object? inter)
    {
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        var valueConverter = MultiUrlPickerValueConverter(true);

        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(Mock.Of<IPublishedElement>(), publishedPropertyType, PropertyCacheLevel.Element, inter, false, false) as IEnumerable<ApiLink>;
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    private IApiMediaUrlProvider ApiMediaUrlProvider() => new ApiMediaUrlProvider(PublishedUrlProvider);

    private MultiUrlPickerValueConverterBase MultiUrlPickerValueConverter(bool multiple)
    {
        var routeBuilder = CreateContentRouteBuilder(ApiContentPathProvider, CreateGlobalSettings());
        return multiple
            ? new MultiUrlPickerValueConverter(
                Mock.Of<IProfilingLogger>(),
                Serializer(),
                PublishedUrlProvider,
                new ApiContentNameProvider(),
                ApiMediaUrlProvider(),
                routeBuilder,
                CacheManager.Content,
                CacheManager.Media)
            : new SingleUrlPickerValueConverter(
                Mock.Of<IProfilingLogger>(),
                Serializer(),
                PublishedUrlProvider,
                new ApiContentNameProvider(),
                ApiMediaUrlProvider(),
                routeBuilder,
                CacheManager.Content,
                CacheManager.Media);
    }

    private static IPublishedPropertyType SetupUrlPickerPropertyType(bool multiple)
    {
        UrlPickerConfigurationBase configuration = multiple
            ? new MultiUrlPickerConfiguration { ValidationLimit = new NumberRange { Max = 10 } }
            : new SingleUrlPickerConfiguration();
        var publishedDataType = new PublishedDataType(123, "test", "test", new Lazy<object>(() => configuration));
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.DataType).Returns(publishedDataType);

        return publishedPropertyType.Object;
    }

    private IJsonSerializer Serializer() => new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());

    [Test]
    public void MultiUrlPickerValueConverter_DeliveryApi_ContentLinkWithCulture_IncludesCultureInApiLink()
    {
        // Arrange
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: true);

        // Setup culture-specific URL path
        PublishedUrlProviderMock
            .Setup(p => p.GetUrl(
                PublishedContent,
                It.IsAny<UrlMode>(),
                "fr-FR",
                It.IsAny<Uri?>()))
            .Returns("/fr/the-page-url");

        var valueConverter = MultiUrlPickerValueConverter(true);

        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key),
                Culture = "fr-FR"
            }
        });

        // Act
        var result = valueConverter.ConvertIntermediateToDeliveryApiObject(
            Mock.Of<IPublishedElement>(),
            publishedPropertyType,
            PropertyCacheLevel.Element,
            inter,
            false,
            false) as IEnumerable<ApiLink>;

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count(), Is.EqualTo(1));
        var link = result.First();
        Assert.That(link.Title, Is.EqualTo(PublishedContent.Name));
        Assert.That(link.LinkType, Is.EqualTo(LinkType.Content));
        Assert.That(link.DestinationId, Is.EqualTo(PublishedContent.Key));
        Assert.That(link.DestinationType, Is.EqualTo("TheContentType"));
        Assert.That(link.Url, Is.Null);
        Assert.That(link.Target, Is.Null);
        Assert.That(link.Culture, Is.EqualTo("fr-FR"));
        var route = link.Route;
        Assert.That(route, Is.Not.Null);
        Assert.That(route.Path, Is.EqualTo("/fr/the-page-url/"));
    }

    [Test]
    public void SingleUrlPickerValueConverter_ConvertToObject_ContentLinkWithCulture_GeneratesUrlWithCorrectCulture()
    {
        // Arrange
        IPublishedPropertyType publishedPropertyType = SetupUrlPickerPropertyType(multiple: false);
        PublishedUrlProviderMock
            .Setup(p => p.GetUrl(
                PublishedContent,
                It.IsAny<UrlMode>(),
                "fr-FR",
                It.IsAny<Uri?>()))
            .Returns("/fr/the-page-url");
        var valueConverter = MultiUrlPickerValueConverter(false);
        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto
            {
                Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key),
                Culture = "fr-FR"
            }
        });

        // Act
        var result = valueConverter.ConvertIntermediateToObject(
            Mock.Of<IPublishedElement>(),
            publishedPropertyType,
            PropertyCacheLevel.Element,
            inter,
            false);

        // Assert
        Assert.That(result, Is.Not.Null);
        var link = result as Link;
        Assert.That(link.Url, Is.EqualTo("/fr/the-page-url"));
    }

    [Test]
    public void MultiUrlPickerValueConverter_ConvertToObject_ReadsDocumentsAndMediaInOneBatchEach()
    {
        var publishedDataType = new PublishedDataType(123, "test", "test", new Lazy<object>(() => new MultiUrlPickerConfiguration { MaxNumber = 10 }));
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.DataType).Returns(publishedDataType);

        var otherContentKey = Guid.NewGuid();
        var otherContent = SetupPublishedContent("The other page", otherContentKey, PublishedItemType.Content, PublishedContentType);
        RegisterContentWithProviders(otherContent.Object, false);

        var valueConverter = MultiUrlPickerValueConverter(true);
        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto { Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key) },
            new MultiUrlPickerValueEditor.LinkDto { Udi = new GuidUdi(Constants.UdiEntityType.Media, PublishedMedia.Key) },
            new MultiUrlPickerValueEditor.LinkDto { Udi = new GuidUdi(Constants.UdiEntityType.Document, otherContentKey) },
        });

        var result = valueConverter.ConvertIntermediateToObject(Mock.Of<IPublishedElement>(), publishedPropertyType.Object, PropertyCacheLevel.Element, inter, false) as IEnumerable<Link>;

        Assert.Multiple(() =>
        {
            Assert.That(result?.Select(x => x.Type), Is.EqualTo(new[] { LinkType.Content, LinkType.Media, LinkType.Content }));
            PublishedContentCacheMock.Verify(c => c.GetByIds(false, It.Is<IReadOnlyCollection<Guid>>(k => k.SequenceEqual(new[] { PublishedContent.Key, otherContentKey }))), Times.Once);
            PublishedMediaCacheMock.Verify(c => c.GetByIds(It.Is<IReadOnlyCollection<Guid>>(k => k.SequenceEqual(new[] { PublishedMedia.Key }))), Times.Once);
        });
    }

    [Test]
    public void MultiUrlPickerValueConverter_ConvertToObject_SkipsLinksToMissingContent()
    {
        var publishedDataType = new PublishedDataType(123, "test", "test", new Lazy<object>(() => new MultiUrlPickerConfiguration { MaxNumber = 10 }));
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.DataType).Returns(publishedDataType);

        var valueConverter = MultiUrlPickerValueConverter(true);
        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto { Udi = new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid()) },
            new MultiUrlPickerValueEditor.LinkDto { Udi = new GuidUdi(Constants.UdiEntityType.Document, PublishedContent.Key) },
        });

        var result = valueConverter.ConvertIntermediateToObject(Mock.Of<IPublishedElement>(), publishedPropertyType.Object, PropertyCacheLevel.Element, inter, false) as IEnumerable<Link>;

        Assert.That(result?.Select(x => (x.Udi as GuidUdi)?.Guid), Is.EqualTo(new Guid?[] { PublishedContent.Key }));
    }

    [Test]
    public void MultiUrlPickerValueConverter_ConvertToObject_DoesNotReadTheCachesForExternalLinks()
    {
        var publishedDataType = new PublishedDataType(123, "test", "test", new Lazy<object>(() => new MultiUrlPickerConfiguration { MaxNumber = 10 }));
        var publishedPropertyType = new Mock<IPublishedPropertyType>();
        publishedPropertyType.SetupGet(p => p.DataType).Returns(publishedDataType);

        var valueConverter = MultiUrlPickerValueConverter(true);
        var inter = Serializer().Serialize(new[]
        {
            new MultiUrlPickerValueEditor.LinkDto { Name = "External", Url = "https://example.com" },
        });

        var result = valueConverter.ConvertIntermediateToObject(Mock.Of<IPublishedElement>(), publishedPropertyType.Object, PropertyCacheLevel.Element, inter, false) as IEnumerable<Link>;

        Assert.Multiple(() =>
        {
            Assert.That(result?.Count(), Is.EqualTo(1));
            PublishedContentCacheMock.Verify(c => c.GetByIds(It.IsAny<bool>(), It.IsAny<IReadOnlyCollection<Guid>>()), Times.Never);
            PublishedMediaCacheMock.Verify(c => c.GetByIds(It.IsAny<IReadOnlyCollection<Guid>>()), Times.Never);
        });
    }
}
