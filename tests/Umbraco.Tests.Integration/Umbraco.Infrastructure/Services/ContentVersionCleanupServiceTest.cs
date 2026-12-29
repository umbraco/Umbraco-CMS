using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Attributes;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal class ContentVersionCleanupServiceTest : UmbracoIntegrationTest
{
    public ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    public IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    public IContentService ContentService => GetRequiredService<IContentService>();

    public IContentVersionService ContentVersionService => GetRequiredService<IContentVersionService>();

    /// <remarks>
    ///     This is covered by the unit tests, but nice to know it deletes on infra.
    /// </remarks>
    [Test]
    public async Task PerformContentVersionCleanup_WithNoKeepPeriods_DeletesEverythingExceptActive()
    {
        // For reference, Our currently has
        // 5000 Documents
        // With 200K Versions
        // With 11M Property data

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentTypeA =
            ContentTypeBuilder.CreateSimpleContentType("contentTypeA", "contentTypeA", defaultTemplateId: template.Id);

        // Kill all historic
        contentTypeA.HistoryCleanup.PreventCleanup = false;
        contentTypeA.HistoryCleanup.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };

        await ContentTypeService.CreateAsync(contentTypeA, Constants.Security.SuperUserKey);

        var content = ContentBuilder.CreateSimpleContent(contentTypeA);
        ContentService.Save(content);
        ContentService.Publish(content, []);

        for (var i = 0; i < 10; i++)
        {
            ContentService.Publish(content, []);
        }

        var before = GetReport();

        Debug.Assert(before.ContentVersions == 12, "Expected 12 content versions (10 historic + current draft + current published).");
        Debug.Assert(before.PropertyData == 12 * 3, "Expected property data count to be 36 (12 versions * 3 props).");

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, after.ContentVersions); // current draft, current published
            Assert.AreEqual(2, after.DocumentVersions);
            Assert.AreEqual(6, after.PropertyData); // CreateSimpleContentType = 3 props
        });
    }

    [Test]
    public async Task PerformContentVersionCleanup_WithKeepWithin_RetainsVersionsWithinTheWindow()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType =
            ContentTypeBuilder.CreateSimpleContentType("contentTypeA", "contentTypeA", defaultTemplateId: template.Id);

        contentType.HistoryCleanup.PreventCleanup = false;
        contentType.HistoryCleanup.Rules = new ContentVersionRetentionRules
        {
            KeepWithin = CalendarDuration.FromDays(7),
            KeepWithinDaily = CalendarDuration.FromDays(0),
        };

        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = ContentBuilder.CreateSimpleContent(contentType);
        ContentService.Save(content);
        ContentService.Publish(content, []);

        for (var i = 0; i < 5; i++)
        {
            ContentService.Publish(content, []);
        }

        // Total: 7 versions (1 initial save + 6 publishes). Current draft + current published = 2 active.
        // 5 historic versions.
        var before = GetReport();
        Assert.AreEqual(7, before.ContentVersions);

        // Backdate 3 of the historic versions to 10 days ago, outside the 7-day window.
        await using (var scope = ScopeProvider.CreateScope(autoComplete: true))
        {
            var db = ScopeAccessor.AmbientScope!.Database;
            var syntax = db.SqlContext.SqlSyntax;

            var umbracoContentVersion = syntax.GetQuotedTableName("umbracoContentVersion");
            var versionDate = syntax.GetQuotedColumnName("versionDate");
            db.Execute(
                $"UPDATE {umbracoContentVersion} SET {versionDate} = @0 WHERE id IN (1, 2, 3)",
                DateTime.UtcNow.AddDays(-10));
        }

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        var after = GetReport();

        Assert.Multiple(() =>
        {
            // The 3 backdated historic versions are deleted. The 2 recent historic versions and the current draft and
            // published versions are within the 7-day window: 4 remain.
            Assert.AreEqual(4, after.ContentVersions);
            Assert.AreEqual(4, after.DocumentVersions);
        });
    }

    [Test]
    public async Task PerformContentVersionCleanup_WithKeepWithinDaily_RetainsOnlyTheNewestVersionOfEachDay()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType =
            ContentTypeBuilder.CreateSimpleContentType("contentTypeA", "contentTypeA", defaultTemplateId: template.Id);

        contentType.HistoryCleanup.PreventCleanup = false;
        contentType.HistoryCleanup.Rules = new ContentVersionRetentionRules
        {
            KeepWithin = CalendarDuration.FromDays(0),
            KeepWithinDaily = CalendarDuration.FromDays(90),
        };

        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = ContentBuilder.CreateSimpleContent(contentType);
        ContentService.Save(content);
        ContentService.Publish(content, []);

        // Create 6 more publishes (total 8 versions = 1 save + 7 publishes)
        for (var i = 0; i < 6; i++)
        {
            ContentService.Publish(content, []);
        }

        var before = GetReport();
        Assert.AreEqual(8, before.ContentVersions);

        // Version 1 is dated outside the 90-day window, so the rule that keeps an item's oldest version does not apply to it.
        // The rest fall in 3 days, all within 90 days of the cleanup date:
        // Version 1 (120 days ago)
        // Day 1 (10 days ago): versions 2, 3
        // Day 2 (5 days ago): versions 4, 5
        // Day 3 (today): version 6 is historic, 7 is the current published version and 8 the current draft
        await using (var scope = ScopeProvider.CreateScope(autoComplete: true))
        {
            var db = ScopeAccessor.AmbientScope!.Database;
            var syntax = db.SqlContext.SqlSyntax;
            var umbracoContentVersion = syntax.GetQuotedTableName("umbracoContentVersion");
            var versionDate = syntax.GetQuotedColumnName("versionDate");
            db.Execute($"UPDATE {umbracoContentVersion} SET {versionDate} = @0 WHERE id = 1", DateTime.UtcNow.AddDays(-120));
            db.Execute($"UPDATE {umbracoContentVersion} SET {versionDate} = @0 WHERE id IN (2, 3)", DateTime.UtcNow.AddDays(-10));
            db.Execute($"UPDATE {umbracoContentVersion} SET {versionDate} = @0 WHERE id IN (4, 5)", DateTime.UtcNow.AddDays(-5));
        }

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        var after = GetReport();

        Assert.Multiple(() =>
        {
            // The current draft counts as today's newest version, so historic version 6 is not kept.
            // Kept: version 8 (current draft, today's newest), 7 (published), 5 (day 2 newest) and 3 (day 1 newest)
            // Deleted: versions 1 (outside the window), 2, 4 and 6
            CollectionAssert.AreEqual(new[] { 3, 5, 7, 8 }, GetVersionIds());
            Assert.AreEqual(4, after.DocumentVersions);
        });
    }

    [Test]
    public async Task PerformContentVersionCleanup_WithContentTypeOverride_RespectsPreventCleanup()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentTypeA =
            ContentTypeBuilder.CreateSimpleContentType("contentTypeA", "contentTypeA", defaultTemplateId: template.Id);
        contentTypeA.HistoryCleanup.PreventCleanup = false;
        contentTypeA.HistoryCleanup.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };
        await ContentTypeService.CreateAsync(contentTypeA, Constants.Security.SuperUserKey);

        var contentTypeB =
            ContentTypeBuilder.CreateSimpleContentType("contentTypeB", "contentTypeB", defaultTemplateId: template.Id);

        // Set preventCleanup directly on the content type — this creates the override policy row automatically.
        contentTypeB.HistoryCleanup.PreventCleanup = true;
        contentTypeB.HistoryCleanup.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };
        await ContentTypeService.CreateAsync(contentTypeB, Constants.Security.SuperUserKey);

        var contentA = ContentBuilder.CreateSimpleContent(contentTypeA);
        ContentService.Save(contentA);
        ContentService.Publish(contentA, []);
        ContentService.Publish(contentA, []);

        var contentB = ContentBuilder.CreateSimpleContent(contentTypeB);
        ContentService.Save(contentB);
        ContentService.Publish(contentB, []);
        ContentService.Publish(contentB, []);

        var before = GetReport();
        Assert.Greater(before.ContentVersions, 4);

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        // Verify contentTypeB versions were preserved by checking the DB directly
        await using (var scope = ScopeProvider.CreateScope(autoComplete: true))
        {
            var db = ScopeAccessor.AmbientScope!.Database;
            var syntax = db.SqlContext.SqlSyntax;

            var umbracoContentVersion = syntax.GetQuotedTableName("umbracoContentVersion");
            var umbracoContent = syntax.GetQuotedTableName("umbracoContent");
            var nodeId = syntax.GetQuotedColumnName("nodeId");
            var contentTypeId = syntax.GetQuotedColumnName("contentTypeId");
            var contentAVersions = db.Single<int>(
                $"SELECT count(1) FROM {umbracoContentVersion} cv INNER JOIN {umbracoContent} c ON cv.{nodeId} = c.{nodeId} WHERE c.{contentTypeId} = @0",
                contentTypeA.Id);
            var contentBVersions = db.Single<int>(
                $"SELECT count(1) FROM {umbracoContentVersion} cv INNER JOIN {umbracoContent} c ON cv.{nodeId} = c.{nodeId} WHERE c.{contentTypeId} = @0",
                contentTypeB.Id);

            Assert.Multiple(() =>
            {
                // ContentTypeA: only active versions remain (current draft + current published = 2)
                Assert.AreEqual(2, contentAVersions);
                // ContentTypeB: all versions preserved (preventCleanup override)
                Assert.Greater(contentBVersions, 2);
            });
        }
    }

    [Test]
    public async Task PerformContentVersionCleanup_MultipleCalls_IsIdempotent()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType =
            ContentTypeBuilder.CreateSimpleContentType("contentTypeA", "contentTypeA", defaultTemplateId: template.Id);
        contentType.HistoryCleanup.PreventCleanup = false;
        contentType.HistoryCleanup.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = ContentBuilder.CreateSimpleContent(contentType);
        ContentService.Save(content);
        ContentService.Publish(content, []);

        for (var i = 0; i < 5; i++)
        {
            ContentService.Publish(content, []);
        }

        // First cleanup run
        var firstResult = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));
        Assert.Greater(firstResult.Count, 0, "First run should delete some versions");

        var afterFirst = GetReport();

        // Second cleanup run — should have nothing to do
        var secondResult = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));
        Assert.AreEqual(0, secondResult.Count, "Second run should delete nothing");

        var afterSecond = GetReport();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(afterFirst.ContentVersions, afterSecond.ContentVersions);
            Assert.AreEqual(afterFirst.DocumentVersions, afterSecond.DocumentVersions);
            Assert.AreEqual(afterFirst.PropertyData, afterSecond.PropertyData);
        });
    }

    public static void ConfigureLowMaxVersionsPerRun(IUmbracoBuilder builder)
    {
        builder.Services.Configure<ContentSettings>(settings =>
            settings.ContentVersionCleanupPolicy.MaxVersionsToDeletePerRun = 3);
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureLowMaxVersionsPerRun))]
    public async Task PerformContentVersionCleanup_WithMaxVersionsPerRunCap_StopsAfterTheItemThatReachesTheCap()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType("contentTypeA", "contentTypeA", defaultTemplateId: template.Id);
        contentType.HistoryCleanup.PreventCleanup = false;
        contentType.HistoryCleanup.Rules = new ContentVersionRetentionRules
        {
            KeepWithin = CalendarDuration.FromDays(0),
            KeepWithinDaily = CalendarDuration.FromDays(0),
        };
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        for (var i = 0; i < 5; i++)
        {
            CreateContentWithHistoricVersions(contentType, 2);
        }

        // 5 items with 4 versions each: 2 historic + current draft + current published.
        var before = GetReport();
        Assert.AreEqual(20, before.ContentVersions);

        // A run never splits an item's versions, and stops after the item that reaches MaxVersionsToDeletePerRun = 3:
        // the first item brings the count to 2, the second to 4.
        var firstResult = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));
        Assert.AreEqual(4, firstResult.Count, "First run should stop after the second item, which reaches the cap");

        var afterFirst = GetReport();
        Assert.AreEqual(16, afterFirst.ContentVersions);

        // Second run: continues with the third and fourth items.
        var secondResult = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));
        Assert.AreEqual(4, secondResult.Count, "Second run should delete the historic versions of the next 2 items");

        var afterSecond = GetReport();
        Assert.AreEqual(12, afterSecond.ContentVersions);

        // Third run: only the fifth item is left, so fewer than the cap are deleted.
        var thirdResult = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));
        Assert.AreEqual(2, thirdResult.Count, "Third run should delete the remaining 2");

        var afterThird = GetReport();
        Assert.AreEqual(10, afterThird.ContentVersions); // Only the current draft + current published of each item remain.
    }

    public static void ConfigureSmallCapWithShortGlobalRetention(IUmbracoBuilder builder)
    {
        builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.MaxVersionsToDeletePerRun = 5;
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(1);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureSmallCapWithShortGlobalRetention))]
    public Task PerformContentVersionCleanup_VersionsOfContentTypesPreventingCleanup_DoNotBlockCleanupOfOtherVersions()
        => AssertKeptVersionsDoNotBlockCleanup(
            keptPolicy: policy =>
            {
                policy.PreventCleanup = true;
                policy.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };
            },
            cleanablePolicy: policy =>
                policy.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) });

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureSmallCapWithShortGlobalRetention))]
    public Task PerformContentVersionCleanup_VersionsKeptByLongerContentTypeRetention_DoNotBlockCleanupOfOtherVersions()
        => AssertKeptVersionsDoNotBlockCleanup(
            keptPolicy: policy =>
                policy.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(30), KeepWithinDaily = CalendarDuration.FromDays(0) },
            cleanablePolicy: _ => { });

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureSmallCapWithShortGlobalRetention))]
    public Task PerformContentVersionCleanup_ContentTypeRetentionEqualToGlobalRetention_AppliesTheSameRetention()
        => AssertKeptVersionsDoNotBlockCleanup(
            keptPolicy: policy => policy.PreventCleanup = true,
            cleanablePolicy: policy =>
                policy.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(1), KeepWithinDaily = CalendarDuration.FromDays(0) });

    public static void ConfigureKeepLastTwo(IUmbracoBuilder builder)
        => builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepLast = 2;
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureKeepLastTwo))]
    public async Task PerformContentVersionCleanup_KeepLast_CountsTheCurrentAndPublishedVersions()
    {
        IContentType contentType = await CreateContentType("keepLast");
        var contentId = CreateContentWithHistoricVersions(contentType, 4);
        SetVersionDatesNewestFirst(contentId, DateTime.UtcNow.AddDays(-30), TimeSpan.FromDays(1));

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.AreEqual(2, CountVersions(contentType.Id), "The current draft and published version fill KeepLast = 2.");
    }

    public static void ConfigureKeepWithinSevenDays(IUmbracoBuilder builder)
        => builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(7);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureKeepWithinSevenDays))]
    public async Task PerformContentVersionCleanup_KeepWithin_CountsBackFromTheCleanupDate()
    {
        IContentType contentType = await CreateContentType("keepWithin");
        var contentId = CreateContentWithHistoricVersions(contentType, 4);

        // Six versions, 2 to 12 days old: three are within 7 days of the cleanup date, four within 7 days of the newest version.
        SetVersionDatesNewestFirst(contentId, DateTime.UtcNow.AddDays(-2), TimeSpan.FromDays(2));

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.AreEqual(3, CountVersions(contentType.Id));
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureKeepWithinSevenDays))]
    public async Task PerformContentVersionCleanup_NewestVersionOlderThanKeepWithin_KeepsOnlyProtectedVersions()
    {
        IContentType contentType = await CreateContentType("keepWithinOld");
        var contentId = CreateContentWithHistoricVersions(contentType, 4);
        SetVersionDatesNewestFirst(contentId, DateTime.UtcNow.AddYears(-1), TimeSpan.FromDays(2));

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.AreEqual(2, CountVersions(contentType.Id), "Only the current draft and published versions should remain.");
    }

    public static void ConfigureNoRetentionAndSmallCap(IUmbracoBuilder builder)
        => builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.MaxVersionsToDeletePerRun = 3;
        });

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureNoRetentionAndSmallCap))]
    public async Task PerformContentVersionCleanup_WithCap_ContinuesWithTheNextItemOnTheNextRun()
    {
        IContentType contentType = await CreateContentType("resume");
        int[] contentIds = [CreateContentWithHistoricVersions(contentType, 3), CreateContentWithHistoricVersions(contentType, 3), CreateContentWithHistoricVersions(contentType, 3)];

        // The later the item, the older its versions, so a run that went by version date would start with the last item.
        for (var i = 0; i < contentIds.Length; i++)
        {
            BackdateVersions(contentIds[i], DateTime.UtcNow.AddDays(-10 * (i + 1)));
        }

        var first = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);
        var second = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);
        var third = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(new[] { contentIds[0] }, first.Select(x => x.ContentId).Distinct().ToArray());
            Assert.AreEqual(new[] { contentIds[1] }, second.Select(x => x.ContentId).Distinct().ToArray());
            Assert.AreEqual(new[] { contentIds[2] }, third.Select(x => x.ContentId).Distinct().ToArray());
            Assert.AreEqual(6, CountVersions(contentType.Id), "Each item keeps only its current draft and published version.");
        });
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureNoRetentionAndSmallCap))]
    public async Task PerformContentVersionCleanup_WithStoredCursorPastTheLastItem_WrapsAroundWithinTheSameRun()
    {
        IContentType contentType = await CreateContentType("wrapAround");
        var contentId = CreateContentWithHistoricVersions(contentType, 2);
        BackdateVersions(contentId, DateTime.UtcNow.AddDays(-10));

        GetRequiredService<IKeyValueService>().SetValue("Umbraco.Core.ContentVersionCleanup.Document.LastContentId", (contentId + 1000).ToString());

        var deleted = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, deleted.Count, "The run should wrap around to the first item instead of deleting nothing.");
            Assert.AreEqual(2, CountVersions(contentType.Id));
        });
    }

    public static void ConfigureKeepLastThreeInCode(IUmbracoBuilder builder)
    {
        builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });
        builder.Services.Configure<ContentTypeVersionCleanupPolicySettings>("namedOptions", settings =>
        {
            settings.KeepLast = 3;
            settings.KeepLastLocked = true;
        });
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureKeepLastThreeInCode))]
    public async Task PerformContentVersionCleanup_RuleLockedInCode_ReplacesTheBackofficeValue()
    {
        IContentType contentType = await CreateContentType("namedOptions");
        contentType.HistoryCleanup = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepLast = 10 } };
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);
        var contentId = CreateContentWithHistoricVersions(contentType, 4);
        BackdateVersions(contentId, DateTime.UtcNow.AddDays(-10));

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.AreEqual(3, CountVersions(contentType.Id), "Code locks KeepLast = 3 over the backoffice value of 10, out of 6 versions.");
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureNoRetention))]
    public async Task PerformIncrementalContentVersionCleanup_OnlyCleansUpChangedItemsOfTypesWithHourlyRules()
    {
        DateTime now = DateTime.UtcNow;
        IContentType hourlyType = await CreateContentType("hourly");
        hourlyType.HistoryCleanup = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepWithin = new CalendarDuration(hours: 6), KeepHourly = 1 } };
        await ContentTypeService.UpdateAsync(hourlyType, Constants.Security.SuperUserKey);
        IContentType dailyType = await CreateContentType("daily");

        // Six versions each: the current draft and published version, then four historic versions.
        var changed = CreateContentWithHistoricVersions(hourlyType, 4);
        SetVersionDatesNewestFirst(changed, now.AddMinutes(-10), TimeSpan.FromDays(1));
        var leftTheWindow = CreateContentWithHistoricVersions(hourlyType, 4);
        SetVersionDatesNewestFirst(leftTheWindow, now.AddHours(-6).AddMinutes(-10), TimeSpan.FromDays(1));
        var unchanged = CreateContentWithHistoricVersions(hourlyType, 4);
        SetVersionDatesNewestFirst(unchanged, now.AddHours(-3), TimeSpan.FromDays(1));
        var otherType = CreateContentWithHistoricVersions(dailyType, 4);
        SetVersionDatesNewestFirst(otherType, now.AddMinutes(-10), TimeSpan.FromDays(1));

        var deleted = ContentVersionService.PerformIncrementalContentVersionCleanup(now.AddHours(-1), now);

        Assert.That(deleted.GroupBy(x => x.ContentId).ToDictionary(x => x.Key, x => x.Count()), Is.EquivalentTo(new Dictionary<int, int> { [changed] = 4, [leftTheWindow] = 4 }));

        ContentVersionService.PerformContentVersionCleanup(now);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(6, CountVersions(hourlyType.Id), "The full cleanup also cleans up the unchanged item.");
            Assert.AreEqual(2, CountVersions(dailyType.Id), "The full cleanup also cleans up the type without hourly rules.");
        });
    }

    public static void ConfigureNoRetention(IUmbracoBuilder builder)
        => builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });

    public static void ConfigureApplyOnlyPolicy(IUmbracoBuilder builder)
        => builder.Services.AddUnique<IContentVersionCleanupPolicy, ApplyOnlyCleanupPolicy>();

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureApplyOnlyPolicy))]
    public async Task PerformContentVersionCleanup_PolicyImplementingOnlyApply_ReceivesOnlyEligibleVersions()
    {
        IContentType preventedType = await CreateContentType("prevented");
        preventedType.HistoryCleanup = new HistoryCleanup { PreventCleanup = true };
        await ContentTypeService.UpdateAsync(preventedType, Constants.Security.SuperUserKey);

        IContentType keepWithinType = await CreateContentType("keepWithinWeek");
        keepWithinType.HistoryCleanup = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(7) } };
        await ContentTypeService.UpdateAsync(keepWithinType, Constants.Security.SuperUserKey);

        var preventedContentId = CreateContentWithHistoricVersions(preventedType, 3);
        BackdateVersions(preventedContentId, DateTime.UtcNow.AddDays(-30));

        // Six versions, newest first: the current draft and published version, then historic versions 6, 8.5, 11 and
        // 13.5 days ago; only the last three are outside the 7-day window counted back from the run date.
        var keepWithinContentId = CreateContentWithHistoricVersions(keepWithinType, 4);
        SetVersionDatesNewestFirst(keepWithinContentId, DateTime.UtcNow.AddDays(-1), TimeSpan.FromDays(2.5));

        ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(5, CountVersions(preventedType.Id), "Versions of a content type that prevents cleanup should not reach the policy.");
            Assert.AreEqual(3, CountVersions(keepWithinType.Id), "Versions inside the keep-all window should not reach the policy.");
        });
    }

    /// <summary>
    ///     Creates historic versions that are kept by policy and fill the per-run cap on their own, and newer historic versions
    ///     that are deletable, then asserts that a single cleanup run deletes all of the deletable versions and none of the kept ones.
    /// </summary>
    /// <remarks>
    ///     Every version is between 5 and 24 days old, so a one-day <c>KeepWithin</c> keeps none of them, while thirty days keep
    ///     all eight versions of the kept item.
    /// </remarks>
    private async Task AssertKeptVersionsDoNotBlockCleanup(Action<HistoryCleanup> keptPolicy, Action<HistoryCleanup> cleanablePolicy)
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var keptType = ContentTypeBuilder.CreateSimpleContentType("keptType", "keptType", defaultTemplateId: template.Id);
        keptPolicy(keptType.HistoryCleanup!);
        await ContentTypeService.CreateAsync(keptType, Constants.Security.SuperUserKey);

        var cleanableType = ContentTypeBuilder.CreateSimpleContentType("cleanableType", "cleanableType", defaultTemplateId: template.Id);
        cleanablePolicy(cleanableType.HistoryCleanup!);
        await ContentTypeService.CreateAsync(cleanableType, Constants.Security.SuperUserKey);

        var keptContentId = CreateContentWithHistoricVersions(keptType, 6);
        var cleanableContentId = CreateContentWithHistoricVersions(cleanableType, 3);
        SetVersionDatesNewestFirst(keptContentId, DateTime.UtcNow.AddDays(-10), TimeSpan.FromDays(2));
        SetVersionDatesNewestFirst(cleanableContentId, DateTime.UtcNow.AddDays(-5), TimeSpan.FromDays(2));

        var deleted = ContentVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(3, deleted.Count);
            Assert.AreEqual(2, CountVersions(cleanableType.Id), "Only the current draft and published versions should remain.");
            Assert.AreEqual(8, CountVersions(keptType.Id), "No versions kept by policy should be deleted.");
        });
    }

    /// <summary>
    ///     Creates a published content item with the given number of historic versions, in addition to its current draft and published versions.
    /// </summary>
    /// <returns>The id of the content item.</returns>
    private int CreateContentWithHistoricVersions(IContentType contentType, int historicVersions)
    {
        var content = ContentBuilder.CreateSimpleContent(contentType);
        ContentService.Save(content);
        ContentService.Publish(content, []);

        for (var i = 0; i < historicVersions; i++)
        {
            ContentService.Publish(content, []);
        }

        return content.Id;
    }

    private async Task<IContentType> CreateContentType(string alias)
    {
        var template = TemplateBuilder.CreateTextPageTemplate(alias + "Template");
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);
        IContentType contentType = ContentTypeBuilder.CreateSimpleContentType(alias, alias, defaultTemplateId: template.Id);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }

    /// <summary>
    ///     Sets the item's version dates, newest version first, starting at <paramref name="newest" /> and going back by <paramref name="step" />.
    /// </summary>
    private void SetVersionDatesNewestFirst(int contentId, DateTime newest, TimeSpan step)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        var table = syntax.GetQuotedTableName("umbracoContentVersion");
        var id = syntax.GetQuotedColumnName("id");
        var nodeId = syntax.GetQuotedColumnName("nodeId");
        var versionDate = syntax.GetQuotedColumnName("versionDate");

        List<int> versionIds = db.Fetch<int>($"SELECT {id} FROM {table} WHERE {nodeId} = @0 ORDER BY {id} DESC", contentId);
        for (var i = 0; i < versionIds.Count; i++)
        {
            db.Execute($"UPDATE {table} SET {versionDate} = @0 WHERE {id} = @1", newest - (step * i), versionIds[i]);
        }
    }

    private void BackdateVersions(int contentId, DateTime versionDate)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        db.Execute(
            $"UPDATE {syntax.GetQuotedTableName("umbracoContentVersion")} SET {syntax.GetQuotedColumnName("versionDate")} = @0 WHERE {syntax.GetQuotedColumnName("nodeId")} = @1",
            versionDate,
            contentId);
    }

    private int[] GetVersionIds()
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        var id = syntax.GetQuotedColumnName("id");
        return db.Fetch<int>($"SELECT {id} FROM {syntax.GetQuotedTableName("umbracoContentVersion")} ORDER BY {id}").ToArray();
    }

    private int CountVersions(int contentTypeId)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        var nodeId = syntax.GetQuotedColumnName("nodeId");
        return db.Single<int>(
            $"SELECT count(1) FROM {syntax.GetQuotedTableName("umbracoContentVersion")} cv INNER JOIN {syntax.GetQuotedTableName("umbracoContent")} c ON cv.{nodeId} = c.{nodeId} WHERE c.{syntax.GetQuotedColumnName("contentTypeId")} = @0",
            contentTypeId);
    }

    private Report GetReport()
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);

        var database = ScopeAccessor.AmbientScope.Database;
        var syntax = database.SqlContext.SqlSyntax;
        var contentVersions = database.Single<int>($"select count(1) from {syntax.GetQuotedTableName("umbracoContentVersion")}");
        var documentVersions = database.Single<int>($"select count(1) from {syntax.GetQuotedTableName("umbracoDocumentVersion")}");
        var propertyData = database.Single<int>($"select count(1) from {syntax.GetQuotedTableName("umbracoPropertyData")}");

        return new Report
        {
            ContentVersions = contentVersions,
            DocumentVersions = documentVersions,
            PropertyData = propertyData,
        };
    }

    private sealed class ApplyOnlyCleanupPolicy : IContentVersionCleanupPolicy
    {
        public IEnumerable<ContentVersionMeta> Apply(DateTime asAtDate, IEnumerable<ContentVersionMeta> items) => items;
    }

    private class Report
    {
        public int ContentVersions { get; set; }

        public int DocumentVersions { get; set; }

        public int PropertyData { get; set; }
    }
}
