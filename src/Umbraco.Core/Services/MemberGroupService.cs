using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Provides services for managing member groups in Umbraco.
/// </summary>
/// <remarks>
///     This service handles CRUD operations for member groups, which are used to organize
///     and categorize members for access control and content personalization purposes.
/// </remarks>
internal sealed class MemberGroupService : RepositoryService, IMemberGroupService
{
    private readonly IMemberGroupRepository _memberGroupRepository;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberGroupService" /> class.
    /// </summary>
    /// <param name="provider">The core scope provider for managing database transactions.</param>
    /// <param name="loggerFactory">The factory for creating loggers.</param>
    /// <param name="eventMessagesFactory">The factory for creating event messages.</param>
    /// <param name="memberGroupRepository">The repository for member group operations.</param>
    public MemberGroupService(ICoreScopeProvider provider, ILoggerFactory loggerFactory, IEventMessagesFactory eventMessagesFactory, IMemberGroupRepository memberGroupRepository)
        : base(provider, loggerFactory, eventMessagesFactory) =>
        _memberGroupRepository = memberGroupRepository;

    /// <inheritdoc/>
    public async Task<IMemberGroup?> GetByNameAsync(string name, CancellationToken cancellationToken)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IMemberGroup? result = await _memberGroupRepository.GetByNameAsync(name, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<IMemberGroup>> GetByNamesAsync(IEnumerable<string> names, CancellationToken cancellationToken)
    {
        string[] namesA = [.. names.Distinct(StringComparer.Ordinal)];
        if (namesA.Length == 0)
        {
            return [];
        }

        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IEnumerable<IMemberGroup> groups = await _memberGroupRepository.GetByNamesAsync(namesA, cancellationToken);
        scope.Complete();

        // Groups that share a name match the same names, so each name resolves to the first created, as it does alone.
        return groups
            .GroupBy(group => group.Name, StringComparer.OrdinalIgnoreCase)
            .Select(sameName => sameName.MinBy(group => group.Id)!)
            .ToArray();
    }

    /// <inheritdoc/>
    public async Task<IMemberGroup?> GetAsync(Guid key, CancellationToken cancellationToken)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IMemberGroup? result = await _memberGroupRepository.GetAsync(key, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<IMemberGroup>> GetAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken)
    {
        Guid[] keysA = [.. keys];
        if (keysA.Length == 0)
        {
            return [];
        }

        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IEnumerable<IMemberGroup> result = await _memberGroupRepository.GetManyAsync(keysA, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<IMemberGroup>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IEnumerable<IMemberGroup> result = await _memberGroupRepository.GetAllAsync(cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc/>
    public async Task<Attempt<IMemberGroup?, MemberGroupOperationStatus>> CreateAsync(IMemberGroup memberGroup, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(memberGroup.Name))
        {
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CannotHaveEmptyName, null);
        }

        EventMessages eventMessages = EventMessagesFactory.Get();

        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IMemberGroup? existingMemberGroup = await _memberGroupRepository.GetAsync(memberGroup.Key, cancellationToken);
        if (existingMemberGroup is not null)
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.DuplicateKey, null);
        }

        if (await NameIsUsedByAnotherGroupAsync(memberGroup, cancellationToken))
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.DuplicateName, null);
        }

        var savingNotification = new MemberGroupSavingNotification(memberGroup, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CancelledByNotification, null);
        }

        await _memberGroupRepository.SaveAsync(memberGroup, cancellationToken);

        scope.Notifications.Publish(new MemberGroupSavedNotification(memberGroup, eventMessages).WithStateFrom(savingNotification));

        scope.Complete();
        return Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, memberGroup);
    }

    /// <inheritdoc/>
    public async Task<Attempt<IMemberGroup?, MemberGroupOperationStatus>> DeleteAsync(Guid key, CancellationToken cancellationToken)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();

        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IMemberGroup? memberGroup = await _memberGroupRepository.GetAsync(key, cancellationToken);

        if (memberGroup is null)
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.NotFound, null);
        }

        var deletingNotification = new MemberGroupDeletingNotification(memberGroup, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(deletingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CancelledByNotification, null);
        }

        await _memberGroupRepository.DeleteAsync(memberGroup, cancellationToken);

        scope.Notifications.Publish(new MemberGroupDeletedNotification(memberGroup, eventMessages).WithStateFrom(deletingNotification));

        scope.Complete();
        return Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, memberGroup);
    }

    /// <inheritdoc />
    public async Task<Attempt<IMemberGroup?, MemberGroupOperationStatus>> UpdateAsync(IMemberGroup memberGroup, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(memberGroup.Name))
        {
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CannotHaveEmptyName, null);
        }

        EventMessages eventMessages = EventMessagesFactory.Get();

        await using ICoreScope scope = ScopeProvider.CreateCoreScope();

        if (await NameIsUsedByAnotherGroupAsync(memberGroup, cancellationToken))
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.DuplicateName, null);
        }

        var savingNotification = new MemberGroupSavingNotification(memberGroup, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CancelledByNotification, null);
        }

        await _memberGroupRepository.SaveAsync(memberGroup, cancellationToken);

        scope.Notifications.Publish(new MemberGroupSavedNotification(memberGroup, eventMessages).WithStateFrom(savingNotification));

        scope.Complete();
        return Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, memberGroup);
    }

    // Reads the database rather than the repository's cached lookup by name, which can lag a change made on another
    // server, and finds every group with the name rather than the first.
    private async Task<bool> NameIsUsedByAnotherGroupAsync(IMemberGroup memberGroup, CancellationToken cancellationToken)
    {
        IEnumerable<IMemberGroup> groupsWithName = await _memberGroupRepository.GetByNamesAsync([memberGroup.Name!], cancellationToken);
        return groupsWithName.Any(group => group.Key != memberGroup.Key);
    }
}
