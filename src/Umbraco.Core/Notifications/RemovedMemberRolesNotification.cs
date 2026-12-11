// Copyright (c) Umbraco.
// See LICENSE for more details.

namespace Umbraco.Cms.Core.Notifications;

/// <summary>
///     Notification that is published after roles have been removed from members.
/// </summary>
/// <remarks>
///     This notification is published by the <see cref="Services.IMemberService"/> when roles have been removed from
///     members. It lists only the members that exist.
/// </remarks>
public class RemovedMemberRolesNotification : MemberRolesNotification
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="RemovedMemberRolesNotification"/> class.
    /// </summary>
    /// <param name="memberKeys">The unique keys of the members the roles are being removed from.</param>
    /// <param name="roles">The names of the roles being removed.</param>
    public RemovedMemberRolesNotification(Guid[] memberKeys, string[] roles)
        : base(memberKeys, roles)
    {
    }
}
