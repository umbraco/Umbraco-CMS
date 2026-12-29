using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

/// <summary>
///     Verifies that moving a container or a contained item without having persisted anything (because the move was
///     cancelled or rejected) does not roll back the changes made by the caller in an ambient scope.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ContainerServiceScopeCompletionTests : UmbracoIntegrationTest
{
    private const string MarkerKey = "scope-completion-marker";

    private static Guid SuperUser => Constants.Security.SuperUserKey;

    private IDataTypeContainerService ContainerService => GetRequiredService<IDataTypeContainerService>();

    private IElementContainerService ElementContainerService => GetRequiredService<IElementContainerService>();

    private IContentBlueprintEditingService ContentBlueprintEditingService => GetRequiredService<IContentBlueprintEditingService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder
        .AddNotificationHandler<EntityContainerMovingNotification, CancelHandler>()
        .AddNotificationHandler<ContentMovingBlueprintNotification, CancelHandler>()
        .AddNotificationHandler<ElementEmptyingRecycleBinNotification, CancelHandler>()
        .AddNotificationHandler<ElementDeletingNotification, CancelHandler>();

    [SetUp]
    [TearDown]
    public void ResetHandler()
    {
        CancelHandler.Enabled = false;
        CancelHandler.CancelDeletingOnly = false;
    }

    [Test]
    public async Task Cancelled_Container_Move_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        EntityContainer target = await CreateContainerAsync("Target");
        CancelHandler.Enabled = true;

        await AssertMoveAsync(container.Key, target.Key, EntityContainerOperationStatus.CancelledByNotification);
    }

    [Test]
    public Task Moving_Missing_Container_Does_Not_Roll_Back_Ambient_Scope()
        => AssertMoveAsync(Guid.NewGuid(), null, EntityContainerOperationStatus.NotFound);

    [Test]
    public async Task Moving_Container_To_Missing_Parent_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateContainerAsync("Container");

        await AssertMoveAsync(container.Key, Guid.NewGuid(), EntityContainerOperationStatus.ParentNotFound);
    }

    [Test]
    public async Task Moving_Container_To_Itself_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateContainerAsync("Container");

        await AssertMoveAsync(container.Key, container.Key, EntityContainerOperationStatus.InvalidParent);
    }

    [Test]
    public async Task Moving_Container_To_Parent_With_Same_Name_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateContainerAsync("Container");
        EntityContainer target = await CreateContainerAsync("Target");
        await CreateContainerAsync("Container", target.Key);

        await AssertMoveAsync(container.Key, target.Key, EntityContainerOperationStatus.DuplicateName);
    }

    [Test]
    public async Task Restoring_Container_That_Is_Not_Trashed_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateElementContainerAsync("Container");

        await AssertAmbientScopeIsPersistedAsync(async () =>
        {
            Attempt<EntityContainerOperationStatus> result = await ElementContainerService.RestoreAsync(container.Key, null, SuperUser);
            Assert.AreEqual(EntityContainerOperationStatus.NotInTrash, result.Result);
        });
    }

    [Test]
    public async Task Moving_Container_To_Trashed_Parent_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateElementContainerAsync("Container");
        EntityContainer target = await CreateElementContainerAsync("Target");
        Assert.IsTrue((await ElementContainerService.MoveToRecycleBinAsync(target.Key, SuperUser)).Success);

        await AssertAmbientScopeIsPersistedAsync(async () =>
        {
            Attempt<EntityContainerOperationStatus> result = await ElementContainerService.MoveAsync(container.Key, target.Key, SuperUser);
            Assert.AreEqual(EntityContainerOperationStatus.InTrash, result.Result);
        });
    }

    [Test]
    public async Task Cancelled_Blueprint_Move_Does_Not_Roll_Back_Ambient_Scope()
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("page")
            .WithName("Page")
            .Build();
        Assert.IsTrue((await GetRequiredService<IContentTypeService>().CreateAsync(contentType, SuperUser)).Success);

        Attempt<ContentCreateResult, ContentEditingOperationStatus> blueprint = await ContentBlueprintEditingService.CreateAsync(
            new ContentBlueprintCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants = [new VariantModel { Name = "Blueprint" }],
            },
            SuperUser);
        Assert.IsTrue(blueprint.Success);

        EntityContainer target = (await GetRequiredService<IContentBlueprintContainerService>().CreateAsync(null, "Target", null, SuperUser)).Result!;
        CancelHandler.Enabled = true;

        await AssertAmbientScopeIsPersistedAsync(async () =>
        {
            Attempt<ContentEditingOperationStatus> result = await ContentBlueprintEditingService.MoveAsync(blueprint.Result.Content!.Key, target.Key, SuperUser);
            Assert.AreEqual(ContentEditingOperationStatus.CancelledByNotification, result.Result);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Cancelled_Emptying_Of_Recycle_Bin_Does_Not_Roll_Back_Ambient_Scope(bool cancelDeletingOnly)
    {
        CancelHandler.Enabled = true;
        CancelHandler.CancelDeletingOnly = cancelDeletingOnly;

        await AssertAmbientScopeIsPersistedAsync(async () =>
        {
            Attempt<EntityContainerOperationStatus> result = await ElementContainerService.EmptyRecycleBinAsync(SuperUser);
            Assert.AreEqual(EntityContainerOperationStatus.CancelledByNotification, result.Result);
        });
    }

    private async Task<EntityContainer> CreateElementContainerAsync(string name)
        => (await ElementContainerService.CreateAsync(null, name, null, SuperUser)).Result!;

    private async Task<EntityContainer> CreateContainerAsync(string name, Guid? parentKey = null)
        => (await ContainerService.CreateAsync(null, name, parentKey, SuperUser)).Result!;

    private Task AssertMoveAsync(Guid key, Guid? parentKey, EntityContainerOperationStatus expectedStatus)
        => AssertAmbientScopeIsPersistedAsync(async () =>
        {
            Attempt<EntityContainerOperationStatus> result = await ContainerService.MoveAsync(key, parentKey, SuperUser);
            Assert.AreEqual(expectedStatus, result.Result);
        });

    private async Task AssertAmbientScopeIsPersistedAsync(Func<Task> operation)
    {
        IKeyValueService keyValueService = GetRequiredService<IKeyValueService>();

        await using (ICoreScope scope = GetRequiredService<ICoreScopeProvider>().CreateCoreScope())
        {
            keyValueService.SetValue(MarkerKey, "persisted");

            await operation();

            scope.Complete();
        }

        Assert.AreEqual("persisted", keyValueService.GetValue(MarkerKey));
    }

    private sealed class CancelHandler :
        INotificationHandler<EntityContainerMovingNotification>,
        INotificationHandler<ContentMovingBlueprintNotification>,
        INotificationHandler<ElementEmptyingRecycleBinNotification>,
        INotificationHandler<ElementDeletingNotification>
    {
        public static bool Enabled { get; set; }

        public static bool CancelDeletingOnly { get; set; }

        public void Handle(EntityContainerMovingNotification notification) => notification.Cancel = Enabled;

        public void Handle(ContentMovingBlueprintNotification notification) => notification.Cancel = Enabled;

        public void Handle(ElementEmptyingRecycleBinNotification notification) => notification.Cancel = Enabled && CancelDeletingOnly is false;

        public void Handle(ElementDeletingNotification notification) => notification.Cancel = Enabled;
    }
}
