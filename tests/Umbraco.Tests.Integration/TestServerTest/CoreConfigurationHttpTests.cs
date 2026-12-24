// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using Umbraco.Cms.Api.Delivery.Controllers.Content;
using Umbraco.Cms.Api.Management.Controllers.Server;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Persistence.Sqlite;
using Umbraco.Cms.Persistence.SqlServer;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.DependencyInjection;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.TestServerTest;

/// <summary>
/// HTTP integration tests to verify that Umbraco can boot with different configurations.
/// These tests create a full web application and verify it starts successfully.
/// </summary>
/// <remarks>
/// <para>
/// These tests verify the supported Umbraco configuration scenarios:
/// </para>
/// <list type="bullet">
/// <item><description>Full: AddBackOffice() + AddWebsite() + AddDeliveryApi()</description></item>
/// <item><description>Delivery-only: AddCore() + AddWebsite() + AddDeliveryApi() (no backoffice)</description></item>
/// <item><description>Core + Website: AddCore() + AddWebsite()</description></item>
/// <item><description>Core + Delivery: AddCore() + AddDeliveryApi()</description></item>
/// <item><description>Backoffice only: AddBackOffice() (no website)</description></item>
/// <item><description>Backoffice + Delivery: AddBackOffice() + AddDeliveryApi() (no website)</description></item>
/// </list>
/// </remarks>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, Logger = UmbracoTestOptions.Logger.Console, Boot = true)]
public class CoreConfigurationHttpTests : UmbracoIntegrationTestBase
{
    /// <summary>
    /// Gets the content root directory for the test project.
    /// Walks up the directory tree from the assembly location until we leave the bin/obj folders.
    /// </summary>
    private static string GetTestContentRoot()
    {
        var assemblyLocation = Assembly.GetExecutingAssembly().Location;
        var directory = new DirectoryInfo(Path.GetDirectoryName(assemblyLocation)
            ?? throw new InvalidOperationException("Could not determine assembly directory."));

        // Walk up parent directories until we're no longer in a bin or obj folder
        while (directory.Parent is not null)
        {
            var name = directory.Name;
            if (name.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("obj", StringComparison.OrdinalIgnoreCase))
            {
                // Found bin/obj folder, return its parent (the project directory)
                return directory.Parent.FullName;
            }

            directory = directory.Parent;
        }

        // No bin/obj folder found, return the original directory
        return Path.GetDirectoryName(assemblyLocation)
            ?? throw new InvalidOperationException("Could not determine content root directory.");
    }

    private UmbracoWebApplicationFactory<CoreConfigurationHttpTests> CreateFactory(
        Action<IUmbracoBuilder> configureUmbraco,
        Action<IApplicationBuilder> configureApp)
    {
        // Disable ModelsBuilder to avoid a BootFailedException requiring the development mode backoffice package.
        InMemoryConfiguration["Umbraco:CMS:ModelsBuilder:ModelsMode"] = "Nothing";

        return new UmbracoWebApplicationFactory<CoreConfigurationHttpTests>(
            () => CreateHostBuilder(configureUmbraco, configureApp))
        {
            ContentRoot = GetTestContentRoot(),
        };
    }

    private IHostBuilder CreateHostBuilder(
        Action<IUmbracoBuilder> configureUmbraco,
        Action<IApplicationBuilder> configureApp)
    {
        var hostBuilder = Host.CreateDefaultBuilder()
            .ConfigureUmbracoDefaults()
            .ConfigureAppConfiguration((context, configBuilder) =>
            {
                context.HostingEnvironment = TestHelper.GetWebHostEnvironment();
                configBuilder.Sources.Clear();
                configBuilder.AddInMemoryCollection(InMemoryConfiguration);
                configBuilder.AddConfiguration(GlobalSetupTeardown.TestConfiguration);

                Configuration = configBuilder.Build();
            })
            .ConfigureWebHost(builder =>
            {
                builder.ConfigureServices((context, services) =>
                {
                    context.HostingEnvironment = TestHelper.GetWebHostEnvironment();
                    ConfigureServices(services, configureUmbraco);
                    services.AddUnique(_ => CreateLoggerFactory());
                    services.AddSingleton<IWebProfilerRepository, TestWebProfilerRepository>();
                });

                builder.Configure(app => configureApp(app));
            })
            .UseDefaultServiceProvider(cfg =>
            {
                cfg.ValidateOnBuild = true;
                cfg.ValidateScopes = true;
            });

        return hostBuilder;
    }

