using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Extensions;

[TestFixture]
public class LinkExtensionsTests
{
    private readonly Guid _key = Guid.NewGuid();
    private Mock<IPublishedContentCache> _contentCache = null!;
    private Mock<IPublishedMediaCache> _mediaCache = null!;
    private IPublishedContent _document = null!;
    private IPublishedContent _media = null!;

    [SetUp]
    public void SetUp()
    {
        _document = Mock.Of<IPublishedContent>();
        _media = Mock.Of<IPublishedContent>();
        _contentCache = new Mock<IPublishedContentCache>();
        _mediaCache = new Mock<IPublishedMediaCache>();
        _contentCache.Setup(c => c.GetById(false, _key)).Returns(_document);
        _mediaCache.Setup(c => c.GetById(false, _key)).Returns(_media);
    }

    [Test]
    public void Content_Returns_Published_Item_For_Internal_Links()
    {
        var accessor = CreateAccessor(inPreviewMode: false);

        Assert.AreSame(_document, CreateLink(LinkType.Content, Constants.UdiEntityType.Document).Content(accessor));
        Assert.AreSame(_media, CreateLink(LinkType.Media, Constants.UdiEntityType.Media).Content(accessor));
    }

    [Test]
    public void Content_Is_Null_For_External_Links()
    {
        var link = new Link { Type = LinkType.External, Url = "https://umbraco.com/" };

        Assert.IsNull(link.Content(CreateAccessor(inPreviewMode: false)));
    }

    [Test]
    public void Content_Is_Null_Without_Umbraco_Context()
    {
        var accessor = new Mock<IUmbracoContextAccessor>();
        IUmbracoContext? context = null;
        accessor.Setup(a => a.TryGetUmbracoContext(out context)).Returns(false);

        Assert.IsNull(CreateLink(LinkType.Content, Constants.UdiEntityType.Document).Content(accessor.Object));
    }

    [Test]
    public void Content_Resolves_From_Udi_Regardless_Of_Link_Type()
    {
        var accessor = CreateAccessor(inPreviewMode: false);

        Assert.AreSame(_document, CreateLink(LinkType.External, Constants.UdiEntityType.Document).Content(accessor));
    }

    [Test]
    public void Content_Is_Null_When_Item_Is_Not_Found()
    {
        var link = new Link { Type = LinkType.Content, Udi = new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid()) };

        Assert.IsNull(link.Content(CreateAccessor(inPreviewMode: false)));
    }

    [Test]
    public void Content_Respects_Preview_State_Of_Umbraco_Context()
    {
        var previewDocument = Mock.Of<IPublishedContent>();
        _contentCache.Setup(c => c.GetById(true, _key)).Returns(previewDocument);

        var result = CreateLink(LinkType.Content, Constants.UdiEntityType.Document).Content(CreateAccessor(inPreviewMode: true));

        Assert.AreSame(previewDocument, result);
    }

    private Link CreateLink(LinkType type, string entityType)
        => new() { Type = type, Udi = new GuidUdi(entityType, _key) };

    private IUmbracoContextAccessor CreateAccessor(bool inPreviewMode)
    {
        var context = new Mock<IUmbracoContext>();
        context.SetupGet(c => c.Content).Returns(_contentCache.Object);
        context.SetupGet(c => c.Media).Returns(_mediaCache.Object);
        context.SetupGet(c => c.InPreviewMode).Returns(inPreviewMode);

        var accessor = new Mock<IUmbracoContextAccessor>();
        IUmbracoContext? contextOut = context.Object;
        accessor.Setup(a => a.TryGetUmbracoContext(out contextOut)).Returns(true);
        return accessor.Object;
    }
}
