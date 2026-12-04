using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Extensions;

[TestFixture]
public class MediaFileExtensionsTests
{
    [TestCase("/media/abc123/holiday-photo.jpg", "jpg")]
    [TestCase("/media/abc123/HOLIDAY-PHOTO.JPG", "jpg")]
    [TestCase("/media/abc123/archive.tar.gz", "gz")]
    [TestCase("/media/abc123/photo.jpg?width=100", "jpg")]
    [TestCase("/media/abc123/README", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void Entity_Reads_The_Extension_From_The_File_Path(string? mediaPath, string? expected)
        => Assert.AreEqual(expected, new MediaEntitySlim { MediaPath = mediaPath }.GetFileExtension());

    [Test]
    public void Entity_Reads_The_File_Path_Not_The_Item_Name()
    {
        var entity = new MediaEntitySlim { MediaPath = "/media/abc123/file.pdf", Name = "Version 2.0 mockup" };

        Assert.AreEqual("pdf", entity.GetFileExtension());
    }

    // The media built here carries an upload property and no `umbracoExtension`, which is what a custom media type
    // can look like. Reading the file keeps such an item labelled everywhere, not only where the property exists.
    [TestCase("/media/abc123/holiday-photo.jpg", "jpg")]
    [TestCase("/media/abc123/HOLIDAY-PHOTO.JPG", "jpg")]
    [TestCase("/media/abc123/archive.tar.gz", "gz")]
    [TestCase("/media/abc123/photo.jpg?width=100", "jpg")]
    [TestCase("/media/abc123/README", null)]
    public void Media_Reads_The_Extension_From_The_Stored_File(string mediaPath, string? expected)
        => Assert.AreEqual(expected, CreateMedia(mediaPath).GetFileExtension(CreateMediaUrlGenerators()));

    [Test]
    public void Media_Has_No_Extension_When_It_Holds_No_File()
    {
        IMedia media = CreateMedia(mediaPath: null);

        Assert.IsNull(media.GetFileExtension(CreateMediaUrlGenerators()));
    }

    [TestCase("/media/en.pdf", "pdf")]
    [TestCase(null, "docx")]
    public void Media_Reads_The_Extension_Of_The_File_That_Represents_It_When_The_File_Varies_By_Culture(string? englishPath, string expected)
    {
        var propertyType = new Mock<IPropertyType>();
        propertyType.SetupGet(pt => pt.PropertyEditorAlias).Returns(Constants.PropertyEditors.Aliases.UploadField);
        propertyType.SetupGet(pt => pt.Variations).Returns(ContentVariation.Culture);

        var property = new Mock<IProperty>();
        property.SetupGet(p => p.Alias).Returns(Constants.Conventions.Media.File);
        property.SetupGet(p => p.PropertyType).Returns(propertyType.Object);
        property.Setup(p => p.GetValue("en-US", It.IsAny<string?>(), It.IsAny<bool>())).Returns(englishPath);
        property.Setup(p => p.GetValue("da-DK", It.IsAny<string?>(), It.IsAny<bool>())).Returns("/media/da.docx");

        IProperty? outProperty = property.Object;
        var properties = new Mock<IPropertyCollection>();
        properties.Setup(p => p.TryGetValue(Constants.Conventions.Media.File, out outProperty)).Returns(true);

        var media = new Mock<IMedia>();
        media.SetupGet(m => m.Properties).Returns(properties.Object);
        media.SetupGet(m => m.AvailableCultures).Returns(["da-DK", "en-US"]);

        Assert.AreEqual(expected, media.Object.GetFileExtension(CreateMediaUrlGenerators(), "en-US"));
    }

    private static MediaUrlGeneratorCollection CreateMediaUrlGenerators()
    {
        var generators = new List<IMediaUrlGenerator> { new StubMediaUrlGenerator() };

        return new MediaUrlGeneratorCollection(() => generators);
    }

    private static IMedia CreateMedia(string? mediaPath)
    {
        var propertiesMock = new Mock<IPropertyCollection>();

        if (mediaPath is not null)
        {
            IProperty? outProperty = CreateUploadProperty(mediaPath);
            propertiesMock
                .Setup(p => p.TryGetValue(Constants.Conventions.Media.File, out outProperty))
                .Returns(true);
        }

        var mediaMock = new Mock<IMedia>();
        mediaMock.SetupGet(m => m.Properties).Returns(propertiesMock.Object);

        return mediaMock.Object;
    }

    private static IProperty CreateUploadProperty(string mediaPath)
    {
        var propertyTypeMock = new Mock<IPropertyType>();
        propertyTypeMock.SetupGet(pt => pt.PropertyEditorAlias).Returns(Constants.PropertyEditors.Aliases.UploadField);

        var propertyMock = new Mock<IProperty>();
        propertyMock.SetupGet(p => p.Alias).Returns(Constants.Conventions.Media.File);
        propertyMock.SetupGet(p => p.PropertyType).Returns(propertyTypeMock.Object);
        propertyMock.Setup(p => p.GetValue(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>())).Returns(mediaPath);

        return propertyMock.Object;
    }

    private sealed class StubMediaUrlGenerator : IMediaUrlGenerator
    {
        public bool TryGetMediaPath(string? propertyEditorAlias, object? value, out string? mediaPath)
        {
            if (value is string stringValue && !string.IsNullOrEmpty(stringValue))
            {
                mediaPath = stringValue;
                return true;
            }

            mediaPath = null;
            return false;
        }
    }
}
