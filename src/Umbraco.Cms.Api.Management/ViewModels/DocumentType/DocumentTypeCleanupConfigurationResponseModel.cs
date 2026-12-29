namespace Umbraco.Cms.Api.Management.ViewModels.DocumentType;

/// <summary>
///     The history cleanup settings that apply to a document type besides the value saved in the backoffice.
/// </summary>
public sealed class DocumentTypeCleanupConfigurationResponseModel
{
    /// <summary>Gets a value indicating whether history cleanup runs at all.</summary>
    public required bool EnableCleanup { get; init; }

    /// <summary>
    ///     Gets the rules that apply when no value is saved for them: those that configuration or code set for the document type, or
    ///     else the global ones.
    /// </summary>
    public required DocumentTypeCleanupRulesModel Inherited { get; init; }

    /// <summary>Gets the rules that configuration or code lock for the document type; they replace the saved value.</summary>
    public required DocumentTypeCleanupRulesModel Configured { get; init; }
}
