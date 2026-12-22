namespace Umbraco.Cms.Api.Management.ViewModels.DocumentType;

/// <summary>
///     The history cleanup settings that apply to a document type besides the value saved in the backoffice.
/// </summary>
public sealed class DocumentTypeCleanupConfigurationResponseModel
{
    /// <summary>Gets a value indicating whether history cleanup runs at all.</summary>
    public required bool EnableCleanup { get; init; }

    /// <summary>Gets the global rules, which a document type inherits for every rule it does not set.</summary>
    public required DocumentTypeCleanupRulesModel Global { get; init; }

    /// <summary>Gets the rules that configuration or code set for the document type; they win over the saved value.</summary>
    public required DocumentTypeCleanupRulesModel Configured { get; init; }
}
