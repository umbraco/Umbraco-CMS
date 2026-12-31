using System.Text;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// Verifies that <see cref="IMediaEditingService"/> can store one uploaded file for several cultures of media whose file
/// varies by culture.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaEditingServiceCultureVariantFileTests : UmbracoIntegrationTest
{
    private IMediaEditingService MediaEditingService => GetRequiredService<IMediaEditingService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private ITemporaryFileService TemporaryFileService => GetRequiredService<ITemporaryFileService>();

    private MediaFileManager MediaFileManager => GetRequiredService<MediaFileManager>();

    [SetUp]
    public async Task SetupLanguages()
        => await LanguageService.CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

    [TearDown]
    public void CleanUpMediaFiles() => DeleteAllMediaFiles();

    [Test]
    public async Task Can_Store_One_Uploaded_File_For_Several_Cultures()
    {
        IMediaType mediaType = MediaTypeBuilder.CreateImageMediaType("variantFile");
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = ContentVariation.Culture;
        mediaType.PropertyTypes.Single(x => x.Alias == Constants.Conventions.Media.File).Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        Guid temporaryFileKey = Guid.NewGuid();
        var createTemporaryFileResult = await TemporaryFileService.CreateAsync(new CreateTemporaryFileModel
        {
            Key = temporaryFileKey,
            FileName = "photo.gif",
            OpenReadStream = () => new MemoryStream(Encoding.UTF8.GetBytes("IMAGE")),
        });
        Assert.IsTrue(createTemporaryFileResult.Success);

        var temporaryFileValue = $"{{\"temporaryFileId\":\"{temporaryFileKey}\"}}";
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
                new PropertyValueModel { Alias = Constants.Conventions.Media.File, Value = temporaryFileValue, Culture = "en-US" },
                new PropertyValueModel { Alias = Constants.Conventions.Media.File, Value = temporaryFileValue, Culture = "da-DK" },
            ],
        };

        var result = await MediaEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Create failed with status: {result.Status}");

        IMedia media = MediaService.GetById(createModel.Key.Value)!;
        var englishUrl = media.GetValue<string>(Constants.Conventions.Media.File, "en-US");
        var danishUrl = media.GetValue<string>(Constants.Conventions.Media.File, "da-DK");
        Assert.Multiple(() =>
        {
            Assert.That(englishUrl, Is.Not.Null.And.Not.EqualTo(danishUrl));
            Assert.That(danishUrl, Is.Not.Null);
            Assert.That(MediaFileManager.FileSystem.FileExists(MediaFileManager.FileSystem.GetRelativePath(englishUrl!)), Is.True);
            Assert.That(MediaFileManager.FileSystem.FileExists(MediaFileManager.FileSystem.GetRelativePath(danishUrl!)), Is.True);
        });
    }
}
