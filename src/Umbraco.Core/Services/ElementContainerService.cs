using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

internal sealed class ElementContainerService : EntityTypeContainerService<IElement, IElementContainerRepository>, IElementContainerService
{
    private readonly IElementContainerRepository _entityContainerRepository;
    private readonly IEntityRepository _entityRepository;
    private readonly IElementRepository _elementRepository;
    private readonly IElementService _elementService;
    private readonly IOptionsMonitor<ContentSettings> _contentSettingsOptions;
    private readonly IRelationService _relationService;
    private readonly ITrackedReferencesService _trackedReferencesService;
    private readonly ILogger<ElementContainerService> _logger;

    public ElementContainerService(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        IElementContainerRepository entityContainerRepository,
        IAuditService auditService,
        IEntityRepository entityRepository,
        IUserIdKeyResolver userIdKeyResolver,
        IEntityService entityService,
        IElementRepository elementRepository,
        IElementService elementService,
        IOptionsMonitor<ContentSettings> contentSettingsOptions,
        IRelationService relationService,
        ITrackedReferencesService trackedReferencesService,
        ILogger<ElementContainerService> logger)
        : base(provider, loggerFactory, eventMessagesFactory, entityContainerRepository, auditService, entityRepository, userIdKeyResolver, entityService)
    {
        _entityContainerRepository = entityContainerRepository;
        _entityRepository = entityRepository;
        _elementRepository = elementRepository;
        _elementService = elementService;
        _contentSettingsOptions = contentSettingsOptions;
        _relationService = relationService;
        _trackedReferencesService = trackedReferencesService;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<Attempt<EntityContainerOperationStatus>> RestoreAsync(Guid key, Guid? parentKey, Guid userKey)
        => await HandleMoveAsync(key, parentKey, userKey, mustBeInRecycleBin: true);

    public async Task<Attempt<EntityContainerOperationStatus>> MoveToRecycleBinAsync(Guid key, Guid userKey)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        if (_contentSettingsOptions.CurrentValue.DisableUnpublishWhenReferenced)
        {
            Attempt<PagedModel<RelationItemModel>, GetReferencesOperationStatus> referencedDescendants = await _trackedReferencesService
                .GetPagedDescendantsInReferencesAsync(key, UmbracoObjectTypes.ElementContainer, 0, 1, filterMustBeIsDependency: true);

            if (referencedDescendants.Result.Total > 0)
            {
                scope.Complete();
                return Attempt.Fail(EntityContainerOperationStatus.HasReferencedDescendants);
            }
        }

        var originalPath = string.Empty;
        Attempt<EntityContainerOperationStatus> moveResult = await MoveLockedAsync(
            scope,
            key,
            Constants.System.RecycleBinElement,
            Constants.System.RecycleBinElementPathPrefix,
            0,
            true,
            userKey,
            _ => EntityContainerOperationStatus.Success,
            (container, eventMessages) =>
            {
                originalPath = container.Path;
                var moveEventInfo = new MoveToRecycleBinEventInfo<EntityContainer>(container, originalPath);
                return new EntityContainerMovingToRecycleBinNotification(moveEventInfo, eventMessages);
            },
            (container, eventMessages) =>
            {
                var moveEventInfo = new MoveToRecycleBinEventInfo<EntityContainer>(container, originalPath);
                return new EntityContainerMovedToRecycleBinNotification(moveEventInfo, eventMessages);
            });

        // Only complete the scope when the move succeeded. A failure part way through rewriting the descendants
        // must roll back, or the subtree is left with a mix of old and new paths.
        if (moveResult.Success)
        {
            scope.Complete();
        }

        return moveResult;
    }

    public async Task<Attempt<EntityContainer?, EntityContainerOperationStatus>> DeleteFromRecycleBinAsync(Guid key, Guid userKey)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        Attempt<EntityContainer?, EntityContainerOperationStatus> deleteResult = await DeleteLockedAsync(
            scope,
            key,
            userKey,
            ContainerDeleteMode.FromRecycleBin);

