using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Api.Management.Services.Flags;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Tree;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Controllers.Tree;

/// <summary>
/// Serves as the base controller for managing entity trees, where each entity is of type <typeparamref name="TItem"/>.
/// Provides common functionality for tree-based entity management in the API.
/// </summary>
public abstract class EntityTreeControllerBase<TItem> : ManagementApiControllerBase
    where TItem : EntityTreeItemResponseModel, new()
{
    private readonly FlagProviderCollection _flagProviders;

    protected EntityTreeControllerBase(IEntityService entityService, FlagProviderCollection flagProviders)
    {
        EntityService = entityService;
        _flagProviders = flagProviders;
    }

    protected IEntityService EntityService { get; }

    protected abstract UmbracoObjectTypes ItemObjectType { get; }

    protected virtual Ordering ItemOrdering => Ordering.By(Infrastructure.Persistence.Dtos.NodeDto.TextColumnName);

    protected async Task<ActionResult<PagedViewModel<TItem>>> GetRoot(int skip, int take)
    {
        IEntitySlim[] rootEntities = GetPagedRootEntities(skip, take, out var totalItems);

        (rootEntities, totalItems) = await FilterTreeEntities(rootEntities, totalItems);

        TItem[] treeItemViewModels = await MapTreeItemViewModelsAsync((Guid?)null, rootEntities);

        await PopulateFlags(treeItemViewModels);

        PagedViewModel<TItem> result = PagedViewModel(treeItemViewModels, totalItems);

        return Ok(result);
    }

    protected async Task<ActionResult<PagedViewModel<TItem>>> GetChildren(Guid parentId, int skip, int take)
    {
        IEntitySlim[] children = GetPagedChildEntities(parentId, skip, take, out var totalItems);

        (children, totalItems) = await FilterTreeEntities(children, totalItems);

        TItem[] treeItemViewModels = await MapTreeItemViewModelsAsync(parentId, children);

        await PopulateFlags(treeItemViewModels);

        PagedViewModel<TItem> result = PagedViewModel(treeItemViewModels, totalItems);

        return Ok(result);
    }

    protected async Task<ActionResult<SubsetViewModel<TItem>>> GetSiblings(Guid target, int before, int after)
    {
        IEntitySlim[] siblings = GetSiblingEntities(target, before, after, out var totalBefore, out var totalAfter);
        if (siblings.Length == 0)
        {
            return NotFound();
        }

        (siblings, totalBefore, totalAfter) = await FilterTreeEntities(target, siblings, totalBefore, totalAfter);

        IEntitySlim? entity = siblings.FirstOrDefault();
        Guid? parentKey = GetParentKey(entity);

        TItem[] treeItemViewModels = await MapTreeItemViewModelsAsync(parentKey, siblings);

        await PopulateFlags(treeItemViewModels);

        SubsetViewModel<TItem> result = SubsetViewModel(treeItemViewModels, totalBefore, totalAfter);

        return Ok(result);
    }

    /// <summary>
    /// Gets the tree items identified by the provided keys, in the order requested.
    /// </summary>
    /// <param name="ids">The keys of the tree items to retrieve.</param>
    /// <returns>The tree items that exist and pass the tree's filtering; others are omitted.</returns>
    protected async Task<ActionResult<BatchResponseModel<TItem>>> GetBatch(Guid[] ids)
    {
        if (ids.Length == 0)
        {
            return Ok(new BatchResponseModel<TItem>());
        }

        IEntitySlim[] entities = GetBatchEntities(ids);

        (entities, _) = await FilterTreeEntities(entities, entities.Length);

        IDictionary<int, Guid> parentKeysById = GetBatchParentKeys(entities);
        var treeItemViewModelsByKey = new Dictionary<Guid, TItem>();
        foreach (IGrouping<int, IEntitySlim> siblings in entities.GroupBy(entity => entity.ParentId))
        {
            Guid? parentKey = parentKeysById.TryGetValue(siblings.Key, out Guid key) ? key : null;
            foreach (TItem treeItemViewModel in await MapTreeItemViewModelsAsync(parentKey, [.. siblings]))
            {
                treeItemViewModelsByKey[treeItemViewModel.Id] = treeItemViewModel;
            }
        }

        TItem[] treeItemViewModels =
        [
            .. ids
                .Distinct()
                .Where(treeItemViewModelsByKey.ContainsKey)
                .Select(id => treeItemViewModelsByKey[id]),
        ];

        await PopulateFlags(treeItemViewModels);

        return Ok(new BatchResponseModel<TItem>
        {
            Total = treeItemViewModels.Length,
            Items = treeItemViewModels,
        });
    }

    /// <summary>
    /// Gets the ancestors of each of the tree items identified by the provided keys.
    /// </summary>
    /// <typeparam name="TAncestors">The tree-specific response model for the ancestors of an item.</typeparam>
    /// <param name="descendantKeys">The keys of the tree items to get the ancestors of.</param>
    /// <returns>
    /// The ancestors of each tree item, ordered from the root down and excluding the item itself, in the order
    /// requested. Tree items that do not exist or that <see cref="FilterEntitiesByUserAccess"/> excludes are omitted,
    /// as are excluded ancestors.
    /// </returns>
    /// <remarks>
    /// Unlike <see cref="GetBatch"/>, the results are not filtered by <c>FilterTreeEntities</c>, so the ancestors
    /// of an item are returned even when the user could not browse to them in the tree.
    /// </remarks>
    protected async Task<ActionResult<BatchResponseModel<TAncestors>>> GetBatchAncestors<TAncestors>(Guid[] descendantKeys)
        where TAncestors : TreeItemAncestorsResponseModel<TItem>, new()
    {
        if (descendantKeys.Length == 0)
        {
            return Ok(new BatchResponseModel<TAncestors>());
        }

        IEntitySlim[] descendants = GetEntitiesByKeys(descendantKeys);
        IEntitySlim[] ancestors = GetEntitiesByIds(descendants.SelectMany(descendant => descendant.AncestorIds()).ToArray());
        IEntitySlim[] fetched = descendants.Concat(ancestors).DistinctBy(entity => entity.Key).ToArray();

        IEntitySlim[] visible = FilterEntitiesByUserAccess(fetched);

        Dictionary<int, IEntitySlim> visibleById = visible.ToDictionary(entity => entity.Id);
        Dictionary<int, Guid> keysById = fetched.ToDictionary(entity => entity.Id, entity => entity.Key);
        Dictionary<Guid, IEntitySlim> descendantsByKey = descendants.ToDictionary(entity => entity.Key);

        IEntitySlim[] visibleDescendants = descendantKeys
            .Distinct()
            .Select(descendantsByKey.GetValueOrDefault)
            .WhereNotNull()
            .Where(descendant => visibleById.ContainsKey(descendant.Id))
            .ToArray();

        IEnumerable<IGrouping<int, IEntitySlim>> visibleAncestorsByParentId = visibleDescendants
            .SelectMany(descendant => descendant.AncestorIds())
            .Distinct()
            .Select(visibleById.GetValueOrDefault)
            .WhereNotNull()
            .GroupBy(ancestor => ancestor.ParentId);
        var viewModelsByKey = new Dictionary<Guid, TItem>();
        foreach (IGrouping<int, IEntitySlim> siblings in visibleAncestorsByParentId)
        {
            Guid? parentKey = keysById.TryGetValue(siblings.Key, out Guid key) ? key : null;
            foreach (TItem viewModel in await MapTreeItemViewModelsAsync(parentKey, [.. siblings]))
            {
                viewModelsByKey[viewModel.Id] = viewModel;
            }
        }

        TAncestors[] items = visibleDescendants
            .Select(descendant => new TAncestors
            {
                Id = descendant.Key,
                Ancestors = descendant.AncestorIds()
                    .Select(id => keysById.TryGetValue(id, out Guid key) ? viewModelsByKey.GetValueOrDefault(key) : null)
                    .WhereNotNull()
                    .ToArray(),
            })
            .ToArray();

        foreach (IEntitySlim descendant in visibleDescendants)
        {
            int[] missingAncestorIds = descendant.AncestorIds()
                .Where(id => id > 0 && keysById.ContainsKey(id) is false)
                .ToArray();
            if (missingAncestorIds.Length > 0)
            {
                LogMissingAncestors(missingAncestorIds, descendant.Key);
            }
        }

        await PopulateFlags([.. viewModelsByKey.Values]);

        return Ok(new BatchResponseModel<TAncestors>
        {
            Total = items.Length,
            Items = items,
        });
    }

    /// <summary>
    /// Filters the specified entities to those the current user can access.
    /// </summary>
    /// <param name="entities">The entities to filter.</param>
    /// <returns>The entities the current user can access.</returns>
    /// <remarks>
    /// The default implementation returns the entities unchanged.
    /// </remarks>
    protected virtual IEntitySlim[] FilterEntitiesByUserAccess(IEntitySlim[] entities) => entities;

    /// <summary>
    /// Filters the specified collection of tree entities and returns the filtered results asynchronously.
    /// </summary>
    /// <param name="entities">An array of entities to be filtered.</param>
    /// <param name="totalItems">The total number of items before filtering.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a tuple of the filtered entities and the adjusted total items count.</returns>
    /// <remarks>
    /// Override this method to implement custom filtering logic for tree entities. The default
    /// implementation returns the input array and total items unchanged.
    /// </remarks>
    protected virtual Task<(IEntitySlim[] Entities, long TotalItems)> FilterTreeEntities(
        IEntitySlim[] entities,
        long totalItems)
        => Task.FromResult((entities, totalItems));

    /// <summary>
    /// Filters the specified collection of tree entities for sibling queries and returns the filtered results asynchronously.
    /// </summary>
    /// <param name="targetKey">The key of the target entity around which siblings are being retrieved.</param>
    /// <param name="entities">An array of entities to be filtered.</param>
    /// <param name="totalBefore">The total number of siblings before the target entity.</param>
    /// <param name="totalAfter">The total number of siblings after the target entity.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a tuple of the filtered entities and the adjusted before/after counts.</returns>
    /// <remarks>
    /// Override this method to implement custom filtering logic for sibling tree entities. The default
    /// implementation returns the input array and totals unchanged.
    /// </remarks>
    protected virtual Task<(IEntitySlim[] Entities, long TotalBefore, long TotalAfter)> FilterTreeEntities(
        Guid targetKey,
        IEntitySlim[] entities,
        long totalBefore,
        long totalAfter)
        => Task.FromResult((entities, totalBefore, totalAfter));

    /// <summary>
    /// Gets the parent key for an entity, or root if null or no parent.
    /// </summary>
    protected virtual Guid? GetParentKey(IEntitySlim? entity) =>
        entity?.ParentId > 0
            ? EntityService.GetKey(entity.ParentId, ItemObjectType).Result
            : Constants.System.RootKey;

    protected virtual async Task<ActionResult<IEnumerable<TItem>>> GetAncestors(
        Guid descendantKey,
        bool includeSelf = true)
    {
        IEntitySlim[] ancestorEntities = await GetAncestorEntitiesAsync(descendantKey, includeSelf);

        // All ancestors should be present in the collection, but we defensively use
        // SingleOrDefault to handle potential data inconsistencies (e.g. after upgrades).
        List<int>? missingParentIds = null;
        IEnumerable<Task<TItem>> tasks = ancestorEntities
            .Select(ancestor =>
            {
                IEntitySlim? parent = ancestor.ParentId > 0
                    ? ancestorEntities.SingleOrDefault(a => a.Id == ancestor.ParentId)
                    : null;

                if (ancestor.ParentId > 0 && parent is null)
                {
                    missingParentIds ??= [];
                    missingParentIds.Add(ancestor.ParentId);
                }

                return MapTreeItemViewModelAsync(parent?.Key, ancestor);
            });
        TItem[] treeItemViewModels = await Task.WhenAll(tasks);

        if (missingParentIds is not null)
        {
            LogMissingAncestors(missingParentIds, descendantKey);
        }

        await PopulateFlags(treeItemViewModels);

        return Ok(treeItemViewModels);
    }

    protected virtual Task<IEntitySlim[]> GetAncestorEntitiesAsync(Guid descendantKey, bool includeSelf)
    {
        IEntitySlim? entity = EntityService.Get(descendantKey, ItemObjectType);
        if (entity is null)
        {
            // not much else we can do here but return nothing
            return Task.FromResult(Array.Empty<IEntitySlim>());
        }

        var ancestorIds = entity.AncestorIds();

        IEnumerable<IEntitySlim> ancestors = ancestorIds.Any()
            ? EntityService.GetAll(ItemObjectType, ancestorIds)
            : Array.Empty<IEntitySlim>();
        ancestors = ancestors.Union(includeSelf ? new[] { entity } : Array.Empty<IEntitySlim>());

        return Task.FromResult(ancestors.OrderBy(item => item.Level).ToArray());
    }

    protected virtual IEntitySlim[] GetPagedRootEntities(int skip, int take, out long totalItems)
        => EntityService
            .GetPagedChildren(
                Constants.System.RootKey,
                ItemObjectType,
                skip,
                take,
                out totalItems,
                ordering: ItemOrdering)
            .ToArray();

    protected virtual IEntitySlim[] GetPagedChildEntities(Guid parentKey, int skip, int take, out long totalItems) =>
        EntityService
            .GetPagedChildren(
                parentKey,
                ItemObjectType,
                skip,
                take,
                out totalItems,
                ordering: ItemOrdering)
            .ToArray();

    /// <summary>
    /// Gets the entities identified by the provided keys.
    /// </summary>
    /// <param name="keys">The keys of the entities to retrieve.</param>
    /// <returns>The entities that exist, in no particular order.</returns>
    protected virtual IEntitySlim[] GetBatchEntities(Guid[] keys)
        => EntityService.GetAll(ItemObjectType, keys).ToArray();

    protected virtual IEntitySlim[] GetSiblingEntities(
        Guid target,
        int before,
        int after,
        out long totalBefore,
        out long totalAfter) =>
        EntityService
            .GetSiblings(
                target,
                [ItemObjectType],
                before,
                after,
                out totalBefore,
                out totalAfter,
                ordering: ItemOrdering)
            .ToArray();

    protected virtual async Task<TItem[]> MapTreeItemViewModelsAsync(Guid? parentKey, IEntitySlim[] entities)
    {
        IEnumerable<Task<TItem>> tasks = entities.Select(entity => MapTreeItemViewModelAsync(parentKey, entity));
        return await Task.WhenAll(tasks);
    }

    private static void LogMissingAncestors(IEnumerable<int> missingAncestorIds, Guid descendantKey)
    {
        // Will use the static logger factory here, given this is an exception case and to avoid having to
        // make widespread changes to support logging in the base controller.
        ILogger logger = StaticApplicationLogging.CreateLogger<EntityTreeControllerBase<TItem>>();
        logger.LogWarning(
            "Ancestor(s) with ID(s) {MissingAncestorIds} not found in the ancestors collection for descendant {DescendantKey}. "
            + "This indicates a data integrity issue in the entity path; consider running the database integrity health check "
            + "and/or moving the entity to another location and back to rebuild its path.",
            missingAncestorIds,
            descendantKey);
    }

    private IEntitySlim[] GetEntitiesByKeys(Guid[] keys)
        => keys
            .Distinct()
            .InGroupsOf(Constants.Sql.MaxParameterCount)
            .SelectMany(group => EntityService.GetAll(ItemObjectType, group.ToArray()))
            .ToArray();

    private IEntitySlim[] GetEntitiesByIds(int[] ids)
        => ids.Length == 0
            ? []
            : ids
                .Distinct()
                .InGroupsOf(Constants.Sql.MaxParameterCount)
                .SelectMany(group => EntityService.GetAll(ItemObjectType, group.ToArray()))
                .ToArray();

    /// <summary>
    /// Gets the keys of the parents of the provided entities.
    /// </summary>
    /// <param name="entities">The entities whose parents to resolve.</param>
    /// <returns>The parent keys by parent ID. Entities at the root of the tree have no entry.</returns>
    protected virtual IDictionary<int, Guid> GetBatchParentKeys(IEntitySlim[] entities)
    {
        var parentIds = entities
            .Select(entity => entity.ParentId)
            .Where(parentId => parentId > 0)
            .Distinct()
            .ToArray();

        return parentIds.Length == 0
            ? new Dictionary<int, Guid>()
            : EntityService.GetAll(ItemObjectType, parentIds).ToDictionary(parent => parent.Id, parent => parent.Key);
    }

    protected virtual async Task PopulateFlags(TItem[] treeItemViewModels)
    {
        foreach (IFlagProvider signProvider in _flagProviders.Where(x => x.CanProvideFlags<TItem>()))
        {
            await signProvider.PopulateFlagsAsync(treeItemViewModels);
        }
    }

    protected virtual Task<TItem> MapTreeItemViewModelAsync(Guid? parentKey, IEntitySlim entity)
    {
        var viewModel = new TItem
        {
            Id = entity.Key,
            HasChildren = entity.HasChildren,
            Parent = parentKey.HasValue && parentKey.Value != Guid.Empty
                ? new ReferenceByIdModel { Id = parentKey.Value, }
                : null,
        };

        return Task.FromResult(viewModel);
    }

    protected PagedViewModel<TItem> PagedViewModel(IEnumerable<TItem> treeItemViewModels, long totalItems)
        => new() { Total = totalItems, Items = treeItemViewModels };

    protected SubsetViewModel<TItem> SubsetViewModel(
        IEnumerable<TItem> treeItemViewModels,
        long totalBefore,
        long totalAfter)
        => new() { TotalBefore = totalBefore, TotalAfter = totalAfter, Items = treeItemViewModels };
}
