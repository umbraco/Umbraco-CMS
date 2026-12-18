// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.HybridCache.Persistence;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// Reads by content type with paged SQL and a page size smaller than the result, so every page has to be read.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, PublishedRepositoryEvents = true)]
internal sealed class PagedContentByContentTypeTests : UmbracoIntegrationTestWithContent
{
    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddUmbracoHybridCache();
        builder.Services.AddUnique<IServerMessenger, ScopedRepositoryTests.LocalServerMessenger>();
        builder.Services.PostConfigure<NuCacheSettings>(options =>
        {
            options.UsePagedSqlQuery = true;
            options.SqlPageSize = 2;
        });
    }

    private IDocumentCacheService DocumentCacheService => GetRequiredService<IDocumentCacheService>();

    private IMediaCacheService MediaCacheService => GetRequiredService<IMediaCacheService>();

    private IElementCacheService ElementCacheService => GetRequiredService<IElementCacheService>();

    private IElementService ElementService => GetRequiredService<IElementService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IPublishedContentTypeCache PublishedContentTypeCache => GetRequiredService<IPublishedContentTypeCache>();

    private IDatabaseCacheRepository DatabaseCacheRepository => GetRequiredService<IDatabaseCacheRepository>();

    [Test]
    public void GetByContentType_Returns_All_Media_Of_The_Type_Across_Pages()
    {
        Assert.That(ContentService.Count(), Is.LessThan(7), "The media must outnumber the site's documents, or the old document-wide count would read every page.");
        IMediaType mediaType = MediaTypeService.Get("image")!;
        var mediaKeys = new List<Guid>();
        for (var i = 0; i < 7; i++)
        {
            IMedia media = new MediaBuilder().WithName($"Image {i}").WithMediaType(mediaType).Build();
            MediaService.Save(media);
            mediaKeys.Add(media.Key);
        }

        MediaCacheService.Rebuild([mediaType.Id]);
        IPublishedContentType publishedContentType = PublishedContentTypeCache.Get(PublishedItemType.Media, mediaType.Key);

        IEnumerable<IPublishedContent> result = MediaCacheService.GetByContentType(publishedContentType);

        Assert.That(result.Select(x => x.Key), Is.EquivalentTo(mediaKeys));
    }

    [Test]
    public async Task GetByContentType_Returns_All_Published_Documents_Of_The_Type_Across_Pages()
    {
        var publishResult = await ContentPublishingService.PublishBranchAsync(Textpage.Key, Array.Empty<string>(), PublishBranchFilter.All, Constants.Security.SuperUserKey, false);
        Assert.That(publishResult.Success, Is.True);
        IPublishedContentType publishedContentType = PublishedContentTypeCache.Get(PublishedItemType.Content, ContentType.Key);

        IEnumerable<IPublishedContent> result = DocumentCacheService.GetByContentType(publishedContentType);

        Assert.That(result.Select(x => x.Key), Is.EquivalentTo(new[] { Textpage.Key, Subpage.Key, Subpage2.Key, Subpage3.Key }));
    }

    [Test]
    public async Task GetByContentType_Returns_All_Published_Elements_Of_The_Type_Across_Pages()
    {
        IContentType elementType = ContentTypeBuilder.CreateSimpleElementType();
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);
        var publishedKeys = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var element = new Element($"Published {i}", elementType);
            ElementService.Save(element);
            ElementService.Publish(element, ["*"]);
            publishedKeys.Add(element.Key);
        }

        for (var i = 0; i < 2; i++)
        {
            ElementService.Save(new Element($"Draft {i}", elementType));
        }

        IPublishedContentType publishedContentType = PublishedContentTypeCache.Get(PublishedItemType.Element, elementType.Key);

        IEnumerable<IPublishedElement> result = ElementCacheService.GetByContentType(publishedContentType);

        Assert.That(result.Select(x => x.Key), Is.EquivalentTo(publishedKeys));
    }

    [Test]
    public void GetDocumentKeysByContentTypeKeys_Returns_All_Documents_Of_The_Type_Across_Pages()
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);

        IEnumerable<Guid> result = DatabaseCacheRepository.GetDocumentKeysByContentTypeKeys([ContentType.Key], published: false).ToList();

        Assert.That(result, Is.EquivalentTo(new[] { Textpage.Key, Subpage.Key, Subpage2.Key, Subpage3.Key }));
    }
}
