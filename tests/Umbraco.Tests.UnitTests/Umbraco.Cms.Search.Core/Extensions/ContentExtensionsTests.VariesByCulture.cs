using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Search.Core.Extensions;

public partial class ContentExtensionsTests
{
    [TestCase(ContentVariation.Culture, true)]
    [TestCase(ContentVariation.Segment, false)]
    [TestCase(ContentVariation.Nothing, false)]
    [TestCase(ContentVariation.CultureAndSegment, true)]
    public void VariesByCulture_ReturnsCultureVariance_ForCultureVariantContent(ContentVariation contentVariation, bool expectedResult)
    {
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(contentVariation);

        var contentMock = new Mock<IContent>();
        contentMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = contentMock.Object.VariesByCulture();
        Assert.That(result, Is.EqualTo(expectedResult));
    }

    [TestCase(ContentVariation.Culture, true)]
    [TestCase(ContentVariation.Segment, false)]
    [TestCase(ContentVariation.Nothing, false)]
    [TestCase(ContentVariation.CultureAndSegment, true)]
    public void VariesByCulture_ReturnsCultureVariance_ForMedia(ContentVariation contentVariation, bool expectedResult)
    {
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(contentVariation);

        var mediaMock = new Mock<IMedia>();
        mediaMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = mediaMock.Object.VariesByCulture();
        Assert.That(result, Is.EqualTo(expectedResult));
    }

    [Test]
    public void VariesByCulture_ReturnsFalse_ForMembers()
    {
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.SetupGet(m => m.Variations).Returns(ContentVariation.Nothing);

        var memberMock = new Mock<IMember>();
        memberMock.SetupGet(m => m.ContentType).Returns(contentTypeMock.Object);

        var result = memberMock.Object.VariesByCulture();
        Assert.That(result, Is.False);
    }
}
