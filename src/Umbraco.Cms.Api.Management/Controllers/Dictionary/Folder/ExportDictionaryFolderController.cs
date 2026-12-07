using System.Net.Mime;
using System.Text;
using System.Xml.Linq;
using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;

/// <summary>
/// API controller for the "Exports a dictionary folder" endpoint.
/// </summary>
[ApiVersion("1.0")]
public class ExportDictionaryFolderController : DictionaryFolderControllerBase
{
    private readonly IDictionaryItemContainerService _dictionaryItemContainerService;
    private readonly IEntityXmlSerializer _entityXmlSerializer;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportDictionaryFolderController"/> class.
    /// </summary>
    /// <param name="backOfficeSecurityAccessor">The back office security accessor.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service.</param>
    /// <param name="entityXmlSerializer">The serializer used to export the folder.</param>
    public ExportDictionaryFolderController(
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IDictionaryItemContainerService dictionaryItemContainerService,
        IEntityXmlSerializer entityXmlSerializer)
        : base(backOfficeSecurityAccessor, dictionaryItemContainerService)
    {
        _dictionaryItemContainerService = dictionaryItemContainerService;
        _entityXmlSerializer = entityXmlSerializer;
    }

    /// <summary>
    /// Exports a dictionary folder with its sub folders and dictionary items as a downloadable file.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="id">The unique identifier of the dictionary folder to export.</param>
    [HttpGet("{id:guid}/export")]
    [MapToApiVersion("1.0")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, MediaTypeNames.Application.Octet)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Exports a dictionary folder.")]
    [EndpointDescription("Exports the dictionary folder identified by the provided Id, including its sub folders and dictionary items, to a downloadable format.")]
    public async Task<IActionResult> Export(CancellationToken cancellationToken, Guid id)
    {
        EntityContainer? folder = await _dictionaryItemContainerService.GetAsync(id);
        if (folder is null)
        {
            return OperationStatusResult(EntityContainerOperationStatus.NotFound);
        }

        XElement xml = _entityXmlSerializer.SerializeDictionaryFolder(folder);

        return File(Encoding.UTF8.GetBytes(xml.ToDataString()), MediaTypeNames.Application.Octet, $"{folder.Name}.udt");
    }
}
