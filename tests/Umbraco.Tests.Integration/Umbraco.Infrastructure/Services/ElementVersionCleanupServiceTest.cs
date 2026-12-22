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
        elementType.HistoryCleanup.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };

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
            Assert.AreEqual(12, before.ContentVersions); // 10 historic + current draft + current published
            Assert.AreEqual(12, before.ElementVersions);
            Assert.AreEqual(12 * 3, before.PropertyData); // CreateSimpleContentType = 3 props
        });

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, after.ContentVersions); // current draft, current published
            Assert.AreEqual(2, after.ElementVersions);
            Assert.AreEqual(6, after.PropertyData); // CreateSimpleContentType = 3 props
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
            Assert.AreEqual(12, before.ContentVersions); // 10 historic + current draft + current published
            Assert.AreEqual(12, before.ElementVersions);
            Assert.AreEqual(12 * 3, before.PropertyData); // CreateSimpleContentType = 3 props
        });

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        // no changes
        Assert.Multiple(() =>
        {
            Assert.AreEqual(before.ContentVersions, after.ContentVersions);
            Assert.AreEqual(before.ElementVersions, after.ElementVersions);
            Assert.AreEqual(before.PropertyData, after.PropertyData);
        });
    }

    [Test]
    public async Task PerformElementVersionCleanup_CanPreventCleanupOfSpecificVersions()
    {
        var elementType = ContentTypeBuilder.CreateSimpleElementType();

        // Kill all historic
        elementType.HistoryCleanup.PreventCleanup = false;
        elementType.HistoryCleanup.Rules = new ContentVersionRetentionRules { KeepWithin = CalendarDuration.FromDays(0), KeepWithinDaily = CalendarDuration.FromDays(0) };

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
            Assert.AreEqual(12, before.ContentVersions); // 10 historic + current draft + current published
            Assert.AreEqual(12, before.ElementVersions);
            Assert.AreEqual(12 * 3, before.PropertyData); // CreateSimpleContentType = 3 props
        });

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow.AddHours(1));

        var after = GetReport();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(7, after.ContentVersions); // current draft, current published + 5 retained versions
            Assert.AreEqual(7, after.ElementVersions);
            Assert.AreEqual(7 * 3, after.PropertyData); // CreateSimpleContentType = 3 props
        });

        var allVersions = await ElementVersionService.GetPagedContentVersionsAsync(element.Key, null, 0, 1000);
        Assert.IsTrue(allVersions.Success);
        Assert.AreEqual(7, allVersions.Result.Total);

        var allVersionIds = allVersions.Result.Items.Select(item => item.VersionId).ToArray();
        Assert.AreNotEqual(element.VersionId, element.PublishedVersionId);
        Assert.Contains(element.VersionId, allVersionIds);
        Assert.Contains(element.PublishedVersionId, allVersionIds);
        foreach (var retainedVersionId in retainedVersionIds)
        {
            Assert.Contains(retainedVersionId, allVersionIds);
        }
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
    public async Task PerformElementVersionCleanup_VersionsKeptByPolicy_DoNotBlockCleanupOfOtherVersions()
    {
        var keptType = ContentTypeBuilder.CreateSimpleElementType("keptType", "keptType");
        keptType.HistoryCleanup!.PreventCleanup = true;
        await ContentTypeService.CreateAsync(keptType, Constants.Security.SuperUserKey);

        var cleanableType = ContentTypeBuilder.CreateSimpleElementType("cleanableType", "cleanableType");
        cleanableType.HistoryCleanup!.Rules = new ContentVersionRetentionRules
        {
            KeepWithin = CalendarDuration.FromDays(0),
            KeepWithinDaily = CalendarDuration.FromDays(0),
        };
        await ContentTypeService.CreateAsync(cleanableType, Constants.Security.SuperUserKey);

        var keptElementId = CreateElementWithHistoricVersions(keptType, 6);
        var cleanableElementId = CreateElementWithHistoricVersions(cleanableType, 3);
        BackdateVersions(keptElementId, DateTime.UtcNow.AddDays(-10));
        BackdateVersions(cleanableElementId, DateTime.UtcNow.AddDays(-5));

        var deleted = ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(3, deleted.Count);
            Assert.AreEqual(2, CountVersions(cleanableElementId), "Only the current draft and published versions should remain.");
            Assert.AreEqual(8, CountVersions(keptElementId), "No versions kept by policy should be deleted.");
        });
    }

    public static void ConfigureKeepLastTwo(IUmbracoBuilder builder)
        => builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepLast = 2;
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureKeepLastTwo))]
    public async Task PerformElementVersionCleanup_KeepLast_CountsTheCurrentAndPublishedVersions()
    {
        var elementType = ContentTypeBuilder.CreateSimpleElementType("keepLast", "keepLast");
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);
        var elementId = CreateElementWithHistoricVersions(elementType, 4);
        SetVersionDatesNewestFirst(elementId, DateTime.UtcNow.AddDays(-30), TimeSpan.FromDays(1));

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.AreEqual(2, CountVersions(elementId), "The current draft and published version fill KeepLast = 2.");
    }

    public static void ConfigureKeepLastThreeInCode(IUmbracoBuilder builder)
    {
        builder.Services.Configure<ContentSettings>(settings =>
        {
            settings.ContentVersionCleanupPolicy.KeepWithin = CalendarDuration.FromDays(0);
            settings.ContentVersionCleanupPolicy.KeepWithinDaily = CalendarDuration.FromDays(0);
        });
        builder.Services.Configure<ContentTypeVersionCleanupPolicySettings>("namedOptionsElement", settings => settings.KeepLast = 3);
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureKeepLastThreeInCode))]
    public async Task PerformElementVersionCleanup_NamedOptionsInCode_ApplyToTheElementType()
    {
        var elementType = ContentTypeBuilder.CreateSimpleElementType("namedOptionsElement", "namedOptionsElement");
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);
        var elementId = CreateElementWithHistoricVersions(elementType, 4);
        BackdateVersions(elementId, DateTime.UtcNow.AddDays(-10));

        ElementVersionService.PerformContentVersionCleanup(DateTime.UtcNow);

        Assert.AreEqual(3, CountVersions(elementId), "Code sets KeepLast = 3 for the element type alias, out of 6 versions.");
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

    /// <summary>
    ///     Sets the item's version dates, newest version first, starting at <paramref name="newest" /> and going back by <paramref name="step" />.
    /// </summary>
    private void SetVersionDatesNewestFirst(int elementId, DateTime newest, TimeSpan step)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var db = ScopeAccessor.AmbientScope!.Database;
        var syntax = db.SqlContext.SqlSyntax;
        var table = syntax.GetQuotedTableName("umbracoContentVersion");
        var id = syntax.GetQuotedColumnName("id");
        var nodeId = syntax.GetQuotedColumnName("nodeId");
        var versionDate = syntax.GetQuotedColumnName("versionDate");

        List<int> versionIds = db.Fetch<int>($"SELECT {id} FROM {table} WHERE {nodeId} = @0 ORDER BY {id} DESC", elementId);
        for (var i = 0; i < versionIds.Count; i++)
        {
            db.Execute($"UPDATE {table} SET {versionDate} = @0 WHERE {id} = @1", newest - (step * i), versionIds[i]);
        }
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
