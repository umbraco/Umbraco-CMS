using System.Text;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

/// <summary>
///     Verifies that an element or template operation failing after (some of) its changes have been written does not
///     persist those changes.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ElementServiceScopeRollbackTests : UmbracoIntegrationTest
{
    private static Guid SuperUser => Constants.Security.SuperUserKey;

    private IElementService ElementService => GetRequiredService<IElementService>();

    private IElementEditingService ElementEditingService => GetRequiredService<IElementEditingService>();

    private IElementContainerService ElementContainerService => GetRequiredService<IElementContainerService>();

    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.AddNotificationHandler<ElementSavingNotification, CancelElementSavingHandler>();

    [SetUp]
    [TearDown]
    public void ResetState()
    {
        CancelElementSavingHandler.ShouldCancel = null;
        DeleteAllTemplateViewFiles();
    }

    [Test]
    public async Task Failed_Container_Restore_Does_Not_Persist_Partial_Move()
    {
        EntityContainer container = (await ElementContainerService.CreateAsync(null, "Container", null, SuperUser)).Result!;
        Guid elementTypeKey = await CreateElementTypeAsync();
        Guid[] elementKeys =
        [
            (await CreatePublishedElementAsync(elementTypeKey, "First", container.Key)).Key,
            (await CreatePublishedElementAsync(elementTypeKey, "Second", container.Key)).Key,
        ];
        Assert.IsTrue((await ElementContainerService.MoveToRecycleBinAsync(container.Key, SuperUser)).Success);

        var savingCount = 0;
        CancelElementSavingHandler.ShouldCancel = _ => ++savingCount == 2;
        Attempt<EntityContainerOperationStatus> result = await ElementContainerService.RestoreAsync(container.Key, null, SuperUser);

        Assert.AreEqual(2, savingCount);
        Assert.AreEqual(EntityContainerOperationStatus.Unknown, result.Result);
        Assert.IsTrue((await ElementContainerService.GetAsync(container.Key))!.Trashed);
        foreach (Guid elementKey in elementKeys)
        {
            IElement element = (await ElementEditingService.GetAsync(elementKey))!;
            Assert.IsTrue(element.Trashed);
            Assert.IsTrue(element.Published);
        }
    }

    [Test]
    public async Task Cancelled_Scheduled_Unpublish_Keeps_Schedule_And_Does_Not_Affect_Other_Elements()
    {
        DateTime expireDate = DateTime.UtcNow.AddSeconds(5);
        DateTime runDate = expireDate.AddMinutes(1);
        Guid elementTypeKey = await CreateElementTypeAsync();
        IElement cancelled = await CreatePublishedElementAsync(elementTypeKey, "Cancelled", null);
        IElement other = await CreatePublishedElementAsync(elementTypeKey, "Other", null);
        ElementService.PersistContentSchedule(cancelled, ContentScheduleCollection.CreateWithEntry(null, expireDate));
        ElementService.PersistContentSchedule(other, ContentScheduleCollection.CreateWithEntry(null, expireDate));

        CancelElementSavingHandler.ShouldCancel = element => element.Key == cancelled.Key;
        ElementService.PerformScheduledPublish(runDate);

        Assert.IsTrue((await ElementEditingService.GetAsync(cancelled.Key))!.Published);
        Assert.IsFalse((await ElementEditingService.GetAsync(other.Key))!.Published);
        Assert.AreEqual(1, ElementService.GetContentScheduleByContentId(cancelled.Id).GetSchedule(ContentScheduleAction.Expire).Count());
        Assert.IsEmpty(ElementService.GetContentScheduleByContentId(other.Id).FullSchedule);

        CancelElementSavingHandler.ShouldCancel = null;
        ElementService.PerformScheduledPublish(runDate);

        Assert.IsFalse((await ElementEditingService.GetAsync(cancelled.Key))!.Published);
        Assert.IsEmpty(ElementService.GetContentScheduleByContentId(cancelled.Id).FullSchedule);
    }

    [Test]
    public async Task Rejected_Descendant_Template_Fails_And_Rolls_Back_Reassigning_Layout()
    {
        await CreateTemplateAsync("First", "test");
        await CreateTemplateAsync("Second", "test");
        ITemplate child = await CreateTemplateAsync("Child", "Layout = \"First.cshtml\";");
        ITemplate valid = await CreateTemplateAsync("Valid", "Layout = \"Child.cshtml\";");
        ITemplate invalid = await CreateTemplateAsync("Invalid", "Layout = \"Child.cshtml\";");
        await using (var stream = new MemoryStream(Encoding.UTF8.GetBytes("Layout = \"Missing.cshtml\";")))
        {
            await TemplateService.SetFileContentAsync("invalid.cshtml", stream);
        }

        ITemplate update = (await TemplateService.GetAsync(child.Key))!;
        update.Content = "Layout = \"Second.cshtml\";";
        Attempt<ITemplate, TemplateOperationStatus> result = await TemplateService.UpdateAsync(update, SuperUser);

        Assert.IsFalse(result.Success);
        foreach (ITemplate template in new[] { child, valid, invalid })
        {
            Assert.AreEqual(template.Path, (await TemplateService.GetAsync(template.Key))!.Path);
        }
    }

    private async Task<Guid> CreateElementTypeAsync()
    {
        IContentType elementType = new ContentTypeBuilder()
            .WithAlias("test")
            .WithName("Test")
            .WithIsElement(true)
            .WithAllowedInLibrary(true)
            .Build();
        Assert.IsTrue((await GetRequiredService<IContentTypeService>().CreateAsync(elementType, SuperUser)).Success);

        return elementType.Key;
    }

    private async Task<IElement> CreatePublishedElementAsync(Guid elementTypeKey, string name, Guid? parentKey)
    {
        Attempt<ElementCreateResult, ContentEditingOperationStatus> result = await ElementEditingService.CreateAsync(
            new ElementCreateModel
            {
                ContentTypeKey = elementTypeKey,
                ParentKey = parentKey,
                Variants = [new VariantModel { Name = name }],
            },
            SuperUser);
        Assert.IsTrue(result.Success);
        IElement element = result.Result.Content!;
        Assert.IsTrue(ElementService.Publish(element, ["*"]).Success);

        return element;
    }

    private async Task<ITemplate> CreateTemplateAsync(string name, string content)
    {
        Attempt<ITemplate, TemplateOperationStatus> result = await TemplateService.CreateAsync(name, name.ToLowerInvariant(), content, SuperUser);
        Assert.IsTrue(result.Success);

        return result.Result;
    }

    private sealed class CancelElementSavingHandler : INotificationHandler<ElementSavingNotification>
    {
        public static Func<IElement, bool>? ShouldCancel { get; set; }

        public void Handle(ElementSavingNotification notification)
        {
            if (ShouldCancel is not null && notification.SavedEntities.Any(ShouldCancel))
            {
                notification.Cancel = true;
            }
        }
    }
}
