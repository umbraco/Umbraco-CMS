using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Defines the MemberGroupService, which provides operations for managing <see cref="IMemberGroup"/> objects.
/// </summary>
public interface IMemberGroupService : IService
{
    /// <summary>
    ///     Gets a member group by its name.
    /// </summary>
    /// <param name="name">The name of the member group, in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member group, or <c>null</c> if no member group has that name.</returns>
    Task<IMemberGroup?> GetByNameAsync(string name, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets the member groups with the given names.
    /// </summary>
    /// <param name="names">The names of the member groups, each in any case.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///     For each name, the group <see cref="GetByNameAsync" /> returns for it, in no particular order; a name no
    ///     member group has is left out.
    /// </returns>
    Task<IEnumerable<IMemberGroup>> GetByNamesAsync(IEnumerable<string> names, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets a member group by its key.
    /// </summary>
    /// <param name="key">The key of the member group.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member group, or <c>null</c> if no member group has that key.</returns>
    Task<IMemberGroup?> GetAsync(Guid key, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets member groups by their keys.
    /// </summary>
    /// <param name="keys">The keys of the member groups.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member groups found; a key no member group has is left out.</returns>
    Task<IEnumerable<IMemberGroup>> GetAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken);

    /// <summary>
    ///     Gets all member groups.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The member groups.</returns>
    Task<IEnumerable<IMemberGroup>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Creates a member group.
    /// </summary>
    /// <param name="memberGroup">The member group to create.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An attempt carrying the operation status, and the created member group if it succeeded.</returns>
    Task<Attempt<IMemberGroup?, MemberGroupOperationStatus>> CreateAsync(IMemberGroup memberGroup, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes a member group, and with it the links to the members that belong to it.
    /// </summary>
    /// <param name="key">The key of the member group to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An attempt carrying the operation status, and the deleted member group if it succeeded.</returns>
    Task<Attempt<IMemberGroup?, MemberGroupOperationStatus>> DeleteAsync(Guid key, CancellationToken cancellationToken);

    /// <summary>
    ///     Updates a member group.
    /// </summary>
    /// <param name="memberGroup">The member group to update.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An attempt carrying the operation status, and the updated member group if it succeeded.</returns>
    Task<Attempt<IMemberGroup?, MemberGroupOperationStatus>> UpdateAsync(IMemberGroup memberGroup, CancellationToken cancellationToken);
}
