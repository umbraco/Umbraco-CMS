using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Security;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Security;

public class ResetPasswordTokenControllerTests : ManagementApiUserGroupTestBase<ResetPasswordTokenController>
{
    protected override Expression<Func<ResetPasswordTokenController, object>> MethodSelector =>
        x => x.ResetPasswordToken(CancellationToken.None, null);

    protected override UserGroupAssertionModel AdminUserGroupAssertionModel => new()
    {
        ExpectedStatusCode = HttpStatusCode.NotFound
    };

    protected override UserGroupAssertionModel EditorUserGroupAssertionModel => new()
    {
        ExpectedStatusCode = HttpStatusCode.NotFound
    };

    protected override UserGroupAssertionModel SensitiveDataUserGroupAssertionModel => new()
    {
        ExpectedStatusCode = HttpStatusCode.NotFound
    };

    protected override UserGroupAssertionModel TranslatorUserGroupAssertionModel => new()
    {
        ExpectedStatusCode = HttpStatusCode.NotFound
    };

    protected override UserGroupAssertionModel WriterUserGroupAssertionModel => new()
    {
        ExpectedStatusCode = HttpStatusCode.NotFound
    };

    protected override UserGroupAssertionModel UnauthorizedUserGroupAssertionModel => new()
    {
        ExpectedStatusCode = HttpStatusCode.NotFound
    };

    protected override async Task<HttpResponseMessage> ClientRequest()
    {
        ResetPasswordTokenRequestModel resetPasswordTokenRequestModel = new() { User = new ReferenceByIdModel(Guid.NewGuid()), Password = "0123456789", ResetCode = "test" };

        return await Client.PostAsync(Url, JsonContent.Create(resetPasswordTokenRequestModel));
    }

    [TestCase("resetInvited@umbraco.com", true, UserOperationStatus.UserInvitePending)]
    [TestCase("resetDisabled@umbraco.com", false, UserOperationStatus.UserDisabled)]
    public async Task Valid_Token_For_Inactive_User_Is_Refused(string email, bool invited, UserOperationStatus expectedStatus)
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
        user.IsApproved = false;
        user.InvitedDate = invited ? DateTime.Now : null;
        userService.Save(user);

        string token;
        using (IServiceScope serviceScope = GetRequiredService<IServiceScopeFactory>().CreateScope())
        {
            ICoreBackOfficeUserManager userManager = serviceScope.ServiceProvider.GetRequiredService<ICoreBackOfficeUserManager>();
            Attempt<string, UserOperationStatus> tokenAttempt = await userManager.GeneratePasswordResetTokenAsync(user);
            Assert.IsTrue(tokenAttempt.Success);
            token = tokenAttempt.Result.ToUrlBase64()!;
        }

        var response = await Client.PostAsync(
            Url,
            JsonContent.Create(new ResetPasswordTokenRequestModel { User = new ReferenceByIdModel(user.Key), Password = "N3wP@ssw0rd!", ResetCode = token }));

        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, body);
        using var problemDetails = JsonDocument.Parse(body);
        Assert.AreEqual(expectedStatus.ToString(), problemDetails.RootElement.GetProperty("operationStatus").GetString());
    }
}
