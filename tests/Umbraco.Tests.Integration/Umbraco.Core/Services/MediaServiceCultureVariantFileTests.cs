using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// Verifies the stored file path and file path lookups for media whose file varies by culture.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaServiceCultureVariantFileTests : UmbracoIntegrationTest
{
    private const string EnglishFile = "/media/aaaaaaaa/english.pdf";
    private const string DanishFile = "/media/bbbbbbbb/danish.pdf";

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IEntityService EntityService => GetRequiredService<IEntityService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    [SetUp]
    public async Task SetupLanguages()
        => await LanguageService.CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

    [Test]
    public async Task Stored_File_Path_Is_The_Default_Cultures_File()
    {
        IMedia media = await CreateMediaAsync(englishFile: EnglishFile, danishFile: DanishFile);

        var entity = EntityService.Get(media.Key, UmbracoObjectTypes.Media) as IMediaEntitySlim;

        Assert.AreEqual(EnglishFile, entity?.MediaPath);
    }

    [Test]
    public async Task Stored_File_Path_Is_Another_Cultures_File_When_The_Default_Culture_Has_No_File()
    {
        IMedia media = await CreateMediaAsync(englishFile: null, danishFile: DanishFile);

        var entity = EntityService.Get(media.Key, UmbracoObjectTypes.Media) as IMediaEntitySlim;

        Assert.AreEqual(DanishFile, entity?.MediaPath);
    }

    [TestCase(EnglishFile)]
    [TestCase(DanishFile)]
    public async Task Can_Get_Media_By_The_File_Path_Of_Any_Culture(string filePath)
    {
        IMedia media = await CreateMediaAsync(englishFile: EnglishFile, danishFile: DanishFile);

        Assert.AreEqual(media.Key, MediaService.GetMediaByPath(filePath)?.Key);
    }

    [Test]
    public async Task Cannot_Get_Media_By_An_Unknown_File_Path()
    {
        await CreateMediaAsync(englishFile: EnglishFile, danishFile: DanishFile);

        Assert.IsNull(MediaService.GetMediaByPath("/media/cccccccc/danish.pdf"));
    }

    private async Task<IMedia> CreateMediaAsync(string? englishFile, string? danishFile)
    {
        IMediaType mediaType = MediaTypeBuilder.CreateImageMediaType("variantFile");
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = ContentVariation.Culture;
        mediaType.PropertyTypes.Single(x => x.Alias == Constants.Conventions.Media.File).Variations = ContentVariation.Culture;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        IMedia media = MediaService.CreateMedia("ignored", Constants.System.Root, mediaType.Alias);
        media.SetCultureName("English", "en-US");
        media.SetCultureName("Danish", "da-DK");
        if (englishFile is not null)
        {
            media.SetValue(Constants.Conventions.Media.File, englishFile, "en-US");
        }

        if (danishFile is not null)
        {
            media.SetValue(Constants.Conventions.Media.File, danishFile, "da-DK");
        }

        MediaService.Save(media);
        return media;
    }
}
