using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Infrastructure.Scoping;

/// <summary>
///     Keeps the repository caches of the entity types written in a <see cref="RepositoryCacheMode.Default" /> scope local to
///     that scope, so the global caches never hold uncommitted data.
/// </summary>
/// <remarks>
///     <para>
///         Once an entity type is written, its repositories read and write an empty scope-local cache for the rest of the
///         scope. Every key that cache touches is cleared from the matching global cache after the scope completes, and
///         nothing is cleared after a rollback, because the global cache only ever held committed data.
///     </para>
///     <para>
///         Writes that change other entity types through SQL also switch those types, matching the caches the content,
///         content type, data type, language, template and user group cache refreshers clear.
///     </para>
/// </remarks>
internal sealed class WrittenRepositoryCaches
{
    private static readonly Dictionary<Type, Type[]> _dependentTypes = new()
    {
        [typeof(IContent)] = [typeof(PublicAccessEntry), typeof(IDomain)],
        [typeof(IContentType)] = [typeof(IContent), typeof(IContentTypeComposition)],
        [typeof(IMediaType)] = [typeof(IMedia), typeof(IContentTypeComposition)],
        [typeof(IMemberType)] = [typeof(IMember), typeof(IContentTypeComposition)],
        [typeof(IDataType)] =
        [
            typeof(IContent),
            typeof(IContentType),
            typeof(IMedia),
            typeof(IMediaType),
            typeof(IMember),
            typeof(IMemberType),
            typeof(IContentTypeComposition),
        ],
        [typeof(ILanguage)] = [typeof(IDictionaryItem), typeof(IDomain), typeof(IContent), typeof(PublicAccessEntry)],
        [typeof(ITemplate)] = [typeof(IContent), typeof(IContentType), typeof(IContentTypeComposition)],
        [typeof(IUserGroup)] = [typeof(IUser)],
    };

    private readonly Lock _lock = new();
    private readonly HashSet<Type> _writtenTypes = [];
    private readonly Dictionary<(Type EntityType, IAppPolicyCache GlobalCache), LocalAppCache> _caches = [];

    /// <summary>
    ///     Switches <typeparamref name="TEntity" /> and the entity types its writes change to scope-local caches.
    /// </summary>
    /// <typeparam name="TEntity">The written entity type.</typeparam>
    public void MarkWritten<TEntity>()
    {
        lock (_lock)
        {
            _writtenTypes.Add(typeof(TEntity));
            if (_dependentTypes.TryGetValue(typeof(TEntity), out Type[]? dependentTypes))
            {
                _writtenTypes.UnionWith(dependentTypes);
            }
        }
    }

    /// <summary>
    ///     Gets the scope-local cache for <typeparamref name="TEntity" />, if it was written in this scope.
    /// </summary>
    /// <typeparam name="TEntity">The cached entity type.</typeparam>
    /// <param name="globalCache">The global cache the local cache stands in for.</param>
    /// <returns>
    ///     The scope-local cache, or <c>null</c> when <typeparamref name="TEntity" /> was not written or the global cache
    ///     doesn't cache.
    /// </returns>
    public IAppPolicyCache? GetCache<TEntity>(IAppPolicyCache globalCache)
    {
        if (globalCache is NoAppCache)
        {
            return null;
        }

        lock (_lock)
        {
            if (_writtenTypes.Contains(typeof(TEntity)) is false)
            {
                return null;
            }

            (Type, IAppPolicyCache) key = (typeof(TEntity), globalCache);
            if (_caches.TryGetValue(key, out LocalAppCache? cache) is false)
            {
                cache = new LocalAppCache(globalCache);
                _caches[key] = cache;
            }

            return cache;
        }
    }

    /// <summary>
    ///     Clears the keys the scope-local caches touched from the global caches, when the scope completed, and disposes the
    ///     scope-local caches.
    /// </summary>
    /// <param name="completed">Whether the scope completed and its transaction was committed.</param>
    public void ScopeExit(bool completed)
    {
        lock (_lock)
        {
            foreach (LocalAppCache cache in _caches.Values)
            {
                if (completed)
                {
                    cache.ClearGlobalCache();
                }

                cache.Dispose();
            }

            _caches.Clear();
        }
    }

    // Reads and writes the local cache, and records the matching clear of the global cache for every key it touches.
    private sealed class LocalAppCache : IAppPolicyCache, IDisposable
    {
        private readonly Lock _lock = new();
        private readonly DeepCloneAppCache _localCache = new(new ObjectCacheAppCache());
        private readonly IAppPolicyCache _globalCache;
        private readonly HashSet<string> _clearedKeys = [];
        private readonly HashSet<string> _clearedPrefixes = [];
        private readonly List<Action<IAppPolicyCache>> _otherClears = [];

        public LocalAppCache(IAppPolicyCache globalCache) => _globalCache = globalCache;

        public void ClearGlobalCache()
        {
            lock (_lock)
            {
                foreach (var key in _clearedKeys)
                {
                    _globalCache.Clear(key);
                }

                foreach (var keyStartsWith in _clearedPrefixes)
                {
                    _globalCache.ClearByKey(keyStartsWith);
                }

                foreach (Action<IAppPolicyCache> clear in _otherClears)
                {
                    clear(_globalCache);
                }
            }
        }

        public void Dispose() => _localCache.Dispose();

        public object? Get(string key) => _localCache.Get(key);

        public object? Get(string key, Func<object?> factory)
        {
            Record(_clearedKeys, key);
            return _localCache.Get(key, factory);
        }

        public object? Get(string key, Func<object?> factory, TimeSpan? timeout, bool isSliding = false)
        {
            Record(_clearedKeys, key);
            return _localCache.Get(key, factory, timeout, isSliding);
        }

        public void Insert(string key, Func<object?> factory, TimeSpan? timeout = null, bool isSliding = false)
        {
            Record(_clearedKeys, key);
            _localCache.Insert(key, factory, timeout, isSliding);
        }

        public IEnumerable<object?> SearchByKey(string keyStartsWith) => _localCache.SearchByKey(keyStartsWith);

        public IEnumerable<object?> SearchByRegex(string regex) => _localCache.SearchByRegex(regex);

        public void Clear()
        {
            Record(cache => cache.Clear());
            _localCache.Clear();
        }

        public void Clear(string key)
        {
            Record(_clearedKeys, key);
            _localCache.Clear(key);
        }

        public void ClearOfType(Type type)
        {
            Record(cache => cache.ClearOfType(type));
            _localCache.ClearOfType(type);
        }

        public void ClearOfType<T>()
        {
            Record(cache => cache.ClearOfType<T>());
            _localCache.ClearOfType<T>();
        }

        public void ClearOfType<T>(Func<string, T, bool> predicate)
        {
            Record(cache => cache.ClearOfType(predicate));
            _localCache.ClearOfType(predicate);
        }

        public void ClearByKey(string keyStartsWith)
        {
            Record(_clearedPrefixes, keyStartsWith);
            _localCache.ClearByKey(keyStartsWith);
        }

        public void ClearByRegex(string regex)
        {
            Record(cache => cache.ClearByRegex(regex));
            _localCache.ClearByRegex(regex);
        }

        private void Record(HashSet<string> keys, string key)
        {
            lock (_lock)
            {
                keys.Add(key);
            }
        }

        private void Record(Action<IAppPolicyCache> clear)
        {
            lock (_lock)
            {
                _otherClears.Add(clear);
            }
        }
    }
}
