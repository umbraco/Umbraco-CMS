using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentVersionRepositoryCleanupPolicyTest : UmbracoIntegrationTest
{
    private const int HistoricVersions = 2;

    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    [Test]
    public async Task GetContentVersionsEligibleForCleanup_ByPolicy_ExcludesVersionsOfContentTypesThatPreventCleanup()
    {
        var template = await CreateTemplateAsync();
        var preventedType = await CreateContentTypeAsync("preventedType", template, policy => policy.PreventCleanup = true);
        var unrestrictedType = await CreateContentTypeAsync("unrestrictedType", template);

        var preventedContentId = CreateContentWithHistoricVersions(preventedType);
        var unrestrictedContentId = CreateContentWithHistoricVersions(unrestrictedType);
        BackdateVersions(preventedContentId, DateTime.UtcNow.AddDays(-100));
        BackdateVersions(unrestrictedContentId, DateTime.UtcNow.AddDays(-100));

        var contentIds = GetEligibleContentIds(DateTime.UtcNow, 1);

        Assert.Multiple(() =>
        {
            Assert.That(contentIds, Does.Not.Contain(preventedContentId));
            Assert.That(contentIds.Count(x => x == unrestrictedContentId), Is.EqualTo(HistoricVersions));
        });
    }

    [Test]
    public async Task GetContentVersionsEligibleForCleanup_ByPolicy_AppliesContentTypeKeepWithinInsteadOfGlobalDefault()
    {
        var template = await CreateTemplateAsync();
        var longRetentionType = await CreateContentTypeAsync(
            "longRetentionType",
            template,
            policy => policy.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(30) });

        var withinKeepWindowContentId = CreateContentWithHistoricVersions(longRetentionType);
        var beyondKeepWindowContentId = CreateContentWithHistoricVersions(longRetentionType);
        BackdateVersions(withinKeepWindowContentId, DateTime.UtcNow.AddDays(-20));
        BackdateVersions(beyondKeepWindowContentId, DateTime.UtcNow.AddDays(-40));

        var contentIds = GetEligibleContentIds(DateTime.UtcNow, 7);

        Assert.Multiple(() =>
        {
            Assert.That(contentIds, Does.Not.Contain(withinKeepWindowContentId));
            Assert.That(contentIds.Count(x => x == beyondKeepWindowContentId), Is.EqualTo(HistoricVersions));
        });
    }

    [Test]
    public async Task GetContentVersionsEligibleForCleanup_ByPolicy_AppliesContentTypeKeepWithinThatIsNotWholeDays()
    {
        var template = await CreateTemplateAsync();
        var sixMonthRetentionType = await CreateContentTypeAsync(
            "sixMonthRetentionType",
            template,
            policy => policy.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.Parse("P6M") });

        var withinKeepWindowContentId = CreateContentWithHistoricVersions(sixMonthRetentionType);
        var beyondKeepWindowContentId = CreateContentWithHistoricVersions(sixMonthRetentionType);
        BackdateVersions(withinKeepWindowContentId, DateTime.UtcNow.AddDays(-100));
        BackdateVersions(beyondKeepWindowContentId, DateTime.UtcNow.AddDays(-200));

        var contentIds = GetEligibleContentIds(DateTime.UtcNow, 7);

        Assert.Multiple(() =>
        {
            Assert.That(contentIds, Does.Not.Contain(withinKeepWindowContentId));
            Assert.That(contentIds.Count(x => x == beyondKeepWindowContentId), Is.EqualTo(HistoricVersions));
        });
    }

    [Test]
    public async Task GetContentVersionsEligibleForCleanup_WithoutPolicy_AppliesGlobalDefault()
    {
        var template = await CreateTemplateAsync();
        var contentType = await CreateContentTypeAsync("unrestrictedType", template);

        var newerThanDefaultContentId = CreateContentWithHistoricVersions(contentType);
        var olderThanDefaultContentId = CreateContentWithHistoricVersions(contentType);
        BackdateVersions(newerThanDefaultContentId, DateTime.UtcNow.AddDays(-3));
        BackdateVersions(olderThanDefaultContentId, DateTime.UtcNow.AddDays(-10));

        var contentIds = GetEligibleContentIds(DateTime.UtcNow, 7);

        Assert.Multiple(() =>
        {
            Assert.That(contentIds, Does.Not.Contain(newerThanDefaultContentId));
            Assert.That(contentIds.Count(x => x == olderThanDefaultContentId), Is.EqualTo(HistoricVersions));
        });
    }

    [Test]
    public async Task GetContentVersionsEligibleForCleanup_Always_ExcludesCurrentDraftAndPublishedVersions()
    {
        var template = await CreateTemplateAsync();
        var contentType = await CreateContentTypeAsync("unrestrictedType", template);

        var contentId = CreateContentWithHistoricVersions(contentType);
        BackdateVersions(contentId, DateTime.UtcNow.AddDays(-100));

        IReadOnlyCollection<ContentVersionMeta> versions = GetEligibleVersions(DateTime.UtcNow, 1);

        Assert.Multiple(() =>
        {
            Assert.That(versions, Has.Count.EqualTo(HistoricVersions));
            Assert.That(versions.Any(x => x.CurrentDraftVersion || x.CurrentPublishedVersion), Is.False);
        });
    }

    [Test]
    public async Task GetCleanupCandidates_WithFilter_ReturnsItemsWithAnyVersionInOneOfTheDateRanges()
    {
        var after = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
        DateTime upTo = after.AddHours(1);
        var template = await CreateTemplateAsync();
        var includedType = await CreateContentTypeAsync("includedType", template);
        var otherType = await CreateContentTypeAsync("otherType", template);

        int CreateContentDated(IContentType contentType, DateTime versionDate)
        {
            var contentId = CreateContentWithHistoricVersions(contentType);
            BackdateVersions(contentId, versionDate);
            return contentId;
        }

        CreateContentDated(includedType, after);
        var endOfFirstRange = CreateContentDated(includedType, upTo);
        CreateContentDated(includedType, upTo.AddSeconds(1));
        var secondRange = CreateContentDated(includedType, after.AddDays(-7).AddMinutes(30));
        CreateContentDated(otherType, upTo);

        // More content types than fit in the parameters of one query.
        var filter = new ContentVersionCleanupFilter(
            Enumerable.Range(1_000_000, 2_500).Append(includedType.Id).ToArray(),
            [new ContentVersionDateRange(after, upTo), new ContentVersionDateRange(after.AddDays(-7), upTo.AddDays(-7))]);

        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var sut = new DocumentVersionRepository(ScopeAccessor);

        Assert.Multiple(() =>
        {
            Assert.That(sut.GetCleanupCandidates(0, filter, 10).Select(x => x.ContentId), Is.EqualTo(new[] { endOfFirstRange, secondRange }));
            Assert.That(sut.GetCleanupCandidates(0, filter, 1).Select(x => x.ContentId), Is.EqualTo(new[] { endOfFirstRange }));
            Assert.That(sut.GetCleanupCandidates(endOfFirstRange, filter, 10).Select(x => x.ContentId), Is.EqualTo(new[] { secondRange }));
        });
    }

    [Test]
    public async Task GetCleanupCandidates_WithDatesBeforeTheEarliestDateTheDatabaseSupports_DoesNotFail()
    {
        var template = await CreateTemplateAsync();
        var contentType = await CreateContentTypeAsync("longDurations", template);
        var contentId = CreateContentWithHistoricVersions(contentType);
        DateTime earliest = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
        var filter = new ContentVersionCleanupFilter(
            [contentType.Id],
            [new ContentVersionDateRange(earliest, earliest.AddHours(1)), new ContentVersionDateRange(earliest, DateTime.UtcNow.AddDays(1))]);

        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var sut = new DocumentVersionRepository(ScopeAccessor);

        Assert.Multiple(() =>
        {
            Assert.That(sut.GetCleanupCandidates(0, earliest, 10), Is.Empty);
            Assert.That(sut.GetCleanupCandidates(0, filter, 10).Select(x => x.ContentId), Is.EqualTo(new[] { contentId }));
        });
    }

    [Test]
    public async Task GetVersionsForCleanup_ReturnsEveryVersionOfTheGivenItemsWithItsState()
    {
        var template = await CreateTemplateAsync();
        var contentType = await CreateContentTypeAsync("versionStates", template);
        var publishedId = CreateContentWithHistoricVersions(contentType);
        IContent draft = ContentBuilder.CreateSimpleContent(contentType);
        ContentService.Save(draft);
        var draftId = draft.Id;
        CreateContentWithHistoricVersions(contentType);

        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var sut = new DocumentVersionRepository(ScopeAccessor);
        var expected = new[] { publishedId, draftId }
            .SelectMany(id => sut.GetPagedItemsByContentId(id, 0, 100, out _))
            .Select(Describe)
            .ToArray();

        // More items than fit in the parameters of one query.
        ContentVersionMeta[] versions = sut.GetVersionsForCleanup(Enumerable.Range(1_000_000, 2_500).Append(publishedId).Append(draftId).ToArray()).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(versions.Select(Describe), Is.EquivalentTo(expected));
            Assert.That(versions.Where(x => x.CurrentPublishedVersion).Select(x => x.ContentId), Is.EqualTo(new[] { publishedId }));
            Assert.That(versions.Where(x => x.CurrentDraftVersion).Select(x => x.ContentId), Is.EquivalentTo(new[] { publishedId, draftId }));
            Assert.That(versions.Count(x => !x.CurrentPublishedVersion && !x.CurrentDraftVersion), Is.EqualTo(HistoricVersions));
        });

        static object Describe(ContentVersionMeta x)
            => (x.VersionId, x.ContentId, x.ContentTypeId, x.UserId, x.VersionDate, x.CurrentPublishedVersion, x.CurrentDraftVersion, x.PreventCleanup, x.Username);
    }

    private IReadOnlyCollection<ContentVersionMeta> GetEligibleVersions(DateTime asAtDate, int defaultKeepAllVersionsNewerThanDays)
    {
        using (ScopeProvider.CreateScope())
        {
            IContentVersionRepository sut = new DocumentVersionRepository(ScopeAccessor);

#pragma warning disable CS0618 // Type or member is obsolete
            return sut.GetContentVersionsEligibleForCleanup(asAtDate, defaultKeepAllVersionsNewerThanDays, null);
#pragma warning restore CS0618 // Type or member is obsolete
        }
    }

    private List<int> GetEligibleContentIds(DateTime asAtDate, int defaultKeepAllVersionsNewerThanDays)
        => GetEligibleVersions(asAtDate, defaultKeepAllVersionsNewerThanDays).Select(x => x.ContentId).ToList();

    private async Task<ITemplate> CreateTemplateAsync()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);
        return template;
    }

    private async Task<IContentType> CreateContentTypeAsync(string alias, ITemplate template, Action<HistoryCleanup>? configurePolicy = null)
    {
        var contentType = ContentTypeBuilder.CreateSimpleContentType(alias, alias, defaultTemplateId: template.Id);
        configurePolicy?.Invoke(contentType.HistoryCleanup!);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }

    private int CreateContentWithHistoricVersions(IContentType contentType)
    {
        var content = ContentBuilder.CreateSimpleContent(contentType);
        ContentService.Save(content);
        ContentService.Publish(content, []);

        for (var i = 0; i < HistoricVersions; i++)
        {
            ContentService.Publish(content, []);
        }

        return content.Id;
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
}
