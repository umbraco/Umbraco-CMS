using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Api.Management.Controllers.Dictionary.Tree;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary.Tree;
using Umbraco.Cms.Api.Management.ViewModels.Folder;
using Umbraco.Cms.Api.Management.ViewModels.Tree;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Dictionary;

/// <summary>
///     Tests covering dictionary folders through the Management API: the folder endpoints, the version 2.0 tree
///     that includes folders, and placing dictionary items in folders.
/// </summary>
public class DictionaryFolderTests : ManagementApiTest<RootDictionaryTreeControllerV2_0>
{
    private const string ApiRoot = "/umbraco/management/api";

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    private JsonSerializerOptions BackOfficeJsonSerializerOptions => GetRequiredService<IOptionsMonitor<JsonOptions>>()
        .Get(Constants.JsonOptionsNames.BackOffice)
        .JsonSerializerOptions;

    protected override Expression<Func<RootDictionaryTreeControllerV2_0, object>> MethodSelector { get; set; } =
        x => x.Root(CancellationToken.None, 0, 100, false);

    [SetUp]
    public new async Task Setup() => await AuthenticateClientAsync(Client, "test@umbraco.com", UserPassword, isAdmin: true);

    [Test]
    public async Task Can_Create_Get_And_Delete_A_Folder()
    {
        var key = Guid.NewGuid();

        HttpResponseMessage createResponse = await Client.PostAsJsonAsync(
            $"{ApiRoot}/v1/dictionary/folder",
            new CreateFolderRequestModel { Id = key, Name = UniqueName("Folder") },
            BackOfficeJsonSerializerOptions);
        Assert.AreEqual(HttpStatusCode.Created, createResponse.StatusCode, await createResponse.Content.ReadAsStringAsync());

        FolderResponseModel? folder = await Client.GetFromJsonAsync<FolderResponseModel>($"{ApiRoot}/v1/dictionary/folder/{key}", BackOfficeJsonSerializerOptions);
        Assert.AreEqual(key, folder?.Id);

        HttpResponseMessage deleteResponse = await Client.DeleteAsync($"{ApiRoot}/v1/dictionary/folder/{key}");
        Assert.AreEqual(HttpStatusCode.OK, deleteResponse.StatusCode, await deleteResponse.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task Cannot_Delete_A_Folder_With_Dictionary_Items()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        await CreateDictionaryItemAsync(new DictionaryItem(UniqueName("Item")) { ContainerKey = folder.Key });

        HttpResponseMessage response = await Client.DeleteAsync($"{ApiRoot}/v1/dictionary/folder/{folder.Key}");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Test]
    public async Task Can_Create_A_Dictionary_Item_In_A_Folder()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        var key = Guid.NewGuid();

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            $"{ApiRoot}/v1/dictionary",
            new CreateDictionaryItemRequestModel { Id = key, Name = UniqueName("Item"), Parent = new ReferenceByIdModel(folder.Key) },
            BackOfficeJsonSerializerOptions);
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync());

        IDictionaryItem? created = await DictionaryItemService.GetAsync(key);
        Assert.AreEqual(folder.Key, created?.ContainerKey);
    }

    [Test]
    public async Task Can_Move_A_Dictionary_Item_To_A_Folder()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem(UniqueName("Item")));

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"{ApiRoot}/v1/dictionary/{item.Key}/move",
            new MoveDictionaryRequestModel { Target = new ReferenceByIdModel(folder.Key) },
            BackOfficeJsonSerializerOptions);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

        IDictionaryItem? moved = await DictionaryItemService.GetAsync(item.Key);
        Assert.AreEqual(folder.Key, moved?.ContainerKey);
    }

    [Test]
    public async Task Tree_Root_Contains_Folders_And_Root_Dictionary_Items_Only()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        IDictionaryItem atRoot = await CreateDictionaryItemAsync(new DictionaryItem(UniqueName("AtRoot")));
        IDictionaryItem inFolder = await CreateDictionaryItemAsync(new DictionaryItem(UniqueName("InFolder")) { ContainerKey = folder.Key });

        PagedViewModel<DictionaryTreeItemResponseModel> root = await GetAsync<PagedViewModel<DictionaryTreeItemResponseModel>>($"{ApiRoot}/v2/tree/dictionary/root");

        Assert.Multiple(() =>
        {
            Assert.That(root.Items.Select(x => x.Id), Is.SupersetOf(new[] { folder.Key, atRoot.Key }));
            Assert.That(root.Items.Select(x => x.Id), Does.Not.Contain(inFolder.Key));
            Assert.IsTrue(root.Items.Single(x => x.Id == folder.Key).IsFolder);
            Assert.IsTrue(root.Items.Single(x => x.Id == folder.Key).HasChildren);
            Assert.IsFalse(root.Items.Single(x => x.Id == atRoot.Key).IsFolder);
        });
    }

    [Test]
    public async Task Tree_Children_Of_A_Folder_Are_Named_By_Their_Full_Key()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        var longKey = new string('k', 300);
        IDictionaryItem item = await CreateDictionaryItemAsync(new DictionaryItem(longKey) { ContainerKey = folder.Key });

        PagedViewModel<DictionaryTreeItemResponseModel> children = await GetAsync<PagedViewModel<DictionaryTreeItemResponseModel>>(
            $"{ApiRoot}/v2/tree/dictionary/children?parentId={folder.Key}");

        DictionaryTreeItemResponseModel child = children.Items.Single();
        Assert.Multiple(() =>
        {
            Assert.AreEqual(item.Key, child.Id);
            Assert.AreEqual(longKey, child.Name);
            Assert.AreEqual(folder.Key, child.Parent?.Id);
            Assert.IsTrue(child.ParentIsFolder);
        });
    }

    [Test]
    public async Task Tree_Ancestors_Include_The_Folders()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        IDictionaryItem parent = await CreateDictionaryItemAsync(new DictionaryItem(UniqueName("Parent")) { ContainerKey = folder.Key });
        IDictionaryItem child = await CreateDictionaryItemAsync(new DictionaryItem(parent.Key, UniqueName("Child")));

        DictionaryTreeItemResponseModel[] ancestors = await GetAsync<DictionaryTreeItemResponseModel[]>(
            $"{ApiRoot}/v2/tree/dictionary/ancestors?descendantId={child.Key}");

        Assert.AreEqual(new[] { folder.Key, parent.Key, child.Key }, ancestors.Select(x => x.Id).ToArray());
    }

    [Test]
    public async Task Version_1_0_Tree_Root_Is_Unchanged_And_Lists_Dictionary_Items_In_Folders_At_The_Root()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        IDictionaryItem inFolder = await CreateDictionaryItemAsync(new DictionaryItem(UniqueName("InFolder")) { ContainerKey = folder.Key });

        PagedViewModel<NamedEntityTreeItemResponseModel> root = await GetAsync<PagedViewModel<NamedEntityTreeItemResponseModel>>($"{ApiRoot}/v1/tree/dictionary/root");

        Assert.That(root.Items.Select(x => x.Id), Does.Contain(inFolder.Key));
    }

    // The database is shared by the tests of the fixture, and folder names and dictionary keys must be unique.
    private static string UniqueName(string name) => $"{name}-{Guid.NewGuid():N}";

    private async Task<T> GetAsync<T>(string url)
    {
        HttpResponseMessage response = await Client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

        T? result = await response.Content.ReadFromJsonAsync<T>(BackOfficeJsonSerializerOptions);
        Assert.IsNotNull(result);
        return result!;
    }

    private async Task<EntityContainer> CreateFolderAsync(string name)
    {
        Attempt<EntityContainer?, EntityContainerOperationStatus> result =
            await DictionaryItemContainerService.CreateAsync(null, UniqueName(name), null, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create folder '{name}': {result.Status}");
        return result.Result!;
    }

    private async Task<IDictionaryItem> CreateDictionaryItemAsync(IDictionaryItem item)
    {
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(item, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create dictionary item: {result.Status}");
        return result.Result;
    }
}
