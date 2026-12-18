using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Web.Common.Routing;
using Umbraco.Cms.Web.Website.Caching;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Web.Website.Caching;

[TestFixture]
public class WebsiteOutputCachePolicyTests
{
    private static readonly TimeSpan _defaultDuration = TimeSpan.FromSeconds(30);

    private Mock<IWebsiteOutputCacheRequestFilter> _requestFilterMock = null!;
    private Mock<IWebsiteOutputCacheDurationProvider> _durationProviderMock = null!;
    private Mock<IDocumentNavigationQueryService> _navigationServiceMock = null!;
    private Mock<IBasicAuthService> _basicAuthServiceMock = null!;

    [SetUp]
    public void SetUp()
    {
        _requestFilterMock = new Mock<IWebsiteOutputCacheRequestFilter>();
        _requestFilterMock
            .Setup(f => f.IsCacheable(It.IsAny<HttpContext>(), It.IsAny<IPublishedContent>()))
            .Returns(true);

        _durationProviderMock = new Mock<IWebsiteOutputCacheDurationProvider>();
        _durationProviderMock.Setup(p => p.GetDuration(It.IsAny<IPublishedContent>())).Returns((TimeSpan?)null);

        _navigationServiceMock = new Mock<IDocumentNavigationQueryService>();
        IEnumerable<Guid> emptyKeys = Enumerable.Empty<Guid>();
        _navigationServiceMock
            .Setup(n => n.TryGetAncestorsKeys(It.IsAny<Guid>(), out emptyKeys))
            .Returns(true);

        _basicAuthServiceMock = new Mock<IBasicAuthService>();
        _basicAuthServiceMock.Setup(s => s.IsBasicAuthEnabled()).Returns(false);
    }

