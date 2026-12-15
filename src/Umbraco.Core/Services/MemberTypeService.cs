using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Provides services for managing member types in Umbraco.
/// </summary>
/// <remarks>
///     This service handles operations for member types, which define the structure and properties
///     available for members in the system. It extends the base content type service functionality
///     with member-specific behavior.
/// </remarks>
public class MemberTypeService : AsyncContentTypeServiceBase<IMemberTypeRepository, IMemberType>, IMemberTypeService
{
    private readonly IMemberTypeRepository _memberTypeRepository;
    private readonly IIdKeyMap _idKeyMap;
    private readonly ILogger<MemberTypeService> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberTypeService" /> class.
    /// </summary>
    /// <param name="provider">The core scope provider for managing database transactions.</param>
    /// <param name="loggerFactory">The factory for creating loggers.</param>
    /// <param name="eventMessagesFactory">The factory for creating event messages.</param>
    /// <param name="memberService">The member service for member-related operations.</param>
    /// <param name="memberTypeRepository">The repository for member type operations.</param>
    /// <param name="auditService">The service for audit logging.</param>
    /// <param name="entityContainerRepository">The repository for member type container operations.</param>
    /// <param name="entityRepository">The repository for entity operations.</param>
    /// <param name="eventAggregator">The event aggregator for publishing notifications.</param>
    /// <param name="userIdKeyResolver">The resolver for converting user keys to IDs.</param>
    /// <param name="contentTypeFilters">The collection of content type filters.</param>
    /// <param name="idKeyMap">The id/key map, which resolves the member type ids the deletion hook receives.</param>
    public MemberTypeService(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        IMemberService memberService,
        IMemberTypeRepository memberTypeRepository,
        IAuditService auditService,
        IMemberTypeContainerRepository entityContainerRepository,
        IEntityRepository entityRepository,
        IEventAggregator eventAggregator,
        IUserIdKeyResolver userIdKeyResolver,
        ContentTypeFilterCollection contentTypeFilters,
        IIdKeyMap idKeyMap)
        : base(
            provider,
            loggerFactory,
            eventMessagesFactory,
            memberTypeRepository,
            auditService,
            entityContainerRepository,
            entityRepository,
            eventAggregator,
            userIdKeyResolver,
            contentTypeFilters)
    {
        MemberService = memberService;
        _memberTypeRepository = memberTypeRepository;
        _idKeyMap = idKeyMap;
        _logger = loggerFactory.CreateLogger<MemberTypeService>();
    }

    // beware! order is important to avoid deadlocks
    /// <inheritdoc />
    protected override int[] ReadLockIds { get; } = { Constants.Locks.MemberTypes };

    /// <inheritdoc />
    protected override int[] WriteLockIds { get; } = { Constants.Locks.MemberTree, Constants.Locks.MemberTypes };

    /// <inheritdoc />
    protected override Guid ContainedObjectType => Constants.ObjectTypes.MemberType;

    /// <summary>
    ///     Gets the member service used for member-related operations.
    /// </summary>
    private IMemberService MemberService { get; }

    /// <summary>
    ///     Gets the alias of the default member type.
    /// </summary>
    /// <returns>
    ///     The alias of the member type named "Member" if it exists; otherwise, the alias of the first available member type.
    /// </returns>
    /// <exception cref="InvalidOperationException">Thrown when no member types are available in the system.</exception>
    public string GetDefault()
    {
        using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
        {
            scope.ReadLock(ReadLockIds);

            using (IEnumerator<IMemberType> e = _memberTypeRepository.GetManyAsync(Array.Empty<int>(), CancellationToken.None).GetAwaiter().GetResult().GetEnumerator())
            {
                if (e.MoveNext() == false)
                {
                    throw new InvalidOperationException("No member types could be resolved");
                }

                var first = e.Current.Alias;
                var current = true;
                while (e.Current.Alias.InvariantEquals("Member") == false && (current = e.MoveNext()))
                {
                }

                return current ? e.Current.Alias : first;
            }
        }
    }

    /// <summary>
    ///     Deletes all members that use the specified member type IDs.
    /// </summary>
    /// <param name="typeIds">The IDs of the member types whose members should be deleted.</param>
    protected override async Task<bool> DeleteItemsOfTypesAsync(IEnumerable<int> typeIds)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();

