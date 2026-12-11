using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Core.Webhooks.Events;

/// <summary>
/// Legacy webhook event that fires when member roles are removed, using the legacy payload format.
/// </summary>
[WebhookEvent("Member Roles Removed")]
public class LegacyRemovedMemberRolesWebhookEvent : WebhookEventBase<RemovedMemberRolesNotification>
{
    private readonly IIdKeyMap _idKeyMap;

    /// <summary>
    /// Initializes a new instance of the <see cref="LegacyRemovedMemberRolesWebhookEvent"/> class.
    /// </summary>
    /// <param name="webhookFiringService">The webhook firing service.</param>
    /// <param name="webHookService">The webhook service.</param>
    /// <param name="webhookSettings">The webhook settings.</param>
    /// <param name="serverRoleAccessor">The server role accessor.</param>
    /// <param name="idKeyMap">The map that resolves the members' ids for the legacy payload.</param>
    public LegacyRemovedMemberRolesWebhookEvent(
        IWebhookFiringService webhookFiringService,
        IWebhookService webHookService,
        IOptionsMonitor<WebhookSettings> webhookSettings,
        IServerRoleAccessor serverRoleAccessor,
        IIdKeyMap idKeyMap)
        : base(webhookFiringService, webHookService, webhookSettings, serverRoleAccessor)
        => _idKeyMap = idKeyMap;

    /// <inheritdoc />
    public override string Alias => Constants.WebhookEvents.Aliases.RemovedMemberRoles;

    /// <inheritdoc />
    /// <remarks>
    ///     The legacy payload lists the members by their integer ids, as the notification once carried them.
    /// </remarks>
    public override object ConvertNotificationToRequestPayload(RemovedMemberRolesNotification notification) =>
        new
        {
            MemberIds = notification.MemberKeys
                .Select(key => _idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Member).GetAwaiter().GetResult())
                .Where(attempt => attempt.Success)
                .Select(attempt => attempt.Result)
                .ToArray(),
            notification.Roles,
        };
}
