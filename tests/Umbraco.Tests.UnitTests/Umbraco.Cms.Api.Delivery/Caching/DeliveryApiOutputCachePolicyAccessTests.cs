using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Moq;
using NUnit.Framework;
using OpenIddict.Validation.AspNetCore;
using Umbraco.Cms.Api.Delivery.Caching;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Caching;

/// <summary>
///     Verifies that the Delivery API output cache policies never look up or store a response for a request whose
///     access is decided after the cache: callers without access to the endpoint, requests carrying credentials, and
///     sites protected by Basic Auth. Also verifies that only successful, unprotected responses are stored.
/// </summary>
[TestFixture]
public class DeliveryApiOutputCachePolicyAccessTests
{
    private Mock<IApiAccessService> _apiAccessServiceMock = null!;
    private Mock<IBasicAuthService> _basicAuthServiceMock = null!;
    private Mock<IPublicAccessService> _publicAccessServiceMock = null!;
    private Mock<IAuthenticationService> _authenticationServiceMock = null!;
    private DeliveryApiSettings _deliveryApiSettings = null!;

    [SetUp]
    public void SetUp()
    {
        _apiAccessServiceMock = new Mock<IApiAccessService>();
        _apiAccessServiceMock.Setup(s => s.HasPublicAccess()).Returns(true);
        _apiAccessServiceMock.Setup(s => s.HasMediaAccess()).Returns(true);

        _basicAuthServiceMock = new Mock<IBasicAuthService>();
        _basicAuthServiceMock.Setup(s => s.IsBasicAuthEnabled()).Returns(false);

        _publicAccessServiceMock = new Mock<IPublicAccessService>();
        _publicAccessServiceMock
            .Setup(s => s.IsProtectedAsync(It.IsAny<string>()))
            .ReturnsAsync(Attempt<PublicAccessEntry?>.Fail());

        _authenticationServiceMock = new Mock<IAuthenticationService>();
        _authenticationServiceMock
            .Setup(s => s.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string?>()))
            .ReturnsAsync(AuthenticateResult.NoResult());

