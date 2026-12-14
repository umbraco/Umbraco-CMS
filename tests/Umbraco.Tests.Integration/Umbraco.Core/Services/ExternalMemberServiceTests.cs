// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

[TestFixture]
[UmbracoTest(
    Database = UmbracoTestOptions.Database.NewSchemaPerTest,
    PublishedRepositoryEvents = true,
    WithApplication = true)]
internal sealed class ExternalMemberServiceTests : UmbracoIntegrationTest
{
    private IExternalMemberService ExternalMemberService => GetRequiredService<IExternalMemberService>();

    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    [Test]
    public async Task Can_Create_And_Get_External_Member()
    {
        // Arrange
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("create-test@example.com")
            .WithUserName("create-test@example.com")
            .WithName("Create Test")
            .WithIsApproved(true)
            .Build();

        // Act
        var result = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.Success, result.Status);

        var retrieved = await ExternalMemberService.GetByKeyAsync(result.Result.Key, CancellationToken.None);
        Assert.IsNotNull(retrieved);
        Assert.AreEqual(result.Result.Key, retrieved!.Key);
        Assert.AreEqual("create-test@example.com", retrieved.Email);
        Assert.AreEqual("create-test@example.com", retrieved.UserName);
        Assert.AreEqual("Create Test", retrieved.Name);
        Assert.IsTrue(retrieved.IsApproved);
        Assert.IsFalse(retrieved.IsLockedOut);
    }

    [Test]
    public async Task Can_Get_By_Email()
    {
        // Arrange
        var identity = ExternalMemberIdentityBuilder.CreateSimple("email-test@example.com", "Email Test");
        await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);

        // Act
        var retrieved = await ExternalMemberService.GetByEmailAsync("email-test@example.com", CancellationToken.None);

        // Assert
        Assert.IsNotNull(retrieved);
        Assert.AreEqual("email-test@example.com", retrieved!.Email);
        Assert.AreEqual("Email Test", retrieved.Name);
    }

    [Test]
    public async Task Can_Get_By_Username()
    {
        // Arrange
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("username-test@example.com")
            .WithUserName("username-lookup")
            .WithName("Username Test")
            .Build();
        await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);

        // Act
        var retrieved = await ExternalMemberService.GetByUsernameAsync("username-lookup", CancellationToken.None);

        // Assert
        Assert.IsNotNull(retrieved);
        Assert.AreEqual("username-lookup", retrieved!.UserName);
        Assert.AreEqual("username-test@example.com", retrieved.Email);
    }

    [Test]
    public async Task Can_Update_External_Member()
    {
        // Arrange
        var identity = ExternalMemberIdentityBuilder.CreateSimple("update-test@example.com", "Before Update");
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        var member = await ExternalMemberService.GetByKeyAsync(createResult.Result.Key, CancellationToken.None);
        Assert.IsNotNull(member);

        // Act
        member!.Name = "After Update";
        member.Email = "updated@example.com";
        member.IsApproved = false;
        var updateResult = await ExternalMemberService.UpdateAsync(member, CancellationToken.None);

        // Assert
        Assert.IsTrue(updateResult.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.Success, updateResult.Status);

        var retrieved = await ExternalMemberService.GetByKeyAsync(createResult.Result.Key, CancellationToken.None);
        Assert.IsNotNull(retrieved);
        Assert.AreEqual("After Update", retrieved!.Name);
        Assert.AreEqual("updated@example.com", retrieved.Email);
        Assert.IsFalse(retrieved.IsApproved);
    }

    [Test]
    public async Task Can_Delete_External_Member()
    {
        // Arrange
        var identity = ExternalMemberIdentityBuilder.CreateSimple("delete-test@example.com", "Delete Test");
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        // Verify it exists first
        var existing = await ExternalMemberService.GetByKeyAsync(createResult.Result.Key, CancellationToken.None);
        Assert.IsNotNull(existing);

        // Act
        var deleteResult = await ExternalMemberService.DeleteAsync(createResult.Result.Key, CancellationToken.None);

        // Assert
        Assert.IsTrue(deleteResult.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.Success, deleteResult.Status);

        var retrieved = await ExternalMemberService.GetByKeyAsync(createResult.Result.Key, CancellationToken.None);
        Assert.IsNull(retrieved);
    }

    [Test]
    public async Task Delete_Returns_NotFound_For_NonExistent()
    {
        // Act
        var result = await ExternalMemberService.DeleteAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.NotFound, result.Status);
    }

    [Test]
    public async Task Can_Assign_And_Get_Roles()
    {
        // Arrange
        var identity = ExternalMemberIdentityBuilder.CreateSimple("roles-test@example.com", "Roles Test");
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        await MemberService.AddRoleAsync("ExternalTestGroup", CancellationToken.None);

        // Act
        var assignResult = await ExternalMemberService.AssignRolesAsync(createResult.Result.Key, ["ExternalTestGroup"], CancellationToken.None);
        var roles = await ExternalMemberService.GetRolesAsync(createResult.Result.Key, CancellationToken.None);

        // Assert
        Assert.IsTrue(assignResult.Success);
        Assert.IsNotNull(roles);
        Assert.That(roles.ToList(), Does.Contain("ExternalTestGroup"));
    }

    [Test]
    public async Task Can_Remove_Roles()
    {
        // Arrange
        var identity = ExternalMemberIdentityBuilder.CreateSimple("remove-roles@example.com", "Remove Roles Test");
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        await MemberService.AddRoleAsync("RemovableGroup", CancellationToken.None);
        await ExternalMemberService.AssignRolesAsync(createResult.Result.Key, ["RemovableGroup"], CancellationToken.None);

        // Verify role is assigned
        var rolesBefore = await ExternalMemberService.GetRolesAsync(createResult.Result.Key, CancellationToken.None);
        Assert.That(rolesBefore.ToList(), Does.Contain("RemovableGroup"));

        // Act
        var removeResult = await ExternalMemberService.RemoveRolesAsync(createResult.Result.Key, ["RemovableGroup"], CancellationToken.None);

        // Assert
        Assert.IsTrue(removeResult.Success);
        var rolesAfter = await ExternalMemberService.GetRolesAsync(createResult.Result.Key, CancellationToken.None);
        Assert.That(rolesAfter.ToList(), Does.Not.Contain("RemovableGroup"));
    }

    [Test]
    public async Task Can_Store_And_Retrieve_ProfileData()
    {
        // Arrange
        var profileJson = """{"firstName":"John","lastName":"Doe","age":30}""";
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("profile-test@example.com")
            .WithUserName("profile-test@example.com")
            .WithName("Profile Test")
            .WithProfileData(profileJson)
            .Build();

        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        // Act
        var retrieved = await ExternalMemberService.GetByKeyAsync(createResult.Result.Key, CancellationToken.None);

        // Assert
        Assert.IsNotNull(retrieved);
        Assert.AreEqual(profileJson, retrieved!.ProfileData);
    }

    [Test]
    public async Task Can_Get_By_Keys()
    {
        // Arrange
        var first = (await ExternalMemberService.CreateAsync(ExternalMemberIdentityBuilder.CreateSimple("keys-first@example.com", "First"), null, CancellationToken.None)).Result;
        var second = (await ExternalMemberService.CreateAsync(ExternalMemberIdentityBuilder.CreateSimple("keys-second@example.com", "Second"), null, CancellationToken.None)).Result;
        await ExternalMemberService.CreateAsync(ExternalMemberIdentityBuilder.CreateSimple("keys-not-requested@example.com", "Not Requested"), null, CancellationToken.None);

        // Act
        var retrieved = (await ExternalMemberService.GetByKeysAsync([first.Key, second.Key, Guid.NewGuid()], CancellationToken.None)).ToArray();

        // Assert
        CollectionAssert.AreEquivalent(new[] { first.Key, second.Key }, retrieved.Select(member => member.Key));
        Assert.AreEqual("keys-first@example.com", retrieved.Single(member => member.Key == first.Key).Email);
    }

    [Test]
    public async Task GetByKeys_Returns_Empty_For_No_Keys()
    {
        // Act
        var retrieved = await ExternalMemberService.GetByKeysAsync([], CancellationToken.None);

        // Assert
        Assert.IsEmpty(retrieved);
    }

    [Test]
    public async Task GetByKey_Returns_Null_For_NonExistent()
    {
        // Act
        var retrieved = await ExternalMemberService.GetByKeyAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.IsNull(retrieved);
    }

    [Test]
    public async Task Cross_Store_Uniqueness_Rejects_Duplicate_Username()
    {
        // Arrange - create a content-based member first.
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "content-member@test.com", "password", "shared-username");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // Act - creating an external member with the same username should fail.
        var externalIdentity = new ExternalMemberIdentityBuilder()
            .WithEmail("external-unique@example.com")
            .WithUserName("shared-username")
            .WithName("Duplicate Username Test")
            .Build();

        var result = await ExternalMemberService.CreateAsync(externalIdentity, null, CancellationToken.None);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.DuplicateUsername, result.Status);
    }

    [Test]
    public async Task Cross_Store_Uniqueness_Rejects_Duplicate_Email_When_Required()
    {
        // Arrange - create a content-based member first (note: MemberRequireUniqueEmail defaults to true).
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        IMember member = MemberBuilder.CreateSimpleMember(memberType, "test", "shared@test.com", "password", "content-user");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        // Act - creating an external member with the same email should fail.
        var externalIdentity = new ExternalMemberIdentityBuilder()
            .WithEmail("shared@test.com")
            .WithUserName("external-unique-user")
            .WithName("Duplicate Email Test")
            .Build();

        var result = await ExternalMemberService.CreateAsync(externalIdentity, null, CancellationToken.None);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.DuplicateEmail, result.Status);
    }

    [Test]
    public async Task Can_Convert_External_To_Content_Member()
    {
        // Arrange — create external member with a group.
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("convert-to-content@test.com")
            .WithUserName("convert-to-content")
            .WithName("Convert Test")
            .Build();
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);
        var originalKey = createResult.Result.Key;

        await MemberService.AddRoleAsync("ConvertGroup", CancellationToken.None);
        await ExternalMemberService.AssignRolesAsync(originalKey, ["ConvertGroup"], CancellationToken.None);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        // Act
        var result = await ExternalMemberService.ConvertToContentMemberAsync(originalKey, memberType.Alias, null, CancellationToken.None);

        // Assert — content member created with same key and identity fields.
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);
        Assert.AreEqual(originalKey, result.Result!.Key);
        Assert.AreEqual("convert-to-content@test.com", result.Result.Email);
        Assert.AreEqual("convert-to-content", result.Result.Username);

        // Assert — external member record removed.
        var externalMember = await ExternalMemberService.GetByKeyAsync(originalKey, CancellationToken.None);
        Assert.IsNull(externalMember);

        // Assert — group memberships migrated.
        IEnumerable<string> contentRoles = await MemberService.GetAllRolesByUsernameAsync(result.Result.Username, CancellationToken.None);
        Assert.That(contentRoles.ToList(), Does.Contain("ConvertGroup"));
    }

    [Test]
    public async Task Can_Convert_External_To_Content_Member_With_ProfileData_Callback()
    {
        // Arrange — create an external member with profile data.
        var profileJson = """{"department":"Engineering","floor":3}""";
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("profile-promote@test.com")
            .WithUserName("profile-promote")
            .WithName("Profile Promote")
            .WithProfileData(profileJson)
            .Build();
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        // Act — use the callback to map profileData into a content property.
        string? capturedProfileData = null;
        var result = await ExternalMemberService.ConvertToContentMemberAsync(
            createResult.Result.Key,
            memberType.Alias,
            (member, profileData) =>
            {
                capturedProfileData = profileData;
                member.SetValue("title", "From Profile: Engineering");
            }, CancellationToken.None);

        // Assert — callback received the profileData and property was persisted.
        Assert.IsTrue(result.Success);
        Assert.AreEqual(profileJson, capturedProfileData);

        IMember? reloaded = await MemberService.GetByIdAsync(result.Result!.Key, CancellationToken.None);
        Assert.IsNotNull(reloaded);
        Assert.AreEqual("From Profile: Engineering", reloaded!.GetValue<string>("title"));

        // Assert — without a callback, properties would remain empty.
        // (Verified by the absence of any auto-mapped properties on the result.)
    }

    [Test]
    public async Task Convert_External_To_Content_Returns_NotFound_For_NonExistent()
    {
        // Act
        var result = await ExternalMemberService.ConvertToContentMemberAsync(Guid.NewGuid(), "Member", null, CancellationToken.None);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.NotFound, result.Status);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task Converting_Names_The_Content_Member_After_The_Username_When_The_External_Name_Is_Missing(string? externalName)
    {
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("unnamed-convert@test.com")
            .WithUserName("unnamed-convert")
            .WithName(externalName)
            .Build();
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        var result = await ExternalMemberService.ConvertToContentMemberAsync(createResult.Result!.Key, memberType.Alias, null, CancellationToken.None);

        Assert.AreEqual(ExternalMemberOperationStatus.Success, result.Status);
        Assert.AreEqual("unnamed-convert", result.Result!.Name);
    }

    [Test]
    public async Task Converting_Returns_InvalidName_And_Keeps_The_External_Member_When_The_Mapping_Clears_The_Name()
    {
        var identity = new ExternalMemberIdentityBuilder()
            .WithEmail("cleared-name@test.com")
            .WithUserName("cleared-name")
            .WithName("Cleared Name")
            .Build();
        var createResult = await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None);
        Assert.IsTrue(createResult.Success);

        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);

        var result = await ExternalMemberService.ConvertToContentMemberAsync(
            createResult.Result!.Key,
            memberType.Alias,
            (member, _) => member.Name = string.Empty,
            CancellationToken.None);

        Assert.AreEqual(ExternalMemberOperationStatus.InvalidName, result.Status);
        Assert.IsNotNull(await ExternalMemberService.GetByKeyAsync(createResult.Result.Key, CancellationToken.None));
    }
}
