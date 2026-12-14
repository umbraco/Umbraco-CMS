namespace Umbraco.Cms.Core.Services.OperationStatus;

/// <summary>
///     Represents the status of an <see cref="IMemberService" /> role operation.
/// </summary>
public enum MemberRoleOperationStatus
{
    /// <summary>
    ///     The operation completed successfully.
    /// </summary>
    Success,

    /// <summary>
    ///     The operation was cancelled by a notification handler.
    /// </summary>
    CancelledByNotification,

    /// <summary>
    ///     No role has the specified name.
    /// </summary>
    RoleNotFound,

    /// <summary>
    ///     The role is held by at least one member.
    /// </summary>
    RoleInUse,

    /// <summary>
    ///     A role name is null, empty or consists only of white-space characters.
    /// </summary>
    InvalidRoleName,
}
