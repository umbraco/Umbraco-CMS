using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.ViewModels.Folder;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;

/// <summary>
/// API controller for the "Updates a dictionary folder" endpoint.
/// </summary>
[ApiVersion("1.0")]
public class UpdateDictionaryFolderController : DictionaryFolderControllerBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateDictionaryFolderController"/> class.
    /// </summary>
    /// <param name="backOfficeSecurityAccessor">The back office security accessor.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service.</param>
    public UpdateDictionaryFolderController(
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IDictionaryItemContainerService dictionaryItemContainerService)
        : base(backOfficeSecurityAccessor, dictionaryItemContainerService)
    {
    }

    /// <summary>
    /// Updates a dictionary folder.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="id">The unique identifier of the dictionary folder.</param>
    /// <param name="updateFolderResponseModel">The updated details of the folder.</param>
    [HttpPut("{id:guid}")]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Updates a dictionary folder.")]
    [EndpointDescription("Updates a dictionary folder identified by the provided Id with the details from the request model.")]
    public async Task<IActionResult> Update(
        CancellationToken cancellationToken,
        Guid id,
        UpdateFolderResponseModel updateFolderResponseModel)
        => await UpdateFolderAsync(id, updateFolderResponseModel);
}
