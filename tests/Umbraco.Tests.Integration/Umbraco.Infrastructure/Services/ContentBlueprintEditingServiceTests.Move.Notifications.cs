using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

public partial class ContentBlueprintEditingServiceTests
{
    [SetUp]
    public void ResetBlueprintMoveNotificationHandler()
    {
        BlueprintMoveNotificationHandler.Moving = null;
        BlueprintMoveNotificationHandler.Moved = null;
    }

    [Test]
    public async Task Blueprint_Move_Events_Are_Fired()
    {
        var containerKey = Guid.NewGuid();
        EntityContainer container = (await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey)).Result!;

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, null), Constants.Security.SuperUserKey);

        IContent? blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        var originalPath = blueprint.Path;

        MoveEventInfo<IContent>? movingInfo = null;
        MoveEventInfo<IContent>? movedInfo = null;
        BlueprintMoveNotificationHandler.Moving = notification => movingInfo = notification.MoveInfoCollection.Single();
        BlueprintMoveNotificationHandler.Moved = notification => movedInfo = notification.MoveInfoCollection.Single();

        Attempt<ContentEditingOperationStatus> result = await ContentBlueprintEditingService.MoveAsync(blueprintKey, containerKey, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(movingInfo, Is.Not.Null);
            Assert.That(movedInfo, Is.Not.Null);
            Assert.That(movingInfo!.Entity.Key, Is.EqualTo(blueprintKey));
            Assert.That(movingInfo.OriginalPath, Is.EqualTo(originalPath), "The moving notification should carry the path from before the move.");
            Assert.That(movingInfo.NewParentKey, Is.EqualTo(containerKey));
            Assert.That(movedInfo!.Entity.Key, Is.EqualTo(blueprintKey));
            Assert.That(movedInfo.OriginalPath, Is.EqualTo(originalPath));
        });

        // the blueprint really did move
        IContent? moved = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(moved, Is.Not.Null);
        Assert.That(moved.ParentId, Is.EqualTo(container.Id));
    }

    [Test]
    public async Task Blueprint_Moving_Event_Can_Be_Cancelled()
    {
        var containerKey = Guid.NewGuid();
        await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey);

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, null), Constants.Security.SuperUserKey);

        IContent? blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        var originalParentId = blueprint.ParentId;
        var originalPath = blueprint.Path;

        var movedWasFired = false;
        BlueprintMoveNotificationHandler.Moving = notification => notification.Cancel = true;
        BlueprintMoveNotificationHandler.Moved = _ => movedWasFired = true;

        Attempt<ContentEditingOperationStatus> result = await ContentBlueprintEditingService.MoveAsync(blueprintKey, containerKey, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentEditingOperationStatus.CancelledByNotification));
            Assert.That(movedWasFired, Is.False, "The moved notification should not be published for a cancelled move.");
        });

        // the cancelled move must not have been persisted
        IContent? notMoved = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(notMoved, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(notMoved.ParentId, Is.EqualTo(originalParentId));
            Assert.That(notMoved.Path, Is.EqualTo(originalPath));
        });

        Assert.That(GetBlueprintChildren(containerKey), Is.Empty);
    }

    [Test]
    public async Task Moving_Blueprint_To_Its_Current_Parent_Does_Not_Fire_Events()
    {
        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, null), Constants.Security.SuperUserKey);

        var movingWasFired = false;
        var movedWasFired = false;
        BlueprintMoveNotificationHandler.Moving = _ => movingWasFired = true;
        BlueprintMoveNotificationHandler.Moved = _ => movedWasFired = true;

        // the blueprint is already at the root
        Attempt<ContentEditingOperationStatus> result = await ContentBlueprintEditingService.MoveAsync(blueprintKey, null, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(movingWasFired, Is.False);
            Assert.That(movedWasFired, Is.False);
        });
    }

    private sealed class BlueprintMoveNotificationHandler :
        INotificationHandler<ContentMovingBlueprintNotification>,
        INotificationHandler<ContentMovedBlueprintNotification>
    {
        public static Action<ContentMovingBlueprintNotification>? Moving { get; set; }

        public static Action<ContentMovedBlueprintNotification>? Moved { get; set; }

        public void Handle(ContentMovingBlueprintNotification notification) => Moving?.Invoke(notification);

        public void Handle(ContentMovedBlueprintNotification notification) => Moved?.Invoke(notification);
    }
}
