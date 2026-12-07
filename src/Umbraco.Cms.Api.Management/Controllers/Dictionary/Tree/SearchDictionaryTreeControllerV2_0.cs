using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Api.Management.Services.Flags;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary.Tree;
using Umbraco.Cms.Api.Management.ViewModels.Tree;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Tree;

/// <summary>
/// API controller for the "Searches the dictionary tree" endpoint.
/// </summary>
[ApiVersion("2.0")]
public class SearchDictionaryTreeControllerV2_0 : DictionaryTreeControllerBaseV2_0
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SearchDictionaryTreeControllerV2_0"/> class.
    /// </summary>
    /// <param name="entityService">The entity service.</param>
    /// <param name="flagProviders">The flag providers.</param>
    /// <param name="entitySearchService">The entity search service.</param>
    /// <param name="idKeyMap">The id key map.</param>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    public SearchDictionaryTreeControllerV2_0(
        IEntityService entityService,
        FlagProviderCollection flagProviders,
        IEntitySearchService entitySearchService,
        IIdKeyMap idKeyMap,
        IDictionaryItemService dictionaryItemService)
        : base(entityService, flagProviders, entitySearchService, idKeyMap, dictionaryItemService)
    {
    }

    /// <summary>
    /// Searches the dictionary tree.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="query">The search query.</param>
    /// <param name="skip">The number of items to skip.</param>
    /// <param name="take">The number of items to take.</param>
    /// <param name="itemKind">The kind of tree items to include.</param>
    [HttpGet("search")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(PagedViewModel<DictionaryTreeItemResponseModel>), StatusCodes.Status200OK)]
    [EndpointSummary("Searches the dictionary tree.")]
    [EndpointDescription("Gets a paginated collection of dictionary items and dictionary folders matching the provided query.")]
    public async Task<ActionResult<PagedViewModel<DictionaryTreeItemResponseModel>>> Search(
        CancellationToken cancellationToken,
        string? query,
        int skip = 0,
        int take = 100,
        TreeItemKind itemKind = TreeItemKind.All)
        => await SearchTreeEntities(query, skip, take, itemKind);
}
