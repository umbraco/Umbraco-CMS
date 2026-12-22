using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Factories;
using Umbraco.Cms.Api.Management.ViewModels.DocumentType;
using Umbraco.Cms.Web.Common.Authorization;

namespace Umbraco.Cms.Api.Management.Controllers.DocumentType;

/// <summary>
/// Controller that exposes the history cleanup configuration of a document type.
/// </summary>
[ApiVersion("1.0")]
[Authorize(Policy = AuthorizationPolicies.TreeAccessDocumentTypes)]
public class CleanupConfigurationDocumentTypeController : DocumentTypeControllerBase
{
    private readonly IDocumentTypeCleanupConfigurationPresentationFactory _presentationFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="CleanupConfigurationDocumentTypeController"/> class.
    /// </summary>
    /// <param name="presentationFactory">The factory used to create the history cleanup configuration.</param>
    public CleanupConfigurationDocumentTypeController(IDocumentTypeCleanupConfigurationPresentationFactory presentationFactory)
        => _presentationFactory = presentationFactory;

    /// <summary>
    /// Gets the history cleanup configuration of a document type.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
    /// <param name="alias">The alias of the document type.</param>
    /// <returns>An <see cref="IActionResult"/> containing a <see cref="DocumentTypeCleanupConfigurationResponseModel"/>.</returns>
    [HttpGet("cleanup-configuration")]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(typeof(DocumentTypeCleanupConfigurationResponseModel), StatusCodes.Status200OK)]
    [EndpointSummary("Gets the history cleanup configuration of a document type.")]
    [EndpointDescription("Gets the global history cleanup settings and the rules that configuration or code enforce for the document type with the provided alias.")]
    public Task<IActionResult> CleanupConfiguration(CancellationToken cancellationToken, [FromQuery] string alias)
        => Task.FromResult<IActionResult>(Ok(_presentationFactory.Create(alias)));
}
