using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Models;

[TestFixture]
public class MediaExtensionsTests
{
    [Test]
    public void Representative_File_Is_The_Default_Cultures_File()
    {
        IMedia media = CreateMedia(("fr-FR", "/media/fr.pdf"), ("en-US", "/media/en.pdf"), ("da-DK", "/media/da.pdf"));

        var found = media.TryGetRepresentativeMediaPath(Constants.Conventions.Media.File, CreateMediaUrlGenerators(), "en-US", out var mediaPath, out var culture);

        Assert.IsTrue(found);
        Assert.AreEqual(("/media/en.pdf", "en-US"), (mediaPath, culture));
    }

    [Test]
    public void Representative_File_Is_The_First_Other_Culture_In_Iso_Code_Order_When_The_Default_Culture_Has_None()
    {
        IMedia media = CreateMedia(("fr-FR", "/media/fr.pdf"), ("en-US", null), ("da-DK", "/media/da.pdf"));

        media.TryGetRepresentativeMediaPath(Constants.Conventions.Media.File, CreateMediaUrlGenerators(), "en-US", out var mediaPath, out var culture);

        Assert.AreEqual(("/media/da.pdf", "da-DK"), (mediaPath, culture));
    }

    [Test]
    public void There_Is_No_Representative_File_When_No_Culture_Has_One()
    {
        IMedia media = CreateMedia(("en-US", null), ("da-DK", null));

        var found = media.TryGetRepresentativeMediaPath(Constants.Conventions.Media.File, CreateMediaUrlGenerators(), "en-US", out var mediaPath, out var culture);

        Assert.IsFalse(found);
        Assert.IsNull(mediaPath);
        Assert.IsNull(culture);
    }

    [Test]
    public void Culture_Urls_Are_In_The_Same_Order_As_The_Representative_File()
    {
        IMedia media = CreateMedia(("fr-FR", "/media/fr.pdf"), ("en-US", "/media/en.pdf"), ("da-DK", "/media/da.pdf"));
        var contentSettings = new ContentSettings
        {
            Imaging = new ContentImagingSettings
            {
                AutoFillImageProperties = new HashSet<ImagingAutoFillUploadField> { new() { Alias = Constants.Conventions.Media.File } },
            },
        };

        var cultures = media.GetCultureUrls(contentSettings, CreateMediaUrlGenerators(), "en-US").Select(x => x.Culture);

        Assert.That(cultures, Is.EqualTo(new[] { "en-US", "da-DK", "fr-FR" }));
    }

    private static IMedia CreateMedia(params (string Culture, string? Path)[] files)
    {
        var propertyType = new Mock<IPropertyType>();
        propertyType.SetupGet(x => x.PropertyEditorAlias).Returns(Constants.PropertyEditors.Aliases.UploadField);
        propertyType.SetupGet(x => x.Variations).Returns(ContentVariation.Culture);

        var property = new Mock<IProperty>();
        property.SetupGet(x => x.Alias).Returns(Constants.Conventions.Media.File);
        property.SetupGet(x => x.PropertyType).Returns(propertyType.Object);
        foreach ((string culture, string? path) in files)
        {
            property.Setup(x => x.GetValue(culture, It.IsAny<string?>(), It.IsAny<bool>())).Returns(path);
        }

        IProperty? outProperty = property.Object;
        var properties = new Mock<IPropertyCollection>();
        properties.Setup(x => x.TryGetValue(Constants.Conventions.Media.File, out outProperty)).Returns(true);

        var media = new Mock<IMedia>();
        media.SetupGet(x => x.Properties).Returns(properties.Object);
        media.SetupGet(x => x.AvailableCultures).Returns(files.Select(x => x.Culture).ToArray());
        return media.Object;
    }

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
