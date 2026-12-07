using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.ViewModels.Folder;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;

/// <summary>
/// API controller for the "Moves a dictionary folder" endpoint.
/// </summary>
[ApiVersion("1.0")]
public class MoveDictionaryFolderController : DictionaryFolderControllerBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MoveDictionaryFolderController"/> class.
    /// </summary>
    /// <param name="backOfficeSecurityAccessor">The back office security accessor.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service.</param>
    public MoveDictionaryFolderController(
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IDictionaryItemContainerService dictionaryItemContainerService)
        : base(backOfficeSecurityAccessor, dictionaryItemContainerService)
    {
    }

    /// <summary>
    /// Moves a dictionary folder.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="id">The unique identifier of the dictionary folder.</param>
    /// <param name="moveFolderRequestModel">The target location of the folder.</param>
    [HttpPut("{id:guid}/move")]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Moves a dictionary folder.")]
    [EndpointDescription("Moves a dictionary folder identified by the provided Id to a different location.")]
    public async Task<IActionResult> Move(
        CancellationToken cancellationToken,
        Guid id,
        MoveFolderRequestModel moveFolderRequestModel)
        => await MoveFolderAsync(id, moveFolderRequestModel);
}
