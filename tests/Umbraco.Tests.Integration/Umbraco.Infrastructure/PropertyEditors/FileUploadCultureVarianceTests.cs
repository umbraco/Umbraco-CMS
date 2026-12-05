using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

/// <summary>
/// Verifies that culture variant file upload properties keep one file per culture, even when
/// the uploaded files share a name.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class FileUploadCultureVarianceTests : UmbracoIntegrationTest
{
    private static readonly Guid EnglishFileKey = Guid.Parse("8B0F3C0E-5B7A-4B8E-9C11-6E0B9A1D2E01");
    private static readonly Guid DanishFileKey = Guid.Parse("8B0F3C0E-5B7A-4B8E-9C11-6E0B9A1D2E02");
    private static readonly Guid DanishReplacementFileKey = Guid.Parse("8B0F3C0E-5B7A-4B8E-9C11-6E0B9A1D2E03");
    private static readonly Guid EnglishReplacementFileKey = Guid.Parse("8B0F3C0E-5B7A-4B8E-9C11-6E0B9A1D2E04");

    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private MediaFileManager MediaFileManager => GetRequiredService<MediaFileManager>();

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        var temporaryFileServiceMock = new Mock<ITemporaryFileService>();
        Setup(temporaryFileServiceMock, EnglishFileKey, "brochure.gif", "ENGLISH");
        Setup(temporaryFileServiceMock, DanishFileKey, "brochure.gif", "DANISH");
        Setup(temporaryFileServiceMock, DanishReplacementFileKey, "brochure-v2.gif", "DANISH V2");
        Setup(temporaryFileServiceMock, EnglishReplacementFileKey, "brochure-v2.gif", "ENGLISH V2");
        services.AddUnique<ITemporaryFileService>(temporaryFileServiceMock.Object);
    }

    [TearDown]
    public void CleanUpMediaFiles() => DeleteAllMediaFiles();

    [Test]
    public async Task Same_Named_Uploads_In_Two_Cultures_Are_Stored_Separately()
    {
        IContent content = await CreateContentWithSameNamedUploads();

        var englishPath = content.GetValue<string>("upload", "en-US");
        var danishPath = content.GetValue<string>("upload", "da-DK");

        Assert.Multiple(() =>
        {
            Assert.That(danishPath, Is.Not.EqualTo(englishPath));
            Assert.That(ReadFile(englishPath!), Is.EqualTo("ENGLISH"));
            Assert.That(ReadFile(danishPath!), Is.EqualTo("DANISH"));
        });
    }

    [Test]
    public async Task Replacing_One_Cultures_Upload_Keeps_The_Other_Cultures_File()
    {
        IContent content = await CreateContentWithSameNamedUploads();
        var englishPath = content.GetValue<string>("upload", "en-US")!;

        IContent updated = await UpdateUploadsAsync(content, englishValue: englishPath, danishValue: TemporaryFileValue(DanishReplacementFileKey));

        Assert.Multiple(() =>
        {
            Assert.That(updated.GetValue<string>("upload", "en-US"), Is.EqualTo(englishPath));
            Assert.That(ReadFile(englishPath), Is.EqualTo("ENGLISH"));
        });
    }

    [Test]
    public async Task Invariant_Upload_Path_Does_Not_Depend_On_Culture()
    {
        IContentType contentType = await CreateContentTypeAsync(ContentVariation.Nothing);
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties = [new PropertyValueModel { Alias = "upload", Value = TemporaryFileValue(EnglishFileKey) }],
            Variants = [new VariantModel { Name = "Invariant" }],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());

        IContent content = result.Result.Content!;
        var expectedPath = MediaFileManager.GetMediaPath("brochure.gif", content.Key, contentType.PropertyTypes.Single().Key, culture: null, segment: null);
        Assert.That(MediaFileManager.FileSystem.GetRelativePath(content.GetValue<string>("upload")!), Is.EqualTo(expectedPath));
    }

    [Test]
    public async Task Copying_Content_Keeps_Separate_Files_Per_Culture()
    {
        IContent content = await CreateContentWithSameNamedUploads();

        var copyResult = await ContentEditingService.CopyAsync(content.Key, Constants.System.RootKey, false, false, Constants.Security.SuperUserKey);
        Assert.IsTrue(copyResult.Success, copyResult.Status.ToString());

        IContent copy = ContentService.GetById(copyResult.Result!.Key)!;
        var englishPath = copy.GetValue<string>("upload", "en-US");
        var danishPath = copy.GetValue<string>("upload", "da-DK");

        Assert.Multiple(() =>
        {
            Assert.That(danishPath, Is.Not.EqualTo(englishPath));
            Assert.That(ReadFile(englishPath!), Is.EqualTo("ENGLISH"));
            Assert.That(ReadFile(danishPath!), Is.EqualTo("DANISH"));
        });
    }

    [Test]
    public async Task Replacing_A_Cultures_Upload_Deletes_A_File_Stored_At_The_Property_Path()
    {
        // files stored before paths varied by culture use the path of the property type alone
        IContent content = await CreateContentWithSameNamedUploads();
        var propertyTypeKey = content.Properties["upload"]!.PropertyType.Key;
        var propertyPath = MediaFileManager.GetMediaPath("legacy.gif", content.Key, propertyTypeKey, culture: null, segment: null);
        MediaFileManager.FileSystem.AddFile(propertyPath, new MemoryStream(Encoding.UTF8.GetBytes("LEGACY")));
        content.SetValue("upload", MediaFileManager.FileSystem.GetUrl(propertyPath), "en-US");
        ContentService.Save(content);

        await UpdateUploadsAsync(
            content,
            englishValue: TemporaryFileValue(EnglishReplacementFileKey),
            danishValue: content.GetValue<string>("upload", "da-DK")!);

        Assert.That(MediaFileManager.FileSystem.FileExists(propertyPath), Is.False);
    }

    private static void Setup(Mock<ITemporaryFileService> mock, Guid key, string fileName, string contents)
        => mock
            .Setup(t => t.GetAsync(key))
            .Returns(() => Task.FromResult<TemporaryFileModel?>(new TemporaryFileModel
            {
                AvailableUntil = DateTime.UtcNow.AddDays(1),
                FileName = fileName,
                Key = key,
                OpenReadStream = () => new MemoryStream(Encoding.UTF8.GetBytes(contents)),
            }));

    private static string TemporaryFileValue(Guid key) => $"{{\"temporaryFileId\":\"{key}\"}}";

    private string ReadFile(string url)
    {
        using Stream stream = MediaFileManager.FileSystem.OpenFile(MediaFileManager.FileSystem.GetRelativePath(url));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private async Task<IContentType> CreateContentTypeAsync(ContentVariation variation)
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("uploadTest")
            .WithName("Upload Test")
            .WithContentVariation(variation)
            .AddPropertyType()
                .WithAlias("upload")
                .WithName("Upload")
                .WithDataTypeId(Constants.DataTypes.Upload)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.UploadField)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(variation)
                .Done()
            .Build();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }

    private async Task<IContent> CreateContentWithSameNamedUploads()
    {
        await LanguageService.CreateAsync(new LanguageBuilder().WithCultureInfo("da-DK").Build(), Constants.Security.SuperUserKey);
        IContentType contentType = await CreateContentTypeAsync(ContentVariation.Culture);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new PropertyValueModel { Alias = "upload", Value = TemporaryFileValue(EnglishFileKey), Culture = "en-US" },
                new PropertyValueModel { Alias = "upload", Value = TemporaryFileValue(DanishFileKey), Culture = "da-DK" },
            ],
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English" },
                new VariantModel { Culture = "da-DK", Name = "Danish" },
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());
        return result.Result.Content!;
    }

    private async Task<IContent> UpdateUploadsAsync(IContent content, string englishValue, string danishValue)
    {
        var updateModel = new ContentUpdateModel
        {
            Properties =
            [
                new PropertyValueModel { Alias = "upload", Value = englishValue, Culture = "en-US" },
                new PropertyValueModel { Alias = "upload", Value = danishValue, Culture = "da-DK" },
            ],
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English" },
                new VariantModel { Culture = "da-DK", Name = "Danish" },
            ],
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, result.Status.ToString());
        return result.Result.Content!;
    }
}
