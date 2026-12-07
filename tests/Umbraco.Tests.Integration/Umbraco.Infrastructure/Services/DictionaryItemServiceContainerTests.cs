using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

/// <summary>
///     Tests covering how <see cref="IDictionaryItemService" /> places dictionary items in the tree, below the root,
///     a dictionary item container or another dictionary item.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DictionaryItemServiceContainerTests : UmbracoIntegrationTest
{
    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    private IEntityService EntityService => GetRequiredService<IEntityService>();

    [Test]
    public async Task Can_Create_Dictionary_Item_In_Container()
    {
        EntityContainer container = await CreateContainerAsync("Container");

        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = container.Key });

        IDictionaryItem persisted = (await DictionaryItemService.GetAsync(item.Key))!;
        IEntitySlim node = EntityService.Get(item.Key)!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual(container.Key, persisted.ContainerKey);
#pragma warning disable CS0618 // Type or member is obsolete
            Assert.IsNull(persisted.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
            Assert.AreEqual(container.Id, ((ITreeEntity)persisted).ParentId);
            Assert.AreEqual($"{container.Path},{node.Id}", persisted.Path);
            Assert.AreEqual(container.Level + 1, persisted.Level);
            Assert.AreEqual(Constants.ObjectTypes.DictionaryItem, node.NodeObjectType);
        });
    }

    [Test]
    public async Task Can_Create_Dictionary_Item_Below_Dictionary_Item()
    {
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent"));

        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(parent.Key, "Child"));

        IDictionaryItem persisted = (await DictionaryItemService.GetAsync(child.Key))!;
        IEntitySlim parentNode = EntityService.Get(parent.Key)!;
        Assert.Multiple(() =>
        {
#pragma warning disable CS0618 // Type or member is obsolete
            Assert.AreEqual(parent.Key, persisted.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
            Assert.IsNull(persisted.ContainerKey);
            Assert.AreEqual(parentNode.Id, ((ITreeEntity)persisted).ParentId);
            Assert.AreEqual(parentNode.Level + 1, persisted.Level);
            Assert.AreEqual(parent.Key, GetParentColumn(child.Key));
        });
    }

    [Test]
    public async Task Cannot_Create_Dictionary_Item_In_Non_Existing_Container()
    {
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(
            new DictionaryItem("Item") { ContainerKey = Guid.NewGuid() },
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(DictionaryItemOperationStatus.ContainerNotFound, result.Status);
        });
    }

    [Test]
    public async Task Cannot_Create_Dictionary_Item_With_Both_Parent_And_Container()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent"));

        // DictionaryItem keeps the two mutually exclusive, so use an implementation that doesn't.
        var item = new Mock<IDictionaryItem>();
        item.SetupGet(x => x.Key).Returns(Guid.NewGuid());
        item.SetupGet(x => x.ItemKey).Returns("Item");
        item.SetupGet(x => x.Translations).Returns([]);
#pragma warning disable CS0618 // Type or member is obsolete
        item.SetupGet(x => x.ParentId).Returns(parent.Key);
#pragma warning restore CS0618 // Type or member is obsolete
        item.SetupGet(x => x.ContainerKey).Returns(container.Key);

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(item.Object, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(DictionaryItemOperationStatus.ParentAndContainerBothSet, result.Status);
        });
    }

    [Test]
    public async Task Can_Move_Dictionary_Item_To_Container()
    {
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent"));
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem(parent.Key, "Item"));
        EntityContainer container = await CreateContainerAsync("Container");

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.MoveAsync(item, container.Key, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());

        IDictionaryItem moved = (await DictionaryItemService.GetAsync(item.Key))!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual(container.Key, moved.ContainerKey);
