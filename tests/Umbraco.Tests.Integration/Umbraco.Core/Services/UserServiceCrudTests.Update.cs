using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

internal sealed partial class UserServiceCrudTests
{
    private ISet<Guid> GetKeysFromIds(IEnumerable<int>? ids, UmbracoObjectTypes type)
    {
        IEnumerable<Guid>? keys = ids?
            .Select(x => EntityService.GetKey(x, type))
            .Where(x => x.Success)
            .Select(x => x.Result);

        return keys is null
            ? new HashSet<Guid>()
            : new HashSet<Guid>(keys);
    }

    private async Task<UserUpdateModel> MapUserToUpdateModel(IUser user)
    {
        var groups = await UserGroupService.GetAsync(user.Groups.Select(x => x.Id).ToArray());
        return new UserUpdateModel
        {
            ExistingUserKey = user.Key,
            Email = user.Email,
            Name = user.Name,
            UserName = user.Username,
            LanguageIsoCode = user.Language,
            ContentStartNodeKeys = GetKeysFromIds(user.StartContentIds, UmbracoObjectTypes.Document),
            MediaStartNodeKeys = GetKeysFromIds(user.StartMediaIds, UmbracoObjectTypes.Media),
            ElementStartNodeKeys = GetKeysFromIds(user.StartElementIds, UmbracoObjectTypes.ElementContainer),
            UserGroupKeys = groups.Select(x=>x.Key).ToHashSet(),
        };
    }

    private async Task<(UserUpdateModel updateModel, IUser createdUser)> CreateUserForUpdate(
        IUserService userService,
        string email = "test@test.com",
        string userName = "test@test.com")
    {
        var userGroup = await UserGroupService.GetAsync(Constants.Security.AdminGroupAlias);
        var createUserModel = new UserCreateModel
        {
            Email = email,
            UserName = userName,
            Name = "Test Mc. Gee",
            UserGroupKeys = new HashSet<Guid> { userGroup.Key }
        };

        var createExistingUser = await userService.CreateAsync(Constants.Security.SuperUserKey, createUserModel, true);

        Assert.That(createExistingUser.Success, Is.True);
        Assert.That(createExistingUser.Result.CreatedUser, Is.Not.Null);

        var savedUser = createExistingUser.Result.CreatedUser;
        var updateModel = await MapUserToUpdateModel(savedUser);
        return (updateModel, createExistingUser.Result.CreatedUser);
    }

