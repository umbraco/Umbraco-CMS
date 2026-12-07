using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Cache;

/// <summary>
///     Tests that deleting dictionary folders and dictionary items evicts their id/key mapping, so an entity recreated
///     under the same key resolves to its new node id.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, WithApplication = true)]
internal sealed class DictionaryTreeCacheRefresherTests : UmbracoIntegrationTest
{
    private static readonly UmbracoObjectTypes[] _treeObjectTypes =
        [UmbracoObjectTypes.DictionaryContainer, UmbracoObjectTypes.Dictionary];

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IEntityService EntityService => GetRequiredService<IEntityService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        // The harness registers neither the distributed cache notification handlers nor a messenger that runs
        // cache refreshers, so opt in to the dictionary handlers under test and a local messenger.
        builder.AddNotificationHandler<DictionaryItemDeletedNotification, DictionaryItemDeletedDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<EntityContainerDeletedNotification, DictionaryItemContainerDeletedDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
    }

    [Test]
    public async Task Folder_Recreated_Under_The_Same_Key_Resolves_Its_Children()
    {
        var folderKey = Guid.NewGuid();

        // Resolve the key once so its key->id mapping is cached.
        EntityContainer firstFolder = await CreateFolderAsync(folderKey, "Folder v1");
        Assert.AreEqual(firstFolder.Id, IdKeyMap.GetIdForKey(folderKey, UmbracoObjectTypes.DictionaryContainer).Result);

        Attempt<EntityContainer?, EntityContainerOperationStatus> deleteResult =
            await DictionaryItemContainerService.DeleteAsync(folderKey, Constants.Security.SuperUserKey);
        Assert.IsTrue(deleteResult.Success, $"Failed to delete folder: {deleteResult.Status}");

        EntityContainer secondFolder = await CreateFolderAsync(folderKey, "Folder v2");
        Assert.AreNotEqual(firstFolder.Id, secondFolder.Id, "The recreated folder should have a new id.");
        IDictionaryItem item = await CreateItemAsync(Guid.NewGuid(), folderKey);

        Assert.AreEqual(secondFolder.Id, IdKeyMap.GetIdForKey(folderKey, UmbracoObjectTypes.DictionaryContainer).Result);
        IEntitySlim[] children = EntityService
            .GetPagedChildren(folderKey, _treeObjectTypes, _treeObjectTypes, 0, 100, false, out var total)
            .ToArray();
        Assert.AreEqual(1, total, "The children query did not return the item in the recreated folder.");
        Assert.AreEqual(item.Key, children.Single().Key);
    }

    [Test]
    public async Task Item_Recreated_Under_The_Same_Key_Resolves_Its_New_Node()
    {
        var itemKey = Guid.NewGuid();

        await CreateItemAsync(itemKey, null);
        Attempt<int> firstNodeId = IdKeyMap.GetIdForKey(itemKey, UmbracoObjectTypes.Dictionary);
        Assert.IsTrue(firstNodeId.Success, "Expected the dictionary item key to resolve to a node.");

        Attempt<IDictionaryItem?, DictionaryItemOperationStatus> deleteResult =
            await DictionaryItemService.DeleteAsync(itemKey, Constants.Security.SuperUserKey);
        Assert.IsTrue(deleteResult.Success, $"Failed to delete dictionary item: {deleteResult.Status}");

        await CreateItemAsync(itemKey, null);
        var secondNodeId = EntityService.Get(itemKey, UmbracoObjectTypes.Dictionary)!.Id;
        Assert.AreNotEqual(firstNodeId.Result, secondNodeId, "The recreated item should have a new node.");

        Assert.AreEqual(secondNodeId, IdKeyMap.GetIdForKey(itemKey, UmbracoObjectTypes.Dictionary).Result);
    }

    private async Task<EntityContainer> CreateFolderAsync(Guid key, string name)
    {
        Attempt<EntityContainer?, EntityContainerOperationStatus> result =
            await DictionaryItemContainerService.CreateAsync(key, name, null, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create folder: {result.Status}");
        return result.Result!;
    }

    private async Task<IDictionaryItem> CreateItemAsync(Guid key, Guid? folderKey)
    {
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(
            new DictionaryItem($"Item {Guid.NewGuid():N}") { Key = key, ContainerKey = folderKey },
            Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create dictionary item: {result.Status}");
        return result.Result;
    }
}
