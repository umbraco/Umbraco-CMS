namespace Umbraco.Cms.Api.Management.ViewModels.TrackedReferences;

/// <summary>
/// Represents a response model containing information about a tracked document blueprint reference.
/// </summary>
public class DocumentBlueprintReferenceResponseModel : ReferenceResponseModel
{
    /// <summary>
    /// Gets or sets the document type information for the tracked reference.
    /// </summary>
    public TrackedReferenceDocumentType DocumentType { get; set; } = new();
}
