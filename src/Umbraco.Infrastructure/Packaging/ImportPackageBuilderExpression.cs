using System.IO.Compression;
using System.Xml.Linq;
using System.Xml.XPath;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Packaging;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Packaging;

internal sealed class ImportPackageBuilderExpression : MigrationExpressionBase
{
    private readonly IContentTypeBaseServiceProvider _contentTypeBaseServiceProvider;
    private readonly MediaFileManager _mediaFileManager;
    private readonly IMediaService _mediaService;
    private readonly MediaUrlGeneratorCollection _mediaUrlGenerators;
    private readonly PackageMigrationSettings _packageMigrationSettings;
    private readonly IPackagingService _packagingService;
    private readonly IShortStringHelper _shortStringHelper;

    private bool _executed;

    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Infrastructure.Packaging.ImportPackageBuilderExpression"/> class.
    /// </summary>
    /// <param name="packagingService">The <see cref="IPackagingService"/> used for package operations.</param>
    /// <param name="mediaService">The <see cref="IMediaService"/> used to manage media items.</param>
    /// <param name="mediaFileManager">The <see cref="MediaFileManager"/> responsible for handling media files.</param>
    /// <param name="mediaUrlGenerators">The <see cref="MediaUrlGeneratorCollection"/> containing media URL generators.</param>
    /// <param name="shortStringHelper">The <see cref="IShortStringHelper"/> used for string manipulation and formatting.</param>
    /// <param name="contentTypeBaseServiceProvider">The <see cref="IContentTypeBaseServiceProvider"/> for accessing content type services.</param>
    /// <param name="context">The <see cref="IMigrationContext"/> representing the current migration context.</param>
    /// <param name="packageMigrationSettings">The <see cref="IOptions{PackageMigrationSettings}"/> providing package migration settings.</param>
    public ImportPackageBuilderExpression(
        IPackagingService packagingService,
        IMediaService mediaService,
        MediaFileManager mediaFileManager,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IShortStringHelper shortStringHelper,
        IContentTypeBaseServiceProvider contentTypeBaseServiceProvider,
        IMigrationContext context,
        IOptions<PackageMigrationSettings> packageMigrationSettings)
        : base(context)
    {
        _packagingService = packagingService;
        _mediaService = mediaService;
        _mediaFileManager = mediaFileManager;
        _mediaUrlGenerators = mediaUrlGenerators;
        _shortStringHelper = shortStringHelper;
        _contentTypeBaseServiceProvider = contentTypeBaseServiceProvider;
        _packageMigrationSettings = packageMigrationSettings.Value;
    }

    /// <summary>
    ///     The type of the migration which dictates the namespace of the embedded resource
    /// </summary>
    public Type? EmbeddedResourceMigrationType { get; set; }

    /// <summary>
    /// Gets or sets the XML document representing the package data manifest.
    /// </summary>
    public XDocument? PackageDataManifest { get; set; }

    /// <summary>
    /// Executes the import package builder expression, installing package data and handling associated media files.
    /// </summary>
    /// <remarks>
    /// This method installs compiled package data and, if present, extracts and saves media files from embedded resources or package manifests.
    /// It throws an <see cref="InvalidOperationException"/> if the expression has already been executed, or if neither <c>EmbeddedResourceMigrationType</c> nor <c>PackageDataManifest</c> is set.
    /// If schema and content migrations are disabled in the configuration, the method logs this and returns without performing installation.
    /// </remarks>
    public override void Execute()
    {
        if (_executed)
        {
            throw new InvalidOperationException("This expression has already been executed.");
        }

        _executed = true;

        Context.BuildingExpression = false;

        if (EmbeddedResourceMigrationType == null && PackageDataManifest == null)
        {
            throw new InvalidOperationException(
                $"Nothing to execute, neither {nameof(EmbeddedResourceMigrationType)} or {nameof(PackageDataManifest)} has been set.");
        }

        if (!_packageMigrationSettings.RunSchemaAndContentMigrations)
        {
            Logger.LogInformation("Skipping import of embedded schema file, due to configuration");
            return;
        }

        InstallationSummary installationSummary;
        if (EmbeddedResourceMigrationType != null)
        {
            if (PackageMigrationResource.TryGetEmbeddedPackageDataManifest(
                    EmbeddedResourceMigrationType,
                    out XDocument? xml,
                    out ZipArchive? zipPackage))
            {
                // first install the package
                installationSummary = _packagingService.InstallCompiledPackageData(xml!);

                if (zipPackage is not null)
                {
                    // get the embedded resource
                    using (zipPackage)
                    {
                        ImportMediaFiles(xml!, zipPackage, installationSummary.MediaInstalled);
                    }
                }
            }
            else
            {
                installationSummary = _packagingService.InstallCompiledPackageData(PackageDataManifest);
            }

            Logger.LogInformation($"Package migration executed. Summary: {installationSummary}");
        }
    }

