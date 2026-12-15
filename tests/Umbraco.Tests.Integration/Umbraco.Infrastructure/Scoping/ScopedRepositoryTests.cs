// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Cms.Infrastructure.Sync;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ScopedRepositoryTests : UmbracoIntegrationTest
{
    private IUserService UserService => GetRequiredService<IUserService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        // this is what's created core web runtime
        var appCaches = new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(type => new DeepCloneAppCache(new ObjectCacheAppCache())));

        services.AddUnique(appCaches);
    }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddUmbracoHybridCache();
        builder.Services.AddUnique<IServerMessenger, LocalServerMessenger>();
        builder
            .AddNotificationHandler<DictionaryItemDeletedNotification, DictionaryItemDeletedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<DictionaryItemSavedNotification, DictionaryItemSavedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<LanguageSavedNotification, LanguageSavedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<LanguageDeletedNotification, LanguageDeletedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<UserSavedNotification, UserSavedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<LanguageDeletedNotification, LanguageDeletedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<MemberGroupDeletedNotification, MemberGroupDeletedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<MemberGroupSavedNotification, MemberGroupSavedDistributedCacheNotificationHandler>()
            .AddNotificationHandler<ContentTypeChangedNotification, ContentTypeChangedDistributedCacheNotificationHandler>();
        // builder.AddNotificationHandler<LanguageSavedNotification, PublishedSnapshotServiceEventHandler>();
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default)]
    [TestCase(false, RepositoryCacheMode.Default)]
    public async Task DefaultRepositoryCachePolicy(bool complete, RepositoryCacheMode cacheMode)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var service = (UserService)UserService;
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUser));
        var user = (IUser)new User(GlobalSettings, "name", "email", "username", "rawPassword");
        service.Save(user);

        // User has been saved so the cache has been cleared of it
        var globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        Assert.IsNull(globalCached);
        // Get user again to load it into the cache again, this also ensure we don't modify the one that's in the cache.
        user = await service.GetAsync(user.Key);

        // global cache contains the entity
        globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        Assert.IsNotNull(globalCached);
        Assert.AreEqual(user.Id, globalCached.Id);
        Assert.AreEqual("name", globalCached.Name);

        Assert.IsNull(scopeProvider.AmbientScope);
        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            Assert.IsInstanceOf<Scope>(scope);
            Assert.IsNotNull(scopeProvider.AmbientScope);
            Assert.AreSame(scope, scopeProvider.AmbientScope);

            user.Name = "changed";
            service.Save(user);

            // scope has its own isolated cache
            var scopedCache = GetScopeCache<IUser>(scope, globalCache);
            Assert.AreNotSame(globalCache, scopedCache);

            // scoped cache contains the "new" entity
            var scopeCached = (IUser)scopedCache.Get(GetCacheIdKey<IUser>(user.Id), () => null);
            Assert.IsNotNull(scopeCached);
            Assert.AreEqual(user.Id, scopeCached.Id);
            Assert.AreEqual("changed", scopeCached.Name);

            // global cache is unchanged
            globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
            Assert.IsNotNull(globalCached);
            Assert.AreEqual(user.Id, globalCached.Id);
            Assert.AreEqual("name", globalCached.Name);

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.IsNull(scopeProvider.AmbientScope);

        globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        if (complete)
        {
            // global cache has been cleared
            Assert.IsNull(globalCached);
        }
        else
        {
            // global cache has *not* been cleared
            Assert.IsNotNull(globalCached);
        }

        // get again, updated if completed
        user = await service.GetAsync(user.Key);
        Assert.AreEqual(complete ? "changed" : "name", user.Name);

        // global cache contains the entity again
        globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        Assert.IsNotNull(globalCached);
        Assert.AreEqual(user.Id, globalCached.Id);
        Assert.AreEqual(complete ? "changed" : "name", globalCached.Name);
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(false, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task FullDataSetRepositoryCachePolicy(bool complete, RepositoryCacheMode cacheMode)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var service = LanguageService;
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(ILanguage));

        ILanguage lang = new Language("fr-FR", "French (France)");
        await service.CreateAsync(lang, Constants.Security.SuperUserKey);

        // global cache has been flushed, reload
        var globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        Assert.IsNull(globalFullCached);
        var reload = await service.GetAsync(lang.IsoCode);

        // global cache contains the entity
        globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        Assert.IsNotNull(globalFullCached);
        var globalCached = globalFullCached.First(x => x.Id == lang.Id);
        Assert.IsNotNull(globalCached);
        Assert.AreEqual(lang.Id, globalCached.Id);
        Assert.AreEqual("fr-FR", globalCached.IsoCode);

        Assert.IsNull(scopeProvider.AmbientScope);
        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            Assert.IsInstanceOf<Scope>(scope);
            Assert.IsNotNull(scopeProvider.AmbientScope);
            Assert.AreSame(scope, scopeProvider.AmbientScope);

            // Use IsMandatory of isocode to ensure publishedContent cache is not also rebuild
            lang.IsMandatory = true;
            await service.UpdateAsync(lang, Constants.Security.SuperUserKey);

            // scope has its own isolated cache
            var scopedCache = GetScopeCache<ILanguage>(scope, globalCache);
            Assert.AreNotSame(globalCache, scopedCache);

            // scoped cache has been flushed, reload
            var scopeFullCached = (IEnumerable<ILanguage>)scopedCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
            Assert.IsNull(scopeFullCached);
            reload = await service.GetAsync(lang.IsoCode);

            // scoped cache contains the "new" entity
            scopeFullCached = (IEnumerable<ILanguage>)scopedCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
            Assert.IsNotNull(scopeFullCached);
            var scopeCached = scopeFullCached.First(x => x.Id == lang.Id);
            Assert.IsNotNull(scopeCached);
            Assert.AreEqual(lang.Id, scopeCached.Id);
            Assert.AreEqual(true, scopeCached.IsMandatory);

            // global cache is unchanged
            globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
            Assert.IsNotNull(globalFullCached);
            globalCached = globalFullCached.First(x => x.Id == lang.Id);
            Assert.IsNotNull(globalCached);
            Assert.AreEqual(lang.Id, globalCached.Id);
            Assert.AreEqual(false, globalCached.IsMandatory);

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.IsNull(scopeProvider.AmbientScope);

        globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        if (complete)
        {
            // global cache has been cleared
            Assert.IsNull(globalFullCached);
        }
        else
        {
            // global cache has *not* been cleared
            Assert.IsNotNull(globalFullCached);
        }

        // get again, updated if completed
        lang = await service.GetAsync(lang.IsoCode);
        Assert.AreEqual(complete, lang.IsMandatory);

        // global cache contains the entity again
        globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        Assert.IsNotNull(globalFullCached);
        globalCached = globalFullCached.First(x => x.Id == lang.Id);
        Assert.IsNotNull(globalCached);
        Assert.AreEqual(lang.Id, globalCached.Id);
        Assert.AreEqual(complete, lang.IsMandatory);
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(false, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task SingleItemsOnlyRepositoryCachePolicy(bool complete, RepositoryCacheMode cacheMode)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var languageService = LanguageService;
        var dictionaryItemService = DictionaryItemService;
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IDictionaryItem));

        var lang = new Language("fr-FR", "French (France)");
        await languageService.CreateAsync(lang, Constants.Security.SuperUserKey);

        var item = (await dictionaryItemService.CreateAsync(
            new DictionaryItem("item-key")
            {
                Translations = new IDictionaryTranslation[] { new DictionaryTranslation(lang, "item-value") }
            },
            Constants.Security.SuperUserKey)).Result;

        // Refresh the keyed cache manually
        await dictionaryItemService.GetAsync(item.Key);
        await languageService.GetAsync(lang.IsoCode);

        // global cache contains the entity
        var globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
        Assert.IsNotNull(globalCached);
        Assert.AreEqual(item.Id, globalCached.Id);
        Assert.AreEqual(item.Key, globalCached.Key);
        Assert.AreEqual("item-key", globalCached.ItemKey);

        Assert.IsNull(scopeProvider.AmbientScope);
        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            Assert.IsInstanceOf<Scope>(scope);
            Assert.IsNotNull(scopeProvider.AmbientScope);
            Assert.AreSame(scope, scopeProvider.AmbientScope);

            item.ItemKey = "item-changed";
            await dictionaryItemService.UpdateAsync(item, Constants.Security.SuperUserKey);

            // scope has its own isolated cache
            var scopedCache = GetScopeCache<IDictionaryItem>(scope, globalCache);
            Assert.AreNotSame(globalCache, scopedCache);

            // scoped cache contains the "new" entity
            // Refresh the keyed cache manually
            await dictionaryItemService.GetAsync(item.Key);
            var scopeCached = (IDictionaryItem)scopedCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
            Assert.IsNotNull(scopeCached);
            Assert.AreEqual(item.Id, scopeCached.Id);
            Assert.AreEqual("item-changed", scopeCached.ItemKey);

            // global cache is unchanged
            globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
            Assert.IsNotNull(globalCached);
            Assert.AreEqual(item.Id, globalCached.Id);
            Assert.AreEqual("item-key", globalCached.ItemKey);

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.IsNull(scopeProvider.AmbientScope);

        globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
        if (complete)
        {
            // global cache has been cleared
            Assert.IsNull(globalCached);
        }
        else
        {
            // global cache has *not* been cleared
            Assert.IsNotNull(globalCached);
        }

        // get again, updated if completed
        item = await dictionaryItemService.GetAsync(item.Key);
        Assert.AreEqual(complete ? "item-changed" : "item-key", item.ItemKey);

        // global cache contains the entity again
        globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
        Assert.IsNotNull(globalCached);
        Assert.AreEqual(item.Id, globalCached.Id);
        Assert.AreEqual(complete ? "item-changed" : "item-key", globalCached.ItemKey);
    }

    [TestCase(true, RepositoryCacheMode.Scoped, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(false, RepositoryCacheMode.Scoped, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(true, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(false, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(true, RepositoryCacheMode.Default, true, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task ContentTypeCommonRepositoryCache(bool complete, RepositoryCacheMode cacheMode, bool suppressNotifications = false)
    {
        const string allTypesCacheKey = "Umbraco.Core.Persistence.Repositories.Implement.ContentTypeCommonRepository::AllTypes";
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var contentTypeService = GetRequiredService<IContentTypeService>();
        var key = Guid.NewGuid();

        // fill the global cache
        using (scopeProvider.CreateScope(autoComplete: true))
        {
            Assert.IsFalse((await GetRequiredService<IContentTypeCommonRepository>().GetAllTypesAsync())!.Any(x => x.Key == key));
        }

        var committedTypes = AppCaches.RuntimeCache.Get(allTypesCacheKey);
        Assert.IsNotNull(committedTypes);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            using (suppressNotifications ? scope.Notifications.Suppress() : null)
            {
                var contentType = new ContentType(ShortStringHelper, Constants.System.Root)
                {
                    Key = key,
                    Alias = "scopedContentType",
                    Name = "Scoped content type",
                };

                var result = await contentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
                Assert.IsTrue(result.Success);

                // read all types to fill the common repository cache
                Assert.IsTrue((await contentTypeService.GetAllAsync()).Any(x => x.Key == key));
            }

            // another request reloads the committed types meanwhile
            AppCaches.RuntimeCache.Insert(allTypesCacheKey, () => committedTypes);

            // scoped cache contains the "new" content type
            var scopedCache = GetScopeCache<IContentTypeComposition>(scope, AppCaches.RuntimeCache);
            var scopeCached = (IEnumerable<IContentTypeComposition>)scopedCache.Get(allTypesCacheKey);
            Assert.IsNotNull(scopeCached);
            Assert.IsTrue(scopeCached.Any(x => x.Key == key));

            // global cache is unchanged
            var globalCached = (IEnumerable<IContentTypeComposition>)AppCaches.RuntimeCache.Get(allTypesCacheKey);
            Assert.IsNotNull(globalCached);
            Assert.IsFalse(globalCached.Any(x => x.Key == key));

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.IsNull(scopeProvider.AmbientScope);

        // get again, only exists if completed
        var reload = await contentTypeService.GetAsync(key);
        Assert.AreEqual(complete, reload is not null);

        // global cache contains the content type only if completed
        var globalReloaded = (IEnumerable<IContentTypeComposition>)AppCaches.RuntimeCache.Get(allTypesCacheKey);
        Assert.IsNotNull(globalReloaded);
        Assert.AreEqual(complete, globalReloaded.Any(x => x.Key == key));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task UserGroupWriteKeepsUsersOutOfGlobalCache(bool complete)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var userGroupService = GetRequiredService<IUserGroupService>();
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUser));
        var user = new User(GlobalSettings, "name", "email", "username", "rawPassword");
        UserService.Save(user);

        // load the committed user into the global cache
        await UserService.GetAsync(user.Key);
        Assert.IsNotNull(globalCache.Get(GetCacheIdKey<IUser>(user.Key)));

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default))
        {
            var userGroup = new UserGroup(ShortStringHelper) { Alias = "scopedGroup", Name = "Scoped group" };
            var result = await userGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
            Assert.IsTrue(result.Success);

            // users are read from the scope's cache after a user group write
            var scopedCache = GetScopeCache<IUser>(scope, globalCache);
            Assert.AreNotSame(globalCache, scopedCache);
            await UserService.GetAsync(user.Key);
            Assert.IsNotNull(scopedCache.Get(GetCacheIdKey<IUser>(user.Key)));

            // global cache still holds the committed user
            Assert.IsNotNull(globalCache.Get(GetCacheIdKey<IUser>(user.Key)));

            if (complete)
            {
                scope.Complete();
            }
        }

        // global cache has been cleared only if completed
        Assert.AreEqual(complete, globalCache.Get(GetCacheIdKey<IUser>(user.Key)) is null);
    }

    [Test]
    [Ignore("Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task LanguageWriteKeepsElementsOutOfGlobalCache()
    {
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IElement));

        using var scope = ScopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default);
        Assert.AreSame(globalCache, GetScopeCache<IElement>(scope, globalCache));

        ILanguage language = (await LanguageService.GetDefaultLanguageAsync())!;
        language.CultureName = "Updated name";
        Assert.IsTrue((await LanguageService.UpdateAsync(language, Constants.Security.SuperUserKey)).Success);

        // element variants are built with their languages
        Assert.AreNotSame(globalCache, GetScopeCache<IElement>(scope, globalCache));
    }

    [Test]
    public async Task ElementContainerDeleteKeepsUsersAndUserGroupsOutOfGlobalCache()
    {
        var elementContainerService = GetRequiredService<IElementContainerService>();
        var userCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUser));
        var userGroupCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUserGroup));
        var container = (await elementContainerService.CreateAsync(null, "Folder", null, Constants.Security.SuperUserKey)).Result!;

        using var scope = ScopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default);
        Assert.IsTrue((await elementContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey)).Success);

        // the delete also removes the folder's user start nodes and user group start elements
        Assert.AreNotSame(userCache, GetScopeCache<IUser>(scope, userCache));
        Assert.AreNotSame(userGroupCache, GetScopeCache<IUserGroup>(scope, userGroupCache));
    }

    [Test]
    public async Task DataTypeWriteKeepsElementsOutOfGlobalCache()
    {
        var dataTypeService = GetRequiredService<IDataTypeService>();
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IElement));

        using var scope = ScopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default);
        Assert.AreSame(globalCache, GetScopeCache<IElement>(scope, globalCache));

        IDataType dataType = (await dataTypeService.GetAsync(Constants.DataTypes.Guids.TextstringGuid))!;
        dataType.Name = "Updated name";
        Assert.IsTrue((await dataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey)).Success);

        // elements are built with the configuration of their data types
        Assert.AreNotSame(globalCache, GetScopeCache<IElement>(scope, globalCache));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task UserWriteKeepsUserGroupsOutOfGlobalCache(bool complete)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var userGroupService = GetRequiredService<IUserGroupService>();
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUserGroup));
        var userGroup = new UserGroup(ShortStringHelper) { Alias = "committedGroup", Name = "Committed group" };
        Assert.IsTrue((await userGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey)).Success);

        // load the committed user group into the global cache
        await userGroupService.GetAsync(userGroup.Id);
        Assert.IsNotNull(globalCache.Get(GetCacheIdKey<IUserGroup>(userGroup.Id)));

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default))
        {
            var user = new User(GlobalSettings, "name", "email", "username", "rawPassword");
            user.AddGroup(userGroup.ToReadOnlyGroup());
            UserService.Save(user);

            // the group's user count is read from the scope's cache after a user write
            Assert.AreNotSame(globalCache, GetScopeCache<IUserGroup>(scope, globalCache));

            // global cache still holds the committed user group
            Assert.IsNotNull(globalCache.Get(GetCacheIdKey<IUserGroup>(userGroup.Id)));

            if (complete)
            {
                scope.Complete();
            }
        }

        // global cache has been cleared only if completed
        Assert.AreEqual(complete, globalCache.Get(GetCacheIdKey<IUserGroup>(userGroup.Id)) is null);
    }

    [TestCase(true, RepositoryCacheMode.Scoped, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(false, RepositoryCacheMode.Scoped, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(true, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    [TestCase(false, RepositoryCacheMode.Default, Ignore = "Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task RecycleBinSmellsCache(bool complete, RepositoryCacheMode cacheMode)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var contentTypeService = GetRequiredService<IContentTypeService>();
        var contentService = GetRequiredService<IContentService>();
        AppCaches.RuntimeCache.Clear(CacheKeys.ContentRecycleBinCacheKey);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            var contentType = ContentTypeBuilder.CreateBasicContentType();
            Assert.IsTrue((await contentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey)).Success);

            var content = ContentBuilder.CreateBasicContent(contentType);
            await contentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);
            await contentService.MoveToRecycleBinAsync(content, Constants.Security.SuperUserKey, CancellationToken.None);
            Assert.IsTrue(await contentService.RecycleBinSmellsAsync(CancellationToken.None));

            // only the scoped cache contains the flag
            Assert.IsNull(AppCaches.RuntimeCache.Get(CacheKeys.ContentRecycleBinCacheKey));
            Assert.IsNotNull(GetScopeCache<IContent>(scope, AppCaches.RuntimeCache).Get(CacheKeys.ContentRecycleBinCacheKey));

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.AreEqual(complete, await contentService.RecycleBinSmellsAsync(CancellationToken.None));
    }

    [Test]
    [Ignore("Scope-local repository caches are not implemented for the EF Core repositories yet.")]
    public async Task ContentTypeCommonRepositoryNoCache()
    {
        const string allTypesCacheKey = "Umbraco.Core.Persistence.Repositories.Implement.ContentTypeCommonRepository::AllTypes";
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var commonRepository = GetRequiredService<IContentTypeCommonRepository>();
        AppCaches.RuntimeCache.Clear(allTypesCacheKey);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.None))
        {
            Assert.IsNotNull(await commonRepository.GetAllTypesAsync());

            // neither the global nor the scoped cache contains the types
            Assert.IsNull(AppCaches.RuntimeCache.Get(allTypesCacheKey));
            Assert.IsNull(scope.IsolatedCaches.GetOrCreate<IContentTypeComposition>().Get(allTypesCacheKey));

            scope.Complete();
        }
    }

    // Scoped mode uses the scope's isolated caches, Default mode a scope-local cache once the entity type is written
    private static IAppPolicyCache GetScopeCache<T>(Cms.Infrastructure.Scoping.IScope scope, IAppPolicyCache globalCache)
        => scope.RepositoryCacheMode == RepositoryCacheMode.Scoped
            ? scope.IsolatedCaches.GetOrCreate<T>()
            : ((Scope)scope).GetRepositoryCache<T>(globalCache);

    public static string GetCacheIdKey<T>(object id) => $"{GetCacheTypeKey<T>()}{id}";

    public static string GetCacheTypeKey<T>() => $"uRepo_{typeof(T).Name}_";

    public class LocalServerMessenger : ServerMessengerBase
    {
        public LocalServerMessenger()
            : base(false, new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()))
        {
        }

        public override void SendMessages() { }

        public override void Sync() { }

        protected override void DeliverRemote(ICacheRefresher refresher, MessageType messageType, IEnumerable<object> ids = null, string json = null)
        {
        }
    }
}
