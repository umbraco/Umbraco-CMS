using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Caching;

/// <summary>
///     Verifies that enabling the Delivery API output cache only caches Delivery API responses. The output cache
///     middleware handles every request, so any other response (for example, a website page) must not be stored and
///     served to later callers.
/// </summary>
[TestFixture]
public class DeliveryApiOutputCacheRegistrationTests
{
    [Test]
    public async Task Requests_Outside_The_Delivery_Api_Are_Not_Cached()
    {
        var renderCount = 0;
        (RequestDelegate pipeline, IServiceProvider services) = BuildPipeline(async context =>
        {
            renderCount++;
            await context.Response.WriteAsync($"render {renderCount}");
        });

        await pipeline(CreateGetRequest(services));
        await pipeline(CreateGetRequest(services));

        Assert.That(renderCount, Is.EqualTo(2));
    }

    private static (RequestDelegate Pipeline, IServiceProvider Services) BuildPipeline(RequestDelegate endpoint)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Umbraco:CMS:DeliveryApi:OutputCache:Enabled"] = "true",
                ["Umbraco:CMS:DeliveryApi:OutputCache:ContentDuration"] = "00:01:00",
                ["Umbraco:CMS:DeliveryApi:OutputCache:MediaDuration"] = "00:01:00",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        var builder = new Mock<IUmbracoBuilder>();
        builder.SetupGet(b => b.Services).Returns(services);
        builder.SetupGet(b => b.Config).Returns(configuration);

        builder.Object.AddOutputCache();

        ServiceProvider serviceProvider = services.BuildServiceProvider();
        var app = new ApplicationBuilder(serviceProvider);
        app.UseOutputCache();
        app.Run(endpoint);
        return (app.Build(), serviceProvider);
    }

    private static HttpContext CreateGetRequest(IServiceProvider services)
    {
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/some-page/";
        context.Response.Body = new MemoryStream();
        return context;
    }
}
