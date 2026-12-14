using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Infrastructure.Persistence.Factories.EFCore;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     Provides an EF Core backed repository for <see cref="IMemberGroup" /> entities and for the links between
///     members and their groups.
/// </summary>
/// <remarks>
///     A member group is a bare node row of the member group object type under the root. The repository publishes
///     no notifications; creating a missing role and announcing it is the service's job.
/// </remarks>
internal sealed class AsyncMemberGroupRepository : AsyncEntityRepositoryBase<Guid, IMemberGroup>, IAsyncMemberGroupRepository
{
    // Two runtime-sized lists share one statement, so each takes half the parameter budget.
    private const int LinkBatchSize = Constants.Sql.MaxParameterCount / 2;

    // Bounds how many new links the change tracker holds at once on a large assignment.
    private const int LinkInsertBatchSize = 1000;

    private static readonly string _nameCacheKeyPrefix = typeof(IMemberGroup).FullName + ".";

    private static readonly string _nameCacheChangesKey = typeof(AsyncMemberGroupRepository).FullName + ".NameCacheChanges";

    private readonly IAmbientScopeContextStack _ambientScopeContextStack;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AsyncMemberGroupRepository" /> class.
    /// </summary>
    /// <param name="scopeAccessor">The EF Core scope accessor.</param>
    /// <param name="cache">The application caches.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="repositoryCacheVersionService">The repository cache version service.</param>
    /// <param name="cacheSyncService">The cache synchronization service.</param>
    /// <param name="ambientScopeContextStack">The ambient scope context stack.</param>
    public AsyncMemberGroupRepository(
        IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor,
        AppCaches cache,
        ILogger<AsyncMemberGroupRepository> logger,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        ICacheSyncService cacheSyncService,
        IAmbientScopeContextStack ambientScopeContextStack)
        : base(
            scopeAccessor,
            cache,
            logger,
            repositoryCacheVersionService,
            cacheSyncService)
        => _ambientScopeContextStack = ambientScopeContextStack;

    /// <inheritdoc />
    protected override AsyncRepositoryCachePolicyOptions DefaultOptions =>
        field ??= new AsyncRepositoryCachePolicyOptions(() =>
            AmbientScope.ExecuteWithContextAsync(db => MemberGroupNodes(db).CountAsync()));

    /// <inheritdoc />
    protected override IAsyncRepositoryCachePolicy<IMemberGroup, Guid> CreateCachePolicy() =>
        new AsyncGuidReadRepositoryCachePolicy<IMemberGroup>(
            GlobalIsolatedCache,
            ScopeAccessor,
            DefaultOptions,
            RepositoryCacheVersionService,
            CacheSyncService);