    private void ConfigureServices(IServiceCollection services, Action<IUmbracoBuilder> configureUmbraco)
    {
        services.AddTransient<TestUmbracoDatabaseFactoryProvider>();

        TypeLoader typeLoader = services.AddTypeLoader(
            GetType().Assembly,
            TestHelper.ConsoleLoggerFactory,
            Configuration);

        services.AddLogger(TestHelper.GetWebHostEnvironment(), Configuration);

        var builder = new UmbracoBuilder(
            services,
            Configuration,
            typeLoader,
            TestHelper.ConsoleLoggerFactory,
            TestHelper.Profiler,
            AppCaches.NoCache);

        builder.Services.AddTransient<IHostedService>(sp =>
            new TestDatabaseHostedLifecycleService(() => UseTestDatabase(sp)));

        // Let the test configure Umbraco
        configureUmbraco(builder);

        // Provide test doubles for infrastructure services (MainDom, ServerMessenger, etc.) that would
        // otherwise hang or fail outside a real application, matching what the test server base does.
        builder.AddTestServices(TestHelper);

        builder.Build();
    }

    /// <summary>
    /// Verifies that full Umbraco (backoffice + website + delivery API) boots successfully.
    /// </summary>
    [Test]
    public async Task FullConfiguration_BootsSuccessfully()
    {
        // Arrange
        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder
                    .AddBackOffice()
                    .AddWebsite()
                    .AddDeliveryApi()
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        u.UseBackOffice();
                        u.UseWebsite();
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseBackOfficeEndpoints();
                        u.UseWebsiteEndpoints();
                    });
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });

        // Act - Just verify that the app responds (any response means it booted)
        var response = await client.GetAsync("/");

        // Assert - Any HTTP response means the app started successfully
        // We don't care about the status code (could be 404, 200, etc.)
        Assert.That(response, Is.Not.Null, "Application should respond to requests");
        TestContext.WriteLine($"Full configuration: Received HTTP {(int)response.StatusCode} {response.StatusCode}");
    }

    /// <summary>
    /// Verifies that the backoffice boots and serves APIs without website rendering.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task BackOfficeWithoutWebsite_BootsSuccessfully(bool includeDeliveryApi)
    {
        InMemoryConfiguration["Umbraco:CMS:DeliveryApi:Enabled"] = "true";

        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder.AddBackOffice(mvcBuilder =>
                {
                    mvcBuilder.AddApplicationPart(typeof(StatusServerController).Assembly);

                    if (includeDeliveryApi)
                    {
                        mvcBuilder.AddApplicationPart(typeof(QueryContentApiController).Assembly);
                    }
                });

                if (includeDeliveryApi)
                {
                    builder.AddDeliveryApi();
                }

                builder
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        u.UseBackOffice();
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseBackOfficeEndpoints();

                        if (includeDeliveryApi)
                        {
                            u.UseDeliveryApiEndpoints();
                        }
                    });
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });

        using var websiteResponse = await client.GetAsync("/");
        Assert.That(websiteResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        using var backofficeResponse = await client.GetAsync("/umbraco/management/api/v1/server/status");
        Assert.That(backofficeResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(factory.Services.GetService<IBackOfficeEnabledMarker>(), Is.Not.Null);

        if (includeDeliveryApi)
        {
            using var deliveryResponse = await client.GetAsync("/umbraco/delivery/api/v2/content");
            Assert.That(deliveryResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    /// <summary>
    /// Verifies that core + website (no backoffice) boots successfully.
    /// </summary>
    [Test]
    public async Task CoreWithWebsite_BootsSuccessfully()
    {
        // Arrange
        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder
                    .AddCore()
                    .AddWebsite()
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        u.UseWebsite();
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseWebsiteEndpoints();
                    });
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.That(response, Is.Not.Null, "Application should respond to requests");
        TestContext.WriteLine($"Core + Website configuration: Received HTTP {(int)response.StatusCode} {response.StatusCode}");

        // Verify backoffice marker is NOT registered
        var backofficeMarker = factory.Services.GetService<IBackOfficeEnabledMarker>();
        Assert.That(backofficeMarker, Is.Null, "IBackOfficeEnabledMarker should NOT be registered when using AddCore() without AddBackOffice()");
    }

    /// <summary>
    /// Verifies that core + delivery API (no backoffice, no website) boots successfully.
    /// </summary>
    [Test]
    public async Task CoreWithDeliveryApi_BootsSuccessfully()
    {
        // Arrange
        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder
                    .AddCore()
                    .AddDeliveryApi()
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        // Delivery API doesn't need special middleware.
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseDeliveryApiEndpoints();
                    });
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.That(response, Is.Not.Null, "Application should respond to requests");
        TestContext.WriteLine($"Core + Delivery API configuration: Received HTTP {(int)response.StatusCode} {response.StatusCode}");

        // Verify backoffice marker is NOT registered
        var backofficeMarker = factory.Services.GetService<IBackOfficeEnabledMarker>();
        Assert.That(backofficeMarker, Is.Null, "IBackOfficeEnabledMarker should NOT be registered when using AddCore() without AddBackOffice()");
    }

    /// <summary>
    /// Verifies that IUserService read operations work in a delivery-only scenario (no backoffice).
    /// Regression test for https://github.com/umbraco/Umbraco-CMS/issues/22404 where
    /// these methods used service location to resolve IBackOfficeUserStore, which isn't
    /// registered without AddBackOffice(). This crashed content indexing.
    /// </summary>
    [Test]
    public async Task CoreWithDeliveryApi_UserServiceReadMethodsDoNotThrow()
    {
        // Arrange
        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder
                    .AddCore()
                    .AddDeliveryApi()
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        // Delivery API doesn't need special middleware.
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseDeliveryApiEndpoints();
                    });
            });

        // Boot the application
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });
        await client.GetAsync("/");

        // Act & Assert - all read methods must work without IBackOfficeUserStore.
        using var scope = factory.Services.CreateScope();
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

        // Use non-empty arguments so the repository-backed code paths are exercised,
        // not just the early-return guards for null/empty input.
        Assert.DoesNotThrow(() => userService.GetUsersById(-1));
        Assert.DoesNotThrow(() => userService.GetUserById(-1));
        Assert.DoesNotThrow(() => userService.GetAsync(Guid.Empty).GetAwaiter().GetResult());
        Assert.DoesNotThrow(() => userService.GetAsync(new[] { Guid.Empty }).GetAwaiter().GetResult());
        Assert.DoesNotThrow(() => userService.GetAllInGroup(-1));
    }

    /// <summary>
    /// Verifies that the delivery-only scenario (core + website + delivery API, no backoffice) boots successfully.
    /// </summary>
    [Test]
    public async Task DeliveryOnlyScenario_BootsSuccessfully()
    {
        // Arrange
        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder
                    .AddCore()
                    .AddWebsite()
                    .AddDeliveryApi()
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        u.UseWebsite();
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseWebsiteEndpoints();
                        u.UseDeliveryApiEndpoints();
                    });
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.That(response, Is.Not.Null, "Application should respond to requests");
        TestContext.WriteLine($"Delivery-only scenario: Received HTTP {(int)response.StatusCode} {response.StatusCode}");

        // Verify backoffice marker is NOT registered
        var backofficeMarker = factory.Services.GetService<IBackOfficeEnabledMarker>();
        Assert.That(backofficeMarker, Is.Null, "IBackOfficeEnabledMarker should NOT be registered in delivery-only scenario");
    }

    /// <summary>
    /// Verifies that full backoffice configuration (with website) boots successfully.
    /// </summary>
    [Test]
    public async Task BackOfficeWithWebsite_BootsSuccessfully()
    {
        // Arrange
        await using var factory = CreateFactory(
            configureUmbraco: builder =>
            {
                builder
                    .AddBackOffice()
                    .AddWebsite()
                    .AddUmbracoSqlServerSupport()
                    .AddUmbracoSqliteSupport()
                    .AddComposers();
            },
            configureApp: app =>
            {
                app.UseUmbraco()
                    .WithMiddleware(u =>
                    {
                        u.UseBackOffice();
                        u.UseWebsite();
                    })
                    .WithEndpoints(u =>
                    {
                        u.UseBackOfficeEndpoints();
                        u.UseWebsiteEndpoints();
                    });
            });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost/", UriKind.Absolute),
        });

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.That(response, Is.Not.Null, "Application should respond to requests");
        TestContext.WriteLine($"Backoffice + Website configuration: Received HTTP {(int)response.StatusCode} {response.StatusCode}");

        // Verify backoffice marker IS registered
        var backofficeMarker = factory.Services.GetService<IBackOfficeEnabledMarker>();
        Assert.That(backofficeMarker, Is.Not.Null, "IBackOfficeEnabledMarker should be registered when AddBackOffice() is called");
    }
}
