using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

internal sealed class ElementEditingService
    : ContentEditingServiceBase<IElement, IContentType, IElementService, IContentTypeService>, IElementEditingService
{
    private readonly IElementService _elementService;
    private readonly ILogger<ElementEditingService> _logger;
    private readonly IUserIdKeyResolver _userIdKeyResolver;
    private readonly IElementContainerService _containerService;
    private readonly ContentTypeFilterCollection _contentTypeFilters;
    private readonly IEventMessagesFactory _eventMessagesFactory;
    private readonly IIdKeyMap _idKeyMap;
    private readonly IAuditService _auditService;
    private readonly IRelationService _relationService;

    public ElementEditingService(
        IElementService elementService,
        IContentTypeService contentTypeService,
        PropertyEditorCollection propertyEditorCollection,
        IDataTypeService dataTypeService,
        ILogger<ElementEditingService> logger,
        ICoreScopeProvider scopeProvider,
        IUserIdKeyResolver userIdKeyResolver,
        IElementValidationService validationService,
        IOptionsMonitor<ContentSettings> optionsMonitor,
        IRelationService relationService,
        IElementContainerService containerService,
        ContentTypeFilterCollection contentTypeFilters,
        IEventMessagesFactory eventMessagesFactory,
        IIdKeyMap idKeyMap,
        ILanguageService languageService,
        IUserService userService,
        IAuditService auditService)
        : base(
            elementService,
            contentTypeService,
            propertyEditorCollection,
            dataTypeService,
            logger,
            scopeProvider,
            userIdKeyResolver,
            validationService,
            optionsMonitor,
            relationService,
            contentTypeFilters,
            languageService,
            userService)
    {
        _elementService = elementService;
        _logger = logger;
        _userIdKeyResolver = userIdKeyResolver;
        _containerService = containerService;
        _contentTypeFilters = contentTypeFilters;
        _eventMessagesFactory = eventMessagesFactory;
        _idKeyMap = idKeyMap;
        _auditService = auditService;
        _relationService = relationService;
    }

    /// <inheritdoc/>
    protected override string RelateParentOnDeleteAlias
        => Constants.Conventions.RelationTypes.RelateParentElementContainerOnElementDeleteAlias;

    public override Task<IElement?> GetAsync(Guid key)
    {
        IElement? element = ContentService.GetById(key);
        return Task.FromResult(element);
    }

    /// <inheritdoc/>
    public async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateUpdateAsync(Guid key, ValidateElementUpdateModel updateModel, Guid userKey)
    {
        IElement? content = _elementService.GetById(key);
        if (content is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, new ContentValidationResult());
        }

        return await ValidateCulturesAndPropertiesAsync(
            updateModel,
            content.ContentType.Key,
            updateModel.Cultures,
            userKey);
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateCreateAsync(ElementCreateModel createModel, Guid userKey)
    {
        IContentType? contentType = ContentTypeService.Get(createModel.ContentTypeKey);
        if (contentType is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new ContentValidationResult());
        }

        if (contentType.IsElement is false || contentType.AllowedInLibrary is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotAllowed, new ContentValidationResult());
        }

        // A content type filter could prevent the element from being created under the requested parent,
        // consistent with the validation applied when actually creating the element. Treat an empty key as the
        // library root, consistent with the create/move paths.
        Guid? parentKey = createModel.ParentKey == Guid.Empty ? null : createModel.ParentKey;
        if (await IsAllowedInLibraryByContentTypeFilters(contentType, parentKey) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotAllowed, new ContentValidationResult());
        }

        return await ValidateCulturesAndPropertiesAsync(
            createModel,
            createModel.ContentTypeKey,
            createModel.Variants.Select(variant => variant.Culture),
            userKey);
    }

    public async Task<Attempt<ElementCreateResult, ContentEditingOperationStatus>> CreateAsync(ElementCreateModel createModel, Guid userKey)
        => ToEditingAttempt(await HandleCreateAsync(createModel, null, userKey));

    /// <inheritdoc />
    public async Task<Attempt<ElementCreateResult, ContentEditingAndPublishingStatus>> CreateAndPublishAsync(ElementCreateModel createModel, ISet<string> culturesToPublish, Guid userKey)
        => await HandleCreateAsync(createModel, culturesToPublish, userKey);

    /// <inheritdoc />
    [Obsolete("Use the overload taking an ISet<string> of cultures to publish, which reports the save and the publish outcome separately. Scheduled for removal in Umbraco 19.")]
    public async Task<Attempt<ElementCreateResult, ContentEditingOperationStatus>> CreateAndPublishAsync(ElementCreateModel createModel, string[] culturesToPublish, Guid userKey)
        => ToEditingAttempt(await HandleCreateAsync(createModel, culturesToPublish.ToHashSet(), userKey));

    private async Task<Attempt<ElementCreateResult, ContentEditingAndPublishingStatus>> HandleCreateAsync(ElementCreateModel createModel, ISet<string>? culturesToPublish, Guid userKey)
    {
        if (await ValidateCulturesAsync(createModel) is false)
        {
            return Attempt.FailWithStatus(EditingStatus(ContentEditingOperationStatus.InvalidCulture), new ElementCreateResult());
        }

        Attempt<ElementCreateResult, ContentEditingOperationStatus> result = await MapCreate<ElementCreateResult>(createModel);
        if (result.Success == false)
        {
            return Attempt.FailWithStatus(EditingStatus(result.Status), result.Result);
        }

        // the create mapping might succeed, but this doesn't mean the model is valid at property level.
        // we'll return the actual property validation status if the entire operation succeeds.
        ContentEditingOperationStatus validationStatus = result.Status;
        ContentValidationResult validationResult = result.Result.ValidationResult;

        IElement element = await EnsureOnlyAllowedFieldsAreUpdated(result.Result.Content!, userKey);

        (ContentEditingAndPublishingStatus saveStatus, IEnumerable<string> invalidPropertyAliases) = culturesToPublish is null
            ? (EditingStatus(await SaveAsync(element, userKey)), Enumerable.Empty<string>())
            : await SaveAndPublish(element, culturesToPublish, userKey);
        return IsSuccess(saveStatus)
            ? Attempt.SucceedWithStatus(
                new ContentEditingAndPublishingStatus
                {
                    ContentEditingOperationStatus = validationStatus,
                    ContentPublishingOperationStatus = saveStatus.ContentPublishingOperationStatus,
                },
                new ElementCreateResult { Content = element, ValidationResult = validationResult })
            : Attempt.FailWithStatus(
                saveStatus,
                new ElementCreateResult
                {
                    Content = element,
                    ValidationResult = validationResult,
                    InvalidPropertyAliases = invalidPropertyAliases,
                });
    }

    public async Task<Attempt<ElementUpdateResult, ContentEditingOperationStatus>> UpdateAsync(Guid key, ElementUpdateModel updateModel, Guid userKey)
        => ToEditingAttempt(await HandleUpdateAsync(key, updateModel, null, userKey));

    /// <inheritdoc />
    public async Task<Attempt<ElementUpdateResult, ContentEditingAndPublishingStatus>> UpdateAndPublishAsync(Guid key, ElementUpdateModel updateModel, ISet<string> culturesToPublish, Guid userKey)
        => await HandleUpdateAsync(key, updateModel, culturesToPublish, userKey);

    /// <inheritdoc />
    [Obsolete("Use the overload taking an ISet<string> of cultures to publish, which reports the save and the publish outcome separately. Scheduled for removal in Umbraco 19.")]
    public async Task<Attempt<ElementUpdateResult, ContentEditingOperationStatus>> UpdateAndPublishAsync(Guid key, ElementUpdateModel updateModel, string[] culturesToPublish, Guid userKey)
        => ToEditingAttempt(await HandleUpdateAsync(key, updateModel, culturesToPublish.ToHashSet(), userKey));

    private async Task<Attempt<ElementUpdateResult, ContentEditingAndPublishingStatus>> HandleUpdateAsync(Guid key, ElementUpdateModel updateModel, ISet<string>? culturesToPublish, Guid userKey)
    {
        IElement? element = ContentService.GetById(key);
        if (element is null)
        {
            return Attempt.FailWithStatus(EditingStatus(ContentEditingOperationStatus.NotFound), new ElementUpdateResult());
        }

        if (await ValidateCulturesAsync(updateModel) is false)
        {
            return Attempt.FailWithStatus(EditingStatus(ContentEditingOperationStatus.InvalidCulture), new ElementUpdateResult { Content = element });
        }

        Attempt<ElementUpdateResult, ContentEditingOperationStatus> result = await MapUpdate<ElementUpdateResult>(element, updateModel);
        if (result.Success == false)
        {
            return Attempt.FailWithStatus(EditingStatus(result.Status), result.Result);
        }

        // the update mapping might succeed, but this doesn't mean the model is valid at property level.
        // we'll return the actual property validation status if the entire operation succeeds.
        ContentEditingOperationStatus validationStatus = result.Status;
        ContentValidationResult validationResult = result.Result.ValidationResult;

        element = await EnsureOnlyAllowedFieldsAreUpdated(element, userKey);

        (ContentEditingAndPublishingStatus saveStatus, IEnumerable<string> invalidPropertyAliases) = culturesToPublish is null
            ? (EditingStatus(await SaveAsync(element, userKey)), Enumerable.Empty<string>())
            : await SaveAndPublish(element, culturesToPublish, userKey);
        return IsSuccess(saveStatus)
            ? Attempt.SucceedWithStatus(
                new ContentEditingAndPublishingStatus
                {
                    ContentEditingOperationStatus = validationStatus,
                    ContentPublishingOperationStatus = saveStatus.ContentPublishingOperationStatus,
                },
                new ElementUpdateResult { Content = element, ValidationResult = validationResult })
            : Attempt.FailWithStatus(
                saveStatus,
                new ElementUpdateResult
                {
                    Content = element,
                    ValidationResult = validationResult,
                    InvalidPropertyAliases = invalidPropertyAliases,
                });
    }

    public async Task<Attempt<IElement?, ContentEditingOperationStatus>> DeleteAsync(Guid key, Guid userKey)
        => await HandleDeleteAsync(key, userKey, false);

    public async Task<Attempt<IElement?, ContentEditingOperationStatus>> DeleteFromRecycleBinAsync(Guid key, Guid userKey)
        => await HandleDeleteAsync(key, userKey, true);

    protected override IElement New(string name, int parentId, IContentType contentType)
        => new Element(name, parentId, contentType);

    protected override IContentType? TryGetAndValidateContentType(
        Guid contentTypeKey, ContentEditingModelBase contentEditingModelBase,
        out ContentEditingOperationStatus operationStatus)
    {
        IContentType? contentType = base.TryGetAndValidateContentType(contentTypeKey, contentEditingModelBase, out operationStatus);
        if (contentType is null)
        {
            return null;
        }

        // Only enforce IsElement + AllowedInLibrary on create; updates only need the content type to exist
        if (contentEditingModelBase is ContentCreationModelBase
            && IsAllowedLibraryElement(contentType) is false)
        {
            operationStatus = ContentEditingOperationStatus.NotAllowed;
            return null;
        }

        return contentType;
    }

    protected override async Task<(int? ParentId, ContentEditingOperationStatus OperationStatus)> TryGetAndValidateParentIdAsync(Guid? parentKey, IContentType contentType)
    {
        // Treat an empty key as the library root, consistent with the move/restore and container operations.
        if (parentKey == Guid.Empty)
        {
            parentKey = null;
        }

        if (parentKey.HasValue is false)
        {
            // We could have a content type filter registered that prevents the element from being created at the library root.
            return await IsAllowedInLibraryByContentTypeFilters(contentType, null)
                ? (Constants.System.Root, ContentEditingOperationStatus.Success)
                : (null, ContentEditingOperationStatus.NotAllowed);
        }

        EntityContainer? container = await _containerService.GetAsync(parentKey.Value);
        if (container is null)
        {
            return (null, ContentEditingOperationStatus.ParentNotFound);
        }

        // We could have a content type filter registered that prevents the element from being created under this container.
        return await IsAllowedInLibraryByContentTypeFilters(contentType, parentKey.Value)
            ? (container.Id, ContentEditingOperationStatus.Success)
            : (null, ContentEditingOperationStatus.NotAllowed);
    }

    private async Task<bool> IsAllowedInLibraryByContentTypeFilters(IContentType contentType, Guid? parentKey)
    {
        IEnumerable<IContentType> filteredContentTypes = [contentType];
        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            filteredContentTypes = await filter.FilterAllowedInLibraryAsync(filteredContentTypes, parentKey);
        }

        return filteredContentTypes.Any();
    }

    /// <inheritdoc/>
    public async Task<Attempt<ContentEditingOperationStatus>> MoveAsync(Guid key, Guid? containerKey, Guid userKey)
        => await HandleElementMoveAsync(key, containerKey, userKey);

    /// <inheritdoc/>
    public async Task<Attempt<ContentEditingOperationStatus>> RestoreAsync(Guid key, Guid? containerKey, Guid userKey)
        => await HandleElementMoveAsync(key, containerKey, userKey, mustBeInRecycleBin: true);

    public async Task<Attempt<ContentEditingOperationStatus>> MoveToRecycleBinAsync(Guid key, Guid userKey)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        IElement? element = await GetAsync(key);
        if (element is null)
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.NotFound);
        }

        if (ContentSettings.DisableUnpublishWhenReferenced
            && _relationService.IsRelated(element.Id, RelationDirectionFilter.Child, null))
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.CannotMoveToRecycleBinWhenReferenced);
        }

        var originalPath = string.Empty;
        Attempt<ContentEditingOperationStatus> moveResult = await MoveLockedAsync(
            scope,
            key,
            Constants.System.RecycleBinElement,
            true,
            userKey,
            (element, eventMessages) =>
            {
                originalPath = element.Path;
                var moveEventInfo = new MoveToRecycleBinEventInfo<IElement>(element, originalPath);
                return new ElementMovingToRecycleBinNotification(moveEventInfo, eventMessages);
            },
            (element, eventMessages) =>
            {
                var moveEventInfo = new MoveToRecycleBinEventInfo<IElement>(element, originalPath);
                return new ElementMovedToRecycleBinNotification(moveEventInfo, eventMessages);
            });

        scope.Complete();

        return moveResult;
    }

    private async Task<Attempt<ContentEditingOperationStatus>> HandleElementMoveAsync(
        Guid key,
        Guid? containerKey,
        Guid userKey,
        bool mustBeInRecycleBin = false)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        IElement? element = await GetAsync(key);
        if (element is null)
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.NotFound);
        }

        if (mustBeInRecycleBin && element.Trashed is false)
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.NotInTrash);
        }

        var parentId = Constants.System.Root;
        if (containerKey.HasValue && containerKey.Value != Guid.Empty)
        {
            EntityContainer? container = await _containerService.GetAsync(containerKey.Value);
            if (container is null)
            {
                scope.Complete();
                return Attempt.Fail(ContentEditingOperationStatus.ParentNotFound);
            }

            if (container.Trashed)
            {
                scope.Complete();
                return Attempt.Fail(ContentEditingOperationStatus.InTrash);
            }

            parentId = container.Id;
        }

        IContentType? contentType = ContentTypeService.Get(element.ContentType.Key);
        if (contentType is null)
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.ContentTypeNotFound);
        }

        // A content type filter could prevent the element from being moved to (or restored at) this destination,
        // consistent with the validation applied when creating an element.
        Guid? targetParentKey = containerKey.HasValue && containerKey.Value != Guid.Empty ? containerKey.Value : null;
        if (await IsAllowedInLibraryByContentTypeFilters(contentType, targetParentKey) is false)
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.NotAllowed);
        }

        var originalPath = element.Path;
        Attempt<ContentEditingOperationStatus> moveResult = await MoveLockedAsync(
            scope,
            key,
            parentId,
            false,
            userKey,
            (elem, eventMessages) =>
            {
                var moveEventInfo = new MoveEventInfo<IElement>(elem, originalPath, containerKey);
                return new ElementMovingNotification(moveEventInfo, eventMessages);
            },
            (elem, eventMessages) =>
            {
                var moveEventInfo = new MoveEventInfo<IElement>(elem, originalPath, containerKey);
                return new ElementMovedNotification(moveEventInfo, eventMessages);
            });

        if (!moveResult.Success)
        {
            return moveResult;
        }

        scope.Complete();
        return Attempt.Succeed(ContentEditingOperationStatus.Success);
    }

    public async Task<Attempt<IElement?, ContentEditingOperationStatus>> CopyAsync(Guid key, Guid? containerKey, Guid userKey)
        => await HandleCopyAsync(key, containerKey, false, false, userKey);

    internal static async Task<bool> UnpublishTrashedElementOnRestore(IElement element, Guid userKey, IElementService elementService, IUserIdKeyResolver userIdKeyResolver, ILogger logger)
    {
        // this only applies to trashed, published elements
        if (element is not { Trashed: true, Published: true })
        {
            return true;
        }

        var userId = await userIdKeyResolver.GetAsync(userKey);
        PublishResult result = elementService.Unpublish(element, "*", userId);

        // we will accept if custom code cancels the unpublish operation here - all other error states should
        // result in a failed move.
        if (result.Success is false && result.Result is not PublishResultType.FailedUnpublishCancelledByEvent)
        {
            logger.LogError("An error occurred while attempting to unpublish an element being moved from the recycle bin. Status was: {unpublishStatus}", result.Result);
            return false;
        }

        return true;
    }

    private async Task<Attempt<ContentEditingOperationStatus>> MoveLockedAsync<TNotification>(
        ICoreScope scope,
        Guid key,
        int parentId,
        bool trash,
        Guid userKey,
        Func<IElement, EventMessages, TNotification> movingNotificationFactory,
        Func<IElement, EventMessages, IStatefulNotification> movedNotificationFactory)
        where TNotification : IStatefulNotification, ICancelableNotification
    {
        IElement? toMove = await GetAsync(key);
        if (toMove is null)
        {
            return Attempt.Fail(ContentEditingOperationStatus.NotFound);
        }

        // Capture original path before any modifications (needed for audit message when trashing)
        var originalPath = toMove.Path;

        if (toMove.ParentId == parentId)
        {
            return Attempt.Succeed(ContentEditingOperationStatus.Success);
        }

        EventMessages eventMessages = _eventMessagesFactory.Get();

        TNotification movingNotification = movingNotificationFactory(toMove,  eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(movingNotification))
        {
            scope.Complete();
            return Attempt.Fail(ContentEditingOperationStatus.CancelledByNotification);
        }

        var unpublishSuccess = await UnpublishTrashedElementOnRestore(toMove, userKey, ContentService, _userIdKeyResolver, _logger);
        if (unpublishSuccess is false)
        {
            return Attempt.Fail(ContentEditingOperationStatus.Unknown);
        }

        // NOTE: as long as the parent ID is correct, the element repo takes care of updating the rest of the
        //       structural node data like path, level, sort orders etc.
        toMove.ParentId = parentId;

        // NOTE: this cast isn't pretty, but it's the best we can do now. the content and media services do something
        //       similar, and at the time of writing this, we are subject to the limitations imposed there.
        ((TreeEntityBase)toMove).Trashed = trash;

        ContentEditingOperationStatus saveResult = await SaveAsync(toMove, userKey);
        if (saveResult is not ContentEditingOperationStatus.Success)
        {
            return Attempt.Fail(saveResult);
        }

        string? auditMessage = trash
            ? $"Moved to recycle bin from parent {originalPath.GetParentIdFromPath()}"
            : null;
        await _auditService.AddAsync(AuditType.Move, userKey, toMove.Id, UmbracoObjectTypes.Element.GetName(), auditMessage);

        scope.Notifications.Publish(new ElementTreeChangeNotification(toMove, TreeChangeTypes.RefreshBranch, eventMessages));

        IStatefulNotification movedNotification = movedNotificationFactory(toMove, eventMessages);
        scope.Notifications.Publish(movedNotification.WithStateFrom(movingNotification));

        return Attempt.Succeed(ContentEditingOperationStatus.Success);
    }

    protected override async Task<IElement?> CopyAsync(IElement element, int newParentId, bool relateToOriginal, bool includeDescendants, Guid userKey)
    {
        Guid? newParentKey;
        if (newParentId is Constants.System.Root)
        {
            newParentKey = Constants.System.RootKey;
        }
        else
        {
            Attempt<Guid> parentKeyAttempt = _idKeyMap.GetKeyForId(newParentId, UmbracoObjectTypes.ElementContainer);
            if (parentKeyAttempt.Success is false)
            {
                return null;
            }

            newParentKey = parentKeyAttempt.Result;
        }

        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        EventMessages eventMessages = _eventMessagesFactory.Get();

        IElement copy = element.DeepCloneWithResetIdentities();
        copy.ParentId = newParentId;

        var copyingNotification = new ElementCopyingNotification(element, copy, newParentKey, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(copyingNotification))
        {
            scope.Complete();
            return null;
        }

        // update published state (copies cannot be published)
        copy.Published = false;

        // update creator and writer IDs
        var userId = await GetUserIdAsync(userKey);
        copy.CreatorId = userId;
        copy.WriterId = userId;

        OperationResult saveResult = ContentService.Save(copy, userId);
        if (saveResult.Success is false)
        {
            scope.Complete();
            return null;
        }

        scope.Notifications.Publish(new ElementTreeChangeNotification(copy, TreeChangeTypes.RefreshBranch, eventMessages));
        scope.Notifications.Publish(
            new ElementCopiedNotification(element, copy, newParentKey, relateToOriginal, eventMessages)
                .WithStateFrom(copyingNotification));

        await _auditService.AddAsync(AuditType.Copy, userKey, element.Id, UmbracoObjectTypes.Element.GetName());

        scope.Complete();

        return copy;
    }

    protected override OperationResult? MoveToRecycleBin(IElement element, int userId)
        => throw new NotImplementedException("Explicitly implemented elsewhere by this service");

    protected override OperationResult? Delete(IElement element, int userId)
        => ContentService.Delete(element, userId);

    // NOTE: We have a custom implementation for Move because ContentEditingServiceBase has no concept of Containers.
    protected override OperationResult? Move(IElement element, int newParentId, bool includeDescendants, int userId) => throw new NotImplementedException();

    private async Task<ContentEditingOperationStatus> SaveAsync(IElement content, Guid userKey)
    {
        try
        {
            var currentUserId = await GetUserIdAsync(userKey);
            OperationResult saveResult = ContentService.Save(content, currentUserId);
            return saveResult.Result switch
            {
                // these are the only result states currently expected from Save
                OperationResultType.Success => ContentEditingOperationStatus.Success,
                OperationResultType.FailedCancelledByEvent => ContentEditingOperationStatus.CancelledByNotification,

                // for any other state we'll return "unknown" so we know that we need to amend this
                _ => ContentEditingOperationStatus.Unknown
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Content save operation failed");
            return ContentEditingOperationStatus.Unknown;
        }
    }

    private async Task<(ContentEditingAndPublishingStatus Status, IEnumerable<string> InvalidPropertyAliases)> SaveAndPublish(IElement content, ISet<string> culturesToPublish, Guid userKey)
    {
        // The cultures to publish must match the content type's variance, or the publish cannot be attempted at all.
        // Checked up-front so the caller gets the reason: the underlying service signals this by throwing, which would
        // otherwise be caught below and reported as an unknown error.
        ContentEditingOperationStatus? invalidCulturesStatus = await ValidateCulturesToPublishAsync(content, culturesToPublish);
        if (invalidCulturesStatus is not null)
        {
            return (EditingStatus(invalidCulturesStatus.Value), Enumerable.Empty<string>());
        }

        try
        {
            var currentUserId = await GetUserIdAsync(userKey);
            PublishResult publishResult = ContentService.SaveAndPublish(content, culturesToPublish.ToArray(), userId: currentUserId);
            if (publishResult.Success)
            {
                return (
                    new ContentEditingAndPublishingStatus
                    {
                        ContentEditingOperationStatus = ContentEditingOperationStatus.Success,
                        ContentPublishingOperationStatus = ContentPublishingOperationStatus.Success,
                    },
                    Enumerable.Empty<string>());
            }

            // Some failures are returned before the element is persisted, so they cannot be reported against the
            // publishing status: doing so would state that the save succeeded when nothing was written at all.
            ContentEditingOperationStatus? nothingPersistedStatus = NothingPersistedStatus(publishResult.Result);
            if (nothingPersistedStatus is not null)
            {
                return (EditingStatus(nothingPersistedStatus.Value), Enumerable.Empty<string>());
            }

            // Any other failure means the publish was rejected after the save took effect, so report the save as
            // successful and let the publishing status carry the reason.
            return (
                new ContentEditingAndPublishingStatus
                {
                    ContentEditingOperationStatus = ContentEditingOperationStatus.Success,
                    ContentPublishingOperationStatus = publishResult.ToContentPublishingOperationStatus(),
                },
                publishResult.InvalidProperties?.Select(property => property.Alias).ToArray() ?? Enumerable.Empty<string>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Content save and publish operation failed");
            return (EditingStatus(ContentEditingOperationStatus.Unknown), Enumerable.Empty<string>());
        }
    }

    private static bool IsAllowedLibraryElement(IContentType contentType)
        => contentType.IsElement && contentType.AllowedInLibrary;
}
