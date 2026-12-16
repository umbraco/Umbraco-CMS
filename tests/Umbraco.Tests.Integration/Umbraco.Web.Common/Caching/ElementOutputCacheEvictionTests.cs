using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Delivery.Caching;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Persistence.Relations;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Web.Website.Caching;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Web.Common.Caching;

/// <summary>
///     Verifies that the website and Delivery API element output cache eviction handlers find the documents that
///     render a changed element, using the relations that are actually persisted when nested elements are saved.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ElementOutputCacheEvictionTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IElementService ElementService => GetRequiredService<IElementService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private IJsonSerializer JsonSerializer => GetRequiredService<IJsonSerializer>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);

        // Creates the relations from documents and elements to the elements they reference when they are saved.
        builder
            .AddNotificationHandler<ContentSavedNotification, ContentRelationsUpdate>()
            .AddNotificationHandler<ContentPublishedNotification, ContentRelationsUpdate>()
            .AddNotificationHandler<ElementSavedNotification, ContentRelationsUpdate>()
            .AddNotificationHandler<ElementPublishedNotification, ContentRelationsUpdate>();
    }

    [Test]
    public async Task Evicts_Document_Rendering_Changed_Element_Through_Nested_External_Block_Elements()
    {
        (IContentType contentType, IContentType elementType) = await CreateTypes();

        // document -> (external block) outer element -> (external block) inner element -> (external block) leaf element
        IElement leafElement = await CreateAndPublishElement(elementType, "Leaf");
        IElement innerElement = await CreateAndPublishElement(elementType, "Inner", e => e.SetValue("blocks", ExternalBlockListValue(leafElement.Key)));
        IElement outerElement = await CreateAndPublishElement(elementType, "Outer", e => e.SetValue("blocks", ExternalBlockListValue(innerElement.Key)));
        IContent document = await CreateAndPublishDocument(contentType, "Page", ExternalBlockListValue(outerElement.Key));
        IContent unrelatedDocument = await CreateAndPublishDocument(contentType, "Unrelated page", null);

        RecordedEvictions evictions = await HandleElementChange(leafElement);

        Assert.Multiple(() =>
        {
            Assert.That(evictions.Website, Is.EquivalentTo(new[] { $"umb-content-{document.Key}" }));
            Assert.That(evictions.DeliveryApi, Is.EquivalentTo(new[] { $"umb-dapi-content-{document.Key}" }));
            Assert.That(evictions.Website, Does.Not.Contain($"umb-content-{unrelatedDocument.Key}"));
        });
    }

    [Test]
    public async Task Evicts_Document_Rendering_Changed_Element_Through_Element_Picked_By_Embedded_Element()
    {
        (IContentType contentType, IContentType elementType) = await CreateTypes();

        // document -> (external block) outer element -> (element picker) leaf element
        IElement leafElement = await CreateAndPublishElement(elementType, "Leaf");
        IElement outerElement = await CreateAndPublishElement(elementType, "Outer", e => e.SetValue("elementPicker", JsonSerializer.Serialize(new[] { leafElement.Key })));
        IContent document = await CreateAndPublishDocument(contentType, "Page", ExternalBlockListValue(outerElement.Key));

        RecordedEvictions evictions = await HandleElementChange(leafElement);

        Assert.Multiple(() =>
        {
            Assert.That(evictions.Website, Is.EquivalentTo(new[] { $"umb-content-{document.Key}" }));
            Assert.That(evictions.DeliveryApi, Is.EquivalentTo(new[] { $"umb-dapi-content-{document.Key}" }));
        });
    }

    private async Task<RecordedEvictions> HandleElementChange(IElement element)
    {
        var notification = new ElementCacheRefresherNotification(
            new[] { new ElementCacheRefresher.JsonPayload(element.Id, element.Key, TreeChangeTypes.RefreshNode) },
            MessageType.RefreshByPayload);

        IRelationService relationService = GetRequiredService<IRelationService>();
        IIdKeyMap idKeyMap = GetRequiredService<IIdKeyMap>();

        var websiteEvictions = new List<string>();
        await new WebsiteElementOutputCacheEvictionHandler(
                CreateRecordingStore(websiteEvictions),
                relationService,
                idKeyMap,
                NullLogger<WebsiteElementOutputCacheEvictionHandler>.Instance)
            .HandleAsync(notification, CancellationToken.None);

        var deliveryApiEvictions = new List<string>();
        await new DeliveryApiElementOutputCacheEvictionHandler(
                CreateRecordingStore(deliveryApiEvictions),
                relationService,
                idKeyMap,
                NullLogger<DeliveryApiElementOutputCacheEvictionHandler>.Instance)
            .HandleAsync(notification, CancellationToken.None);

        return new RecordedEvictions(websiteEvictions, deliveryApiEvictions);
    }

    private static IOutputCacheStore CreateRecordingStore(List<string> evictedTags)
    {
        var store = new Mock<IOutputCacheStore>();
        store
            .Setup(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string tag, CancellationToken _) => evictedTags.Add(tag))
            .Returns(ValueTask.CompletedTask);
        return store.Object;
    }

    // Creates an element type that can embed elements of its own type (as external blocks) and pick them (with an
    // element picker), plus a document type that embeds them as external blocks.
    private async Task<(IContentType ContentType, IContentType ElementType)> CreateTypes()
    {
        IContentType elementType = new ContentTypeBuilder()
            .WithAlias("reusableElement")
            .WithName("Reusable Element")
            .WithIsElement(true)
            .AddPropertyType()
            .WithAlias("textValue")
            .WithName("Text")
            .WithDataTypeId(Constants.DataTypes.Textbox)
            .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
            .Done()
            .Build();
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        PropertyEditorCollection propertyEditors = GetRequiredService<PropertyEditorCollection>();
        IConfigurationEditorJsonSerializer configurationEditorJsonSerializer = GetRequiredService<IConfigurationEditorJsonSerializer>();

        var blockListDataType = new DataType(propertyEditors[Constants.PropertyEditors.Aliases.BlockList], configurationEditorJsonSerializer)
        {
            ConfigurationData = new Dictionary<string, object>
            {
                { "blocks", new BlockListConfiguration.BlockConfiguration[] { new() { ContentElementTypeKey = elementType.Key } } },
            },
            Name = "Reusable Element Block List",
            DatabaseType = ValueStorageType.Ntext,
            ParentId = Constants.System.Root,
            CreateDate = DateTime.UtcNow,
        };
        await DataTypeService.CreateAsync(blockListDataType, Constants.Security.SuperUserKey);

        var elementPickerDataType = new DataType(propertyEditors[Constants.PropertyEditors.Aliases.ElementPicker], configurationEditorJsonSerializer)
        {
            Name = "Reusable Element Picker",
            DatabaseType = ValueStorageType.Ntext,
            ParentId = Constants.System.Root,
            CreateDate = DateTime.UtcNow,
        };
        await DataTypeService.CreateAsync(elementPickerDataType, Constants.Security.SuperUserKey);

        IShortStringHelper shortStringHelper = GetRequiredService<IShortStringHelper>();
        elementType.AddPropertyType(new PropertyType(shortStringHelper, blockListDataType, "blocks"));
        elementType.AddPropertyType(new PropertyType(shortStringHelper, elementPickerDataType, "elementPicker"));
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("pageWithBlocks")
            .WithName("Page With Blocks")
            .AddPropertyType()
            .WithAlias("blocks")
            .WithName("Blocks")
            .WithDataTypeId(blockListDataType.Id)
            .Done()
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        return (contentType, elementType);
    }

    private async Task<IElement> CreateAndPublishElement(IContentType elementType, string name, Action<IElement>? setValues = null)
    {
        Element element = new ElementBuilder()
            .WithContentType(elementType)
            .WithName(name)
            .Build();
        element.SetValue("textValue", $"{name} text");
        setValues?.Invoke(element);
        await ElementService.SaveAsync(element, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ElementService.PublishAsync(element, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);
        return element;
    }

    private async Task<IContent> CreateAndPublishDocument(IContentType contentType, string name, string? blocksValue)
    {
        Content document = new ContentBuilder()
            .WithContentType(contentType)
            .WithName(name)
            .Build();
        document.SetValue("blocks", blocksValue);
        await ContentService.SaveAsync(document, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(document, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);
        return document;
    }

    private string ExternalBlockListValue(Guid elementKey)
        => JsonSerializer.Serialize(new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    [new BlockListLayoutItem { ContentKey = elementKey, IsExternalContent = true }]
                },
            },
            ContentData = [],
            Expose = [],
        });

    private sealed record RecordedEvictions(List<string> Website, List<string> DeliveryApi);
}
