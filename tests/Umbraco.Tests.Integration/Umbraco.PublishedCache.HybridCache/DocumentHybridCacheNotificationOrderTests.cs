using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// Verifies that asynchronous notification handlers that run after a change read the changed document from the cache.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentHybridCacheNotificationOrderTests : UmbracoIntegrationTestWithContent
{
    private IPublishedContentCache PublishedContentCache => GetRequiredService<IPublishedContentCache>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
        builder.AddNotificationAsyncHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.AddNotificationAsyncHandler<ContentSavedNotification, CachedNameRecorder>();
        builder.AddNotificationAsyncHandler<ContentPublishedNotification, CachedNameRecorder>();
    }

    [Test]
    public async Task Saved_Handler_Reads_The_Saved_Document()
    {
        await CacheDocumentAsync();

        Textpage.Name = "Renamed";
        ContentService.Save(Textpage);

        Assert.AreEqual("Renamed", CachedNameRecorder.SavedName);
    }

    [Test]
    public async Task Saved_And_Published_Handlers_Read_The_Saved_And_Published_Document()
    {
        await CacheDocumentAsync();

        Textpage.Name = "Renamed";
        Assert.IsTrue(ContentService.SaveAndPublish(Textpage, []).Success);

        Assert.Multiple(() =>
        {
            Assert.AreEqual("Renamed", CachedNameRecorder.SavedName);
            Assert.AreEqual("Renamed", CachedNameRecorder.PublishedName);
        });
    }

    private async Task CacheDocumentAsync()
    {
        ContentService.Publish(Textpage, ["*"]);
        await PublishedContentCache.GetByIdAsync(Textpage.Key, true);
        await PublishedContentCache.GetByIdAsync(Textpage.Key, false);
        CachedNameRecorder.SavedName = null;
        CachedNameRecorder.PublishedName = null;
    }

    private sealed class CachedNameRecorder(IPublishedContentCache publishedContentCache) :
        INotificationAsyncHandler<ContentSavedNotification>,
        INotificationAsyncHandler<ContentPublishedNotification>
    {
        public static string? SavedName { get; set; }

        public static string? PublishedName { get; set; }

        public async Task HandleAsync(ContentSavedNotification notification, CancellationToken cancellationToken)
            => SavedName = await GetNameAsync(notification.SavedEntities.First(), preview: true);

        public async Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken)
            => PublishedName = await GetNameAsync(notification.PublishedEntities.First(), preview: false);

        private async Task<string?> GetNameAsync(IContent content, bool preview)
            => (await publishedContentCache.GetByIdAsync(content.Key, preview))?.Name;
    }
}
