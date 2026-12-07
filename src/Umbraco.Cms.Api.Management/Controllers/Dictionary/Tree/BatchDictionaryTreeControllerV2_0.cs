using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Services.Flags;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary.Tree;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Tree;

/// <summary>
/// API controller for the "Gets multiple dictionary tree items" endpoint.
/// </summary>
[ApiVersion("2.0")]
public class BatchDictionaryTreeControllerV2_0 : DictionaryTreeControllerBaseV2_0
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BatchDictionaryTreeControllerV2_0"/> class.
    /// </summary>
    /// <param name="entityService">The entity service.</param>
    /// <param name="flagProviders">The flag providers.</param>
    /// <param name="entitySearchService">The entity search service.</param>
    /// <param name="idKeyMap">The id key map.</param>
    /// <param name="dictionaryItemService">The dictionary item service.</param>
    public BatchDictionaryTreeControllerV2_0(
        IEntityService entityService,
        FlagProviderCollection flagProviders,
        IEntitySearchService entitySearchService,
        IIdKeyMap idKeyMap,
        IDictionaryItemService dictionaryItemService)
        : base(entityService, flagProviders, entitySearchService, idKeyMap, dictionaryItemService)
    {
    }

    /// <summary>
    /// Gets multiple dictionary tree items.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="ids">The unique identifiers of the items.</param>
    [HttpGet("batch")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(BatchResponseModel<DictionaryTreeItemResponseModel>), StatusCodes.Status200OK)]
    [EndpointSummary("Gets multiple dictionary tree items.")]
    [EndpointDescription("Gets the dictionary items and dictionary folders identified by the provided Ids.")]
    public async Task<ActionResult<BatchResponseModel<DictionaryTreeItemResponseModel>>> Batch(
        CancellationToken cancellationToken,
        [FromQuery(Name = "id")] HashSet<Guid> ids)
        => await GetBatch([.. ids]);
}
