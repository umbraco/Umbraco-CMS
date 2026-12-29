using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using ContentVersionCleanupPolicySettings = Umbraco.Cms.Core.Configuration.Models.ContentVersionCleanupPolicySettings;

namespace Umbraco.Tests.Services;

[TestFixture]
public class DefaultContentVersionCleanupPolicyTest
{
    private static readonly DateTime Now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void SelectVersionsToDelete_NoTypeSettings_UsesTheGlobalRules()
    {
        var sut = CreateSut(new ContentVersionCleanupPolicySettings { KeepLast = 2, KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) });

        var deleted = sut.SelectVersionsToDelete(Now, [V(1, 1, -3), V(2, 1, -2), V(3, 1, -1)]).Select(x => x.VersionId);

        Assert.That(deleted, Is.EquivalentTo(new[] { 1 }));
    }

    [Test]
    public void SelectVersionsToDelete_TypeSettings_OverrideOnlyTheRulesTheySet()
    {
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings { KeepLast = 1, KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) },
            (1, "article", new ContentTypeVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(3) }));

        // Keeps the last version (global rule) and everything within 3 days (the type's rule).
        var deleted = sut.SelectVersionsToDelete(Now, [V(1, 1, -5), V(2, 1, -2), V(3, 1, -1)]).Select(x => x.VersionId);

        Assert.That(deleted, Is.EquivalentTo(new[] { 1 }));
    }

    [Test]
    public void SelectVersionsToDelete_TypePreventingCleanup_DeletesNothingOfThatType()
    {
        var sut = CreateSut(NoRetention(), (1, "article", new ContentTypeVersionCleanupPolicySettings { PreventCleanup = true }));

        var deleted = sut.SelectVersionsToDelete(Now, [V(1, 1, -3, contentId: 10), V(2, 2, -3, contentId: 20), V(3, 2, -1, contentId: 20)]).Select(x => x.VersionId);

        Assert.That(deleted, Is.EquivalentTo(new[] { 2, 3 }));
    }

    [Test]
    public void SelectVersionsToDelete_GroupsVersionsPerContentItem()
    {
        var sut = CreateSut(new ContentVersionCleanupPolicySettings { KeepLast = 1, KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) });

        var deleted = sut.SelectVersionsToDelete(Now, [V(1, 1, -2, contentId: 10), V(2, 1, -1, contentId: 10), V(3, 1, -2, contentId: 20), V(4, 1, -1, contentId: 20)]).Select(x => x.VersionId);

        Assert.That(deleted, Is.EquivalentTo(new[] { 1, 3 }));
    }

    [Test]
    public void SelectVersionsToDelete_NeverReturnsProtectedVersions()
    {
        var sut = CreateSut(NoRetention());

        ContentVersionMeta[] versions =
        [
            V(1, 1, -4),
            new(2, 1, 1, -1, Now.AddDays(-3), false, false, true, string.Empty),
            new(3, 1, 1, -1, Now.AddDays(-2), true, false, false, string.Empty),
            new(4, 1, 1, -1, Now.AddDays(-1), false, true, false, string.Empty),
        ];

        Assert.That(sut.SelectVersionsToDelete(Now, versions).Select(x => x.VersionId), Is.EquivalentTo(new[] { 1 }));
    }

    [Test]
    public void GetCandidateCutoff_IsTheLatestKeepWithinCutoffOfTypesThatAllowCleanup()
    {
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(7) },
            (1, "longer", new ContentTypeVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(30) }),
            (2, "shorter", new ContentTypeVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(2) }),
            (3, "prevented", new ContentTypeVersionCleanupPolicySettings { PreventCleanup = true, KeepWithin = CalendarDuration.FromDays(0) }));

        Assert.That(sut.GetCandidateCutoff(Now), Is.EqualTo(Now.AddDays(-2)));
    }

    [Test]
    public void GetCandidateCutoff_TypeWithKeepWithinOff_IsTheRunDate()
    {
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(7) },
            (1, "article", new ContentTypeVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(0) }));

        Assert.That(sut.GetCandidateCutoff(Now), Is.EqualTo(Now));
    }

    [Test]
    public void GetIncrementalCleanupFilters_OnlyRulesOfADayOrLonger_ReturnsNoFilters()
    {
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings { KeepLast = 5, KeepDaily = 3 },
            (1, "article", new ContentTypeVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(1), KeepWithinHourly = CalendarDuration.FromDays(0), KeepHourly = 0 }));

        Assert.That(sut.GetIncrementalCleanupFilters(Now.AddHours(-1), Now), Is.Empty);
    }

    [Test]
    public void GetIncrementalCleanupFilters_OnlyIncludesTypesWithRulesShorterThanADay()
    {
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings(),
            (1, "daily", new ContentTypeVersionCleanupPolicySettings()),
            (2, "hourlyCount", new ContentTypeVersionCleanupPolicySettings { KeepHourly = 12 }),
            (3, "hourlyWindow", new ContentTypeVersionCleanupPolicySettings { KeepWithinHourly = CalendarDuration.FromDays(2) }),
            (4, "hoursInDuration", new ContentTypeVersionCleanupPolicySettings { KeepWithin = new CalendarDuration(hours: 6) }),
            (5, "prevented", new ContentTypeVersionCleanupPolicySettings { PreventCleanup = true, KeepHourly = 12 }));

        var contentTypeIds = sut.GetIncrementalCleanupFilters(Now.AddHours(-1), Now)!.SelectMany(x => x.ContentTypeIds);

        Assert.That(contentTypeIds, Is.EquivalentTo(new[] { 2, 3, 4 }));
    }

    [Test]
    public void GetIncrementalCleanupFilters_CoversNewVersionsAndVersionsThatLeftAWindow()
    {
        DateTime since = Now.AddHours(-1);
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(1), KeepWithinHourly = CalendarDuration.FromDays(3), KeepWithinDaily = CalendarDuration.FromDays(0) },
            (1, "article", new ContentTypeVersionCleanupPolicySettings()));

        ContentVersionCleanupFilter filter = sut.GetIncrementalCleanupFilters(since, Now)!.Single();

        Assert.That(filter.VersionDates, Is.EquivalentTo(new[]
        {
            new ContentVersionDateRange(since, Now),
            new ContentVersionDateRange(since.AddDays(-1), Now.AddDays(-1)),
            new ContentVersionDateRange(since.AddDays(-3), Now.AddDays(-3)),
        }));
    }

    [Test]
    public void GetIncrementalCleanupFilters_TypesWithTheSameWindows_ShareAFilter()
    {
        var sut = CreateSut(
            new ContentVersionCleanupPolicySettings { KeepHourly = 12 },
            (1, "first", new ContentTypeVersionCleanupPolicySettings()),
            (2, "second", new ContentTypeVersionCleanupPolicySettings { KeepLast = 3 }),
            (3, "third", new ContentTypeVersionCleanupPolicySettings { KeepWithin = CalendarDuration.FromDays(1) }));

        var filters = sut.GetIncrementalCleanupFilters(Now.AddHours(-1), Now)!.Select(x => x.ContentTypeIds.ToArray());

        Assert.That(filters, Is.EquivalentTo(new[] { new[] { 1, 2 }, new[] { 3 } }));
    }

    [Test]
    public void ContentTypeWithInvalidRules_IsSkippedAndLogged_WhileOtherTypesAreCleanedUp()
    {
        var logger = new Mock<ILogger<DefaultContentVersionCleanupPolicy>>();
        var sut = CreateSut(
            logger.Object,
            new ContentVersionCleanupPolicySettings { KeepHourly = 1, KeepWithin = CalendarDuration.FromDays(1), KeepWithinDaily = CalendarDuration.FromDays(0) },
            (1, "invalid", new ContentTypeVersionCleanupPolicySettings { KeepWithin = new CalendarDuration(weeks: 0, minutes: 30) }),
            (2, "valid", new ContentTypeVersionCleanupPolicySettings()));

        var deleted = sut.SelectVersionsToDelete(Now, [V(1, 1, -9, contentId: 10), V(2, 1, -8, contentId: 10), V(3, 2, -9, contentId: 20), V(4, 2, -8, contentId: 20)]);
        DateTime cutoff = sut.GetCandidateCutoff(Now);
        IReadOnlyCollection<ContentVersionCleanupFilter> filters = sut.GetIncrementalCleanupFilters(Now.AddHours(-1), Now)!;

        Assert.Multiple(() =>
        {
            Assert.That(deleted.Select(x => x.VersionId), Is.EquivalentTo(new[] { 3 }));
            Assert.That(cutoff, Is.EqualTo(Now.AddDays(-1)));
            Assert.That(filters.SelectMany(x => x.ContentTypeIds), Is.EquivalentTo(new[] { 2 }));
            logger.Verify(
                x => x.Log(LogLevel.Error, It.IsAny<EventId>(), It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("invalid")), null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        });
    }

    private static ContentVersionCleanupPolicySettings NoRetention()
        => new() { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };

    private static DefaultContentVersionCleanupPolicy CreateSut(
        ContentVersionCleanupPolicySettings global,
        params (int Id, string Alias, ContentTypeVersionCleanupPolicySettings Settings)[] contentTypes)
        => CreateSut(null, global, contentTypes);

    private static DefaultContentVersionCleanupPolicy CreateSut(
        ILogger<DefaultContentVersionCleanupPolicy>? logger,
        ContentVersionCleanupPolicySettings global,
        params (int Id, string Alias, ContentTypeVersionCleanupPolicySettings Settings)[] contentTypes)
    {
        var contentSettings = new Mock<IOptionsMonitor<ContentSettings>>();
        contentSettings.Setup(x => x.CurrentValue).Returns(new ContentSettings { ContentVersionCleanupPolicy = global });

        IContentType[] types = contentTypes.Select(x => Mock.Of<IContentType>(c => c.Id == x.Id && c.Alias == x.Alias)).ToArray();
        var contentTypeService = new Mock<IContentTypeService>();
        contentTypeService.Setup(x => x.Get(It.IsAny<int>())).Returns((int id) => types.FirstOrDefault(x => x.Id == id));
        contentTypeService.Setup(x => x.GetAll()).Returns(types);

        var factory = new Mock<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>();
        factory
            .Setup(x => x.Create(It.IsAny<string>()))
            .Returns((string name) => contentTypes.FirstOrDefault(x => x.Alias == name).Settings ?? new ContentTypeVersionCleanupPolicySettings());

        return new DefaultContentVersionCleanupPolicy(
            contentTypeService.Object,
            new ContentTypeVersionCleanupPolicyResolver(contentSettings.Object, factory.Object),
            logger ?? NullLogger<DefaultContentVersionCleanupPolicy>.Instance);
    }

    private static ContentVersionMeta V(int versionId, int contentTypeId, int daysAgo, int contentId = 1)
        => new(versionId, contentId, contentTypeId, -1, Now.AddDays(daysAgo), false, false, false, string.Empty);
}
