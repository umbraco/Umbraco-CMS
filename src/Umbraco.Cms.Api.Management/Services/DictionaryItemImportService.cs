using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Api.Management.Services.OperationStatus;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using IScopeProvider = Umbraco.Cms.Infrastructure.Scoping.IScopeProvider;

namespace Umbraco.Cms.Api.Management.Services;

internal sealed class DictionaryItemImportService : IDictionaryItemImportService
{
    private const string DictionaryFolderElementName = "DictionaryFolder";

    private readonly IDictionaryItemService _dictionaryItemService;
    private readonly IDictionaryItemContainerService _dictionaryItemContainerService;
    private readonly IPackageDataInstallation _packageDataInstallation;
    private readonly ILogger<DictionaryItemImportService> _logger;
    private readonly ITemporaryFileService _temporaryFileService;
    private readonly IUserService _userService;
    private readonly IScopeProvider _scopeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Api.Management.Services.DictionaryItemImportService"/> class,
    /// which is responsible for importing dictionary items into the Umbraco CMS.
    /// </summary>
    /// <param name="dictionaryItemService">Service for managing dictionary items.</param>
    /// <param name="dictionaryItemContainerService">Service for managing dictionary item folders.</param>
    /// <param name="packageDataInstallation">Service for handling package data installation.</param>
    /// <param name="logger">The logger used for logging import operations.</param>
    /// <param name="temporaryFileService">Service for handling temporary files during import.</param>
    /// <param name="userService">Service for managing user information and permissions.</param>
    /// <param name="scopeProvider">Provider for managing database transaction scopes.</param>
    public DictionaryItemImportService(
        IDictionaryItemService dictionaryItemService,
        IDictionaryItemContainerService dictionaryItemContainerService,
        IPackageDataInstallation packageDataInstallation,
        ILogger<DictionaryItemImportService> logger,
        ITemporaryFileService temporaryFileService,
        IUserService userService,
        IScopeProvider scopeProvider)
    {
        _dictionaryItemService = dictionaryItemService;
        _dictionaryItemContainerService = dictionaryItemContainerService;
        _packageDataInstallation = packageDataInstallation;
        _logger = logger;
        _temporaryFileService = temporaryFileService;
        _userService = userService;
        _scopeProvider = scopeProvider;
    }

    /// <inheritdoc />
    public async Task<Attempt<IDictionaryItem?, DictionaryImportOperationStatus>> ImportDictionaryItemFromUdtFileAsync(Guid fileKey, Guid? parentKey, Guid userKey)
    {
        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await ImportAsync(fileKey, parentKey, userKey, allowFolders: false);
        return result.Success
            ? Attempt.SucceedWithStatus(result.Status, result.Result as IDictionaryItem)
            : Attempt.FailWithStatus<IDictionaryItem?, DictionaryImportOperationStatus>(result.Status, null);
    }

    /// <inheritdoc />
    public Task<Attempt<ITreeEntity?, DictionaryImportOperationStatus>> ImportFromUdtFileAsync(Guid temporaryFileKey, Guid? parentKey, Guid userKey)
        => ImportAsync(temporaryFileKey, parentKey, userKey, allowFolders: true);

    private async Task<Attempt<ITreeEntity?, DictionaryImportOperationStatus>> ImportAsync(Guid fileKey, Guid? parentKey, Guid userKey, bool allowFolders)
    {
        await using var scope = _scopeProvider.CreateScope();
        _temporaryFileService.EnlistDeleteIfScopeCompletes(fileKey, _scopeProvider);

        TemporaryFileModel? temporaryFile = await _temporaryFileService.GetAsync(fileKey);

        if (temporaryFile is null)
        {
            return Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.TemporaryFileNotFound, null);
        }

        if (".udt".InvariantEquals(Path.GetExtension(temporaryFile.FileName)) == false)
        {
            return Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.InvalidFileType, null);
        }

        var parentIsFolder = false;
        if (parentKey.HasValue)
        {
            parentIsFolder = await _dictionaryItemContainerService.GetAsync(parentKey.Value) is not null;
            if (parentIsFolder is false && await _dictionaryItemService.GetAsync(parentKey.Value) is null)
            {
                return Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.ParentNotFound, null);
            }
        }

        // load the UDT file from disk
        (XDocument Document, DictionaryImportOperationStatus Status) loadResult = await LoadUdtFileAsync(temporaryFile);
        if (loadResult.Status != DictionaryImportOperationStatus.Success)
        {
            return Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(loadResult.Status, null);
        }

        XElement root = loadResult.Document.Root!;
        var isFolder = root.Name.LocalName == DictionaryFolderElementName;
        if (isFolder && allowFolders is false)
        {
            return Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.InvalidFileContent, null);
        }

        // folders can only be placed at the root or in another folder
        if (isFolder && parentKey.HasValue && parentIsFolder is false)
        {
            return Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.InvalidParent, null);
        }

        (ITreeEntity? Entity, DictionaryImportOperationStatus Status) importResult = await ImportUdtFile(root, isFolder, userKey, parentKey, temporaryFile);

        scope.Complete();

        return importResult.Status == DictionaryImportOperationStatus.Success
            ? Attempt.SucceedWithStatus(DictionaryImportOperationStatus.Success, importResult.Entity)
            : Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(importResult.Status, null);
    }

    private async Task<(XDocument Document, DictionaryImportOperationStatus Status)> LoadUdtFileAsync(TemporaryFileModel temporaryFileModel)
    {
        try
        {
            await using var dataStream = temporaryFileModel.OpenReadStream();
            XDocument document = await XDocument.LoadAsync(dataStream, LoadOptions.None, CancellationToken.None);

            return document.Root != null
                ? (document, DictionaryImportOperationStatus.Success)
                : (document, DictionaryImportOperationStatus.InvalidFileContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading UDT file: {FileName}", temporaryFileModel.FileName);
            return (new XDocument(), DictionaryImportOperationStatus.InvalidFileContent);
        }
    }

    private async Task<(ITreeEntity? Entity, DictionaryImportOperationStatus Status)> ImportUdtFile(XElement root, bool isFolder, Guid userKey, Guid? parentKey, TemporaryFileModel temporaryFileModel)
    {
        try
        {
            var currentUserId = (await _userService.GetRequiredUserAsync(userKey)).Id;
            ITreeEntity? imported = isFolder
                ? _packageDataInstallation.ImportDictionaryFolder(root, currentUserId, parentKey)
                : _packageDataInstallation.ImportDictionaryItem(root, currentUserId, parentKey).FirstOrDefault();
            return imported != null
                ? (imported, DictionaryImportOperationStatus.Success)
                : (null, DictionaryImportOperationStatus.InvalidFileContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing UDT file: {FileName}", temporaryFileModel.FileName);
            return (null, DictionaryImportOperationStatus.InvalidFileContent);
        }
    }
}
