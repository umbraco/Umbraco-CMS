using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.ViewModels.Folder;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;

/// <summary>
/// API controller for the "Gets a dictionary folder" endpoint.
/// </summary>
[ApiVersion("1.0")]
public class ByKeyDictionaryFolderController : DictionaryFolderControllerBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ByKeyDictionaryFolderController"/> class.
    /// </summary>
    /// <param name="backOfficeSecurityAccessor">The back office security accessor.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service.</param>
    public ByKeyDictionaryFolderController(
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IDictionaryItemContainerService dictionaryItemContainerService)
        : base(backOfficeSecurityAccessor, dictionaryItemContainerService)
    {
    }

    /// <summary>
    /// Gets a dictionary folder.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="id">The unique identifier of the dictionary folder.</param>
    [HttpGet("{id:guid}")]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(typeof(FolderResponseModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Gets a dictionary folder.")]
    [EndpointDescription("Gets a dictionary folder identified by the provided Id.")]
    public async Task<IActionResult> ByKey(CancellationToken cancellationToken, Guid id) => await GetFolderAsync(id);
}
