using NUnit.Framework;
using Umbraco.Cms.Infrastructure.HybridCache;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// Provides tests to cover the <see cref="ContentData"/> class.
/// </summary>
[TestFixture]
public class ContentDataTests
{
    [Test]
    public void Culture_And_Property_Lookups_Are_Case_Insensitive_When_Given_Case_Sensitive_Dictionaries()
    {
        var properties = new Dictionary<string, PropertyData[]>
        {
            ["title"] = [new PropertyData { Culture = "en-US", Segment = string.Empty, Value = "Home" }],
        };
        var cultureInfos = new Dictionary<string, CultureVariation>
        {
            ["en-US"] = new CultureVariation { Name = "Home", UrlSegment = "home", Date = DateTime.UtcNow },
        };

        var data = new ContentData("Home", null, 1, DateTime.UtcNow, -1, null, true, properties, cultureInfos);

        Assert.Multiple(() =>
        {
            Assert.That(data.CultureInfos!.Keys, Is.EqualTo(new[] { "en-US" }));
            Assert.That(data.CultureInfos.ContainsKey("en-us"), Is.True);
            Assert.That(data.Properties.Keys, Is.EqualTo(new[] { "title" }));
            Assert.That(data.Properties.ContainsKey("TITLE"), Is.True);
        });
    }

    [Test]
    public void Keeps_The_Given_Dictionaries_When_They_Are_Already_Case_Insensitive()
    {
        var properties = new Dictionary<string, PropertyData[]>(StringComparer.OrdinalIgnoreCase);
        var cultureInfos = new Dictionary<string, CultureVariation>(StringComparer.OrdinalIgnoreCase);

        var data = new ContentData("Home", null, 1, DateTime.UtcNow, -1, null, true, properties, cultureInfos);

        Assert.Multiple(() =>
        {
            Assert.That(data.Properties, Is.SameAs(properties));
            Assert.That(data.CultureInfos, Is.SameAs(cultureInfos));
        });
    }
}
