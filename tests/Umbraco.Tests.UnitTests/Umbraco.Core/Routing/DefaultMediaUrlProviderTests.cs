using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Routing;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Routing;

[TestFixture]
public class DefaultMediaUrlProviderTests
{
    private const string Culture = "da-DK";
    private const string DefaultSegmentPath = "/media/default/file.pdf";
    private const string SegmentPath = "/media/vip/file.pdf";

    private static readonly Uri _current = new("https://localhost/");

    [Test]
    public void Segment_Without_Its_Own_File_Uses_The_Default_Segment_File()
    {
        var url = GetMediaUrl(ContentVariation.CultureAndSegment, segmentValue: null);

        Assert.That(url?.Url?.AbsolutePath, Is.EqualTo(DefaultSegmentPath));
    }

    [Test]
    public void Segment_With_Its_Own_File_Uses_That_File()
    {
        var url = GetMediaUrl(ContentVariation.CultureAndSegment, segmentValue: SegmentPath);

        Assert.That(url?.Url?.AbsolutePath, Is.EqualTo(SegmentPath));
    }

    [Test]
    public void Property_That_Does_Not_Vary_By_Segment_Does_Not_Fall_Back()
    {
        var url = GetMediaUrl(ContentVariation.Culture, segmentValue: null);

        Assert.That(url, Is.Null);
    }

    private static UrlInfo? GetMediaUrl(ContentVariation variations, string? segmentValue)
    {
        var propertyType = new Mock<IPublishedPropertyType>();
        propertyType.SetupGet(x => x.Variations).Returns(variations);
        propertyType.SetupGet(x => x.EditorAlias).Returns(Constants.PropertyEditors.Aliases.UploadField);

        // A null segment resolves to the segment of the current request.
        var property = new Mock<IPublishedProperty>();
        property.SetupGet(x => x.PropertyType).Returns(propertyType.Object);
        property.Setup(x => x.GetSourceValue(Culture, null)).Returns(segmentValue);
        property.Setup(x => x.GetSourceValue(Culture, string.Empty)).Returns(DefaultSegmentPath);

        var media = new Mock<IPublishedContent>();
        media.Setup(x => x.GetProperty(Constants.Conventions.Media.File)).Returns(property.Object);

        var urlAssembler = new Mock<IUrlAssembler>();
        urlAssembler
            .Setup(x => x.AssembleUrl(It.IsAny<string>(), It.IsAny<Uri>(), It.IsAny<UrlMode>()))
            .Returns((string path, Uri current, UrlMode _) => new Uri(current, path));

        var provider = new DefaultMediaUrlProvider(
            new MediaUrlGeneratorCollection(() => [new PathMediaUrlGenerator()]),
            urlAssembler.Object);

        return provider.GetMediaUrl(media.Object, Constants.Conventions.Media.File, UrlMode.Absolute, Culture, _current);
    }

    private sealed class PathMediaUrlGenerator : IMediaUrlGenerator
    {
        public bool TryGetMediaPath(string? propertyEditorAlias, object? value, out string? mediaPath)
        {
            mediaPath = value as string;
            return mediaPath is not null;
        }
    }
}