    /// <inheritdoc />
    /// <remarks>
    ///     The result is cached by name. A group read inside a scope is cached only when the scope completes, and
    ///     not at all when the scope saved or deleted a group, so the cache holds only committed groups. Every save
    ///     and delete through this repository clears the name entries, again when its scope completes; on other
    ///     servers they are cleared by the cache refresher for member groups, which runs when the caller's member
    ///     group notifications are published.
    /// </remarks>
    public async Task<IMemberGroup?> GetByNameAsync(string name, CancellationToken cancellationToken)
    {
        var cacheKey = GetNameCacheKey(name);
        IScopeContext? scopeContext = _ambientScopeContextStack.AmbientContext;
        NameCacheChanges? changes = scopeContext?.GetEnlisted<NameCacheChanges>(_nameCacheChangesKey);

        // Once this scope has written a group, the cache may hold what other scopes read before the write commits.
        if (changes?.GroupsWritten is not true)
        {
            IMemberGroup? cached = IsolatedCache.GetCacheItem<IMemberGroup>(cacheKey);
            if (cached is not null)
            {
                return cached;
            }
        }

        IMemberGroup? group = await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            NodeDto? node = await MemberGroupNodes(db)
                .Where(candidate => candidate.Text!.ToUpper() == EF.Parameter(name).ToUpper())
                .OrderBy(candidate => candidate.NodeId)
                .FirstOrDefaultAsync(cancellationToken);
            return node is null ? null : MemberGroupFactory.BuildEntity(node);
        });

        if (group is null)
        {
            return null;
        }

        if (scopeContext is null)
        {
            InsertIntoNameCache(IsolatedCache, cacheKey, group);
        }
        else
        {
            EnlistNameCacheChanges(scopeContext).GroupsRead[cacheKey] = (IsolatedCache, group);
        }

        return group;
    }

    /// <inheritdoc />
    public Task<IEnumerable<IMemberGroup>> GetByNamesAsync(IReadOnlyCollection<string> names, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
            BuildEntities(await FindGroupNodesByNamesAsync(db, names, cancellationToken)));

    /// <inheritdoc />
    public Task<IEnumerable<IMemberGroup>> GetMemberGroupsForMemberAsync(Guid memberKey, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            List<NodeDto> nodes = await db.Member2MemberGroups
                .Join(db.Nodes, link => link.Member, member => member.NodeId, (link, member) => new { link, member })
                .Where(joined => joined.member.UniqueId == memberKey)
                .Join(MemberGroupNodes(db), joined => joined.link.MemberGroup, group => group.NodeId, (joined, group) => group)
                .OrderBy(group => group.NodeId)
                .ToListAsync(cancellationToken);

            return BuildEntities(nodes);
        });

    /// <inheritdoc />
    public Task<IEnumerable<IMemberGroup>> GetMemberGroupsForMemberAsync(string username, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            List<NodeDto> nodes = await db.Members
                .Where(member => member.LoginName.ToUpper() == EF.Parameter(username).ToUpper())
                .Join(db.Member2MemberGroups, member => member.NodeId, link => link.Member, (member, link) => link)
                .Join(MemberGroupNodes(db), link => link.MemberGroup, group => group.NodeId, (link, group) => group)
                .OrderBy(group => group.NodeId)
                .ToListAsync(cancellationToken);

            // Usernames are not unique once their case is ignored, so two members can bring the same group.
            return BuildEntities([.. nodes.DistinctBy(node => node.NodeId)]);
        });

    /// <inheritdoc />
    public Task AssignRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AssignRolesCoreAsync(memberKeys, roleNames, replace: false, cancellationToken);

    /// <inheritdoc />
    public Task ReplaceRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AssignRolesCoreAsync(memberKeys, roleNames, replace: true, cancellationToken);

    /// <inheritdoc />
    public Task DissociateRolesAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            List<int> memberIds = [.. (await ResolveMemberIdsAsync(db, memberKeys, cancellationToken)).Values];
            List<int> groupIds = await ResolveAllGroupIdsAsync(db, roleNames, cancellationToken);

            foreach (IEnumerable<int> memberBatch in memberIds.InGroupsOf(LinkBatchSize))
            {
                List<int> memberBatchIds = [.. memberBatch];
                foreach (IEnumerable<int> groupBatch in groupIds.InGroupsOf(LinkBatchSize))
                {
                    List<int> groupBatchIds = [.. groupBatch];
                    await db.Member2MemberGroups
                        .Where(link => memberBatchIds.Contains(link.Member) && groupBatchIds.Contains(link.MemberGroup))
                        .ExecuteDeleteAsync(cancellationToken);
                }
            }

            return true;
        });

    /// <inheritdoc />
    protected override async Task<IMemberGroup?> PerformGetAsync(Guid key) =>
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            NodeDto? node = await MemberGroupNodes(db).FirstOrDefaultAsync(candidate => candidate.UniqueId == key);
            return node is null ? null : MemberGroupFactory.BuildEntity(node);
        });

    /// <inheritdoc />
    protected override async Task<IEnumerable<IMemberGroup>?> PerformGetAllAsync() =>
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            List<NodeDto> nodes = await MemberGroupNodes(db).OrderBy(node => node.NodeId).ToListAsync();
            return BuildEntities(nodes);
        });

    /// <inheritdoc />
    protected override async Task<IEnumerable<IMemberGroup>?> PerformGetManyAsync(Guid[] keys) =>
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            List<Guid> keyList = [.. keys];
            List<NodeDto> nodes = await MemberGroupNodes(db)
                .Where(node => keyList.Contains(node.UniqueId))
                .OrderBy(node => node.NodeId)
                .ToListAsync();

            return BuildEntities(nodes);
        });

    /// <inheritdoc />
    protected override async Task<bool> PerformExistsAsync(Guid key) =>
        await AmbientScope.ExecuteWithContextAsync(db => MemberGroupNodes(db).AnyAsync(node => node.UniqueId == key));

    /// <inheritdoc />
    protected override async Task PersistNewItemAsync(IMemberGroup entity) =>
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            entity.AddingEntity();

            NodeDto node = MemberGroupFactory.BuildNodeDto(entity);
            db.Nodes.Add(node);
            try
            {
                await db.SaveChangesAsync();

                // The node id is only known once inserted, so the path is completed afterwards on the tracked node.
                node.Path = string.Concat(Constants.System.RootString, ",", node.NodeId);
                await db.SaveChangesAsync();
            }
            finally
            {
                // The context lives for the whole scope and updates and deletes are set-based, so a node the tracker
                // still holds would collide with a node of the same key added later in the scope.
                db.Entry(node).State = EntityState.Detached;
            }

            entity.Id = node.NodeId;
            entity.ResetDirtyProperties();
            ClearNameCacheForWrite();

            return true;
        });

    /// <inheritdoc />
    protected override async Task PersistUpdatedItemAsync(IMemberGroup entity) =>
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            entity.UpdatingEntity();

            NodeDto node = MemberGroupFactory.BuildNodeDto(entity);
            var updated = await MemberGroupNodes(db)
                .Where(candidate => candidate.UniqueId == entity.Key)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(candidate => candidate.Text, node.Text)
                    .SetProperty(candidate => candidate.UserId, node.UserId));

            if (updated == 0)
            {
                throw new InvalidOperationException($"No member group has the key {entity.Key}.");
            }

            entity.ResetDirtyProperties();
            ClearNameCacheForWrite();

            return true;
        });

    /// <inheritdoc />
    protected override async Task PersistDeletedItemAsync(IMemberGroup entity)
    {
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            // The contract is keyed by Guid, so the row is found by key and only among member groups.
            int? groupNodeId = await ResolveGroupNodeIdAsync(db, entity.Key);
            if (groupNodeId is not { } nodeId)
            {
                return false;
            }

            await db.User2NodeNotifies.Where(notify => notify.NodeId == nodeId).ExecuteDeleteAsync();
            await db.Relations.Where(relation => relation.ParentId == nodeId).ExecuteDeleteAsync();
            await db.Relations.Where(relation => relation.ChildId == nodeId).ExecuteDeleteAsync();
            await db.TagRelationships.Where(tagRelationship => tagRelationship.NodeId == nodeId).ExecuteDeleteAsync();
            await db.Member2MemberGroups.Where(link => link.MemberGroup == nodeId).ExecuteDeleteAsync();
            await db.ExternalMember2MemberGroups.Where(link => link.MemberGroupId == nodeId).ExecuteDeleteAsync();
            await MemberGroupNodes(db).Where(node => node.NodeId == nodeId).ExecuteDeleteAsync();

            return true;
        });

        ClearNameCacheForWrite();
        entity.DeleteDate = DateTime.UtcNow;
    }

    private static IQueryable<NodeDto> MemberGroupNodes(UmbracoDbContext db) =>
        db.Nodes.Where(node => node.NodeObjectType == Constants.ObjectTypes.MemberGroup);

    // Every group any of the names matches, several when groups share a name. A name matches whatever its case: the
    // database upper-cases both sides, so the match depends neither on the column's collation nor on .NET agreeing
    // with the database about a letter's upper case.
    private static async Task<List<NodeDto>> FindGroupNodesByNamesAsync(UmbracoDbContext db, IReadOnlyCollection<string> names, CancellationToken cancellationToken)
    {
        List<NodeDto> nodes = [];
        foreach (IEnumerable<string> nameBatch in names.Distinct(StringComparer.Ordinal).InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            List<string> nameBatchList = [.. nameBatch];
            nodes.AddRange(await MemberGroupNodes(db)
                .Where(node => nameBatchList.Any(name => name.ToUpper() == node.Text!.ToUpper()))
                .ToListAsync(cancellationToken));
        }

        return [.. nodes.DistinctBy(node => node.NodeId).OrderBy(node => node.NodeId)];
    }

    // Removing a role removes it from every group its name matches, so no member keeps it through a same-named group.
    private static async Task<List<int>> ResolveAllGroupIdsAsync(UmbracoDbContext db, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken) =>
        [.. (await FindGroupNodesByNamesAsync(db, roleNames, cancellationToken)).Select(node => node.NodeId)];

    private static Task<int?> ResolveGroupNodeIdAsync(UmbracoDbContext db, Guid key) =>
        MemberGroupNodes(db)
            .Where(node => node.UniqueId == key)
            .Select(node => (int?)node.NodeId)
            .FirstOrDefaultAsync();

    private static void ClearNameCache(IAppPolicyCache cache) => cache.ClearByKey(_nameCacheKeyPrefix);

    // The scope is gone when its context exits, so each cache is resolved while the scope that used it is still
    // ambient. Nested scopes can use different caches, so every cache touched is recorded.
    private void ClearNameCacheForWrite()
    {
        IAppPolicyCache cache = IsolatedCache;
        ClearNameCache(cache);

        IScopeContext? scopeContext = _ambientScopeContextStack.AmbientContext;
        if (scopeContext is not null)
        {
            EnlistNameCacheChanges(scopeContext).CachesWritten.Add(cache);
        }
    }

    private static NameCacheChanges EnlistNameCacheChanges(IScopeContext scopeContext) =>
        scopeContext.Enlist(
            _nameCacheChangesKey,
            () => new NameCacheChanges(),
            (completed, changes) =>
            {
                if (completed is false || changes is null)
                {
                    return;
                }

                if (changes.GroupsWritten)
                {
                    foreach (IAppPolicyCache cache in changes.CachesWritten.Concat(changes.GroupsRead.Values.Select(read => read.Cache)).Distinct())
                    {
                        ClearNameCache(cache);
                    }

                    return;
                }

                foreach (KeyValuePair<string, (IAppPolicyCache Cache, IMemberGroup Group)> read in changes.GroupsRead)
                {
                    InsertIntoNameCache(read.Value.Cache, read.Key, read.Value.Group);
                }
            })!;

    private static void InsertIntoNameCache(IAppPolicyCache cache, string cacheKey, IMemberGroup group) =>
        cache.Insert(cacheKey, () => group, RepositoryCacheConstants.DefaultCacheDuration, isSliding: true);

    private static string GetNameCacheKey(string name) => _nameCacheKeyPrefix + name;

    private static IEnumerable<IMemberGroup> BuildEntities(List<NodeDto> nodes) =>
        nodes.Select(MemberGroupFactory.BuildEntity).ToList();

    private Task AssignRolesCoreAsync(IReadOnlyCollection<Guid> memberKeys, IReadOnlyCollection<string> roleNames, bool replace, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            Dictionary<string, int> groupIdsByName = await ResolveGroupIdsAsync(db, roleNames, cancellationToken);
            string[] unknownNames = [.. roleNames.Distinct(StringComparer.Ordinal).Where(name => !groupIdsByName.ContainsKey(name))];
            if (unknownNames.Length > 0)
            {
                throw new InvalidOperationException($"No member group has the name(s) {string.Join(", ", unknownNames)}.");
            }

            // A key no member has is skipped rather than refused, so one missing member does not stop a large
            // assignment for all the others.
            Dictionary<Guid, int> memberIdsByKey = await ResolveMemberIdsAsync(db, memberKeys, cancellationToken);
            Guid[] unknownKeys = [.. memberKeys.Distinct().Where(key => !memberIdsByKey.ContainsKey(key))];
            if (unknownKeys.Length > 0)
            {
                Logger.LogWarning(
                    "Skipped {Count} member key(s) no member has while assigning roles: {MemberKeys}",
                    unknownKeys.Length,
                    unknownKeys);
            }

            List<int> memberIds = [.. memberIdsByKey.Values];
            List<int> groupIds = [.. groupIdsByName.Values.Distinct()];
            HashSet<(int Member, int Group)> existingLinks = [];

            if (replace)
            {
                foreach (IEnumerable<int> memberBatch in memberIds.InGroupsOf(Constants.Sql.MaxParameterCount))
                {
                    List<int> memberBatchIds = [.. memberBatch];
                    await db.Member2MemberGroups
                        .Where(link => memberBatchIds.Contains(link.Member))
                        .ExecuteDeleteAsync(cancellationToken);
                }
            }
            else
            {
                foreach (IEnumerable<int> memberBatch in memberIds.InGroupsOf(LinkBatchSize))
                {
                    List<int> memberBatchIds = [.. memberBatch];
                    foreach (IEnumerable<int> groupBatch in groupIds.InGroupsOf(LinkBatchSize))
                    {
                        List<int> groupBatchIds = [.. groupBatch];
                        var links = await db.Member2MemberGroups
                            .Where(link => memberBatchIds.Contains(link.Member) && groupBatchIds.Contains(link.MemberGroup))
                            .Select(link => new { link.Member, link.MemberGroup })
                            .ToListAsync(cancellationToken);

                        existingLinks.UnionWith(links.Select(link => (link.Member, link.MemberGroup)));
                    }
                }
            }

            List<Member2MemberGroupDto> missingLinks = [.. memberIds
                .SelectMany(memberId => groupIds
                    .Where(groupId => !existingLinks.Contains((memberId, groupId)))
                    .Select(groupId => new Member2MemberGroupDto { Member = memberId, MemberGroup = groupId }))];

            foreach (IEnumerable<Member2MemberGroupDto> linkBatch in missingLinks.InGroupsOf(LinkInsertBatchSize))
            {
                List<Member2MemberGroupDto> links = [.. linkBatch];
                db.Member2MemberGroups.AddRange(links);
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                finally
                {
                    // The context lives for the whole scope and the deletes above are set-based, so a link the tracker
                    // still holds would collide with the same link added again later in the scope.
                    foreach (Member2MemberGroupDto link in links)
                    {
                        db.Entry(link).State = EntityState.Detached;
                    }
                }
            }

            return true;
        });

    private static async Task<Dictionary<Guid, int>> ResolveMemberIdsAsync(UmbracoDbContext db, IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken)
    {
        Dictionary<Guid, int> memberIdsByKey = [];
        foreach (IEnumerable<Guid> keyBatch in memberKeys.Distinct().InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            List<Guid> keyBatchList = [.. keyBatch];
            var members = await db.Nodes
                .Where(node => node.NodeObjectType == Constants.ObjectTypes.Member && keyBatchList.Contains(node.UniqueId))
                .Select(node => new { node.UniqueId, node.NodeId })
                .ToListAsync(cancellationToken);

            foreach (var member in members)
            {
                memberIdsByKey[member.UniqueId] = member.NodeId;
            }
        }

        return memberIdsByKey;
    }

    // One lookup per requested name, with the same query as GetByNameAsync, so a name means the same group in both
    // and the lowest id wins when several match.
    private static async Task<Dictionary<string, int>> ResolveGroupIdsAsync(UmbracoDbContext db, IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken)
    {
        Dictionary<string, int> groupIdsByName = new(StringComparer.Ordinal);
        foreach (string roleName in roleNames.Distinct(StringComparer.Ordinal))
        {
            int? groupId = await MemberGroupNodes(db)
                .Where(node => node.Text!.ToUpper() == EF.Parameter(roleName).ToUpper())
                .OrderBy(node => node.NodeId)
                .Select(node => (int?)node.NodeId)
                .FirstOrDefaultAsync(cancellationToken);

            if (groupId.HasValue)
            {
                groupIdsByName[roleName] = groupId.Value;
            }
        }

        return groupIdsByName;
    }

    // The name entries a scope has read, each with the cache it belongs in, cached when the scope completes; and
    // the caches of the scopes that saved or deleted a group.
    private sealed class NameCacheChanges
    {
        public Dictionary<string, (IAppPolicyCache Cache, IMemberGroup Group)> GroupsRead { get; } = new(StringComparer.Ordinal);

        public HashSet<IAppPolicyCache> CachesWritten { get; } = new(ReferenceEqualityComparer.Instance);

        public bool GroupsWritten => CachesWritten.Count > 0;
    }
}
