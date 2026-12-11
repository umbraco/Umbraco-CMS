using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.UnitTests.TestHelpers;
using Umbraco.Cms.Tests.UnitTests.Umbraco.Core.ShortStringHelper;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Security;

[TestFixture]
public class MemberUserStoreTests
{
    private Mock<IMemberService> _mockMemberService;
    private Mock<IExternalMemberService> _mockExternalMemberService;
    private Mock<IIdKeyMap> _mockIdKeyMap;
    private Mock<IExternalLoginWithKeyService> _mockExternalLoginService;

    public MemberUserStore CreateSut(IUmbracoMapper? mapper = null)
    {
        _mockMemberService = new Mock<IMemberService>();
        _mockExternalMemberService = new Mock<IExternalMemberService>();
        _mockIdKeyMap = new Mock<IIdKeyMap>();
        _mockExternalLoginService = new Mock<IExternalLoginWithKeyService>();
        var mockScopeProvider = TestHelper.ScopeProvider;

        return new MemberUserStore(
            _mockMemberService.Object,
            mapper ?? new UmbracoMapper(new MapDefinitionCollection(() => new List<IMapDefinition>()), mockScopeProvider, NullLogger<UmbracoMapper>.Instance),
            mockScopeProvider,
            new IdentityErrorDescriber(),
            _mockExternalLoginService.Object,
            Mock.Of<ITwoFactorLoginService>(),
            Mock.Of<IPublishedMemberCache>(),
            _mockExternalMemberService.Object,
            _mockIdKeyMap.Object);
    }

    [Test]
    public async Task GivenISetNormalizedUserName_ThenIShouldGetASuccessResult()
    {
        // Arrange
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser { UserName = "MyName" };

        // Act
        await sut.SetNormalizedUserNameAsync(fakeUser, "NewName", CancellationToken.None);

        // Assert
        Assert.AreEqual("NewName", fakeUser.UserName);
        Assert.AreEqual("NewName", await sut.GetNormalizedUserNameAsync(fakeUser, CancellationToken.None));
    }

    [Test]
    public async Task GivenICreateUser_AndTheUserIsNull_ThenIShouldGetAFailedResultAsync()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var actual = await sut.CreateAsync(null);

