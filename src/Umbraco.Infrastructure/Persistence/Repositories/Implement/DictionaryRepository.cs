using System.Linq.Expressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Cms.Infrastructure.Persistence.Querying;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
///     Represents a repository for doing CRUD operations for <see cref="DictionaryItem" />
/// </summary>
internal sealed class DictionaryRepository : EntityRepositoryBase<int, IDictionaryItem>, IDictionaryRepository
{
    private readonly ILanguageRepository _languageRepository;
    private readonly IOptionsMonitor<DictionarySettings> _dictionarySettings;

    private string QuotedColumn(string columnName) => $"{QuoteTableName(DictionaryDto.TableName)}.{QuoteColumnName(columnName)}";

    /// <summary>
    /// Initializes a new instance of the <see cref="DictionaryRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the database scope for context management.</param>
    /// <param name="cache">The application-level cache manager.</param>
    /// <param name="logger">The logger used for logging repository operations.</param>
    /// <param name="loggerFactory">Factory for creating logger instances.</param>
    /// <param name="languageRepository">Repository for managing language entities.</param>
    /// <param name="repositoryCacheVersionService">Service for managing repository cache versions.</param>
    /// <param name="cacheSyncService">Service for synchronizing cache across distributed environments.</param>
    /// <param name="dictionarySettings">Monitors and provides access to dictionary-related settings.</param>
    public DictionaryRepository(
        IScopeAccessor scopeAccessor,
        AppCaches cache,
        ILogger<DictionaryRepository> logger,
        ILoggerFactory loggerFactory,
        ILanguageRepository languageRepository,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        ICacheSyncService cacheSyncService,
        IOptionsMonitor<DictionarySettings> dictionarySettings)
        : base(scopeAccessor, cache, logger, repositoryCacheVersionService, cacheSyncService)
    {
        _languageRepository = languageRepository;
        _dictionarySettings = dictionarySettings;
    }

    /// <summary>
    /// Gets a dictionary item by its unique identifier.
    /// </summary>
    /// <param name="uniqueId">The unique identifier of the dictionary item.</param>
    /// <returns>The dictionary item if found; otherwise, null.</returns>
    public IDictionaryItem? Get(Guid uniqueId)
        => FindCached(x => x.Key == uniqueId);

