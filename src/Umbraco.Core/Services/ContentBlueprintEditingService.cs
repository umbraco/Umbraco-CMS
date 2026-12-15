using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Provides services for creating, updating, and managing content blueprints (templates for content).
/// </summary>
internal sealed class ContentBlueprintEditingService
    : AsyncContentEditingServiceBase<IContent, IContentType, IContentService, IContentTypeService>, IContentBlueprintEditingService
{
    private readonly IContentBlueprintContainerService _containerService;
    private readonly IEventMessagesFactory _eventMessagesFactory;
    private readonly ContentTypeFilterCollection _contentTypeFilters;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentBlueprintEditingService"/> class.
    /// </summary>
    /// <param name="contentService">The content service.</param>
    /// <param name="contentTypeService">The content type service.</param>
    /// <param name="propertyEditorCollection">The collection of property editors.</param>
    /// <param name="dataTypeService">The data type service.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="scopeProvider">The scope provider.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    /// <param name="validationService">The content validation service.</param>
    /// <param name="containerService">The content blueprint container service.</param>
    /// <param name="optionsMonitor">The content settings options monitor.</param>
    /// <param name="relationService">The relation service.</param>
    /// <param name="contentTypeFilters">The content type filter collection.</param>
    /// <param name="languageService">The language service.</param>
    /// <param name="userService">The user service.</param>
    /// <param name="eventMessagesFactory">The event messages factory.</param>
    public ContentBlueprintEditingService(
        IContentService contentService,
        IContentTypeService contentTypeService,
        PropertyEditorCollection propertyEditorCollection,
        IDataTypeService dataTypeService,
        ILogger<AsyncContentEditingServiceBase<IContent, IContentType, IContentService, IContentTypeService>> logger,
        ICoreScopeProvider scopeProvider,
        IUserIdKeyResolver userIdKeyResolver,
        IContentValidationService validationService,
        IContentBlueprintContainerService containerService,
        IOptionsMonitor<ContentSettings> optionsMonitor,
        IRelationService relationService,
        ContentTypeFilterCollection contentTypeFilters,
        ILanguageService languageService,
        IUserService userService,
        IEventMessagesFactory eventMessagesFactory)
        : base(contentService, contentTypeService, propertyEditorCollection, dataTypeService, logger, scopeProvider, userIdKeyResolver, validationService, optionsMonitor, relationService, contentTypeFilters, languageService, userService)
    {
        _containerService = containerService;
        _eventMessagesFactory = eventMessagesFactory;
        _contentTypeFilters = contentTypeFilters;
    }

    /// <inheritdoc />
    public override async Task<IContent?> GetAsync(Guid key) =>
        await ContentService.GetBlueprintByIdAsync(key, CancellationToken.None);

    /// <inheritdoc />
    public async Task<IContent?> GetScaffoldedAsync(Guid key)
    {
        IContent? blueprint = await ContentService.GetBlueprintByIdAsync(key, CancellationToken.None);
        if (blueprint is null)
        {
            return null;
        }

        IContent scaffold = blueprint.DeepCloneWithResetIdentities();

        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        scope.Notifications.Publish(new ContentScaffoldedNotification(blueprint, scaffold, Constants.System.Root, new EventMessages()));
        scope.Complete();

        return scaffold;
    }

    /// <inheritdoc />
    public async Task<Attempt<PagedModel<IContent>?, ContentEditingOperationStatus>> GetPagedByContentTypeAsync(Guid contentTypeKey, int skip, int take)
    {
        IContentType? contentType = await ContentTypeService.GetAsync(contentTypeKey);
        if (contentType is null)
        {
            return Attempt.FailWithStatus<PagedModel<IContent>?, ContentEditingOperationStatus>(ContentEditingOperationStatus.ContentTypeNotFound, null);
        }

        IContent[] blueprints = (await ContentService.GetBlueprintsForContentTypesAsync(CancellationToken.None, contentType.Key)).ToArray();

        var result = new PagedModel<IContent>
        {
            Items = blueprints.Skip(skip).Take(take),
            Total = blueprints.Length,
        };

        return Attempt.SucceedWithStatus<PagedModel<IContent>?, ContentEditingOperationStatus>(ContentEditingOperationStatus.Success, result);
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentCreateResult, ContentEditingOperationStatus>> CreateAsync(ContentBlueprintCreateModel createModel, Guid userKey)
    {
        if (await ValidateCulturesAsync(createModel) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new ContentCreateResult());
        }

        Attempt<ContentCreateResult, ContentEditingOperationStatus> result = await MapCreate<ContentCreateResult>(createModel);
        if (result.Success is false)
        {
            return result;
        }

        IContent blueprint = result.Result.Content!;

        if (await ValidateUniqueNamesAsync(createModel.Variants, blueprint) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.DuplicateName, new ContentCreateResult());
        }

        // Save blueprint
        await SaveAsync(blueprint, userKey);

        return Attempt.SucceedWithStatus(ContentEditingOperationStatus.Success, new ContentCreateResult { Content = blueprint, ValidationResult = result.Result.ValidationResult });
    }

    /// <inheritdoc />
    [Obsolete("Please use the overload taking all parameters. Scheduled for removal in Umbraco 21.")]
    public async Task<Attempt<ContentCreateResult, ContentEditingOperationStatus>> CreateFromContentAsync(Guid contentKey, string name, Guid? key, Guid userKey)
        => await CreateFromContentAsync(contentKey, name, key, null, userKey);

    /// <inheritdoc />
    public async Task<Attempt<ContentCreateResult, ContentEditingOperationStatus>> CreateFromContentAsync(Guid contentKey, string name, Guid? key, Guid? parentKey, Guid userKey)
    {
        IContent? content = await ContentService.GetByIdAsync(contentKey, CancellationToken.None);
        if (content is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, new ContentCreateResult());
        }

        IContentType? contentType = await ContentTypeService.GetAsync(content.ContentTypeId);
        if (contentType is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new ContentCreateResult());
        }

        (int? ParentId, ContentEditingOperationStatus OperationStatus) parent = await TryGetAndValidateParentIdAsync(parentKey, contentType);
        if (parent.OperationStatus is not ContentEditingOperationStatus.Success)
        {
            return Attempt.FailWithStatus(parent.OperationStatus, new ContentCreateResult());
        }

        if (await ValidateUniqueNameAsync(name, content) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.DuplicateName, new ContentCreateResult());
        }

        // Create Blueprint
        IContent blueprint = await ContentService.CreateBlueprintFromContentAsync(content, name, userKey, CancellationToken.None);
        blueprint.ParentId = parent.ParentId ?? Constants.System.Root;

        if (key.HasValue)
        {
            blueprint.Key = key.Value;
        }

        // Save blueprint
        await SaveAsync(blueprint, userKey, content);

        return Attempt.SucceedWithStatus(ContentEditingOperationStatus.Success, new ContentCreateResult { Content = blueprint });
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentUpdateResult, ContentEditingOperationStatus>> UpdateAsync(Guid key, ContentBlueprintUpdateModel updateModel, Guid userKey)
    {
        IContent? blueprint = await GetAsync(key);
        if (blueprint is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, new ContentUpdateResult());
        }

        if (await ValidateUniqueNamesAsync(updateModel.Variants, blueprint) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.DuplicateName, new ContentUpdateResult());
        }

        if (await ValidateCulturesAsync(updateModel) is false)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.InvalidCulture, new ContentUpdateResult { Content = blueprint });
        }

        Attempt<ContentUpdateResult, ContentEditingOperationStatus> result = await MapUpdate<ContentUpdateResult>(blueprint, updateModel);
        if (result.Success is false)
        {
            return Attempt.FailWithStatus(result.Status, result.Result);
        }

        // Save blueprint
        await SaveAsync(blueprint, userKey);

        return Attempt.SucceedWithStatus(ContentEditingOperationStatus.Success, new ContentUpdateResult { Content = blueprint, ValidationResult = result.Result.ValidationResult });
    }

    /// <inheritdoc />
    public async Task<Attempt<IContent?, ContentEditingOperationStatus>> DeleteAsync(Guid key, Guid userKey)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        IContent? blueprint = await GetAsync(key);
        if (blueprint is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, blueprint);
        }

        // Delete blueprint
        await ContentService.DeleteBlueprintAsync(blueprint, userKey, CancellationToken.None);

        scope.Complete();
        return Attempt.SucceedWithStatus<IContent?, ContentEditingOperationStatus>(ContentEditingOperationStatus.Success, blueprint);
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentEditingOperationStatus>> MoveAsync(Guid key, Guid? containerKey, Guid userKey)
    {
        await using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        IContent? toMove = await GetAsync(key);
        if (toMove is null)
        {
            return Attempt.Fail(ContentEditingOperationStatus.NotFound);
        }

        Guid? targetContainerKey = containerKey == Guid.Empty ? null : containerKey;

        var parentId = Constants.System.Root;
        if (targetContainerKey.HasValue)
        {
            EntityContainer? container = await _containerService.GetAsync(targetContainerKey.Value);
            if (container is null)
            {
                return Attempt.Fail(ContentEditingOperationStatus.ParentNotFound);
            }

            parentId = container.Id;
        }

        if (toMove.ParentId == parentId)
        {
            return Attempt.Succeed(ContentEditingOperationStatus.Success);
        }

        IContentType? contentType = await ContentTypeService.GetAsync(toMove.ContentTypeId);
        if (contentType is null)
        {
            return Attempt.Fail(ContentEditingOperationStatus.ContentTypeNotFound);
        }

        if (contentType.IsElement || await IsAllowedForBlueprintsByContentTypeFilters(contentType, targetContainerKey) is false)
        {
            return Attempt.Fail(ContentEditingOperationStatus.NotAllowed);
        }

        EventMessages eventMessages = _eventMessagesFactory.Get();

        // The move info has to be built before the parent is changed, so that it carries the original path.
        var moveEventInfo = new MoveEventInfo<IContent>(toMove, toMove.Path, containerKey);

        var movingNotification = new ContentMovingBlueprintNotification(moveEventInfo, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(movingNotification))
        {
            // Nothing has been written yet, and the scope is not completed, so there is nothing to roll back.
            return Attempt.Fail(ContentEditingOperationStatus.CancelledByNotification);
        }

        // NOTE: as long as the parent ID is correct the document repo takes care of updating the rest of the
        //       structural node data like path, level, sort orders etc.
        toMove.ParentId = parentId;

        await ContentService.MoveBlueprintAsync(toMove, userKey, CancellationToken.None);

        scope.Notifications.Publish(
            new ContentMovedBlueprintNotification(moveEventInfo, eventMessages).WithStateFrom(movingNotification));

        scope.Complete();

        return Attempt.Succeed(ContentEditingOperationStatus.Success);
    }

    /// <inheritdoc />
    protected override IContent New(string name, int parentId, IContentType contentType)
        => new Content(name, parentId, contentType);

    /// <inheritdoc />
    protected override async Task<(int? ParentId, ContentEditingOperationStatus OperationStatus)> TryGetAndValidateParentIdAsync(Guid? parentKey, IContentType contentType)
    {
        if (contentType.IsElement)
        {
            return (null, ContentEditingOperationStatus.NotAllowed);
        }

        if (parentKey.HasValue is false)
        {
            return await IsAllowedForBlueprintsByContentTypeFilters(contentType, null)
                ? (Constants.System.Root, ContentEditingOperationStatus.Success)
                : (null, ContentEditingOperationStatus.NotAllowed);
        }

        EntityContainer? container = await _containerService.GetAsync(parentKey.Value);
        if (container is null)
        {
            return (null, ContentEditingOperationStatus.ParentNotFound);
        }

        // A content type filter could prevent a blueprint of this type from being created under this container.
        return await IsAllowedForBlueprintsByContentTypeFilters(contentType, parentKey.Value)
            ? (container.Id, ContentEditingOperationStatus.Success)
            : (null, ContentEditingOperationStatus.NotAllowed);
    }

    private async Task<bool> IsAllowedForBlueprintsByContentTypeFilters(IContentType contentType, Guid? parentKey)
    {
        IEnumerable<IContentType> filteredContentTypes = [contentType];
        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            filteredContentTypes = await filter.FilterAllowedForBlueprintsAsync(filteredContentTypes, parentKey);
        }

        return filteredContentTypes.Any();
    }

    /// <summary>
    /// Moves the specified content to a new parent. Not supported for blueprints.
    /// </summary>
    /// <param name="content">The content to move.</param>
    /// <param name="parentKey">The key of the new parent, or null for root.</param>
    /// <param name="includeDescendants">Whether to move the descendants along with the content. Not supported for blueprints.</param>
    /// <param name="userKey">The key of the user performing the operation.</param>
    /// <returns>Not supported for blueprints.</returns>
    /// <exception cref="NotImplementedException">Always thrown as this operation is not supported for blueprints.</exception>
    /// <remarks>
    /// Some methods from AsyncContentEditingServiceBase are needed, so we need to inherit from it
    /// but there are others that are not required to be implemented in the case of blueprints.
    /// </remarks>
    protected override Task<ContentEditingOperationStatus> MoveAsync(IContent content, Guid? parentKey, bool includeDescendants, Guid userKey) => throw new NotImplementedException();

    /// <summary>
    /// Copies the specified content to a new parent. Not supported for blueprints.
    /// </summary>
    /// <param name="content">The content to copy.</param>
    /// <param name="parentKey">The key of the new parent.</param>
    /// <param name="relateToOriginal">Whether to relate the copy to the original.</param>
    /// <param name="includeDescendants">Whether to include descendants in the copy.</param>
    /// <param name="userKey">The key of the user performing the operation.</param>
    /// <returns>Not supported for blueprints.</returns>
    /// <exception cref="NotImplementedException">Always thrown as this operation is not supported for blueprints.</exception>
    protected override Task<IContent?> CopyAsync(
        IContent content,
        Guid? parentKey,
        bool relateToOriginal,
        bool includeDescendants,
        Guid userKey) => throw new NotImplementedException();

    /// <summary>
    /// Moves the specified content to the recycle bin. Not supported for blueprints.
    /// </summary>
    /// <param name="content">The content to move to recycle bin.</param>
    /// <param name="userKey">The key of the user performing the operation.</param>
    /// <returns>Not supported for blueprints.</returns>
    /// <exception cref="NotImplementedException">Always thrown as this operation is not supported for blueprints.</exception>
    protected override Task<OperationResult?> MoveToRecycleBinAsync(IContent content, Guid userKey) => throw new NotImplementedException();

    /// <summary>
    /// Deletes the specified content. Not supported for blueprints.
    /// </summary>
    /// <param name="content">The content to delete.</param>
    /// <param name="userKey">The key of the user performing the operation.</param>
    /// <returns>Not supported for blueprints.</returns>
    /// <exception cref="NotImplementedException">Always thrown as this operation is not supported for blueprints.</exception>
    protected override Task<OperationResult?> DeleteAsync(IContent content, Guid userKey) => throw new NotImplementedException();

    /// <summary>
    /// Saves a blueprint with the specified user key.
    /// </summary>
    /// <param name="blueprint">The blueprint to save.</param>
    /// <param name="userKey">The unique identifier of the user performing the save.</param>
    /// <param name="createdFromContent">The optional content item the blueprint was created from.</param>
    private async Task SaveAsync(IContent blueprint, Guid userKey, IContent? createdFromContent = null) =>
        await ContentService.SaveBlueprintAsync(blueprint, createdFromContent, userKey, CancellationToken.None);

    /// <summary>
    /// Validates that the specified name is unique among blueprints of the same content type.
    /// </summary>
    /// <param name="name">The name to validate.</param>
    /// <param name="content">The content item to check against.</param>
    /// <returns><c>true</c> if the name is unique; otherwise, <c>false</c>.</returns>
    private async Task<bool> ValidateUniqueNameAsync(string name, IContent content)
    {
        IEnumerable<IContent> existing = await ContentService.GetBlueprintsForContentTypesAsync(CancellationToken.None, content.ContentType.Key);
        return existing.Any(c => c.Name == name && c.Id != content.Id) is false;
    }

    /// <summary>
    /// Validates that all variant names are unique among blueprints of the same content type.
    /// </summary>
    /// <param name="variants">The variants containing names to validate.</param>
    /// <param name="content">The content item to check against.</param>
    /// <returns><c>true</c> if all names are unique; otherwise, <c>false</c>.</returns>
    private async Task<bool> ValidateUniqueNamesAsync(IEnumerable<VariantModel> variants, IContent content)
    {
        IContent[] existing = (await ContentService.GetBlueprintsForContentTypesAsync(CancellationToken.None, content.ContentType.Key)).ToArray();
        foreach (VariantModel variant in variants)
        {
            if (existing.Any(c => c.GetCultureName(variant.Culture) == variant.Name && c.Id != content.Id))
            {
                return false;
            }
        }

        return true;
    }
}
