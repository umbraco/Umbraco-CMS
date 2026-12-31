using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Handles <see cref="ContentTreeChangeNotification"/> to recompute the persisted URL segments of the descendants of a
/// branch change, after the change has committed, when a URL segment provider reports that the change may affect them.
/// </summary>
/// <remarks>
/// The URL segments of the documents a change saves are persisted inside the content transaction by
/// <see cref="DocumentUrlContentRefreshNotificationHandler"/>. A branch change can also alter the segments of
/// descendants it does not save, but only for a provider that derives them from data outside each document, which
/// it reports through <see cref="IUrlSegmentProvider.MayAffectDescendantSegments"/>. This is best effort: a failure is
/// logged, and the in-memory cache, which is refreshed separately, remains correct until the next restart.
/// </remarks>
public class DocumentUrlServiceContentTreeChangeNotificationHandler
    : IDistributedCacheAsyncNotificationHandler<ContentTreeChangeNotification>
{
    private readonly IDocumentUrlService _documentUrlService;
    private readonly UrlSegmentProviderCollection _urlSegmentProviders;
    private readonly ILogger<DocumentUrlServiceContentTreeChangeNotificationHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlServiceContentTreeChangeNotificationHandler"/> class.
    /// </summary>
    /// <param name="documentUrlService">The document URL service.</param>
    [Obsolete("Please use the constructor taking all parameters. Scheduled for removal in Umbraco 21.")]
    public DocumentUrlServiceContentTreeChangeNotificationHandler(IDocumentUrlService documentUrlService)
        : this(
            documentUrlService,
            StaticServiceProvider.Instance.GetRequiredService<UrlSegmentProviderCollection>(),
            StaticServiceProvider.Instance.GetRequiredService<ILogger<DocumentUrlServiceContentTreeChangeNotificationHandler>>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlServiceContentTreeChangeNotificationHandler"/> class.
    /// </summary>
    /// <param name="documentUrlService">The document URL service.</param>
    /// <param name="urlSegmentProviders">The URL segment providers.</param>
    /// <param name="logger">The logger.</param>
    public DocumentUrlServiceContentTreeChangeNotificationHandler(
        IDocumentUrlService documentUrlService,
        UrlSegmentProviderCollection urlSegmentProviders,
        ILogger<DocumentUrlServiceContentTreeChangeNotificationHandler> logger)
    {
        _documentUrlService = documentUrlService;
        _urlSegmentProviders = urlSegmentProviders;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task HandleAsync(ContentTreeChangeNotification notification, CancellationToken cancellationToken)
    {
        if (_documentUrlService.IsInitialized is false)
        {
            return;
        }

        foreach (TreeChange<IContent> change in notification.Changes)
        {
            if (change.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch) is false
                || _urlSegmentProviders.Any(provider => provider.MayAffectDescendantSegments(change.Item)) is false)
            {
                continue;
            }

            try
            {
                await _documentUrlService.CreateOrUpdateUrlSegmentsWithDescendantsAsync(change.Item.Key);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Could not recompute the URL segments of the descendants of document {DocumentKey}. Publish the descendants or rebuild the URLs to correct them.",
                    change.Item.Key);
            }
        }
    }
}
