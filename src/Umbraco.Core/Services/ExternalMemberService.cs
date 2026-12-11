// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Implements <see cref="IExternalMemberService"/> for managing external-only members
///     that are not backed by the content system.
/// </summary>
internal sealed class ExternalMemberService : RepositoryService, IExternalMemberService
{
    private readonly IExternalMemberRepository _repository;
    private readonly IMemberService _memberService;
    private readonly IMemberGroupService _memberGroupService;
    private readonly IExternalLoginWithKeyRepository _externalLoginRepository;
    private readonly IOptionsMonitor<SecuritySettings> _securitySettings;
    private readonly ILogger<ExternalMemberService> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExternalMemberService"/> class.
    /// </summary>
    public ExternalMemberService(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        IExternalMemberRepository repository,
        IMemberService memberService,
        IMemberGroupService memberGroupService,
        IExternalLoginWithKeyRepository externalLoginRepository,
        IOptionsMonitor<SecuritySettings> securitySettings)
        : base(provider, loggerFactory, eventMessagesFactory)
    {
        _repository = repository;
        _memberService = memberService;
        _memberGroupService = memberGroupService;
        _externalLoginRepository = externalLoginRepository;
        _securitySettings = securitySettings;
        _logger = loggerFactory.CreateLogger<ExternalMemberService>();
    }

    /// <inheritdoc />
    public async Task<ExternalMemberIdentity?> GetByKeyAsync(Guid key, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        ExternalMemberIdentity? member = await _repository.GetByKeyAsync(key, cancellationToken);
        scope.Complete();
        return member;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ExternalMemberIdentity>> GetByKeysAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken)
    {
        Guid[] keysAsArray = keys as Guid[] ?? keys.ToArray();
        if (keysAsArray.Length is 0)
        {
            return [];
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IEnumerable<ExternalMemberIdentity> members = await _repository.GetByKeysAsync(keysAsArray, cancellationToken);
        scope.Complete();
        return members;
    }

    /// <inheritdoc />
    public async Task<ExternalMemberIdentity?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        ExternalMemberIdentity? member = await _repository.GetByEmailAsync(email, cancellationToken);
        scope.Complete();
        return member;
    }

