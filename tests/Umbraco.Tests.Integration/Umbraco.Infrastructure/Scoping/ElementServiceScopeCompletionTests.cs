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
///     Verifies that an element operation returning a result without having persisted anything (because it was cancelled
///     or rejected) does not roll back the changes made by its caller in an ambient scope.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ElementServiceScopeCompletionTests : UmbracoIntegrationTest
{
    private const string MarkerKey = "scope-completion-marker";

    private static readonly Guid _missing = new("6E2E5A9C-4F0B-4B0E-9C39-3D2D6B1F7A10");

    private static Guid SuperUser => Constants.Security.SuperUserKey;

    private IElementService ElementService => GetRequiredService<IElementService>();

    private IElementEditingService ElementEditingService => GetRequiredService<IElementEditingService>();

    private IElementContainerService ElementContainerService => GetRequiredService<IElementContainerService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder
        .AddNotificationHandler<ElementSavingNotification, CancelHandler>()
        .AddNotificationHandler<ElementMovingNotification, CancelHandler>()
        .AddNotificationHandler<ElementEmptyingRecycleBinNotification, CancelHandler>()
        .AddNotificationHandler<ElementDeletingNotification, CancelHandler>();

    [SetUp]
    [TearDown]
    public void ResetHandler() => CancelHandler.Reset();

    [Test]
    public async Task Cancelled_SaveAndPublish_Does_Not_Roll_Back_Ambient_Scope()
    {
        IElement element = await CreateElementAsync();

        await AssertCancelledOperationAsync<ElementSavingNotification>(() => Task.FromResult(ElementService.SaveAndPublish(element, [])));
    }

    [Test]
    public async Task Cancelled_Variant_SaveAndPublish_Does_Not_Roll_Back_Ambient_Scope()
    {
        IElement element = await CreateElementAsync(ContentVariation.Culture);

        await AssertCancelledOperationAsync<ElementSavingNotification>(() => Task.FromResult(ElementService.SaveAndPublish(element, ["en-US"])));
    }

    [Test]
    public async Task Cancelled_Unpublish_Does_Not_Roll_Back_Ambient_Scope()
    {
        IElement element = await CreateElementAsync();
        Assert.IsTrue(ElementService.Publish(element, ["*"]).Success);

        await AssertCancelledOperationAsync<ElementSavingNotification>(() => Task.FromResult(ElementService.Unpublish(element)));
    }

    [Test]
    public async Task Cancelled_Move_Does_Not_Roll_Back_Ambient_Scope()
    {
        IElement element = await CreateElementAsync();
        EntityContainer container = await CreateContainerAsync();

        await AssertCancelledOperationAsync<ElementMovingNotification>(() => ElementEditingService.MoveAsync(element.Key, container.Key, SuperUser));
    }

    [Test]
    public async Task Cancelled_Copy_Does_Not_Roll_Back_Ambient_Scope()
    {
        IElement element = await CreateElementAsync();

        await AssertCancelledOperationAsync<ElementSavingNotification>(() => ElementEditingService.CopyAsync(element.Key, null, SuperUser));
    }

    [Test]
    public Task Cancelled_Emptying_Recycle_Bin_Does_Not_Roll_Back_Ambient_Scope()
        => AssertCancelledOperationAsync<ElementEmptyingRecycleBinNotification>(() => ElementContainerService.EmptyRecycleBinAsync(SuperUser));

    [Test]
    public Task Cancelled_Deleting_When_Emptying_Recycle_Bin_Does_Not_Roll_Back_Ambient_Scope()
        => AssertCancelledOperationAsync<ElementDeletingNotification>(() => ElementContainerService.EmptyRecycleBinAsync(SuperUser));

    [Test]
    public async Task Rejected_Element_Move_Does_Not_Roll_Back_Ambient_Scope()
    {
        IElement element = await CreateElementAsync();

        await AssertAmbientScopeIsPersistedAsync(() => ElementEditingService.MoveAsync(_missing, null, SuperUser));
        await AssertAmbientScopeIsPersistedAsync(() => ElementEditingService.MoveAsync(element.Key, _missing, SuperUser));
        await AssertAmbientScopeIsPersistedAsync(() => ElementEditingService.RestoreAsync(element.Key, null, SuperUser));
    }

    [Test]
    public async Task Rejected_Container_Move_Does_Not_Roll_Back_Ambient_Scope()
    {
        EntityContainer container = await CreateContainerAsync();

        await AssertAmbientScopeIsPersistedAsync(() => ElementContainerService.MoveAsync(_missing, null, SuperUser));
        await AssertAmbientScopeIsPersistedAsync(() => ElementContainerService.MoveAsync(container.Key, _missing, SuperUser));
        await AssertAmbientScopeIsPersistedAsync(() => ElementContainerService.RestoreAsync(container.Key, null, SuperUser));
    }

    [Test]
    public Task Reading_Permissions_For_Missing_Element_Does_Not_Roll_Back_Ambient_Scope()
        => AssertAmbientScopeIsPersistedAsync(() => GetRequiredService<IUserService>().GetElementPermissionsAsync(SuperUser, [_missing]));

    [Test]
    public Task Publishing_Missing_Branch_Does_Not_Roll_Back_Ambient_Scope()
        => AssertAmbientScopeIsPersistedAsync(() => GetRequiredService<IContentPublishingService>().PublishBranchAsync(_missing, ["*"], PublishBranchFilter.Default, SuperUser, false));

    [Test]
    public Task Creating_Template_With_Missing_Layout_Does_Not_Roll_Back_Ambient_Scope()
        => AssertAmbientScopeIsPersistedAsync(() => GetRequiredService<ITemplateService>().CreateAsync("Child", "child", "@{ Layout = \"missing.cshtml\"; }", SuperUser));

    private async Task<IElement> CreateElementAsync(ContentVariation variation = ContentVariation.Nothing)
    {
        IContentType elementType = new ContentTypeBuilder()
            .WithAlias("test")
            .WithName("Test")
            .WithIsElement(true)
            .WithAllowedInLibrary(true)
            .WithContentVariation(variation)
            .Build();
        Assert.IsTrue((await ContentTypeService.CreateAsync(elementType, SuperUser)).Success);

        Attempt<ElementCreateResult, ContentEditingOperationStatus> result = await ElementEditingService.CreateAsync(
            new ElementCreateModel
            {
                ContentTypeKey = elementType.Key,
                Variants = [new VariantModel { Name = "Test", Culture = variation is ContentVariation.Culture ? "en-US" : null }],
            },
            SuperUser);
        Assert.IsTrue(result.Success);

        return result.Result.Content!;
    }

    private async Task<EntityContainer> CreateContainerAsync()
        => (await ElementContainerService.CreateAsync(null, "Container", null, SuperUser)).Result!;

    private async Task AssertCancelledOperationAsync<TNotification>(Func<Task> operation)
        where TNotification : ICancelableNotification
    {
        CancelHandler.CancelType = typeof(TNotification);

        await AssertAmbientScopeIsPersistedAsync(operation);

        Assert.IsTrue(CancelHandler.HasCancelled, "The operation was expected to be cancelled.");
    }

    private async Task AssertAmbientScopeIsPersistedAsync(Func<Task> operation)
    {
        IKeyValueService keyValueService = GetRequiredService<IKeyValueService>();
        var value = Guid.NewGuid().ToString();

        await using (ICoreScope scope = GetRequiredService<ICoreScopeProvider>().CreateCoreScope())
        {
            keyValueService.SetValue(MarkerKey, value);

            await operation();

            scope.Complete();
        }

        Assert.AreEqual(value, keyValueService.GetValue(MarkerKey));
    }

    private sealed class CancelHandler :
        INotificationHandler<ElementSavingNotification>,
        INotificationHandler<ElementMovingNotification>,
        INotificationHandler<ElementEmptyingRecycleBinNotification>,
        INotificationHandler<ElementDeletingNotification>
    {
        public static Type? CancelType { get; set; }

        public static bool HasCancelled { get; private set; }

        public static void Reset()
        {
            CancelType = null;
            HasCancelled = false;
        }

        public void Handle(ElementSavingNotification notification) => Cancel(notification);

        public void Handle(ElementMovingNotification notification) => Cancel(notification);

        public void Handle(ElementEmptyingRecycleBinNotification notification) => Cancel(notification);

        public void Handle(ElementDeletingNotification notification) => Cancel(notification);

        private static void Cancel(ICancelableNotification notification)
        {
            if (notification.GetType() == CancelType)
            {
                notification.Cancel = true;
                HasCancelled = true;
            }
        }
    }
}
