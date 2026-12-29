using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

/// <summary>
///     Verifies that a service operation returning a result without having persisted anything (because it was cancelled,
///     rejected or had nothing to do) does not roll back the changes made by its caller in an ambient scope.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ServiceScopeCompletionTests : UmbracoIntegrationTestWithContent
{
    private const string MarkerKey = "scope-completion-marker";

    private static readonly Guid _missing = new("6E2E5A9C-4F0B-4B0E-9C39-3D2D6B1F7A10");

    private static Guid SuperUser => Constants.Security.SuperUserKey;

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.AddNotificationHandler<ContentSavingNotification, CancelContentSavingHandler>();

    [TearDown]
    public void ResetHandler() => CancelContentSavingHandler.CancelForKey = null;

    private static IEnumerable<TestCaseData> CancelledOperations()
    {
        yield return Case("SaveAndPublish_Invariant", t => t.ContentService.SaveAndPublish(t.Textpage, []));
        yield return Case("Unpublish", t => t.ContentService.Unpublish(t.Textpage));
        yield return Case("CommitDocumentChanges", t => t.ContentService.CommitDocumentChanges(t.Textpage));
        yield return Case("PublishBranch", t => t.ContentService.PublishBranch(t.Textpage, PublishBranchFilter.ForceRepublish, ["*"]));
    }

    private static IEnumerable<TestCaseData> OperationsWithoutChanges()
    {
        // Reads
        yield return Case("Entity_GetChildren", t => t.Get<IEntityService>().GetChildren(t.Textpage.Key, UmbracoObjectTypes.Document));
        yield return Case("Entity_GetChildren_Missing", t => t.Get<IEntityService>().GetChildren(_missing, UmbracoObjectTypes.Document));
        yield return Case("Entity_GetPagedChildren_Missing", t => t.Get<IEntityService>().GetPagedChildren(_missing, UmbracoObjectTypes.Document, 0, 10, out _));
        yield return Case("Entity_GetPagedChildren_TakeZero", t => t.Get<IEntityService>().GetPagedChildren(t.Textpage.Key, UmbracoObjectTypes.Document, 0, 0, out _));
        yield return Case("Entity_GetPagedTrashedChildren_Missing", t => t.Get<IEntityService>().GetPagedTrashedChildren(_missing, UmbracoObjectTypes.Document, 0, 10, out _));
        yield return Case("User_GetAllNotInGroup", t => t.Get<IUserService>().GetAllNotInGroup(1));
        yield return Case("User_GetPermissions", t => t.Get<IUserService>().GetPermissionsAsync(SuperUser, [t.Textpage.Key]));
        yield return Case("User_GetPermissions_NoNodes", t => t.Get<IUserService>().GetPermissionsAsync(SuperUser, []));

        // Successful, but nothing to do
        yield return Case("ContentEditing_Move_SameParent", t => t.Get<IContentEditingService>().MoveAsync(t.Subpage.Key, t.Textpage.Key, SuperUser));
        yield return Case("DataType_Move_SameParent", async t =>
        {
            IDataType dataType = (await t.DataTypeService.GetAsync(Constants.DataTypes.Guids.TextstringGuid))!;
            await t.DataTypeService.MoveAsync(dataType, null, SuperUser);
        });
        yield return Case("KeyValue_TrySetValue_Mismatch", t => t.Get<IKeyValueService>().TrySetValue("missing", "old", "new"));
        yield return Case("ServerRegistration_Deactivate_Missing", t => t.Get<IServerRegistrationService>().DeactiveServer("missing"));

        // Rejected by validation
        yield return Case("ContentEditing_Move_Missing", t => t.Get<IContentEditingService>().MoveAsync(_missing, null, SuperUser));
        yield return Case("ContentEditing_Copy_Missing", t => t.Get<IContentEditingService>().CopyAsync(_missing, null, false, false, SuperUser));
        yield return Case("ContentEditing_Delete_Missing", t => t.Get<IContentEditingService>().DeleteAsync(_missing, SuperUser));
        yield return Case("ContentPublishing_PublishBranch_Missing", t => t.Get<IContentPublishingService>().PublishBranchAsync(_missing, ["*"], PublishBranchFilter.Default, SuperUser, false));
        yield return Case("ContentBlueprint_Delete_Missing", t => t.Get<IContentBlueprintEditingService>().DeleteAsync(_missing, SuperUser));
        yield return Case("ContentBlueprint_Move_Missing", t => t.Get<IContentBlueprintEditingService>().MoveAsync(_missing, null, SuperUser));
        yield return Case("ContentType_Delete_Missing", t => t.ContentTypeService.DeleteAsync(_missing, SuperUser));
        yield return Case("ContentTypeContainer_Delete_Missing", t => t.Get<IContentTypeContainerService>().DeleteAsync(_missing, SuperUser));
        yield return Case("DataType_Delete_Missing", t => t.DataTypeService.DeleteAsync(_missing, SuperUser));
        yield return Case("Dictionary_Delete_Missing", t => t.Get<IDictionaryItemService>().DeleteAsync(_missing, SuperUser));
        yield return Case("Domain_Update_InvalidLanguage", t => t.Get<IDomainService>().UpdateDomainsAsync(
            t.Textpage.Key,
            new DomainsUpdateModel { Domains = [new DomainModel { DomainName = "example.com", IsoCode = "xx-XX" }] }));
        yield return Case("Language_Delete_Default", t => t.Get<ILanguageService>().DeleteAsync("en-US", SuperUser));
        yield return Case("MemberGroup_Delete_Missing", t => t.Get<IMemberGroupService>().DeleteAsync(_missing));
        yield return Case("Package_Delete_Missing", t => t.Get<IPackagingService>().DeleteCreatedPackageAsync(_missing, SuperUser));
        yield return Case("PublicAccess_AddRule_Missing", t => t.Get<IPublicAccessService>().AddRule(t.Textpage, "type", "value"));
        yield return Case("PublicAccess_RemoveRule_Missing", t => t.Get<IPublicAccessService>().RemoveRule(t.Textpage, "type", "value"));
        yield return Case("PublicAccess_Delete_Missing", t => t.Get<IPublicAccessService>().DeleteAsync(_missing));
        yield return Case("RelationType_Delete_Missing", t => t.Get<IRelationService>().DeleteAsync(_missing, SuperUser));
        yield return Case("Template_Create_MissingMaster", t => t.Get<ITemplateService>().CreateAsync("Child", "child", "@{ Layout = \"missing.cshtml\"; }", SuperUser));
        yield return Case("User_Delete_Self", t => t.Get<IUserService>().DeleteAsync(SuperUser, new HashSet<Guid> { SuperUser }));
        yield return Case("User_Disable_Missing", t => t.Get<IUserService>().DisableAsync(SuperUser, new HashSet<Guid> { _missing }));
        yield return Case("User_Enable_Missing", t => t.Get<IUserService>().EnableAsync(SuperUser, new HashSet<Guid> { _missing }));
        yield return Case("UserData_Delete_Missing", t => t.Get<IUserDataService>().DeleteAsync(_missing));
        yield return Case("Webhook_Delete_Missing", t => t.Get<IWebhookService>().DeleteAsync(_missing));
    }

    [TestCaseSource(nameof(CancelledOperations))]
    public async Task Cancelled_Operation_Does_Not_Roll_Back_Ambient_Scope(Func<ServiceScopeCompletionTests, Task> operation)
    {
        ContentService.Publish(Textpage, ["*"]);
        CancelContentSavingHandler.CancelForKey = Textpage.Key;

        await AssertAmbientScopeIsPersisted(operation);

        Assert.IsTrue(CancelContentSavingHandler.HasCancelled, "The operation was expected to be cancelled.");
    }

    [Test]
    public async Task Cancelled_Variant_SaveAndPublish_Does_Not_Roll_Back_Ambient_Scope()
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("variantPage")
            .WithName("Variant Page")
            .WithContentVariation(ContentVariation.Culture)
            .Build();
        await ContentTypeService.CreateAsync(contentType, SuperUser);

        IContent content = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Variant")
            .Build();
        ContentService.Save(content);
        CancelContentSavingHandler.CancelForKey = content.Key;

        await AssertAmbientScopeIsPersisted(t => Task.FromResult(t.ContentService.SaveAndPublish(content, ["en-US"])));

        Assert.IsTrue(CancelContentSavingHandler.HasCancelled, "The operation was expected to be cancelled.");
    }

    [TestCaseSource(nameof(OperationsWithoutChanges))]
    public Task Operation_Without_Changes_Does_Not_Roll_Back_Ambient_Scope(Func<ServiceScopeCompletionTests, Task> operation)
        => AssertAmbientScopeIsPersisted(operation);

    private async Task AssertAmbientScopeIsPersisted(Func<ServiceScopeCompletionTests, Task> operation)
    {
        IKeyValueService keyValueService = Get<IKeyValueService>();

        await using (ICoreScope scope = Get<ICoreScopeProvider>().CreateCoreScope())
        {
            keyValueService.SetValue(MarkerKey, "persisted");

            await operation(this);

            scope.Complete();
        }

        Assert.AreEqual("persisted", keyValueService.GetValue(MarkerKey));
    }

    private T Get<T>()
        where T : notnull
        => GetRequiredService<T>();

    private static TestCaseData Case(string name, Func<ServiceScopeCompletionTests, Task> operation)
        => new TestCaseData(operation).SetArgDisplayNames(name);

    private static TestCaseData Case(string name, Action<ServiceScopeCompletionTests> operation)
        => Case(name, t =>
        {
            operation(t);
            return Task.CompletedTask;
        });

    private sealed class CancelContentSavingHandler : INotificationHandler<ContentSavingNotification>
    {
        private static Guid? _cancelForKey;

        public static Guid? CancelForKey
        {
            get
            {
                return _cancelForKey;
            }

            set
            {
                _cancelForKey = value;
                HasCancelled = false;
            }
        }

        public static bool HasCancelled { get; private set; }

        public void Handle(ContentSavingNotification notification)
        {
            if (CancelForKey is null || notification.SavedEntities.All(x => x.Key != CancelForKey))
            {
                return;
            }

            notification.Cancel = true;
            HasCancelled = true;
        }
    }
}
