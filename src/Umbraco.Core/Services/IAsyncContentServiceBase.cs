using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     The root of the content-service hierarchy shared by documents, elements, media and members.
/// </summary>
/// <remarks>
///     <see cref="IContentService" />, <see cref="IElementService" />, <see cref="IMediaService" /> and
///     <see cref="IMemberService" /> implement it.
/// </remarks>
public interface IAsyncContentServiceBase : IService
{
    /// <summary>
    ///     Checks the data integrity of the content tree and optionally fixes issues.
    /// </summary>
    /// <param name="options">The options for the data integrity check.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="ContentDataIntegrityReport"/> containing the results of the integrity check.</returns>
    Task<ContentDataIntegrityReport> CheckDataIntegrityAsync(ContentDataIntegrityReportOptions options, CancellationToken cancellationToken);
}
