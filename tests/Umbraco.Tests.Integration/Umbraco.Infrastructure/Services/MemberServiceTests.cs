// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;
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
        MemberService.Save(member);

        // re-get
        member = MemberService.GetById(member.Id);
        member.SetValue("title", "another title of mine"); // Change a value
        member.SetValue("bodyText", null); // Clear a value
        member.SetValue("author", "new author"); // Add a value
        MemberService.Save(member);

        // re-get
        member = MemberService.GetById(member.Id);
        Assert.That(member.GetValue("title"), Is.EqualTo("another title of mine"));
        Assert.That(member.GetValue("bodyText"), Is.Null);
        Assert.That(member.GetValue("author"), Is.EqualTo("new author"));
    }

    [Test]
    public void Can_Get_By_Username()
    {
        var memberType = MemberTypeService.Get("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true);
        MemberService.Save(member);

        var member2 = MemberService.GetByUsername(member.Username);

        Assert.That(member2, Is.Not.Null);
        Assert.That(member2.Email, Is.EqualTo(member.Email));
    }

    [Test]
    public void Can_Set_Last_Login_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = MemberTypeService.Get("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true)
        {
            LastLoginDate = now,
            UpdateDate = now
        };
        MemberService.Save(member);

        var newDate = now.AddDays(10);
        member.LastLoginDate = newDate;
        member.UpdateDate = newDate;
        MemberService.Save(member);

        // re-get
        member = MemberService.GetById(member.Id);

        Assert.That(member.LastLoginDate, Is.EqualTo(newDate).Within(1).Seconds);
        Assert.That(member.UpdateDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    // These might seem like some somewhat pointless tests, but there's some funky things going on in MemberRepository when saving.
    [Test]
    public void Can_Set_Failed_Password_Attempts()
    {
        var memberType = MemberTypeService.Get("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true)
        {
            FailedPasswordAttempts = 1
        };
        MemberService.Save(member);

        member.FailedPasswordAttempts = 2;
        MemberService.Save(member);

        member = MemberService.GetById(member.Id);

        Assert.That(member.FailedPasswordAttempts, Is.EqualTo(2));
    }

    [Test]
    public void Can_Set_Is_Approved()
    {
        var memberType = MemberTypeService.Get("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true);
        MemberService.Save(member);

        member.IsApproved = false;
        MemberService.Save(member);

        member = MemberService.GetById(member.Id);

        Assert.That(member.IsApproved, Is.False);
    }

    [Test]
    public void Can_Set_Is_Locked_Out()
    {
        var memberType = MemberTypeService.Get("member");
        IMember member =
            new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true) { IsLockedOut = false };
        MemberService.Save(member);

        member.IsLockedOut = true;
        MemberService.Save(member);

        member = MemberService.GetById(member.Id);

        Assert.That(member.IsLockedOut, Is.True);
    }

    [Test]
    public void Can_Set_Last_Lockout_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = MemberTypeService.Get("member");
        IMember member =
            new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true) { LastLockoutDate = now };
        MemberService.Save(member);

        var newDate = now.AddDays(10);
        member.LastLockoutDate = newDate;
        MemberService.Save(member);

        // re-get
        member = MemberService.GetById(member.Id);

        Assert.That(member.LastLockoutDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    [Test]
    public void Can_set_Last_Login_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = MemberTypeService.Get("member");
        IMember member =
            new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true) { LastLoginDate = now };
        MemberService.Save(member);

        var newDate = now.AddDays(10);
        member.LastLoginDate = newDate;
        MemberService.Save(member);

        // re-get
        member = MemberService.GetById(member.Id);

        Assert.That(member.LastLoginDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    [Test]
    public void Can_Set_Last_Password_Change_Date()
    {
        var now = DateTime.UtcNow;
        var memberType = MemberTypeService.Get("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true)
        {
            LastPasswordChangeDate = now
        };
        MemberService.Save(member);

        var newDate = now.AddDays(10);
        member.LastPasswordChangeDate = newDate;
        MemberService.Save(member);

        // re-get
        member = MemberService.GetById(member.Id);

        Assert.That(member.LastPasswordChangeDate, Is.EqualTo(newDate).Within(1).Seconds);
    }

    [Test]
    public void Can_Create_Member_With_Properties()
    {
        var memberType = MemberTypeService.Get("member");
        IMember member = new Member("xname", "xemail", "xusername", "xrawpassword", memberType, true);
        MemberService.Save(member);

        member = MemberService.GetById(member.Id);
        Assert.That(member.Email, Is.EqualTo("xemail"));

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

        Assert.That(properties.Select(x => x.Alias).ContainsAll(aliases), Is.True);

        var email = properties[aliases.IndexOf(nameof(IMember.Email))];
        Assert.That(email.GetSourceValue(), Is.EqualTo("xemail"));
    }

    [Test]
    public async Task Can_Create_Member()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        Assert.That(member.Id, Is.Not.EqualTo(0));
        var foundMember = MemberService.GetById(member.Id);
        Assert.That(foundMember, Is.Not.Null);
        Assert.That(foundMember.Email, Is.EqualTo("test@test.com"));
    }

    [Test]
    public async Task Can_Create_Member_With_Long_TLD_In_Email()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.marketing", "pass", "test");
        MemberService.Save(member);

        Assert.That(member.Id, Is.Not.EqualTo(0));
        var foundMember = MemberService.GetById(member.Id);
        Assert.That(foundMember, Is.Not.Null);
        Assert.That(foundMember.Email, Is.EqualTo("test@test.marketing"));
    }

    [Test]
    public void Can_Create_Role()
    {
        MemberService.AddRole("MyTestRole");

        var found = MemberService.GetAllRoles();

        Assert.That(found.Count(), Is.EqualTo(1));
        Assert.That(found.Single().Name, Is.EqualTo("MyTestRole"));
    }

    [Test]
    public void Can_Create_Duplicate_Role()
    {
        MemberService.AddRole("MyTestRole");
        MemberService.AddRole("MyTestRole");

        var found = MemberService.GetAllRoles();

        Assert.That(found.Count(), Is.EqualTo(1));
        Assert.That(found.Single().Name, Is.EqualTo("MyTestRole"));
    }

    [Test]
    public void Can_Get_All_Roles()
    {
        MemberService.AddRole("MyTestRole1");
        MemberService.AddRole("MyTestRole2");
        MemberService.AddRole("MyTestRole3");

        var found = MemberService.GetAllRoles();

        Assert.That(found.Count(), Is.EqualTo(3));
    }

    [Test]
    public void Can_Get_All_Roles_IDs()
    {
        MemberService.AddRole("MyTestRole1");
        MemberService.AddRole("MyTestRole2");
        MemberService.AddRole("MyTestRole3");

        var found = MemberService.GetAllRolesIds();

        Assert.That(found.Count(), Is.EqualTo(3));
    }

    [Test]
    public async Task Can_Replace_Roles()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        string[] roleNames1 = { "TR1", "TR2" };
        MemberService.AssignRoles(new[] { member.Id }, roleNames1);
        var memberRoles = MemberService.GetAllRoles(member.Id);
        Assert.That(memberRoles, Is.EquivalentTo(roleNames1));

        string[] roleNames2 = { "TR3", "TR4" };
        MemberService.ReplaceRoles(new[] { member.Id }, roleNames2);
        memberRoles = MemberService.GetAllRoles(member.Id);
        Assert.That(memberRoles, Is.EquivalentTo(roleNames2));
    }

    [Test]
    public async Task Can_Get_All_Roles_By_Member_Id()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        MemberService.AddRole("MyTestRole1");
        MemberService.AddRole("MyTestRole2");
        MemberService.AddRole("MyTestRole3");
        MemberService.AssignRoles(new[] { member.Id }, new[] { "MyTestRole1", "MyTestRole2" });

        var memberRoles = MemberService.GetAllRoles(member.Id);

        Assert.That(memberRoles.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Can_Get_All_Roles_Ids_By_Member_Id()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        MemberService.AddRole("MyTestRole1");
        MemberService.AddRole("MyTestRole2");
        MemberService.AddRole("MyTestRole3");
        MemberService.AssignRoles(new[] { member.Id }, new[] { "MyTestRole1", "MyTestRole2" });

        var memberRoles = MemberService.GetAllRolesIds(member.Id);

        Assert.That(memberRoles.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Can_Get_All_Roles_By_Member_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        // need to test with '@' symbol in the lookup
        IMember member2 =
            MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2@test.com");
        MemberService.Save(member2);

        MemberService.AddRole("MyTestRole1");
        MemberService.AddRole("MyTestRole2");
        MemberService.AddRole("MyTestRole3");
        MemberService.AssignRoles(new[] { member.Id, member2.Id }, new[] { "MyTestRole1", "MyTestRole2" });

        var memberRoles = MemberService.GetAllRoles("test");
        Assert.That(memberRoles.Count(), Is.EqualTo(2));

        var memberRoles2 = MemberService.GetAllRoles("test2@test.com");
        Assert.That(memberRoles2.Count(), Is.EqualTo(2));
    }

    [Test]
    public void Can_Delete_Role()
    {
        MemberService.AddRole("MyTestRole1");

        MemberService.DeleteRole("MyTestRole1", false);

        var memberRoles = MemberService.GetAllRoles();

        Assert.That(memberRoles.Count(), Is.EqualTo(0));
    }

    [Test]
    public async Task Throws_When_Deleting_Assigned_Role()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        MemberService.AddRole("MyTestRole1");
        MemberService.AssignRoles(new[] { member.Id }, new[] { "MyTestRole1", "MyTestRole2" });

        Assert.Throws<InvalidOperationException>(() => MemberService.DeleteRole("MyTestRole1", true));
    }

    [Test]
    public async Task Can_Get_Members_In_Role()
    {
        MemberService.AddRole("MyTestRole1");
        int roleId;
        await using (var scope = ScopeProvider.CreateScope())
        {
            roleId = ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT id from umbracoNode where [text] = 'MyTestRole1'");
            scope.Complete();
        }

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        await using (var scope = ScopeProvider.CreateScope())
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

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");
        Assert.That(membersInRole.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Cannot_Save_Member_With_Empty_Name()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, string.Empty, "test@test.com", "pass", "test");

        // Act & Assert
        Assert.Throws<ArgumentException>(() => MemberService.Save(member));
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
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);
        var member3 = MemberBuilder.CreateSimpleMember(memberType, "test3", "test3@test.com", "pass", "test3");
        MemberService.Save(member3);

        MemberService.AssignRoles(new[] { member1.Id, member2.Id, member3.Id }, new[] { roleName1 });

        var result = MemberService.FindMembersInRole(roleName1, usernameToMatch, matchType);
        Assert.That(result.Count(), Is.EqualTo(resultCount));
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Id()
    {
        MemberService.AddRole("MyTestRole1");

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        // temp make sure they exist
        Assert.That(MemberService.GetById(member1.Id), Is.Not.Null);
        Assert.That(MemberService.GetById(member2.Id), Is.Not.Null);

        MemberService.AssignRoles(new[] { member1.Id, member2.Id }, new[] { "MyTestRole1" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");

        Assert.That(membersInRole.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Id_Casing()
    {
        MemberService.AddRole("MyTestRole1");

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        // temp make sure they exist
        Assert.That(MemberService.GetById(member1.Id), Is.Not.Null);
        Assert.That(MemberService.GetById(member2.Id), Is.Not.Null);

        MemberService.AssignRoles(new[] { member1.Id, member2.Id }, new[] { "mytestrole1" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");

        Assert.That(membersInRole.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Username()
    {
        MemberService.AddRole("MyTestRole1");

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        MemberService.AssignRoles(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");

        Assert.That(membersInRole.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_Member_Username_Containing_At_Symbols()
    {
        MemberService.AddRole("MyTestRole1");

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1@test.com");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2@test.com");
        MemberService.Save(member2);

        MemberService.AssignRoles(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");

        Assert.That(membersInRole.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Associate_Members_To_Roles_With_New_Role()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        // implicitly create the role
        MemberService.AssignRoles(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");

        Assert.That(membersInRole.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Remove_Members_From_Roles_With_Member_Id()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        MemberService.AssignRoles(new[] { member1.Id, member2.Id }, new[] { "MyTestRole1", "MyTestRole2" });

        MemberService.DissociateRoles(new[] { member1.Id }, new[] { "MyTestRole1" });
        MemberService.DissociateRoles(new[] { member1.Id, member2.Id }, new[] { "MyTestRole2" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");
        Assert.That(membersInRole.Count(), Is.EqualTo(1));
        membersInRole = MemberService.GetMembersInRole("MyTestRole2");
        Assert.That(membersInRole.Count(), Is.EqualTo(0));
    }

    [Test]
    public async Task Remove_Members_From_Roles_With_Member_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member1 = MemberBuilder.CreateSimpleMember(memberType, "test1", "test1@test.com", "pass", "test1");
        MemberService.Save(member1);
        var member2 = MemberBuilder.CreateSimpleMember(memberType, "test2", "test2@test.com", "pass", "test2");
        MemberService.Save(member2);

        MemberService.AssignRoles(new[] { member1.Username, member2.Username }, new[] { "MyTestRole1", "MyTestRole2" });

        MemberService.DissociateRoles(new[] { member1.Username }, new[] { "MyTestRole1" });
        MemberService.DissociateRoles(new[] { member1.Username, member2.Username }, new[] { "MyTestRole2" });

        var membersInRole = MemberService.GetMembersInRole("MyTestRole1");
        Assert.That(membersInRole.Count(), Is.EqualTo(1));
        membersInRole = MemberService.GetMembersInRole("MyTestRole2");
        Assert.That(membersInRole.Count(), Is.EqualTo(0));
    }

    [Test]
    public async Task Can_Delete_Member()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        MemberService.Delete(member);
        var deleted = MemberService.GetById(member.Id);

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
        MemberService.Save(member);

        // Inserting 2 external logins into the database.
        await using (var scope = ScopeProvider.CreateScope())
        {
            var database = ScopeAccessor.AmbientScope.Database;
            InsertLoginRecord(member, database, 1);
            InsertLoginRecord(member, database, 2);
            scope.Complete();
        }

        // Act
        MemberService.Delete(member);

        // Assert
        var deleted = MemberService.GetById(member.Id);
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
        MemberService.Save(member);

        var userGroupKey = Guid.NewGuid();
        int permissionsBefore;
        int granularPermissionsBefore;

        await using (IScope scope = ScopeProvider.CreateScope())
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

        MemberService.Delete(member);

        int permissionsAfter;
        int granularPermissionsAfter;
        await using (IScope scope = ScopeProvider.CreateScope())
        {
            permissionsAfter = CountPermissions(scope, UserGroup2PermissionDto.TableName, userGroupKey);
            granularPermissionsAfter = CountPermissions(scope, UserGroup2GranularPermissionDto.TableName, userGroupKey);
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(MemberService.GetById(member.Id), Is.Null);
            Assert.That(permissionsBefore, Is.EqualTo(1));
            Assert.That(granularPermissionsBefore, Is.EqualTo(1));
            Assert.That(permissionsAfter, Is.EqualTo(permissionsBefore));
            Assert.That(granularPermissionsAfter, Is.EqualTo(granularPermissionsBefore));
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
        MemberService.Save(member);
        IMember member2 =
            MemberBuilder.CreateSimpleMember(memberType, "test", "test2@test.com", "pass", "test2@test.com");
        MemberService.Save(member2);

        Assert.That(MemberService.Exists("test"), Is.True);
        Assert.That(MemberService.Exists("notFound"), Is.False);
        Assert.That(MemberService.Exists("test2@test.com"), Is.True);
    }

    [Test]
    public async Task Exists_By_Id()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        Assert.That(MemberService.Exists(member.Id), Is.True);
        Assert.That(MemberService.Exists(9876), Is.False);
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
        MemberService.Save(member);

        Assert.That(MemberService.GetByEmail(member.Email), Is.Not.Null);
        Assert.That(MemberService.GetByEmail("do@not.find"), Is.Null);
    }

    [Test]
    public async Task Get_Member_Name()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member =
            MemberBuilder.CreateSimpleMember(memberType, "Test Real Name", "test@test.com", "pass", "testUsername");
        MemberService.Save(member);

        Assert.That(member.Name, Is.EqualTo("Test Real Name"));
    }

    [Test]
    public async Task Get_By_Username()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        Assert.That(MemberService.GetByUsername(member.Username), Is.Not.Null);
        Assert.That(MemberService.GetByUsername("notFound"), Is.Null);
    }

    [Test]
    public async Task Get_By_Object_Id()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "test@test.com", "pass", "test");
        MemberService.Save(member);

        Assert.That(MemberService.GetById(member.Id), Is.Not.Null);
        Assert.That(MemberService.GetById(9876), Is.Null);
    }

    [Test]
    public async Task Get_All_Paged_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        var found = MemberService.GetAll(0, 2, out var totalRecs);

        Assert.That(found.Count(), Is.EqualTo(2));
        Assert.That(totalRecs, Is.EqualTo(10));
        Assert.That(found.First().Username, Is.EqualTo("test0"));
        Assert.That(found.Last().Username, Is.EqualTo("test1"));
    }

    [Test]
    public async Task Get_All_Paged_Members_With_Filter()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        var found = MemberService.GetAll(
            0,
            2,
            out var totalRecs,
            "username",
            Direction.Ascending,
            true,
            null,
            "Member No-");

        Assert.That(found.Count(), Is.EqualTo(2));
        Assert.That(totalRecs, Is.EqualTo(10));
        Assert.That(found.First().Username, Is.EqualTo("test0"));
        Assert.That(found.Last().Username, Is.EqualTo("test1"));

        found = MemberService.GetAll(0, 2, out totalRecs, "username", Direction.Ascending, true, null, "Member No-5");

        Assert.That(found.Count(), Is.EqualTo(1));
        Assert.That(totalRecs, Is.EqualTo(1));
        Assert.That(found.First().Username, Is.EqualTo("test5"));
    }

    [Test]
    public async Task Can_Get_All_Members_Paged_With_Non_Zero_Skip()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        var found = MemberService.GetAll(
            skip: 2,
            take: 2,
            out var totalRecs,
            "username",
            Direction.Ascending,
            memberType.Alias);

        Assert.That(found.Count(), Is.EqualTo(2));
        Assert.That(totalRecs, Is.EqualTo(10));
        Assert.That(found.First().Username, Is.EqualTo("test2"));
        Assert.That(found.Last().Username, Is.EqualTo("test3"));
    }

    [Test]
    public async Task Find_By_Name_Starts_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "Bob", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindMembersByDisplayName("B", 0, 100, out var totalRecs);

        Assert.That(found.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Find_By_Email_Starts_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // don't find this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByEmail("tes", 0, 100, out var totalRecs);

        Assert.That(found.Count(), Is.EqualTo(10));
    }

    [Test]
    public async Task Find_By_Email_Ends_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByEmail("test.com", 0, 100, out var totalRecs, StringPropertyMatchType.EndsWith);

        Assert.That(found.Count(), Is.EqualTo(11));
    }

    [Test]
    public async Task Find_By_Email_Contains()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByEmail("test", 0, 100, out var totalRecs, StringPropertyMatchType.Contains);

        Assert.That(found.Count(), Is.EqualTo(11));
    }

    [Test]
    public async Task Find_By_Email_Exact()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByEmail(
            "hello@test.com",
            0,
            100,
            out var totalRecs,
            StringPropertyMatchType.Exact);

        Assert.That(found.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Find_By_Login_Starts_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // don't find this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByUsername("tes", 0, 100, out var totalRecs);

        Assert.That(found.Count(), Is.EqualTo(10));
    }

    [Test]
    public async Task Find_By_Login_Ends_With()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByUsername("llo", 0, 100, out var totalRecs, StringPropertyMatchType.EndsWith);

        Assert.That(found.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Find_By_Login_Contains()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // include this
        var customMember =
            MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hellotest");
        MemberService.Save(customMember);

        var found = MemberService.FindByUsername("test", 0, 100, out var totalRecs, StringPropertyMatchType.Contains);

        Assert.That(found.Count(), Is.EqualTo(11));
    }

    [Test]
    public async Task Find_By_Login_Exact()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);

        // include this
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.FindByUsername("hello", 0, 100, out var totalRecs, StringPropertyMatchType.Exact);

        Assert.That(found.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Count_All_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10);
        MemberService.Save(members);
        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.GetCount(MemberCountType.All);

        Assert.That(found, Is.EqualTo(11));
    }

    [Test]
    public async Task Count_All_Locked_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members =
            MemberBuilder.CreateMultipleSimpleMembers(memberType, 10, (i, member) => member.IsLockedOut = i % 2 == 0);
        MemberService.Save(members);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        customMember.IsLockedOut = true;
        MemberService.Save(customMember);

        var found = MemberService.GetCount(MemberCountType.LockedOut);

        Assert.That(found, Is.EqualTo(6));
    }

    [Test]
    public async Task Count_All_Approved_Members()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var members =
            MemberBuilder.CreateMultipleSimpleMembers(memberType, 10, (i, member) => member.IsApproved = i % 2 == 0);
        MemberService.Save(members);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        customMember.IsApproved = false;
        MemberService.Save(customMember);

        var found = MemberService.GetCount(MemberCountType.Approved);

        Assert.That(found, Is.EqualTo(5));
    }

    [Test]
    public async Task Setting_Property_On_Built_In_Member_Property_When_Property_Doesnt_Exist_On_Type_Is_Ok()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        memberType.RemovePropertyType(Constants.Conventions.Member.Comments);
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        Assert.That(memberType.PropertyTypes.Any(x => x.Alias == Constants.Conventions.Member.Comments), Is.False);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");

        // this should not throw an exception
        customMember.Comments = "hello world";
        MemberService.Save(customMember);

        var found = MemberService.GetById(customMember.Id);

        Assert.That(found.Comments.IsNullOrWhiteSpace(), Is.True);
    }

    [Test]
    public async Task New_Member_Approved_By_Default()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        var customMember = MemberBuilder.CreateSimpleMember(memberType, "hello", "hello@test.com", "hello", "hello");
        MemberService.Save(customMember);

        var found = MemberService.GetById(customMember.Id);

        Assert.That(found.IsApproved, Is.True);
    }

    [Test]
    public async Task Can_CreateWithIdentity()
    {
        // Arrange
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var username = Path.GetRandomFileName();

        // Act
        var member = MemberService.CreateMemberWithIdentity(
            username,
            $"{username}@domain.email",
            Path.GetFileNameWithoutExtension(username),
            memberType);
        var found = MemberService.GetById(member.Id);

        // Assert
        Assert.That(member, Is.Not.Null, "Verifying a member instance has been created");
        Assert.That(found, Is.Not.Null, "Verifying the created member instance has been retrieved");
        Assert.That(found?.Name, Is.EqualTo(member?.Name), "Verifying the retrieved member instance has the expected name");
    }

    [Test]
    public async Task Can_Get_Multiple_By_Key()
    {
        var memberType = MemberTypeService.Get("member");
        IMember memberA = new Member("aname", "a@email", "ausername", "arawpassword", memberType, true);
        MemberService.Save(memberA);

        IMember memberB = new Member("bname", "b@email", "busername", "brawpassword", memberType, true);
        MemberService.Save(memberB);

        IMember memberC = new Member("cname", "c@email", "cusername", "crawpassword", memberType, true);
        MemberService.Save(memberC);

        var members = (await MemberService.GetByKeysAsync(memberA.Key, memberB.Key, memberC.Key)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(members, Has.Length.EqualTo(3));
            Assert.That(members.Select(m => m.Key).ToArray(), Is.EquivalentTo(new[] { memberA.Key, memberB.Key, memberC.Key }));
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
        MemberService.Save(member1);

        IMember member2 = MemberBuilder.CreateSimpleMember(alphaType, "Alice", "mike@test.com", "pass", "user_charlie");
        MemberService.Save(member2);

        IMember member3 = MemberBuilder.CreateSimpleMember(alphaType, "Bob", "anna@test.com", "pass", "user_alice");
        MemberService.Save(member3);

        var filter = new MemberFilter();

        // Sort by name ascending: Alice, Bob, Charlie
        var result = await MemberService.FilterAsync(filter, "name", Direction.Ascending, skip: 0, take: 10);
        Assert.That(result.Total, Is.EqualTo(3));
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Alice", "Bob", "Charlie" }));

        // Sort by name descending: Charlie, Bob, Alice
        result = await MemberService.FilterAsync(filter, "name", Direction.Descending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Charlie", "Bob", "Alice" }));

        // Sort by username ascending: user_alice (Bob), user_bob (Charlie), user_charlie (Alice)
        result = await MemberService.FilterAsync(filter, "username", Direction.Ascending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Bob", "Charlie", "Alice" }));

        // Sort by username descending: user_charlie (Alice), user_bob (Charlie), user_alice (Bob)
        result = await MemberService.FilterAsync(filter, "username", Direction.Descending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Alice", "Charlie", "Bob" }));

        // Sort by email ascending: anna (Bob), mike (Alice), zara (Charlie)
        result = await MemberService.FilterAsync(filter, "email", Direction.Ascending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Bob", "Alice", "Charlie" }));

        // Sort by email descending: zara (Charlie), mike (Alice), anna (Bob)
        result = await MemberService.FilterAsync(filter, "email", Direction.Descending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Charlie", "Alice", "Bob" }));

        // Sort by memberType ascending: Alpha (Alice, Bob) before Beta (Charlie), secondary sort by name ascending
        result = await MemberService.FilterAsync(filter, "memberType", Direction.Ascending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Alice", "Bob", "Charlie" }));

        // Sort by memberType descending: Beta (Charlie) before Alpha (Alice, Bob), secondary sort by name descending
        result = await MemberService.FilterAsync(filter, "memberType", Direction.Descending, skip: 0, take: 10);
        Assert.That(result.Items.Select(m => m.Name).ToArray(), Is.EqualTo(new[] { "Charlie", "Bob", "Alice" }));
    }

    [Test]
    public async Task Can_FilterAsync_With_Combined_MemberType_And_MemberGroup()
    {
        // Create a member type.
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        // Create two members of that type.
        IMember member1 = MemberBuilder.CreateSimpleMember(memberType, "Alice", "alice@test.com", "pass", "alice");
        MemberService.Save(member1);

        IMember member2 = MemberBuilder.CreateSimpleMember(memberType, "Bob", "bob@test.com", "pass", "bob");
        MemberService.Save(member2);

        // Create a member group and assign only the first member to it.
        MemberService.AddRole("Test Group");
        MemberService.AssignRoles([member1.Id], ["Test Group"]);

        // Filter by both member type ID and member group name — this previously caused
        // a SQL syntax error ("near INNER: syntax error") because a WHERE clause was
        // inserted between JOIN blocks.
        var filter = new MemberFilter
        {
            MemberTypeId = memberType.Key,
            MemberGroupName = "Test Group",
        };

        var result = await MemberService.FilterAsync(filter, "name", Direction.Ascending, skip: 0, take: 10);

        Assert.That(result.Total, Is.EqualTo(1));
        Assert.That(result.Items.First().Name, Is.EqualTo("Alice"));
    }
}
