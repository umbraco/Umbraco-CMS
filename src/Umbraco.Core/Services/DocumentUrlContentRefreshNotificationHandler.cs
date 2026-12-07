using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Notifications;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Persists a document's URL segments as part of the transaction that persists the document.
/// </summary>
/// <remarks>
/// <see cref="ContentRefreshNotification"/> is published by the document repository inside the content transaction,
/// under the content tree write lock and before the entity's published state is reset, so the URL segments are written
/// under the same lock and commit as the content they describe. The in-memory URL cache is updated afterwards by the
/// content cache refresher on every server, including the one that made the change.
/// </remarks>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed class DocumentUrlContentRefreshNotificationHandler : IDistributedCacheAsyncNotificationHandler<ContentRefreshNotification>
{
    private readonly IDocumentUrlService _documentUrlService;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlContentRefreshNotificationHandler"/> class.
    /// </summary>
    /// <param name="documentUrlService">The document URL service.</param>
    public DocumentUrlContentRefreshNotificationHandler(IDocumentUrlService documentUrlService)
        => _documentUrlService = documentUrlService;

    /// <inheritdoc/>
    public Task HandleAsync(ContentRefreshNotification notification, CancellationToken cancellationToken)
        => _documentUrlService.IsInitialized
            ? _documentUrlService.PersistUrlSegmentsAsync(notification.Entity, contentTreeWriteLockHeld: true)
            : Task.CompletedTask;
}
#pragma warning restore CS0618 // Type or member is obsolete
