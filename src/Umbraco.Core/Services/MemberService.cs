using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Implements the member service.
/// </summary>
public class MemberService : RepositoryService, IMemberService
{
    private readonly IAsyncMemberRepository _memberRepository;
    private readonly IAsyncMemberGroupRepository _memberGroupRepository;
    private readonly IMemberTypeRepository _memberTypeRepository;
    private readonly IMemberGroupService _memberGroupService;
    private readonly IAuditService _auditService;
    private readonly IUserIdKeyResolver _userIdKeyResolver;
    private readonly ILogger<MemberService> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberService" /> class.
    /// </summary>
    /// <param name="provider">The core scope provider.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="eventMessagesFactory">The event messages factory.</param>
    /// <param name="memberGroupService">The member group service, through which roles are deleted.</param>
    /// <param name="memberRepository">The member repository.</param>
    /// <param name="memberTypeRepository">The member type repository.</param>
    /// <param name="memberGroupRepository">The member group repository, which holds the roles and who has them.</param>
    /// <param name="auditService">The audit service.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    public MemberService(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        IMemberGroupService memberGroupService,
        IAsyncMemberRepository memberRepository,
        IMemberTypeRepository memberTypeRepository,
        IAsyncMemberGroupRepository memberGroupRepository,
        IAuditService auditService,
        IUserIdKeyResolver userIdKeyResolver)
        : base(provider, loggerFactory, eventMessagesFactory)
    {
        _memberGroupService = memberGroupService;
        _memberRepository = memberRepository;
        _memberTypeRepository = memberTypeRepository;
        _memberGroupRepository = memberGroupRepository;
        _auditService = auditService;
        _userIdKeyResolver = userIdKeyResolver;
        _logger = loggerFactory.CreateLogger<MemberService>();
    }

    #region Count

    /// <inheritdoc />
    public async Task<int> CountAsync(MemberCountType countType, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        int result = await _memberRepository.CountAsync(countType, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(string? memberTypeAlias, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        int result = memberTypeAlias is null
            ? await _memberRepository.CountAsync(cancellationToken)
            : await _memberRepository.CountAsync(memberTypeAlias, cancellationToken);
        scope.Complete();
        return result;
    }

    #endregion

    #region Get

    /// <inheritdoc />
    public async Task<IMember?> GetByIdAsync(Guid key, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IMember? result = await _memberRepository.GetAsync(key, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IMember>> GetByIdsAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken)
    {
        Guid[] keysA = [.. keys];
        if (keysA.Length == 0)
        {
            return [];
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMember> items = await _memberRepository.GetManyAsync(keysA, cancellationToken);
        var index = items.ToDictionary(x => x.Key, x => x);
        IEnumerable<IMember> result = keysA.Select(x => index.GetValueOrDefault(x)).WhereNotNull();
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<IMember?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IMember? result = await _memberRepository.GetByUsernameAsync(username, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IMember>> GetByUsernamesAsync(IEnumerable<string> usernames, CancellationToken cancellationToken)
    {
        string[] usernamesA = [.. usernames.Distinct(StringComparer.Ordinal)];
        if (usernamesA.Length == 0)
        {
            return [];
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);

        IEnumerable<Guid> keys = await _memberRepository.GetKeysByUsernamesAsync(usernamesA, cancellationToken);
        var members = new List<IMember>();
        foreach (IEnumerable<Guid> keyBatch in keys.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            members.AddRange(await _memberRepository.GetManyAsync([.. keyBatch], cancellationToken));
        }

        scope.Complete();
        return members;
    }

    /// <inheritdoc />
    public async Task<IMember?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        IEnumerable<IMember> members = await GetMembersByEmailAsync(email, cancellationToken);
        return members.FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IMember>> GetMembersByEmailAsync(string email, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMember> result = await _memberRepository.GetByEmailAsync(email, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        bool result = await _memberRepository.ExistsByUsernameAsync(username, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<PagedModel<IMember>> GetPagedAsync(int skip, int take, Ordering? ordering, CancellationToken cancellationToken)
    {
        ordering ??= Ordering.By("LoginName");

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);

        // Every member is a child of the root.
        PagedModel<IMember> result = await _memberRepository.GetChildrenAsync(null, skip, take, propertyAliases: null, ordering, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<PagedModel<IMember>> GetPagedOfTypeAsync(Guid memberTypeKey, int skip, int take, Ordering? ordering, CancellationToken cancellationToken)
    {
        ordering ??= Ordering.By("LoginName");

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        PagedModel<IMember> result = await _memberRepository.GetPagedOfContentTypesAsync([memberTypeKey], skip, take, ordering, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<PagedModel<IMember>> FilterAsync(MemberFilter filter, int skip, int take, Ordering? ordering, CancellationToken cancellationToken)
    {
        ordering ??= Ordering.By("username");

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTypes);
        scope.ReadLock(Constants.Locks.MemberTree);
        PagedModel<IMember> result = await _memberRepository.GetPagedByFilterAsync(filter, skip, take, ordering, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<PagedModel<IMember>> FindByDisplayNameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        PagedModel<IMember> result = await _memberRepository.FindByDisplayNameAsync(value, matchType, skip, take, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<PagedModel<IMember>> FindByEmailAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        PagedModel<IMember> result = await _memberRepository.FindByEmailAsync(value, matchType, skip, take, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<PagedModel<IMember>> FindByUsernameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        PagedModel<IMember> result = await _memberRepository.FindByUsernameAsync(value, matchType, skip, take, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IMember>> GetMembersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMember> result = await _memberRepository.GetByMemberGroupAsync(roleName, cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IMember>> FindMembersInRoleAsync(string roleName, string usernameToMatch, StringPropertyMatchType matchType, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMember> result = await _memberRepository.FindMembersInRoleAsync(roleName, usernameToMatch, matchType, cancellationToken);
        scope.Complete();
        return result;
    }

    #endregion

    #region Create

    /// <inheritdoc />
    public async Task<IMember> CreateAsync(string username, string email, string name, string memberTypeAlias, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        IMemberType memberType = await GetMemberTypeAsync(scope, memberTypeAlias, cancellationToken);
        IMember member = Create(username, email, name, memberType);

        scope.Complete();
        return member;
    }

    /// <inheritdoc />
    public IMember Create(string username, string email, string name, IMemberType memberType)
    {
        ArgumentNullException.ThrowIfNull(memberType);

        return new Member(name, email.ToLowerInvariant().Trim(), username, memberType, 0);
    }

    /// <inheritdoc />
    public async Task<IMember> CreateAndSaveAsync(string username, string email, string name, string memberTypeAlias, bool isApproved, Guid userKey, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        IMemberType memberType = await GetMemberTypeAsync(scope, memberTypeAlias, cancellationToken);
        IMember member = await CreateAndSaveLockedAsync(username, email, name, memberType, isApproved, userKey, cancellationToken);

        scope.Complete();
        return member;
    }

    /// <inheritdoc />
    public async Task<IMember> CreateAndSaveAsync(string username, string email, string name, IMemberType memberType, bool isApproved, Guid userKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(memberType);

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);
        scope.ReadLock(Constants.Locks.MemberTypes);

        // The caller's member type may be stale: it must still be the type the alias names.
        IMemberType? storedMemberType = await _memberTypeRepository.GetAsync(memberType.Alias, cancellationToken);
        if (storedMemberType is null || storedMemberType.Id != memberType.Id)
        {
            // causes rollback
            throw new ArgumentException($"Member type with alias {memberType.Alias} does not exist or is a different member type.", nameof(memberType));
        }

        IMember member = await CreateAndSaveLockedAsync(username, email, name, memberType, isApproved, userKey, cancellationToken);

        scope.Complete();
        return member;
    }

    private async Task<IMember> CreateAndSaveLockedAsync(string username, string email, string name, IMemberType memberType, bool isApproved, Guid userKey, CancellationToken cancellationToken)
    {
        int userId = await _userIdKeyResolver.GetAsync(userKey);

        var member = new Member(name, email.ToLowerInvariant().Trim(), username, string.Empty, memberType, isApproved, userId);

        Attempt<ContentSaveOperationStatus> saveResult = await SaveAsync(member, userKey, cancellationToken);
        ThrowIfSaveRejected(member, saveResult);

        return member;
    }

    // Saving reports a rejected save with a status; creating-and-saving surfaces it as an exception so the caller
    // is never handed back a member that was silently left unsaved.
    private static void ThrowIfSaveRejected(IMember member, Attempt<ContentSaveOperationStatus> saveResult)
    {
        switch (saveResult.Result)
        {
            case ContentSaveOperationStatus.Success:
                return;
            case ContentSaveOperationStatus.InvalidName:
                throw new InvalidOperationException(
                    $"Member with the username {member.Username} cannot be saved with an empty name or one longer than {Constants.Validation.MaxNameLength} characters.");
            case ContentSaveOperationStatus.CancelledByNotification:
                throw new InvalidOperationException(
                    $"Member with the username {member.Username} was not saved, because a notification handler cancelled the save.");
            default:
                throw new InvalidOperationException(
                    $"Member with the username {member.Username} could not be saved: {saveResult.Result}.");
        }
    }

    #endregion

    #region Save

    /// <inheritdoc />
    public Task<Attempt<ContentSaveOperationStatus>> SaveAsync(IMember member, Guid userKey, CancellationToken cancellationToken) =>
        SaveAsync(member, PublishNotificationSaveOptions.All, userKey, cancellationToken);

    /// <inheritdoc />
    public async Task<Attempt<ContentSaveOperationStatus>> SaveAsync(IMember member, PublishNotificationSaveOptions options, Guid userKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(member.Name) || member.Name.Length > Constants.Validation.MaxNameLength)
        {
            return Attempt.Fail(ContentSaveOperationStatus.InvalidName);
        }

        member.Username = member.Username.Trim();
        member.Email = member.Email.Trim();

        EventMessages eventMessages = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        MemberSavingNotification? savingNotification = null;
        if (options.HasFlag(PublishNotificationSaveOptions.Saving))
        {
            savingNotification = new MemberSavingNotification(member, eventMessages);
            if (await scope.Notifications.PublishCancelableAsync(savingNotification))
            {
                scope.Complete();
                return Attempt.Fail(ContentSaveOperationStatus.CancelledByNotification);
            }
        }

        string? previousUsername = member.HasIdentity
            ? (await _memberRepository.GetAsync(member.Key, cancellationToken))?.Username
            : null;

        await _memberRepository.SaveAsync(member, cancellationToken);

        if (options.HasFlag(PublishNotificationSaveOptions.Saved))
        {
            MemberSavedNotification savedNotification = savingNotification is null
                ? new MemberSavedNotification(member, eventMessages)
                : new MemberSavedNotification(member, eventMessages).WithStateFrom(savingNotification);

            // The cache refreshers read the previous username from the notification state, to clear the cache
            // by the old name as well as the new.
            if (string.IsNullOrWhiteSpace(previousUsername) is false &&
                string.Equals(previousUsername, member.Username, StringComparison.OrdinalIgnoreCase) is false)
            {
                savedNotification.State.Add(
                    MemberSavedNotification.PreviousUsernameStateKey,
                    new Dictionary<Guid, string> { { member.Key, previousUsername } });
            }

            scope.Notifications.Publish(savedNotification);
        }

        await AuditAsync(AuditType.Save, userKey, member.Id);

        scope.Complete();

        return Attempt.Succeed(ContentSaveOperationStatus.Success);
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentSaveOperationStatus>> SaveAsync(IEnumerable<IMember> members, Guid userKey, CancellationToken cancellationToken)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();
        IMember[] membersA = [.. members];

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        var savingNotification = new MemberSavingNotification(membersA, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.Fail(ContentSaveOperationStatus.CancelledByNotification);
        }

        foreach (IMember member in membersA)
        {
            member.Username = member.Username.Trim();
            member.Email = member.Email.Trim();

            await _memberRepository.SaveAsync(member, cancellationToken);
        }

        scope.Notifications.Publish(new MemberSavedNotification(membersA, eventMessages).WithStateFrom(savingNotification));

        await AuditAsync(AuditType.Save, userKey, Constants.System.Root, "Save multiple Members");

        scope.Complete();

        return Attempt.Succeed(ContentSaveOperationStatus.Success);
    }

    /// <inheritdoc />
    /// <remarks>
    ///     <para>
    ///         No lock is taken: only the login fields are written, and it is fine for concurrent logins of one
    ///         member to resolve as "last one wins".
    ///     </para>
    ///     <para>
    ///         No audit entry is written either: this is the member logging in as themselves, not a user changing
    ///         the member. The notifications are still published, for solutions that process a member login
    ///         through them.
    ///     </para>
    /// </remarks>
    public async Task<Attempt<ContentSaveOperationStatus>> UpdateLoginPropertiesAsync(IMember member, CancellationToken cancellationToken)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "Content member {MemberKey} login — lightweight update path (UpdateDate unchanged, no re-index).",
                member.Key);
        }

        // The state tells the handlers that this is a login and not an edit: the update date is left untouched,
        // and search indexing skips the re-index because no indexed field has changed.
        var savingNotification = new MemberSavingNotification(member, eventMessages);
        savingNotification.State.Add(Constants.Conventions.Member.LoginPropertiesOnlyStateKey, true);
        savingNotification.State.Add(Constants.Conventions.Member.IndexableFieldsChangedStateKey, false);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.Fail(ContentSaveOperationStatus.CancelledByNotification);
        }

        await _memberRepository.UpdateLoginPropertiesAsync(member, cancellationToken);

        scope.Notifications.Publish(new MemberSavedNotification(member, eventMessages).WithStateFrom(savingNotification));

        scope.Complete();

        return Attempt.Succeed(ContentSaveOperationStatus.Success);
    }

    #endregion

    #region Delete

    /// <inheritdoc />
    public async Task<Attempt<ContentDeleteOperationStatus>> DeleteAsync(IMember member, Guid userKey, CancellationToken cancellationToken)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        var deletingNotification = new MemberDeletingNotification(member, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(deletingNotification))
        {
            scope.Complete();
            return Attempt.Fail(ContentDeleteOperationStatus.CancelledByNotification);
        }

        await DeleteLockedAsync(scope, member, eventMessages, deletingNotification.State, cancellationToken);

        await AuditAsync(AuditType.Delete, userKey, member.Id);

        scope.Complete();

        return Attempt.Succeed(ContentDeleteOperationStatus.Success);
    }

    private async Task DeleteLockedAsync(ICoreScope scope, IMember member, EventMessages eventMessages, IDictionary<string, object?>? notificationState, CancellationToken cancellationToken)
    {
        await _memberRepository.DeleteAsync(member, cancellationToken);
        scope.Notifications.Publish(new MemberDeletedNotification(member, eventMessages).WithState(notificationState));
    }

    #endregion

    #region Roles

    /// <inheritdoc />
    public async Task<Attempt<MemberRoleOperationStatus>> AddRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            return Attempt.Fail(MemberRoleOperationStatus.InvalidRoleName);
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        bool cancelled = await CreateMissingRolesAsync(scope, [roleName], cancellationToken) is false;

        scope.Complete();

        return cancelled
            ? Attempt.Fail(MemberRoleOperationStatus.CancelledByNotification)
            : Attempt.Succeed(MemberRoleOperationStatus.Success);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IMemberGroup>> GetAllRolesAsync(CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMemberGroup> result = await _memberGroupRepository.GetAllAsync(cancellationToken);
        scope.Complete();
        return result;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetAllRolesAsync(Guid memberKey, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMemberGroup> groups = await _memberGroupRepository.GetMemberGroupsForMemberAsync(memberKey, cancellationToken);
        scope.Complete();
        return GetRoleNames(groups);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetAllRolesByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);
        IEnumerable<IMemberGroup> groups = await _memberGroupRepository.GetMemberGroupsForMemberAsync(username, cancellationToken);
        scope.Complete();
        return GetRoleNames(groups);
    }

    /// <inheritdoc />
    public async Task<Attempt<MemberRoleOperationStatus>> DeleteRoleAsync(string roleName, bool failIfInUse, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        IMemberGroup[] groups = [.. await _memberGroupRepository.GetByNamesAsync([roleName], cancellationToken)];
        if (groups.Length == 0)
        {
            scope.Complete();
            return Attempt.Fail(MemberRoleOperationStatus.RoleNotFound);
        }

        if (failIfInUse)
        {
            // The groups are found whatever the case of the name, while a member's groups are matched by the
            // column's collation, so the check uses each group's stored name.
            foreach (IMemberGroup group in groups)
            {
                IEnumerable<IMember> membersInRole = await _memberRepository.GetByMemberGroupAsync(group.Name!, cancellationToken);
                if (membersInRole.Any())
                {
                    scope.Complete();
                    return Attempt.Fail(MemberRoleOperationStatus.RoleInUse);
                }
            }
        }

        // Deleting through the member group service publishes the member group notifications. A handler can
        // cancel the delete of one group; the other groups with the name are still deleted.
        var cancelled = false;
        foreach (IMemberGroup group in groups)
        {
            Attempt<IMemberGroup?, MemberGroupOperationStatus> result = await _memberGroupService.DeleteAsync(group.Key, cancellationToken);
            cancelled |= result.Status is MemberGroupOperationStatus.CancelledByNotification;
        }

        scope.Complete();

        return cancelled
            ? Attempt.Fail(MemberRoleOperationStatus.CancelledByNotification)
            : Attempt.Succeed(MemberRoleOperationStatus.Success);
    }

    /// <inheritdoc />
    public Task<Attempt<MemberRoleOperationStatus>> AssignRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AssignRolesCoreAsync(token => GetExistingMemberKeysAsync(memberKeys, token), roleNames, replace: false, cancellationToken);

    /// <inheritdoc />
    public Task<Attempt<MemberRoleOperationStatus>> AssignRolesByUsernameAsync(IReadOnlyCollection<string> usernames, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AssignRolesCoreAsync(token => GetMemberKeysByUsernamesAsync(usernames, token), roleNames, replace: false, cancellationToken);

    /// <inheritdoc />
    public Task<Attempt<MemberRoleOperationStatus>> ReplaceRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AssignRolesCoreAsync(token => GetExistingMemberKeysAsync(memberKeys, token), roleNames, replace: true, cancellationToken);

    /// <inheritdoc />
    public Task<Attempt<MemberRoleOperationStatus>> ReplaceRolesByUsernameAsync(IReadOnlyCollection<string> usernames, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AssignRolesCoreAsync(token => GetMemberKeysByUsernamesAsync(usernames, token), roleNames, replace: true, cancellationToken);

    /// <inheritdoc />
    public Task<Attempt<MemberRoleOperationStatus>> DissociateRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        DissociateRolesCoreAsync(token => GetExistingMemberKeysAsync(memberKeys, token), roleNames, cancellationToken);

    /// <inheritdoc />
    public Task<Attempt<MemberRoleOperationStatus>> DissociateRolesByUsernameAsync(IReadOnlyCollection<string> usernames, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        DissociateRolesCoreAsync(token => GetMemberKeysByUsernamesAsync(usernames, token), roleNames, cancellationToken);

    private async Task<Attempt<MemberRoleOperationStatus>> AssignRolesCoreAsync(Func<CancellationToken, Task<Guid[]>> resolveMemberKeys, IReadOnlyCollection<string> roleNames, bool replace, CancellationToken cancellationToken)
    {
        if (roleNames.Any(string.IsNullOrWhiteSpace))
        {
            return Attempt.Fail(MemberRoleOperationStatus.InvalidRoleName);
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        // The lock also keeps two concurrent calls from both finding the same link, or the same role, missing.
        scope.WriteLock(Constants.Locks.MemberTree);

        Guid[] memberKeys = await resolveMemberKeys(cancellationToken);
        if (memberKeys.Length == 0)
        {
            scope.Complete();
            return Attempt.Succeed(MemberRoleOperationStatus.Success);
        }

        string[] roleNamesA = [.. roleNames];

        if (await CreateMissingRolesAsync(scope, roleNamesA, cancellationToken) is false)
        {
            scope.Complete();
            return Attempt.Fail(MemberRoleOperationStatus.CancelledByNotification);
        }

        if (replace)
        {
            await _memberGroupRepository.ReplaceRolesAsync(memberKeys, roleNamesA, cancellationToken);
        }
        else
        {
            await _memberGroupRepository.AssignRolesAsync(memberKeys, roleNamesA, cancellationToken);
        }

        scope.Notifications.Publish(new AssignedMemberRolesNotification(memberKeys, roleNamesA));

        scope.Complete();

        return Attempt.Succeed(MemberRoleOperationStatus.Success);
    }

    private async Task<Attempt<MemberRoleOperationStatus>> DissociateRolesCoreAsync(Func<CancellationToken, Task<Guid[]>> resolveMemberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.MemberTree);

        Guid[] memberKeys = await resolveMemberKeys(cancellationToken);
        if (memberKeys.Length == 0)
        {
            scope.Complete();
            return Attempt.Succeed(MemberRoleOperationStatus.Success);
        }

        string[] roleNamesA = [.. roleNames];

        await _memberGroupRepository.DissociateRolesAsync(memberKeys, roleNamesA, cancellationToken);

        scope.Notifications.Publish(new RemovedMemberRolesNotification(memberKeys, roleNamesA));

        scope.Complete();

        return Attempt.Succeed(MemberRoleOperationStatus.Success);
    }

    // Creates the roles no member group has yet. Returns false, having created nothing, when a notification
    // handler cancels the creation.
    private async Task<bool> CreateMissingRolesAsync(ICoreScope scope, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken)
    {
        var missingGroups = new List<IMemberGroup>();
        foreach (string roleName in roleNames.Distinct(StringComparer.Ordinal))
        {
            if (await RoleExistsAsync(roleName, cancellationToken) is false)
            {
                missingGroups.Add(new MemberGroup { Name = roleName });
            }
        }

        if (missingGroups.Count == 0)
        {
            return true;
        }

        EventMessages eventMessages = EventMessagesFactory.Get();

        var savingNotification = new MemberGroupSavingNotification(missingGroups, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            return false;
        }

        var createdGroups = new List<IMemberGroup>();
        foreach (IMemberGroup group in missingGroups)
        {
            // The database decides what a name matches, so two of the missing names can be one name to it. The
            // group created for the first then serves the second.
            if (createdGroups.Count > 0 && group.Name is not null && await RoleExistsAsync(group.Name, cancellationToken))
            {
                continue;
            }

            await _memberGroupRepository.SaveAsync(group, cancellationToken);
            createdGroups.Add(group);
        }

        scope.Notifications.Publish(new MemberGroupSavedNotification(createdGroups, eventMessages).WithStateFrom(savingNotification));

        return true;
    }

    // Reads the database rather than the repository's cached lookup by name, which can lag a change made on another
    // server.
    private async Task<bool> RoleExistsAsync(string roleName, CancellationToken cancellationToken) =>
        (await _memberGroupRepository.GetByNamesAsync([roleName], cancellationToken)).Any();

    // The keys that belong to a member, in the order given, so that a role change and its notification only
    // name members that exist.
    private async Task<Guid[]> GetExistingMemberKeysAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken)
    {
        Guid[] distinctKeys = [.. memberKeys.Distinct()];

        var existingKeys = new HashSet<Guid>();
        foreach (IEnumerable<Guid> keyBatch in distinctKeys.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            // Only the keys are needed, so no property values are loaded.
            IEnumerable<IMember> members = await _memberRepository.GetManyAsync([.. keyBatch], propertyAliases: [], cancellationToken);
            existingKeys.UnionWith(members.Select(member => member.Key));
        }

        return [.. distinctKeys.Where(existingKeys.Contains)];
    }

    private async Task<Guid[]> GetMemberKeysByUsernamesAsync(IReadOnlyCollection<string> usernames, CancellationToken cancellationToken)
    {
        if (usernames.Count == 0)
        {
            return [];
        }

        IEnumerable<Guid> memberKeys = await _memberRepository.GetKeysByUsernamesAsync(usernames, cancellationToken);
        return [.. memberKeys.Distinct()];
    }

    private static string[] GetRoleNames(IEnumerable<IMemberGroup> groups) =>
        [.. groups.Select(group => group.Name).WhereNotNull().Distinct()];

    #endregion

    #region Member Types

    /// <inheritdoc />
    public Task<Attempt<ContentDeleteOfTypesOperationStatus>> DeleteOfTypeAsync(Guid memberTypeKey, Guid userKey, CancellationToken cancellationToken) =>
        DeleteOfTypesAsync([memberTypeKey], userKey, cancellationToken);

    /// <inheritdoc />
    public async Task<Attempt<ContentDeleteOfTypesOperationStatus>> DeleteOfTypesAsync(IEnumerable<Guid> memberTypeKeys, Guid userKey, CancellationToken cancellationToken)
    {
        Guid[] memberTypeKeysA = [.. memberTypeKeys];
        EventMessages eventMessages = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        // locking the member tree secures member types too
        scope.WriteLock(Constants.Locks.MemberTree);

        foreach (Guid memberTypeKey in memberTypeKeysA)
        {
            if (await _memberTypeRepository.ExistsAsync(memberTypeKey, cancellationToken) is false)
            {
                scope.Complete();
                return Attempt.Fail(ContentDeleteOfTypesOperationStatus.NotFound);
            }
        }

        var members = new List<IMember>();
        const int pageSize = 500;
        var page = 0;
        var total = long.MaxValue;
        while (page * pageSize < total)
        {
            PagedModel<IMember> membersPage = await _memberRepository.GetPagedOfContentTypesAsync(memberTypeKeysA, page++ * pageSize, pageSize, Ordering.By("id"), cancellationToken);
            members.AddRange(membersPage.Items);
            total = membersPage.Total;
        }

        if (await scope.Notifications.PublishCancelableAsync(new MemberDeletingNotification(members, eventMessages)))
        {
            scope.Complete();
            return Attempt.Fail(ContentDeleteOfTypesOperationStatus.CancelledByNotification);
        }

        // Each member gets its own deleted notification, so the handlers that clean up after a member see every one.
        foreach (IMember member in members)
        {
            await DeleteLockedAsync(scope, member, eventMessages, notificationState: null, cancellationToken);
        }

        await AuditAsync(AuditType.Delete, userKey, Constants.System.Root, $"Delete Members of types {string.Join(",", memberTypeKeysA)}");

        scope.Complete();
        return Attempt.Succeed(ContentDeleteOfTypesOperationStatus.Success);
    }

    private async Task<IMemberType> GetMemberTypeAsync(ICoreScope scope, string memberTypeAlias, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(memberTypeAlias);

        scope.ReadLock(Constants.Locks.MemberTypes);

        IMemberType? memberType = await _memberTypeRepository.GetAsync(memberTypeAlias, cancellationToken)
                                  ??
                                  // causes rollback
                                  throw new ArgumentException("No member type with that alias.", nameof(memberTypeAlias));

        return memberType;
    }

    #endregion

    #region Others

    /// <inheritdoc />
    /// <remarks>
    ///     Not supported for members: there is no member tree-change notification to publish what a repair
    ///     changed.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Always.</exception>
    public Task<ContentDataIntegrityReport> CheckDataIntegrityAsync(ContentDataIntegrityReportOptions options, CancellationToken cancellationToken)
        => throw new InvalidOperationException("Data integrity checks are not (yet) implemented for members.");

    /// <summary>
    ///     Exports a member, with the names of its roles and its property values.
    /// </summary>
    /// <remarks>
    ///     Publishes an <see cref="ExportedMemberNotification" />, so that the export can be audited.
    /// </remarks>
    /// <param name="key">The Guid key of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The exported member, or <c>null</c> if no member has that key.</returns>
    public async Task<MemberExportModel?> ExportMemberAsync(Guid key, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.ReadLock(Constants.Locks.MemberTree);

        IMember? member = await _memberRepository.GetAsync(key, cancellationToken);
        if (member is null)
        {
            scope.Complete();
            return null;
        }

        IEnumerable<IMemberGroup> groups = await _memberGroupRepository.GetMemberGroupsForMemberAsync(member.Key, cancellationToken);

        var model = new MemberExportModel
        {
            Id = member.Id,
            Key = member.Key,
            Name = member.Name,
            Username = member.Username,
            Email = member.Email,
            Groups = [.. GetRoleNames(groups)],
            ContentTypeAlias = member.ContentTypeAlias,
            CreateDate = member.CreateDate,
            UpdateDate = member.UpdateDate,
            Properties = GetPropertyExportItems(member),
        };

        scope.Notifications.Publish(new ExportedMemberNotification(member, model));
        scope.Complete();

        return model;
    }

    private static List<MemberExportProperty> GetPropertyExportItems(IMember member) =>
        [.. member.Properties.Select(property => new MemberExportProperty
        {
            Id = property.Id,
            Alias = property.Alias,
            Name = property.PropertyType.Name,
            Value = property.GetValue(), // TODO: ignoring variants
            CreateDate = property.CreateDate,
            UpdateDate = property.UpdateDate,
        })];

    private async Task AuditAsync(AuditType type, Guid userKey, int objectId, string? message = null)
    {
        // A member operation must never fail because its audit entry could not be attributed - a user key no
        // user has skips the entry rather than aborting the caller.
        Attempt<AuditLogOperationStatus> result = await _auditService.AddAsync(
            type,
            userKey,
            objectId,
            UmbracoObjectTypes.Member.GetName(),
            message);

        if (result.Success is false)
        {
            _logger.LogWarning("Could not write the {AuditType} audit entry for {ObjectId} on behalf of user {UserKey}: {Status}.", type, objectId, userKey, result.Result);
        }
    }

    #endregion
}