    /// <summary>
    ///     Stores the files packaged with the installed media items.
    /// </summary>
    /// <param name="xml">The package data manifest.</param>
    /// <param name="zipPackage">The package, holding the media files.</param>
    /// <param name="installedMedia">The media items the package installed.</param>
    /// <remarks>
    ///     A media file that doesn't vary is referenced by the <c>mediaFilePath</c> attribute of the media item. A media
    ///     file that varies by culture or segment is referenced by the <c>mediaFilePath</c> attribute of the property
    ///     value of each variation, and is stored for the variations the installed media item has a value for.
    /// </remarks>
    internal void ImportMediaFiles(XDocument xml, ZipArchive zipPackage, IEnumerable<IMedia> installedMedia)
    {
        Dictionary<Guid, (string? Culture, string? Segment, string Path)[]> mediaWithFiles = xml
            .XPathSelectElements("./umbPackage/MediaItems/MediaSet//*[@id]")
            .ToDictionary(x => x.AttributeValue<Guid>("key"), GetPackagedMediaFiles);

        // Any existing media by GUID will not be installed by the package service, it will just be skipped
        // so you cannot 'update' media (or content) using a package since those are not schema type items.
        // This means you cannot 'update' the media file either. The installationSummary.MediaInstalled
        // will be empty for any existing media which means that the files will also not be updated.
        foreach (IMedia media in installedMedia)
        {
            if (mediaWithFiles.TryGetValue(media.Key, out (string? Culture, string? Segment, string Path)[]? files) is false
                || files.Length == 0)
            {
                continue;
            }

            foreach ((string? culture, string? segment, string mediaFilePath) in files)
            {
                // Skip a variation the installed media item has no value for, for example a culture the site doesn't have.
                if ((culture is not null || segment is not null) && media.GetValue(Constants.Conventions.Media.File, culture, segment) is null)
                {
                    continue;
                }

                // Find the file in the zip.
                var entryPath = $"media{mediaFilePath.EnsureStartsWith('/')}";
                ZipArchiveEntry mediaEntry = zipPackage.GetEntry(entryPath)
                    ?? throw new InvalidOperationException("No media file found in package zip for path " + entryPath);

                // Read the media file and save it to the media item using the current file system provider.
                using Stream mediaStream = mediaEntry.Open();
                media.SetValue(
                    _mediaFileManager,
                    _mediaUrlGenerators,
                    _shortStringHelper,
                    _contentTypeBaseServiceProvider,
                    Constants.Conventions.Media.File,
                    Path.GetFileName(mediaFilePath),
                    mediaStream,
                    culture,
                    segment);
            }

            _mediaService.Save(media);
        }
    }

    private static (string? Culture, string? Segment, string Path)[] GetPackagedMediaFiles(XElement mediaElement)
    {
        var files = new List<(string? Culture, string? Segment, string Path)>();
        if (mediaElement.AttributeValue<string>("mediaFilePath") is { Length: > 0 } invariantPath)
        {
            files.Add((null, null, invariantPath));
        }

        files.AddRange(mediaElement
            .Elements(Constants.Conventions.Media.File)
            .Where(element => element.Attribute("mediaFilePath") is not null)
            .Select(element => (
                element.Attribute("lang")?.Value,
                element.Attribute("segment")?.Value,
                element.Attribute("mediaFilePath")!.Value)));

        return files.ToArray();
    }
}
