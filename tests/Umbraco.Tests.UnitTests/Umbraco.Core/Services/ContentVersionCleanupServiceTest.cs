using AutoFixture.NUnit3;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.UnitTests.AutoFixture;

namespace Umbraco.Tests.Services;

[TestFixture]
internal class ContentVersionCleanupServiceTest
{
    private const string CursorKey = "Umbraco.Core.ContentVersionCleanup.Document.LastContentId";

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_Always_RespectsDeleteRevisionsCancellation(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator.Setup(x => x.PublishCancelable(It.IsAny<ContentDeletingVersionsNotification>()))
            .Returns(true);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.Multiple(() =>
        {
#pragma warning disable CS0618 // Type or member is obsolete
            eventAggregator.Verify(
                x => x.PublishCancelable(
                    It.IsAny<ContentDeletingVersionsNotification>()),
                Times.Exactly(versions.Length));
#pragma warning restore CS0618 // Type or member is obsolete
            Assert.AreEqual(0, report.Count);
        });
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_Always_FiresDeletedVersionsForEachDeletedVersion(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        sut.PerformContentVersionCleanup(aDateTime);

        eventAggregator.Verify(x => x.Publish(It.IsAny<ContentDeletedVersionsNotification>()), Times.Exactly(versions.Length));
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_Always_ReturnsReportOfDeletedItems(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        CollectionAssert.AreEquivalent(versions, report);
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_Always_AdheresToCleanupPolicy(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(It.IsAny<DateTime>(), It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items.Take(1));

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.Multiple(() =>
        {
            policy.Verify(x => x.SelectVersionsToDelete(aDateTime, It.Is<IEnumerable<ContentVersionMeta>>(items => items.SequenceEqual(versions))), Times.Once);
            Assert.AreEqual(versions[0], report.Single());
        });
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_HasVersionsToDelete_CallsDeleteOnRepositoryWithFilteredSet(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(It.IsAny<DateTime>(), It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, _) => versions.Take(1));

        sut.PerformContentVersionCleanup(aDateTime);

        var expectedId = versions[0].VersionId;

        documentVersionRepository.Verify(
            x => x.DeleteVersions(It.Is<IEnumerable<int>>(y => y.Single() == expectedId)),
            Times.Once);
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_PolicyReturnsProtectedVersions_DoesNotDeleteThem(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        var historic = CreateVersion(1, 1001);
        ContentVersionMeta[] versions =
        [
            historic,
            CreateVersion(2, 1001, currentDraftVersion: true),
            CreateVersion(3, 1001, currentPublishedVersion: true),
            CreateVersion(4, 1001, preventCleanup: true),
        ];
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(It.IsAny<DateTime>(), It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.AreEqual(historic, report.Single());
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_Always_RequestsCandidatesDatedOnOrBeforeThePolicyCutoff(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        ContentVersionService sut)
    {
        var asAtDate = new DateTime(2026, 3, 24, 12, 0, 0, DateTimeKind.Utc);
        var cutoff = asAtDate.AddDays(-7);
        Setup(documentVersionRepository, contentSettings, keyValueService, []);
        policy.Setup(x => x.GetCandidateCutoff(asAtDate)).Returns(cutoff);

        sut.PerformContentVersionCleanup(asAtDate);

        documentVersionRepository.Verify(x => x.GetCleanupCandidates(0, cutoff, It.IsAny<int>()), Times.Once);
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_WithStoredCursor_ContinuesAfterIt(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        Setup(documentVersionRepository, contentSettings, keyValueService, []);
        keyValueService.Setup(x => x.GetValue(CursorKey)).Returns("1002");

        sut.PerformContentVersionCleanup(aDateTime);

        documentVersionRepository.Verify(x => x.GetCleanupCandidates(1002, It.IsAny<DateTime>(), It.IsAny<int>()), Times.Once);
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_StoppedByCap_StoresTheLastProcessedItemAsCursor(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions, maxVersionsToDeletePerRun: 2);

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(It.IsAny<DateTime>(), It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.Multiple(() =>
        {
            CollectionAssert.AreEqual(new[] { 1001, 1002 }, report.Select(x => x.ContentId).ToArray());
            keyValueService.Verify(x => x.SetValue(CursorKey, "1002"), Times.Once);
        });
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_NoCandidatesLeft_WrapsAroundToTheItemsBeforeTheCursorAndResetsIt(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);
        keyValueService.Setup(x => x.GetValue(CursorKey)).Returns("1001");

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(It.IsAny<DateTime>(), It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.Multiple(() =>
        {
            CollectionAssert.AreEqual(new[] { 1002, 1003, 1001 }, report.Select(x => x.ContentId).ToArray());
            keyValueService.Verify(x => x.SetValue(CursorKey, "0"), Times.Once);
        });
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_StoppedByCapAfterWrappingAround_StoresTheLastProcessedItemAsCursor(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions, maxVersionsToDeletePerRun: 2);
        keyValueService.Setup(x => x.GetValue(CursorKey)).Returns("1002");

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator
            .Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Returns(false);
#pragma warning restore CS0618 // Type or member is obsolete

        policy.Setup(x => x.SelectVersionsToDelete(It.IsAny<DateTime>(), It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.Multiple(() =>
        {
            CollectionAssert.AreEqual(new[] { 1003, 1001 }, report.Select(x => x.ContentId).ToArray());
            keyValueService.Verify(x => x.SetValue(CursorKey, "1001"), Times.Once);
        });
    }

    [Test]
    [AutoMoqData]
    public void PerformIncrementalContentVersionCleanup_NoFilters_ReadsNoVersions(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime since,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        Setup(documentVersionRepository, contentSettings, keyValueService, CreateHistoricVersions(1001));
        policy.Setup(x => x.GetIncrementalCleanupFilters(since, aDateTime)).Returns([]);

        var report = sut.PerformIncrementalContentVersionCleanup(since, aDateTime);

        Assert.That(report, Is.Empty);
        documentVersionRepository.VerifyNoOtherCalls();
    }

    [Test]
    [AutoMoqData]
    public void PerformIncrementalContentVersionCleanup_PolicyWithoutFilters_PerformsAFullCleanup(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime since,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);
        policy.Setup(x => x.GetIncrementalCleanupFilters(since, aDateTime)).Returns((IReadOnlyCollection<ContentVersionCleanupFilter>?)null);
        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformIncrementalContentVersionCleanup(since, aDateTime);

        Assert.That(report, Is.EquivalentTo(versions));
    }

    [Test]
    [AutoMoqData]
    public void PerformIncrementalContentVersionCleanup_OnlyCleansUpMatchingItemsAndKeepsTheCursorOfTheFullCleanup(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime since,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);
        var first = new ContentVersionCleanupFilter([1], []);
        var second = new ContentVersionCleanupFilter([2], []);
        policy.Setup(x => x.GetIncrementalCleanupFilters(since, aDateTime)).Returns([first, second]);
        documentVersionRepository.Setup(x => x.GetCleanupCandidates(0, first, It.IsAny<int>())).Returns([new ContentVersionCleanupCandidate(1003, 1)]);
        documentVersionRepository.Setup(x => x.GetCleanupCandidates(1003, first, It.IsAny<int>())).Returns([]);
        documentVersionRepository.Setup(x => x.GetCleanupCandidates(0, second, It.IsAny<int>())).Returns([new ContentVersionCleanupCandidate(1001, 2)]);
        documentVersionRepository.Setup(x => x.GetCleanupCandidates(1001, second, It.IsAny<int>())).Returns([]);
        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformIncrementalContentVersionCleanup(since, aDateTime);

        Assert.That(report.Select(x => x.ContentId), Is.EqualTo(new[] { 1003, 1001 }));
        keyValueService.Verify(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    [AutoMoqData]
    public void PerformIncrementalContentVersionCleanup_ReachingTheCap_StopsAfterTheItemThatReachesIt(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime since,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(1001, 1002, 1003);
        Setup(documentVersionRepository, contentSettings, keyValueService, versions, maxVersionsToDeletePerRun: 2);
        policy.Setup(x => x.GetIncrementalCleanupFilters(since, aDateTime)).Returns([new ContentVersionCleanupFilter([1], [])]);
        documentVersionRepository.Setup(x => x.GetCleanupCandidates(0, It.IsAny<ContentVersionCleanupFilter>(), It.IsAny<int>()))
            .Returns(versions.Select(x => new ContentVersionCleanupCandidate(x.ContentId, 1)).ToArray());
        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformIncrementalContentVersionCleanup(since, aDateTime);

        Assert.That(report.Select(x => x.ContentId), Is.EqualTo(new[] { 1001, 1002 }));
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_Always_DeletesVersionsInIdOrder(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = Enumerable.Range(1, 240).Select(id => CreateVersion(id, 1120 - (id % 120))).ToArray();
        Setup(documentVersionRepository, contentSettings, keyValueService, versions);
        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);
        var deleted = new List<int>();
        documentVersionRepository.Setup(x => x.DeleteVersions(It.IsAny<IEnumerable<int>>())).Callback<IEnumerable<int>>(deleted.AddRange);

        sut.PerformContentVersionCleanup(aDateTime);

        Assert.That(deleted, Is.EqualTo(Enumerable.Range(1, 240)));
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_ReachingTheCap_DoesNotLoadTheVersionsOfTheRemainingItems(
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(Enumerable.Range(1001, 120).ToArray());
        Setup(documentVersionRepository, contentSettings, keyValueService, versions, maxVersionsToDeletePerRun: 60);
        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);

        var report = sut.PerformContentVersionCleanup(aDateTime);

        Assert.Multiple(() =>
        {
            Assert.That(report.Select(x => x.ContentId), Is.EqualTo(Enumerable.Range(1001, 60)));
            documentVersionRepository.Verify(x => x.GetVersionsForCleanup(It.Is<IReadOnlyCollection<int>>(ids => ids.Contains(1120))), Times.Never);
            keyValueService.Verify(x => x.SetValue(CursorKey, "1060"), Times.Once);
        });
    }

    [Test]
    [AutoMoqData]
    public void PerformContentVersionCleanup_CancelledDeletesWithACap_StillReachesEveryItem(
        [Frozen] Mock<IScopedNotificationPublisher> eventAggregator,
        [Frozen] Mock<IContentVersionCleanupPolicy> policy,
        [Frozen] Mock<IDocumentVersionRepository> documentVersionRepository,
        [Frozen] Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        [Frozen] Mock<IKeyValueService> keyValueService,
        DateTime aDateTime,
        ContentVersionService sut)
    {
        ContentVersionMeta[] versions = CreateHistoricVersions(Enumerable.Range(1001, 120).ToArray());
        Setup(documentVersionRepository, contentSettings, keyValueService, versions, maxVersionsToDeletePerRun: 7);
        policy.Setup(x => x.SelectVersionsToDelete(aDateTime, It.IsAny<IEnumerable<ContentVersionMeta>>()))
            .Returns<DateTime, IEnumerable<ContentVersionMeta>>((_, items) => items);
        var cancelled = new List<int>();
#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator.Setup(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()))
            .Callback<ICancelableNotification>(x => cancelled.Add(((ContentDeletingVersionsNotification)x).Id))
            .Returns(true);
#pragma warning restore CS0618 // Type or member is obsolete

        sut.PerformContentVersionCleanup(aDateTime);

        Assert.That(cancelled, Is.EqualTo(Enumerable.Range(1001, 120)));
    }

    private static void Setup(
        Mock<IDocumentVersionRepository> documentVersionRepository,
        Mock<IOptionsMonitor<ContentSettings>> contentSettings,
        Mock<IKeyValueService> keyValueService,
        IReadOnlyCollection<ContentVersionMeta> versions,
        int maxVersionsToDeletePerRun = 0)
    {
        contentSettings.Setup(x => x.CurrentValue).Returns(new ContentSettings
        {
            ContentVersionCleanupPolicy = new Umbraco.Cms.Core.Configuration.Models.ContentVersionCleanupPolicySettings
            {
                EnableCleanup = true,
                MaxVersionsToDeletePerRun = maxVersionsToDeletePerRun,
            },
        });

        keyValueService.Setup(x => x.GetValue(CursorKey)).Returns((string?)null);

        ContentVersionCleanupCandidate[] candidates = versions
            .Select(x => new ContentVersionCleanupCandidate(x.ContentId, x.ContentTypeId))
            .Distinct()
            .OrderBy(x => x.ContentId)
            .ToArray();

        documentVersionRepository
            .Setup(x => x.GetCleanupCandidates(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<int>()))
            .Returns<int, DateTime, int>((afterContentId, _, maxCount) => candidates.Where(x => x.ContentId > afterContentId).Take(maxCount).ToArray());

        documentVersionRepository
            .Setup(x => x.GetVersionsForCleanup(It.IsAny<IReadOnlyCollection<int>>()))
            .Returns<IReadOnlyCollection<int>>(contentIds => versions.Where(x => contentIds.Contains(x.ContentId)).ToArray());
    }

    private static ContentVersionMeta[] CreateHistoricVersions(params int[] contentIds)
        => contentIds.Select((contentId, index) => CreateVersion(index + 1, contentId)).ToArray();

    private static ContentVersionMeta CreateVersion(
        int versionId,
        int contentId,
        bool currentPublishedVersion = false,
        bool currentDraftVersion = false,
        bool preventCleanup = false)
        => new(versionId, contentId, 1, -1, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), currentPublishedVersion, currentDraftVersion, preventCleanup, "admin");
}
