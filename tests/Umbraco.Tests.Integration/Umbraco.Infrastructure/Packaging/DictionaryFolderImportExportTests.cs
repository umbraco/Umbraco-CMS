using System.Xml.Linq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Packaging;

/// <summary>
///     Tests that dictionary item folders survive an export to and an import from the UDT format.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DictionaryFolderImportExportTests : UmbracoIntegrationTest
{
    private IEntityXmlSerializer Serializer => GetRequiredService<IEntityXmlSerializer>();

    private IPackageDataInstallation PackageDataInstallation => GetRequiredService<IPackageDataInstallation>();

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IDictionaryItemContainerService DictionaryItemContainerService => GetRequiredService<IDictionaryItemContainerService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    [Test]
    public async Task Exporting_A_Folder_Includes_Its_Sub_Folders_And_Their_Dictionary_Items()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        EntityContainer subFolder = await CreateFolderAsync("Sub folder", folder.Key);
        IDictionaryItem item = await CreateItemAsync(new DictionaryItem("Item") { ContainerKey = folder.Key }, "Item value");
        IDictionaryItem child = await CreateItemAsync(new DictionaryItem(item.Key, "Child"), "Child value");
        IDictionaryItem subItem = await CreateItemAsync(new DictionaryItem("Sub item") { ContainerKey = subFolder.Key }, "Sub item value");
        await CreateItemAsync(new DictionaryItem("Root item"), "Root value");

        XElement xml = Serializer.SerializeDictionaryFolder(folder);

        Assert.AreEqual("DictionaryFolder", xml.Name.LocalName);
        Assert.AreEqual(folder.Key.ToString(), xml.Attribute("Key")?.Value);
        Assert.AreEqual("Folder", xml.Attribute("Name")?.Value);

        XElement subFolderElement = xml.Elements("DictionaryFolder").Single();
        Assert.AreEqual(subFolder.Key.ToString(), subFolderElement.Attribute("Key")?.Value);
        Assert.AreEqual(subItem.Key.ToString(), subFolderElement.Elements("DictionaryItem").Single().Attribute("Key")?.Value);

        XElement itemElement = xml.Elements("DictionaryItem").Single();
        Assert.AreEqual(item.Key.ToString(), itemElement.Attribute("Key")?.Value);
        Assert.AreEqual("Item value", itemElement.Elements("Value").Single().Value);
        Assert.AreEqual(child.Key.ToString(), itemElement.Elements("DictionaryItem").Single().Attribute("Key")?.Value);

        Assert.IsFalse(xml.Descendants("DictionaryItem").Any(x => x.Attribute("Name")?.Value == "Root item"));
    }

    [Test]
    public async Task Importing_A_Folder_Creates_The_Folders_And_Places_The_Dictionary_Items_In_Them()
    {
        Guid folderKey = Guid.NewGuid(), subFolderKey = Guid.NewGuid(), itemKey = Guid.NewGuid(), childKey = Guid.NewGuid(), subItemKey = Guid.NewGuid();
        XElement xml = FolderXml(
            folderKey,
            "Folder",
            FolderXml(subFolderKey, "Sub folder", ItemXml(subItemKey, "Sub item")),
            ItemXml(itemKey, "Item", ItemXml(childKey, "Child")));

        EntityContainer? imported = PackageDataInstallation.ImportDictionaryFolder(xml, Constants.Security.SuperUserId, null);

        Assert.IsNotNull(imported);
        Assert.AreEqual(folderKey, imported!.Key);
        Assert.AreEqual(Constants.System.Root, imported.ParentId);

        EntityContainer? subFolder = await DictionaryItemContainerService.GetAsync(subFolderKey);
        Assert.AreEqual(imported.Id, subFolder?.ParentId);
        Assert.AreEqual("Sub folder", subFolder?.Name);

        IDictionaryItem? item = await DictionaryItemService.GetAsync(itemKey);
        Assert.AreEqual(folderKey, item?.ContainerKey);
        Assert.AreEqual("Item value", item?.Translations.Single().Value);

        IDictionaryItem? subItem = await DictionaryItemService.GetAsync(subItemKey);
        Assert.AreEqual(subFolderKey, subItem?.ContainerKey);

        // nested dictionary items keep their dictionary item parent, as they always have
        IDictionaryItem? child = await DictionaryItemService.GetAsync(childKey);
#pragma warning disable CS0618 // Type or member is obsolete
        Assert.AreEqual(itemKey, child?.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
        Assert.IsNull(child?.ContainerKey);
    }

    [Test]
    public async Task An_Exported_Folder_Can_Be_Imported_Into_Another_Folder()
    {
        EntityContainer source = await CreateFolderAsync("Source");
        await CreateItemAsync(new DictionaryItem("Item") { ContainerKey = source.Key }, "Item value");
        XElement xml = Serializer.SerializeDictionaryFolder(source);

        // import as a new folder (new keys) to prove the export is a complete description of the folder
        Guid importedFolderKey = Guid.NewGuid(), importedItemKey = Guid.NewGuid();
        xml.SetAttributeValue("Key", importedFolderKey);
        xml.SetAttributeValue("Name", "Copy");
        xml.Element("DictionaryItem")!.SetAttributeValue("Key", importedItemKey);
        xml.Element("DictionaryItem")!.SetAttributeValue("Name", "Copied item");
        EntityContainer target = await CreateFolderAsync("Target");

        EntityContainer? imported = PackageDataInstallation.ImportDictionaryFolder(xml, Constants.Security.SuperUserId, target.Key);

        Assert.AreEqual(importedFolderKey, imported?.Key);
        Assert.AreEqual(target.Id, imported?.ParentId);
        IDictionaryItem? item = await DictionaryItemService.GetAsync(importedItemKey);
        Assert.AreEqual(importedFolderKey, item?.ContainerKey);
        Assert.AreEqual("Item value", item?.Translations.Single().Value);
    }

    [Test]
    public async Task Importing_A_Folder_Reuses_An_Existing_Folder_With_The_Same_Name_In_The_Same_Parent()
    {
        EntityContainer existing = await CreateFolderAsync("Folder");
        var itemKey = Guid.NewGuid();
        XElement xml = FolderXml(Guid.NewGuid(), "folder", ItemXml(itemKey, "Item"));

        EntityContainer? imported = PackageDataInstallation.ImportDictionaryFolder(xml, Constants.Security.SuperUserId, null);

        Assert.AreEqual(existing.Key, imported?.Key);
        Assert.AreEqual(1, (await DictionaryItemContainerService.GetAllAsync()).Count());
        Assert.AreEqual(existing.Key, (await DictionaryItemService.GetAsync(itemKey))?.ContainerKey);
    }

    [Test]
    public async Task Importing_A_Folder_Again_Updates_Without_Moving_Existing_Folders()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        EntityContainer other = await CreateFolderAsync("Other");
        XElement xml = Serializer.SerializeDictionaryFolder(folder);

        EntityContainer? imported = PackageDataInstallation.ImportDictionaryFolder(xml, Constants.Security.SuperUserId, other.Key);

        Assert.AreEqual(folder.Key, imported?.Key);
        Assert.AreEqual(Constants.System.Root, (await DictionaryItemContainerService.GetAsync(folder.Key))?.ParentId);
    }

    [Test]
    public async Task Importing_A_Dictionary_Item_Into_A_Folder_Places_It_In_The_Folder()
    {
        EntityContainer folder = await CreateFolderAsync("Folder");
        Guid itemKey = Guid.NewGuid(), childKey = Guid.NewGuid();

        PackageDataInstallation.ImportDictionaryItem(ItemXml(itemKey, "Item", ItemXml(childKey, "Child")), Constants.Security.SuperUserId, folder.Key);

        IDictionaryItem? item = await DictionaryItemService.GetAsync(itemKey);
        Assert.AreEqual(folder.Key, item?.ContainerKey);
#pragma warning disable CS0618 // Type or member is obsolete
        Assert.IsNull(item?.ParentId);
        Assert.AreEqual(itemKey, (await DictionaryItemService.GetAsync(childKey))?.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
    }

    [Test]
    public async Task Importing_A_Dictionary_Item_Below_A_Dictionary_Item_Still_Works()
    {
        IDictionaryItem parent = await CreateItemAsync(new DictionaryItem("Parent"), "Parent value");
        var itemKey = Guid.NewGuid();

        PackageDataInstallation.ImportDictionaryItem(ItemXml(itemKey, "Item"), Constants.Security.SuperUserId, parent.Key);

        IDictionaryItem? item = await DictionaryItemService.GetAsync(itemKey);
#pragma warning disable CS0618 // Type or member is obsolete
        Assert.AreEqual(parent.Key, item?.ParentId);
#pragma warning restore CS0618 // Type or member is obsolete
        Assert.IsNull(item?.ContainerKey);
    }

    private static XElement FolderXml(Guid key, string name, params XElement[] children)
        => new("DictionaryFolder", new XAttribute("Key", key), new XAttribute("Name", name), children);

    private static XElement ItemXml(Guid key, string name, params XElement[] children)
        => new(
            "DictionaryItem",
            new XAttribute("Key", key),
            new XAttribute("Name", name),
            new XElement("Value", new XAttribute("LanguageCultureAlias", "en-US"), new XCData($"{name} value")),
            children);

    private async Task<EntityContainer> CreateFolderAsync(string name, Guid? parentKey = null)
    {
        var result = await DictionaryItemContainerService.CreateAsync(null, name, parentKey, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());
        return result.Result!;
    }

    private async Task<IDictionaryItem> CreateItemAsync(IDictionaryItem item, string value)
    {
        ILanguage language = (await LanguageService.GetAsync("en-US"))!;
        item.Translations = [new DictionaryTranslation(language, value)];
        var result = await DictionaryItemService.CreateAsync(item, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());
        return result.Result;
    }
}
