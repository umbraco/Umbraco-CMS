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
using Umbraco.Extensions;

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
        Assert.That(globalCached, Is.Null);
        // Get user again to load it into the cache again, this also ensure we don't modify the one that's in the cache.
        user = await service.GetAsync(user.Key);

        // global cache contains the entity
        globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        Assert.That(globalCached, Is.Not.Null);
        Assert.That(globalCached.Id, Is.EqualTo(user.Id));
        Assert.That(globalCached.Name, Is.EqualTo("name"));

        Assert.That(scopeProvider.AmbientScope, Is.Null);
        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            Assert.IsInstanceOf<Scope>(scope);
            Assert.That(scopeProvider.AmbientScope, Is.Not.Null);
            Assert.That(scopeProvider.AmbientScope, Is.SameAs(scope));

            user.Name = "changed";
            service.Save(user);

            // scope has its own isolated cache
            var scopedCache = GetScopeCache<IUser>(scope, globalCache);
            Assert.That(scopedCache, Is.Not.SameAs(globalCache));

            // scoped cache contains the "new" entity
            var scopeCached = (IUser)scopedCache.Get(GetCacheIdKey<IUser>(user.Id), () => null);
            Assert.That(scopeCached, Is.Not.Null);
            Assert.That(scopeCached.Id, Is.EqualTo(user.Id));
            Assert.That(scopeCached.Name, Is.EqualTo("changed"));

            // global cache is unchanged
            globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
            Assert.That(globalCached, Is.Not.Null);
            Assert.That(globalCached.Id, Is.EqualTo(user.Id));
            Assert.That(globalCached.Name, Is.EqualTo("name"));

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.That(scopeProvider.AmbientScope, Is.Null);

        globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        if (complete)
        {
            // global cache has been cleared
            Assert.That(globalCached, Is.Null);
        }
        else
        {
            // global cache has *not* been cleared
            Assert.That(globalCached, Is.Not.Null);
        }

        // get again, updated if completed
        user = await service.GetAsync(user.Key);
        Assert.That(user.Name, Is.EqualTo(complete ? "changed" : "name"));

        // global cache contains the entity again
        globalCached = (IUser)globalCache.Get(GetCacheIdKey<IUser>(user.Key), () => null);
        Assert.That(globalCached, Is.Not.Null);
        Assert.That(globalCached.Id, Is.EqualTo(user.Id));
        Assert.That(globalCached.Name, Is.EqualTo(complete ? "changed" : "name"));
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default)]
    [TestCase(false, RepositoryCacheMode.Default)]
    public async Task FullDataSetRepositoryCachePolicy(bool complete, RepositoryCacheMode cacheMode)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var service = LanguageService;
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(ILanguage));

        ILanguage lang = new Language("fr-FR", "French (France)");
        await service.CreateAsync(lang, Constants.Security.SuperUserKey);

        // global cache has been flushed, reload
        var globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        Assert.That(globalFullCached, Is.Null);
        var reload = await service.GetAsync(lang.IsoCode);

        // global cache contains the entity
        globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        Assert.That(globalFullCached, Is.Not.Null);
        var globalCached = globalFullCached.First(x => x.Id == lang.Id);
        Assert.That(globalCached, Is.Not.Null);
        Assert.That(globalCached.Id, Is.EqualTo(lang.Id));
        Assert.That(globalCached.IsoCode, Is.EqualTo("fr-FR"));

        Assert.That(scopeProvider.AmbientScope, Is.Null);
        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            Assert.IsInstanceOf<Scope>(scope);
            Assert.That(scopeProvider.AmbientScope, Is.Not.Null);
            Assert.That(scopeProvider.AmbientScope, Is.SameAs(scope));

            // Use IsMandatory of isocode to ensure publishedContent cache is not also rebuild
            lang.IsMandatory = true;
            await service.UpdateAsync(lang, Constants.Security.SuperUserKey);

            // scope has its own isolated cache
            var scopedCache = GetScopeCache<ILanguage>(scope, globalCache);
            Assert.That(scopedCache, Is.Not.SameAs(globalCache));

            // scoped cache has been flushed, reload
            var scopeFullCached = (IEnumerable<ILanguage>)scopedCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
            Assert.That(scopeFullCached, Is.Null);
            reload = await service.GetAsync(lang.IsoCode);

            // scoped cache contains the "new" entity
            scopeFullCached = (IEnumerable<ILanguage>)scopedCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
            Assert.That(scopeFullCached, Is.Not.Null);
            var scopeCached = scopeFullCached.First(x => x.Id == lang.Id);
            Assert.That(scopeCached, Is.Not.Null);
            Assert.That(scopeCached.Id, Is.EqualTo(lang.Id));
            Assert.That(scopeCached.IsMandatory, Is.EqualTo(true));

            // global cache is unchanged
            globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
            Assert.That(globalFullCached, Is.Not.Null);
            globalCached = globalFullCached.First(x => x.Id == lang.Id);
            Assert.That(globalCached, Is.Not.Null);
            Assert.That(globalCached.Id, Is.EqualTo(lang.Id));
            Assert.That(globalCached.IsMandatory, Is.EqualTo(false));

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.That(scopeProvider.AmbientScope, Is.Null);

        globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        if (complete)
        {
            // global cache has been cleared
            Assert.That(globalFullCached, Is.Null);
        }
        else
        {
            // global cache has *not* been cleared
            Assert.That(globalFullCached, Is.Not.Null);
        }

        // get again, updated if completed
        lang = await service.GetAsync(lang.IsoCode);
        Assert.That(lang.IsMandatory, Is.EqualTo(complete));

        // global cache contains the entity again
        globalFullCached = (IEnumerable<ILanguage>)globalCache.Get(GetCacheTypeKey<ILanguage>(), () => null);
        Assert.That(globalFullCached, Is.Not.Null);
        globalCached = globalFullCached.First(x => x.Id == lang.Id);
        Assert.That(globalCached, Is.Not.Null);
        Assert.That(globalCached.Id, Is.EqualTo(lang.Id));
        Assert.That(lang.IsMandatory, Is.EqualTo(complete));
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default)]
    [TestCase(false, RepositoryCacheMode.Default)]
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
        Assert.That(globalCached, Is.Not.Null);
        Assert.That(globalCached.Id, Is.EqualTo(item.Id));
        Assert.That(globalCached.Key, Is.EqualTo(item.Key));
        Assert.That(globalCached.ItemKey, Is.EqualTo("item-key"));

        Assert.That(scopeProvider.AmbientScope, Is.Null);
        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            Assert.IsInstanceOf<Scope>(scope);
            Assert.That(scopeProvider.AmbientScope, Is.Not.Null);
            Assert.That(scopeProvider.AmbientScope, Is.SameAs(scope));

            item.ItemKey = "item-changed";
            await dictionaryItemService.UpdateAsync(item, Constants.Security.SuperUserKey);

            // scope has its own isolated cache
            var scopedCache = GetScopeCache<IDictionaryItem>(scope, globalCache);
            Assert.That(scopedCache, Is.Not.SameAs(globalCache));

            // scoped cache contains the "new" entity
            // Refresh the keyed cache manually
            await dictionaryItemService.GetAsync(item.Key);
            var scopeCached = (IDictionaryItem)scopedCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
            Assert.That(scopeCached, Is.Not.Null);
            Assert.That(scopeCached.Id, Is.EqualTo(item.Id));
            Assert.That(scopeCached.ItemKey, Is.EqualTo("item-changed"));

            // global cache is unchanged
            globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
            Assert.That(globalCached, Is.Not.Null);
            Assert.That(globalCached.Id, Is.EqualTo(item.Id));
            Assert.That(globalCached.ItemKey, Is.EqualTo("item-key"));

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.That(scopeProvider.AmbientScope, Is.Null);

        globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
        if (complete)
        {
            // global cache has been cleared
            Assert.That(globalCached, Is.Null);
        }
        else
        {
            // global cache has *not* been cleared
            Assert.That(globalCached, Is.Not.Null);
        }

        // get again, updated if completed
        item = await dictionaryItemService.GetAsync(item.Key);
        Assert.That(item.ItemKey, Is.EqualTo(complete ? "item-changed" : "item-key"));

        // global cache contains the entity again
        globalCached = (IDictionaryItem)globalCache.Get(GetCacheIdKey<IDictionaryItem>(item.Key), () => null);
        Assert.That(globalCached, Is.Not.Null);
        Assert.That(globalCached.Id, Is.EqualTo(item.Id));
        Assert.That(globalCached.ItemKey, Is.EqualTo(complete ? "item-changed" : "item-key"));
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default)]
    [TestCase(false, RepositoryCacheMode.Default)]
    [TestCase(true, RepositoryCacheMode.Default, true)]
    public async Task ContentTypeCommonRepositoryCache(bool complete, RepositoryCacheMode cacheMode, bool suppressNotifications = false)
    {
        const string allTypesCacheKey = "Umbraco.Core.Persistence.Repositories.Implement.ContentTypeCommonRepository::AllTypes";
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var contentTypeService = GetRequiredService<IContentTypeService>();
        var key = Guid.NewGuid();

        // fill the global cache
        using (scopeProvider.CreateScope(autoComplete: true))
        {
            Assert.That(GetRequiredService<IContentTypeCommonRepository>().GetAllTypes().Any(x => x.Key == key), Is.False);
        }

        var committedTypes = AppCaches.RuntimeCache.Get(allTypesCacheKey);
        Assert.That(committedTypes, Is.Not.Null);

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
                Assert.That(result.Success, Is.True);

                // read all types to fill the common repository cache
                Assert.That(contentTypeService.GetAll().Any(x => x.Key == key), Is.True);
            }

            // another request reloads the committed types meanwhile
            AppCaches.RuntimeCache.Insert(allTypesCacheKey, () => committedTypes);

            // scoped cache contains the "new" content type
            var scopedCache = GetScopeCache<IContentTypeComposition>(scope, AppCaches.RuntimeCache);
            var scopeCached = (IEnumerable<IContentTypeComposition>)scopedCache.Get(allTypesCacheKey);
            Assert.That(scopeCached, Is.Not.Null);
            Assert.That(scopeCached.Any(x => x.Key == key), Is.True);

            // global cache is unchanged
            var globalCached = (IEnumerable<IContentTypeComposition>)AppCaches.RuntimeCache.Get(allTypesCacheKey);
            Assert.That(globalCached, Is.Not.Null);
            Assert.That(globalCached.Any(x => x.Key == key), Is.False);

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.That(scopeProvider.AmbientScope, Is.Null);

        // get again, only exists if completed
        var reload = await contentTypeService.GetAsync(key);
        Assert.That(reload is not null, Is.EqualTo(complete));

        // global cache contains the content type only if completed
        var globalReloaded = (IEnumerable<IContentTypeComposition>)AppCaches.RuntimeCache.Get(allTypesCacheKey);
        Assert.That(globalReloaded, Is.Not.Null);
        Assert.That(globalReloaded.Any(x => x.Key == key), Is.EqualTo(complete));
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
        Assert.That(globalCache.Get(GetCacheIdKey<IUser>(user.Key)), Is.Not.Null);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default))
        {
            var userGroup = new UserGroup(ShortStringHelper) { Alias = "scopedGroup", Name = "Scoped group" };
            var result = await userGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
            Assert.That(result.Success, Is.True);

            // users are read from the scope's cache after a user group write
            var scopedCache = GetScopeCache<IUser>(scope, globalCache);
            Assert.That(scopedCache, Is.Not.SameAs(globalCache));
            await UserService.GetAsync(user.Key);
            Assert.That(scopedCache.Get(GetCacheIdKey<IUser>(user.Key)), Is.Not.Null);

            // global cache still holds the committed user
            Assert.That(globalCache.Get(GetCacheIdKey<IUser>(user.Key)), Is.Not.Null);

            if (complete)
            {
                scope.Complete();
            }
        }

        // global cache has been cleared only if completed
        Assert.That(globalCache.Get(GetCacheIdKey<IUser>(user.Key)) is null, Is.EqualTo(complete));
    }

    [Test]
    public async Task LanguageWriteKeepsElementsOutOfGlobalCache()
    {
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IElement));

        using var scope = ScopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default);
        Assert.That(GetScopeCache<IElement>(scope, globalCache), Is.SameAs(globalCache));

        ILanguage language = (await LanguageService.GetDefaultLanguageAsync())!;
        language.CultureName = "Updated name";
        Assert.That((await LanguageService.UpdateAsync(language, Constants.Security.SuperUserKey)).Success, Is.True);

        // element variants are built with their languages
        Assert.That(GetScopeCache<IElement>(scope, globalCache), Is.Not.SameAs(globalCache));
    }

    [Test]
    public async Task ElementContainerDeleteKeepsUsersAndUserGroupsOutOfGlobalCache()
    {
        var elementContainerService = GetRequiredService<IElementContainerService>();
        var userCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUser));
        var userGroupCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUserGroup));
        var container = (await elementContainerService.CreateAsync(null, "Folder", null, Constants.Security.SuperUserKey)).Result!;

        using var scope = ScopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default);
        Assert.That((await elementContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey)).Success, Is.True);

        // the delete also removes the folder's user start nodes and user group start elements
        Assert.That(GetScopeCache<IUser>(scope, userCache), Is.Not.SameAs(userCache));
        Assert.That(GetScopeCache<IUserGroup>(scope, userGroupCache), Is.Not.SameAs(userGroupCache));
    }

    [Test]
    public async Task DataTypeWriteKeepsElementsOutOfGlobalCache()
    {
        var dataTypeService = GetRequiredService<IDataTypeService>();
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IElement));

        using var scope = ScopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default);
        Assert.That(GetScopeCache<IElement>(scope, globalCache), Is.SameAs(globalCache));

        IDataType dataType = (await dataTypeService.GetAsync(Constants.DataTypes.Guids.TextstringGuid))!;
        dataType.Name = "Updated name";
        Assert.That((await dataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey)).Success, Is.True);

        // elements are built with the configuration of their data types
        Assert.That(GetScopeCache<IElement>(scope, globalCache), Is.Not.SameAs(globalCache));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task UserWriteKeepsUserGroupsOutOfGlobalCache(bool complete)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var userGroupService = GetRequiredService<IUserGroupService>();
        var globalCache = AppCaches.IsolatedCaches.GetOrCreate(typeof(IUserGroup));
        var userGroup = new UserGroup(ShortStringHelper) { Alias = "committedGroup", Name = "Committed group" };
        Assert.That((await userGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey)).Success, Is.True);

        // load the committed user group into the global cache
        await userGroupService.GetAsync(userGroup.Id);
        Assert.That(globalCache.Get(GetCacheIdKey<IUserGroup>(userGroup.Id)), Is.Not.Null);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.Default))
        {
            var user = new User(GlobalSettings, "name", "email", "username", "rawPassword");
            user.AddGroup(userGroup.ToReadOnlyGroup());
            UserService.Save(user);

            // the group's user count is read from the scope's cache after a user write
            Assert.That(GetScopeCache<IUserGroup>(scope, globalCache), Is.Not.SameAs(globalCache));

            // global cache still holds the committed user group
            Assert.That(globalCache.Get(GetCacheIdKey<IUserGroup>(userGroup.Id)), Is.Not.Null);

            if (complete)
            {
                scope.Complete();
            }
        }

        // global cache has been cleared only if completed
        Assert.That(globalCache.Get(GetCacheIdKey<IUserGroup>(userGroup.Id)) is null, Is.EqualTo(complete));
    }

    [TestCase(true, RepositoryCacheMode.Scoped)]
    [TestCase(false, RepositoryCacheMode.Scoped)]
    [TestCase(true, RepositoryCacheMode.Default)]
    [TestCase(false, RepositoryCacheMode.Default)]
    public async Task RecycleBinSmellsCache(bool complete, RepositoryCacheMode cacheMode)
    {
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var contentTypeService = GetRequiredService<IContentTypeService>();
        var contentService = GetRequiredService<IContentService>();
        AppCaches.RuntimeCache.Clear(CacheKeys.ContentRecycleBinCacheKey);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: cacheMode))
        {
            var contentType = ContentTypeBuilder.CreateBasicContentType();
            Assert.That((await contentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey)).Success, Is.True);

            var content = ContentBuilder.CreateBasicContent(contentType);
            contentService.Save(content);
            contentService.MoveToRecycleBin(content);
            Assert.That(contentService.RecycleBinSmells(), Is.True);

            // only the scoped cache contains the flag
            Assert.That(AppCaches.RuntimeCache.Get(CacheKeys.ContentRecycleBinCacheKey), Is.Null);
            Assert.That(GetScopeCache<IContent>(scope, AppCaches.RuntimeCache).Get(CacheKeys.ContentRecycleBinCacheKey), Is.Not.Null);

            if (complete)
            {
                scope.Complete();
            }
        }

        Assert.That(contentService.RecycleBinSmells(), Is.EqualTo(complete));
    }

    [Test]
    public void ContentTypeCommonRepositoryNoCache()
    {
        const string allTypesCacheKey = "Umbraco.Core.Persistence.Repositories.Implement.ContentTypeCommonRepository::AllTypes";
        var scopeProvider = (ScopeProvider)ScopeProvider;
        var commonRepository = GetRequiredService<IContentTypeCommonRepository>();
        AppCaches.RuntimeCache.Clear(allTypesCacheKey);

        using (var scope = scopeProvider.CreateScope(repositoryCacheMode: RepositoryCacheMode.None))
        {
            Assert.That(commonRepository.GetAllTypes(), Is.Not.Null);

            // neither the global nor the scoped cache contains the types
            Assert.That(AppCaches.RuntimeCache.Get(allTypesCacheKey), Is.Null);
            Assert.That(scope.IsolatedCaches.GetOrCreate<IContentTypeComposition>().Get(allTypesCacheKey), Is.Null);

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
