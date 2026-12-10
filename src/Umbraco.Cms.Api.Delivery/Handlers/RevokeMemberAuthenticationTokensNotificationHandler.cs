using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;

namespace Umbraco.Cms.Api.Delivery.Handlers;

internal sealed class RevokeMemberAuthenticationTokensNotificationHandler
    : INotificationAsyncHandler<MemberSavedNotification>,
        INotificationAsyncHandler<MemberDeletedNotification>,
        INotificationAsyncHandler<AssignedMemberRolesNotification>,
        INotificationAsyncHandler<RemovedMemberRolesNotification>,
        INotificationAsyncHandler<ExternalMemberSavedNotification>,
        INotificationAsyncHandler<ExternalMemberDeletedNotification>,
        INotificationAsyncHandler<AssignedExternalMemberRolesNotification>,
        INotificationAsyncHandler<RemovedExternalMemberRolesNotification>
{
    private readonly IOpenIddictTokenManager _tokenManager;
    private readonly bool _enabled;
    private readonly ILogger<RevokeMemberAuthenticationTokensNotificationHandler> _logger;

    public RevokeMemberAuthenticationTokensNotificationHandler(
        IOpenIddictTokenManager tokenManager,
        IOptions<DeliveryApiSettings> deliveryApiSettings,
        ILogger<RevokeMemberAuthenticationTokensNotificationHandler> logger)
    {
        _tokenManager = tokenManager;
        _logger = logger;
        _enabled = deliveryApiSettings.Value.MemberAuthorizationIsEnabled();
    }

    public async Task HandleAsync(MemberSavedNotification notification, CancellationToken cancellationToken)
    {
        if (_enabled is false)
        {
            return;
        }

        foreach (IMember member in notification.SavedEntities.Where(member => member.IsLockedOut || member.IsApproved is false))
        {
            // member is locked out and/or un-approved, make sure we revoke all tokens
            await RevokeTokensAsync(member);
        }
    }

    public async Task HandleAsync(MemberDeletedNotification notification, CancellationToken cancellationToken)
    {
        if (_enabled is false)
        {
            return;
        }

        foreach (IMember member in notification.DeletedEntities)
        {
            await RevokeTokensAsync(member);
        }
    }

    public async Task HandleAsync(AssignedMemberRolesNotification notification, CancellationToken cancellationToken)
        => await MemberRolesChangedAsync(notification);

    public async Task HandleAsync(RemovedMemberRolesNotification notification, CancellationToken cancellationToken)
        => await MemberRolesChangedAsync(notification);

    private async Task RevokeTokensAsync(IMember member)
    {
        var tokens = await _tokenManager.FindBySubjectAsync(member.Key.ToString()).ToArrayAsync();
        if (tokens.Any() is false)
        {
            return;
        }

        _logger.LogInformation("Revoking {count} active tokens for member with ID {id} (key {memberKey})", tokens.Length, member.Id, member.Key);
        foreach (var token in tokens)
        {
            await _tokenManager.DeleteAsync(token);
        }
    }

    public async Task HandleAsync(ExternalMemberSavedNotification notification, CancellationToken cancellationToken)
    {
        if (_enabled is false)
        {
            return;
        }

        foreach (ExternalMemberIdentity member in notification.SavedEntities.Where(m => m.IsLockedOut || m.IsApproved is false))
        {
            await RevokeTokensByKeyAsync(member.Key);
        }
    }

    public async Task HandleAsync(ExternalMemberDeletedNotification notification, CancellationToken cancellationToken)
    {
        if (_enabled is false)
        {
            return;
        }

        foreach (ExternalMemberIdentity member in notification.DeletedEntities)
        {
            await RevokeTokensByKeyAsync(member.Key);
        }
    }

    public async Task HandleAsync(AssignedExternalMemberRolesNotification notification, CancellationToken cancellationToken)
        => await ExternalMemberRolesChangedAsync(notification);

    public async Task HandleAsync(RemovedExternalMemberRolesNotification notification, CancellationToken cancellationToken)
        => await ExternalMemberRolesChangedAsync(notification);

    private async Task MemberRolesChangedAsync(MemberRolesNotification notification)
    {
        if (_enabled is false)
        {
            return;
        }

        foreach (Guid memberKey in notification.MemberKeys)
        {
            await RevokeTokensByKeyAsync(memberKey);
        }
    }

    private async Task ExternalMemberRolesChangedAsync(ExternalMemberRolesNotification notification)
    {
        if (_enabled is false)
        {
            return;
        }

        foreach (Guid memberKey in notification.MemberKeys)
        {
            await RevokeTokensByKeyAsync(memberKey);
        }
    }

    private async Task RevokeTokensByKeyAsync(Guid memberKey)
    {
        var tokens = await _tokenManager.FindBySubjectAsync(memberKey.ToString()).ToArrayAsync();
        if (tokens.Any() is false)
        {
            return;
        }

        _logger.LogInformation("Revoking {count} active tokens for member with key {memberKey}", tokens.Length, memberKey);
        foreach (var token in tokens)
        {
            await _tokenManager.DeleteAsync(token);
        }
    }
}
