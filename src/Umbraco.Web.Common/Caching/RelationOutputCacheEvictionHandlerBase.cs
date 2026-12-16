using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Web.Common.Caching;

/// <summary>
///     Base class for output cache eviction handlers that evict cached responses for content
///     or media items referencing changed entities via Umbraco's automatic relation types.
/// </summary>
public abstract class RelationOutputCacheEvictionHandlerBase
{
    private readonly IRelationService _relationService;
    private readonly IIdKeyMap _idKeyMap;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RelationOutputCacheEvictionHandlerBase"/> class.
    /// </summary>
    /// <param name="outputCacheStore">The output cache store for evicting cached responses.</param>
    /// <param name="relationService">The relation service for querying entity references.</param>
    /// <param name="idKeyMap">The ID/key mapping service for converting between integer IDs and GUIDs.</param>
    protected RelationOutputCacheEvictionHandlerBase(
        IOutputCacheStore outputCacheStore,
        IRelationService relationService,
        IIdKeyMap idKeyMap)
    {
        OutputCacheStore = outputCacheStore;
        _relationService = relationService;
        _idKeyMap = idKeyMap;
    }

    /// <summary>
    ///     Gets the <see cref="IOutputCacheStore"/> instance used by this handler.
    /// </summary>
    protected IOutputCacheStore OutputCacheStore { get; }

    /// <summary>
    ///     Evicts cached responses for all content or media items that reference any of the given
    ///     entity IDs via the specified relation type. Deduplicates parent IDs across all entities.
    /// </summary>
    /// <param name="changedEntityIds">The IDs of the entities that changed.</param>
    /// <param name="relationTypeAlias">The relation type alias to query.</param>
    /// <param name="contentTagPrefix">The tag prefix for content items (e.g. <c>umb-content-</c> or <c>umb-dapi-content-</c>).</param>
    /// <param name="logger">The logger for diagnostic output.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    protected async Task EvictRelatedContentAsync(
        IEnumerable<int> changedEntityIds,
        string relationTypeAlias,
        string contentTagPrefix,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var parentIds = new HashSet<int>();

        foreach (var entityId in changedEntityIds)
        {
            IEnumerable<IRelation> relations = await _relationService.GetByChildIdAsync(entityId, relationTypeAlias);
            foreach (IRelation relation in relations)
            {
                parentIds.Add(relation.ParentId);
            }
        }

        foreach (var parentId in parentIds)
        {
            Attempt<Guid> parentKeyAttempt = await _idKeyMap.GetKeyForIdAsync(parentId, UmbracoObjectTypes.Document);
            if (parentKeyAttempt.Success)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug(
                        "Entity referenced by document {ParentKey} via {RelationType} — evicting.",
                        parentKeyAttempt.Result,
                        relationTypeAlias);
                }

                await OutputCacheStore.EvictByTagAsync(
                    contentTagPrefix + parentKeyAttempt.Result,
                    cancellationToken);
            }
        }
    }

    /// <summary>
    ///     Evicts cached responses for all documents that reference any of the given entity IDs via any of the
    ///     specified relation types, either directly or transitively through intermediate entities that themselves
    ///     reference them via those relation types.
    /// </summary>
    /// <remarks>
    ///     A document's cached response includes the rendered output of every entity it embeds, including entities
    ///     embedded within those entities. A change to a nested entity therefore has to evict every document above it
    ///     in the relation graph, not only the documents that reference it directly.
    /// </remarks>
    /// <param name="changedEntityIds">The IDs of the entities that changed.</param>
    /// <param name="relationTypeAliases">The relation type aliases to follow.</param>
    /// <param name="intermediateObjectType">The object type of the entities to climb through when looking for referencing documents.</param>
    /// <param name="contentTagPrefix">The tag prefix for content items (e.g. <c>umb-content-</c> or <c>umb-dapi-content-</c>).</param>
    /// <param name="logger">The logger for diagnostic output.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    protected async Task EvictTransitivelyRelatedContentAsync(
        IEnumerable<int> changedEntityIds,
        IEnumerable<string> relationTypeAliases,
        UmbracoObjectTypes intermediateObjectType,
        string contentTagPrefix,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var aliases = relationTypeAliases.ToArray();

        // Initialise the set of visited entity IDs. Seeding the visited set with the changed entities stops the walk
        // from coming back to them through a cycle.
        var visitedIds = new HashSet<int>(changedEntityIds);
        var documentKeys = new HashSet<Guid>();
        var currentLevel = visitedIds.ToArray();

        // Breadth-first walk up the relation graph: each pass handles one level of references, so the number of
        // queries grows with the nesting depth rather than with the number of entities involved.
        while (currentLevel.Length > 0)
        {
            // Documents are the end of the walk: they are what the output cache stores, so collect them here.
            foreach (IUmbracoEntity document in await GetParentEntitiesAsync(currentLevel, aliases, UmbracoObjectTypes.Document, cancellationToken))
            {
                documentKeys.Add(document.Key);
            }

            // Intermediate entities embed the current level, so the documents above them render it too. Only entities
            // not seen before are climbed through, which makes the walk finish on cyclic or shared references.
            var nextLevel = new List<int>();
            foreach (IUmbracoEntity intermediate in await GetParentEntitiesAsync(currentLevel, aliases, intermediateObjectType, cancellationToken))
            {
                if (visitedIds.Add(intermediate.Id))
                {
                    nextLevel.Add(intermediate.Id);
                }
            }

            currentLevel = nextLevel.ToArray();
        }

        // Evict after the walk so a document reached through several paths is evicted only once.
        foreach (Guid documentKey in documentKeys)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Entity referenced by document {DocumentKey} — evicting.", documentKey);
            }

            await OutputCacheStore.EvictByTagAsync(contentTagPrefix + documentKey, cancellationToken);
        }
    }

    private async Task<IEnumerable<IUmbracoEntity>> GetParentEntitiesAsync(
        int[] childIds,
        string[] relationTypeAliases,
        UmbracoObjectTypes objectType,
        CancellationToken cancellationToken)
    {
        var parents = new List<IUmbracoEntity>();
        foreach (IEnumerable<int> batch in childIds.InGroupsOf(Core.Constants.Sql.MaxParameterCount))
        {
            parents.AddRange(await _relationService.GetParentEntitiesByChildIdsAsync(batch, relationTypeAliases, objectType, cancellationToken));
        }

        return parents;
    }
}
