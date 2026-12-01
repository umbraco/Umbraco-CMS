using System.Drawing;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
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
            Mock.Of<IDefaultCultureAccessor>(x => x.DefaultCulture == "en-US"));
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

        _uploadAutoFillProperties.Populate(media, _autoFillConfig, FilePath, culture, null);

        Assert.AreEqual(expectFilled ? "100" : null, media.GetValue(Constants.Conventions.Media.Width));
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

        return new global::Umbraco.Cms.Core.Models.Media("Image", -1, mediaType);
    }
}
