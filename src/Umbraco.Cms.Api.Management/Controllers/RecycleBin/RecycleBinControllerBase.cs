using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Api.Management.Controllers.Content;
using Umbraco.Cms.Api.Management.ViewModels.Item;
using Umbraco.Cms.Api.Management.ViewModels.RecycleBin;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Core.Services.Querying.RecycleBin;

namespace Umbraco.Cms.Api.Management.Controllers.RecycleBin;

/// <summary>
/// Serves as the base controller for handling recycle bin operations on items of type <typeparamref name="TItem"/>.
/// Provides common functionality for derived controllers managing deleted items.
/// </summary>
public abstract class RecycleBinControllerBase<TItem> : ContentControllerBase
    where TItem : RecycleBinItemResponseModelBase, new()
{
    private readonly IEntityService _entityService;

    protected RecycleBinControllerBase(IEntityService entityService)
        => _entityService = entityService;

    protected abstract UmbracoObjectTypes ItemObjectType { get; }

    protected abstract Guid RecycleBinRootKey { get; }

    protected async Task<ActionResult<PagedViewModel<TItem>>> GetRoot(int skip, int take)
    {
        IEntitySlim[] rootEntities = GetPagedRootEntities(skip, take, out var totalItems);

        TItem[] treeItemViewModels = await MapRecycleBinViewModelsAsync(null, rootEntities);

        PagedViewModel<TItem> result = PagedViewModel(treeItemViewModels, totalItems);

        return Ok(result);
    }

    protected async Task<ActionResult<PagedViewModel<TItem>>> GetChildren(Guid parentKey, int skip, int take)
    {
        IEntitySlim[] children = GetPagedChildEntities(parentKey, skip, take, out var totalItems);

        TItem[] treeItemViewModels = await MapRecycleBinViewModelsAsync(parentKey, children);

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

        IEntitySlim entity = siblings.First();
        Guid? parentKey = GetParentKey(entity);

        TItem[] treeItemViewModels = await MapRecycleBinViewModelsAsync(parentKey, siblings);

        SubsetViewModel<TItem> result = SubsetViewModel(treeItemViewModels, totalBefore, totalAfter);

        return Ok(result);
    }

    protected virtual Task<TItem> MapRecycleBinViewModelAsync(Guid? parentKey, IEntitySlim entity)
    {
        if (entity == null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var viewModel = new TItem
        {
            Id = entity.Key,
            CreateDate = entity.CreateDate,
            HasChildren = entity.HasChildren,
            Parent = parentKey.HasValue
                ? new ItemReferenceByIdResponseModel
                {
                    Id = parentKey.Value
                }
                : null
        };

        return Task.FromResult(viewModel);
    }

    protected IActionResult ContentEmptyRecycleBinOperationStatusResult(ContentEmptyRecycleBinOperationStatus status) =>
        OperationStatusResult(status, problemDetailsBuilder => status switch
        {
            ContentEmptyRecycleBinOperationStatus.CancelledByNotification => BadRequest(problemDetailsBuilder
                .WithTitle("Cancelled by notification")
                .WithDetail("A notification handler prevented the operation.")
                .Build()),
            _ => StatusCode(StatusCodes.Status500InternalServerError, problemDetailsBuilder
                .WithTitle("Unknown operation status.")
                .Build()),
        });

    protected IActionResult MapRecycleBinQueryAttemptFailure(RecycleBinQueryResultType status, string contentType)
        => OperationStatusResult(status, problemDetailsBuilder => status switch
        {
            RecycleBinQueryResultType.NotFound => NotFound(problemDetailsBuilder
                .WithTitle($"The {contentType} could not be found")
                .Build()),
            RecycleBinQueryResultType.NotTrashed => BadRequest(problemDetailsBuilder
                .WithTitle($"The {contentType} is not trashed")
                .WithDetail($"The {contentType} needs to be trashed for the parent-before-recycled relation to be created.")
                .Build()),
            RecycleBinQueryResultType.NoParentRecycleRelation => NotFound(problemDetailsBuilder
                .WithTitle("The parent relation could not be found")
                .WithDetail($"The relation between the parent and the {contentType} that should have been created when the {contentType} was deleted could not be found.")
                .Build()),
            RecycleBinQueryResultType.ParentNotFound => NotFound(problemDetailsBuilder
                .WithTitle($"The original {contentType} parent could not be found")
                .Build()),
            RecycleBinQueryResultType.ParentIsTrashed => NotFound(problemDetailsBuilder
                .WithTitle($"The original {contentType} parent is in the recycle bin")
                .Build()),
            _ => StatusCode(StatusCodes.Status500InternalServerError, problemDetailsBuilder
                .WithTitle("Unknown recycle bin query type.")
                .Build()),
        });

    protected virtual IEntitySlim[] GetPagedRootEntities(int skip, int take, out long totalItems)
    {
        IEntitySlim[] rootEntities = _entityService
            .GetPagedTrashedChildren(RecycleBinRootKey, ItemObjectType, skip, take, out totalItems)
            .ToArray();

        return rootEntities;
    }

    protected virtual IEntitySlim[] GetPagedChildEntities(Guid parentKey, int skip, int take, out long totalItems)
    {
        IEntitySlim? parent = _entityService.Get(parentKey, ItemObjectType);
        if (parent == null || parent.Trashed == false)
        {
            // not much else we can do here but return nothing
            totalItems = 0;
            return Array.Empty<IEntitySlim>();
        }

        IEntitySlim[] children = _entityService
            .GetPagedTrashedChildren(parentKey, ItemObjectType, skip, take, out totalItems)
            .ToArray();

        return children;
    }

    private async Task<TItem[]> MapRecycleBinViewModelsAsync(Guid? parentKey, IEntitySlim[] entities)
    {
        IEnumerable<Task<TItem>> tasks = entities.Select(entity => MapRecycleBinViewModelAsync(parentKey, entity));
        return await Task.WhenAll(tasks);
    }

    private PagedViewModel<TItem> PagedViewModel(IEnumerable<TItem> treeItemViewModels, long totalItems)
        => new() { Total = totalItems, Items = treeItemViewModels };

    protected SubsetViewModel<TItem> SubsetViewModel(IEnumerable<TItem> treeItemViewModels, long totalBefore, long totalAfter)
        => new() { TotalBefore = totalBefore, TotalAfter = totalAfter, Items = treeItemViewModels };

    protected virtual IEntitySlim[] GetSiblingEntities(Guid target, int before, int after, out long totalBefore, out long totalAfter) =>
        _entityService
            .GetTrashedSiblings(
                target,
                [ItemObjectType],
                before,
                after,
                out totalBefore,
                out totalAfter,
                ordering: Ordering.By(Infrastructure.Persistence.Dtos.NodeDto.TextColumnName))
            .ToArray();

    /// <summary>
    /// Gets the parent key for an entity, or root if null or no parent.
    /// </summary>
    protected virtual Guid? GetParentKey(IEntitySlim entity) =>
        entity.ParentId > 0
            ? _entityService.GetKey(entity.ParentId, ItemObjectType).Result
            : Constants.System.RootKey;
}