#pragma warning disable CS0618 // Type or member is obsolete
            Assert.IsNull(moved.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
            Assert.AreEqual(container.Id, ((ITreeEntity)moved).ParentId);
            Assert.IsNull(GetParentColumn(item.Key));
        });
    }

    [Test]
    public async Task Can_Move_Dictionary_Item_From_Container_To_Dictionary_Item()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = container.Key });
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem("Parent"));

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.MoveAsync(item, parent.Key, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());

        IDictionaryItem moved = (await DictionaryItemService.GetAsync(item.Key))!;
        Assert.Multiple(() =>
        {
#pragma warning disable CS0618 // Type or member is obsolete
            Assert.AreEqual(parent.Key, moved.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
            Assert.IsNull(moved.ContainerKey);
            Assert.AreEqual(parent.Key, GetParentColumn(item.Key));
        });
    }

    [Test]
    public async Task Can_Move_Dictionary_Item_From_Container_To_Root()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item") { ContainerKey = container.Key });

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.MoveAsync(item, null, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());

        IDictionaryItem moved = (await DictionaryItemService.GetAsync(item.Key))!;
        IEntitySlim node = EntityService.Get(item.Key)!;
        Assert.Multiple(() =>
        {
            Assert.IsNull(moved.ContainerKey);
            Assert.AreEqual(Constants.System.Root, ((ITreeEntity)moved).ParentId);
            Assert.AreEqual($"{Constants.System.RootString},{node.Id}", node.Path);
            Assert.AreEqual(1, node.Level);
        });
    }

    [Test]
    public async Task Moving_A_Dictionary_Item_Moves_Its_Descendants()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item"));
        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(item.Key, "Child"));
        IDictionaryItem grandChild = await CreateDictionaryItemAsync(new DictionaryItem(child.Key, "GrandChild"));
        EntityContainer outer = await CreateContainerAsync("Outer");
        EntityContainer inner = await CreateContainerAsync("Inner", outer.Key);

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.MoveAsync(item, inner.Key, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());

        IEntitySlim itemNode = EntityService.Get(item.Key)!;
        IEntitySlim childNode = EntityService.Get(child.Key)!;
        IEntitySlim grandChildNode = EntityService.Get(grandChild.Key)!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual($"{inner.Path},{itemNode.Id}", itemNode.Path);
            Assert.AreEqual($"{itemNode.Path},{childNode.Id}", childNode.Path);
            Assert.AreEqual($"{childNode.Path},{grandChildNode.Id}", grandChildNode.Path);
            Assert.AreEqual(inner.Level + 1, itemNode.Level);
            Assert.AreEqual(inner.Level + 3, grandChildNode.Level);
        });
    }

    [Test]
    public async Task Cannot_Move_Dictionary_Item_To_Non_Existing_Parent()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item"));

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.MoveAsync(item, Guid.NewGuid(), Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(DictionaryItemOperationStatus.ParentNotFound, result.Status);
        });
    }

    [Test]
    public async Task Cannot_Move_Dictionary_Item_Below_Its_Descendant()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item"));
        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(item.Key, "Child"));

        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.MoveAsync(item, child.Key, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(DictionaryItemOperationStatus.InvalidParent, result.Status);
        });
    }

    [Test]
    public async Task Root_Dictionary_Items_Include_The_Items_In_Containers()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        IDictionaryItem atRoot = await CreateDictionaryItemAsync(new DictionaryItem("AtRoot"));
        IDictionaryItem inContainer = await CreateDictionaryItemAsync(new DictionaryItem("InContainer") { ContainerKey = container.Key });
        await CreateDictionaryItemAsync(new DictionaryItem(atRoot.Key, "Child"));

        Guid[] rootKeys = (await DictionaryItemService.GetAtRootAsync()).Select(x => x.Key).ToArray();
        var rootCount = await DictionaryItemService.CountRootAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rootKeys, Is.EquivalentTo(new[] { atRoot.Key, inContainer.Key }));
            Assert.AreEqual(2, rootCount);
        });
    }

    [Test]
    public async Task Deleting_A_Dictionary_Item_Deletes_The_Nodes_Of_It_And_Its_Descendants()
    {
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem("Item"));
        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(item.Key, "Child"));

        await DictionaryItemService.DeleteAsync(item.Key, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.IsNull(EntityService.Get(item.Key));
            Assert.IsNull(EntityService.Get(child.Key));
        });
    }

    private async Task<EntityContainer> CreateContainerAsync(string name, Guid? parentKey = null)
    {
        Attempt<EntityContainer?, EntityContainerOperationStatus> result =
            await DictionaryItemContainerService.CreateAsync(null, name, parentKey, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create container '{name}': {result.Status}");
        return result.Result!;
    }

    private async Task<IDictionaryItem> CreateDictionaryItemAsync(IDictionaryItem item)
    {
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(item, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create dictionary item: {result.Status}");
        return result.Result;
    }

    private Guid? GetParentColumn(Guid key)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        return ScopeAccessor.AmbientScope!.Database.ExecuteScalar<Guid?>(
            ScopeAccessor.AmbientScope.Database.SqlContext.Sql()
                .Select<DictionaryDto>(x => x.Parent)
                .From<DictionaryDto>()
                .Where<DictionaryDto>(x => x.UniqueId == key));
    }
}
