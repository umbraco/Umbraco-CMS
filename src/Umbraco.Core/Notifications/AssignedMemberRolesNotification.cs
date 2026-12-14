// Copyright (c) Umbraco.
// See LICENSE for more details.

namespace Umbraco.Cms.Core.Notifications;

/// <summary>
///     Notification that is published after roles have been assigned to members.
/// </summary>
/// <remarks>
///     This notification is published by the <see cref="Services.IMemberService"/> when roles have been assigned to
///     members or their roles have been replaced. It lists only the members that exist.
/// </remarks>
public class AssignedMemberRolesNotification : MemberRolesNotification
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="AssignedMemberRolesNotification"/> class.
    /// </summary>
    /// <param name="memberKeys">The unique keys of the members the roles are being assigned to.</param>
    /// <param name="roles">The names of the roles being assigned.</param>
    public AssignedMemberRolesNotification(Guid[] memberKeys, string[] roles)
        : base(memberKeys, roles)
    {
    }
}
