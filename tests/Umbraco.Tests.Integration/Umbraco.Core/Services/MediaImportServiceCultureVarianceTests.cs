using System.Text;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// Verifies that <see cref="IMediaImportService"/> creates culture variant media in the requested culture and every
/// mandatory language, so imported media (picker uploads, pasted images) can be saved.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaImportServiceCultureVarianceTests : UmbracoIntegrationTest
{
    private IMediaImportService MediaImportService => GetRequiredService<IMediaImportService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private MediaFileManager MediaFileManager => GetRequiredService<MediaFileManager>();

    [SetUp]
    public async Task SetupLanguages()
    {
        await LanguageService.CreateAsync(new Language("da-DK", "Danish") { IsMandatory = true }, Constants.Security.SuperUserKey);
        await LanguageService.CreateAsync(new Language("fr-FR", "French"), Constants.Security.SuperUserKey);
    }

    [TearDown]
    public void CleanUpMediaFiles() => DeleteAllMediaFiles();

    [Test]
    public async Task Import_Into_Invariant_Media_Type_Sets_The_Invariant_Name()
    {
        IMediaType mediaType = await CreateImageMediaTypeAsync(ContentVariation.Nothing, ContentVariation.Nothing);

        IMedia media = await ImportAsync(mediaType, culture: "fr-FR");

        Assert.Multiple(() =>
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(media.Name));
            Assert.IsEmpty(media.AvailableCultures);
        });
    }

    [Test]
    public async Task Import_Without_A_Culture_Creates_The_Default_And_Mandatory_Languages()
    {
        IMediaType mediaType = await CreateImageMediaTypeAsync(ContentVariation.Culture, ContentVariation.Nothing);

        IMedia media = await ImportAsync(mediaType, culture: null);

        Assert.That(MediaService.GetById(media.Key)!.AvailableCultures, Is.EquivalentTo(new[] { "en-US", "da-DK" }));
    }

    [Test]
    public async Task Import_With_A_Culture_Creates_That_Culture_And_Mandatory_Languages()
    {
        IMediaType mediaType = await CreateImageMediaTypeAsync(ContentVariation.Culture, ContentVariation.Nothing);

        IMedia media = await ImportAsync(mediaType, culture: "fr-FR");

        Assert.That(MediaService.GetById(media.Key)!.AvailableCultures, Is.EquivalentTo(new[] { "fr-FR", "da-DK" }));
    }

    [Test]
    public async Task Import_With_An_Unknown_Culture_Uses_The_Default_Language()
    {
        IMediaType mediaType = await CreateImageMediaTypeAsync(ContentVariation.Culture, ContentVariation.Nothing);

        IMedia media = await ImportAsync(mediaType, culture: "xx-XX");

        Assert.That(MediaService.GetById(media.Key)!.AvailableCultures, Is.EquivalentTo(new[] { "en-US", "da-DK" }));
    }

    [Test]
    public async Task Import_Stores_A_File_For_Each_Culture_When_The_File_Varies_By_Culture()
    {
        IMediaType mediaType = await CreateImageMediaTypeAsync(ContentVariation.Culture, ContentVariation.Culture);

        IMedia media = MediaService.GetById((await ImportAsync(mediaType, culture: "fr-FR")).Key)!;

        var frenchUrl = media.GetValue<string>(Constants.Conventions.Media.File, "fr-FR");
        var danishUrl = media.GetValue<string>(Constants.Conventions.Media.File, "da-DK");
        Assert.Multiple(() =>
        {
            Assert.That(frenchUrl, Is.Not.Null.And.Not.EqualTo(danishUrl));
            Assert.That(ReadFile(frenchUrl!), Is.EqualTo("IMAGE"));
            Assert.That(ReadFile(danishUrl!), Is.EqualTo("IMAGE"));
        });
    }

    private async Task<IMedia> ImportAsync(IMediaType mediaType, string? culture)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("IMAGE"));
        return await MediaImportService.ImportAsync("photo.gif", stream, null, mediaType.Alias, Constants.Security.SuperUserKey, culture);
    }

    private async Task<IMediaType> CreateImageMediaTypeAsync(ContentVariation variation, ContentVariation fileVariation)
    {
        IMediaType mediaType = MediaTypeBuilder.CreateImageMediaType("variantImage");
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = variation;
        mediaType.PropertyTypes.Single(x => x.Alias == Constants.Conventions.Media.File).Variations = fileVariation;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);
        return mediaType;
    }

    private string ReadFile(string url)
    {
        using Stream stream = MediaFileManager.FileSystem.OpenFile(MediaFileManager.FileSystem.GetRelativePath(url));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
