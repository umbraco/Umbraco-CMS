using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Defines the repository for member groups and for the links between members and the groups they belong to.
/// </summary>
/// <remarks>
///     Member groups are the roles members are assigned to. The repository persists groups and links only; creating
///     a role that does not exist yet, and the notifications that go with it, is the service's job.
/// </remarks>
public interface IAsyncMemberGroupRepository : IAsyncReadWriteRepository<Guid, IMemberGroup>
{
    /// <summary>
    ///     Gets the member group with the given name.
    /// </summary>
    /// <remarks>
    ///     The result may come from a cache that is filled when a group is read, also inside a scope that is not
    ///     committed yet, so an entry can outlive a scope that rolls back. To decide during a write whether a role
    ///     exists, use <see cref="GetByNamesAsync" />, which always reads the database.
    /// </remarks>
    /// <param name="name">The name of the group.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     The group, or <c>null</c> when no group has that name. The database's collation decides what matches; when
    ///     more than one group does, the first created (lowest id) is returned.
    /// </returns>
    Task<IMemberGroup?> GetByNameAsync(string name, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the member groups that have any of the given names, so a caller can tell in one read which roles
    ///     exist and which it has to create. The groups are always read from the database, never from a cache.
    /// </summary>
    /// <param name="names">The names to look up; the database's collation decides what matches.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Every group one of the names matches, several when groups share a name; names no group has are left out.</returns>
    Task<IEnumerable<IMemberGroup>> GetByNamesAsync(IReadOnlyCollection<string> names, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the member groups a member belongs to.
    /// </summary>
    /// <param name="memberKey">The key of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The groups the member belongs to; empty when the member is unknown or belongs to none.</returns>
    Task<IEnumerable<IMemberGroup>> GetMemberGroupsForMemberAsync(Guid memberKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the member groups a member belongs to.
    /// </summary>
    /// <param name="username">The username of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The groups the member belongs to; empty when the member is unknown or belongs to none.</returns>
    Task<IEnumerable<IMemberGroup>> GetMemberGroupsForMemberAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    ///     Assigns roles to members, adding only the links that are missing. The database's collation decides which
    ///     group a role name means, as in <see cref="GetByNameAsync" />.
    /// </summary>
    /// <param name="memberKeys">
    ///     The keys of the members. A key no member has is skipped, so one missing member does not stop the roles
    ///     being assigned to the others.
    /// </param>
    /// <param name="roleNames">The names of the roles.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="InvalidOperationException">A role name no group has.</exception>
    Task AssignRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Replaces every role of the members with the given roles, as <see cref="GetByNameAsync" /> resolves them; an
    ///     empty set of roles leaves the members with no roles.
    /// </summary>
    /// <param name="memberKeys">The keys of the members. A key no member has is skipped.</param>
    /// <param name="roleNames">The names of the roles the members end up with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="InvalidOperationException">A role name no group has.</exception>
    Task ReplaceRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);

    /// <summary>
    ///     Removes roles from members. A name removes the links to every group it matches under the database's
    ///     collation, not only the first created; a name no group has and a key no member has are ignored.
    /// </summary>
    /// <param name="memberKeys">The keys of the members.</param>
    /// <param name="roleNames">The names of the roles to remove.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task DissociateRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);
}
