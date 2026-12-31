namespace Umbraco.Cms.Core.Models;

/// <summary>
///     The reason a user account is not active.
/// </summary>
public enum UserAccountNotActiveReason
{
    /// <summary>
    ///     The user has been invited but has not yet accepted the invitation.
    /// </summary>
    InvitationPending,

    /// <summary>
    ///     The user has been disabled.
    /// </summary>
    Disabled,
}
