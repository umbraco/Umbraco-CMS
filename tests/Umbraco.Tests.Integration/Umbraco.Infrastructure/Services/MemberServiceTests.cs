// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.HybridCache.Factories;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[Category("Slow")]
[UmbracoTest(
    Database = UmbracoTestOptions.Database.NewSchemaPerTest,
    PublishedRepositoryEvents = true,
    WithApplication = true)]
internal sealed class MemberServiceTests : UmbracoIntegrationTest
{
    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private IPublishedContentFactory PublishedContentFactory => GetRequiredService<IPublishedContentFactory>();

    [Test]
    public async Task Can_Update_Member_Property_Values()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member =
            MemberBuilder.CreateSimpleMember(memberType, "hello", "helloworld@test123.com", "hello", "hello");
        member.SetValue("title", "title of mine");
        member.SetValue("bodyText", "hello world");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // re-get
        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        member.SetValue("title", "another title of mine"); // Change a value
        member.SetValue("bodyText", null); // Clear a value
        member.SetValue("author", "new author"); // Add a value
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // re-get
        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.AreEqual("another title of mine", member.GetValue("title"));
        Assert.IsNull(member.GetValue("bodyText"));
        Assert.AreEqual("new author", member.GetValue("author"));
    }

    [Test]
    public async Task Can_Get_By_Username()
    {
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true);
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var member2 = await MemberService.GetByUsernameAsync(member.Username, CancellationToken.None);

        Assert.IsNotNull(member2);
        Assert.AreEqual(member.Email, member2.Email);
    }

    [Test]
    public async Task Can_Set_Last_Login_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true)
        {
            LastLoginDate = now,
            UpdateDate = now
        };
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var newDate = now.AddDays(10);
        member.LastLoginDate = newDate;
        member.UpdateDate = newDate;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // re-get
        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.That(member.LastLoginDate, Is.EqualTo(newDate).Within(1).Seconds);
        Assert.That(member.UpdateDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    // These might seem like some somewhat pointless tests, but there's some funky things going on in MemberRepository when saving.
    [Test]
    public async Task Can_Set_Failed_Password_Attempts()
    {
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true)
        {
            FailedPasswordAttempts = 1
        };
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member.FailedPasswordAttempts = 2;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.AreEqual(2, member.FailedPasswordAttempts);
    }

    [Test]
    public async Task Can_Set_Is_Approved()
    {
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true);
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member.IsApproved = false;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.IsFalse(member.IsApproved);
    }

    [Test]
    public async Task Can_Set_Is_Locked_Out()
    {
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member =
            new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true) { IsLockedOut = false };
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member.IsLockedOut = true;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.IsTrue(member.IsLockedOut);
    }

    [Test]
    public async Task Can_Set_Last_Lockout_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member =
            new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true) { LastLockoutDate = now };
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var newDate = now.AddDays(10);
        member.LastLockoutDate = newDate;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // re-get
        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.That(member.LastLockoutDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    [Test]
    public async Task Can_set_Last_Login_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member =
            new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true) { LastLoginDate = now };
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var newDate = now.AddDays(10);
        member.LastLoginDate = newDate;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // re-get
        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.That(member.LastLoginDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    [Test]
    public async Task Can_Set_Last_Password_Change_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true)
        {
            LastPasswordChangeDate = now
        };
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var newDate = now.AddDays(10);
        member.LastPasswordChangeDate = newDate;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // re-get
        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.That(member.LastPasswordChangeDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    [Test]
    public async Task Can_Create_Member_With_Properties()
    {
        var memberType = await MemberTypeService.GetAsync("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true);
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        member = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.AreEqual("xemail", member.Email);

        var pmember = PublishedContentFactory.ToPublishedMember(member);

        // contains the umbracoMember... properties created when installing, on the member type
        // contains the other properties, that PublishedContentType adds (BuiltinMemberProperties)
        string[] aliases =
        {
            Constants.Conventions.Member.Comments, nameof(IMember.Email), nameof(IMember.Username),
            nameof(IMember.Comments), nameof(IMember.IsApproved), nameof(IMember.IsLockedOut),
            nameof(IMember.LastLockoutDate), nameof(IMember.CreateDate), nameof(IMember.LastLoginDate),
            nameof(IMember.LastPasswordChangeDate)
        };

        var properties = pmember.Properties.ToList();

        Assert.IsTrue(properties.Select(x => x.Alias).ContainsAll(aliases));

        var email = properties[aliases.IndexOf(nameof(IMember.Email))];
        Assert.AreEqual("xemail", email.GetSourceValue());
    }

    [Test]
    public async Task Can_Create_Member()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.AreNotEqual(0, member.Id);
        var foundMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.IsNotNull(foundMember);
        Assert.AreEqual("test@test.com", foundMember.Email);
    }

    [Test]
    public async Task Can_Create_Member_With_Long_TLD_In_Email()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.marketing", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.AreNotEqual(0, member.Id);
        var foundMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.IsNotNull(foundMember);
        Assert.AreEqual("test@test.marketing", foundMember.Email);
    }

    [Test]
    public async Task Can_Create_Role()
    {
        await MemberService.AddRoleAsync("MyTestRole", CancellationToken.None);

        var found = await MemberService.GetAllRolesAsync(CancellationToken.None);

        Assert.AreEqual(1, found.Count());
        Assert.AreEqual("MyTestRole", found.Single().Name);
    }

    [Test]
    public async Task Can_Create_Duplicate_Role()
    {
        await MemberService.AddRoleAsync("MyTestRole", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole", CancellationToken.None);

        var found = await MemberService.GetAllRolesAsync(CancellationToken.None);

        Assert.AreEqual(1, found.Count());
        Assert.AreEqual("MyTestRole", found.Single().Name);
    }

    [Test]
    public async Task Can_Get_All_Roles()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole2", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole3", CancellationToken.None);

        var found = await MemberService.GetAllRolesAsync(CancellationToken.None);

        Assert.AreEqual(3, found.Count());
    }

    [Test]
    public async Task Can_Replace_Roles()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        string[] roleNames1 = { "TR1", "TR2" };
        await MemberService.AssignRolesAsync(new[] { member.Key }, roleNames1, CancellationToken.None);
        var memberRoles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);
        CollectionAssert.AreEquivalent(roleNames1, memberRoles);

        string[] roleNames2 = { "TR3", "TR4" };
        await MemberService.ReplaceRolesAsync(new[] { member.Key }, roleNames2, CancellationToken.None);
        memberRoles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);
        CollectionAssert.AreEquivalent(roleNames2, memberRoles);
    }

    [Test]
    public async Task Can_Get_All_Roles_By_Member_Key()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole2", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole3", CancellationToken.None);
        await MemberService.AssignRolesAsync(new[] { member.Key }, new[] { "MyTestRole1", "MyTestRole2" }, CancellationToken.None);

        var memberRoles = await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None);

        Assert.AreEqual(2, memberRoles.Count());
    }

    [Test]
    public async Task Can_Get_All_Roles_By_Member_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // need to test with '@' symbol in the lookup
        IMember member2 =
            MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2@test.com");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole2", CancellationToken.None);
        await MemberService.AddRoleAsync("MyTestRole3", CancellationToken.None);
        await MemberService.AssignRolesAsync(new[] { member.Key, member2.Key }, new[] { "MyTestRole1", "MyTestRole2" }, CancellationToken.None);

        var memberRoles = await MemberService.GetAllRolesByUsernameAsync("test", CancellationToken.None);
        Assert.AreEqual(2, memberRoles.Count());

        var memberRoles2 = await MemberService.GetAllRolesByUsernameAsync("test2@test.com", CancellationToken.None);
        Assert.AreEqual(2, memberRoles2.Count());
    }

    [Test]
    public async Task Can_Delete_Role()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);

        await MemberService.DeleteRoleAsync("MyTestRole1", false, CancellationToken.None);

        var memberRoles = await MemberService.GetAllRolesAsync(CancellationToken.None);

        Assert.AreEqual(0, memberRoles.Count());
    }

    [Test]
    public async Task Deleting_Assigned_Role_Returns_RoleInUse_When_Failing_If_In_Use()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);
        await MemberService.AssignRolesAsync(new[] { member.Key }, new[] { "MyTestRole1", "MyTestRole2" }, CancellationToken.None);

        Attempt<MemberRoleOperationStatus> result = await MemberService.DeleteRoleAsync("MyTestRole1", true, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(MemberRoleOperationStatus.RoleInUse, result.Result);
        });
        CollectionAssert.Contains(await MemberService.GetAllRolesAsync(member.Key, CancellationToken.None), "MyTestRole1");
    }

    [Test]
    public async Task Can_Get_Members_In_Role()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);
        int roleId;
        using (var scope = ScopeProvider.CreateScope())
        {
            roleId = ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT id from umbracoNode where [text] = 'MyTestRole1'");
            scope.Complete();
        }

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        using (var scope = ScopeProvider.CreateScope())
        {
            ScopeAccessor.AmbientScope.Database.Insert(new Member2MemberGroupDto
            {
                MemberGroup = roleId,
                Member = member1.Id
            });
            ScopeAccessor.AmbientScope.Database.Insert(new Member2MemberGroupDto
            {
                MemberGroup = roleId,
                Member = member2.Id
            });
            scope.Complete();
        }

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);
        Assert.AreEqual(2, membersInRole.Count());
    }

    [Test]
    public async Task Saving_Member_With_Empty_Name_Returns_InvalidName()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, string.Empty, "test@test.com", "pass", "test");

        Attempt<ContentSaveOperationStatus> result = await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(ContentSaveOperationStatus.InvalidName, result.Result);
            Assert.IsFalse(member.HasIdentity);
        });
        Assert.IsNull(await MemberService.GetByIdAsync(member.Key, CancellationToken.None));
    }

    [TestCase("MyTestRole1", "test1", StringPropertyMatchType.StartsWith, 1)]
    [TestCase("MyTestRole1", "test", StringPropertyMatchType.StartsWith, 3)]
    [TestCase("MyTestRole1", "test1", StringPropertyMatchType.Exact, 1)]
    [TestCase("MyTestRole1", "test", StringPropertyMatchType.Exact, 0)]
    [TestCase("MyTestRole1", "st2", StringPropertyMatchType.EndsWith, 1)]
    [TestCase("MyTestRole1", "test%", StringPropertyMatchType.Wildcard, 3)]
    public async Task Find_Members_In_Role(
        string roleName1,
        string usernameToMatch,
        StringPropertyMatchType matchType,
        int resultCount)
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);
        var member3 = MemberBuilder.CreateSimpleMember(memberType, "test3", "test3@test.com", "pass", "test3");
        await MemberService.SaveAsync(member3, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AssignRolesAsync(new[] { member1.Key, member2.Key, member3.Key }, new[] { roleName1 }, CancellationToken.None);

        var result = await MemberService.FindMembersInRoleAsync(roleName1, usernameToMatch, matchType, CancellationToken.None);
        Assert.AreEqual(resultCount, result.Count());
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Key()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        // temp make sure they exist
        Assert.IsNotNull(await MemberService.GetByIdAsync(member1.Key, CancellationToken.None));
        Assert.IsNotNull(await MemberService.GetByIdAsync(member2.Key, CancellationToken.None));

        await MemberService.AssignRolesAsync(new[] { member1.Key, member2.Key }, new[] { "MyTestRole1" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);

        Assert.AreEqual(2, membersInRole.Count());
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Key_Casing()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        // temp make sure they exist
        Assert.IsNotNull(await MemberService.GetByIdAsync(member1.Key, CancellationToken.None));
        Assert.IsNotNull(await MemberService.GetByIdAsync(member2.Key, CancellationToken.None));

        await MemberService.AssignRolesAsync(new[] { member1.Key, member2.Key }, new[] { "mytestrole1" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);

        Assert.AreEqual(2, membersInRole.Count());
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Username()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AssignRolesByUsernameAsync(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);

        Assert.AreEqual(2, membersInRole.Count());
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Username_Containing_At_Symbols()
    {
        await MemberService.AddRoleAsync("MyTestRole1", CancellationToken.None);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1@test.com");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2@test.com");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AssignRolesByUsernameAsync(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);

        Assert.AreEqual(2, membersInRole.Count());
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_New_Role()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        // implicitly create the role
        await MemberService.AssignRolesByUsernameAsync(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);

        Assert.AreEqual(2, membersInRole.Count());
    }

    [Test]
    public async Task Remove_Members_From_Roles_With_Member_Key()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AssignRolesAsync(new[] { member1.Key, member2.Key }, new[] { "MyTestRole1", "MyTestRole2" }, CancellationToken.None);

        await MemberService.DissociateRolesAsync(new[] { member1.Key }, new[] { "MyTestRole1" }, CancellationToken.None);
        await MemberService.DissociateRolesAsync(new[] { member1.Key, member2.Key }, new[] { "MyTestRole2" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);
        Assert.AreEqual(1, membersInRole.Count());
        membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole2", CancellationToken.None);
        Assert.AreEqual(0, membersInRole.Count());
    }

    [Test]
    public async Task Remove_Members_From_Roles_With_Member_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.AssignRolesByUsernameAsync(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1", "MyTestRole2" }, CancellationToken.None);

        await MemberService.DissociateRolesByUsernameAsync(new[] { member1.Username }, new[] { "MyTestRole1" }, CancellationToken.None);
        await MemberService.DissociateRolesByUsernameAsync(new[] { member1.Username, member2.Username }, new[] { "MyTestRole2" }, CancellationToken.None);

        var membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole1", CancellationToken.None);
        Assert.AreEqual(1, membersInRole.Count());
        membersInRole = await MemberService.GetMembersInRoleAsync("MyTestRole2", CancellationToken.None);
        Assert.AreEqual(0, membersInRole.Count());
    }

    [Test]
    public async Task Can_Delete_Member()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        await MemberService.DeleteAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        var deleted = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        // Assert
        Assert.That(deleted, Is.Null);
    }

    [Test]
    public async Task Can_Delete_Member_With_2_External_Logins()
    {
        // Arrange
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // Inserting 2 external logins into the database.
        using (var scope = ScopeProvider.CreateScope())
        {
            var database = ScopeAccessor.AmbientScope.Database;
            InsertLoginRecord(member, database, 1);
            InsertLoginRecord(member, database, 2);
            scope.Complete();
        }

        // Act
        await MemberService.DeleteAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // Assert
        var deleted = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);
        Assert.That(deleted, Is.Null);

        static void InsertLoginRecord(IMember member, IUmbracoDatabase database, int number) => database.Insert(new ExternalLoginDto
        {
            UserOrMemberKey = member.Key,
            LoginProvider = $"Test{number}",
            ProviderKey = $"test-{number}",
            CreateDate = DateTime.UtcNow,
        });
    }

    [Test]
    public async Task Deleting_Member_Keeps_Permissions_Of_User_Group_With_Same_Id()
    {
        // A member is a node and a user group is not, so nothing stops a member's node id from equalling a
        // user group's id. The ids are forced to collide here to prove one delete leaves the other alone.
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var userGroupKey = Guid.NewGuid();
        int permissionsBefore;
        int granularPermissionsBefore;

        using (IScope scope = ScopeProvider.CreateScope())
        {
            var quotedUserGroupTable = scope.SqlContext.SqlSyntax.GetQuotedTableName(UserGroupDto.TableName);
            var supportsIdentityInsert = scope.SqlContext.SqlSyntax.SupportsIdentityInsert();
            if (supportsIdentityInsert)
            {
                scope.Database.Execute($"SET IDENTITY_INSERT {quotedUserGroupTable} ON");
            }

            scope.Database.Insert(
                UserGroupDto.TableName,
                UserGroupDto.PrimaryKeyColumnName,
                false,
                new UserGroupDto
                {
                    Id = member.Id,
                    Key = userGroupKey,
                    Alias = "sameIdGroup",
                    Name = "Same Id Group",
                    CreateDate = DateTime.UtcNow,
                    UpdateDate = DateTime.UtcNow,
                    HasAccessToAllLanguages = true,
                });

            if (supportsIdentityInsert)
            {
                scope.Database.Execute($"SET IDENTITY_INSERT {quotedUserGroupTable} OFF");
            }

            scope.Database.Insert(new UserGroup2PermissionDto
            {
                UserGroupKey = userGroupKey,
                Permission = "Umb.Document.Read",
            });
            scope.Database.Insert(new UserGroup2GranularPermissionDto
            {
                UserGroupKey = userGroupKey,
                UniqueId = null,
                Permission = "Umb.Document.Read",
                Context = "Document",
            });

            permissionsBefore = CountPermissions(scope, UserGroup2PermissionDto.TableName, userGroupKey);
            granularPermissionsBefore = CountPermissions(scope, UserGroup2GranularPermissionDto.TableName, userGroupKey);
            scope.Complete();
        }

        await MemberService.DeleteAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        int permissionsAfter;
        int granularPermissionsAfter;
        using (IScope scope = ScopeProvider.CreateScope())
        {
            permissionsAfter = CountPermissions(scope, UserGroup2PermissionDto.TableName, userGroupKey);
            granularPermissionsAfter = CountPermissions(scope, UserGroup2GranularPermissionDto.TableName, userGroupKey);
            scope.Complete();
        }

        IMember? deletedMember = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsNull(deletedMember);
            Assert.AreEqual(1, permissionsBefore);
            Assert.AreEqual(1, granularPermissionsBefore);
            Assert.AreEqual(permissionsBefore, permissionsAfter);
            Assert.AreEqual(granularPermissionsBefore, granularPermissionsAfter);
        });
    }

    private static int CountPermissions(IScope scope, string tableName, Guid userGroupKey)
    {
        var quotedTable = scope.SqlContext.SqlSyntax.GetQuotedTableName(tableName);
        var quotedColumn = scope.SqlContext.SqlSyntax.GetQuotedColumnName("userGroupKey");
        return scope.Database.ExecuteScalar<int>($"SELECT COUNT(*) FROM {quotedTable} WHERE {quotedColumn} = @0", userGroupKey);
    }

    [Test]
    public async Task Exists_By_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        IMember member2 =
            MemberBuilder.CreateSimpleMember(memberType, "test", "test2@test.com", "pass", "test2@test.com");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.IsTrue(await MemberService.ExistsByUsernameAsync("test", CancellationToken.None));
        Assert.IsFalse(await MemberService.ExistsByUsernameAsync("notFound", CancellationToken.None));
        Assert.IsTrue(await MemberService.ExistsByUsernameAsync("test2@test.com", CancellationToken.None));
    }

    [Test]
    public void Tracks_Dirty_Changes()
    {
        // This test was initially deleted but that broke the build as it was marked as a breaking change
        // https://github.com/umbraco/Umbraco-CMS/pull/14060
        // Easiest fix for now is to leave the test and just don't do anything
    }

    [Test]
    public async Task Get_By_Email()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.IsNotNull(await MemberService.GetByEmailAsync(member.Email, CancellationToken.None));
        Assert.IsNull(await MemberService.GetByEmailAsync("do@not.find", CancellationToken.None));
    }

    [Test]
    public async Task Get_Member_Name()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member =
            MemberBuilder.CreateSimpleMember(memberType, "Test Real Name", "test@test.com", "pass", "testUsername");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.AreEqual("Test Real Name", member.Name);
    }

    [Test]
    public async Task Get_By_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.IsNotNull(await MemberService.GetByUsernameAsync(member.Username, CancellationToken.None));
        Assert.IsNull(await MemberService.GetByUsernameAsync("notFound", CancellationToken.None));
    }

    [Test]
    public async Task Get_By_Usernames_Returns_The_Members_Found_Whatever_The_Case()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember first = MemberBuilder.CreateSimpleMember(memberType, "First", "first@test.com", "pass", "first");
        IMember second = MemberBuilder.CreateSimpleMember(memberType, "Second", "second@test.com", "pass", "second");
        IMember other = MemberBuilder.CreateSimpleMember(memberType, "Other", "other@test.com", "pass", "other");
        await MemberService.SaveAsync(first, Constants.Security.SuperUserKey, CancellationToken.None);
        await MemberService.SaveAsync(second, Constants.Security.SuperUserKey, CancellationToken.None);
        await MemberService.SaveAsync(other, Constants.Security.SuperUserKey, CancellationToken.None);

        IEnumerable<IMember> members = await MemberService.GetByUsernamesAsync(["first", "SECOND", "notFound"], CancellationToken.None);

        Assert.That(members.Select(member => member.Key), Is.EquivalentTo(new[] { first.Key, second.Key }));
    }

    [Test]
    public async Task Get_By_Key()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.IsNotNull(await MemberService.GetByIdAsync(member.Key, CancellationToken.None));
        Assert.IsNull(await MemberService.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Test]
    public async Task Get_All_Paged_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.GetPagedAsync(0, 2, null, CancellationToken.None);

        Assert.AreEqual(2, found.Items.Count());
        Assert.AreEqual(10, found.Total);
        Assert.AreEqual("test0", found.Items.First().Username);
        Assert.AreEqual("test1", found.Items.Last().Username);
    }

    [Test]
    public async Task Get_All_Paged_Members_With_Filter()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FilterAsync(
            new MemberFilter { Filter = "Member No-" },
            0,
            2,
            Ordering.By("username"),
            CancellationToken.None);

        Assert.AreEqual(2, found.Items.Count());
        Assert.AreEqual(10, found.Total);
        Assert.AreEqual("test0", found.Items.First().Username);
        Assert.AreEqual("test1", found.Items.Last().Username);

        found = await MemberService.FilterAsync(new MemberFilter { Filter = "Member No-5" }, 0, 2, Ordering.By("username"), CancellationToken.None);

        Assert.AreEqual(1, found.Items.Count());
        Assert.AreEqual(1, found.Total);
        Assert.AreEqual("test5", found.Items.First().Username);
    }

    [Test]
    public async Task Can_Get_All_Members_Paged_With_Non_Zero_Skip()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FilterAsync(
            new MemberFilter { MemberTypeId = memberType.Key },
            skip: 2,
            take: 2,
            Ordering.By("username"),
            CancellationToken.None);

        Assert.AreEqual(2, found.Items.Count());
        Assert.AreEqual(10, found.Total);
        Assert.AreEqual("test2", found.Items.First().Username);
        Assert.AreEqual("test3", found.Items.Last().Username);
    }

    [Test]
    public async Task Find_By_Name_Starts_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "Bob", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByDisplayNameAsync("B", StringPropertyMatchType.StartsWith, 0, 100, CancellationToken.None);

        Assert.AreEqual(1, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Email_Starts_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // don't find this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByEmailAsync("tes", StringPropertyMatchType.StartsWith, 0, 100, CancellationToken.None);

        Assert.AreEqual(10, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Email_Ends_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByEmailAsync("test.com", StringPropertyMatchType.EndsWith, 0, 100, CancellationToken.None);

        Assert.AreEqual(11, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Email_Contains()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByEmailAsync("test", StringPropertyMatchType.Contains, 0, 100, CancellationToken.None);

        Assert.AreEqual(11, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Email_Exact()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByEmailAsync(
            "hello@test.com",
            StringPropertyMatchType.Exact,
            0,
            100,
            CancellationToken.None);

        Assert.AreEqual(1, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Login_Starts_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // don't find this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByUsernameAsync("tes", StringPropertyMatchType.StartsWith, 0, 100, CancellationToken.None);

        Assert.AreEqual(10, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Login_Ends_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByUsernameAsync("llo", StringPropertyMatchType.EndsWith, 0, 100, CancellationToken.None);

        Assert.AreEqual(1, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Login_Contains()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // include this
        var customMember =
            MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hellotest");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByUsernameAsync("test", StringPropertyMatchType.Contains, 0, 100, CancellationToken.None);

        Assert.AreEqual(11, found.Items.Count());
    }

    [Test]
    public async Task Find_By_Login_Exact()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.FindByUsernameAsync("hello", StringPropertyMatchType.Exact, 0, 100, CancellationToken.None);

        Assert.AreEqual(1, found.Items.Count());
    }

    [Test]
    public async Task Count_All_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.CountAsync(MemberCountType.All, CancellationToken.None);

        Assert.AreEqual(11, found);
    }

    [Test]
    public async Task Count_All_Locked_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members =
            MemberBuilder.CreateMultipleSimpleMembers(memberType, 10, (i, member) => member.IsLockedOut = i % 2 == 0);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        customMember.IsLockedOut = true;
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.CountAsync(MemberCountType.LockedOut, CancellationToken.None);

        Assert.AreEqual(6, found);
    }

    [Test]
    public async Task Count_All_Approved_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members =
            MemberBuilder.CreateMultipleSimpleMembers(memberType, 10, (i, member) => member.IsApproved = i % 2 == 0);
        await MemberService.SaveAsync(members, Constants.Security.SuperUserKey, CancellationToken.None);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        customMember.IsApproved = false;
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.CountAsync(MemberCountType.Approved, CancellationToken.None);

        Assert.AreEqual(5, found);
    }

    [Test]
    public async Task Setting_Property_On_Built_In_Member_Property_When_Property_Doesnt_Exist_On_Type_Is_Ok()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        memberType.RemovePropertyType(Constants.Conventions.Member.Comments);
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        Assert.IsFalse(memberType.PropertyTypes.Any(x => x.Alias == Constants.Conventions.Member.Comments));

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");

        // this should not throw an exception
        customMember.Comments = "hello world";
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.GetByIdAsync(customMember.Key, CancellationToken.None);

        Assert.IsTrue(found.Comments.IsNullOrWhiteSpace());
    }

    [Test]
    public async Task New_Member_Approved_By_Default()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        await MemberService.SaveAsync(customMember, Constants.Security.SuperUserKey, CancellationToken.None);

        var found = await MemberService.GetByIdAsync(customMember.Key, CancellationToken.None);

        Assert.IsTrue(found.IsApproved);
    }

    [Test]
    public async Task Can_CreateWithIdentity()
    {
        // Arrange
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var username = Path.GetRandomFileName();

        // Act
        IMember member = (await MemberService.CreateAndSaveAsync(
            username,
            $"{username}@domain.email",
            Path.GetFileNameWithoutExtension(username),
            memberType,
            true,
            Constants.Security.SuperUserKey,
            CancellationToken.None)).Result!;
        var found = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        // Assert
        Assert.IsNotNull(member, "Verifying a member instance has been created");
        Assert.IsNotNull(found, "Verifying the created member instance has been retrieved");
        Assert.IsTrue(found?.Name == member?.Name, "Verifying the retrieved member instance has the expected name");
    }

    [Test]
    public async Task Can_Get_Multiple_By_Key()
    {
        var memberType = await MemberTypeService.GetAsync("member");
        IMember memberA = new Member("aname", "a@email", "ausername", "arawpassword", memberType, true);
        await MemberService.SaveAsync(memberA, Constants.Security.SuperUserKey, CancellationToken.None);

        IMember memberB = new Member("bname", "b@email", "busername", "brawpassword", memberType, true);
        await MemberService.SaveAsync(memberB, Constants.Security.SuperUserKey, CancellationToken.None);

        IMember memberC = new Member("cname", "c@email", "cusername", "crawpassword", memberType, true);
        await MemberService.SaveAsync(memberC, Constants.Security.SuperUserKey, CancellationToken.None);

        var members = (await MemberService.GetByIdsAsync([memberA.Key, memberB.Key, memberC.Key], CancellationToken.None)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.AreEqual(3, members.Length);
            CollectionAssert.AreEquivalent(new [] { memberA.Key, memberB.Key, memberC.Key }, members.Select(m => m.Key).ToArray());
        });
    }

    [Test]
    public async Task Can_FilterAsync_With_All_Sort_Fields_And_Directions()
    {
        // Create two member types with distinct names for sorting.
        IMemberType alphaType = MemberTypeBuilder.CreateSimpleMemberType("alphaType", "Alpha Type");
        await MemberTypeService.CreateAsync(alphaType, Constants.Security.SuperUserKey);

        IMemberType betaType = MemberTypeBuilder.CreateSimpleMemberType("betaType", "Beta Type");
        await MemberTypeService.CreateAsync(betaType, Constants.Security.SuperUserKey);

        // Create 3 members with deliberately different sort orders across fields:
        // - name: Alice < Bob < Charlie
        // - username: user_alice (Bob) < user_bob (Charlie) < user_charlie (Alice)
        // - email: anna (Bob) < mike (Alice) < zara (Charlie)
        // - memberType: Alpha (Alice, Bob) before Beta (Charlie)
        IMember member1 = MemberBuilder.CreateSimpleMember(betaType, "Charlie", "zara@test.com", "pass", "user_bob");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);

        IMember member2 = MemberBuilder.CreateSimpleMember(alphaType, "Alice", "mike@test.com", "pass", "user_charlie");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        IMember member3 = MemberBuilder.CreateSimpleMember(alphaType, "Bob", "anna@test.com", "pass", "user_alice");
        await MemberService.SaveAsync(member3, Constants.Security.SuperUserKey, CancellationToken.None);

        var filter = new MemberFilter();

        // Sort by name ascending: Alice, Bob, Charlie
        var result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("name"), CancellationToken.None);
        Assert.AreEqual(3, result.Total);
        Assert.AreEqual(new[] { "Alice", "Bob", "Charlie" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by name descending: Charlie, Bob, Alice
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("name", Direction.Descending), CancellationToken.None);
        Assert.AreEqual(new[] { "Charlie", "Bob", "Alice" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by username ascending: user_alice (Bob), user_bob (Charlie), user_charlie (Alice)
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("username"), CancellationToken.None);
        Assert.AreEqual(new[] { "Bob", "Charlie", "Alice" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by username descending: user_charlie (Alice), user_bob (Charlie), user_alice (Bob)
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("username", Direction.Descending), CancellationToken.None);
        Assert.AreEqual(new[] { "Alice", "Charlie", "Bob" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by email ascending: anna (Bob), mike (Alice), zara (Charlie)
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("email"), CancellationToken.None);
        Assert.AreEqual(new[] { "Bob", "Alice", "Charlie" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by email descending: zara (Charlie), mike (Alice), anna (Bob)
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("email", Direction.Descending), CancellationToken.None);
        Assert.AreEqual(new[] { "Charlie", "Alice", "Bob" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by memberType ascending: Alpha (Alice, Bob) before Beta (Charlie), secondary sort by name ascending
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("memberType"), CancellationToken.None);
        Assert.AreEqual(new[] { "Alice", "Bob", "Charlie" }, result.Items.Select(m => m.Name).ToArray());

        // Sort by memberType descending: Beta (Charlie) before Alpha (Alice, Bob), secondary sort by name descending
        result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("memberType", Direction.Descending), CancellationToken.None);
        Assert.AreEqual(new[] { "Charlie", "Bob", "Alice" }, result.Items.Select(m => m.Name).ToArray());
    }

    [Test]
    public async Task Can_FilterAsync_With_Combined_MemberType_And_MemberGroup()
    {
        // Create a member type.
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        // Create two members of that type.
        IMember member1 = MemberBuilder.CreateSimpleMember(memberType, "Alice", "alice@test.com", "pass", "alice");
        await MemberService.SaveAsync(member1, Constants.Security.SuperUserKey, CancellationToken.None);

        IMember member2 = MemberBuilder.CreateSimpleMember(memberType, "Bob", "bob@test.com", "pass", "bob");
        await MemberService.SaveAsync(member2, Constants.Security.SuperUserKey, CancellationToken.None);

        // Create a member group and assign only the first member to it.
        await MemberService.AddRoleAsync("Test Group", CancellationToken.None);
        await MemberService.AssignRolesAsync([member1.Key], ["Test Group"], CancellationToken.None);

        // Filter by both member type ID and member group name — this previously caused
        // a SQL syntax error ("near INNER: syntax error") because a WHERE clause was
        // inserted between JOIN blocks.
        var filter = new MemberFilter
        {
            MemberTypeId = memberType.Key,
            MemberGroupName = "Test Group",
        };

        var result = await MemberService.FilterAsync(filter, skip: 0, take: 10, Ordering.By("name"), CancellationToken.None);

        Assert.AreEqual(1, result.Total);
        Assert.AreEqual("Alice", result.Items.First().Name);
    }
}
