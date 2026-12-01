using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.HybridCache.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentHybridCacheAncestryTests : UmbracoIntegrationTestWithContent
{
    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IPublishedContentCache PublishedContentCache => GetRequiredService<IPublishedContentCache>();

    private IDocumentCacheService DocumentCacheService => GetRequiredService<IDocumentCacheService>();

    private Content _subSubPage;

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
    }

    public override async Task Setup()
    {
        await base.Setup();
        // Publish documents
        _subSubPage = ContentBuilder.CreateSimpleContent(ContentType, "_subSubPage", Subpage.Id);
        _subSubPage.Key = Guid.Parse("E4C369B5-CCCA-4981-ADAC-389824CF6B0B");
        await ContentService.SaveAsync(_subSubPage, Constants.Security.SuperUserKey, null, CancellationToken.None);
    }

    [Test]
    public async Task CantGetPublishedContentIfParentIsUnpublished()
    {
        // Text Page
          // Sub Page <-- Unpublished
                // Sub Sub Page
        await ContentPublishingService.PublishBranchAsync(Textpage.Key, Array.Empty<string>(), PublishBranchFilter.All, Constants.Security.SuperUserKey, false);
        await ContentPublishingService.UnpublishAsync(Subpage.Key, null, Constants.Security.SuperUserKey);

        var published = await PublishedContentCache.GetByIdAsync(_subSubPage.Key);
        Assert.IsNull(published);
    }

    [Test]
    public async Task CanGetPublishedContentIfParentIsPublished()
    {
        await ContentPublishingService.PublishBranchAsync(Textpage.Key, Array.Empty<string>(), PublishBranchFilter.All, Constants.Security.SuperUserKey, false);

        var published = await PublishedContentCache.GetByIdAsync(_subSubPage.Key);
        CacheTestsHelper.AssertPage(_subSubPage, published);
    }

    [Test]
    public async Task CantGetPublishedContentAfterSeedingIfParentIsUnpublished()
    {
        // Text Page
          // Sub Page <-- Unpublished
            // Sub Sub Page
        await ContentPublishingService.PublishBranchAsync(Textpage.Key, Array.Empty<string>(), PublishBranchFilter.Default, Constants.Security.SuperUserKey, false);
        await ContentPublishingService.UnpublishAsync(Subpage.Key, null, Constants.Security.SuperUserKey);

        // Clear cache also seeds, but we have to reset the seed keys first since these are cached from test startup
        var cacheService = DocumentCacheService as DocumentCacheService;
        cacheService!.ResetSeedKeys();
        await DocumentCacheService.ClearMemoryCacheAsync(CancellationToken.None);

        var unpublishedSubSubPage = await PublishedContentCache.GetByIdAsync(_subSubPage.Key);
        var unpublishedSubPage = await PublishedContentCache.GetByIdAsync(Subpage.Key);
        Assert.IsNull(unpublishedSubSubPage);
        Assert.IsNull(unpublishedSubPage);

        // We should however be able to get the still published root Text Page
        var publishedTextPage = await PublishedContentCache.GetByIdAsync(Textpage.Key);
        CacheTestsHelper.AssertPage(Textpage, publishedTextPage);
    }

    [Test]
    public async Task CantGetPublishedContentAfterReseedingWithKeysFromBeforeParentWasUnpublished()
    {
        await ContentPublishingService.PublishBranchAsync(Textpage.Key, Array.Empty<string>(), PublishBranchFilter.All, Constants.Security.SuperUserKey, false);
        var cacheService = DocumentCacheService as DocumentCacheService;
        cacheService!.ResetSeedKeys();
        await DocumentCacheService.ClearMemoryCacheAsync(CancellationToken.None);
        Assert.IsTrue(await DocumentCacheService.HasContentByIdAsync(_subSubPage.Id));

        await ContentPublishingService.UnpublishAsync(Subpage.Key, null, Constants.Security.SuperUserKey);
        await DocumentCacheService.ClearMemoryCacheAsync(CancellationToken.None);

        Assert.IsNull(await PublishedContentCache.GetByIdAsync(_subSubPage.Key));
    }
}
