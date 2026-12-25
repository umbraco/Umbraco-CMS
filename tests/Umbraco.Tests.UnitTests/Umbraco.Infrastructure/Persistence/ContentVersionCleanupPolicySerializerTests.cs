using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Persistence.Factories;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Persistence;

[TestFixture]
public class ContentVersionCleanupPolicySerializerTests
{
    [Test]
    public void Serialize_WritesOnlyTheRulesThatAreSet()
    {
        var json = ContentVersionCleanupPolicySerializer.Serialize(
            false,
            new ContentVersionRetentionRules { KeepLast = 10, KeepWithinDaily = CalendarDuration.FromDays(90) });

        Assert.That(json, Is.EqualTo("{\"preventCleanup\":false,\"keepLast\":10,\"keepWithinDaily\":\"P90D\"}"));
    }

    [Test]
    public void Deserialize_ReadsWhatSerializeWrote()
    {
        var rules = new ContentVersionRetentionRules { KeepMonthly = -1, KeepWithin = new CalendarDuration(1, 6) };

        ContentVersionRetentionRules result = ContentVersionCleanupPolicySerializer.Deserialize(
            ContentVersionCleanupPolicySerializer.Serialize(true, rules),
            1,
            out var preventCleanup);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(rules));
            Assert.That(preventCleanup, Is.True);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    public void Deserialize_NoValue_ReturnsNoRules(string? json)
    {
        ContentVersionRetentionRules result = ContentVersionCleanupPolicySerializer.Deserialize(json, 1, out var preventCleanup);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ContentVersionRetentionRules.None));
            Assert.That(preventCleanup, Is.False);
        });
    }

    [TestCase("{not json")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("{\"preventCleanup\":\"no\"}")]
    [TestCase("{\"preventCleanup\":false,\"keepLast\":\"ten\"}")]
    [TestCase("{\"preventCleanup\":false,\"keepWithin\":\"P7d\"}")]
    [TestCase("{\"preventCleanup\":false,\"preventCleanup\":true}")]
    public void Deserialize_MalformedValue_PreventsCleanup(string json)
    {
        ContentVersionRetentionRules result = ContentVersionCleanupPolicySerializer.Deserialize(json, 1, out var preventCleanup);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ContentVersionRetentionRules.None));
            Assert.That(preventCleanup, Is.True);
        });
    }
}
