using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.Locking;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Represents the ContentType Service, which is an easy access to operations involving <see cref="IContentType" />
/// </summary>
public class ContentTypeService : AsyncContentTypeServiceBase<IContentTypeRepository, IContentType>, IContentTypeService
{
    private readonly ITemplateService _templateService;
    private readonly IContentService _contentService;
    private readonly IElementService _elementService;
    private readonly IIdKeyMap _idKeyMap;
    private readonly ILogger<ContentTypeService> _logger;
    private readonly ContentTypeFilterCollection _contentTypeFilters;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ContentTypeService" /> class.
    /// </summary>
    /// <param name="provider">The core scope provider.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="eventMessagesFactory">The event messages factory.</param>
    /// <param name="contentService">The content service.</param>
    /// <param name="repository">The content type repository.</param>
    /// <param name="auditService">The audit service.</param>
    /// <param name="entityContainerRepository">The document type container repository.</param>
    /// <param name="entityRepository">The entity repository.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    /// <param name="contentTypeFilters">The content type filter collection.</param>
    /// <param name="templateService">The template service.</param>
    /// <param name="idKeyMap">The ID/key map.</param>
    /// <param name="elementService">The element service.</param>
    public ContentTypeService(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        IContentService contentService,
        IElementService elementService,
        IContentTypeRepository repository,
        IAuditService auditService,
        IDocumentTypeContainerRepository entityContainerRepository,
        IEntityRepository entityRepository,
        IEventAggregator eventAggregator,
        IUserIdKeyResolver userIdKeyResolver,
        ContentTypeFilterCollection contentTypeFilters,
        ITemplateService templateService,
        IIdKeyMap idKeyMap)
        : base(
            provider,
            loggerFactory,
            eventMessagesFactory,
            repository,
            auditService,
            entityContainerRepository,
            entityRepository,
            eventAggregator,
            userIdKeyResolver,
            contentTypeFilters)
    {
        _templateService = templateService;
        _contentService = contentService;
        _elementService = elementService;
        _idKeyMap = idKeyMap;
        _logger = loggerFactory.CreateLogger<ContentTypeService>();
        _contentTypeFilters = contentTypeFilters;
    }

    /// <inheritdoc />
    protected override int[] ReadLockIds => ContentTypeLocks.ReadLockIds;

    /// <inheritdoc />
    protected override int[] WriteLockIds => ContentTypeLocks.WriteLockIds;

    /// <inheritdoc />
    protected override Guid ContainedObjectType => Constants.ObjectTypes.DocumentType;

