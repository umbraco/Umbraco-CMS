using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Configuration;

[TestFixture]
public class ContentTypeVersionCleanupPolicyConfigurationTests
{
    [Test]
    public void GetConfigured_ReturnsTheSectionAndCodeRulesAndLeavesTheRestUnset()
    {
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepDaily = 3);
        Add(services, new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:KeepWithinMonthly"] = "P6M",
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:ARTICLE:PreventCleanup"] = "false",
        });

        ContentTypeVersionCleanupPolicySettings configured = Resolve(services).GetConfigured("article");

        Assert.Multiple(() =>
        {
            Assert.That(configured.KeepWithinMonthly, Is.EqualTo(new CalendarDuration(months: 6)));
            Assert.That(configured.KeepDaily, Is.EqualTo(3));
            Assert.That(configured.PreventCleanup, Is.False);
            Assert.That(configured.KeepLast, Is.Null);
            Assert.That(configured.KeepWithin, Is.Null);
        });
    }

    [Test]
    public void GetConfigured_CodeWinsOverTheSection()
    {
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepLast = 9);
        Add(services, new Dictionary<string, string?>
        {
            ["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepLast"] = "5",
        });

        Assert.That(Resolve(services).GetConfigured("article").KeepLast, Is.EqualTo(9));
    }

    [Test]
    public void GetConfigured_CopyFrom_SetsEverySetting()
    {
        var services = new ServiceCollection();
        services.AddOptions<ContentTypeVersionCleanupPolicySettings>("article")
            .Configure<IOptionsMonitor<ContentSettings>>((settings, contentSettings)
                => settings.CopyFrom(contentSettings.CurrentValue.ContentVersionCleanupPolicy));
        Add(services, []);

        AssertEverySettingIsSet(Resolve(services).GetConfigured("article"));
    }

    [Test]
    public void GetConfigured_KeepNone_SetsEverySetting()
    {
        var services = new ServiceCollection();
        services.Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepNone());
        Add(services, []);

        AssertEverySettingIsSet(Resolve(services).GetConfigured("article"));
    }

    [TestCase("")]
    [TestCase("unconfigured")]
    public void GetConfigured_WithoutConfiguration_ReturnsNoRules(string alias)
    {
        var services = new ServiceCollection();
        Add(services, []);

        ContentTypeVersionCleanupPolicySettings configured = Resolve(services).GetConfigured(alias);

        Assert.Multiple(() =>
        {
            Assert.That(configured.PreventCleanup, Is.Null);
            Assert.That(configured.GetRetentionRules(), Is.EqualTo(ContentVersionRetentionRules.None));
        });
    }

    private static void AssertEverySettingIsSet(ContentTypeVersionCleanupPolicySettings settings)
        => Assert.That(
            typeof(ContentTypeVersionCleanupPolicySettings).GetProperties().Where(property => property.GetValue(settings) is null).Select(property => property.Name),
            Is.Empty);

    private static void Add(IServiceCollection services, Dictionary<string, string?> configurationValues)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(configurationValues).Build();
        services.Configure<ContentSettings>(configuration.GetSection("Umbraco:CMS:Content"));
        services.AddTransient<IContentTypeVersionCleanupPolicyConfiguration, ContentTypeVersionCleanupPolicyConfiguration>();
    }

    private static IContentTypeVersionCleanupPolicyConfiguration Resolve(IServiceCollection services)
        => services.BuildServiceProvider().GetRequiredService<IContentTypeVersionCleanupPolicyConfiguration>();
}
