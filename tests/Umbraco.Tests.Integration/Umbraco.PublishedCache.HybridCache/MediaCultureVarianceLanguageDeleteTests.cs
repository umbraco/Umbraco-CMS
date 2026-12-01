using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// Verifies that deleting a language removes it from cached culture variant media.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaCultureVarianceLanguageDeleteTests : UmbracoIntegrationTest
{
    private const string EnglishCulture = "en-US";
    private const string DanishCulture = "da-DK";

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique(_ => new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new DeepCloneAppCache(new ObjectCacheAppCache()))));
        builder.AddNotificationHandler<MediaTreeChangeNotification, MediaTreeChangeDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<LanguageDeletedNotification, LanguageDeletedDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
    }

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IPublishedMediaCache PublishedMediaCache => GetRequiredService<IPublishedMediaCache>();

    [SetUp]
    public async Task SetupLanguages()
        => await LanguageService.CreateAsync(new Language(DanishCulture, "Danish"), Constants.Security.SuperUserKey);

    [Test]
    public async Task Deleted_Language_Is_Removed_From_Cached_Media()
    {
        IMedia media = await CreateVariantMediaAsync();
        Assert.That(MediaService.GetById(media.Key)!.AvailableCultures, Does.Contain(DanishCulture));

        await LanguageService.DeleteAsync(DanishCulture, Constants.Security.SuperUserKey);

        IMedia cachedMedia = MediaService.GetById(media.Key)!;
        Assert.That(cachedMedia.AvailableCultures, Is.EquivalentTo(new[] { EnglishCulture }));
        cachedMedia.SetCultureName("Updated English Name", EnglishCulture);
        Assert.IsTrue(MediaService.Save(cachedMedia).Success);
    }

    [Test]
    public async Task Deleted_Language_Is_Removed_From_Published_Media()
    {
        IMedia media = await CreateVariantMediaAsync();
        IPublishedContent? publishedMedia = await PublishedMediaCache.GetByIdAsync(media.Key);
        Assert.That(publishedMedia!.Cultures.Keys, Does.Contain(DanishCulture));

        await LanguageService.DeleteAsync(DanishCulture, Constants.Security.SuperUserKey);

        publishedMedia = await PublishedMediaCache.GetByIdAsync(media.Key);
        Assert.That(publishedMedia!.Cultures.Keys, Is.EquivalentTo(new[] { EnglishCulture }));
    }

    private async Task<IMedia> CreateVariantMediaAsync()
    {
        IMediaType mediaType = MediaTypeBuilder.CreateSimpleMediaType("testMedia", "Test Media");
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = ContentVariation.Culture;
        mediaType.PropertyTypes.Single(x => x.Alias == "title").Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        IMedia media = MediaService.CreateMedia("ignored", Constants.System.Root, mediaType.Alias);
        media.SetCultureName("English Name", EnglishCulture);
        media.SetCultureName("Danish Name", DanishCulture);
        media.SetValue("title", "English Title", EnglishCulture);
        media.SetValue("title", "Danish Title", DanishCulture);
        MediaService.Save(media);
        return media;
    }
}
