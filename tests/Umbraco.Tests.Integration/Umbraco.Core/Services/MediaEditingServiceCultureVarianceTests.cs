using System.Text;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// Integration tests proving that <see cref="IMediaEditingService"/> can create,
/// update, and delete culture-variant media.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaEditingServiceCultureVarianceTests : UmbracoIntegrationTest
{
    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IMediaEditingService MediaEditingService => GetRequiredService<IMediaEditingService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IUserGroupService UserGroupService => GetRequiredService<IUserGroupService>();

    private IUserService UserService => GetRequiredService<IUserService>();

    private ITemporaryFileService TemporaryFileService => GetRequiredService<ITemporaryFileService>();

    private MediaFileManager MediaFileManager => GetRequiredService<MediaFileManager>();

    [SetUp]
    public async Task SetupLanguages()
    {
        var langDa = new Language("da-DK", "Danish");
        await LanguageService.CreateAsync(langDa, Constants.Security.SuperUserKey);
    }

    [TearDown]
    public void CleanUpMediaFiles() => DeleteAllMediaFiles();

    private async Task<IMediaType> CreateCultureVariantMediaTypeAsync()
    {
        var mediaType = MediaTypeBuilder.CreateSimpleMediaType("variantMedia", "Variant Media");
        mediaType.Variations = ContentVariation.Culture;

        foreach (var propertyType in mediaType.PropertyTypes)
        {
            propertyType.Variations = ContentVariation.Culture;
        }

        mediaType.AllowedAsRoot = true;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);
        return mediaType;
    }

    [Test]
    public async Task Can_Create_Culture_Variant_Media()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var createModel = new MediaCreateModel
        {
            Key = Guid.NewGuid(),
            ContentTypeKey = mediaType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English Image" },
                new VariantModel { Culture = "da-DK", Name = "Danish Image" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "English Title", Culture = "en-US" },
                new PropertyValueModel { Alias = "title", Value = "Dansk Titel", Culture = "da-DK" },
            ],
        };

        var result = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success, $"Create failed with status: {result.Status}");
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);

        var media = result.Result!.Content!;
        Assert.AreEqual("English Title", media.GetValue("title", "en-US"));
        Assert.AreEqual("Dansk Titel", media.GetValue("title", "da-DK"));
        Assert.AreEqual("English Image", media.GetCultureName("en-US"));
        Assert.AreEqual("Danish Image", media.GetCultureName("da-DK"));
    }

    [Test]
    public async Task Culture_Variant_Values_Survive_Roundtrip()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var mediaKey = Guid.NewGuid();
        var createModel = new MediaCreateModel
        {
            Key = mediaKey,
            ContentTypeKey = mediaType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English Media" },
                new VariantModel { Culture = "da-DK", Name = "Danish Media" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "EN Title", Culture = "en-US" },
                new PropertyValueModel { Alias = "title", Value = "DA Title", Culture = "da-DK" },
            ],
        };

        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed: {createResult.Status}");

        // Re-fetch from database to prove persistence
        var fetched = MediaService.GetById(mediaKey);
        Assert.IsNotNull(fetched);
        Assert.AreEqual("English Media", fetched!.GetCultureName("en-US"));
        Assert.AreEqual("Danish Media", fetched.GetCultureName("da-DK"));
        Assert.AreEqual("EN Title", fetched.GetValue("title", "en-US"));
        Assert.AreEqual("DA Title", fetched.GetValue("title", "da-DK"));
    }

    [Test]
    public async Task Can_Update_Culture_Variant_Media()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var mediaKey = Guid.NewGuid();
        var createModel = new MediaCreateModel
        {
            Key = mediaKey,
            ContentTypeKey = mediaType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "Original EN" },
                new VariantModel { Culture = "da-DK", Name = "Original DA" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "Title EN", Culture = "en-US" },
                new PropertyValueModel { Alias = "title", Value = "Title DA", Culture = "da-DK" },
            ],
        };

        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed: {createResult.Status}");

        // Update only the English culture
        var updateModel = new MediaUpdateModel
        {
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "Updated EN" },
                new VariantModel { Culture = "da-DK", Name = "Original DA" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "Updated Title EN", Culture = "en-US" },
                new PropertyValueModel { Alias = "title", Value = "Title DA", Culture = "da-DK" },
            ],
        };

        var updateResult = await MediaEditingService.UpdateAsync(mediaKey, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(updateResult.Success, $"Update failed: {updateResult.Status}");

        // Re-fetch and verify
        var fetched = MediaService.GetById(mediaKey);
        Assert.IsNotNull(fetched);
        Assert.AreEqual("Updated Title EN", fetched!.GetValue("title", "en-US"));
        Assert.AreEqual("Title DA", fetched.GetValue("title", "da-DK"));
        Assert.AreEqual("Updated EN", fetched.GetCultureName("en-US"));
        Assert.AreEqual("Original DA", fetched.GetCultureName("da-DK"));
    }

    [Test]
    public async Task Can_Delete_Culture_Variant_Media()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var mediaKey = Guid.NewGuid();
        var createModel = new MediaCreateModel
        {
            Key = mediaKey,
            ContentTypeKey = mediaType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "To Delete EN" },
                new VariantModel { Culture = "da-DK", Name = "To Delete DA" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "Delete EN", Culture = "en-US" },
                new PropertyValueModel { Alias = "title", Value = "Delete DA", Culture = "da-DK" },
            ],
        };

        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed: {createResult.Status}");

        var deleteResult = await MediaEditingService.DeleteAsync(mediaKey, Constants.Security.SuperUserKey);
        Assert.IsTrue(deleteResult.Success, $"Delete failed: {deleteResult.Status}");

        Assert.IsNull(MediaService.GetById(mediaKey));
    }

    [Test]
    public async Task Cannot_Create_Culture_Variant_Media_In_A_Culture_That_Does_Not_Exist()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var result = await MediaEditingService.CreateAsync(CreateModel(mediaType, "en-US", "fr-FR"), Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidCulture, result.Status);
    }

    [Test]
    public async Task Cannot_Update_Culture_Variant_Media_In_A_Culture_That_Does_Not_Exist()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        var createModel = CreateModel(mediaType, "en-US");
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success);

        var updateModel = new MediaUpdateModel
        {
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "Name en-US" },
                new VariantModel { Culture = "fr-FR", Name = "Name fr-FR" },
            ],
        };
        var result = await MediaEditingService.UpdateAsync(createModel.Key!.Value, updateModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidCulture, result.Status);
    }

    [Test]
    public async Task Cannot_Create_Culture_Variant_Media_Without_A_Mandatory_Culture()
    {
        await MakeDanishMandatoryAsync();
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var result = await MediaEditingService.CreateAsync(CreateModel(mediaType, "en-US"), Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.MandatoryCultureMissing, result.Status);
    }

    [Test]
    public async Task Can_Create_Culture_Variant_Media_With_All_Mandatory_Cultures()
    {
        await MakeDanishMandatoryAsync();
        var mediaType = await CreateCultureVariantMediaTypeAsync();

        var result = await MediaEditingService.CreateAsync(CreateModel(mediaType, "en-US", "da-DK"), Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success, $"Create failed with status: {result.Status}");
    }

    [Test]
    public async Task Mandatory_Properties_Are_Only_Validated_In_The_Cultures_Being_Saved()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        mediaType.PropertyTypes.Single(propertyType => propertyType.Alias == "title").Mandatory = true;
        await MediaTypeService.UpdateAsync(mediaType, Constants.Security.SuperUserKey);
        MediaCreateModel createModel = CreateModel(mediaType, "da-DK");

        var validateResult = await MediaEditingService.ValidateCreateAsync(createModel);
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(validateResult.Success, $"Validate failed with status: {validateResult.Status}");
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");
    }

    [Test]
    public async Task Mandatory_Properties_Are_Not_Validated_In_A_Culture_Without_A_Name()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        mediaType.PropertyTypes.Single(propertyType => propertyType.Alias == "title").Mandatory = true;
        await MediaTypeService.UpdateAsync(mediaType, Constants.Security.SuperUserKey);
        MediaCreateModel createModel = CreateModel(mediaType, "en-US", "da-DK");
        createModel.Variants.Single(variant => variant.Culture == "da-DK").Name = string.Empty;
        createModel.Properties = createModel.Properties.Where(property => property.Culture == "en-US").ToArray();

        var validateResult = await MediaEditingService.ValidateCreateAsync(createModel);
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(validateResult.Success, $"Validate failed with status: {validateResult.Status}");
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");
    }

    [Test]
    public async Task Mandatory_Properties_Are_Validated_In_The_Cultures_Being_Saved()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        mediaType.PropertyTypes.Single(propertyType => propertyType.Alias == "title").Mandatory = true;
        await MediaTypeService.UpdateAsync(mediaType, Constants.Security.SuperUserKey);
        MediaCreateModel createModel = CreateModel(mediaType, "da-DK");
        createModel.Properties = [];

        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(createResult.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyValidationError, createResult.Status);
    }

    [Test]
    public async Task User_Can_Update_Media_Without_A_Mandatory_Culture_They_Cannot_Access()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        MediaCreateModel createModel = CreateModel(mediaType, "en-US");
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");

        await MakeDanishMandatoryAsync();

        IUser englishOnlyUser = await CreateUserWithLanguagesAsync("en-US");
        var updateModel = new MediaUpdateModel
        {
            Variants = [new VariantModel { Culture = "en-US", Name = "Updated English" }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "Updated title", Culture = "en-US" }],
        };
        var updateResult = await MediaEditingService.UpdateAsync(createModel.Key!.Value, updateModel, englishOnlyUser.Key);

        Assert.IsTrue(updateResult.Success, $"Update failed with status: {updateResult.Status}");
        Assert.AreEqual("Updated English", MediaService.GetById(createModel.Key.Value)!.GetCultureName("en-US"));
    }

    [Test]
    public async Task Cannot_Update_Culture_Variant_Media_Without_A_Mandatory_Culture()
    {
        // existing media is not required to have a newly mandatory culture until it is next saved
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        MediaCreateModel createModel = CreateModel(mediaType, "en-US");
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");

        await MakeDanishMandatoryAsync();

        var updateModel = new MediaUpdateModel
        {
            Variants = [new VariantModel { Culture = "en-US", Name = "Updated English" }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "Updated title", Culture = "en-US" }],
        };
        var updateResult = await MediaEditingService.UpdateAsync(createModel.Key!.Value, updateModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(updateResult.Success);
        Assert.AreEqual(ContentEditingOperationStatus.MandatoryCultureMissing, updateResult.Status);
        Assert.AreNotEqual("Updated English", MediaService.GetById(createModel.Key.Value)!.GetCultureName("en-US"));
    }

    [Test]
    public async Task Can_Create_Culture_Variant_Media_Concurrently()
    {
        if (BaseTestDatabase.IsSqlite())
        {
            Assert.Ignore("SQLite allows one writer at a time, so concurrent saves can't deadlock on the media tree lock.");
        }

        var mediaType = await CreateCultureVariantMediaTypeAsync();
        mediaType.AllowedContentTypes = [new ContentTypeSort(mediaType.Key, 0, mediaType.Alias)];
        await MediaTypeService.UpdateAsync(mediaType, Constants.Security.SuperUserKey);
        var parent = MediaService.CreateMedia("ignored", Constants.System.Root, mediaType.Alias);
        parent.SetCultureName("Parent", "en-US");
        MediaService.Save(parent);

        var creates = new List<Task<Attempt<MediaCreateResult, ContentEditingOperationStatus>>>();
        using (ExecutionContext.SuppressFlow())
        {
            for (var i = 0; i < 24; i++)
            {
                MediaCreateModel createModel = CreateModel(mediaType, "en-US", "da-DK");
                createModel.ParentKey = parent.Key;
                creates.Add(Task.Run(() => MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)));
            }
        }

        Attempt<MediaCreateResult, ContentEditingOperationStatus>[] results = await Task.WhenAll(creates);

        Assert.That(results.Select(result => result.Status), Is.All.EqualTo(ContentEditingOperationStatus.Success));
        Assert.AreEqual(24, MediaService.CountChildren(parent.Id));
    }

    [TestCase("en-US", new[] { "Apple", "Zebra" })]
    [TestCase("da-DK", new[] { "Zebra", "Apple" })]
    public async Task Can_Sort_Children_By_Name_In_A_Culture(string culture, string[] expectedEnglishNames)
    {
        // The two items sort in opposite orders in the two cultures (Abe < Ørn in Danish).
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        foreach ((string English, string Danish) names in new[] { ("Apple", "Ørn"), ("Zebra", "Abe") })
        {
            var media = MediaService.CreateMedia("ignored", Constants.System.Root, mediaType.Alias);
            media.SetCultureName(names.English, "en-US");
            media.SetCultureName(names.Danish, "da-DK");
            MediaService.Save(media);
        }

        var result = await MediaEditingService.SortByFieldAsync(null, ContentSortField.Name, Direction.Ascending, culture, Constants.Security.SuperUserKey);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result);

        var sorted = MediaService.GetRootMedia().OrderBy(x => x.SortOrder).Select(x => x.GetCultureName("en-US"));
        Assert.That(sorted, Is.EqualTo(expectedEnglishNames));
    }

    [Test]
    public async Task User_Cannot_Update_Values_In_A_Culture_They_Cannot_Access()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        MediaCreateModel createModel = CreateModel(mediaType, "en-US", "da-DK");
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");

        IUser englishOnlyUser = await CreateUserWithLanguagesAsync("en-US");
        var updateModel = new MediaUpdateModel
        {
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "Name en-US" },
                new VariantModel { Culture = "da-DK", Name = "Name da-DK" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "Updated title en-US", Culture = "en-US" },
                new PropertyValueModel { Alias = "title", Value = "Updated title da-DK", Culture = "da-DK" },
            ],
        };
        var updateResult = await MediaEditingService.UpdateAsync(createModel.Key!.Value, updateModel, englishOnlyUser.Key);
        Assert.IsTrue(updateResult.Success, $"Update failed with status: {updateResult.Status}");

        IMedia media = MediaService.GetById(createModel.Key.Value)!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Updated title en-US", media.GetValue("title", "en-US"));
            Assert.AreEqual("Title da-DK", media.GetValue("title", "da-DK"));
        });
    }

    [Test]
    public async Task User_Cannot_Delete_A_File_In_A_Culture_They_Cannot_Access()
    {
        IMediaType mediaType = MediaTypeBuilder.CreateImageMediaType("variantFile");
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = ContentVariation.Culture;
        mediaType.PropertyTypes.Single(x => x.Alias == Constants.Conventions.Media.File).Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        var createModel = new MediaCreateModel
        {
            Key = Guid.NewGuid(),
            ContentTypeKey = mediaType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "Photo" },
                new VariantModel { Culture = "da-DK", Name = "Foto" },
            ],
            Properties =
            [
                new PropertyValueModel { Alias = Constants.Conventions.Media.File, Value = await CreateTemporaryFileValueAsync("en.gif"), Culture = "en-US" },
                new PropertyValueModel { Alias = Constants.Conventions.Media.File, Value = await CreateTemporaryFileValueAsync("da.gif"), Culture = "da-DK" },
            ],
        };
        var createResult = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");
        var englishUrl = MediaService.GetById(createModel.Key.Value)!.GetValue<string>(Constants.Conventions.Media.File, "en-US");
        var danishUrl = MediaService.GetById(createModel.Key.Value)!.GetValue<string>(Constants.Conventions.Media.File, "da-DK");

        IUser englishOnlyUser = await CreateUserWithLanguagesAsync("en-US");
        var updateModel = new MediaUpdateModel
        {
            Variants = createModel.Variants,
            Properties =
            [
                new PropertyValueModel { Alias = Constants.Conventions.Media.File, Value = $"{{\"src\":\"{englishUrl}\"}}", Culture = "en-US" },
                new PropertyValueModel { Alias = Constants.Conventions.Media.File, Value = "{\"src\":\"\"}", Culture = "da-DK" },
            ],
        };
        var updateResult = await MediaEditingService.UpdateAsync(createModel.Key.Value, updateModel, englishOnlyUser.Key);
        Assert.IsTrue(updateResult.Success, $"Update failed with status: {updateResult.Status}");

        Assert.Multiple(() =>
        {
            Assert.AreEqual(danishUrl, MediaService.GetById(createModel.Key.Value)!.GetValue<string>(Constants.Conventions.Media.File, "da-DK"));
            Assert.IsTrue(MediaFileManager.FileSystem.FileExists(MediaFileManager.FileSystem.GetRelativePath(danishUrl!)));
        });
    }

    [Test]
    public async Task User_Cannot_Create_Values_In_A_Culture_They_Cannot_Access()
    {
        var mediaType = await CreateCultureVariantMediaTypeAsync();
        IUser englishOnlyUser = await CreateUserWithLanguagesAsync("en-US");

        MediaCreateModel createModel = CreateModel(mediaType, "en-US", "da-DK");
        var createResult = await MediaEditingService.CreateAsync(createModel, englishOnlyUser.Key);
        Assert.IsTrue(createResult.Success, $"Create failed with status: {createResult.Status}");

        IMedia media = MediaService.GetById(createModel.Key!.Value)!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Title en-US", media.GetValue("title", "en-US"));
            Assert.IsNull(media.GetValue("title", "da-DK"));
        });
    }

    private async Task<string> CreateTemporaryFileValueAsync(string fileName)
    {
        Guid temporaryFileKey = Guid.NewGuid();
        var result = await TemporaryFileService.CreateAsync(new CreateTemporaryFileModel
        {
            Key = temporaryFileKey,
            FileName = fileName,
            OpenReadStream = () => new MemoryStream(Encoding.UTF8.GetBytes(fileName)),
        });
        Assert.IsTrue(result.Success);
        return $"{{\"temporaryFileId\":\"{temporaryFileKey}\"}}";
    }

    private async Task<IUser> CreateUserWithLanguagesAsync(params string[] cultures)
    {
        IUserGroup userGroup = UserGroupBuilder.CreateUserGroup(suffix: "languages");
        userGroup.HasAccessToAllLanguages = false;
        userGroup.HasAccessToInvariantForVariant = true;
        foreach (var culture in cultures)
        {
            userGroup.AddAllowedLanguage((await LanguageService.GetAsync(culture))!.Id);
        }

        var createGroupResult = await UserGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
        Assert.IsTrue(createGroupResult.Success);

        IUser user = UserService.CreateUserWithIdentity("languages", "languages@test.com");
        user.AddGroup(userGroup.ToReadOnlyGroup());
        UserService.Save(user);
        return user;
    }

    private static MediaCreateModel CreateModel(IMediaType mediaType, params string[] cultures)
        => new()
        {
            Key = Guid.NewGuid(),
            ContentTypeKey = mediaType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = cultures.Select(culture => new VariantModel { Culture = culture, Name = $"Name {culture}" }).ToArray(),
            Properties = cultures.Select(culture => new PropertyValueModel { Alias = "title", Value = $"Title {culture}", Culture = culture }).ToArray(),
        };

    private async Task MakeDanishMandatoryAsync()
    {
        ILanguage danish = (await LanguageService.GetAsync("da-DK"))!;
        danish.IsMandatory = true;
        var result = await LanguageService.UpdateAsync(danish, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
    }
}
