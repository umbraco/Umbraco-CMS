// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Configuration;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Controllers.Security;
using Umbraco.Cms.Api.Management.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Exceptions;
using Umbraco.Cms.Core.Net;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Security;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Management.Configuration;

[TestFixture]
public class ConfigureBackOfficeCookieOptionsTests
{
    private static readonly DateTimeOffset _now = new(2025, 6, 15, 12, 0, 0, TimeSpan.Zero);
    private Mock<TimeProvider> _timeProviderMock = null!;
    private GlobalSettings _globalSettings = null!;
    private SecuritySettings _securitySettings = null!;
    private Mock<BackOfficeSecurityStampValidator> _mockStampValidator = null!;
    private Mock<IBackOfficeSignInManager> _mockSignInManager = null!;

    [SetUp]
    public void SetUp()
    {
        _timeProviderMock = new Mock<TimeProvider>();
        _timeProviderMock.Setup(tp => tp.GetUtcNow()).Returns(_now);
        _globalSettings = new GlobalSettings { TimeOut = TimeSpan.FromMinutes(60) };
        _securitySettings = new SecuritySettings { KeepUserLoggedIn = false };
        _mockSignInManager = new Mock<IBackOfficeSignInManager>();
        _mockStampValidator = CreateMockStampValidator();
    }

    [Test]
    public async Task Can_Extend_Expiry_On_Activity_Without_Resetting_IssuedUtc_When_Stamp_Not_Revalidated()
    {
        // Arrange: the stamp validator does nothing, i.e. its ValidationInterval has not elapsed yet
        // (this is the common case for most requests: AllowConcurrentLogins = true keeps a non-zero
        // interval, so most requests fall in the gap between stamp re-validations).
        _mockStampValidator
            .Setup(v => v.ValidateAsync(It.IsAny<CookieValidatePrincipalContext>()))
            .Returns(Task.CompletedTask);

        var originalIssuedUtc = _now.AddMinutes(-5);
        var originalExpiresUtc = _now.AddMinutes(55);

        CookieValidatePrincipalContext context = CreateValidatePrincipalContext(
            originalIssuedUtc,
            originalExpiresUtc,
            "/umbraco/management/api/v1/document");
        Func<CookieValidatePrincipalContext, Task> onValidatePrincipal = GetOnValidatePrincipal();

        // Act
        await onValidatePrincipal(context);

        // Assert: the session is renewed on activity, which the cookie middleware does as
        // now + (ExpiresUtc - IssuedUtc), so that span must equal the timeout. The time of the last stamp
        // validation is carried over, as IssuedUtc itself is reset by every renewal.
        Assert.Multiple(() =>
        {
            Assert.That(context.ShouldRenew, Is.True);
            Assert.That(context.Properties.IssuedUtc, Is.EqualTo(originalIssuedUtc));
            Assert.That(
                context.Properties.ExpiresUtc - context.Properties.IssuedUtc,
                Is.EqualTo(_globalSettings.TimeOut));
            Assert.That(GetLastStampValidationUtc(context), Is.EqualTo(originalIssuedUtc));
        });
    }

    [Test]
    public async Task Measures_The_Stamp_Validation_Interval_From_The_Last_Validation_Rather_Than_The_Last_Renewal()
    {
        // Arrange: the ticket was renewed one minute ago, but the stamp was last validated 25 minutes ago.
        var lastValidatedUtc = _now.AddMinutes(-25);
        DateTimeOffset? issuedUtcSeenByValidator = null;
        _mockStampValidator
            .Setup(v => v.ValidateAsync(It.IsAny<CookieValidatePrincipalContext>()))
            .Callback<CookieValidatePrincipalContext>(ctx => issuedUtcSeenByValidator = ctx.Properties.IssuedUtc)
            .Returns(Task.CompletedTask);

        CookieValidatePrincipalContext context = CreateValidatePrincipalContext(
            _now.AddMinutes(-1),
            _now.AddMinutes(59),
            "/umbraco/management/api/v1/document");
        context.Properties.Items[LastStampValidationUtcKey] = lastValidatedUtc.ToString("o");

        // Act
        await GetOnValidatePrincipal()(context);

        // Assert: the validator sees the time of the last validation, and it is kept for the next request.
        Assert.Multiple(() =>
        {
            Assert.That(issuedUtcSeenByValidator, Is.EqualTo(lastValidatedUtc));
            Assert.That(GetLastStampValidationUtc(context), Is.EqualTo(lastValidatedUtc));
            Assert.That(
                context.Properties.ExpiresUtc - context.Properties.IssuedUtc,
                Is.EqualTo(_globalSettings.TimeOut));
        });
    }

