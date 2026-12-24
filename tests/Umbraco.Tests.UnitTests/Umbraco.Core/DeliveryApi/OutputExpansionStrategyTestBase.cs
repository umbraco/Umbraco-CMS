using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Infrastructure.DeliveryApi;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.DeliveryApi;

/// <summary>
/// The tests contained within this class all serve to test property expansion V1 and V2 exactly the same.
/// </summary>
public abstract class OutputExpansionStrategyTestBase : PropertyValueConverterTests
{
    private IPublishedContentType _contentType;
    private IPublishedContentType _elementType;
    private IPublishedContentType _mediaType;

    [SetUp]
    public void SetUp()
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(c => c.Alias).Returns("thePageType");
        contentType.SetupGet(c => c.ItemType).Returns(PublishedItemType.Content);
        _contentType = contentType.Object;
        var elementType = new Mock<IPublishedContentType>();
        elementType.SetupGet(c => c.Alias).Returns("theElementType");
        elementType.SetupGet(c => c.ItemType).Returns(PublishedItemType.Element);
        _elementType = elementType.Object;
        var mediaType = new Mock<IPublishedContentType>();
        mediaType.SetupGet(c => c.Alias).Returns("theMediaType");
        mediaType.SetupGet(c => c.ItemType).Returns(PublishedItemType.Media);
        _mediaType = mediaType.Object;
    }

    [Test]
    public void OutputExpansionStrategy_ExpandsNothingByDefault()
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false);
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());

        var content = CreatePublishedContentMock();
        var propertyData = new PropertyData { Value = "n/a", Culture = string.Empty, Segment = string.Empty };

        var prop1 = new PublishedProperty(DeliveryApiPropertyType, content.Object, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
        var prop2 = new PublishedProperty(DefaultPropertyType, content.Object, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);

        var contentPickerContent = CreateSimplePickedContent(123, 456);
        var contentPickerProperty = CreateContentPickerProperty(content.Object, contentPickerContent.Key, "contentPicker", apiContentBuilder);

        SetupContentMock(content, prop1, prop2, contentPickerProperty);

        var result = apiContentBuilder.Build(content.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(3));
        Assert.That(result.Properties[DeliveryApiPropertyType.Alias], Is.EqualTo("Delivery API value"));
        Assert.That(result.Properties[DefaultPropertyType.Alias], Is.EqualTo("Default value"));
        var contentPickerOutput = result.Properties["contentPicker"] as ApiContent;
        Assert.That(contentPickerOutput, Is.Not.Null);
        Assert.That(contentPickerOutput.Id, Is.EqualTo(contentPickerContent.Key));
        Assert.That(contentPickerOutput.Properties, Is.Empty);
    }

    [Test]
    public void OutputExpansionStrategy_CanExpandSpecificContent()
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false, new[] { "contentPickerTwo" });
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());

        var content = CreatePublishedContentMock();

        var contentPickerOneContent = CreateSimplePickedContent(12, 34);
        var contentPickerOneProperty = CreateContentPickerProperty(content.Object, contentPickerOneContent.Key, "contentPickerOne", apiContentBuilder);
        var contentPickerTwoContent = CreateSimplePickedContent(56, 78);
        var contentPickerTwoProperty = CreateContentPickerProperty(content.Object, contentPickerTwoContent.Key, "contentPickerTwo", apiContentBuilder);

        SetupContentMock(content, contentPickerOneProperty, contentPickerTwoProperty);

        var result = apiContentBuilder.Build(content.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(2));

        var contentPickerOneOutput = result.Properties["contentPickerOne"] as ApiContent;
        Assert.That(contentPickerOneOutput, Is.Not.Null);
        Assert.That(contentPickerOneOutput.Id, Is.EqualTo(contentPickerOneContent.Key));
        Assert.That(contentPickerOneOutput.Properties, Is.Empty);

        var contentPickerTwoOutput = result.Properties["contentPickerTwo"] as ApiContent;
        Assert.That(contentPickerTwoOutput, Is.Not.Null);
        Assert.That(contentPickerTwoOutput.Id, Is.EqualTo(contentPickerTwoContent.Key));
        Assert.That(contentPickerTwoOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(contentPickerTwoOutput.Properties["numberOne"], Is.EqualTo(56));
        Assert.That(contentPickerTwoOutput.Properties["numberTwo"], Is.EqualTo(78));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void OutputExpansionStrategy_CanExpandSpecificMedia(bool mediaPicker3)
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false, new[] { "mediaPickerTwo" });
        var apiMediaBuilder = new ApiMediaBuilder(
            new ApiContentNameProvider(),
            new ApiMediaUrlProvider(PublishedUrlProvider),
            Mock.Of<IPublishedValueFallback>(),
            accessor);

        var media = CreatePublishedContentMock(PublishedItemType.Media);

        var mediaPickerOneContent = CreateSimplePickedMedia(12, 34);
        var mediaPickerOneProperty = mediaPicker3
            ? CreateMediaPicker3Property(media.Object, mediaPickerOneContent.Key, "mediaPickerOne", apiMediaBuilder)
            : CreateMediaPickerProperty(media.Object, mediaPickerOneContent.Key, "mediaPickerOne", apiMediaBuilder);
        var mediaPickerTwoContent = CreateSimplePickedMedia(56, 78);
        var mediaPickerTwoProperty = mediaPicker3
            ? CreateMediaPicker3Property(media.Object, mediaPickerTwoContent.Key, "mediaPickerTwo", apiMediaBuilder)
            : CreateMediaPickerProperty(media.Object, mediaPickerTwoContent.Key, "mediaPickerTwo", apiMediaBuilder);

        SetupMediaMock(media, mediaPickerOneProperty, mediaPickerTwoProperty);

        var result = apiMediaBuilder.Build(media.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(2));

        var mediaPickerOneOutput = (result.Properties["mediaPickerOne"] as IEnumerable<IApiMedia>)?.FirstOrDefault();
        Assert.That(mediaPickerOneOutput, Is.Not.Null);
        Assert.That(mediaPickerOneOutput.Id, Is.EqualTo(mediaPickerOneContent.Key));
        Assert.That(mediaPickerOneOutput.Properties, Is.Empty);

        var mediaPickerTwoOutput = (result.Properties["mediaPickerTwo"] as IEnumerable<IApiMedia>)?.FirstOrDefault();
        Assert.That(mediaPickerTwoOutput, Is.Not.Null);
        Assert.That(mediaPickerTwoOutput.Id, Is.EqualTo(mediaPickerTwoContent.Key));
        Assert.That(mediaPickerTwoOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(mediaPickerTwoOutput.Properties["numberOne"], Is.EqualTo(56));
        Assert.That(mediaPickerTwoOutput.Properties["numberTwo"], Is.EqualTo(78));
    }

    [Test]
    public void OutputExpansionStrategy_CanExpandAllContent()
    {
        var accessor = CreateOutputExpansionStrategyAccessor(true);
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());

        var content = CreatePublishedContentMock();

        var contentPickerOneContent = CreateSimplePickedContent(12, 34);
        var contentPickerOneProperty = CreateContentPickerProperty(content.Object, contentPickerOneContent.Key, "contentPickerOne", apiContentBuilder);
        var contentPickerTwoContent = CreateSimplePickedContent(56, 78);
        var contentPickerTwoProperty = CreateContentPickerProperty(content.Object, contentPickerTwoContent.Key, "contentPickerTwo", apiContentBuilder);

        SetupContentMock(content, contentPickerOneProperty, contentPickerTwoProperty);

        var result = apiContentBuilder.Build(content.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(2));

        var contentPickerOneOutput = result.Properties["contentPickerOne"] as ApiContent;
        Assert.That(contentPickerOneOutput, Is.Not.Null);
        Assert.That(contentPickerOneOutput.Id, Is.EqualTo(contentPickerOneContent.Key));
        Assert.That(contentPickerOneOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(contentPickerOneOutput.Properties["numberOne"], Is.EqualTo(12));
        Assert.That(contentPickerOneOutput.Properties["numberTwo"], Is.EqualTo(34));

        var contentPickerTwoOutput = result.Properties["contentPickerTwo"] as ApiContent;
        Assert.That(contentPickerTwoOutput, Is.Not.Null);
        Assert.That(contentPickerTwoOutput.Id, Is.EqualTo(contentPickerTwoContent.Key));
        Assert.That(contentPickerTwoOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(contentPickerTwoOutput.Properties["numberOne"], Is.EqualTo(56));
        Assert.That(contentPickerTwoOutput.Properties["numberTwo"], Is.EqualTo(78));
    }

    [TestCase("contentPicker", "contentPicker")]
    [TestCase("rootPicker", "nestedPicker")]
    public void OutputExpansionStrategy_DoesNotExpandNestedContentPicker(string rootPropertyTypeAlias, string nestedPropertyTypeAlias)
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false, new[] { rootPropertyTypeAlias, nestedPropertyTypeAlias });
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());

        var content = CreatePublishedContentMock();

        var nestedContentPickerContent = CreateSimplePickedContent(987, 654);
        var contentPickerContent = CreateMultiLevelPickedContent(123, nestedContentPickerContent, nestedPropertyTypeAlias, apiContentBuilder);
        var contentPickerContentProperty = CreateContentPickerProperty(content.Object, contentPickerContent.Key, rootPropertyTypeAlias, apiContentBuilder);

        SetupContentMock(content, contentPickerContentProperty);

        var result = apiContentBuilder.Build(content.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(1));

        var contentPickerOneOutput = result.Properties[rootPropertyTypeAlias] as ApiContent;
        Assert.That(contentPickerOneOutput, Is.Not.Null);
        Assert.That(contentPickerOneOutput.Id, Is.EqualTo(contentPickerContent.Key));
        Assert.That(contentPickerOneOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(contentPickerOneOutput.Properties["number"], Is.EqualTo(123));

        var nestedContentPickerOutput = contentPickerOneOutput.Properties[nestedPropertyTypeAlias] as ApiContent;
        Assert.That(nestedContentPickerOutput, Is.Not.Null);
        Assert.That(nestedContentPickerOutput.Id, Is.EqualTo(nestedContentPickerContent.Key));
        Assert.That(nestedContentPickerOutput.Properties, Is.Empty);
    }

    [Test]
    public void OutputExpansionStrategy_DoesNotExpandElementsByDefault()
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false);
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());
        var apiElementBuilder = new ApiElementBuilder(accessor);

        var contentPickerValue = CreateSimplePickedContent(111, 222);
        var contentPicker2Value = CreateSimplePickedContent(666, 777);

        var content = CreatePublishedContentMock();
        SetupContentMock(
            content,
            CreateNumberProperty(content.Object, 444, "number"),
            CreateElementProperty(content.Object, "element", 333, contentPickerValue.Key, "contentPicker", apiContentBuilder, apiElementBuilder),
            CreateElementProperty(content.Object, "element2", 555, contentPicker2Value.Key, "contentPicker", apiContentBuilder, apiElementBuilder));

        var result = apiContentBuilder.Build(content.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(3));
        Assert.That(result.Properties["number"], Is.EqualTo(444));

        var expectedElementOutputs = new[]
        {
            new
            {
                PropertyAlias = "element",
                ElementNumber = 333,
                ElementContentPicker = contentPickerValue.Key
            },
            new
            {
                PropertyAlias = "element2",
                ElementNumber = 555,
                ElementContentPicker = contentPicker2Value.Key
            }
        };

        foreach (var expectedElementOutput in expectedElementOutputs)
        {
            var elementOutput = result.Properties[expectedElementOutput.PropertyAlias] as IApiElement;
            Assert.That(elementOutput, Is.Not.Null);
            Assert.That(elementOutput.Properties, Has.Count.EqualTo(2));
            Assert.That(elementOutput.Properties["number"], Is.EqualTo(expectedElementOutput.ElementNumber));
            var contentPickerOutput = elementOutput.Properties["contentPicker"] as IApiContent;
            Assert.That(contentPickerOutput, Is.Not.Null);
            Assert.That(contentPickerOutput.Id, Is.EqualTo(expectedElementOutput.ElementContentPicker));
            Assert.That(contentPickerOutput.Properties, Is.Empty);
        }
    }

    [Test]
    public void OutputExpansionStrategy_DoesNotRecurseIntoAnElementReferencingItself()
    {
        var accessor = CreateOutputExpansionStrategyAccessor("properties[element[properties[$all]]]");
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());
        var apiElementBuilder = new ApiElementBuilder(accessor);

        var content = CreatePublishedContentMock();
        var selfReferencingElement = CreateElementMock("self");
        var recursionDepth = 0;
        selfReferencingElement.SetupGet(e => e.Properties).Returns(new[]
        {
            CreateNumberProperty(selfReferencingElement.Object, 42, "number"),
            CreateElementReferenceProperty(selfReferencingElement.Object, "self", selfReferencingElement.Object, apiElementBuilder, () =>
            {
                if (++recursionDepth > 10)
                {
                    throw new InvalidOperationException("Element mapping recursed too deeply.");
                }
            })
        });

        SetupContentMock(
            content,
            CreateElementReferenceProperty(content.Object, "element", selfReferencingElement.Object, apiElementBuilder, () =>
            {
                if (++recursionDepth > 10)
                {
                    throw new InvalidOperationException("Element mapping recursed too deeply.");
                }
            }));

        var result = apiContentBuilder.Build(content.Object);

        var elementOutput = result.Properties["element"] as IApiElement;
        Assert.That(elementOutput, Is.Not.Null);
        Assert.That(elementOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(elementOutput.Properties["number"], Is.EqualTo(42));

        var selfReferenceOutput = elementOutput.Properties["self"] as IApiElement;
        Assert.That(selfReferenceOutput, Is.Not.Null);
        Assert.That(selfReferenceOutput.Properties, Is.Empty);
    }

    [Test]
    public void OutputExpansionStrategy_DoesNotRecurseIntoElementsReferencingEachOther()
    {
        var accessor = CreateOutputExpansionStrategyAccessor("properties[element[properties[$all]]]");
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());
        var apiElementBuilder = new ApiElementBuilder(accessor);

        var content = CreatePublishedContentMock();
        var firstElement = CreateElementMock("first");
        var secondElement = CreateElementMock("second");
        var recursionDepth = 0;

        firstElement.SetupGet(e => e.Properties).Returns(new[]
        {
            CreateNumberProperty(firstElement.Object, 10, "number"),
            CreateElementReferenceProperty(firstElement.Object, "other", secondElement.Object, apiElementBuilder, () =>
            {
                if (++recursionDepth > 10)
                {
                    throw new InvalidOperationException("Element mapping recursed too deeply.");
                }
            })
        });

        secondElement.SetupGet(e => e.Properties).Returns(new[]
        {
            CreateNumberProperty(secondElement.Object, 20, "number"),
            CreateElementReferenceProperty(secondElement.Object, "other", firstElement.Object, apiElementBuilder, () =>
            {
                if (++recursionDepth > 10)
                {
                    throw new InvalidOperationException("Element mapping recursed too deeply.");
                }
            })
        });

        SetupContentMock(
            content,
            CreateElementReferenceProperty(content.Object, "element", firstElement.Object, apiElementBuilder, () =>
            {
                if (++recursionDepth > 10)
                {
                    throw new InvalidOperationException("Element mapping recursed too deeply.");
                }
            }));

        var result = apiContentBuilder.Build(content.Object);

        var elementOutput = result.Properties["element"] as IApiElement;
        Assert.That(elementOutput, Is.Not.Null);
        Assert.That(elementOutput.Properties, Has.Count.EqualTo(2));
        Assert.That(elementOutput.Properties["number"], Is.EqualTo(10));

        var otherOutput = elementOutput.Properties["other"] as IApiElement;
        Assert.That(otherOutput, Is.Not.Null);
        Assert.That(otherOutput.Properties["number"], Is.EqualTo(20));

        var cyclicOtherOutput = otherOutput.Properties["other"] as IApiElement;
        Assert.That(cyclicOtherOutput, Is.Not.Null);
        Assert.That(cyclicOtherOutput.Properties, Is.Empty);
    }

    [Test]
    public void OutputExpansionStrategy_MappingContent_ThrowsOnInvalidItemType()
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false);
        if (accessor.TryGetValue(out IOutputExpansionStrategy outputExpansionStrategy) is false)
        {
            Assert.Fail("Could not obtain the output expansion strategy");
        }

        Assert.Throws<ArgumentException>(() => outputExpansionStrategy.MapContentProperties(PublishedMedia));
    }

    [Test]
    public void OutputExpansionStrategy_MappingMedia_ThrowsOnInvalidItemType()
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false);
        if (accessor.TryGetValue(out IOutputExpansionStrategy outputExpansionStrategy) is false)
        {
            Assert.Fail("Could not obtain the output expansion strategy");
        }

        Assert.Throws<ArgumentException>(() => outputExpansionStrategy.MapMediaProperties(PublishedContent));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OutputExpansionStrategy_ForwardsExpansionStateToPropertyValueConverter(bool expanding)
    {
        var accessor = CreateOutputExpansionStrategyAccessor(false, new[] { expanding ? "theAlias" : "noSuchAlias" });
        var apiContentBuilder = new ApiContentBuilder(new ApiContentNameProvider(), ApiContentRouteBuilder(), accessor, CreateVariationContextAccessor());

        var content = CreatePublishedContentMock();

        var valueConverterMock = new Mock<IDeliveryApiPropertyValueConverter>();
        valueConverterMock.Setup(v => v.IsConverter(It.IsAny<IPublishedPropertyType>())).Returns(true);
        valueConverterMock.Setup(p => p.IsValue(It.IsAny<object?>(), It.IsAny<PropertyValueLevel>())).Returns(true);
        valueConverterMock.Setup(v => v.GetPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        valueConverterMock.Setup(v => v.GetDeliveryApiPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        valueConverterMock.Setup(v => v.GetDeliveryApiPropertyCacheLevelForExpansion(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        valueConverterMock.Setup(v => v.ConvertIntermediateToDeliveryApiObject(
                It.IsAny<IPublishedElement>(),
                It.IsAny<IPublishedPropertyType>(),
                It.IsAny<PropertyCacheLevel>(),
                It.IsAny<object?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(expanding ? "Expanding" : "Not expanding");

        var propertyType = SetupPublishedPropertyType(valueConverterMock.Object, "theAlias", Constants.PropertyEditors.Aliases.Label);
        var propertyData = new PropertyData { Value = "doesn't matter, it's mocked", Culture = string.Empty, Segment = string.Empty };
        var property = new PublishedProperty(propertyType, content.Object, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);

        SetupContentMock(content, property);

        var result = apiContentBuilder.Build(content.Object);

        Assert.That(result.Properties, Has.Count.EqualTo(1));
        Assert.That(result.Properties["theAlias"] as string, Is.EqualTo(expanding ? "Expanding" : "Not expanding"));
    }

    protected abstract IOutputExpansionStrategyAccessor CreateOutputExpansionStrategyAccessor(string? expand = null, string? fields = null);

    protected IOutputExpansionStrategyAccessor CreateOutputExpansionStrategyAccessor(bool expandAll = false, string[]? expandPropertyAliases = null)
        => CreateOutputExpansionStrategyAccessor(FormatExpandSyntax(expandAll, expandPropertyAliases));

    protected abstract string? FormatExpandSyntax(bool expandAll = false, string[]? expandPropertyAliases = null);

    protected void SetupContentMock(Mock<IPublishedContent> content, params IPublishedProperty[] properties)
    {
        var key = Guid.NewGuid();
        var name = "The page";
        ConfigurePublishedContentMock(content, key, name, _contentType, properties);

        RegisterContentWithProviders(content.Object, false);
    }

    protected void SetupMediaMock(Mock<IPublishedContent> media, params IPublishedProperty[] properties)
    {
        var key = Guid.NewGuid();
        var name = "The media";
        ConfigurePublishedContentMock(media, key, name, _mediaType, properties);

        RegisterMediaWithProviders(media.Object);
    }

    protected IPublishedContent CreateSimplePickedContent(int numberOneValue, int numberTwoValue)
    {
        var content = CreatePublishedContentMock();
        SetupContentMock(
            content,
            CreateNumberProperty(content.Object, numberOneValue, "numberOne"),
            CreateNumberProperty(content.Object, numberTwoValue, "numberTwo"));

        return content.Object;
    }

    protected IPublishedContent CreateSimplePickedMedia(int numberOneValue, int numberTwoValue)
    {
        var media = CreatePublishedContentMock(PublishedItemType.Media);
        SetupMediaMock(
            media,
            CreateNumberProperty(media.Object, numberOneValue, "numberOne"),
            CreateNumberProperty(media.Object, numberTwoValue, "numberTwo"));

        return media.Object;
    }

    protected IPublishedContent CreateMultiLevelPickedContent(int numberValue, IPublishedContent nestedContentPickerValue, string nestedContentPickerPropertyTypeAlias, ApiContentBuilder apiContentBuilder)
    {
        var content = CreatePublishedContentMock();
        SetupContentMock(
            content,
            CreateNumberProperty(content.Object, numberValue, "number"),
            CreateContentPickerProperty(content.Object, nestedContentPickerValue.Key, nestedContentPickerPropertyTypeAlias, apiContentBuilder));

        return content.Object;
    }

    internal PublishedPropertyBase CreateContentPickerProperty(IPublishedElement parent, Guid pickedContentKey, string propertyTypeAlias, IApiContentBuilder contentBuilder)
    {
        ContentPickerValueConverter contentPickerValueConverter = new ContentPickerValueConverter(PublishedContentCacheMock.Object, contentBuilder, CreateVariationContextAccessor());
        var contentPickerPropertyType = SetupPublishedPropertyType(contentPickerValueConverter, propertyTypeAlias, Constants.PropertyEditors.Aliases.ContentPicker);

        var propertyData = new PropertyData { Value = new GuidUdi(Constants.UdiEntityType.Document, pickedContentKey).ToString(), Culture = string.Empty, Segment = string.Empty };

        return new PublishedProperty(contentPickerPropertyType, parent, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
    }

    internal PublishedPropertyBase CreateMediaPickerProperty(IPublishedElement parent, Guid pickedMediaKey, string propertyTypeAlias, IApiMediaBuilder mediaBuilder)
    {
        var publishedValueFallback = Mock.Of<IPublishedValueFallback>();
        var apiMediaWithCropsBuilder = new ApiMediaWithCropsBuilder(mediaBuilder, publishedValueFallback);

        MediaPickerWithCropsValueConverter mediaPickerValueConverter = new MediaPickerWithCropsValueConverter(CacheManager.Media, PublishedUrlProvider, publishedValueFallback, new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()), apiMediaWithCropsBuilder);
        var mediaPickerPropertyType = SetupPublishedPropertyType(mediaPickerValueConverter, propertyTypeAlias, Constants.PropertyEditors.Aliases.MediaPicker3, new MediaPicker3Configuration());

        var propertyData = new PropertyData { Value = new GuidUdi(Constants.UdiEntityType.Media, pickedMediaKey).ToString(), Culture = string.Empty, Segment = string.Empty };

        return new PublishedProperty(mediaPickerPropertyType, parent, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
    }

    internal PublishedPropertyBase CreateMediaPicker3Property(IPublishedElement parent, Guid pickedMediaKey, string propertyTypeAlias, IApiMediaBuilder mediaBuilder)
    {
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var value = serializer.Serialize(new[]
        {
            new MediaPickerPropertyEditorBase.MediaPickerPropertyValueEditor.MediaWithCropsDto
            {
                MediaKey = pickedMediaKey
            }
        });

        var publishedValueFallback = Mock.Of<IPublishedValueFallback>();
        var apiMediaWithCropsBuilder = new ApiMediaWithCropsBuilder(mediaBuilder, publishedValueFallback);

        MediaPickerWithCropsValueConverter mediaPickerValueConverter = new MediaPickerWithCropsValueConverter(CacheManager.Media, PublishedUrlProvider, publishedValueFallback, new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()), apiMediaWithCropsBuilder);
        var mediaPickerPropertyType = SetupPublishedPropertyType(mediaPickerValueConverter, propertyTypeAlias, Constants.PropertyEditors.Aliases.MediaPicker3, new MediaPicker3Configuration());

        var propertyData = new PropertyData { Value = value, Culture = string.Empty, Segment = string.Empty };

        return new PublishedProperty(mediaPickerPropertyType, parent, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
    }

    internal PublishedPropertyBase CreateNumberProperty(IPublishedElement parent, int propertyValue, string propertyTypeAlias)
    {
        var numberPropertyType = SetupPublishedPropertyType(new IntegerValueConverter(), propertyTypeAlias, Constants.PropertyEditors.Aliases.Label);
        var propertyData = new PropertyData { Value = propertyValue, Culture = string.Empty, Segment = string.Empty };
        return new PublishedProperty(numberPropertyType, parent, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
    }

    internal PublishedPropertyBase CreateElementProperty(
        IPublishedElement parent,
        string elementPropertyAlias,
        int numberPropertyValue,
        Guid contentPickerPropertyValue,
        string contentPickerPropertyTypeAlias,
        IApiContentBuilder apiContentBuilder,
        IApiElementBuilder apiElementBuilder)
    {
        var element = new Mock<IPublishedElement>();
        element.SetupGet(c => c.ContentType).Returns(_elementType);
        element.SetupGet(c => c.Properties).Returns(new[]
        {
            CreateNumberProperty(element.Object, numberPropertyValue, "number"),
            CreateContentPickerProperty(element.Object, contentPickerPropertyValue, contentPickerPropertyTypeAlias, apiContentBuilder)
        });

        var elementValueConverter = new Mock<IDeliveryApiPropertyValueConverter>();
        elementValueConverter
            .Setup(p => p.ConvertIntermediateToDeliveryApiObject(
                It.IsAny<IPublishedElement>(),
                It.IsAny<IPublishedPropertyType>(),
                It.IsAny<PropertyCacheLevel>(),
                It.IsAny<object?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(() => apiElementBuilder.Build(element.Object));
        elementValueConverter.Setup(p => p.IsConverter(It.IsAny<IPublishedPropertyType>())).Returns(true);
        elementValueConverter.Setup(p => p.IsValue(It.IsAny<object?>(), It.IsAny<PropertyValueLevel>())).Returns(true);
        elementValueConverter.Setup(p => p.GetPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        elementValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        elementValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevelForExpansion(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);

        var elementPropertyType = SetupPublishedPropertyType(elementValueConverter.Object, elementPropertyAlias, "My.Element.Property");

        var propertyData = new PropertyData { Value = "doesn't matter, it's mocked", Culture = string.Empty, Segment = string.Empty  };
        return new PublishedProperty(elementPropertyType, parent, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
    }

    internal Mock<IPublishedElement> CreateElementMock(string name)
    {
        var element = new Mock<IPublishedElement>();
        element.SetupGet(e => e.Key).Returns(Guid.NewGuid());
        element.SetupGet(e => e.Name).Returns(name);
        element.SetupGet(e => e.ContentType).Returns(_elementType);
        return element;
    }

    internal PublishedPropertyBase CreateElementReferenceProperty(
        IPublishedElement parent,
        string propertyAlias,
        IPublishedElement referencedElement,
        IApiElementBuilder apiElementBuilder,
        Action? onRecursion = null)
    {
        var elementValueConverter = new Mock<IDeliveryApiPropertyValueConverter>();
        elementValueConverter
            .Setup(p => p.ConvertIntermediateToDeliveryApiObject(
                It.IsAny<IPublishedElement>(),
                It.IsAny<IPublishedPropertyType>(),
                It.IsAny<PropertyCacheLevel>(),
                It.IsAny<object?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(() =>
            {
                onRecursion?.Invoke();
                return apiElementBuilder.Build(referencedElement);
            });
        elementValueConverter.Setup(p => p.IsConverter(It.IsAny<IPublishedPropertyType>())).Returns(true);
        elementValueConverter.Setup(p => p.IsValue(It.IsAny<object?>(), It.IsAny<PropertyValueLevel>())).Returns(true);
        elementValueConverter.Setup(p => p.GetPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        elementValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        elementValueConverter.Setup(p => p.GetDeliveryApiPropertyCacheLevelForExpansion(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);

        var elementPropertyType = SetupPublishedPropertyType(elementValueConverter.Object, propertyAlias, "My.Element.Property");
        var propertyData = new PropertyData { Value = "doesn't matter, it's mocked", Culture = string.Empty, Segment = string.Empty };
        return new PublishedProperty(elementPropertyType, parent, VariationContextAccessorMock(), CreatePropertyRenderingContextAccessor(), false, [propertyData], new ElementsDictionaryAppCache(), PropertyCacheLevel.None);
    }

    protected IApiContentRouteBuilder ApiContentRouteBuilder() => CreateContentRouteBuilder(ApiContentPathProvider, CreateGlobalSettings());

    private IVariationContextAccessor VariationContextAccessorMock()
    {
        var mock = new Mock<IVariationContextAccessor>();
        mock.SetupGet(m => m.VariationContext).Returns(VariationContext);
        return mock.Object;
    }

    protected Mock<IPublishedContent> CreatePublishedContentMock(PublishedItemType publishedItemType = PublishedItemType.Content)
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(c => c.Alias).Returns("thePageType");
        contentType.SetupGet(c => c.ItemType).Returns(publishedItemType);

        var content = new Mock<IPublishedContent>();
        content.SetupGet(c => c.ContentType).Returns(contentType.Object);

        return content;
    }
}