        var typeKeys = new List<Guid>();
        foreach (int typeId in typeIds)
        {
            Attempt<Guid> keyAttempt = await _idKeyMap.GetKeyForIdAsync(typeId, UmbracoObjectTypes.MemberType);
            if (keyAttempt.Success)
            {
                typeKeys.Add(keyAttempt.Result);
            }
            else
            {
                // Dropping it silently would leave members of that type behind while the caller is told the
                // delete succeeded.
                _logger.LogWarning(
                    "Could not resolve a key for member type {MemberTypeId}; its members were not deleted.",
                    typeId);
            }
        }

        if (typeKeys.Count > 0)
        {
            Attempt<ContentDeleteOfTypesOperationStatus> result = await MemberService.DeleteOfTypesAsync(typeKeys, Constants.Security.SuperUserKey, CancellationToken.None);
            if (result.Result is ContentDeleteOfTypesOperationStatus.CancelledByNotification)
            {
                return false;
            }

            if (result.Success is false)
            {
                _logger.LogWarning(
                    "Members of member types {MemberTypeKeys} were not deleted: {Status}.",
                    typeKeys,
                    result.Result);
            }
        }

        scope.Complete();
        return true;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Unlike document and media types, members are a flat list, so all member types are allowed at root.
    /// </remarks>
    protected override Task<IEnumerable<IMemberType>> GetAllowedAtRootCandidatesAsync()
        => _memberTypeRepository.GetManyAsync(Array.Empty<int>(), CancellationToken.None);

    /// <inheritdoc />
    /// <remarks>
    /// Unlike document and media types, allowed children (and therefore parents) are not defined for member types.
    /// </remarks>
    protected override Task<IEnumerable<Guid>> PerformGetAllowedParentKeysAsync(Guid key) => Task.FromResult(Enumerable.Empty<Guid>());

    #region Notifications

    /// <inheritdoc />
    protected override SavingNotification<IMemberType> GetSavingNotification(
        IMemberType item,
        EventMessages eventMessages) => new MemberTypeSavingNotification(item, eventMessages);

    /// <inheritdoc />
    protected override SavingNotification<IMemberType> GetSavingNotification(
        IEnumerable<IMemberType> items,
        EventMessages eventMessages) => new MemberTypeSavingNotification(items, eventMessages);

    /// <inheritdoc />
    protected override SavedNotification<IMemberType> GetSavedNotification(
        IMemberType item,
        EventMessages eventMessages) => new MemberTypeSavedNotification(item, eventMessages);

    /// <inheritdoc />
    protected override SavedNotification<IMemberType> GetSavedNotification(
        IEnumerable<IMemberType> items,
        EventMessages eventMessages) => new MemberTypeSavedNotification(items, eventMessages);

    /// <inheritdoc />
    protected override DeletingNotification<IMemberType> GetDeletingNotification(
        IMemberType item,
        EventMessages eventMessages) => new MemberTypeDeletingNotification(item, eventMessages);

    /// <inheritdoc />
    protected override DeletingNotification<IMemberType> GetDeletingNotification(
        IEnumerable<IMemberType> items,
        EventMessages eventMessages) => new MemberTypeDeletingNotification(items, eventMessages);

    /// <inheritdoc />
    protected override DeletedNotification<IMemberType> GetDeletedNotification(
        IEnumerable<IMemberType> items,
        EventMessages eventMessages) => new MemberTypeDeletedNotification(items, eventMessages);

    /// <inheritdoc />
    protected override MovingNotification<IMemberType> GetMovingNotification(
        MoveEventInfo<IMemberType> moveInfo,
        EventMessages eventMessages) => new MemberTypeMovingNotification(moveInfo, eventMessages);

    /// <inheritdoc />
    protected override MovedNotification<IMemberType> GetMovedNotification(
        IEnumerable<MoveEventInfo<IMemberType>> moveInfo, EventMessages eventMessages) =>
        new MemberTypeMovedNotification(moveInfo, eventMessages);

    /// <inheritdoc />
    protected override ContentTypeChangeNotification<IMemberType> GetContentTypeChangedNotification(
        IEnumerable<ContentTypeChange<IMemberType>> changes, EventMessages eventMessages) =>
        new MemberTypeChangedNotification(changes, eventMessages);

    /// <inheritdoc />
    protected override ContentTypeRefreshNotification<IMemberType> GetContentTypeRefreshedNotification(
        IEnumerable<ContentTypeChange<IMemberType>> changes, EventMessages eventMessages) =>
        new MemberTypeRefreshedNotification(changes, eventMessages);

    #endregion
}