    [Test]
    public async Task Cannot_Renew_Ticket_When_Identity_Is_Invalid()
    {
        // Arrange: principal is missing a required back-office claim, so GetUmbracoIdentity() returns null.
        _mockStampValidator
            .Setup(v => v.ValidateAsync(It.IsAny<CookieValidatePrincipalContext>()))
            .Returns(Task.CompletedTask);

        var originalIssuedUtc = _now.AddMinutes(-5);
        var originalExpiresUtc = _now.AddMinutes(55);

        CookieValidatePrincipalContext context = CreateValidatePrincipalContext(
            originalIssuedUtc,
            originalExpiresUtc,
            principal: CreateInvalidBackOfficePrincipal());
        Func<CookieValidatePrincipalContext, Task> onValidatePrincipal = GetOnValidatePrincipal();

        // Act
        await onValidatePrincipal(context);

        // Assert: no valid identity means no renewal
        Assert.Multiple(() =>
        {
            Assert.That(context.ShouldRenew, Is.False);
            Assert.That(context.Properties.IssuedUtc, Is.EqualTo(originalIssuedUtc));
            Assert.That(context.Properties.ExpiresUtc, Is.EqualTo(originalExpiresUtc));
        });
    }

    [Test]
    public async Task Can_Reset_Timestamps_When_Validator_Triggers_Renewal()
    {
        // Arrange: validator sets ShouldRenew = true (stamp was valid, principal refreshed)
        _mockStampValidator
            .Setup(v => v.ValidateAsync(It.IsAny<CookieValidatePrincipalContext>()))
            .Callback<CookieValidatePrincipalContext>(ctx => ctx.ShouldRenew = true)
            .Returns(Task.CompletedTask);

        var originalIssuedUtc = _now.AddMinutes(-35);
        var originalExpiresUtc = _now.AddMinutes(25);

        CookieValidatePrincipalContext context = CreateValidatePrincipalContext(originalIssuedUtc, originalExpiresUtc);
        Func<CookieValidatePrincipalContext, Task> onValidatePrincipal = GetOnValidatePrincipal();

        // Act
        await onValidatePrincipal(context);

        // Assert: timestamps should be reset to now + TimeOut, and a new validation interval starts now
        Assert.Multiple(() =>
        {
            Assert.That(context.ShouldRenew, Is.True);
            Assert.That(context.Properties.IssuedUtc, Is.EqualTo(_now));
            Assert.That(context.Properties.ExpiresUtc, Is.EqualTo(_now.Add(_globalSettings.TimeOut)));
            Assert.That(GetLastStampValidationUtc(context), Is.EqualTo(_now));
        });
    }

    [TestCase("Strict", SameSiteMode.Strict)]
    [TestCase("strict", SameSiteMode.Strict)]
    [TestCase("None", SameSiteMode.None)]
    [TestCase("Lax", SameSiteMode.Lax)]
    [TestCase("Unspecified", SameSiteMode.Unspecified)]

    // Numeric input is a legitimate spelling of a defined member and must keep working.
    [TestCase("0", SameSiteMode.None)]
    [TestCase("2", SameSiteMode.Strict)]
    public void Can_Configure_SameSite_From_Defined_AuthCookieSameSite_Value(string configured, SameSiteMode expected)
    {
        _securitySettings.AuthCookieSameSite = configured;

        CookieAuthenticationOptions options = ConfigureOptions();

        Assert.That(options.Cookie.SameSite, Is.EqualTo(expected));
    }

