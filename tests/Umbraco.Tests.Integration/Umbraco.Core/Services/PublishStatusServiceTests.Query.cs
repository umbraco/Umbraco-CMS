using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

internal sealed partial class PublishStatusServiceTests
{
    private IDocumentPublishStatusQueryService PublishStatusQueryService => GetRequiredService<IDocumentPublishStatusQueryService>();

    [Test]
    public void When_Nothing_Is_Publised_All_Documents_Have_Unpublished_Status()
    {
        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage2.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage3.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Trashed.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage2.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage3.Key, UnusedCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Trashed.Key, UnusedCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(Textpage.Key));
            Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage.Key));
            Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage2.Key));
            Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage3.Key));

        });
    }

    [Test]
    public async Task Unpublish_Updates_Document_Path_Published_Status()
    {
        var grandchild = ContentBuilder.CreateSimpleContent(ContentType, "Grandchild", Subpage2.Id);

        var contentSchedule = ContentScheduleCollection.CreateWithEntry(DateTime.UtcNow.AddMinutes(-5), null);
        await ContentService.SaveAsync(grandchild, Constants.Security.SuperUserKey, contentSchedule, CancellationToken.None);

        var publishResults = await ContentService.PublishBranchAsync(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);

        var subPage2FromDB = ContentService.GetByIdAsync(Subpage2.Key, CancellationToken.None).GetAwaiter().GetResult();
        var publishResult = await ContentService.UnpublishAsync(subPage2FromDB, "*", Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.IsTrue(publishResults.All(x => x.Result == PublishResultType.SuccessPublish));
            Assert.IsTrue(publishResult.Success);
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage2.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(grandchild.Key, DefaultCulture)); // grandchild is still published, but it will not be routable

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage2.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(grandchild.Key, UnusedCulture));

            Assert.IsTrue(PublishStatusQueryService.IsPublishedInAnyCulture(Textpage.Key));
            Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage2.Key));
            Assert.IsTrue(PublishStatusQueryService.IsPublishedInAnyCulture(grandchild.Key));
        });
    }

    [Test]
    public async Task Publish_Branch_Updates_Document_Path_Published_Status()
    {
        var publishResults = await ContentService.PublishBranchAsync(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.IsTrue(publishResults.All(x => x.Result == PublishResultType.SuccessPublish));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Subpage2.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Subpage3.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Trashed.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage2.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage3.Key, UnusedCulture));

            Assert.IsFalse(PublishStatusQueryService.IsPublished(Trashed.Key, UnusedCulture));

            Assert.IsTrue(PublishStatusQueryService.IsPublishedInAnyCulture(Textpage.Key));
            Assert.IsTrue(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage.Key));
            Assert.IsTrue(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage2.Key));
            Assert.IsTrue(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage3.Key));

            Assert.IsTrue(PublishStatusQueryService.HasPublishedAncestorPath(Textpage.Key));
            Assert.IsTrue(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key));
        });
    }

    [Test]
    public async Task Published_Document_With_UnPublished_Parent_Has_Unpublished_Path()
    {
        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture));
        });

        await ContentService.PublishBranchAsync(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture));
        });

        await ContentService.UnpublishAsync(Textpage, "*", Constants.Security.SuperUserKey, CancellationToken.None);

        // Unpublish the root item - the sub page will still be published but it won't have a published path.
        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key));
        });
    }

    [TestCase("en-US")]
    [TestCase("da-DK")]
    public async Task Unpublished_Document_Culture_Yields_Correct_Published_Ancestor_Path(string cultureToUnpublish)
    {
        await GetRequiredService<ILanguageService>()
            .CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

        var contentTypeKey = Guid.NewGuid();
        var contentType = new ContentTypeBuilder()
            .WithKey(contentTypeKey)
            .WithAlias("variant")
            .WithContentVariation(ContentVariation.Culture)
            .WithAllowAsRoot(true)
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        contentType.AllowedContentTypes = [new ContentTypeSort(contentTypeKey, 1, "variant")];
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);

        IContent root = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Root EN")
            .WithCultureName("da-DK", "Root DA")
            .Build();
        await ContentService.SaveAsync(root, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        await ContentService.SaveAsync(child, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent grandchild = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Grandchild EN")
            .WithCultureName("da-DK", "Grandchild DA")
            .WithParent(child)
            .Build();
        await ContentService.SaveAsync(grandchild, Constants.Security.SuperUserKey, null, CancellationToken.None);

        await ContentService.PublishBranchAsync(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"], Constants.Security.SuperUserKey, CancellationToken.None);

        // must refresh the child instance before unpublishing it, to reflect the state changes from the branch publish above
        child = (await ContentService.GetByIdAsync(child.Key, CancellationToken.None))!;
        await ContentService.UnpublishAsync(child, cultureToUnpublish, Constants.Security.SuperUserKey, CancellationToken.None);

        var publishedCulture = cultureToUnpublish is "en-US" ? "da-DK" : "en-US";
        Assert.IsTrue(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, publishedCulture));
        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, cultureToUnpublish));
        Assert.IsTrue(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, Constants.System.InvariantCulture));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Fully_Unpublished_Culture_Variant_Document_Tracks_Unpublished_State_For_All_Cultures(bool unpublishAllCulturesAtOnce)
    {
        await GetRequiredService<ILanguageService>()
            .CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

        var contentTypeKey = Guid.NewGuid();
        var contentType = new ContentTypeBuilder()
            .WithKey(contentTypeKey)
            .WithAlias("variant")
            .WithContentVariation(ContentVariation.Culture)
            .WithAllowAsRoot(true)
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        contentType.AllowedContentTypes = [new ContentTypeSort(contentTypeKey, 1, "variant")];
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);

        IContent root = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Root EN")
            .WithCultureName("da-DK", "Root DA")
            .Build();
        await ContentService.SaveAsync(root, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        await ContentService.SaveAsync(child, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent grandchild = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Grandchild EN")
            .WithCultureName("da-DK", "Grandchild DA")
            .WithParent(child)
            .Build();
        await ContentService.SaveAsync(grandchild, Constants.Security.SuperUserKey, null, CancellationToken.None);

        await ContentService.PublishBranchAsync(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"], Constants.Security.SuperUserKey, CancellationToken.None);

        // must refresh the child instance before unpublishing it, to reflect the state changes from the branch publish above
        child = (await ContentService.GetByIdAsync(child.Key, CancellationToken.None))!;

        if (unpublishAllCulturesAtOnce)
        {
            await ContentService.UnpublishAsync(child, "*", Constants.Security.SuperUserKey, CancellationToken.None);
        }
        else
        {
            await ContentService.UnpublishAsync(child, "en-US", Constants.Security.SuperUserKey, CancellationToken.None);

            // refresh again before unpublishing the last culture
            child = (await ContentService.GetByIdAsync(child.Key, CancellationToken.None))!;
            await ContentService.UnpublishAsync(child, "da-DK", Constants.Security.SuperUserKey, CancellationToken.None);
        }

        // refresh to get the latest state
        child = (await ContentService.GetByIdAsync(child.Key, CancellationToken.None))!;
        Assert.IsFalse(child.Published);
        Assert.IsEmpty(child.PublishedCultures);
        Assert.IsEmpty(child.PublishCultureInfos!);

        Assert.IsFalse(PublishStatusQueryService.IsPublished(child.Key, "en-US"));
        Assert.IsFalse(PublishStatusQueryService.IsPublished(child.Key, "da-DK"));
        Assert.IsFalse(PublishStatusQueryService.IsPublished(child.Key, Constants.System.InvariantCulture));

        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, "da-DK"));
        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, "en-US"));
        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, Constants.System.InvariantCulture));
    }

    [Test]
    public async Task Unpublished_Variant_Document_With_Stale_Culture_Flags_Reports_No_Published_Cultures()
    {
        var languageService = GetRequiredService<ILanguageService>();
        var publishStatusManagementService = GetRequiredService<IDocumentPublishStatusManagementService>();

        await languageService.CreateAsync(
            new LanguageBuilder().WithCultureInfo("da-DK").WithIsMandatory(true).Build(),
            Constants.Security.SuperUserKey);

        var contentTypeKey = Guid.NewGuid();
        IContentType contentType = new ContentTypeBuilder()
            .WithKey(contentTypeKey)
            .WithAlias("mandatoryVariant")
            .WithContentVariation(ContentVariation.Culture)
            .WithAllowAsRoot(true)
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        contentType.AllowedContentTypes = [new ContentTypeSort(contentTypeKey, 1, "mandatoryVariant")];
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);

        IContent root = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Root EN")
            .WithCultureName("da-DK", "Root DA")
            .Build();
        await ContentService.SaveAsync(root, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        await ContentService.SaveAsync(child, Constants.Security.SuperUserKey, null, CancellationToken.None);

        var publishResults = await ContentService.PublishBranchAsync(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"], Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.IsTrue(publishResults.All(x => x.Success));

        // Unpublishing a mandatory culture unpublishes the whole document (umbracoDocument.published = 0)
        // while leaving other cultures' umbracoDocumentCultureVariation.published = 1.
        root = (await ContentService.GetByIdAsync(root.Key, CancellationToken.None))!;
        Assert.IsTrue((await ContentService.UnpublishAsync(root, "da-DK", Constants.Security.SuperUserKey, CancellationToken.None)).Success);
        Assert.IsFalse((await ContentService.GetByIdAsync(root.Key, CancellationToken.None))!.Published, "The document should be unpublished as a whole");
        Assert.AreEqual(1, CountCulturesFlaggedAsPublished(root.Id), "One culture should still be flagged as published");

        // The unpublish refreshed the status of the branch; a full load reads every document again.
        AssertRootIsUnpublishedAndHidesChild("after the branch refresh");
        await publishStatusManagementService.InitializeAsync(CancellationToken.None);
        AssertRootIsUnpublishedAndHidesChild("after a full load");

        void AssertRootIsUnpublishedAndHidesChild(string when) =>
            Assert.Multiple(() =>
            {
                Assert.IsFalse(PublishStatusQueryService.IsPublished(root.Key, "en-US"), when);
                Assert.IsFalse(PublishStatusQueryService.IsPublished(root.Key, Constants.System.InvariantCulture), when);
                Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(root.Key), when);
                Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(child.Key), when);
            });
    }

    [Test]
    public async Task Unpublished_Document_Is_Not_Published_In_Any_Culture_After_A_Full_Load()
    {
        var publishResults = await ContentService.PublishBranchAsync(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.IsTrue(publishResults.All(x => x.Success));
        IContent textpage = (await ContentService.GetByIdAsync(Textpage.Key, CancellationToken.None))!;
        Assert.IsTrue((await ContentService.UnpublishAsync(textpage, null, Constants.Security.SuperUserKey, CancellationToken.None)).Success);

        await GetRequiredService<IDocumentPublishStatusManagementService>().InitializeAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsPublished(Textpage.Key, Constants.System.InvariantCulture));
            Assert.IsTrue(PublishStatusQueryService.IsPublished(Subpage.Key, Constants.System.InvariantCulture));
            Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key, Constants.System.InvariantCulture));
        });
    }

    private int CountCulturesFlaggedAsPublished(int nodeId)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var selectSql = GetRequiredService<ISqlContext>().Sql()
            .SelectCount()
            .From<DocumentCultureVariationDto>()
            .Where<DocumentCultureVariationDto>(x => x.NodeId == nodeId && x.Published);
        return ScopeAccessor.AmbientScope!.Database.ExecuteScalar<int>(selectSql);
    }
}
