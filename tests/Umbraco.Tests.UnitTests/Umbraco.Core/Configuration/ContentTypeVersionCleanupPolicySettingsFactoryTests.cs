using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Configuration;

[TestFixture]
public class ContentTypeVersionCleanupPolicySettingsFactoryTests
{
    [Test]
    public void Create_CodeWinsOverTheSection()
    {
        var services = new ServiceCollection();

        // Registered before Umbraco's factory on purpose: code must still win over the section.
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepLast = 3);
        AddFactory(services, new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:KeepLast"] = "5",
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:KeepWithinDaily"] = "P60D",
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:KeepWithinDailyLocked"] = "true",
        });

        ContentTypeVersionCleanupPolicySettings settings = Create(services, "article");

        Assert.Multiple(() =>
        {
            Assert.That(settings.KeepLast, Is.EqualTo(3), "code");
            Assert.That(settings.KeepWithinDaily, Is.EqualTo(CalendarDuration.FromDays(60)), "configuration");
            Assert.That(settings.KeepWithinDailyLocked, Is.True, "configuration");
            Assert.That(settings.KeepHourly, Is.Null, "unset everywhere, so the global rule applies");
        });
    }

    [Test]
    public void Create_ChangedByCode_DoesNotChangeTheGlobalSettings()
    {
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepLast = 3);
        AddFactory(services, new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepLast"] = "5",
        });
        using ServiceProvider provider = services.BuildServiceProvider();

        provider.GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>().Create("article");

        Assert.That(
            provider.GetRequiredService<IOptionsMonitor<ContentSettings>>().CurrentValue.ContentVersionCleanupPolicy.ContentTypes["article"].KeepLast,
            Is.EqualTo(5));
    }

    [Test]
    public void Create_PostConfigure_WinsOverEverything()
    {
        var services = new ServiceCollection();
        services.PostConfigure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.PreventCleanup = true);
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.PreventCleanup = false);
        AddFactory(services, []);

        Assert.That(Create(services, "article").PreventCleanup, Is.True);
    }

    [Test]
    public void Create_ConfigureFromCustomSection_BindsLikeTheBuiltInSection()
    {
        IConfiguration custom = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["KeepWithinWeekly"] = "P6M", ["KeepYearly"] = "-1" })
            .Build();
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", custom);
        AddFactory(services, []);

        ContentTypeVersionCleanupPolicySettings settings = Create(services, "article");

        Assert.Multiple(() =>
        {
            Assert.That(settings.KeepWithinWeekly, Is.EqualTo(new CalendarDuration(months: 6)));
            Assert.That(settings.KeepYearly, Is.EqualTo(-1));
        });
    }

    [Test]
    public void Create_OtherAlias_IsNotAffected()
    {
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepLast = 3);
        AddFactory(services, new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepDaily"] = "7",
        });

        ContentTypeVersionCleanupPolicySettings settings = Create(services, "page");

        Assert.Multiple(() =>
        {
            Assert.That(settings.KeepLast, Is.Null);
            Assert.That(settings.KeepDaily, Is.Null);
        });
    }

    private static void AddFactory(IServiceCollection services, Dictionary<string, string?> configurationValues)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(configurationValues).Build();
        services.Configure<ContentSettings>(configuration.GetSection("Umbraco:CMS:Content"));

        services.AddTransient<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>, ContentTypeVersionCleanupPolicySettingsFactory>();
    }

    private static ContentTypeVersionCleanupPolicySettings Create(IServiceCollection services, string name)
        => services.BuildServiceProvider()
            .GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>()
            .Create(name);
}
