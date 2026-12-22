using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentTypeEditing;
using ContentTypeSettings = Umbraco.Cms.Core.Configuration.Models.ContentTypeVersionCleanupPolicySettings;
using GlobalSettings = Umbraco.Cms.Core.Configuration.Models.ContentVersionCleanupPolicySettings;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Models;

[TestFixture]
public class ContentVersionRetentionRulesTests
{
    [Test]
    public void InheritFrom_UsesOwnValueWhenSetAndFallbackOtherwise()
    {
        var fallback = new ContentVersionRetentionRules { KeepLast = 5, KeepWithin = CalendarDuration.FromDays(7), KeepWithinDaily = CalendarDuration.FromDays(90) };
        var own = new ContentVersionRetentionRules { KeepLast = 0, KeepWithinDaily = CalendarDuration.FromDays(30), KeepMonthly = 12 };

        ContentVersionRetentionRules resolved = own.InheritFrom(fallback);

        Assert.That(resolved, Is.EqualTo(new ContentVersionRetentionRules
        {
            KeepLast = 0,
            KeepMonthly = 12,
            KeepWithin = CalendarDuration.FromDays(7),
            KeepWithinDaily = CalendarDuration.FromDays(30),
        }));
    }

    [Test]
    public void GlobalSettings_Defaults_KeepSevenDaysAndDailyForNinetyDays()
        => Assert.That(new GlobalSettings().GetRetentionRules(), Is.EqualTo(new ContentVersionRetentionRules
        {
            KeepLast = 0,
            KeepHourly = 0,
            KeepDaily = 0,
            KeepWeekly = 0,
            KeepMonthly = 0,
            KeepYearly = 0,
            KeepWithin = CalendarDuration.FromDays(7),
            KeepWithinDaily = CalendarDuration.FromDays(90),
        }));

#pragma warning disable CS0618 // Type or member is obsolete
    [Test]
    public void GlobalSettings_LegacyDays_ApplyOnlyWhenTheNewSettingIsUnset()
    {
        var legacyOnly = new GlobalSettings { KeepAllVersionsNewerThanDays = 3, KeepLatestVersionPerDayForDays = 30 };
        var both = new GlobalSettings { KeepAllVersionsNewerThanDays = 3, KeepWithin = new CalendarDuration(months: 1) };

        Assert.Multiple(() =>
        {
            Assert.That(legacyOnly.GetRetentionRules().KeepWithin, Is.EqualTo(CalendarDuration.FromDays(3)));
            Assert.That(legacyOnly.GetRetentionRules().KeepWithinDaily, Is.EqualTo(CalendarDuration.FromDays(30)));
            Assert.That(both.GetRetentionRules().KeepWithin, Is.EqualTo(new CalendarDuration(months: 1)));
        });
    }

    [Test]
    public void HistoryCleanup_LegacyDays_ReadAndWriteTheMatchingRules()
    {
        var historyCleanup = new HistoryCleanup { KeepAllVersionsNewerThanDays = 10, KeepLatestVersionPerDayForDays = 60 };

        Assert.Multiple(() =>
        {
            Assert.That(historyCleanup.Rules.KeepWithin, Is.EqualTo(CalendarDuration.FromDays(10)));
            Assert.That(historyCleanup.Rules.KeepWithinDaily, Is.EqualTo(CalendarDuration.FromDays(60)));

            historyCleanup.Rules = historyCleanup.Rules with { KeepWithin = new CalendarDuration(months: 1) };
            Assert.That(historyCleanup.KeepAllVersionsNewerThanDays, Is.Null, "A duration that is not whole days has no legacy value.");
        });
    }

    [Test]
    public void HistoryCleanup_ChangingRules_MarksItDirty()
    {
        var historyCleanup = new HistoryCleanup();
        historyCleanup.ResetDirtyProperties();

        historyCleanup.Rules = historyCleanup.Rules with { KeepLast = 3 };

        Assert.That(historyCleanup.IsPropertyDirty(nameof(HistoryCleanup.Rules)), Is.True);
    }

    [Test]
    public void HistoryCleanup_AssigningNullRules_ResetsToNoRules()
    {
        var historyCleanup = new HistoryCleanup { Rules = null! };

        Assert.Multiple(() =>
        {
            Assert.That(historyCleanup.Rules, Is.EqualTo(ContentVersionRetentionRules.None));
            Assert.That(historyCleanup.KeepAllVersionsNewerThanDays, Is.Null);
            Assert.That(() => historyCleanup.KeepLatestVersionPerDayForDays = 5, Throws.Nothing);
        });
    }

    [Test]
    public void PolicySettings_AssigningNullRules_ResetsToNoRules()
    {
        var settings = new ContentVersionCleanupPolicySettings { Rules = null! };

        Assert.Multiple(() =>
        {
            Assert.That(settings.Rules, Is.EqualTo(ContentVersionRetentionRules.None));
            Assert.That(settings.KeepAllVersionsNewerThanDays, Is.Null);
            Assert.That(() => settings.KeepLatestVersionPerDayForDays = 5, Throws.Nothing);
        });
    }

