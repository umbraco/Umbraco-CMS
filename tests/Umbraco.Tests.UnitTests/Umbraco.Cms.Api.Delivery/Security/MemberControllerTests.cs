using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using Umbraco.Cms.Api.Delivery.Controllers.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Security;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Security;

[TestFixture]
public class MemberControllerTests
{
    private const string Provider = "TestProvider";

    [TestCase(true)]
    [TestCase(false)]
    public async Task External_Authorization_Honours_The_Member_Two_Factor_Bypass_Setting(bool bypassTwoFactor)
    {
        // Arrange
        var loginInfo = new ExternalLoginInfo(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, "test@example.com")])), Provider, "provider-key", Provider);
        var signInManager = new Mock<IMemberSignInManager>();
        signInManager.Setup(x => x.GetExternalLoginInfoAsync(null)).ReturnsAsync(loginInfo);
        signInManager
            .Setup(x => x.ExternalLoginSignInAsync(loginInfo, false, It.IsAny<bool>()))
            .ReturnsAsync(IdentitySignInResult.TwoFactorRequired);

        var sut = new MemberController(
            signInManager.Object,
            Mock.Of<IMemberManager>(),
            Mock.Of<IMemberClientCredentialsManager>(),
            Options.Create(new DeliveryApiSettings
            {
                MemberAuthorization = new DeliveryApiSettings.MemberAuthorizationSettings
                {
                    AuthorizationCodeFlow = new DeliveryApiSettings.AuthorizationCodeFlowSettings { Enabled = true },
                },
            }),
            Options.Create(new SecuritySettings { MemberBypassTwoFactorForExternalLogins = bypassTwoFactor }),
            Mock.Of<ILogger<MemberController>>())
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext() },
        };

        // Act
        IActionResult result = await sut.Authorize();

        // Assert
        signInManager.Verify(x => x.ExternalLoginSignInAsync(loginInfo, false, bypassTwoFactor), Times.Once);
        Assert.IsInstanceOf<ForbidResult>(result);
    }

    private static HttpContext CreateHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Features.Set(new OpenIddictServerAspNetCoreFeature
        {
            Transaction = new OpenIddictServerTransaction
            {
                Request = new OpenIddictRequest
                {
                    ClientId = Constants.OAuthClientIds.Member,
                    IdentityProvider = Provider,
                },
            },
        });
        return httpContext;
    }
}