        // Assert
        Assert.IsFalse(actual.Succeeded);
        Assert.IsTrue(actual.Errors.Any(x =>
            x.Code == "IdentityErrorUserStore" && x.Description == "Value cannot be null. (Parameter 'user')"));
        _mockMemberService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenICreateUser_AndTheUserDoesNotHaveIdentity_ThenIShouldGetAFailedResultAsync()
    {
        // Arrange
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser();

        IMemberType fakeMemberType = new MemberType(new MockShortStringHelper(), 77);
        var mockMember = Mock.Of<IMember>(m =>
            m.Name == "fakeName" &&
            m.Email == "fakeemail@umbraco.com" &&
            m.Username == "fakeUsername" &&
            m.RawPasswordValue == "fakePassword" &&
            m.ContentTypeAlias == fakeMemberType.Alias &&
            m.HasIdentity == false);

        _mockMemberService
            .Setup(x => x.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockMember);
        _mockMemberService
            .Setup(x => x.SaveAsync(mockMember, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));

        // Act
        var actual = await sut.CreateAsync(null);

        // Assert
        Assert.IsFalse(actual.Succeeded);
        Assert.IsTrue(actual.Errors.Any(x =>
            x.Code == "IdentityErrorUserStore" && x.Description == "Value cannot be null. (Parameter 'user')"));
        _mockMemberService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenICreateANewUser_AndTheUserIsPopulatedCorrectly_ThenIShouldGetASuccessResultAsync()
    {
        // Arrange
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser();

        IMemberType fakeMemberType = new MemberType(new MockShortStringHelper(), 77);
        var mockMember = Mock.Of<IMember>(m =>
            m.Name == "fakeName" &&
            m.Email == "fakeemail@umbraco.com" &&
            m.Username == "fakeUsername" &&
            m.RawPasswordValue == "fakePassword" &&
            m.Comments == "hello" &&
            m.ContentTypeAlias == fakeMemberType.Alias &&
            m.HasIdentity == true);

        _mockMemberService
            .Setup(x => x.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockMember);
        _mockMemberService
            .Setup(x => x.SaveAsync(mockMember, PublishNotificationSaveOptions.Saving, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));
        _mockMemberService
            .Setup(x => x.AssignRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(MemberRoleOperationStatus.Success));
        // Act
        var identityResult = await sut.CreateAsync(fakeUser, CancellationToken.None);

        // Assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());
        _mockMemberService.Verify(x =>
            x.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()));
        _mockMemberService.Verify(x => x.SaveAsync(mockMember, PublishNotificationSaveOptions.Saving, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task GivenIUpdateAUser_ThenIShouldGetASuccessResultAsync()
    {
        // Arrange
        var memberKey = new Guid("D2A9F7C4-6B1E-4E0A-9C55-3F8B7A21E6D0");
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser
        {
            Id = "123",
            Name = "fakeName",
            Email = "fakeemail@umbraco.com",
            UserName = "fakeUsername",
            Comments = "hello",
            LastLoginDate = DateTime.UtcNow,
            LastPasswordChangeDate = DateTime.UtcNow,
            EmailConfirmed = true,
            AccessFailedCount = 3,
            LockoutEnd = DateTime.UtcNow.AddDays(10),
            IsApproved = true,
            PasswordHash = "abcde",
            SecurityStamp = "abc",
        };
        fakeUser.Roles.Add(new IdentityUserRole<string> { RoleId = "role1", UserId = "123" });
        fakeUser.Roles.Add(new IdentityUserRole<string> { RoleId = "role2", UserId = "123" });

        IMemberType fakeMemberType = new MemberType(new MockShortStringHelper(), 77);
        var mockMember = Mock.Of<IMember>(m =>
            m.Id == 123 &&
            m.Key == memberKey &&
            m.Name == "a" &&
            m.Email == "a@b.com" &&
            m.Username == "c" &&
            m.RawPasswordValue == "d" &&
            m.Comments == "e" &&
            m.ContentTypeAlias == fakeMemberType.Alias &&
            m.HasIdentity == true &&
            m.EmailConfirmedDate == DateTime.MinValue &&
            m.FailedPasswordAttempts == 0 &&
            m.LastLockoutDate == DateTime.MinValue &&
            m.IsApproved == false &&
            m.RawPasswordValue == "xyz" &&
            m.SecurityStamp == "xyz");

        _mockMemberService
            .Setup(x => x.SaveAsync(mockMember, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));
        _mockIdKeyMap
            .Setup(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member))
            .ReturnsAsync(Attempt.Succeed(memberKey));
        _mockMemberService.Setup(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(mockMember);
        _mockMemberService
            .Setup(x => x.ReplaceRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(MemberRoleOperationStatus.Success));

        // Act
        var identityResult = await sut.UpdateAsync(fakeUser, CancellationToken.None);

        // Assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());

        Assert.AreEqual(fakeUser.Name, mockMember.Name);
        Assert.AreEqual(fakeUser.Email, mockMember.Email);
        Assert.AreEqual(fakeUser.UserName, mockMember.Username);
        Assert.AreEqual(fakeUser.Comments, mockMember.Comments);
        Assert.AreEqual(fakeUser.LastPasswordChangeDate, mockMember.LastPasswordChangeDate);
        Assert.AreEqual(fakeUser.LastLoginDate, mockMember.LastLoginDate);
        Assert.AreEqual(fakeUser.AccessFailedCount, mockMember.FailedPasswordAttempts);
        Assert.AreEqual(fakeUser.IsLockedOut, mockMember.IsLockedOut);
        Assert.AreEqual(fakeUser.IsApproved, mockMember.IsApproved);
        Assert.AreEqual(fakeUser.PasswordHash, mockMember.RawPasswordValue);
        Assert.AreEqual(fakeUser.SecurityStamp, mockMember.SecurityStamp);
        Assert.AreNotEqual(DateTime.MinValue, mockMember.EmailConfirmedDate.Value);

        _mockMemberService.Verify(x => x.SaveAsync(mockMember, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()));
        _mockIdKeyMap.Verify(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member));
        _mockMemberService.Verify(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>()));
        _mockMemberService.Verify(x => x.ReplaceRolesAsync(new[] { memberKey }, new[] { "role1", "role2" }, It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task GivenIUpdateAUsersLoginPropertiesOnly_ThenIShouldGetASuccessResultAsync()
    {
        // Arrange
        var memberKey = new Guid("7E3C1B58-0A4D-4F2B-8D6E-5C9A2F1B4E37");
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser
        {
            Id = "123",
            Name = "a",
            Email = "a@b.com",
            UserName = "c",
            Comments = "e",
            LastLoginDate = DateTime.UtcNow,
            SecurityStamp = "abc",
        };

        IMemberType fakeMemberType = new MemberType(new MockShortStringHelper(), 77);
        var mockMember = Mock.Of<IMember>(m =>
            m.Id == 123 &&
            m.Key == memberKey &&
            m.Name == "a" &&
            m.Email == "a@b.com" &&
            m.Username == "c" &&
            m.Comments == "e" &&
            m.ContentTypeAlias == fakeMemberType.Alias &&
            m.HasIdentity == true &&
            m.EmailConfirmedDate == DateTime.MinValue &&
            m.FailedPasswordAttempts == 0 &&
            m.LastLockoutDate == DateTime.MinValue &&
            m.IsApproved == false &&
            m.RawPasswordValue == "xyz" &&
            m.SecurityStamp == "xyz");

        _mockMemberService
            .Setup(x => x.UpdateLoginPropertiesAsync(mockMember, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));
        _mockIdKeyMap
            .Setup(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member))
            .ReturnsAsync(Attempt.Succeed(memberKey));
        _mockMemberService.Setup(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(mockMember);

        // Act
        var identityResult = await sut.UpdateAsync(fakeUser, CancellationToken.None);

        // Assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());

        Assert.AreEqual(fakeUser.Name, mockMember.Name);
        Assert.AreEqual(fakeUser.Email, mockMember.Email);
        Assert.AreEqual(fakeUser.UserName, mockMember.Username);
        Assert.AreEqual(fakeUser.Comments, mockMember.Comments);
        Assert.IsFalse(fakeUser.LastPasswordChangeDate.HasValue);
        Assert.AreEqual(fakeUser.LastLoginDate.Value, mockMember.LastLoginDate);
        Assert.AreEqual(fakeUser.AccessFailedCount, mockMember.FailedPasswordAttempts);
        Assert.AreEqual(fakeUser.IsLockedOut, mockMember.IsLockedOut);
        Assert.AreEqual(fakeUser.IsApproved, mockMember.IsApproved);
        Assert.AreEqual(fakeUser.SecurityStamp, mockMember.SecurityStamp);

        _mockMemberService.Verify(x => x.SaveAsync(mockMember, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()), Times.Never);
        _mockMemberService.Verify(x => x.UpdateLoginPropertiesAsync(mockMember, It.IsAny<CancellationToken>()));
        _mockIdKeyMap.Verify(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member));
        _mockMemberService.Verify(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task GivenIDeleteUser_AndTheUserIsNotPresent_ThenIShouldGetAFailedResultAsync()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var actual = await sut.DeleteAsync(null);

        // Assert
        Assert.IsTrue(actual.Succeeded == false);
        Assert.IsTrue(actual.Errors.Any(x =>
            x.Code == "IdentityErrorUserStore" && x.Description == "Value cannot be null. (Parameter 'user')"));
        _mockMemberService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenIDeleteUser_AndTheUserIsDeletedCorrectly_ThenIShouldGetASuccessResultAsync()
    {
        // Arrange
        var memberKey = new Guid("4B003A55-1DE9-4DEB-95A0-352FFC693D8F");
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser(777) { Key = memberKey };
        var fakeCancellationToken = CancellationToken.None;

        IMemberType fakeMemberType = new MemberType(new MockShortStringHelper(), 77);
        IMember mockMember = new Member(fakeMemberType)
        {
            Id = 777,
            Key = memberKey,
            Name = "fakeName",
            Email = "fakeemail@umbraco.com",
            Username = "fakeUsername",
            RawPasswordValue = "fakePassword",
        };

        _mockMemberService.Setup(x => x.GetByIdAsync(mockMember.Key, It.IsAny<CancellationToken>())).ReturnsAsync(mockMember);
        _mockMemberService
            .Setup(x => x.DeleteAsync(mockMember, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentDeleteOperationStatus.Success));

        // Act
        var identityResult = await sut.DeleteAsync(fakeUser, fakeCancellationToken);

        // Assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());
        _mockMemberService.Verify(x => x.GetByIdAsync(mockMember.Key, It.IsAny<CancellationToken>()));
        _mockMemberService.Verify(x => x.DeleteAsync(mockMember, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()));
        _mockMemberService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenAnExternalOnlyMember_WhenFindByEmail_ThenExternalMemberServiceIsUsed()
    {
        // Arrange
        var sut = CreateSut();
        var email = "external@test.com";
        _mockMemberService.Setup(x => x.GetByEmailAsync(email, It.IsAny<CancellationToken>())).ReturnsAsync((IMember?)null);

        var externalMember = new ExternalMemberIdentity
        {
            Id = 999,
            Key = Guid.NewGuid(),
            Email = email,
            UserName = email,
            Name = "External Test",
            IsApproved = true,
            CreateDate = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString(),
        };
        _mockExternalMemberService.Setup(x => x.GetByEmailAsync(email, It.IsAny<CancellationToken>())).ReturnsAsync(externalMember);

        // Act
        var result = await sut.FindByEmailAsync(email, CancellationToken.None);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result!.IsExternalOnly);
        Assert.AreEqual(email, result.Email);
        _mockExternalMemberService.Verify(x => x.GetByEmailAsync(email, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenAnExternalOnlyMember_WhenFindByName_ThenExternalMemberServiceIsUsed()
    {
        // Arrange
        var sut = CreateSut();
        var userName = "external@test.com";
        _mockMemberService.Setup(x => x.GetByUsernameAsync(userName, It.IsAny<CancellationToken>())).ReturnsAsync((IMember?)null);

        var externalMember = new ExternalMemberIdentity
        {
            Id = 999,
            Key = Guid.NewGuid(),
            Email = userName,
            UserName = userName,
            Name = "External Test",
            IsApproved = true,
            CreateDate = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString(),
        };
        _mockExternalMemberService.Setup(x => x.GetByUsernameAsync(userName, It.IsAny<CancellationToken>())).ReturnsAsync(externalMember);

        // Act
        var result = await sut.FindByNameAsync(userName, CancellationToken.None);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result!.IsExternalOnly);
        Assert.AreEqual(userName, result.UserName);
        _mockExternalMemberService.Verify(x => x.GetByUsernameAsync(userName, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenAKeyNotInExternalStore_WhenFindByEmail_ThenReturnsNull()
    {
        // Arrange
        var sut = CreateSut();
        var email = "nobody@test.com";
        _mockMemberService.Setup(x => x.GetByEmailAsync(email, It.IsAny<CancellationToken>())).ReturnsAsync((IMember?)null);
        _mockExternalMemberService.Setup(x => x.GetByEmailAsync(email, It.IsAny<CancellationToken>())).ReturnsAsync((ExternalMemberIdentity?)null);

        // Act
        var result = await sut.FindByEmailAsync(email, CancellationToken.None);

        // Assert
        Assert.IsNull(result);
    }

    [Test]
    public void GivenAnExternalOnlyMember_WhenGetPublishedMember_ThenReturnsNull()
    {
        // Arrange
        var sut = CreateSut();
        var fakeUser = new MemberIdentityUser { IsExternalOnly = true, Key = Guid.NewGuid() };

        // Act
        var result = sut.GetPublishedMember(fakeUser);

        // Assert
        Assert.IsNull(result);
        _mockMemberService.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GivenAnExternalOnlyMember_WhenCreateAsync_ThenExternalMemberServiceCreateIsCalled()
    {
        // Arrange
        var sut = CreateSut();
        var memberKey = Guid.NewGuid();
        var fakeUser = new MemberIdentityUser
        {
            UserName = "external@test.com",
            Email = "external@test.com",
            Name = "External Test",
            IsApproved = true,
            IsExternalOnly = true,
            Key = memberKey,
        };

        var createdIdentity = new ExternalMemberIdentity
        {
            Id = 999,
            Key = memberKey,
            Email = fakeUser.Email,
            UserName = fakeUser.UserName,
            Name = fakeUser.Name,
            IsApproved = true,
            CreateDate = DateTime.UtcNow,
        };

        _mockExternalMemberService
            .Setup(x => x.CreateAsync(It.IsAny<ExternalMemberIdentity>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus<ExternalMemberIdentity, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.Success, createdIdentity));

        // Act
        var identityResult = await sut.CreateAsync(fakeUser, CancellationToken.None);

        // Assert
        Assert.IsTrue(identityResult.Succeeded);
        _mockExternalMemberService.Verify(x => x.CreateAsync(It.IsAny<ExternalMemberIdentity>(), null, It.IsAny<CancellationToken>()), Times.Once);
        _mockMemberService.Verify(
            x => x.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GivenAnExternalOnlyMember_WhenDeleteAsync_ThenExternalMemberServiceDeleteIsCalled()
    {
        // Arrange
        var sut = CreateSut();
        var memberKey = Guid.NewGuid();
        var fakeUser = new MemberIdentityUser(999) { IsExternalOnly = true, Key = memberKey };

        _mockExternalMemberService
            .Setup(x => x.DeleteAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus<ExternalMemberIdentity?, ExternalMemberOperationStatus>(ExternalMemberOperationStatus.Success, null));

        // Act
        var identityResult = await sut.DeleteAsync(fakeUser, CancellationToken.None);

        // Assert
        Assert.IsTrue(identityResult.Succeeded);
        _mockExternalMemberService.Verify(x => x.DeleteAsync(memberKey, It.IsAny<CancellationToken>()), Times.Once);
        _mockMemberService.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockMemberService.Verify(x => x.DeleteAsync(It.IsAny<IMember>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GivenAnExternalOnlyMember_WhenUpdateAsync_ThenFullUpdateUsed()
    {
        // Arrange
        var sut = CreateSut();
        var memberKey = Guid.NewGuid();
        var fakeUser = new MemberIdentityUser
        {
            Id = "999",
            Key = memberKey,
            UserName = "external@test.com",
            Email = "external@test.com",
            Name = "External Test",
            IsExternalOnly = true,
            LastLoginDate = DateTime.UtcNow,
        };

        _mockExternalMemberService
            .Setup(x => x.GetByKeyAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExternalMemberIdentity { Id = 1, Key = memberKey, CreateDate = DateTime.UtcNow });
        _mockExternalMemberService
            .Setup(x => x.UpdateAsync(It.IsAny<ExternalMemberIdentity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus(ExternalMemberOperationStatus.Success, new ExternalMemberIdentity()));

        // Act
        var identityResult = await sut.UpdateAsync(fakeUser, CancellationToken.None);

        // Assert — always uses full UpdateAsync, even for login-only changes.
        Assert.IsTrue(identityResult.Succeeded);
        _mockExternalMemberService.Verify(
            x => x.UpdateAsync(It.IsAny<ExternalMemberIdentity>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GivenMembersInARole_WhenGetUsersInRole_ThenTheMembersInTheRoleAreReturned()
    {
        var mapper = new Mock<IUmbracoMapper>();
        mapper
            .Setup(x => x.Map<MemberIdentityUser>(It.IsAny<object?>()))
            .Returns((object? source) => new MemberIdentityUser { UserName = ((IMember)source!).Username });
        var sut = CreateSut(mapper.Object);

        IMember[] membersInRole =
        [
            Mock.Of<IMember>(m => m.Username == "first" && m.ContentTypeAlias == "Member"),
            Mock.Of<IMember>(m => m.Username == "second" && m.ContentTypeAlias == "Member"),
        ];
        _mockMemberService
            .Setup(x => x.GetMembersInRoleAsync("Editors", It.IsAny<CancellationToken>()))
            .ReturnsAsync(membersInRole);

        IList<MemberIdentityUser> result = await sut.GetUsersInRoleAsync("Editors", CancellationToken.None);

        Assert.That(result.Select(x => x.UserName), Is.EqualTo(new[] { "first", "second" }));
        _mockMemberService.Verify(x => x.GetMembersInRoleAsync("Editors", It.IsAny<CancellationToken>()), Times.Once);
        _mockMemberService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Delete_Fails_And_Keeps_The_External_Logins_When_The_Member_Is_Not_Deleted()
    {
        var memberKey = new Guid("0C6E2A7B-3D1F-4B8E-A5C2-9E4D7F1A6B30");
        var sut = CreateSut();
        var user = new MemberIdentityUser(777) { Key = memberKey };
        IMember member = new Member(new MemberType(new MockShortStringHelper(), 77)) { Id = 777, Key = memberKey, Name = "name" };

        _mockMemberService.Setup(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(member);
        _mockMemberService
            .Setup(x => x.DeleteAsync(member, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Fail(ContentDeleteOperationStatus.CancelledByNotification));

        IdentityResult result = await sut.DeleteAsync(user, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.IsTrue(result.Errors.Any(x => x.Code == MemberUserStore.CancelledIdentityErrorCode));
        _mockExternalLoginService.Verify(x => x.DeleteUserLogins(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task Update_Fails_And_Writes_No_Roles_Or_Logins_When_The_Member_Is_Not_Saved()
    {
        var memberKey = new Guid("5A1D8C3E-7F2B-4E69-B0D4-1C8E3A5F7B92");
        var sut = CreateSut();
        MemberIdentityUser user = CreateUserWithLogins(name: "changed name", withRoles: true);
        IMember member = CreateIdentifiedMemberMock(memberKey);

        _mockIdKeyMap.Setup(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member)).ReturnsAsync(Attempt.Succeed(memberKey));
        _mockMemberService.Setup(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(member);
        _mockMemberService
            .Setup(x => x.SaveAsync(member, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Fail(ContentSaveOperationStatus.CancelledByNotification));

        IdentityResult result = await sut.UpdateAsync(user, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.IsTrue(result.Errors.Any(x => x.Code == MemberUserStore.CancelledIdentityErrorCode));
        _mockMemberService.Verify(x => x.ReplaceRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockExternalLoginService.Verify(x => x.Save(It.IsAny<Guid>(), It.IsAny<IEnumerable<IExternalLogin>>()), Times.Never);
    }

    [Test]
    public async Task Update_Fails_And_Writes_No_Logins_When_The_Login_Properties_Are_Not_Saved()
    {
        var memberKey = new Guid("9F3B6E1A-2C8D-4A57-8E0B-6D2F4A9C1E85");
        var sut = CreateSut();
        MemberIdentityUser user = CreateUserWithLogins(name: "a", withRoles: false);
        IMember member = CreateIdentifiedMemberMock(memberKey);

        _mockIdKeyMap.Setup(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member)).ReturnsAsync(Attempt.Succeed(memberKey));
        _mockMemberService.Setup(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(member);
        _mockMemberService
            .Setup(x => x.UpdateLoginPropertiesAsync(member, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Fail(ContentSaveOperationStatus.CancelledByNotification));

        IdentityResult result = await sut.UpdateAsync(user, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.IsTrue(result.Errors.Any(x => x.Code == MemberUserStore.CancelledIdentityErrorCode));
        _mockMemberService.Verify(x => x.UpdateLoginPropertiesAsync(member, It.IsAny<CancellationToken>()));
        _mockExternalLoginService.Verify(x => x.Save(It.IsAny<Guid>(), It.IsAny<IEnumerable<IExternalLogin>>()), Times.Never);
    }

    [Test]
    public async Task Update_Fails_And_Writes_No_Logins_When_The_Roles_Are_Not_Replaced()
    {
        var memberKey = new Guid("3E7A9C1F-5B2D-4C8E-9A61-7D0F2B4E8C13");
        var sut = CreateSut();
        MemberIdentityUser user = CreateUserWithLogins(name: "changed name", withRoles: true);
        IMember member = CreateIdentifiedMemberMock(memberKey);

        _mockIdKeyMap.Setup(x => x.GetKeyForIdAsync(123, UmbracoObjectTypes.Member)).ReturnsAsync(Attempt.Succeed(memberKey));
        _mockMemberService.Setup(x => x.GetByIdAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(member);
        _mockMemberService
            .Setup(x => x.SaveAsync(member, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));
        _mockMemberService
            .Setup(x => x.ReplaceRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Fail(MemberRoleOperationStatus.CancelledByNotification));

        IdentityResult result = await sut.UpdateAsync(user, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.IsTrue(result.Errors.Any(x => x.Code == MemberUserStore.CancelledIdentityErrorCode));
        _mockExternalLoginService.Verify(x => x.Save(It.IsAny<Guid>(), It.IsAny<IEnumerable<IExternalLogin>>()), Times.Never);
    }

    [Test]
    public async Task Create_Fails_When_The_Roles_Are_Not_Assigned()
    {
        var sut = CreateSut();
        var user = new MemberIdentityUser();
        user.AddRole("role");
        var member = Mock.Of<IMember>(m => m.Name == "name" && m.HasIdentity == true);

        _mockMemberService
            .Setup(x => x.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);
        _mockMemberService
            .Setup(x => x.SaveAsync(member, PublishNotificationSaveOptions.Saving, Constants.Security.SuperUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));
        _mockMemberService
            .Setup(x => x.AssignRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Fail(MemberRoleOperationStatus.CancelledByNotification));

        IdentityResult result = await sut.CreateAsync(user, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.IsTrue(result.Errors.Any(x => x.Code == MemberUserStore.CancelledIdentityErrorCode));
    }

    private static MemberIdentityUser CreateUserWithLogins(string name, bool withRoles)
    {
        var user = new MemberIdentityUser
        {
            Id = "123",
            Name = name,
            Email = "a@b.com",
            UserName = "c",
            Comments = "e",
            LastLoginDate = DateTime.UtcNow,
            SecurityStamp = "abc",
        };
        if (withRoles)
        {
            user.Roles.Add(new IdentityUserRole<string> { RoleId = "role", UserId = "123" });
        }

        user.Logins.Add(new IdentityUserLogin("provider", "providerKey", "123"));
        return user;
    }

    private static IMember CreateIdentifiedMemberMock(Guid memberKey) =>
        Mock.Of<IMember>(m =>
            m.Id == 123 &&
            m.Key == memberKey &&
            m.Name == "a" &&
            m.Email == "a@b.com" &&
            m.Username == "c" &&
            m.Comments == "e" &&
            m.ContentTypeAlias == "memberType" &&
            m.HasIdentity == true &&
            m.EmailConfirmedDate == DateTime.MinValue &&
            m.FailedPasswordAttempts == 0 &&
            m.LastLockoutDate == DateTime.MinValue &&
            m.IsApproved == false &&
            m.RawPasswordValue == "xyz" &&
            m.SecurityStamp == "xyz");
}
