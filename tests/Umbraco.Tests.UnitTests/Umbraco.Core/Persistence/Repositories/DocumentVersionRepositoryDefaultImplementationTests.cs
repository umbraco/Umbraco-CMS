using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Persistence.Repositories;

[TestFixture]
public class DocumentVersionRepositoryDefaultImplementationTests
{
    private static readonly DateTime _asAtDate = new(2026, 3, 24, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GetDocumentVersionsEligibleForCleanup_ByPolicy_AppliesEachContentTypePolicy()
    {
        const int preventedType = 1;
        const int longRetentionType = 2;
        const int defaultRetentionType = 3;

        ContentVersionMeta[] versions =
        [
            Version(1, preventedType, daysOld: 10),
            Version(2, longRetentionType, daysOld: 10),
            Version(3, longRetentionType, daysOld: 40),
            Version(4, defaultRetentionType, daysOld: 5),
            Version(5, defaultRetentionType, daysOld: 0.5),
        ];

        var repository = new Mock<IDocumentVersionRepository> { CallBase = true };
        repository
            .Setup(x => x.GetCleanupPolicies())
            .Returns(
            [
                new ContentVersionCleanupPolicySettings { ContentTypeId = preventedType, PreventCleanup = true, KeepAllVersionsNewerThanDays = 0 },
                new ContentVersionCleanupPolicySettings { ContentTypeId = longRetentionType, KeepAllVersionsNewerThanDays = 30 },
            ]);
        repository
#pragma warning disable CS0618 // Type or member is obsolete
            .Setup(x => x.GetDocumentVersionsEligibleForCleanup(It.IsAny<DateTime>(), It.IsAny<int?>()))
#pragma warning restore CS0618 // Type or member is obsolete
            .Returns((DateTime olderThan, int? maxCount) => versions
                .Where(x => x.VersionDate < olderThan)
                .OrderBy(x => x.VersionDate)
                .Take(maxCount ?? int.MaxValue)
                .ToArray());

        IReadOnlyCollection<ContentVersionMeta> result = repository.Object.GetDocumentVersionsEligibleForCleanup(_asAtDate, 1, null);

        Assert.That(result.Select(x => x.VersionId), Is.EqualTo(new[] { 3, 4 }));
    }

    private static ContentVersionMeta Version(int versionId, int contentTypeId, double daysOld)
        => new(versionId, versionId, contentTypeId, -1, _asAtDate.AddDays(-daysOld), false, false, false, "admin");
}