    /// <inheritdoc />
    public async Task<PagedModel<IContentType>> GetAllAllowedForBlueprintsAsync(Guid? parentKey, int skip, int take)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);

        IEnumerable<IContentType> contentTypes = (await Repository.GetManyAsync(Array.Empty<Guid>(), CancellationToken.None))
            .Where(contentType => contentType.IsElement is false);

        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            contentTypes = await filter.FilterAllowedForBlueprintsAsync(contentTypes, parentKey);
        }

        IContentType[] materialized = contentTypes.ToArray();

        return new PagedModel<IContentType>
        {
            Total = materialized.Length,
            Items = materialized.Skip(skip).Take(take),
        };
    }

    /// <summary>
    ///     Gets the content service.
    /// </summary>
    /// <summary>
    ///     Gets all property type aliases across content, media and member types.
    /// </summary>
    /// <returns>All property type aliases.</returns>
    /// <remarks>Beware! Works across content, media and member types.</remarks>
    public IEnumerable<string> GetAllPropertyTypeAliases()
    {
        using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
        {
            // that one is special because it works across content, media and member types
            scope.ReadLock(Constants.Locks.ContentTypes, Constants.Locks.MediaTypes, Constants.Locks.MemberTypes);
            return Repository.GetAllPropertyTypeAliases();
        }
    }

    /// <summary>
    ///     Gets all content type aliases across content, media and member types.
    /// </summary>
    /// <param name="guids">Optional object types guid to restrict to content, and/or media, and/or member types.</param>
    /// <returns>All content type aliases.</returns>
    /// <remarks>Beware! Works across content, media and member types.</remarks>
    public IEnumerable<string> GetAllContentTypeAliases(params Guid[] guids)
    {
        using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
        {
            // that one is special because it works across content, media and member types
            scope.ReadLock(Constants.Locks.ContentTypes, Constants.Locks.MediaTypes, Constants.Locks.MemberTypes);
            return Repository.GetAllContentTypeAliases(guids);
        }
    }

    /// <summary>
    ///     Gets all content type id for aliases across content, media and member types.
    /// </summary>
    /// <param name="aliases">Aliases to look for.</param>
    /// <returns>All content type ids.</returns>
    /// <remarks>Beware! Works across content, media and member types.</remarks>
    public IEnumerable<int> GetAllContentTypeIds(string[] aliases)
    {
        using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
        {
            // that one is special because it works across content, media and member types
            scope.ReadLock(Constants.Locks.ContentTypes, Constants.Locks.MediaTypes, Constants.Locks.MemberTypes);
            return Repository.GetAllContentTypeIds(aliases);
        }
    }

    /// <inheritdoc />
    public async Task<Attempt<Guid?, ContentTypeOperationStatus>> CreateTemplateAsync(
        Guid contentTypeKey,
        string templateName,
        string templateAlias,
        bool isDefaultTemplate,
        Guid userKey)
    {
        IContentType? contentType = await GetAsync(contentTypeKey);
        if (contentType is null)
        {
            return Attempt<Guid?, ContentTypeOperationStatus>.Fail(ContentTypeOperationStatus.NotFound);
        }

        Attempt<ITemplate?, TemplateOperationStatus> templateResult =
            await _templateService.CreateForContentTypeAsync(templateName, templateAlias, contentType.Alias, userKey, CancellationToken.None);
        if (templateResult.Success is false)
        {
            return Attempt<Guid?, ContentTypeOperationStatus>.Fail(
                templateResult.Status switch
                {
                    TemplateOperationStatus.CancelledByNotification => ContentTypeOperationStatus
                        .CancelledByNotification,
                    TemplateOperationStatus.InvalidAlias => ContentTypeOperationStatus.InvalidTemplateAlias,
                    TemplateOperationStatus.DuplicateAlias => ContentTypeOperationStatus.DuplicateTemplateAlias,
                    _ => ContentTypeOperationStatus.Unknown,
                });
        }

        ITemplate template = templateResult.Result!;
        contentType.AllowedTemplates = [..contentType.AllowedTemplates ?? [], template];
        if (isDefaultTemplate)
        {
            contentType.DefaultTemplateId = template.Id;
        }

        Attempt<ContentTypeOperationStatus> updateContentTypeResult = await UpdateAsync(contentType, userKey);

        return updateContentTypeResult.Success
            ? Attempt<Guid?, ContentTypeOperationStatus>.Succeed(ContentTypeOperationStatus.Success, template.Key)
            : Attempt<Guid?, ContentTypeOperationStatus>.Fail(updateContentTypeResult.Result);
    }

    /// <inheritdoc />
    protected override async Task<bool> DeleteItemsOfTypesAsync(IEnumerable<int> typeIds)
    {
        await using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            var typeIdsA = typeIds.ToArray();

            var typeKeys = new List<Guid>();
            foreach (int typeId in typeIdsA)
            {
                Attempt<Guid> keyAttempt = await _idKeyMap.GetKeyForIdAsync(typeId, UmbracoObjectTypes.DocumentType);
                if (keyAttempt.Success)
                {
                    typeKeys.Add(keyAttempt.Result);
                }
                else
                {
                    // Dropping it silently would leave content of that type behind while the caller is told the
                    // delete succeeded.
                    _logger.LogWarning(
                        "Could not resolve a key for content type {ContentTypeId}; its content was not deleted.",
                        typeId);
                }
            }

            if (typeKeys.Count > 0)
            {
                Attempt<ContentDeleteOfTypesOperationStatus> contentResult = await _contentService.DeleteOfTypesAsync(typeKeys, Constants.Security.SuperUserKey, CancellationToken.None);
                if (contentResult.Result is ContentDeleteOfTypesOperationStatus.CancelledByNotification)
                {
                    return false;
                }

                await _contentService.DeleteBlueprintsOfTypesAsync(typeKeys, Constants.Security.SuperUserKey, CancellationToken.None);

                Attempt<ContentDeleteOfTypesOperationStatus> elementResult = await _elementService.DeleteOfTypesAsync(typeKeys, Constants.Security.SuperUserKey, CancellationToken.None);
                if (elementResult.Result is ContentDeleteOfTypesOperationStatus.CancelledByNotification)
                {
                    return false;
                }
            }

            scope.Complete();
            return true;
        }
    }

    #region Notifications

    /// <inheritdoc />
    protected override SavingNotification<IContentType> GetSavingNotification(
        IContentType item,
        EventMessages eventMessages) => new ContentTypeSavingNotification(item, eventMessages);

    /// <inheritdoc />
    protected override SavingNotification<IContentType> GetSavingNotification(
        IEnumerable<IContentType> items,
        EventMessages eventMessages) => new ContentTypeSavingNotification(items, eventMessages);

    /// <inheritdoc />
    protected override SavedNotification<IContentType> GetSavedNotification(
        IContentType item,
        EventMessages eventMessages) => new ContentTypeSavedNotification(item, eventMessages);

    /// <inheritdoc />
    protected override SavedNotification<IContentType> GetSavedNotification(
        IEnumerable<IContentType> items,
        EventMessages eventMessages) => new ContentTypeSavedNotification(items, eventMessages);

    /// <inheritdoc />
    protected override DeletingNotification<IContentType> GetDeletingNotification(
        IContentType item,
        EventMessages eventMessages) => new ContentTypeDeletingNotification(item, eventMessages);

    /// <inheritdoc />
    protected override DeletingNotification<IContentType> GetDeletingNotification(
        IEnumerable<IContentType> items,
        EventMessages eventMessages) => new ContentTypeDeletingNotification(items, eventMessages);

    /// <inheritdoc />
    protected override DeletedNotification<IContentType> GetDeletedNotification(
        IEnumerable<IContentType> items,
        EventMessages eventMessages) => new ContentTypeDeletedNotification(items, eventMessages);

    /// <inheritdoc />
    protected override MovingNotification<IContentType> GetMovingNotification(
        MoveEventInfo<IContentType> moveInfo,
        EventMessages eventMessages) => new ContentTypeMovingNotification(moveInfo, eventMessages);

    /// <inheritdoc />
    protected override MovedNotification<IContentType> GetMovedNotification(
        IEnumerable<MoveEventInfo<IContentType>> moveInfo, EventMessages eventMessages) =>
        new ContentTypeMovedNotification(moveInfo, eventMessages);

    /// <inheritdoc />
    protected override ContentTypeChangeNotification<IContentType> GetContentTypeChangedNotification(
        IEnumerable<ContentTypeChange<IContentType>> changes, EventMessages eventMessages) =>
        new ContentTypeChangedNotification(changes, eventMessages);

    /// <inheritdoc />
    protected override ContentTypeRefreshNotification<IContentType> GetContentTypeRefreshedNotification(
        IEnumerable<ContentTypeChange<IContentType>> changes, EventMessages eventMessages) =>
        new ContentTypeRefreshedNotification(changes, eventMessages);

    #endregion
}
