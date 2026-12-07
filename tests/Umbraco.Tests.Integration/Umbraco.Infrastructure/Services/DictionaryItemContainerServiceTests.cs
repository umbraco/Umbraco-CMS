using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

/// <summary>
///     Tests covering the <see cref="IDictionaryItemContainerService" />.
/// </summary>
[TestFixture]
internal sealed class DictionaryItemContainerServiceTests : EntityTypeContainerServiceTestsBase<IDictionaryItem>
{
    protected override IEntityTypeContainerService<IDictionaryItem> ContainerService => DictionaryItemContainerService;

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IEntityService EntityService => GetRequiredService<IEntityService>();

    protected override async Task<Guid> CreateContainedEntityAsync(EntityContainer container)
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem($"Key{Guid.NewGuid():N}") { ContainerKey = container.Key });
        return item.Key;
    }

    [Test]
    public async Task Moving_A_Container_Moves_The_Dictionary_Items_Below_Its_Items()
    {
        EntityContainer source = await CreateContainerAsync("Source");
        EntityContainer target = await CreateContainerAsync("Target");
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent") { ContainerKey = source.Key });
        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(parent.Key, "Child"));

        Attempt<EntityContainerOperationStatus> result = await DictionaryItemContainerService.MoveAsync(source.Key, target.Key, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);

        EntityContainer movedSource = (await DictionaryItemContainerService.GetAsync(source.Key))!;
        IEntitySlim parentNode = EntityService.Get(parent.Key)!;
        IEntitySlim childNode = EntityService.Get(child.Key)!;

        Assert.Multiple(() =>
        {
            Assert.AreEqual($"{movedSource.Path},{parentNode.Id}", parentNode.Path);
            Assert.AreEqual($"{movedSource.Path},{parentNode.Id},{childNode.Id}", childNode.Path);
            Assert.AreEqual(movedSource.Level + 2, childNode.Level);
        });
    }

    [Test]
    public async Task Moving_A_Container_Keeps_The_Parents_Of_The_Dictionary_Items()
    {
        EntityContainer source = await CreateContainerAsync("Source");
        EntityContainer target = await CreateContainerAsync("Target");
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent") { ContainerKey = source.Key });
        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(parent.Key, "Child"));

        await DictionaryItemContainerService.MoveAsync(source.Key, target.Key, Constants.Security.SuperUserKey);

        IDictionaryItem movedParent = (await DictionaryItemService.GetAsync(parent.Key))!;
        IDictionaryItem movedChild = (await DictionaryItemService.GetAsync(child.Key))!;

        Assert.Multiple(() =>
        {
            Assert.AreEqual(source.Key, movedParent.ContainerKey);
#pragma warning disable CS0618 // Type or member is obsolete
            Assert.IsNull(movedParent.ParentId);
            Assert.AreEqual(parent.Key, movedChild.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
            Assert.IsNull(movedChild.ContainerKey);
        });
    }

    [Test]
    public async Task Cannot_Delete_Container_With_Dictionary_Items()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = container.Key });

        Attempt<EntityContainer?, EntityContainerOperationStatus> result = await DictionaryItemContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(EntityContainerOperationStatus.NotEmpty, result.Status);
        });
    }

    [Test]
    public async Task Can_Delete_Container_After_Its_Dictionary_Items_Are_Deleted()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = container.Key });
        await DictionaryItemService.DeleteAsync(item.Key, Constants.Security.SuperUserKey);

        Attempt<EntityContainer?, EntityContainerOperationStatus> result = await DictionaryItemContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success);
    }

    private async Task<IDictionaryItem> CreateDictionaryItemAsync(IDictionaryItem item)
    {
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(item, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create dictionary item: {result.Status}");
        return result.Result;
    }
}
