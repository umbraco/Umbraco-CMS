using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.ViewModels.Folder;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;

/// <summary>
/// API controller for the "Creates a dictionary folder" endpoint.
/// </summary>
[ApiVersion("1.0")]
public class CreateDictionaryFolderController : DictionaryFolderControllerBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateDictionaryFolderController"/> class.
    /// </summary>
    /// <param name="backOfficeSecurityAccessor">The back office security accessor.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service.</param>
    public CreateDictionaryFolderController(
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IDictionaryItemContainerService dictionaryItemContainerService)
        : base(backOfficeSecurityAccessor, dictionaryItemContainerService)
    {
    }

    /// <summary>
    /// Creates a dictionary folder.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="createFolderRequestModel">The details of the folder to create.</param>
    [HttpPost]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Creates a dictionary folder.")]
    [EndpointDescription("Creates a new dictionary folder with the provided name and parent location.")]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken,
        CreateFolderRequestModel createFolderRequestModel)
        => await CreateFolderAsync<ByKeyDictionaryFolderController>(
            createFolderRequestModel,
            controller => nameof(controller.ByKey)).ConfigureAwait(false);
}
