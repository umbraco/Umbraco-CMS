// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     Selects the cache a repository reads and writes, based on the <see cref="RepositoryCacheMode" /> of the ambient scope.
/// </summary>
internal static class RepositoryCacheSelector
{
    /// <summary>
    ///     Gets the cache for <typeparamref name="TEntity" /> in the given scope.
    /// </summary>
    /// <typeparam name="TEntity">The cached entity type.</typeparam>
    /// <param name="scope">The ambient scope.</param>
    /// <param name="globalCache">The global cache used in <see cref="RepositoryCacheMode.Default" /> mode.</param>
    /// <returns>
    ///     The global cache in <see cref="RepositoryCacheMode.Default" /> mode, the scope's isolated cache in
    ///     <see cref="RepositoryCacheMode.Scoped" /> mode, or a cache that doesn't cache in <see cref="RepositoryCacheMode.None" /> mode.
    /// </returns>
    /// <exception cref="NotSupportedException">There is no scope, or its cache mode is not supported.</exception>
    public static IAppPolicyCache Select<TEntity>(IScope? scope, IAppPolicyCache globalCache)
        => scope?.RepositoryCacheMode switch
        {
            RepositoryCacheMode.Default => globalCache,
            RepositoryCacheMode.Scoped => scope.IsolatedCaches.GetOrCreate<TEntity>(),
            RepositoryCacheMode.None => NoAppCache.Instance,
            _ => throw new NotSupportedException($"Repository cache mode {scope?.RepositoryCacheMode} is not supported."),
        };
}
