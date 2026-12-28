using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.ContentTypeEditing;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Infrastructure.HybridCache.Factories;
using Umbraco.Cms.Infrastructure.HybridCache.Serialization;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// Verifies that documents read back from the distributed (L2) cache behave the same as documents loaded from the
/// database. An in-memory <see cref="IDistributedCache"/> stands in for the distributed cache, and a second
/// <see cref="Microsoft.Extensions.Caching.Hybrid.HybridCache"/> sharing it, with an empty local cache, stands in for
/// another server.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentHybridCacheDistributedCacheTests : UmbracoIntegrationTest
{
    private const string EnglishIsoCode = "en-US";
    private const string DanishIsoCode = "da-DK";
    private const string VariantTitleAlias = "variantTitle";

    private InMemoryDistributedCache _distributedCache = null!;

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private IContentTypeEditingService ContentTypeEditingService => GetRequiredService<IContentTypeEditingService>();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IPublishedContentCache PublishedContentCache => GetRequiredService<IPublishedContentCache>();

    private IPublishedContentFactory PublishedContentFactory => GetRequiredService<IPublishedContentFactory>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddNotificationAsyncHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();

        // HybridCache does not use MemoryDistributedCache as its distributed cache, so a separate implementation is needed.
        _distributedCache = new InMemoryDistributedCache();
        builder.Services.RemoveAll<IDistributedCache>();
        builder.Services.AddSingleton<IDistributedCache>(_distributedCache);
    }

    [TestCase(EnglishIsoCode)]
    [TestCase("en-us")]
    [TestCase("EN-US")]
    public async Task Can_Match_Published_Culture_Regardless_Of_Case_When_Read_From_Distributed_Cache(string culture)
    {
        Guid key = await CreateVariantDocument();
        await PublishEnglish(key);

        IPublishedContent? fromDatabase = await PublishedContentCache.GetByIdAsync(key, false);
        IPublishedContent? fromDistributedCache = await GetFromDistributedCacheAsync(key, false);

        Assert.That(fromDatabase, Is.Not.Null);
        Assert.That(fromDistributedCache, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(fromDatabase!.IsPublished(culture), Is.True);
            Assert.That(fromDistributedCache!.IsPublished(culture), Is.True);
            Assert.That(fromDistributedCache.IsPublished(DanishIsoCode.ToLowerInvariant()), Is.False);
        });
    }

    [TestCase(EnglishIsoCode)]
    [TestCase("en-us")]
    [TestCase("EN-US")]
    public async Task Can_Match_Draft_Culture_Regardless_Of_Case_When_Read_From_Distributed_Cache(string culture)
    {
        Guid key = await CreateVariantDocument();
        await PublishEnglish(key);
        await UpdateEnglishName(key);

        IPublishedContent? fromDatabase = await PublishedContentCache.GetByIdAsync(key, true);
        IPublishedContent? fromDistributedCache = await GetFromDistributedCacheAsync(key, true);

        Assert.That(fromDatabase, Is.Not.Null);
        Assert.That(fromDistributedCache, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(fromDatabase!.IsDraft(culture), Is.True);
            Assert.That(fromDistributedCache!.IsDraft(culture), Is.True);
        });
    }

    private async Task<IPublishedContent?> GetFromDistributedCacheAsync(Guid key, bool preview)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDistributedCache>(_distributedCache);
#pragma warning disable EXTEXP0018
        services.AddHybridCache().AddSerializer<ContentCacheNode, HybridCacheSerializer>();
#pragma warning restore EXTEXP0018
        await using ServiceProvider serviceProvider = services.BuildServiceProvider();
        Microsoft.Extensions.Caching.Hybrid.HybridCache otherServerCache =
            serviceProvider.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

        // Without access to the underlying data, a node can only come from the distributed cache.
        ContentCacheNode? node = await otherServerCache.GetOrCreateAsync(
            preview ? $"{key}+draft" : $"{key}",
            _ => ValueTask.FromResult<ContentCacheNode?>(null),
            new HybridCacheEntryOptions { Flags = HybridCacheEntryFlags.DisableUnderlyingData });

        return node is null ? null : PublishedContentFactory.ToIPublishedContent(node, preview);
    }

    private async Task<Guid> CreateVariantDocument()
    {
        await LanguageService.CreateAsync(
            new LanguageBuilder().WithCultureInfo(DanishIsoCode).Build(),
            Constants.Security.SuperUserKey);

        var contentTypeAttempt = await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateContentTypeWithTwoPropertiesOneVariantAndOneInvariant(
                "cultureVariationTest",
                "Culture Variation Test",
                VariantTitleAlias,
                "Variant Title",
                "invariantTitle",
                "Invariant Title"),
            Constants.Security.SuperUserKey);
        Assert.That(contentTypeAttempt.Success, Is.True);

        var contentAttempt = await ContentEditingService.CreateAsync(
            ContentEditingBuilder.CreateContentWithTwoVariantProperties(
                contentTypeAttempt.Result!.Key,
                EnglishIsoCode,
                DanishIsoCode,
                VariantTitleAlias,
                "Variant Title"),
            Constants.Security.SuperUserKey);
        Assert.That(contentAttempt.Success, Is.True);

        return contentAttempt.Result.Content!.Key;
    }

    private async Task PublishEnglish(Guid key)
    {
        var publishAttempt = await ContentPublishingService.PublishAsync(
            key,
            [new CulturePublishScheduleModel { Culture = EnglishIsoCode }],
            Constants.Security.SuperUserKey);
        Assert.That(publishAttempt.Success, Is.True);
    }

    private async Task UpdateEnglishName(Guid key)
    {
        var updateAttempt = await ContentEditingService.UpdateAsync(
            key,
            new ContentUpdateModel
            {
                Variants =
                [
                    new VariantModel { Culture = EnglishIsoCode, Name = "Updated English Name" },
                    new VariantModel { Culture = DanishIsoCode, Name = DanishIsoCode },
                ],
            },
            Constants.Security.SuperUserKey);
        Assert.That(updateAttempt.Success, Is.True);
    }

    private sealed class InMemoryDistributedCache : IDistributedCache
    {
        private readonly ConcurrentDictionary<string, byte[]> _entries = new();

        public byte[]? Get(string key) => _entries.TryGetValue(key, out var value) ? value : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _entries[key] = value;

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }

        public void Refresh(string key)
        {
        }

        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

        public void Remove(string key) => _entries.TryRemove(key, out _);

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }
    }
}