    [Test]
    public async Task Request_Is_Not_Cached_When_Basic_Auth_Is_Enabled()
    {
        _basicAuthServiceMock.Setup(s => s.IsBasicAuthEnabled()).Returns(true);
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [TestCase(StatusCodes.Status401Unauthorized)]
    [TestCase(StatusCodes.Status403Forbidden)]
    [TestCase(StatusCodes.Status302Found)]
    [TestCase(StatusCodes.Status404NotFound)]
    public async Task Unsuccessful_Response_Is_Not_Stored(int statusCode)
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);
        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);
        context.HttpContext.Response.StatusCode = statusCode;

        await ((IOutputCachePolicy)policy).ServeResponseAsync(context, CancellationToken.None);

        Assert.That(context.AllowCacheStorage, Is.False);
    }

    [Test]
    public async Task CacheRequestAsync_WhenNoUmbracoRouteValues_DoesNotCache()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: false);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task CacheRequestAsync_WhenNoPublishedContent_DoesNotCache()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true, withPublishedContent: false);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task CacheRequestAsync_WhenRequestFilterReturnsNotCacheable_DoesNotCache()
    {
        _requestFilterMock
            .Setup(f => f.IsCacheable(It.IsAny<HttpContext>(), It.IsAny<IPublishedContent>()))
            .Returns(false);
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task CacheRequestAsync_WhenSetNoCacheHeader_DoesNotCache()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true, setNoCacheHeader: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task CacheRequestAsync_WhenDurationProviderReturnsZero_DoesNotCache()
    {
        _durationProviderMock.Setup(p => p.GetDuration(It.IsAny<IPublishedContent>())).Returns(TimeSpan.Zero);
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.False);
    }

    [Test]
    public async Task CacheRequestAsync_WhenEnabled_EnablesCaching()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.EnableOutputCaching, Is.True);
        Assert.That(context.AllowCacheLookup, Is.True);
        Assert.That(context.AllowCacheStorage, Is.True);
    }

    [Test]
    public async Task CacheRequestAsync_SetsDefaultDuration()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.ResponseExpirationTimeSpan, Is.EqualTo(_defaultDuration));
    }

    [Test]
    public async Task CacheRequestAsync_UsesDurationProvider_WhenNonNull()
    {
        var customDuration = TimeSpan.FromMinutes(5);
        _durationProviderMock.Setup(p => p.GetDuration(It.IsAny<IPublishedContent>())).Returns(customDuration);
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.ResponseExpirationTimeSpan, Is.EqualTo(customDuration));
    }

    [Test]
    public async Task CacheRequestAsync_FallsBackToConfigDuration_WhenProviderReturnsNull()
    {
        _durationProviderMock.Setup(p => p.GetDuration(It.IsAny<IPublishedContent>())).Returns((TimeSpan?)null);
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.ResponseExpirationTimeSpan, Is.EqualTo(_defaultDuration));
    }

    [Test]
    public async Task CacheRequestAsync_TagsWithContentKey()
    {
        var key = Guid.NewGuid();
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true, contentKey: key);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.Tags, Does.Contain($"umb-content-{key}"));
    }

    [Test]
    public async Task CacheRequestAsync_TagsWithAllContentTag()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.Tags, Does.Contain("umb-content-all"));
    }

    [Test]
    public async Task CacheRequestAsync_TagsWithAncestorKeys()
    {
        var ancestorKey = Guid.NewGuid();
        IEnumerable<Guid> ancestorKeys = new[] { ancestorKey };
        _navigationServiceMock
            .Setup(n => n.TryGetAncestorsKeys(It.IsAny<Guid>(), out ancestorKeys))
            .Returns(true);

        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.Tags, Does.Contain($"umb-content-ancestor-{ancestorKey}"));
    }

    [Test]
    public async Task CacheRequestAsync_InvokesTagProviders()
    {
        var tagProviderMock = new Mock<IWebsiteOutputCacheTagProvider>();
        tagProviderMock.Setup(p => p.GetTags(It.IsAny<IPublishedContent>())).Returns(["custom-tag-1"]);

        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true, tagProviders: [tagProviderMock.Object]);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.Tags, Does.Contain("custom-tag-1"));
    }

    [Test]
    public async Task CacheRequestAsync_InvokesVaryByProviders()
    {
        var varyByMock = new Mock<IWebsiteOutputCacheVaryByProvider>();
        varyByMock.Setup(p => p.ConfigureVaryBy(It.IsAny<HttpContext>(), It.IsAny<CacheVaryByRules>()))
            .Callback<HttpContext, CacheVaryByRules>((_, rules) => rules.VaryByValues["culture"] = "en");

        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true, varyByProviders: [varyByMock.Object]);

        await ((IOutputCachePolicy)policy).CacheRequestAsync(context, CancellationToken.None);

        Assert.That(context.CacheVaryByRules.VaryByValues["culture"], Is.EqualTo("en"));
    }

    [Test]
    public async Task ServeResponseAsync_WhenSetCookieHeader_DisallowsCacheStorage()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);
        context.HttpContext.Response.Headers.SetCookie = "test=value";

        await ((IOutputCachePolicy)policy).ServeResponseAsync(context, CancellationToken.None);

        Assert.That(context.AllowCacheStorage, Is.False);
    }

    [Test]
    public async Task ServeResponseAsync_WhenCacheControlNoStore_DisallowsCacheStorage()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);
        context.HttpContext.Response.Headers.CacheControl = "no-cache, no-store";

        await ((IOutputCachePolicy)policy).ServeResponseAsync(context, CancellationToken.None);

        Assert.That(context.AllowCacheStorage, Is.False);
    }

    [Test]
    public async Task ServeResponseAsync_WhenNoSetCookieHeader_DoesNotChangeCacheStorage()
    {
        var policy = CreatePolicy();
        OutputCacheContext context = CreateOutputCacheContext(withRouteValues: true);
        var originalValue = context.AllowCacheStorage;

        await ((IOutputCachePolicy)policy).ServeResponseAsync(context, CancellationToken.None);

        Assert.That(context.AllowCacheStorage, Is.EqualTo(originalValue));
    }

    private static WebsiteOutputCachePolicy CreatePolicy()
        => new(_defaultDuration);

    private OutputCacheContext CreateOutputCacheContext(
        bool withRouteValues = false,
        bool withPublishedContent = true,
        bool setNoCacheHeader = false,
        IEnumerable<IWebsiteOutputCacheTagProvider>? tagProviders = null,
        IEnumerable<IWebsiteOutputCacheVaryByProvider>? varyByProviders = null,
        Guid? contentKey = null)
    {
        contentKey ??= Guid.NewGuid();
        var key = contentKey.Value;
        var contentType = Mock.Of<IPublishedContentType>(ct => ct.Alias == "testPage");
        IPublishedContent? content = withPublishedContent
            ? Mock.Of<IPublishedContent>(c =>
                c.Key == key &&
                c.ContentType == contentType)
            : null;

        var services = new ServiceCollection();
        services.AddSingleton<ILogger<WebsiteOutputCachePolicy>>(NullLogger<WebsiteOutputCachePolicy>.Instance);
        services.AddSingleton(_requestFilterMock.Object);
        services.AddSingleton(_durationProviderMock.Object);
        services.AddSingleton(_navigationServiceMock.Object);
        services.AddSingleton(_basicAuthServiceMock.Object);
        services.AddSingleton<IEnumerable<IWebsiteOutputCacheTagProvider>>(
            (tagProviders ?? [new WebsiteContentTypeOutputCacheTagProvider()]).ToList());
        services.AddSingleton<IEnumerable<IWebsiteOutputCacheVaryByProvider>>(
            (varyByProviders ?? Array.Empty<IWebsiteOutputCacheVaryByProvider>()).ToList());

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        if (withRouteValues)
        {
            var publishedRequest = Mock.Of<IPublishedRequest>(r =>
                r.PublishedContent == content &&
                r.SetNoCacheHeader == setNoCacheHeader);

            var controllerDescriptor = new ControllerActionDescriptor
            {
                ControllerName = "RenderController",
                ActionName = "Index",
                ControllerTypeInfo = typeof(RenderController).GetTypeInfo(),
            };

            var routeValues = new UmbracoRouteValues(publishedRequest, controllerDescriptor);
            httpContext.Features.Set(routeValues);
        }

        return new OutputCacheContext { HttpContext = httpContext };
    }
}
