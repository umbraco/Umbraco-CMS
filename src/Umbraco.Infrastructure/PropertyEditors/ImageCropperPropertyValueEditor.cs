// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.PropertyEditors;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
///     The value editor for the image cropper property editor.
/// </summary>
/// <remarks>
///     As this class is loaded into <see cref="ValueEditorCache"/> which can be cleared, it needs
///     to be disposable in order to properly clean up resources such as
///     the settings change subscription and avoid a memory leak.
/// </remarks>
internal sealed class ImageCropperPropertyValueEditor : DataValueEditor, IDisposable
{
    private readonly IDataTypeConfigurationCache _dataTypeConfigurationCache;
    private readonly IFileStreamSecurityValidator _fileStreamSecurityValidator;
    private readonly ILogger<ImageCropperPropertyValueEditor> _logger;
    private readonly MediaFileManager _mediaFileManager;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly ITemporaryFileService _temporaryFileService;
    private readonly IScopeProvider _scopeProvider;

    private ContentSettings _contentSettings;
    private readonly IDisposable? _contentSettingsChangeSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageCropperPropertyValueEditor"/> class.
    /// </summary>
    /// <param name="attribute">The attribute that defines metadata for the data editor.</param>
    /// <param name="logger">The logger used for logging events and errors related to the image cropper property editor.</param>
    /// <param name="mediaFileSystem">The media file manager used to access and manage media files.</param>
    /// <param name="shortStringHelper">The helper used for generating and manipulating short strings.</param>
    /// <param name="contentSettings">The monitor providing access to content settings options.</param>
    /// <param name="jsonSerializer">The serializer used for serializing and deserializing JSON data.</param>
    /// <param name="ioHelper">The helper for IO operations, such as file and path handling.</param>
    /// <param name="temporaryFileService">The service for managing temporary files.</param>
    /// <param name="scopeProvider">The provider for managing database transaction scopes.</param>
    /// <param name="fileStreamSecurityValidator">The validator for ensuring file stream security.</param>
    /// <param name="dataTypeConfigurationCache">The cache for storing and retrieving data type configuration values.</param>
    public ImageCropperPropertyValueEditor(
        DataEditorAttribute attribute,
        ILogger<ImageCropperPropertyValueEditor> logger,
        MediaFileManager mediaFileSystem,
        IShortStringHelper shortStringHelper,
        IOptionsMonitor<ContentSettings> contentSettings,
        IJsonSerializer jsonSerializer,
        IIOHelper ioHelper,
        ITemporaryFileService temporaryFileService,
        IScopeProvider scopeProvider,
        IFileStreamSecurityValidator fileStreamSecurityValidator,
        IDataTypeConfigurationCache dataTypeConfigurationCache)
        : base(shortStringHelper, jsonSerializer, ioHelper, attribute)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediaFileManager = mediaFileSystem ?? throw new ArgumentNullException(nameof(mediaFileSystem));
        _jsonSerializer = jsonSerializer;
        _temporaryFileService = temporaryFileService;
        _scopeProvider = scopeProvider;
        _fileStreamSecurityValidator = fileStreamSecurityValidator;
        _dataTypeConfigurationCache = dataTypeConfigurationCache;

        _contentSettings = contentSettings.CurrentValue;
        _contentSettingsChangeSubscription = contentSettings.OnChange(x => _contentSettings = x);

