using System.Drawing;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Strings;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Media;

[TestFixture]
public class UploadAutoFillPropertiesTests
{
    private const string FilePath = "abc/image.png";

    private readonly ImagingAutoFillUploadField _autoFillConfig = new()
    {
        Alias = Constants.Conventions.Media.File,
        WidthFieldAlias = Constants.Conventions.Media.Width,
        HeightFieldAlias = Constants.Conventions.Media.Height,
        LengthFieldAlias = Constants.Conventions.Media.Bytes,
        ExtensionFieldAlias = Constants.Conventions.Media.Extension,
    };

    private UploadAutoFillProperties _uploadAutoFillProperties = null!;

    [SetUp]
    public void SetUp()
    {
        var fileSystem = new Mock<IFileSystem>();
        fileSystem.Setup(x => x.FileExists(FilePath)).Returns(true);
        fileSystem.Setup(x => x.OpenFile(FilePath)).Returns(() => new MemoryStream(new byte[50]));

        var imageDimensionExtractor = new Mock<IImageDimensionExtractor>();
        imageDimensionExtractor.SetupGet(x => x.SupportedImageFileTypes).Returns(["png"]);
        imageDimensionExtractor.Setup(x => x.GetDimensions(It.IsAny<Stream>())).Returns(new Size(100, 200));

        var mediaFileManager = new MediaFileManager(
            fileSystem.Object,
            Mock.Of<IMediaPathScheme>(),
            NullLogger<MediaFileManager>.Instance,
            new DefaultShortStringHelper(new DefaultShortStringHelperConfig()),
            Mock.Of<IServiceProvider>(),
            new Lazy<ICoreScopeProvider>(() => Mock.Of<ICoreScopeProvider>()));

        _uploadAutoFillProperties = new UploadAutoFillProperties(
            mediaFileManager,
            NullLogger<UploadAutoFillProperties>.Instance,
            imageDimensionExtractor.Object,
            Mock.Of<IDefaultCultureAccessor>(x => x.DefaultCulture == "en-US"),
            new Lazy<MediaUrlGeneratorCollection>(CreateMediaUrlGenerators));
    }

    [Test]
    public void Fills_Properties_That_Vary_Like_The_File()
    {
        IMedia media = CreateMedia(fileVariations: ContentVariation.Culture, metadataVariations: ContentVariation.Culture);

        _uploadAutoFillProperties.Populate(media, _autoFillConfig, FilePath, "da-DK", null);

        Assert.AreEqual("100", media.GetValue(Constants.Conventions.Media.Width, "da-DK"));
        Assert.AreEqual("50", media.GetValue(Constants.Conventions.Media.Bytes, "da-DK"));
        Assert.IsNull(media.GetValue(Constants.Conventions.Media.Width, "en-US"));
    }

    [TestCase("en-US", true)]
    [TestCase("da-DK", false)]
    public void Culture_Invariant_Properties_Describe_The_File_Of_The_Default_Language(string culture, bool expectFilled)
    {
        IMedia media = CreateMedia(fileVariations: ContentVariation.Culture, metadataVariations: ContentVariation.Nothing);
        SetFile(media, "en-US");
        SetFile(media, "da-DK");

        _uploadAutoFillProperties.Populate(media, _autoFillConfig, FilePath, culture, null);

        Assert.AreEqual(expectFilled ? "100" : null, media.GetValue(Constants.Conventions.Media.Width));
    }

    [Test]
    public void Culture_Invariant_Properties_Describe_Another_Languages_File_When_The_Default_Language_Has_None()
    {
        IMedia media = CreateMedia(fileVariations: ContentVariation.Culture, metadataVariations: ContentVariation.Nothing);
        SetFile(media, "da-DK");

        _uploadAutoFillProperties.Populate(media, _autoFillConfig, FilePath, "da-DK", null);

        Assert.AreEqual("100", media.GetValue(Constants.Conventions.Media.Width));
    }

    [TestCase(true, "100")]
    [TestCase(false, null)]
    public void Culture_Invariant_Properties_Are_Only_Reset_When_No_Language_Has_A_File(bool englishHasFile, string? expectedWidth)
    {
        IMedia media = CreateMedia(fileVariations: ContentVariation.Culture, metadataVariations: ContentVariation.Nothing);
        media.SetValue(Constants.Conventions.Media.Width, "100");
        if (englishHasFile)
        {
            SetFile(media, "en-US");
        }

        _uploadAutoFillProperties.Reset(media, _autoFillConfig, "da-DK", null);

        Assert.AreEqual(expectedWidth, media.GetValue(Constants.Conventions.Media.Width));
    }

    [TestCase(null, true)]
    [TestCase("vip", false)]
    public void Segment_Invariant_Properties_Describe_The_File_Of_The_Default_Segment(string? segment, bool expectFilled)
    {
        IMedia media = CreateMedia(fileVariations: ContentVariation.CultureAndSegment, metadataVariations: ContentVariation.Culture);

        _uploadAutoFillProperties.Populate(media, _autoFillConfig, FilePath, "da-DK", segment);

        Assert.AreEqual(expectFilled ? "100" : null, media.GetValue(Constants.Conventions.Media.Width, "da-DK"));
    }

    private static IMedia CreateMedia(ContentVariation fileVariations, ContentVariation metadataVariations)
    {
        var shortStringHelper = new DefaultShortStringHelper(new DefaultShortStringHelperConfig());
        var mediaType = new MediaType(shortStringHelper, -1)
        {
            Alias = "variantImage",
            Variations = fileVariations,
        };

        mediaType.AddPropertyType(
            new PropertyType(shortStringHelper, Constants.PropertyEditors.Aliases.UploadField, ValueStorageType.Ntext, Constants.Conventions.Media.File)
            {
                Variations = fileVariations,
            });

        foreach (var alias in new[] { Constants.Conventions.Media.Width, Constants.Conventions.Media.Height, Constants.Conventions.Media.Bytes, Constants.Conventions.Media.Extension })
        {
            mediaType.AddPropertyType(
                new PropertyType(shortStringHelper, Constants.PropertyEditors.Aliases.Label, ValueStorageType.Nvarchar, alias)
                {
                    Variations = metadataVariations,
                });
        }

        var media = new global::Umbraco.Cms.Core.Models.Media("Image", -1, mediaType);
        if (fileVariations.HasFlag(ContentVariation.Culture))
        {
            media.SetCultureName("Image", "en-US");
            media.SetCultureName("Billede", "da-DK");
        }

        return media;
    }

    private static void SetFile(IMedia media, string culture)
        => media.SetValue(Constants.Conventions.Media.File, $"/media/{culture}/image.png", culture);

    private static MediaUrlGeneratorCollection CreateMediaUrlGenerators()
    {
        var generator = new Mock<IMediaUrlGenerator>();
        generator
            .Setup(x => x.TryGetMediaPath(It.IsAny<string?>(), It.IsAny<object?>(), out It.Ref<string?>.IsAny))
            .Returns(new TryGetMediaPathCallback((string? _, object? value, out string? mediaPath) =>
            {
                mediaPath = value as string;
                return string.IsNullOrEmpty(mediaPath) is false;
            }));

        return new MediaUrlGeneratorCollection(() => [generator.Object]);
    }

    private delegate bool TryGetMediaPathCallback(string? propertyEditorAlias, object? value, out string? mediaPath);
}
