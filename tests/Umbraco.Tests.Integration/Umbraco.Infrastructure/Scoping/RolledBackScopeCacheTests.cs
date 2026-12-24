using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class RolledBackScopeCacheTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        // The caches the web runtime uses, so repository reads are actually cached.
        var appCaches = new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(type => new DeepCloneAppCache(new ObjectCacheAppCache())));

        services.AddUnique(appCaches);
    }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
        builder.AddNotificationHandler<ContentTypeChangedNotification, ContentTypeChangedDistributedCacheNotificationHandler>();
    }

    [TestCase(RepositoryCacheMode.Default, true)]
    [TestCase(RepositoryCacheMode.Default, false)]
    [TestCase(RepositoryCacheMode.Scoped, true)]
    [TestCase(RepositoryCacheMode.Scoped, false)]
    public async Task Cannot_Get_Content_Type_Created_In_Rolled_Back_Scope(RepositoryCacheMode repositoryCacheMode, bool readInScope)
    {
        Guid key = Guid.NewGuid();

        using (ScopeProvider.CreateScope(repositoryCacheMode: repositoryCacheMode))
        {
            await CreateContentType(key);

            if (readInScope)
            {
                _ = ContentTypeService.GetAll().ToArray();
                Assert.That(IdKeyMap.GetIdForKey(key, UmbracoObjectTypes.DocumentType).Success, Is.True);
            }
        }

        Assert.That(await ContentTypeService.GetAsync(key), Is.Null);
        Assert.That(IdKeyMap.GetIdForKey(key, UmbracoObjectTypes.DocumentType).Success, Is.False);
    }

    [TestCase(RepositoryCacheMode.Default)]
    [TestCase(RepositoryCacheMode.Scoped)]
    public async Task Cannot_Get_Content_Type_Created_In_Rolled_Back_Scope_When_Cache_Is_Filled_Before_The_Scope(RepositoryCacheMode repositoryCacheMode)
    {
        _ = ContentTypeService.GetAll().ToArray();

        Guid key = Guid.NewGuid();

        using (ScopeProvider.CreateScope(repositoryCacheMode: repositoryCacheMode))
        {
            await CreateContentType(key);

            _ = ContentTypeService.GetAll().ToArray();
        }

        Assert.That(await ContentTypeService.GetAsync(key), Is.Null);
    }

    [TestCase(RepositoryCacheMode.Default)]
    [TestCase(RepositoryCacheMode.Scoped)]
    public async Task Can_Save_Content_Type_Read_Before_Another_Scope_Rolls_Back(RepositoryCacheMode repositoryCacheMode)
    {
        Guid key = Guid.NewGuid();
        await CreateContentType(key);

        using (ScopeProvider.CreateScope(repositoryCacheMode: repositoryCacheMode))
        {
            IContentType? inScope = await ContentTypeService.GetAsync(key);
            Assert.That(inScope, Is.Not.Null);
            inScope!.Name = "Renamed in rolled back scope";
            Assert.That((await ContentTypeService.UpdateAsync(inScope, Constants.Security.SuperUserKey)).Success, Is.True);

            _ = ContentTypeService.GetAll().ToArray();
        }

        IContentType? contentType = await ContentTypeService.GetAsync(key);
        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType!.Name, Is.EqualTo("Created"));

        contentType.Name = "Renamed";
        var updateResult = await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);
        Assert.That(updateResult.Success, Is.True, updateResult.Result.ToString());
        Assert.That((await ContentTypeService.GetAsync(key))!.Name, Is.EqualTo("Renamed"));
    }

    private async Task CreateContentType(Guid key)
    {
        var contentType = new ContentType(ShortStringHelper, Constants.System.Root)
        {
            Key = key,
            Alias = $"alias{key:N}",
            Name = "Created",
        };

        var createResult = await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        Assert.That(createResult.Success, Is.True, createResult.Result.ToString());
    }
}