    /// <inheritdoc />
    public async Task<ExternalMemberIdentity?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        ExternalMemberIdentity? member = await _repository.GetByUsernameAsync(username, cancellationToken);
        scope.Complete();
        return member;
    }

    /// <inheritdoc />
    public async Task<PagedModel<ExternalMemberIdentity>> GetAllAsync(int skip, int take, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        PagedModel<ExternalMemberIdentity> page = await _repository.GetPagedAsync(skip, take, cancellationToken);
        scope.Complete();
        return page;
    }

    /// <inheritdoc />
    public async Task<Attempt<ExternalMemberIdentity, ExternalMemberOperationStatus>> CreateAsync(ExternalMemberIdentity member, IExternalLogin? externalLogin, CancellationToken cancellationToken)
    {
        // Cross-store uniqueness checks run in a separate read-only scope so they don't hold
        // SHARED table locks that would deadlock with concurrent write transactions on SQLite.
        ExternalMemberOperationStatus? uniquenessResult = await ValidateUniqueAsync(member, null, cancellationToken);
        if (uniquenessResult is not null)
        {
            return Attempt.FailWithStatus(uniquenessResult.Value, member);
        }

        EventMessages evtMsgs = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        // Publish cancelable saving notification.
        var savingNotification = new ExternalMemberSavingNotification(member, evtMsgs);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus(ExternalMemberOperationStatus.CancelledByNotification, member);
        }

        DateTime now = DateTime.UtcNow;
        if (member.CreateDate == default)
        {
            member.CreateDate = now;
        }

        member.UpdateDate = now;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "External member {MemberKey} created via full path (indexing will occur).",
                member.Key);
        }

        // Persist.
        await _repository.CreateAsync(member, cancellationToken);

        // Batched creation: save external login in the same scope if provided.
        if (externalLogin is not null)
        {
            _externalLoginRepository.Save(member.Key, new[] { externalLogin });
        }

        // Publish saved notification.
        scope.Notifications.Publish(
            new ExternalMemberSavedNotification(member, evtMsgs).WithStateFrom(savingNotification));

        scope.Complete();
        return Attempt.SucceedWithStatus(ExternalMemberOperationStatus.Success, member);
    }

    /// <inheritdoc />
    public async Task<Attempt<ExternalMemberIdentity, ExternalMemberOperationStatus>> UpdateAsync(ExternalMemberIdentity member, CancellationToken cancellationToken)
    {
        // Cross-store uniqueness checks run in a separate read-only scope so they don't hold
        // SHARED table locks that would deadlock with concurrent write transactions on SQLite.
        ExternalMemberOperationStatus? uniquenessResult = await ValidateUniqueAsync(member, member.Key, cancellationToken);
        if (uniquenessResult is not null)
        {
            return Attempt.FailWithStatus(uniquenessResult.Value, member);
        }

        EventMessages evtMsgs = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        // Publish cancelable saving notification.
        var savingNotification = new ExternalMemberSavingNotification(member, evtMsgs);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus(ExternalMemberOperationStatus.CancelledByNotification, member);
        }

        member.UpdateDate = DateTime.UtcNow;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "External member {MemberKey} updated via full path (indexing will occur).",
                member.Key);
        }

        await _repository.UpdateAsync(member, cancellationToken);

        scope.Notifications.Publish(
            new ExternalMemberSavedNotification(member, evtMsgs).WithStateFrom(savingNotification));

        scope.Complete();
        return Attempt.SucceedWithStatus(ExternalMemberOperationStatus.Success, member);
    }

    /// <inheritdoc />
    public async Task<Attempt<ExternalMemberIdentity, ExternalMemberOperationStatus>> UpdateLoginPropertiesAsync(ExternalMemberIdentity member, CancellationToken cancellationToken)
    {
        EventMessages evtMsgs = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "External member {MemberKey} login — lightweight update path (UpdateDate unchanged, no re-index).",
                member.Key);
        }

        // Login is not a member update: UpdateDate is intentionally left untouched, and the
        // IndexableFieldsChanged state flag signals that no indexed field changed, mirroring
        // the content-member pattern (MemberService.UpdateLoginPropertiesAsync). External
        // members are not currently indexed by search, so this flag has no consumer yet.
        var savingNotification = new ExternalMemberSavingNotification(member, evtMsgs);
        savingNotification.State.Add(Constants.Conventions.Member.LoginPropertiesOnlyStateKey, true);
        savingNotification.State.Add(Constants.Conventions.Member.IndexableFieldsChangedStateKey, false);

        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus(ExternalMemberOperationStatus.CancelledByNotification, member);
        }

        await _repository.UpdateLoginPropertiesAsync(member, cancellationToken);

        scope.Notifications.Publish(
            new ExternalMemberSavedNotification(member, evtMsgs).WithStateFrom(savingNotification));

        scope.Complete();
        return Attempt.SucceedWithStatus(ExternalMemberOperationStatus.Success, member);
    }

    /// <inheritdoc />
    public async Task<Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus>> DeleteAsync(Guid key, CancellationToken cancellationToken)
    {
        EventMessages evtMsgs = EventMessagesFactory.Get();

        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        ExternalMemberIdentity? member = await _repository.GetByKeyAsync(key, cancellationToken);
        if (member is null)
        {
            scope.Complete();
            return Attempt.FailWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.NotFound, null);
        }

        // Publish cancelable deleting notification.
        var deletingNotification = new ExternalMemberDeletingNotification(member, evtMsgs);
        if (await scope.Notifications.PublishCancelableAsync(deletingNotification))
        {
            scope.Complete();
            return Attempt.FailWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.CancelledByNotification, member);
        }

        // Delete external logins first.
        _externalLoginRepository.DeleteUserLogins(key);

        await _repository.DeleteAsync(key, cancellationToken);

        scope.Notifications.Publish(
            new ExternalMemberDeletedNotification(member, evtMsgs));

        scope.Complete();
        return Attempt.SucceedWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.Success, member);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetRolesAsync(Guid memberKey, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        IEnumerable<string> roles = await _repository.GetRolesAsync(memberKey, cancellationToken);
        scope.Complete();
        return roles;
    }

    /// <inheritdoc />
    public async Task<Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus>> AssignRolesAsync(Guid memberKey, string[] roleNames, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        ExternalMemberIdentity? member = await _repository.GetByKeyAsync(memberKey, cancellationToken);
        if (member is null)
        {
            scope.Complete();
            return Attempt.FailWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.NotFound, null);
        }

        IReadOnlyCollection<Guid> groupKeys = await ResolveGroupKeysAsync(roleNames, cancellationToken);
        await _repository.AssignRolesAsync(memberKey, groupKeys, cancellationToken);

        scope.Notifications.Publish(new AssignedExternalMemberRolesNotification([memberKey], roleNames));

        scope.Complete();
        return Attempt.SucceedWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.Success, member);
    }

    /// <inheritdoc />
    public async Task<Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus>> RemoveRolesAsync(Guid memberKey, string[] roleNames, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        ExternalMemberIdentity? member = await _repository.GetByKeyAsync(memberKey, cancellationToken);
        if (member is null)
        {
            scope.Complete();
            return Attempt.FailWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.NotFound, null);
        }

        IReadOnlyCollection<Guid> groupKeys = await ResolveGroupKeysAsync(roleNames, cancellationToken);
        await _repository.RemoveRolesAsync(memberKey, groupKeys, cancellationToken);

        scope.Notifications.Publish(new RemovedExternalMemberRolesNotification([memberKey], roleNames));

        scope.Complete();
        return Attempt.SucceedWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.Success, member);
    }

    /// <inheritdoc />
    public async Task<Attempt<IMember?, ExternalMemberOperationStatus>> ConvertToContentMemberAsync(Guid memberKey, string memberTypeAlias, Action<IMember, string?>? mapProfileData, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        // Load the external member.
        ExternalMemberIdentity? externalMember = await _repository.GetByKeyAsync(memberKey, cancellationToken);
        if (externalMember is null)
        {
            scope.Complete();
            return Attempt.FailWithStatus<IMember?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.NotFound, null);
        }

        // Create the content member entity.
        IMember contentMember = await _memberService.CreateAsync(
            externalMember.UserName,
            externalMember.Email,
            string.IsNullOrWhiteSpace(externalMember.Name) ? externalMember.UserName : externalMember.Name,
            memberTypeAlias,
            cancellationToken);

        // Preserve the Guid key so external login links continue to resolve.
        contentMember.Key = externalMember.Key;
        contentMember.IsApproved = externalMember.IsApproved;
        contentMember.IsLockedOut = externalMember.IsLockedOut;

        // Invalidate active sessions by setting a new security stamp.
        contentMember.SecurityStamp = Guid.NewGuid().ToString();

        // Allow the caller to map profileData fields to content properties before save.
        mapProfileData?.Invoke(contentMember, externalMember.ProfileData);

        // Save the content member (this assigns the node ID). When the save is refused, the external member
        // is left as it is.
        Attempt<ContentSaveOperationStatus> saveResult = await _memberService.SaveAsync(contentMember, Constants.Security.SuperUserKey, cancellationToken);
        if (saveResult.Success is false)
        {
            scope.Complete();
            ExternalMemberOperationStatus status = saveResult.Result is ContentSaveOperationStatus.InvalidName
                ? ExternalMemberOperationStatus.InvalidName
                : ExternalMemberOperationStatus.CancelledByNotification;
            return Attempt.FailWithStatus<IMember?, ExternalMemberOperationStatus>(status, null);
        }

        // Migrate group memberships: read external roles, assign to content member. A role deleted meanwhile is
        // created again, which a notification handler can cancel; the conversion then rolls back as a whole.
        IEnumerable<string> roles = await _repository.GetRolesAsync(externalMember.Key, cancellationToken);
        var roleNames = roles.ToArray();
        if (roleNames.Length > 0)
        {
            Attempt<MemberRoleOperationStatus> assignResult = await _memberService.AssignRolesAsync([contentMember.Key], roleNames, cancellationToken);
            if (assignResult.Success is false)
            {
                return Attempt.FailWithStatus<IMember?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.CancelledByNotification, null);
            }
        }

        // Delete the external member record and its group memberships.
        await _repository.DeleteAsync(externalMember.Key, cancellationToken);

        scope.Complete();

        // Re-fetch to get the fully hydrated entity.
        IMember? result = await _memberService.GetByIdAsync(contentMember.Key, cancellationToken);
        return Attempt.SucceedWithStatus(ExternalMemberOperationStatus.Success, result);
    }

    private async Task<ExternalMemberOperationStatus?> ValidateUniqueAsync(ExternalMemberIdentity member, Guid? excludeKey, CancellationToken cancellationToken)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope();

        ExternalMemberOperationStatus? result = await ValidateUsernameUniqueAsync(member.UserName, excludeKey, cancellationToken);
        if (result is null && _securitySettings.CurrentValue.MemberRequireUniqueEmail)
        {
            result = await ValidateEmailUniqueAsync(member.Email, excludeKey, cancellationToken);
        }

        scope.Complete();
        return result;
    }

    private async Task<ExternalMemberOperationStatus?> ValidateUsernameUniqueAsync(string username, Guid? excludeKey, CancellationToken cancellationToken)
    {
        // Check external store.
        ExternalMemberIdentity? existingExternal = await _repository.GetByUsernameAsync(username, cancellationToken);
        if (existingExternal is not null && existingExternal.Key != excludeKey)
        {
            return ExternalMemberOperationStatus.DuplicateUsername;
        }

        // Check content store.
        IMember? existingContent = await _memberService.GetByUsernameAsync(username, cancellationToken);
        if (existingContent is not null && existingContent.Key != excludeKey)
        {
            return ExternalMemberOperationStatus.DuplicateUsername;
        }

        return null;
    }

    private async Task<ExternalMemberOperationStatus?> ValidateEmailUniqueAsync(string email, Guid? excludeKey, CancellationToken cancellationToken)
    {
        // Check external store.
        ExternalMemberIdentity? existingExternal = await _repository.GetByEmailAsync(email, cancellationToken);
        if (existingExternal is not null && existingExternal.Key != excludeKey)
        {
            return ExternalMemberOperationStatus.DuplicateEmail;
        }

        // Check content store.
        IMember? existingContent = await _memberService.GetByEmailAsync(email, cancellationToken);
        if (existingContent is not null && existingContent.Key != excludeKey)
        {
            return ExternalMemberOperationStatus.DuplicateEmail;
        }

        return null;
    }

    private async Task<IReadOnlyCollection<Guid>> ResolveGroupKeysAsync(string[] roleNames, CancellationToken cancellationToken)
    {
        var keys = new List<Guid>(roleNames.Length);
        foreach (var roleName in roleNames)
        {
            IMemberGroup? group = await _memberGroupService.GetByNameAsync(roleName, cancellationToken);
            if (group is not null)
            {
                keys.Add(group.Key);
            }
        }

        return keys;
    }
}