        _deliveryApiSettings = new DeliveryApiSettings();
    }

    [Test]
    public async Task Anonymous_Request_With_Access_Is_Cached()
    {
        foreach (IOutputCachePolicy policy in Policies())
        {
            OutputCacheContext context = CreateContext();

            await policy.CacheRequestAsync(context, CancellationToken.None);

            Assert.That(context.EnableOutputCaching, Is.True, policy.GetType().Name);
            Assert.That(context.AllowCacheLookup, Is.True, policy.GetType().Name);
            Assert.That(context.AllowCacheStorage, Is.True, policy.GetType().Name);
        }
    }

    [Test]
    public async Task Media_Is_Not_Cached_For_Callers_Without_Media_Access()
    {
        _apiAccessServiceMock.Setup(s => s.HasPublicAccess()).Returns(true);
        _apiAccessServiceMock.Setup(s => s.HasMediaAccess()).Returns(false);
        OutputCacheContext context = CreateContext();

        await ((IOutputCachePolicy)CreateMediaPolicy()).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task Content_Is_Not_Cached_For_Callers_Without_Content_Access()
    {
        _apiAccessServiceMock.Setup(s => s.HasPublicAccess()).Returns(false);
        OutputCacheContext context = CreateContext();

        await ((IOutputCachePolicy)CreateContentPolicy()).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task Request_With_Authorization_Header_Is_Not_Cached()
    {
        foreach (IOutputCachePolicy policy in Policies())
        {
            OutputCacheContext context = CreateContext();
            context.HttpContext.Request.Headers.Authorization = "Bearer some-token";

            await policy.CacheRequestAsync(context, CancellationToken.None);

            Assert.That(context.EnableOutputCaching, Is.False, policy.GetType().Name);
        }
    }

    [Test]
    public async Task Request_From_Authenticated_User_Is_Not_Cached()
    {
        foreach (IOutputCachePolicy policy in Policies())
        {
            OutputCacheContext context = CreateContext();
            context.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity("test"));

            await policy.CacheRequestAsync(context, CancellationToken.None);

            Assert.That(context.EnableOutputCaching, Is.False, policy.GetType().Name);
        }
    }

    [Test]
    public async Task Request_That_Authenticates_As_A_Member_Is_Not_Cached()
    {
        _deliveryApiSettings.MemberAuthorization = new DeliveryApiSettings.MemberAuthorizationSettings
        {
            ClientCredentialsFlow = new DeliveryApiSettings.ClientCredentialsFlowSettings { Enabled = true },
        };
        _authenticationServiceMock
            .Setup(s => s.AuthenticateAsync(It.IsAny<HttpContext>(), OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity("member")),
                OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)));

        foreach (IOutputCachePolicy policy in Policies())
        {
            OutputCacheContext context = CreateContext();

            await policy.CacheRequestAsync(context, CancellationToken.None);

            Assert.That(context.EnableOutputCaching, Is.False, policy.GetType().Name);
        }
    }

    [Test]
    public async Task Request_Is_Not_Cached_When_Basic_Auth_Is_Enabled()
    {
        _basicAuthServiceMock.Setup(s => s.IsBasicAuthEnabled()).Returns(true);

        foreach (IOutputCachePolicy policy in Policies())
        {
            OutputCacheContext context = CreateContext();

            await policy.CacheRequestAsync(context, CancellationToken.None);

            Assert.That(context.EnableOutputCaching, Is.False, policy.GetType().Name);
        }
    }

    [TestCase(StatusCodes.Status401Unauthorized)]
    [TestCase(StatusCodes.Status403Forbidden)]
    [TestCase(StatusCodes.Status302Found)]
    [TestCase(StatusCodes.Status404NotFound)]
    public async Task Unsuccessful_Response_Is_Not_Stored(int statusCode)
    {
        foreach (IOutputCachePolicy policy in Policies())
        {
            OutputCacheContext context = CreateContext();
            await policy.CacheRequestAsync(context, CancellationToken.None);
            context.HttpContext.Response.StatusCode = statusCode;

            await policy.ServeResponseAsync(context, CancellationToken.None);

            Assert.That(context.AllowCacheStorage, Is.False, policy.GetType().Name);
        }
    }

    [Test]
    public async Task Response_Containing_Protected_Content_Is_Not_Stored()
    {
        IPublishedContent content = CreateItem("-1,1000,1001");
        _publicAccessServiceMock
            .Setup(s => s.IsProtectedAsync("-1,1000,1001"))
            .ReturnsAsync(Attempt<PublicAccessEntry?>.Succeed());
        OutputCacheContext context = CreateContext();
        context.HttpContext.Items[DeliveryApiOutputCacheKeys.ResolvedContentItemsKey] = new[] { content };
        IOutputCachePolicy policy = CreateContentPolicy();
        await policy.CacheRequestAsync(context, CancellationToken.None);

        await policy.ServeResponseAsync(context, CancellationToken.None);

        Assert.That(context.AllowCacheStorage, Is.False);
    }

    [Test]
    public async Task Successful_Response_With_Unprotected_Content_Is_Stored()
    {
        OutputCacheContext context = CreateContext();
        context.HttpContext.Items[DeliveryApiOutputCacheKeys.ResolvedContentItemsKey] = new[] { CreateItem("-1,1000") };
        IOutputCachePolicy policy = CreateContentPolicy();
        await policy.CacheRequestAsync(context, CancellationToken.None);

        await policy.ServeResponseAsync(context, CancellationToken.None);

        Assert.That(context.AllowCacheStorage, Is.True);
    }

    private static DeliveryApiOutputCacheContentPolicy CreateContentPolicy()
        => new(TimeSpan.FromSeconds(60), new StringValues(["Accept-Language", "Accept-Segment", "Start-Item"]));

    private static DeliveryApiOutputCacheMediaPolicy CreateMediaPolicy()
        => new(TimeSpan.FromSeconds(60), new StringValues("Start-Item"));

    private static IEnumerable<IOutputCachePolicy> Policies()
        => [CreateContentPolicy(), CreateMediaPolicy()];

    private static IPublishedContent CreateItem(string path)
    {
        IPublishedContentType contentType = Mock.Of<IPublishedContentType>(ct => ct.Alias == "testPage");
        return Mock.Of<IPublishedContent>(c => c.Key == Guid.NewGuid() && c.Path == path && c.ContentType == contentType);
    }

    private OutputCacheContext CreateContext()
    {
        var requestFilter = new Mock<IDeliveryApiOutputCacheRequestFilter>();
        requestFilter.Setup(f => f.IsCacheable(It.IsAny<HttpContext>())).Returns(true);
        requestFilter.Setup(f => f.IsCacheable(It.IsAny<HttpContext>(), It.IsAny<IPublishedContent>())).Returns(true);

        var navigationService = new Mock<IDocumentNavigationQueryService>();
        IEnumerable<Guid> noAncestors = [];
        navigationService.Setup(n => n.TryGetAncestorsKeys(It.IsAny<Guid>(), out noAncestors)).Returns(true);

        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(requestFilter.Object);
        services.AddSingleton(navigationService.Object);
        services.AddSingleton(_apiAccessServiceMock.Object);
        services.AddSingleton(_basicAuthServiceMock.Object);
        services.AddSingleton(_publicAccessServiceMock.Object);
        services.AddSingleton(_authenticationServiceMock.Object);
        services.AddSingleton<IOptions<DeliveryApiSettings>>(Options.Create(_deliveryApiSettings));
        services.AddSingleton<IEnumerable<IDeliveryApiOutputCacheTagProvider>>(new List<IDeliveryApiOutputCacheTagProvider>());
        services.AddSingleton<IEnumerable<IDeliveryApiOutputCacheVaryByProvider>>(new List<IDeliveryApiOutputCacheVaryByProvider>());

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        return new OutputCacheContext { HttpContext = httpContext };
    }
}
