using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Implements the <see cref="IMediaEditingService"/> for creating, updating, deleting,
///     and managing <see cref="IMedia"/> items through the editing API.
/// </summary>
internal sealed class MediaEditingService
    : ContentEditingServiceWithSortingBase<IMedia, IMediaType, IMediaService, IMediaTypeService>, IMediaEditingService
{
    private readonly ILogger<ContentEditingServiceBase<IMedia, IMediaType, IMediaService, IMediaTypeService>> _logger;
    private readonly ILanguageService _languageService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MediaEditingService"/> class.
    /// </summary>
    /// <param name="contentService">The <see cref="IMediaService"/> for media operations.</param>
    /// <param name="contentTypeService">The <see cref="IMediaTypeService"/> for media type operations.</param>
    /// <param name="propertyEditorCollection">The collection of property editors.</param>
    /// <param name="dataTypeService">The <see cref="IDataTypeService"/> for data type operations.</param>
    /// <param name="logger">The logger for this service.</param>
    /// <param name="scopeProvider">The <see cref="ICoreScopeProvider"/> for database scope management.</param>
    /// <param name="userIdKeyResolver">The <see cref="IUserIdKeyResolver"/> for resolving user IDs.</param>
    /// <param name="treeEntitySortingService">The <see cref="ITreeEntitySortingService"/> for sorting operations.</param>
    /// <param name="mediaValidationService">The <see cref="IMediaValidationService"/> for media validation.</param>
    /// <param name="optionsMonitor">The options monitor for <see cref="ContentSettings"/>.</param>
    /// <param name="relationService">The <see cref="IRelationService"/> for relation operations.</param>
    /// <param name="contentTypeFilters">The collection of content type filters.</param>
    public MediaEditingService(
        IMediaService contentService,
        IMediaTypeService contentTypeService,
        PropertyEditorCollection propertyEditorCollection,
        IDataTypeService dataTypeService,
        ILogger<ContentEditingServiceBase<IMedia, IMediaType, IMediaService, IMediaTypeService>> logger,
        ICoreScopeProvider scopeProvider,
        IUserIdKeyResolver userIdKeyResolver,
        ITreeEntitySortingService treeEntitySortingService,
        IMediaValidationService mediaValidationService,
        IOptionsMonitor<ContentSettings> optionsMonitor,
        IRelationService relationService,
        ContentTypeFilterCollection contentTypeFilters,
        ILanguageService languageService,
        IUserService userService)
        : base(
            contentService,
            contentTypeService,
            propertyEditorCollection,
            dataTypeService,
            logger,
            scopeProvider,
            userIdKeyResolver,
            mediaValidationService,
            treeEntitySortingService,
            optionsMonitor,
            relationService,
            contentTypeFilters,
            languageService,
            userService)
    {
        _logger = logger;
        _languageService = languageService;
    }

    /// <inheritdoc/>
    protected override string? RelateParentOnDeleteAlias => Constants.Conventions.RelationTypes.RelateParentMediaFolderOnDeleteAlias;

    /// <inheritdoc />
    public override Task<IMedia?> GetAsync(Guid key)
    {
        IMedia? media = ContentService.GetById(key);
        return Task.FromResult(media);
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateUpdateAsync(Guid key, MediaUpdateModel updateModel)
    {
        IMedia? media = ContentService.GetById(key);
        if (media is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, new ContentValidationResult());
        }

        if (await ValidateCulturesAsync(updateModel) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new ContentValidationResult());
        }

        IMediaType? mediaType = await ContentTypeService.GetAsync(media.ContentType.Key);
        return mediaType is not null
            ? await ValidatePropertiesAsync(updateModel, mediaType.Key, GetSavedCultures(updateModel, mediaType))
            : Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new ContentValidationResult());
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateCreateAsync(MediaCreateModel createModel)
    {
        ContentEditingOperationStatus creationAllowedStatus = await ValidateCreationAllowedAsync(createModel);
        if (creationAllowedStatus != ContentEditingOperationStatus.Success)
        {
            return Attempt.FailWithStatus(creationAllowedStatus, new ContentValidationResult());
        }

        if (await ValidateCulturesAsync(createModel) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new ContentValidationResult());
        }

        IMediaType? mediaType = await ContentTypeService.GetAsync(createModel.ContentTypeKey);
        return mediaType is not null
            ? await ValidatePropertiesAsync(createModel, createModel.ContentTypeKey, GetSavedCultures(createModel, mediaType))
            : Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new ContentValidationResult());
    }

    /// <inheritdoc />
    public async Task<Attempt<MediaCreateResult, ContentEditingOperationStatus>> CreateAsync(MediaCreateModel createModel, Guid userKey)
    {
        // A single scope around mapping and saving keeps an uploaded temporary file until the save completes, so the same
        // file can be stored for several cultures of the media. The write lock is taken before anything is read, because
        // a read lock held by the scope would deadlock concurrent saves when the save takes the write lock.
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MediaTree);
        Attempt<MediaCreateResult, ContentEditingOperationStatus> result = await CreateInScopeAsync(createModel, userKey);
        if (result.Success is false)
        {
            return result;
        }

        // A nested scope that wasn't completed, for example in a property value editor, rolls back the whole save.
        if (scope.Complete() is false)
        {
            _logger.LogError("The media {MediaKey} was not saved, because an operation within the save did not complete its scope.", result.Result.Content?.Key);
            return Attempt.FailWithStatus(ContentEditingOperationStatus.Unknown, new MediaCreateResult());
        }

        return result;
    }

    private async Task<Attempt<MediaCreateResult, ContentEditingOperationStatus>> CreateInScopeAsync(MediaCreateModel createModel, Guid userKey)
    {
        if (await ValidateCulturesAsync(createModel) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new MediaCreateResult());
        }

        IMediaType? mediaType = await ContentTypeService.GetAsync(createModel.ContentTypeKey);
        if (mediaType is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new MediaCreateResult());
        }

        PropertyValueEditScope editScope = await GetPropertyValueEditScopeAsync(mediaType, GetSavedCultures(createModel, mediaType), userKey);

        Attempt<MediaCreateResult, ContentEditingOperationStatus> result = await MapCreate<MediaCreateResult>(createModel, editScope);
        if (result.Success == false)
        {
            return result;
        }

        // the create mapping might succeed, but this doesn't mean the model is valid at property level.
        // we'll return the actual property validation status if the entire operation succeeds.
        ContentEditingOperationStatus validationStatus = result.Status;
        ContentValidationResult validationResult = result.Result.ValidationResult;

        // If we have property validation errors, don't allow saving, as media only supports "published" status.
        if (result.Status == ContentEditingOperationStatus.PropertyValidationError)
        {
            return Attempt.FailWithStatus(validationStatus, new MediaCreateResult { ValidationResult = validationResult });
        }

        IMedia media = await EnsureOnlyAllowedFieldsAreUpdatedWithoutPublishing(result.Result.Content!, userKey);

        if (await HasAllMandatoryCulturesAsync(media, userKey) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.MandatoryCultureMissing, new MediaCreateResult { Content = media });
        }

        var currentUserId = await GetUserIdAsync(userKey);
        ContentEditingOperationStatus operationStatus = Save(media, currentUserId);
        return operationStatus == ContentEditingOperationStatus.Success
            ? Attempt.SucceedWithStatus(validationStatus, new MediaCreateResult { Content = media })
            : Attempt.FailWithStatus(operationStatus, new MediaCreateResult { Content = media });
    }

    /// <inheritdoc />
    public async Task<Attempt<MediaUpdateResult, ContentEditingOperationStatus>> UpdateAsync(Guid key, MediaUpdateModel updateModel, Guid userKey)
    {
        // A single scope around mapping and saving keeps an uploaded temporary file until the save completes, so the same
        // file can be stored for several cultures of the media. The write lock is taken before anything is read, because
        // a read lock held by the scope would deadlock concurrent saves when the save takes the write lock.
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MediaTree);
        Attempt<MediaUpdateResult, ContentEditingOperationStatus> result = await UpdateInScopeAsync(key, updateModel, userKey);
        if (result.Success is false)
        {
            return result;
        }

        // A nested scope that wasn't completed, for example in a property value editor, rolls back the whole save.
        if (scope.Complete() is false)
        {
            _logger.LogError("The media {MediaKey} was not saved, because an operation within the save did not complete its scope.", result.Result.Content?.Key);
            return Attempt.FailWithStatus(ContentEditingOperationStatus.Unknown, new MediaUpdateResult());
        }

        return result;
    }

    private async Task<Attempt<MediaUpdateResult, ContentEditingOperationStatus>> UpdateInScopeAsync(Guid key, MediaUpdateModel updateModel, Guid userKey)
    {
        IMedia? media = ContentService.GetById(key);
        if (media is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, new MediaUpdateResult());
        }

        if (await ValidateCulturesAsync(updateModel) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new MediaUpdateResult { Content = media });
        }

        IMediaType? mediaType = await ContentTypeService.GetAsync(media.ContentType.Key);
        if (mediaType is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new MediaUpdateResult { Content = media });
        }

        PropertyValueEditScope editScope = await GetPropertyValueEditScopeAsync(mediaType, GetSavedCultures(updateModel, mediaType), userKey);

        Attempt<MediaUpdateResult, ContentEditingOperationStatus> result = await MapUpdate<MediaUpdateResult>(media, updateModel, editScope);
        if (result.Success == false)
        {
            return result;
        }

        // the update mapping might succeed, but this doesn't mean the model is valid at property level.
        // we'll return the actual property validation status if the entire operation succeeds.
        ContentEditingOperationStatus validationStatus = result.Status;
        ContentValidationResult validationResult = result.Result.ValidationResult;

        media = await EnsureOnlyAllowedFieldsAreUpdatedWithoutPublishing(media, userKey);

        if (await HasAllMandatoryCulturesAsync(media, userKey) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.MandatoryCultureMissing, new MediaUpdateResult { Content = media });
        }

        var currentUserId = await GetUserIdAsync(userKey);
        ContentEditingOperationStatus operationStatus = Save(media, currentUserId);
        return operationStatus == ContentEditingOperationStatus.Success
            ? Attempt.SucceedWithStatus(validationStatus, new MediaUpdateResult { Content = media, ValidationResult = validationResult })
            : Attempt.FailWithStatus(operationStatus, new MediaUpdateResult { Content = media });
    }

    /// <inheritdoc />
    public async Task<Attempt<IMedia?, ContentEditingOperationStatus>> MoveToRecycleBinAsync(Guid key, Guid userKey)
        => await HandleMoveToRecycleBinAsync(key, userKey);

    /// <inheritdoc />
    public async Task<Attempt<IMedia?, ContentEditingOperationStatus>> DeleteAsync(Guid key, Guid userKey)
        => await HandleDeleteAsync(key, userKey,false);

    /// <inheritdoc />
    public async Task<Attempt<IMedia?, ContentEditingOperationStatus>> DeleteFromRecycleBinAsync(Guid key, Guid userKey)
        => await HandleDeleteAsync(key, userKey, true);

    /// <inheritdoc />
    public async Task<Attempt<IMedia?, ContentEditingOperationStatus>> MoveAsync(Guid key, Guid? parentKey, Guid userKey)
        => await HandleMoveAsync(key, parentKey, userKey);

    /// <inheritdoc />
    public async Task<Attempt<IMedia?, ContentEditingOperationStatus>> RestoreAsync(Guid key, Guid? parentKey, Guid userKey, bool includeDescendants)
        => await HandleMoveAsync(key, parentKey, userKey, true, includeDescendants);

    /// <inheritdoc />
    public async Task<ContentEditingOperationStatus> SortAsync(Guid? parentKey, IEnumerable<SortingModel> sortingModels, Guid userKey)
        => await HandleSortAsync(parentKey, sortingModels, userKey);

    /// <inheritdoc />
    public async Task<ContentEditingOperationStatus> SortByFieldAsync(Guid? parentKey, ContentSortField field, Direction direction, string? culture, Guid userKey)
        => await HandleSortByFieldAsync(parentKey, field, direction, culture, userKey);


    /// <summary>
    ///     Gets the cultures a culture variant media editing model saves, or <c>null</c> for invariant media.
    /// </summary>
    /// <remarks>
    ///     Media has no publishing, so saving culture variant media validates the cultures being saved, as publishing does
    ///     for documents. Other cultures aren't required to be valid, or even to exist.
    /// </remarks>
    private static string[]? GetSavedCultures(ContentEditingModelBase contentEditingModelBase, IMediaType mediaType)
        => mediaType.VariesByCulture()
            ? contentEditingModelBase.Variants
                .Where(variant => variant.Name.IsNullOrWhiteSpace() is false)
                .Select(variant => variant.Culture)
                .WhereNotNull()
                .ToArray()
            : null;

    /// <inheritdoc />
    protected override IMedia New(string name, int parentId, IMediaType mediaType)
        => new Models.Media(name, parentId, mediaType);

    /// <inheritdoc />
    protected override OperationResult? Move(IMedia media, int newParentId, bool includeDescendants, int userId)
        => ContentService.Move(media, newParentId, includeDescendants, userId).Result;

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">Copy is not supported for media items.</exception>
    protected override Task<IMedia?> CopyAsync(IMedia media, int newParentId, bool relateToOriginal, bool includeDescendants, Guid userKey)
        => throw new NotSupportedException("Copy is not supported for media");

    /// <inheritdoc />
    protected override OperationResult? MoveToRecycleBin(IMedia media, int userId)
        => ContentService.MoveToRecycleBin(media, userId).Result;

    /// <inheritdoc />
    protected override OperationResult? Delete(IMedia media, int userId)
        => ContentService.Delete(media, userId).Result;

    /// <inheritdoc />
    protected override IEnumerable<IMedia> GetPagedChildren(int parentId, int pageIndex, int pageSize, Ordering? ordering, out long total)
        => ContentService.GetPagedChildren(parentId, pageIndex, pageSize, out total, filter: null, ordering: ordering);

    /// <inheritdoc />
    protected override ContentEditingOperationStatus Sort(IEnumerable<IMedia> items, int userId)
    {
        bool result = ContentService.Sort(items, userId);
        return result
            ? ContentEditingOperationStatus.Success
            : ContentEditingOperationStatus.CancelledByNotification;
    }

    /// <inheritdoc />
    protected override ContentEditingOperationStatus SortChildrenInBulk(int parentId, IReadOnlyList<int> orderedChildIds, int userId)
    {
        OperationResult result = ContentService.SortChildren(parentId, orderedChildIds, userId);
        return OperationResultToOperationStatus(result);
    }

    /// <summary>
    ///     Determines whether culture variant media has a variant for every mandatory language the user is allowed to edit.
    /// </summary>
    /// <remarks>
    ///     Media has no publishing, so the requirement that applies to publishing documents applies when saving media. A
    ///     user can't add a variant in a language they aren't allowed to edit, so those languages aren't required.
    /// </remarks>
    private async Task<bool> HasAllMandatoryCulturesAsync(IMedia media, Guid userKey)
    {
        if (media.ContentType.VariesByCulture() is false)
        {
            return true;
        }

        var allowedCultures = new HashSet<string>(await GetAllowedCulturesForEditingUserAsync(userKey), StringComparer.OrdinalIgnoreCase);
        IEnumerable<ILanguage> languages = await _languageService.GetAllAsync();
        return languages
            .Where(language => language.IsMandatory && allowedCultures.Contains(language.IsoCode))
            .All(language => media.IsCultureAvailable(language.IsoCode));
    }

    /// <summary>
    ///     Saves a media item to the repository.
    /// </summary>
    /// <param name="media">The <see cref="IMedia"/> item to save.</param>
    /// <param name="userId">The identifier of the user performing the save operation.</param>
    /// <returns>A <see cref="ContentEditingOperationStatus"/> indicating the outcome of the save operation.</returns>
    private ContentEditingOperationStatus Save(IMedia media, int userId)
    {
        try
        {
            Attempt<OperationResult?> saveResult = ContentService.Save(media, userId);
            return saveResult.Result?.Result switch
            {
                // these are the only result states currently expected from Save
                OperationResultType.Success => ContentEditingOperationStatus.Success,
                OperationResultType.FailedCancelledByEvent => ContentEditingOperationStatus.CancelledByNotification,
                OperationResultType.FailedDuplicateKey => ContentEditingOperationStatus.DuplicateKey,
                OperationResultType.FailedInvalidKey => ContentEditingOperationStatus.InvalidKey,

                // for any other state we'll return "unknown" so we know that we need to amend this
                _ => ContentEditingOperationStatus.Unknown
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Media save operation failed");
            return ContentEditingOperationStatus.Unknown;
        }
    }
}
