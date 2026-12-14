using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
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

        MemberController sut = CreateController(signInManager, bypassTwoFactor, CreateHttpContext());

        // Act
        IActionResult result = await sut.Authorize();

        // Assert
        signInManager.Verify(x => x.ExternalLoginSignInAsync(loginInfo, false, bypassTwoFactor), Times.Once);
        Assert.IsInstanceOf<ForbidResult>(result);
    }

    [Test]
    public async Task External_Authorization_Clears_The_Two_Factor_And_External_Sign_In_When_Two_Factor_Is_Required()
    {
        // Arrange
        var loginInfo = new ExternalLoginInfo(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, "test@example.com")])), Provider, "provider-key", Provider);
        var signInManager = new Mock<IMemberSignInManager>();
        signInManager.Setup(x => x.GetExternalLoginInfoAsync(null)).ReturnsAsync(loginInfo);
        signInManager
            .Setup(x => x.ExternalLoginSignInAsync(loginInfo, false, false))
            .ReturnsAsync(IdentitySignInResult.TwoFactorRequired);

        var authenticationService = new Mock<IAuthenticationService>();
        MemberController sut = CreateController(signInManager, bypassTwoFactor: false, CreateHttpContext(authenticationService.Object));

        // Act
        IActionResult result = await sut.Authorize();

        // Assert
        Assert.IsInstanceOf<ForbidResult>(result);
        authenticationService.Verify(x => x.SignOutAsync(It.IsAny<HttpContext>(), IdentityConstants.TwoFactorUserIdScheme, It.IsAny<AuthenticationProperties?>()), Times.Once);
        authenticationService.Verify(x => x.SignOutAsync(It.IsAny<HttpContext>(), IdentityConstants.ExternalScheme, It.IsAny<AuthenticationProperties?>()), Times.Once);
    }

    private static MemberController CreateController(Mock<IMemberSignInManager> signInManager, bool bypassTwoFactor, HttpContext httpContext)
        => new(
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
            ControllerContext = new ControllerContext { HttpContext = httpContext },
        };

    private static HttpContext CreateHttpContext(IAuthenticationService? authenticationService = null)
    {
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton(authenticationService ?? Mock.Of<IAuthenticationService>())
                .BuildServiceProvider(),
        };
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
