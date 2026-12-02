using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

internal sealed partial class UserServiceCrudTests
{
    private const string ResetPasswordUserEmail = "reset@test.com";

    [TestCase(ResetPasswordUserEmail)]
    [TestCase("unknown@test.com")]
    public async Task Reset_Password_Unavailable_Status_Does_Not_Depend_On_Whether_User_Exists(string email)
    {
        var senderMock = CreateForgotPasswordSenderMock(canSendNow: false);
        var userService = CreateUserService(forgotPasswordSender: senderMock.Object);
        await CreateResetPasswordUser(userService);

        var result = await userService.SendResetPasswordEmailAsync(email, CancellationToken.None);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(UserOperationStatus.PasswordResetUnavailable, result.Result);
        senderMock.Verify(x => x.SendForgotPassword(It.IsAny<UserForgotPasswordMessage>()), Times.Never);
    }

    [TestCase(ResetPasswordUserEmail)]
    [TestCase("unknown@test.com")]
    public async Task Reset_Password_Link_Unavailable_Status_Does_Not_Depend_On_Whether_User_Exists(string email)
    {
        GetRequiredService<TestForgotPasswordUriProviderState>().CanCreateStatus = UserOperationStatus.ApplicationUrlNotConfigured;
        var senderMock = CreateForgotPasswordSenderMock(canSendNow: true);
        var userService = CreateUserService(forgotPasswordSender: senderMock.Object);
        await CreateResetPasswordUser(userService);

        var result = await userService.SendResetPasswordEmailAsync(email, CancellationToken.None);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(UserOperationStatus.ApplicationUrlNotConfigured, result.Result);
        senderMock.Verify(x => x.SendForgotPassword(It.IsAny<UserForgotPasswordMessage>()), Times.Never);
    }

    [Test]
    public async Task Reset_Password_Send_Failure_Is_Returned_As_Failed_Attempt()
    {
        var senderMock = CreateForgotPasswordSenderMock(canSendNow: true);
        senderMock
            .Setup(x => x.SendForgotPassword(It.IsAny<UserForgotPasswordMessage>()))
            .ThrowsAsync(new SocketException());
        var userService = CreateUserService(forgotPasswordSender: senderMock.Object);
        await CreateResetPasswordUser(userService);

        var result = await userService.SendResetPasswordEmailAsync(ResetPasswordUserEmail, CancellationToken.None);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(UserOperationStatus.UnknownFailure, result.Result);
    }

    [Test]
    public async Task Reset_Password_With_Token_Unlocks_Locked_Out_User()
    {
        var userService = CreateUserService();
        IUser user = await CreateLockedOutResetPasswordUser(userService);
        var token = await GeneratePasswordResetToken(user);

        var result = await userService.ResetPasswordAsync(user.Key, token, "N3wP@ssw0rd!");

        Assert.IsTrue(result.Success);
        IUser? updatedUser = await userService.GetAsync(user.Key);
        Assert.Multiple(() =>
        {
            Assert.IsFalse(updatedUser!.IsLockedOut);
            Assert.AreEqual(0, updatedUser.FailedPasswordAttempts);
        });
    }

    [Test]
    public async Task Reset_Password_With_Invalid_Token_Does_Not_Unlock_Locked_Out_User()
    {
        var userService = CreateUserService();
        IUser user = await CreateLockedOutResetPasswordUser(userService);

        var result = await userService.ResetPasswordAsync(user.Key, "invalid".ToUrlBase64()!, "N3wP@ssw0rd!");

        Assert.IsFalse(result.Success);
        IUser? updatedUser = await userService.GetAsync(user.Key);
        Assert.Multiple(() =>
        {
            Assert.IsTrue(updatedUser!.IsLockedOut);
            Assert.AreEqual(5, updatedUser.FailedPasswordAttempts);
        });
    }

