using NUnit.Framework;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_20_0_0;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Migrations;

[TestFixture]
public class MoveContentVersionCleanupPolicyToContentTypeTests
{
    [TestCase(false, 7, 90, "{\"preventCleanup\":false,\"keepWithin\":\"P7D\",\"keepWithinDaily\":\"P90D\"}")]
    [TestCase(true, null, null, "{\"preventCleanup\":true}")]
    [TestCase(false, null, 30, "{\"preventCleanup\":false,\"keepWithinDaily\":\"P30D\"}")]
    [TestCase(false, -1, 0, "{\"preventCleanup\":false,\"keepWithinDaily\":\"P0D\"}")]
    public void ToJson_MapsTheLegacyColumnsToRules(bool preventCleanup, int? keepAll, int? keepLatest, string expected)
    {
        var row = new LegacyContentVersionCleanupPolicyDto
        {
            ContentTypeId = 1,
            PreventCleanup = preventCleanup,
            KeepAllVersionsNewerThanDays = keepAll,
            KeepLatestVersionPerDayForDays = keepLatest,
        };

        Assert.That(MoveContentVersionCleanupPolicyToContentType.ToJson(row), Is.EqualTo(expected));
    }
}
