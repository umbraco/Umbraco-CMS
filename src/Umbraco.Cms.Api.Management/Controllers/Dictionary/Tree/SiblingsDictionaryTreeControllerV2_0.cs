using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Api.Management.Services.Flags;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary.Tree;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Tree;

/// <summary>
/// API controller for the "Gets a collection of dictionary tree sibling items" endpoint.
/// </summary>
[ApiVersion("2.0")]
public class SiblingsDictionaryTreeControllerV2_0 : DictionaryTreeControllerBaseV2_0
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SiblingsDictionaryTreeControllerV2_0"/> class.
    /// </summary>
    /// <param name="entityService">The entity service.</param>
    /// <param name="flagProviders">The flag providers.</param>
    /// <param name="entitySearchService">The entity search service.</param>
    /// <param name="idKeyMap">The id key map.</param>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    public SiblingsDictionaryTreeControllerV2_0(
        IEntityService entityService,
        FlagProviderCollection flagProviders,
        IEntitySearchService entitySearchService,
        IIdKeyMap idKeyMap,
        IDictionaryItemService dictionaryItemService)
        : base(entityService, flagProviders, entitySearchService, idKeyMap, dictionaryItemService)
    {
    }

    /// <summary>
    /// Gets a collection of dictionary tree sibling items.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="target">The unique identifier of the item to get the siblings of.</param>
    /// <param name="before">The number of siblings to include before the target.</param>
    /// <param name="after">The number of siblings to include after the target.</param>
    /// <param name="foldersOnly">Whether to only include folders.</param>
    [HttpGet("siblings")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(SubsetViewModel<DictionaryTreeItemResponseModel>), StatusCodes.Status200OK)]
    [EndpointSummary("Gets a collection of dictionary tree sibling items.")]
    [EndpointDescription("Gets a collection of dictionary items and dictionary folders that are siblings of the provided Id.")]
    public async Task<ActionResult<SubsetViewModel<DictionaryTreeItemResponseModel>>> Siblings(
        CancellationToken cancellationToken,
        Guid target,
        int before,
        int after,
        bool foldersOnly = false)
    {
        RenderFoldersOnly(foldersOnly);
        return await GetSiblings(target, before, after);
    }
}
