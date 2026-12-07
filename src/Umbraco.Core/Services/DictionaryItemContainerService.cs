using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Provides operations for dictionary item containers (folders).
/// </summary>
internal sealed class DictionaryItemContainerService : EntityTypeContainerService<IDictionaryItem, IDictionaryItemContainerRepository>, IDictionaryItemContainerService
{
    private readonly IDictionaryRepository _dictionaryRepository;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryItemContainerService"/> class.
    /// </summary>
    /// <param name="provider">The core scope provider for database operations.</param>
    /// <param name="loggerFactory">The logger factory for creating loggers.</param>
    /// <param name="eventMessagesFactory">The factory for creating event messages.</param>
    /// <param name="entityContainerRepository">The repository for dictionary item containers.</param>
    /// <param name="auditService">The audit service for logging operations.</param>
    /// <param name="entityRepository">The entity repository for general entity operations.</param>
    /// <param name="userIdKeyResolver">The resolver for converting user IDs to keys.</param>
    /// <param name="entityService">The entity service, used to enumerate the descendants of a container.</param>
    /// <param name="dictionaryRepository">The repository for dictionary items.</param>
    public DictionaryItemContainerService(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        IDictionaryItemContainerRepository entityContainerRepository,
        IAuditService auditService,
        IEntityRepository entityRepository,
        IUserIdKeyResolver userIdKeyResolver,
        IEntityService entityService,
        IDictionaryRepository dictionaryRepository)
        : base(provider, loggerFactory, eventMessagesFactory, entityContainerRepository, auditService, entityRepository, userIdKeyResolver, entityService)
        => _dictionaryRepository = dictionaryRepository;

    /// <inheritdoc />
    protected override Guid ContainedObjectType => Constants.ObjectTypes.DictionaryItem;

    /// <inheritdoc />
    protected override UmbracoObjectTypes ContainerObjectType => UmbracoObjectTypes.DictionaryContainer;

    /// <inheritdoc />
    protected override int[] ReadLockIds => [];

    /// <inheritdoc />
    protected override int[] WriteLockIds => [];

    /// <inheritdoc />
    protected override IDictionaryItem? GetContainedEntity(int id) => _dictionaryRepository.GetByNodeId(id);

    /// <inheritdoc />
    protected override void SaveContainedEntity(IDictionaryItem entity) => _dictionaryRepository.Save(entity);

    /// <inheritdoc />
    protected override void PublishContainedEntitiesMovedNotifications(ICoreScope scope, IReadOnlyCollection<MoveEventInfo<IDictionaryItem>> movedEntities, EventMessages eventMessages)
    {
        if (movedEntities.Count > 0)
        {
            scope.Notifications.Publish(new DictionaryItemMovedNotification(movedEntities, eventMessages));
        }
    }
}
