using System.IO.Compression;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Hosting;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Packaging;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Packaging;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using File = System.IO.File;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Packaging;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class VariantMediaFilePackagingTests : UmbracoIntegrationTest
{
    private const string EnglishFile = "/media/vmp-en/guide.txt";
    private const string DanishFile = "/media/vmp-da/guide.txt";
    private const string VipFile = "/media/vmp-en-vip/guide.txt";

    private ICreatedPackagesRepository CreatedPackagesRepository => GetRequiredService<ICreatedPackagesRepository>();

    private IPackagingService PackagingService => GetRequiredService<IPackagingService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private MediaFileManager MediaFileManager => GetRequiredService<MediaFileManager>();

    private IHostingEnvironment HostingEnvironment => GetRequiredService<IHostingEnvironment>();

    [Test]
    public async Task Exported_Package_Holds_The_File_Of_Each_Culture()
    {
        IMedia media = await CreateMediaWithFilePerCultureAsync();

        using ZipArchive zip = ExportPackage(media, out XDocument packageXml);

        XElement mediaElement = packageXml.Descendants("MediaItems").Single().Descendants().First(e => e.Attribute("key")?.Value == media.Key.ToString());
        Assert.Multiple(() =>
        {
            Assert.IsNotNull(zip.GetEntry("media" + EnglishFile));
            Assert.IsNotNull(zip.GetEntry("media" + DanishFile));
            Assert.IsNull(mediaElement.Attribute("mediaFilePath"), "A file that varies by culture has no single path.");
            Assert.AreEqual(EnglishFile, FilePathOf(mediaElement, "en-US"));
            Assert.AreEqual(DanishFile, FilePathOf(mediaElement, "da-DK"));
        });
    }

    [Test]
    public async Task Installed_Package_Stores_The_File_Of_Each_Culture()
    {
        IMedia media = await CreateMediaWithFilePerCultureAsync();
        using ZipArchive zip = ExportPackage(media, out XDocument packageXml);
        MediaService.Delete(media);

        InstallationSummary summary = PackagingService.InstallCompiledPackageData(packageXml);
        CreateImportExpression().ImportMediaFiles(packageXml, zip, summary.MediaInstalled);

        IMedia installed = MediaService.GetById(media.Key)!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual("English guide", ReadFile(installed, "en-US"));
            Assert.AreEqual("Dansk vejledning", ReadFile(installed, "da-DK"));
            Assert.AreNotEqual(
                installed.GetValue<string>(Constants.Conventions.Media.File, "en-US"),
                installed.GetValue<string>(Constants.Conventions.Media.File, "da-DK"));
        });
    }

    [Test]
    public async Task Installed_Package_Stores_The_File_Of_Each_Segment()
    {
        IMedia media = await CreateMediaWithFilePerCultureAsync(ContentVariation.CultureAndSegment);
        WriteFile(VipFile, "English VIP guide");
        media.SetValue(Constants.Conventions.Media.File, VipFile, "en-US", "vip");
        MediaService.Save(media);

        using ZipArchive zip = ExportPackage(media, out XDocument packageXml);
        MediaService.Delete(media);

        InstallationSummary summary = PackagingService.InstallCompiledPackageData(packageXml);
        CreateImportExpression().ImportMediaFiles(packageXml, zip, summary.MediaInstalled);

        IMedia installed = MediaService.GetById(media.Key)!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual("English guide", ReadFile(installed, "en-US"));
            Assert.AreEqual("English VIP guide", ReadFile(installed, "en-US", "vip"));
            Assert.AreEqual("Dansk vejledning", ReadFile(installed, "da-DK"));
        });
    }

    private async Task<IMedia> CreateMediaWithFilePerCultureAsync(ContentVariation fileVariation = ContentVariation.Culture)
    {
        await LanguageService.CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

        MediaType mediaType = MediaTypeBuilder.CreateImageMediaType("variantFile");
        mediaType.Variations = fileVariation;
        mediaType.PropertyTypes.Single(p => p.Alias == Constants.Conventions.Media.File).Variations = fileVariation;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        WriteFile(EnglishFile, "English guide");
        WriteFile(DanishFile, "Dansk vejledning");

        IMedia media = MediaService.CreateMedia("Guide", Constants.System.Root, mediaType.Alias);
        media.SetCultureName("Guide", "en-US");
        media.SetCultureName("Vejledning", "da-DK");
        media.SetValue(Constants.Conventions.Media.File, EnglishFile, "en-US");
        media.SetValue(Constants.Conventions.Media.File, DanishFile, "da-DK");
        MediaService.Save(media);
        return media;
    }

    private ZipArchive ExportPackage(IMedia media, out XDocument packageXml)
    {
        var definition = new PackageDefinition { Name = "Variant media " + Guid.NewGuid(), MediaUdis = [media.GetUdi()] };
        string packagePath;
        using (GetRequiredService<ICoreScopeProvider>().CreateCoreScope(autoComplete: true))
        {
            Assert.IsTrue(CreatedPackagesRepository.SavePackage(definition));
            packagePath = CreatedPackagesRepository.ExportPackage(definition);
        }

        var packageStream = new MemoryStream(File.ReadAllBytes(packagePath));
        return PackageMigrationResource.GetPackageDataManifest(packageStream, out packageXml);
    }

    private ImportPackageBuilderExpression CreateImportExpression()
        => new(
            PackagingService,
            MediaService,
            MediaFileManager,
            GetRequiredService<MediaUrlGeneratorCollection>(),
            GetRequiredService<IShortStringHelper>(),
            GetRequiredService<IContentTypeBaseServiceProvider>(),
            Mock.Of<IMigrationContext>(),
            Options.Create(new PackageMigrationSettings()));

    private static string? FilePathOf(XElement mediaElement, string culture)
        => mediaElement.Elements(Constants.Conventions.Media.File)
            .SingleOrDefault(e => e.Attribute("lang")?.Value == culture)?
            .Attribute("mediaFilePath")?.Value;

    private void WriteFile(string path, string text)
    {
        var fullPath = HostingEnvironment.MapPathWebRoot(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, text);
    }

    private string ReadFile(IMedia media, string culture, string? segment = null)
    {
        using Stream stream = MediaFileManager.GetFile(media, out _, culture: culture, segment: segment);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
