using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Configuration;

[TestFixture]
public class ContentTypeVersionCleanupPolicySettingsFactoryTests
{
    [Test]
    public void Create_LayersBackofficeThenConfigurationThenCode()
    {
        var services = new ServiceCollection();

        // Registered before Umbraco's factory on purpose: code must still win over the backoffice value.
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepLast = 3);

        AddFactory(
            services,
            new HistoryCleanup
            {
                PreventCleanup = false,
                Rules = new ContentVersionRetentionRules
                {
                    KeepLast = 10,
                    KeepWithin = CalendarDuration.FromDays(14),
                    KeepWithinDaily = CalendarDuration.FromDays(30),
                },
            },
            new Dictionary<string, string?>
            {
                ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:KeepWithinDaily"] = "P60D",
                ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:KeepMonthly"] = "12",
            });

        ContentTypeVersionCleanupPolicySettings settings = Create(services, "article");

        Assert.Multiple(() =>
        {
            Assert.That(settings.KeepLast, Is.EqualTo(3), "code");
            Assert.That(settings.KeepWithin, Is.EqualTo(CalendarDuration.FromDays(14)), "backoffice");
            Assert.That(settings.KeepWithinDaily, Is.EqualTo(CalendarDuration.FromDays(60)), "configuration over backoffice");
            Assert.That(settings.KeepMonthly, Is.EqualTo(12), "configuration");
            Assert.That(settings.PreventCleanup, Is.False, "backoffice");
            Assert.That(settings.KeepHourly, Is.Null, "unset everywhere, so the global rule applies");
        });
    }

    [Test]
    public void Create_PostConfigure_WinsOverEverything()
    {
        var services = new ServiceCollection();
        services.PostConfigure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.PreventCleanup = true);
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.PreventCleanup = false);
        AddFactory(services, new HistoryCleanup { PreventCleanup = false }, []);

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
        AddFactory(services, null, []);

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
        AddFactory(services, null, new Dictionary<string, string?>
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

    [Test]
    public void Create_CopyFrom_ReplacesEveryOtherSourceWithTheGlobalPolicy()
    {
        var services = new ServiceCollection();
        services.AddOptions<ContentTypeVersionCleanupPolicySettings>("article")
            .Configure<IOptionsMonitor<ContentSettings>>((settings, contentSettings) =>
            {
                settings.CopyFrom(contentSettings.CurrentValue.ContentVersionCleanupPolicy);
                settings.KeepYearly = 2;
            });
        AddFactory(services, StoredPolicyWithEverySetting(), new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:KeepLast"] = "5",
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:KeepWithinMonthly"] = "P1Y",
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepLast"] = "8",
        });

        ContentTypeVersionCleanupPolicySettings settings = Create(services, "article");

        Assert.Multiple(() =>
        {
            Assert.That(settings.PreventCleanup, Is.False);
            Assert.That(settings.GetRetentionRules(), Is.EqualTo(new ContentVersionRetentionRules
            {
                KeepLast = 5,
                KeepHourly = 0,
                KeepDaily = 0,
                KeepWeekly = 0,
                KeepMonthly = 0,
                KeepYearly = 2,
                KeepWithin = CalendarDuration.FromDays(7),
                KeepWithinHourly = CalendarDuration.FromDays(0),
                KeepWithinDaily = CalendarDuration.FromDays(90),
                KeepWithinWeekly = CalendarDuration.FromDays(0),
                KeepWithinMonthly = new CalendarDuration(years: 1),
                KeepWithinYearly = CalendarDuration.FromDays(0),
            }));
        });
    }

    [Test]
    public void Create_KeepNone_LeavesOnlyTheRulesSetAfterIt()
    {
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings =>
        {
            settings.KeepNone();
            settings.KeepLast = 10;
        });
        AddFactory(services, StoredPolicyWithEverySetting(), new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:KeepDaily"] = "5",
        });

        ContentTypeVersionCleanupPolicySettings settings = Create(services, "article");

        Assert.Multiple(() =>
        {
            Assert.That(settings.PreventCleanup, Is.False);
            Assert.That(settings.GetRetentionRules(), Is.EqualTo(new ContentVersionRetentionRules
            {
                KeepLast = 10,
                KeepHourly = 0,
                KeepDaily = 0,
                KeepWeekly = 0,
                KeepMonthly = 0,
                KeepYearly = 0,
                KeepWithin = CalendarDuration.FromDays(0),
                KeepWithinHourly = CalendarDuration.FromDays(0),
                KeepWithinDaily = CalendarDuration.FromDays(0),
                KeepWithinWeekly = CalendarDuration.FromDays(0),
                KeepWithinMonthly = CalendarDuration.FromDays(0),
                KeepWithinYearly = CalendarDuration.FromDays(0),
            }));
        });
    }

    private static HistoryCleanup StoredPolicyWithEverySetting() => new()
    {
        PreventCleanup = true,
        Rules = new ContentVersionRetentionRules
        {
            KeepLast = 99,
            KeepHourly = 99,
            KeepDaily = 99,
            KeepWeekly = 99,
            KeepMonthly = 99,
            KeepYearly = 99,
            KeepWithin = CalendarDuration.FromDays(99),
            KeepWithinHourly = CalendarDuration.FromDays(99),
            KeepWithinDaily = CalendarDuration.FromDays(99),
            KeepWithinWeekly = CalendarDuration.FromDays(99),
            KeepWithinMonthly = CalendarDuration.FromDays(99),
            KeepWithinYearly = CalendarDuration.FromDays(99),
        },
    };

    private static void AddFactory(IServiceCollection services, HistoryCleanup? storedPolicy, Dictionary<string, string?> configurationValues)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(configurationValues).Build();
        services.Configure<ContentSettings>(configuration.GetSection("Umbraco:CMS:Content"));

        var contentType = new Mock<IContentType>();
        contentType.SetupGet(x => x.Alias).Returns("article");
        contentType.SetupGet(x => x.HistoryCleanup).Returns(storedPolicy);

        var contentTypeService = new Mock<IContentTypeService>();
        contentTypeService
            .Setup(x => x.Get(It.IsAny<string>()))
            .Returns((string alias) => alias == "article" ? contentType.Object : null);
        services.AddSingleton(contentTypeService.Object);

        services.AddTransient<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>, ContentTypeVersionCleanupPolicySettingsFactory>();
    }

    private static ContentTypeVersionCleanupPolicySettings Create(IServiceCollection services, string name)
        => services.BuildServiceProvider()
            .GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>()
            .Create(name);
}
