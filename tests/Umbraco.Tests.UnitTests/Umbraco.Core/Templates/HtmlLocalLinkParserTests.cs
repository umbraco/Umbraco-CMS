// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Templates;
using Umbraco.Cms.Tests.Common;
using Umbraco.Cms.Tests.UnitTests.TestHelpers.Objects;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Templates;

[TestFixture]
public class HtmlLocalLinkParserTests
{
    [Test]
    public void Returns_Udis_From_LocalLinks()
    {
        var input = @"<p>
    <div>
        <img src='/media/12312.jpg' data-udi='umb://media/D4B18427A1544721B09AC7692F35C264' />
        <a type=""document"" href=""/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}"" title=""other page"">other page</a>
    </div>
</p><p><img src='/media/234234.jpg' data-udi=""umb://media-type/B726D735E4C446D58F703F3FBCFC97A5"" />
<a type=""media"" href=""/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}"" title=""media"">media</a>
</p>";

        var parser = new HtmlLocalLinkParser(Mock.Of<IPublishedUrlProvider>());

        var result = parser.FindUdisFromLocalLinks(input).ToList();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, result.Count);
            Assert.Contains(UdiParser.Parse("umb://document/eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f"), result);
            Assert.Contains(UdiParser.Parse("umb://media/7e21a725-b905-4c5f-86dc-8c41ec116e39"), result);
        });
    }

    // todo remove at some point and the implementation.
    [Test]
    public void Returns_Udis_From_Legacy_LocalLinks()
    {
        var input = @"<p>
    <div>
        <img src='/media/12312.jpg' data-udi='umb://media/D4B18427A1544721B09AC7692F35C264' />
        <a href=""{locallink:umb://document/C093961595094900AAF9170DDE6AD442}"">hello</a>
    </div>
</p><p><img src='/media/234234.jpg' data-udi=""umb://media-type/B726D735E4C446D58F703F3FBCFC97A5"" />
<a href=""{locallink:umb://document-type/2D692FCB070B4CDA92FB6883FDBFD6E2}"">hello</a>
</p>";

        var parser = new HtmlLocalLinkParser(Mock.Of<IPublishedUrlProvider>());

        var result = parser.FindUdisFromLocalLinks(input).ToList();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, result.Count);
            Assert.Contains(UdiParser.Parse("umb://document/C093961595094900AAF9170DDE6AD442"), result);
            Assert.Contains(UdiParser.Parse("umb://document-type/2D692FCB070B4CDA92FB6883FDBFD6E2"), result);
        });
    }

    // todo remove at some point and the implementation.
    [Test]
    public void Returns_Udis_From_Legacy_And_Current_LocalLinks()
    {
        var input = @"<p>
    <div>
        <img src='/media/12312.jpg' data-udi='umb://media/D4B18427A1544721B09AC7692F35C264' />
        <a href=""{locallink:umb://document/C093961595094900AAF9170DDE6AD442}"">hello</a>
    </div>
</p><p><img src='/media/234234.jpg' data-udi=""umb://media-type/B726D735E4C446D58F703F3FBCFC97A5"" />
<a href=""{locallink:umb://document-type/2D692FCB070B4CDA92FB6883FDBFD6E2}"">hello</a>
</p>
<p>
    <div>
        <img src='/media/12312.jpg' data-udi='umb://media/D4B18427A1544721B09AC7692F35C264' />
        <a type=""document"" href=""/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}"" title=""other page"">other page</a>
    </div>
</p><p><img src='/media/234234.jpg' data-udi=""umb://media-type/B726D735E4C446D58F703F3FBCFC97A5"" />
<a type=""media"" href=""/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}"" title=""media"">media</a>
</p>";

        var parser = new HtmlLocalLinkParser(Mock.Of<IPublishedUrlProvider>());

        var result = parser.FindUdisFromLocalLinks(input).ToList();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(4, result.Count);
            Assert.Contains(UdiParser.Parse("umb://document/eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f"), result);
            Assert.Contains(UdiParser.Parse("umb://media/7e21a725-b905-4c5f-86dc-8c41ec116e39"), result);
            Assert.Contains(UdiParser.Parse("umb://document/C093961595094900AAF9170DDE6AD442"), result);
            Assert.Contains(UdiParser.Parse("umb://document-type/2D692FCB070B4CDA92FB6883FDBFD6E2"), result);
        });
    }

    // Discovering the UDIs applies the same rules as resolving the URLs, as the entity type is what
    // identifies the target. A tag it cannot be read from yields nothing rather than a guessed type.
    [TestCase("<a href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">no type of its own</a>")]
    [TestCase("<a data-type=\"document\" href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">data-type only</a>")]
    [TestCase("<a itemtype=\"document\" href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">itemtype only</a>")]
    [TestCase("<abbr type=\"document\" href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">not an anchor</abbr>")]
    [TestCase("<a href=\"/other\" type=\"document\">other</a> <a href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">type on a preceding tag</a>")]
    [TestCase("<a data-mce-href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\" href=\"https://example.com\" type=\"document\">local link outside the href attribute</a>")]
    public void Returns_No_Udis_From_Unresolvable_LocalLinks(string input)
    {
        var parser = new HtmlLocalLinkParser(Mock.Of<IPublishedUrlProvider>());

        var result = parser.FindUdisFromLocalLinks(input).ToList();

        Assert.IsEmpty(result);
    }

    [TestCase(
        "<a type=\"document\" href=\"/%7BlocalLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f%7D\">encoded braces</a>",
        "umb://document/eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f")]
    [TestCase(
        "<a data-type=\"media\" type=\"document\" href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">both attributes</a>",
        "umb://document/eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f")]
    [TestCase(
        "<a type=\"media\" href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\">media</a>",
        "umb://media/eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f")]
    [TestCase(
        "<a data-mce-href=\"/{localLink:eed5fc6b-96fd-45a5-a0f1-b1adfb483c2f}\" href=\"/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}\" type=\"document\">the href attribute wins</a>",
        "umb://document/7e21a725-b905-4c5f-86dc-8c41ec116e39")]
    public void Returns_Udi_From_Resolvable_LocalLink(string input, string expectedUdi)
    {
        var parser = new HtmlLocalLinkParser(Mock.Of<IPublishedUrlProvider>());

        var result = parser.FindUdisFromLocalLinks(input).ToList();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(UdiParser.Parse(expectedUdi), result[0]);
        });
    }

    [TestCase("", "")]
    // current
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"media\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/media/1001/my-image.jpg\" title=\"world\">world</a>")]

    // a single quoted type attribute is honoured when reading the entity type, so it has to be
    // removed from the rendered output too.
    [TestCase(
        "<a type='document' href='/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}'>world</a>",
        "<a href='/my-test-url'>world</a>")]

    [TestCase(
        "<a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\"type=\"document\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" title=\"world\">world</a>")]
    [TestCase(
        "<a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\"type=\"media\">world</a>",
        "<a href=\"/media/1001/my-image.jpg\" title=\"world\">world</a>")]
    [TestCase(
        "<p><a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a></p><p><a href=\"/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}\" title=\"world\" type=\"media\">world</a></p>",
        "<p><a href=\"/my-test-url\" title=\"world\">world</a></p><p><a href=\"/media/1001/my-image.jpg\" title=\"world\">world</a></p>")]

    // every tag is resolved on its own, so two tags holding the same local link and type both get the URL
    [TestCase(
        "<p><a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">one</a><a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">two</a></p>",
        "<p><a href=\"/my-test-url\">one</a><a href=\"/my-test-url\">two</a></p>")]

    // the tag and attribute names are matched without regard to case
    [TestCase(
        "<A TYPE=\"document\" HREF=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</A>",
        "<A HREF=\"/my-test-url\">world</A>")]

    // attributes order should not matter
    [TestCase(
        "<a rel=\"noopener\" title=\"world\" type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>",
        "<a rel=\"noopener\" title=\"world\" href=\"/my-test-url\">world</a>")]
    [TestCase(
        "<a rel=\"noopener\" title=\"world\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" type=\"document\">world</a>",
        "<a rel=\"noopener\" title=\"world\" href=\"/my-test-url\">world</a>")]
    [TestCase(
        "<a rel=\"noopener\" title=\"world\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}#anchor\" type=\"document\">world</a>",
        "<a rel=\"noopener\" title=\"world\" href=\"/my-test-url#anchor\">world</a>")]

    // anchors and query strings
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}#anchor\" title=\"world\">world</a>",
        "<a href=\"/my-test-url#anchor\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}?v=1\" title=\"world\">world</a>",
        "<a href=\"/my-test-url?v=1\" title=\"world\">world</a>")]

    // the attributes of a single tag may be spread over several lines
    [TestCase(
        "<a\n  type=\"document\"\n  href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\"\n  title=\"world\">world</a>",
        "<a\n  href=\"/my-test-url\"\n  title=\"world\">world</a>")]
    [TestCase(
        "<a\n  href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\"\n  type=\"media\">world</a>",
        "<a\n  href=\"/media/1001/my-image.jpg\">world</a>")]

    // URL encoded braces, as accepted by the legacy pattern and preserved by the ConvertLocalLinks migration
    [TestCase(
        "<a type=\"document\" href=\"/%7BlocalLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E%7D\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"media\" href=\"/%7BlocalLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E%7D\" title=\"world\">world</a>",
        "<a href=\"/media/1001/my-image.jpg\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"document\" href=\"/%7BlocalLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E%7D#anchor\" title=\"world\">world</a>",
        "<a href=\"/my-test-url#anchor\" title=\"world\">world</a>")]

    // custom type ignored
    [TestCase(
        "<a type=\"custom\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a type=\"custom\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>")]

    // an attribute whose name merely ends with "type" is not the type attribute
    [TestCase(
        "<a data-type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a data-type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>")]
    [TestCase(
        "<a itemtype=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a itemtype=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>")]

    // the type attribute is still found when an attribute whose name merely ends with "type" precedes it
    [TestCase(
        "<a data-type=\"document\" type=\"media\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a data-type=\"document\" href=\"/media/1001/my-image.jpg\" title=\"world\">world</a>")]
    [TestCase(
        "<a itemtype=\"media\" type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a itemtype=\"media\" href=\"/my-test-url\" title=\"world\">world</a>")]

    // an attribute whose name merely ends with "href" is not the href attribute, wherever it sits in the tag
    [TestCase(
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" type=\"document\">world</a>",
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"/my-test-url\">world</a>")]
    [TestCase(
        "<a type=\"media\" data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>",
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"/media/1001/my-image.jpg\">world</a>")]
    [TestCase(
        "<a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" type=\"document\">world</a>",
        "<a href=\"/my-test-url\" data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>")]
    [TestCase(
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"https://example.com\" type=\"document\">world</a>",
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"https://example.com\" type=\"document\">world</a>")]
    [TestCase(
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}#section\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}#section\" target=\"_blank\" rel=\"noopener\" type=\"document\">world</a>",
        "<a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}#section\" href=\"/my-test-url#section\" target=\"_blank\" rel=\"noopener\">world</a>")]
    [TestCase(
        "<a data-mce-href=\"/%7BlocalLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E%7D\" href=\"/%7BlocalLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E%7D\" type=\"document\">world</a>",
        "<a data-mce-href=\"/%7BlocalLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E%7D\" href=\"/my-test-url\">world</a>")]
    [TestCase(
        "<p><a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" type=\"document\">one</a> and <a data-mce-href=\"/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}\" href=\"/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}\" type=\"media\">two</a></p>",
        "<p><a data-mce-href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" href=\"/my-test-url\">one</a> and <a data-mce-href=\"/{localLink:7e21a725-b905-4c5f-86dc-8c41ec116e39}\" href=\"/media/1001/my-image.jpg\">two</a></p>")]

    // such an attribute also survives untouched when an unrelated local link elsewhere in the value resolves.
    [TestCase(
        "<a data-type=\"document\" href=\"/other\">other</a><a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>",
        "<a data-type=\"document\" href=\"/other\">other</a><a href=\"/my-test-url\">world</a>")]

    // the type attribute has to belong to the anchor holding the local link, not to a preceding tag
    [TestCase(
        "<a href=\"/other\" type=\"document\">other</a> <a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/other\" type=\"document\">other</a> <a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>")]

    // a local link with no type of its own stays unresolved even when another anchor in the same value
    // points at the same entity.
    [TestCase(
        "<a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">no type</a> <a type=\"media\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">no type</a> <a href=\"/media/1001/my-image.jpg\" title=\"world\">world</a>")]

    // only anchors hold local links, an element whose name merely starts with "a" does not
    [TestCase(
        "<abbr type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</abbr>",
        "<abbr type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</abbr>")]

    // PascalCase type — historic mis-cased values written by the (now fixed) ConvertLocalLinks migration for Umbraco 15 (see #22597).
    [TestCase(
        "<a type=\"Document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"Media\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/media/1001/my-image.jpg\" title=\"world\">world</a>")]

    // legacy
    [TestCase(
        "hello href=\"{localLink:1234}\" world ",
        "hello href=\"/my-test-url\" world ")]
    [TestCase(
        "hello href=\"{localLink:umb://document/9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" world ",
        "hello href=\"/my-test-url\" world ")]
    [TestCase(
        "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\" world ",
        "hello href=\"/my-test-url\" world ")]
    [TestCase(
        "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}#anchor\" world ",
        "hello href=\"/my-test-url#anchor\" world ")]
    [TestCase(
        "hello href=\"{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}\" world ",
        "hello href=\"/media/1001/my-image.jpg\" world ")]
    [TestCase(
        "hello href='{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}' world ",
        "hello href='/media/1001/my-image.jpg' world ")]

    // a legacy local link inside an anchor is left to the legacy pattern, as the tag pattern cannot read its type
    [TestCase(
        "<a href=\"{localLink:1234}\">world</a>",
        "<a href=\"/my-test-url\">world</a>")]
    [TestCase(
        "<a href=\"{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}\">world</a>",
        "<a href=\"/media/1001/my-image.jpg\">world</a>")]
    [TestCase(
        "<a href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\">legacy</a><a type=\"media\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">current</a>",
        "<a href=\"/my-test-url\">legacy</a><a href=\"/media/1001/my-image.jpg\">current</a>")]

    // This one has an invalid char so won't match.
    [TestCase(
        "hello href=\"{localLink:umb^://document/9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" world ",
        "hello href=\"{localLink:umb^://document/9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" world ")]
    [TestCase(
        "hello href=\"{localLink:umb://document-type/9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" world ",
        "hello href=\"\" world ")]
    public void ParseLocalLinks(string input, string result)
    {
        // setup a mock URL provider which we'll use for testing
        var contentUrlProvider = new Mock<IUrlProvider>();
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<UrlMode>(),
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/my-test-url", "Test Provider"));
        var contentType = new PublishedContentType(
            Guid.NewGuid(),
            666,
            "alias",
            PublishedItemType.Content,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var publishedContent = new Mock<IPublishedContent>();
        publishedContent.Setup(x => x.Id).Returns(1234);
        publishedContent.Setup(x => x.ContentType).Returns(contentType);

        var mediaType = new PublishedContentType(
            Guid.NewGuid(),
            777,
            "image",
            PublishedItemType.Media,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var media = new Mock<IPublishedContent>();
        media.Setup(x => x.ContentType).Returns(mediaType);
        var mediaUrlProvider = new Mock<IMediaUrlProvider>();
        mediaUrlProvider.Setup(x => x.GetMediaUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<string>(),
                It.IsAny<UrlMode>(),
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/media/1001/my-image.jpg", "Test Provider"));

        var umbracoContextAccessor = new TestUmbracoContextAccessor();

        var umbracoContextFactory = TestUmbracoContextFactory.Create(
            umbracoContextAccessor: umbracoContextAccessor);

        using (var reference = umbracoContextFactory.EnsureUmbracoContext())
        {
            var contentCache = Mock.Get(reference.UmbracoContext.Content);
            contentCache.Setup(x => x.GetById(It.IsAny<int>())).Returns(publishedContent.Object);
            contentCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(publishedContent.Object);

            var mediaCache = Mock.Get(reference.UmbracoContext.Media);
            mediaCache.Setup(x => x.GetById(It.IsAny<int>())).Returns(media.Object);
            mediaCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(media.Object);

            var publishedUrlProvider = CreatePublishedUrlProvider(
                contentUrlProvider,
                mediaUrlProvider,
                umbracoContextAccessor);

            var linkParser = new HtmlLocalLinkParser(publishedUrlProvider);

            var output = linkParser.EnsureInternalLinks(input);

            Assert.AreEqual(result, output);
        }
    }

    [Test]
    public void ParseLocalLinks_WithUrlMode_RespectsUrlMode()
    {
        // Arrange
        var input = "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\" world";

        // Setup content URL provider that returns different URLs based on UrlMode
        var contentUrlProvider = new Mock<IUrlProvider>();
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                UrlMode.Relative,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/relative-url", "Test Provider"));
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                UrlMode.Absolute,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("http://example.com/absolute-url", "Test Provider"));

        var contentType = new PublishedContentType(
            Guid.NewGuid(),
            666,
            "alias",
            PublishedItemType.Content,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var publishedContent = new Mock<IPublishedContent>();
        publishedContent.Setup(x => x.Id).Returns(1234);
        publishedContent.Setup(x => x.ContentType).Returns(contentType);

        var umbracoContextAccessor = new TestUmbracoContextAccessor();
        var umbracoContextFactory = TestUmbracoContextFactory.Create(
            umbracoContextAccessor: umbracoContextAccessor);

        var webRoutingSettings = new WebRoutingSettings();

        var publishedUrlProvider = CreatePublishedUrlProvider(
            contentUrlProvider,
            new Mock<IMediaUrlProvider>(),
            umbracoContextAccessor);

        using (var reference = umbracoContextFactory.EnsureUmbracoContext())
        {
            var contentCache = Mock.Get(reference.UmbracoContext.Content);
            contentCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(publishedContent.Object);

            var linkParser = new HtmlLocalLinkParser(publishedUrlProvider);

            // Act
            var relativeOutput = linkParser.EnsureInternalLinks(input, UrlMode.Relative);
            var absoluteOutput = linkParser.EnsureInternalLinks(input, UrlMode.Absolute);

            // Assert
            Assert.AreEqual("hello href=\"/relative-url\" world", relativeOutput);
            Assert.AreEqual("hello href=\"http://example.com/absolute-url\" world", absoluteOutput);
        }
    }

    [TestCase(UrlMode.Default, "hello href=\"{localLink:1234}\" world ", "hello href=\"/relative-url\" world ")]
    [TestCase(UrlMode.Relative, "hello href=\"{localLink:1234}\" world ", "hello href=\"/relative-url\" world ")]
    [TestCase(UrlMode.Absolute, "hello href=\"{localLink:1234}\" world ", "hello href=\"https://example.com/absolute-url\" world ")]
    [TestCase(UrlMode.Auto, "hello href=\"{localLink:1234}\" world ", "hello href=\"/relative-url\" world ")]
    [TestCase(UrlMode.Default, "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"/relative-url\" world ")]
    [TestCase(UrlMode.Relative, "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"/relative-url\" world ")]
    [TestCase(UrlMode.Absolute, "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"https://example.com/absolute-url\" world ")]
    [TestCase(UrlMode.Auto, "hello href=\"{localLink:umb://document/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"/relative-url\" world ")]
    [TestCase(UrlMode.Default, "hello href=\"{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"/media/relative/image.jpg\" world ")]
    [TestCase(UrlMode.Relative, "hello href=\"{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"/media/relative/image.jpg\" world ")]
    [TestCase(UrlMode.Absolute, "hello href=\"{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"https://example.com/media/absolute/image.jpg\" world ")]
    [TestCase(UrlMode.Auto, "hello href=\"{localLink:umb://media/9931BDE0AAC34BABB838909A7B47570E}\" world ", "hello href=\"/media/relative/image.jpg\" world ")]

    // the URL mode reaches the providers for the current format, not only the legacy one
    [TestCase(
        UrlMode.Relative,
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>",
        "<a href=\"/relative-url\">world</a>")]
    [TestCase(
        UrlMode.Absolute,
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>",
        "<a href=\"https://example.com/absolute-url\">world</a>")]
    [TestCase(
        UrlMode.Absolute,
        "<a type=\"media\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\">world</a>",
        "<a href=\"https://example.com/media/absolute/image.jpg\">world</a>")]
    public void ParseLocalLinks_WithVariousUrlModes_ReturnsCorrectUrls(UrlMode urlMode, string input, string expectedResult)
    {
        // Setup content URL provider that returns different URLs based on UrlMode
        var contentUrlProvider = new Mock<IUrlProvider>();
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                UrlMode.Default,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/relative-url", "Test Provider"));
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                UrlMode.Relative,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/relative-url", "Test Provider"));
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                UrlMode.Absolute,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("https://example.com/absolute-url", "Test Provider"));
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                UrlMode.Auto,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/relative-url", "Test Provider"));

        var contentType = new PublishedContentType(
            Guid.NewGuid(),
            666,
            "alias",
            PublishedItemType.Content,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var publishedContent = new Mock<IPublishedContent>();
        publishedContent.Setup(x => x.Id).Returns(1234);
        publishedContent.Setup(x => x.ContentType).Returns(contentType);

        // Setup media URL provider that returns different URLs based on UrlMode
        var mediaUrlProvider = new Mock<IMediaUrlProvider>();
        mediaUrlProvider.Setup(x => x.GetMediaUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<string>(),
                UrlMode.Default,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/media/relative/image.jpg", "Test Provider"));
        mediaUrlProvider.Setup(x => x.GetMediaUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<string>(),
                UrlMode.Relative,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/media/relative/image.jpg", "Test Provider"));
        mediaUrlProvider.Setup(x => x.GetMediaUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<string>(),
                UrlMode.Absolute,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("https://example.com/media/absolute/image.jpg", "Test Provider"));
        mediaUrlProvider.Setup(x => x.GetMediaUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<string>(),
                UrlMode.Auto,
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/media/relative/image.jpg", "Test Provider"));

        var mediaType = new PublishedContentType(
            Guid.NewGuid(),
            777,
            "image",
            PublishedItemType.Media,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var media = new Mock<IPublishedContent>();
        media.Setup(x => x.ContentType).Returns(mediaType);

        var umbracoContextAccessor = new TestUmbracoContextAccessor();
        var umbracoContextFactory = TestUmbracoContextFactory.Create(
            umbracoContextAccessor: umbracoContextAccessor);

        var webRoutingSettings = new WebRoutingSettings();

        var publishedUrlProvider = CreatePublishedUrlProvider(
            contentUrlProvider,
            mediaUrlProvider,
            umbracoContextAccessor);

        using (var reference = umbracoContextFactory.EnsureUmbracoContext())
        {
            var contentCache = Mock.Get(reference.UmbracoContext.Content);
            contentCache.Setup(x => x.GetById(It.IsAny<int>())).Returns(publishedContent.Object);
            contentCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(publishedContent.Object);

            var mediaCache = Mock.Get(reference.UmbracoContext.Media);
            mediaCache.Setup(x => x.GetById(It.IsAny<int>())).Returns(media.Object);
            mediaCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(media.Object);

            var linkParser = new HtmlLocalLinkParser(publishedUrlProvider);

            var output = linkParser.EnsureInternalLinks(input, urlMode);

            Assert.AreEqual(expectedResult, output);
        }
    }

    private static UrlProvider CreatePublishedUrlProvider(
        Mock<IUrlProvider> contentUrlProvider,
        Mock<IMediaUrlProvider> mediaUrlProvider,
        TestUmbracoContextAccessor umbracoContextAccessor)
    {
        var navigationQueryService = new Mock<IDocumentNavigationQueryService>();
        IEnumerable<Guid> ancestorKeys = [];
        navigationQueryService.Setup(x => x.TryGetAncestorsKeys(It.IsAny<Guid>(), out ancestorKeys)).Returns(true);

        var publishStatusQueryService = new Mock<IPublishStatusQueryService>();
        publishStatusQueryService
            .Setup(x => x.IsDocumentPublished(It.IsAny<Guid>(), It.IsAny<string>()))
            .Returns(true);

        return new UrlProvider(
            umbracoContextAccessor,
            Options.Create(new WebRoutingSettings()),
            new UrlProviderCollection(() => new[] { contentUrlProvider.Object }),
            new MediaUrlProviderCollection(() => new[] { mediaUrlProvider.Object }),
            Mock.Of<IVariationContextAccessor>(),
            navigationQueryService.Object,
            new Mock<IPublishedContentStatusFilteringService>().Object);
    }

    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-culture=\"en-US\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" data-culture=\"en-US\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-culture=\"da-DK\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" data-culture=\"da-DK\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-culture=\"en_US\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" data-culture=\"en_US\" title=\"world\">world</a>")]
    [TestCase(
        "<a href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" type=\"media\" data-culture=\"no-NO\" title=\"world\">world</a>",
        "<a href=\"/media/1001/my-image.jpg\" data-culture=\"no-NO\" title=\"world\">world</a>")]

    // trailing content in the href is preserved for a cultured link, just as it is without a culture
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}#anchor\" data-culture=\"en-US\" title=\"world\">world</a>",
        "<a href=\"/my-test-url#anchor\" data-culture=\"en-US\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}?v=1\" data-culture=\"en-US\" title=\"world\">world</a>",
        "<a href=\"/my-test-url?v=1\" data-culture=\"en-US\" title=\"world\">world</a>")]
    public void EnsureInternalLinks_WithCultureAttribute_ReplacesLinkPreservingCulture(string input, string expected)
    {
        // Arrange
        var contentUrlProvider = new Mock<IUrlProvider>();
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<UrlMode>(),
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/my-test-url", "Test Provider"));

        var contentType = new PublishedContentType(
            Guid.NewGuid(),
            666,
            "alias",
            PublishedItemType.Content,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var publishedContent = new Mock<IPublishedContent>();
        publishedContent.Setup(x => x.Id).Returns(1234);
        publishedContent.Setup(x => x.ContentType).Returns(contentType);

        var mediaType = new PublishedContentType(
            Guid.NewGuid(),
            777,
            "image",
            PublishedItemType.Media,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var media = new Mock<IPublishedContent>();
        media.Setup(x => x.ContentType).Returns(mediaType);

        var mediaUrlProvider = new Mock<IMediaUrlProvider>();
        mediaUrlProvider.Setup(x => x.GetMediaUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<string>(),
                It.IsAny<UrlMode>(),
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/media/1001/my-image.jpg", "Test Provider"));

        var umbracoContextAccessor = new TestUmbracoContextAccessor();
        var umbracoContextFactory = TestUmbracoContextFactory.Create(
            umbracoContextAccessor: umbracoContextAccessor);

        using (var reference = umbracoContextFactory.EnsureUmbracoContext())
        {
            var contentCache = Mock.Get(reference.UmbracoContext.Content);
            contentCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(publishedContent.Object);

            var mediaCache = Mock.Get(reference.UmbracoContext.Media);
            mediaCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(media.Object);

            var publishedUrlProvider = CreatePublishedUrlProvider(
                contentUrlProvider,
                mediaUrlProvider,
                umbracoContextAccessor);

            var linkParser = new HtmlLocalLinkParser(publishedUrlProvider);

            // Act
            var output = linkParser.EnsureInternalLinks(input);

            // Assert
            Assert.AreEqual(expected, output);
        }
    }

    [Test]
    public void EnsureInternalLinks_WithCultureAttribute_PassesCultureToUrlProvider()
    {
        // Arrange - two links to the same document with different cultures
        var input =
            "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-culture=\"en-US\" title=\"english\">english</a>" +
            "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-culture=\"da-DK\" title=\"danish\">danish</a>";

        var expected =
            "<a href=\"/en-us/my-page\" data-culture=\"en-US\" title=\"english\">english</a>" +
            "<a href=\"/da-dk/min-side\" data-culture=\"da-DK\" title=\"danish\">danish</a>";

        var contentUrlProvider = new Mock<IUrlProvider>();
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<UrlMode>(),
                "en-US",
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/en-us/my-page", "Test Provider"));
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<UrlMode>(),
                "da-DK",
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/da-dk/min-side", "Test Provider"));

        var contentType = new PublishedContentType(
            Guid.NewGuid(),
            666,
            "alias",
            PublishedItemType.Content,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var publishedContent = new Mock<IPublishedContent>();
        publishedContent.Setup(x => x.Id).Returns(1234);
        publishedContent.Setup(x => x.ContentType).Returns(contentType);

        var umbracoContextAccessor = new TestUmbracoContextAccessor();
        var umbracoContextFactory = TestUmbracoContextFactory.Create(
            umbracoContextAccessor: umbracoContextAccessor);

        using (var reference = umbracoContextFactory.EnsureUmbracoContext())
        {
            var contentCache = Mock.Get(reference.UmbracoContext.Content);
            contentCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(publishedContent.Object);

            var publishedUrlProvider = CreatePublishedUrlProvider(
                contentUrlProvider,
                new Mock<IMediaUrlProvider>(),
                umbracoContextAccessor);

            var linkParser = new HtmlLocalLinkParser(publishedUrlProvider);

            // Act
            var output = linkParser.EnsureInternalLinks(input);

            // Assert
            Assert.AreEqual(expected, output);
        }
    }

    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" title=\"world\">world</a>")]
    [TestCase(
        "<a type=\"document\" href=\"/{localLink:9931BDE0-AAC3-4BAB-B838-909A7B47570E}\" data-other=\"value\" title=\"world\">world</a>",
        "<a href=\"/my-test-url\" data-other=\"value\" title=\"world\">world</a>")]
    public void EnsureInternalLinks_WithoutCultureAttribute_ReplacesLinkNormally(string input, string expected)
    {
        // Arrange
        var contentUrlProvider = new Mock<IUrlProvider>();
        contentUrlProvider
            .Setup(x => x.GetUrl(
                It.IsAny<IPublishedContent>(),
                It.IsAny<UrlMode>(),
                It.IsAny<string>(),
                It.IsAny<Uri>()))
            .Returns(UrlInfo.AsUrl("/my-test-url", "Test Provider"));

        var contentType = new PublishedContentType(
            Guid.NewGuid(),
            666,
            "alias",
            PublishedItemType.Content,
            Enumerable.Empty<string>(),
            Enumerable.Empty<PublishedPropertyType>(),
            ContentVariation.Nothing);
        var publishedContent = new Mock<IPublishedContent>();
        publishedContent.Setup(x => x.Id).Returns(1234);
        publishedContent.Setup(x => x.ContentType).Returns(contentType);

        var umbracoContextAccessor = new TestUmbracoContextAccessor();
        var umbracoContextFactory = TestUmbracoContextFactory.Create(
            umbracoContextAccessor: umbracoContextAccessor);

        using (var reference = umbracoContextFactory.EnsureUmbracoContext())
        {
            var contentCache = Mock.Get(reference.UmbracoContext.Content);
            contentCache.Setup(x => x.GetById(It.IsAny<Guid>())).Returns(publishedContent.Object);

            var publishedUrlProvider = CreatePublishedUrlProvider(
                contentUrlProvider,
                new Mock<IMediaUrlProvider>(),
                umbracoContextAccessor);

            var linkParser = new HtmlLocalLinkParser(publishedUrlProvider);

            // Act
            var output = linkParser.EnsureInternalLinks(input);

            // Assert
            Assert.AreEqual(expected, output);
        }
    }
}