    // An out-of-range integer parses successfully but is not a defined SameSiteMode. Left unguarded it
    // reaches SetCookieHeaderValue, which omits the samesite attribute entirely - silently downgrading
    // from the configured default to whatever the browser falls back to. A configuration mistake must
    // fail loudly, exactly as an unrecognised word does.
    [TestCase("42")]
    [TestCase("-7")]
    [TestCase("Stirct")]
    [TestCase("")]
    public void Cannot_Configure_SameSite_From_Undefined_AuthCookieSameSite_Value(string configured)
    {
        _securitySettings.AuthCookieSameSite = configured;

        Assert.Throws<ConfigurationException>(() => ConfigureOptions());
    }

    // Whether an unauthenticated request gets a status code or a redirect to the login page is decided
    // by the endpoint's cookie redirect metadata, not by where the endpoint is routed.
    [TestCase("/umbraco/management/api/v1/document", EndpointKind.Api, 401)]
    [TestCase("/umbraco/some-package/api/v1/item", EndpointKind.Api, 401)]
    [TestCase("/umbraco/management/api/v1/security/back-office/authorize", EndpointKind.ApiAllowingRedirect, 302)]
    [TestCase("/umbraco/some-page", EndpointKind.Page, 302)]
    [TestCase("/umbraco/some-page", EndpointKind.None, 302)]
    public void Can_Answer_Unauthorized_Request_According_To_Endpoint_Metadata(string path, EndpointKind endpointKind, int expectedStatusCode)
    {
        RedirectContext<CookieAuthenticationOptions> context = CreateRedirectContext(path, endpointKind);

        ConfigureOptions().Events.OnRedirectToLogin(context);

        AssertRedirectOutcome(context, expectedStatusCode);
    }

    [TestCase("/umbraco/management/api/v1/document", EndpointKind.Api, 403)]
    [TestCase("/umbraco/some-package/api/v1/item", EndpointKind.Api, 403)]
    [TestCase("/umbraco/management/api/v1/security/back-office/authorize", EndpointKind.ApiAllowingRedirect, 302)]
    [TestCase("/umbraco/some-page", EndpointKind.Page, 302)]
    [TestCase("/umbraco/some-page", EndpointKind.None, 302)]
    public void Can_Answer_Forbidden_Request_According_To_Endpoint_Metadata(string path, EndpointKind endpointKind, int expectedStatusCode)
    {
        RedirectContext<CookieAuthenticationOptions> context = CreateRedirectContext(path, endpointKind);

        ConfigureOptions().Events.OnRedirectToAccessDenied(context);

        AssertRedirectOutcome(context, expectedStatusCode);
    }

    [Test]
    public void Can_Answer_Unauthorized_Xhr_Request_To_Non_Api_Endpoint_With_401()
    {
        RedirectContext<CookieAuthenticationOptions> context = CreateRedirectContext("/umbraco/some-page", EndpointKind.Page);
        context.Request.Headers.XRequestedWith = "XMLHttpRequest";

        ConfigureOptions().Events.OnRedirectToLogin(context);

        AssertRedirectOutcome(context, 401);
    }

    [Test]
    public void Management_Api_Controllers_Disable_Cookie_Redirects()
        => Assert.That(
            typeof(ManagementApiControllerBase).GetCustomAttributes(inherit: true).OfType<IDisableCookieRedirectMetadata>(),
            Is.Not.Empty);

    [Test]
    public void Back_Office_Authorize_Endpoint_Allows_Cookie_Redirects()
        => Assert.That(
            typeof(BackOfficeController).GetMethod(nameof(BackOfficeController.Authorize))!
                .GetCustomAttributes(inherit: true).OfType<IAllowCookieRedirectMetadata>(),
            Is.Not.Empty);

    public enum EndpointKind
    {
        None,
        Page,
        Api,
        ApiAllowingRedirect,
    }

    private static void AssertRedirectOutcome(RedirectContext<CookieAuthenticationOptions> context, int expectedStatusCode)
        => Assert.Multiple(() =>
        {
            Assert.That(context.Response.StatusCode, Is.EqualTo(expectedStatusCode));
            Assert.That(context.Response.Headers.Location.ToString(), Is.EqualTo(context.RedirectUri));
        });

