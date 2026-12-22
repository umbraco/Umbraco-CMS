using System.Globalization;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class ContentVersionRetentionEvaluatorTests
{
    private static readonly DateTime Now = Utc("2026-06-01T00:00");

    [Test]
    public void KeepLast_KeepsTheNewestVersions()
        => AssertKept(
            new ContentVersionRetentionRules { KeepLast = 3 },
            [V(1, "2026-01-01T00:00"), V(2, "2026-01-02T00:00"), V(3, "2026-01-03T00:00"), V(4, "2026-01-04T00:00"), V(5, "2026-01-05T00:00")],
            5, 4, 3);

    [Test]
    public void CountRule_WithPeriodsLeft_AlsoKeepsTheOldestVersion()
        => AssertKept(
            new ContentVersionRetentionRules { KeepDaily = 5 },
            [V(1, "2026-01-01T08:00"), V(2, "2026-01-01T09:00"), V(3, "2026-01-02T09:00"), V(4, "2026-01-03T09:00")],
            4, 3, 2, 1);

    [Test]
    public void KeepDaily_KeepsTheNewestVersionOfEachOfTheLastDays()
        => AssertKept(
            new ContentVersionRetentionRules { KeepDaily = 2 },
            [V(1, "2026-01-01T08:00"), V(2, "2026-01-01T09:00"), V(3, "2026-01-02T08:00"), V(4, "2026-01-02T09:00"), V(5, "2026-01-03T08:00"), V(6, "2026-01-03T09:00")],
            6, 4);

    [Test]
    public void KeepWeekly_UsesIsoWeeks()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWeekly = -1 },
            // 2026-12-30, 2026-12-31 and 2027-01-01 are all in ISO week 2026-W53; 2027-01-04 is 2027-W01.
            // Calendar-year keys would split 2027-01-01 from the 2026 dates and keep 2026-12-31 too.
            [V(1, "2026-12-31T12:00"), V(2, "2027-01-01T12:00"), V(3, "2027-01-04T12:00"), V(4, "2026-12-30T12:00")],
            3, 2, 4);

    [Test]
    public void UnlimitedCount_KeepsTheNewestVersionOfEveryPeriod()
        => AssertKept(
            new ContentVersionRetentionRules { KeepMonthly = -1 },
            [V(1, "2025-01-10T00:00"), V(2, "2025-01-20T00:00"), V(3, "2025-03-10T00:00"), V(4, "2025-03-20T00:00")],
            4, 2, 1);

    [Test]
    public void KeepWithin_CountsBackFromAsAtDate()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(7) },
            // Counted back from the newest version instead, 2026-05-21 would be within 7 days as well.
            [V(1, "2026-05-21T00:00"), V(2, "2026-05-26T00:00"), V(3, "2026-05-27T00:00")],
            3, 2);

    [Test]
    public void KeepWithin_NewestVersionOlderThanTheWindow_KeepsNoVersion()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(7), KeepWithinDaily = CalendarDuration.FromDays(7) },
            [V(1, "2020-01-20T00:00"), V(2, "2020-01-25T00:00"), V(3, "2020-01-31T00:00")]);

    [Test]
    public void KeepWithin_KeepsVersionsDatedAfterAsAtDate()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(7) },
            [V(1, "2026-05-20T00:00"), V(2, "2026-05-30T00:00"), V(3, "2030-01-01T00:00")],
            3, 2);

    [Test]
    public void KeepWithin_VersionExactlyAtTheCutoff_IsNotKept()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(7) },
            [V(1, "2026-05-25T00:00"), V(2, "2026-05-31T00:00")],
            2);

    [Test]
    public void KeepWithin_CountsHoursBackFromAsAtDate()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWithin = new CalendarDuration(hours: 6) },
            [V(1, "2026-05-31T17:00"), V(2, "2026-05-31T19:00"), V(3, "2026-05-31T22:00")],
            3, 2);

    [Test]
    public void KeepWithinDaily_KeepsTheNewestVersionPerDayInsideTheWindowOnly()
        => AssertKept(
            new ContentVersionRetentionRules { KeepWithinDaily = CalendarDuration.FromDays(2) },
            [V(1, "2026-05-01T00:00"), V(2, "2026-05-30T08:00"), V(3, "2026-05-30T09:00"), V(4, "2026-05-31T08:00"), V(5, "2026-05-31T09:00")],
            5, 3);

    [Test]
    public void CurrentAndPublishedVersions_AreKeptAndFillTheirPeriod()
        => AssertKept(
            new ContentVersionRetentionRules { KeepDaily = 1 },
            [V(1, "2026-05-31T08:00"), V(2, "2026-05-31T09:00", published: true), V(3, "2026-05-31T10:00", current: true)],
            3, 2);

    [Test]
    public void PinnedVersions_AreKeptAndCountLikeOtherVersions()
        => AssertKept(
            new ContentVersionRetentionRules { KeepDaily = 1 },
            [V(1, "2026-05-30T09:00"), V(2, "2026-05-31T08:00"), V(3, "2026-05-31T09:00", pinned: true)],
            3);

    [Test]
    public void NoRules_KeepsOnlyProtectedVersions()
        => AssertKept(
            ContentVersionRetentionRules.None,
            [V(1, "2026-05-01T00:00"), V(2, "2026-05-02T00:00", pinned: true), V(3, "2026-05-03T00:00", published: true), V(4, "2026-05-04T00:00", current: true)],
            4, 3, 2);

    [Test]
    public void Rules_CombineAsAUnion()
        => AssertKept(
            new ContentVersionRetentionRules { KeepLast = 1, KeepYearly = 2 },
            [V(1, "2024-03-01T00:00"), V(2, "2024-06-01T00:00"), V(3, "2025-03-01T00:00"), V(4, "2025-06-01T00:00")],
            4, 2);

    [Test]
    public void VersionsWithTheSameDate_AreOrderedByVersionId()
        => AssertKept(
            new ContentVersionRetentionRules { KeepLast = 1 },
            [V(7, "2026-05-31T09:00"), V(8, "2026-05-31T09:00")],
            8);

    [Test]
    public void ZeroDurationsAndCounts_AreOff()
        => AssertKept(
            new ContentVersionRetentionRules { KeepLast = 0, KeepWithin = CalendarDuration.FromDays(0), KeepDaily = -5 },
            [V(1, "2026-05-30T00:00"), V(2, "2026-05-31T00:00")]);

    private static void AssertKept(ContentVersionRetentionRules rules, ContentVersionMeta[] versions, params int[] expectedKept)
    {
        IReadOnlySet<int> kept = ContentVersionRetentionEvaluator.GetVersionIdsToKeep(versions, rules, Now);

        Assert.That(kept, Is.EquivalentTo(expectedKept));
    }

    private static ContentVersionMeta V(int versionId, string date, bool current = false, bool published = false, bool pinned = false)
        => new(versionId, contentId: 1, contentTypeId: 1, userId: -1, Utc(date), published, current, pinned, string.Empty);

    private static DateTime Utc(string value)
        => DateTime.SpecifyKind(DateTime.ParseExact(value, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture), DateTimeKind.Utc);
}
