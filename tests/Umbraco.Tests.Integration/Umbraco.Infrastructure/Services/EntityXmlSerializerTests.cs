// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Packaging;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services.Importing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class EntityXmlSerializerTests : UmbracoIntegrationTest
{
    private IEntityXmlSerializer Serializer => GetRequiredService<IEntityXmlSerializer>();
    private IContentService ContentService => GetRequiredService<IContentService>();
    private IMediaService MediaService => GetRequiredService<IMediaService>();
    private IUserService UserService => GetRequiredService<IUserService>();
    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();
    private IDataValueEditorFactory DataValueEditorFactory => GetRequiredService<IDataValueEditorFactory>();
    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    [Test]
    public async Task Can_Export_DictionaryItems()
    {
        // Arrange
        await CreateDictionaryData();
        var dictionaryItemService = GetRequiredService<IDictionaryItemService>();
        var dictionaryItem = await dictionaryItemService.GetAsync("Parent");

        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var dictionaryItemsElement = newPackageXml.Elements("DictionaryItems").First();

        // Act
        var xml = Serializer.Serialize(new[] { dictionaryItem });

        // Assert
        Assert.That(xml.ToString(), Is.EqualTo(dictionaryItemsElement.ToString()));
    }

    [Test]
    public async Task Can_Export_Languages()
    {
        // Arrange
        var languageService = GetRequiredService<ILanguageService>();

        var languageNbNo = new LanguageBuilder()
            .WithCultureInfo("nb-NO")
            .WithCultureName("Norwegian Bokmål (Norway)")
            .Build();
        await languageService.CreateAsync(languageNbNo, Constants.Security.SuperUserKey);

        var languageEnGb = new LanguageBuilder()
            .WithCultureInfo("en-GB")
            .Build();
        await languageService.CreateAsync(languageEnGb, Constants.Security.SuperUserKey);

        var newPackageXml = XElement.Parse(ImportResources.Dictionary_Package);
        var languageItemsElement = newPackageXml.Elements("Languages").First();

        // Act
        var xml = Serializer.Serialize(new[] { languageNbNo, languageEnGb });

        // Assert
        Assert.That(xml.ToString(), Is.EqualTo(languageItemsElement.ToString()));
    }

    [Test]
    public async Task Can_Generate_Xml_Representation_Of_Content()
    {
        // Arrange
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey); // else, FK violation on contentType!
        var contentType = ContentTypeBuilder.CreateTextPageContentType(
            defaultTemplateId: template.Id);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = ContentBuilder.CreateTextpageContent(contentType, "Root Home", -1);
        ContentService.Save(content, Constants.Security.SuperUserId);

        var nodeName = content.ContentType.Alias.ToSafeAlias(ShortStringHelper);
        var urlName =
            content.GetUrlSegment(ShortStringHelper, new[] { new DefaultUrlSegmentProvider(ShortStringHelper) });

        // Act
        var element = content.ToXml(Serializer);

        // Assert
        Assert.That(element, Is.Not.Null);
        Assert.That(element.Name.LocalName, Is.EqualTo(nodeName));
        Assert.AreEqual(content.Id.ToString(), (string)element.Attribute("id"));
        Assert.AreEqual(content.ParentId.ToString(), (string)element.Attribute("parentID"));
        Assert.AreEqual(content.Level.ToString(), (string)element.Attribute("level"));
        Assert.AreEqual(content.CreatorId.ToString(), (string)element.Attribute("creatorID"));
        Assert.AreEqual(content.SortOrder.ToString(), (string)element.Attribute("sortOrder"));
        Assert.AreEqual(content.CreateDate.ToString("s"), (string)element.Attribute("createDate"));
        Assert.AreEqual(content.UpdateDate.ToString("s"), (string)element.Attribute("updateDate"));
        Assert.AreEqual(content.Name, (string)element.Attribute("nodeName"));
        Assert.AreEqual(urlName, (string)element.Attribute("urlName"));
        Assert.AreEqual(content.Path, (string)element.Attribute("path"));
        Assert.AreEqual(string.Empty, (string)element.Attribute("isDoc"));
        Assert.AreEqual(content.ContentType.Id.ToString(), (string)element.Attribute("nodeType"));
        Assert.AreEqual(content.GetCreatorProfile(UserService).Name, (string)element.Attribute("creatorName"));
        Assert.AreEqual(content.GetWriterProfile(UserService).Name, (string)element.Attribute("writerName"));
        Assert.AreEqual(content.WriterId.ToString(), (string)element.Attribute("writerID"));
        Assert.AreEqual(content.TemplateId.ToString(), (string)element.Attribute("template"));
        Assert.AreEqual(template.Alias, (string)element.Attribute("templateAlias"));

        Assert.AreEqual(content.Properties["title"].GetValue().ToString(), element.Elements("title").Single().Value);
        Assert.AreEqual(
            content.Properties["bodyText"].GetValue().ToString(),
            element.Elements("bodyText").Single().Value);
        Assert.AreEqual(
            content.Properties["keywords"].GetValue().ToString(),
            element.Elements("keywords").Single().Value);
        Assert.AreEqual(
            content.Properties["description"].GetValue().ToString(),
            element.Elements("description").Single().Value);
    }

    [Test]
    public async Task Can_Generate_Xml_Representation_Of_Media()
    {
        // Arrange
        var mediaType = MediaTypeBuilder.CreateImageMediaType("image2");

        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        // reference, so static ctor runs, so event handlers register
        // and then, this will reset the width, height... because the file does not exist, of course ;-(
        var loggerFactory = NullLoggerFactory.Instance;
        var scheme = Mock.Of<IMediaPathScheme>();
        var contentSettings = new ContentSettings();

        var mediaFileManager = new MediaFileManager(
            Mock.Of<IFileSystem>(),
            scheme,
            loggerFactory.CreateLogger<MediaFileManager>(),
            ShortStringHelper,
            Services,
            new Lazy<ICoreScopeProvider>(GetRequiredService<ICoreScopeProvider>));

        var ignored = new FileUploadPropertyEditor(
            DataValueEditorFactory,
            IOHelper);

        var media = MediaBuilder.CreateMediaImage(mediaType, -1);
        media.WriterId = -1; // else it's zero and that's not a user and it breaks the tests
        MediaService.Save(media);

        // so we have to force-reset these values because the property editor has cleared them
        media.SetValue(Constants.Conventions.Media.Width, "200");
        media.SetValue(Constants.Conventions.Media.Height, "200");
        media.SetValue(Constants.Conventions.Media.Bytes, "100");
        media.SetValue(Constants.Conventions.Media.Extension, "png");

        var nodeName = media.ContentType.Alias.ToSafeAlias(ShortStringHelper);
        var urlName = media.GetUrlSegment(ShortStringHelper, new[] { new DefaultUrlSegmentProvider(ShortStringHelper) });

        // Act
        var element = media.ToXml(Serializer);

        // Assert
        Assert.That(element, Is.Not.Null);
        Assert.That(element.Name.LocalName, Is.EqualTo(nodeName));
        Assert.AreEqual(media.Id.ToString(), (string)element.Attribute("id"));
        Assert.AreEqual(media.ParentId.ToString(), (string)element.Attribute("parentID"));
        Assert.AreEqual(media.Level.ToString(), (string)element.Attribute("level"));
        Assert.AreEqual(media.SortOrder.ToString(), (string)element.Attribute("sortOrder"));
        Assert.AreEqual(media.CreateDate.ToString("s"), (string)element.Attribute("createDate"));
        Assert.AreEqual(media.UpdateDate.ToString("s"), (string)element.Attribute("updateDate"));
        Assert.AreEqual(media.Name, (string)element.Attribute("nodeName"));
        Assert.AreEqual(urlName, (string)element.Attribute("urlName"));
        Assert.AreEqual(media.Path, (string)element.Attribute("path"));
        Assert.AreEqual(string.Empty, (string)element.Attribute("isDoc"));
        Assert.AreEqual(media.ContentType.Id.ToString(), (string)element.Attribute("nodeType"));
        Assert.AreEqual(media.GetCreatorProfile(UserService).Name, (string)element.Attribute("writerName"));
        Assert.AreEqual(media.CreatorId.ToString(), (string)element.Attribute("writerID"));
        Assert.IsNull(element.Attribute("template"));

        Assert.AreEqual(
            media.Properties[Constants.Conventions.Media.File].GetValue().ToString(),
            element.Elements(Constants.Conventions.Media.File).Single().Value);
        Assert.AreEqual(
            media.Properties[Constants.Conventions.Media.Width].GetValue().ToString(),
            element.Elements(Constants.Conventions.Media.Width).Single().Value);
        Assert.AreEqual(
            media.Properties[Constants.Conventions.Media.Height].GetValue().ToString(),
            element.Elements(Constants.Conventions.Media.Height).Single().Value);
        Assert.AreEqual(
            media.Properties[Constants.Conventions.Media.Bytes].GetValue().ToString(),
            element.Elements(Constants.Conventions.Media.Bytes).Single().Value);
        Assert.AreEqual(
            media.Properties[Constants.Conventions.Media.Extension].GetValue().ToString(),
            element.Elements(Constants.Conventions.Media.Extension).Single().Value);
    }

    [Test]
    public async Task Culture_Variant_Media_Type_Survives_Export_And_Import()
    {
        // Arrange
        IMediaType mediaType = MediaTypeBuilder.CreateSimpleMediaType("variantMediaType", "Variant Media Type");
        mediaType.Variations = ContentVariation.Culture;
        mediaType.PropertyTypes.Single(x => x.Alias == "title").Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        XElement xml = Serializer.Serialize(mediaType);

        // Import the export as a new media type.
        XElement info = xml.Element("Info")!;
        info.Element("Key")!.Value = Guid.NewGuid().ToString();
        info.Element("Alias")!.Value = "importedVariantMediaType";
        info.Element("Name")!.Value = "Imported Variant Media Type";
        foreach (XElement key in xml.Descendants("GenericProperty").Concat(xml.Element("Tabs")!.Elements("Tab")).Select(element => element.Element("Key")!))
        {
            key.Value = Guid.NewGuid().ToString();
        }

        // Act
        IMediaType imported = GetRequiredService<IPackageDataInstallation>().ImportMediaTypes([xml], -1).Single();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(imported.Variations, Is.EqualTo(ContentVariation.Culture));
            Assert.That(imported.PropertyTypes.Single(x => x.Alias == "title").Variations, Is.EqualTo(ContentVariation.Culture));
        });
    }

    [Test]
    public async Task Culture_Variant_Media_Survives_Export_And_Import()
    {
        // Arrange
        await GetRequiredService<ILanguageService>().CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);
        IMediaType mediaType = MediaTypeBuilder.CreateSimpleMediaType("variantMediaType", "Variant Media Type");
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = ContentVariation.Culture;
        mediaType.PropertyTypes.Single(x => x.Alias == "title").Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        IMedia media = MediaService.CreateMedia("ignored", Constants.System.Root, mediaType.Alias);
        media.SetCultureName("English Name", "en-US");
        media.SetCultureName("Danish Name", "da-DK");
        media.SetValue("title", "English Title", "en-US");
        media.SetValue("title", "Danish Title", "da-DK");
        MediaService.Save(media);

        var mediaSet = new XElement("MediaSet", Serializer.Serialize(media));
        MediaService.Delete(media);

        // Act
        IMedia imported = GetRequiredService<IPackageDataInstallation>()
            .ImportContentBase(
                CompiledPackageContentBase.Create(mediaSet).Yield(),
                new Dictionary<string, IMediaType> { [mediaType.Alias] = mediaType },
                -1,
                MediaTypeService,
                MediaService)
            .Single();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(imported.GetCultureName("en-US"), Is.EqualTo("English Name"));
            Assert.That(imported.GetCultureName("da-DK"), Is.EqualTo("Danish Name"));
            Assert.That(imported.GetValue<string>("title", "en-US"), Is.EqualTo("English Title"));
            Assert.That(imported.GetValue<string>("title", "da-DK"), Is.EqualTo("Danish Title"));
        });
    }

    [Test]
    public async Task Serialize_ForContentTypeWithHistoryCleanupPolicy_OutputsSerializedHistoryCleanupPolicy()
    {
        // Arrange
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey); // else, FK violation on contentType!

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);

        contentType.HistoryCleanup = new HistoryCleanup
        {
            PreventCleanup = true,
            KeepAllVersionsNewerThanDays = 1,
            KeepLatestVersionPerDayForDays = 2
        };

        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // Act
        var element = Serializer.Serialize(contentType);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(
                element.Element("HistoryCleanupPolicy")!.Attribute("preventCleanup")!.Value,
                Is.EqualTo("true"));
            Assert.That(
                element.Element("HistoryCleanupPolicy")!.Attribute("keepAllVersionsNewerThanDays")!.Value,
                Is.EqualTo("1"));
            Assert.That(
                element.Element("HistoryCleanupPolicy")!.Attribute("keepLatestVersionPerDayForDays")!.Value,
                Is.EqualTo("2"));
        });
    }

    [Test]
    public async Task Serialize_ForContentTypeWithNullHistoryCleanupPolicy_DoesNotOutputSerializedDefaultPolicy()
    {
        // Arrange
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey); // else, FK violation on contentType!

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);

        contentType.HistoryCleanup = null;

        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var element = Serializer.Serialize(contentType);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(element.Element("HistoryCleanupPolicy"), Is.Null);
        });
    }

    private async Task CreateDictionaryData()
    {
        var languageService = GetRequiredService<ILanguageService>();
        var dictionaryItemService = GetRequiredService<IDictionaryItemService>();

        var languageNbNo = new LanguageBuilder()
            .WithCultureInfo("nb-NO")
            .WithCultureName("Norwegian")
            .Build();
        await languageService.CreateAsync(languageNbNo, Constants.Security.SuperUserKey);

        var languageEnGb = new LanguageBuilder()
            .WithCultureInfo("en-GB")
            .Build();
        await languageService.CreateAsync(languageEnGb, Constants.Security.SuperUserKey);

        var parentKey = Guid.Parse("28f2e02a-8c66-4fcd-85e3-8524d551c0d3");
        var parentItem = new DictionaryItem("Parent") { Key = parentKey };
        var parentTranslations = new List<IDictionaryTranslation>
        {
            new DictionaryTranslation(languageNbNo, "ForelderVerdi"),
            new DictionaryTranslation(languageEnGb, "ParentValue")
        };
        parentItem.Translations = parentTranslations;
        var result = await dictionaryItemService.CreateAsync(parentItem, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(parentKey, result.Result.Key);

        var childKey = Guid.Parse("e7dba0a9-d517-4ba4-8e18-2764d392c611");
        var childItem =
            new DictionaryItem(parentItem.Key, "Child") { Key = childKey };
        var childTranslations = new List<IDictionaryTranslation>
        {
            new DictionaryTranslation(languageNbNo, "BarnVerdi"),
            new DictionaryTranslation(languageEnGb, "ChildValue")
        };
        childItem.Translations = childTranslations;
        result = await dictionaryItemService.CreateAsync(childItem, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(childKey, result.Result.Key);
    }
}
