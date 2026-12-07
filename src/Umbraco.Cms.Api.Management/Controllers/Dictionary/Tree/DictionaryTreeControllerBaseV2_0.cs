using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Controllers.Tree;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Api.Management.Services.Flags;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary.Tree;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Authorization;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Tree;

/// <summary>
///     Base class for the dictionary tree endpoints that include dictionary folders.
/// </summary>
[VersionedApiBackOfficeRoute($"{Constants.Web.RoutePath.Tree}/dictionary")]
[ApiExplorerSettings(GroupName = "Dictionary")]
[Authorize(Policy = AuthorizationPolicies.TreeAccessDictionaryOrTemplates)]
public abstract class DictionaryTreeControllerBaseV2_0 : FolderTreeControllerBase<DictionaryTreeItemResponseModel>
{
    private readonly IDictionaryItemService _dictionaryItemService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryTreeControllerBaseV2_0"/> class.
    /// </summary>
    /// <param name="entityService">The entity service.</param>
    /// <param name="flagProviders">The flag providers.</param>
    /// <param name="entitySearchService">The entity search service.</param>
    /// <param name="idKeyMap">The id key map.</param>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    protected DictionaryTreeControllerBaseV2_0(
        IEntityService entityService,
        FlagProviderCollection flagProviders,
        IEntitySearchService entitySearchService,
        IIdKeyMap idKeyMap,
        IDictionaryItemService dictionaryItemService)
        : base(entityService, flagProviders, entitySearchService, idKeyMap)
        => _dictionaryItemService = dictionaryItemService;

    /// <inheritdoc />
    protected override UmbracoObjectTypes ItemObjectType => UmbracoObjectTypes.Dictionary;

    /// <inheritdoc />
    protected override UmbracoObjectTypes FolderObjectType => UmbracoObjectTypes.DictionaryContainer;

    /// <inheritdoc />
    /// <remarks>
    ///     The node of a dictionary item holds a shortened key, so the name is taken from the dictionary item itself.
    /// </remarks>
    protected override async Task<DictionaryTreeItemResponseModel[]> MapTreeItemViewModelsAsync(Guid? parentKey, IEntitySlim[] entities)
    {
        Guid[] itemKeys = entities
            .Where(entity => entity.NodeObjectType == Constants.ObjectTypes.DictionaryItem)
            .Select(entity => entity.Key)
            .ToArray();
        Dictionary<Guid, IDictionaryItem> dictionaryItems = itemKeys.Length > 0
            ? (await _dictionaryItemService.GetManyAsync(itemKeys)).ToDictionary(item => item.Key)
            : [];

        DictionaryTreeItemResponseModel[] viewModels = await base.MapTreeItemViewModelsAsync(parentKey, entities);
        foreach (DictionaryTreeItemResponseModel viewModel in viewModels)
        {
            if (dictionaryItems.TryGetValue(viewModel.Id, out IDictionaryItem? dictionaryItem))
            {
                viewModel.Name = dictionaryItem.ItemKey;
            }
        }

        return viewModels;
    }
}
