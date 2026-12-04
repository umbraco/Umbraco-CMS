// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Globalization;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Tests.Common;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Web.Common.Extensions;

[TestFixture]
public class ImageCropperTemplateCoreExtensionsTests
{
    [Test]
    public void GetCropUrl_WithCropSpecifiedButNotFound_ReturnsNull()
    {
        var imageUrl = "/test.jpg";
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        var result = imageUrl.GetCropUrl(
            imageUrlGenerator.Object,
            new ImageCropperValue(),
            imageCropMode: ImageCropMode.Crop,
            cropAlias: "Missing");

        Assert.IsNull(result);
    }

    [Test]
    public void GetCropUrl_WithCropSpecifiedAndUsingCropDimensions_CallsImageGeneratorWithCorrectParameters()
    {
        var imageUrl = "/test.jpg";
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        var result = imageUrl.GetCropUrl(
            imageUrlGenerator.Object,
            CreateImageCropperValueWithCrops(),
            imageCropMode: ImageCropMode.Crop,
            cropAlias: "TestCrop",
            useCropDimensions: true);

        imageUrlGenerator
            .Verify(x => x.GetImageUrl(
                It.Is<ImageUrlGenerationOptions>(y => y.Width == 100 &&
                                                      y.Height == 200)));
    }

    [Test]
    public void GetCropUrl_WithCropSpecifiedAndWidthAndHeightProvided_CallsImageGeneratorWithCorrectParameters()
    {
        var imageUrl = "/test.jpg";
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        var result = imageUrl.GetCropUrl(
            imageUrlGenerator.Object,
            CreateImageCropperValueWithCrops(),
            imageCropMode: ImageCropMode.Crop,
            cropAlias: "TestCrop",
            width: 50,
            height: 80);

        imageUrlGenerator
            .Verify(x => x.GetImageUrl(
                It.Is<ImageUrlGenerationOptions>(y => y.Width == 50 &&
                                                      y.Height == 80)));
    }

    [Test]
    public void GetCropUrl_WithCropSpecifiedAndWidthOnlyProvided_CallsImageGeneratorWithCorrectParameters()
    {
        var imageUrl = "/test.jpg";
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        var result = imageUrl.GetCropUrl(
            imageUrlGenerator.Object,
            CreateImageCropperValueWithCrops(),
            imageCropMode: ImageCropMode.Crop,
            cropAlias: "TestCrop",
            width: 50);

        imageUrlGenerator
            .Verify(x => x.GetImageUrl(
                It.Is<ImageUrlGenerationOptions>(y => y.Width == 50 &&
                                                      y.Height == 100)));
    }

    [Test]
    public void GetCropUrl_WithCropSpecifiedAndHeightOnlyProvided_CallsImageGeneratorWithCorrectParameters()
    {
        var imageUrl = "/test.jpg";
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        var result = imageUrl.GetCropUrl(
            imageUrlGenerator.Object,
            CreateImageCropperValueWithCrops(),
            imageCropMode: ImageCropMode.Crop,
            cropAlias: "TestCrop",
            height: 50);

        imageUrlGenerator
            .Verify(x => x.GetImageUrl(
                It.Is<ImageUrlGenerationOptions>(y => y.Width == 25 &&
                                                      y.Height == 50)));
    }

