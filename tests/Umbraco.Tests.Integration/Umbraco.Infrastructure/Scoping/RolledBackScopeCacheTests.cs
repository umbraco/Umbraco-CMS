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

    [TestCase(RepositoryCacheMode.Default, true, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(RepositoryCacheMode.Default, false)]
    [TestCase(RepositoryCacheMode.Scoped, true, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(RepositoryCacheMode.Scoped, false)]
    public async Task Cannot_Get_Content_Type_Created_In_Rolled_Back_Scope(RepositoryCacheMode repositoryCacheMode, bool readInScope)
    {
        Guid key = Guid.NewGuid();

        using (ScopeProvider.CreateScope(repositoryCacheMode: repositoryCacheMode))
        {
            await CreateContentType(key);

            if (readInScope)
            {
                _ = (await ContentTypeService.GetAllAsync()).ToArray();
                Assert.IsTrue((await IdKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.DocumentType)).Success);
            }
        }

        Assert.IsNull(await ContentTypeService.GetAsync(key));
        Assert.IsFalse((await IdKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.DocumentType)).Success);
    }

    [TestCase(RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(RepositoryCacheMode.Scoped)]
    public async Task Cannot_Get_Content_Type_Created_In_Rolled_Back_Scope_When_Cache_Is_Filled_Before_The_Scope(RepositoryCacheMode repositoryCacheMode)
    {
        _ = (await ContentTypeService.GetAllAsync()).ToArray();

        Guid key = Guid.NewGuid();

        using (ScopeProvider.CreateScope(repositoryCacheMode: repositoryCacheMode))
        {
            await CreateContentType(key);

            _ = (await ContentTypeService.GetAllAsync()).ToArray();
        }

        Assert.IsNull(await ContentTypeService.GetAsync(key));
    }

    [TestCase(RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(RepositoryCacheMode.Scoped, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task Can_Save_Content_Type_Read_Before_Another_Scope_Rolls_Back(RepositoryCacheMode repositoryCacheMode)
    {
        Guid key = Guid.NewGuid();
        await CreateContentType(key);

        using (ScopeProvider.CreateScope(repositoryCacheMode: repositoryCacheMode))
        {
            IContentType? inScope = await ContentTypeService.GetAsync(key);
            Assert.IsNotNull(inScope);
            inScope!.Name = "Renamed in rolled back scope";
            Assert.IsTrue((await ContentTypeService.UpdateAsync(inScope, Constants.Security.SuperUserKey)).Success);

            _ = (await ContentTypeService.GetAllAsync()).ToArray();
        }

        IContentType? contentType = await ContentTypeService.GetAsync(key);
        Assert.IsNotNull(contentType);
        Assert.AreEqual("Created", contentType!.Name);

        contentType.Name = "Renamed";
        var updateResult = await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);
        Assert.IsTrue(updateResult.Success, updateResult.Result.ToString());
        Assert.AreEqual("Renamed", (await ContentTypeService.GetAsync(key))!.Name);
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
        Assert.IsTrue(createResult.Success, createResult.Result.ToString());
    }
}
