// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Models;
using Umbraco.Extensions;
using IScopeAccessor = Umbraco.Cms.Core.Scoping.EFCore.IScopeAccessor;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     A cache policy for the async (EF Core) member repository's lookup of a member by username.
/// </summary>
/// <remarks>
///     Entries are filed in the <see cref="IMember" /> isolated cache under
///     <see cref="CacheKeys.MemberUserNameCachePrefix" /> followed by the username, the key the member cache
///     refresher clears, and next to the entries the repository's own policy files by key.
/// </remarks>
internal sealed class AsyncMemberRepositoryUsernameCachePolicy : AsyncDefaultRepositoryCachePolicy<IMember, string>
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="AsyncMemberRepositoryUsernameCachePolicy" /> class.
    /// </summary>
    /// <param name="cache">The application policy cache.</param>
    /// <param name="scopeAccessor">The scope accessor for accessing the current scope.</param>
    /// <param name="options">The cache policy options.</param>
    /// <param name="repositoryCacheVersionService">The service for managing cache version synchronization.</param>
    /// <param name="cacheSyncService">The service for synchronizing cache changes across servers.</param>
    public AsyncMemberRepositoryUsernameCachePolicy(
        IAppPolicyCache cache,
        IScopeAccessor scopeAccessor,
        AsyncRepositoryCachePolicyOptions options,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        ICacheSyncService cacheSyncService)
        : base(cache, scopeAccessor, options, repositoryCacheVersionService, cacheSyncService)
    {
    }

    /// <summary>
    ///     Gets the member with the given username from the cache, or reads and caches it when it is not there.
    /// </summary>
    /// <param name="username">The username of the member.</param>
    /// <param name="performGetByUsername">Reads the member from the data store.</param>
    /// <returns>The member, or <c>null</c> when no member has that username.</returns>
    public async Task<IMember?> GetByUsernameAsync(string username, Func<string, Task<IMember?>> performGetByUsername)
    {
        await EnsureCacheIsSyncedAsync();

        var cacheKey = GetUsernameCacheKey(username);
        IMember? fromCache = Cache.GetCacheItem<IMember>(cacheKey);
        if (fromCache is not null)
        {
            return fromCache;
        }

        IMember? entity = await performGetByUsername(username);
        if (entity is { HasIdentity: true })
        {
            InsertEntity(cacheKey, entity);
        }

        return entity;
    }

    /// <summary>
    ///     Removes the member cached for the given username and registers the change for the other servers.
    /// </summary>
    /// <param name="username">The username the member is cached under.</param>
    public async Task DeleteByUsernameAsync(string username)
    {
        await RegisterCacheChangeAsync();

        Cache.ClearByKey(GetUsernameCacheKey(username));
    }

    private string GetUsernameCacheKey(string username) => GetEntityCacheKey(CacheKeys.MemberUserNameCachePrefix + username);
}
