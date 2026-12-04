using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Base class for content editing services that provides common functionality for creating, updating,
/// and managing content entities (documents, media, members).
/// </summary>
/// <typeparam name="TContent">The type of content entity.</typeparam>
/// <typeparam name="TContentType">The type of content type.</typeparam>
/// <typeparam name="TContentService">The type of content service.</typeparam>
/// <typeparam name="TContentTypeService">The type of content type service.</typeparam>
internal abstract class ContentEditingServiceBase<TContent, TContentType, TContentService, TContentTypeService>
    where TContent : class, IContentBase
    where TContentType : class, IContentTypeComposition
    where TContentService : IContentServiceBase<TContent>
    where TContentTypeService : IContentTypeBaseService<TContentType>
{
    private readonly PropertyEditorCollection _propertyEditorCollection;
    private readonly IDataTypeService _dataTypeService;
    private readonly ILogger<ContentEditingServiceBase<TContent, TContentType, TContentService, TContentTypeService>> _logger;
    private readonly IUserIdKeyResolver _userIdKeyResolver;
    private readonly IContentValidationServiceBase<TContentType> _validationService;
    private readonly IRelationService _relationService;
    private readonly ContentTypeFilterCollection _contentTypeFilters;
    private readonly ILanguageService _languageService;
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentEditingServiceBase{TContent, TContentType, TContentService, TContentTypeService}"/> class.
    /// </summary>
    /// <param name="contentService">The content service.</param>
    /// <param name="contentTypeService">The content type service.</param>
    /// <param name="propertyEditorCollection">The property editor collection.</param>
    /// <param name="dataTypeService">The data type service.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="scopeProvider">The scope provider.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    /// <param name="validationService">The validation service.</param>
    /// <param name="optionsMonitor">The content settings options monitor.</param>
    /// <param name="relationService">The relation service.</param>
    /// <param name="contentTypeFilters">The content type filter collection.</param>
    protected ContentEditingServiceBase(
        TContentService contentService,
        TContentTypeService contentTypeService,
        PropertyEditorCollection propertyEditorCollection,
        IDataTypeService dataTypeService,
        ILogger<ContentEditingServiceBase<TContent, TContentType, TContentService, TContentTypeService>> logger,
        ICoreScopeProvider scopeProvider,
        IUserIdKeyResolver userIdKeyResolver,
        IContentValidationServiceBase<TContentType> validationService,
        IOptionsMonitor<ContentSettings> optionsMonitor,
        IRelationService relationService,
        ContentTypeFilterCollection contentTypeFilters,
        ILanguageService languageService,
        IUserService userService)
    {
        _propertyEditorCollection = propertyEditorCollection;
        _dataTypeService = dataTypeService;
        _logger = logger;
        _userIdKeyResolver = userIdKeyResolver;
        _validationService = validationService;
        ContentSettings = optionsMonitor.CurrentValue;
        optionsMonitor.OnChange((contentSettings) =>
        {
            ContentSettings = contentSettings;
        });

        _relationService = relationService;
        CoreScopeProvider = scopeProvider;
        ContentService = contentService;
        ContentTypeService = contentTypeService;
        _contentTypeFilters = contentTypeFilters;
        _languageService = languageService;
        _userService = userService;
    }

    public abstract Task<TContent?> GetAsync(Guid key);

    /// <summary>
    /// Creates a new content entity.
    /// </summary>
    /// <param name="name">The name of the content.</param>
    /// <param name="parentId">The parent identifier.</param>
    /// <param name="contentType">The content type.</param>
    /// <returns>A new content entity.</returns>
    protected abstract TContent New(string name, int parentId, TContentType contentType);

    /// <summary>
    /// Moves content to a new parent.
    /// </summary>
    /// <param name="content">The content to move.</param>
    /// <param name="newParentId">The new parent identifier.</param>
    /// <param name="userId">The user performing the operation.</param>
    /// <returns>The operation result.</returns>
    protected OperationResult? Move(TContent content, int newParentId, int userId)
        => Move(content, newParentId, includeDescendants: true, userId);

    /// <summary>
    /// Moves content to a new parent, optionally leaving its descendants behind.
    /// </summary>
    /// <param name="content">The content to move.</param>
    /// <param name="newParentId">The new parent identifier.</param>
    /// <param name="includeDescendants">
    /// Whether to move the descendants along with the content. When restoring content out of the recycle bin this can
    /// be set to <c>false</c> to restore only the content item itself, leaving its descendants in the recycle bin.
    /// </param>
    /// <param name="userId">The user performing the operation.</param>
    /// <returns>The operation result.</returns>
    protected abstract OperationResult? Move(TContent content, int newParentId, bool includeDescendants, int userId);

    /// <summary>
    /// Copies content to a new parent.
    /// </summary>
    /// <param name="content">The content to copy.</param>
    /// <param name="newParentId">The new parent identifier.</param>
    /// <param name="relateToOriginal">Whether to create a relation to the original.</param>
    /// <param name="includeDescendants">Whether to include descendants in the copy.</param>
    /// <param name="userKey">The key of the user performing the operation.</param>
    /// <returns>The copied content, or null if the operation failed.</returns>
    protected abstract Task<TContent?> CopyAsync(TContent content, int newParentId, bool relateToOriginal, bool includeDescendants, Guid userKey);

    /// <summary>
    /// Moves content to the recycle bin.
    /// </summary>
    /// <param name="content">The content to move to recycle bin.</param>
    /// <param name="userId">The user performing the operation.</param>
    /// <returns>The operation result.</returns>
    protected abstract OperationResult? MoveToRecycleBin(TContent content, int userId);

    /// <summary>
    /// Deletes content.
    /// </summary>
    /// <param name="content">The content to delete.</param>
    /// <param name="userId">The user performing the operation.</param>
    /// <returns>The operation result.</returns>
    protected abstract OperationResult? Delete(TContent content, int userId);

    /// <summary>
    /// Gets the current content settings.
    /// </summary>
    protected ContentSettings ContentSettings { get; private set; }

    /// <summary>
    /// Gets the core scope provider.
    /// </summary>
    protected ICoreScopeProvider CoreScopeProvider { get; }

    /// <summary>
    /// Gets the content service.
    /// </summary>
    protected TContentService ContentService { get; }

    /// <summary>
    /// Gets the content type service.
    /// </summary>
    protected TContentTypeService ContentTypeService { get; }

    /// <summary>
    /// Gets the alias used to relate the parent entity when handling content (document or media) delete operations.
    /// </summary>
    protected virtual string? RelateParentOnDeleteAlias => null;

    /// <summary>
    /// Maps a content creation model to a new content entity.
    /// </summary>
    /// <typeparam name="TContentCreateResult">The type of the creation result.</typeparam>
    /// <param name="contentCreationModelBase">The content creation model.</param>
    /// <returns>An attempt containing the creation result and operation status.</returns>
    protected async Task<Attempt<TContentCreateResult, ContentEditingOperationStatus>> MapCreate<TContentCreateResult>(ContentCreationModelBase contentCreationModelBase)
        where TContentCreateResult : ContentCreateResultBase<TContent>, new()
        => await MapCreate<TContentCreateResult>(contentCreationModelBase, PropertyValueEditScope.Unrestricted(null));

    /// <summary>
    /// Maps a content creation model to a new content entity.
    /// </summary>
    /// <typeparam name="TContentCreateResult">The type of the creation result.</typeparam>
    /// <param name="contentCreationModelBase">The content creation model.</param>
    /// <param name="culturesToValidate">The cultures to validate property values in, or <c>null</c> to validate all cultures.</param>
    /// <returns>An attempt containing the creation result and operation status.</returns>
    protected async Task<Attempt<TContentCreateResult, ContentEditingOperationStatus>> MapCreate<TContentCreateResult>(ContentCreationModelBase contentCreationModelBase, IEnumerable<string?>? culturesToValidate)
        where TContentCreateResult : ContentCreateResultBase<TContent>, new()
        => await MapCreate<TContentCreateResult>(contentCreationModelBase, PropertyValueEditScope.Unrestricted(culturesToValidate));

    /// <summary>
    /// Maps the property values a user is allowed to edit from a content creation model to a new content entity.
    /// </summary>
    /// <typeparam name="TContentCreateResult">The type of the creation result.</typeparam>
    /// <param name="contentCreationModelBase">The content creation model.</param>
    /// <param name="editScope">The property values the user is allowed to edit, and the scope to validate them in.</param>
    /// <returns>An attempt containing the creation result and operation status.</returns>
    protected async Task<Attempt<TContentCreateResult, ContentEditingOperationStatus>> MapCreate<TContentCreateResult>(ContentCreationModelBase contentCreationModelBase, PropertyValueEditScope editScope)
        where TContentCreateResult : ContentCreateResultBase<TContent>, new()
    {
        if (HasValidNames(contentCreationModelBase) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidName, new TContentCreateResult());
        }

        TContentType? contentType = TryGetAndValidateContentType(contentCreationModelBase.ContentTypeKey, contentCreationModelBase, out ContentEditingOperationStatus validationOperationStatus);
        if (contentType == null)
        {
            return Attempt.FailWithStatus(validationOperationStatus, new TContentCreateResult());
        }

        // Culture variant content can't be saved without a name in at least one culture. New content has no names yet,
        // so the create model must supply one. Update doesn't need this check: the content already has its culture
        // names, and an update that leaves out the variants keeps them.
        if (contentType.VariesByCulture() && contentCreationModelBase.Variants.Any(v => v.Culture is not null) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch, new TContentCreateResult());
        }

        (int? ParentId, ContentEditingOperationStatus OperationStatus) parent = await TryGetAndValidateParentIdAsync(contentCreationModelBase.ParentKey, contentType);
        if (parent.OperationStatus != ContentEditingOperationStatus.Success)
        {
            return Attempt.FailWithStatus(parent.OperationStatus, new TContentCreateResult());
        }

        // NOTE: property level validation errors must NOT fail the update - it must be possible to save invalid properties.
        //       instead, the error state and validation errors will be communicated in the return value.
        Attempt<ContentValidationResult, ContentEditingOperationStatus> validationResult = await ValidatePropertiesAsync(contentCreationModelBase, contentType, editScope.CulturesToValidate, editScope.ValidateCultureInvariantProperties);

        TContent content = New(string.Empty, parent.ParentId ?? Constants.System.Root, contentType);
        if (contentCreationModelBase.Key.HasValue)
        {
            content.Key = contentCreationModelBase.Key.Value;
        }

        UpdateNames(contentCreationModelBase, content, contentType);
        if (HasName(content, contentType) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidName, new TContentCreateResult());
        }

        await UpdateExistingProperties(contentCreationModelBase, content, contentType, editScope.CanEdit);

        return Attempt.SucceedWithStatus(validationResult.Status, new TContentCreateResult { Content = content, ValidationResult = validationResult.Result });
    }

    /// <summary>
    /// Maps a content editing model to an existing content entity for update.
    /// </summary>
    /// <typeparam name="TContentUpdateResult">The type of the update result.</typeparam>
    /// <param name="content">The existing content entity to update.</param>
    /// <param name="contentEditingModelBase">The content editing model.</param>
    /// <returns>An attempt containing the update result and operation status.</returns>
    protected async Task<Attempt<TContentUpdateResult, ContentEditingOperationStatus>> MapUpdate<TContentUpdateResult>(TContent content, ContentEditingModelBase contentEditingModelBase)
        where TContentUpdateResult : ContentUpdateResultBase<TContent>, new()
        => await MapUpdate<TContentUpdateResult>(content, contentEditingModelBase, PropertyValueEditScope.Unrestricted(null));

    /// <summary>
    /// Maps a content editing model to an existing content entity for update.
    /// </summary>
    /// <typeparam name="TContentUpdateResult">The type of the update result.</typeparam>
    /// <param name="content">The existing content entity to update.</param>
    /// <param name="contentEditingModelBase">The content editing model.</param>
    /// <param name="culturesToValidate">The cultures to validate property values in, or <c>null</c> to validate all cultures.</param>
    /// <returns>An attempt containing the update result and operation status.</returns>
    protected async Task<Attempt<TContentUpdateResult, ContentEditingOperationStatus>> MapUpdate<TContentUpdateResult>(TContent content, ContentEditingModelBase contentEditingModelBase, IEnumerable<string?>? culturesToValidate)
        where TContentUpdateResult : ContentUpdateResultBase<TContent>, new()
        => await MapUpdate<TContentUpdateResult>(content, contentEditingModelBase, PropertyValueEditScope.Unrestricted(culturesToValidate));

    /// <summary>
    /// Maps the property values a user is allowed to edit from a content editing model to an existing content entity for update.
    /// </summary>
    /// <typeparam name="TContentUpdateResult">The type of the update result.</typeparam>
    /// <param name="content">The existing content entity to update.</param>
    /// <param name="contentEditingModelBase">The content editing model.</param>
    /// <param name="editScope">The property values the user is allowed to edit, and the scope to validate them in.</param>
    /// <returns>An attempt containing the update result and operation status.</returns>
    protected async Task<Attempt<TContentUpdateResult, ContentEditingOperationStatus>> MapUpdate<TContentUpdateResult>(TContent content, ContentEditingModelBase contentEditingModelBase, PropertyValueEditScope editScope)
        where TContentUpdateResult : ContentUpdateResultBase<TContent>, new()
    {
        if (HasValidNames(contentEditingModelBase) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidName, new TContentUpdateResult { Content = content });
        }

        TContentType? contentType = TryGetAndValidateContentType(content.ContentType.Key, contentEditingModelBase, out ContentEditingOperationStatus operationStatus);
        if (contentType == null)
        {
            return Attempt.FailWithStatus(operationStatus, new TContentUpdateResult { Content = content });
        }

        // NOTE: property level validation errors must NOT fail the update - it must be possible to save invalid properties.
        //       instead, the error state and validation errors will be communicated in the return value.
        Attempt<ContentValidationResult, ContentEditingOperationStatus> validationResult = await ValidatePropertiesAsync(contentEditingModelBase, contentType, editScope.CulturesToValidate, editScope.ValidateCultureInvariantProperties);

        UpdateNames(contentEditingModelBase, content, contentType);
        if (HasName(content, contentType) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidName, new TContentUpdateResult { Content = content });
        }

        await UpdateExistingProperties(contentEditingModelBase, content, contentType, editScope.CanEdit);
        RemoveMissingProperties(contentEditingModelBase, content, contentType);

        return Attempt.SucceedWithStatus(validationResult.Status, new TContentUpdateResult { Content = content, ValidationResult = validationResult.Result });
    }

    /// <summary>
    /// Determines whether every supplied variant name is within the maximum length the persistence layer accepts.
    /// </summary>
    /// <remarks>
    /// Checked here rather than left to the content service, which signals an over-long name by throwing. Every
    /// variant is checked, not just the one that becomes the entity name, so the reason is reported for whichever
    /// culture carries it.
    /// </remarks>
    private static bool HasValidNames(ContentEditingModelBase contentEditingModelBase)
        => contentEditingModelBase.Variants.All(variant => variant.Name.Length <= Constants.Validation.MaxNameLength);

    /// <summary>
    /// Determines whether mapped content has the name it needs to be saved: a name in at least one culture for
    /// culture variant content, otherwise a non-blank name.
    /// </summary>
    /// <remarks>
    /// A blank culture name clears that culture rather than setting it, so a model can supply a variant for every
    /// culture and still leave the content without a name.
    /// </remarks>
    private static bool HasName(TContent content, TContentType contentType)
        => contentType.VariesByCulture()
            ? content.CultureInfos?.Values.Any(cultureInfo => cultureInfo.Name.IsNullOrWhiteSpace() is false) is true
            : content.Name.IsNullOrWhiteSpace() is false;

    /// <summary>
    /// Validates the cultures in the content editing model.
    /// </summary>
    /// <param name="contentEditingModelBase">The content editing model to validate.</param>
    /// <returns><c>true</c> if all cultures are valid; otherwise, <c>false</c>.</returns>
    protected async Task<bool> ValidateCulturesAsync(ContentEditingModelBase contentEditingModelBase)
        => await _validationService.ValidateCulturesAsync(contentEditingModelBase);

    protected async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateCulturesAndPropertiesAsync(
        ContentEditingModelBase contentEditingModelBase,
        Guid contentTypeKey,
        IEnumerable<string?>? cultures,
        Guid userKey)
    {
        if (await ValidateCulturesAsync(contentEditingModelBase) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new ContentValidationResult());
        }

        IUser user = await _userService.GetRequiredUserAsync(userKey);
        IEnumerable<string?>? culturesToValidate = await GetCulturesToValidate(cultures, user);
        return await ValidatePropertiesAsync(contentEditingModelBase, contentTypeKey, culturesToValidate, user.HasAccessToInvariantForVariant());
    }

    /// <summary>
    /// Validates the properties in the content editing model against the content type.
    /// </summary>
    /// <param name="contentEditingModelBase">The content editing model to validate.</param>
    /// <param name="contentTypeKey">The content type key.</param>
    /// <param name="culturesToValidate">Optional cultures to restrict validation to.</param>
    /// <param name="validateCultureInvariantProperties">Whether to include culture invariant properties in the validation.</param>
    /// <returns>An attempt containing the validation result and operation status.</returns>
    protected async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidatePropertiesAsync(
        ContentEditingModelBase contentEditingModelBase,
        Guid contentTypeKey,
        IEnumerable<string?>? culturesToValidate = null,
        bool validateCultureInvariantProperties = true)
    {
        TContentType? contentType = await ContentTypeService.GetAsync(contentTypeKey);
        if (contentType is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new ContentValidationResult());
        }

        return await ValidatePropertiesAsync(contentEditingModelBase, contentType, culturesToValidate, validateCultureInvariantProperties);
    }

    private async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidatePropertiesAsync(
        ContentEditingModelBase contentEditingModelBase,
        TContentType contentType,
        IEnumerable<string?>? culturesToValidate = null,
        bool validateCultureInvariantProperties = true)
    {
        ContentValidationResult result = await _validationService.ValidatePropertiesAsync(contentEditingModelBase, contentType, culturesToValidate, validateCultureInvariantProperties);
        return result.ValidationErrors.Any() is false
            ? Attempt.SucceedWithStatus(ContentEditingOperationStatus.Success, result)
            : Attempt.FailWithStatus(ContentEditingOperationStatus.PropertyValidationError, result);
    }

    protected async Task<IEnumerable<string?>?> GetCulturesToValidate(IEnumerable<string?>? cultures, IUser user)
    {
        // Cultures to validate can be provided by the calling code, but if the editor is restricted to only have
        // access to certain languages, we don't want to validate by any they aren't allowed to edit.
        HashSet<string> allowedCultures = await GetAllowedCulturesForEditingUserAsync(user);

        if (cultures == null)
        {
            // If no cultures are provided, we are asking to validate all cultures. But if the user doesn't have access to all, we
            // should only validate the ones they do.
            IEnumerable<string> allCultures = await _languageService.GetAllIsoCodesAsync();
            return allowedCultures.Count == allCultures.Count() ? null : allowedCultures;
        }

        // If explicit cultures are provided, we should only validate the ones the user has access to.
        return cultures.Where(x => !string.IsNullOrEmpty(x) && allowedCultures.Contains(x)).ToList();
    }

    /// <summary>
    /// Handles moving content to the recycle bin.
    /// </summary>
    /// <param name="key">The content key.</param>
    /// <param name="userKey">The user key performing the operation.</param>
    /// <returns>An attempt containing the content and operation status.</returns>
    protected async Task<Attempt<TContent?, ContentEditingOperationStatus>> HandleMoveToRecycleBinAsync(Guid key, Guid userKey)
        => await HandleDeletionAsync(
                key,
                userKey,
                ContentTrashStatusRequirement.MustNotBeTrashed,
                MoveToRecycleBin,
                ContentSettings.DisableDeleteWhenReferenced,
                ContentEditingOperationStatus.CannotMoveToRecycleBinWhenReferenced);

    /// <summary>
    /// Handles deleting content.
    /// </summary>
    /// <param name="key">The content key.</param>
    /// <param name="userKey">The user key performing the operation.</param>
    /// <param name="mustBeTrashed">Whether the content must be in the recycle bin to be deleted.</param>
    /// <returns>An attempt containing the content and operation status.</returns>
    protected async Task<Attempt<TContent?, ContentEditingOperationStatus>> HandleDeleteAsync(Guid key, Guid userKey, bool mustBeTrashed = true)
        => await HandleDeletionAsync(
                key,
                userKey,
                mustBeTrashed
                    ? ContentTrashStatusRequirement.MustBeTrashed
                    : ContentTrashStatusRequirement.Irrelevant,
                Delete,
                ContentSettings.DisableDeleteWhenReferenced,
                ContentEditingOperationStatus.CannotDeleteWhenReferenced);

    // helper method to perform move-to-recycle-bin, delete-from-recycle-bin and delete for content as they are very much handled in the same way
    // IContentEditingService methods hitting this (ContentTrashStatusRequirement, calledFunction):
    // DeleteAsync (irrelevant, Delete)
    // MoveToRecycleBinAsync (MustNotBeTrashed, MoveToRecycleBin)
    // DeleteFromRecycleBinAsync (MustBeTrashed, Delete)
    private async Task<Attempt<TContent?, ContentEditingOperationStatus>> HandleDeletionAsync(
        Guid key,
        Guid userKey,
        ContentTrashStatusRequirement trashStatusRequirement,
        Func<TContent, int, OperationResult?> performDelete,
        bool disabledWhenReferenced,
        ContentEditingOperationStatus referenceFailStatus)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        TContent? content = ContentService.GetById(key);
        if (content == null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, content);
        }

        // checking the trash status is not done when it is irrelevant
        if ((trashStatusRequirement is ContentTrashStatusRequirement.MustBeTrashed && content.Trashed is false)
            || (trashStatusRequirement is ContentTrashStatusRequirement.MustNotBeTrashed && content.Trashed is true))
        {
            ContentEditingOperationStatus status = trashStatusRequirement is ContentTrashStatusRequirement.MustBeTrashed
                ? ContentEditingOperationStatus.NotInTrash
                : ContentEditingOperationStatus.InTrash;
            return Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(status, content);
        }

        if (disabledWhenReferenced)
        {
            // When checking if an item is related, we may need to exclude the "relate parent on delete" relation type, as this prevents
            // deleting from the recycle bin.
            int[]? excludeRelationTypeIds = null;
            if (string.IsNullOrWhiteSpace(RelateParentOnDeleteAlias) is false)
            {
                IRelationType? relateParentOnDeleteRelationType = _relationService.GetRelationTypeByAlias(RelateParentOnDeleteAlias);
                if (relateParentOnDeleteRelationType is not null)
                {
                    excludeRelationTypeIds = [relateParentOnDeleteRelationType.Id];
                }
            }

            if (_relationService.IsRelated(
                content.Id,
                RelationDirectionFilter.Child,
                excludeRelationTypeIds: excludeRelationTypeIds))
            {
                return Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(referenceFailStatus, content);
            }
        }

        var userId = await GetUserIdAsync(userKey);
        OperationResult? deleteResult = performDelete(content, userId);

        scope.Complete();

        return OperationResultToAttempt(content, deleteResult);
    }

    /// <summary>
    /// Handles moving content to a new parent.
    /// </summary>
    /// <param name="key">The content key.</param>
    /// <param name="parentKey">The new parent key, or null for root.</param>
    /// <param name="userKey">The user key performing the operation.</param>
    /// <param name="mustBeInRecycleBin">Whether the content must be in the recycle bin (for restore operations).</param>
    /// <param name="includeDescendants">
    /// Whether to move the descendants along with the content. When restoring out of the recycle bin this can be set to
    /// <c>false</c> to restore only the content item itself, leaving its descendants in the recycle bin.
    /// </param>
    /// <returns>An attempt containing the content and operation status.</returns>
    protected async Task<Attempt<TContent?, ContentEditingOperationStatus>> HandleMoveAsync(Guid key, Guid? parentKey, Guid userKey, bool mustBeInRecycleBin = false, bool includeDescendants = true)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        TContent? content = ContentService.GetById(key);
        if (content is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, content);
        }

        if (mustBeInRecycleBin && content.Trashed is false)
        {
            return Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(ContentEditingOperationStatus.NotInTrash, content);
        }

        TContentType contentType = ContentTypeService.Get(content.ContentType.Key)!;

        (int? ParentId, ContentEditingOperationStatus OperationStatus) parent = await TryGetAndValidateParentIdAsync(parentKey, contentType);
        if (parent.OperationStatus != ContentEditingOperationStatus.Success)
        {
            return Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(parent.OperationStatus, content);
        }

        // special case for move: short circuit the operation if the content is already under the correct parent.
        if ((parent.ParentId == null && content.ParentId == Constants.System.Root) || (parent.ParentId != null && parent.ParentId == content.ParentId))
        {
            return Attempt.SucceedWithStatus<TContent?, ContentEditingOperationStatus>(ContentEditingOperationStatus.Success, content);
        }

        // special case for move: do not allow moving an item beneath itself.
        if (parentKey.HasValue)
        {
            // at this point the parent MUST exist - unless someone starts using this move method
            // e.g. for blueprints (which should be handled elsewhere).
            TContent parentContent = ContentService.GetById(parentKey.Value) ?? throw new InvalidOperationException("The content parent ID was validated, but the parent was not found");
            if (parentContent.Path.GetIdsFromPath().Contains(content.Id))
            {
                return Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(ContentEditingOperationStatus.ParentInvalid, content);
            }
        }

        var userId = await GetUserIdAsync(userKey);
        OperationResult? moveResult = Move(content, parent.ParentId ?? Constants.System.Root, includeDescendants, userId);

        scope.Complete();

        return OperationResultToAttempt(content, moveResult);
    }

    /// <summary>
    /// Handles copying content to a new parent.
    /// </summary>
    /// <param name="key">The content key to copy.</param>
    /// <param name="parentKey">The new parent key, or null for root.</param>
    /// <param name="relateToOriginal">Whether to create a relation to the original.</param>
    /// <param name="includeDescendants">Whether to include descendants in the copy.</param>
    /// <param name="userKey">The user key performing the operation.</param>
    /// <returns>An attempt containing the copied content and operation status.</returns>
    protected async Task<Attempt<TContent?, ContentEditingOperationStatus>> HandleCopyAsync(Guid key, Guid? parentKey, bool relateToOriginal, bool includeDescendants, Guid userKey)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        TContent? content = ContentService.GetById(key);
        if (content is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, content);
        }

        TContentType contentType = ContentTypeService.Get(content.ContentType.Key)!;

        (int? ParentId, ContentEditingOperationStatus OperationStatus) parent = await TryGetAndValidateParentIdAsync(parentKey, contentType);
        if (parent.OperationStatus != ContentEditingOperationStatus.Success)
        {
            return Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(parent.OperationStatus, content);
        }

        TContent? copy = await CopyAsync(content, parent.ParentId ?? Constants.System.Root, relateToOriginal, includeDescendants, userKey);
        scope.Complete();

        // we'll assume that we have performed all validations for unsuccessful scenarios above, so a null result here
        // means the copy operation was cancelled by a notification handler
        return copy != null
            ? Attempt.SucceedWithStatus<TContent?, ContentEditingOperationStatus>(ContentEditingOperationStatus.Success, copy)
            : Attempt.FailWithStatus<TContent?, ContentEditingOperationStatus>(ContentEditingOperationStatus.CancelledByNotification, null);
    }

    private Attempt<TContent?, ContentEditingOperationStatus> OperationResultToAttempt(TContent? content, OperationResult? operationResult)
    {
        ContentEditingOperationStatus operationStatus = OperationResultToOperationStatus(operationResult);
        return operationStatus == ContentEditingOperationStatus.Success
            ? Attempt.SucceedWithStatus(operationStatus, content)
            : Attempt.FailWithStatus(operationStatus, content);
    }

    /// <summary>
    /// Converts an operation result to a content editing operation status.
    /// </summary>
    /// <param name="operationResult">The operation result to convert.</param>
    /// <returns>The corresponding content editing operation status.</returns>
    protected ContentEditingOperationStatus OperationResultToOperationStatus(OperationResult? operationResult)
        => operationResult?.Result switch
        {
            // these are the only result states currently expected from the invoked IContentService operations
            OperationResultType.Success => ContentEditingOperationStatus.Success,

            // a no-op (e.g. sorting children when nothing needs reordering) is a successful outcome, not an error
            OperationResultType.NoOperation => ContentEditingOperationStatus.Success,

            OperationResultType.FailedCancelledByEvent => ContentEditingOperationStatus.CancelledByNotification,
            OperationResultType.FailedCannot => ContentEditingOperationStatus.CannotDeleteWhenReferenced,

            // for any other state we'll return "unknown" so we know that we need to amend this switch statement
            _ => ContentEditingOperationStatus.Unknown
        };

    /// <summary>
    /// Gets the user ID from the user key.
    /// </summary>
    /// <param name="userKey">The user key.</param>
    /// <returns>The user ID.</returns>
    protected async Task<int> GetUserIdAsync(Guid userKey) => await _userIdKeyResolver.GetAsync(userKey);

    protected virtual TContentType? TryGetAndValidateContentType(Guid contentTypeKey, ContentEditingModelBase contentEditingModelBase, out ContentEditingOperationStatus operationStatus)
    {
        TContentType? contentType = ContentTypeService.Get(contentTypeKey);
        if (contentType == null)
        {
            operationStatus = ContentEditingOperationStatus.ContentTypeNotFound;
            return null;
        }

        if (contentType.VariesByCulture() is false && contentEditingModelBase.Variants.Any(v => v.Culture is null) is false)
        {
            // does not vary by culture and is missing the invariant name = invalid
            operationStatus = ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch;
            return null;
        }

        if (contentType.VariesByCulture() && contentEditingModelBase.Variants.Any(v => v.Culture is null))
        {
            // varies by culture with one or more variants not bound to a culture = invalid
            operationStatus = ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch;
            return null;
        }

        var propertyTypesByAlias = contentType.CompositionPropertyTypes.ToDictionary(pt => pt.Alias);
        var propertyValuesAndVariance = contentEditingModelBase
            .Properties
            .Select(pv => new
            {
                VariesByCulture = pv.Culture is not null,
                VariesBySegment = pv.Segment is not null,
                PropertyValue = pv
            })
            .ToArray();

        // verify that all property values are defined as property types
        if (propertyValuesAndVariance.Any(pv => propertyTypesByAlias.ContainsKey(pv.PropertyValue.Alias) == false))
        {
            operationStatus = ContentEditingOperationStatus.PropertyTypeNotFound;
            return null;
        }

        // verify that all properties match their respective property type culture variance
        if (propertyValuesAndVariance.Any(pv =>
            {
                IPropertyType propertyType = propertyTypesByAlias[pv.PropertyValue.Alias];
                return propertyType.VariesByCulture() != pv.VariesByCulture;
            }))
        {
            operationStatus = ContentEditingOperationStatus.PropertyTypeCultureVarianceMismatch;
            return null;
        }

        // verify that all properties match their respective property type segment variance
        if (propertyValuesAndVariance.Any(pv =>
            {
                IPropertyType propertyType = propertyTypesByAlias[pv.PropertyValue.Alias];
                return propertyType.VariesBySegment() is false && pv.VariesBySegment;
            }))
        {
            operationStatus = ContentEditingOperationStatus.PropertyTypeSegmentVarianceMismatch;
            return null;
        }

        operationStatus = ContentEditingOperationStatus.Success;
        return contentType;
    }

    /// <summary>
    /// Attempts to get and validate the parent ID for content creation or move operations.
    /// </summary>
    /// <param name="parentKey">The parent key, or null for root.</param>
    /// <param name="contentType">The content type being created or moved.</param>
    /// <returns>A tuple containing the parent ID (if valid) and the operation status.</returns>
    protected virtual async Task<(int? ParentId, ContentEditingOperationStatus OperationStatus)> TryGetAndValidateParentIdAsync(Guid? parentKey, TContentType contentType)
    {
        TContent? parent = parentKey.HasValue
            ? ContentService.GetById(parentKey.Value)
            : null;

        if (parentKey.HasValue && parent == null)
        {
            return (null, ContentEditingOperationStatus.ParentNotFound);
        }

        if (parent == null &&
            (contentType.AllowedAsRoot == false ||

            // We could have a content type filter registered that prevents the content from being created at the root level,
            // even if it's allowed in the content type definition.
            await IsAllowedAtRootByContentTypeFilters(contentType) == false))
        {
            return (null, ContentEditingOperationStatus.NotAllowed);
        }

        if (parent != null)
        {
            if (parent.Trashed)
            {
                return (null, ContentEditingOperationStatus.InTrash);
            }

            TContentType? parentContentType = ContentTypeService.Get(parent.ContentType.Key);
            Guid[] allowedContentTypeKeys = parentContentType?.AllowedContentTypes?.Select(c => c.Key).ToArray()
                                            ?? Array.Empty<Guid>();

            if (allowedContentTypeKeys.Contains(contentType.Key) == false ||

                // We could have a content type filter registered that prevents the content from being created as a child,
                // even if it's allowed in the content type definition.
                await IsAllowedAsChildByContentTypeFilters(contentType, parentContentType!.Key, parent.Key) == false)
            {
                return (null, ContentEditingOperationStatus.NotAllowed);
            }
        }

        return (parent?.Id ?? Constants.System.Root, ContentEditingOperationStatus.Success);
    }

    private async Task<bool> IsAllowedAtRootByContentTypeFilters(TContentType contentType)
    {
        IEnumerable<TContentType> filteredContentTypes = [contentType];
        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            filteredContentTypes = await filter.FilterAllowedAtRootAsync(filteredContentTypes);
        }

        return filteredContentTypes.Any();
    }

    private async Task<bool> IsAllowedAsChildByContentTypeFilters(TContentType contentType, Guid parentContentTypeKey, Guid parentKey)
    {
        IEnumerable<ContentTypeSort> filteredContentTypes = [new ContentTypeSort(contentType.Key, contentType.SortOrder, contentType.Alias)];
        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            filteredContentTypes = await filter.FilterAllowedChildrenAsync(filteredContentTypes, parentContentTypeKey, parentKey);
        }

        return filteredContentTypes.Any();
    }

    /// <summary>
    /// Validates that content of the requested type is allowed to be created under the requested parent, applying the
    /// same "allowed at root", "allowed as child" and content type filter rules that are enforced when the content is
    /// actually created. This allows the validation endpoints to be consistent with creation.
    /// </summary>
    /// <param name="createModel">The content creation model.</param>
    /// <returns>The operation status; <see cref="ContentEditingOperationStatus.Success"/> when creation is allowed.</returns>
    protected async Task<ContentEditingOperationStatus> ValidateCreationAllowedAsync(ContentCreationModelBase createModel)
    {
        TContentType? contentType = ContentTypeService.Get(createModel.ContentTypeKey);
        if (contentType is null)
        {
            return ContentEditingOperationStatus.ContentTypeNotFound;
        }

        (int? _, ContentEditingOperationStatus operationStatus) = await TryGetAndValidateParentIdAsync(createModel.ParentKey, contentType);
        return operationStatus;
    }

    private void UpdateNames(ContentEditingModelBase contentEditingModelBase, TContent content, TContentType contentType)
    {
        if (contentType.VariesByCulture())
        {
            // the model does not guarantee a single variant per culture, so collapse any duplicates to the first name
            var variantNamesByCulture = contentEditingModelBase.Variants
                .Where(v => v.Culture.IsNullOrWhiteSpace() == false)
                .GroupBy(v => v.Culture!)
                .ToDictionary(g => g.Key, g => g.First().Name);

            // update the content names for all cultures
            foreach (var (culture, name) in variantNamesByCulture)
            {
                content.SetCultureName(name, culture);
            }
        }
        else
        {
            // this should be validated already so it's OK to throw an exception here
            content.Name = contentEditingModelBase.Variants.FirstOrDefault(v => v.Culture is null)?.Name
                           ?? throw new ArgumentException("Could not find a culture invariant variant", nameof(contentEditingModelBase));
        }
    }

    private async Task UpdateExistingProperties(ContentEditingModelBase contentEditingModelBase, TContent content, TContentType contentType, Func<PropertyValueModel, bool> canEdit)
    {
        // create a mapping dictionary for all content type property types by their property aliases
        Dictionary<string, IPropertyType> propertyTypesByAlias = GetPropertyTypesByAlias(contentType);

        // remove any properties that do not exist on the content type, or that the user isn't allowed to edit
        PropertyValueModel[] propertyValues = contentEditingModelBase
            .Properties
            .Where(propertyValue => propertyTypesByAlias.ContainsKey(propertyValue.Alias) && canEdit(propertyValue))
            .ToArray();

        // update all properties on the content item
        foreach (PropertyValueModel propertyValue in propertyValues)
        {
            // the following checks should already have been validated by now, so it's OK to throw exceptions here
            if(propertyTypesByAlias.TryGetValue(propertyValue.Alias, out IPropertyType? propertyType) == false
               || (propertyType.VariesByCulture() && propertyValue.Culture.IsNullOrWhiteSpace())
               || (propertyType.VariesBySegment() is false && propertyValue.Segment.IsNullOrWhiteSpace() is false))
            {
                throw new ArgumentException($"Culture or segment variance mismatch for property: {propertyValue.Alias}", nameof(contentEditingModelBase));
            }

            // pass the value through the data editor to construct the value to store in the content
            var dataEditorValue = await GetDataEditorValue(propertyValue.Value, propertyValue.Culture, propertyValue.Segment, propertyType, content);
            content.SetValue(propertyValue.Alias, dataEditorValue, propertyValue.Culture, propertyValue.Segment);
        }
    }

    private void RemoveMissingProperties(ContentEditingModelBase contentEditingModelBase, TContent content, TContentType contentType)
    {
        // create a mapping dictionary for all content type property types by their property aliases
        Dictionary<string, IPropertyType> propertyTypesByAlias = GetPropertyTypesByAlias(contentType);
        var knownPropertyAliases = contentEditingModelBase
            .Properties
            .Select(pv => pv.Alias)
            .Distinct()
            .ToArray();

        var missingPropertyAliases = propertyTypesByAlias.Keys.Except(knownPropertyAliases).ToArray();
        foreach (var propertyAlias in missingPropertyAliases)
        {
            content.RemoveValue(propertyAlias);
        }
    }

    private async Task<object?> GetDataEditorValue(object? value, string? culture, string? segment, IPropertyType propertyType, TContent content)
    {
        // this should already have been validated by now, so it's OK to throw exceptions here
        if (_propertyEditorCollection.TryGet(propertyType.PropertyEditorAlias, out IDataEditor? dataEditor) == false)
        {
            _logger.LogWarning(
                "Unable to find property editor {PropertyEditorAlias}, for property {PropertyAlias}. Leaving property value unchanged.",
                propertyType.PropertyEditorAlias,
                propertyType.Alias);

            return content.GetValue(propertyType.Alias, culture, segment);
        }

        IDataValueEditor dataValueEditor = dataEditor.GetValueEditor();
        if (dataValueEditor.IsReadOnly)
        {
            // read-only property editor - get and return the current value
            return content.GetValue(propertyType.Alias, culture, segment);
        }

        IDataType? dataType = await _dataTypeService.GetAsync(propertyType.DataTypeKey);
        var data = new ContentPropertyData(value, dataType?.ConfigurationObject)
        {
            ContentKey = content.Key,
            PropertyTypeKey = propertyType.Key,
            Culture = culture,
            Segment = segment,
        };

        var currentValue = content.GetValue(propertyType.Alias, culture, segment);
        return dataValueEditor.FromEditor(data, currentValue);
    }

    private static Dictionary<string, IPropertyType> GetPropertyTypesByAlias(TContentType contentType)
        => contentType.CompositionPropertyTypes.ToDictionary(pt => pt.Alias);

    /// <summary>
    /// Gets the cultures a user is allowed to edit.
    /// </summary>
    /// <param name="userKey">The key of the user.</param>
    /// <returns>The ISO codes of the cultures the user is allowed to edit.</returns>
    protected async Task<HashSet<string>> GetAllowedCulturesForEditingUserAsync(Guid userKey)
        => await GetAllowedCulturesForEditingUserAsync(await _userService.GetRequiredUserAsync(userKey));

    private async Task<HashSet<string>> GetAllowedCulturesForEditingUserAsync(IUser user)
    {
        var allowedLanguageIds = await user.CalculateAllowedLanguageIdsAsync(_languageService);

        return (await _languageService.GetIsoCodesByIdsAsync(allowedLanguageIds)).ToHashSet();
    }

    /// <summary>
    /// A temporary method that ensures the data is sent in is overridden by the original data, in cases where the user do not have permissions to change the data.
    /// </summary>
    protected async Task<TPublishableContent> EnsureOnlyAllowedFieldsAreUpdated<TPublishableContent>(TPublishableContent contentWithPotentialUnallowedChanges, Guid userKey)
        where TPublishableContent : IPublishableContentBase, TContent
    {
        // EditedCultures only reflects cultures that already had a pending edit *before* this update began - it
        // does not account for previously-published cultures being touched by this update for the first time
        // since their last publish. Union with PublishedCultures so an already-published, previously-clean
        // culture is still considered a candidate for reverting a disallowed edit.
        IEnumerable<string> candidateCultures = (contentWithPotentialUnallowedChanges.EditedCultures ?? [])
            .Union(contentWithPotentialUnallowedChanges.PublishedCultures, StringComparer.OrdinalIgnoreCase);

        return (TPublishableContent)await EnsureOnlyAllowedFieldsAreUpdatedAsync(
            contentWithPotentialUnallowedChanges,
            userKey,
            _ => candidateCultures);
    }

    /// <summary>
    /// Ensures that the data sent in is overridden by the original data, in cases where the user does not have permissions to
    /// change the data, for content that has no publishing.
    /// </summary>
    /// <remarks>
    /// Without publishing, the cultures that may hold changes are those the edited or the existing content has a name in.
    /// </remarks>
    /// <param name="contentWithPotentialUnallowedChanges">The edited content.</param>
    /// <param name="userKey">The key of the user editing the content.</param>
    /// <returns>The edited content, with the values the user isn't allowed to change restored.</returns>
    protected async Task<TContent> EnsureOnlyAllowedFieldsAreUpdatedWithoutPublishing(TContent contentWithPotentialUnallowedChanges, Guid userKey)
        => await EnsureOnlyAllowedFieldsAreUpdatedAsync(
            contentWithPotentialUnallowedChanges,
            userKey,
            existingContent => contentWithPotentialUnallowedChanges.AvailableCultures
                .Union(existingContent?.AvailableCultures ?? [], StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Gets the property values a user is allowed to edit in culture variant content, and the scope to validate them in.
    /// </summary>
    /// <remarks>
    /// Property value editors can act on the values they map, for example by deleting a file that a value clears, so
    /// values the user isn't allowed to edit must not reach them. Once the model is mapped, the stored values of those
    /// properties are restored, so they aren't validated either.
    /// </remarks>
    /// <param name="contentType">The content type.</param>
    /// <param name="cultures">The cultures to validate, or <c>null</c> for all cultures.</param>
    /// <param name="userKey">The key of the user editing the content.</param>
    /// <returns>The property values the user is allowed to edit, and the scope to validate them in.</returns>
    protected async Task<PropertyValueEditScope> GetPropertyValueEditScopeAsync(TContentType contentType, IEnumerable<string?>? cultures, Guid userKey)
    {
        if (contentType.VariesByCulture() is false)
        {
            return PropertyValueEditScope.Unrestricted(cultures);
        }

        IUser user = await _userService.GetRequiredUserAsync(userKey);
        var allowedCultures = new HashSet<string>(await GetAllowedCulturesForEditingUserAsync(user), StringComparer.OrdinalIgnoreCase);
        var hasAccessToInvariantForVariant = user.HasAccessToInvariantForVariant();
        var propertyTypes = contentType.CompositionPropertyTypes.ToDictionary(propertyType => propertyType.Alias);

        return new PropertyValueEditScope(await GetCulturesToValidate(cultures, user), hasAccessToInvariantForVariant, CanEdit);

        bool CanEdit(PropertyValueModel propertyValue)
        {
            if (propertyValue.Culture is not null)
            {
                return allowedCultures.Contains(propertyValue.Culture);
            }

            // Editors that merge partial values combine the parts the user is allowed to edit with the stored value.
            return hasAccessToInvariantForVariant
                || (propertyTypes.TryGetValue(propertyValue.Alias, out IPropertyType? propertyType)
                    && _propertyEditorCollection.TryGet(propertyType.PropertyEditorAlias, out IDataEditor? dataEditor)
                    && dataEditor.CanMergePartialPropertyValues(propertyType));
        }
    }

    private async Task<TContent> EnsureOnlyAllowedFieldsAreUpdatedAsync(
        TContent contentWithPotentialUnallowedChanges,
        Guid userKey,
        Func<TContent?, IEnumerable<string>> getCandidateCultures)
    {
        if (contentWithPotentialUnallowedChanges.ContentType.VariesByCulture() is false)
        {
            return contentWithPotentialUnallowedChanges;
        }

        TContent? existingContent = await GetAsync(contentWithPotentialUnallowedChanges.Key);

        IUser user = await _userService.GetRequiredUserAsync(userKey);
        HashSet<string> allowedCultures = await GetAllowedCulturesForEditingUserAsync(user);
        var hasAccessToInvariantForVariant = user.HasAccessToInvariantForVariant();

        var disallowedCultures = getCandidateCultures(existingContent)
            .Where(culture => allowedCultures.Contains(culture) is false).ToList();

        (List<IProperty> variantProperties,
            List<(IProperty Property, IDataEditor DataEditor)> invariantWithVariantSupportProperties,
            List<IProperty> invariantProperties) = GroupPropertiesForRestore(contentWithPotentialUnallowedChanges.Properties);

        // If the property varies by culture, simply overwrite the edited property value with the current property value
        // for every culture.
        foreach (IProperty property in variantProperties)
        {
            foreach (var culture in disallowedCultures)
            {
                RestoreExistingPropertyValues(property, existingContent, culture);
            }
        }

        // If the user lacks the invariant-for-variant permission, overwrite invariant property values with the persisted ones.
        if (hasAccessToInvariantForVariant is false)
        {
            foreach (IProperty property in invariantProperties)
            {
                RestoreExistingPropertyValues(property, existingContent, null);
            }
        }

        // if the property does not vary by culture and the data editor supports variance within invariant property values,
        // we need perform a merge between the edited property value and the current property value
        foreach ((IProperty Property, IDataEditor DataEditor) propertyWithEditor in invariantWithVariantSupportProperties)
        {
            IProperty property = propertyWithEditor.Property;
            IProperty? existingProperty = existingContent?.Properties.First(x => x.Alias == property.Alias);

            // The property may vary by segment, in which case each segment holds its own value to merge.
            foreach (var segment in GetSegmentsToRestore(property, existingProperty, null))
            {
                var currentValue = existingProperty?.GetValue(null, segment, false);
                var editedValue = property.GetValue(null, segment, false);

            // update the editedValue with a merged value of invariant data and allowed culture data using the currentValue as a fallback.
            var mergedValue = propertyWithEditor.DataEditor.MergeVariantInvariantPropertyValue(
                currentValue,
                editedValue,
                hasAccessToInvariantForVariant,
                allowedCultures);

                property.SetValue(mergedValue, null, segment);
            }
        }

        return contentWithPotentialUnallowedChanges;
    }

    /// <summary>
    /// Groups properties by how their disallowed values are restored: culture variant properties, invariant properties
    /// whose data editor merges partial values, and other invariant properties.
    /// </summary>
    private (List<IProperty> Variant, List<(IProperty Property, IDataEditor DataEditor)> InvariantWithVariantSupport, List<IProperty> Invariant) GroupPropertiesForRestore(IEnumerable<IProperty> properties)
    {
        var variantProperties = new List<IProperty>();
        var invariantWithVariantSupportProperties = new List<(IProperty Property, IDataEditor DataEditor)>();
        var invariantProperties = new List<IProperty>();

        foreach (IProperty property in properties)
        {
            if (property.PropertyType.VariesByCulture())
            {
                variantProperties.Add(property);
            }
            else if (_propertyEditorCollection.TryGet(property.PropertyType.PropertyEditorAlias, out IDataEditor? dataEditor) && dataEditor.CanMergePartialPropertyValues(property.PropertyType))
            {
                invariantWithVariantSupportProperties.Add((property, dataEditor));
            }
            else
            {
                invariantProperties.Add(property);
            }
        }

        return (variantProperties, invariantWithVariantSupportProperties, invariantProperties);
    }

    /// <summary>
    /// Overwrites the edited values of a property for one culture with the values held by the existing content.
    /// </summary>
    /// <remarks>
    /// The property may vary by segment, so every segment of the culture has to be restored, not only its
    /// segment-less value - including any segment the edit added, which is restored to no value.
    /// </remarks>
    private static void RestoreExistingPropertyValues(IProperty property, TContent? existingContent, string? culture)
    {
        IProperty? existingProperty = existingContent?.Properties.First(x => x.Alias == property.Alias);

        foreach (var segment in GetSegmentsToRestore(property, existingProperty, culture))
        {
            property.SetValue(existingProperty?.GetValue(culture, segment, false), culture, segment);
        }
    }

    /// <summary>
    /// Gets every segment of a culture held by either the edited or the existing property, along with the
    /// segment-less value, so all of them can be restored or merged.
    /// </summary>
    /// <remarks>
    /// Materialized because writing to a segment can add a property value, which would otherwise modify the
    /// collection being enumerated.
    /// </remarks>
    private static string?[] GetSegmentsToRestore(IProperty property, IProperty? existingProperty, string? culture)
        => property.Values
            .Concat(existingProperty?.Values ?? [])
            .Where(value => culture.InvariantEquals(value.Culture))
            .Select(value => value.Segment)
            .Append(null)
            .Distinct()
            .ToArray();

    /// <summary>
    /// Should never be made public, serves the purpose of a nullable bool but more readable.
    /// </summary>
    protected internal enum ContentTrashStatusRequirement
    {
        Irrelevant,
        MustBeTrashed,
        MustNotBeTrashed
    }

    /// <summary>
    ///     Validates the cultures requested for publishing against the content type's variance and the configured
    ///     languages, returning <c>null</c> when they are acceptable.
    /// </summary>
    protected async Task<ContentEditingOperationStatus?> ValidateCulturesToPublishAsync(TContent content, ISet<string> culturesToPublish)
    {
        if (culturesToPublish.Any(culture => culture.IsNullOrWhiteSpace() || culture == "*"))
        {
            return ContentEditingOperationStatus.InvalidCulture;
        }

        if (content.ContentType.VariesByCulture() is false)
        {
            return culturesToPublish.Count > 0
                ? ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch
                : null;
        }

        // Publishing an unconfigured culture would otherwise silently publish nothing at all.
        IEnumerable<string> configuredCultures = await _languageService.GetAllIsoCodesAsync();
        return culturesToPublish.Except(configuredCultures).Any()
            ? ContentEditingOperationStatus.InvalidCulture
            : null;
    }

    /// <summary>
    ///     Gets the editing status for a publish result that is returned before the content is persisted, or
    ///     <c>null</c> when the result implies the save took effect.
    /// </summary>
    /// <remarks>
    ///     These are the results <see cref="IPublishableContentService{TContent}.SaveAndPublish"/> can return without
    ///     having written anything: a handler cancelling the saving, publishing or unpublishing notification, and a
    ///     concurrency violation. Every other failure is raised after the content has been saved.
    /// </remarks>
    protected static ContentEditingOperationStatus? NothingPersistedStatus(PublishResultType resultType)
        => resultType switch
        {
            // The saving and publishing notifications are both raised before persistence, and the two cancel points
            // are indistinguishable in the result.
            PublishResultType.FailedPublishCancelledByEvent or PublishResultType.FailedUnpublishCancelledByEvent
                => ContentEditingOperationStatus.CancelledByNotification,
            PublishResultType.FailedPublishConcurrencyViolation
                => ContentEditingOperationStatus.ConcurrencyViolation,
            _ => null,
        };

    protected static ContentEditingAndPublishingStatus EditingStatus(ContentEditingOperationStatus status)
        => new() { ContentEditingOperationStatus = status };

    protected static bool IsSuccess(ContentEditingAndPublishingStatus status)
        => status.ContentEditingOperationStatus is ContentEditingOperationStatus.Success
           && status.ContentPublishingOperationStatus is null or ContentPublishingOperationStatus.Success;

    /// <summary>
    ///     Projects a combined status onto the editing status alone, for the save-only operations.
    /// </summary>
    protected static Attempt<TResult, ContentEditingOperationStatus> ToEditingAttempt<TResult>(Attempt<TResult, ContentEditingAndPublishingStatus> attempt)
        => attempt.Success
            ? Attempt.SucceedWithStatus(attempt.Status.ContentEditingOperationStatus, attempt.Result)
            : Attempt.FailWithStatus(attempt.Status.ContentEditingOperationStatus, attempt.Result);
}
