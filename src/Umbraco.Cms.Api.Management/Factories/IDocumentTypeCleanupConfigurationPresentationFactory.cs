using Umbraco.Cms.Api.Management.ViewModels.DocumentType;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
///     Creates the history cleanup configuration of a document type.
/// </summary>
public interface IDocumentTypeCleanupConfigurationPresentationFactory
{
    /// <summary>Creates the history cleanup configuration for a document type alias.</summary>
    /// <param name="alias">The alias of the document type.</param>
    /// <returns>The global settings and the rules that configuration or code set for the document type.</returns>
    DocumentTypeCleanupConfigurationResponseModel Create(string alias);
}
