using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Moq;
using NUnit.Framework;
using OpenIddict.Validation.AspNetCore;
using Umbraco.Cms.Api.Delivery.Caching;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Caching;

/// <summary>
///     Verifies that the Delivery API output cache policy never looks up or stores a response for a request whose
///     access is decided after the cache: callers without access to the endpoint, requests that authenticate as a
///     member, and sites protected by Basic Auth.
/// </summary>
[TestFixture]
public class DeliveryApiOutputCachePolicyAccessTests
{
    private Mock<IApiAccessService> _apiAccessServiceMock = null!;
    private Mock<IBasicAuthService> _basicAuthServiceMock = null!;
    private Mock<IAuthenticationService> _authenticationServiceMock = null!;
    private Mock<IRequestPreviewService> _requestPreviewServiceMock = null!;
    private DeliveryApiSettings _deliveryApiSettings = null!;

    [SetUp]
    public void SetUp()
    {
        _apiAccessServiceMock = new Mock<IApiAccessService>();
        _apiAccessServiceMock.Setup(s => s.HasPublicAccess()).Returns(true);
        _apiAccessServiceMock.Setup(s => s.HasMediaAccess()).Returns(true);

        _basicAuthServiceMock = new Mock<IBasicAuthService>();
        _basicAuthServiceMock.Setup(s => s.IsBasicAuthEnabled()).Returns(false);

        _authenticationServiceMock = new Mock<IAuthenticationService>();
        _authenticationServiceMock
            .Setup(s => s.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string?>()))
            .ReturnsAsync(AuthenticateResult.NoResult());

        _requestPreviewServiceMock = new Mock<IRequestPreviewService>();
        _requestPreviewServiceMock.Setup(s => s.IsPreview()).Returns(false);

        _deliveryApiSettings = new DeliveryApiSettings();
    }

    [Test]
    public async Task Anonymous_Request_With_Access_Is_Cached()
    {
        OutputCacheContext context = CreateContext();

        await CreatePolicy().CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.True);
    }

    [Test]
    public async Task Request_Is_Not_Cached_For_Callers_Without_Access()
    {
        _apiAccessServiceMock.Setup(s => s.HasPublicAccess()).Returns(false);
        OutputCacheContext context = CreateContext();

        await CreatePolicy().CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task Media_Is_Not_Cached_For_Callers_Without_Media_Access()
    {
        _apiAccessServiceMock.Setup(s => s.HasPublicAccess()).Returns(true);
        _apiAccessServiceMock.Setup(s => s.HasMediaAccess()).Returns(false);
        OutputCacheContext context = CreateContext();

        await CreatePolicy(apiAccessService => apiAccessService.HasMediaAccess()).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task Request_That_Authenticates_As_A_Member_Is_Not_Cached()
    {
        _deliveryApiSettings.MemberAuthorization = new DeliveryApiSettings.MemberAuthorizationSettings
        {
            AuthorizationCodeFlow = new DeliveryApiSettings.AuthorizationCodeFlowSettings { Enabled = true },
        };
        _authenticationServiceMock
            .Setup(s => s.AuthenticateAsync(It.IsAny<HttpContext>(), OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity("member")),
                OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)));
        OutputCacheContext context = CreateContext();

        await CreatePolicy().CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task Request_Is_Not_Cached_When_Basic_Auth_Is_Enabled()
    {
        _basicAuthServiceMock.Setup(s => s.IsBasicAuthEnabled()).Returns(true);
        OutputCacheContext context = CreateContext();

        await CreatePolicy().CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    private static IOutputCachePolicy CreatePolicy(Func<IApiAccessService, bool>? hasAccess = null)
        => new DeliveryApiOutputCachePolicy(
            TimeSpan.FromSeconds(60),
            new StringValues("Start-Item"),
            hasAccess ?? (apiAccessService => apiAccessService.HasPublicAccess()));

    private OutputCacheContext CreateContext()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_apiAccessServiceMock.Object);
        services.AddSingleton(_basicAuthServiceMock.Object);
        services.AddSingleton(_authenticationServiceMock.Object);
        services.AddSingleton(_requestPreviewServiceMock.Object);
        services.AddSingleton<IOptions<DeliveryApiSettings>>(Options.Create(_deliveryApiSettings));

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        return new OutputCacheContext { HttpContext = httpContext };
    }
}