    [TestCase(null, "/media/en/image.png", "0.1", 200)]
    [TestCase("en-US", "/media/en/image.png", "0.1", 200)]
    [TestCase("da-DK", "/media/da/image.png", "0.9", 300)]
    public void GetCropUrl_WithCulture_UsesTheFileFocalPointAndSizeOfThatCulture(string? culture, string expectedUrl, string expectedFocalPoint, int expectedSourceWidth)
    {
        // The request culture is English, so a value read without a culture is the English one.
        IPublishedContent media = CreateMediaVaryingByCulture(
            new Dictionary<string, (string Url, decimal FocalPoint, int Width)>
            {
                ["en-US"] = ("/media/en/image.png", 0.1m, 200),
                ["da-DK"] = ("/media/da/image.png", 0.9m, 300),
            },
            requestCulture: "en-US",
            out Mock<IPublishedUrlProvider> publishedUrlProvider);
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        ImageUrlGenerationOptions? options = null;
        imageUrlGenerator
            .Setup(x => x.GetImageUrl(It.IsAny<ImageUrlGenerationOptions>()))
            .Callback((ImageUrlGenerationOptions generationOptions) => options = generationOptions);

        media.GetCropUrl(
            imageUrlGenerator.Object,
            Mock.Of<IPublishedValueFallback>(),
            publishedUrlProvider.Object,
            width: 100,
            height: 100,
            culture: culture);

        Assert.IsNotNull(options);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(expectedUrl, options!.ImageUrl);
            Assert.AreEqual(decimal.Parse(expectedFocalPoint, CultureInfo.InvariantCulture), options.FocalPoint?.Left);
            Assert.AreEqual(expectedSourceWidth, options.SourceWidth);
        });
    }

    [TestCase("", "/media/default/image.png", "0.1", 200)]
    [TestCase("vip", "/media/vip/image.png", "0.9", 300)]
    public void GetCropUrl_UsesTheFileFocalPointAndSizeOfTheCurrentSegment(string currentSegment, string expectedUrl, string expectedFocalPoint, int expectedSourceWidth)
    {
        var variationContextAccessor = new TestVariationContextAccessor
        {
            VariationContext = new VariationContext("en-US", currentSegment),
        };
        IPublishedContent media = CreateMediaVaryingBySegment(
            new Dictionary<string, (string Url, decimal FocalPoint, int Width)>
            {
                [string.Empty] = ("/media/default/image.png", 0.1m, 200),
                ["vip"] = ("/media/vip/image.png", 0.9m, 300),
            },
            variationContextAccessor,
            out Mock<IPublishedUrlProvider> publishedUrlProvider);
        var imageUrlGenerator = CreateMockImageUrlGenerator();
        ImageUrlGenerationOptions? options = null;
        imageUrlGenerator
            .Setup(x => x.GetImageUrl(It.IsAny<ImageUrlGenerationOptions>()))
            .Callback((ImageUrlGenerationOptions generationOptions) => options = generationOptions);

        media.GetCropUrl(
            imageUrlGenerator.Object,
            Mock.Of<IPublishedValueFallback>(),
            publishedUrlProvider.Object,
            width: 100,
            height: 100,
            culture: null);

        Assert.IsNotNull(options);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(expectedUrl, options!.ImageUrl);
            Assert.AreEqual(decimal.Parse(expectedFocalPoint, CultureInfo.InvariantCulture), options.FocalPoint?.Left);
            Assert.AreEqual(expectedSourceWidth, options.SourceWidth);
        });
    }

    private static IPublishedContent CreateMediaVaryingBySegment(
        Dictionary<string, (string Url, decimal FocalPoint, int Width)> files,
        IVariationContextAccessor variationContextAccessor,
        out Mock<IPublishedUrlProvider> publishedUrlProvider)
    {
        var contentType = new Mock<IPublishedContentType>();
        contentType.SetupGet(x => x.ItemType).Returns(PublishedItemType.Media);
        contentType.SetupGet(x => x.Variations).Returns(ContentVariation.Segment);
        contentType.Setup(x => x.GetPropertyType(It.IsAny<string>())).Returns(Mock.Of<IPublishedPropertyType>());

        var media = new Mock<IPublishedContent>();
        media.SetupGet(x => x.Key).Returns(Guid.NewGuid());
        media.SetupGet(x => x.ContentType).Returns(contentType.Object);
        media.SetupGet(x => x.UpdateDate).Returns(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc));

        IPublishedProperty CreateProperty(string alias, Func<(string Url, decimal FocalPoint, int Width), object> value)
            => new PublishedProperty(
                CreatePassThroughPropertyType(alias, ContentVariation.Segment),
                media.Object,
                variationContextAccessor,
                new TestPropertyRenderingContextAccessor(),
                false,
                files.Select(file => new PropertyData { Culture = string.Empty, Segment = file.Key, Value = value(file.Value) }).ToArray(),
                new ElementsDictionaryAppCache(),
                PropertyCacheLevel.None);

        IPublishedProperty fileProperty = CreateProperty(Constants.Conventions.Media.File, file => new ImageCropperValue
        {
            Src = file.Url,
            FocalPoint = new ImageCropperValue.ImageCropperFocalPoint { Left = file.FocalPoint, Top = file.FocalPoint },
        });
        IPublishedProperty widthProperty = CreateProperty(Constants.Conventions.Media.Width, file => file.Width);
        media.Setup(x => x.GetProperty(Constants.Conventions.Media.File)).Returns(fileProperty);
        media.Setup(x => x.GetProperty(Constants.Conventions.Media.Width)).Returns(widthProperty);

        // Reads the file the same way as the default media URL provider: by culture only.
        publishedUrlProvider = new Mock<IPublishedUrlProvider>();
        publishedUrlProvider
            .Setup(x => x.GetMediaUrl(media.Object, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<Uri?>()))
            .Returns((IPublishedContent _, UrlMode _, string? culture, string propertyAlias, Uri? _)
                => (media.Object.GetProperty(propertyAlias)?.GetSourceValue(culture) as ImageCropperValue)?.Src ?? string.Empty);

        return media.Object;
    }

    private static IPublishedPropertyType CreatePassThroughPropertyType(string alias, ContentVariation variations)
    {
        var valueConverter = new Mock<IPropertyValueConverter>();
        valueConverter.Setup(x => x.IsConverter(It.IsAny<IPublishedPropertyType>())).Returns(true);
        valueConverter.Setup(x => x.IsValue(It.IsAny<object?>(), It.IsAny<PropertyValueLevel>())).Returns((object? value, PropertyValueLevel _) => value is not null);
        valueConverter.Setup(x => x.GetPropertyCacheLevel(It.IsAny<IPublishedPropertyType>())).Returns(PropertyCacheLevel.None);
        valueConverter
            .Setup(x => x.ConvertSourceToIntermediate(It.IsAny<IPublishedElement>(), It.IsAny<IPublishedPropertyType>(), It.IsAny<object?>(), It.IsAny<bool>()))
            .Returns((IPublishedElement _, IPublishedPropertyType _, object? source, bool _) => source);
        valueConverter
            .Setup(x => x.ConvertIntermediateToObject(It.IsAny<IPublishedElement>(), It.IsAny<IPublishedPropertyType>(), It.IsAny<PropertyCacheLevel>(), It.IsAny<object?>(), It.IsAny<bool>()))
            .Returns((IPublishedElement _, IPublishedPropertyType _, PropertyCacheLevel _, object? inter, bool _) => inter);

        var publishedContentTypeFactory = new Mock<IPublishedContentTypeFactory>();
        publishedContentTypeFactory
            .Setup(x => x.GetDataType(It.IsAny<int>()))
            .Returns(new PublishedDataType(1, alias, alias, new Lazy<object?>(() => null)));

        return new PublishedPropertyType(
            alias,
            1,
            true,
            variations,
            new PropertyValueConverterCollection(() => [valueConverter.Object]),
            Mock.Of<IPublishedModelFactory>(),
            publishedContentTypeFactory.Object);
    }

    private static IPublishedContent CreateMediaVaryingByCulture(
        Dictionary<string, (string Url, decimal FocalPoint, int Width)> files,
        string requestCulture,
        out Mock<IPublishedUrlProvider> publishedUrlProvider)
    {
        string Resolve(string? culture) => culture ?? requestCulture;

        var contentType = new Mock<IPublishedContentType>();
        contentType.Setup(x => x.GetPropertyType(It.IsAny<string>())).Returns(Mock.Of<IPublishedPropertyType>());
        contentType.SetupGet(x => x.Variations).Returns(ContentVariation.Culture);

        var fileProperty = new Mock<IPublishedProperty>();
        fileProperty.Setup(x => x.HasValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(true);
        fileProperty
            .Setup(x => x.GetValue(It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns((string? culture, string? _) => new ImageCropperValue
            {
                Src = files[Resolve(culture)].Url,
                FocalPoint = new ImageCropperValue.ImageCropperFocalPoint
                {
                    Left = files[Resolve(culture)].FocalPoint,
                    Top = files[Resolve(culture)].FocalPoint,
                },
            });

        var widthProperty = new Mock<IPublishedProperty>();
        widthProperty.Setup(x => x.HasValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(true);
        widthProperty
            .Setup(x => x.GetValue(It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns((string? culture, string? _) => files[Resolve(culture)].Width);

        var media = new Mock<IPublishedContent>();
        media.SetupGet(x => x.ContentType).Returns(contentType.Object);
        media.SetupGet(x => x.UpdateDate).Returns(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc));
        media.Setup(x => x.GetProperty(Constants.Conventions.Media.File)).Returns(fileProperty.Object);
        media.Setup(x => x.GetProperty(Constants.Conventions.Media.Width)).Returns(widthProperty.Object);

        publishedUrlProvider = new Mock<IPublishedUrlProvider>();
        publishedUrlProvider
            .Setup(x => x.GetMediaUrl(media.Object, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<Uri?>()))
            .Returns((IPublishedContent _, UrlMode _, string? culture, string _, Uri? _) => files[Resolve(culture)].Url);

        return media.Object;
    }

    private static Mock<IImageUrlGenerator> CreateMockImageUrlGenerator() => new();

    private static ImageCropperValue CreateImageCropperValueWithCrops() => new()
    {
        Crops = new List<ImageCropperValue.ImageCropperCrop> { new() { Alias = "TestCrop", Width = 100, Height = 200 } },
    };
}