        scope.Complete();
        return deleteResult;
    }

    /// <inheritdoc />
    public override async Task<Attempt<EntityContainer?, EntityContainerOperationStatus>> DeleteAsync(Guid id, Guid userKey)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        Attempt<EntityContainer?, EntityContainerOperationStatus> deleteResult = await DeleteLockedAsync(
            scope,
            id,
            userKey,
            ContainerDeleteMode.Direct);

        scope.Complete();
        return deleteResult;
    }

    /// <inheritdoc/>
    public Task<Attempt<EntityContainerOperationStatus>> EmptyRecycleBinAsync(Guid userKey)
        => EmptyRecycleBinAsync(userKey, DescendantsIteratorPageSize);

    // internal so tests can use a smaller page size
    internal async Task<Attempt<EntityContainerOperationStatus>> EmptyRecycleBinAsync(Guid userKey, int pageSize)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.ElementTree);

        EventMessages eventMessages = EventMessagesFactory.Get();

        // fire the emptying notification and handle cancellation
        var emptyingNotification = new ElementEmptyingRecycleBinNotification(eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(emptyingNotification))
        {
            return Attempt.Fail(EntityContainerOperationStatus.CancelledByNotification);
        }

        // query root elements in recycle bin and fire deleting notification (cancelable)
        PagedModel<IElement> rootElementsPage = await _elementRepository.GetChildrenAsync(
            Constants.System.RecycleBinElementKey, 0, int.MaxValue, propertyAliases: null, Ordering.By("sortOrder"), CancellationToken.None);
        IElement[] rootElements = [.. rootElementsPage.Items];

        var deletingNotification = new ElementDeletingNotification(rootElements, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(deletingNotification))
        {
            return Attempt.Fail(EntityContainerOperationStatus.CancelledByNotification);
        }

        List<IElement> deletedElements = await DeleteDescendantsLockedAsync(Constants.System.RecycleBinElementKey, UmbracoObjectTypes.ElementRecycleBin, scope, eventMessages, pageSize);

        await AuditAsync(AuditType.Delete, userKey, Constants.System.RecycleBinElement, "Recycle bin emptied");

        // fire the deleted notification
        scope.Notifications.Publish(new ElementEmptiedRecycleBinNotification(eventMessages).WithStateFrom(emptyingNotification));

        scope.Notifications.Publish(new ElementTreeChangeNotification(deletedElements, TreeChangeTypes.Remove, eventMessages));

        scope.Complete();
        return Attempt.Succeed(EntityContainerOperationStatus.Success);
    }

    /// <inheritdoc />
    protected override Task<IElement?> GetContainedEntityAsync(IEntitySlim descendant) => _elementRepository.GetAsync(descendant.Key, CancellationToken.None);

    /// <inheritdoc />
    protected override Task SaveContainedEntityAsync(IElement entity) => _elementRepository.SaveAsync(entity, CancellationToken.None);

    /// <inheritdoc />
    protected override async Task<EntityContainerOperationStatus> PrepareContainedEntityForMoveAsync(IElement entity, bool trash, Guid userKey)
    {
        // make sure the element is unpublished if it is moved from trash
        var unpublishSuccess = await ElementEditingService.UnpublishTrashedElementOnRestore(entity, userKey, _elementService, _logger);
        if (unpublishSuccess is false)
        {
            return EntityContainerOperationStatus.Unknown;
        }

        // NOTE: this cast isn't pretty, but it's the best we can do now. the content and media services do something
        //       similar, and at the time of writing this, we are subject to the limitations imposed there.
        ((TreeEntityBase)entity).Trashed = trash;

        return EntityContainerOperationStatus.Success;
    }

    /// <inheritdoc />
    protected override void PublishContainedEntitiesMovedNotifications(ICoreScope scope, IReadOnlyCollection<MoveEventInfo<IElement>> movedEntities, EventMessages eventMessages)
        => scope.Notifications.Publish(new ElementTreeChangeNotification(
            movedEntities.Select(movedEntity => movedEntity.Entity).ToArray(),
            TreeChangeTypes.RefreshNode,
            eventMessages));

    private async Task<Attempt<EntityContainer?, EntityContainerOperationStatus>> DeleteLockedAsync(
        ICoreScope scope,
        Guid key,
        Guid userKey,
        ContainerDeleteMode mode)
    {
        EntityContainer? container = _entityContainerRepository.Get(key);
        if (container is null)
        {
            return Attempt.FailWithStatus<EntityContainer?, EntityContainerOperationStatus>(EntityContainerOperationStatus.NotFound, null);
        }

        if (mode is ContainerDeleteMode.FromRecycleBin && container.Trashed is false)
        {
            return Attempt.FailWithStatus<EntityContainer?, EntityContainerOperationStatus>(EntityContainerOperationStatus.NotInTrash, container);
        }

        // 'container' here does not know about its children, so we need
        // to get it again from the entity repository, as a light entity
        if (mode is ContainerDeleteMode.Direct && _entityRepository.Get(container.Id)?.HasChildren is true)
        {
            return Attempt.FailWithStatus<EntityContainer?, EntityContainerOperationStatus>(EntityContainerOperationStatus.NotEmpty, container);
        }

        EventMessages eventMessages = EventMessagesFactory.Get();

        // fire the deleting notification and handle cancellation
        var deletingNotification = new EntityContainerDeletingNotification(container, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(deletingNotification))
        {
            return Attempt.FailWithStatus<EntityContainer?, EntityContainerOperationStatus>(EntityContainerOperationStatus.CancelledByNotification, container);
        }

        List<IElement> deletedElements = mode is ContainerDeleteMode.Direct
            ? []
            : await DeleteDescendantsLockedAsync(container.Key, UmbracoObjectTypes.ElementContainer, scope, eventMessages);

        await DeleteContainerRelationsAsync(container);
        _entityContainerRepository.Delete(container);

        await AuditAsync(AuditType.Delete, userKey, container.Id);

        // fire the deleted notification
        scope.Notifications.Publish(new EntityContainerDeletedNotification(container, eventMessages).WithStateFrom(deletingNotification));
        scope.Notifications.Publish(new ElementTreeChangeNotification(deletedElements, TreeChangeTypes.Remove, eventMessages));

        return Attempt.SucceedWithStatus<EntityContainer?, EntityContainerOperationStatus>(EntityContainerOperationStatus.Success, container);
    }

    private async Task<List<IElement>> DeleteDescendantsLockedAsync(Guid key, UmbracoObjectTypes objectType, ICoreScope scope, EventMessages eventMessages, int pageSize = DescendantsIteratorPageSize)
    {
        var deletedElements = new List<IElement>();

        // Order by path descending to ensure children are deleted before parents
        var pathDescendingOrdering = Ordering.By("Path", Direction.Descending);

        // Use path as a cursor to track progress - this avoids skip/take pagination issues
        // when some items are skipped due to being referenced
        string? lastProcessedPath = null;

        // Track paths of items that couldn't be deleted (referenced items)
        // so we can skip deleting containers that are ancestors of these items
        var protectedPaths = new List<string>();

        while (true)
        {
            // Build filter: path less than the last processed path (if any) for cursor-based pagination
            var pathCursor = lastProcessedPath;
            IQuery<IUmbracoEntity>? filter = pathCursor is null
                ? null
                : Query<IUmbracoEntity>().Where(d => d.Path.SqlLessThan(pathCursor));

            IEntitySlim[] descendants = EntityService.GetPagedDescendants(
                key,
                objectType,
                [UmbracoObjectTypes.ElementContainer, UmbracoObjectTypes.Element],
                0,
                pageSize,
                out _,
                filter: filter,
                ordering: pathDescendingOrdering).ToArray();

            if (descendants.Length == 0)
            {
                break;
            }

            foreach (IEntitySlim descendant in descendants)
            {
                // Skip deleting containers that are ancestors of protected (referenced) items
                if (descendant.NodeObjectType == Constants.ObjectTypes.ElementContainer
                    && protectedPaths.Any(p => p.StartsWith(descendant.Path + ",")))
                {
                    continue;
                }

                // Check if referenced before fetching the full entity
                if (_contentSettingsOptions.CurrentValue.DisableDeleteWhenReferenced
                    && await _relationService.IsRelatedAsync(descendant.Id, RelationDirectionFilter.Child, null))
                {
                    protectedPaths.Add(descendant.Path);
                    continue;
                }

                IUmbracoEntity deletedEntity = await DeleteItemAsync(scope, descendant, eventMessages);
                if (deletedEntity is IElement deletedElement)
                {
                    deletedElements.Add(deletedElement);
                }
            }

            // Track the smallest path we've seen (last in descending order) as cursor for next iteration
            lastProcessedPath = descendants[^1].Path;
        }

        return deletedElements;
    }

    private async Task<IUmbracoEntity> DeleteItemAsync(ICoreScope scope, IEntitySlim descendant, EventMessages eventMessages)
    {
        if (descendant.NodeObjectType == Constants.ObjectTypes.ElementContainer)
        {
            await DeleteContainerRelationsAsync(descendant);
            EntityContainer descendantContainer = _entityContainerRepository.Get(descendant.Id)
                                                  ?? throw new InvalidOperationException($"Descendant container with ID {descendant.Id} was not found.");
            _entityContainerRepository.Delete(descendantContainer);
            scope.Notifications.Publish(new EntityContainerDeletedNotification(descendantContainer, eventMessages));
            return descendantContainer;
        }

        IElement descendantElement = await _elementRepository.GetAsync(descendant.Key, CancellationToken.None)
                                     ?? throw new InvalidOperationException($"Descendant element with ID {descendant.Id} was not found.");
        await _elementRepository.DeleteAsync(descendantElement, CancellationToken.None);
        scope.Notifications.Publish(new ElementDeletedNotification(descendantElement, eventMessages));
        return descendantElement;
    }

    private async Task DeleteContainerRelationsAsync(IEntity container)
    {
        // Even though a container is in the recycle bin, it can still be both parent and child in one or
        // more relations - for example:
        // - Parent to an element that is also in the bin (for restoring the element).
        // - Child to the original location in the elements tree (for restoring the container itself).
        // Before the container can be deleted, the relations must be cleaned up.
        IEnumerable<IRelation> relations = await _relationService.GetByParentOrChildIdAsync(container.Id);
        foreach (IRelation relation in relations)
        {
            await _relationService.DeleteRelationAsync(relation);
        }
    }

    protected override Guid ContainedObjectType => Constants.ObjectTypes.Element;

    protected override UmbracoObjectTypes ContainerObjectType => UmbracoObjectTypes.ElementContainer;

    protected override int[] ReadLockIds => new [] { Constants.Locks.ElementTree };

    protected override int[] WriteLockIds => ReadLockIds;

    private enum ContainerDeleteMode
    {
        // Direct delete of a container that is not in the recycle bin; the container must be empty and its
        // descendants are left untouched.
        Direct,

        // Delete of a container that has been moved to the recycle bin; the container and all of its
        // descendants are removed.
        FromRecycleBin,
    }
}