    private RedirectContext<CookieAuthenticationOptions> CreateRedirectContext(string path, EndpointKind endpointKind)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = path;

        object[]? metadata = endpointKind switch
        {
            EndpointKind.None => null,
            EndpointKind.Page => [],
            EndpointKind.Api => [new ApiControllerAttribute()],
            EndpointKind.ApiAllowingRedirect => [new ApiControllerAttribute(), new AllowCookieRedirectAttribute()],
            _ => throw new ArgumentOutOfRangeException(nameof(endpointKind)),
        };

        if (metadata is not null)
        {
            httpContext.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(metadata), path));
        }

        var scheme = new AuthenticationScheme(
            Constants.Security.BackOfficeAuthenticationType,
            Constants.Security.BackOfficeAuthenticationType,
            typeof(CookieAuthenticationHandler));

        return new RedirectContext<CookieAuthenticationOptions>(
            httpContext,
            scheme,
            new CookieAuthenticationOptions(),
            new AuthenticationProperties(),
            $"/umbraco/login?ReturnUrl={Uri.EscapeDataString(path)}");
    }

    private const string LastStampValidationUtcKey = ".umb.stamp-validated";

    private static DateTimeOffset GetLastStampValidationUtc(CookieValidatePrincipalContext context)
        => DateTimeOffset.Parse(context.Properties.Items[LastStampValidationUtcKey]!, null, System.Globalization.DateTimeStyles.RoundtripKind);

    private Func<CookieValidatePrincipalContext, Task> GetOnValidatePrincipal()
        => ConfigureOptions().Events.OnValidatePrincipal;

    private CookieAuthenticationOptions ConfigureOptions()
    {
        var sut = new ConfigureBackOfficeCookieOptions(
            Options.Create(_securitySettings),
            Options.Create(_globalSettings),
            Mock.Of<IRuntimeState>(x => x.Level == RuntimeLevel.Run),
            CreateMockDataProtectionProvider(),
            Mock.Of<IUserService>(),
            Mock.Of<IIpResolver>(),
            _timeProviderMock.Object);

        var options = new CookieAuthenticationOptions();
        sut.Configure(Constants.Security.BackOfficeAuthenticationType, options);
        return options;
    }

    private CookieValidatePrincipalContext CreateValidatePrincipalContext(
        DateTimeOffset issuedUtc,
        DateTimeOffset expiresUtc,
        string? requestPath = null,
        ClaimsPrincipal? principal = null)
    {
        principal ??= CreateBackOfficePrincipal();

        var properties = new AuthenticationProperties
        {
            IssuedUtc = issuedUtc,
            ExpiresUtc = expiresUtc,
        };

        var ticket = new AuthenticationTicket(principal, properties, Constants.Security.BackOfficeAuthenticationType);

        var services = new ServiceCollection();
        services.AddSingleton(_mockStampValidator.Object);
        services.AddSingleton(_mockSignInManager.Object);
        ServiceProvider serviceProvider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = serviceProvider };
        if (requestPath is not null)
        {
            httpContext.Request.Path = requestPath;
        }

        var scheme = new AuthenticationScheme(
            Constants.Security.BackOfficeAuthenticationType,
            Constants.Security.BackOfficeAuthenticationType,
            typeof(CookieAuthenticationHandler));

        return new CookieValidatePrincipalContext(
            httpContext,
            scheme,
            new CookieAuthenticationOptions(),
            ticket);
    }

    private static ClaimsPrincipal CreateBackOfficePrincipal()
    {
        var identity = new ClaimsIdentity(
            Constants.Security.BackOfficeAuthenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role);

        // Add required back office claims (see ClaimsIdentityExtensions.RequiredBackOfficeClaimTypes)
        identity.AddClaims(
        [
            new Claim(ClaimTypes.NameIdentifier, "1234", ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
            new Claim(ClaimTypes.Name, "admin@example.com", ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
            new Claim(ClaimTypes.GivenName, "Admin", ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
            new Claim(ClaimTypes.Locality, "en-US", ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
            new Claim(Constants.Security.SecurityStampClaimType, Guid.NewGuid().ToString(), ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
            new Claim(Constants.Security.SessionIdClaimType, Guid.NewGuid().ToString(), ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
        ]);

        return new ClaimsPrincipal(identity);
    }

    // Missing required back-office claims (GivenName, Locality, SecurityStamp), so GetUmbracoIdentity() rejects it as not a valid back-office identity.
    private static ClaimsPrincipal CreateInvalidBackOfficePrincipal()
    {
        var identity = new ClaimsIdentity(
            Constants.Security.BackOfficeAuthenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role);

        identity.AddClaims(
        [
            new Claim(ClaimTypes.NameIdentifier, "1234", ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
            new Claim(ClaimTypes.Name, "admin@example.com", ClaimValueTypes.String, Constants.Security.BackOfficeAuthenticationType),
        ]);

        return new ClaimsPrincipal(identity);
    }

    private static IDataProtectionProvider CreateMockDataProtectionProvider()
    {
        var mockProtector = new Mock<IDataProtector>();
        mockProtector
            .Setup(p => p.CreateProtector(It.IsAny<string>()))
            .Returns(mockProtector.Object);

        var mockProvider = new Mock<IDataProtectionProvider>();
        mockProvider
            .Setup(p => p.CreateProtector(It.IsAny<string>()))
            .Returns(mockProtector.Object);

        return mockProvider.Object;
    }

    private static Mock<BackOfficeSecurityStampValidator> CreateMockStampValidator()
    {
        // Build up the mock chain needed by BackOfficeSecurityStampValidator's constructor.
        // None of the inner dependencies are actually called - only ValidateAsync is invoked
        // (and it's overridden by Moq).
        BackOfficeUserManager userManager = CreateMockUserManager();
        BackOfficeSignInManager signInManager = CreateMockSignInManager(userManager);

        var mockValidator = new Mock<BackOfficeSecurityStampValidator>(
            Options.Create(new BackOfficeSecurityStampValidatorOptions()),
            signInManager,
            Mock.Of<ILoggerFactory>());

        return mockValidator;
    }

    private static BackOfficeUserManager CreateMockUserManager()
    {
        var mockTextService = Mock.Of<ILocalizedTextService>();
        var errorDescriber = new Mock<BackOfficeErrorDescriber>(mockTextService);

        var mock = new Mock<BackOfficeUserManager>(
            Mock.Of<IIpResolver>(),
            Mock.Of<IUserStore<BackOfficeIdentityUser>>(),
            Options.Create(new BackOfficeIdentityOptions()),
            Mock.Of<IPasswordHasher<BackOfficeIdentityUser>>(),
            Enumerable.Empty<IUserValidator<BackOfficeIdentityUser>>(),
            Enumerable.Empty<IPasswordValidator<BackOfficeIdentityUser>>(),
            errorDescriber.Object,
            Mock.Of<IServiceProvider>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<ILogger<UserManager<BackOfficeIdentityUser>>>(),
            Options.Create(new UserPasswordConfigurationSettings()),
            Mock.Of<IEventAggregator>(),
            Mock.Of<IBackOfficeUserPasswordChecker>(),
            Options.Create(new GlobalSettings()));

        return mock.Object;
    }

    private static BackOfficeSignInManager CreateMockSignInManager(BackOfficeUserManager userManager)
    {
        var mock = new Mock<BackOfficeSignInManager>(
            userManager,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IBackOfficeExternalLoginProviders>(),
            Mock.Of<IUserClaimsPrincipalFactory<BackOfficeIdentityUser>>(),
            Options.Create(new IdentityOptions()),
            Options.Create(new GlobalSettings()),
            Mock.Of<ILogger<SignInManager<BackOfficeIdentityUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<BackOfficeIdentityUser>>(),
            Mock.Of<IEventAggregator>(),
            Options.Create(new SecuritySettings()),
            Options.Create(new BackOfficeAuthenticationTypeSettings()),
            Mock.Of<IRequestCache>(),
            Mock.Of<IUserService>());

        return mock.Object;
    }
}
