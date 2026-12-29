using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Configuration.Models;

[TestFixture]
public class ContentVersionCleanupPolicySettingsTests
{
    [Test]
    public void Cleanup_Is_Enabled_By_Default()
        => Assert.That(new ContentSettings().ContentVersionCleanupPolicy.EnableCleanup, Is.True);

    [TestCase(null, true)]
    [TestCase("true", true)]
    [TestCase("false", false)]
    public void Configured_EnableCleanup_Takes_Precedence_Over_Default(string? value, bool expected)
    {
        const string PolicyKey = $"{Constants.Configuration.ConfigContent}:{nameof(ContentSettings.ContentVersionCleanupPolicy)}";

        var values = new Dictionary<string, string?>
        {
            [$"{PolicyKey}:{nameof(ContentVersionCleanupPolicySettings.KeepLast)}"] = "10",
        };

        if (value is not null)
        {
            values[$"{PolicyKey}:{nameof(ContentVersionCleanupPolicySettings.EnableCleanup)}"] = value;
        }

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        ContentSettings settings = configuration.GetSection(Constants.Configuration.ConfigContent).Get<ContentSettings>()!;

        Assert.That(settings.ContentVersionCleanupPolicy.EnableCleanup, Is.EqualTo(expected));
    }
}
