using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Services.Flags;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary.Tree;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Tree;

/// <summary>
/// API controller for the "Gets a collection of ancestor dictionary tree items" endpoint.
/// </summary>
[ApiVersion("2.0")]
public class AncestorsDictionaryTreeControllerV2_0 : DictionaryTreeControllerBaseV2_0
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AncestorsDictionaryTreeControllerV2_0"/> class.
    /// </summary>
    /// <param name="entityService">The entity service.</param>
    /// <param name="flagProviders">The flag providers.</param>
    /// <param name="entitySearchService">The entity search service.</param>
    /// <param name="idKeyMap">The id key map.</param>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    public AncestorsDictionaryTreeControllerV2_0(
        IEntityService entityService,
        FlagProviderCollection flagProviders,
        IEntitySearchService entitySearchService,
        IIdKeyMap idKeyMap,
        IDictionaryItemService dictionaryItemService)
        : base(entityService, flagProviders, entitySearchService, idKeyMap, dictionaryItemService)
    {
    }

    /// <summary>
    /// Gets a collection of ancestor dictionary tree items.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="descendantId">The unique identifier of the descendant.</param>
    [HttpGet("ancestors")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(IEnumerable<DictionaryTreeItemResponseModel>), StatusCodes.Status200OK)]
    [EndpointSummary("Gets a collection of ancestor dictionary tree items.")]
    [EndpointDescription("Gets a collection of dictionary items and dictionary folders that are ancestors to the provided Id.")]
    public async Task<ActionResult<IEnumerable<DictionaryTreeItemResponseModel>>> Ancestors(CancellationToken cancellationToken, Guid descendantId)
        => await GetAncestors(descendantId);
}
