using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Infrastructure.Scoping;

/// <summary>
///     A scope that keeps the repository caches of the entity types written in it local to the scope, so the global
///     caches never hold uncommitted data.
/// </summary>
internal interface IRepositoryCacheScope
{
    /// <summary>
    ///     Switches <typeparamref name="TEntity" /> to scope-local caches for the rest of the outermost scope, when that
    ///     scope is in <see cref="RepositoryCacheMode.Default" /> mode.
    /// </summary>
    /// <typeparam name="TEntity">The written entity type.</typeparam>
    void MarkRepositoryCacheWritten<TEntity>();

    /// <summary>
    ///     Gets the cache for <typeparamref name="TEntity" /> in <see cref="RepositoryCacheMode.Default" /> mode: the
    ///     scope-local cache once the type was written in the scope, otherwise the global cache.
    /// </summary>
    /// <typeparam name="TEntity">The cached entity type.</typeparam>
    /// <param name="globalCache">The global cache.</param>
    /// <returns>The cache to use.</returns>
    IAppPolicyCache GetRepositoryCache<TEntity>(IAppPolicyCache globalCache);
}
