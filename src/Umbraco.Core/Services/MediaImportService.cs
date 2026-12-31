using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Service for importing media files into the Umbraco media library.
/// </summary>
internal sealed class MediaImportService : IMediaImportService
{
    private readonly IShortStringHelper _shortStringHelper;
    private readonly MediaFileManager _mediaFileManager;
    private readonly IMediaService _mediaService;
    private readonly MediaUrlGeneratorCollection _mediaUrlGenerators;
    private readonly IContentTypeBaseServiceProvider _contentTypeBaseServiceProvider;
    private readonly IEntityService _entityService;
    private readonly AppCaches _appCaches;
    private readonly IUserService _userService;
    private readonly ILanguageService _languageService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MediaImportService" /> class.
    /// </summary>
    /// <param name="shortStringHelper">The short string helper for file name sanitization.</param>
    /// <param name="mediaFileManager">The media file manager.</param>
    /// <param name="mediaService">The media service.</param>
    /// <param name="mediaUrlGenerators">The media URL generators collection.</param>
    /// <param name="contentTypeBaseServiceProvider">The content type base service provider.</param>
    /// <param name="entityService">The entity service.</param>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="userService">The user service.</param>
    /// <param name="languageService">The language service.</param>
    public MediaImportService(
        IShortStringHelper shortStringHelper,
        MediaFileManager mediaFileManager,
        IMediaService mediaService,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IContentTypeBaseServiceProvider contentTypeBaseServiceProvider,
        IEntityService entityService,
        AppCaches appCaches,
        IUserService userService,
        ILanguageService languageService)
    {
        _shortStringHelper = shortStringHelper;
        _mediaFileManager = mediaFileManager;
        _mediaService = mediaService;
        _mediaUrlGenerators = mediaUrlGenerators;
        _contentTypeBaseServiceProvider = contentTypeBaseServiceProvider;
        _entityService = entityService;
        _appCaches = appCaches;
        _userService = userService;
        _languageService = languageService;
    }

    /// <inheritdoc />
    public Task<IMedia> ImportAsync(string fileName, Stream fileStream, Guid? parentId, string? mediaTypeAlias, Guid userKey)
        => ImportAsync(fileName, fileStream, parentId, mediaTypeAlias, userKey, culture: null);

    /// <inheritdoc />
    public async Task<IMedia> ImportAsync(string fileName, Stream fileStream, Guid? parentId, string? mediaTypeAlias, Guid userKey, string? culture)
    {
        if (fileStream.CanRead == false)
        {
            throw new InvalidOperationException("Could not read from file stream, please ensure it is open and readable");
        }

        IUser user = await _userService.GetRequiredUserAsync(userKey);

        var safeFileName = fileName.ToSafeFileName(_shortStringHelper);
        var mediaItemName = safeFileName.ToFriendlyName();

        IMedia mediaFile;

        if (parentId is null)
        {
            int[]? userStartNodes = user.CalculateMediaStartNodeIds(_entityService, _appCaches);

            mediaFile = _mediaService.CreateMedia(mediaItemName, userStartNodes != null && userStartNodes.Any() ? userStartNodes[0] : Constants.System.Root, mediaTypeAlias ?? Constants.Conventions.MediaTypes.File, user.Id);
        }
        else
        {
            mediaFile = _mediaService.CreateMedia(mediaItemName, parentId.Value, mediaTypeAlias ?? Constants.Conventions.MediaTypes.File, user.Id);
        }

        string[] cultures = mediaFile.ContentType.VariesByCulture() ? await GetCulturesAsync(culture) : [];
        foreach (var mediaCulture in cultures)
        {
            mediaFile.SetCultureName(mediaItemName, mediaCulture);
        }

        SetFile(mediaFile, safeFileName, fileStream, cultures);

        _mediaService.Save(mediaFile, user.Id);

        return mediaFile;
    }

    /// <summary>
    ///     Gets the cultures to create culture variant media in: the requested culture (or the default language), followed by
    ///     every mandatory language, so the media can be saved.
    /// </summary>
    private async Task<string[]> GetCulturesAsync(string? culture)
    {
        ILanguage[] languages = (await _languageService.GetAllAsync()).ToArray();
        var requestedCulture = languages.FirstOrDefault(language => language.IsoCode.InvariantEquals(culture))?.IsoCode
            ?? languages.First(language => language.IsDefault).IsoCode;

        return languages
            .Where(language => language.IsMandatory)
            .Select(language => language.IsoCode)
            .Prepend(requestedCulture)
            .Distinct(StringComparer.InvariantCultureIgnoreCase)
            .ToArray();
    }

    /// <summary>
    ///     Stores the file in the media file property, for each of the cultures when the property varies by culture.
    /// </summary>
    private void SetFile(IMedia mediaFile, string fileName, Stream fileStream, string[] cultures)
    {
        IPropertyType? filePropertyType = mediaFile.Properties.TryGetValue(Constants.Conventions.Media.File, out IProperty? fileProperty)
            ? fileProperty.PropertyType
            : null;

        if (filePropertyType?.VariesByCulture() is not true || cultures.Length == 0)
        {
            mediaFile.SetValue(_mediaFileManager, _mediaUrlGenerators, _shortStringHelper, _contentTypeBaseServiceProvider, Constants.Conventions.Media.File, fileName, fileStream);
            return;
        }

        mediaFile.SetValue(_mediaFileManager, _mediaUrlGenerators, _shortStringHelper, _contentTypeBaseServiceProvider, Constants.Conventions.Media.File, fileName, fileStream, cultures[0]);

        // the file stream can only be read once, so the other cultures get a copy of the stored file
        if (mediaFile.GetValue<string>(Constants.Conventions.Media.File, cultures[0]) is not { } storedUrl)
        {
            return;
        }

        var storedPath = _mediaFileManager.FileSystem.GetRelativePath(storedUrl);
        foreach (var culture in cultures.Skip(1))
        {
            var copyPath = _mediaFileManager.CopyFile(mediaFile, filePropertyType, storedPath, culture, segment: null);
            if (copyPath is not null)
            {
                mediaFile.SetValue(Constants.Conventions.Media.File, _mediaFileManager.FileSystem.GetUrl(copyPath), culture);
            }
        }
    }
}
