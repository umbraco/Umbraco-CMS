namespace Umbraco.Cms.Core.Models;

/// <summary>
///     A content item that has at least one version that cleanup may delete.
/// </summary>
/// <param name="ContentId">The id of the content item.</param>
/// <param name="ContentTypeId">The id of its content type.</param>
public readonly record struct ContentVersionCleanupCandidate(int ContentId, int ContentTypeId);
