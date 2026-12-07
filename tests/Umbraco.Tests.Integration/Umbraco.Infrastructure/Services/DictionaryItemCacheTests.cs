using System.Globalization;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

/// <summary>
///     Tests that dictionary items are served from the repository cache, and that changes to them refresh it on all servers.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DictionaryItemCacheTests : UmbracoIntegrationTest
{
    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        // The harness disables caching and the server messenger by default; both are needed to observe the cache.
        builder.Services.AddUnique(_ => new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new DeepCloneAppCache(new ObjectCacheAppCache()))));
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();

        builder.AddNotificationHandler<DictionaryItemSavedNotification, DictionaryItemSavedDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<DictionaryItemDeletedNotification, DictionaryItemDeletedDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<DictionaryItemMovedNotification, DictionaryItemMovedDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<DictionaryCacheRefresherNotification, DictionaryCacheRefresherNotificationRecorder>();
    }

    [SetUp]
    public void ResetRecorder() => DictionaryCacheRefresherNotificationRecorder.Count = 0;

    [Test]
    public async Task Dictionary_Items_Are_Served_From_The_Cache()
    {
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent"));
        await CreateDictionaryItemAsync(new DictionaryItem(parent.Key, "Child"));

        // Populate the cache.
        await DictionaryItemService.GetAsync(parent.Key);

        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database.AsUmbracoDatabase();
        database.EnableSqlCount = true;

        await DictionaryItemService.GetAsync(parent.Key);
        await DictionaryItemService.GetAsync("Child");
        await DictionaryItemService.GetAsync("Unknown");
        await DictionaryItemService.GetManyAsync("Parent", "Child");
        await DictionaryItemService.GetChildrenAsync(parent.Key);
        await DictionaryItemService.CountChildrenAsync(parent.Key);
        await DictionaryItemService.GetAtRootAsync();
        await DictionaryItemService.CountRootAsync();
        await DictionaryItemService.GetDescendantsAsync(parent.Key);

        Assert.AreEqual(0, database.SqlCount);
    }

    [Test]
    public async Task Lookup_By_Key_Is_Case_Insensitive()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Some.Key"));

        IDictionaryItem? found = await DictionaryItemService.GetAsync("some.KEY");

        Assert.AreEqual(item.Key, found?.Key);
    }

    [Test]
    public async Task Saving_A_Dictionary_Item_Updates_The_Cache()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Before"));
        await DictionaryItemService.GetAsync(item.Key);

        item.ItemKey = "After";
        await DictionaryItemService.UpdateAsync(item, Constants.Security.SuperUserKey);

        IDictionaryItem? before = await DictionaryItemService.GetAsync("Before");
        IDictionaryItem? after = await DictionaryItemService.GetAsync("After");

        Assert.Multiple(() =>
        {
            Assert.IsNull(before);
            Assert.IsNotNull(after);
        });
    }

    [Test]
    public async Task Moving_A_Dictionary_Item_Refreshes_The_Cache_On_All_Servers()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item"));
        EntityContainer container = await CreateContainerAsync("Container");
        DictionaryCacheRefresherNotificationRecorder.Count = 0;

        await DictionaryItemService.MoveAsync(item, container.Key, Constants.Security.SuperUserKey);

        Assert.That(DictionaryCacheRefresherNotificationRecorder.Count, Is.GreaterThan(0));
    }

    [Test]
    public async Task Moving_A_Container_Refreshes_The_Cache_On_All_Servers()
    {
        EntityContainer source = await CreateContainerAsync("Source");
        EntityContainer target = await CreateContainerAsync("Target");
        await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = source.Key });
        DictionaryCacheRefresherNotificationRecorder.Count = 0;

        await DictionaryItemContainerService.MoveAsync(source.Key, target.Key, Constants.Security.SuperUserKey);

        Assert.That(DictionaryCacheRefresherNotificationRecorder.Count, Is.GreaterThan(0));
    }

    [Test]
    public async Task Moving_A_Container_Updates_The_Cached_Paths()
    {
        EntityContainer source = await CreateContainerAsync("Source");
        EntityContainer target = await CreateContainerAsync("Target");
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = source.Key });
        await DictionaryItemService.GetAsync(item.Key);

        await DictionaryItemContainerService.MoveAsync(source.Key, target.Key, Constants.Security.SuperUserKey);

        IDictionaryItem moved = (await DictionaryItemService.GetAsync(item.Key))!;
        Assert.That(moved.Path, Does.StartWith($"{target.Path},{source.Id},"));
    }

    [Test]
    public async Task Culture_Dictionary_Is_Served_From_The_Cache()
    {
        ILanguage language = await GetDefaultLanguageAsync();
        await CreateDictionaryItemAsync(new DictionaryItem("Greeting") { Translations = [new DictionaryTranslation(language, "Hello")] });
        ICultureDictionary cultureDictionary = CultureDictionaryFactory.CreateDictionary(new CultureInfo(language.IsoCode));

        // Populate the cache.
        _ = cultureDictionary["Greeting"];

        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        IUmbracoDatabase database = ScopeAccessor.AmbientScope!.Database.AsUmbracoDatabase();
        database.EnableSqlCount = true;

        var value = cultureDictionary["Greeting"];
        var differentCase = cultureDictionary["greeting"];
        var unknown = cultureDictionary["Unknown"];

        Assert.Multiple(() =>
        {
            Assert.AreEqual("Hello", value);
            Assert.AreEqual("Hello", differentCase);
            Assert.AreEqual(string.Empty, unknown);
            Assert.AreEqual(0, database.SqlCount);
        });
    }

    [Test]
    public async Task Updating_A_Translation_Updates_The_Culture_Dictionary()
    {
        ILanguage language = await GetDefaultLanguageAsync();
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Greeting") { Translations = [new DictionaryTranslation(language, "Hello")] });
        ICultureDictionary cultureDictionary = CultureDictionaryFactory.CreateDictionary(new CultureInfo(language.IsoCode));
        _ = cultureDictionary["Greeting"];

        item.AddOrUpdateDictionaryValue(language, "Hi");
        await DictionaryItemService.UpdateAsync(item, Constants.Security.SuperUserKey);

        Assert.AreEqual("Hi", cultureDictionary["Greeting"]);
    }

    [Test]
    public async Task Deleting_A_Dictionary_Item_Removes_It_From_The_Culture_Dictionary()
    {
        ILanguage language = await GetDefaultLanguageAsync();
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Greeting") { Translations = [new DictionaryTranslation(language, "Hello")] });
        ICultureDictionary cultureDictionary = CultureDictionaryFactory.CreateDictionary(new CultureInfo(language.IsoCode));
        _ = cultureDictionary["Greeting"];

        await DictionaryItemService.DeleteAsync(item.Key, Constants.Security.SuperUserKey);

        Assert.AreEqual(string.Empty, cultureDictionary["Greeting"]);
    }

    private ICultureDictionaryFactory CultureDictionaryFactory => GetRequiredService<ICultureDictionaryFactory>();

    private async Task<ILanguage> GetDefaultLanguageAsync()
    {
        ILanguageService languageService = GetRequiredService<ILanguageService>();
        return (await languageService.GetAsync(await languageService.GetDefaultIsoCodeAsync()))!;
    }

    private async Task<EntityContainer> CreateContainerAsync(string name)
    {
        Attempt<EntityContainer?, EntityContainerOperationStatus> result =
            await DictionaryItemContainerService.CreateAsync(null, name, null, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create container '{name}': {result.Status}");
        return result.Result!;
    }

    private async Task<IDictionaryItem> CreateDictionaryItemAsync(IDictionaryItem item)
    {
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(item, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create dictionary item: {result.Status}");
        return result.Result;
    }

    private sealed class DictionaryCacheRefresherNotificationRecorder : INotificationHandler<DictionaryCacheRefresherNotification>
    {
        public static int Count { get; set; }

        public void Handle(DictionaryCacheRefresherNotification notification) => Count++;
    }
}
