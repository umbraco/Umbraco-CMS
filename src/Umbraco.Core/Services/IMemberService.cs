using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Defines the Member Service, which is an easy access to operations involving <see cref="IMember" /> and the
///     roles members hold.
/// </summary>
/// <remarks>
///     <para>
///         Every persistence member is asynchronous, takes Guid keys and reports expected failures through an
///         <see cref="Attempt{TStatus}" />; only <see cref="Create" />, which builds a member in memory, is
///         synchronous.
///     </para>
///     <para>
///         A role is a member group, identified by its name. A username or an email address looked up whole, a
///         value a find method matches exactly, and a role name given to add, assign, replace, dissociate or delete
///         are matched whatever their case. Which letters have two cases is for the database to say: one that folds
///         only the ASCII letters, as SQLite does without an extension, tells <c>É</c> from <c>é</c>. Reading the
///         members in a role, and filtering members by role, compare the role name as the database's collation
///         has it.
///     </para>
/// </remarks>
public interface IMemberService : IAsyncContentServiceBase<IMember>
{
    /// <summary>
    ///     Gets members by their unique identifiers.
    /// </summary>
    /// <param name="keys">The unique identifiers of the members.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The members, in the order requested; a key no member has is left out.</returns>
    Task<IEnumerable<IMember>> GetByIdsAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a member by its username.
    /// </summary>
    /// <param name="username">The username of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member, or <c>null</c> if no member has that username.</returns>
    Task<IMember?> GetByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the members with the given usernames.
    /// </summary>
    /// <param name="usernames">The usernames of the members, each in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The members found, in no particular order; a username no member has is left out.</returns>
    Task<IEnumerable<IMember>> GetByUsernamesAsync(IEnumerable<string> usernames, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a member by its email address.
    /// </summary>
    /// <param name="email">The email address of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     The member, or <c>null</c> if no member has that email address. When several members share it, the first
    ///     one found is returned.
    /// </returns>
    Task<IMember?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets every member with a given email address.
    /// </summary>
    /// <param name="email">The email address.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The members with that email address.</returns>
    Task<IEnumerable<IMember>> GetMembersByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a value indicating whether a member with a given username exists.
    /// </summary>
    /// <param name="username">The username to look for.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c> if a member has that username; otherwise, <c>false</c>.</returns>
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Counts the members in a given account state.
    /// </summary>
    /// <param name="countType">Which members to count: all of them, the locked out ones or the approved ones.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member count.</returns>
    Task<int> CountAsync(MemberCountType countType, CancellationToken cancellationToken);

    /// <summary>
    ///     Counts the members of a given member type.
    /// </summary>
    /// <param name="memberTypeAlias">The member type alias, or <c>null</c> for all types.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member count.</returns>
    Task<int> CountAsync(string? memberTypeAlias, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged list of all members.
    /// </summary>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="ordering">The ordering specification, or <c>null</c> to order by username.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A paged result containing the members.</returns>
    Task<PagedModel<IMember>> GetPagedAsync(int skip, int take, Ordering? ordering, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged list of the members of a given member type.
    /// </summary>
    /// <param name="memberTypeKey">The Guid key of the member type.</param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="ordering">The ordering specification, or <c>null</c> to order by username.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A paged result containing the matching members.</returns>
    Task<PagedModel<IMember>> GetPagedOfTypeAsync(Guid memberTypeKey, int skip, int take, Ordering? ordering, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged list of the members matching a filter.
    /// </summary>
    /// <param name="filter">
    ///     The criteria a member must meet: its member type, a member group it belongs to, its approval and lockout
    ///     state, and a text that its name, email address or username contains or that is its id or key.
    /// </param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="ordering">
    ///     The field to order by: the username, the name, the email address or the member type; <c>null</c> to order
    ///     by username.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A paged result containing the matching members.</returns>
    /// <exception cref="NotSupportedException">
    ///     The ordering names a field other than the username, the name, the email address or the member type.
    /// </exception>
    Task<PagedModel<IMember>> FilterAsync(MemberFilter filter, int skip, int take, Ordering? ordering, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged list of the members whose name matches a value, ordered by name.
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
    /// <returns>A paged result containing the matching members.</returns>
    Task<PagedModel<IMember>> FindByDisplayNameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged list of the members whose email address matches a value, ordered by email address.
    /// </summary>
    /// <param name="value">
    ///     The value to match email addresses against. With <see cref="StringPropertyMatchType.Wildcard" /> it is passed to
    ///     the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other pattern
    ///     syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the email address.</param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A paged result containing the matching members.</returns>
    Task<PagedModel<IMember>> FindByEmailAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a paged list of the members whose username matches a value, ordered by username.
    /// </summary>
    /// <param name="value">
    ///     The value to match usernames against. With <see cref="StringPropertyMatchType.Wildcard" /> it is passed to
    ///     the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other pattern
    ///     syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the username.</param>
    /// <param name="skip">The number of members to skip.</param>
    /// <param name="take">The maximum number of members to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A paged result containing the matching members.</returns>
    Task<PagedModel<IMember>> FindByUsernameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the members that hold a given role.
    /// </summary>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The members holding the role, most recently updated first; empty when no role has that name.</returns>
    Task<IEnumerable<IMember>> GetMembersInRoleAsync(string roleName, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the members that hold a given role and whose username matches a value.
    /// </summary>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="usernameToMatch">
    ///     The value to match usernames against. With <see cref="StringPropertyMatchType.Wildcard" /> it is passed
    ///     to the database as a LIKE pattern as it is: <c>%</c> and <c>_</c> are wildcards, and any other pattern
    ///     syntax depends on the database. Otherwise it is matched literally, and with
    ///     <see cref="StringPropertyMatchType.Exact" /> whatever its case.
    /// </param>
    /// <param name="matchType">How the value is matched against the username.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matching members holding the role; empty when no role has that name.</returns>
    Task<IEnumerable<IMember>> FindMembersInRoleAsync(string roleName, string usernameToMatch, StringPropertyMatchType matchType, CancellationToken cancellationToken);

    /// <summary>
    ///     Creates a member without persisting it.
    /// </summary>
    /// <remarks>
    ///     The email address is trimmed and lower-cased. The member has no id until it is saved.
    /// </remarks>
    /// <param name="username">The username of the member.</param>
    /// <param name="email">The email address of the member.</param>
    /// <param name="name">The name of the member.</param>
    /// <param name="memberTypeAlias">The alias of the member type.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The new, unsaved member.</returns>
    /// <exception cref="ArgumentException">No member type has that alias.</exception>
    Task<IMember> CreateAsync(string username, string email, string name, string memberTypeAlias, CancellationToken cancellationToken);

    /// <summary>
    ///     Creates a member without persisting it.
    /// </summary>
    /// <remarks>
    ///     The email address is trimmed and lower-cased. The member has no id until it is saved.
    /// </remarks>
    /// <param name="username">The username of the member.</param>
    /// <param name="email">The email address of the member.</param>
    /// <param name="name">The name of the member.</param>
    /// <param name="memberType">The member type.</param>
    /// <returns>The new, unsaved member.</returns>
    IMember Create(string username, string email, string name, IMemberType memberType);

    /// <summary>
    ///     Creates and saves a member.
    /// </summary>
    /// <remarks>
    ///     The email address is trimmed and lower-cased. The member is created without a password; to store one,
    ///     create the member, set <see cref="IMembershipUser.RawPasswordValue" /> and save it.
    /// </remarks>
    /// <param name="username">The username of the member.</param>
    /// <param name="email">The email address of the member.</param>
    /// <param name="name">The name of the member.</param>
    /// <param name="memberTypeAlias">The alias of the member type.</param>
    /// <param name="isApproved">Whether the member is approved.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt with the created and saved member on success. When the save is rejected, for example with
    ///     <see cref="ContentSaveOperationStatus.CancelledByNotification" /> or
    ///     <see cref="ContentSaveOperationStatus.InvalidName" />, nothing is saved and the result is <c>null</c>.
    /// </returns>
    /// <exception cref="ArgumentException">No member type has that alias.</exception>
    Task<Attempt<IMember?, ContentSaveOperationStatus>> CreateAndSaveAsync(string username, string email, string name, string memberTypeAlias, bool isApproved, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Creates and saves a member.
    /// </summary>
    /// <remarks>
    ///     The email address is trimmed and lower-cased. The member is created without a password; to store one,
    ///     create the member, set <see cref="IMembershipUser.RawPasswordValue" /> and save it.
    /// </remarks>
    /// <param name="username">The username of the member.</param>
    /// <param name="email">The email address of the member.</param>
    /// <param name="name">The name of the member.</param>
    /// <param name="memberType">The member type.</param>
    /// <param name="isApproved">Whether the member is approved.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt with the created and saved member on success. When the save is rejected, for example with
    ///     <see cref="ContentSaveOperationStatus.CancelledByNotification" /> or
    ///     <see cref="ContentSaveOperationStatus.InvalidName" />, nothing is saved and the result is <c>null</c>.
    /// </returns>
    /// <exception cref="ArgumentException">The member type does not exist, or another member type has its alias.</exception>
    Task<Attempt<IMember?, ContentSaveOperationStatus>> CreateAndSaveAsync(string username, string email, string name, IMemberType memberType, bool isApproved, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Saves a member.
    /// </summary>
    /// <param name="member">The member to save.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="ContentSaveOperationStatus.InvalidName" /> when the
    ///     member has no name or one longer than <see cref="Constants.Validation.MaxNameLength" /> characters, checked
    ///     before any notification is published, or
    ///     <see cref="ContentSaveOperationStatus.CancelledByNotification" />; nothing is saved on either.
    /// </returns>
    Task<Attempt<ContentSaveOperationStatus>> SaveAsync(IMember member, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Saves a member, publishing only the chosen notifications.
    /// </summary>
    /// <param name="member">The member to save.</param>
    /// <param name="options">Which of the saving and saved notifications to publish.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="ContentSaveOperationStatus.InvalidName" /> when the
    ///     member has no name or one longer than <see cref="Constants.Validation.MaxNameLength" /> characters, checked
    ///     before any notification is published, or
    ///     <see cref="ContentSaveOperationStatus.CancelledByNotification" />; nothing is saved on either.
    /// </returns>
    Task<Attempt<ContentSaveOperationStatus>> SaveAsync(IMember member, PublishNotificationSaveOptions options, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Saves only what a login changes on a member: the last login date and the security stamp.
    /// </summary>
    /// <remarks>
    ///     A login is not an edit, so the member's update date is left as it is and no audit entry is written. The
    ///     saving and saved notifications are published, marked as a login-only update.
    /// </remarks>
    /// <param name="member">The member that logged in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="ContentSaveOperationStatus.CancelledByNotification" />,
    ///     with nothing saved, when a notification handler cancels the update.
    /// </returns>
    Task<Attempt<ContentSaveOperationStatus>> UpdateLoginPropertiesAsync(IMember member, CancellationToken cancellationToken);

    /// <summary>
    ///     Permanently deletes a member.
    /// </summary>
    /// <param name="member">The member to delete.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="ContentDeleteOperationStatus.CancelledByNotification" />,
    ///     with nothing deleted, when a notification handler cancels the delete.
    /// </returns>
    Task<Attempt<ContentDeleteOperationStatus>> DeleteAsync(IMember member, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Permanently deletes every member of a given member type.
    /// </summary>
    /// <param name="memberTypeKey">The Guid key of the member type.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="ContentDeleteOfTypesOperationStatus.NotFound" /> when
    ///     a member type does not exist, or <see cref="ContentDeleteOfTypesOperationStatus.CancelledByNotification" />;
    ///     nothing is deleted on either. A delete writes one audit entry for the user.
    /// </returns>
    Task<Attempt<ContentDeleteOfTypesOperationStatus>> DeleteOfTypeAsync(Guid memberTypeKey, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Permanently deletes every member of the given member types.
    /// </summary>
    /// <param name="memberTypeKeys">The Guid keys of the member types.</param>
    /// <param name="userKey">The Guid key of the user performing the action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="ContentDeleteOfTypesOperationStatus.NotFound" /> when
    ///     a member type does not exist, or <see cref="ContentDeleteOfTypesOperationStatus.CancelledByNotification" />;
    ///     nothing is deleted on either. A delete writes one audit entry for the user.
    /// </returns>
    Task<Attempt<ContentDeleteOfTypesOperationStatus>> DeleteOfTypesAsync(IEnumerable<Guid> memberTypeKeys, Guid userKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Adds a role. Nothing happens when a role with that name already exists.
    /// </summary>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="MemberRoleOperationStatus.InvalidRoleName" /> when the
    ///     role name is null, empty or white space, or <see cref="MemberRoleOperationStatus.CancelledByNotification" />
    ///     when a notification handler cancels creating the role; nothing is created on either.
    /// </returns>
    Task<Attempt<MemberRoleOperationStatus>> AddRoleAsync(string roleName, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets all roles.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member groups that are the roles.</returns>
    Task<IEnumerable<IMemberGroup>> GetAllRolesAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the roles a member holds.
    /// </summary>
    /// <param name="memberKey">The Guid key of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The names of the roles; empty when the member is unknown or holds none.</returns>
    Task<IEnumerable<string>> GetAllRolesAsync(Guid memberKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the roles a member holds.
    /// </summary>
    /// <param name="username">The username of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The names of the roles; empty when the member is unknown or holds none.</returns>
    Task<IEnumerable<string>> GetAllRolesByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes a role, and with it every member group that has its name.
    /// </summary>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="failIfInUse">
    ///     Whether to leave the role in place and fail with <see cref="MemberRoleOperationStatus.RoleInUse" /> when a
    ///     member holds it.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="MemberRoleOperationStatus.RoleNotFound" /> when no
    ///     role has the name, <see cref="MemberRoleOperationStatus.RoleInUse" /> as described above, or
    ///     <see cref="MemberRoleOperationStatus.CancelledByNotification" /> when a notification handler cancels the
    ///     delete of a member group with the name. The other member groups with the name are deleted all the same.
    /// </returns>
    Task<Attempt<MemberRoleOperationStatus>> DeleteRoleAsync(string roleName, bool failIfInUse, CancellationToken cancellationToken);

    /// <summary>
    ///     Assigns roles to members, creating the roles that do not exist yet.
    /// </summary>
    /// <remarks>
    ///     A key no member has is skipped. Nothing happens when none of the members exist.
    /// </remarks>
    /// <param name="memberKeys">The Guid keys of the members.</param>
    /// <param name="roleNames">The names of the roles.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="MemberRoleOperationStatus.InvalidRoleName" /> when a
    ///     role name is null, empty or white space, or <see cref="MemberRoleOperationStatus.CancelledByNotification" />
    ///     when a notification handler cancels creating the missing roles; nothing is created or assigned on either.
    /// </returns>
    Task<Attempt<MemberRoleOperationStatus>> AssignRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Removes roles from members.
    /// </summary>
    /// <remarks>
    ///     A key no member has and a name no role has are skipped. Nothing happens when none of the members exist.
    /// </remarks>
    /// <param name="memberKeys">The Guid keys of the members.</param>
    /// <param name="roleNames">The names of the roles.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An attempt carrying the operation status.</returns>
    Task<Attempt<MemberRoleOperationStatus>> DissociateRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Replaces every role of the members with the given roles, creating the roles that do not exist yet.
    /// </summary>
    /// <remarks>
    ///     An empty set of roles leaves the members with no roles. A key no member has is skipped. Nothing happens
    ///     when none of the members exist.
    /// </remarks>
    /// <param name="memberKeys">The Guid keys of the members.</param>
    /// <param name="roleNames">The names of the roles the members end up with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="MemberRoleOperationStatus.InvalidRoleName" /> when a
    ///     role name is null, empty or white space, or <see cref="MemberRoleOperationStatus.CancelledByNotification" />
    ///     when a notification handler cancels creating the missing roles; nothing is created or assigned on either.
    /// </returns>
    Task<Attempt<MemberRoleOperationStatus>> ReplaceRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Assigns roles to the members with the given usernames, creating the roles that do not exist yet.
    /// </summary>
    /// <remarks>
    ///     A username no member has is skipped. Nothing happens when none of the members exist.
    /// </remarks>
    /// <param name="usernames">The usernames of the members.</param>
    /// <param name="roleNames">The names of the roles.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="MemberRoleOperationStatus.InvalidRoleName" /> when a
    ///     role name is null, empty or white space, or <see cref="MemberRoleOperationStatus.CancelledByNotification" />
    ///     when a notification handler cancels creating the missing roles; nothing is created or assigned on either.
    /// </returns>
    Task<Attempt<MemberRoleOperationStatus>> AssignRolesByUsernameAsync(IReadOnlyCollection<string> usernames, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Removes roles from the members with the given usernames.
    /// </summary>
    /// <remarks>
    ///     A username no member has and a name no role has are skipped. Nothing happens when none of the members
    ///     exist.
    /// </remarks>
    /// <param name="usernames">The usernames of the members.</param>
    /// <param name="roleNames">The names of the roles.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An attempt carrying the operation status.</returns>
    Task<Attempt<MemberRoleOperationStatus>> DissociateRolesByUsernameAsync(IReadOnlyCollection<string> usernames, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Replaces every role of the members with the given usernames with the given roles, creating the roles that
    ///     do not exist yet.
    /// </summary>
    /// <remarks>
    ///     An empty set of roles leaves the members with no roles. A username no member has is skipped. Nothing
    ///     happens when none of the members exist.
    /// </remarks>
    /// <param name="usernames">The usernames of the members.</param>
    /// <param name="roleNames">The names of the roles the members end up with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     An attempt carrying the operation status: <see cref="MemberRoleOperationStatus.InvalidRoleName" /> when a
    ///     role name is null, empty or white space, or <see cref="MemberRoleOperationStatus.CancelledByNotification" />
    ///     when a notification handler cancels creating the missing roles; nothing is created or assigned on either.
    /// </returns>
    Task<Attempt<MemberRoleOperationStatus>> ReplaceRolesByUsernameAsync(IReadOnlyCollection<string> usernames, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);
}
