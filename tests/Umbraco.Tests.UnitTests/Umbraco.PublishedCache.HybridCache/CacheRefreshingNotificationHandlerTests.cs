// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Infrastructure.HybridCache.NotificationHandlers;
using Umbraco.Cms.Infrastructure.HybridCache.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.PublishedCache.HybridCache;

[TestFixture]
public class CacheRefreshingNotificationHandlerTests
{
    private Mock<IDocumentCacheService> _documentCacheService = null!;
    private Mock<IMediaCacheService> _mediaCacheService = null!;
    private Mock<IElementCacheService> _elementCacheService = null!;
    private Mock<IPublishedContentTypeCache> _publishedContentTypeCache = null!;
    private Mock<IContentCacheDataSerializerFactory> _serializerFactory = null!;
    private CacheRefreshingNotificationHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _documentCacheService = new Mock<IDocumentCacheService>(MockBehavior.Strict);
        _mediaCacheService = new Mock<IMediaCacheService>(MockBehavior.Strict);
        _elementCacheService = new Mock<IElementCacheService>(MockBehavior.Strict);
        _publishedContentTypeCache = new Mock<IPublishedContentTypeCache>();
        _serializerFactory = new Mock<IContentCacheDataSerializerFactory>();

        _handler = CreateHandler(ContentTypeRebuildMode.Immediate);
    }

    private CacheRefreshingNotificationHandler CreateHandler(ContentTypeRebuildMode mode) =>
        new(
            _documentCacheService.Object,
            _mediaCacheService.Object,
            _elementCacheService.Object,
            _publishedContentTypeCache.Object,
            _serializerFactory.Object,
            Options.Create(new CacheSettings { ContentTypeRebuildMode = mode }),
            NullLogger<CacheRefreshingNotificationHandler>.Instance);

    /// <summary>
    ///     Verifies that the serializer factory's type cache is cleared before the rebuild that depends on it runs.
    /// </summary>
    [Test]
    public async Task Type_Cache_Is_Cleared_Before_The_Rebuild_That_Depends_On_It()
    {
        var calls = new List<string>();
        _serializerFactory.Setup(x => x.ClearTypeCache()).Callback(() => calls.Add("clear"));
        _documentCacheService
            .Setup(x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()))
            .Callback(() => calls.Add("rebuild"));
        _mediaCacheService
            .Setup(x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()))
            .Callback(() => calls.Add("rebuild"));

#pragma warning disable CS0618 // Type or member is obsolete
        await _handler.HandleAsync(
            new ContentTypeRefreshedNotification(
                new ContentTypeChange<IContentType>(CreateContentType(100), ContentTypeChangeTypes.RefreshMain),
                new EventMessages()),
            CancellationToken.None);
        await _handler.HandleAsync(
            new MediaTypeRefreshedNotification(
                new ContentTypeChange<IMediaType>(CreateMediaType(200), ContentTypeChangeTypes.RefreshMain),
                new EventMessages()),
            CancellationToken.None);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.That(calls, Is.EqualTo(new[] { "clear", "rebuild", "clear", "rebuild" }));
    }

    /// <summary>
    ///     Verifies that every content type and media type change or deletion clears the serializer factory's type cache.
    /// </summary>
    [Test]
    public async Task Type_Changes_And_Deletions_Clear_The_Serializer_Type_Cache()
    {
        _documentCacheService.Setup(x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()));
        _mediaCacheService.Setup(x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()));

#pragma warning disable CS0618 // Type or member is obsolete
        await _handler.HandleAsync(
            new ContentTypeRefreshedNotification(
                new ContentTypeChange<IContentType>(CreateContentType(100), ContentTypeChangeTypes.RefreshOther),
                new EventMessages()),
            CancellationToken.None);
        await _handler.HandleAsync(
            new MediaTypeRefreshedNotification(
                new ContentTypeChange<IMediaType>(CreateMediaType(200), ContentTypeChangeTypes.RefreshOther),
                new EventMessages()),
            CancellationToken.None);