    /// <inheritdoc />
    public IDictionaryItem? GetByNodeId(int nodeId)
    {
        // The path of a dictionary item ends with the identifier of its own node.
        var pathSuffix = $",{nodeId}";
        return FindCached(x => x.Path.EndsWith(pathSuffix, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    public IEnumerable<IDictionaryItem> GetChildren(Guid? parentKey)
        => FindAllCached(x => HasParent(x, parentKey));

    /// <inheritdoc />
    public int CountChildren(Guid? parentKey)
        => GetAllCached().Count(x => HasParent(x, parentKey));

    /// <inheritdoc />
    /// <remarks>
    ///     Cached per language in the isolated cache of dictionary items, so the cache refresher clears it on all servers.
    /// </remarks>
    public IReadOnlyDictionary<string, string> GetTranslations(string isoCode)
        => IsolatedCache.GetCacheItem(
               TranslationsCacheKeyPrefix + isoCode,
               () => GetAllCached().ToTranslations(isoCode),
               RepositoryCacheConstants.DefaultCacheDuration,
               isSliding: true)
           ?? GetAllCached().ToTranslations(isoCode);

    private const string TranslationsCacheKeyPrefix = "uRepo_DictionaryTranslations_";

    private void ClearTranslationsCache() => IsolatedCache.ClearByKey(TranslationsCacheKeyPrefix);

    /// <summary>
    /// Retrieves multiple dictionary items by their unique identifiers.
    /// </summary>
    /// <param name="uniqueIds">An array of unique identifiers for the dictionary items to retrieve.</param>
    /// <returns>An enumerable collection of dictionary items matching the specified unique identifiers.</returns>
    public IEnumerable<IDictionaryItem> GetMany(params Guid[] uniqueIds)
    {
        if (uniqueIds.Length == 0)
        {
            return GetMany(Array.Empty<int>());
        }

        var keys = uniqueIds.ToHashSet();
        return FindAllCached(x => keys.Contains(x.Key));
    }

    /// <summary>
    /// Gets a dictionary item by its key.
    /// </summary>
    /// <param name="key">The string key of the dictionary item.</param>
    /// <returns>The dictionary item if found; otherwise, <c>null</c>.</returns>
    /// <remarks>The key is matched case-insensitively, as by the unique index on the key.</remarks>
    public IDictionaryItem? Get(string key)
        => FindCached(x => string.Equals(x.ItemKey, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Retrieves dictionary items corresponding to the specified keys.
    /// </summary>
    /// <param name="keys">The array of keys for which to retrieve dictionary items.</param>
    /// <returns>An enumerable collection of dictionary items matching the provided keys.</returns>
    public IEnumerable<IDictionaryItem> GetManyByKeys(string[] keys)
    {
        if (keys.Length == 0)
        {
            return GetMany(Array.Empty<int>());
        }

        var itemKeys = keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return FindAllCached(x => itemKeys.Contains(x.ItemKey));
    }

    // Null when the scope does not use the repository cache, and the policy is replaced by one that doesn't cache.
    private FullDataSetRepositoryCachePolicy<IDictionaryItem, int>? TypedCachePolicy
        => CachePolicy as FullDataSetRepositoryCachePolicy<IDictionaryItem, int>;

    private IDictionaryItem? FindCached(Func<IDictionaryItem, bool> predicate)
        => TypedCachePolicy is { } policy
            ? policy.FindCached(predicate, PerformGetAll)
            : PerformGetAll(Array.Empty<int>()).FirstOrDefault(predicate);

    private IDictionaryItem[] FindAllCached(Func<IDictionaryItem, bool> predicate)
        => TypedCachePolicy is { } policy
            ? policy.FindAllCached(predicate, PerformGetAll)
            : PerformGetAll(Array.Empty<int>()).Where(predicate).ToArray();

    // Not cloned, so the entities must not be modified or returned.
    private IEnumerable<IDictionaryItem> GetAllCached()
        => TypedCachePolicy is { } policy
            ? policy.GetAllCached(PerformGetAll)
            : PerformGetAll(Array.Empty<int>());

    private static bool HasParent(IDictionaryItem item, Guid? parentKey)
#pragma warning disable CS0618 // Type or member is obsolete
        => item.ParentId == parentKey;
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    /// Gets a dictionary mapping of dictionary item keys to their unique identifiers.
    /// </summary>
    /// <returns>A dictionary where the key is the dictionary item key and the value is the corresponding unique identifier (Guid).</returns>
    public Dictionary<string, Guid> GetDictionaryItemKeyMap()
    {
        var columns = new[] { "key", "id" }.Select(x => (object)QuotedColumn(x)).ToArray();
        Sql<ISqlContext> sql = Sql().Select(columns).From<DictionaryDto>();
        return Database.Fetch<DictionaryItemKeyIdDto>(sql).ToDictionary(x => x.Key, x => x.Id);
    }

    /// <summary>
    /// Retrieves all descendant dictionary items of a specified parent item, optionally filtered by a search string.
    /// </summary>
    /// <param name="parentId">The unique identifier of the parent dictionary item from which to retrieve descendants. If <c>null</c>, all dictionary items in the repository are returned.</param>
    /// <param name="filter">An optional string to filter the dictionary items by key or value.</param>
    /// <returns>
    /// An <see cref="IEnumerable{IDictionaryItem}"/> containing all descendant dictionary items of the specified parent, or all items if <paramref name="parentId"/> is <c>null</c>. The results are ordered by item key.
    /// </returns>
    public IEnumerable<IDictionaryItem> GetDictionaryItemDescendants(Guid? parentId, string? filter = null)
    {
        // Without a filter, the descendants are found in the cache by the path of the parent. A filter also excludes
        // the descendants of non-matching items, which is resolved in the database by looking up children level by level.
        if (filter.IsNullOrWhiteSpace())
        {
            if (parentId.HasValue is false)
            {
                return GetMany(Array.Empty<int>()).OrderBy(DictionaryItemOrdering);
            }

            IDictionaryItem? parent = Get(parentId.Value);
            if (parent is null)
            {
                return [];
            }

            var descendantPathPrefix = parent.Path + ",";
            return FindAllCached(x => x.Path.StartsWith(descendantPathPrefix, StringComparison.Ordinal))
                .OrderBy(DictionaryItemOrdering);
        }

        IDictionary<int, ILanguage> languageIsoCodeById = GetLanguagesById();

        Func<Guid[], IEnumerable<IEnumerable<IDictionaryItem>>> getItemsFromParents = guids =>
        {
            return guids.InGroupsOf(Constants.Sql.MaxParameterCount)
                .Select(group =>
                {
                    Sql<ISqlContext> sql = GetBaseQuery(false)
                        .Where<DictionaryDto>(x => x.Parent != null)
                        .WhereIn<DictionaryDto>(x => x.Parent, group);

                    ApplyFilterToQuery(sql, filter);

                    // FetchOneToMany only merges adjacent rows that share the same primary key,
                    // so order by it to keep each dictionary item's translations contiguous.
                    sql.OrderBy<DictionaryDto>(x => x.PrimaryKey);

                    return ConvertFromDtos(
                        Database.FetchOneToMany<DictionaryDto>(x => x.LanguageTextDtos, sql),
                        languageIsoCodeById);
                });
        };

        if (!parentId.HasValue)
        {
            Sql<ISqlContext> sql = GetBaseQuery(false)
                .Where<DictionaryDto>(x => x.PrimaryKey > 0);

            ApplyFilterToQuery(sql, filter);

            // FetchOneToMany only merges adjacent rows that share the same primary key,
            // so order by it to keep each dictionary item's translations contiguous.
            sql.OrderBy<DictionaryDto>(x => x.PrimaryKey);

            return ConvertFromDtos(
                    Database.FetchOneToMany<DictionaryDto>(x => x.LanguageTextDtos, sql),
                    languageIsoCodeById)
                .OrderBy(DictionaryItemOrdering);
        }

        return getItemsFromParents(new[] { parentId.Value })
            .SelectRecursive(items => getItemsFromParents(items.Select(x => x.Key).ToArray())).SelectMany(items => items)
            .OrderBy(DictionaryItemOrdering);

        // we're loading all descendants into memory, sometimes recursively... so we have to order them in memory too
        string DictionaryItemOrdering(IDictionaryItem item) => item.ItemKey;
    }

    /// <summary>
    ///     Applies the filter condition to the SQL query based on configuration settings.
    /// </summary>
    /// <param name="sql">The SQL query to modify.</param>
    /// <param name="filter">The filter string to apply, or null if no filter should be applied.</param>
    private void ApplyFilterToQuery(Sql<ISqlContext> sql, string? filter)
    {
        if (filter.IsNullOrWhiteSpace())
        {
            return;
        }

        DictionarySettings settings = _dictionarySettings.CurrentValue;

        // Resolve search mode forms. The key is matched as a LIKE pattern when combined with the translation
        // values in raw SQL, and as a predicate when matched on its own.
        (string Pattern, Expression<Func<DictionaryDto, bool>> Predicate) keyMatch = settings.KeySearchMode switch
        {
            DictionaryKeySearchMode.Contains => ($"%{SqlSyntax.EscapeLikeValue(filter)}%", x => x.Key.Contains(filter)),
            DictionaryKeySearchMode.StartsWith => ($"{SqlSyntax.EscapeLikeValue(filter)}%", x => x.Key.StartsWith(filter)),
            _ => throw new ArgumentOutOfRangeException(nameof(settings.KeySearchMode), settings.KeySearchMode, null),
        };

        if (settings.EnableValueSearch)
        {
            // Search in both keys and values
            // Use a subquery to find dictionary items that have matching translations
            // Then fetch ALL translations for those items
            sql.Where(
                $"({QuotedColumn("key")} LIKE @0 {SqlSyntax.GetLikeEscapeClause()} OR {QuotedColumn("id")} IN (SELECT DISTINCT {QuoteColumnName("UniqueId")} FROM {QuoteTableName(LanguageTextDto.TableName)} WHERE {QuoteColumnName("value")} LIKE @1 {SqlSyntax.GetLikeEscapeClause()}))",
                keyMatch.Pattern,
                $"%{SqlSyntax.EscapeLikeValue(filter)}%");
        }
        else
        {
            // Search only in keys
            sql.Where(keyMatch.Predicate);
        }
    }

    protected override IRepositoryCachePolicy<IDictionaryItem, int> CreateCachePolicy()
        => new FullDataSetRepositoryCachePolicy<IDictionaryItem, int>(
            GlobalIsolatedCache,
            ScopeAccessor,
            RepositoryCacheVersionService,
            CacheSyncService,
            x => x.Id,
            /*expires:*/ true);

    private IReadOnlyList<IDictionaryItem> ConvertFromDtos(IEnumerable<DictionaryDto> dtos, IDictionary<int, ILanguage> languagesById)
    {
        DictionaryDto[] dtoArray = dtos as DictionaryDto[] ?? dtos.ToArray();
        Dictionary<int, NodeDto> nodesById = GetNodesWithParents(dtoArray);
        return dtoArray.Select(dto => ConvertFromDto(dto, nodesById, languagesById)).ToArray();
    }

    private static IDictionaryItem ConvertFromDto(DictionaryDto dto, IReadOnlyDictionary<int, NodeDto> nodesById, IDictionary<int, ILanguage> languagesById)
    {
        NodeDto? nodeDto = dto.NodeId.HasValue ? nodesById.GetValueOrDefault(dto.NodeId.Value) : null;
        NodeDto? parentNodeDto = nodeDto is not null ? nodesById.GetValueOrDefault(nodeDto.ParentId) : null;
        IDictionaryItem entity = DictionaryItemFactory.BuildEntity(dto, nodeDto, parentNodeDto);

        entity.Translations = dto.LanguageTextDtos.EmptyNull()
            .Where(x => x.LanguageId > 0)
            .Select(x => languagesById.TryGetValue(x.LanguageId, out ILanguage? language)
                ? DictionaryTranslationFactory.BuildEntity(x, dto.UniqueId, language)
                : null)
            .WhereNotNull()
            .ToList();

        // Translations are part of the loaded state, not a change.
        ((EntityBase)entity).ResetDirtyProperties(false);

        return entity;
    }

    /// <summary>
    ///     Gets the nodes of the specified dictionary items and of their tree parents, by node identifier.
    /// </summary>
    private Dictionary<int, NodeDto> GetNodesWithParents(IReadOnlyCollection<DictionaryDto> dtos)
    {
        Dictionary<int, NodeDto> nodesById = FetchNodes(dtos.Where(x => x.NodeId.HasValue).Select(x => x.NodeId!.Value).Distinct());

        int[] missingParentIds = nodesById.Values
            .Select(x => x.ParentId)
            .Where(id => id > 0 && nodesById.ContainsKey(id) is false)
            .Distinct()
            .ToArray();

        foreach (KeyValuePair<int, NodeDto> parent in FetchNodes(missingParentIds))
        {
            nodesById[parent.Key] = parent.Value;
        }

        return nodesById;
    }

    private Dictionary<int, NodeDto> FetchNodes(IEnumerable<int> nodeIds)
    {
        int[] ids = nodeIds as int[] ?? nodeIds.ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        return Database
            .FetchByGroups<NodeDto, int>(
                ids,
                Constants.Sql.MaxParameterCount,
                batch => Sql().SelectAll().From<NodeDto>().WhereIn<NodeDto>(x => x.NodeId, batch))
            .ToDictionary(x => x.NodeId);
    }

    private NodeDto? GetNode(int nodeId)
        => Database.FirstOrDefault<NodeDto>(Sql().SelectAll().From<NodeDto>().Where<NodeDto>(x => x.NodeId == nodeId));

    private NodeDto? GetNode(Guid uniqueId, Guid nodeObjectType)
        => Database.FirstOrDefault<NodeDto>(Sql()
            .SelectAll()
            .From<NodeDto>()
            .Where<NodeDto>(x => x.UniqueId == uniqueId && x.NodeObjectType == nodeObjectType));

    /// <summary>
    ///     Resolves the node of the tree parent of a dictionary item.
    /// </summary>
    /// <param name="entity">The dictionary item.</param>
    /// <param name="byKeys">
    ///     <c>true</c> to resolve the parent from <see cref="IDictionaryItem.ParentId" /> and <see cref="IDictionaryItem.ContainerKey" />;
    ///     <c>false</c> to resolve it from <see cref="ITreeEntity.ParentId" />.
    /// </param>
    /// <returns>The node of the parent, or <c>null</c> when the item is located at the root.</returns>
    private NodeDto? ResolveParentNode(IDictionaryItem entity, bool byKeys)
    {
        if (byKeys)
        {
#pragma warning disable CS0618 // Type or member is obsolete
            Guid? parentKey = entity.ParentId;
#pragma warning restore CS0618 // Type or member is obsolete
            if (parentKey.HasValue)
            {
                return GetNode(parentKey.Value, Constants.ObjectTypes.DictionaryItem)
                       ?? throw new InvalidOperationException($"Could not find the parent dictionary item with key {parentKey.Value}.");
            }

            if (entity.ContainerKey.HasValue)
            {
                return GetNode(entity.ContainerKey.Value, Constants.ObjectTypes.DictionaryItemContainer)
                       ?? throw new InvalidOperationException($"Could not find the dictionary item container with key {entity.ContainerKey.Value}.");
            }

            return null;
        }

        var parentId = ((ITreeEntity)entity).ParentId;
        if (parentId == Constants.System.Root)
        {
            return null;
        }

        NodeDto parentNode = GetNode(parentId)
                             ?? throw new InvalidOperationException($"Could not find the parent node with id {parentId}.");
        if (parentNode.NodeObjectType != Constants.ObjectTypes.DictionaryItem
            && parentNode.NodeObjectType != Constants.ObjectTypes.DictionaryItemContainer)
        {
            throw new InvalidOperationException($"The node with id {parentId} is not a dictionary item or a dictionary item container.");
        }

        return parentNode;
    }

    private int GetNextSortOrder(int parentId)
        => Database.ExecuteScalar<int>(Sql()
            .SelectCount()
            .From<NodeDto>()
            .Where<NodeDto>(x => x.ParentId == parentId && x.NodeObjectType == Constants.ObjectTypes.DictionaryItem));

    private NodeDto InsertNode(IDictionaryItem entity)
    {
        // A new item is placed by key, unless only its tree parent has been set.
        var byKeys = ((ITreeEntity)entity).ParentId == Constants.System.Root
                     || entity.IsPropertyDirty(nameof(IDictionaryItem.ContainerKey))
#pragma warning disable CS0618 // Type or member is obsolete
                     || entity.ParentId.HasValue;
#pragma warning restore CS0618 // Type or member is obsolete
        NodeDto? parentNode = ResolveParentNode(entity, byKeys);
        var parentId = parentNode?.NodeId ?? Constants.System.Root;

        var nodeDto = new NodeDto
        {
            CreateDate = entity.CreateDate,
            Level = Convert.ToInt16((parentNode?.Level ?? 0) + 1),
            NodeObjectType = Constants.ObjectTypes.DictionaryItem,
            ParentId = parentId,
            Path = parentNode?.Path ?? Constants.System.RootString,
            SortOrder = GetNextSortOrder(parentId),
            Text = DictionaryItemFactory.GetNodeText(entity.ItemKey),
            UserId = ((ITreeEntity)entity).CreatorId,
            UniqueId = entity.Key,
        };

        Database.Insert(nodeDto);
        nodeDto.Path = $"{nodeDto.Path},{nodeDto.NodeId}";
        Database.Update(nodeDto);

        DictionaryItemFactory.ApplyNode(entity, nodeDto, parentNode);
        return nodeDto;
    }

    private NodeDto UpdateNode(IDictionaryItem entity)
    {
        NodeDto nodeDto = GetNode(entity.Key, Constants.ObjectTypes.DictionaryItem)
                          ?? throw new InvalidOperationException($"Could not find the node of the dictionary item with key {entity.Key}.");

#pragma warning disable CS0618 // Type or member is obsolete
        var keysChanged = entity.IsPropertyDirty(nameof(IDictionaryItem.ParentId))
                          || entity.IsPropertyDirty(nameof(IDictionaryItem.ContainerKey));
#pragma warning restore CS0618 // Type or member is obsolete
        var treeParentChanged = entity.IsPropertyDirty(DictionaryItem.TreeParentIdPropertyName);

        NodeDto? parentNode = keysChanged || treeParentChanged
            ? ResolveParentNode(entity, byKeys: keysChanged)
            : GetCurrentParentNode(nodeDto);
        var parentId = parentNode?.NodeId ?? Constants.System.Root;

        if (parentId != nodeDto.ParentId)
        {
            MoveNode(nodeDto, parentNode);
        }
        else if (entity.IsPropertyDirty(nameof(ITreeEntity.Path)) || entity.IsPropertyDirty(nameof(ITreeEntity.Level)))
        {
            // An ancestor container has moved, and the container service has computed the new position.
            nodeDto.Path = entity.Path;
            nodeDto.Level = Convert.ToInt16(entity.Level);
        }

        nodeDto.Text = DictionaryItemFactory.GetNodeText(entity.ItemKey);
        Database.Update(nodeDto);

        DictionaryItemFactory.ApplyNode(entity, nodeDto, parentNode);
        return nodeDto;

        NodeDto? GetCurrentParentNode(NodeDto node) => node.ParentId == Constants.System.Root ? null : GetNode(node.ParentId);
    }

    private void MoveNode(NodeDto nodeDto, NodeDto? parentNode)
    {
        if (parentNode is not null && $",{parentNode.Path},".Contains($",{nodeDto.NodeId},"))
        {
            throw new InvalidOperationException("A dictionary item cannot be moved below itself or one of its descendants.");
        }

        var originalPath = nodeDto.Path;
        var originalLevel = nodeDto.Level;

        nodeDto.ParentId = parentNode?.NodeId ?? Constants.System.Root;
        nodeDto.Path = $"{parentNode?.Path ?? Constants.System.RootString},{nodeDto.NodeId}";
        nodeDto.Level = Convert.ToInt16((parentNode?.Level ?? 0) + 1);
        nodeDto.SortOrder = GetNextSortOrder(nodeDto.ParentId);

        var levelDelta = nodeDto.Level - originalLevel;
        var descendantPathPrefix = originalPath + ",";
        List<NodeDto> descendants = Database.Fetch<NodeDto>(Sql()
            .SelectAll()
            .From<NodeDto>()
            .Where<NodeDto>(x => x.NodeObjectType == Constants.ObjectTypes.DictionaryItem && x.Path.StartsWith(descendantPathPrefix)));

        foreach (NodeDto descendant in descendants)
        {
            descendant.Path = nodeDto.Path + descendant.Path[originalPath.Length..];
            descendant.Level = Convert.ToInt16(descendant.Level + levelDelta);
            Database.Update(descendant);
        }
    }

    #region Overrides of RepositoryBase<int,DictionaryItem>

    protected override IDictionaryItem? PerformGet(int id)
    {
        Sql<ISqlContext> sql = GetBaseQuery(false)
            .Where(GetBaseWhereClause(), new { id })
            .OrderBy<DictionaryDto>(x => x.PrimaryKey);

        DictionaryDto? dto = Database
            .FetchOneToMany<DictionaryDto>(x => x.LanguageTextDtos, sql)
            .FirstOrDefault();

        if (dto == null)
        {
            return null;
        }

        return ConvertFromDtos([dto], GetLanguagesById())[0];
    }

    private sealed class DictionaryItemKeyIdDto
    {
        /// <summary>
        /// Gets the unique key identifier for the dictionary item.
        /// </summary>
        public string Key { get; } = null!;

        /// <summary>
        /// Gets or sets the unique identifier of the dictionary item.
        /// </summary>
        public Guid Id { get; set; }
    }

    protected override IEnumerable<IDictionaryItem> PerformGetAll(params int[]? ids)
    {
        Sql<ISqlContext> sql = GetBaseQuery(false).Where<DictionaryDto>(x => x.PrimaryKey > 0);
        if (ids?.Any() ?? false)
        {
            sql.WhereIn<DictionaryDto>(x => x.PrimaryKey, ids);
        }

        // FetchOneToMany requires translations for the same dictionary item to be contiguous.
        sql.OrderBy<DictionaryDto>(x => x.PrimaryKey);

        return ConvertFromDtos(
            Database.FetchOneToMany<DictionaryDto>(x => x.LanguageTextDtos, sql),
            GetLanguagesById());
    }

    protected override IEnumerable<IDictionaryItem> PerformGetByQuery(IQuery<IDictionaryItem> query)
    {
        Sql<ISqlContext> sqlClause = GetBaseQuery(false);
        var translator = new SqlTranslator<IDictionaryItem>(sqlClause, query);
        Sql<ISqlContext> sql = translator.Translate();

        // FetchOneToMany requires translations for the same dictionary item to be contiguous.
        sql.OrderBy<DictionaryDto>(x => x.PrimaryKey);

        return ConvertFromDtos(
            Database.FetchOneToMany<DictionaryDto>(x => x.LanguageTextDtos, sql),
            GetLanguagesById());
    }

    #endregion

    #region Overrides of EntityRepositoryBase<int,DictionaryItem>

    protected override Sql<ISqlContext> GetBaseQuery(bool isCount)
    {
        Sql<ISqlContext> sql = Sql();
        if (isCount)
        {
            sql.SelectCount()
                .From<DictionaryDto>();
        }
        else
        {
            sql.SelectAll()
                .From<DictionaryDto>()
                .LeftJoin<LanguageTextDto>()
                .On<DictionaryDto, LanguageTextDto>(left => left.UniqueId, right => right.UniqueId);
        }

        return sql;
    }

    protected override string GetBaseWhereClause() => $"{QuotedColumn("pk")} = @id";

    protected override IEnumerable<string> GetDeleteClauses() => new List<string>();

    #endregion

    #region Unit of Work Implementation

    protected override void PersistNewItem(IDictionaryItem entity)
    {
        var dictionaryItem = (DictionaryItem)entity;

        dictionaryItem.AddingEntity();

        foreach (IDictionaryTranslation translation in dictionaryItem.Translations)
        {
            translation.Value = translation.Value.ToValidXmlString();
        }

        NodeDto nodeDto = InsertNode(dictionaryItem);
        DictionaryDto dto = DictionaryItemFactory.BuildDto(dictionaryItem, nodeDto.NodeId);

        var id = Convert.ToInt32(Database.Insert(dto));
        dictionaryItem.Id = id;

        IDictionary<string, ILanguage> languagesByIsoCode = GetLanguagesByIsoCode();

        foreach (IDictionaryTranslation translation in dictionaryItem.Translations)
        {
            LanguageTextDto textDto = DictionaryTranslationFactory.BuildDto(translation, dictionaryItem.Key, languagesByIsoCode);
            translation.Id = Convert.ToInt32(Database.Insert(textDto));
            translation.Key = dictionaryItem.Key;
        }

        dictionaryItem.ResetDirtyProperties();
        ClearTranslationsCache();
    }

    protected override void PersistUpdatedItem(IDictionaryItem entity)
    {
        entity.UpdatingEntity();

        foreach (IDictionaryTranslation translation in entity.Translations)
        {
            translation.Value = translation.Value.ToValidXmlString();
        }

        NodeDto nodeDto = UpdateNode(entity);
        DictionaryDto dto = DictionaryItemFactory.BuildDto(entity, nodeDto.NodeId);

        Database.Update(dto);

        IDictionary<string, ILanguage> languagesByIsoCode = GetLanguagesByIsoCode();

        foreach (IDictionaryTranslation translation in entity.Translations)
        {
            LanguageTextDto textDto = DictionaryTranslationFactory.BuildDto(translation, entity.Key, languagesByIsoCode);
            if (translation.HasIdentity)
            {
                Database.Update(textDto);
            }
            else
            {
                translation.Id = Convert.ToInt32(Database.Insert(textDto));
                translation.Key = entity.Key;
            }
        }

        entity.ResetDirtyProperties();
        ClearTranslationsCache();
    }

    protected override void PersistDeletedItem(IDictionaryItem entity)
    {
        RecursiveDelete(entity.Key);

        DeleteEntity(entity.Key);

        entity.DeleteDate = DateTime.UtcNow;
        ClearTranslationsCache();
    }

    private void RecursiveDelete(Guid parentId)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<DictionaryDto>()
            .From<DictionaryDto>()
            .Where<DictionaryDto>(c => c.Parent == parentId);
        List<DictionaryDto>? list = Database.Fetch<DictionaryDto>(sql);

        foreach (DictionaryDto? dto in list)
        {
            RecursiveDelete(dto.UniqueId);

            DeleteEntity(dto.UniqueId);
        }
    }

    private void DeleteEntity(Guid key)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Delete<LanguageTextDto>()
            .Where<LanguageTextDto>(c => c.UniqueId == key);
        Database.Execute(sql);

        sql = SqlContext.Sql()
            .Delete<DictionaryDto>()
            .Where<DictionaryDto>(c => c.UniqueId == key);
        Database.Execute(sql);

        sql = SqlContext.Sql()
            .Delete<NodeDto>()
            .Where<NodeDto>(c => c.UniqueId == key && c.NodeObjectType == Constants.ObjectTypes.DictionaryItem);
        Database.Execute(sql);
    }

    private IDictionary<int, ILanguage> GetLanguagesById() => _languageRepository
        .GetMany()
        .ToDictionary(language => language.Id);

    private IDictionary<string, ILanguage> GetLanguagesByIsoCode() => _languageRepository
        .GetMany()
        .ToDictionary(language => language.IsoCode);

    #endregion
}
