using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.DependencyInjection;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// Verifies the URL segments that are persisted when the variation of a content type changes, with the notification
/// handlers registered as in the product and with repositories that cache.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentUrlServiceContentTypeVariationTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique(_ => new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new DeepCloneAppCache(new ObjectCacheAppCache()))));
        builder.Services.AddUnique<IServerMessenger, ScopedRepositoryTests.LocalServerMessenger>();
        builder.AddCoreNotifications();
    }

    [Test]
    public async Task Changing_To_Culture_Variation_Persists_Segments_With_A_Language()
    {
        await GetRequiredService<IDocumentUrlService>().InitAsync(false, CancellationToken.None);
        await GetRequiredService<IDocumentUrlAliasService>().InitAsync(false, CancellationToken.None);

        ContentType contentType = ContentTypeBuilder.CreateBasicContentType();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        Content page = ContentBuilder.CreateBasicContent(contentType);
        ContentService.Save(page);
        ContentService.Publish(page, []);

        // Loads the document into the repository cache, with the content type as it is before the change.
        Assert.IsNotNull(ContentService.GetById(page.Key));
        Assert.That(GetPersistedLanguageIds(page.Key), Is.Not.Empty.And.All.Null);

        IContentType changedContentType = ContentTypeService.Get(contentType.Key)!;
        changedContentType.Variations = ContentVariation.Culture;
        await ContentTypeService.UpdateAsync(changedContentType, Constants.Security.SuperUserKey);

        Assert.That(GetPersistedLanguageIds(page.Key), Is.Not.Empty.And.All.Not.Null);
    }

    private int?[] GetPersistedLanguageIds(Guid documentKey)
    {
        using ICoreScope scope = GetRequiredService<ICoreScopeProvider>().CreateCoreScope(autoComplete: true);
        return GetRequiredService<IDocumentUrlRepository>()
            .GetAll()
            .Where(x => x.DocumentKey == documentKey)
            .Select(x => x.NullableLanguageId)
            .ToArray();
    }
}
