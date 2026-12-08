using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Defines the repository contract for <see cref="IMember" /> entities.
/// </summary>
/// <remarks>
///     <para>
///         Members live at the root and are never trashed. Every member is therefore a child of the root:
///         <see cref="IAsyncContentRepository{TEntity}.GetRootContentAsync" /> and
///         <see cref="IAsyncContentRepository{TEntity}.GetChildrenAsync" /> without a parent return all of them. A
///         member has no children or descendants, the recycle bin is always empty, and
///         <see cref="IAsyncContentRepository{TEntity}.RecycleBinKey" /> is not supported.
///     </para>
///     <para>
///         A username or an email address given whole is matched whatever its case, and so is any value a find
///         method matches exactly. Everything else is compared as the database's collation has it: member group
///         names, and the patterns and filter texts matched against names, usernames and email addresses.
///     </para>
/// </remarks>
public interface IAsyncMemberRepository : IAsyncContentRepository<IMember>
{
    /// <summary>
    ///     Gets the member with the given username.
    /// </summary>
    /// <remarks>
    ///     The member may be served from a cache keyed by the username.
    /// </remarks>
    /// <param name="username">The username of the member, in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member, or <c>null</c> when no member has that username.</returns>
    Task<IMember?> GetByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets every member with the given email address.
    /// </summary>
    /// <param name="email">The email address, in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The members with that email address; empty when there are none.</returns>
    Task<IEnumerable<IMember>> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    ///     Returns a value indicating whether a member with the given username exists.
    /// </summary>
    /// <param name="username">The username to look for, in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c> if a member has that username; otherwise, <c>false</c>.</returns>
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the number of members in the given account state.
    /// </summary>
    /// <param name="countType">Which members to count: all of them, the locked out ones or the approved ones.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of members in that state.</returns>
    Task<int> CountAsync(MemberCountType countType, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the keys of the members with the given usernames.
    /// </summary>
    /// <param name="usernames">The usernames to look up, each in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The keys of the members found; a username no member has is left out.</returns>
    Task<IEnumerable<Guid>> GetKeysByUsernamesAsync(IReadOnlyCollection<string> usernames, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the members that belong to a member group with the given name.
    /// </summary>
    /// <remarks>
    ///     Every member group whose name equals the given name under the database's collation counts, and a
    ///     member that belongs to more than one of them is returned once.
    /// </remarks>
    /// <param name="groupName">The name of the member group.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     The members of those groups, most recently updated first; empty when no group has that name.
    /// </returns>
    Task<IEnumerable<IMember>> GetByMemberGroupAsync(string groupName, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the members that hold a role and whose username matches a value.
    /// </summary>
    /// <param name="roleName">
    ///     The name of the role. A member holds it through any member group with that name, matched as in
    ///     <see cref="GetByMemberGroupAsync" />, and is returned once.
    /// </param>
    /// <param name="usernameToMatch">
    ///     The value to match usernames against. With <see cref="StringPropertyMatchType.Wildcard" /> it is passed
    ///     to the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other pattern
    ///     syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the username.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matching members that hold the role; empty when no group has that name.</returns>
    Task<IEnumerable<IMember>> FindMembersInRoleAsync(string roleName, string usernameToMatch, StringPropertyMatchType matchType, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a page of the members whose name matches a value, ordered by name.
    /// </summary>
    /// <param name="value">
    ///     The value to match names against. With <see cref="StringPropertyMatchType.Wildcard" /> it is passed to
    ///     the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other pattern
    ///     syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the name.</param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A page of the matching members and the total number of matches.</returns>
    Task<PagedModel<IMember>> FindByDisplayNameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a page of the members whose email address matches a value, ordered by email address.
    /// </summary>
    /// <param name="value">
    ///     The value to match email addresses against. With <see cref="StringPropertyMatchType.Wildcard" /> it is
    ///     passed to the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other
    ///     pattern syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the email address.</param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A page of the matching members and the total number of matches.</returns>
    Task<PagedModel<IMember>> FindByEmailAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a page of the members whose username matches a value, ordered by username.
    /// </summary>
    /// <param name="value">
    ///     The value to match usernames against. With <see cref="StringPropertyMatchType.Wildcard" /> it is passed
    ///     to the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other pattern
    ///     syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the username.</param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A page of the matching members and the total number of matches.</returns>
    Task<PagedModel<IMember>> FindByUsernameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a page of the members matching a filter.
    /// </summary>
    /// <param name="filter">
    ///     The criteria a member must meet: its member type, a member group it belongs to, its approval and lockout
    ///     state, and a text that its name, email address or username contains or that is its id or key.
    /// </param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="ordering">
    ///     The field to order by: the username, the name, the email address or the member type; <c>null</c> for
    ///     ascending id.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A page of the matching members, in the requested order, and the total number of matches.</returns>
    /// <exception cref="NotSupportedException">The ordering names a field members cannot be filtered in order of.</exception>
    Task<PagedModel<IMember>> GetPagedByFilterAsync(MemberFilter filter, int skip, int take, Ordering? ordering, CancellationToken cancellationToken);

    /// <summary>
    ///     Persists what a login changes on a member, the last login date and the security stamp, without saving
    ///     the member as a whole.
    /// </summary>
    /// <remarks>
    ///     A login is not an edit: the member's update date is left as it is. Only the last login date and the
    ///     security stamp are written, each only when it changed on the entity, and nothing happens when neither
    ///     did. After the write every pending change on the member is reset, also the ones that were not saved.
    /// </remarks>
    /// <param name="member">The member that logged in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task UpdateLoginPropertiesAsync(IMember member, CancellationToken cancellationToken);
}