#pragma warning restore CS0618 // Type or member is obsolete
        await _handler.HandleAsync(new ContentTypeDeletedNotification(CreateContentType(100), new EventMessages()), CancellationToken.None);
        await _handler.HandleAsync(new MediaTypeDeletedNotification(CreateMediaType(200), new EventMessages()), CancellationToken.None);

        _serializerFactory.Verify(x => x.ClearTypeCache(), Times.Exactly(4));
    }

    /// <summary>
    ///     Verifies that a structural content type change in immediate mode triggers a synchronous database cache rebuild.
    /// </summary>
    [Test]
    public async Task Structural_Content_Type_Change_Triggers_Rebuild()
    {
        // Arrange
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshMain),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService
            .Setup(x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — structural changes trigger Rebuild.
        _documentCacheService.Verify(
            x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))),
            Times.Once);

        // Assert — no converted cache clear for structural-only changes.
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that a non-structural content type change clears the converted cache selectively by type ID, not a full clear.
    /// </summary>
    [Test]
    public async Task Non_Structural_Content_Type_Change_Selectively_Clears_Converted_Cache()
    {
        // Arrange
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshOther),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — selective clear by content type ID (not full clear).
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))),
            Times.Once);
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);

        // Assert — no rebuild for non-structural changes.
        _documentCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that non-structural changes never trigger a full converted cache clear from this handler.
    /// </summary>
    [Test]
    public async Task Non_Structural_Content_Type_Change_Never_Does_Full_Clear()
    {
        // Verifies that the notification handler always uses selective clearing,
        // never a full clear, since no model factory reset occurs in this handler.
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshOther),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService
            .Setup(x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — full clear must never be called from this handler.
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that a property-removal (RawDataUnaffected) content type change skips the database rebuild and
    ///     only clears the converted cache, since the stored cmsContentNu blob stays valid.
    /// </summary>
    [Test]
    public async Task RawDataUnaffected_Content_Type_Change_Skips_Rebuild_And_Clears_Converted_Cache()
    {
        // Arrange
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RawDataUnaffected),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — no raw database rebuild for a property removal.
        _documentCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);

        // Assert — converted cache is cleared selectively by content type ID.
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))),
            Times.Once);
    }

    /// <summary>
    ///     Verifies that a property-removal (RawDataUnaffected) media type change skips the database rebuild and
    ///     only clears the converted cache.
    /// </summary>
    [Test]
    public async Task RawDataUnaffected_Media_Type_Change_Skips_Rebuild_And_Clears_Converted_Cache()
    {
        // Arrange
        var mediaType = CreateMediaType(200);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new MediaTypeRefreshedNotification(
            new ContentTypeChange<IMediaType>(mediaType, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RawDataUnaffected),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _mediaCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(200))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert
        _mediaCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
        _mediaCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(200))),
            Times.Once);
    }

    /// <summary>
    ///     Verifies that a structural media type change in immediate mode triggers a synchronous database cache rebuild.
    /// </summary>
    [Test]
    public async Task Structural_Media_Type_Change_Triggers_Rebuild()
    {
        // Arrange
        var mediaType = CreateMediaType(200);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new MediaTypeRefreshedNotification(
            new ContentTypeChange<IMediaType>(mediaType, ContentTypeChangeTypes.RefreshMain),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _mediaCacheService
            .Setup(x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(200))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert
        _mediaCacheService.Verify(
            x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(200))),
            Times.Once);
        _mediaCacheService.Verify(
            x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
        _mediaCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that a non-structural media type change clears the converted cache selectively by type ID, not a full clear.
    /// </summary>
    [Test]
    public async Task Non_Structural_Media_Type_Change_Selectively_Clears_Converted_Cache()
    {
        // Arrange
        var mediaType = CreateMediaType(200);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new MediaTypeRefreshedNotification(
            new ContentTypeChange<IMediaType>(mediaType, ContentTypeChangeTypes.RefreshOther),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _mediaCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(200))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — selective clear by media type ID (not full clear).
        _mediaCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(200))),
            Times.Once);
        _mediaCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);
        _mediaCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that in deferred mode, a structural content type change does not trigger a rebuild from this handler.
    /// </summary>
    [Test]
    public async Task Deferred_Mode_Structural_Content_Type_Change_Skips_Rebuild()
    {
        // Arrange — in deferred mode, the rebuild is queued by DeferredCacheRebuildNotificationHandler
        // (on ContentTypeChangedNotification), not here. This handler should do neither.
        var handler = CreateHandler(ContentTypeRebuildMode.Deferred);
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshMain),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        // Act
        await handler.HandleAsync(notification, CancellationToken.None);

        // Assert — no rebuild called from this handler in deferred mode.
        _documentCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that in deferred mode, a structural media type change does not trigger a rebuild from this handler.
    /// </summary>
    [Test]
    public async Task Deferred_Mode_Structural_Media_Type_Change_Skips_Rebuild()
    {
        // Arrange — in deferred mode, the rebuild is queued by DeferredCacheRebuildNotificationHandler
        // (on MediaTypeChangedNotification), not here.
        var handler = CreateHandler(ContentTypeRebuildMode.Deferred);
        var mediaType = CreateMediaType(200);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new MediaTypeRefreshedNotification(
            new ContentTypeChange<IMediaType>(mediaType, ContentTypeChangeTypes.RefreshMain),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        // Act
        await handler.HandleAsync(notification, CancellationToken.None);

        // Assert — no rebuild called from this handler in deferred mode.
        _mediaCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    /// <summary>
    ///     Verifies that non-structural changes still clear the converted content cache in deferred mode.
    /// </summary>
    [Test]
    public async Task Deferred_Mode_Non_Structural_Change_Still_Clears_Converted_Cache()
    {
        // Arrange
        var handler = CreateHandler(ContentTypeRebuildMode.Deferred);
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshOther),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))));

        // Act
        await handler.HandleAsync(notification, CancellationToken.None);

        // Assert — non-structural changes always clear converted cache, regardless of mode.
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))),
            Times.Once);
    }

    /// <summary>
    ///     Verifies the deferred + RawDataUnaffected combination: a property removal in deferred mode still
    ///     clears the converted cache here (the stored blob stays valid) and never rebuilds. The paired
    ///     "must not queue a deferred rebuild" behaviour is covered by DeferredCacheRebuildNotificationHandlerTests.
    /// </summary>
    [Test]
    public async Task Deferred_Mode_RawDataUnaffected_Change_Clears_Converted_Cache_And_Skips_Rebuild()
    {
        // Arrange
        var handler = CreateHandler(ContentTypeRebuildMode.Deferred);
        var contentType = CreateContentType(100);
#pragma warning disable CS0618 // Type or member is obsolete
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(contentType, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RawDataUnaffected),
            new EventMessages());
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))));

        // Act
        await handler.HandleAsync(notification, CancellationToken.None);

        // Assert — converted cache is cleared (never deferred), and no rebuild happens in either mode.
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))),
            Times.Once);
        _documentCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    [Test]
    public async Task Structural_Element_Type_Change_Triggers_Rebuild()
    {
        // Arrange
        var elementType = CreateElementType(300);
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(elementType, ContentTypeChangeTypes.RefreshMain),
            new EventMessages());

        _elementCacheService
            .Setup(x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(300))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — structural changes trigger Rebuild on element cache service.
        _elementCacheService.Verify(
            x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(300))),
            Times.Once);

        // Assert — no converted cache clear for structural-only changes.
        _elementCacheService.Verify(
            x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
        _elementCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);

        // Assert — document cache service is not touched for element type changes.
        _documentCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    [Test]
    public async Task Non_Structural_Element_Type_Change_Selectively_Clears_Converted_Cache()
    {
        // Arrange
        var elementType = CreateElementType(300);
        var notification = new ContentTypeRefreshedNotification(
            new ContentTypeChange<IContentType>(elementType, ContentTypeChangeTypes.RefreshOther),
            new EventMessages());

        _elementCacheService
            .Setup(x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(300))));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — selective clear by element type ID (not full clear).
        _elementCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(300))),
            Times.Once);
        _elementCacheService.Verify(
            x => x.ClearConvertedContentCache(),
            Times.Never);

        // Assert — no rebuild for non-structural changes.
        _elementCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);

        // Assert — document cache service is not touched for element type changes.
        _documentCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    [Test]
    public async Task Mixed_Document_And_Element_Type_Changes_Route_To_Correct_Services()
    {
        // Arrange
        var documentType = CreateContentType(100);
        var elementType = CreateElementType(300);
        var notification = new ContentTypeRefreshedNotification(
            [
                new ContentTypeChange<IContentType>(documentType, ContentTypeChangeTypes.RefreshMain),
                new ContentTypeChange<IContentType>(elementType, ContentTypeChangeTypes.RefreshOther),
            ],
            new EventMessages());

        _documentCacheService
            .Setup(x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()));
        _elementCacheService
            .Setup(x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()));

        // Act
        await _handler.HandleAsync(notification, CancellationToken.None);

        // Assert — document structural change triggers document rebuild.
        _documentCacheService.Verify(
            x => x.Rebuild(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(100))),
            Times.Once);
        _documentCacheService.Verify(
            x => x.ClearConvertedContentCache(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);

        // Assert — element non-structural change triggers element converted cache clear.
        _elementCacheService.Verify(
            x => x.ClearConvertedContentCache(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1 && ids.Contains(300))),
            Times.Once);
        _elementCacheService.Verify(
            x => x.Rebuild(It.IsAny<IReadOnlyCollection<int>>()),
            Times.Never);
    }

    private static IContentType CreateContentType(int id)
    {
        var mock = new Mock<IContentType>();
        mock.Setup(x => x.Id).Returns(id);
        mock.Setup(x => x.IsElement).Returns(false);
        return mock.Object;
    }

    private static IContentType CreateElementType(int id)
    {
        var mock = new Mock<IContentType>();
        mock.Setup(x => x.Id).Returns(id);
        mock.Setup(x => x.IsElement).Returns(true);
        return mock.Object;
    }

    private static IMediaType CreateMediaType(int id)
    {
        var mock = new Mock<IMediaType>();
        mock.Setup(x => x.Id).Returns(id);
        return mock.Object;
    }

    /// <summary>
    ///     The refresh notifications are published from inside the content transaction, under the content tree lock,
    ///     so the registered (synchronous) handler must use the synchronous service members.
    /// </summary>
    [Test]
    public void Content_Refresh_Uses_The_Synchronous_Service_Member()
    {
        IContent content = Mock.Of<IContent>();
        _documentCacheService.Setup(x => x.RefreshContent(content));

#pragma warning disable CS0618 // Type or member is obsolete
        _handler.Handle(new ContentRefreshNotification(content, new EventMessages()));
#pragma warning restore CS0618 // Type or member is obsolete

        _documentCacheService.Verify(x => x.RefreshContent(content), Times.Once);
        _documentCacheService.Verify(x => x.RefreshContentAsync(It.IsAny<IContent>()), Times.Never);
    }

    [Test]
    public void Media_Refresh_Uses_The_Synchronous_Service_Member()
    {
        IMedia media = Mock.Of<IMedia>();
        _mediaCacheService.Setup(x => x.RefreshMedia(media));

#pragma warning disable CS0618 // Type or member is obsolete
        _handler.Handle(new MediaRefreshNotification(media, new EventMessages()));
#pragma warning restore CS0618 // Type or member is obsolete

        _mediaCacheService.Verify(x => x.RefreshMedia(media), Times.Once);
        _mediaCacheService.Verify(x => x.RefreshMediaAsync(It.IsAny<IMedia>()), Times.Never);
    }
}
