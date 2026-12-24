using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Attributes;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal class ElementVersionCleanupServiceTest : UmbracoIntegrationTest
{
    public IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    public IElementService ElementService => GetRequiredService<IElementService>();

    public IElementVersionService ElementVersionService => GetRequiredService<IElementVersionService>();

    [Test]
    public async Task PerformElementVersionCleanup_WithNoKeepPeriods_DeletesEverythingExceptActive()
    {
        var elementType = ContentTypeBuilder.CreateSimpleElementType();

        // Kill all historic
        elementType.HistoryCleanup.PreventCleanup = false;
        elementType.HistoryCleanup.KeepAllVersionsNewerThanDays = 0;
        elementType.HistoryCleanup.KeepLatestVersionPerDayForDays = 0;

        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var element = ElementBuilder.CreateSimpleElement(elementType);
        ElementService.Save(element);
        ElementService.Publish(element, Array.Empty<string>());

        for (var i = 0; i < 10; i++)
        {
            ElementService.Publish(element, Array.Empty<string>());
        }

        var before = GetReport();

        Assert.Multiple(() =>
        {
            Assert.That(before.ContentVersions, Is.EqualTo(12)); // 10 historic + current draft + current published
            Assert.That(before.ElementVersions, Is.EqualTo(12));
            Assert.That(before.PropertyData, Is.EqualTo(12 * 3)); // CreateSimpleContentType = 3 props
        });

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        Assert.Multiple(() =>
        {
            Assert.That(after.ContentVersions, Is.EqualTo(2)); // current draft, current published
            Assert.That(after.ElementVersions, Is.EqualTo(2));
            Assert.That(after.PropertyData, Is.EqualTo(6)); // CreateSimpleContentType = 3 props
        });
    }

    [Test]
    public async Task PerformElementVersionCleanup_WithPreventCleanup_DeletesNothing()
    {
        var elementType = ContentTypeBuilder.CreateSimpleElementType();

        // Retain all historic
        elementType.HistoryCleanup.PreventCleanup = true;

        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var element = ElementBuilder.CreateSimpleElement(elementType);
        ElementService.Save(element);
        ElementService.Publish(element, Array.Empty<string>());

        for (var i = 0; i < 10; i++)
        {
            ElementService.Publish(element, Array.Empty<string>());
        }

        var before = GetReport();

        Assert.Multiple(() =>
        {
            Assert.That(before.ContentVersions, Is.EqualTo(12)); // 10 historic + current draft + current published
            Assert.That(before.ElementVersions, Is.EqualTo(12));
            Assert.That(before.PropertyData, Is.EqualTo(12 * 3)); // CreateSimpleContentType = 3 props
        });

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        // no changes
        Assert.Multiple(() =>
        {
            Assert.That(after.ContentVersions, Is.EqualTo(before.ContentVersions));
            Assert.That(after.ElementVersions, Is.EqualTo(before.ElementVersions));
            Assert.That(after.PropertyData, Is.EqualTo(before.PropertyData));
        });
    }

    [Test]
    public async Task PerformElementVersionCleanup_CanPreventCleanupOfSpecificVersions()
    {
        var elementType = ContentTypeBuilder.CreateSimpleElementType();

        // Kill all historic
        elementType.HistoryCleanup.PreventCleanup = false;
        elementType.HistoryCleanup.KeepAllVersionsNewerThanDays = 0;
        elementType.HistoryCleanup.KeepLatestVersionPerDayForDays = 0;

        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var element = ElementBuilder.CreateSimpleElement(elementType);
        ElementService.Save(element);
        ElementService.Publish(element, Array.Empty<string>());

        var retainedVersionIds = new List<int>();
        for (var i = 0; i < 10; i++)
        {
            var result = ElementService.Publish(element, Array.Empty<string>());
            if (i < 5)
            {
                retainedVersionIds.Add(result.Content.VersionId);
                await ElementVersionService.SetPreventCleanupAsync(retainedVersionIds.Last().ToGuid(), true, Constants.Security.SuperUserKey);
            }
        }

        var before = GetReport();

        Assert.Multiple(() =>
        {
            Assert.That(before.ContentVersions, Is.EqualTo(12)); // 10 historic + current draft + current published
            Assert.That(before.ElementVersions, Is.EqualTo(12));
            Assert.That(before.PropertyData, Is.EqualTo(12 * 3)); // CreateSimpleContentType = 3 props
        });

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        Assert.Multiple(() =>
        {
            Assert.That(after.ContentVersions, Is.EqualTo(7)); // current draft, current published + 5 retained versions
            Assert.That(after.ElementVersions, Is.EqualTo(7));
            Assert.That(after.PropertyData, Is.EqualTo(7 * 3)); // CreateSimpleContentType = 3 props
        });

        var allVersions = await ElementVersionService.GetPagedContentVersionsAsync(element.Key, null, 0, 1000);
        Assert.That(allVersions.Success, Is.True);
        Assert.That(allVersions.Result.Total, Is.EqualTo(7));

        var allVersionIds = allVersions.Result.Items.Select(item => item.VersionId).ToArray();
        Assert.That(element.PublishedVersionId, Is.Not.EqualTo(element.VersionId));
        Assert.That(allVersionIds, Does.Contain(element.VersionId));
        Assert.That(allVersionIds, Does.Contain(element.PublishedVersionId));
        foreach (var retainedVersionId in retainedVersionIds)
        {
            Assert.That(allVersionIds, Does.Contain(retainedVersionId));
        }
    }

    public static void ConfigureSmallCapWithShortGlobalRetention(IUmbracoBuilder builder)
    {
        builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.MaxVersionsToDeletePerRun = 5;
            settings.ContentVersionCleanupPolicy.KeepAllVersionsNewerThanDays = 1;
            settings.ContentVersionCleanupPolicy.KeepLatestVersionPerDayForDays = 0;
        });
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureSmallCapWithShortGlobalRetention))]
    public async Task PerformElementVersionCleanup_VersionsKeptByPolicy_DoNotBlockCleanupOfOtherVersions()
    {
        var keptType = ContentTypeBuilder.CreateSimpleElementType("keptType", "keptType");
        keptType.HistoryCleanup!.PreventCleanup = true;
        await ContentTypeService.CreateAsync(keptType, Constants.Security.SuperUserKey);

        var cleanableType = ContentTypeBuilder.CreateSimpleElementType("cleanableType", "cleanableType");
        cleanableType.HistoryCleanup!.KeepAllVersionsNewerThanDays = 0;
        cleanableType.HistoryCleanup.KeepLatestVersionPerDayForDays = 0;
        await ContentTypeService.CreateAsync(cleanableType, Constants.Security.SuperUserKey);

        var keptElementId = CreateElementWithHistoricVersions(keptType, 6);
        var cleanableElementId = CreateElementWithHistoricVersions(cleanableType, 3);
        BackdateVersions(keptElementId, DateTime.UtcNow.AddDays(-10));
        BackdateVersions(cleanableElementId, DateTime.UtcNow.AddDays(-5));

        var deleted = ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.That(deleted.Count, Is.EqualTo(3));
            Assert.That(CountVersions(cleanableElementId), Is.EqualTo(2), "Only the current draft and published versions should remain.");
            Assert.That(CountVersions(keptElementId), Is.EqualTo(8), "No versions kept by policy should be deleted.");
        });
    }

    private int CreateElementWithHistoricVersions(IContentType elementType, int historicVersions)
    {
        var element = ElementBuilder.CreateSimpleElement(elementType);
        ElementService.Save(element);
        ElementService.Publish(element, []);

        for (var i = 0; i < historicVersions; i++)
        {
            ElementService.Publish(element, []);
        }

        return element.Id;
    }

    private void BackdateVersions(int elementId, DateTime versionDate)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        db.Execute(
            $"UPDATE {syntax.GetQuotedTableName("umbracoContentVersion")} SET {syntax.GetQuotedColumnName("versionDate")} = @0 WHERE {syntax.GetQuotedColumnName("nodeId")} = @1",
            versionDate,
            elementId);
    }

    private int CountVersions(int elementId)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        return db.Single<int>(
            $"SELECT count(1) FROM {syntax.GetQuotedTableName("umbracoContentVersion")} WHERE {syntax.GetQuotedColumnName("nodeId")} = @0",
            elementId);
    }

    private Report GetReport()
    {
        using (var scope = ScopeProvider.CreateScope(autoComplete: true))
        {
            // SQL CE is fun!
            var contentVersions =
                ScopeAccessor.AmbientScope.Database.Single<int>(@"select count(1) from umbracoContentVersion");
            var elementVersions =
                ScopeAccessor.AmbientScope.Database.Single<int>(@"select count(1) from umbracoElementVersion");
            var propertyData =
                ScopeAccessor.AmbientScope.Database.Single<int>(@"select count(1) from umbracoPropertyData");

            return new Report
            {
                ContentVersions = contentVersions,
                ElementVersions = elementVersions,
                PropertyData = propertyData
            };
        }
    }

    private class Report
    {
        public int ContentVersions { get; set; }

        public int ElementVersions { get; set; }

        public int PropertyData { get; set; }
    }
}