        Validators.Add(new TemporaryFileUploadValidator(() => _contentSettings, TryParseTemporaryFileKey, TryGetTemporaryFile));
    }

    /// <summary>
    ///     This is called to merge in the prevalue crops with the value that is saved - similar to the property value
    ///     converter for the front-end
    /// </summary>
    public override object? ToEditor(IProperty property, string? culture = null, string? segment = null)
    {
        var val = property.GetValue(culture, segment);
        if (val == null)
        {
            return null;
        }

        ImageCropperValue? value;
        try
        {
            value = _jsonSerializer.Deserialize<ImageCropperValue>(val.ToString()!);
        }
        catch
        {
            value = new ImageCropperValue { Src = val.ToString() };
        }

        ImageCropperConfiguration? configuration = _dataTypeConfigurationCache.GetConfigurationAs<ImageCropperConfiguration>(property.PropertyType.DataTypeKey);
        if (configuration is not null)
        {
            value?.ApplyConfiguration(configuration);
        }

        return value;
    }

    /// <summary>
    ///     Converts the value received from the editor into the value can be stored in the database.
    /// </summary>
    /// <param name="editorValue">The value received from the editor.</param>
    /// <param name="currentValue">The current value of the property</param>
    /// <returns>The converted value.</returns>
    /// <remarks>
    ///     <para>The <paramref name="currentValue" /> is used to re-use the folder, if possible.</para>
    ///     <para>
    ///         editorValue.Value is used to figure out editorFile and, if it has been cleared, remove the old file.
    ///         If editorValue.Value deserializes as <see cref="ImageCropperValue"/> and the <see cref="TemporaryFileUploadValueBase.Src"/>
    ///         value is a GUID, it is assumed to contain a temporary file key, and we will attempt to replace the currently
    ///         selected file with the corresponding temporary file.
    ///     </para>
    /// </remarks>
    public override object? FromEditor(ContentPropertyData editorValue, object? currentValue)
    {
        // Get the current path
        string? currentSource = null;
        var currentPath = string.Empty;
        try
        {
            if (currentValue is string currentStringValue)
            {
                ImageCropperValue? currentImageCropperValue = _jsonSerializer.Deserialize<ImageCropperValue>(currentStringValue);
                currentSource = currentImageCropperValue?.Src;
                currentPath = currentSource;
            }
        }
        catch (Exception ex)
        {
            // For some reason the value is invalid so continue as if there was no value there
            _logger.LogWarning(ex, "Could not parse current db value to an ImageCropperValue object.");
        }

        if (string.IsNullOrWhiteSpace(currentPath) == false)
        {
            currentPath = _mediaFileManager.FileSystem.GetRelativePath(currentPath);
        }

        ImageCropperValue? editorImageCropperValue = ParseImageCropperValue(editorValue.Value);

        // ensure we have the required guids
        Guid contentKey = editorValue.ContentKey;
        if (contentKey == Guid.Empty)
        {
            throw new Exception("Invalid content key.");
        }

        Guid propertyTypeKey = editorValue.PropertyTypeKey;
        if (propertyTypeKey == Guid.Empty)
        {
            throw new Exception("Invalid property type key.");
        }

        using IScope scope = _scopeProvider.CreateScope();

        TemporaryFileModel? file = null;
        Guid? temporaryFileKey = editorImageCropperValue?.TemporaryFileId;
        if (temporaryFileKey.HasValue)
        {
            file = TryGetTemporaryFile(temporaryFileKey.Value);
            if (file is not null)
            {
                _temporaryFileService.EnlistDeleteIfScopeCompletes(temporaryFileKey.Value, _scopeProvider);
            }
        }

        if (file == null) // not uploading a file
        {
            // if editorFile is empty then either there was nothing to begin with,
            // or it has been cleared and we need to remove the file - else the
            // value is unchanged.
            if (string.IsNullOrWhiteSpace(editorImageCropperValue?.Src) && string.IsNullOrWhiteSpace(currentPath) is false)
            {
                DeleteFileIfOwned(currentPath, contentKey, propertyTypeKey);
                scope.Complete();
                return null; // clear
            }

            if (editorImageCropperValue is null)
            {
                // nothing to begin with and nothing supplied => store null, not the serialized JSON text "null"
                scope.Complete();
                return null;
            }

            if (temporaryFileKey.HasValue)
            {
                // a plausible tempFile value was supplied, but could not be converted to an actual file => clear the src
                editorImageCropperValue.Src = null;
            }
            else if (string.IsNullOrWhiteSpace(editorImageCropperValue?.Src) is false
                     && FileUploadSource.IsAcceptable(editorImageCropperValue.Src, currentSource) is false)
            {
                _logger.LogWarning(
                    "Refused to store the file source '{Source}' while editing content {ContentKey}: it is not a valid file location. The current file source is retained.",
                    editorImageCropperValue.Src,
                    contentKey);
                editorImageCropperValue.Src = currentSource;
            }

            scope.Complete();
            return _jsonSerializer.Serialize(editorImageCropperValue); // unchanged
        }

        // process the file
        var filepath = editorImageCropperValue == null ? null : ProcessFile(file, contentKey, propertyTypeKey);

        // remove current file if replaced
        if (currentPath != filepath && string.IsNullOrWhiteSpace(currentPath) == false)
        {
            DeleteFileIfOwned(currentPath, contentKey, propertyTypeKey);
        }

        scope.Complete();

        // update json and return
        if (editorImageCropperValue == null)
        {
            return null;
        }

        editorImageCropperValue.Src = filepath is null ? string.Empty : _mediaFileManager.FileSystem.GetUrl(filepath);
        editorImageCropperValue.TemporaryFileId = null;
        return _jsonSerializer.Serialize(editorImageCropperValue);
    }

    /// <summary>
    /// Converts the database value of an image cropper property to its string representation, handling both JSON and non-JSON formats.
    /// </summary>
    /// <param name="propertyType">The property type metadata, used to retrieve crop configuration if needed.</param>
    /// <param name="value">The value to convert, which may be a JSON string or a simple source path.</param>
    /// <returns>
    /// A string representation of the database value. If the value is already a JSON structure, it is returned as-is; otherwise, it is serialized into a JSON object containing the source and crop information.
    /// </returns>
    public override string ConvertDbToString(IPropertyType propertyType, object? value)
    {
        if (value == null || string.IsNullOrEmpty(value.ToString()))
        {
            return string.Empty;
        }

        // if we don't have a json structure, we will get it from the property type
        var val = value.ToString();
        if (val?.DetectIsJson() ?? false)
        {
            return val;
        }

        // more magic here ;-(
        ImageCropperConfiguration? configuration = _dataTypeConfigurationCache.GetConfigurationAs<ImageCropperConfiguration>(propertyType.DataTypeKey);
        ImageCropperConfiguration.Crop[] crops = configuration?.Crops ?? Array.Empty<ImageCropperConfiguration.Crop>();

        return _jsonSerializer.Serialize(new { src = val, crops });
    }

    private ImageCropperValue? ParseImageCropperValue(object? editorValue)
    {
        // Earlier versions could persist an empty value as the JSON text "null" (#24335). Treat it as no value, otherwise
        // validating such a stored value (e.g. on publish) throws until the property is saved again.
        if (editorValue is null || (editorValue is string stringValue && stringValue.Trim() == "null"))
        {
            return null;
        }

        return _jsonSerializer.TryDeserialize(editorValue, out ImageCropperValue? imageCropperValue)
            ? imageCropperValue
            : throw new ArgumentException($"Could not parse editor value to a {nameof(ImageCropperValue)} object.");
    }

    private void DeleteFileIfOwned(string path, Guid contentKey, Guid propertyTypeKey)
    {
        if (_mediaFileManager.IsFileOwnedBy(path, contentKey, propertyTypeKey) is false)
        {
            // The stored path does not resolve to one this content and property type could own, so it references
            // another item's file. Refuse to delete it - the value may have been tampered with to target a file
            // the editing user is not authorized to remove.
            _logger.LogWarning(
                "Refused to delete media file at path '{Path}' while editing content {ContentKey}: the path does not belong to property type {PropertyTypeKey}.",
                path,
                contentKey,
                propertyTypeKey);
            return;
        }

        _mediaFileManager.FileSystem.DeleteFile(path);
    }

    private Guid? TryParseTemporaryFileKey(object? editorValue)
        => ParseImageCropperValue(editorValue)?.TemporaryFileId;

    private TemporaryFileModel? TryGetTemporaryFile(Guid temporaryFileKey)
        => _temporaryFileService.GetAsync(temporaryFileKey).GetAwaiter().GetResult();

    private string? ProcessFile(TemporaryFileModel file, Guid contentKey, Guid propertyTypeKey)
    {
        // process the file
        // no file, invalid file, reject change
        // this check is somewhat redundant as the file validity has already been checked by TemporaryFileUploadValidator,
        // but we'll retain it here as a last measure in case someone accidentally breaks the validator
        var extension = Path.GetExtension(file.FileName).TrimStart('.');
        if (_contentSettings.IsFileAllowedForUpload(extension) is false)
        {
            return null;
        }

        // get the filepath
        // in case we are using the old path scheme, try to re-use numbers (bah...)
        var filepath = _mediaFileManager.GetMediaPath(file.FileName, contentKey, propertyTypeKey); // fs-relative path

        using (Stream filestream = file.OpenReadStream())
        {
            if (_fileStreamSecurityValidator.IsConsideredSafe(filestream) == false)
            {
                return null;
            }

            // TODO: Here it would make sense to do the auto-fill properties stuff but the API doesn't allow us to do that right
            // since we'd need to be able to return values for other properties from these methods
            _mediaFileManager.FileSystem.AddFile(filepath, filestream, true); // must overwrite!
        }

        return filepath;
    }

    /// <summary>
    /// Releases resources used by the <see cref="ImageCropperPropertyValueEditor"/>, including unsubscribing from content settings changes.
    /// Call this method when the editor is no longer needed.
    /// </summary>
    public void Dispose() => _contentSettingsChangeSubscription?.Dispose();
}
