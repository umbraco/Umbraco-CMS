using System.Linq.Expressions;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Dictionary;

/// <summary>
///     Tests exporting dictionary folders and importing them through the dictionary import endpoint.
/// </summary>
public class DictionaryFolderImportExportApiTests : ManagementApiTest<ExportDictionaryFolderController>
{
    private const string ApiRoot = "/umbraco/management/api/v1";

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    private ITemporaryFileService TemporaryFileService => GetRequiredService<ITemporaryFileService>();

    private JsonSerializerOptions BackOfficeJsonSerializerOptions => GetRequiredService<IOptionsMonitor<JsonOptions>>()
        .Get(Constants.JsonOptionsNames.BackOffice)
        .JsonSerializerOptions;

    protected override Expression<Func<ExportDictionaryFolderController, object>> MethodSelector { get; set; } =
        x => x.Export(CancellationToken.None, Guid.Empty);

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);
        builder.Services.Configure<ContentSettings>(options => options.AllowedUploadedFileExtensions = new HashSet<string> { "udt" });
    }

    [SetUp]
    public new async Task Setup() => await AuthenticateClientAsync(Client, "test@umbraco.com", UserPassword, isAdmin: true);

    [Test]
    public async Task Can_Export_A_Folder()
    {
        EntityContainer folder = await CreateFolderAsync();
        IDictionaryItem item = await CreateDictionaryItemAsync(folder.Key);

        HttpResponseMessage response = await Client.GetAsync($"{ApiRoot}/dictionary/folder/{folder.Key}/export");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        XElement xml = XElement.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual("DictionaryFolder", xml.Name.LocalName);
        Assert.AreEqual(folder.Key.ToString(), xml.Attribute("Key")?.Value);
        Assert.AreEqual(item.Key.ToString(), xml.Element("DictionaryItem")?.Attribute("Key")?.Value);
    }

    [Test]
    public async Task Exporting_A_Non_Existing_Folder_Returns_Not_Found()
    {
        HttpResponseMessage response = await Client.GetAsync($"{ApiRoot}/dictionary/folder/{Guid.NewGuid()}/export");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Test]
    public async Task Can_Import_A_Folder_At_The_Root()
    {
        Guid folderKey = Guid.NewGuid(), itemKey = Guid.NewGuid();

        HttpResponseMessage response = await ImportAsync(FolderXml(folderKey, itemKey), null);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync());
        StringAssert.Contains($"/dictionary/folder/{folderKey}", response.Headers.Location?.ToString());
        Assert.IsNotNull(await DictionaryItemContainerService.GetAsync(folderKey));
        Assert.AreEqual(folderKey, (await DictionaryItemService.GetAsync(itemKey))?.ContainerKey);
    }

    [Test]
    public async Task Can_Import_A_Folder_Into_A_Folder()
    {
        EntityContainer parent = await CreateFolderAsync();
        var folderKey = Guid.NewGuid();

        HttpResponseMessage response = await ImportAsync(FolderXml(folderKey, Guid.NewGuid()), parent.Key);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.AreEqual(parent.Id, (await DictionaryItemContainerService.GetAsync(folderKey))?.ParentId);
    }

    [Test]
    public async Task Cannot_Import_A_Folder_Below_A_Dictionary_Item()
    {
        IDictionaryItem parent = await CreateDictionaryItemAsync(null);
        var folderKey = Guid.NewGuid();

        HttpResponseMessage response = await ImportAsync(FolderXml(folderKey, Guid.NewGuid()), parent.Key);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsNull(await DictionaryItemContainerService.GetAsync(folderKey));
    }

    [Test]
    public async Task Can_Import_A_Dictionary_Item_Into_A_Folder()
    {
        EntityContainer folder = await CreateFolderAsync();
        var itemKey = Guid.NewGuid();

        HttpResponseMessage response = await ImportAsync(ItemXml(itemKey), folder.Key);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync());
        StringAssert.Contains($"/dictionary/{itemKey}", response.Headers.Location?.ToString());
        Assert.AreEqual(folder.Key, (await DictionaryItemService.GetAsync(itemKey))?.ContainerKey);
    }

    private async Task<HttpResponseMessage> ImportAsync(XElement xml, Guid? parentKey)
    {
        var bytes = Encoding.UTF8.GetBytes(xml.ToString());
        var temporaryFile = await TemporaryFileService.CreateAsync(new CreateTemporaryFileModel
        {
            FileName = "import.udt",
            Key = Guid.NewGuid(),
            OpenReadStream = () => new MemoryStream(bytes),
        });
        Assert.IsTrue(temporaryFile.Success, temporaryFile.Status.ToString());

        return await Client.PostAsJsonAsync(
            $"{ApiRoot}/dictionary/import",
            new ImportDictionaryRequestModel
            {
                TemporaryFile = new ReferenceByIdModel(temporaryFile.Result!.Key),
                Parent = parentKey.HasValue ? new ReferenceByIdModel(parentKey.Value) : null,
            },
            BackOfficeJsonSerializerOptions);
    }

    private static XElement FolderXml(Guid folderKey, Guid itemKey)
        => new("DictionaryFolder", new XAttribute("Key", folderKey), new XAttribute("Name", UniqueName("Folder")), ItemXml(itemKey));

    private static XElement ItemXml(Guid itemKey)
        => new("DictionaryItem", new XAttribute("Key", itemKey), new XAttribute("Name", UniqueName("Item")));

    private static string UniqueName(string name) => $"{name}-{Guid.NewGuid():N}";

    private async Task<EntityContainer> CreateFolderAsync()
    {
        var result = await DictionaryItemContainerService.CreateAsync(null, UniqueName("Folder"), null, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());
        return result.Result!;
    }

    private async Task<IDictionaryItem> CreateDictionaryItemAsync(Guid? folderKey)
    {
        var result = await DictionaryItemService.CreateAsync(
            new DictionaryItem(UniqueName("Item")) { ContainerKey = folderKey },
            Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());
        return result.Result;
    }
}
