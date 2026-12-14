// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Defines the ExternalMemberService, which provides operations for managing
///     external-only members that are not backed by the content system.
/// </summary>
public interface IExternalMemberService
{
    /// <summary>
    ///     Gets an external member by its unique key.
    /// </summary>
    /// <param name="key">The unique identifier of the external member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The <see cref="ExternalMemberIdentity"/> if found; otherwise <c>null</c>.</returns>
    Task<ExternalMemberIdentity?> GetByKeyAsync(Guid key, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the external members with the given unique keys.
    /// </summary>
    /// <param name="keys">The unique identifiers of the external members.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The external members found; keys that do not match an external member are omitted.</returns>
    Task<IEnumerable<ExternalMemberIdentity>> GetByKeysAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets an external member by email address.
    /// </summary>
    /// <param name="email">The email address to search for, in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     The <see cref="ExternalMemberIdentity"/> if found; otherwise <c>null</c>. When more than one external
    ///     member has the address, the first created is returned, after any whose address the database holds equal
    ///     to the one given.
    /// </returns>
    Task<ExternalMemberIdentity?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets an external member by username.
    /// </summary>
    /// <param name="username">The username to search for, in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     The <see cref="ExternalMemberIdentity"/> if found; otherwise <c>null</c>. When more than one external
    ///     member has the username, the first created is returned, after any whose username the database holds
    ///     equal to the one given.
    /// </returns>
    Task<ExternalMemberIdentity?> GetByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged collection of all external members.
    /// </summary>
    /// <param name="skip">The number of items to skip.</param>
    /// <param name="take">The number of items to take.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="PagedModel{T}"/> containing the external members.</returns>
    Task<PagedModel<ExternalMemberIdentity>> GetAllAsync(int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Creates a new external member.
    /// </summary>
    /// <param name="member">The external member identity to create.</param>
    /// <param name="externalLogin">An external login to associate with the member in the same transaction, or <c>null</c> when there is none.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult,TStatus}"/> with the created member on success.</returns>
    Task<Attempt<ExternalMemberIdentity, ExternalMemberOperationStatus>> CreateAsync(ExternalMemberIdentity member, IExternalLogin? externalLogin, CancellationToken cancellationToken);

    /// <summary>
    ///     Updates an existing external member.
    /// </summary>
    /// <param name="member">The external member identity to update.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult,TStatus}"/> with the updated member on success.</returns>
    Task<Attempt<ExternalMemberIdentity, ExternalMemberOperationStatus>> UpdateAsync(ExternalMemberIdentity member, CancellationToken cancellationToken);

    /// <summary>
    ///     Updates only the login-related properties of an external member via a lightweight direct SQL update.
    /// </summary>
    /// <param name="member">The external member identity carrying the new values for <c>LastLoginDate</c> and <c>SecurityStamp</c>.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult,TStatus}"/> with the updated member on success.</returns>
    /// <remarks>
    ///     Use this instead of <see cref="UpdateAsync"/> on the login path when only <c>LastLoginDate</c>
    ///     and/or <c>SecurityStamp</c> have changed. Skips the uniqueness checks and full-DTO mapping
    ///     performed by the full update, and deliberately does <em>not</em> bump <c>UpdateDate</c> —
    ///     login is not treated as a member update. The
    ///     <see cref="Constants.Conventions.Member.IndexableFieldsChangedStateKey"/> notification-state
    ///     flag is set to <c>false</c> so that search indexing can skip re-indexing on login; note that
    ///     external members are not currently indexed by search at all. Any change to real member data
    ///     (name, email, profile data, etc.) must go through <see cref="UpdateAsync"/>, which does bump
    ///     <c>UpdateDate</c>.
    /// </remarks>
    Task<Attempt<ExternalMemberIdentity, ExternalMemberOperationStatus>> UpdateLoginPropertiesAsync(ExternalMemberIdentity member, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes an external member by its unique key.
    /// </summary>
    /// <param name="key">The unique key of the external member to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult,TStatus}"/> with the deleted member on success, or a not-found status.</returns>
    Task<Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus>> DeleteAsync(Guid key, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the role names assigned to an external member.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A collection of role names.</returns>
    Task<IEnumerable<string>> GetRolesAsync(Guid memberKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Assigns roles to an external member.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member.</param>
    /// <param name="roleNames">The names of the roles to assign.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult,TStatus}"/> indicating the operation result.</returns>
    Task<Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus>> AssignRolesAsync(Guid memberKey, string[] roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Removes roles from an external member.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member.</param>
    /// <param name="roleNames">The names of the roles to remove.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult,TStatus}"/> indicating the operation result.</returns>
    Task<Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus>> RemoveRolesAsync(Guid memberKey, string[] roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Converts an external-only member to a full content-based member.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member to convert.</param>
    /// <param name="memberTypeAlias">The alias of the member type to use for the content-based member.</param>
    /// <param name="mapProfileData">
    ///     A callback invoked after the content member is created but before it is saved, or <c>null</c> for none.
    ///     Receives the new <see cref="IMember"/> and the external member's <c>profileData</c> JSON string,
    ///     allowing the developer to map profile data fields to content properties
    ///     (e.g. <c>member.SetValue("department", ...)</c>).
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An <see cref="Attempt{TResult,TStatus}"/> with the newly created <see cref="IMember"/> on success. When
    ///     the content member is not saved, or its group memberships cannot be carried over, nothing is changed:
    ///     the external member is left as it is and the status is
    ///     <see cref="ExternalMemberOperationStatus.InvalidName" /> when the member has no name or one that is too long, otherwise
    ///     <see cref="ExternalMemberOperationStatus.CancelledByNotification" />.
    /// </returns>
    Task<Attempt<IMember?, ExternalMemberOperationStatus>> ConvertToContentMemberAsync(Guid memberKey, string memberTypeAlias, Action<IMember, string?>? mapProfileData, CancellationToken cancellationToken);
}