    [Test]
    public void ContentTypeCleanup_GetRetentionRules_PrefersRulesOverLegacyDays()
    {
        var cleanup = new ContentTypeCleanup
        {
            KeepAllVersionsNewerThanDays = 3,
            KeepLatestVersionPerDayForDays = 30,
            Rules = new ContentVersionRetentionRules
            {
                KeepWithin = new CalendarDuration(months: 1),
                KeepWithinDaily = new CalendarDuration(months: 6),
            },
        };

        ContentVersionRetentionRules rules = cleanup.GetRetentionRules();

        Assert.Multiple(() =>
        {
            Assert.That(rules.KeepWithin, Is.EqualTo(new CalendarDuration(months: 1)));
            Assert.That(rules.KeepWithinDaily, Is.EqualTo(new CalendarDuration(months: 6)));
        });
    }

    [Test]
    public void ContentTypeCleanup_GetRetentionRules_UsesLegacyDaysWhenRulesAreUnset()
    {
        var cleanup = new ContentTypeCleanup { KeepAllVersionsNewerThanDays = 3, KeepLatestVersionPerDayForDays = 30 };

        ContentVersionRetentionRules rules = cleanup.GetRetentionRules();

        Assert.Multiple(() =>
        {
            Assert.That(rules.KeepWithin, Is.EqualTo(CalendarDuration.FromDays(3)));
            Assert.That(rules.KeepWithinDaily, Is.EqualTo(CalendarDuration.FromDays(30)));
        });
    }

    [Test]
    public void HistoryCleanup_NegativeLegacyDays_UseTheGlobalSettings()
    {
        var historyCleanup = new HistoryCleanup
        {
            Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(3), KeepWithinDaily = CalendarDuration.FromDays(30) },
        };

        historyCleanup.KeepAllVersionsNewerThanDays = -1;
        historyCleanup.KeepLatestVersionPerDayForDays = -5;

        Assert.Multiple(() =>
        {
            Assert.That(historyCleanup.Rules.KeepWithin, Is.Null);
            Assert.That(historyCleanup.Rules.KeepWithinDaily, Is.Null);
        });
    }

    [Test]
    public void PolicySettings_NegativeLegacyDays_UseTheGlobalSettings()
    {
        var settings = new ContentVersionCleanupPolicySettings
        {
            Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(3), KeepWithinDaily = CalendarDuration.FromDays(30) },
        };

        settings.KeepAllVersionsNewerThanDays = -1;
        settings.KeepLatestVersionPerDayForDays = -5;

        Assert.Multiple(() =>
        {
            Assert.That(settings.Rules.KeepWithin, Is.Null);
            Assert.That(settings.Rules.KeepWithinDaily, Is.Null);
        });
    }

    [Test]
    public void ContentTypeCleanup_GetRetentionRules_NegativeLegacyDays_UseTheGlobalSettings()
    {
        var cleanup = new ContentTypeCleanup { KeepAllVersionsNewerThanDays = -1, KeepLatestVersionPerDayForDays = -5 };

        ContentVersionRetentionRules rules = cleanup.GetRetentionRules();

        Assert.Multiple(() =>
        {
            Assert.That(rules.KeepWithin, Is.Null);
            Assert.That(rules.KeepWithinDaily, Is.Null);
        });
    }
#pragma warning restore CS0618 // Type or member is obsolete

    [Test]
    public void ContentTypeCleanup_AssigningNullRules_ResetsToNoRules()
    {
        var cleanup = new ContentTypeCleanup { Rules = null! };

        Assert.Multiple(() =>
        {
            Assert.That(cleanup.Rules, Is.EqualTo(ContentVersionRetentionRules.None));
            Assert.That(() => cleanup.GetRetentionRules(), Throws.Nothing);
        });
    }

    [Test]
    public void ContentTypeSettings_OverrideWith_OverwritesSetValuesAndKeepsTheRest()
    {
        var settings = new ContentTypeSettings
        {
            PreventCleanup = true,
            KeepLast = 5,
            KeepDaily = 7,
            KeepWithin = CalendarDuration.FromDays(7),
            KeepWithinWeekly = new CalendarDuration(months: 2),
        };

        settings.OverrideWith(null, new ContentVersionRetentionRules { KeepLast = 10, KeepWithin = new CalendarDuration(months: 1) });

        Assert.Multiple(() =>
        {
            Assert.That(settings.PreventCleanup, Is.True, "A null value keeps the existing one.");
            Assert.That(settings.KeepLast, Is.EqualTo(10));
            Assert.That(settings.KeepWithin, Is.EqualTo(new CalendarDuration(months: 1)));
            Assert.That(settings.KeepDaily, Is.EqualTo(7));
            Assert.That(settings.KeepWithinWeekly, Is.EqualTo(new CalendarDuration(months: 2)));
        });

        settings.OverrideWith(false, ContentVersionRetentionRules.None);

        Assert.That(settings.PreventCleanup, Is.False);
        Assert.That(settings.GetRetentionRules(), Is.EqualTo(new ContentVersionRetentionRules
        {
            KeepLast = 10,
            KeepDaily = 7,
            KeepWithin = new CalendarDuration(months: 1),
            KeepWithinWeekly = new CalendarDuration(months: 2),
        }));
    }
}
