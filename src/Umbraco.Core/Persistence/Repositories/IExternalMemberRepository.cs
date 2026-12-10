// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Defines the repository for external-only members that are not backed by the content system.
/// </summary>
/// <remarks>
///     A username or an email address is matched whole and whatever its case, as the member repository matches
///     them, so the two member stores agree on what a duplicate is. Which letters have two cases is for the
///     database to say: one that folds only the ASCII letters, as SQLite does without an extension, tells
///     <c>É</c> from <c>é</c>.
/// </remarks>
public interface IExternalMemberRepository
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
    ///     Gets a paged collection of external members, ordered by username.
    /// </summary>
    /// <param name="skip">The number of items to skip.</param>
    /// <param name="take">The number of items to take.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="PagedModel{T}"/> containing the external members.</returns>
    Task<PagedModel<ExternalMemberIdentity>> GetPagedAsync(int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Creates a new external member in the database.
    /// </summary>
    /// <param name="member">
    ///     The external member identity to create. Its <see cref="ExternalMemberIdentity.Id" /> is set to the
    ///     identity the database assigned, and a create or update date it did not carry to the one that was stored.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task CreateAsync(ExternalMemberIdentity member, CancellationToken cancellationToken);

    /// <summary>
    ///     Updates the external member that has the key of the given identity.
    /// </summary>
    /// <param name="member">The external member identity carrying the new values.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task UpdateAsync(ExternalMemberIdentity member, CancellationToken cancellationToken);

    /// <summary>
    ///     Updates only the login-related properties of an external member.
    /// </summary>
    /// <param name="member">The external member identity carrying the new values.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <remarks>
    ///     Sets <c>lastLoginDate</c> and <c>securityStamp</c> only. Deliberately does <em>not</em>
    ///     touch <c>updateDate</c> — login is not treated as a member update, and consequently the
    ///     member index is not refreshed. Does not perform uniqueness checks or full DTO mapping.
    /// </remarks>
    Task UpdateLoginPropertiesAsync(ExternalMemberIdentity member, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes an external member, and its roles with it, by its unique key.
    /// </summary>
    /// <param name="key">The unique key of the external member to delete. A key no external member has is ignored.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task DeleteAsync(Guid key, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the role names assigned to an external member.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A collection of role names.</returns>
    Task<IEnumerable<string>> GetRolesAsync(Guid memberKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Assigns roles to an external member, adding only the ones the member does not have yet.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member. A key no external member has is ignored.</param>
    /// <param name="memberGroupKeys">The keys of the member groups to assign. A key no member group has is ignored.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task AssignRolesAsync(Guid memberKey, IReadOnlyCollection<Guid> memberGroupKeys, CancellationToken cancellationToken);

    /// <summary>
    ///     Removes roles from an external member.
    /// </summary>
    /// <param name="memberKey">The unique key of the external member.</param>
    /// <param name="memberGroupKeys">The keys of the member groups to remove.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task RemoveRolesAsync(Guid memberKey, IReadOnlyCollection<Guid> memberGroupKeys, CancellationToken cancellationToken);
}