    [TestCase(true, UserOperationStatus.UserInvitePending, UserAccountNotActiveReason.InvitationPending)]
    [TestCase(false, UserOperationStatus.UserDisabled, UserAccountNotActiveReason.Disabled)]
    public async Task Reset_Password_Request_For_Inactive_User_Sends_Account_Not_Active_Message_Instead_Of_Link(
        bool invited,
        UserOperationStatus expectedStatus,
        UserAccountNotActiveReason expectedReason)
    {
        var senderMock = CreateForgotPasswordSenderMock(canSendNow: true);
        var userService = CreateUserService(forgotPasswordSender: senderMock.Object);
        await CreateInactiveResetPasswordUser(userService, invited);

        var result = await userService.SendResetPasswordEmailAsync(ResetPasswordUserEmail, CancellationToken.None);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(expectedStatus, result.Result);
        senderMock.Verify(x => x.SendForgotPassword(It.IsAny<UserForgotPasswordMessage>()), Times.Never);
        senderMock.Verify(
            x => x.SendAccountNotActive(It.Is<UserAccountNotActiveMessage>(m => m.Reason == expectedReason && m.Recipient.Email == ResetPasswordUserEmail)),
            Times.Once);
    }

    [Test]
    public async Task Reset_Password_Request_For_Active_User_Sends_Reset_Link()
    {
        var senderMock = CreateForgotPasswordSenderMock(canSendNow: true);
        var userService = CreateUserService(forgotPasswordSender: senderMock.Object);
        await CreateResetPasswordUser(userService);

        var result = await userService.SendResetPasswordEmailAsync(ResetPasswordUserEmail, CancellationToken.None);

        Assert.IsTrue(result.Success);
        senderMock.Verify(x => x.SendForgotPassword(It.IsAny<UserForgotPasswordMessage>()), Times.Once);
        senderMock.Verify(x => x.SendAccountNotActive(It.IsAny<UserAccountNotActiveMessage>()), Times.Never);
    }

