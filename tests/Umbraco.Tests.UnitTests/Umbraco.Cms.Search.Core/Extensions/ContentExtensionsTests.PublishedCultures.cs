using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Search.Core.Extensions;

public partial class ContentExtensionsTests
{
    [TestCase("de-DE")]
    [TestCase("en-US", "da-DK")]
    [TestCase]
    public void PublishedCultures_ReturnsPublishedCultures_ForCultureVariantContent(params string[] cultures)
    {
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(ContentVariation.Culture);

        var contentMock = new Mock<IContent>();
        contentMock.SetupGet(m => m.PublishedCultures).Returns(cultures);
        contentMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = contentMock.Object.PublishedCultures();
        Assert.That(result, Is.EquivalentTo(cultures));
    }

    [Test]
    public void PublishedCultures_ReturnsInvariantCulture_ForCultureInvariantContent()
    {
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(ContentVariation.Nothing);

        var contentMock = new Mock<IContent>();
        contentMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = contentMock.Object.PublishedCultures();
        Assert.Multiple(() =>
        {
            Assert.That(result.Length, Is.EqualTo(1));
            Assert.That(result[0], Is.Null);
        });
    }

    [TestCase("de-DE")]
    [TestCase("en-US", "da-DK")]
    [TestCase]
    public void PublishedCultures_ReturnsAvailableCultures_ForCultureVariantMedia(params string[] cultures)
    {
        // media has no publishing, so it is published in the cultures it is available in
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(ContentVariation.Culture);

        var mediaMock = new Mock<IMedia>();
        mediaMock.SetupGet(m => m.AvailableCultures).Returns(cultures);
        mediaMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = mediaMock.Object.PublishedCultures();
        Assert.That(result, Is.EquivalentTo(cultures));
    }

    [Test]
    public void PublishedCultures_ReturnsInvariantCulture_ForCultureInvariantMedia()
        => PublishedCultures_ReturnsInvariantCulture_ForCultureInvariant<IMedia>();

    [Test]
    public void PublishedCultures_ReturnsInvariantCulture_ForMembers()
        => PublishedCultures_ReturnsInvariantCulture_ForCultureInvariant<IMember>();

    private static void PublishedCultures_ReturnsInvariantCulture_ForCultureInvariant<TContent>()
        where TContent : class, IContentBase
    {
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(ContentVariation.Nothing);

        var contentMock = new Mock<TContent>();
        contentMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = contentMock.Object.PublishedCultures();
        Assert.Multiple(() =>
        {
            Assert.That(result.Length, Is.EqualTo(1));
            Assert.That(result[0], Is.Null);
        });
    }
}
