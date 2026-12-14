// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.AspNetCore.Identity;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

/// <summary>
///     Proves, one test per rule, the notifications, audit entries and statuses the member service guarantees.
/// </summary>
[TestFixture]
[Category("Slow")]
[UmbracoTest(
    Database = UmbracoTestOptions.Database.NewSchemaPerTest,
    PublishedRepositoryEvents = true,
    WithApplication = true)]
internal sealed class MemberServiceParityTests : UmbracoIntegrationTest
{
    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private IAuditService AuditService => GetRequiredService<IAuditService>();

    private IMemberType _memberType;

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder
        .AddNotificationHandler<MemberSavingNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberSavedNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberDeletingNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberDeletedNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberGroupSavingNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberGroupSavedNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberGroupDeletingNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<MemberGroupDeletedNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<AssignedMemberRolesNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<RemovedMemberRolesNotification, RecordingNotificationHandler>()
        .AddNotificationHandler<ExportedMemberNotification, RecordingNotificationHandler>();

    [SetUp]
    public async Task SetUpMemberType()
    {
        RecordingNotificationHandler.Reset();
        _memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(_memberType, Constants.Security.SuperUserKey);
    }

    [TearDown]
    public void ResetHandler() => RecordingNotificationHandler.Reset();

    [Test]
    public async Task Single_Save_Trims_The_Username_And_The_Email()
    {
        IMember member = MemberBuilder.CreateSimpleMember(_memberType, "Trimmed", "  trimmed@test.com  ", "password", "  trimmed  ");

        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        IMember stored = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(stored, Is.Not.Null);
            Assert.That(stored!.Username, Is.EqualTo("trimmed"));
            Assert.That(stored.Email, Is.EqualTo("trimmed@test.com"));
        });
    }

    [TestCase(PublishNotificationSaveOptions.All, true, true)]
    [TestCase(PublishNotificationSaveOptions.Saving, true, false)]
    [TestCase(PublishNotificationSaveOptions.Saved, false, true)]
    [TestCase(PublishNotificationSaveOptions.None, false, false)]
    public async Task Single_Save_Publishes_Saving_And_Saved_As_The_Options_Say(PublishNotificationSaveOptions options, bool expectSaving, bool expectSaved)
    {
        IMember member = CreateMember("options");

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync(member, options, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(RecordingNotificationHandler.OfType<MemberSavingNotification>(), Has.Count.EqualTo(expectSaving ? 1 : 0));
            Assert.That(RecordingNotificationHandler.OfType<MemberSavedNotification>(), Has.Count.EqualTo(expectSaved ? 1 : 0));
        });
    }

    [TestCase(PublishNotificationSaveOptions.All)]
    [TestCase(PublishNotificationSaveOptions.None)]
    public async Task Single_Save_Writes_One_Save_Audit_Entry_For_The_Member_Whatever_The_Options(PublishNotificationSaveOptions options)
    {
        IMember member = CreateMember("audited");

        await MemberService.SaveAsync(member, options, Constants.Security.SuperUserKey, CancellationToken.None);

        IAuditItem[] entries = await GetAuditEntriesForAsync(member.Id);
        Assert.Multiple(() =>
        {
            Assert.That(entries, Has.Length.EqualTo(1));
            Assert.That(entries.Single().AuditType, Is.EqualTo(AuditType.Save));
        });
    }

    [Test]
    public async Task Single_Save_Puts_The_Previous_Username_Into_The_Saved_Notification_State_When_It_Changes()
    {
        IMember member = CreateMember("before");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        RecordingNotificationHandler.Reset();

        member.Username = "after";
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        MemberSavedNotification saved = RecordingNotificationHandler.OfType<MemberSavedNotification>().Single();
        Assert.That(saved.State.TryGetValue(MemberSavedNotification.PreviousUsernameStateKey, out object? state), Is.True);
        Assert.That(state, Is.InstanceOf<IDictionary<Guid, string>>());
        Assert.That(((IDictionary<Guid, string>)state!)[member.Key], Is.EqualTo("before"));
    }

    [Test]
    public async Task Single_Save_Does_Not_Report_A_Previous_Username_When_Only_The_Case_Changes()
    {
        IMember member = CreateMember("casing");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        RecordingNotificationHandler.Reset();

        member.Username = "CASING";
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        MemberSavedNotification saved = RecordingNotificationHandler.OfType<MemberSavedNotification>().Single();
        Assert.That(saved.State.ContainsKey(MemberSavedNotification.PreviousUsernameStateKey), Is.False);
    }

    [Test]
    public async Task Bulk_Save_Trims_The_Username_And_The_Email_Of_Every_Member()
    {
        IMember first = MemberBuilder.CreateSimpleMember(_memberType, "First", " first@test.com ", "password", " first ");
        IMember second = MemberBuilder.CreateSimpleMember(_memberType, "Second", " second@test.com ", "password", " second ");

        await MemberService.SaveAsync([first, second], Constants.Security.SuperUserKey, CancellationToken.None);

        IMember[] stored = [.. await MemberService.GetByIdsAsync([first.Key, second.Key], CancellationToken.None)];
        Assert.Multiple(() =>
        {
            Assert.That(stored.Select(member => member.Username), Is.EquivalentTo(new[] { "first", "second" }));
            Assert.That(stored.Select(member => member.Email), Is.EquivalentTo(new[] { "first@test.com", "second@test.com" }));
        });
    }

    [Test]
    public async Task Bulk_Save_Publishes_One_Saving_And_One_Saved_Notification_For_The_Whole_Set()
    {
        IMember first = CreateMember("first");
        IMember second = CreateMember("second");

        await MemberService.SaveAsync([first, second], Constants.Security.SuperUserKey, CancellationToken.None);

        MemberSavingNotification[] saving = [.. RecordingNotificationHandler.OfType<MemberSavingNotification>()];
        MemberSavedNotification[] saved = [.. RecordingNotificationHandler.OfType<MemberSavedNotification>()];
        Assert.Multiple(() =>
        {
            Assert.That(saving, Has.Length.EqualTo(1));
            Assert.That(saved, Has.Length.EqualTo(1));
            Assert.That(saving.Single().SavedEntities, Is.EquivalentTo(new[] { first, second }));
            Assert.That(saved.Single().SavedEntities, Is.EquivalentTo(new[] { first, second }));
        });
    }

    [Test]
    public async Task Bulk_Save_Checks_No_Names()
    {
        IMember unnamed = MemberBuilder.CreateSimpleMember(_memberType, string.Empty, "unnamed@test.com", "password", "unnamed");

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync([unnamed], Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(unnamed.HasIdentity, Is.True);
        });
    }

    [Test]
    public async Task Bulk_Save_Writes_One_Save_Multiple_Members_Audit_Entry_Against_The_Root()
    {
        IMember first = CreateMember("first");
        IMember second = CreateMember("second");

        await MemberService.SaveAsync([first, second], Constants.Security.SuperUserKey, CancellationToken.None);

        IAuditItem[] entries = [.. (await AuditService.GetItemsAsync(0, 100)).Items.Where(entry => entry.EntityType == UmbracoObjectTypes.Member.GetName())];
        Assert.Multiple(() =>
        {
            Assert.That(entries, Has.Length.EqualTo(1));
            Assert.That(entries.Single().Id, Is.EqualTo(Constants.System.Root));
            Assert.That(entries.Single().AuditType, Is.EqualTo(AuditType.Save));
            Assert.That(entries.Single().Comment, Is.EqualTo("Save multiple Members"));
        });
    }

    [Test]
    public async Task Login_Properties_Update_Publishes_Saving_And_Saved_Marked_As_Login_Properties_Only_And_Not_Indexable()
    {
        IMember member = await CreateAndSaveMemberAsync("login");
        RecordingNotificationHandler.Reset();

        member.LastLoginDate = DateTime.UtcNow;
        await MemberService.UpdateLoginPropertiesAsync(member, CancellationToken.None);

        MemberSavingNotification saving = RecordingNotificationHandler.OfType<MemberSavingNotification>().Single();
        MemberSavedNotification saved = RecordingNotificationHandler.OfType<MemberSavedNotification>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(saving.State[Constants.Conventions.Member.LoginPropertiesOnlyStateKey], Is.True);
            Assert.That(saving.State[Constants.Conventions.Member.IndexableFieldsChangedStateKey], Is.False);
            Assert.That(saved.State[Constants.Conventions.Member.LoginPropertiesOnlyStateKey], Is.True);
            Assert.That(saved.State[Constants.Conventions.Member.IndexableFieldsChangedStateKey], Is.False);
        });
    }

    [Test]
    public async Task Login_Properties_Update_Writes_No_Audit_Entry()
    {
        IMember member = await CreateAndSaveMemberAsync("login");
        int entriesBefore = (await GetAuditEntriesForAsync(member.Id)).Length;

        member.LastLoginDate = DateTime.UtcNow;
        Attempt<ContentSaveOperationStatus> result = await MemberService.UpdateLoginPropertiesAsync(member, CancellationToken.None);

        var entriesAfter = await GetAuditEntriesForAsync(member.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(entriesAfter, Has.Length.EqualTo(entriesBefore));
        });
    }

    [Test]
    public async Task Delete_Is_Cancelable_And_A_Cancelled_Delete_Leaves_The_Member()
    {
        IMember member = await CreateAndSaveMemberAsync("kept");
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberDeletingNotification;

        Attempt<ContentDeleteOperationStatus> result = await MemberService.DeleteAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentDeleteOperationStatus.CancelledByNotification));
            Assert.That(storedMember, Is.Not.Null);
            Assert.That(RecordingNotificationHandler.OfType<MemberDeletedNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task Delete_Removes_The_Member_And_Publishes_Deleted_With_The_Deleting_Notification_State()
    {
        IMember member = await CreateAndSaveMemberAsync("deleted");
        RecordingNotificationHandler.OnNotification = notification =>
        {
            if (notification is MemberDeletingNotification deleting)
            {
                deleting.State["parity"] = "from deleting";
            }
        };

        Attempt<ContentDeleteOperationStatus> result = await MemberService.DeleteAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        MemberDeletedNotification deleted = RecordingNotificationHandler.OfType<MemberDeletedNotification>().Single();
        var storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(storedMember, Is.Null);
            Assert.That(deleted.DeletedEntities.Single().Key, Is.EqualTo(member.Key));
            Assert.That(deleted.State["parity"], Is.EqualTo("from deleting"));
        });
    }

    [Test]
    public async Task Delete_Writes_A_Delete_Audit_Entry_For_The_Member()
    {
        IMember member = await CreateAndSaveMemberAsync("deleted");

        await MemberService.DeleteAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        IAuditItem[] entries = await GetAuditEntriesForAsync(member.Id);
        Assert.That(entries.Count(entry => entry.AuditType == AuditType.Delete), Is.EqualTo(1));
    }

    [Test]
    public async Task Delete_Of_Type_Publishes_One_Deleting_Notification_For_Every_Member_Then_A_Deleted_Notification_Per_Member()
    {
        IMember first = await CreateAndSaveMemberAsync("first");
        IMember second = await CreateAndSaveMemberAsync("second");
        IMemberType otherType = await CreateMemberTypeAsync("otherType");
        IMember other = await CreateAndSaveMemberAsync("other", otherType);
        RecordingNotificationHandler.Reset();

        Attempt<ContentDeleteOfTypesOperationStatus> result = await MemberService.DeleteOfTypeAsync(_memberType.Key, Constants.Security.SuperUserKey, CancellationToken.None);

        MemberDeletingNotification[] deleting = [.. RecordingNotificationHandler.OfType<MemberDeletingNotification>()];
        MemberDeletedNotification[] deleted = [.. RecordingNotificationHandler.OfType<MemberDeletedNotification>()];
        var storedMember = await MemberService.GetByIdAsync(other.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(deleting, Has.Length.EqualTo(1));
            Assert.That(deleting.Single().DeletedEntities.Select(member => member.Key), Is.EquivalentTo(new[] { first.Key, second.Key }));
            Assert.That(deleted, Has.Length.EqualTo(2));
            Assert.That(deleted.Select(notification => notification.DeletedEntities.Count()), Is.All.EqualTo(1));
            Assert.That(deleted.Select(notification => notification.DeletedEntities.Single().Key), Is.EquivalentTo(new[] { first.Key, second.Key }));
            Assert.That(storedMember, Is.Not.Null);
        });
    }

    [Test]
    public async Task Deleting_A_Member_Type_Is_Cancelled_When_Deleting_Its_Members_Is_Cancelled()
    {
        IMember member = await CreateAndSaveMemberAsync("kept");
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberDeletingNotification;

        ContentTypeOperationStatus result = await MemberTypeService.DeleteAsync(_memberType.Key, Constants.Security.SuperUserKey);

        IMemberType? storedType = await MemberTypeService.GetAsync(_memberType.Key);
        IMember? storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ContentTypeOperationStatus.CancelledByNotification));
            Assert.That(storedType, Is.Not.Null);
            Assert.That(storedMember, Is.Not.Null);
        });
    }

    [Test]
    public async Task Delete_Of_Type_Writes_One_Delete_Audit_Entry_Against_The_Root_For_The_User()
    {
        await CreateAndSaveMemberAsync("first");
        await CreateAndSaveMemberAsync("second");

        await MemberService.DeleteOfTypeAsync(_memberType.Key, Constants.Security.SuperUserKey, CancellationToken.None);

        PagedModel<IAuditItem> deletes = await AuditService.GetItemsAsync(0, 100, auditTypeFilter: [AuditType.Delete]);
        IAuditItem entry = deletes.Items.Single();
        Assert.Multiple(() =>
        {
            Assert.That(entry.Id, Is.EqualTo(Constants.System.Root));
            Assert.That(entry.UserId, Is.EqualTo(Constants.Security.SuperUserId));
            Assert.That(entry.EntityType, Is.EqualTo(UmbracoObjectTypes.Member.GetName()));
        });
    }

    [Test]
    public async Task Adding_A_Role_That_Exists_Is_A_No_Op()
    {
        await MemberService.AddRoleAsync("Existing", CancellationToken.None);
        RecordingNotificationHandler.Reset();

        Attempt<MemberRoleOperationStatus> result = await MemberService.AddRoleAsync("Existing", CancellationToken.None);

        var roles = await MemberService.GetAllRolesAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupSavingNotification>(), Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupSavedNotification>(), Is.Empty);
            Assert.That(roles.Count(), Is.EqualTo(1));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Assign_And_Replace_Create_The_Missing_Roles_With_Group_Notifications_And_Publish_Assigned(bool replace)
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        await MemberService.AddRoleAsync("Existing", CancellationToken.None);
        RecordingNotificationHandler.Reset();

        Attempt<MemberRoleOperationStatus> result = replace
            ? await MemberService.ReplaceRolesAsync([member.Key], ["Existing", "Missing"], CancellationToken.None)
            : await MemberService.AssignRolesAsync([member.Key], ["Existing", "Missing"], CancellationToken.None);

        MemberGroupSavingNotification groupSaving = RecordingNotificationHandler.OfType<MemberGroupSavingNotification>().Single();
        MemberGroupSavedNotification groupSaved = RecordingNotificationHandler.OfType<MemberGroupSavedNotification>().Single();
        AssignedMemberRolesNotification assigned = RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>().Single();
        var roles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(groupSaving.SavedEntities.Select(group => group.Name), Is.EqualTo(new[] { "Missing" }));
            Assert.That(groupSaved.SavedEntities.Select(group => group.Name), Is.EqualTo(new[] { "Missing" }));
            Assert.That(assigned.MemberKeys, Is.EqualTo(new[] { member.Key }));
            Assert.That(assigned.Roles, Is.EquivalentTo(new[] { "Existing", "Missing" }));
            Assert.That(roles, Is.EquivalentTo(new[] { "Existing", "Missing" }));
        });
    }

    [Test]
    public async Task Dissociate_Publishes_Removed_Member_Roles()
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        await MemberService.AssignRolesAsync([member.Key], ["Role"], CancellationToken.None);
        RecordingNotificationHandler.Reset();

        Attempt<MemberRoleOperationStatus> result = await MemberService.DissociateRolesAsync([member.Key], ["Role"], CancellationToken.None);

        RemovedMemberRolesNotification removed = RecordingNotificationHandler.OfType<RemovedMemberRolesNotification>().Single();
        var roles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(removed.MemberKeys, Is.EqualTo(new[] { member.Key }));
            Assert.That(removed.Roles, Is.EqualTo(new[] { "Role" }));
            Assert.That(roles, Is.Empty);
        });
    }

    [Test]
    public async Task Deleting_A_Role_Deletes_The_Group_Through_The_Member_Group_Service_With_Its_Notifications()
    {
        await MemberService.AddRoleAsync("Doomed", CancellationToken.None);
        RecordingNotificationHandler.Reset();

        Attempt<MemberRoleOperationStatus> result = await MemberService.DeleteRoleAsync("Doomed", false, CancellationToken.None);

        var roles = await MemberService.GetAllRolesAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupDeletingNotification>().SelectMany(n => n.DeletedEntities).Select(group => group.Name), Is.EqualTo(new[] { "Doomed" }));
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupDeletedNotification>().SelectMany(n => n.DeletedEntities).Select(group => group.Name), Is.EqualTo(new[] { "Doomed" }));
            Assert.That(roles, Is.Empty);
        });
    }

    [Test]
    public void Check_Data_Integrity_Throws_Invalid_Operation()
        => Assert.ThrowsAsync<InvalidOperationException>(() => MemberService.CheckDataIntegrityAsync(new ContentDataIntegrityReportOptions(), CancellationToken.None));

    [Test]
    public async Task Create_Lower_Cases_And_Trims_The_Email()
    {
        IMember created = await MemberService.CreateAsync("creator", "  Mixed.Case@Example.COM  ", "Creator", _memberType.Alias, CancellationToken.None);
        IMember createdWithType = MemberService.Create("typed", "  Typed@Example.COM ", "Typed", _memberType);

        Assert.Multiple(() =>
        {
            Assert.That(created.Email, Is.EqualTo("mixed.case@example.com"));
            Assert.That(createdWithType.Email, Is.EqualTo("typed@example.com"));
        });
    }

    [Test]
    public void Create_With_An_Unknown_Member_Type_Alias_Throws()
        => Assert.Multiple(() =>
        {
            Assert.ThrowsAsync<ArgumentException>(() => MemberService.CreateAsync("unknown", "unknown@test.com", "Unknown", "noSuchType", CancellationToken.None));
            Assert.ThrowsAsync<ArgumentException>(() => MemberService.CreateAndSaveAsync("unknown", "unknown@test.com", "Unknown", "noSuchType", true, Constants.Security.SuperUserKey, CancellationToken.None));
        });

    [Test]
    public async Task Export_Builds_The_Model_With_Role_Names_And_Properties_And_Publishes_Exported()
    {
        IMember member = CreateMember("exported");
        member.SetValue("title", "Exported title");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        await MemberService.AssignRolesAsync([member.Key], ["Gold"], CancellationToken.None);
        RecordingNotificationHandler.Reset();

        MemberExportModel? model = await ((MemberService)MemberService).ExportMemberAsync(member.Key, CancellationToken.None);

        ExportedMemberNotification exported = RecordingNotificationHandler.OfType<ExportedMemberNotification>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(model, Is.Not.Null);
            Assert.That(model!.Key, Is.EqualTo(member.Key));
            Assert.That(model.Username, Is.EqualTo("exported"));
            Assert.That(model.Groups, Is.EqualTo(new[] { "Gold" }));
            Assert.That(model.Properties.Single(property => property.Alias == "title").Value, Is.EqualTo("Exported title"));
            Assert.That(exported.Exported, Is.SameAs(model));
            Assert.That(exported.Member.Key, Is.EqualTo(member.Key));
        });
    }

    [Test]
    public async Task Export_Of_An_Unknown_Key_Returns_Null_And_Publishes_Nothing()
    {
        MemberExportModel? model = await ((MemberService)MemberService).ExportMemberAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(model, Is.Null);
            Assert.That(RecordingNotificationHandler.OfType<ExportedMemberNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task A_Cancelled_Single_Save_Returns_CancelledByNotification()
    {
        IMember member = CreateMember("cancelled");
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberSavingNotification;

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentSaveOperationStatus.CancelledByNotification));
            Assert.That(storedMember, Is.Null);
        });
    }

    [Test]
    public async Task A_Cancelled_Bulk_Save_Returns_CancelledByNotification()
    {
        IMember member = CreateMember("cancelled");
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberSavingNotification;

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync([member], Constants.Security.SuperUserKey, CancellationToken.None);

        var storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentSaveOperationStatus.CancelledByNotification));
            Assert.That(storedMember, Is.Null);
        });
    }

    [Test]
    public async Task A_Cancelled_Login_Properties_Update_Returns_CancelledByNotification()
    {
        IMember member = await CreateAndSaveMemberAsync("login");
        RecordingNotificationHandler.Reset();
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberSavingNotification;

        member.LastLoginDate = DateTime.UtcNow;
        Attempt<ContentSaveOperationStatus> result = await MemberService.UpdateLoginPropertiesAsync(member, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentSaveOperationStatus.CancelledByNotification));
            Assert.That(RecordingNotificationHandler.OfType<MemberSavedNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task A_Cancelled_Delete_Of_Type_Returns_CancelledByNotification_And_Deletes_Nothing()
    {
        IMember member = await CreateAndSaveMemberAsync("kept");
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberDeletingNotification;

        Attempt<ContentDeleteOfTypesOperationStatus> result = await MemberService.DeleteOfTypeAsync(_memberType.Key, Constants.Security.SuperUserKey, CancellationToken.None);

        var storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentDeleteOfTypesOperationStatus.CancelledByNotification));
            Assert.That(storedMember, Is.Not.Null);
        });
    }

    [Test]
    public async Task A_Save_With_An_Empty_Name_Returns_InvalidName_Before_The_Saving_Notification()
    {
        IMember member = MemberBuilder.CreateSimpleMember(_memberType, string.Empty, "unnamed@test.com", "password", "unnamed");
        RecordingNotificationHandler.OnNotification = notification =>
        {
            if (notification is MemberSavingNotification saving)
            {
                foreach (IMember entity in saving.SavedEntities)
                {
                    entity.Name = "Named by a handler";
                }
            }
        };

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Result, Is.EqualTo(ContentSaveOperationStatus.InvalidName));
            Assert.That(RecordingNotificationHandler.OfType<MemberSavingNotification>(), Is.Empty);
            Assert.That(member.HasIdentity, Is.False);
        });
    }

    [Test]
    public async Task A_Save_With_A_Name_Longer_Than_The_Maximum_Returns_InvalidName_Before_The_Saving_Notification()
    {
        var name = new string('a', Constants.Validation.MaxNameLength + 1);
        IMember member = MemberBuilder.CreateSimpleMember(_memberType, name, "long@test.com", "password", "long");

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Result, Is.EqualTo(ContentSaveOperationStatus.InvalidName));
            Assert.That(RecordingNotificationHandler.OfType<MemberSavingNotification>(), Is.Empty);
            Assert.That(member.HasIdentity, Is.False);
        });
    }

    [Test]
    public async Task A_Cancelled_Role_Creation_Assigns_Nothing_And_Publishes_No_Assigned_Notification()
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        await MemberService.AddRoleAsync("Existing", CancellationToken.None);
        RecordingNotificationHandler.Reset();
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberGroupSavingNotification;

        Attempt<MemberRoleOperationStatus> result = await MemberService.AssignRolesAsync([member.Key], ["Existing", "Missing"], CancellationToken.None);

        var roles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(MemberRoleOperationStatus.CancelledByNotification));
            Assert.That(roles, Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task A_Role_Whose_Creation_Is_Cancelled_Is_Not_Created()
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberGroupSavingNotification;

        await MemberService.AssignRolesAsync([member.Key], ["Missing"], CancellationToken.None);
        Attempt<MemberRoleOperationStatus> addResult = await MemberService.AddRoleAsync("AlsoMissing", CancellationToken.None);

        var roles = await MemberService.GetAllRolesAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(addResult.Result, Is.EqualTo(MemberRoleOperationStatus.CancelledByNotification));
            Assert.That(roles, Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupSavedNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task Assigning_Only_Existing_Roles_Publishes_No_Group_Saving_Or_Saved_Notification()
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        await MemberService.AddRoleAsync("Existing", CancellationToken.None);
        RecordingNotificationHandler.Reset();

        await MemberService.AssignRolesAsync([member.Key], ["Existing"], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupSavingNotification>(), Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupSavedNotification>(), Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>(), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task Role_Notifications_Carry_The_Member_Keys_Also_When_Members_Are_Named_By_Username()
    {
        IMember first = await CreateAndSaveMemberAsync("first");
        IMember second = await CreateAndSaveMemberAsync("second");
        RecordingNotificationHandler.Reset();

        await MemberService.AssignRolesByUsernameAsync(["first", "second"], ["Role"], CancellationToken.None);
        await MemberService.DissociateRolesByUsernameAsync(["first", "second"], ["Role"], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>().Single().MemberKeys, Is.EquivalentTo(new[] { first.Key, second.Key }));
            Assert.That(RecordingNotificationHandler.OfType<RemovedMemberRolesNotification>().Single().MemberKeys, Is.EquivalentTo(new[] { first.Key, second.Key }));
        });
    }

    [Test]
    public async Task Delete_Of_Type_Returns_NotFound_For_An_Unknown_Member_Type()
    {
        Attempt<ContentDeleteOfTypesOperationStatus> result = await MemberService.DeleteOfTypeAsync(Guid.NewGuid(), Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentDeleteOfTypesOperationStatus.NotFound));
            Assert.That(RecordingNotificationHandler.OfType<MemberDeletingNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task Delete_Of_Type_Completes_Its_Scope_On_Every_Path()
    {
        IMemberType emptyType = await CreateMemberTypeAsync("emptyType");
        IMember member = CreateMember("survivor");
        Attempt<ContentDeleteOfTypesOperationStatus> unknown;
        Attempt<ContentDeleteOfTypesOperationStatus> empty;

        using (var scope = ScopeProvider.CreateScope())
        {
            await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
            unknown = await MemberService.DeleteOfTypeAsync(Guid.NewGuid(), Constants.Security.SuperUserKey, CancellationToken.None);
            empty = await MemberService.DeleteOfTypeAsync(emptyType.Key, Constants.Security.SuperUserKey, CancellationToken.None);
            scope.Complete();
        }

        var storedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(unknown.Result, Is.EqualTo(ContentDeleteOfTypesOperationStatus.NotFound));
            Assert.That(empty.Result, Is.EqualTo(ContentDeleteOfTypesOperationStatus.Success));
            Assert.That(storedMember, Is.Not.Null);
        });
    }

    [Test]
    public async Task Role_Calls_Resolve_The_Members_And_Their_Notifications_List_Only_Members_That_Exist()
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        var unknownKey = Guid.NewGuid();
        RecordingNotificationHandler.Reset();

        Attempt<MemberRoleOperationStatus> assignResult = await MemberService.AssignRolesAsync([member.Key, unknownKey], ["Role"], CancellationToken.None);
        Attempt<MemberRoleOperationStatus> dissociateResult = await MemberService.DissociateRolesAsync([unknownKey, member.Key], ["Role"], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(assignResult.Success, Is.True);
            Assert.That(dissociateResult.Success, Is.True);
            Assert.That(RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>().Single().MemberKeys, Is.EqualTo(new[] { member.Key }));
            Assert.That(RecordingNotificationHandler.OfType<RemovedMemberRolesNotification>().Single().MemberKeys, Is.EqualTo(new[] { member.Key }));
        });
    }

    [Test]
    public async Task Role_Calls_For_Members_That_Do_Not_Exist_Publish_No_Role_Notification()
    {
        Attempt<MemberRoleOperationStatus> assignResult = await MemberService.AssignRolesAsync([Guid.NewGuid()], ["Role"], CancellationToken.None);
        Attempt<MemberRoleOperationStatus> assignByUsernameResult = await MemberService.AssignRolesByUsernameAsync(["nobody"], ["Role"], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(assignResult.Success, Is.True);
            Assert.That(assignByUsernameResult.Success, Is.True);
            Assert.That(RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>(), Is.Empty);
        });
    }

    [Test]
    public async Task The_Member_Store_Lists_The_Members_In_A_Role_Not_The_Members_Of_A_Type_With_That_Alias()
    {
        IMemberType typeNamedLikeTheRole = await CreateMemberTypeAsync("editors");
        await CreateAndSaveMemberAsync("ofTheType", typeNamedLikeTheRole);
        IMember inTheRole = await CreateAndSaveMemberAsync("inTheRole");
        await MemberService.AssignRolesAsync([inTheRole.Key], ["editors"], CancellationToken.None);

        IList<MemberIdentityUser> users = await ((IUserRoleStore<MemberIdentityUser>)GetRequiredService<IUserStore<MemberIdentityUser>>()).GetUsersInRoleAsync("editors", CancellationToken.None);

        Assert.That(users.Select(user => user.UserName), Is.EqualTo(new[] { "inTheRole" }));
    }

    [Test]
    public async Task Create_And_Save_Returns_The_Save_Status_And_No_Member_When_The_Save_Is_Rejected()
    {
        Attempt<IMember?, ContentSaveOperationStatus> unnamed = await MemberService.CreateAndSaveAsync("unnamed", "unnamed@test.com", " ", _memberType.Alias, true, Constants.Security.SuperUserKey, CancellationToken.None);
        RecordingNotificationHandler.CancelWhen = notification => notification is MemberSavingNotification;
        Attempt<IMember?, ContentSaveOperationStatus> byAlias = await MemberService.CreateAndSaveAsync("byAlias", "byAlias@test.com", "By Alias", _memberType.Alias, true, Constants.Security.SuperUserKey, CancellationToken.None);
        Attempt<IMember?, ContentSaveOperationStatus> byType = await MemberService.CreateAndSaveAsync("byType", "byType@test.com", "By Type", _memberType, true, Constants.Security.SuperUserKey, CancellationToken.None);

        int count = await MemberService.CountAsync(MemberCountType.All, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(unnamed.Status, Is.EqualTo(ContentSaveOperationStatus.InvalidName));
            Assert.That(byAlias.Status, Is.EqualTo(ContentSaveOperationStatus.CancelledByNotification));
            Assert.That(byType.Status, Is.EqualTo(ContentSaveOperationStatus.CancelledByNotification));
            Assert.That(new[] { unnamed, byAlias, byType }.Select(result => result.Success), Is.All.False);
            Assert.That(new[] { unnamed, byAlias, byType }.Select(result => result.Result), Is.All.Null);
            Assert.That(count, Is.Zero);
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task Role_Operations_That_Create_Roles_Reject_An_Empty_Role_Name_And_Change_Nothing(string? invalidRoleName)
    {
        IMember member = await CreateAndSaveMemberAsync("member");
        RecordingNotificationHandler.Reset();
        string[] roleNames = ["Valid", invalidRoleName!];

        Attempt<MemberRoleOperationStatus>[] results =
        [
            await MemberService.AddRoleAsync(invalidRoleName!, CancellationToken.None),
            await MemberService.AssignRolesAsync([member.Key], roleNames, CancellationToken.None),
            await MemberService.ReplaceRolesAsync([member.Key], roleNames, CancellationToken.None),
            await MemberService.AssignRolesByUsernameAsync(["member"], roleNames, CancellationToken.None),
            await MemberService.ReplaceRolesByUsernameAsync(["member"], roleNames, CancellationToken.None),
        ];

        var allRoles = await MemberService.GetAllRolesAsync(CancellationToken.None);
        var memberRoles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(results.Select(result => result.Result), Is.All.EqualTo(MemberRoleOperationStatus.InvalidRoleName));
            Assert.That(results.Select(result => result.Success), Is.All.False);
            Assert.That(allRoles, Is.Empty);
            Assert.That(memberRoles, Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<MemberGroupSavingNotification>(), Is.Empty);
            Assert.That(RecordingNotificationHandler.OfType<AssignedMemberRolesNotification>(), Is.Empty);
        });
    }

    private IMember CreateMember(string username, IMemberType? memberType = null)
        => MemberBuilder.CreateSimpleMember(memberType ?? _memberType, username, $"{username}@test.com", "password", username);

    private async Task<IMember> CreateAndSaveMemberAsync(string username, IMemberType? memberType = null)
    {
        IMember member = CreateMember(username, memberType);
        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.That(result.Success, Is.True);
        return member;
    }

    private async Task<IMemberType> CreateMemberTypeAsync(string alias)
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType(alias, alias);
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        return memberType;
    }

    private async Task<IAuditItem[]> GetAuditEntriesForAsync(int memberId)
        => [.. (await AuditService.GetItemsByEntityAsync(memberId, 0, 100)).Items];

    internal sealed class RecordingNotificationHandler :
        INotificationHandler<MemberSavingNotification>,
        INotificationHandler<MemberSavedNotification>,
        INotificationHandler<MemberDeletingNotification>,
        INotificationHandler<MemberDeletedNotification>,
        INotificationHandler<MemberGroupSavingNotification>,
        INotificationHandler<MemberGroupSavedNotification>,
        INotificationHandler<MemberGroupDeletingNotification>,
        INotificationHandler<MemberGroupDeletedNotification>,
        INotificationHandler<AssignedMemberRolesNotification>,
        INotificationHandler<RemovedMemberRolesNotification>,
        INotificationHandler<ExportedMemberNotification>
    {
        private static readonly List<INotification> _recorded = [];

        public static Func<INotification, bool>? CancelWhen { get; set; }

        public static Action<INotification>? OnNotification { get; set; }

        public static List<T> OfType<T>()
            where T : INotification
            => [.. _recorded.OfType<T>()];

        public static void Reset()
        {
            _recorded.Clear();
            CancelWhen = null;
            OnNotification = null;
        }

        public void Handle(MemberSavingNotification notification) => Record(notification);

        public void Handle(MemberSavedNotification notification) => Record(notification);

        public void Handle(MemberDeletingNotification notification) => Record(notification);

        public void Handle(MemberDeletedNotification notification) => Record(notification);

        public void Handle(MemberGroupSavingNotification notification) => Record(notification);

        public void Handle(MemberGroupSavedNotification notification) => Record(notification);

        public void Handle(MemberGroupDeletingNotification notification) => Record(notification);

        public void Handle(MemberGroupDeletedNotification notification) => Record(notification);

        public void Handle(AssignedMemberRolesNotification notification) => Record(notification);

        public void Handle(RemovedMemberRolesNotification notification) => Record(notification);

        public void Handle(ExportedMemberNotification notification) => Record(notification);

        private static void Record(INotification notification)
        {
            _recorded.Add(notification);
            OnNotification?.Invoke(notification);
            if (notification is ICancelableNotification cancelable && CancelWhen?.Invoke(notification) is true)
            {
                cancelable.Cancel = true;
            }
        }
    }
}
