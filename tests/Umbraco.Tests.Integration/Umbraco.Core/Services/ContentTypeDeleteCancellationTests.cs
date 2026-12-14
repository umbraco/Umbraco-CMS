using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
///     Proves that deleting a content type stops, and leaves the type and its items in place, when a notification
///     handler cancels deleting the items of that type.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ContentTypeDeleteCancellationTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IElementService ElementService => GetRequiredService<IElementService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder
        .AddNotificationHandler<ContentDeletingNotification, CancellingNotificationHandler>()
        .AddNotificationHandler<ElementDeletingNotification, CancellingNotificationHandler>()
        .AddNotificationHandler<MediaDeletingNotification, CancellingNotificationHandler>();

    [TearDown]
    public void ResetHandler() => CancellingNotificationHandler.Cancel = false;

    [Test]
    public async Task Deleting_A_Document_Type_Is_Cancelled_When_Deleting_Its_Documents_Is_Cancelled()
    {
        IContentType contentType = ContentTypeBuilder.CreateBasicContentType("documentType", "Document type");
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        IContent document = ContentBuilder.CreateBasicContent(contentType);
        await ContentService.SaveAsync(document, Constants.Security.SuperUserKey, null, CancellationToken.None);
        CancellingNotificationHandler.Cancel = true;

        ContentTypeOperationStatus result = await ContentTypeService.DeleteAsync(contentType.Key, Constants.Security.SuperUserKey);

        IContentType? storedType = await ContentTypeService.GetAsync(contentType.Key);
        IContent? storedDocument = await ContentService.GetByIdAsync(document.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ContentTypeOperationStatus.CancelledByNotification));
            Assert.That(storedType, Is.Not.Null);
            Assert.That(storedDocument, Is.Not.Null);
        });
    }

    [Test]
    public async Task Deleting_An_Element_Type_Is_Cancelled_When_Deleting_Its_Elements_Is_Cancelled()
    {
        IContentType elementType = new ContentTypeBuilder()
            .WithAlias("elementType")
            .WithIsElement(true)
            .WithAllowedInLibrary(true)
            .Build();
        elementType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);
        var element = new Element("Element", elementType);
        await ElementService.SaveAsync([element], Constants.Security.SuperUserKey, CancellationToken.None);
        CancellingNotificationHandler.Cancel = true;

        ContentTypeOperationStatus result = await ContentTypeService.DeleteAsync(elementType.Key, Constants.Security.SuperUserKey);

        IContentType? storedType = await ContentTypeService.GetAsync(elementType.Key);
        IElement? storedElement = await ElementService.GetByIdAsync(element.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ContentTypeOperationStatus.CancelledByNotification));
            Assert.That(storedType, Is.Not.Null);
            Assert.That(storedElement, Is.Not.Null);
        });
    }

    [Test]
    public async Task Deleting_A_Media_Type_Is_Cancelled_When_Deleting_Its_Media_Is_Cancelled()
    {
        IMediaType mediaType = MediaTypeBuilder.CreateSimpleMediaType("mediaType", "Media type");
        mediaType.AllowedAsRoot = true;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);
        IMedia media = MediaBuilder.CreateSimpleMedia(mediaType, "Media", Constants.System.Root);
        await MediaService.SaveAsync(media, Constants.Security.SuperUserKey, CancellationToken.None);
        CancellingNotificationHandler.Cancel = true;

        ContentTypeOperationStatus result = await MediaTypeService.DeleteAsync(mediaType.Key, Constants.Security.SuperUserKey);

        IMediaType? storedType = await MediaTypeService.GetAsync(mediaType.Key);
        IMedia? storedMedia = await MediaService.GetByIdAsync(media.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ContentTypeOperationStatus.CancelledByNotification));
            Assert.That(storedType, Is.Not.Null);
            Assert.That(storedMedia, Is.Not.Null);
        });
    }

    internal sealed class CancellingNotificationHandler :
        INotificationHandler<ContentDeletingNotification>,
        INotificationHandler<ElementDeletingNotification>,
        INotificationHandler<MediaDeletingNotification>
    {
        public static bool Cancel { get; set; }

        public void Handle(ContentDeletingNotification notification) => CancelIfAsked(notification);

        public void Handle(ElementDeletingNotification notification) => CancelIfAsked(notification);

        public void Handle(MediaDeletingNotification notification) => CancelIfAsked(notification);

        private static void CancelIfAsked(ICancelableNotification notification)
        {
            if (Cancel)
            {
                notification.Cancel = true;
            }
        }
    }
}
