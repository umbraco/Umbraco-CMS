namespace Umbraco.Cms.Api.Management.Services.OperationStatus;

/// <summary>
/// Represents the status of a dictionary import operation.
/// </summary>
public enum DictionaryImportOperationStatus
{
    Success,
    ParentNotFound,
    InvalidFileContent,
    InvalidFileType,
    TemporaryFileNotFound,

    /// <summary>
    /// The import target cannot contain the imported content, for example a dictionary item folder imported under a dictionary item.
    /// </summary>
    InvalidParent,
}
