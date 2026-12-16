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

        IDocumentVersionRepository repository = new HistoricVersionsRepository(
            [
                new ContentVersionCleanupPolicySettings { ContentTypeId = preventedType, PreventCleanup = true, KeepAllVersionsNewerThanDays = 0 },
                new ContentVersionCleanupPolicySettings { ContentTypeId = longRetentionType, KeepAllVersionsNewerThanDays = 30 },
            ],
            [
                Version(1, preventedType, daysOld: 10),
                Version(2, longRetentionType, daysOld: 10),
                Version(3, longRetentionType, daysOld: 40),
                Version(4, defaultRetentionType, daysOld: 5),
                Version(5, defaultRetentionType, daysOld: 0.5),
            ]);

        IReadOnlyCollection<ContentVersionMeta> result = repository.GetDocumentVersionsEligibleForCleanup(_asAtDate, 1, null);

        Assert.That(result.Select(x => x.VersionId), Is.EqualTo(new[] { 3, 4 }));
    }

    private static ContentVersionMeta Version(int versionId, int contentTypeId, double daysOld)
        => new(versionId, versionId, contentTypeId, -1, _asAtDate.AddDays(-daysOld), false, false, false, "admin");

    /// <summary>
    ///     A repository implementing only the members without a default implementation.
    /// </summary>
    private sealed class HistoricVersionsRepository : IDocumentVersionRepository
    {
        private readonly IReadOnlyCollection<ContentVersionCleanupPolicySettings> _policies;
        private readonly IReadOnlyCollection<ContentVersionMeta> _versions;

        public HistoricVersionsRepository(IReadOnlyCollection<ContentVersionCleanupPolicySettings> policies, IReadOnlyCollection<ContentVersionMeta> versions)
        {
            _policies = policies;
            _versions = versions;
        }

        [Obsolete("Required by the interface.")]
        public IReadOnlyCollection<ContentVersionMeta> GetDocumentVersionsEligibleForCleanup() => _versions;

        public IReadOnlyCollection<ContentVersionMeta> GetDocumentVersionsEligibleForCleanup(DateTime olderThan, int? maxCount)
            => _versions.Where(x => x.VersionDate < olderThan).OrderBy(x => x.VersionDate).Take(maxCount ?? int.MaxValue).ToArray();

        public IReadOnlyCollection<ContentVersionCleanupPolicySettings> GetCleanupPolicies() => _policies;

        public IEnumerable<ContentVersionMeta> GetPagedItemsByContentId(int contentId, long pageIndex, int pageSize, out long totalRecords, int? languageId = null)
            => throw new NotImplementedException();

        public void DeleteVersions(IEnumerable<int> versionIds) => throw new NotImplementedException();

        public void SetPreventCleanup(int versionId, bool preventCleanup) => throw new NotImplementedException();

        public ContentVersionMeta? Get(int versionId) => throw new NotImplementedException();
    }
}
