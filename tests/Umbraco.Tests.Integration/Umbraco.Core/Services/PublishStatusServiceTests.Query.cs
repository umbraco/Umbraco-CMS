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
    private IPublishStatusQueryService PublishStatusQueryService => GetRequiredService<IPublishStatusQueryService>();

    [Test]
    public void When_Nothing_Is_Publised_All_Documents_Have_Unpublished_Status()
    {
        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage2.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage3.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Trashed.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage2.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage3.Key, UnusedCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Trashed.Key, UnusedCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Textpage.Key));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage.Key));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage2.Key));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage3.Key));

        });
    }

    [Test]
    public void Unpublish_Updates_Document_Path_Published_Status()
    {
        var grandchild = ContentBuilder.CreateSimpleContent(ContentType, "Grandchild", Subpage2.Id);

        var contentSchedule = ContentScheduleCollection.CreateWithEntry(DateTime.UtcNow.AddMinutes(-5), null);
        ContentService.Save(grandchild, -1, contentSchedule);

        var publishResults = ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);

        var subPage2FromDB = ContentService.GetById(Subpage2.Key);
        var publishResult = ContentService.Unpublish(subPage2FromDB);
        Assert.Multiple(() =>
        {
            Assert.IsTrue(publishResults.All(x => x.Result == PublishResultType.SuccessPublish));
            Assert.IsTrue(publishResult.Success);
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage2.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(grandchild.Key, DefaultCulture)); // grandchild is still published, but it will not be routable

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage2.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(grandchild.Key, UnusedCulture));

            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Textpage.Key));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage2.Key));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(grandchild.Key));
        });
    }

    [Test]
    public void Publish_Branch_Updates_Document_Path_Published_Status()
    {
        var publishResults = ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        Assert.Multiple(() =>
        {
            Assert.IsTrue(publishResults.All(x => x.Result == PublishResultType.SuccessPublish));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Subpage2.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Subpage3.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Trashed.Key, DefaultCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage2.Key, UnusedCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage3.Key, UnusedCulture));

            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Trashed.Key, UnusedCulture));

            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Textpage.Key));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage.Key));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage2.Key));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(Subpage3.Key));

            Assert.IsTrue(PublishStatusQueryService.HasPublishedAncestorPath(Textpage.Key));
            Assert.IsTrue(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key));
        });
    }

    [Test]
    public void Published_Document_With_UnPublished_Parent_Has_Unpublished_Path()
    {
        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, DefaultCulture));
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, DefaultCulture));
        });

        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, DefaultCulture));
        });

        ContentService.Unpublish(Textpage);

        // Unpublish the root item - the sub page will still be published but it won't have a published path.
        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, DefaultCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, DefaultCulture));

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
        ContentService.Save(root);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        ContentService.Save(child);

        IContent grandchild = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Grandchild EN")
            .WithCultureName("da-DK", "Grandchild DA")
            .WithParent(child)
            .Build();
        ContentService.Save(grandchild);

        ContentService.PublishBranch(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"]);

        // must refresh the child instance before unpublishing it, to reflect the state changes from the branch publish above
        child = ContentService.GetById(child.Key)!;
        ContentService.Unpublish(child, cultureToUnpublish);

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
        ContentService.Save(root);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        ContentService.Save(child);

        IContent grandchild = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Grandchild EN")
            .WithCultureName("da-DK", "Grandchild DA")
            .WithParent(child)
            .Build();
        ContentService.Save(grandchild);

        ContentService.PublishBranch(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"]);

        // must refresh the child instance before unpublishing it, to reflect the state changes from the branch publish above
        child = ContentService.GetById(child.Key)!;

        if (unpublishAllCulturesAtOnce)
        {
            ContentService.Unpublish(child);
        }
        else
        {
            ContentService.Unpublish(child, "en-US");

            // refresh again before unpublishing the last culture
            child = ContentService.GetById(child.Key)!;
            ContentService.Unpublish(child, "da-DK");
        }

        // refresh to get the latest state
        child = ContentService.GetById(child.Key)!;
        Assert.IsFalse(child.Published);
        Assert.IsEmpty(child.PublishedCultures);
        Assert.IsEmpty(child.PublishCultureInfos!);

        Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(child.Key, "en-US"));
        Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(child.Key, "da-DK"));
        Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(child.Key, Constants.System.InvariantCulture));

        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, "da-DK"));
        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, "en-US"));
        Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, Constants.System.InvariantCulture));
    }

    [Test]
    public async Task Unpublished_Variant_Document_With_Stale_Culture_Flags_Reports_No_Published_Cultures()
    {
        var languageService = GetRequiredService<ILanguageService>();
        var publishStatusManagementService = GetRequiredService<IPublishStatusManagementService>();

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
        ContentService.Save(root);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        ContentService.Save(child);

        var publishResults = ContentService.PublishBranch(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"]);
        Assert.IsTrue(publishResults.All(x => x.Success));

        // Unpublishing a mandatory culture unpublishes the whole document (umbracoDocument.published = 0)
        // while leaving other cultures' umbracoDocumentCultureVariation.published = 1.
        root = ContentService.GetById(root.Key)!;
        Assert.IsTrue(ContentService.Unpublish(root, "da-DK").Success);
        Assert.IsFalse(ContentService.GetById(root.Key)!.Published, "The document should be unpublished as a whole");
        Assert.AreEqual(1, CountCulturesFlaggedAsPublished(root.Id), "One culture should still be flagged as published");

        // The unpublish refreshed the status of the branch; a full load reads every document again.
        AssertRootIsUnpublishedAndHidesChild("after the branch refresh");
        await publishStatusManagementService.InitializeAsync(CancellationToken.None);
        AssertRootIsUnpublishedAndHidesChild("after a full load");

        void AssertRootIsUnpublishedAndHidesChild(string when) =>
            Assert.Multiple(() =>
            {
                Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(root.Key, "en-US"), when);
                Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(root.Key, Constants.System.InvariantCulture), when);
                Assert.IsFalse(PublishStatusQueryService.IsDocumentPublishedInAnyCulture(root.Key), when);
                Assert.IsFalse(PublishStatusQueryService.HasPublishedAncestorPath(child.Key), when);
            });
    }

    [Test]
    public async Task Unpublished_Document_Is_Not_Published_In_Any_Culture_After_A_Full_Load()
    {
        var publishResults = ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        Assert.IsTrue(publishResults.All(x => x.Success));
        Assert.IsTrue(ContentService.Unpublish(ContentService.GetById(Textpage.Key)!).Success);

        await GetRequiredService<IPublishStatusManagementService>().InitializeAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(PublishStatusQueryService.IsDocumentPublished(Textpage.Key, Constants.System.InvariantCulture));
            Assert.IsTrue(PublishStatusQueryService.IsDocumentPublished(Subpage.Key, Constants.System.InvariantCulture));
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
