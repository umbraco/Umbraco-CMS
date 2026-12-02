using Umbraco.Cms.Core.Models.Membership;

namespace Umbraco.Cms.Core.Models;

/// <summary>
///     Represents the message data sent to a user who requested a password reset for an account that is not active.
/// </summary>
public class UserAccountNotActiveMessage
{
    /// <summary>
    ///     Gets or sets the user who will receive the message.
    /// </summary>
    public required IUser Recipient { get; set; }

    /// <summary>
    ///     Gets or sets the reason the account is not active.
    /// </summary>
    public required UserAccountNotActiveReason Reason { get; set; }
}