    [TestCase(true, UserOperationStatus.UserInvitePending)]
    [TestCase(false, UserOperationStatus.UserDisabled)]
    public async Task Verify_Password_Reset_With_Valid_Token_Fails_For_Inactive_User(bool invited, UserOperationStatus expectedStatus)
    {
        var userService = CreateUserService();
        IUser user = await CreateInactiveResetPasswordUser(userService, invited);
        var token = await GeneratePasswordResetToken(user);

        var result = await userService.VerifyPasswordResetAsync(user.Key, token);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(expectedStatus, result.Result);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Verify_Password_Reset_With_Invalid_Token_Does_Not_Reveal_Inactive_User_State(bool invited)
    {
        var userService = CreateUserService();
        IUser user = await CreateInactiveResetPasswordUser(userService, invited);

        var result = await userService.VerifyPasswordResetAsync(user.Key, "invalid".ToUrlBase64()!);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(UserOperationStatus.InvalidPasswordResetToken, result.Result);
    }

    [TestCase(true, UserOperationStatus.UserInvitePending)]
    [TestCase(false, UserOperationStatus.UserDisabled)]
    public async Task Reset_Password_With_Valid_Token_Does_Not_Change_Password_Of_Inactive_User(bool invited, UserOperationStatus expectedStatus)
    {
        var userService = CreateUserService();
        IUser user = await CreateInactiveResetPasswordUser(userService, invited);
        var token = await GeneratePasswordResetToken(user);
        var passwordBefore = (await userService.GetAsync(user.Key))!.RawPasswordValue;

        var result = await userService.ResetPasswordAsync(user.Key, token, "N3wP@ssw0rd!");

        Assert.IsFalse(result.Success);
        Assert.AreEqual(expectedStatus, result.Status);
        IUser? updatedUser = await userService.GetAsync(user.Key);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(passwordBefore, updatedUser!.RawPasswordValue);
            Assert.IsFalse(updatedUser.IsApproved);
        });
    }

    [Test]
    public async Task Reset_Password_With_Valid_Token_Changes_Password_Of_Active_User()
    {
        var userService = CreateUserService();
        IUser user = await CreateResetPasswordUser(userService);
        var token = await GeneratePasswordResetToken(user);
        var passwordBefore = (await userService.GetAsync(user.Key))!.RawPasswordValue;

        var result = await userService.ResetPasswordAsync(user.Key, token, "N3wP@ssw0rd!");

        Assert.IsTrue(result.Success);
        Assert.AreNotEqual(passwordBefore, (await userService.GetAsync(user.Key))!.RawPasswordValue);
    }

    private async Task<IUser> CreateInactiveResetPasswordUser(IUserService userService, bool invited)
    {
        if (invited)
        {
            IUserGroup? userGroup = await UserGroupService.GetAsync(Constants.Security.AdminGroupAlias);
            var inviteModel = new UserInviteModel
            {
                UserName = ResetPasswordUserEmail,
                Email = ResetPasswordUserEmail,
                Name = "Reset Mc. Gee",
                UserGroupKeys = new HashSet<Guid> { userGroup!.Key },
            };

            var inviteResult = await userService.InviteAsync(Constants.Security.SuperUserKey, inviteModel);
            Assert.IsTrue(inviteResult.Success);
            Assert.AreEqual(UserState.Invited, inviteResult.Result.InvitedUser!.UserState);
            return inviteResult.Result.InvitedUser;
        }

        IUser user = await CreateResetPasswordUser(userService);
        UserOperationStatus disableStatus = await userService.DisableAsync(Constants.Security.SuperUserKey, new HashSet<Guid> { user.Key });
        Assert.AreEqual(UserOperationStatus.Success, disableStatus);
        IUser disabledUser = (await userService.GetAsync(user.Key))!;
        Assert.AreEqual(UserState.Disabled, disabledUser.UserState);
        return disabledUser;
    }

    private async Task<IUser> CreateLockedOutResetPasswordUser(IUserService userService)
    {
        IUser user = await CreateResetPasswordUser(userService);
        user.IsLockedOut = true;
        user.FailedPasswordAttempts = 5;
        user.LastLockoutDate = DateTime.UtcNow;
        userService.Save(user);
        return user;
    }

    private async Task<string> GeneratePasswordResetToken(IUser user)
    {
        using IServiceScope scope = GetRequiredService<IServiceScopeFactory>().CreateScope();
        ICoreBackOfficeUserManager userManager = scope.ServiceProvider.GetRequiredService<ICoreBackOfficeUserManager>();
        Attempt<string, UserOperationStatus> tokenAttempt = await userManager.GeneratePasswordResetTokenAsync(user);
        Assert.IsTrue(tokenAttempt.Success);
        return tokenAttempt.Result.ToUrlBase64()!;
    }

    private static Mock<IUserForgotPasswordSender> CreateForgotPasswordSenderMock(bool canSendNow)
    {
        var senderMock = new Mock<IUserForgotPasswordSender>();
        senderMock.Setup(x => x.IsPasswordResetConfigured()).Returns(true);
        senderMock.Setup(x => x.IsPasswordResetAvailableAsync(It.IsAny<CancellationToken>())).ReturnsAsync(canSendNow);
        return senderMock;
    }

    private async Task<IUser> CreateResetPasswordUser(IUserService userService)
    {
        IUserGroup? userGroup = await UserGroupService.GetAsync(Constants.Security.AdminGroupAlias);
        var createModel = new UserCreateModel
        {
            UserName = ResetPasswordUserEmail,
            Email = ResetPasswordUserEmail,
            Name = "Reset Mc. Gee",
            UserGroupKeys = new HashSet<Guid> { userGroup!.Key },
        };

        var createResult = await userService.CreateAsync(Constants.Security.SuperUserKey, createModel, true);
        Assert.IsTrue(createResult.Success);
        return createResult.Result.CreatedUser!;
    }
}
