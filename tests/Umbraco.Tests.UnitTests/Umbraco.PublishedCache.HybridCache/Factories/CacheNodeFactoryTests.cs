using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Infrastructure.HybridCache.Factories;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.UnitTests.TestHelpers;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.PublishedCache.HybridCache.Factories;

/// <summary>
/// Provides tests to cover the <see cref="CacheNodeFactory"/> class.
/// </summary>
[TestFixture]
public class CacheNodeFactoryTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void Culture_And_Property_Lookups_Are_Case_Insensitive(bool preview)
    {
        IContent content = CreatePublishedVariantContent();
        var factory = new CacheNodeFactory(
            TestHelper.ShortStringHelper,
            new UrlSegmentProviderCollection(() => [new DefaultUrlSegmentProvider(TestHelper.ShortStringHelper)]));

        ContentCacheNode node = factory.ToContentCacheNode(content, preview);

        ContentData data = node.Data!;
        Assert.Multiple(() =>
        {
            Assert.That(data.CultureInfos!.Keys, Is.EqualTo(new[] { "en-US" }));
            Assert.That(data.CultureInfos.ContainsKey("en-us"), Is.True);
            Assert.That(data.Properties.Keys, Is.EqualTo(new[] { "title" }));
            Assert.That(data.Properties.ContainsKey("TITLE"), Is.True);
        });
    }

    private static IContent CreatePublishedVariantContent()
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("page")
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
                .WithAlias("title")
                .WithVariations(ContentVariation.Culture)
                .WithSupportsPublishing(true)
                .Done()
            .Build();

        Content content = new ContentBuilder()
            .WithId(1234)
            .WithContentType(contentType)
            .WithCultureName("en-US", "Home")
            .Build();
        content.SetValue("title", "Home", "en-US");
        content.PublishCulture(CultureImpact.All, DateTime.UtcNow, new PropertyEditorCollection(new DataEditorCollection(() => [])));

        return content;
    }
}
