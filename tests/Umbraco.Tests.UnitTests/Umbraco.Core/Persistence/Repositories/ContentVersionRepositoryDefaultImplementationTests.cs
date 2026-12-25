using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Persistence.Repositories;

[TestFixture]
public class ContentVersionRepositoryDefaultImplementationTests
{
    private static readonly DateTime _cutoff = new(2026, 3, 24, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GetCleanupCandidates_ReturnsItemsAfterTheCursorWithAnEligibleVersionOnOrBeforeTheCutoff()
    {
        IContentVersionRepository repository = CreateRepository(
            Version(1, contentId: 30, daysBeforeCutoff: 1),
            Version(2, contentId: 10, daysBeforeCutoff: 0),
            Version(3, contentId: 10, daysBeforeCutoff: 5),
            Version(4, contentId: 20, daysBeforeCutoff: -1),
            Version(5, contentId: 5, daysBeforeCutoff: 3),
            Version(6, contentId: 40, daysBeforeCutoff: 2));

        IReadOnlyCollection<ContentVersionCleanupCandidate> candidates = repository.GetCleanupCandidates(5, _cutoff, 2);

        Assert.That(candidates.Select(x => x.ContentId), Is.EqualTo(new[] { 10, 30 }));
    }

    [Test]
    public void GetCleanupCandidates_WithFilter_ReturnsItemsOfTheContentTypesAfterTheCursor()
    {
        IContentVersionRepository repository = CreateRepository(
            Version(1, contentId: 10, daysBeforeCutoff: 1),
            Version(2, contentId: 20, daysBeforeCutoff: 1, contentTypeId: 2),
            Version(3, contentId: 30, daysBeforeCutoff: 1, contentTypeId: 2),
            Version(4, contentId: 40, daysBeforeCutoff: 1, contentTypeId: 2));

        IReadOnlyCollection<ContentVersionCleanupCandidate> candidates = repository.GetCleanupCandidates(
            20,
            new ContentVersionCleanupFilter([2], [new ContentVersionDateRange(_cutoff.AddHours(-1), _cutoff)]),
            1);

        Assert.That(candidates.Select(x => x.ContentId), Is.EqualTo(new[] { 30 }));
    }

    [Test]
    public void GetVersionsForCleanup_ReturnsEveryEligibleVersionOfTheGivenItemsOnly()
    {
        IContentVersionRepository repository = CreateRepository(
            Version(1, contentId: 10, daysBeforeCutoff: 30),
            Version(2, contentId: 10, daysBeforeCutoff: -3650),
            Version(3, contentId: 20, daysBeforeCutoff: 30));

        IReadOnlyCollection<ContentVersionMeta> versions = repository.GetVersionsForCleanup([10]);

        Assert.That(versions.Select(x => x.VersionId), Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public void GetContentVersionsEligibleForCleanup_ByPolicy_AppliesThePolicyOfEachContentType()
    {
        IContentVersionRepository repository = CreateRepository(
            Version(1, contentId: 10, daysBeforeCutoff: 8),
            Version(2, contentId: 10, daysBeforeCutoff: 6),
            Version(3, contentId: 20, daysBeforeCutoff: 6, contentTypeId: 2),
            Version(4, contentId: 20, daysBeforeCutoff: 1, contentTypeId: 2),
            Version(5, contentId: 30, daysBeforeCutoff: 30, contentTypeId: 3));
        Mock.Get(repository).Setup(x => x.GetCleanupPolicies()).Returns(
        [
            new ContentVersionCleanupPolicySettings { ContentTypeId = 2, Rules = new() { KeepWithin = CalendarDuration.FromDays(5) } },
            new ContentVersionCleanupPolicySettings { ContentTypeId = 3, PreventCleanup = true },
        ]);

#pragma warning disable CS0618 // Type or member is obsolete
        IReadOnlyCollection<ContentVersionMeta> versions = repository.GetContentVersionsEligibleForCleanup(_cutoff, 7, null);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.That(versions.Select(x => x.VersionId), Is.EqualTo(new[] { 1, 3 }));
    }

    private static IContentVersionRepository CreateRepository(params ContentVersionMeta[] eligibleVersions)
    {
        var repository = new Mock<IContentVersionRepository> { CallBase = true };
        repository
#pragma warning disable CS0618 // Type or member is obsolete
            .Setup(x => x.GetContentVersionsEligibleForCleanup(It.IsAny<DateTime>(), It.IsAny<int?>()))
#pragma warning restore CS0618 // Type or member is obsolete
            .Returns((DateTime olderThan, int? maxCount) => eligibleVersions
                .Where(x => x.VersionDate < olderThan)
                .OrderBy(x => x.VersionDate)
                .Take(maxCount ?? int.MaxValue)
                .ToArray());
        return repository.Object;
    }

    private static ContentVersionMeta Version(int versionId, int contentId, int daysBeforeCutoff, int contentTypeId = 1)
        => new(versionId, contentId, contentTypeId, -1, _cutoff.AddDays(-daysBeforeCutoff), false, false, false, "admin");
}
