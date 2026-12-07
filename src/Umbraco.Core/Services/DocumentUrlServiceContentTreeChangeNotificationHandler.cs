using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Previously persisted URL segments to the database after a content change had committed.
/// </summary>
/// <remarks>
/// URL segments are now persisted inside the content transaction by
/// <see cref="DocumentUrlContentRefreshNotificationHandler"/>, and URL aliases by
/// <see cref="DocumentUrlAliasContentRefreshNotificationHandler"/>, so this handler is no longer registered and does
/// nothing.
/// </remarks>
[Obsolete("URL segments are persisted inside the content transaction by DocumentUrlContentRefreshNotificationHandler. This handler is no longer registered and does nothing. Scheduled for removal in Umbraco 20.")]
public class DocumentUrlServiceContentTreeChangeNotificationHandler
    : IDistributedCacheAsyncNotificationHandler<ContentTreeChangeNotification>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlServiceContentTreeChangeNotificationHandler"/> class.
    /// </summary>
    /// <param name="documentUrlService">The document URL service; no longer used.</param>
    /// <param name="documentUrlAliasService">The document URL alias service; no longer used.</param>
    public DocumentUrlServiceContentTreeChangeNotificationHandler(
        IDocumentUrlService documentUrlService,
        IDocumentUrlAliasService documentUrlAliasService)
    {
    }

    /// <inheritdoc/>
    public Task HandleAsync(ContentTreeChangeNotification notification, CancellationToken cancellationToken)
        => Task.CompletedTask;
}
