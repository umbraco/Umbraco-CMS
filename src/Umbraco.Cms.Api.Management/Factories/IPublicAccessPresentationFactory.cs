using Umbraco.Cms.Api.Management.ViewModels.PublicAccess;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Api.Management.Factories;

/// <summary>
/// Factory for creating public access presentation models.
/// </summary>
public interface IPublicAccessPresentationFactory
{
    /// <summary>
    /// Creates a <see cref="PublicAccessResponseModel"/> from a <see cref="PublicAccessEntry"/>.
    /// </summary>
    /// <param name="entry">The public access entry.</param>
    /// <param name="contentKey">The key of the content item being queried, used to determine if protection is inherited from an ancestor.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="Attempt{TResult, TStatus}"/> containing the response model or an error status.</returns>
    /// <remarks>
    /// Determines whether the entry is inherited from an ancestor by comparing the entry's protected node key against
    /// <paramref name="contentKey"/>.
    /// </remarks>
    Task<Attempt<PublicAccessResponseModel?, PublicAccessOperationStatus>> CreatePublicAccessResponseModelAsync(PublicAccessEntry entry, Guid contentKey, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a <see cref="PublicAccessEntrySlim"/> from a <see cref="PublicAccessRequestModel"/>.
    /// </summary>
    /// <param name="requestModel">The public access request model.</param>
    /// <param name="contentKey">The key of the content item to protect.</param>
    /// <returns>A <see cref="PublicAccessEntrySlim"/> representing the public access entry.</returns>
    PublicAccessEntrySlim CreatePublicAccessEntrySlim(PublicAccessRequestModel requestModel, Guid contentKey);
}