    [Test]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task Cannot_Change_Email_When_Deny_Local_Login_Is_True(bool denyLocalLogin, bool shouldSucceed)
    {
        var localLoginSetting = new Mock<ILocalLoginSettingProvider>();
        localLoginSetting.Setup(x => x.HasDenyLocalLogin()).Returns(denyLocalLogin);

        var userService = CreateUserService(
            localLoginSettingProvider: localLoginSetting.Object,
            securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, _) = await CreateUserForUpdate(userService);

        var updatedEmail = "updated@email.com";
        updateModel.Email = updatedEmail;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        if (shouldSucceed is false)
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(UserOperationStatus.EmailCannotBeChanged));
            return;
        }

        Assert.That(result.Success, Is.True);
        // We'll get the user again to ensure that the changes has been persisted
        var updatedUser = await userService.GetAsync(result.Result.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.Email, Is.EqualTo(updatedEmail));
    }

    [Test]
    [TestCase("same@email.com", "same@email.com", true)]
    [TestCase("different@email.com", "another@email.com", false)]
    [TestCase("notAnEmail", "some@email.com", false)]
    public async Task UserName_And_Email_Must_Be_same_When_UserNameIsEmail_Equals_True(string userName, string email, bool shouldSucceed)
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = true });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);

        updateModel.UserName = userName;
        updateModel.Email = email;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        if (shouldSucceed is false)
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(UserOperationStatus.UserNameIsNotEmail));
            return;
        }

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.Username, Is.EqualTo(userName));
        Assert.That(updatedUser.Email, Is.EqualTo(email));
    }

    [Test]
    public async Task Can_Update_User_Name()
    {
        const string userName = "UpdateUserName";
        const string name = "UpdatedName";
        const string email = "update@email.com";
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);

        updateModel.UserName = userName;
        updateModel.Email = email;
        updateModel.Name = name;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.Multiple(() =>
        {
            Assert.That(updatedUser, Is.Not.Null);
            Assert.That(updatedUser.Username, Is.EqualTo(userName));
            Assert.That(updatedUser.Email, Is.EqualTo(email));
            Assert.That(updatedUser.Name, Is.EqualTo(name));
        });
    }

    [TestCase("", true)]
    [TestCase("abcdefghijklmnopqrstuvwxyz@.", false)]
    public async Task User_Name_Characters_Are_Validated_Unless_Allowed_Characters_Is_Empty(string allowedUserNameCharacters, bool shouldSucceed)
    {
        const string userName = "tëst!#";
        var userService = CreateUserService(securitySettings: new SecuritySettings
        {
            UsernameIsEmail = false,
            AllowedUserNameCharacters = allowedUserNameCharacters,
        });

        var (updateModel, _) = await CreateUserForUpdate(userService);
        updateModel.UserName = userName;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        if (shouldSucceed is false)
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(UserOperationStatus.InvalidUserName));
            return;
        }

        Assert.That(result.Success, Is.True);
        Assert.That(result.Result!.Username, Is.EqualTo(userName));
    }

    [Test]
    public async Task Cannot_Update_User_To_Have_No_Groups()
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);

        updateModel.UserGroupKeys.Clear();

        var updateAttempt = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(updateAttempt.Success, Is.False);
        Assert.That(updateAttempt.Status, Is.EqualTo(UserOperationStatus.NoUserGroup));
    }

    [Test]
    public async Task Cannot_Change_Email_To_Duplicate_Email_On_Update()
    {
        var userService = CreateUserService();

        var userGroup = await UserGroupService.GetAsync(Constants.Security.AdminGroupAlias);
        var email = "thiswillbe@duplicate.com";
        var createModel = new UserCreateModel
        {
            Email = email,
            UserName = email,
            Name = "Test Mc. Gee",
            UserGroupKeys = new HashSet<Guid> { userGroup.Key }
        };

        var createExisting = await userService.CreateAsync(Constants.Security.SuperUserKey, createModel, true);

        Assert.That(createExisting.Success, Is.True);

        var (updateModel, _) = await CreateUserForUpdate(userService);

        updateModel.Email = email;
        updateModel.UserName = email;

        var updateAttempt = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(updateAttempt.Success, Is.False);
        Assert.That(updateAttempt.Status, Is.EqualTo(UserOperationStatus.DuplicateEmail));
    }

    [Test]
    [TestCase("TestUser", "test@user.com", "TestUser", "another@email.com")]
    [TestCase("test@email.com", "test@email.com", "test@email.com", "different@email.com")]
    [TestCase("SomeName", "test@email.com", "test@email.com", "different@email.com")]
    public async Task Cannot_Change_User_Name_To_Duplicate_UserName(string existingUserName, string existingEmail, string updateUserName, string updateEmail)
    {
        // We also ensure that your username cannot be the same as another users email.
        var userService = CreateUserService(new SecuritySettings { UsernameIsEmail = false });
        var userGroup = await UserGroupService.GetAsync(Constants.Security.AdminGroupAlias);

        var createModel = new UserCreateModel
        {
            Email = existingEmail,
            UserName = existingUserName,
            Name = "Test Mc. Gee",
            UserGroupKeys = new HashSet<Guid> { userGroup.Key }
        };

        var createExisting = await userService.CreateAsync(Constants.Security.SuperUserKey, createModel, true);
        Assert.That(createExisting.Success, Is.True);

        var (updateModel, _) = await CreateUserForUpdate(userService);

        updateModel.Email = updateEmail;
        updateModel.UserName = updateUserName;

        var updateAttempt = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);
        Assert.That(updateAttempt.Success, Is.False);
        Assert.That(updateAttempt.Status, Is.EqualTo(UserOperationStatus.DuplicateUserName));
    }

    [Test]
    [TestCase("en-US", true)]
    [TestCase("Very much not an ISO Code (:", false)]
    [TestCase("da-ZA", false)]
    public async Task Iso_Code_Is_Validated(string isoCode, bool shouldSucceed)
    {
        var userService = CreateUserService();

        var (updateModel, _) = await CreateUserForUpdate(userService);

        updateModel.LanguageIsoCode = isoCode;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        if (shouldSucceed is false)
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(UserOperationStatus.InvalidIsoCode));
            return;
        }

        Assert.That(result.Success, Is.True);
        // We'll get the user again to ensure that the changes has been persisted
        var updatedUser = await userService.GetAsync(result.Result.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.Language, Is.EqualTo(isoCode));
    }

    // todo Ideally we would test content and media separately and together (Introduce Testcases for switching permutations)
    [Test]
    public async Task Can_Assign_User_Start_Nodes()
    {
        var contentService = GetRequiredService<IContentService>();
        var mediaService = GetRequiredService<IMediaService>();
        var elementContainerService = GetRequiredService<IElementContainerService>();
        var contentStartNode = contentService.GetRootContent().First();
        var mediaStartNode = mediaService.CreateMediaWithIdentity("test", -1, "Image");
        var elementContainerResult = await elementContainerService.CreateAsync(null, "TestElementFolder", null, Constants.Security.SuperUserKey);
        Assert.That(elementContainerResult.Success, Is.True);
        var elementContainer = elementContainerResult.Result!;

        var blueprintContainerService = GetRequiredService<IContentBlueprintContainerService>();
        var blueprintContainerResult = await blueprintContainerService.CreateAsync(null, "TestBlueprintFolder", null, Constants.Security.SuperUserKey);
        Assert.That(blueprintContainerResult.Success, Is.True);
        var blueprintContainer = blueprintContainerResult.Result!;

        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);
        updateModel.ContentStartNodeKeys = new HashSet<Guid> { contentStartNode.Key };
        updateModel.MediaStartNodeKeys = new HashSet<Guid> { mediaStartNode.Key };
        updateModel.ElementStartNodeKeys = new HashSet<Guid> { elementContainer.Key };
        updateModel.DocumentBlueprintStartNodeKeys = new HashSet<Guid> { blueprintContainer.Key };

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);

        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds.Length, Is.EqualTo(1));
        Assert.That(updatedUser.StartContentIds.First(), Is.EqualTo(contentStartNode.Id));
        Assert.That(updatedUser.StartMediaIds, Is.Not.Null);
        Assert.That(updatedUser.StartMediaIds.Length, Is.EqualTo(1));
        Assert.That(updatedUser.StartMediaIds.First(), Is.EqualTo(mediaStartNode.Id));
        Assert.That(updatedUser.StartElementIds, Is.Not.Null);
        Assert.That(updatedUser.StartElementIds.Length, Is.EqualTo(1));
        Assert.That(updatedUser.StartElementIds.First(), Is.EqualTo(elementContainer.Id));
        Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Not.Null);
        Assert.That(updatedUser.StartDocumentBlueprintIds.Length, Is.EqualTo(1));
        Assert.That(updatedUser.StartDocumentBlueprintIds.First(), Is.EqualTo(blueprintContainer.Id));
    }

    [TestCase(false, false, false, false)]
    [TestCase(false, true, false, false)]
    [TestCase(true, false, false, false)]
    [TestCase(true, true, false, false)]
    [TestCase(false, false, true, false)]
    [TestCase(false, false, false, true)]
    [TestCase(true, true, true, true)]
    public async Task Can_Assign_Root_As_User_Start_Node(
        bool contentRootAccess,
        bool mediaRootAccess,
        bool elementRootAccess,
        bool documentBlueprintRootAccess)
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);
        updateModel.HasContentRootAccess = contentRootAccess;
        updateModel.HasMediaRootAccess = mediaRootAccess;
        updateModel.HasElementRootAccess = elementRootAccess;
        updateModel.HasDocumentBlueprintRootAccess = documentBlueprintRootAccess;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);

        Assert.That(updatedUser.StartContentIds, Is.Not.Null);
        if (contentRootAccess)
        {
            Assert.That(updatedUser.StartContentIds.Length, Is.EqualTo(1));
            Assert.That(updatedUser.StartContentIds.First(), Is.EqualTo(Constants.System.Root));
        }
        else
        {
            Assert.That(updatedUser.StartContentIds, Is.Empty);
        }

        Assert.That(updatedUser.StartMediaIds, Is.Not.Null);
        if (mediaRootAccess)
        {
            Assert.That(updatedUser.StartMediaIds.Length, Is.EqualTo(1));
            Assert.That(updatedUser.StartMediaIds.First(), Is.EqualTo(Constants.System.Root));
        }
        else
        {
            Assert.That(updatedUser.StartMediaIds, Is.Empty);
        }

        Assert.That(updatedUser.StartElementIds, Is.Not.Null);
        if (elementRootAccess)
        {
            Assert.That(updatedUser.StartElementIds.Length, Is.EqualTo(1));
            Assert.That(updatedUser.StartElementIds.First(), Is.EqualTo(Constants.System.Root));
        }
        else
        {
            Assert.That(updatedUser.StartElementIds, Is.Empty);
        }

        Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Not.Null);
        if (documentBlueprintRootAccess)
        {
            Assert.That(updatedUser.StartDocumentBlueprintIds.Length, Is.EqualTo(1));
            Assert.That(updatedUser.StartDocumentBlueprintIds.First(), Is.EqualTo(Constants.System.Root));
        }
        else
        {
            Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Empty);
        }
    }

    // todo Ideally we would test content and media separately and together (Introduce Testcases for switching permutations)
    [Test]
    public async Task Can_Unassign_User_Start_Nodes()
    {
        var contentService = GetRequiredService<IContentService>();
        var mediaService = GetRequiredService<IMediaService>();
        var elementContainerService = GetRequiredService<IElementContainerService>();
        var contentStartNode = contentService.GetRootContent().First();
        var mediaStartNode = mediaService.CreateMediaWithIdentity("test", -1, "Image");

        var elementContainerResult = await elementContainerService.CreateAsync(null, "TestElementFolder", null, Constants.Security.SuperUserKey);
        Assert.That(elementContainerResult.Success, Is.True);
        var elementContainer = elementContainerResult.Result!;

        var blueprintContainerService = GetRequiredService<IContentBlueprintContainerService>();
        var blueprintContainerResult = await blueprintContainerService.CreateAsync(null, "TestBlueprintFolder", null, Constants.Security.SuperUserKey);
        Assert.That(blueprintContainerResult.Success, Is.True);
        var blueprintContainer = blueprintContainerResult.Result!;

        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);
        updateModel.ContentStartNodeKeys = new HashSet<Guid> { contentStartNode.Key };
        updateModel.MediaStartNodeKeys = new HashSet<Guid> { mediaStartNode.Key };
        updateModel.ElementStartNodeKeys = new HashSet<Guid> { elementContainer.Key };
        updateModel.DocumentBlueprintStartNodeKeys = new HashSet<Guid> { blueprintContainer.Key };

        await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds!, Is.Not.Empty);
        Assert.That(updatedUser.StartMediaIds!, Is.Not.Empty);
        Assert.That(updatedUser.StartElementIds!, Is.Not.Empty);
        Assert.That(updatedUser.StartDocumentBlueprintIds!, Is.Not.Empty);

        updateModel = await MapUserToUpdateModel(updatedUser);
        updateModel.ContentStartNodeKeys = new HashSet<Guid>();
        updateModel.MediaStartNodeKeys = new HashSet<Guid>();
        updateModel.ElementStartNodeKeys = new HashSet<Guid>();
        updateModel.DocumentBlueprintStartNodeKeys = new HashSet<Guid>();

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(result.Success, Is.True);
        updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);

        Assert.That(updatedUser.StartContentIds, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds, Is.Empty);

        Assert.That(updatedUser.StartMediaIds, Is.Not.Null);
        Assert.That(updatedUser.StartMediaIds, Is.Empty);

        Assert.That(updatedUser.StartElementIds, Is.Not.Null);
        Assert.That(updatedUser.StartElementIds, Is.Empty);

        Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Not.Null);
        Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Empty);
    }

    // todo Ideally we would test content and media separately and together (Introduce Testcases for switching permutations)
    [Test]
    public async Task Can_Unassign_Root_As_User_Start_Node()
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        var (updateModel, createdUser) = await CreateUserForUpdate(userService);
        updateModel.HasContentRootAccess = true;
        updateModel.HasMediaRootAccess = true;
        updateModel.HasElementRootAccess = true;
        updateModel.HasDocumentBlueprintRootAccess = true;

        await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds!, Is.Not.Empty);
        Assert.That(updatedUser.StartMediaIds!, Is.Not.Empty);
        Assert.That(updatedUser.StartElementIds!, Is.Not.Empty);

        updateModel = await MapUserToUpdateModel(updatedUser);
        updateModel.HasContentRootAccess = false;
        updateModel.HasMediaRootAccess = false;
        updateModel.HasElementRootAccess = false;
        updateModel.HasDocumentBlueprintRootAccess = false;

        var result = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);

        Assert.That(result.Success, Is.True);
        updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);

        Assert.That(updatedUser.StartContentIds, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds, Is.Empty);

        Assert.That(updatedUser.StartMediaIds, Is.Not.Null);
        Assert.That(updatedUser.StartMediaIds, Is.Empty);

        Assert.That(updatedUser.StartElementIds, Is.Not.Null);
        Assert.That(updatedUser.StartElementIds, Is.Empty);

        Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Not.Null);
        Assert.That(updatedUser.StartDocumentBlueprintIds, Is.Empty);
    }

    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(false, false, true)]
    public async Task Cannot_Assign_Root_As_User_Start_Node_Without_Root_Access(bool contentRootAccess, bool mediaRootAccess, bool elementRootAccess)
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });
        var (performingUser, updateModel, targetUser) = await CreateRestrictedUserAndTargetUser(userService);
        updateModel.HasContentRootAccess = contentRootAccess;
        updateModel.HasMediaRootAccess = mediaRootAccess;
        updateModel.HasElementRootAccess = elementRootAccess;

        var result = await userService.UpdateAsync(performingUser.Key, updateModel);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(UserOperationStatus.Unauthorized));
        var updatedUser = await userService.GetAsync(targetUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds!, Is.Empty);
        Assert.That(updatedUser.StartMediaIds!, Is.Empty);
        Assert.That(updatedUser.StartElementIds!, Is.Empty);
    }

    [Test]
    public async Task Cannot_Assign_User_Element_Start_Node_Outside_Own_Start_Nodes()
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });
        var (performingUser, updateModel, targetUser) = await CreateRestrictedUserAndTargetUser(userService);
        var deniedElementFolder = await CreateElementFolderAsync("denied", null);
        updateModel.ElementStartNodeKeys = new HashSet<Guid> { deniedElementFolder.Key };

        var result = await userService.UpdateAsync(performingUser.Key, updateModel);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(UserOperationStatus.Unauthorized));
        var updatedUser = await userService.GetAsync(targetUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartElementIds!, Is.Empty);
    }

    [Test]
    public async Task Can_Assign_User_Element_Start_Node_Within_Own_Start_Nodes()
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });
        var (performingUser, updateModel, targetUser) = await CreateRestrictedUserAndTargetUser(userService);
        var restrictedGroup = await UserGroupService.GetAsync("restricted");
        var allowedElementFolderChild = await CreateElementFolderAsync("allowed child", EntityService.GetKey(restrictedGroup!.StartElementId!.Value, UmbracoObjectTypes.ElementContainer).Result);
        updateModel.ElementStartNodeKeys = new HashSet<Guid> { allowedElementFolderChild.Key };

        var result = await userService.UpdateAsync(performingUser.Key, updateModel);

        Assert.That(result.Success, Is.True, $"Could not update the user: {result.Status}");
        var updatedUser = await userService.GetAsync(targetUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartElementIds, Is.EqualTo(new[] { allowedElementFolderChild.Id }).AsCollection);
    }

    [Test]
    public async Task Can_Assign_User_Start_Nodes_Within_Own_Start_Nodes()
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });
        var (performingUser, updateModel, targetUser) = await CreateRestrictedUserAndTargetUser(userService);
        updateModel.ContentStartNodeKeys = new HashSet<Guid> { Subpage.Key };

        var result = await userService.UpdateAsync(performingUser.Key, updateModel);

        Assert.That(result.Success, Is.True, $"Could not update the user: {result.Status}");
        var updatedUser = await userService.GetAsync(targetUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.StartContentIds, Is.EqualTo(new[] { Subpage.Id }).AsCollection);
    }

    [TestCase(false, false)]
    [TestCase(true, true)]
    public async Task Cannot_Remove_Admin_Group_From_Only_Admin_User(bool createAdditionalAdminUser, bool expectSuccess)
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });

        if (createAdditionalAdminUser)
        {
            var (updateModel, _) = await CreateUserForUpdate(userService);
            updateModel.UserGroupKeys = new HashSet<Guid> { Constants.Security.AdminGroupKey };
            var updateResult = await userService.UpdateAsync(Constants.Security.SuperUserKey, updateModel);
            Assert.That(updateResult.Success, Is.True);
        }

        var adminUser = await userService.GetAsync(Constants.Security.SuperUserKey);
        var adminUserUpdateModel = await MapUserToUpdateModel(adminUser);
        adminUserUpdateModel.Email = "admin@test.com";
        adminUserUpdateModel.UserGroupKeys = new HashSet<Guid> { Constants.Security.EditorGroupKey };
        var adminUserUpdateResult = await userService.UpdateAsync(Constants.Security.SuperUserKey, adminUserUpdateModel);

        if (expectSuccess)
        {
            Assert.That(adminUserUpdateResult.Success, Is.True);
        }
        else
        {
            Assert.That(adminUserUpdateResult.Success, Is.False);
            Assert.That(adminUserUpdateResult.Status, Is.EqualTo(UserOperationStatus.AdminUserGroupMustNotBeEmpty));
        }
    }

    [Test]
    public async Task Can_Update_User_Profile()
    {
        var userService = CreateUserService();
        var (_, createdUser) = await CreateUserForUpdate(userService);
        var model = new UserUpdateProfileModel
        {
            LanguageIsoCode = "da"
        };

        var result = await userService.UpdateProfileAsync(createdUser.Key, model);

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.Language, Is.EqualTo("da"));
    }

    [Test]
    public async Task Can_Only_Update_Profile_Language_Other_Fields_Remain_Unchanged()
    {
        var userService = CreateUserService(securitySettings: new SecuritySettings { UsernameIsEmail = false });
        var (_, createdUser) = await CreateUserForUpdate(userService);
        var model = new UserUpdateProfileModel
        {
            LanguageIsoCode = "da",
        };

        var result = await userService.UpdateProfileAsync(createdUser.Key, model);

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(updatedUser.Language, Is.EqualTo("da"));
            Assert.That(updatedUser.Email, Is.EqualTo(createdUser.Email));
            Assert.That(updatedUser.Username, Is.EqualTo(createdUser.Username));
            Assert.That(updatedUser.Name, Is.EqualTo(createdUser.Name));
        });
    }

    [TestCase("en-US", true)]
    [TestCase("Not an ISO Code (:", false)]
    public async Task Profile_Iso_Code_Is_Validated(string isoCode, bool shouldSucceed)
    {
        var userService = CreateUserService();
        var (_, createdUser) = await CreateUserForUpdate(userService);
        var model = new UserUpdateProfileModel
        {
            LanguageIsoCode = isoCode,
        };

        var result = await userService.UpdateProfileAsync(createdUser.Key, model);

        if (shouldSucceed is false)
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(UserOperationStatus.InvalidIsoCode));
            return;
        }

        Assert.That(result.Success, Is.True);
        var updatedUser = await userService.GetAsync(createdUser.Key);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser.Language, Is.EqualTo(isoCode));
    }

    private async Task<EntityContainer> CreateElementFolderAsync(string name, Guid? parentKey)
    {
        var result = await GetRequiredService<IElementContainerService>().CreateAsync(null, name, parentKey, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, $"Could not create the element folder: {result.Status}");
        return result.Result!;
    }

    private async Task<(IUser PerformingUser, UserUpdateModel UpdateModel, IUser TargetUser)> CreateRestrictedUserAndTargetUser(IUserService userService)
    {
        var mediaService = GetRequiredService<IMediaService>();
        var mediaStartNode = mediaService.CreateMediaWithIdentity("restricted", Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
        var elementStartNode = await CreateElementFolderAsync("restricted", null);

        IUserGroup userGroup = new UserGroup(ShortStringHelper)
        {
            Alias = "restricted",
            Name = "Restricted",
            StartContentId = Textpage.Id,
            StartMediaId = mediaStartNode.Id,
            StartElementId = elementStartNode.Id,
        };
        userGroup.AddAllowedSection(Constants.Applications.Content);
        userGroup.AddAllowedSection(Constants.Applications.Media);
        userGroup.AddAllowedSection(Constants.Applications.Users);
        var userGroupResult = await UserGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
        Assert.That(userGroupResult.Success, Is.True, $"Could not create the user group: {userGroupResult.Status}");

        async Task<IUser> CreateUser(string name)
        {
            var createResult = await userService.CreateAsync(
                Constants.Security.SuperUserKey,
                new UserCreateModel
                {
                    Email = $"{name}@test.com",
                    UserName = name,
                    Name = name,
                    UserGroupKeys = new HashSet<Guid> { userGroupResult.Result.Key },
                },
                true);
            Assert.That(createResult.Success, Is.True, $"Could not create the user: {createResult.Status}");
            return createResult.Result.CreatedUser!;
        }

        var performingUser = await CreateUser("performing");
        var targetUser = await CreateUser("target");

        return (performingUser, await MapUserToUpdateModel(targetUser), targetUser);
    }
}
