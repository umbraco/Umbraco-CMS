using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Security;
using Umbraco.Cms.Api.Management.ViewModels.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Security;

public class BackOfficeControllerTests : ManagementApiUserGroupTestBase<BackOfficeController>
{
    private const string RefusedByConfirmationEmail = "refusedByConfirmation@umbraco.com";

    private string _currentUserEmail = string.Empty;

    protected override Expression<Func<BackOfficeController, object>> MethodSelector =>
        x => x.Login(CancellationToken.None, null);

    [Test]
    public override async Task As_Admin_I_Have_Specified_Access()
    {
        _currentUserEmail = "testAdmin@umbraco.com";
        var response = await AuthorizedRequest(Constants.Security.AdminGroupKey, "Admin");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public override async Task As_Editor_I_Have_Specified_Access()
    {
        _currentUserEmail = "testEditor@umbraco.com";
        var response = await AuthorizedRequest(Constants.Security.EditorGroupKey, "Editor");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public override async Task As_Sensitive_Data_I_Have_Specified_Access()
    {
        _currentUserEmail = "testSensitiveData@umbraco.com";
        var response = await AuthorizedRequest(Constants.Security.SensitiveDataGroupKey, "SensitiveData");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public override async Task As_Translator_I_Have_Specified_Access()
    {
        _currentUserEmail = "testTranslator@umbraco.com";
        var response = await AuthorizedRequest(Constants.Security.TranslatorGroupKey, "Translator");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public override async Task As_Writer_I_Have_Specified_Access()
    {
        _currentUserEmail = "testWriter@umbraco.com";
        var response = await AuthorizedRequest(Constants.Security.WriterGroupKey, "Writer");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public override async Task As_Unauthorized_I_Have_Specified_Access()
    {
        _currentUserEmail = "testUnauthorized@invalid.test";
        var response = await ClientRequest();
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    protected override async Task<HttpResponseMessage> ClientRequest()
    {
        LoginRequestModel loginRequestModel = new() { Username = _currentUserEmail, Password = UserPassword };
        return await Client.PostAsync(Url, JsonContent.Create(loginRequestModel));
    }

    protected override async Task AuthenticateUser(Guid userGroupKey, string groupName) =>
        await AuthenticateClientAsync(Client, _currentUserEmail, UserPassword, userGroupKey);

    [TestCase("invitePending@umbraco.com", UserOperationStatus.UserInvitePending)]
    [TestCase("disabled@umbraco.com", UserOperationStatus.UserDisabled)]
    [TestCase("lockedOut@umbraco.com", UserOperationStatus.UserLockedOut)]
    public async Task Login_With_Correct_Password_For_User_Who_Cannot_Sign_In_Returns_Reason(string email, UserOperationStatus expectedStatus)
    {
        await CreateUserWhoCannotSignIn(email, expectedStatus);

        var response = await Client.PostAsync(Url, JsonContent.Create(new LoginRequestModel { Username = email, Password = UserPassword }));

        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, body);
        using var problemDetails = JsonDocument.Parse(body);
        Assert.AreEqual(expectedStatus.ToString(), problemDetails.RootElement.GetProperty("operationStatus").GetString());
    }

    [TestCase("invitePendingWrongPassword@umbraco.com", UserOperationStatus.UserInvitePending)]
    [TestCase("disabledWrongPassword@umbraco.com", UserOperationStatus.UserDisabled)]
    [TestCase("lockedOutWrongPassword@umbraco.com", UserOperationStatus.UserLockedOut)]
    public async Task Login_With_Wrong_Password_For_User_Who_Cannot_Sign_In_Does_Not_Reveal_Reason(string email, UserOperationStatus state)
    {
        await CreateUserWhoCannotSignIn(email, state);

        var response = await Client.PostAsync(Url, JsonContent.Create(new LoginRequestModel { Username = email, Password = "wrong-password" }));

        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode, body);
        Assert.IsFalse(body.Contains("operationStatus"), body);
    }

    [Test]
    public async Task Login_With_Correct_Password_For_Approved_User_Refused_By_Confirmation_Does_Not_Give_A_Reason()
    {
        await CreateUserWhoCannotSignIn(RefusedByConfirmationEmail, UserOperationStatus.Success);

        var response = await Client.PostAsync(Url, JsonContent.Create(new LoginRequestModel { Username = RefusedByConfirmationEmail, Password = UserPassword }));

        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, body);
        Assert.IsFalse(body.Contains("operationStatus"), body);
    }

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        base.ConfigureTestServices(services);
        services.AddScoped<IUserConfirmation<BackOfficeIdentityUser>, RefusingUserConfirmation>();
    }

    private async Task CreateUserWhoCannotSignIn(string email, UserOperationStatus state)
    {
        IUserService userService = GetRequiredService<IUserService>();
        IUserGroup? userGroup = await GetRequiredService<IUserGroupService>().GetAsync(Constants.Security.EditorGroupKey);
        var createResult = await userService.CreateAsync(
            Constants.Security.SuperUserKey,
            new UserCreateModel
            {
                UserName = email,
                Email = email,
                Name = email,
                UserGroupKeys = new HashSet<Guid> { userGroup!.Key },
            },
            true);
        Assert.IsTrue(createResult.Success);
        IUser user = createResult.Result.CreatedUser!;

        using (IServiceScope serviceScope = GetRequiredService<IServiceScopeFactory>().CreateScope())
        {
            ICoreBackOfficeUserManager userManager = serviceScope.ServiceProvider.GetRequiredService<ICoreBackOfficeUserManager>();
            Attempt<string, UserOperationStatus> token = await userManager.GeneratePasswordResetTokenAsync(user);
            var changePasswordResult = await userService.ChangePasswordAsync(
                user.Key,
                new ChangeUserPasswordModel { NewPassword = UserPassword, ResetPasswordToken = token.Result.ToUrlBase64(), UserKey = user.Key });
            Assert.IsTrue(changePasswordResult.Success);
        }

        user = (await userService.GetAsync(user.Key))!;
        switch (state)
        {
            case UserOperationStatus.UserInvitePending:
                user.IsApproved = false;
                user.InvitedDate = DateTime.Now;
                break;
            case UserOperationStatus.UserDisabled:
                user.IsApproved = false;
                break;
            case UserOperationStatus.UserLockedOut:
                user.IsLockedOut = true;
                user.FailedPasswordAttempts = 5;
                user.LastLockoutDate = DateTime.UtcNow;
                break;
        }

        userService.Save(user);
    }

    private sealed class RefusingUserConfirmation : UmbracoUserConfirmation<BackOfficeIdentityUser>
    {
        public override async Task<bool> IsConfirmedAsync(UserManager<BackOfficeIdentityUser> manager, BackOfficeIdentityUser user)
            => user.Email != RefusedByConfirmationEmail && await base.IsConfirmedAsync(manager, user);
    }
}
