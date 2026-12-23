using System.Text.Json.Nodes;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaPickerPropertyEditorTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IJsonSerializer JsonSerializer => GetRequiredService<IJsonSerializer>();

    private PropertyEditorCollection PropertyEditorCollection => GetRequiredService<PropertyEditorCollection>();

    [Test]
    public async Task Resaving_Unchanged_Value_Does_Not_Cause_Pending_Changes_For_Other_Culture()
    {
        await LanguageService.CreateAsync(new LanguageBuilder().WithCultureInfo("da-DK").Build(), Constants.Security.SuperUserKey);
        IContentType contentType = await CreateContentType();
        IMedia englishMedia = CreateMedia("English");
        IMedia danishMedia = CreateMedia("Danish");

        var createResult = await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants = Variants(),
            },
            Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success);
        Guid contentKey = createResult.Result.Content!.Key;

        // Pick media for Danish only and publish both cultures.
        await UpdateAndPublish(contentKey, null, NewlyPicked(danishMedia), "en-US", "da-DK");
        IContent content = (await ContentEditingService.GetAsync(contentKey))!;
        Assert.That(content.EditedCultures, Is.Empty);

        // Pick media for English and publish English only, sending the Danish value back exactly as it was loaded.
        await UpdateAndPublish(contentKey, NewlyPicked(englishMedia), LoadedValue(content, "da-DK"), "en-US");
        content = (await ContentEditingService.GetAsync(contentKey))!;

        Assert.Multiple(() =>
        {
            Assert.That(content.EditedCultures, Is.Empty);
            Assert.That(content.GetValue<string>("media", "en-US", published: true), Does.Contain(englishMedia.Key.ToString()));
            Assert.That(content.GetValue<string>("media", "da-DK", published: true), Does.Contain(danishMedia.Key.ToString()));
        });
    }

    private static VariantModel[] Variants() =>
    [
        new() { Culture = "en-US", Name = "English" },
        new() { Culture = "da-DK", Name = "Danish" },
    ];

    // The value sent by the backoffice client for newly picked media: the media type alias is empty.
    private static JsonNode NewlyPicked(IMedia media) =>
        new JsonArray(new JsonObject
        {
            ["key"] = Guid.NewGuid(),
            ["mediaKey"] = media.Key,
            ["mediaTypeAlias"] = string.Empty,
            ["crops"] = new JsonArray(),
            ["focalPoint"] = null,
        });

    private JsonNode? LoadedValue(IContent content, string culture)
    {
        IDataValueEditor valueEditor = PropertyEditorCollection[Constants.PropertyEditors.Aliases.MediaPicker3]!.GetValueEditor();
        return JsonNode.Parse(JsonSerializer.Serialize(valueEditor.ToEditor(content.Properties["media"]!, culture)));
    }

    private async Task UpdateAndPublish(Guid contentKey, JsonNode? englishValue, JsonNode? danishValue, params string[] culturesToPublish)
    {
        var result = await ContentEditingService.UpdateAndPublishAsync(
            contentKey,
            new ContentUpdateModel
            {
                Variants = Variants(),
                Properties =
                [
                    new PropertyValueModel { Alias = "media", Value = englishValue, Culture = "en-US" },
                    new PropertyValueModel { Alias = "media", Value = danishValue, Culture = "da-DK" },
                ],
            },
            culturesToPublish.ToHashSet(),
            Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
    }

    private IMedia CreateMedia(string name)
    {
        IMedia media = MediaService.CreateMedia(name, Constants.System.Root, Constants.Conventions.MediaTypes.File);
        MediaService.Save(media);
        return media;
    }

    private async Task<IContentType> CreateContentType()
    {
        IDataType dataType = (await GetRequiredService<IDataTypeService>().GetAsync(Constants.DataTypes.Guids.MediaPicker3MultipleGuid))!;

        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("page")
            .WithName("Page")
            .WithAllowAsRoot(true)
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
                .WithAlias("media")
                .WithName("Media")
                .WithDataTypeId(dataType.Id)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.MediaPicker3)
                .WithValueStorageType(ValueStorageType.Ntext)
                .WithVariations(ContentVariation.Culture)
                .Done()
            .Build();
        var result = await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        return contentType;
    }
}
