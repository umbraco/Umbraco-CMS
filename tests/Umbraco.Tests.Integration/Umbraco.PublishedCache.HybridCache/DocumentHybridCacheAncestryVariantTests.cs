using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.ContentTypeEditing;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.TestHelpers;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentHybridCacheAncestryVariantTests : UmbracoIntegrationTest
{
    private string _englishIsoCode = "en-US";
    private string _danishIsoCode = "da-DK";
    private string _variantTitleAlias = "variantTitle";
    private string _variantTitleName = "Variant Title";
    private string _invariantTitleAlias = "invariantTitle";
    private string _invariantTitleName = "Invariant Title";

    private IContent rootContent;
    private IContent childNode;
    private IContent grandChildNode;

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private IContentTypeEditingService ContentTypeEditingService => GetRequiredService<IContentTypeEditingService>();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IEntityService EntityService => GetRequiredService<IEntityService>();

    private IPublishedContentCache PublishedContentCache => GetRequiredService<IPublishedContentCache>();

    private IDocumentPublishStatusQueryService PublishStatusQueryService => GetRequiredService<IDocumentPublishStatusQueryService>();

    private IDocumentPublishStatusManagementService PublishStatusManagementService => GetRequiredService<IDocumentPublishStatusManagementService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
    }

    [SetUp]
    public new async Task Setup() => await CreateTestData();

    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public async Task AllCulturesUnpublished(bool preview)
    {
        // Publish branch in all cultures
        var publishAttempt = await ContentPublishingService.PublishBranchAsync(rootContent.Key, [_englishIsoCode, _danishIsoCode], PublishBranchFilter.IncludeUnpublished, Constants.Security.SuperUserKey, false);
        Assert.That(publishAttempt.Success, Is.True);
        Assert.That(publishAttempt.Result.SucceededItems.Count(), Is.EqualTo(3));

        // Unpublish all cultures in child
        var unpublishAttempt = await ContentPublishingService.UnpublishAsync(childNode.Key, new HashSet<string>([_englishIsoCode, _danishIsoCode]), Constants.Security.SuperUserKey);
        Assert.That(unpublishAttempt.Success, Is.True);

        var publishedGrandChild = await PublishedContentCache.GetByIdAsync(grandChildNode.Key, preview);

        if (preview)
        {
            CacheTestsHelper.AssertPage(grandChildNode, publishedGrandChild, false);
        }
        else
        {
            Assert.That(publishedGrandChild, Is.Null);
        }
    }

    [Test]
    public async Task SingleCultureUnpublished()
    {
        var publishAttempt = await ContentPublishingService.PublishBranchAsync(rootContent.Key, [_englishIsoCode, _danishIsoCode], PublishBranchFilter.All, Constants.Security.SuperUserKey, false);
        Assert.That(publishAttempt.Success, Is.True);
        Assert.That(publishAttempt.Result.SucceededItems.Count(), Is.EqualTo(3));

        // Unpublish only english culture
        var unpublishAttempt = await ContentPublishingService.UnpublishAsync(childNode.Key, new HashSet<string> { _englishIsoCode }, Constants.Security.SuperUserKey);
        Assert.That(unpublishAttempt.Success, Is.True);

        var publishedGrandChild = await PublishedContentCache.GetByIdAsync(grandChildNode.Key, false);
        CacheTestsHelper.AssertPage(grandChildNode, publishedGrandChild, false);
        Assert.That(publishedGrandChild!.IsPublished(_danishIsoCode), Is.True);
    }

    [Test]
    public async Task SingleCulturePublished()
    {
        var publishAttempt = await ContentPublishingService.PublishAsync(
            rootContent.Key,
            new List<CulturePublishScheduleModel>
            {
                new() { Culture = _danishIsoCode },
                new() { Culture = _englishIsoCode },
            },
            Constants.Security.SuperUserKey);
        Assert.That(publishAttempt.Success, Is.True);

        // Publish only single culture.
        var publishChildAttempt = await ContentPublishingService.PublishAsync(
            childNode.Key,
            new List<CulturePublishScheduleModel>
            {
                new() { Culture = _danishIsoCode },
            },
            Constants.Security.SuperUserKey);
        Assert.That(publishChildAttempt.Success, Is.True);

        var publishGrandChildAttempt = await ContentPublishingService.PublishAsync(
            grandChildNode.Key,
            new List<CulturePublishScheduleModel>
            {
                new() { Culture = _danishIsoCode },
            },
            Constants.Security.SuperUserKey);
        Assert.That(publishGrandChildAttempt.Success, Is.True);

        var publishedGrandChild = await PublishedContentCache.GetByIdAsync(grandChildNode.Key, false);

        CacheTestsHelper.AssertPage(grandChildNode, publishedGrandChild, false);
        Assert.That(publishedGrandChild!.IsPublished(_danishIsoCode), Is.True);
        Assert.That(publishedGrandChild.IsPublished(_englishIsoCode), Is.False);
    }

    [Test]
    public async Task Restored_Published_Descendants_Return_In_All_Cultures_When_Parent_Is_Republished()
    {
        await PublishAndTrashBranchAsync();
        await RestoreRootAsync();
        var restoredRootEntity = EntityService.Get(rootContent.Key, UmbracoObjectTypes.Document) as IDocumentEntitySlim;
        Assert.That(restoredRootEntity, Is.Not.Null);
        Assert.That(restoredRootEntity!.PublishedCultures, Is.Empty, "Restored root should have no published cultures in the entity tree");
        Assert.That(await PublishedContentCache.GetByIdAsync(childNode.Key, false), Is.Null, "Child should stay hidden while its restored parent is unpublished");

        await RepublishRootAsync();

        var publishedChild = await PublishedContentCache.GetByIdAsync(childNode.Key, false);
        Assert.That(publishedChild, Is.Not.Null, "Restored published child should be back in the published cache once its parent is republished");
        Assert.That(publishedChild!.IsPublished(_englishIsoCode), Is.True);
        Assert.That(publishedChild.IsPublished(_danishIsoCode), Is.True);
    }

    [Test]
    public async Task Culture_Unpublished_In_Recycle_Bin_Stays_Unpublished_When_Parent_Is_Restored_And_Republished()
    {
        await PublishAndTrashBranchAsync();
        var unpublishAttempt = await ContentPublishingService.UnpublishAsync(childNode.Key, new HashSet<string> { _danishIsoCode }, Constants.Security.SuperUserKey);
        Assert.That(unpublishAttempt.Success, Is.True);

        await RestoreRootAsync();
        await RepublishRootAsync();

        var publishedChild = await PublishedContentCache.GetByIdAsync(childNode.Key, false);
        Assert.That(publishedChild, Is.Not.Null);
        Assert.That(publishedChild!.IsPublished(_englishIsoCode), Is.True);
        Assert.That(publishedChild.IsPublished(_danishIsoCode), Is.False, "A culture unpublished while in the recycle bin should not return to the published cache");
    }

    [Test]
    public async Task Descendants_Stay_Hidden_When_Root_Unpublished_In_Recycle_Bin_By_Mandatory_Culture_Is_Restored()
    {
        await MakeDanishMandatoryAsync();
        await PublishAndTrashBranchAsync();

        // Unpublishing a mandatory culture unpublishes the whole document and leaves the other culture flagged as published.
        var unpublishAttempt = await ContentPublishingService.UnpublishAsync(rootContent.Key, new HashSet<string> { _danishIsoCode }, Constants.Security.SuperUserKey);
        Assert.That(unpublishAttempt.Success, Is.True);

        // Drop the publish status of the child, so that only a new read of the branch brings it back.
        await PublishStatusManagementService.RemoveAsync(childNode.Key, CancellationToken.None);

        await RestoreRootAsync();

        Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(rootContent.Key), Is.False, "A root restored as unpublished should not be reported as published in any culture");
        Assert.That(PublishStatusQueryService.IsPublishedInAnyCulture(childNode.Key), Is.True, "The restore should read the publish status of the branch again");
        Assert.That(await PublishedContentCache.GetByIdAsync(childNode.Key, false), Is.Null, "Child should stay hidden while its restored parent is unpublished");
    }

    private async Task MakeDanishMandatoryAsync()
    {
        ILanguage danish = (await LanguageService.GetAsync(_danishIsoCode))!;
        danish.IsMandatory = true;
        var updateAttempt = await LanguageService.UpdateAsync(danish, Constants.Security.SuperUserKey);
        Assert.That(updateAttempt.Success, Is.True);
    }

    private async Task PublishAndTrashBranchAsync()
    {
        var publishAttempt = await ContentPublishingService.PublishBranchAsync(rootContent.Key, [_englishIsoCode, _danishIsoCode], PublishBranchFilter.IncludeUnpublished, Constants.Security.SuperUserKey, false);
        Assert.That(publishAttempt.Success, Is.True);

        var trashAttempt = await ContentEditingService.MoveToRecycleBinAsync(rootContent.Key, Constants.Security.SuperUserKey);
        Assert.That(trashAttempt.Success, Is.True);
    }

    private async Task RestoreRootAsync()
    {
        var restoreAttempt = await ContentEditingService.RestoreAsync(rootContent.Key, null, Constants.Security.SuperUserKey, includeDescendants: true);
        Assert.That(restoreAttempt.Success, Is.True);
    }

    private async Task RepublishRootAsync()
    {
        var republishAttempt = await ContentPublishingService.PublishAsync(
            rootContent.Key,
            [new() { Culture = _danishIsoCode }, new() { Culture = _englishIsoCode }],
            Constants.Security.SuperUserKey);
        Assert.That(republishAttempt.Success, Is.True);
    }

    private async Task CreateTestData()
    {
        var language = new LanguageBuilder()
            .WithCultureInfo(_danishIsoCode)
            .Build();
        await LanguageService.CreateAsync(language, Constants.Security.SuperUserKey);

        var contentTypeCreateModel = ContentTypeEditingBuilder.CreateContentTypeWithTwoPropertiesOneVariantAndOneInvariant(
            "cultureVariationTest",
            "Culture Variation Test",
            _variantTitleAlias,
            _variantTitleName,
            _invariantTitleAlias,
            _invariantTitleName);
        contentTypeCreateModel.AllowedAsRoot = true;
        var contentTypeAttempt = await ContentTypeEditingService.CreateAsync(contentTypeCreateModel, Constants.Security.SuperUserKey);
        if (contentTypeAttempt.Success is false)
        {
            throw new Exception("Failed to create content type");
        }

        var contentType = contentTypeAttempt.Result!;
        var updateModel = ContentTypeUpdateHelper.CreateContentTypeUpdateModel(contentType);
        updateModel.AllowedContentTypes = [new ContentTypeSort { Alias = contentType.Alias, Key = contentType.Key, SortOrder = 0 }];
        var updateAttempt = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        if (updateAttempt.Success is false)
        {
            throw new Exception("Failed to update content type");
        }

        var contentCreateModel = ContentEditingBuilder.CreateContentWithTwoVariantProperties(
            contentTypeAttempt.Result.Key,
            _danishIsoCode,
            _englishIsoCode,
            _variantTitleAlias,
            _variantTitleName);

        var rootResult = await ContentEditingService.CreateAsync(contentCreateModel, Constants.Security.SuperUserKey);
        Assert.That(rootResult.Success, Is.True);
        rootContent = rootResult.Result.Content!;

        contentCreateModel.ParentKey = rootContent.Key;
        contentCreateModel.Key = Guid.NewGuid();
        var childResult = await ContentEditingService.CreateAsync(contentCreateModel, Constants.Security.SuperUserKey);
        Assert.That(childResult.Success, Is.True);
        childNode = childResult.Result.Content!;

        contentCreateModel.ParentKey = childNode.Key;
        contentCreateModel.Key = Guid.NewGuid();
        var grandChildResult = await ContentEditingService.CreateAsync(contentCreateModel, Constants.Security.SuperUserKey);
        Assert.That(grandChildResult.Success, Is.True);
        grandChildNode = grandChildResult.Result.Content!;
    }
}
