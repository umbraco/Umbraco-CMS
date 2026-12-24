using Microsoft.AspNetCore.Http;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Routing;

/// <summary>
/// Verifies that <see cref="IRedirectTracker"/> resolves routes when called outside of a request (e.g. from a background
/// job such as an Umbraco Deploy restore), where no ambient Umbraco context exists.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class RedirectTrackerWithoutUmbracoContextTests : UmbracoIntegrationTestWithContent
{
    private IDocumentUrlService DocumentUrlService => GetRequiredService<IDocumentUrlService>();

    private IRedirectTracker RedirectTracker => GetRequiredService<IRedirectTracker>();

    private IRedirectUrlService RedirectUrlService => GetRequiredService<IRedirectUrlService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        // Run the cache refreshers in-process, so published routes are resolvable (the default Umbraco context accessor is kept, so no context exists).
        builder.Services.AddUnique<IServerMessenger, ScopedRepositoryTests.LocalServerMessenger>();
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.Services.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, DocumentUrlServiceInitializerNotificationHandler>();

        // Background jobs run without an HTTP request.
        builder.Services.AddUnique(Mock.Of<IHttpContextAccessor>());
    }

    public override async Task Setup()
    {
        await DocumentUrlService.InitAsync(false, CancellationToken.None);
        await base.Setup();

        ContentService.Publish(Textpage, ["*"]);
        ContentService.Publish(Subpage, ["*"]);
    }

    [Test]
    public void Can_Store_Old_Route()
    {
        AssertNoAmbientContext();
        Dictionary<(int ContentId, string Culture), (Guid ContentKey, string OldRoute)> oldRoutes = [];

        RedirectTracker.StoreOldRoute(Subpage, oldRoutes, isMove: true);

        Assert.That(oldRoutes.Count, Is.EqualTo(1));
        Assert.That(oldRoutes.Values.Single(), Is.EqualTo((Subpage.Key, "/text-page-1")));
    }

    [Test]
    public void Can_Create_Redirects()
    {
        AssertNoAmbientContext();
        var oldRoutes = new Dictionary<(int ContentId, string Culture), (Guid ContentKey, string OldRoute)>
        {
            [(Subpage.Id, string.Empty)] = (Subpage.Key, "/old-route"),
        };

        RedirectTracker.CreateRedirects(oldRoutes);

        var redirect = RedirectUrlService.GetContentRedirectUrls(Subpage.Key).Single();
        Assert.That(redirect.Url, Is.EqualTo("/old-route"));
    }

    private void AssertNoAmbientContext()
    {
        Assert.That(GetRequiredService<IHttpContextAccessor>().HttpContext, Is.Null, "Precondition: no HTTP context.");
        Assert.That(GetRequiredService<IUmbracoContextAccessor>().TryGetUmbracoContext(out _), Is.False, "Precondition: no ambient Umbraco context.");
    }
}
