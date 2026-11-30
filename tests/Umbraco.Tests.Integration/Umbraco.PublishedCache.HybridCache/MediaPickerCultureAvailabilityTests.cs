using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Tests.Common;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// Verifies that media pickers leave out culture variant media that has no name in the current culture.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaPickerCultureAvailabilityTests : UmbracoIntegrationTestWithContent
{
    private const string PickerAlias = "picker";

    private IPublishedContentCache PublishedContentCache => GetRequiredService<IPublishedContentCache>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IJsonSerializer JsonSerializer => GetRequiredService<IJsonSerializer>();

    private IPublishedValueFallback PublishedValueFallback => GetRequiredService<IPublishedValueFallback>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique<IServerMessenger, ContentEventsTests.LocalServerMessenger>();
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<MediaTreeChangeNotification, MediaTreeChangeDistributedCacheNotificationHandler>();
        builder.Services.AddUnique<IVariationContextAccessor, TestVariationContextAccessor>();
    }

    [SetUp]
    public async Task SetupLanguages()
        => await LanguageService.CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

    [TearDown]
    public void ClearHttpContext() => GetRequiredService<IHttpContextAccessor>().HttpContext = null;

    [TestCase("en-US", true)]
    [TestCase("da-DK", false)]
    public async Task Media_Picker_Leaves_Out_Media_Without_A_Name_In_The_Current_Culture(string culture, bool expectVariantMedia)
    {
        SetRequest();
        using UmbracoContextReference umbracoContextReference = GetRequiredService<IUmbracoContextFactory>().EnsureUmbracoContext();

        (Guid variantKey, Guid invariantKey) = await CreateMediaAsync();
        IDataType dataType = await CreateDataTypeAsync(Constants.PropertyEditors.Aliases.MediaPicker3, new Dictionary<string, object> { { "multiple", true } });
        var storedValue = JsonSerializer.Serialize(new[] { variantKey, invariantKey }.Select(key =>
            new MediaPickerPropertyEditorBase.MediaPickerPropertyValueEditor.MediaWithCropsDto { Key = Guid.NewGuid(), MediaKey = key, Crops = [] }).ToArray());

        IPublishedContent host = await CreateHostAsync(dataType, storedValue, culture);

        IEnumerable<MediaWithCrops>? picked = host.Value<IEnumerable<MediaWithCrops>>(PublishedValueFallback, PickerAlias);

        Assert.That(picked?.Select(x => x.Content.Key), Is.EqualTo(expectVariantMedia ? new[] { variantKey, invariantKey } : new[] { invariantKey }));
    }

    [TestCase("en-US", true)]
    [TestCase("da-DK", false)]
    public async Task Multi_Node_Tree_Picker_Leaves_Out_Media_Without_A_Name_In_The_Current_Culture(string culture, bool expectVariantMedia)
    {
        SetRequest();
        using UmbracoContextReference umbracoContextReference = GetRequiredService<IUmbracoContextFactory>().EnsureUmbracoContext();

        (Guid variantKey, Guid invariantKey) = await CreateMediaAsync();
        IDataType dataType = await CreateDataTypeAsync(
            Constants.PropertyEditors.Aliases.MultiNodeTreePicker,
            new Dictionary<string, object> { { "startNode", new MultiNodePickerConfigurationTreeSource { ObjectType = "media" } } });
        var storedValue = string.Join(",", new[] { variantKey, invariantKey }.Select(key => Udi.Create(Constants.UdiEntityType.Media, key)));

        IPublishedContent host = await CreateHostAsync(dataType, storedValue, culture);

        IEnumerable<IPublishedContent>? picked = host.Value<IEnumerable<IPublishedContent>>(PublishedValueFallback, PickerAlias);

        Assert.That(picked?.Select(x => x.Key), Is.EqualTo(expectVariantMedia ? new[] { variantKey, invariantKey } : new[] { invariantKey }));
    }

    private void SetRequest()
        => GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            Request = { Scheme = "https", Host = new HostString("localhost"), Path = "/" },
            RequestServices = Services,
        };

    private async Task<(Guid VariantKey, Guid InvariantKey)> CreateMediaAsync()
    {
        MediaType variantMediaType = MediaTypeBuilder.CreateSimpleMediaType("variantMedia", "Variant media");
        variantMediaType.Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(variantMediaType, Constants.Security.SuperUserKey);

        IMedia variantMedia = MediaService.CreateMedia("ignored", Constants.System.Root, variantMediaType.Alias);
        variantMedia.SetCultureName("English only", "en-US");
        MediaService.Save(variantMedia);

        MediaType invariantMediaType = MediaTypeBuilder.CreateSimpleMediaType("invariantMedia", "Invariant media");
        await MediaTypeService.CreateAsync(invariantMediaType, Constants.Security.SuperUserKey);

        IMedia invariantMedia = MediaService.CreateMedia("Invariant", Constants.System.Root, invariantMediaType.Alias);
        MediaService.Save(invariantMedia);

        return (variantMedia.Key, invariantMedia.Key);
    }

    private async Task<IDataType> CreateDataTypeAsync(string editorAlias, Dictionary<string, object> configurationData)
    {
        IDataEditor editor = GetRequiredService<PropertyEditorCollection>()[editorAlias]
                             ?? throw new InvalidOperationException($"The property editor {editorAlias} was not registered.");

        var dataType = new DataType(editor, GetRequiredService<IConfigurationEditorJsonSerializer>())
        {
            ConfigurationData = configurationData,
            Name = $"Test {editorAlias}",
            DatabaseType = ValueStorageType.Ntext,
            ParentId = Constants.System.Root,
            CreateDate = DateTime.UtcNow,
        };

        await DataTypeService.CreateAsync(dataType, Constants.Security.SuperUserKey);
        return dataType;
    }

    private async Task<IPublishedContent> CreateHostAsync(IDataType dataType, string storedValue, string culture)
    {
        ContentType hostContentType = ContentTypeBuilder.CreateSimpleContentType("pickerHost", "Picker host", defaultTemplateId: ContentType.DefaultTemplate!.Id);
        hostContentType.AddPropertyType(new PropertyType(GetRequiredService<IShortStringHelper>(), dataType, PickerAlias) { Name = "Picker" }, "content");
        await ContentTypeService.CreateAsync(hostContentType, Constants.Security.SuperUserKey);

        Content host = ContentBuilder.CreateSimpleContent(hostContentType, "Host", -1);
        host.SetValue(PickerAlias, storedValue);
        ContentService.Save(host, -1);
        ContentService.Publish(host, ["*"]);

        GetRequiredService<IVariationContextAccessor>().VariationContext = new VariationContext(culture);

        IPublishedContent? publishedHost = await PublishedContentCache.GetByIdAsync(host.Key);
        Assert.IsNotNull(publishedHost);
        return publishedHost!;
    }
}
