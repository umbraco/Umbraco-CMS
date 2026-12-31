// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Xml.Linq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Packaging;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Attributes;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services.Importing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Packaging;

[TestFixture]
[Category("Slow")]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, WithApplication = true)]
internal sealed class PackageDataInstallationTests : UmbracoIntegrationTestWithContent
{
    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IPackageDataInstallation PackageDataInstallation => GetRequiredService<IPackageDataInstallation>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    [HideFromTypeFinder]
    [DataEditor("7e062c13-7c41-4ad9-b389-41d88aeef87c")]
    public class Editor1 : DataEditor
    {
        public Editor1(IDataValueEditorFactory dataValueEditorFactory)
            : base(dataValueEditorFactory)
        {
        }
    }

    [HideFromTypeFinder]
    [DataEditor("d15e1281-e456-4b24-aa86-1dda3e4299d5")]
    public class Editor2 : DataEditor
    {
        public Editor2(IDataValueEditorFactory dataValueEditorFactory)
            : base(dataValueEditorFactory)
        {
        }
    }

    public override async Task CreateTestDataAsync()
    {
        DeleteAllTemplateViewFiles();
        await base.CreateTestDataAsync();
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_uBlogsy_ContentTypes_And_Verify_Structure()
    {
        // Arrange
        var strXml = ImportResources.uBlogsy_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var dataTypes = PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);

        var numberOfTemplates = (from doc in templateElement.Elements("Template") select doc).Count();
        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert
        Assert.That(dataTypes.Any(), Is.True);
        Assert.That(templates.Any(), Is.True);
        Assert.That(templates.Count(), Is.EqualTo(numberOfTemplates));
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));

        var uBlogsyBaseDocType = contentTypes.First(x => x.Alias == "uBlogsyBaseDocType");
        Assert.That(uBlogsyBaseDocType.PropertyTypes.Count(), Is.EqualTo(5));
        Assert.That(uBlogsyBaseDocType.PropertyGroups.Any(), Is.False);

        var uBlogsyBasePage = contentTypes.First(x => x.Alias == "uBlogsyBasePage");
        Assert.That(uBlogsyBasePage.ContentTypeCompositionExists("uBlogsyBaseDocType"), Is.True);
        Assert.That(uBlogsyBasePage.PropertyTypes.Count(), Is.EqualTo(7));
        Assert.That(uBlogsyBasePage.PropertyGroups.Count, Is.EqualTo(3));
        Assert.That(uBlogsyBasePage.PropertyGroups["content"].PropertyTypes.Count, Is.EqualTo(3));
        Assert.That(uBlogsyBasePage.PropertyGroups["sEO"].PropertyTypes.Count(), Is.EqualTo(3));
        Assert.That(uBlogsyBasePage.PropertyGroups["navigation"].PropertyTypes.Count(), Is.EqualTo(1));
        Assert.That(uBlogsyBasePage.CompositionPropertyTypes.Count(), Is.EqualTo(12));

        var uBlogsyLanding = contentTypes.First(x => x.Alias == "uBlogsyLanding");
        Assert.That(uBlogsyLanding.ContentTypeCompositionExists("uBlogsyBasePage"), Is.True);
        Assert.That(uBlogsyLanding.ContentTypeCompositionExists("uBlogsyBaseDocType"), Is.True);
        Assert.That(uBlogsyLanding.PropertyTypes.Count(), Is.EqualTo(5));
        Assert.That(uBlogsyLanding.PropertyGroups.Count(), Is.EqualTo(2));
        Assert.That(uBlogsyLanding.CompositionPropertyTypes.Count(), Is.EqualTo(17));
        Assert.That(uBlogsyLanding.CompositionPropertyGroups.Count(), Is.EqualTo(5));
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_Inherited_ContentTypes_And_Verify_PropertyTypes_UniqueIds()
    {
        // Arrange
        var strXml = ImportResources.InheritedDocTypes_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var dataTypes = PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);

        // Assert
        var mRBasePage = contentTypes.First(x => x.Alias == "MRBasePage");
        await using var scope = ScopeProvider.CreateScope();
        foreach (var propertyType in mRBasePage.PropertyTypes)
        {
            var propertyTypeDto =
                ScopeAccessor.AmbientScope.Database.First<PropertyTypeDto>("WHERE id = @id", new { id = propertyType.Id });
            Assert.AreEqual(propertyTypeDto.UniqueId, propertyType.Key);
        }
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_Inherited_ContentTypes_And_Verify_PropertyGroups_And_PropertyTypes()
    {
        // Arrange
        var strXml = ImportResources.InheritedDocTypes_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var dataTypes = PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);

        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert
        Assert.That(dataTypes.Any(), Is.False);
        Assert.That(templates.Any(), Is.False);
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));

        var mRBasePage = contentTypes.First(x => x.Alias == "MRBasePage");
        Assert.That(mRBasePage.PropertyTypes.Count(), Is.EqualTo(3));
        Assert.That(mRBasePage.PropertyGroups.Count(), Is.EqualTo(1));
        Assert.That(mRBasePage.PropertyGroups["metadaten"].PropertyTypes.Count(), Is.EqualTo(2));

        var mRStartPage = contentTypes.First(x => x.Alias == "MRStartPage");
        Assert.That(mRStartPage.ContentTypeCompositionExists("MRBasePage"), Is.True);
        Assert.That(mRStartPage.PropertyTypes.Count(), Is.EqualTo(28));
        Assert.That(mRStartPage.PropertyGroups.Count(), Is.EqualTo(7));

        var propertyGroups = mRStartPage.CompositionPropertyGroups.Where(x => x.Name == "Metadaten");
        var propertyTypes = propertyGroups.SelectMany(x => x.PropertyTypes);
        Assert.That(propertyGroups.Count(), Is.EqualTo(2));
        Assert.That(propertyTypes.Count(), Is.EqualTo(6));
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_Template_Package_Xml()
    {
        // Arrange
        var strXml = ImportResources.StandardMvc_Package;
        var xml = XElement.Parse(strXml);
        var element = xml.Descendants("Templates").First();

        var init = (await TemplateService.GetAllAsync()).Count();

        // Act
        var templates = await PackageDataInstallation.ImportTemplatesAsync(element.Elements("Template").ToList(), -1);
        var numberOfTemplates = (from doc in element.Elements("Template") select doc).Count();
        var allTemplates = await TemplateService.GetAllAsync();

        // Assert
        Assert.That(templates, Is.Not.Null);
        Assert.That(templates.Any(), Is.True);
        Assert.That(templates.Count(), Is.EqualTo(numberOfTemplates));

        Assert.AreEqual(init + numberOfTemplates, allTemplates.Count());
        Assert.IsTrue(allTemplates.All(x => x.Content.Contains("UmbracoViewPage")));
    }

    [Test]
    public async Task Can_Import_Single_Template()
    {
        // Arrange
        var strXml = ImportResources.StandardMvc_Package;
        var xml = XElement.Parse(strXml);
        var element = xml.Descendants("Templates").First();

        // Act
        var templates = await PackageDataInstallation.ImportTemplateAsync(element.Elements("Template").First(), -1);

        // Assert
        Assert.That(templates, Is.Not.Null);
        Assert.That(templates.Any(), Is.True);
        Assert.That(templates.Count(), Is.EqualTo(1));

        var template = templates.First();
        Assert.AreEqual(template.Name, "Articles");
    }

    [Test]
    public async Task Can_Import_Single_Template_With_Key()
    {
        // Arrange
        var strXml = ImportResources.StandardMvc_Package;
        var xml = XElement.Parse(strXml);
        var element = xml.Descendants("Templates").First();

        var firstTemplateElement = element.Elements("Template").First();
        var key = Guid.NewGuid();
        firstTemplateElement.Add(new XElement("Key", key));

        // Act
        var templates = await PackageDataInstallation.ImportTemplateAsync(firstTemplateElement, -1);

        // Assert
        Assert.That(templates, Is.Not.Null);
        Assert.That(templates.Any(), Is.True);
        Assert.That(templates.Count(), Is.EqualTo(1));

        var template = templates.First();
        Assert.AreEqual(template.Name, "Articles");
        Assert.AreEqual(template.Key, key);
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_StandardMvc_ContentTypes_Package_Xml()
    {
        // Arrange
        var strXml = ImportResources.StandardMvc_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var dataTypeDefinitions =
            PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);
        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert
        Assert.That(dataTypeDefinitions, Is.Not.Null);
        Assert.That(dataTypeDefinitions.Any(), Is.True);
        Assert.That(templates.Any(), Is.True);
        Assert.That(contentTypes, Is.Not.Null);
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));
        Assert.That(contentTypes.Count(x => x.ParentId == -1), Is.EqualTo(1));

        var contentMaster = contentTypes.First(x => x.Alias == "ContentMaster");
        Assert.That(contentMaster.PropertyTypes.Count(), Is.EqualTo(3));
        Assert.That(contentMaster.PropertyGroups.Count(), Is.EqualTo(1));
        Assert.That(contentMaster.PropertyGroups["sEO"].PropertyTypes.Count(), Is.EqualTo(3));
        Assert.That(contentMaster.ContentTypeCompositionExists("Base"), Is.True);

        var propertyGroupId = contentMaster.PropertyGroups["sEO"].Id;
        Assert.That(
            contentMaster.PropertyGroups["sEO"].PropertyTypes.Any(x => x.PropertyGroupId.Value != propertyGroupId),
            Is.False);
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_StandardMvc_ContentTypes_And_Templates_Xml()
    {
        // Arrange
        var strXml = ImportResources.StandardMvc_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var dataTypeDefinitions =
            PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);
        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert - Re-Import contenttypes doesn't throw
        Assert.DoesNotThrow(() =>
            PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1));
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));
        Assert.That(dataTypeDefinitions, Is.Not.Null);
        Assert.That(dataTypeDefinitions.Any(), Is.True);
        Assert.That(templates.Any(), Is.True);
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_Fanoe_Starterkit_ContentTypes_And_Templates_Xml()
    {
        // Arrange
        var strXml = ImportResources.Fanoe_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var dataTypeDefinitions =
            PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);
        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert - Re-Import contenttypes doesn't throw
        Assert.DoesNotThrow(() =>
            PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1));
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));
        Assert.That(dataTypeDefinitions, Is.Not.Null);
        Assert.That(dataTypeDefinitions.Any(), Is.True);
        Assert.That(templates.Any(), Is.True);
    }

    [Test]
    public void Can_Import_Content_Package_Xml()
    {
        // Arrange
        var strXml = ImportResources.StandardMvc_Package;
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var docTypesElement = xml.Descendants("DocumentTypes").First();
        var element = xml.Descendants("DocumentSet").First();
        var packageDocument = CompiledPackageContentBase.Create(element);

        // Act
        var dataTypeDefinitions =
            PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypesElement.Elements("DocumentType"), -1);
        var importedContentTypes = contentTypes.ToDictionary(x => x.Alias, x => x);
        var contents = PackageDataInstallation.ImportContentBase(packageDocument.Yield(), importedContentTypes, -1, ContentTypeService, ContentService);
        var numberOfDocs = (from doc in element.Descendants()
                            where (string)doc.Attribute("isDoc") == string.Empty
                            select doc).Count();

        // Assert
        Assert.That(contents, Is.Not.Null);
        Assert.That(dataTypeDefinitions.Any(), Is.True);
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contents.Any(), Is.True);
        Assert.That(contents.Count(), Is.EqualTo(numberOfDocs));
    }

    [Test]
    [LongRunning]
    public void Can_Import_Media_Package_Xml()
    {
        // Arrange
        var strXml = ImportResources.MediaTypesAndMedia_Package_xml;
        var xml = XElement.Parse(strXml);
        var mediaTypesElement = xml.Descendants("MediaTypes").First();
        var element = xml.Descendants("MediaSet").First();
        var packageMedia = CompiledPackageContentBase.Create(element);

        // Act
        var mediaTypes = PackageDataInstallation.ImportMediaTypes(mediaTypesElement.Elements("MediaType"), -1);
        var importedMediaTypes = mediaTypes.ToDictionary(x => x.Alias, x => x);
        var medias = PackageDataInstallation.ImportContentBase(packageMedia.Yield(), importedMediaTypes, -1, MediaTypeService, MediaService);
        var numberOfDocs = (from doc in element.Descendants()
                            where (string)doc.Attribute("isDoc") == string.Empty
                            select doc).Count();

        // Assert
        Assert.That(medias, Is.Not.Null);
        Assert.That(mediaTypes.Any(), Is.True);
        Assert.That(medias.Any(), Is.True);
        Assert.That(medias.Count(), Is.EqualTo(numberOfDocs));
    }

    [Test]
    public void Can_Import_CheckboxList_Content_Package_Xml_With_Property_Editor_Aliases()
        => AssertCheckBoxListTests(ImportResources.CheckboxList_Content_Package);

    private void AssertCheckBoxListTests(string strXml)
    {
        // Arrange
        var xml = XElement.Parse(strXml);
        var dataTypeElement = xml.Descendants("DataTypes").First();
        var docTypesElement = xml.Descendants("DocumentTypes").First();
        var element = xml.Descendants("DocumentSet").First();
        var packageDocument = CompiledPackageContentBase.Create(element);

        // Act
        var dataTypeDefinitions =
            PackageDataInstallation.ImportDataTypes(dataTypeElement.Elements("DataType").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypesElement.Elements("DocumentType"), -1);
        var importedContentTypes = contentTypes.ToDictionary(x => x.Alias, x => x);
        var contents = PackageDataInstallation.ImportContentBase(packageDocument.Yield(), importedContentTypes, -1, ContentTypeService, ContentService);
        var numberOfDocs = (from doc in element.Descendants()
                            where (string)doc.Attribute("isDoc") == string.Empty
                            select doc).Count();

        string configuration;
        using (var scope = ScopeProvider.CreateScope())
        {
            var dtos = ScopeAccessor.AmbientScope.Database.Fetch<DataTypeDto>("WHERE nodeId = @Id", new { dataTypeDefinitions.First().Id });
            configuration = dtos.Single().Configuration;
        }

        // Assert
        Assert.That(dataTypeDefinitions, Is.Not.Null);
        Assert.That(dataTypeDefinitions.Any(), Is.True);
        Assert.AreEqual(Constants.PropertyEditors.Aliases.CheckBoxList, dataTypeDefinitions.First().EditorAlias);
        Assert.That(contents, Is.Not.Null);
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contents.Any(), Is.True);
        Assert.That(contents.Count(), Is.EqualTo(numberOfDocs));
        Assert.AreEqual(
            "{\"items\":[\"test\",\"test3\",\"test2\"]}",
            configuration);
    }

    [Test]
    public async Task Can_Import_Templates_Package_Xml_With_Invalid_Master()
    {
        // Arrange
        var strXml = ImportResources.XsltSearch_Package;
        var xml = XElement.Parse(strXml);
        var templateElement = xml.Descendants("Templates").First();

        // Act
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var numberOfTemplates = (from doc in templateElement.Elements("Template") select doc).Count();

        // Assert
        Assert.That(templates.Any(), Is.True);
        Assert.That(templates.Count(), Is.EqualTo(numberOfTemplates));
    }

    [Test]
    public void Can_Import_Single_DocType()
    {
        // Arrange
        var strXml = ImportResources.SingleDocType;
        var docTypeElement = XElement.Parse(strXml);

        // Act
        var contentTypes = PackageDataInstallation.ImportDocumentType(docTypeElement, -1);

        // Assert
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Any(x => x.HasIdentity == false), Is.False);
        Assert.That(contentTypes.Count(), Is.EqualTo(1));
    }

    [Test]
    public void Can_Export_Single_DocType()
    {
        // Arrange
        var strXml = ImportResources.SingleDocType;
        var docTypeElement = XElement.Parse(strXml);

        var serializer = GetRequiredService<IEntityXmlSerializer>();

        // Act
        var contentTypes = PackageDataInstallation.ImportDocumentType(docTypeElement, -1);
        var contentType = contentTypes.FirstOrDefault();
        var element = serializer.Serialize(contentType);

        // Assert
        Assert.That(element, Is.Not.Null);
        Assert.That(element.Element("Info"), Is.Not.Null);
        Assert.That(element.Element("Structure"), Is.Not.Null);
        Assert.That(element.Element("GenericProperties"), Is.Not.Null);
        Assert.That(element.Element("Tabs"), Is.Not.Null);

        // Can't compare this XElement because the templates are not imported (they don't exist)
        //// Assert.That(XNode.DeepEquals(docTypeElement, element), Is.True);
    }

    [Test]
    [LongRunning]
    public void Can_ReImport_Single_DocType()
    {
        // Arrange
        var strXml = ImportResources.SingleDocType;
        var docTypeElement = XElement.Parse(strXml);

        // Act
        var contentTypes = PackageDataInstallation.ImportDocumentType(docTypeElement, -1);
        var contentTypesUpdated = PackageDataInstallation.ImportDocumentType(docTypeElement, -1);

        // Assert
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Any(x => x.HasIdentity == false), Is.False);
        Assert.That(contentTypes.Count(), Is.EqualTo(1));
        Assert.That(contentTypes.First().AllowedContentTypes.Count(), Is.EqualTo(1));

        Assert.That(contentTypesUpdated.Any(), Is.True);
        Assert.That(contentTypesUpdated.Any(x => x.HasIdentity == false), Is.False);
        Assert.That(contentTypesUpdated.Count(), Is.EqualTo(1));
        Assert.That(contentTypesUpdated.First().AllowedContentTypes.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Can_ReImport_Templates_To_Update()
    {
        var newPackageXml = XElement.Parse(ImportResources.TemplateOnly_Package);
        var updatedPackageXml = XElement.Parse(ImportResources.TemplateOnly_Updated_Package);

        var templateElement = newPackageXml.Descendants("Templates").First();
        var templateElementUpdated = updatedPackageXml.Descendants("Templates").First();

        // kill default test data
        await TemplateService.DeleteAsync("defaultTemplate", Constants.Security.SuperUserKey);

        // Act
        var numberOfTemplates = (from doc in templateElement.Elements("Template") select doc).Count();
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var templatesAfterUpdate =
            await PackageDataInstallation.ImportTemplatesAsync(templateElementUpdated.Elements("Template").ToList(), -1);
        var allTemplates = await TemplateService.GetAllAsync();

        // Assert
        Assert.That(templates.Any(), Is.True);
        Assert.That(templates.Count(), Is.EqualTo(numberOfTemplates));
        Assert.That(templatesAfterUpdate.Count(), Is.EqualTo(numberOfTemplates));
        Assert.That(allTemplates.Count(), Is.EqualTo(numberOfTemplates));
        Assert.That(allTemplates.First(x => x.Alias == "umbHomepage").Content, Contains.Substring("THIS HAS BEEN UPDATED!"));
    }

    [Test]
    public async Task Can_Import_DictionaryItems()
    {
        // Arrange
        const string expectedEnglishParentValue = "ParentValue";
        const string expectedNorwegianParentValue = "ForelderVerdi";
        const string expectedEnglishChildValue = "ChildValue";
        const string expectedNorwegianChildValue = "BarnVerdi";

        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var dictionaryItemsElement = newPackageXml.Elements("DictionaryItems").First();

        await AddLanguages();

        // Act
        PackageDataInstallation.ImportDictionaryItems(dictionaryItemsElement.Elements("DictionaryItem"), Constants.Security.SuperUserId);

        // Assert
        await AssertDictionaryItem("Parent", expectedEnglishParentValue, "en-GB");
        await AssertDictionaryItem("Parent", expectedNorwegianParentValue, "nb-NO");
        await AssertDictionaryItem("Child", expectedEnglishChildValue, "en-GB");
        await AssertDictionaryItem("Child", expectedNorwegianChildValue, "nb-NO");
    }

    [Test]
    public async Task Can_Import_Nested_DictionaryItems()
    {
        // Arrange
        const string parentKey = "Parent";
        const string childKey = "Child";

        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var dictionaryItemsElement = newPackageXml.Elements("DictionaryItems").First();

        await AddLanguages();

        // Act
        var dictionaryItems =
            PackageDataInstallation.ImportDictionaryItems(dictionaryItemsElement.Elements("DictionaryItem"), Constants.Security.SuperUserId);

        // Assert
        Assert.That(await DictionaryItemService.ExistsAsync(parentKey), "DictionaryItem parentKey does not exist");
        Assert.That(await DictionaryItemService.ExistsAsync(childKey), "DictionaryItem childKey does not exist");

        var parentDictionaryItem = await DictionaryItemService.GetAsync(parentKey);
        var childDictionaryItem = await DictionaryItemService.GetAsync(childKey);

        Assert.That(parentDictionaryItem.ParentId, Is.Not.EqualTo(childDictionaryItem.ParentId));
        Assert.That(childDictionaryItem.ParentId, Is.EqualTo(parentDictionaryItem.Key));
    }

    [Test]
    public async Task WhenExistingDictionaryKey_ImportsNewChildren()
    {
        // Arrange
        const string expectedEnglishParentValue = "ExistingParentValue";
        const string expectedNorwegianParentValue = "EksisterendeForelderVerdi";
        const string expectedEnglishChildValue = "ChildValue";
        const string expectedNorwegianChildValue = "BarnVerdi";

        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var dictionaryItemsElement = newPackageXml.Elements("DictionaryItems").First();

        await AddLanguages();
        await AddExistingEnglishAndNorwegianParentDictionaryItem(expectedEnglishParentValue, expectedNorwegianParentValue);

        // Act
        PackageDataInstallation.ImportDictionaryItems(dictionaryItemsElement.Elements("DictionaryItem"), Constants.Security.SuperUserId);

        // Assert
        await AssertDictionaryItem("Parent", expectedEnglishParentValue, "en-GB");
        await AssertDictionaryItem("Parent", expectedNorwegianParentValue, "nb-NO");
        await AssertDictionaryItem("Child", expectedEnglishChildValue, "en-GB");
        await AssertDictionaryItem("Child", expectedNorwegianChildValue, "nb-NO");
    }

    [Test]
    public async Task WhenExistingDictionaryKey_OnlyAddsNewLanguages()
    {
        // Arrange
        const string expectedEnglishParentValue = "ExistingParentValue";
        const string expectedNorwegianParentValue = "ForelderVerdi";
        const string expectedEnglishChildValue = "ChildValue";
        const string expectedNorwegianChildValue = "BarnVerdi";

        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var dictionaryItemsElement = newPackageXml.Elements("DictionaryItems").First();

        await AddLanguages();
        await AddExistingEnglishParentDictionaryItem(expectedEnglishParentValue);

        // Act
        PackageDataInstallation.ImportDictionaryItems(dictionaryItemsElement.Elements("DictionaryItem"), Constants.Security.SuperUserId);

        // Assert
        await AssertDictionaryItem("Parent", expectedEnglishParentValue, "en-GB");
        await AssertDictionaryItem("Parent", expectedNorwegianParentValue, "nb-NO");
        await AssertDictionaryItem("Child", expectedEnglishChildValue, "en-GB");
        await AssertDictionaryItem("Child", expectedNorwegianChildValue, "nb-NO");
    }

    [Test]
    public async Task Can_Import_Languages()
    {
        // Arrange
        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var languageItemsElement = newPackageXml.Elements("Languages").First();

        // Act
        var languages = PackageDataInstallation.ImportLanguages(languageItemsElement.Elements("Language"), Constants.Security.SuperUserId);
        var allLanguages = await LanguageService.GetAllAsync();

        // Assert
        Assert.That(languages.Any(x => x.HasIdentity == false), Is.False);
        foreach (var language in languages)
        {
            Assert.That(allLanguages.Any(x => x.IsoCode == language.IsoCode), Is.True);
        }
    }

    [Test]
    [LongRunning]
    public async Task Can_Import_Package_With_Compositions()
    {
        // Arrange
        var strXml = ImportResources.CompositionsTestPackage;
        var xml = XElement.Parse(strXml);
        var templateElement = xml.Descendants("Templates").First();
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var templates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);
        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert
        Assert.That(contentTypes, Is.Not.Null);
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));
        Assert.That(contentTypes.Count(x => x.ParentId == -1), Is.EqualTo(3));

        var textpage = contentTypes.First(x => x.Alias.Equals("umbTextyPage"));
        Assert.That(textpage.ParentId, Is.Not.EqualTo(-1));
        Assert.That(textpage.ContentTypeComposition.Count(), Is.EqualTo(3));
        Assert.That(textpage.ContentTypeCompositionExists("umbMaster"), Is.True);
        Assert.That(textpage.ContentTypeCompositionExists("Meta"), Is.True);
        Assert.That(textpage.ContentTypeCompositionExists("Seo"), Is.True);
    }

    [Test]
    public void Can_Import_Package_With_Compositions_Ordered()
    {
        // Arrange
        var strXml = ImportResources.CompositionsTestPackage_Random;
        var xml = XElement.Parse(strXml);
        var docTypeElement = xml.Descendants("DocumentTypes").First();

        // Act
        var contentTypes = PackageDataInstallation.ImportDocumentTypes(docTypeElement.Elements("DocumentType"), -1);
        var numberOfDocTypes = (from doc in docTypeElement.Elements("DocumentType") select doc).Count();

        // Assert
        Assert.That(contentTypes, Is.Not.Null);
        Assert.That(contentTypes.Any(), Is.True);
        Assert.That(contentTypes.Count(), Is.EqualTo(numberOfDocTypes));

        var testContentType = contentTypes.First(x => x.Alias.Equals("CompositeTest"));
        Assert.That(testContentType.ContentTypeComposition.Count(), Is.EqualTo(3));
        Assert.That(testContentType.ContentTypeCompositionExists("Content"), Is.True);
        Assert.That(testContentType.ContentTypeCompositionExists("Meta"), Is.True);
        Assert.That(testContentType.ContentTypeCompositionExists("Seo"), Is.True);
    }

    [Test]
    public void ImportDocumentType_NewTypeWithOmittedHistoryCleanupPolicy_InsertsDefaultPolicy()
    {
        // Arrange
        var withoutCleanupPolicy = XElement.Parse(ImportResources.SingleDocType);

        // Act
        var contentTypes = PackageDataInstallation
            .ImportDocumentType(withoutCleanupPolicy, -1)
            .OfType<IContentType>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotNull(contentTypes.Single().HistoryCleanup);
            Assert.IsFalse(contentTypes.Single().HistoryCleanup.PreventCleanup);
        });
    }

    [Test]
    public void ImportDocumentType_WithHistoryCleanupPolicyElement_ImportsWithCorrectValues()
    {
        // Arrange
        var docTypeElement = XElement.Parse(ImportResources.SingleDocType_WithCleanupPolicy);

        // Act
        var contentTypes = PackageDataInstallation
            .ImportDocumentType(docTypeElement, -1)
            .OfType<IContentType>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotNull(contentTypes.Single().HistoryCleanup);
            Assert.IsTrue(contentTypes.Single().HistoryCleanup.PreventCleanup);
            Assert.AreEqual(1, contentTypes.Single().HistoryCleanup.KeepAllVersionsNewerThanDays);
            Assert.AreEqual(2, contentTypes.Single().HistoryCleanup.KeepLatestVersionPerDayForDays);
        });
    }

    [Test]
    public void ImportDocumentType_ExistingTypeWithOmittedHistoryCleanupPolicy_DoesNotOverwriteDatabaseContent()
    {
        // Arrange
        var withoutCleanupPolicy = XElement.Parse(ImportResources.SingleDocType);
        var withCleanupPolicy = XElement.Parse(ImportResources.SingleDocType_WithCleanupPolicy);

        // Act
        var contentTypes = PackageDataInstallation
            .ImportDocumentType(withCleanupPolicy, -1)
            .OfType<IContentType>();

        var contentTypesUpdated = PackageDataInstallation
            .ImportDocumentType(withoutCleanupPolicy, -1)
            .OfType<IContentType>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotNull(contentTypes.Single().HistoryCleanup);
            Assert.IsTrue(contentTypes.Single().HistoryCleanup.PreventCleanup);
            Assert.AreEqual(1, contentTypes.Single().HistoryCleanup.KeepAllVersionsNewerThanDays);
            Assert.AreEqual(2, contentTypes.Single().HistoryCleanup.KeepLatestVersionPerDayForDays);

            Assert.NotNull(contentTypesUpdated.Single().HistoryCleanup);
            Assert.IsTrue(contentTypesUpdated.Single().HistoryCleanup.PreventCleanup);
            Assert.AreEqual(1, contentTypes.Single().HistoryCleanup.KeepAllVersionsNewerThanDays);
            Assert.AreEqual(2, contentTypes.Single().HistoryCleanup.KeepLatestVersionPerDayForDays);
        });
    }

    [Test]
    public async Task Can_Import_Stylesheet_With_Nested_Folder_Path_From_Backslash_Source()
    {
        // Regression test for three issues that arose when migrating package install off IFileService:
        //  1) FileSystemPath.Split must accept '\'-separated paths, since the backoffice serialises
        //     stylesheet paths into <FileName> using the host platform's separator.
        //  2) PackageDataInstallation.EnsureFolderHierarchy must materialise missing parent folders
        //     up-front; the per-domain services no longer auto-create directories the way the legacy
        //     file system did, so a nested-path create otherwise fails with ParentNotFound.
        //  3) The folder/file service base classes must complete their child scopes on every path
        //     (read-misses, validation failures, cancellations). An uncompleted child scope
        //     propagates Completed=false up to its parent and silently rolls the parent back, which
        //     would lose the migration's keyvalue write even though the file itself ends up on disk.
        var packageXml = XDocument.Parse(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <umbPackage>
              <info><package><name>NestedStylesheetTestPackage</name></package></info>
              <DocumentTypes />
              <MediaTypes />
              <Templates />
              <Stylesheets>
                <Stylesheet>
                  <Name>nested</Name>
                  <FileName>folder1\folder2\nested.css</FileName>
                  <Content><![CDATA[body { color: red; }]]></Content>
                  <Properties />
                </Stylesheet>
              </Stylesheets>
              <Scripts />
              <PartialViews />
              <DictionaryItems />
              <Languages />
              <DataTypes />
              <MediaItems />
            </umbPackage>
            """);

        var packagingService = GetRequiredService<IPackagingService>();
        var stylesheetService = GetRequiredService<IStylesheetService>();
        var keyValueService = GetRequiredService<IKeyValueService>();

        // Run the install inside an outer scope (mirroring the migration scope) and write a
        // key-value canary alongside it. If any child scope inside the install pipeline disposes
        // without Complete(), the outer scope rolls back and the canary disappears.
        const string canaryKey = "Tests.NestedStylesheet.Canary";
        await using (var scope = ScopeProvider.CreateCoreScope())
        {
            packagingService.InstallCompiledPackageData(packageXml);
            keyValueService.SetValue(canaryKey, "ok");
            scope.Complete();
        }

        // Stylesheet must be reachable at the '/'-normalised path - covers (1) and (2).
        var stylesheet = await stylesheetService.GetAsync("folder1/folder2/nested.css");

        // Canary must have survived the outer scope - covers (3).
        var canary = keyValueService.GetValue(canaryKey);

        Assert.Multiple(() =>
        {
            Assert.That(stylesheet, Is.Not.Null);
            Assert.That(stylesheet?.Content, Is.EqualTo("body { color: red; }"));
            Assert.That(canary, Is.EqualTo("ok"));
        });

        // Cleanup so adjacent tests don't see the file/folder hierarchy.
        await stylesheetService.DeleteAsync("folder1/folder2/nested.css", Constants.Security.SuperUserKey);
    }

    [Test]
    public async Task Can_Import_Content_With_Non_Default_Template_Via_TemplateAlias()
    {
        // Arrange
        var xml = XElement.Parse(ImportResources.ContentWithNonDefaultTemplate_Package);
        var templateElement = xml.Descendants("Templates").First();
        var docTypesElement = xml.Descendants("DocumentTypes").First();
        var documentSetElement = xml.Descendants("DocumentSet").First();
        var packageDocument = CompiledPackageContentBase.Create(documentSetElement);

        var importedTemplates = await PackageDataInstallation.ImportTemplatesAsync(templateElement.Elements("Template").ToList(), -1);
        Assert.AreEqual(2, importedTemplates.Count);
        var importedContentTypes = PackageDataInstallation.ImportDocumentTypes(docTypesElement.Elements("DocumentType"), -1)
            .ToDictionary(x => x.Alias, x => x);
        Assert.AreEqual(1, importedContentTypes.Count);

        // Act
        var contents = PackageDataInstallation.ImportContentBase(
            packageDocument.Yield(),
            importedContentTypes,
            -1,
            ContentTypeService,
            ContentService);

        // Assert - content should have nonDefaultTemplate assigned (resolved by templateAlias, not bogus int 99999)
        var templateService = GetRequiredService<ITemplateService>();
        var expectedTemplate = await templateService.GetAsync("nonDefaultTemplate");
        Assert.IsNotNull(expectedTemplate);
        Assert.AreEqual(1, contents.Count);
        Assert.AreEqual(expectedTemplate.Id, contents.Single().TemplateId);
    }

    [Test]
    public async Task Can_Import_Content_With_A_Value_For_Each_Segment()
    {
        IContentType contentType = await CreateSegmentVariantContentTypeAsync();
        XElement contentXml = SerializeAndDeleteSegmentVariantContent(contentType);

        IContent imported = ImportContent(contentType, contentXml);

        Assert.Multiple(() =>
        {
            Assert.AreEqual("Default title", imported.GetValue<string>("title"));
            Assert.AreEqual("VIP title", imported.GetValue<string>("title", segment: "vip"));
        });
    }

    [Test]
    public async Task Can_Import_Content_Ignoring_Segment_Values_Of_Properties_That_Do_Not_Vary_By_Segment()
    {
        IContentType contentType = await CreateSegmentVariantContentTypeAsync();
        XElement contentXml = SerializeAndDeleteSegmentVariantContent(contentType);
        contentXml.Add(new XElement("summary", new XAttribute("segment", "vip"), new XCData("VIP summary")));

        IContent imported = ImportContent(contentType, contentXml);

        Assert.AreEqual("Shared summary", imported.GetValue<string>("summary"));
    }

    private IContent ImportContent(IContentType contentType, XElement contentXml)
        => PackageDataInstallation.ImportContentBase(
            CompiledPackageContentBase.Create(new XElement("DocumentSet", contentXml)).Yield(),
            new Dictionary<string, IContentType> { [contentType.Alias] = contentType },
            Constants.Security.SuperUserId,
            ContentTypeService,
            ContentService).Single();

    private async Task<IContentType> CreateSegmentVariantContentTypeAsync()
    {
        var contentType = new ContentTypeBuilder()
            .WithAlias("segmentVariantPage")
            .WithContentVariation(ContentVariation.Segment)
            .AddPropertyType()
                .WithAlias("title")
                .WithName("Title")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.Segment)
                .Done()
            .AddPropertyType()
                .WithAlias("summary")
                .WithName("Summary")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.Nothing)
                .Done()
            .WithAllowAsRoot(true)
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }

    private XElement SerializeAndDeleteSegmentVariantContent(IContentType contentType)
    {
        IContent content = new ContentBuilder()
            .WithContentType(contentType)
            .WithName("Segment variant page")
            .Build();
        content.SetValue("title", "Default title");
        content.SetValue("title", "VIP title", segment: "vip");
        content.SetValue("summary", "Shared summary");
        ContentService.Save(content);

        XElement contentXml = GetRequiredService<IEntityXmlSerializer>().Serialize(content, published: false);

        // The import skips content whose key already exists.
        ContentService.Delete(content);
        return contentXml;
    }

    private async Task AddLanguages()
    {
        var norwegian = new Language("nb-NO", "Norwegian Bokmål (Norway)");
        var english = new Language("en-GB", "English (United Kingdom)");
        await LanguageService.CreateAsync(norwegian, Constants.Security.SuperUserKey);
        await LanguageService.CreateAsync(english, Constants.Security.SuperUserKey);
    }

    private async Task AssertDictionaryItem(string dictionaryItemName, string expectedValue, string cultureCode)
    {
        Assert.That(await DictionaryItemService.ExistsAsync(dictionaryItemName), "DictionaryItem key does not exist");
        var dictionaryItem = await DictionaryItemService.GetAsync(dictionaryItemName);
        var translation = dictionaryItem.Translations.SingleOrDefault(i => i.LanguageIsoCode == cultureCode);
        Assert.IsNotNull(translation, "Translation to {0} was not added", cultureCode);
        var value = translation.Value;
        Assert.That(value, Is.EqualTo(expectedValue), "Translation value was not set");
    }

    private async Task AddExistingEnglishParentDictionaryItem(string expectedEnglishParentValue)
    {
        var languages = (await LanguageService.GetAllAsync()).ToList();
        var englishLanguage = languages.Single(l => l.IsoCode == "en-GB");

        // This matches what is in the package.xml file
        var key = new Guid("28f2e02a-8c66-4fcd-85e3-8524d551c0d3");
        var result = await DictionaryItemService.CreateAsync(
            new DictionaryItem("Parent")
            {
                Key = key,
                Translations = new List<IDictionaryTranslation>
                {
                    new DictionaryTranslation(englishLanguage, expectedEnglishParentValue)
                }
            },
            Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(key, result.Result.Key);
    }

    private async Task AddExistingEnglishAndNorwegianParentDictionaryItem(string expectedEnglishParentValue, string expectedNorwegianParentValue)
    {
        var languages = (await LanguageService.GetAllAsync()).ToList();
        var englishLanguage = languages.Single(l => l.IsoCode == "en-GB");
        var norwegianLanguage = languages.Single(l => l.IsoCode == "nb-NO");

        var key = new Guid("28f2e02a-8c66-4fcd-85e3-8524d551c0d3");
        var result = await DictionaryItemService.CreateAsync(
            new DictionaryItem("Parent")
            {
                // This matches what is in the package.xml file
                Key = key,
                Translations = new List<IDictionaryTranslation>
                {
                    new DictionaryTranslation(englishLanguage, expectedEnglishParentValue),
                    new DictionaryTranslation(norwegianLanguage, expectedNorwegianParentValue)
                }
            },
            Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(key, result.Result.Key);
    }
}
