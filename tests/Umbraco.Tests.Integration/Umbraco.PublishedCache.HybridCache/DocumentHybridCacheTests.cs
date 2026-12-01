using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentHybridCacheTests : UmbracoIntegrationTestWithContentEditing
{
    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
        builder.Services.AddSingleton(sp => new RestoreObservingNavigationManagementService(sp.GetRequiredService<DocumentNavigationService>()));
        builder.Services.AddUnique<IDocumentNavigationManagementService>(sp => sp.GetRequiredService<RestoreObservingNavigationManagementService>());
    }

    private IPublishedContentCache PublishedContentHybridCache => GetRequiredService<IPublishedContentCache>();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IDocumentCacheService DocumentCacheService => GetRequiredService<IDocumentCacheService>();

    private IDocumentPublishStatusQueryService PublishStatusQueryService => GetRequiredService<IDocumentPublishStatusQueryService>();

    private const string NewName = "New Name";
    private const string NewTitle = "New Title";

    [Test]
    public async Task Can_Get_Draft_Content_By_Id()
    {
        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(TextpageId, true);

        // Assert
        AssertTextPage(textPage);
    }

    [Test]
    public async Task Can_Get_Draft_Content_By_Key()
    {
        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(Textpage.Key.Value, true);

        // Assert
        AssertTextPage(textPage);
    }

    [Test]
    public async Task Can_Get_Published_Content_By_Id()
    {
        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId);

        // Assert
        AssertPublishedTextPage(textPage);
    }

    [Test]
    public async Task Can_Get_Published_Content_By_Key()
    {
        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value);

        // Assert
        AssertPublishedTextPage(textPage);
    }

    [Test]
    public async Task Can_Get_Draft_Of_Published_Content_By_Id()
    {
        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, true);

        // Assert
        AssertPublishedTextPage(textPage);
        Assert.IsFalse(textPage.IsPublished());
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Get_Unpublished_Content_By_Key(bool preview)
    {
        // Arrange
        var unpublishAttempt = await ContentPublishingService.UnpublishAsync(PublishedTextPage.Key.Value, null, Constants.Security.SuperUserKey);
        Assert.IsTrue(unpublishAttempt.Success);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, preview);

        // Assert
        if (preview)
        {
            Assert.IsNotNull(textPage);
            Assert.IsFalse(textPage.IsPublished());
        }
        else
        {
            Assert.IsNull(textPage);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Get_Unpublished_Content_By_Id(bool preview)
    {
        // Arrange
        var unpublishAttempt = await ContentPublishingService.UnpublishAsync(PublishedTextPage.Key.Value, null, Constants.Security.SuperUserKey);
        Assert.IsTrue(unpublishAttempt.Success);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, preview);

        // Assert
        if (preview)
        {
            Assert.IsNotNull(textPage);
            Assert.IsFalse(textPage.IsPublished());
        }
        else
        {
            Assert.IsNull(textPage);
        }
    }

    [Test]
    public async Task Can_Get_Draft_Of_Published_Content_By_Key()
    {
        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);

        // Assert
        AssertPublishedTextPage(textPage);
        Assert.IsFalse(textPage.IsPublished());
    }

    [Test]
    public async Task Filtering_By_IsPublished_In_Preview_Mode_Returns_Published_Content()
    {
        // Arrange - Initialize the publish status service to simulate production state
        // (in production, this runs at startup via PostRuntimePremigrationsUpgradeNotification)
        var publishStatusManagementService = GetRequiredService<IDocumentPublishStatusManagementService>();
        await publishStatusManagementService.InitializeAsync(CancellationToken.None);

        // PublishedTextPage is published, Textpage is draft-only (from base class setup)
        // Load both in preview mode (simulating a backoffice user viewing the frontend)
        var publishedPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, true);
        var unpublishedPage = await PublishedContentHybridCache.GetByIdAsync(TextpageId, true);

        Assert.IsNotNull(publishedPage);
        Assert.IsNotNull(unpublishedPage);

        var allPages = new[] { publishedPage!, unpublishedPage! };

        // Act - filter by IsPublished (the exact pattern that fails in Razor templates)
        var filteredPages = allPages.Where(x => x.IsPublished()).ToList();

        // Assert - only the published page should pass the filter
        Assert.AreEqual(1, filteredPages.Count);
        Assert.AreEqual(PublishedTextPage.Key!.Value, filteredPages[0].Key);
    }

    [Test]
    public async Task Can_Get_Updated_Draft_Content_By_Id()
    {
        // Arrange
        Textpage.Variants = [new() { Name = NewName }];
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = Textpage.Properties,
            Variants = Textpage.Variants,
            TemplateKey = Textpage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(Textpage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var updatedPage = await PublishedContentHybridCache.GetByIdAsync(TextpageId, true);

        // Assert
        Assert.AreEqual(NewName, updatedPage.Name);
    }

    [Test]
    public async Task Can_Get_Updated_Draft_Content_By_Key()
    {
        // Arrange
        Textpage.Variants = [new() { Name = NewName }];
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = Textpage.Properties,
            Variants = Textpage.Variants,
            TemplateKey = Textpage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(Textpage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var updatedPage = await PublishedContentHybridCache.GetByIdAsync(Textpage.Key.Value, true);

        // Assert
        Assert.AreEqual(NewName, updatedPage.Name);
    }

    [Test]
    [TestCase(true, true)]
    [TestCase(false, false)]
    // BETTER NAMING, CURRENTLY THIS IS TESTING BOTH THE PUBLISHED AND THE DRAFT OF THE PUBLISHED.
    public async Task Can_Get_Updated_Draft_Published_Content_By_Id(bool preview, bool result)
    {
        // Arrange
        PublishedTextPage.Variants = [new() { Name = NewName }];
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = PublishedTextPage.Properties,
            Variants = PublishedTextPage.Variants,
            TemplateKey = PublishedTextPage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(PublishedTextPage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, preview);

        // Assert
        Assert.AreEqual(result, NewName.Equals(textPage.Name));
    }

    [Test]
    [TestCase(true, true)]
    [TestCase(false, false)]
    // BETTER NAMING, CURRENTLY THIS IS TESTING BOTH THE PUBLISHED AND THE DRAFT OF THE PUBLISHED.
    public async Task Can_Get_Updated_Draft_Published_Content_By_Key(bool preview, bool result)
    {
        // Arrange
        PublishedTextPage.Variants = [new() { Name = NewName }];
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = PublishedTextPage.Properties,
            Variants = PublishedTextPage.Variants,
            TemplateKey = PublishedTextPage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(PublishedTextPage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, preview);

        // Assert
        Assert.AreEqual(result, NewName.Equals(textPage.Name));
    }

    [Test]
    public async Task Can_Get_Draft_Content_Property_By_Id()
    {
        // Arrange
        var titleValue = Textpage.Properties.First(x => x.Alias == "title").Value;

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(TextpageId, true);

        // Assert
        Assert.AreEqual(titleValue, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Draft_Content_Property_By_Key()
    {
        // Arrange
        var titleValue = Textpage.Properties.First(x => x.Alias == "title").Value;

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(Textpage.Key.Value, true);

        // Assert
        Assert.AreEqual(titleValue, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Published_Content_Property_By_Id()
    {
        // Arrange
        var titleValue = PublishedTextPage.Properties.First(x => x.Alias == "title").Value;

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, true);

        // Assert
        Assert.AreEqual(titleValue, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Published_Content_Property_By_Key()
    {
        // Arrange
        var titleValue = PublishedTextPage.Properties.First(x => x.Alias == "title").Value;

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);

        // Assert
        Assert.AreEqual(titleValue, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Draft_Of_Published_Content_Property_By_Id()
    {
        // Arrange
        var titleValue = PublishedTextPage.Properties.First(x => x.Alias == "title").Value;

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, true);

        // Assert
        Assert.AreEqual(titleValue, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Draft_Of_Published_Content_Property_By_Key()
    {
        // Arrange
        var titleValue = PublishedTextPage.Properties.First(x => x.Alias == "title").Value;

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);

        // Assert
        Assert.AreEqual(titleValue, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Updated_Draft_Content_Property_By_Id()
    {
        // Arrange
        Textpage.Properties.First(x => x.Alias == "title").Value = NewTitle;
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = Textpage.Properties,
            Variants = Textpage.Variants,
            TemplateKey = Textpage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(Textpage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(TextpageId, true);

        // Assert
        Assert.AreEqual(NewTitle, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Updated_Draft_Content_Property_By_Key()
    {
        // Arrange
        Textpage.Properties.First(x => x.Alias == "title").Value = NewTitle;
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = Textpage.Properties,
            Variants = Textpage.Variants,
            TemplateKey = Textpage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(Textpage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(Textpage.Key.Value, true);

        // Assert
        Assert.AreEqual(NewTitle, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Updated_Published_Content_Property_By_Id()
    {
        // Arrange
        PublishedTextPage.Properties.First(x => x.Alias == "title").Value = NewTitle;
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = PublishedTextPage.Properties,
            Variants = PublishedTextPage.Variants,
            TemplateKey = PublishedTextPage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(PublishedTextPage.Key.Value, updateModel, Constants.Security.SuperUserKey);
        await ContentPublishingService.PublishAsync(
            PublishedTextPage.Key.Value,
            [new CulturePublishScheduleModel { Culture = "*" }],
            Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);

        // Assert
        Assert.AreEqual(NewTitle, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Get_Updated_Published_Content_Property_By_Key()
    {
        // Arrange
        PublishedTextPage.Properties.First(x => x.Alias == "title").Value = NewTitle;
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = PublishedTextPage.Properties,
            Variants = PublishedTextPage.Variants,
            TemplateKey = PublishedTextPage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(PublishedTextPage.Key.Value, updateModel, Constants.Security.SuperUserKey);
        await ContentPublishingService.PublishAsync(
            PublishedTextPage.Key.Value,
            [new CulturePublishScheduleModel { Culture = "*" }],
            Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value);

        // Assert
        Assert.AreEqual(NewTitle, textPage.Value("title"));
    }

    [Test]
    [TestCase(true, "New Title")]
    [TestCase(false, "Welcome to our Home page")]
    public async Task Can_Get_Updated_Draft_Of_Published_Content_Property_By_Id(bool preview, string titleName)
    {
        // Arrange
        PublishedTextPage.Properties.First(x => x.Alias == "title").Value = NewTitle;
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = PublishedTextPage.Properties,
            Variants = PublishedTextPage.Variants,
            TemplateKey = PublishedTextPage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(PublishedTextPage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, preview);

        // Assert
        Assert.AreEqual(titleName, textPage.Value("title"));
    }

    [Test]
    [TestCase(true, "New Name")]
    [TestCase(false, "Welcome to our Home page")]
    public async Task Can_Get_Updated_Draft_Of_Published_Content_Property_By_Key(bool preview, string titleName)
    {
        // Arrange
        PublishedTextPage.Properties.First(x => x.Alias == "title").Value = titleName;
        ContentUpdateModel updateModel = new ContentUpdateModel
        {
            Properties = PublishedTextPage.Properties,
            Variants = PublishedTextPage.Variants,
            TemplateKey = PublishedTextPage.TemplateKey,
        };
        await ContentEditingService.UpdateAsync(PublishedTextPage.Key.Value, updateModel, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);

        // Assert
        Assert.AreEqual(titleName, textPage.Value("title"));
    }

    [Test]
    public async Task Can_Not_Get_Deleted_Content_By_Id()
    {
        // Arrange
        var content = await PublishedContentHybridCache.GetByIdAsync(Subpage1Id, true);
        Assert.IsNotNull(content);
        await ContentEditingService.DeleteAsync(Subpage1.Key.Value, Constants.Security.SuperUserKey);

        // Act
        var textPagePublishedContent = await PublishedContentHybridCache.GetByIdAsync(Subpage1Id, false);

        var textPage = await PublishedContentHybridCache.GetByIdAsync(Subpage1Id, true);

        // Assert
        Assert.IsNull(textPage);
    }

    [Test]
    public async Task Can_Not_Get_Deleted_Content_By_Key()
    {
        // Arrange
        await PublishedContentHybridCache.GetByIdAsync(Subpage1.Key.Value, true);
        var hasContent = await PublishedContentHybridCache.GetByIdAsync(Subpage1Id, true);
        Assert.IsNotNull(hasContent);
        await ContentEditingService.DeleteAsync(Subpage1.Key.Value, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(Subpage1.Key.Value, true);

        // Assert
        Assert.IsNull(textPage);
    }

    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Not_Get_Deleted_Published_Content_By_Id(bool preview)
    {
        // Arrange
        await ContentEditingService.DeleteAsync(PublishedTextPage.Key.Value, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, preview);

        // Assert
        Assert.IsNull(textPage);
    }

    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Not_Get_Deleted_Published_Content_By_Key(bool preview)
    {
        // Arrange
        await ContentEditingService.DeleteAsync(PublishedTextPage.Key.Value, Constants.Security.SuperUserKey);

        // Act
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, preview);

        // Assert
        Assert.IsNull(textPage);
    }

    [Test]
    public async Task Can_Get_Published_Content_By_Id_After_Previous_Check_Where_Not_Found()
    {
        // Arrange
        var testPageKey = Guid.NewGuid();

        // Act & Assert
        // - assert we cannot get the content that doesn't yet exist from the cache
        var testPage = await PublishedContentHybridCache.GetByIdAsync(testPageKey);
        Assert.IsNull(testPage);

        testPage = await PublishedContentHybridCache.GetByIdAsync(testPageKey);
        Assert.IsNull(testPage);

        // - create and publish the content
        var testPageContent = ContentEditingBuilder.CreateBasicContent(ContentType.Key, testPageKey);
        var createResult = await ContentEditingService.CreateAsync(testPageContent, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success);
        var publishResult = await ContentPublishingService.PublishAsync(testPageKey, CultureAndSchedule, Constants.Security.SuperUserKey);
        Assert.IsTrue(publishResult.Success);

        // - assert we can now get the content from the cache
        testPage = await PublishedContentHybridCache.GetByIdAsync(testPageKey);
        Assert.IsNotNull(testPage);
    }

    [Test]
    public async Task Can_Get_Published_Content_By_Id_After_Previous_Exists_Check()
    {
        // Act
        var hasContentForTextPageCached = await DocumentCacheService.HasContentByIdAsync(PublishedTextPageId);
        Assert.IsTrue(hasContentForTextPageCached);
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId);

        // Assert
        AssertPublishedTextPage(textPage);
    }

    [Test]
    public async Task Can_Do_Exists_Check_On_Created_Published_Content()
    {
        var testPageKey = Guid.NewGuid();
        var testPageContent = ContentEditingBuilder.CreateBasicContent(ContentType.Key, testPageKey);
        var createResult = await ContentEditingService.CreateAsync(testPageContent, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success);
        var publishResult = await ContentPublishingService.PublishAsync(testPageKey, CultureAndSchedule, Constants.Security.SuperUserKey);
        Assert.IsTrue(publishResult.Success);

        var testPage = await PublishedContentHybridCache.GetByIdAsync(testPageKey);
        Assert.IsNotNull(testPage);

        var hasContentForTextPageCached = await DocumentCacheService.HasContentByIdAsync(testPage.Id);
        Assert.IsTrue(hasContentForTextPageCached);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Cannot_Get_Trashed_Content_By_Key(bool preview)
    {
        // Arrange - Verify published content is in cache
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, preview);
        Assert.IsNotNull(textPage, "Content should be in cache before trashing");

        // Act - Trash the document (move to recycle bin)
        var trashResult = await ContentEditingService.MoveToRecycleBinAsync(PublishedTextPage.Key.Value, Constants.Security.SuperUserKey);
        Assert.IsTrue(trashResult.Success);

        // Assert - Content should no longer be in the cache
        var trashedPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, preview);
        Assert.IsNull(trashedPage, "Trashed content should not be in cache");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Cannot_Get_Trashed_Content_By_Id(bool preview)
    {
        // Arrange - Verify published content is in cache
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, preview);
        Assert.IsNotNull(textPage, "Content should be in cache before trashing");

        // Act - Trash the document (move to recycle bin)
        var trashResult = await ContentEditingService.MoveToRecycleBinAsync(PublishedTextPage.Key.Value, Constants.Security.SuperUserKey);
        Assert.IsTrue(trashResult.Success);

        // Assert - Content should no longer be in the cache
        var trashedPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPageId, preview);
        Assert.IsNull(trashedPage, "Trashed content should not be in cache");
    }

    [Test]
    public async Task Restored_Content_Is_Available_In_Draft_Cache()
    {
        // Arrange - Verify published content is in cache, then trash it
        var textPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);
        Assert.IsNotNull(textPage, "Content should be in cache before trashing");

        var trashResult = await ContentEditingService.MoveToRecycleBinAsync(PublishedTextPage.Key.Value, Constants.Security.SuperUserKey);
        Assert.IsTrue(trashResult.Success);

        var trashedPage = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);
        Assert.IsNull(trashedPage, "Trashed content should not be in cache");

        // Act - Restore to root (original location)
        var restoreResult = await ContentEditingService.RestoreAsync(PublishedTextPage.Key.Value, null, Constants.Security.SuperUserKey, includeDescendants: true);
        Assert.IsTrue(restoreResult.Success);

        // Assert - Restored content should be back in the draft cache, but not republished automatically
        var restoredDraft = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, true);
        Assert.IsNotNull(restoredDraft, "Restored content should be in the draft cache");

        var restoredPublished = await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value, false);
        Assert.IsNull(restoredPublished, "Restored content should not be in the published cache until it is republished");
    }

    [Test]
    public async Task Restored_Published_Descendants_Return_To_Published_Cache_When_Parent_Is_Republished()
    {
        Guid childKey = await CreatePublishedChildAsync("Published Child");
        Assert.IsNotNull(await PublishedContentHybridCache.GetByIdAsync(childKey), "Child should be published before trashing");

        await TrashPublishedTextPageAsync();
        Assert.IsNull(await PublishedContentHybridCache.GetByIdAsync(childKey), "Trashed child should not be in the published cache");

        await RestorePublishedTextPageAsync(includeDescendants: true);
        Assert.IsNull(await PublishedContentHybridCache.GetByIdAsync(childKey), "Child should stay hidden while its restored parent is unpublished");

        await RepublishPublishedTextPageAsync();

        var restoredChild = await PublishedContentHybridCache.GetByIdAsync(childKey);
        Assert.IsNotNull(restoredChild, "Restored published child should be back in the published cache once its parent is republished");
        Assert.AreEqual("Published Child", restoredChild!.Name);
    }

    [Test]
    public async Task Restored_Published_Descendant_Stays_Hidden_While_The_Restore_Is_Refreshed()
    {
        Guid childKey = await CreatePublishedChildAsync("Published Child");
        await TrashPublishedTextPageAsync();

        var restoreSeen = false;
        IPublishedContent? childOnRestore = null;
        GetRequiredService<RestoreObservingNavigationManagementService>().RestoredFromBin = restoredKey =>
        {
            if (restoredKey == PublishedTextPage.Key)
            {
                restoreSeen = true;
                childOnRestore = PublishedContentHybridCache.GetById(childKey);
            }
        };

        await RestorePublishedTextPageAsync(includeDescendants: true);

        Assert.IsTrue(restoreSeen, "The cache refresher should restore the branch in navigation");
        Assert.IsNull(childOnRestore, "The child should stay hidden once navigation has it back under its restored, unpublished parent");
    }

    [Test]
    public async Task Descendant_Unpublished_In_Recycle_Bin_Stays_Out_Of_Published_Cache_When_Parent_Is_Restored_And_Republished()
    {
        Guid childKey = await CreatePublishedChildAsync("Published Child");
        await TrashPublishedTextPageAsync();
        Assert.AreEqual(1, await CountPublishedDatabaseCacheRecordsAsync(childKey), "The child's published record should still be there after the move to the recycle bin");

        var unpublishChildResult = await ContentPublishingService.UnpublishAsync(childKey, null, Constants.Security.SuperUserKey);
        Assert.IsTrue(unpublishChildResult.Success);
        Assert.AreEqual(0, await CountPublishedDatabaseCacheRecordsAsync(childKey), "Unpublishing in the recycle bin should remove the child's published record");

        await RestorePublishedTextPageAsync(includeDescendants: true);
        await RepublishPublishedTextPageAsync();

        Assert.IsNull(await PublishedContentHybridCache.GetByIdAsync(childKey), "A child unpublished while in the recycle bin should not return to the published cache");
    }

    [Test]
    public async Task Published_Content_Restored_Without_Descendants_Is_Unpublished()
    {
        await CreateChildAsync("Unpublished Child");
        await TrashPublishedTextPageAsync();
        await RestorePublishedTextPageAsync(includeDescendants: false);

        Assert.IsFalse(PublishStatusQueryService.IsPublishedInAnyCulture(PublishedTextPage.Key!.Value), "Restored content should not be reported as published until it is republished");
        Assert.IsNull(await PublishedContentHybridCache.GetByIdAsync(PublishedTextPage.Key.Value), "Restored content should not be in the published cache until it is republished");
    }

    private async Task<Guid> CreateChildAsync(string name)
    {
        var child = ContentEditingBuilder.CreateSimpleContent(ContentType.Key, name, PublishedTextPage.Key);
        var createChildResult = await ContentEditingService.CreateAsync(child, Constants.Security.SuperUserKey);
        Assert.IsTrue(createChildResult.Success);
        return child.Key!.Value;
    }

    private async Task<Guid> CreatePublishedChildAsync(string name)
    {
        Guid childKey = await CreateChildAsync(name);
        var publishChildResult = await ContentPublishingService.PublishAsync(childKey, CultureAndSchedule, Constants.Security.SuperUserKey);
        Assert.IsTrue(publishChildResult.Success);
        return childKey;
    }

    private async Task TrashPublishedTextPageAsync()
    {
        var trashResult = await ContentEditingService.MoveToRecycleBinAsync(PublishedTextPage.Key!.Value, Constants.Security.SuperUserKey);
        Assert.IsTrue(trashResult.Success);
    }

    private async Task RestorePublishedTextPageAsync(bool includeDescendants)
    {
        var restoreResult = await ContentEditingService.RestoreAsync(PublishedTextPage.Key!.Value, null, Constants.Security.SuperUserKey, includeDescendants: includeDescendants);
        Assert.IsTrue(restoreResult.Success);
    }

    private async Task RepublishPublishedTextPageAsync()
    {
        var republishResult = await ContentPublishingService.PublishAsync(PublishedTextPage.Key!.Value, CultureAndSchedule, Constants.Security.SuperUserKey);
        Assert.IsTrue(republishResult.Success);
    }

    private async Task<int> CountPublishedDatabaseCacheRecordsAsync(Guid documentKey)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        Attempt<int> idLookup = await GetRequiredService<IIdKeyMap>().GetIdForKeyAsync(documentKey, UmbracoObjectTypes.Document);
        Assert.IsTrue(idLookup.Success, "The document should resolve to a node ID");
        var nodeId = idLookup.Result;
        var selectSql = GetRequiredService<ISqlContext>().Sql()
            .SelectCount()
            .From<ContentNuDto>()
            .Where<ContentNuDto>(x => x.NodeId == nodeId && x.Published);
        return ScopeAccessor.AmbientScope!.Database.ExecuteScalar<int>(selectSql);
    }

    private void AssertTextPage(IPublishedContent textPage)
    {
        Assert.Multiple(() =>
        {
            Assert.IsNotNull(textPage);
            Assert.AreEqual(Textpage.Key, textPage.Key);
            Assert.AreEqual(Textpage.ContentTypeKey, textPage.ContentType.Key);
            Assert.AreEqual(Textpage.Variants.Single().Name, textPage.Name);
        });

        AssertProperties(Textpage.Properties, textPage.Properties);
    }

    private void AssertPublishedTextPage(IPublishedContent textPage)
    {
        Assert.Multiple(() =>
        {
            Assert.IsNotNull(textPage);
            Assert.AreEqual(PublishedTextPage.Key, textPage.Key);
            Assert.AreEqual(PublishedTextPage.ContentTypeKey, textPage.ContentType.Key);
            Assert.AreEqual(PublishedTextPage.Variants.Single().Name, textPage.Name);
        });

        AssertProperties(PublishedTextPage.Properties, textPage.Properties);
    }

    private void AssertProperties(IEnumerable<PropertyValueModel> propertyCollection, IEnumerable<IPublishedProperty> publishedProperties)
    {
        foreach (var prop in propertyCollection)
        {
            AssertProperty(prop, publishedProperties.First(x => x.Alias == prop.Alias));
        }
    }

    private void AssertProperty(PropertyValueModel property, IPublishedProperty publishedProperty)
    {
        Assert.Multiple(() =>
        {
            Assert.AreEqual(property.Alias, publishedProperty.Alias);
            Assert.AreEqual(property.Value, publishedProperty.GetSourceValue());
        });
    }

    /// <summary>
    /// Runs a callback after navigation restores a node from the recycle bin, which the cache refresher does while
    /// it handles the restore.
    /// </summary>
    internal sealed class RestoreObservingNavigationManagementService(IDocumentNavigationManagementService inner) : IDocumentNavigationManagementService
    {
        public Action<Guid>? RestoredFromBin { get; set; }

        public bool RestoreFromBin(Guid key, Guid? targetParentKey = null)
        {
            var restored = inner.RestoreFromBin(key, targetParentKey);
            RestoredFromBin?.Invoke(key);
            return restored;
        }

        public Task RebuildAsync() => inner.RebuildAsync();

        public bool MoveToBin(Guid key) => inner.MoveToBin(key);

        public bool Add(Guid key, Guid contentTypeKey, Guid? parentKey = null, int? sortOrder = null) => inner.Add(key, contentTypeKey, parentKey, sortOrder);

        public bool Move(Guid key, Guid? targetParentKey = null) => inner.Move(key, targetParentKey);

        public bool UpdateSortOrder(Guid key, int newSortOrder) => inner.UpdateSortOrder(key, newSortOrder);

        public Task RebuildBinAsync() => inner.RebuildBinAsync();

        public bool RemoveFromBin(Guid key) => inner.RemoveFromBin(key);
    }
}
