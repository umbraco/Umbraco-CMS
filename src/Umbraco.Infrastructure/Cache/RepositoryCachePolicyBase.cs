// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Umbraco.Cms.Core.Cache;

/// <summary>
///     A base class for repository cache policies.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TId">The type of the identifier.</typeparam>
public abstract class RepositoryCachePolicyBase<TEntity, TId> : IRepositoryCachePolicy<TEntity, TId>
    where TEntity : class, IEntity
{
    private readonly IAppPolicyCache _globalCache;
    private readonly IScopeAccessor _scopeAccessor;
    private readonly IRepositoryCacheVersionService _cacheVersionService;
    private readonly ICacheSyncService _cacheSyncService;

    protected RepositoryCachePolicyBase(
        IAppPolicyCache globalCache,
        IScopeAccessor scopeAccessor,
        IRepositoryCacheVersionService cacheVersionService,
        ICacheSyncService cacheSyncService)
    {
        _globalCache = globalCache ?? throw new ArgumentNullException(nameof(globalCache));
        _scopeAccessor = scopeAccessor ?? throw new ArgumentNullException(nameof(scopeAccessor));
        _cacheVersionService = cacheVersionService;
        _cacheSyncService = cacheSyncService;
    }

    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 18.")]
    protected RepositoryCachePolicyBase(IAppPolicyCache globalCache, IScopeAccessor scopeAccessor)
    : this(
        globalCache,
        scopeAccessor,
        StaticServiceProvider.Instance.GetRequiredService<IRepositoryCacheVersionService>(),
        StaticServiceProvider.Instance.GetRequiredService<ICacheSyncService>())
    {
    }

    /// <summary>
    ///     Gets the cache to read and write, depending on the ambient scope's <see cref="Scoping.RepositoryCacheMode" />.
    /// </summary>
    protected IAppPolicyCache Cache => RepositoryCacheSelector.Select<TEntity>(_scopeAccessor.AmbientScope, _globalCache);

    /// <inheritdoc />
    public abstract TEntity? Get(TId? id, Func<TId?, TEntity?> performGet, Func<TId[]?, IEnumerable<TEntity>?> performGetAll);

    /// <inheritdoc />
    public abstract TEntity? GetCached(TId id);

    /// <inheritdoc />
    public abstract bool Exists(TId id, Func<TId, bool> performExists, Func<TId[], IEnumerable<TEntity>?> performGetAll);

    /// <inheritdoc />
    public abstract void Create(TEntity entity, Action<TEntity> persistNew);

    /// <inheritdoc />
    public abstract void Update(TEntity entity, Action<TEntity> persistUpdated);

    /// <inheritdoc />
    public abstract void Delete(TEntity entity, Action<TEntity> persistDeleted);

    /// <inheritdoc />
    public abstract TEntity[] GetAll(TId[]? ids, Func<TId[]?, IEnumerable<TEntity>?> performGetAll);

    /// <inheritdoc />
    public abstract void ClearAll();

    /// <summary>
    /// Ensures that the cache is synced with the database.
    /// </summary>
    protected void EnsureCacheIsSynced()
        => _cacheVersionService.EnsureCacheIsSynced<TEntity>(_cacheSyncService);

    /// <summary>
    /// Registers a change in the cache.
    /// </summary>
    // TODO (V20): call SetCacheUpdatedAsync once locks and notification publishing are asynchronous.
    protected void RegisterCacheChange() => _cacheVersionService.SetCacheUpdated<TEntity>();
}
