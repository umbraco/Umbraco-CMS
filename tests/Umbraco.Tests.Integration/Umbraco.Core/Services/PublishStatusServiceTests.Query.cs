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
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage2.Key, DefaultCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage3.Key, DefaultCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublished(Trashed.Key, DefaultCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage2.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage3.Key, UnusedCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublished(Trashed.Key, UnusedCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Textpage.Key), Is.False);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage.Key), Is.False);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage2.Key), Is.False);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage3.Key), Is.False);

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
            Assert.That(publishResults.All(x => x.Result == PublishResultType.SuccessPublish), Is.True);
            Assert.That(publishResult.Success, Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture), Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage2.Key, DefaultCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(grandchild.Key, DefaultCulture), Is.True); // grandchild is still published, but it will not be routable

            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage2.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(grandchild.Key, UnusedCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Textpage.Key), Is.True);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage2.Key), Is.False);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(grandchild.Key), Is.True);
        });
    }

    [Test]
    public void Publish_Branch_Updates_Document_Path_Published_Status()
    {
        var publishResults = ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        Assert.Multiple(() =>
        {
            Assert.That(publishResults.All(x => x.Result == PublishResultType.SuccessPublish), Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture), Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture), Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage2.Key, DefaultCulture), Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage3.Key, DefaultCulture), Is.True);

            Assert.That(PublishStatusQueryService.IsPublished(Trashed.Key, DefaultCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage2.Key, UnusedCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage3.Key, UnusedCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublished(Trashed.Key, UnusedCulture), Is.False);

            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Textpage.Key), Is.True);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage.Key), Is.True);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage2.Key), Is.True);
            Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(Subpage3.Key), Is.True);

            Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(Textpage.Key), Is.True);
            Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key), Is.True);
        });
    }

    [Test]
    public void Published_Document_With_UnPublished_Parent_Has_Unpublished_Path()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture), Is.False);
        });

        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);

        Assert.Multiple(() =>
        {
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture), Is.True);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture), Is.True);
        });

        ContentService.Unpublish(Textpage);

        // Unpublish the root item - the sub page will still be published but it won't have a published path.
        Assert.Multiple(() =>
        {
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, DefaultCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, DefaultCulture), Is.True);

            Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key), Is.False);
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
        Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, publishedCulture), Is.True);
        Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, cultureToUnpublish), Is.False);
        Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, Constants.System.InvariantCulture), Is.True);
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
        Assert.That(child.Published, Is.False);
        Assert.That(child.PublishedCultures, Is.Empty);
        Assert.That(child.PublishCultureInfos!, Is.Empty);

        Assert.That(PublishStatusQueryService.IsPublished(child.Key, "en-US"), Is.False);
        Assert.That(PublishStatusQueryService.IsPublished(child.Key, "da-DK"), Is.False);
        Assert.That(PublishStatusQueryService.IsPublished(child.Key, Constants.System.InvariantCulture), Is.False);

        Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, "da-DK"), Is.False);
        Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, "en-US"), Is.False);
        Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(grandchild.Key, Constants.System.InvariantCulture), Is.False);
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
        ContentService.Save(root);

        IContent child = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Child EN")
            .WithCultureName("da-DK", "Child DA")
            .WithParent(root)
            .Build();
        ContentService.Save(child);

        var publishResults = ContentService.PublishBranch(root, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"]);
        Assert.That(publishResults.All(x => x.Success), Is.True);

        // Unpublishing a mandatory culture unpublishes the whole document (umbracoDocument.published = 0)
        // while leaving other cultures' umbracoDocumentCultureVariation.published = 1.
        root = ContentService.GetById(root.Key)!;
        Assert.That(ContentService.Unpublish(root, "da-DK").Success, Is.True);
        Assert.That(ContentService.GetById(root.Key)!.Published, Is.False, "The document should be unpublished as a whole");
        Assert.That(CountCulturesFlaggedAsPublished(root.Id), Is.EqualTo(1), "One culture should still be flagged as published");

        // The unpublish refreshed the status of the branch; a full load reads every document again.
        AssertRootIsUnpublishedAndHidesChild("after the branch refresh");
        await publishStatusManagementService.InitializeAsync(CancellationToken.None);
        AssertRootIsUnpublishedAndHidesChild("after a full load");

        void AssertRootIsUnpublishedAndHidesChild(string when) =>
            Assert.Multiple(() =>
            {
                Assert.That(PublishStatusQueryService.IsPublished(root.Key, "en-US"), Is.False, when);
                Assert.That(PublishStatusQueryService.IsPublished(root.Key, Constants.System.InvariantCulture), Is.False, when);
                Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(root.Key), Is.False, when);
                Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(child.Key), Is.False, when);
            });
    }

    [Test]
    public async Task Unpublished_Document_Is_Not_Published_In_Any_Culture_After_A_Full_Load()
    {
        var publishResults = ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        Assert.That(publishResults.All(x => x.Success), Is.True);
        Assert.That(ContentService.Unpublish(ContentService.GetById(Textpage.Key)!).Success, Is.True);

        await GetRequiredService<IDocumentPublishStatusManagementService>().InitializeAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(PublishStatusQueryService.IsPublished(Textpage.Key, Constants.System.InvariantCulture), Is.False);
            Assert.That(PublishStatusQueryService.IsPublished(Subpage.Key, Constants.System.InvariantCulture), Is.True);
            Assert.That(PublishStatusQueryService.HasPublishedAncestorPath(Subpage.Key, Constants.System.InvariantCulture), Is.False);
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
