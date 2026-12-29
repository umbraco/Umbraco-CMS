using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Services;
using Umbraco.Cms.Api.Management.Services.OperationStatus;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

/// <summary>
///     Verifies that a service operation failing after (some of) its changes have been written does not persist those
///     changes, and that rejected parts of an operation are not reported as successful.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ServiceScopeRollbackTests : UmbracoIntegrationTestWithContent
{
    private static Guid SuperUser => Constants.Security.SuperUserKey;

    private IUserService UserService => GetRequiredService<IUserService>();

    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private IPackageDataInstallation PackageDataInstallation => GetRequiredService<IPackageDataInstallation>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.AddNotificationHandler<ContentSavingNotification, CancelContentSavingHandler>();

    [SetUp]
    public void SetUpTemplateFiles() => DeleteAllTemplateViewFiles();

    [TearDown]
    public void TearDownState()
    {
        CancelContentSavingHandler.CancelForKey = null;
        DeleteAllTemplateViewFiles();
    }

    [Test]
    public async Task Rejected_Initial_Password_Does_Not_Change_User()
    {
        IUser user = await CreateUserAsync("disabled");
        Assert.AreEqual(UserOperationStatus.Success, await UserService.DisableAsync(SuperUser, new HashSet<Guid> { user.Key }));
        user = (await UserService.GetAsync(user.Key))!;
        Attempt<string, UserOperationStatus> token = await GetRequiredService<ICoreBackOfficeUserManager>().GenerateEmailConfirmationTokenAsync(user);
        Assert.IsTrue(token.Success);

        Attempt<PasswordChangedModel, UserOperationStatus> result = await UserService.CreateInitialPasswordAsync(user.Key, token.Result.ToUrlBase64(), "A-valid-password-1");

        Assert.AreEqual(UserOperationStatus.SelfOldPasswordRequired, result.Status);
        Assert.IsFalse((await UserService.GetAsync(user.Key))!.IsApproved);
    }

    [Test]
    public async Task Rejected_User_Deletion_Does_Not_Delete_Other_Users()
    {
        IUser deletable = await CreateUserAsync("deletable");
        IUser loggedIn = await CreateUserAsync("loggedin");
        loggedIn.LastLoginDate = DateTime.UtcNow;
        UserService.Save(loggedIn);

        UserOperationStatus status = await UserService.DeleteAsync(SuperUser, new HashSet<Guid> { deletable.Key, loggedIn.Key });

        Assert.AreEqual(UserOperationStatus.CannotDeleteUserWithLoginHistory, status);
        Assert.IsNotNull(await UserService.GetAsync(deletable.Key));
        Assert.IsNotNull(await UserService.GetAsync(loggedIn.Key));
    }

    [Test]
    public async Task Failed_Branch_Root_Publish_Does_Not_Persist_Root()
    {
        IUser otherUser = await CreateUserAsync("publisher");
        IContent content = ContentService.GetById(Subpage.Key)!;
        Assert.AreNotEqual(otherUser.Id, content.WriterId);
        var writerId = content.WriterId;

        PublishResult[] results = ContentService.PublishBranch(content, PublishBranchFilter.ForceRepublish, ["*"], otherUser.Id).ToArray();

        Assert.AreEqual(PublishResultType.FailedPublishPathNotPublished, results.Single().Result);
        Assert.AreEqual(writerId, ContentService.GetById(Subpage.Key)!.WriterId);
    }

    [Test]
    public void Cancelled_Scheduled_Unpublish_Keeps_Schedule_And_Does_Not_Affect_Other_Content()
    {
        DateTime expireDate = DateTime.UtcNow.AddSeconds(5);
        DateTime runDate = expireDate.AddMinutes(1);
        IContent[] scheduled = [Textpage, Subpage2];
        foreach (IContent content in scheduled)
        {
            Assert.IsTrue(ContentService.Publish(content, ["*"]).Success);
            ContentService.PersistContentSchedule(content, ContentScheduleCollection.CreateWithEntry(null, expireDate));
        }

        CancelContentSavingHandler.CancelForKey = Textpage.Key;
        ContentService.PerformScheduledPublish(runDate);

        Assert.IsTrue(ContentService.GetById(Textpage.Key)!.Published);
        Assert.IsFalse(ContentService.GetById(Subpage2.Key)!.Published);
        Assert.AreEqual(1, ContentService.GetContentScheduleByContentId(Textpage.Id).GetSchedule(ContentScheduleAction.Expire).Count());
        Assert.IsEmpty(ContentService.GetContentScheduleByContentId(Subpage2.Id).FullSchedule);

        CancelContentSavingHandler.CancelForKey = null;
        ContentService.PerformScheduledPublish(runDate);

        Assert.IsFalse(ContentService.GetById(Textpage.Key)!.Published);
        Assert.IsEmpty(ContentService.GetContentScheduleByContentId(Textpage.Id).FullSchedule);
    }

    [Test]
    public async Task Rejected_Descendant_Template_Fails_And_Rolls_Back_Reassigning_Master()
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

    [Test]
    public async Task Rejected_Dictionary_Item_Is_Skipped_With_Its_Descendants_When_Importing()
    {
        await DictionaryItemService.CreateAsync(new DictionaryItem("Existing"), SuperUser);
        Guid parentKey = Guid.NewGuid(), rejectedKey = Guid.NewGuid(), descendantKey = Guid.NewGuid();
        var xml = new XElement(
            "DictionaryItem",
            new XAttribute("Key", parentKey),
            new XAttribute("Name", "Parent"),
            new XElement(
                "DictionaryItem",
                new XAttribute("Key", rejectedKey),
                new XAttribute("Name", "Existing"),
                new XElement("DictionaryItem", new XAttribute("Key", descendantKey), new XAttribute("Name", "Descendant"))));

        IDictionaryItem[] imported = PackageDataInstallation.ImportDictionaryItem(xml, Constants.Security.SuperUserId, null).ToArray();

        CollectionAssert.AreEqual(new[] { parentKey }, imported.Select(x => x.Key));
        Assert.IsNotNull(await DictionaryItemService.GetAsync(parentKey));
        Assert.IsNull(await DictionaryItemService.GetAsync(rejectedKey));
        Assert.IsNull(await DictionaryItemService.GetAsync(descendantKey));
    }

    [Test]
    public async Task Rejected_Dictionary_Import_Fails_And_Keeps_Uploaded_File()
    {
        await DictionaryItemService.CreateAsync(new DictionaryItem("Existing"), SuperUser);
        ITemporaryFileRepository temporaryFileRepository = GetRequiredService<ITemporaryFileRepository>();
        var fileKey = Guid.NewGuid();
        var udt = $"<DictionaryItem Key=\"{Guid.NewGuid()}\" Name=\"Existing\" />";
        await temporaryFileRepository.SaveAsync(new TemporaryFileModel
        {
            Key = fileKey,
            FileName = "import.udt",
            OpenReadStream = () => new MemoryStream(Encoding.UTF8.GetBytes(udt)),
            AvailableUntil = DateTime.Now.AddDays(1),
        });

        Attempt<IDictionaryItem?, DictionaryImportOperationStatus> result = await ActivatorUtilities
            .CreateInstance<DictionaryItemImportService>(Services)
            .ImportDictionaryItemFromUdtFileAsync(fileKey, null, SuperUser);

        Assert.AreEqual(DictionaryImportOperationStatus.InvalidFileContent, result.Status);
        Assert.IsNotNull(await temporaryFileRepository.GetAsync(fileKey));
    }

    private async Task<IUser> CreateUserAsync(string name)
    {
        IUserGroup group = (await GetRequiredService<IUserGroupService>().GetAsync(Constants.Security.EditorGroupKey))!;
        Attempt<UserCreationResult, UserOperationStatus> result = await UserService.CreateAsync(
            SuperUser,
            new UserCreateModel
            {
                Email = $"{name}@example.com",
                UserName = $"{name}@example.com",
                Name = name,
                UserGroupKeys = new HashSet<Guid> { group.Key },
            },
            true);
        Assert.IsTrue(result.Success);

        return result.Result.CreatedUser!;
    }

    private async Task<ITemplate> CreateTemplateAsync(string name, string content)
    {
        Attempt<ITemplate, TemplateOperationStatus> result = await TemplateService.CreateAsync(name, name.ToLowerInvariant(), content, SuperUser);
        Assert.IsTrue(result.Success);

        return result.Result;
    }

    private sealed class CancelContentSavingHandler : INotificationHandler<ContentSavingNotification>
    {
        public static Guid? CancelForKey { get; set; }

        public void Handle(ContentSavingNotification notification)
        {
            if (notification.SavedEntities.Any(x => x.Key == CancelForKey))
            {
                notification.Cancel = true;
            }
        }
    }
}
