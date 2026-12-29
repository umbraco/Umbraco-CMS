using System.Net.Sockets;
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

        Assert.That(result.Success, Is.False);
        Assert.That(result.Result, Is.EqualTo(UserOperationStatus.PasswordResetUnavailable));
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

        Assert.That(result.Success, Is.False);
        Assert.That(result.Result, Is.EqualTo(UserOperationStatus.ApplicationUrlNotConfigured));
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

        Assert.That(result.Success, Is.False);
        Assert.That(result.Result, Is.EqualTo(UserOperationStatus.UnknownFailure));
    }

    private static Mock<IUserForgotPasswordSender> CreateForgotPasswordSenderMock(bool canSendNow)
    {
        var senderMock = new Mock<IUserForgotPasswordSender>();
        senderMock.Setup(x => x.IsPasswordResetConfigured()).Returns(true);
        senderMock.Setup(x => x.IsPasswordResetAvailableAsync(It.IsAny<CancellationToken>())).ReturnsAsync(canSendNow);
        return senderMock;
    }

    private async Task CreateResetPasswordUser(IUserService userService)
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
        Assert.That(createResult.Success, Is.True);
    }
}
