using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Configuration.Models.Validation;

[TestFixture]
public class ContentVersionCleanupPolicySettingsValidationTests
{
    private const string Section = "Umbraco:CMS:Content:ContentVersionCleanupPolicy";

    private static readonly string[] _countRules = ["KeepLast", "KeepHourly", "KeepDaily", "KeepWeekly", "KeepMonthly", "KeepYearly"];

    private static readonly string[] _durationRules = ["KeepWithin", "KeepWithinHourly", "KeepWithinDaily", "KeepWithinWeekly", "KeepWithinMonthly", "KeepWithinYearly"];

    [Test]
    public void GlobalCount_BelowMinusOne_IsRejected([ValueSource(nameof(_countRules))] string rule)
    {
        OptionsValidationException? exception = Assert.Throws<OptionsValidationException>(() => Resolve($"{Section}:{rule}", "-2"));

        Assert.That(exception!.Message, Does.Contain(rule));
    }

    [Test]
    public void ContentTypeCount_BelowMinusOne_IsRejectedAndNamesTheSetting([ValueSource(nameof(_countRules))] string rule)
    {
        OptionsValidationException? exception = Assert.Throws<OptionsValidationException>(() => Resolve($"{Section}:ContentTypes:article:{rule}", "-2"));

        Assert.That(exception!.Message, Does.Contain($"ContentTypes:article:{rule}"));
    }

    [Test]
    public void Count_OfMinusOneOrMore_IsAccepted(
        [ValueSource(nameof(_countRules))] string rule,
        [Values("-1", "0", "10")] string value)
        => Assert.Multiple(() =>
        {
            Assert.DoesNotThrow(() => Resolve($"{Section}:{rule}", value));
            Assert.DoesNotThrow(() => Resolve($"{Section}:ContentTypes:article:{rule}", value));
        });

    [Test]
    public void Duration_WithUnitsThatAreNotAllowed_IsRejectedAndNamesTheSetting(
        [ValueSource(nameof(_durationRules))] string rule,
        [Values("PT30M", "PT1H30S", "P2W")] string value)
        => Assert.Multiple(() =>
        {
            Assert.That(
                Assert.Throws<OptionsValidationException>(() => Resolve($"{Section}:{rule}", value))!.Message,
                Does.Contain(rule).And.Contain("Years, Months, Days, Hours"));
            Assert.That(
                Assert.Throws<OptionsValidationException>(() => Resolve($"{Section}:ContentTypes:article:{rule}", value))!.Message,
                Does.Contain($"ContentTypes:article:{rule}"));
        });

    [Test]
    public void Duration_WithAllowedUnits_IsAccepted(
        [ValueSource(nameof(_durationRules))] string rule,
        [Values("P0D", "P1Y6M", "P1DT12H")] string value)
        => Assert.Multiple(() =>
        {
            Assert.DoesNotThrow(() => Resolve($"{Section}:{rule}", value));
            Assert.DoesNotThrow(() => Resolve($"{Section}:ContentTypes:article:{rule}", value));
        });

    [Test]
    public void ContentTypeWithoutSettings_IsAccepted()
        => Assert.DoesNotThrow(() => Resolve($"{Section}:ContentTypes:article", null));

    [TestCase("KeepAllVersionsNewerThanDays")]
    [TestCase("KeepLatestVersionPerDayForDays")]
    [TestCase("MaxVersionsToDeletePerRun")]
    public void ExistingSetting_BelowMinusOne_IsStillAccepted(string setting)
        => Assert.DoesNotThrow(() => Resolve($"{Section}:{setting}", "-2"));

    [Test]
    public void ContentTypeSetToNull_IsAccepted()
    {
        var settings = new ContentVersionCleanupPolicySettings { ContentTypes = { ["article"] = null! } };

        Assert.That(settings.Validate(new ValidationContext(settings)), Is.Empty);
    }

    private static ContentSettings Resolve(string key, string? value)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();

        var services = new ServiceCollection();
        services.AddOptions<ContentSettings>().Bind(configuration.GetSection("Umbraco:CMS:Content")).ValidateDataAnnotations();

        return services.BuildServiceProvider().GetRequiredService<IOptions<ContentSettings>>().Value;
    }
}
